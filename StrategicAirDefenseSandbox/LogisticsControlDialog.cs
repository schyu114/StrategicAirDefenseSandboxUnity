namespace StrategicAirDefenseSandbox;

/// <summary>
/// Production desktop projection for finite inventory setup and transfer commands.
/// SimulationWorld owns all inventory/task mutations; this form only submits its public
/// commands and periodically reads the resulting state.
/// </summary>
internal sealed class LogisticsControlDialog : Form
{
	private readonly SimulationWorld _world;
	private readonly ComboBox _storageLocation = UnitPicker("logisticsStorageLocation");
	private readonly NumericUpDown _storageCapacity = NumberPicker("logisticsStorageCapacityKg", 0, 1_000_000_000, 1000);
	private readonly Button _applyStorage = ActionButton("logisticsApplyStorage", "设置仓储容量");
	private readonly ComboBox _stockMaterial = MaterialPicker("logisticsStockMaterial");
	private readonly NumericUpDown _stockCount = NumberPicker("logisticsStockCount", 0, 1_000_000, 1);
	private readonly Button _applyStock = ActionButton("logisticsApplyStock", "设置情景库存");
	private readonly TextBox _stockSummary = ReadOnlySummary("logisticsStockSummary");
	private readonly Label _scenarioNotice = StatusLabel("logisticsScenarioNotice");
	private readonly ComboBox _transporter = UnitPicker("logisticsTransporter");
	private readonly ComboBox _source = UnitPicker("logisticsSource");
	private readonly ComboBox _destination = UnitPicker("logisticsDestination");
	private readonly CheckBox _destinationCommandGroup = new()
	{
		Name = "logisticsCommandGroupTarget",
		Text = "按指挥编组收货",
		Dock = DockStyle.Fill,
		AutoSize = false,
		TextAlign = ContentAlignment.MiddleLeft,
		BackColor = Color.FromArgb(31, 43, 60),
		ForeColor = Color.White
	};
	private readonly ComboBox _transferMaterial = MaterialPicker("logisticsTransferMaterial");
	private readonly NumericUpDown _transferCount = NumberPicker("logisticsTransferCount", 1, 1_000_000, 1);
	private readonly ListBox _transferManifest = new()
	{
		Name = "logisticsTransferManifest",
		Dock = DockStyle.Fill,
		IntegralHeight = false,
		SelectionMode = SelectionMode.One,
		BackColor = Color.FromArgb(18, 26, 38),
		ForeColor = Color.White,
		BorderStyle = BorderStyle.FixedSingle
	};
	private readonly Button _addTransferManifestLine = ActionButton("logisticsAddManifestLine", "加入/更新物资");
	private readonly Button _removeTransferManifestLine = ActionButton("logisticsRemoveManifestLine", "移除所选物资");
	private readonly Button _startTransfer = ActionButton("logisticsStartTransfer", "创建运输任务");
	private readonly Button _cancelTransfer = ActionButton("logisticsCancelTransfer", "取消任务");
	private readonly Button _redirectTransfer = ActionButton("logisticsRedirectTransfer", "改派接收点");
	private readonly TextBox _taskSummary = ReadOnlySummary("logisticsTaskSummary");
	private readonly Label _taskNotice = StatusLabel("logisticsTaskNotice");
	private readonly ComboBox _powerSource = UnitPicker("powerSource");
	private readonly ComboBox _powerConsumer = UnitPicker("powerConsumer");
	private readonly Button _connectPower = ActionButton("connectPower", "建立直接供电");
	private readonly Button _disconnectPower = ActionButton("disconnectPower", "断开供电");
	private readonly TextBox _powerSummary = ReadOnlySummary("powerSummary");
	private readonly Label _powerNotice = StatusLabel("powerNotice");
	private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 350 };
	private bool _binding;

	public LogisticsControlDialog(SimulationWorld world)
	{
		_world = world ?? throw new ArgumentNullException(nameof(world));
		Name = "logisticsControlDialog";
		Text = "后勤库存与运输";
		StartPosition = FormStartPosition.CenterParent;
		ClientSize = new Size(940, 620);
		MinimumSize = new Size(780, 520);
		FormBorderStyle = FormBorderStyle.Sizable;
		MaximizeBox = false;
		MinimizeBox = false;
		BackColor = Color.FromArgb(25, 34, 48);
		ForeColor = Color.White;
		Font = new Font("Segoe UI", 9);

		var tabs = new TabControl { Name = "logisticsTabs", Dock = DockStyle.Fill };
		tabs.TabPages.Add(BuildScenarioPage());
		tabs.TabPages.Add(BuildTransferPage());
		tabs.TabPages.Add(BuildPowerPage());
		var footer = new FlowLayoutPanel
		{
			Dock = DockStyle.Bottom,
			Height = 48,
			FlowDirection = FlowDirection.RightToLeft,
			Padding = new Padding(8),
			BackColor = Color.FromArgb(18, 26, 38)
		};
		var close = ActionButton("logisticsClose", "关闭");
		close.DialogResult = DialogResult.Cancel;
		footer.Controls.Add(close);
		Controls.Add(tabs);
		Controls.Add(footer);
		CancelButton = close;

		_applyStorage.Click += (_, _) => ApplyStorage();
		_applyStock.Click += (_, _) => ApplyStock();
		_startTransfer.Click += (_, _) => StartTransfer();
		_addTransferManifestLine.Click += (_, _) => AddOrUpdateTransferManifestLine();
		_removeTransferManifestLine.Click += (_, _) => RemoveTransferManifestLine();
		_cancelTransfer.Click += (_, _) => CancelTransfer();
		_redirectTransfer.Click += (_, _) => RedirectTransfer();
		_connectPower.Click += (_, _) => ConnectPower();
		_disconnectPower.Click += (_, _) => DisconnectPower();
		_storageLocation.SelectedIndexChanged += (_, _) => RefreshStorageProjection(updateInputs: true);
		_stockMaterial.SelectedIndexChanged += (_, _) => RefreshStorageProjection(updateInputs: true);
		_transporter.SelectedIndexChanged += (_, _) => RefreshTransferLocations();
		_source.SelectedIndexChanged += (_, _) => RefreshTransferLocations();
		_destination.SelectedIndexChanged += (_, _) => RefreshTaskProjection();
		_destinationCommandGroup.CheckedChanged += (_, _) => RefreshTransferLocations();
		_transferMaterial.SelectedIndexChanged += (_, _) => RefreshTaskProjection();
		_transferManifest.SelectedIndexChanged += (_, _) => RefreshTaskProjection();
		_powerSource.SelectedIndexChanged += (_, _) => RefreshPowerConsumers();
		_powerConsumer.SelectedIndexChanged += (_, _) => RefreshPowerProjection();

		BindScenarioLocations();
		BindMaterials(_stockMaterial, _world.GetLogisticsMaterials());
		BindTransporters();
		RefreshScenarioPermissions();
		RefreshStorageProjection(updateInputs: true);
		RefreshTransferLocations();
		RefreshTaskProjection();
		BindPowerSources();
		RefreshPowerConsumers();
		RefreshPowerProjection();
		_refreshTimer.Tick += (_, _) =>
		{
			RefreshScenarioPermissions();
			RefreshStorageProjection(updateInputs: false);
			RefreshTaskProjection();
			RefreshPowerProjection();
		};
		Shown += (_, _) => _refreshTimer.Start();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_refreshTimer.Stop();
			_refreshTimer.Dispose();
		}
		base.Dispose(disposing);
	}

	private TabPage BuildScenarioPage()
	{
		var page = new TabPage("库存准备") { Name = "logisticsScenarioPage", BackColor = BackColor, ForeColor = ForeColor };
		var layout = VerticalLayout("logisticsScenarioLayout");
		_scenarioNotice.Dock = DockStyle.Fill;
		_scenarioNotice.TextAlign = ContentAlignment.MiddleLeft;
		_scenarioNotice.Padding = new Padding(10);
		layout.Controls.Add(_scenarioNotice, 0, 0);
		layout.Controls.Add(BuildStorageGroup(), 0, 1);
		layout.Controls.Add(BuildStockGroup(), 0, 2);
		page.Controls.Add(layout);
		return page;
	}

	private GroupBox BuildStorageGroup()
	{
		var group = Group("logisticsStorageGroup", "仓储容量");
		var layout = Grid("logisticsStorageLayout", 2, 3);
		AddCell(layout, 0, 0, FieldLabel("仓储节点"));
		AddCell(layout, 0, 1, _storageLocation, 2);
		AddCell(layout, 1, 0, FieldLabel("总容量（kg）"));
		AddCell(layout, 1, 1, _storageCapacity);
		AddCell(layout, 1, 2, _applyStorage);
		group.Controls.Add(layout);
		return group;
	}

	private GroupBox BuildStockGroup()
	{
		var group = Group("logisticsStockGroup", "有限情景库存");
		var layout = Grid("logisticsStockLayout", 3, 4);
		layout.RowStyles[0] = new RowStyle(SizeType.Absolute, 44);
		layout.RowStyles[1] = new RowStyle(SizeType.Absolute, 44);
		layout.RowStyles[2] = new RowStyle(SizeType.Percent, 100);
		AddCell(layout, 0, 0, FieldLabel("可运输物资"));
		AddCell(layout, 0, 1, _stockMaterial, 2);
		AddCell(layout, 0, 3, FieldLabel("数量"));
		AddCell(layout, 1, 0, FieldLabel("件数"));
		AddCell(layout, 1, 1, _stockCount);
		AddCell(layout, 1, 2, _applyStock);
		AddCell(layout, 2, 0, FieldLabel("库存快照"));
		AddCell(layout, 2, 1, _stockSummary, 3);
		group.Controls.Add(layout);
		return group;
	}

	private TabPage BuildTransferPage()
	{
		var page = new TabPage("运输任务") { Name = "logisticsTransferPage", BackColor = BackColor, ForeColor = ForeColor };
		var layout = VerticalLayout("logisticsTransferLayout", 470);
		_taskNotice.Dock = DockStyle.Fill;
		_taskNotice.Padding = new Padding(10);
		layout.Controls.Add(_taskNotice, 0, 0);

		var group = Group("logisticsTransferGroup", "陆运调度");
		var fields = Grid("logisticsTransferFields", 7, 4);
		fields.RowStyles[0] = new RowStyle(SizeType.Absolute, 38);
		fields.RowStyles[1] = new RowStyle(SizeType.Absolute, 38);
		fields.RowStyles[2] = new RowStyle(SizeType.Absolute, 38);
		fields.RowStyles[3] = new RowStyle(SizeType.Absolute, 38);
		fields.RowStyles[4] = new RowStyle(SizeType.Percent, 40);
		fields.RowStyles[5] = new RowStyle(SizeType.Absolute, 40);
		fields.RowStyles[6] = new RowStyle(SizeType.Percent, 60);
		AddCell(fields, 0, 0, FieldLabel("运输单位"));
		AddCell(fields, 0, 1, _transporter);
		AddCell(fields, 0, 2, FieldLabel("来源仓储"));
		AddCell(fields, 0, 3, _source);
		AddCell(fields, 1, 0, FieldLabel("接收模式"));
		AddCell(fields, 1, 1, _destinationCommandGroup);
		AddCell(fields, 1, 2, FieldLabel("接收点"));
		AddCell(fields, 1, 3, _destination);
		AddCell(fields, 2, 0, FieldLabel("物资"));
		AddCell(fields, 2, 1, _transferMaterial);
		AddCell(fields, 2, 2, FieldLabel("申请数量"));
		AddCell(fields, 2, 3, _transferCount);
		AddCell(fields, 3, 1, _addTransferManifestLine);
		AddCell(fields, 3, 2, _removeTransferManifestLine);
		AddCell(fields, 4, 0, FieldLabel("混合货单"));
		AddCell(fields, 4, 1, _transferManifest, 3);
		AddCell(fields, 5, 0, _startTransfer);
		AddCell(fields, 5, 1, _cancelTransfer);
		AddCell(fields, 5, 2, _redirectTransfer);
		AddCell(fields, 6, 0, FieldLabel("任务状态"));
		AddCell(fields, 6, 1, _taskSummary, 3);
		group.Controls.Add(fields);
		layout.Controls.Add(group, 0, 1);
		page.Controls.Add(layout);
		return page;
	}

	private TabPage BuildPowerPage()
	{
		var page = new TabPage("供电连接") { Name = "logisticsPowerPage", BackColor = BackColor, ForeColor = ForeColor };
		var layout = VerticalLayout("logisticsPowerLayout", 174);
		_powerNotice.Dock = DockStyle.Fill;
		_powerNotice.Padding = new Padding(10);
		_powerNotice.Text = "供电关系必须从电源车直接连到用电单位；共同指挥根不会产生电力。";
		layout.Controls.Add(_powerNotice, 0, 0);

		var group = Group("logisticsPowerGroup", "直接供电关系");
		var fields = Grid("logisticsPowerFields", 3, 4);
		fields.RowStyles[0] = new RowStyle(SizeType.Percent, 40);
		fields.RowStyles[1] = new RowStyle(SizeType.Percent, 40);
		fields.RowStyles[2] = new RowStyle(SizeType.Percent, 20);
		AddCell(fields, 0, 0, FieldLabel("电源"));
		AddCell(fields, 0, 1, _powerSource, 3);
		AddCell(fields, 1, 0, FieldLabel("用电单位"));
		AddCell(fields, 1, 1, _powerConsumer, 3);
		AddCell(fields, 2, 1, _connectPower);
		AddCell(fields, 2, 2, _disconnectPower);
		group.Controls.Add(fields);
		layout.Controls.Add(group, 0, 1);
		_powerSummary.Dock = DockStyle.Fill;
		layout.Controls.Add(_powerSummary, 0, 2);
		page.Controls.Add(layout);
		return page;
	}

	private void BindScenarioLocations()
	{
		int? selectedId = SelectedUnit(_storageLocation)?.Id;
		BindUnits(_storageLocation, VisibleUnits().Where(unit => unit.IsGroundUnit), selectedId);
	}

	private void BindTransporters()
	{
		int? selectedId = SelectedUnit(_transporter)?.Id;
		BindUnits(_transporter,
			VisibleUnits().Where(unit => unit.Definition.Kind is
					(UnitKind.LogisticsVehicle or UnitKind.Aircraft or UnitKind.Helicopter)
				&& double.IsFinite(unit.Definition.MaximumCargoMassKg)
				&& unit.Definition.MaximumCargoMassKg > 0.0), selectedId);
	}

	private void RefreshTransferLocations()
	{
		if (_binding)
		{
			return;
		}
		_binding = true;
		try
		{
			Unit? transporter = SelectedUnit(_transporter);
			Unit? source = SelectedUnit(_source);
			Unit[] visibleUnits = VisibleUnits().ToArray();
			IEnumerable<Unit> locations = visibleUnits.Where(unit => unit.LogisticsStorageCapacityKg > 0.0
				&& (transporter is null || unit.Faction == transporter.Faction)
				&& (transporter is null || unit.Id != transporter.Id));
			int? sourceId = source?.Id;
			int? destinationId = SelectedUnit(_destination)?.Id;
			BindUnits(_source, locations, sourceId);
			Unit[] groupRoots = visibleUnits.Where(unit => (transporter is null || unit.Faction == transporter.Faction)
				&& (transporter is null || unit.Id != transporter.Id)
				&& _world.GetCommandGroupMembers(unit).Any(member => member.Id != unit.Id
					&& member.IsGroundUnit && member.LogisticsStorageCapacityKg > 0.0
					&& (transporter is null || member.Id != transporter.Id)))
				.ToArray();
			_destinationCommandGroup.Enabled = groupRoots.Length > 0;
			if (_destinationCommandGroup.Checked && groupRoots.Length == 0)
			{
				_destinationCommandGroup.Checked = false;
			}
			if (_destinationCommandGroup.Checked)
			{
				BindUnits(_destination, groupRoots, destinationId);
			}
			else
			{
				BindUnits(_destination, visibleUnits.Where(unit => unit.LogisticsStorageCapacityKg > 0.0
					&& (transporter is null || unit.Faction == transporter.Faction)
					&& (transporter is null || unit.Id != transporter.Id)
					&& (source is null || unit.Id != source.Id)), destinationId);
			}
			BindMaterials(_transferMaterial, _world.GetLogisticsMaterials(), _transferMaterial.SelectedItem is LogisticsMaterialDefinition material ? material.Id : null);
		}
		finally
		{
			_binding = false;
		}
		RefreshTaskProjection();
	}

	private void AddOrUpdateTransferManifestLine()
	{
		LogisticsMaterialDefinition? material = _transferMaterial.SelectedItem as LogisticsMaterialDefinition;
		if (material is null)
		{
			_taskNotice.Text = "请选择目录物资后加入货单。";
			return;
		}

		int count = (int)_transferCount.Value;
		int existingIndex = -1;
		for (int index = 0; index < _transferManifest.Items.Count; index++)
		{
			if (_transferManifest.Items[index] is TransferManifestDraftLine existing
				&& string.Equals(existing.MaterialId, material.Id, StringComparison.OrdinalIgnoreCase))
			{
				existingIndex = index;
				break;
			}
		}

		if (existingIndex < 0 && _transferManifest.Items.Count >= LogisticsTransferTask.MaximumManifestLineCount)
		{
			_taskNotice.Text = $"货单最多包含 {LogisticsTransferTask.MaximumManifestLineCount} 种物资。";
			return;
		}

		var draftLine = new TransferManifestDraftLine(material.Id, count,
			$"{material.Name} ×{count} {material.CountUnitLabel}");
		if (existingIndex >= 0)
		{
			_transferManifest.Items.RemoveAt(existingIndex);
			_transferManifest.Items.Insert(existingIndex, draftLine);
			_transferManifest.SelectedIndex = existingIndex;
			_taskNotice.Text = $"已更新货单：{material.Name} ×{count}。";
		}
		else
		{
			_transferManifest.Items.Add(draftLine);
			_transferManifest.SelectedIndex = _transferManifest.Items.Count - 1;
			_taskNotice.Text = $"已加入货单：{material.Name} ×{count}。";
		}
		RefreshTaskProjection();
	}

	private void RemoveTransferManifestLine()
	{
		if (_transferManifest.SelectedIndex < 0)
		{
			_taskNotice.Text = "请先选择要移除的货单物资。";
			return;
		}
		_transferManifest.Items.RemoveAt(_transferManifest.SelectedIndex);
		_taskNotice.Text = "已从货单移除所选物资。";
		RefreshTaskProjection();
	}

	private LogisticsTransferRequestLine[] GetTransferManifestLines()
		=> _transferManifest.Items.OfType<TransferManifestDraftLine>()
			.Select(line => new LogisticsTransferRequestLine(line.MaterialId, line.RequestedCount))
			.ToArray();

	private void BindMaterials(ComboBox picker, IReadOnlyList<LogisticsMaterialDefinition> materials, string? selectedId = null)
	{
		picker.DisplayMember = nameof(LogisticsMaterialDefinition.PickerLabel);
		picker.DropDownWidth = Math.Max(picker.Width, 560);
		picker.DataSource = materials.ToList();
		if (selectedId is not null)
		{
			picker.SelectedItem = materials.FirstOrDefault(material => string.Equals(material.Id, selectedId, StringComparison.OrdinalIgnoreCase));
		}
		if (picker.SelectedIndex < 0 && picker.Items.Count > 0)
		{
			picker.SelectedIndex = 0;
		}
	}

	private void RefreshScenarioPermissions()
	{
		bool canEdit = _world.CanEditLogisticsScenario;
		_storageCapacity.Enabled = canEdit;
		_applyStorage.Enabled = canEdit;
		_stockCount.Enabled = canEdit;
		_stockMaterial.Enabled = canEdit;
		_applyStock.Enabled = canEdit;
		_scenarioNotice.Text = canEdit
			? "在沙盒或自由对抗部署阶段配置有限仓储与情景初始库存；开战后将锁定。库存只会经运输、装填或其他明确来源变化。"
			: "自由对抗已开始：仓储和库存配置已锁定，运输只能使用当前真实库存。";
	}

	private void RefreshStorageProjection(bool updateInputs)
	{
		Unit? location = SelectedUnit(_storageLocation);
		if (location is null)
		{
			if (updateInputs)
			{
				_storageCapacity.Value = 0;
				_stockCount.Value = 0;
			}
			_stockSummary.Text = "没有可配置的地面仓储单位。";
			return;
		}

		decimal capacity = (decimal)Math.Clamp(location.LogisticsStorageCapacityKg, 0.0, 1_000_000_000.0);
		if (updateInputs && _storageCapacity.Value != capacity)
		{
			_storageCapacity.Value = capacity;
		}
		LogisticsMaterialDefinition? selectedMaterial = _stockMaterial.SelectedItem as LogisticsMaterialDefinition;
		if (selectedMaterial is not null)
		{
			int count = location.LogisticsInventory.FirstOrDefault(stack => string.Equals(stack.MaterialId, selectedMaterial.Id, StringComparison.OrdinalIgnoreCase))?.Count ?? 0;
			decimal stockCount = count;
			if (updateInputs && _stockCount.Value != stockCount)
			{
				_stockCount.Value = stockCount;
			}
		}
		string inventory = location.LogisticsInventory.Count == 0
			? "（空）"
			: string.Join(Environment.NewLine, location.LogisticsInventory.Select(stack =>
				_world.TryGetLogisticsMaterial(stack.MaterialId, out LogisticsMaterialDefinition material)
					? $"{material.Name}：{stack.Count} {material.CountUnitLabel}（{stack.Count * material.MassKgPerUnit:0.###} kg；{material.MassBreakdownLabel}；{material.MassProvenanceLabel}）"
					: $"未知物资 {stack.MaterialId}：{stack.Count}"));
		_stockSummary.Text = $"{location.Label} · {location.LogisticsStorageCapacityKg:0.###} kg / {_world.GetLogisticsInventoryMassKg(location):0.###} kg{Environment.NewLine}{inventory}";
	}

	private void RefreshTaskProjection()
	{
		if (_binding)
		{
			return;
		}
		Unit? transporter = SelectedUnit(_transporter);
		Unit? source = SelectedUnit(_source);
		Unit? destination = SelectedUnit(_destination);
		LogisticsMaterialDefinition? material = _transferMaterial.SelectedItem as LogisticsMaterialDefinition;
		LogisticsTransferRequestLine[] manifest = GetTransferManifestLines();
		_transferManifest.Enabled = true;
		_addTransferManifestLine.Enabled = material is not null
			&& (_transferManifest.Items.Count < LogisticsTransferTask.MaximumManifestLineCount
				|| _transferManifest.Items.OfType<TransferManifestDraftLine>().Any(line =>
					string.Equals(line.MaterialId, material.Id, StringComparison.OrdinalIgnoreCase)));
		_removeTransferManifestLine.Enabled = _transferManifest.SelectedIndex >= 0;
		if (transporter is null)
		{
			_taskSummary.Text = "没有目录声明载重的可用后勤车辆。";
			_cancelTransfer.Enabled = false;
			_redirectTransfer.Enabled = false;
			_startTransfer.Enabled = false;
			return;
		}

		LogisticsTransferTask? task = transporter.LogisticsTransferTask;
		string taskText = "无任务";
		string taskManifest = string.Empty;
		if (task is not null)
		{
			Unit? taskStore = _world.GetUnit(task.DestinationUnitId);
			Unit? taskRoot = task.DestinationCommandRootUnitId is int rootId ? _world.GetUnit(rootId) : null;
			string taskDestination = taskRoot is null
				? taskStore?.Label ?? "接收点已失效"
				: $"{taskRoot.Label} → {taskStore?.Label ?? "实体仓库已失效"}";
			taskText = $"{TaskStateText(task.State)} · {_world.GetUnit(task.SourceUnitId)?.Label ?? "来源已失效"} → {taskDestination} · {task.PlannedCount}/{task.RequestedCount} · {task.StatusReason}";
			taskManifest = string.Join(Environment.NewLine, task.Items.Select(item =>
				_world.TryGetLogisticsMaterial(item.MaterialId, out LogisticsMaterialDefinition itemMaterial)
					? $"{itemMaterial.Name}：{item.PlannedCount}/{item.RequestedCount} {itemMaterial.CountUnitLabel}{(string.IsNullOrWhiteSpace(item.StatusReason) ? string.Empty : " · " + item.StatusReason)}"
					: $"{item.MaterialId}：{item.PlannedCount}/{item.RequestedCount}"));
		}
		string cargo = transporter.LogisticsCargo.Count == 0
			? "货舱空"
			: $"货舱 {_world.GetLogisticsCargoMassKg(transporter):0.###}/{transporter.Definition.MaximumCargoMassKg:0.###} kg：" + string.Join("，", transporter.LogisticsCargo.Select(stack =>
				_world.TryGetLogisticsMaterial(stack.MaterialId, out LogisticsMaterialDefinition cargoMaterial)
					? $"{cargoMaterial.Name} ×{stack.Count}"
					: $"未知物资 {stack.MaterialId} ×{stack.Count}"));
		string stockProjection = source is null
			? "请选择来源仓储以查看可用数量。"
			: manifest.Length > 0
				? string.Join(Environment.NewLine, manifest.Select(line =>
					_world.TryGetLogisticsMaterial(line.MaterialId, out LogisticsMaterialDefinition lineMaterial)
						? $"{lineMaterial.Name} ×{line.RequestedCount}：来源可用 {_world.GetAvailableLogisticsStock(source, line.MaterialId)} {lineMaterial.CountUnitLabel}"
						: $"未知物资 {line.MaterialId} ×{line.RequestedCount}"))
				: material is null
					? "加入货单物资后可查看各项可用数量。"
					: $"{material.Name}：来源可用 {_world.GetAvailableLogisticsStock(source, material.Id)} {material.CountUnitLabel}。";
		string destinationProjection = destination is null
			? "未选择接收点。"
			: _destinationCommandGroup.Checked
				? $"目标编组：{destination.Label}；实际接收仓由系统按整张货单的兼容性与实体容量选择。"
			: $"物理接收仓：{destination.Label}；空余 {_world.GetLogisticsStorageFreeMassKg(destination):0.###} kg。";
		_taskSummary.Text = string.Join(Environment.NewLine,
			new[] { taskText, taskManifest, cargo, destinationProjection, stockProjection }
				.Where(line => !string.IsNullOrWhiteSpace(line)));
		bool taskActive = task?.IsActive == true;
		bool canRedirectCargo = transporter.IsAlive && transporter.LogisticsCargo.Count > 0 && destination is not null;
		_cancelTransfer.Enabled = transporter.IsAlive && taskActive && (!_world.UsesFogOfWar || transporter.Faction == _world.PlayerFaction);
		_redirectTransfer.Enabled = canRedirectCargo && (!_world.UsesFogOfWar || transporter.Faction == _world.PlayerFaction);
		_startTransfer.Enabled = transporter.IsAlive && !taskActive && source is not null && destination is not null
			&& manifest.Length > 0 && (!_world.UsesFogOfWar || transporter.Faction == _world.PlayerFaction);
	}

	private void ApplyStorage()
	{
		Unit? location = SelectedUnit(_storageLocation);
		if (location is null)
		{
			_scenarioNotice.Text = "请先选择存活的地面仓储节点。";
			return;
		}
		if (_world.ConfigureLogisticsStorage(location, (double)_storageCapacity.Value, out string reason))
		{
			_scenarioNotice.Text = $"已设置 {location.Label} 的仓储容量。";
			RefreshTransferLocations();
		}
		else
		{
			_scenarioNotice.Text = reason;
		}
		RefreshStorageProjection(updateInputs: true);
	}

	private void ApplyStock()
	{
		Unit? location = SelectedUnit(_storageLocation);
		LogisticsMaterialDefinition? material = _stockMaterial.SelectedItem as LogisticsMaterialDefinition;
		if (location is null || material is null)
		{
			_scenarioNotice.Text = "请选择地面仓储节点和已登记质量口径的物资；估算值会明确标注。";
			return;
		}
		if (_world.SetLogisticsStock(location, material.Id, (int)_stockCount.Value, out string reason))
		{
			_scenarioNotice.Text = $"已设置 {location.Label} 的有限 {material.Name} 情景库存。";
		}
		else
		{
			_scenarioNotice.Text = reason;
		}
		RefreshStorageProjection(updateInputs: true);
	}

	private void StartTransfer()
	{
		Unit? transporter = SelectedUnit(_transporter);
		Unit? source = SelectedUnit(_source);
		Unit? destination = SelectedUnit(_destination);
		LogisticsTransferRequestLine[] manifest = GetTransferManifestLines();
		if (transporter is null || source is null || destination is null || manifest.Length == 0)
		{
			_taskNotice.Text = "请选择运输车、真实来源库存和接收点，并先加入至少一种货单物资。";
			return;
		}

		bool started;
		Unit? receivingStorage = null;
		string reason;
		if (_destinationCommandGroup.Checked)
		{
			started = _world.StartLogisticsTransferToCommandGroup(transporter, source, destination,
				manifest, out receivingStorage, out reason);
		}
		else
		{
			started = _world.StartLogisticsTransfer(transporter, source, destination, manifest, out reason);
		}

		if (started)
		{
			_taskNotice.Text = _destinationCommandGroup.Checked
				? $"运输任务已提交：{transporter.Label} → {destination.Label}（实体仓库：{receivingStorage?.Label ?? "未解析"}）。"
				: $"运输任务已提交：{transporter.Label} → {destination.Label}。";
		}
		else
		{
			_taskNotice.Text = reason;
		}
		RefreshTaskProjection();
	}

	private void CancelTransfer()
	{
		Unit? transporter = SelectedUnit(_transporter);
		if (transporter is null)
		{
			_taskNotice.Text = "请先选择运输车。";
			return;
		}
		_taskNotice.Text = _world.CancelLogisticsTransfer(transporter, out string reason)
			? $"已取消 {transporter.Label} 的运输任务。"
			: reason;
		RefreshTaskProjection();
	}

	private void RedirectTransfer()
	{
		Unit? transporter = SelectedUnit(_transporter);
		Unit? destination = SelectedUnit(_destination);
		if (transporter is null || destination is null)
		{
			_taskNotice.Text = "请选择载货运输车和新接收点。";
			return;
		}
		if (_destinationCommandGroup.Checked)
		{
			_taskNotice.Text = _world.RedirectLogisticsTransferToCommandGroup(transporter, destination,
				out Unit? receivingStorage, out string reason)
				? $"已改派 {transporter.Label} 前往编组 {destination.Label}（实体仓库：{receivingStorage?.Label ?? "未解析"}）。"
				: reason;
		}
		else
		{
			_taskNotice.Text = _world.RedirectLogisticsTransfer(transporter, destination, out string reason)
				? $"已改派 {transporter.Label} 前往 {destination.Label}。"
				: reason;
		}
		RefreshTaskProjection();
	}

	private void BindPowerSources()
	{
		int? selectedId = SelectedUnit(_powerSource)?.Id;
		_binding = true;
		try
		{
			BindUnits(_powerSource, VisibleUnits().Where(unit => unit.Definition.PowerGenerationKw > 0.0), selectedId);
		}
		finally
		{
			_binding = false;
		}
	}

	private void RefreshPowerConsumers()
	{
		if (_binding)
			return;

		int? selectedId = SelectedUnit(_powerConsumer)?.Id;
		Unit? source = SelectedUnit(_powerSource);
		_binding = true;
		try
		{
			IEnumerable<Unit> consumers = VisibleUnits().Where(unit => unit.Definition.PowerDemandKw > 0.0
				&& (source is null || unit.Faction == source.Faction));
			BindUnits(_powerConsumer, consumers, selectedId);
		}
		finally
		{
			_binding = false;
		}
		RefreshPowerProjection();
	}

	private void RefreshPowerProjection()
	{
		if (_binding)
			return;

		Unit? source = SelectedUnit(_powerSource);
		Unit? consumer = SelectedUnit(_powerConsumer);
		_connectPower.Enabled = source is { IsAlive: true } && consumer is { IsAlive: true }
			&& source.Id != consumer.Id;
		_disconnectPower.Enabled = consumer is { IsAlive: true } && consumer.PowerSourceUnitId.HasValue;
		if (source is null && consumer is null)
		{
			_powerSummary.Text = "当前战场没有目录定义的电源单位或外接用电设备。";
			return;
		}
		if (source is null)
		{
			_powerSummary.Text = $"用电单位：{consumer!.Label} · {consumer.Definition.PowerDemandKw:0.###} kW"
				+ $"{Environment.NewLine}接入距离上限：{SimulationWorld.FormatDistance(consumer.Definition.PowerConnectionRangeKm)}"
				+ $"{Environment.NewLine}{_world.GetPowerStatus(consumer).StatusReason}";
			return;
		}
		if (consumer is null)
		{
			_powerSummary.Text = $"电源：{source.Label} · 额定输出 {source.Definition.PowerGenerationKw:0.###} kW"
				+ $"{Environment.NewLine}电源接入范围：{SimulationWorld.FormatDistance(source.Definition.PowerConnectionRangeKm)}"
				+ $"{Environment.NewLine}{PowerFuelStatus(source)}";
			return;
		}

		UnitPowerStatus status = _world.GetPowerStatus(consumer);
		string configuredSource = consumer.PowerSourceUnitId is int sourceId
			? _world.GetUnit(sourceId)?.Label ?? $"电源 #{sourceId}（已失效）"
			: "无";
		string currentDistance = double.IsFinite(status.ConnectionDistanceKm)
			? SimulationWorld.FormatDistance(status.ConnectionDistanceKm)
			: "尚未建立有效连接";
		double linkedDemandKw = _world.Units.Where(unit => unit.IsAlive && unit.PowerSourceUnitId == source.Id)
			.Sum(unit => unit.Definition.PowerDemandKw);
		double suppliedKw = _world.Units.Where(unit => unit.IsAlive && unit.PowerSourceUnitId == source.Id)
			.Select(_world.GetPowerStatus)
			.Where(powerStatus => powerStatus.Availability == UnitPowerAvailability.Powered && !powerStatus.IsBackupPower)
			.Sum(powerStatus => powerStatus.SuppliedKw);
		_powerSummary.Text =
			$"电源：{source.Label} · 额定输出 {source.Definition.PowerGenerationKw:0.###} kW · 接入范围 {SimulationWorld.FormatDistance(source.Definition.PowerConnectionRangeKm)}"
			+ $"{Environment.NewLine}已直连负载：{linkedDemandKw:0.###} kW；当前由电源实际供给：{suppliedKw:0.###} kW；{PowerFuelStatus(source)}"
			+ $"{Environment.NewLine}目标：{consumer.Label} · 需求 {consumer.Definition.PowerDemandKw:0.###} kW · 接入范围 {SimulationWorld.FormatDistance(consumer.Definition.PowerConnectionRangeKm)}"
			+ $"{Environment.NewLine}当前直接来源：{configuredSource} · 距离：{currentDistance} · {(status.IsBackupPower ? "备用储能供电" : status.StatusReason)}"
			+ $"{Environment.NewLine}电源数据：{source.Definition.PowerProfileDataStatus ?? "未声明"}"
			+ $"{Environment.NewLine}负载数据：{consumer.Definition.PowerProfileDataStatus ?? "未声明"}";
	}

	private string PowerFuelStatus(Unit source)
	{
		string? materialId = source.Definition.PowerFuelMaterialId;
		if (string.IsNullOrWhiteSpace(materialId)
			|| !_world.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material))
			return "燃料：无/未建模";
		int stock = _world.GetAvailableLogisticsStock(source, material.Id);
		return $"燃料：{material.Name} {stock} {material.CountUnitLabel} · {stock * material.MassKgPerUnit:0.###} kg";
	}

	private void ConnectPower()
	{
		Unit? source = SelectedUnit(_powerSource);
		Unit? consumer = SelectedUnit(_powerConsumer);
		if (source is null || consumer is null)
		{
			_powerNotice.Text = "请选择一个存活的同阵营电源和有外接负载的用电单位。";
			return;
		}
		_powerNotice.Text = _world.TryConnectPowerSource(source, consumer, out string reason)
			? $"已提交直接连接：{source.Label} → {consumer.Label}。"
			: reason;
		RefreshPowerProjection();
	}

	private void DisconnectPower()
	{
		Unit? consumer = SelectedUnit(_powerConsumer);
		if (consumer is null)
		{
			_powerNotice.Text = "请选择当前战场中的用电单位。";
			return;
		}
		_powerNotice.Text = _world.TryDisconnectPowerSource(consumer, out string reason)
			? $"已断开 {consumer.Label} 的直接供电。"
			: reason;
		RefreshPowerProjection();
	}

	private IEnumerable<Unit> VisibleUnits() => _world.Units.Where(unit => unit.IsAlive
		&& (!_world.UsesFogOfWar || unit.Faction == _world.PlayerFaction));

	private static Unit? SelectedUnit(ComboBox picker) => picker.SelectedItem as Unit;

	private static void BindUnits(ComboBox picker, IEnumerable<Unit> units, int? selectedId = null)
	{
		List<Unit> choices = units.OrderBy(unit => unit.Label, StringComparer.CurrentCulture).ToList();
		picker.DisplayMember = nameof(Unit.Label);
		picker.DataSource = choices;
		if (selectedId is int id)
		{
			picker.SelectedItem = choices.FirstOrDefault(unit => unit.Id == id);
		}
		if (picker.SelectedIndex < 0 && picker.Items.Count > 0)
		{
			picker.SelectedIndex = 0;
		}
	}

	private static string TaskStateText(LogisticsTransferState state) => state switch
	{
		LogisticsTransferState.MovingToSource => "前往来源",
		LogisticsTransferState.Loading => "装载中",
		LogisticsTransferState.MovingToDestination => "运输途中",
		LogisticsTransferState.Unloading => "卸货中",
		LogisticsTransferState.Blocked => "受阻",
		LogisticsTransferState.Paused => "已暂停",
		LogisticsTransferState.Completed => "已完成",
		LogisticsTransferState.Cancelled => "已取消",
		LogisticsTransferState.CarrierLost => "运输载具损失",
		LogisticsTransferState.EndpointLost => "节点失效",
		_ => "未知状态"
	};

	private sealed record TransferManifestDraftLine(string MaterialId, int RequestedCount, string Label)
	{
		public override string ToString() => Label;
	}

	private static ComboBox UnitPicker(string name) => new()
	{
		Name = name,
		Dock = DockStyle.Fill,
		DropDownStyle = ComboBoxStyle.DropDownList,
		IntegralHeight = false,
		DropDownHeight = 360
	};

	private static ComboBox MaterialPicker(string name) => new()
	{
		Name = name,
		Dock = DockStyle.Fill,
		DropDownStyle = ComboBoxStyle.DropDownList,
		IntegralHeight = false,
		DropDownHeight = 360
	};

	private static NumericUpDown NumberPicker(string name, decimal minimum, decimal maximum, decimal increment) => new()
	{
		Name = name,
		Dock = DockStyle.Fill,
		Minimum = minimum,
		Maximum = maximum,
		Increment = increment,
		ThousandsSeparator = true,
		DecimalPlaces = 0
	};

	private static TextBox ReadOnlySummary(string name) => new()
	{
		Name = name,
		Dock = DockStyle.Fill,
		MinimumSize = new Size(250, 60),
		Multiline = true,
		ReadOnly = true,
		ScrollBars = ScrollBars.Vertical,
		BackColor = Color.FromArgb(18, 26, 38),
		ForeColor = Color.White,
		BorderStyle = BorderStyle.FixedSingle
	};

	private static Label StatusLabel(string name) => new()
	{
		Name = name,
		AutoSize = false,
		ForeColor = Color.FromArgb(190, 214, 241),
		BackColor = Color.FromArgb(18, 26, 38)
	};

	private static Label FieldLabel(string text) => new()
	{
		Text = text,
		Dock = DockStyle.Fill,
		TextAlign = ContentAlignment.MiddleLeft,
		AutoSize = false
	};

	private static Button ActionButton(string name, string text) => new()
	{
		Name = name,
		Text = text,
		AutoSize = true,
		MinimumSize = new Size(120, 30),
		BackColor = Color.FromArgb(48, 76, 110),
		ForeColor = Color.White,
		FlatStyle = FlatStyle.Flat
	};

	private static GroupBox Group(string name, string text) => new()
	{
		Name = name,
		Text = text,
		Dock = DockStyle.Fill,
		Padding = new Padding(12),
		ForeColor = Color.White,
		BackColor = Color.FromArgb(31, 43, 60)
	};

	private static TableLayoutPanel VerticalLayout(string name, float middleRowHeight = 190)
	{
		TableLayoutPanel layout = new()
		{
			Name = name,
			Dock = DockStyle.Fill,
			Padding = new Padding(12),
			ColumnCount = 1,
			RowCount = 3,
			BackColor = Color.FromArgb(25, 34, 48)
		};
		layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
		layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
		layout.RowStyles.Add(new RowStyle(SizeType.Absolute, middleRowHeight));
		layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
		return layout;
	}

	private static TableLayoutPanel Grid(string name, int rows, int columns)
	{
		TableLayoutPanel layout = new()
		{
			Name = name,
			Dock = DockStyle.Fill,
			Padding = new Padding(6),
			RowCount = rows,
			ColumnCount = columns,
			BackColor = Color.FromArgb(31, 43, 60)
		};
		float[] widths = columns switch
		{
			3 => [20, 55, 25],
			4 => [18, 32, 18, 32],
			_ => Enumerable.Repeat(100.0f / columns, columns).ToArray()
		};
		for (int column = 0; column < columns; column++)
		{
			layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, widths[column]));
		}
		for (int row = 0; row < rows; row++)
		{
			layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f / rows));
		}
		return layout;
	}

	private static void AddCell(TableLayoutPanel layout, int row, int column, Control control, int columnSpan = 1)
	{
		layout.Controls.Add(control, column, row);
		if (columnSpan > 1)
		{
			layout.SetColumnSpan(control, columnSpan);
		}
	}
}
