using System.Globalization;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed class LoadoutPresetAuthoringDraftState
{
	public string? TargetPresetId { get; set; }
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Description { get; set; } = string.Empty;
	public List<LoadoutPresetEntryAuthoringDraftState> Entries { get; set; } = new();
}

internal sealed class LoadoutPresetEntryAuthoringDraftState
{
	public string WeaponId { get; set; } = string.Empty;
	public bool Selected { get; set; }
	public string CountText { get; set; } = string.Empty;
}

internal sealed class LoadoutPresetAuthoringDialog : Form
{
	private readonly SimulationContentCatalog _catalog;
	private readonly UnitDefinition _unit;
	private readonly string? _targetPresetId;
	private readonly Action<LoadoutPresetAuthoringDraftState>? _draftStateChanged;
	private readonly TextBox _id = new() { Dock = DockStyle.Fill, MaxLength = 48 };
	private readonly TextBox _name = new() { Dock = DockStyle.Fill, MaxLength = 128 };
	private readonly TextBox _description = new()
	{
		Dock = DockStyle.Fill,
		Multiline = true,
		MaxLength = 2048,
		Height = 64,
		ScrollBars = ScrollBars.Vertical
	};
	private readonly DataGridView _entries = new()
	{
		AllowUserToAddRows = false,
		AllowUserToDeleteRows = false,
		AllowUserToResizeRows = false,
		AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
		Dock = DockStyle.Fill,
		MultiSelect = false,
		RowHeadersVisible = false,
		SelectionMode = DataGridViewSelectionMode.FullRowSelect
	};
	private readonly Button _save = new() { Text = "保存预设", AutoSize = true };
	private readonly Button _cancel = new() { Text = "保留草稿并返回", AutoSize = true, DialogResult = DialogResult.Cancel };
	private Control? _activeEditingControl;
	private bool _restoringDraft;

	internal LoadoutPreset? AuthoredPreset { get; private set; }
	internal string? AuthoredTargetPresetId => _targetPresetId;

	internal LoadoutPresetAuthoringDialog(PriceProfileEditorSession session, UnitDefinition unit,
		LoadoutPreset? existing = null,
		LoadoutPresetAuthoringDraftState? recoveryDraft = null,
		Action<LoadoutPresetAuthoringDraftState>? draftStateChanged = null)
	{
		if (unit.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
			throw new ArgumentException("挂载预设只适用于固定翼飞机和直升机。", nameof(unit));

		_catalog = session.Catalog;
		_unit = unit;
		_targetPresetId = existing?.Id;
		_draftStateChanged = draftStateChanged;
		Text = existing is null ? "新增自定义挂载预设" : "编辑自定义挂载预设";
		StartPosition = FormStartPosition.CenterParent;
		MinimumSize = new Size(720, 560);
		Size = new Size(900, 680);
		Font = new Font("Segoe UI", 9F);
		BuildLayout();
		PopulateEntries(session.GetAuthorableWeapons(), existing);
		if (existing is not null)
		{
			_id.Text = existing.Id;
			_name.Text = existing.Name;
			_description.Text = existing.Description;
		}
		AttachDraftTracking();
		if (recoveryDraft is not null && !TryApplyDraftState(recoveryDraft, out string restoreReason))
			throw new InvalidDataException("无法恢复挂载预设作者草稿：" + restoreReason);
		_save.Click += (_, _) => ConfirmPreset();
		AcceptButton = _save;
		CancelButton = _cancel;
		NotifyDraftStateChanged();
	}

	internal bool TryBuildPreset(out LoadoutPreset preset, out string reason)
	{
		string id = _id.Text.Trim();
		string name = _name.Text.Trim();
		string description = _description.Text.Trim();
		if (!IsValidId(id) || string.Equals(id, "default", StringComparison.OrdinalIgnoreCase))
		{
			preset = null!;
			reason = "预设 ID 必须为 1–48 位小写字母/数字/连字符/下划线，以字母或数字开头，且不能使用 default。";
			return false;
		}
		if (string.IsNullOrWhiteSpace(name) || name.Length > 128 || description.Length > 2048)
		{
			preset = null!;
			reason = "预设名称必须为 1–128 个字符，说明不能超过 2,048 个字符。";
			return false;
		}

		var entries = new List<LoadoutEntry>();
		long occupiedStores = 0;
		foreach (DataGridViewRow row in _entries.Rows)
		{
			if (row.Cells["Selected"].Value is not true)
				continue;

			string weaponId = row.Tag as string ?? string.Empty;
			if (string.IsNullOrWhiteSpace(weaponId)
				|| !_unit.CompatibleWeaponIds.Contains(weaponId, StringComparer.OrdinalIgnoreCase))
			{
				preset = null!;
				reason = "预设中包含当前平台未列入兼容清单的武器；取消勾选该条目或先启用兼容性。";
				return false;
			}
			if (!_catalog.TryGetWeapon(weaponId, out WeaponDefinition weapon))
			{
				preset = null!;
				reason = $"Core 目录中已不存在武器 {weaponId}；取消勾选该条目后可移除它。";
				return false;
			}

			string countText = Convert.ToString(row.Cells["Count"].EditedFormattedValue,
				CultureInfo.InvariantCulture) ?? string.Empty;
			if (!int.TryParse(countText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count)
				|| count is < 1 or > 10_000)
			{
				preset = null!;
				reason = $"武器 {weaponId} 的数量必须是 1–10,000 的整数；未选中的条目不会写入预设。";
				return false;
			}

			entries.Add(new LoadoutEntry(weaponId, count));
			if (weapon.Role != WeaponRole.Gun)
				occupiedStores += count;
		}

		if (entries.Count > 128)
		{
			preset = null!;
			reason = "单个挂载预设最多包含 128 种武器条目。";
			return false;
		}
		if (occupiedStores > _unit.Hardpoints)
		{
			preset = null!;
			reason = $"非机炮挂载占用 {occupiedStores} 个槽位，超过 {_unit.Name} 的挂点数 {_unit.Hardpoints}。";
			return false;
		}

		preset = new LoadoutPreset(id, name, description, Array.AsReadOnly(entries.ToArray()));
		reason = string.Empty;
		return true;
	}

	internal LoadoutPresetAuthoringDraftState CaptureDraftState()
	{
		var state = new LoadoutPresetAuthoringDraftState
		{
			TargetPresetId = _targetPresetId,
			Id = _id.Text,
			Name = _name.Text,
			Description = _description.Text,
			Entries = new List<LoadoutPresetEntryAuthoringDraftState>(_entries.Rows.Count)
		};
		foreach (DataGridViewRow row in _entries.Rows)
		{
			if (row.Tag is not string weaponId)
				continue;
			state.Entries.Add(new LoadoutPresetEntryAuthoringDraftState
			{
				WeaponId = weaponId,
				Selected = row.Cells["Selected"].Value is true,
				CountText = Convert.ToString(row.Cells["Count"].EditedFormattedValue,
					CultureInfo.InvariantCulture) ?? string.Empty
			});
		}
		return state;
	}

	internal bool TryApplyDraftState(LoadoutPresetAuthoringDraftState state, out string reason)
	{
		if (!TryValidateDraftState(state, out reason)
			|| !string.Equals(state.TargetPresetId, _targetPresetId, StringComparison.OrdinalIgnoreCase))
		{
			if (string.IsNullOrEmpty(reason))
				reason = "挂载预设草稿目标与当前编辑对象不一致。";
			return false;
		}

		_restoringDraft = true;
		try
		{
			_id.Text = state.Id;
			_name.Text = state.Name;
			_description.Text = state.Description;
			Dictionary<string, DataGridViewRow> rows = _entries.Rows.Cast<DataGridViewRow>()
				.Where(row => row.Tag is string)
				.ToDictionary(row => (string)row.Tag!, StringComparer.OrdinalIgnoreCase);
			foreach (LoadoutPresetEntryAuthoringDraftState entry in state.Entries)
			{
				if (!rows.TryGetValue(entry.WeaponId, out DataGridViewRow? row))
				{
					int rowIndex = _entries.Rows.Add(false, "恢复记录中的未知武器（保存前需确认）", "未知", "否",
						entry.WeaponId, entry.CountText);
					row = _entries.Rows[rowIndex];
					row.Tag = entry.WeaponId;
					rows.Add(entry.WeaponId, row);
				}
				row.Cells["Selected"].Value = entry.Selected;
				row.Cells["Count"].Value = entry.CountText;
			}
		}
		catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
			or FormatException or OverflowException)
		{
			reason = "挂载预设草稿无法应用到当前武器列表：" + exception.Message;
			return false;
		}
		finally
		{
			_restoringDraft = false;
		}
		reason = string.Empty;
		NotifyDraftStateChanged();
		return true;
	}

	internal static bool TryValidateDraftState(LoadoutPresetAuthoringDraftState? state, out string reason)
	{
		if (state is null || state.Id is null || state.Id.Length > 48
			|| state.Name is null || state.Name.Length > 128
			|| state.Description is null || state.Description.Length > 2048
			|| state.TargetPresetId is { } targetPresetId
				&& (!IsValidId(targetPresetId) || string.Equals(targetPresetId, "default", StringComparison.OrdinalIgnoreCase))
			|| state.Entries is null || state.Entries.Count > 4096
			|| state.Entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.WeaponId)
				|| entry.WeaponId.Length > 128 || entry.CountText is null || entry.CountText.Length > 32)
			|| state.Entries.Select(entry => entry.WeaponId).Distinct(StringComparer.OrdinalIgnoreCase).Count()
				!= state.Entries.Count)
		{
			reason = "挂载预设恢复草稿字段、行数或稳定武器ID无效。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private void BuildLayout()
	{
		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			Padding = new Padding(12),
			ColumnCount = 1,
			RowCount = 3
		};
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		Controls.Add(root);

		var fields = new TableLayoutPanel
		{
			Dock = DockStyle.Top,
			AutoSize = true,
			ColumnCount = 2,
			Padding = new Padding(0, 0, 0, 8)
		};
		fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
		fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		AddField(fields, 0, "稳定 ID", _id);
		AddField(fields, 1, "显示名称", _name);
		AddField(fields, 2, "说明", _description);
		fields.Controls.Add(new Label
		{
			Text = "自定义方案由作者配置，不自动代表公开/实装挂载；机炮弹数不占挂点。",
			AutoSize = true,
			MaximumSize = new Size(700, 0),
			Padding = new Padding(0, 6, 0, 6)
		}, 0, 3);
		fields.SetColumnSpan(fields.GetControlFromPosition(0, 3)!, 2);
		root.Controls.Add(fields, 0, 0);

		var listPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
		listPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		listPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		listPanel.Controls.Add(new Label
		{
			Text = "勾选要挂载的武器；已失去兼容性的旧条目仍列出，取消勾选即可移除。空预设可用于不额外挂载武器的任务配置。",
			AutoSize = true,
			MaximumSize = new Size(820, 0),
			Padding = new Padding(0, 0, 0, 6)
		}, 0, 0);
		listPanel.Controls.Add(_entries, 0, 1);
		root.Controls.Add(listPanel, 0, 1);

		var buttons = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.RightToLeft,
			AutoSize = true,
			Padding = new Padding(0, 8, 0, 0)
		};
		buttons.Controls.Add(_cancel);
		buttons.Controls.Add(_save);
		root.Controls.Add(buttons, 0, 2);
	}

	private static void AddField(TableLayoutPanel fields, int row, string label, Control control)
	{
		fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		fields.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 5, 8, 0) }, 0, row);
		fields.Controls.Add(control, 1, row);
	}

	private void PopulateEntries(IReadOnlyList<WeaponDefinition> availableWeapons, LoadoutPreset? existing)
	{
		_entries.Columns.Add(new DataGridViewCheckBoxColumn
		{
			Name = "Selected",
			HeaderText = "装入",
			FillWeight = 35,
			MinimumWidth = 55
		});
		_entries.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "武器", ReadOnly = true, FillWeight = 145 });
		_entries.Columns.Add(new DataGridViewTextBoxColumn { Name = "Role", HeaderText = "类别", ReadOnly = true, FillWeight = 65 });
		_entries.Columns.Add(new DataGridViewTextBoxColumn { Name = "Compatible", HeaderText = "兼容", ReadOnly = true, FillWeight = 45 });
		_entries.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "稳定 ID", ReadOnly = true, FillWeight = 110 });
		_entries.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "Count",
			HeaderText = "数量",
			FillWeight = 45,
			ValueType = typeof(string),
			DefaultCellStyle = { Format = "0" }
		});

		Dictionary<string, int> existingCounts = (existing?.Entries ?? Array.Empty<LoadoutEntry>())
			.GroupBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(group => group.Key, group => group.Sum(entry => entry.Count), StringComparer.OrdinalIgnoreCase);
		HashSet<string> compatible = new(_unit.CompatibleWeaponIds, StringComparer.OrdinalIgnoreCase);
		var weaponsById = availableWeapons.ToDictionary(weapon => weapon.Id, StringComparer.OrdinalIgnoreCase);
		foreach (string unknownId in existingCounts.Keys.Where(id => !weaponsById.ContainsKey(id)))
		{
			int rowIndex = _entries.Rows.Add(true, "当前目录中不存在（取消可移除）", "未知", "否", unknownId,
				existingCounts[unknownId].ToString(CultureInfo.InvariantCulture));
			_entries.Rows[rowIndex].Tag = unknownId;
		}

		foreach (WeaponDefinition weapon in availableWeapons)
		{
			bool isCompatible = compatible.Contains(weapon.Id);
			bool selected = existingCounts.TryGetValue(weapon.Id, out int count);
			int rowIndex = _entries.Rows.Add(selected, weapon.Name, weapon.Role, isCompatible ? "是" : "否",
				weapon.Id, (selected ? count : 0).ToString(CultureInfo.InvariantCulture));
			_entries.Rows[rowIndex].Tag = weapon.Id;
			if (!isCompatible)
				_entries.Rows[rowIndex].DefaultCellStyle.ForeColor = SystemColors.GrayText;
		}
		_entries.CellEndEdit += (_, _) =>
		{
			_entries.Refresh();
			NotifyDraftStateChanged();
		};
		_entries.CellValueChanged += (_, args) =>
		{
			if (args.RowIndex >= 0)
				NotifyDraftStateChanged();
		};
		_entries.CurrentCellDirtyStateChanged += (_, _) =>
		{
			if (_entries.IsCurrentCellDirty && _entries.CurrentCell is DataGridViewCheckBoxCell)
				_entries.CommitEdit(DataGridViewDataErrorContexts.Commit);
		};
		_entries.EditingControlShowing += HandleEditingControlShowing;
		_entries.DataError += (_, args) => args.ThrowException = false;
	}

	private void AttachDraftTracking()
	{
		_id.TextChanged += (_, _) => NotifyDraftStateChanged();
		_name.TextChanged += (_, _) => NotifyDraftStateChanged();
		_description.TextChanged += (_, _) => NotifyDraftStateChanged();
	}

	private void HandleEditingControlShowing(object? sender, DataGridViewEditingControlShowingEventArgs args)
	{
		if (_activeEditingControl is TextBox previous)
			previous.TextChanged -= HandleEditingCountTextChanged;
		_activeEditingControl = args.Control;
		if (_entries.CurrentCell?.OwningColumn?.Name == "Count" && args.Control is TextBox current)
			current.TextChanged += HandleEditingCountTextChanged;
	}

	private void HandleEditingCountTextChanged(object? sender, EventArgs args) => NotifyDraftStateChanged();

	private void NotifyDraftStateChanged()
	{
		if (_restoringDraft || IsDisposed || Disposing)
			return;
		_draftStateChanged?.Invoke(CaptureDraftState());
	}

	private void ConfirmPreset()
	{
		if (!TryBuildPreset(out LoadoutPreset preset, out string reason))
		{
			MessageBox.Show(this, reason, "挂载预设无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}
		AuthoredPreset = preset;
		DialogResult = DialogResult.OK;
		Close();
	}

	internal static bool IsValidId(string id) =>
		!string.IsNullOrWhiteSpace(id)
		&& id.Length <= 48
		&& id[0] is >= 'a' and <= 'z' or >= '0' and <= '9'
		&& id.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_');
}
