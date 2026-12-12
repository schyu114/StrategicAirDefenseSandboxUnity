using System.Globalization;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed record BudgetTechnologyAiPolicyChoice(BudgetTechnologyAiPolicy Value, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetTechnologyReferenceChoice(string Id, string Label)
{
	public override string ToString() => Label;
}

/// <summary>
/// Presentation-only editor for the scenario's versioned Core-owned technology rules.
/// The authoring session remains the document owner and performs validation/history commits.
/// </summary>
internal sealed class BudgetTechnologyTreeAuthoringDialog : Form
{
	private sealed record FactionControls(
		CheckedListBox CompletedNodes,
		CheckedListBox InitiallyUnlockedUnits,
		CheckedListBox InitiallyUnlockedWeapons);

	private readonly BudgetScenarioAuthoringSession _session;
	private readonly CheckBox _enabled = new() { Text = "此关卡启用实时科技树", AutoSize = true };
	private readonly ComboBox _opponentAiPolicy = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
	private readonly NumericUpDown _aiResearchFraction = CreateFractionControl();
	private readonly NumericUpDown _aiProcurementFraction = CreateFractionControl();
	private readonly NumericUpDown _aircraftProductionSeconds = CreateNumberControl(1m, 86400m, 1, 1m);
	private readonly NumericUpDown _airportParkingCapacity = CreateNumberControl(1m, 192m, 0, 1m);
	private readonly NumericUpDown _unitKillRewardPercent = CreateNumberControl(0m, 100m, 0, 1m);
	private readonly DataGridView _nodes = CreateNodeGrid();
	private readonly Button _addNode = new() { Text = "新增研发节点", AutoSize = true };
	private readonly Button _removeNode = new() { Text = "删除所选节点", AutoSize = true };
	private readonly Label _nodeRelationsTitle = new() { AutoSize = true, Text = "先决条件与解锁引用（按稳定 ID 保存）" };
	private readonly CheckedListBox _nodePrerequisites = CreateReferenceList();
	private readonly CheckedListBox _nodeUnits = CreateReferenceList();
	private readonly CheckedListBox _nodeWeapons = CreateReferenceList();
	private readonly TabControl _factions = new() { Dock = DockStyle.Fill };
	private readonly Dictionary<Faction, FactionControls> _factionControls = new();
	private readonly Label _status = new() { AutoSize = true, MaximumSize = new Size(900, 0) };
	private readonly Button _apply = new() { Text = "通过 Core 校验并应用", AutoSize = true };
	private readonly Button _cancel = new() { Text = "取消", AutoSize = true, DialogResult = DialogResult.Cancel };
	private readonly List<BudgetScenarioUnitOption> _unitOptions;
	private readonly List<WeaponDefinition> _weaponOptions;
	private BudgetTechnologyTreeRules _working;
	private int _selectedNodeIndex = -1;
	private bool _loading;

	public BudgetTechnologyTreeAuthoringDialog(BudgetScenarioAuthoringSession session)
	{
		_session = session ?? throw new ArgumentNullException(nameof(session));
		BudgetTechnologyTreeRules? initial = session.GetTechnologyTreeRulesSnapshot();
		_enabled.Checked = initial is not null;
		_working = initial ?? CreateDefaultRules();
		_unitOptions = session.GetTechnologyUnitOptions().ToList();
		_weaponOptions = session.GetTechnologyWeaponOptions().ToList();
		Text = "关卡作者工具 — 科技树与阵营开局研发";
		StartPosition = FormStartPosition.CenterParent;
		ShowInTaskbar = false;
		MinimizeBox = false;
		MaximizeBox = true;
		MinimumSize = new Size(980, 680);
		Size = new Size(1240, 900);
		BuildLayout();
		LoadWorkingRules();
		WireEvents();
	}

	internal int NodeCountForSelfTest => _nodes.Rows.Count;
	internal bool IsEnabledForSelfTest => _enabled.Checked;

	internal bool TrySetResearchCostAndApplyForSelfTest(string nodeId, long researchCostUsd, out string reason)
	{
		DataGridViewRow? row = _nodes.Rows.Cast<DataGridViewRow>()
			.FirstOrDefault(candidate => string.Equals(candidate.Cells["id"].Value?.ToString(), nodeId,
				StringComparison.OrdinalIgnoreCase));
		if (row is null)
		{
			reason = "自测节点 ID 不在当前作者树中。";
			return false;
		}
		row.Cells["cost"].Value = researchCostUsd.ToString(CultureInfo.InvariantCulture);
		return TryApplyCandidate(out reason);
	}

	internal bool TrySetAirportProductionParametersAndApplyForSelfTest(
		double aircraftProductionSeconds,
		int airportParkingCapacity,
		out string reason)
	{
		_aircraftProductionSeconds.Value = ClampToControl(aircraftProductionSeconds, _aircraftProductionSeconds);
		_airportParkingCapacity.Value = Math.Clamp(airportParkingCapacity,
			decimal.ToInt32(_airportParkingCapacity.Minimum), decimal.ToInt32(_airportParkingCapacity.Maximum));
		return TryApplyCandidate(out reason);
	}

	internal bool TrySetFactionInitiallyUnlockedUnitsAndApplyForSelfTest(
		Faction faction,
		IEnumerable<string> unitDefinitionIds,
		out string reason)
	{
		if (!_factionControls.TryGetValue(faction, out FactionControls? controls))
		{
			reason = $"未知阵营：{faction}";
			return false;
		}
		HashSet<string> targetIds = new(unitDefinitionIds ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
		for (int i = 0; i < controls.InitiallyUnlockedUnits.Items.Count; i++)
		{
			if (controls.InitiallyUnlockedUnits.Items[i] is BudgetTechnologyReferenceChoice choice)
			{
				controls.InitiallyUnlockedUnits.SetItemChecked(i, targetIds.Contains(choice.Id));
			}
		}
		return TryApplyCandidate(out reason);
	}

	internal bool TryAddResearchNodeWithUnlocksAndApplyForSelfTest(
		string id,
		string name,
		string description,
		string branchId,
		string eraLabel,
		long costUsd,
		double durationSeconds,
		IEnumerable<string> prerequisites,
		IEnumerable<string> unlockedUnits,
		IEnumerable<string> unlockedWeapons,
		out string reason)
	{
		StoreSelectedNodeRelations();
		StoreFactionSelections();
		var node = new BudgetTechnologyNode
		{
			Id = id,
			Name = name,
			Description = description,
			BranchId = branchId,
			EraLabel = eraLabel,
			ResearchCostUsd = costUsd,
			ResearchDurationSeconds = durationSeconds,
			PrerequisiteNodeIds = (prerequisites ?? Enumerable.Empty<string>()).ToList(),
			UnlockUnitDefinitionIds = (unlockedUnits ?? Enumerable.Empty<string>()).ToList(),
			UnlockWeaponDefinitionIds = (unlockedWeapons ?? Enumerable.Empty<string>()).ToList()
		};
		_working.Nodes.Add(node);
		_loading = true;
		try
		{
			foreach (Faction faction in Enum.GetValues<Faction>())
				LoadFactionChoices(faction);
			int index = _nodes.Rows.Add(node.Id, node.Name, node.Description, node.BranchId, node.EraLabel,
				node.ResearchCostUsd.ToString(CultureInfo.InvariantCulture),
				node.ResearchDurationSeconds.ToString("R", CultureInfo.InvariantCulture));
			_nodes.Rows[index].Tag = node;
			_nodes.ClearSelection();
			_nodes.Rows[index].Selected = true;
			_nodes.CurrentCell = _nodes.Rows[index].Cells["id"];
		}
		finally { _loading = false; }
		_selectedNodeIndex = _nodes.CurrentRow?.Index ?? -1;
		if (_selectedNodeIndex >= 0)
			LoadNodeRelationChoices(_nodes.Rows[_selectedNodeIndex]);
		return TryApplyCandidate(out reason);
	}

	private void BuildLayout()
	{
		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			Padding = new Padding(10),
			ColumnCount = 1,
			RowCount = 7
		};
		root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 37F));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 27F));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 36F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.Controls.Add(new Label
		{
			AutoSize = true,
			MaximumSize = new Size(1160, 0),
			Text = "节点、前置、装备授权和双方开局研发均写入当前关卡草稿；引用使用稳定目录 ID。应用时由 Core 原子校验节点图、单位/武器目录、双方初始集合和允许采购池，失败不会改动已应用草稿。"
		}, 0, 0);

		var enabledRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 4, 0, 4) };
		enabledRow.Controls.Add(_enabled);
		root.Controls.Add(enabledRow, 0, 1);

		var rules = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 2, 0, 4) };
		AddRule(rules, "对手AI", _opponentAiPolicy);
		AddRule(rules, "AI研发预算比例", _aiResearchFraction);
		AddRule(rules, "AI采购预算比例", _aiProcurementFraction);
		AddRule(rules, "飞机生产秒数", _aircraftProductionSeconds);
		AddRule(rules, "机场停机位", _airportParkingCapacity);
		AddRule(rules, "击毁奖励（%）", _unitKillRewardPercent);
		root.Controls.Add(rules, 0, 2);

		var nodeToolbar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
		nodeToolbar.Controls.Add(_addNode);
		nodeToolbar.Controls.Add(_removeNode);
		nodeToolbar.Controls.Add(new Label
		{
			AutoSize = true,
			Padding = new Padding(8, 7, 0, 0),
			Text = "删除被其他节点或1980初始科技引用的节点会被拒绝；先解除引用。"
		});
		root.Controls.Add(nodeToolbar, 0, 3);
		root.Controls.Add(_nodes, 0, 4);

		var relationGroup = new GroupBox { Text = "所选节点的有序前置与解锁映射", Dock = DockStyle.Fill, Padding = new Padding(6) };
		var relationLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
		relationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		relationLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		relationLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		relationLayout.Controls.Add(_nodeRelationsTitle, 0, 0);
		relationLayout.Controls.Add(CreateThreeListLayout(
			("前置研发节点", _nodePrerequisites),
			("解锁单位（仅允许采购目录）", _nodeUnits),
			("解锁武器", _nodeWeapons)), 0, 1);
		relationGroup.Controls.Add(relationLayout);
		root.Controls.Add(relationGroup, 0, 5);

		foreach (Faction faction in Enum.GetValues<Faction>())
		{
			CheckedListBox completed = CreateReferenceList();
			CheckedListBox units = CreateReferenceList();
			CheckedListBox weapons = CreateReferenceList();
			_factionControls.Add(faction, new FactionControls(completed, units, weapons));
			var page = new TabPage(faction == Faction.Defender ? "防守方 1980 开局" : "进攻方 1980 开局");
			page.Controls.Add(CreateThreeListLayout(
				("开局已完成节点", completed),
				("开局已授权单位", units),
				("开局已授权武器", weapons)));
			_factions.TabPages.Add(page);
		}
		root.Controls.Add(_factions, 0, 6);

		var footer = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
		footer.Controls.Add(_status);
		footer.Controls.Add(_apply);
		footer.Controls.Add(_cancel);
		root.RowCount = 8;
		root.RowStyles.Insert(7, new RowStyle(SizeType.AutoSize));
		root.Controls.Add(footer, 0, 7);
		Controls.Add(root);
		AcceptButton = _apply;
		CancelButton = _cancel;
	}

	private static TableLayoutPanel CreateThreeListLayout(
		(string Heading, CheckedListBox List) first,
		(string Heading, CheckedListBox List) second,
		(string Heading, CheckedListBox List) third)
	{
		var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, Padding = new Padding(4) };
		for (int column = 0; column < 3; column++)
			layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
		layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		(string Heading, CheckedListBox List)[] fields = [first, second, third];
		for (int column = 0; column < fields.Length; column++)
		{
			layout.Controls.Add(new Label { Text = fields[column].Heading, AutoSize = true, Padding = new Padding(3) }, column, 0);
			layout.Controls.Add(fields[column].List, column, 1);
		}
		return layout;
	}

	private static void AddRule(FlowLayoutPanel panel, string label, Control control)
	{
		panel.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(4, 7, 0, 0) });
		panel.Controls.Add(control);
	}

	private void WireEvents()
	{
		_enabled.CheckedChanged += (_, _) => UpdateEnabledControls();
		_nodes.SelectionChanged += (_, _) => SelectCurrentNode();
		_addNode.Click += (_, _) => AddTechnologyNode();
		_removeNode.Click += (_, _) => RemoveTechnologyNode();
		_apply.Click += (_, _) =>
		{
			if (TryApplyCandidate(out string reason))
			{
				DialogResult = DialogResult.OK;
				Close();
			}
			else
			{
				_status.Text = reason;
				_status.ForeColor = Color.DarkRed;
			}
		};
	}

	private void LoadWorkingRules()
	{
		_loading = true;
		try
		{
			_opponentAiPolicy.Items.Clear();
			_opponentAiPolicy.Items.Add(new BudgetTechnologyAiPolicyChoice(BudgetTechnologyAiPolicy.Disabled, "关闭"));
			_opponentAiPolicy.Items.Add(new BudgetTechnologyAiPolicyChoice(BudgetTechnologyAiPolicy.Standard, "标准AI研发/采购"));
			_opponentAiPolicy.SelectedItem = _opponentAiPolicy.Items.Cast<BudgetTechnologyAiPolicyChoice>()
				.FirstOrDefault(choice => choice.Value == _working.OpponentAiPolicy);
			_aiResearchFraction.Value = ClampToControl(_working.AiResearchBudgetFraction, _aiResearchFraction);
			_aiProcurementFraction.Value = ClampToControl(_working.AiProcurementBudgetFraction, _aiProcurementFraction);
			_aircraftProductionSeconds.Value = ClampToControl(_working.AircraftProductionSeconds, _aircraftProductionSeconds);
			_airportParkingCapacity.Value = Math.Clamp(_working.AirportParkingCapacity,
				decimal.ToInt32(_airportParkingCapacity.Minimum), decimal.ToInt32(_airportParkingCapacity.Maximum));
			_unitKillRewardPercent.Value = Math.Clamp(_working.UnitKillRewardPercent,
				decimal.ToInt32(_unitKillRewardPercent.Minimum), decimal.ToInt32(_unitKillRewardPercent.Maximum));
			_nodes.Rows.Clear();
			foreach (BudgetTechnologyNode node in _working.Nodes ?? new List<BudgetTechnologyNode>())
				if (node is not null)
					AddNodeRow(node);
			foreach (Faction faction in Enum.GetValues<Faction>())
				LoadFactionChoices(faction);
			_selectedNodeIndex = -1;
			if (_nodes.Rows.Count > 0)
			{
				_nodes.Rows[0].Selected = true;
				_nodes.CurrentCell = _nodes.Rows[0].Cells["id"];
				_selectedNodeIndex = 0;
				LoadNodeRelationChoices(_nodes.Rows[0]);
			}
			else
				ClearNodeRelationChoices();
		}
		finally { _loading = false; }
		UpdateEnabledControls();
	}

	private void AddNodeRow(BudgetTechnologyNode node)
	{
		int rowIndex = _nodes.Rows.Add(node.Id, node.Name, node.Description, node.BranchId, node.EraLabel,
			node.ResearchCostUsd.ToString(CultureInfo.InvariantCulture),
			node.ResearchDurationSeconds.ToString("R", CultureInfo.InvariantCulture));
		_nodes.Rows[rowIndex].Tag = node;
	}

	private void SelectCurrentNode()
	{
		if (_loading)
			return;
		StoreSelectedNodeRelations();
		DataGridViewRow? row = _nodes.CurrentRow;
		if (row is null || row.IsNewRow || row.Tag is not BudgetTechnologyNode)
		{
			_selectedNodeIndex = -1;
			ClearNodeRelationChoices();
			return;
		}
		_selectedNodeIndex = row.Index;
		LoadNodeRelationChoices(row);
	}

	private void StoreSelectedNodeRelations()
	{
		if (_selectedNodeIndex < 0 || _selectedNodeIndex >= _nodes.Rows.Count
			|| _nodes.Rows[_selectedNodeIndex].Tag is not BudgetTechnologyNode node)
			return;
		node.PrerequisiteNodeIds = GetCheckedIds(_nodePrerequisites);
		node.UnlockUnitDefinitionIds = GetCheckedIds(_nodeUnits);
		node.UnlockWeaponDefinitionIds = GetCheckedIds(_nodeWeapons);
	}

	private void LoadNodeRelationChoices(DataGridViewRow row)
	{
		if (row.Tag is not BudgetTechnologyNode node)
			return;
		string selectedId = row.Cells["id"].Value?.ToString() ?? node.Id;
		HashSet<string> otherNodeIds = _nodes.Rows.Cast<DataGridViewRow>()
			.Where(candidate => !candidate.IsNewRow && candidate.Index != row.Index)
			.Select(candidate => new BudgetTechnologyReferenceChoice(
				candidate.Cells["id"].Value?.ToString() ?? string.Empty,
				$"{candidate.Cells["name"].Value} [{candidate.Cells["id"].Value}]"))
			.Where(option => !string.IsNullOrWhiteSpace(option.Id)
				&& !string.Equals(option.Id, selectedId, StringComparison.OrdinalIgnoreCase))
			.Select(option => option.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
		BudgetTechnologyReferenceChoice[] prereqChoices = _nodes.Rows.Cast<DataGridViewRow>()
			.Where(candidate => !candidate.IsNewRow && candidate.Index != row.Index)
			.Select(candidate => new BudgetTechnologyReferenceChoice(
				candidate.Cells["id"].Value?.ToString() ?? string.Empty,
				$"{candidate.Cells["name"].Value} [{candidate.Cells["id"].Value}]"))
			.Where(option => otherNodeIds.Contains(option.Id)).ToArray();
		FillReferences(_nodePrerequisites, prereqChoices, node.PrerequisiteNodeIds);
		FillReferences(_nodeUnits, _unitOptions.Select(option => new BudgetTechnologyReferenceChoice(
			option.DefinitionId, option.Label)), node.UnlockUnitDefinitionIds);
		FillReferences(_nodeWeapons, _weaponOptions.Select(option => new BudgetTechnologyReferenceChoice(
			option.Id, $"{option.Name} ({option.Id})")), node.UnlockWeaponDefinitionIds);
		_nodeRelationsTitle.Text = $"{node.Name} [{node.Id}] — 前置与解锁引用（稳定 ID）";
	}

	private void ClearNodeRelationChoices()
	{
		_nodePrerequisites.Items.Clear();
		_nodeUnits.Items.Clear();
		_nodeWeapons.Items.Clear();
		_nodeRelationsTitle.Text = "先决条件与解锁引用（先选择研发节点）";
	}

	private void LoadFactionChoices(Faction faction)
	{
		BudgetFactionTechnologySetup? setup = _working.Factions?.FirstOrDefault(candidate => candidate?.Faction == faction);
		FactionControls controls = _factionControls[faction];
		FillReferences(controls.CompletedNodes, _working.Nodes
			.Where(node => node is not null)
			.Select(node => new BudgetTechnologyReferenceChoice(node.Id, $"{node.Name} [{node.Id}]")),
			(IEnumerable<string>?)setup?.InitiallyCompletedNodeIds ?? Array.Empty<string>());
		FillReferences(controls.InitiallyUnlockedUnits, _unitOptions.Select(option =>
			new BudgetTechnologyReferenceChoice(option.DefinitionId, option.Label)),
			(IEnumerable<string>?)setup?.InitiallyUnlockedUnitDefinitionIds ?? Array.Empty<string>());
		FillReferences(controls.InitiallyUnlockedWeapons, _weaponOptions.Select(option =>
			new BudgetTechnologyReferenceChoice(option.Id, $"{option.Name} ({option.Id})")),
			(IEnumerable<string>?)setup?.InitiallyUnlockedWeaponDefinitionIds ?? Array.Empty<string>());
	}

	private void AddTechnologyNode()
	{
		StoreSelectedNodeRelations();
		StoreFactionSelections();
		HashSet<string> ids = _nodes.Rows.Cast<DataGridViewRow>()
			.Select(row => row.Cells["id"].Value?.ToString() ?? string.Empty)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);
		int number = 1;
		string id;
		do { id = $"tech.custom.node-{number++:D3}"; } while (ids.Contains(id));
		var node = new BudgetTechnologyNode
		{
			Id = id,
			Name = "新研发节点",
			Description = "自定义研发节点。",
			BranchId = "custom",
			EraLabel = "自定义",
			ResearchCostUsd = 1,
			ResearchDurationSeconds = 1.0
		};
		_working.Nodes.Add(node);
		_loading = true;
		try
		{
			foreach (Faction faction in Enum.GetValues<Faction>())
				LoadFactionChoices(faction);
			int index = _nodes.Rows.Add(node.Id, node.Name, node.Description, node.BranchId, node.EraLabel,
				node.ResearchCostUsd.ToString(CultureInfo.InvariantCulture),
				node.ResearchDurationSeconds.ToString("R", CultureInfo.InvariantCulture));
			_nodes.Rows[index].Tag = node;
			_nodes.ClearSelection();
			_nodes.Rows[index].Selected = true;
			_nodes.CurrentCell = _nodes.Rows[index].Cells["id"];
		}
		finally { _loading = false; }
		_selectedNodeIndex = _nodes.CurrentRow?.Index ?? -1;
		if (_selectedNodeIndex >= 0)
			LoadNodeRelationChoices(_nodes.Rows[_selectedNodeIndex]);
	}

	private void RemoveTechnologyNode()
	{
		_nodes.EndEdit();
		DataGridViewRow? row = _nodes.CurrentRow;
		if (row is null || row.Tag is not BudgetTechnologyNode node)
			return;
		StoreSelectedNodeRelations();
		StoreFactionSelections();
		if (!TryReadNodesFromGrid(out List<BudgetTechnologyNode>? updatedNodes, out string readReason))
		{
			_status.Text = readReason;
			_status.ForeColor = Color.DarkRed;
			return;
		}
		_working.Nodes = updatedNodes!;
		node = _working.Nodes[row.Index];
		string id = row.Cells["id"].Value?.ToString() ?? node.Id;
		string[] references = _working.Nodes
			.Where(candidate => candidate is not null && !ReferenceEquals(candidate, node)
				&& candidate.PrerequisiteNodeIds.Contains(id, StringComparer.OrdinalIgnoreCase))
			.Select(candidate => candidate.Id)
			.Concat(_working.Factions.Where(faction => faction is not null)
				.Where(faction => faction.InitiallyCompletedNodeIds.Contains(id, StringComparer.OrdinalIgnoreCase))
				.Select(faction => faction.Faction.ToString() + " 初始科技"))
			.ToArray();
		if (references.Length > 0)
		{
			_status.Text = $"不能删除 {id}；仍被以下对象引用：{string.Join("、", references)}。请先定位并解除引用。";
			_status.ForeColor = Color.DarkRed;
			return;
		}
		_loading = true;
		try
		{
			_working.Nodes.RemoveAt(row.Index);
			_nodes.Rows.RemoveAt(row.Index);
			foreach (Faction faction in Enum.GetValues<Faction>())
				LoadFactionChoices(faction);
			_selectedNodeIndex = -1;
			if (_nodes.Rows.Count > 0)
			{
				int nextIndex = Math.Max(0, Math.Min(row.Index, _nodes.Rows.Count - 1));
				_nodes.Rows[nextIndex].Selected = true;
				_nodes.CurrentCell = _nodes.Rows[nextIndex].Cells["id"];
				_selectedNodeIndex = nextIndex;
				LoadNodeRelationChoices(_nodes.Rows[nextIndex]);
			}
			else
				ClearNodeRelationChoices();
		}
		finally { _loading = false; }
		_status.Text = "節點已從暫存編輯視圖移除；點擊 Core 校驗並應用後才會寫入關卡草稿。";
		_status.ForeColor = SystemColors.ControlText;
	}

	private bool TryApplyCandidate(out string reason)
	{
		_nodes.EndEdit();
		StoreSelectedNodeRelations();
		StoreFactionSelections();
		if (!_enabled.Checked)
			return _session.TryReplaceTechnologyTree(null, out reason);

		if (!TryReadNodesFromGrid(out List<BudgetTechnologyNode>? nodes, out reason))
			return false;
		BudgetTechnologyAiPolicyChoice? policy = _opponentAiPolicy.SelectedItem as BudgetTechnologyAiPolicyChoice;
		if (policy is null)
		{
			reason = "请选择有效的对手AI研发策略。";
			return false;
		}
		BudgetTechnologyTreeRules candidate = CloneRules(_working);
		candidate.SchemaVersion = BudgetTechnologyTreeRules.SupportedSchemaVersion;
		candidate.OpponentAiPolicy = policy.Value;
		candidate.AiResearchBudgetFraction = (double)_aiResearchFraction.Value;
		candidate.AiProcurementBudgetFraction = (double)_aiProcurementFraction.Value;
		candidate.AircraftProductionSeconds = (double)_aircraftProductionSeconds.Value;
		candidate.AirportParkingCapacity = decimal.ToInt32(_airportParkingCapacity.Value);
		candidate.UnitKillRewardPercent = decimal.ToInt32(_unitKillRewardPercent.Value);
		candidate.Nodes = nodes!;
		candidate.Factions = Enum.GetValues<Faction>().Select(faction => new BudgetFactionTechnologySetup
		{
			Faction = faction,
			InitiallyCompletedNodeIds = GetCheckedIds(_factionControls[faction].CompletedNodes),
			InitiallyUnlockedUnitDefinitionIds = GetCheckedIds(_factionControls[faction].InitiallyUnlockedUnits),
			InitiallyUnlockedWeaponDefinitionIds = GetCheckedIds(_factionControls[faction].InitiallyUnlockedWeapons)
		}).ToList();
		return _session.TryReplaceTechnologyTree(candidate, out reason);
	}

	private bool TryReadNodesFromGrid(out List<BudgetTechnologyNode>? result, out string reason)
	{
		result = null;
		var nodes = new List<BudgetTechnologyNode>(_nodes.Rows.Count);
		foreach (DataGridViewRow row in _nodes.Rows)
		{
			string id = row.Cells["id"].Value?.ToString()?.Trim() ?? string.Empty;
			string name = row.Cells["name"].Value?.ToString()?.Trim() ?? string.Empty;
			string description = row.Cells["description"].Value?.ToString()?.Trim() ?? string.Empty;
			string branch = row.Cells["branch"].Value?.ToString()?.Trim() ?? string.Empty;
			string era = row.Cells["era"].Value?.ToString()?.Trim() ?? string.Empty;
			if (!long.TryParse(row.Cells["cost"].Value?.ToString(), NumberStyles.Integer,
				CultureInfo.InvariantCulture, out long cost)
				|| !double.TryParse(row.Cells["duration"].Value?.ToString(), NumberStyles.Float,
					CultureInfo.InvariantCulture, out double duration))
			{
				reason = $"节点 {id} 的费用或研发时长不是有效数值。";
				return false;
			}
			BudgetTechnologyNode node = row.Tag as BudgetTechnologyNode ?? new BudgetTechnologyNode();
			node.Id = id;
			node.Name = name;
			node.Description = description;
			node.BranchId = branch;
			node.EraLabel = era;
			node.ResearchCostUsd = cost;
			node.ResearchDurationSeconds = duration;
			nodes.Add(node);
		}
		result = nodes;
		reason = string.Empty;
		return true;
	}

	private void StoreFactionSelections()
	{
		foreach (Faction faction in Enum.GetValues<Faction>())
		{
			FactionControls controls = _factionControls[faction];
			BudgetFactionTechnologySetup? setup = _working.Factions.FirstOrDefault(candidate => candidate.Faction == faction);
			if (setup is null)
			{
				setup = new BudgetFactionTechnologySetup { Faction = faction };
				_working.Factions.Add(setup);
			}
			setup.InitiallyCompletedNodeIds = GetCheckedIds(controls.CompletedNodes);
			setup.InitiallyUnlockedUnitDefinitionIds = GetCheckedIds(controls.InitiallyUnlockedUnits);
			setup.InitiallyUnlockedWeaponDefinitionIds = GetCheckedIds(controls.InitiallyUnlockedWeapons);
		}
	}

	private static void FillReferences(CheckedListBox list, IEnumerable<BudgetTechnologyReferenceChoice> choices,
		IEnumerable<string> selectedIds)
	{
		HashSet<string> selected = new(selectedIds, StringComparer.OrdinalIgnoreCase);
		list.BeginUpdate();
		try
		{
			list.Items.Clear();
			foreach (BudgetTechnologyReferenceChoice option in choices)
				list.Items.Add(option, selected.Contains(option.Id));
		}
		finally { list.EndUpdate(); }
	}

	private static List<string> GetCheckedIds(CheckedListBox list) => list.CheckedItems
		.OfType<BudgetTechnologyReferenceChoice>().Select(option => option.Id)
		.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

	private static BudgetTechnologyTreeRules CreateDefaultRules() => new()
	{
		SchemaVersion = BudgetTechnologyTreeRules.SupportedSchemaVersion,
		OpponentAiPolicy = BudgetTechnologyAiPolicy.Disabled,
		AiResearchBudgetFraction = 0.45,
		AiProcurementBudgetFraction = 0.0,
		AircraftProductionSeconds = 120.0,
		AirportParkingCapacity = 12,
		UnitKillRewardPercent = 30,
		Factions = Enum.GetValues<Faction>().Select(faction => new BudgetFactionTechnologySetup
		{
			Faction = faction
		}).ToList()
	};

	private static BudgetTechnologyTreeRules CloneRules(BudgetTechnologyTreeRules source) => new()
	{
		SchemaVersion = source.SchemaVersion,
		OpponentAiPolicy = source.OpponentAiPolicy,
		AiResearchBudgetFraction = source.AiResearchBudgetFraction,
		AiProcurementBudgetFraction = source.AiProcurementBudgetFraction,
		AircraftProductionSeconds = source.AircraftProductionSeconds,
		AirportParkingCapacity = source.AirportParkingCapacity,
		UnitKillRewardPercent = source.UnitKillRewardPercent,
		Nodes = source.Nodes.Select(node => new BudgetTechnologyNode
		{
			Id = node.Id,
			Name = node.Name,
			Description = node.Description,
			BranchId = node.BranchId,
			EraLabel = node.EraLabel,
			ResearchCostUsd = node.ResearchCostUsd,
			ResearchDurationSeconds = node.ResearchDurationSeconds,
			PrerequisiteNodeIds = node.PrerequisiteNodeIds.ToList(),
			UnlockUnitDefinitionIds = node.UnlockUnitDefinitionIds.ToList(),
			UnlockWeaponDefinitionIds = node.UnlockWeaponDefinitionIds.ToList()
		}).ToList(),
		Factions = source.Factions.Select(faction => new BudgetFactionTechnologySetup
		{
			Faction = faction.Faction,
			InitiallyCompletedNodeIds = faction.InitiallyCompletedNodeIds.ToList(),
			InitiallyUnlockedUnitDefinitionIds = faction.InitiallyUnlockedUnitDefinitionIds.ToList(),
			InitiallyUnlockedWeaponDefinitionIds = faction.InitiallyUnlockedWeaponDefinitionIds.ToList()
		}).ToList()
	};

	private static NumericUpDown CreateFractionControl() => CreateNumberControl(0m, 0.75m, 3, 0.01m);

	private static NumericUpDown CreateNumberControl(decimal minimum, decimal maximum, int decimals, decimal increment) => new()
	{
		Minimum = minimum,
		Maximum = maximum,
		DecimalPlaces = decimals,
		Increment = increment,
		Width = decimals == 0 ? 92 : 100,
		ThousandsSeparator = decimals == 0
	};

	private static decimal ClampToControl(double value, NumericUpDown control)
	{
		if (!double.IsFinite(value))
			return control.Minimum;
		decimal candidate = (decimal)value;
		return Math.Clamp(candidate, control.Minimum, control.Maximum);
	}

	private static CheckedListBox CreateReferenceList() => new()
	{
		Dock = DockStyle.Fill,
		CheckOnClick = true,
		IntegralHeight = false,
		HorizontalScrollbar = true,
		SelectionMode = SelectionMode.One
	};

	private static DataGridView CreateNodeGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToOrderColumns = false,
			AutoGenerateColumns = false,
			AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells,
			ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
			MultiSelect = false,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2
		};
		AddColumn(grid, "id", "稳定节点 ID", 165);
		AddColumn(grid, "name", "名称", 155);
		AddColumn(grid, "description", "说明", 230);
		AddColumn(grid, "branch", "分支 ID", 100);
		AddColumn(grid, "era", "时代标签", 90);
		AddColumn(grid, "cost", "研发费用 USD", 115);
		AddColumn(grid, "duration", "研发时长 秒", 110);
		return grid;
	}

	private static void AddColumn(DataGridView grid, string name, string heading, int width) =>
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = name,
			HeaderText = heading,
			Width = width,
			SortMode = DataGridViewColumnSortMode.NotSortable
		});

	private void UpdateEnabledControls()
	{
		bool enabled = _enabled.Checked;
		foreach (Control control in new Control[]
		{
			_opponentAiPolicy, _aiResearchFraction, _aiProcurementFraction, _aircraftProductionSeconds,
			_airportParkingCapacity, _unitKillRewardPercent, _nodes, _addNode, _removeNode,
			_nodePrerequisites, _nodeUnits, _nodeWeapons, _factions
		})
			control.Enabled = enabled;
	}
}
