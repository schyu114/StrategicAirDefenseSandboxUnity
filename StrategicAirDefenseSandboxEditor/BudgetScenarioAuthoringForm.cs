using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed record BudgetScenarioReinforcementTriggerOption(
	BudgetScenarioReinforcementTriggerKind Kind, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioAiTaskKindOption(UnitMissionTaskKind Kind, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioIncomeFactionOption(Faction Faction, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioDifficultyOption(BudgetScenarioDifficulty Value)
{
	public override string ToString() => Value.ToDisplayName();
}

internal enum BudgetScenarioDraftExitChoice
{
	SaveRecoveryAndContinue,
	DiscardAndContinue,
	Cancel
}

internal sealed class BudgetScenarioAuthoringForm : Form
{
	private readonly SimulationContentCatalog _catalog;
	private readonly TextBox _scenarioRoot = new() { Dock = DockStyle.Fill };
	private readonly TextBox _mapRoot = new() { Dock = DockStyle.Fill };
	private readonly Button _browseScenarioRoot = new() { Text = "浏览…", AutoSize = true };
	private readonly Button _browseMapRoot = new() { Text = "地图目录…", AutoSize = true };
	private readonly Button _refreshMapLibrary = new() { Text = "刷新地图", AutoSize = true };
	private readonly Button _refresh = new() { Text = "刷新关卡", AutoSize = true };
	private readonly ComboBox _battlefieldMap = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _packages = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _starterType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
	private readonly TextBox _newScenarioId = new() { Width = 210, PlaceholderText = "scenario.my-defense" };
	private readonly TextBox _newScenarioName = new() { Width = 220, PlaceholderText = "我的防御关" };
	private readonly Button _createFromStarter = new() { Text = "从预设新建", AutoSize = true };
	private readonly Button _saveAsCopy = new() { Text = "另存为新副本", AutoSize = true, Enabled = false };
	private readonly TextBox _publishVersion = new() { Width = 90, Text = "1.0.0" };
	private readonly Button _publish = new() { Text = "发布为新版本", AutoSize = true, Enabled = false };
	private readonly Button _undoDocument = new() { Text = "撤销", AutoSize = true, Enabled = false };
	private readonly Button _redoDocument = new() { Text = "重做", AutoSize = true, Enabled = false };
	private readonly Button _saveRecoveryDraft = new() { Text = "保存草稿", AutoSize = true, Enabled = false };
	private readonly Button _restoreRecoveryDraft = new() { Text = "恢复草稿…", AutoSize = true };
	private readonly Label _recoveryScopeNotice = new()
	{
		AutoSize = true,
		Padding = new Padding(8, 6, 0, 0),
		Text = "恢复点仅含已应用的 Core 草稿"
	};
	private readonly Label _draftState = new() { AutoSize = true, Padding = new Padding(8, 6, 0, 0), Text = "未打开关卡" };
	private readonly DataGridView _taskGrid = CreateTaskGrid();
	private readonly TextBox _taskId = new() { Dock = DockStyle.Fill, PlaceholderText = "ai.approach" };
	private readonly ComboBox _actor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _taskKind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _waypointX = CreateCoordinateControl();
	private readonly NumericUpDown _waypointY = CreateCoordinateControl();
	private readonly NumericUpDown _secondaryWaypointX = CreateCoordinateControl();
	private readonly NumericUpDown _secondaryWaypointY = CreateCoordinateControl();
	private readonly NumericUpDown _patrolRadius = CreatePatrolRadiusControl();
	private readonly TextBox _routeWaypoints = CreateRouteWaypointEditor();
	private readonly Button _applyTask = new() { Text = "添加 / 更新航路任务", AutoSize = true, Enabled = false };
	private readonly Button _removeTask = new() { Text = "删除所选任务", AutoSize = true, Enabled = false };
	private readonly DataGridView _reinforcementGrid = CreateReinforcementGrid();
	private readonly TextBox _reinforcementId = new() { Dock = DockStyle.Fill, PlaceholderText = "event.enemy-wave-1" };
	private readonly ComboBox _reinforcementAction = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ListBox _reinforcementActions = new() { Dock = DockStyle.Fill, Height = 108, IntegralHeight = false };
	private readonly Button _newReinforcementAction = new() { Text = "新增事件动作", AutoSize = true };
	private readonly Button _removeReinforcementAction = new() { Text = "删除所选动作", AutoSize = true, Enabled = false };
	private readonly ComboBox _reinforcementAirport = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _reinforcementAircraft = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _reinforcementAiActor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _reinforcementObjective = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _reinforcementIncomeFaction = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _reinforcementIncomeAmount = new()
	{
		Dock = DockStyle.Fill,
		Minimum = 1,
		Maximum = BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd,
		DecimalPlaces = 0,
		Value = 5_000_000,
		ThousandsSeparator = true
	};
	private readonly TextBox _reinforcementTaskId = new() { Dock = DockStyle.Fill, PlaceholderText = "ai.event.approach" };
	private readonly ComboBox _reinforcementTaskKind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _reinforcementWaypointX = CreateCoordinateControl();
	private readonly NumericUpDown _reinforcementWaypointY = CreateCoordinateControl();
	private readonly NumericUpDown _reinforcementSecondaryWaypointX = CreateCoordinateControl();
	private readonly NumericUpDown _reinforcementSecondaryWaypointY = CreateCoordinateControl();
	private readonly NumericUpDown _reinforcementPatrolRadius = CreatePatrolRadiusControl();
	private readonly TextBox _reinforcementRouteWaypoints = CreateRouteWaypointEditor();
	private readonly ComboBox _reinforcementTrigger = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _reinforcementTriggerAsset = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _reinforcementTriggerTask = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _reinforcementTriggerEvent = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _reinforcementTime = CreateSimulationTimeControl();
	private readonly NumericUpDown _reinforcementMaximumOccurrences = new()
	{
		Dock = DockStyle.Fill,
		Minimum = 1,
		Maximum = BudgetMatchScenarioFactory.MaximumScenarioReinforcementOccurrences,
		Value = 1
	};
	private readonly NumericUpDown _reinforcementRepeatInterval = new()
	{
		Dock = DockStyle.Fill,
		DecimalPlaces = 1,
		Increment = 1,
		Minimum = 0,
		Maximum = (decimal)BudgetMatchScenarioFactory.MaximumScenarioReinforcementRepeatIntervalSeconds,
		Value = 0
	};
	private readonly ComboBox _reinforcementCancelAsset = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly CheckBox _reinforcementContinueAfterFailure = new()
	{
		Text = "执行失败后仍按间隔继续尝试（次数仍受上限约束）",
		AutoSize = true
	};
	private readonly Button _applyReinforcement = new() { Text = "应用事件并添加 / 更新动作", AutoSize = true, Enabled = false };
	private readonly Button _removeReinforcement = new() { Text = "删除所选事件", AutoSize = true, Enabled = false };
	private readonly DataGridView _assetGrid = CreateAssetGrid();
	private readonly BudgetScenarioPlacementCanvas _assetCanvas;
	private readonly Button _applyAssetMapPosition = new() { Text = "应用地图坐标", AutoSize = true, Enabled = false };
	private readonly CheckBox _editTaskWaypointOnMap = new() { Text = "地图点选编辑 AI 航点", AutoSize = true };
	private readonly CheckBox _editEventTaskWaypointOnMap = new() { Text = "地图点选编辑事件 AI 航点", AutoSize = true };
	private readonly CheckBox _selectObjectiveTargetOnMap = new() { Text = "地图选择所选胜负目标", AutoSize = true };
	private readonly NumericUpDown _mapTaskWaypointIndex = new() { Minimum = 1, Maximum = UnitMissionTaskRoute.MaximumWaypointCount, Value = 1, Width = 58, Enabled = false };
	private readonly TextBox _assetPlacementPreview = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Height = 150 };
	private readonly NumericUpDown _assetCopyOffsetX = CreateCopyOffsetControl();
	private readonly NumericUpDown _assetCopyOffsetY = CreateCopyOffsetControl();
	private readonly Button _copyAssetGroup = new() { Text = "复制所选为新阵地组", AutoSize = true, Enabled = false };
	private BudgetScenarioPlacementPreview? _initialAssetPlacementPreview;
	private readonly TextBox _assetRequestId = new() { Dock = DockStyle.Fill, PlaceholderText = "asset.blue-radar-1" };
	private readonly ComboBox _assetKind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _assetDefinition = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _assetFaction = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _assetCommandRoot = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _assetPowerSource = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _assetX = CreateCoordinateControl();
	private readonly NumericUpDown _assetY = CreateCoordinateControl();
	private readonly TextBox _assetLoadout = new() { Dock = DockStyle.Fill, Multiline = true, Height = 72, ScrollBars = ScrollBars.Vertical, PlaceholderText = "留空使用型号默认挂载；否则 weaponId=数量;weaponId=数量" };
	private readonly TextBox _assetInitialHealthPercent = new() { Dock = DockStyle.Fill, PlaceholderText = "留空为100%；范围 (0,100]%" };
	private readonly ComboBox _assetInitialRadarEmission = CreateInitialSensorStateChoice();
	private readonly ComboBox _assetInitialEsm = CreateInitialSensorStateChoice();
	private readonly ComboBox _assetInitialAutoControl = CreateInitialAutoControlChoice();
	private readonly TextBox _assetInitialHeading = new() { Dock = DockStyle.Fill, PlaceholderText = "留空使用Core初始航向；0–<360°" };
	private readonly TextBox _assetInitialAltitude = new() { Dock = DockStyle.Fill, PlaceholderText = "留空使用型号默认值；km" };
	private readonly TextBox _assetInitialTrueAirspeed = new() { Dock = DockStyle.Fill, PlaceholderText = "留空使用型号默认值；km/h" };
	private readonly TextBox _assetInitialFuelMass = new() { Dock = DockStyle.Fill, PlaceholderText = "留空使用型号默认值；kg" };
	private readonly Button _applyAsset = new() { Text = "添加 / 更新初始资产", AutoSize = true, Enabled = false };
	private readonly Button _removeAsset = new() { Text = "删除所选资产", AutoSize = true, Enabled = false };
	private readonly DataGridView _objectiveGrid = CreateObjectiveGrid();
	private readonly DataGridView _validationGrid = CreateValidationIssueGrid();
	private readonly Button _validateDraft = new() { Text = "立即校验", AutoSize = true, Enabled = false };
	private readonly Button _testDraft = new() { Text = "验证并试运行", AutoSize = true, Enabled = false };
	private readonly Label _validationSummary = new() { AutoSize = true, Text = "打开关卡后显示 Core 校验结果。" };
	private readonly TabControl _scenarioDataTabs = new() { Dock = DockStyle.Fill };
	private readonly TabControl _editorTabs = new() { Dock = DockStyle.Fill };
	private readonly TextBox _objectiveId = new() { Dock = DockStyle.Fill, PlaceholderText = "goal.attacker.destroy-hq" };
	private readonly ComboBox _objectiveVictoryFaction = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _objectiveMode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _objectiveKind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _objectiveAsset = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _objectiveTargetFaction = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _objectiveTime = CreateSimulationTimeControl();
	private readonly Button _applyObjective = new() { Text = "暂存目标条件", AutoSize = true, Enabled = false };
	private readonly Button _removeObjective = new() { Text = "删除所选条件", AutoSize = true, Enabled = false };
	private readonly Button _applyObjectiveSets = new() { Text = "应用双方胜负目标", AutoSize = true, Enabled = false };
	private readonly TextBox _briefing = new() { Dock = DockStyle.Fill, Multiline = true, Height = 72, ScrollBars = ScrollBars.Vertical };
	private readonly TextBox _playerObjectiveText = new() { Dock = DockStyle.Fill, Multiline = true, Height = 72, ScrollBars = ScrollBars.Vertical };
	private readonly ComboBox _playerFaction = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _recommendedDifficulty = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _defenderBudget = CreateBudgetControl();
	private readonly NumericUpDown _attackerBudget = CreateBudgetControl();
	private readonly NumericUpDown _preparationPurchaseRefundPercent = CreatePercentControl();
	private readonly CheckedListBox _allowedUnits = new() { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false, Height = 180 };
	private readonly DataGridView _deploymentZones = CreateDeploymentZoneGrid();
	private readonly Button _applyScenarioRules = new() { Text = "应用关卡规则", AutoSize = true, Enabled = false };
	private readonly Button _editTechnologyTree = new() { Text = "编辑科技树与双方1980开局…", AutoSize = true, Enabled = false };
	private readonly Label _technologyTreeSummary = new()
	{
		AutoSize = true,
		MaximumSize = new Size(340, 0),
		Text = "打开科技树关卡后显示 Core 规则摘要。"
	};
	private readonly Label _scenarioInfo = new() { AutoSize = true, Text = "打开关卡包或从攻/守预设创建副本。" };
	private readonly Label _status = new() { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(4), Text = "选择游戏使用的 scenarios 目录。" };
	private readonly ToolTip _toolTip = new();
	private readonly System.Windows.Forms.Timer _recoveryTimer = new() { Interval = 30_000 };

	private TerrainMapLibrary? _mapLibrary;
	private BudgetScenarioAuthoringSession? _session;
	private BudgetScenarioAuthoringSession? _lastValidatedSession;
	private BudgetScenarioValidationReport? _validationReport;
	private int _lastValidatedRevision = -1;
	private string? _selectedTaskId;
	private string? _selectedReinforcementId;
	private int _selectedReinforcementActionIndex = -1;
	private string? _selectedAssetRequestId;
	private string? _selectedObjectiveId;
	private readonly Dictionary<Faction, List<BudgetScenarioObjective>> _objectiveDraft = new();
	private readonly Dictionary<Faction, BudgetScenarioObjectiveCompletionMode> _objectiveModes = new();
	private const int BackgroundRecoverySaveHistoryThresholdBytes = 1024 * 1024;
	private bool _loading;
	private bool _dirty;
	private bool _suppressPackageSelection;
	private bool _recoveryResourcesDisposed;
	private BudgetScenarioDraftExitChoice? _draftExitChoiceOverrideForSelfTest;
	private readonly BudgetScenarioDraftRecoveryStore _recoveryStore;
	private BudgetScenarioAuthoringSession? _recoveryScheduledSession;
	private int _recoveryScheduledRevision = -1;

	public BudgetScenarioAuthoringForm(SimulationContentCatalog? catalog = null,
		BudgetScenarioDraftRecoveryStore? recoveryStore = null)
	{
		_catalog = catalog ?? SimulationContentCatalog.BuiltIn;
		_assetCanvas = new BudgetScenarioPlacementCanvas(_catalog);
		string localLow = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
			"AppData", "LocalLow", "DefaultCompany", "StrategicAirDefenseSandboxUnity");
		_recoveryStore = recoveryStore ?? new BudgetScenarioDraftRecoveryStore(
			Path.Combine(localLow, "ScenarioDraftRecovery"));
		Text = "战略防空沙盒 — 关卡与 AI 任务作者工具";
		StartPosition = FormStartPosition.CenterParent;
		KeyPreview = true;
		MinimumSize = new Size(980, 680);
		Size = new Size(1280, 820);
		Font = new Font("Segoe UI", 9F);
		_scenarioRoot.Text = Path.Combine(localLow, "scenarios");
		_mapRoot.Text = Path.Combine(localLow, "maps");
		BuildLayout();
		WireEvents();
		PopulateStarterChoices();
		PopulateAuthoringChoices();
		UpdateTaskControls();
		RefreshMapLibrary();
	}

	private void BuildLayout()
	{
		var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(10) };
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		Controls.Add(root);

		var header = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 4, RowCount = 6, AutoSize = true, Padding = new Padding(0, 0, 0, 8) };
		header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		AddHeaderRow(header, 0, "游戏关卡目录", _scenarioRoot, _browseScenarioRoot, _refresh);
		AddHeaderRow(header, 1, "用户地图目录", _mapRoot, _browseMapRoot, _refreshMapLibrary);
		header.Controls.Add(new Label { Text = "关卡地图", AutoSize = true, Padding = new Padding(0, 6, 8, 0) }, 0, 2);
		header.Controls.Add(_battlefieldMap, 1, 2);
		header.SetColumnSpan(_battlefieldMap, 3);
		header.Controls.Add(new Label { Text = "已校验关卡版本", AutoSize = true, Padding = new Padding(0, 6, 8, 0) }, 0, 3);
		header.Controls.Add(_packages, 1, 3);
		header.SetColumnSpan(_packages, 3);
		var starterRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
		starterRow.Controls.Add(new Label { Text = "新建副本", AutoSize = true, Padding = new Padding(0, 6, 4, 0) });
		starterRow.Controls.Add(_starterType);
		starterRow.Controls.Add(_newScenarioId);
		starterRow.Controls.Add(_newScenarioName);
		starterRow.Controls.Add(_createFromStarter);
		starterRow.Controls.Add(_saveAsCopy);
		starterRow.Controls.Add(new Label { Text = "发布版本", AutoSize = true, Padding = new Padding(8, 6, 0, 0) });
		starterRow.Controls.Add(_publishVersion);
		starterRow.Controls.Add(_publish);
		header.Controls.Add(starterRow, 0, 4);
		header.SetColumnSpan(starterRow, 4);
		var historyRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
		historyRow.Controls.Add(_undoDocument);
		historyRow.Controls.Add(_redoDocument);
		historyRow.Controls.Add(_saveRecoveryDraft);
		historyRow.Controls.Add(_restoreRecoveryDraft);
		historyRow.Controls.Add(_recoveryScopeNotice);
		historyRow.Controls.Add(_draftState);
		header.Controls.Add(historyRow, 0, 5);
		header.SetColumnSpan(historyRow, 4);
		root.Controls.Add(header, 0, 0);

		var split = new SplitContainer
		{
			Dock = DockStyle.Fill,
			Orientation = Orientation.Vertical,
			SplitterDistance = 760,
			FixedPanel = FixedPanel.Panel2
		};
		root.Controls.Add(split, 0, 1);
		TabControl scenarioDataTabs = _scenarioDataTabs;
		var taskTab = new TabPage("初始 AI 航路");
		taskTab.Controls.Add(_taskGrid);
		var reinforcementTab = new TabPage("场景事件");
		reinforcementTab.Controls.Add(_reinforcementGrid);
		var assetTab = new TabPage("初始资产");
		var assetSceneLayout = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 2,
			Padding = new Padding(4)
		};
		assetSceneLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		assetSceneLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		assetSceneLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		var assetSceneHeader = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
		assetSceneHeader.Controls.Add(new Label
		{
			AutoSize = true,
			Padding = new Padding(0, 6, 0, 0),
			Text = "关卡地图：资产与初始/事件 AI 航路共用坐标；修改后应用到 Core 草稿。"
		});
		assetSceneHeader.Controls.Add(_applyAssetMapPosition);
		assetSceneHeader.Controls.Add(_editTaskWaypointOnMap);
		assetSceneHeader.Controls.Add(_editEventTaskWaypointOnMap);
		assetSceneHeader.Controls.Add(new Label { AutoSize = true, Padding = new Padding(0, 6, 0, 0), Text = "航点序号" });
		assetSceneHeader.Controls.Add(_mapTaskWaypointIndex);
		assetSceneHeader.Controls.Add(_selectObjectiveTargetOnMap);
		assetSceneLayout.Controls.Add(assetSceneHeader, 0, 0);
		var assetSceneSplit = new SplitContainer
		{
			Dock = DockStyle.Fill,
			Orientation = Orientation.Horizontal,
			SplitterDistance = 285,
			Panel1MinSize = 110,
			Panel2MinSize = 135
		};
		assetSceneSplit.Panel1.Controls.Add(_assetGrid);
		assetSceneSplit.Panel2.Controls.Add(_assetCanvas);
		assetSceneLayout.Controls.Add(assetSceneSplit, 0, 1);
		assetTab.Controls.Add(assetSceneLayout);
		var objectiveTab = new TabPage("胜负目标");
		objectiveTab.Controls.Add(_objectiveGrid);
		var validationTab = new TabPage("校验问题");
		var validationPanel = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 3,
			Padding = new Padding(8)
		};
		validationPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		validationPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		validationPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		validationPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		var validationHeader = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
		validationHeader.Controls.Add(_validateDraft);
		validationHeader.Controls.Add(_testDraft);
		validationHeader.Controls.Add(new Label
		{
			AutoSize = true,
			Padding = new Padding(8, 6, 0, 0),
			Text = "试运行需通过发布级 Core 校验；测试阵营取自“关卡规则”的玩家阵营设置。运行世界与草稿、撤销历史隔离。双击问题行定位对象。"
		});
		validationPanel.Controls.Add(validationHeader, 0, 0);
		validationPanel.Controls.Add(_validationSummary, 0, 1);
		validationPanel.Controls.Add(_validationGrid, 0, 2);
		validationTab.Controls.Add(validationPanel);
		scenarioDataTabs.TabPages.Add(taskTab);
		scenarioDataTabs.TabPages.Add(reinforcementTab);
		scenarioDataTabs.TabPages.Add(assetTab);
		scenarioDataTabs.TabPages.Add(objectiveTab);
		scenarioDataTabs.TabPages.Add(validationTab);
		split.Panel1.Controls.Add(scenarioDataTabs);
		var editor = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1, Padding = new Padding(10) };
		editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		editor.Controls.Add(_scenarioInfo, 0, 0);
		editor.Controls.Add(new Label { Text = "稳定任务 ID", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 1);
		editor.Controls.Add(_taskId, 0, 2);
		editor.Controls.Add(new Label { Text = "敌方可机动初始单位", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 3);
		editor.Controls.Add(_actor, 0, 4);
		editor.Controls.Add(new Label { Text = "任务类型", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 5);
		editor.Controls.Add(_taskKind, 0, 6);
		editor.Controls.Add(new Label { Text = "航点 / 区域中心 X（km）", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 7);
		editor.Controls.Add(_waypointX, 0, 8);
		editor.Controls.Add(new Label { Text = "航点 / 区域中心 Y（km）", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 9);
		editor.Controls.Add(_waypointY, 0, 10);
		editor.Controls.Add(new Label { Text = "巡逻航点 2 X（km）", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 11);
		editor.Controls.Add(_secondaryWaypointX, 0, 12);
		editor.Controls.Add(new Label { Text = "巡逻航点 2 Y（km）", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 13);
		editor.Controls.Add(_secondaryWaypointY, 0, 14);
		editor.Controls.Add(new Label { Text = "区域巡逻半径（km）", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 15);
		editor.Controls.Add(_patrolRadius, 0, 16);
		editor.Controls.Add(new Label { Text = "有序航路队列（每行 X,Y km；2–32 点，间隔 >0.5 km）", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 17);
		editor.Controls.Add(_routeWaypoints, 0, 18);
		editor.Controls.Add(_applyTask, 0, 19);
		editor.Controls.Add(_removeTask, 0, 20);
		var reinforcementEditor = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1, Padding = new Padding(10) };
		reinforcementEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		reinforcementEditor.Controls.Add(new Label
		{
			Text = "配置 Core 可执行的条件事件：付费空中增援、向任一阵营发放有上限的关卡收入、给现有 AI 单位分配航路/巡逻任务，或完成 AI 方事件目标。触发条件支持仿真时刻、资产摧毁、AI 航路任务完成和前序事件成功；交易进入统一账本并随状态保存。",
			AutoSize = true,
			MaximumSize = new Size(340, 0)
		}, 0, 0);
		reinforcementEditor.Controls.Add(new Label { Text = "稳定事件 ID", AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, 1);
		reinforcementEditor.Controls.Add(_reinforcementId, 0, 2);
		AddEditorField(reinforcementEditor, "Core 执行动作", _reinforcementAction);
		AddEditorField(reinforcementEditor, "动作顺序（失败时停止；已成功动作保留）", _reinforcementActions);
		var eventActionButtons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
		eventActionButtons.Controls.Add(_newReinforcementAction);
		eventActionButtons.Controls.Add(_removeReinforcementAction);
		reinforcementEditor.Controls.Add(eventActionButtons, 0, reinforcementEditor.RowCount++);
		AddEditorField(reinforcementEditor, "触发条件", _reinforcementTrigger);
		AddEditorField(reinforcementEditor, "仿真触发时间（秒）", _reinforcementTime);
		AddEditorField(reinforcementEditor, "触发资产被摧毁", _reinforcementTriggerAsset);
		AddEditorField(reinforcementEditor, "已完成 AI 航路任务", _reinforcementTriggerTask);
		AddEditorField(reinforcementEditor, "前置成功事件", _reinforcementTriggerEvent);
		AddEditorField(reinforcementEditor, "最多执行次数（1–8）", _reinforcementMaximumOccurrences);
		AddEditorField(reinforcementEditor, "重复间隔（仿真秒，≥1）", _reinforcementRepeatInterval);
		AddEditorField(reinforcementEditor, "摧毁此资产时取消剩余事件", _reinforcementCancelAsset);
		reinforcementEditor.Controls.Add(_reinforcementContinueAfterFailure, 0, reinforcementEditor.RowCount++);
		AddEditorField(reinforcementEditor, "AI 方初始授予机场", _reinforcementAirport);
		AddEditorField(reinforcementEditor, "许可目录内飞机 / 直升机", _reinforcementAircraft);
		AddEditorField(reinforcementEditor, "AI 方单位（触发后改派现有任务）", _reinforcementAiActor);
		AddEditorField(reinforcementEditor, "AI 方事件触发目标", _reinforcementObjective);
		AddEditorField(reinforcementEditor, "关卡收入收款阵营", _reinforcementIncomeFaction);
		AddEditorField(reinforcementEditor, "关卡收入金额（USD）", _reinforcementIncomeAmount);
		AddEditorField(reinforcementEditor, "任务 ID", _reinforcementTaskId);
		AddEditorField(reinforcementEditor, "AI 任务类型", _reinforcementTaskKind);
		AddEditorField(reinforcementEditor, "航点 / 区域中心 X（km）", _reinforcementWaypointX);
		AddEditorField(reinforcementEditor, "航点 / 区域中心 Y（km）", _reinforcementWaypointY);
		AddEditorField(reinforcementEditor, "第二航点 X（km，仅巡逻）", _reinforcementSecondaryWaypointX);
		AddEditorField(reinforcementEditor, "第二航点 Y（km，仅巡逻）", _reinforcementSecondaryWaypointY);
		AddEditorField(reinforcementEditor, "区域巡逻半径（km）", _reinforcementPatrolRadius);
		AddEditorField(reinforcementEditor, "有序航路队列（每行 X,Y km；2–32 点，间隔 >0.5 km）", _reinforcementRouteWaypoints);
		reinforcementEditor.Controls.Add(_applyReinforcement, 0, reinforcementEditor.RowCount++);
		reinforcementEditor.Controls.Add(_removeReinforcement, 0, reinforcementEditor.RowCount++);
		TabControl editorTabs = _editorTabs;
		var taskEditorTab = new TabPage("初始任务");
		taskEditorTab.Controls.Add(editor);
		var reinforcementEditorTab = new TabPage("事件条件与动作");
		reinforcementEditorTab.Controls.Add(reinforcementEditor);
		var assetEditor = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1, RowCount = 1, Padding = new Padding(10) };
		assetEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		assetEditor.Controls.Add(new Label
		{
			Text = "每项资产由稳定请求 ID、Core 单位/编组目录、阵营、坐标、初始挂载与状态组成。可多选资产并按统一坐标偏移复制为新阵地组；关系只在所选组内重绑，外部关系会清空并在预览中报告。指挥关联与直接供电是独立关系，均由正式 Core 规则验证。",
			AutoSize = true,
			MaximumSize = new Size(340, 0)
		}, 0, 0);
		AddEditorField(assetEditor, "部署预览（Core 组成、价值、关系和补给需求）", _assetPlacementPreview);
		var assetCopyControls = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
		assetCopyControls.Controls.Add(new Label { Text = "复制偏移 X / Y（km）", AutoSize = true, Padding = new Padding(0, 6, 4, 0) });
		_assetCopyOffsetX.Width = 70;
		_assetCopyOffsetY.Width = 70;
		assetCopyControls.Controls.Add(_assetCopyOffsetX);
		assetCopyControls.Controls.Add(_assetCopyOffsetY);
		assetCopyControls.Controls.Add(_copyAssetGroup);
		assetEditor.Controls.Add(assetCopyControls, 0, assetEditor.RowCount++);
		AddEditorField(assetEditor, "稳定请求 ID", _assetRequestId);
		AddEditorField(assetEditor, "资产类型", _assetKind);
		AddEditorField(assetEditor, "单位 / 防空编组", _assetDefinition);
		AddEditorField(assetEditor, "所属阵营", _assetFaction);
		AddEditorField(assetEditor, "明确指挥根（可选）", _assetCommandRoot);
		AddEditorField(assetEditor, "直接电源（必需负载需指定）", _assetPowerSource);
		AddEditorField(assetEditor, "地图 X（km）", _assetX);
		AddEditorField(assetEditor, "地图 Y（km）", _assetY);
		AddEditorField(assetEditor, "挂载（weaponId=数量，以分号分隔）", _assetLoadout);
		AddEditorField(assetEditor, "初始完整度（%，大于0至100）", _assetInitialHealthPercent);
		AddEditorField(assetEditor, "初始控制模式", _assetInitialAutoControl);
		AddEditorField(assetEditor, "初始主动雷达发射", _assetInitialRadarEmission);
		AddEditorField(assetEditor, "初始 ESM 接收", _assetInitialEsm);
		AddEditorField(assetEditor, "初始航向（所有单位；度，0–<360）", _assetInitialHeading);
		AddEditorField(assetEditor, "初始高度（km）", _assetInitialAltitude);
		AddEditorField(assetEditor, "初始真空速（km/h）", _assetInitialTrueAirspeed);
		AddEditorField(assetEditor, "初始燃油质量（kg）", _assetInitialFuelMass);
		assetEditor.Controls.Add(_applyAsset, 0, assetEditor.RowCount++);
		assetEditor.Controls.Add(_removeAsset, 0, assetEditor.RowCount++);
		var objectiveEditor = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1, RowCount = 1, Padding = new Padding(10) };
		objectiveEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		objectiveEditor.Controls.Add(new Label
		{
			Text = "目标草稿先按阵营分别暂存；Core 校验两方目标组、稳定资产引用和胜负条件。事件目标必须在发布前绑定同阵营的已注册事件；目标列表不向 AI/传感器泄露坐标。",
			AutoSize = true,
			MaximumSize = new Size(340, 0)
		}, 0, 0);
		AddEditorField(objectiveEditor, "胜利阵营", _objectiveVictoryFaction);
		AddEditorField(objectiveEditor, "条件关系（All / Any）", _objectiveMode);
		AddEditorField(objectiveEditor, "条件 ID", _objectiveId);
		AddEditorField(objectiveEditor, "目标类型", _objectiveKind);
		AddEditorField(objectiveEditor, "稳定初始资产", _objectiveAsset);
		AddEditorField(objectiveEditor, "被歼灭阵营", _objectiveTargetFaction);
		AddEditorField(objectiveEditor, "坚守时长（仿真秒）", _objectiveTime);
		objectiveEditor.Controls.Add(_applyObjective, 0, objectiveEditor.RowCount++);
		objectiveEditor.Controls.Add(_removeObjective, 0, objectiveEditor.RowCount++);
		objectiveEditor.Controls.Add(_applyObjectiveSets, 0, objectiveEditor.RowCount++);
		var rulesEditor = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1, RowCount = 1, Padding = new Padding(10) };
		rulesEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		rulesEditor.Controls.Add(new Label { Text = "关卡说明（最多 1000 字）", AutoSize = true }, 0, rulesEditor.RowCount++);
		rulesEditor.Controls.Add(_briefing, 0, rulesEditor.RowCount++);
		rulesEditor.Controls.Add(new Label { Text = "玩家目标文案（最多 1000 字）", AutoSize = true }, 0, rulesEditor.RowCount++);
		rulesEditor.Controls.Add(_playerObjectiveText, 0, rulesEditor.RowCount++);
		AddEditorField(rulesEditor, "玩家阵营", _playerFaction);
		AddEditorField(rulesEditor, "推荐难度（作者标注）", _recommendedDifficulty);
		AddEditorField(rulesEditor, "防守方初始资金（USD）", _defenderBudget);
		AddEditorField(rulesEditor, "进攻方初始资金（USD）", _attackerBudget);
		AddEditorField(rulesEditor, "战前未使用购买取消退款（%）", _preparationPurchaseRefundPercent);
		rulesEditor.Controls.Add(new Label { Text = "允许采购的单位型号（至少一个）", AutoSize = true }, 0, rulesEditor.RowCount++);
		rulesEditor.Controls.Add(_allowedUnits, 0, rulesEditor.RowCount++);
		rulesEditor.Controls.Add(new Label { Text = "双方部署区（坐标单位 km；必须覆盖地图内有效区域）", AutoSize = true }, 0, rulesEditor.RowCount++);
		rulesEditor.Controls.Add(_deploymentZones, 0, rulesEditor.RowCount++);
		rulesEditor.Controls.Add(_applyScenarioRules, 0, rulesEditor.RowCount++);
		editorTabs.TabPages.Add(taskEditorTab);
		editorTabs.TabPages.Add(reinforcementEditorTab);
		var assetEditorTab = new TabPage("初始资产");
		assetEditorTab.Controls.Add(assetEditor);
		editorTabs.TabPages.Add(assetEditorTab);
		var objectiveEditorTab = new TabPage("胜负目标");
		objectiveEditorTab.Controls.Add(objectiveEditor);
		editorTabs.TabPages.Add(objectiveEditorTab);
		var rulesEditorTab = new TabPage("关卡规则");
		rulesEditorTab.Controls.Add(rulesEditor);
		editorTabs.TabPages.Add(rulesEditorTab);
		var technologyTreeEditor = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			AutoScroll = true,
			ColumnCount = 1,
			RowCount = 3,
			Padding = new Padding(10)
		};
		technologyTreeEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		technologyTreeEditor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		technologyTreeEditor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		technologyTreeEditor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		technologyTreeEditor.Controls.Add(new Label
		{
			AutoSize = true,
			MaximumSize = new Size(340, 0),
			Text = "通过稳定节点、单位和武器引用编辑同一版本化关卡文档。预算与采购目录仍在“关卡规则”，双方目标、机场和守备仍在现有目标/初始资产页；所有修改最终由 Core 场景工厂校验并随关卡新版本发布。"
		}, 0, 0);
		technologyTreeEditor.Controls.Add(_technologyTreeSummary, 0, 1);
		technologyTreeEditor.Controls.Add(_editTechnologyTree, 0, 2);
		var technologyTreeEditorTab = new TabPage("科技树与1980开局");
		technologyTreeEditorTab.Controls.Add(technologyTreeEditor);
		editorTabs.TabPages.Add(technologyTreeEditorTab);
		split.Panel2.Controls.Add(editorTabs);
		root.Controls.Add(_status, 0, 2);
		_toolTip.SetToolTip(_actor, "稳定引用关卡内的 AI 方单单位请求 ID；不读取或暴露玩家实时目标情报。");
		_toolTip.SetToolTip(_taskKind, "单航点到达后结束任务；双点巡逻在两点间往返；区域巡逻由中心和半径生成四点闭环航路，仅适用于飞行中的飞机/直升机。");
		_toolTip.SetToolTip(_waypointX, "航点或巡逻区域中心坐标由 Core 按实际关卡尺寸和地图地形校验，单位为 km。");
		_toolTip.SetToolTip(_patrolRadius, "区域巡逻使用地图坐标系内的中心和半径，生成四个方位航点；半径须大于 0.5 km 且完整位于地图内。");
		_toolTip.SetToolTip(_secondaryWaypointX, "仅双点巡逻使用；两个端点必须在地图内且间隔大于 0.5 km，单位为 km。");
		_toolTip.SetToolTip(_routeWaypoints, "每行写一个 X,Y 坐标，按输入顺序执行；2–32 点、相邻航段须大于 0.5 km，最终点到达后任务完成。该距离避免飞机到达半径重叠而跳过航点；坐标由 Core 按地图范围校验。");
		_toolTip.SetToolTip(_reinforcementRouteWaypoints, "每行写一个 X,Y 坐标，按输入顺序执行；最终点到达后任务完成。Core 校验点数、地图边界和相邻航段必须大于 0.5 km，避免飞机到达半径重叠而跳过航点。");
		_toolTip.SetToolTip(_reinforcementTime, "只用于“仿真时刻”条件；固定步推进，不受显示帧率影响。事件每次执行时间会写入本局存档。");
		_toolTip.SetToolTip(_reinforcementTriggerAsset, "只引用稳定 ID 的初始授予资产；多单位资产在全部单位被摧毁后视为资产被摧毁，不向 AI 情报或地图显示真值目标。");
		_toolTip.SetToolTip(_reinforcementTriggerTask, "只列出绑定到稳定初始授予单位的单航点或有序航路任务；须与当前事件属于同一阵营，Core 只在该任务状态真正完成后触发。");
		_toolTip.SetToolTip(_reinforcementTriggerEvent, "引用同阵营的另一个稳定事件 ID。只有该事件至少有一次成功结果后，当前事件才会在下一固定仿真步启动；前置事件最终失败/取消且从未成功时，本事件记为前置失败并终止。循环依赖由 Core 拒绝。");
		_toolTip.SetToolTip(_reinforcementMaximumOccurrences, "每个事件最多执行 8 次；有限次数和关卡总量上限共同限制资源生成及每固定步执行量。");
		_toolTip.SetToolTip(_reinforcementRepeatInterval, "重复从上一次实际结果时刻起算，至少 1 仿真秒；事件不会每帧重复执行。");
		_toolTip.SetToolTip(_recommendedDifficulty, "作者给出的关卡挑战度建议，仅用于选关展示；不会改变 AI、预算、传感器、物理或命中参数。请依据预置兵力、目标和资源条件评定。");
		_toolTip.SetToolTip(_reinforcementCancelAsset, "可在初始稳定资产被摧毁时终止剩余次数；同一固定步同时满足触发和取消时，取消优先。");
		_toolTip.SetToolTip(_preparationPurchaseRefundPercent,
			"仅适用于开战前且仿真时间未推进时，整单购买的所有单位均未受损、发射或使用的撤销。0% 禁止撤销；1–100% 按整数 USD 向下取整。战中出售/取消始终禁止；赠送、敌方和地图固定资产不退款。");
		_toolTip.SetToolTip(_reinforcementAirport, "只允许选择 AI 方明确授予的初始机场；入口失效时该次不扣费，可配置是否继续有限重试。");
		_toolTip.SetToolTip(_reinforcementAiActor, "航点/巡逻事件可引用已有初始任务的同阵营机动授予单位；触发时以新任务替换其当前 AI MissionTask。已被玩家接管、手动机动、运输或编队占用的单位会由 Core 拒绝改派。");
		_toolTip.SetToolTip(_reinforcementObjective, "目标动作只引用 AI 阵营的事件触发目标；目标完成状态由 Core 事件结算记录推导，并参与正式胜负结算。");
		_toolTip.SetToolTip(_assetLoadout, "空白表示该型号目录的默认挂载；格式 weaponId=数量;weaponId=数量。Core 会按兼容挂点和预算逐项校验。");
		_toolTip.SetToolTip(_battlefieldMap, "选择内置地图或本地地图包。用户地图按 ID、版本和SHA-256固定内容身份；地图尺寸、初始资产、航点和部署区由同一 Core 场景工厂校验。");
		_toolTip.SetToolTip(_recoveryScopeNotice, "保存与自动恢复只包含已通过Core校验并应用到关卡文档的修改。尚未点击“应用”的输入不会进入恢复点。");
		_toolTip.SetToolTip(_editTechnologyTree, "节点图、费用/时长、装备授权、双方初始1980研发状态及战后AI参数通过现有 Core 场景校验后，作为当前关卡文档的一次可撤销事务写入；不会直接修改已发布版本。");
	}

	private static void AddEditorField(TableLayoutPanel panel, string label, Control field)
	{
		panel.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 10, 0, 2) }, 0, panel.RowCount++);
		panel.Controls.Add(field, 0, panel.RowCount++);
	}

	private static void AddHeaderRow(TableLayoutPanel header, int row, string label, Control field,
		Control button, Control? trailing)
	{
		header.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 6, 8, 0) }, 0, row);
		header.Controls.Add(field, 1, row);
		header.Controls.Add(button, 2, row);
		if (trailing is not null)
			header.Controls.Add(trailing, 3, row);
	}

	private void WireEvents()
	{
		_browseScenarioRoot.Click += (_, _) => BrowseDirectory(_scenarioRoot, "选择游戏的 scenarios 关卡包目录");
		_browseMapRoot.Click += (_, _) => BrowseDirectory(_mapRoot, "选择游戏的 maps 用户地图目录");
		_refresh.Click += (_, _) => RefreshPackages();
		_refreshMapLibrary.Click += (_, _) => RefreshPackages();
		_battlefieldMap.SelectionChangeCommitted += (_, _) => ApplyBattlefieldSelection();
		_packages.SelectedIndexChanged += (_, _) => LoadSelectedPackage();
		_createFromStarter.Click += (_, _) => CreateFromStarter();
		_saveAsCopy.Click += (_, _) =>
		{
			if (!TrySaveAsCopy(_newScenarioId.Text, _newScenarioName.Text, out string reason))
				SetStatus("另存为未完成；当前文档和已发布包保持不变：" + reason, failed: true);
		};
		_publish.Click += (_, _) => Publish();
		_editTechnologyTree.Click += (_, _) => EditTechnologyTree();
		_testDraft.Click += (_, _) => ValidateAndTestDraft();
		_validateDraft.Click += (_, _) =>
		{
			RefreshValidationReport(force: true);
			UpdateHistoryControls();
		};
		_validationGrid.CellDoubleClick += (_, eventArgs) =>
		{
			if (eventArgs.RowIndex >= 0
				&& _validationGrid.Rows[eventArgs.RowIndex].Tag is BudgetScenarioValidationIssue issue)
				NavigateToValidationIssue(issue);
		};
		_undoDocument.Click += (_, _) => UndoDocumentEdit();
		_redoDocument.Click += (_, _) => RedoDocumentEdit();
		_saveRecoveryDraft.Click += (_, _) => SaveRecoveryDraft(automatic: false);
		_restoreRecoveryDraft.Click += (_, _) => OpenRecoveryDrafts();
		_recoveryTimer.Tick += (_, _) => SaveRecoveryDraft(automatic: true);
		KeyDown += HandleHistoryShortcut;
		_applyTask.Click += (_, _) => ApplyTask();
		_removeTask.Click += (_, _) => RemoveTask();
		_applyReinforcement.Click += (_, _) => ApplyReinforcement();
		_removeReinforcement.Click += (_, _) => RemoveReinforcement();
		_newReinforcementAction.Click += (_, _) => BeginNewReinforcementAction();
		_removeReinforcementAction.Click += (_, _) => RemoveReinforcementAction();
		_applyAsset.Click += (_, _) => ApplyInitialAsset();
		_removeAsset.Click += (_, _) => RemoveInitialAsset();
		_copyAssetGroup.Click += (_, _) => DuplicateSelectedInitialAssetGroup();
		_applyObjective.Click += (_, _) => StageObjective();
		_removeObjective.Click += (_, _) => RemoveObjective();
		_applyObjectiveSets.Click += (_, _) => ApplyObjectiveSets();
		_applyScenarioRules.Click += (_, _) => ApplyScenarioRules();
		_taskGrid.SelectionChanged += (_, _) => SelectTaskRow();
		_actor.SelectedIndexChanged += (_, _) => UpdateTaskControls();
		_taskKind.SelectedIndexChanged += (_, _) => UpdateTaskControls();
		_reinforcementGrid.SelectionChanged += (_, _) => SelectReinforcementRow();
		_reinforcementActions.SelectedIndexChanged += (_, _) => SelectReinforcementAction();
		_assetGrid.SelectionChanged += (_, _) => SelectAssetRow();
		_assetCanvas.AssetSelected += HandleMapAssetSelected;
		_assetCanvas.PositionPicked += HandleMapPositionPicked;
		_editTaskWaypointOnMap.CheckedChanged += (_, _) =>
		{
			if (_editTaskWaypointOnMap.Checked)
			{
				_editEventTaskWaypointOnMap.Checked = false;
				_selectObjectiveTargetOnMap.Checked = false;
			}
			UpdateMapTaskControls();
			RefreshInitialAssetCanvas();
		};
		_editEventTaskWaypointOnMap.CheckedChanged += (_, _) =>
		{
			if (_editEventTaskWaypointOnMap.Checked)
			{
				_editTaskWaypointOnMap.Checked = false;
				_selectObjectiveTargetOnMap.Checked = false;
			}
			UpdateMapTaskControls();
			RefreshInitialAssetCanvas();
		};
		_selectObjectiveTargetOnMap.CheckedChanged += (_, _) =>
		{
			if (_selectObjectiveTargetOnMap.Checked)
			{
				_editTaskWaypointOnMap.Checked = false;
				_editEventTaskWaypointOnMap.Checked = false;
			}
			UpdateMapTaskControls();
			RefreshInitialAssetCanvas();
		};
		_mapTaskWaypointIndex.ValueChanged += (_, _) => RefreshInitialAssetCanvas();
		_applyAssetMapPosition.Click += (_, _) => ApplySelectedAssetMapPosition();
		_assetX.ValueChanged += (_, _) => RefreshInitialAssetCanvas();
		_assetY.ValueChanged += (_, _) => RefreshInitialAssetCanvas();
		_waypointX.ValueChanged += (_, _) => RefreshInitialAssetCanvas();
		_waypointY.ValueChanged += (_, _) => RefreshInitialAssetCanvas();
		_secondaryWaypointX.ValueChanged += (_, _) => RefreshInitialAssetCanvas();
		_secondaryWaypointY.ValueChanged += (_, _) => RefreshInitialAssetCanvas();
		_objectiveGrid.SelectionChanged += (_, _) => SelectObjectiveRow();
		_reinforcementAirport.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementAction.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementIncomeFaction.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementIncomeAmount.ValueChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementAiActor.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementObjective.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementTrigger.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementTriggerAsset.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementTriggerTask.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementTriggerEvent.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementId.TextChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementMaximumOccurrences.ValueChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementRepeatInterval.ValueChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementCancelAsset.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementAircraft.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementTaskId.TextChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementTaskKind.SelectedIndexChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementWaypointX.ValueChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementWaypointY.ValueChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementSecondaryWaypointX.ValueChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementSecondaryWaypointY.ValueChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementPatrolRadius.ValueChanged += (_, _) => UpdateReinforcementControls();
		_reinforcementRouteWaypoints.TextChanged += (_, _) => UpdateReinforcementControls();
		_routeWaypoints.TextChanged += (_, _) => UpdateTaskControls();
		_assetKind.SelectedIndexChanged += (_, _) => UpdateAssetDefinitionOptions();
		_assetDefinition.SelectedIndexChanged += (_, _) => UpdateAssetControls();
		_assetFaction.SelectedIndexChanged += (_, _) => UpdateAssetControls();
		_objectiveVictoryFaction.SelectedIndexChanged += (_, _) => SelectObjectiveFaction();
		_objectiveMode.SelectedIndexChanged += (_, _) => StageObjectiveMode();
		_objectiveKind.SelectedIndexChanged += (_, _) => UpdateObjectiveInputs();
		FormClosing += (_, args) => HandleFormClosing(args);
		FormClosed += (_, _) => DisposeRecoveryResources();
	}

	private void HandleHistoryShortcut(object? sender, KeyEventArgs args)
	{
		if (!args.Control || args.Alt || args.Shift)
			return;
		Control? focused = FindFocusedControl(this);
		if (focused is TextBoxBase or ComboBox or NumericUpDown
			|| _taskGrid.IsCurrentCellInEditMode
			|| _assetGrid.IsCurrentCellInEditMode
			|| _objectiveGrid.IsCurrentCellInEditMode
			|| _deploymentZones.IsCurrentCellInEditMode
			|| _reinforcementGrid.IsCurrentCellInEditMode)
			return;
		if (args.KeyCode == Keys.Z)
		{
			UndoDocumentEdit();
			args.Handled = true;
			args.SuppressKeyPress = true;
		}
		else if (args.KeyCode == Keys.Y)
		{
			RedoDocumentEdit();
			args.Handled = true;
			args.SuppressKeyPress = true;
		}
	}

	private static Control? FindFocusedControl(Control parent)
	{
		foreach (Control child in parent.Controls)
			if (child.ContainsFocus)
				return FindFocusedControl(child) ?? child;
		return parent.ContainsFocus ? parent : null;
	}

	private void UndoDocumentEdit()
	{
		if (_session is null)
			return;
		if (!_session.TryUndo(out string reason))
		{
			SetStatus("撤销未应用；关卡草稿保持不变：" + reason, failed: true);
			return;
		}
		RefreshAfterHistoryChange("已撤销最近一次关卡文档事务；可继续重做。", failed: false);
	}

	private void RedoDocumentEdit()
	{
		if (_session is null)
			return;
		if (!_session.TryRedo(out string reason))
		{
			SetStatus("重做未应用；关卡草稿保持不变：" + reason, failed: true);
			return;
		}
		RefreshAfterHistoryChange("已重做关卡文档事务。", failed: false);
	}

	private void RefreshAfterHistoryChange(string status, bool failed)
	{
		if (_session is null)
			return;
		_dirty = _session.IsDirty;
		_selectedTaskId = null;
		_selectedReinforcementId = null;
		_selectedReinforcementActionIndex = -1;
		_selectedAssetRequestId = null;
		_selectedObjectiveId = null;
		LoadScenarioDataViews();
		PopulateBattlefieldChoices();
		if (!_session.IsDirty && !RemoveCurrentRecoveryDraft(out string recoveryReason))
			status += " 自动恢复草稿仍保留：" + recoveryReason;
		SetStatus(status, failed);
	}

	private bool SaveRecoveryDraft(bool automatic)
	{
		_recoveryTimer.Stop();
		if (_session is null)
		{
			SetStatus("没有打开的关卡草稿可保存。", failed: false);
			return false;
		}
		if (!_session.IsDirty)
		{
			SetStatus("当前关卡与来源版本一致，无需保存恢复草稿。", failed: false);
			return !automatic;
		}
		BudgetScenarioAuthoringSession session = _session;
		bool saved;
		string reason;
		if (RequiresRecoverySaveProgress(session))
		{
			using var cancellation = new CancellationTokenSource();
			using var dialog = new AuthoringSaveProgressDialog(cancellation, "保存关卡恢复草稿");
			IProgress<BudgetScenarioDraftSaveProgress> progress =
				new Progress<BudgetScenarioDraftSaveProgress>(item =>
					dialog.ReportProgress(DescribeRecoverySaveProgress(item), item.CompletedBytes, item.TotalBytes));
			Task<(bool Success, string Reason)> task = Task.Run(() =>
			{
				bool success = _recoveryStore.TrySave(session, progress, cancellation.Token, out string saveReason);
				return (success, saveReason);
			});
			dialog.Shown += async (_, _) =>
			{
				try
				{
					await task;
				}
				catch
				{
					// The caller observes the original exception after the modal progress window closes.
				}
				finally
				{
					dialog.CompleteOperation();
				}
			};
			dialog.ShowDialog(this);
			try
			{
				(saved, reason) = task.GetAwaiter().GetResult();
			}
			catch (Exception exception)
			{
				saved = false;
				reason = "后台保存关卡恢复草稿失败：" + exception.Message;
			}
		}
		else
		{
			saved = _recoveryStore.TrySave(session, out reason);
		}
		if (!saved)
		{
			if (automatic)
				_recoveryScheduledRevision = -1;
			SetStatus((automatic ? "自动恢复草稿未保存；" : "恢复草稿未保存；")
				+ "原关卡包与已有恢复点保持不变。" + reason, failed: true);
			return false;
		}
		SetStatus(automatic ? "关卡自动恢复草稿已保存；正式关卡包未改变。"
			: "关卡恢复草稿已保存；正式关卡包未改变。", failed: false);
		return true;
	}

	internal static bool RequiresRecoverySaveProgress(BudgetScenarioAuthoringSession session) =>
		session.EstimatedRecoveryHistoryBytes >= BackgroundRecoverySaveHistoryThresholdBytes;

	internal bool RecoverySaveUsesProgressForSelfTest => _session is not null
		&& RequiresRecoverySaveProgress(_session);

	private static string DescribeRecoverySaveProgress(BudgetScenarioDraftSaveProgress progress) => progress.Stage switch
	{
		BudgetScenarioDraftSaveStage.Snapshotting => "正在整理当前关卡与撤销历史",
		BudgetScenarioDraftSaveStage.SerializingPayload => "正在序列化关卡恢复数据",
		BudgetScenarioDraftSaveStage.HashingPayload => "正在校验恢复数据指纹",
		BudgetScenarioDraftSaveStage.SerializingEnvelope => "正在生成恢复草稿文件",
		BudgetScenarioDraftSaveStage.VerifyingExistingDraft => "正在校验已有恢复草稿",
		BudgetScenarioDraftSaveStage.HashingRecoveryFile => "正在计算恢复草稿文件指纹",
		BudgetScenarioDraftSaveStage.WritingStagingFile => "正在分块写入临时恢复文件",
		BudgetScenarioDraftSaveStage.Committing => "正在原子提交恢复草稿；提交开始后将完成保存",
		_ => "正在保存关卡恢复草稿"
	};

	private void OpenRecoveryDrafts()
	{
		using var dialog = new BudgetScenarioDraftRecoveryDialog(_recoveryStore, _session?.RecoveryDraftId);
		if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedDraft is not RecoveredBudgetScenarioDraft choice)
			return;
		if (!_recoveryStore.TryLoad(choice.DraftId, _scenarioRoot.Text, _catalog, _mapLibrary,
			out BudgetScenarioAuthoringSession? restored, out string reason) || restored is null)
		{
			SetStatus("恢复草稿未载入；现有关卡保持不变：" + reason, failed: true);
			return;
		}
		if (!ConfirmDraftExit(preserveRecoveryDraftId: choice.DraftId))
			return;

		_session = restored;
		_dirty = restored.IsDirty;
		_selectedTaskId = null;
		_selectedReinforcementId = null;
		_selectedReinforcementActionIndex = -1;
		_selectedAssetRequestId = null;
		_selectedObjectiveId = null;
		PopulateBattlefieldChoices();
		LoadScenarioDataViews();
		SetStatus($"已恢复关卡草稿 {choice.ScenarioId}；源版本未改写，撤销/重做历史已保留。", failed: false);
	}

	private bool RemoveCurrentRecoveryDraft(out string reason)
	{
		if (_session is null)
		{
			reason = string.Empty;
			return true;
		}
		if (!_recoveryStore.TryRemove(_session.RecoveryDraftId, _session.RecoveryFileSha256, out reason))
			return false;
		_session.ClearRecoveryRevision();
		_recoveryTimer.Stop();
		return true;
	}

	private void HandleFormClosing(FormClosingEventArgs args)
	{
		if (!_dirty && _session?.IsDirty != true)
			return;
		DialogResult choice = MessageBox.Show(this,
			"当前关卡尚未发布。选择“是”保存已应用的草稿恢复点后关闭，选择“否”丢弃本会话恢复点，选择“取消”继续编辑。未应用控件输入不包含在恢复点中。",
			Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button3);
		if (choice == DialogResult.Cancel)
		{
			args.Cancel = true;
			return;
		}
		if (choice == DialogResult.Yes)
		{
			if (!SaveRecoveryDraft(automatic: false))
				args.Cancel = true;
			return;
		}
		if (!RemoveCurrentRecoveryDraft(out string reason))
		{
			SetStatus("未关闭；为保护恢复文件而停止丢弃：" + reason, failed: true);
			args.Cancel = true;
			return;
		}
		_dirty = false;
	}

	private void ScheduleRecoveryAfterDocumentChange()
	{
		BudgetScenarioAuthoringSession? session = _session;
		if (session?.IsDirty != true)
		{
			_recoveryTimer.Stop();
			_recoveryScheduledSession = session;
			_recoveryScheduledRevision = session?.DocumentRevision ?? -1;
			return;
		}
		if (ReferenceEquals(session, _recoveryScheduledSession)
			&& session.DocumentRevision == _recoveryScheduledRevision)
			return;
		_recoveryTimer.Stop();
		_recoveryScheduledSession = session;
		_recoveryScheduledRevision = session.DocumentRevision;
		_recoveryTimer.Start();
	}

	private void DisposeRecoveryResources()
	{
		if (_recoveryResourcesDisposed)
			return;
		_recoveryResourcesDisposed = true;
		_recoveryTimer.Stop();
		_recoveryTimer.Dispose();
		_toolTip.Dispose();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
			DisposeRecoveryResources();
		base.Dispose(disposing);
	}

	private void PopulateStarterChoices()
	{
		_starterType.Items.Add(new StarterChoice(BudgetMatchScenarioFactory.StarterDefenseScenarioId, "防守预设"));
		_starterType.Items.Add(new StarterChoice(BudgetMatchScenarioFactory.StarterAttackScenarioId, "进攻预设"));
		_starterType.SelectedIndex = 0;
	}

	private void PopulateAuthoringChoices()
	{
		foreach (BudgetScenarioDifficulty difficulty in Enum.GetValues<BudgetScenarioDifficulty>())
			_recommendedDifficulty.Items.Add(new BudgetScenarioDifficultyOption(difficulty));
		_recommendedDifficulty.SelectedItem = _recommendedDifficulty.Items.Cast<BudgetScenarioDifficultyOption>()
			.FirstOrDefault(option => option.Value == BudgetScenarioDifficulty.Standard);
		_taskKind.Items.Add(new BudgetScenarioAiTaskKindOption(UnitMissionTaskKind.MoveToWaypoint, "单航点（到达后完成）"));
		_taskKind.Items.Add(new BudgetScenarioAiTaskKindOption(UnitMissionTaskKind.PatrolBetweenWaypoints, "双点巡逻（持续往返）"));
		_taskKind.Items.Add(new BudgetScenarioAiTaskKindOption(UnitMissionTaskKind.PatrolWithinArea, "区域巡逻（中心+半径，四点循环）"));
		_taskKind.Items.Add(new BudgetScenarioAiTaskKindOption(
			UnitMissionTaskKind.FollowWaypointRoute, "有序航路队列（逐点到达后结束）"));
		_taskKind.SelectedIndex = 0;
		_assetKind.Items.Add(new AssetKindChoice(BudgetScenarioAssetKind.ScenarioGrant, "初始授予"));
		_assetKind.Items.Add(new AssetKindChoice(BudgetScenarioAssetKind.PurchasedUnit, "预算购买单位"));
		_assetKind.Items.Add(new AssetKindChoice(BudgetScenarioAssetKind.PurchasedBattery, "预算购买防空编组"));
		_assetKind.SelectedIndex = 0;
		foreach (Faction faction in Enum.GetValues<Faction>())
		{
			var choice = new FactionChoice(faction);
			_assetFaction.Items.Add(choice);
			_objectiveVictoryFaction.Items.Add(choice);
			_objectiveTargetFaction.Items.Add(choice);
			_playerFaction.Items.Add(choice);
		}
		_assetFaction.SelectedIndex = 0;
		_objectiveVictoryFaction.SelectedItem = _objectiveVictoryFaction.Items.Cast<FactionChoice>()
			.FirstOrDefault(choice => choice.Value == Faction.Attacker);
		_objectiveTargetFaction.SelectedItem = _objectiveTargetFaction.Items.Cast<FactionChoice>()
			.FirstOrDefault(choice => choice.Value == Faction.Defender);
		_playerFaction.SelectedItem = _playerFaction.Items.Cast<FactionChoice>()
			.FirstOrDefault(choice => choice.Value == Faction.Defender);
		foreach (BudgetScenarioObjectiveCompletionMode mode in Enum.GetValues<BudgetScenarioObjectiveCompletionMode>())
			_objectiveMode.Items.Add(new ObjectiveModeChoice(mode));
		_objectiveMode.SelectedIndex = 0;
		foreach (BudgetScenarioObjectiveKind kind in Enum.GetValues<BudgetScenarioObjectiveKind>())
			_objectiveKind.Items.Add(new ObjectiveKindChoice(kind));
		_objectiveKind.SelectedIndex = 0;
	}

	private void BrowseDirectory(TextBox target, string description)
	{
		using var dialog = new FolderBrowserDialog { Description = description, UseDescriptionForTitle = true, ShowNewFolderButton = true };
		if (Directory.Exists(target.Text))
			dialog.InitialDirectory = target.Text;
		if (dialog.ShowDialog(this) == DialogResult.OK)
		{
			if (!ConfirmDraftExit())
				return;
			target.Text = dialog.SelectedPath;
			RefreshPackages(confirmCurrentDraft: false);
		}
	}

	private void RefreshMapLibrary()
	{
		_mapLibrary = null;
		if (string.IsNullOrWhiteSpace(_mapRoot.Text) || !Directory.Exists(_mapRoot.Text))
		{
			PopulateBattlefieldChoices();
			return;
		}
		if (!TerrainMapLibrary.TryOpen(_mapRoot.Text, out TerrainMapLibrary? mapLibrary, out string reason)
			|| mapLibrary is null)
		{
			SetStatus("用户地图库未打开：" + reason, failed: true);
			PopulateBattlefieldChoices();
			return;
		}
		_mapLibrary = mapLibrary;
		PopulateBattlefieldChoices();
	}

	private void PopulateBattlefieldChoices()
	{
		string requestedKey = _session?.BattlefieldSelectionKey
			?? (_battlefieldMap.SelectedItem as BattlefieldChoice)?.SelectionKey
			?? string.Empty;
		bool wasLoading = _loading;
		_loading = true;
		try
		{
			_battlefieldMap.Items.Clear();
			_battlefieldMap.Items.Add(new BattlefieldChoice(string.Empty, "手动尺寸（不引用地图）"));
			foreach (BattlefieldPreset preset in _catalog.BattlefieldPresets
				.OrderBy(item => item.Name, StringComparer.CurrentCulture).ThenBy(item => item.Id, StringComparer.Ordinal))
			{
				_battlefieldMap.Items.Add(new BattlefieldChoice("builtin:" + preset.Id,
					$"内置 · {preset.Name} · {preset.WidthKm:0.##} × {preset.HeightKm:0.##} km"));
			}
			IReadOnlyList<TerrainMapLibraryEntry> userMaps = _session?.GetUserTerrainMaps()
				?? _mapLibrary?.Entries ?? Array.Empty<TerrainMapLibraryEntry>();
			foreach (TerrainMapLibraryEntry entry in userMaps)
			{
				TerrainMapPackageIdentity identity = entry.Package.Identity;
				string hashPrefix = identity.ContentSha256.Length >= 8
					? identity.ContentSha256.Substring(0, 8) : identity.ContentSha256;
				_battlefieldMap.Items.Add(new BattlefieldChoice("map:" + identity.Id,
					$"用户地图 · {entry.Package.Document.Name} · {identity.Id} {identity.Version} · SHA {hashPrefix} · {entry.BattlefieldPreset.WidthKm:0.##} × {entry.BattlefieldPreset.HeightKm:0.##} km"));
			}
			BattlefieldChoice? selected = _battlefieldMap.Items.Cast<BattlefieldChoice>()
				.FirstOrDefault(choice => string.Equals(choice.SelectionKey, requestedKey, StringComparison.Ordinal));
			_battlefieldMap.SelectedItem = selected ?? _battlefieldMap.Items[0];
		}
		finally
		{
			_loading = wasLoading;
		}
	}

	private void ApplyBattlefieldSelection()
	{
		if (_loading || _session is null || _battlefieldMap.SelectedItem is not BattlefieldChoice choice)
			return;
		if (!_session.TrySetBattlefieldSelection(choice.SelectionKey, out string reason))
		{
			SetStatus("地图未应用；场景草稿及其引用保持不变：" + reason, failed: true);
			PopulateBattlefieldChoices();
			return;
		}
		_dirty = true;
		LoadTasks();
		LoadReinforcementEvents();
		LoadInitialAssets();
		LoadScenarioRules();
		string selectedMapName = choice.SelectionKey.Length == 0 ? "手动尺寸" : choice.Label;
		SetStatus($"关卡地图已设为 {selectedMapName}；尺寸、初始资产、目标、航路及部署区已由 Core 校验，发布后才会成为不可变版本。", failed: false);
	}

	private void RefreshPackages(bool confirmCurrentDraft = true)
	{
		if (confirmCurrentDraft && !ConfirmDraftExit())
			return;
		_session = null;
		_taskGrid.Rows.Clear();
		_reinforcementGrid.Rows.Clear();
		_assetGrid.Rows.Clear();
		_objectiveGrid.Rows.Clear();
		_selectedReinforcementId = null;
		_selectedAssetRequestId = null;
		_selectedObjectiveId = null;
		_packages.Items.Clear();
		_applyTask.Enabled = false;
		_applyReinforcement.Enabled = false;
		_removeReinforcement.Enabled = false;
		_publish.Enabled = false;
		RefreshMapLibrary();
		if (string.IsNullOrWhiteSpace(_scenarioRoot.Text))
		{
			SetStatus("先选择游戏使用的 scenarios 目录。", failed: true);
			return;
		}
		if (!BudgetScenarioLibrary.TryOpen(_scenarioRoot.Text, _catalog, _mapLibrary,
			out BudgetScenarioLibrary? library, out string reason) || library is null)
		{
			SetStatus(reason, failed: true);
			return;
		}
		foreach (BudgetScenarioPackageEntry entry in library.Entries)
			_packages.Items.Add(new PackageChoice(entry));
		if (_packages.Items.Count > 0)
			_packages.SelectedIndex = _packages.Items.Count - 1;
		SetStatus(library.LoadWarnings.Count == 0
			? $"Core 已校验 {library.Entries.Count} 个版本化关卡包。"
			: $"Core 已校验关卡包；另有 {library.LoadWarnings.Count} 个包因地图/依赖/格式问题被隔离。",
			failed: library.LoadWarnings.Count > 0);
	}

	private void LoadSelectedPackage()
	{
		if (_suppressPackageSelection || _packages.SelectedItem is not PackageChoice choice)
			return;
		if (!ConfirmDraftExit())
		{
			_suppressPackageSelection = true;
			try
			{
				_packages.SelectedItem = _packages.Items.Cast<PackageChoice>()
					.FirstOrDefault(item => item.Entry.Identity.Id == _session?.ScenarioId && item.Entry.Identity.Version == _session.Version);
			}
			finally { _suppressPackageSelection = false; }
			return;
		}
		if (!BudgetScenarioAuthoringSession.TryOpen(_scenarioRoot.Text, choice.Entry.Identity.Id,
			choice.Entry.Identity.Version, _catalog, _mapLibrary,
			out BudgetScenarioAuthoringSession? session, out string reason) || session is null)
		{
			_session = null;
			UpdateTaskControls();
			SetStatus("关卡无法打开：" + reason, failed: true);
			return;
		}
		_session = session;
		PopulateBattlefieldChoices();
		_dirty = false;
		_selectedTaskId = null;
		_selectedReinforcementId = null;
		_selectedAssetRequestId = null;
		_selectedObjectiveId = null;
		_publishVersion.Text = NextVersion(session.Version);
		_newScenarioId.Text = session.ScenarioId;
		_newScenarioName.Text = session.ScenarioName;
		LoadScenarioDataViews();
		SetStatus($"已打开 {session.ScenarioId} {session.Version}；原版本保持只读，发布会创建新版本。", failed: false);
	}

	private void CreateFromStarter()
	{
		if (!ConfirmDraftExit())
			return;
		if (_starterType.SelectedItem is not StarterChoice starter)
			return;
		if (!BudgetScenarioAuthoringSession.TryCreateFromStarter(_scenarioRoot.Text,
			_newScenarioId.Text, _newScenarioName.Text, starter.Id, _catalog, _mapLibrary,
			out BudgetScenarioAuthoringSession? session, out string reason) || session is null)
		{
			SetStatus("新关卡草稿未创建：" + reason, failed: true);
			return;
		}
		if (_battlefieldMap.SelectedItem is BattlefieldChoice selectedMap
			&& !string.IsNullOrEmpty(selectedMap.SelectionKey)
			&& !session.TrySetBattlefieldSelection(selectedMap.SelectionKey, out reason))
		{
			SetStatus("新关卡草稿未应用所选地图；请先选择与预设资产/部署区兼容的地图：" + reason, failed: true);
			return;
		}
		_session = session;
		PopulateBattlefieldChoices();
		_dirty = true;
		_selectedTaskId = null;
		_selectedReinforcementId = null;
		_selectedAssetRequestId = null;
		_selectedObjectiveId = null;
		_publishVersion.Text = "1.0.0";
		LoadScenarioDataViews();
		SetStatus($"已从{starter.Name}创建未发布副本。初始资产/资金/目标沿用预设；航路与增援由 Core 验证。", failed: false);
	}

	private bool TrySaveAsCopy(string? scenarioId, string? scenarioName, out string reason)
	{
		if (_session is null)
		{
			reason = "请先打开或新建一个作者文档。";
			return false;
		}
		if (!_session.TryCreateSaveAsCopy(scenarioId, scenarioName,
			out BudgetScenarioAuthoringSession? copy, out reason) || copy is null)
			return false;

		_session = copy;
		_suppressPackageSelection = true;
		try
		{
			_packages.SelectedIndex = -1;
		}
		finally { _suppressPackageSelection = false; }
		_dirty = true;
		_selectedTaskId = null;
		_selectedReinforcementId = null;
		_selectedReinforcementActionIndex = -1;
		_selectedAssetRequestId = null;
		_selectedObjectiveId = null;
		_publishVersion.Text = "1.0.0";
		_newScenarioId.Text = copy.ScenarioId;
		_newScenarioName.Text = copy.ScenarioName;
		PopulateBattlefieldChoices();
		LoadScenarioDataViews();
		RefreshValidationReport(force: true);
		UpdateHistoryControls();
		SetStatus($"已将当前作者文档另存为未发布副本 {copy.ScenarioId}；源会话、源包字节与依赖身份保持不变。", failed: false);
		reason = string.Empty;
		return true;
	}

	private void LoadTasks()
	{
		_loading = true;
		try
		{
			_taskGrid.Rows.Clear();
			_actor.Items.Clear();
			if (_session is null)
				return;
			foreach (BudgetScenarioAiActorOption option in _session.GetAssignableAiActors())
				_actor.Items.Add(option);
			foreach (BudgetScenarioInitialAiTask task in _session.GetInitialAiTasks())
			{
				string taskKind = task.Kind switch
				{
					UnitMissionTaskKind.PatrolBetweenWaypoints => "双点巡逻",
					UnitMissionTaskKind.PatrolWithinArea => "区域巡逻",
					UnitMissionTaskKind.FollowWaypointRoute => $"有序航路（{task.RouteWaypoints.Count} 点）",
					_ => "单航点"
				};
				UnitMissionWaypoint? routeLast = task.Kind == UnitMissionTaskKind.FollowWaypointRoute
					&& task.RouteWaypoints.Count > 0 ? task.RouteWaypoints[^1] : null;
				int row = _taskGrid.Rows.Add(task.Id, task.UnitAssetRequestId,
					taskKind,
					task.WaypointXKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
					task.WaypointYKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
					task.Kind == UnitMissionTaskKind.PatrolBetweenWaypoints
						? task.SecondaryWaypointXKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)
						: routeLast is UnitMissionWaypoint lastWaypoint
							? lastWaypoint.XKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) : string.Empty,
					task.Kind == UnitMissionTaskKind.PatrolBetweenWaypoints
						? task.SecondaryWaypointYKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)
						: routeLast is UnitMissionWaypoint lastPoint
							? lastPoint.YKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) : string.Empty,
					task.Kind == UnitMissionTaskKind.PatrolWithinArea
						? task.PatrolRadiusKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) : string.Empty);
				_taskGrid.Rows[row].Tag = task.Id;
			}
			_waypointX.Maximum = (decimal)Math.Clamp(_session.MapWidthKm, 0.0001, 50_000.0);
			_waypointY.Maximum = (decimal)Math.Clamp(_session.MapHeightKm, 0.0001, 50_000.0);
			_secondaryWaypointX.Maximum = _waypointX.Maximum;
			_secondaryWaypointY.Maximum = _waypointY.Maximum;
			_patrolRadius.Maximum = (decimal)Math.Clamp(Math.Min(_session.MapWidthKm, _session.MapHeightKm) / 2.0,
				(double)_patrolRadius.Minimum, 50_000.0);
			_waypointX.Value = Math.Min(_waypointX.Value, _waypointX.Maximum);
			_waypointY.Value = Math.Min(_waypointY.Value, _waypointY.Maximum);
			_secondaryWaypointX.Value = Math.Min(_secondaryWaypointX.Value, _secondaryWaypointX.Maximum);
			_secondaryWaypointY.Value = Math.Min(_secondaryWaypointY.Value, _secondaryWaypointY.Maximum);
			_patrolRadius.Value = Math.Min(_patrolRadius.Value, _patrolRadius.Maximum);
			_scenarioInfo.Text = $"{_session.ScenarioName}  ·  {_session.MapWidthKm:0.##} × {_session.MapHeightKm:0.##} km  ·  初始资产 {_session.GetInitialAssets().Count}  ·  AI 任务 {_session.GetInitialAiTasks().Count}  ·  胜负条件 {_session.GetMissionObjectiveSets().Sum(set => set.Conditions.Count)}  ·  场景事件 {_session.GetReinforcementEvents().Count}";
			_applyTask.Enabled = true;
			_publish.Enabled = true;
		}
		finally
		{
			_loading = false;
		}
		UpdateTaskControls();
	}

	private void LoadReinforcementEvents()
	{
		_loading = true;
		try
		{
			_reinforcementGrid.Rows.Clear();
			_reinforcementActions.Items.Clear();
			_selectedReinforcementActionIndex = -1;
			_reinforcementAction.Items.Clear();
			_reinforcementAirport.Items.Clear();
			_reinforcementAircraft.Items.Clear();
			_reinforcementAiActor.Items.Clear();
			_reinforcementObjective.Items.Clear();
			_reinforcementIncomeFaction.Items.Clear();
			_reinforcementTaskKind.Items.Clear();
			_reinforcementTrigger.Items.Clear();
			_reinforcementTriggerAsset.Items.Clear();
			_reinforcementTriggerTask.Items.Clear();
			_reinforcementTriggerEvent.Items.Clear();
			_reinforcementCancelAsset.Items.Clear();
			if (_session is null)
				return;
			_reinforcementAction.Items.Add(new BudgetScenarioEventActionOption(
				BudgetScenarioEventActionKind.AircraftReinforcement, "机场出动飞机 / 直升机"));
			_reinforcementAction.Items.Add(new BudgetScenarioEventActionOption(
				BudgetScenarioEventActionKind.AssignAiMoveToWaypoint, "给现有 AI 单位分配航路任务"));
			_reinforcementAction.Items.Add(new BudgetScenarioEventActionOption(
				BudgetScenarioEventActionKind.CompleteMissionObjective, "完成 AI 方关卡目标"));
			_reinforcementAction.Items.Add(new BudgetScenarioEventActionOption(
				BudgetScenarioEventActionKind.GrantBudgetIncome, "向阵营发放关卡收入"));
			_reinforcementIncomeFaction.Items.Add(new BudgetScenarioIncomeFactionOption(Faction.Defender, "蓝方 / 防守方"));
			_reinforcementIncomeFaction.Items.Add(new BudgetScenarioIncomeFactionOption(Faction.Attacker, "红方 / 进攻方"));
			_reinforcementTrigger.Items.Add(new BudgetScenarioReinforcementTriggerOption(
				BudgetScenarioReinforcementTriggerKind.SimulationTime, "仿真时刻到达"));
			_reinforcementTrigger.Items.Add(new BudgetScenarioReinforcementTriggerOption(
				BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed, "初始资产被摧毁"));
			_reinforcementTrigger.Items.Add(new BudgetScenarioReinforcementTriggerOption(
				BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted, "AI 航路任务完成"));
			_reinforcementTrigger.Items.Add(new BudgetScenarioReinforcementTriggerOption(
				BudgetScenarioReinforcementTriggerKind.EventCompleted, "前序事件成功完成"));
			_reinforcementTaskKind.Items.Add(new BudgetScenarioAiTaskKindOption(
				UnitMissionTaskKind.MoveToWaypoint, "单航点（到达后完成）"));
			_reinforcementTaskKind.Items.Add(new BudgetScenarioAiTaskKindOption(
				UnitMissionTaskKind.PatrolBetweenWaypoints, "双点巡逻（持续往返）"));
			_reinforcementTaskKind.Items.Add(new BudgetScenarioAiTaskKindOption(
				UnitMissionTaskKind.PatrolWithinArea, "区域巡逻（中心+半径，四点循环）"));
			_reinforcementTaskKind.Items.Add(new BudgetScenarioAiTaskKindOption(
				UnitMissionTaskKind.FollowWaypointRoute, "有序航路队列（逐点到达后结束）"));
			foreach (BudgetScenarioEventAssetOption option in _session.GetReinforcementConditionAssets())
			{
				_reinforcementTriggerAsset.Items.Add(option);
				_reinforcementCancelAsset.Items.Add(option);
			}
			foreach (BudgetScenarioTaskCompletionTriggerOption option in _session.GetTaskCompletionEventTriggers())
				_reinforcementTriggerTask.Items.Add(option);
			foreach (BudgetScenarioEventCompletionTriggerOption option in _session.GetEventCompletionTriggerOptions())
				_reinforcementTriggerEvent.Items.Add(option);
			_reinforcementCancelAsset.Items.Insert(0,
				new BudgetScenarioEventAssetOption(string.Empty, "不设置取消条件"));
			foreach (BudgetScenarioAirportOption option in _session.GetReinforcementAirports())
				_reinforcementAirport.Items.Add(option);
			foreach (BudgetScenarioAircraftOption option in _session.GetReinforcementAircraft())
				_reinforcementAircraft.Items.Add(option);
			foreach (BudgetScenarioEventAiActorOption option in _session.GetWaypointEventActors())
				_reinforcementAiActor.Items.Add(option);
			LoadEventObjectiveChoices();
			foreach (BudgetScenarioReinforcementEvent authoredEvent in _session.GetReinforcementEvents())
			{
				string triggerText = authoredEvent.TriggerKind switch
				{
					BudgetScenarioReinforcementTriggerKind.SimulationTime =>
						$"时刻 {authoredEvent.TriggerAtSimulationSeconds.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} 秒",
					BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed =>
						$"资产摧毁 {authoredEvent.TriggerAssetRequestId}",
					BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted =>
						$"任务完成 {authoredEvent.TriggerAssetRequestId}/{authoredEvent.TriggerMissionTaskId}",
					BudgetScenarioReinforcementTriggerKind.EventCompleted =>
						$"前置事件成功 {authoredEvent.TriggerEventId}",
					_ => "未知触发条件"
				};
				string occurrenceText = authoredEvent.MaximumOccurrences == 1
					? "1 次"
					: $"最多 {authoredEvent.MaximumOccurrences} 次 / 每 {authoredEvent.RepeatIntervalSeconds.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} 秒";
				string actionDetails = string.Join(" → ", authoredEvent.Actions.Select((item, index) =>
					$"{index + 1}. {FormatEventAction(item)}"));
				int row = _reinforcementGrid.Rows.Add(authoredEvent.Id, triggerText, occurrenceText,
					$"{authoredEvent.Actions.Count} 个有序动作", actionDetails);
				_reinforcementGrid.Rows[row].Tag = authoredEvent.Id;
			}
			if (_reinforcementTrigger.Items.Count > 0)
				_reinforcementTrigger.SelectedIndex = 0;
			if (_reinforcementAction.Items.Count > 0)
				_reinforcementAction.SelectedIndex = 0;
			if (_reinforcementIncomeFaction.Items.Count > 0)
				_reinforcementIncomeFaction.SelectedItem = _reinforcementIncomeFaction.Items.Cast<BudgetScenarioIncomeFactionOption>()
					.FirstOrDefault(option => option.Faction == _session.PlayerFaction)
					?? _reinforcementIncomeFaction.Items[0];
			if (_reinforcementTaskKind.Items.Count > 0)
				_reinforcementTaskKind.SelectedIndex = 0;
			if (_reinforcementTriggerAsset.Items.Count > 0)
				_reinforcementTriggerAsset.SelectedIndex = 0;
			if (_reinforcementTriggerTask.Items.Count > 0)
				_reinforcementTriggerTask.SelectedIndex = 0;
			if (_reinforcementTriggerEvent.Items.Count > 0)
				_reinforcementTriggerEvent.SelectedIndex = 0;
			if (_reinforcementCancelAsset.Items.Count > 0)
				_reinforcementCancelAsset.SelectedIndex = 0;
			if (_reinforcementAirport.Items.Count > 0)
				_reinforcementAirport.SelectedIndex = 0;
			if (_reinforcementAircraft.Items.Count > 0)
				_reinforcementAircraft.SelectedIndex = 0;
			if (_reinforcementAiActor.Items.Count > 0)
				_reinforcementAiActor.SelectedIndex = 0;
			if (_session is not null)
			{
				_reinforcementWaypointX.Maximum = (decimal)Math.Clamp(_session.MapWidthKm, 0.0001, 50_000.0);
				_reinforcementWaypointY.Maximum = (decimal)Math.Clamp(_session.MapHeightKm, 0.0001, 50_000.0);
				_reinforcementSecondaryWaypointX.Maximum = (decimal)Math.Clamp(_session.MapWidthKm, 0.0001, 50_000.0);
				_reinforcementSecondaryWaypointY.Maximum = (decimal)Math.Clamp(_session.MapHeightKm, 0.0001, 50_000.0);
				_reinforcementPatrolRadius.Maximum = (decimal)Math.Clamp(Math.Min(_session.MapWidthKm, _session.MapHeightKm) / 2.0,
					(double)_reinforcementPatrolRadius.Minimum, 50_000.0);
				_reinforcementWaypointX.Value = Math.Min(_reinforcementWaypointX.Value, _reinforcementWaypointX.Maximum);
				_reinforcementWaypointY.Value = Math.Min(_reinforcementWaypointY.Value, _reinforcementWaypointY.Maximum);
				_reinforcementSecondaryWaypointX.Value = Math.Min(_reinforcementSecondaryWaypointX.Value, _reinforcementSecondaryWaypointX.Maximum);
				_reinforcementSecondaryWaypointY.Value = Math.Min(_reinforcementSecondaryWaypointY.Value, _reinforcementSecondaryWaypointY.Maximum);
				_reinforcementPatrolRadius.Value = Math.Min(_reinforcementPatrolRadius.Value, _reinforcementPatrolRadius.Maximum);
			}
		}
		finally
		{
			_loading = false;
		}
		UpdateReinforcementControls();
	}

	private void LoadEventObjectiveChoices(string? preferredObjectiveId = null)
	{
		bool wasLoading = _loading;
		_loading = true;
		try
		{
			_reinforcementObjective.Items.Clear();
			if (_session is not null)
				foreach (BudgetScenarioEventObjectiveOption option in _session.GetEventCompletionObjectives())
					_reinforcementObjective.Items.Add(option);
			BudgetScenarioEventObjectiveOption? preferred = _reinforcementObjective.Items
				.Cast<BudgetScenarioEventObjectiveOption>()
				.FirstOrDefault(option => option.ObjectiveId == preferredObjectiveId);
			if (preferred is not null)
				_reinforcementObjective.SelectedItem = preferred;
			else if (_reinforcementObjective.Items.Count > 0)
				_reinforcementObjective.SelectedIndex = 0;
		}
		finally { _loading = wasLoading; }
		if (!wasLoading)
			UpdateReinforcementControls();
	}

	private void LoadScenarioDataViews(bool reloadObjectiveDraft = true)
	{
		LoadTasks();
		LoadReinforcementEvents();
		LoadInitialAssets();
		if (reloadObjectiveDraft)
			LoadObjectiveDraft();
		else
			RefreshObjectiveViewPreservingDraft();
		LoadScenarioRules();
		RefreshTechnologyTreeSummary();
	}

	private void RefreshTechnologyTreeSummary()
	{
		_editTechnologyTree.Enabled = _session is not null;
		if (_session is null)
		{
			_technologyTreeSummary.Text = "打开科技树关卡后显示 Core 规则摘要。";
			return;
		}

		BudgetTechnologyTreeRules? technology = _session.GetTechnologyTreeRulesSnapshot();
		if (technology is null)
		{
			_technologyTreeSummary.Text = "当前包未启用科技树。启用后须完整定义研发节点、双方初始状态，并确保每个允许采购单位均有初始授权或节点解锁。";
			return;
		}
		int defenderInitialNodes = technology.Factions.FirstOrDefault(item => item.Faction == Faction.Defender)
			?.InitiallyCompletedNodeIds.Count ?? 0;
		int attackerInitialNodes = technology.Factions.FirstOrDefault(item => item.Faction == Faction.Attacker)
			?.InitiallyCompletedNodeIds.Count ?? 0;
		_technologyTreeSummary.Text = $"Core 规则：{technology.Nodes.Count} 个研发节点；" +
			$"防守方开局 {defenderInitialNodes} 项、进攻方开局 {attackerInitialNodes} 项；" +
			$"AI 策略 {technology.OpponentAiPolicy}，研发/采购上限 " +
			$"{technology.AiResearchBudgetFraction:P0}/{technology.AiProcurementBudgetFraction:P0}。";
	}

	private void RefreshObjectiveViewPreservingDraft()
	{
		if (_objectiveVictoryFaction.SelectedItem is not FactionChoice faction)
			return;
		LoadObjectiveGridForFaction(faction.Value);
		if (_selectedObjectiveId is not null
			&& _objectiveDraft[faction.Value].Any(objective => objective.Id == _selectedObjectiveId))
			SelectObjective(_selectedObjectiveId);
		else
			UpdateObjectiveInputs();
	}

	private void LoadInitialAssets()
	{
		_loading = true;
		try
		{
			_assetGrid.Rows.Clear();
			if (_session is null)
			{
				_assetCanvas.SetScene(0.0, 0.0, Array.Empty<BudgetScenarioInitialAsset>(), null,
					null, null, null, 1, false, null, false);
				_applyAssetMapPosition.Enabled = false;
				return;
			}
			foreach (BudgetScenarioInitialAsset asset in _session.GetInitialAssets())
			{
				string label = asset.Kind == BudgetScenarioAssetKind.PurchasedBattery
					? asset.BatteryTemplateId
					: asset.DefinitionId;
				int row = _assetGrid.Rows.Add(asset.RequestId, DisplayAssetKind(asset.Kind), asset.Faction,
					label, asset.CommandRootAssetRequestId ?? string.Empty,
					asset.PowerSourceAssetRequestId ?? string.Empty,
					asset.XKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
					asset.YKm.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
					FormatInitialAssetState(asset));
				_assetGrid.Rows[row].Tag = asset.RequestId;
			}
			_assetX.Maximum = (decimal)Math.Clamp(_session.MapWidthKm, 0.0001, 50_000.0);
			_assetY.Maximum = (decimal)Math.Clamp(_session.MapHeightKm, 0.0001, 50_000.0);
			_assetX.Value = Math.Min(_assetX.Value, _assetX.Maximum);
			_assetY.Value = Math.Min(_assetY.Value, _assetY.Maximum);
			if (_assetKind.Items.Count == 0)
				PopulateAuthoringChoices();
		}
		finally
		{
			_loading = false;
		}
		UpdateAssetDefinitionOptions();
		if (_assetGrid.Rows.Count > 0)
		{
			_assetGrid.Rows[0].Selected = true;
			_assetGrid.CurrentCell = _assetGrid.Rows[0].Cells[0];
			SelectAssetRow();
		}
		else
		{
			_selectedAssetRequestId = null;
			_assetRequestId.Clear();
			UpdateAssetControls();
		}
		RefreshInitialAssetPlacementPreview();
		RefreshInitialAssetCanvas();
	}

	private void LoadObjectiveDraft()
	{
		_loading = true;
		try
		{
			_objectiveDraft.Clear();
			_objectiveModes.Clear();
			if (_session is not null)
				foreach (BudgetScenarioObjectiveSet set in _session.GetMissionObjectiveSets())
				{
					_objectiveDraft[set.VictoryFaction] = set.Conditions.Select(CloneObjective).ToList();
					_objectiveModes[set.VictoryFaction] = set.CompletionMode;
				}
			foreach (Faction faction in Enum.GetValues<Faction>())
			{
				_objectiveDraft.TryAdd(faction, new List<BudgetScenarioObjective>());
				_objectiveModes.TryAdd(faction, BudgetScenarioObjectiveCompletionMode.All);
			}
			_objectiveVictoryFaction.SelectedItem = _objectiveVictoryFaction.Items.Cast<FactionChoice>()
				.FirstOrDefault(choice => choice.Value == Faction.Attacker);
			_objectiveKind.SelectedItem = _objectiveKind.Items.Cast<ObjectiveKindChoice>()
				.FirstOrDefault(choice => choice.Value == BudgetScenarioObjectiveKind.DestroyAsset);
			_objectiveTargetFaction.SelectedItem = _objectiveTargetFaction.Items.Cast<FactionChoice>()
				.FirstOrDefault(choice => choice.Value == Faction.Defender);
		}
		finally
		{
			_loading = false;
		}
		SelectObjectiveFaction();
	}

	private void LoadScenarioRules()
	{
		_loading = true;
		try
		{
			_allowedUnits.Items.Clear();
			_deploymentZones.Rows.Clear();
			if (_session is null)
				return;
			_briefing.Text = _session.ScenarioBriefing;
			_playerObjectiveText.Text = _session.PlayerObjective;
			_playerFaction.SelectedItem = _playerFaction.Items.Cast<FactionChoice>()
				.FirstOrDefault(choice => choice.Value == _session.PlayerFaction);
			_recommendedDifficulty.SelectedItem = _recommendedDifficulty.Items.Cast<BudgetScenarioDifficultyOption>()
				.FirstOrDefault(option => option.Value == _session.RecommendedDifficulty);
			_defenderBudget.Value = Math.Clamp(_session.DefenderInitialBudgetUsd, 0, (long)_defenderBudget.Maximum);
			_attackerBudget.Value = Math.Clamp(_session.AttackerInitialBudgetUsd, 0, (long)_attackerBudget.Maximum);
			_preparationPurchaseRefundPercent.Value = Math.Clamp(_session.PreparationPurchaseRefundPercent,
				(int)_preparationPurchaseRefundPercent.Minimum, (int)_preparationPurchaseRefundPercent.Maximum);
			HashSet<string> allowed = new(_session.GetAllowedUnitDefinitionIds(), StringComparer.OrdinalIgnoreCase);
			foreach (UnitDefinition definition in _catalog.Units
				.OrderBy(item => DataCatalog.DisplayKind(item.Kind), StringComparer.Ordinal)
				.ThenBy(item => item.Name, StringComparer.Ordinal))
			{
				var option = new BudgetScenarioUnitOption(definition.Id,
					$"{DataCatalog.DisplayKind(definition.Kind)} · {definition.Name} ({definition.Id})");
				int index = _allowedUnits.Items.Add(option, allowed.Contains(definition.Id));
				_ = index;
			}
			foreach (BudgetDeploymentZone zone in _session.GetDeploymentZones())
				_deploymentZones.Rows.Add(zone.Faction, FormatCoordinate(zone.MinimumXKm),
					FormatCoordinate(zone.MaximumXKm), FormatCoordinate(zone.MinimumYKm), FormatCoordinate(zone.MaximumYKm));
		}
		finally
		{
			_loading = false;
		}
		_applyScenarioRules.Enabled = _session is not null;
	}

	private void UpdateAssetDefinitionOptions(string? requestedDefinitionId = null)
	{
		if (_loading || _session is null)
			return;
		if (requestedDefinitionId is null)
			requestedDefinitionId = _assetDefinition.SelectedItem switch
			{
				BudgetScenarioUnitOption unit => unit.DefinitionId,
				BudgetScenarioBatteryOption battery => battery.TemplateId,
				_ => null
			};
		_loading = true;
		try
		{
			_assetDefinition.Items.Clear();
			if (_assetKind.SelectedItem is AssetKindChoice { Value: BudgetScenarioAssetKind.PurchasedBattery })
			{
				foreach (BudgetScenarioBatteryOption option in _session.GetBatteryOptions())
					_assetDefinition.Items.Add(option);
				_assetDefinition.SelectedItem = _assetDefinition.Items.Cast<BudgetScenarioBatteryOption>()
					.FirstOrDefault(option => option.TemplateId.Equals(requestedDefinitionId, StringComparison.OrdinalIgnoreCase));
			}
			else
			{
				bool purchasedOnly = _assetKind.SelectedItem is AssetKindChoice { Value: BudgetScenarioAssetKind.PurchasedUnit };
				foreach (BudgetScenarioUnitOption option in _session.GetUnitOptions(purchasedOnly))
					_assetDefinition.Items.Add(option);
				_assetDefinition.SelectedItem = _assetDefinition.Items.Cast<BudgetScenarioUnitOption>()
					.FirstOrDefault(option => option.DefinitionId.Equals(requestedDefinitionId, StringComparison.OrdinalIgnoreCase));
			}
		}
		finally { _loading = false; }
		UpdateAssetControls();
	}

	private void SelectObjectiveFaction()
	{
		if (_loading || _objectiveVictoryFaction.SelectedItem is not FactionChoice faction)
			return;
		_selectedObjectiveId = null;
		_objectiveId.Clear();
		LoadObjectiveGridForFaction(faction.Value);
		_loading = true;
		try
		{
			_objectiveMode.SelectedItem = _objectiveMode.Items.Cast<ObjectiveModeChoice>()
				.FirstOrDefault(choice => choice.Value == _objectiveModes.GetValueOrDefault(faction.Value));
		}
		finally { _loading = false; }
		UpdateObjectiveInputs();
	}

	private void LoadObjectiveGridForFaction(Faction faction)
	{
		_loading = true;
		try
		{
			_objectiveGrid.Rows.Clear();
			if (!_objectiveDraft.TryGetValue(faction, out List<BudgetScenarioObjective>? objectives))
				return;
			BudgetScenarioObjectiveCompletionMode mode = _objectiveModes.GetValueOrDefault(faction);
			foreach (BudgetScenarioObjective objective in objectives)
			{
				int row = _objectiveGrid.Rows.Add(objective.Id, DisplayObjectiveKind(objective.Kind), mode.ToString(),
					objective.AssetRequestId, objective.TargetFaction?.ToString() ?? string.Empty,
					FormatCoordinate(objective.RequiredSimulationSeconds));
				_objectiveGrid.Rows[row].Tag = objective.Id;
			}
		}
		finally { _loading = false; }
	}

	private void SelectAssetRow()
	{
		if (_loading || _session is null || _assetGrid.CurrentRow?.Tag is not string requestId)
			return;
		BudgetScenarioInitialAsset? asset = _session.GetInitialAssets()
			.FirstOrDefault(candidate => candidate.RequestId == requestId);
		if (asset is null)
			return;
		_selectedAssetRequestId = asset.RequestId;
		_loading = true;
		try
		{
			_assetRequestId.Text = asset.RequestId;
			_assetKind.SelectedItem = _assetKind.Items.Cast<AssetKindChoice>()
				.FirstOrDefault(choice => choice.Value == asset.Kind);
			_assetFaction.SelectedItem = _assetFaction.Items.Cast<FactionChoice>()
				.FirstOrDefault(choice => choice.Value == asset.Faction);
			_assetX.Value = (decimal)Math.Clamp(asset.XKm, 0.0, (double)_assetX.Maximum);
			_assetY.Value = (decimal)Math.Clamp(asset.YKm, 0.0, (double)_assetY.Maximum);
			_assetLoadout.Text = FormatLoadout(asset.InitialLoadout);
			_assetInitialHealthPercent.Text = FormatInitialAirStateValue(
				asset.InitialHealthFraction.HasValue ? asset.InitialHealthFraction.Value * 100.0 : null);
			SetInitialAutoControlChoice(_assetInitialAutoControl, asset.InitialAutoControlEnabled);
			SetInitialSensorStateChoice(_assetInitialRadarEmission, asset.InitialSensorState?.RadarEmissionEnabled);
			SetInitialSensorStateChoice(_assetInitialEsm, asset.InitialSensorState?.EsmEnabled);
			_assetInitialHeading.Text = FormatInitialAirStateValue(
				asset.InitialHeadingDegrees ?? asset.InitialAirState?.HeadingDegrees);
			_assetInitialAltitude.Text = FormatInitialAirStateValue(asset.InitialAirState?.AltitudeKm);
			_assetInitialTrueAirspeed.Text = FormatInitialAirStateValue(asset.InitialAirState?.TrueAirspeedKph);
		_assetInitialFuelMass.Text = FormatInitialAirStateValue(asset.InitialAirState?.FuelMassKg);
		}
		finally { _loading = false; }
		UpdateAssetDefinitionOptions(asset.Kind == BudgetScenarioAssetKind.PurchasedBattery
			? asset.BatteryTemplateId : asset.DefinitionId);
		SelectRelationOption(_assetCommandRoot, asset.CommandRootAssetRequestId);
		SelectRelationOption(_assetPowerSource, asset.PowerSourceAssetRequestId);
		RefreshInitialAssetCanvas();
	}

	private void SetAssetPositionFromMap(double xKm, double yKm)
	{
		if (_session is null || !double.IsFinite(xKm) || !double.IsFinite(yKm))
			return;

		_assetX.Value = (decimal)Math.Clamp(xKm, 0.0, (double)_assetX.Maximum);
		_assetY.Value = (decimal)Math.Clamp(yKm, 0.0, (double)_assetY.Maximum);
		RefreshInitialAssetCanvas();
		SetStatus(_selectedAssetRequestId is null
			? $"已填入新资产坐标 X {_assetX.Value:0.####} km / Y {_assetY.Value:0.####} km；添加资产后进入 Core 草稿。"
			: $"已填入地图坐标 X {_assetX.Value:0.####} km / Y {_assetY.Value:0.####} km；点击“应用地图坐标”提交位置变更。", failed: false);
	}

	private void HandleMapPositionPicked(double xKm, double yKm)
	{
		if (_selectObjectiveTargetOnMap.Checked)
		{
			SetStatus("目标选择模式下请单击地图上的合法资产标记；目标字段尚未提交。", failed: false);
			return;
		}
		if (_editEventTaskWaypointOnMap.Checked)
		{
			if (!TryBuildEventTaskMapPreview(out BudgetScenarioInitialAiTask eventTask, out string eventReason))
			{
				SetStatus("事件航点未编辑：" + eventReason, failed: true);
				return;
			}
			if (!ScenarioMapTaskEditing.TryMoveWaypoint(eventTask,
				decimal.ToInt32(_mapTaskWaypointIndex.Value), xKm, yKm,
				out BudgetScenarioInitialAiTask? updatedEventTask, out eventReason)
				|| updatedEventTask is null)
			{
				SetStatus("事件航点未编辑：" + eventReason, failed: true);
				return;
			}
			UpdateMapTaskWaypointControls(updatedEventTask, decimal.ToInt32(_mapTaskWaypointIndex.Value),
				reinforcementAction: true);
			SetStatus("已将地图坐标填入事件 AI 动作；回“场景事件”应用动作以写入 Core 草稿。", failed: false);
			return;
		}
		if (!_editTaskWaypointOnMap.Checked)
		{
			SetAssetPositionFromMap(xKm, yKm);
			return;
		}
		if (!TryBuildTaskFromControls(out BudgetScenarioInitialAiTask task, out string reason))
		{
			SetStatus("地图航点未编辑：" + reason, failed: true);
			return;
		}
		if (!ScenarioMapTaskEditing.TryMoveWaypoint(task, decimal.ToInt32(_mapTaskWaypointIndex.Value),
			xKm, yKm, out BudgetScenarioInitialAiTask? updated, out reason) || updated is null)
		{
			SetStatus("地图航点未编辑：" + reason, failed: true);
			return;
		}
		UpdateMapTaskWaypointControls(updated, decimal.ToInt32(_mapTaskWaypointIndex.Value),
			reinforcementAction: false);
		SetStatus($"已将地图坐标填入 AI 航点 {decimal.ToInt32(_mapTaskWaypointIndex.Value)}；切回“初始 AI 航路”并应用任务后，由 Core 校验并记入可撤销草稿。", failed: false);
	}

	private void UpdateMapTaskWaypointControls(BudgetScenarioInitialAiTask task, int oneBasedIndex,
		bool reinforcementAction)
	{
		NumericUpDown waypointX = reinforcementAction ? _reinforcementWaypointX : _waypointX;
		NumericUpDown waypointY = reinforcementAction ? _reinforcementWaypointY : _waypointY;
		NumericUpDown secondaryX = reinforcementAction ? _reinforcementSecondaryWaypointX : _secondaryWaypointX;
		NumericUpDown secondaryY = reinforcementAction ? _reinforcementSecondaryWaypointY : _secondaryWaypointY;
		TextBox routeEditor = reinforcementAction ? _reinforcementRouteWaypoints : _routeWaypoints;
		_loading = true;
		try
		{
			if (task.Kind == UnitMissionTaskKind.FollowWaypointRoute)
			{
				routeEditor.Text = FormatRouteWaypoints(task.RouteWaypoints);
				waypointX.Value = (decimal)task.WaypointXKm;
				waypointY.Value = (decimal)task.WaypointYKm;
			}
			else if (task.Kind == UnitMissionTaskKind.PatrolBetweenWaypoints && oneBasedIndex == 2)
			{
				secondaryX.Value = (decimal)task.SecondaryWaypointXKm;
				secondaryY.Value = (decimal)task.SecondaryWaypointYKm;
			}
			else
			{
				waypointX.Value = (decimal)task.WaypointXKm;
				waypointY.Value = (decimal)task.WaypointYKm;
			}
		}
		finally { _loading = false; }
		if (reinforcementAction)
			UpdateReinforcementControls();
		else
			UpdateTaskControls();
	}

	private void ApplySelectedAssetMapPosition()
	{
		if (_session is null || _selectedAssetRequestId is null)
			return;

		List<BudgetScenarioInitialAsset> candidate = _session.GetInitialAssets().ToList();
		BudgetScenarioInitialAsset? selected = candidate.FirstOrDefault(asset =>
			asset.RequestId == _selectedAssetRequestId);
		if (selected is null)
		{
			SetStatus("所选资产已不在当前草稿中；地图坐标未应用。", failed: true);
			return;
		}

		selected.XKm = decimal.ToDouble(_assetX.Value);
		selected.YKm = decimal.ToDouble(_assetY.Value);
		if (!_session.TryReplaceInitialAssets(candidate, out string reason))
		{
			SetStatus("地图坐标未应用；当前 Core 草稿保持不变：" + reason, failed: true);
			return;
		}

		string requestId = selected.RequestId;
		_dirty = true;
		LoadScenarioDataViews(reloadObjectiveDraft: false);
		SelectAsset(requestId);
		SetStatus("地图坐标已通过 Core 校验并写入可撤销草稿；发布新版本后生效。", failed: false);
	}

	private void ApplyInitialAsset()
	{
		if (_session is null || _assetKind.SelectedItem is not AssetKindChoice kind
			|| _assetFaction.SelectedItem is not FactionChoice faction)
			return;
		string requestId = _assetRequestId.Text.Trim();
		if (!TryParseOptionalFiniteDouble(_assetInitialHeading.Text, "初始航向", out double? headingDegrees, out string airStateReason)
			|| !TryParseOptionalFiniteDouble(_assetInitialAltitude.Text, "初始高度", out double? altitudeKm, out airStateReason)
			|| !TryParseOptionalFiniteDouble(_assetInitialTrueAirspeed.Text, "初始真空速", out double? trueAirspeedKph, out airStateReason)
			|| !TryParseOptionalFiniteDouble(_assetInitialFuelMass.Text, "初始燃油质量", out double? fuelMassKg, out airStateReason)
			|| !TryParseOptionalFiniteDouble(_assetInitialHealthPercent.Text, "初始完整度", out double? initialHealthPercent, out airStateReason))
		{
			SetStatus("初始资产状态格式无效：" + airStateReason, failed: true);
			return;
		}
		if (initialHealthPercent is double healthPercent && (healthPercent <= 0.0 || healthPercent > 100.0))
		{
			SetStatus("初始完整度必须大于0且不超过100%。", failed: true);
			return;
		}
		BudgetScenarioInitialAirState? initialAirState = altitudeKm.HasValue
			|| trueAirspeedKph.HasValue || fuelMassKg.HasValue
			? new BudgetScenarioInitialAirState
			{
				AltitudeKm = altitudeKm,
				TrueAirspeedKph = trueAirspeedKph,
				FuelMassKg = fuelMassKg
			}
			: null;
		bool? initialRadarEmissionEnabled = ReadInitialSensorStateChoice(_assetInitialRadarEmission);
		bool? initialEsmEnabled = ReadInitialSensorStateChoice(_assetInitialEsm);
		bool? initialAutoControlEnabled = ReadInitialAutoControlChoice(_assetInitialAutoControl);
		BudgetScenarioInitialSensorState? initialSensorState = initialRadarEmissionEnabled.HasValue || initialEsmEnabled.HasValue
			? new BudgetScenarioInitialSensorState
			{
				RadarEmissionEnabled = initialRadarEmissionEnabled,
				EsmEnabled = initialEsmEnabled
			}
			: null;
		var asset = new BudgetScenarioInitialAsset
		{
			RequestId = requestId,
			Kind = kind.Value,
			Faction = faction.Value,
			XKm = decimal.ToDouble(_assetX.Value),
			YKm = decimal.ToDouble(_assetY.Value),
			CommandRootAssetRequestId = (_assetCommandRoot.SelectedItem as BudgetScenarioRelationOption)?.RequestId,
			PowerSourceAssetRequestId = (_assetPowerSource.SelectedItem as BudgetScenarioRelationOption)?.RequestId,
			InitialHeadingDegrees = headingDegrees,
			InitialAirState = initialAirState,
			InitialSensorState = initialSensorState,
			InitialAutoControlEnabled = initialAutoControlEnabled
		};
		asset.InitialHealthFraction = initialHealthPercent / 100.0;
		if (kind.Value == BudgetScenarioAssetKind.PurchasedBattery)
		{
			if (_assetDefinition.SelectedItem is not BudgetScenarioBatteryOption battery)
			{
				SetStatus("请选择 Core 目录中的防空编组。", failed: true);
				return;
			}
			if (!string.IsNullOrWhiteSpace(_assetLoadout.Text))
			{
				SetStatus("防空编组由 Core 编组模板定义，不能额外指定单位挂载。", failed: true);
				return;
			}
			if (headingDegrees.HasValue)
			{
				SetStatus("防空编组由多个 Core 单位组成，不能设置单一航向；请编辑具体单位资产。", failed: true);
				return;
			}
			if (initialSensorState is not null)
			{
				SetStatus("防空编组由多个 Core 单位组成，不能设置单一雷达/ESM初态；请编辑具体单位资产。", failed: true);
				return;
			}
			if (initialAutoControlEnabled.HasValue)
			{
				SetStatus("防空编组由多个 Core 单位组成，不能设置单一控制模式；请编辑具体单位资产。", failed: true);
				return;
			}
			asset.BatteryTemplateId = battery.TemplateId;
		}
		else
		{
			if (_assetDefinition.SelectedItem is not BudgetScenarioUnitOption unit)
			{
				SetStatus("请选择 Core 单位目录中的有效型号。", failed: true);
				return;
			}
			if (initialAutoControlEnabled == false && faction.Value != _session.PlayerFaction)
			{
				SetStatus("玩家手动指挥初态只能用于玩家阵营；敌方单位必须保持 Core 自动控制。", failed: true);
				return;
			}
			if (!TryParseLoadout(_assetLoadout.Text, out List<LoadoutEntry> loadout, out string parseReason))
			{
				SetStatus("初始挂载格式无效：" + parseReason, failed: true);
				return;
			}
			if (initialAirState is not null && !_session.SupportsInitialAirState(unit.DefinitionId))
			{
				SetStatus("初始飞行状态只能设置在飞机或直升机资产上。", failed: true);
				return;
			}
			if (initialRadarEmissionEnabled.HasValue && !_session.SupportsInitialRadarEmissionState(unit.DefinitionId))
			{
				SetStatus("该型号没有可控主动雷达，不能设置初始雷达发射状态。", failed: true);
				return;
			}
			if (initialEsmEnabled.HasValue && !_session.SupportsInitialEsmState(unit.DefinitionId))
			{
				SetStatus("该型号没有 Core ESM/RWR 接收能力，不能设置初始 ESM 状态。", failed: true);
				return;
			}
			asset.DefinitionId = unit.DefinitionId;
			asset.InitialLoadout = loadout;
		}

		List<BudgetScenarioInitialAsset> candidate = _session.GetInitialAssets().ToList();
		int existingIndex = _selectedAssetRequestId is null ? -1
			: candidate.FindIndex(item => item.RequestId == _selectedAssetRequestId);
		if (existingIndex >= 0)
			candidate[existingIndex] = asset;
		else
			candidate.Add(asset);
		if (!_session.TryReplaceInitialAssets(candidate, out string reason))
		{
			SetStatus("初始资产未应用；当前草稿保持不变：" + reason, failed: true);
			return;
		}
		_dirty = true;
		_selectedAssetRequestId = requestId;
		LoadScenarioDataViews(reloadObjectiveDraft: false);
		SelectAsset(requestId);
		SetStatus("初始资产已通过 Core 模板与正式场景工厂验证；仍需发布为新版本。", failed: false);
	}

	private void RemoveInitialAsset()
	{
		if (_session is null || _selectedAssetRequestId is null)
			return;
		List<BudgetScenarioInitialAsset> candidate = _session.GetInitialAssets()
			.Where(asset => asset.RequestId != _selectedAssetRequestId).ToList();
		if (!_session.TryReplaceInitialAssets(candidate, out string reason))
		{
			SetStatus("资产未删除；仍被任务、目标或事件引用的资产必须先解除引用：" + reason, failed: true);
			return;
		}
		_dirty = true;
		_selectedAssetRequestId = null;
		LoadScenarioDataViews(reloadObjectiveDraft: false);
		SetStatus("初始资产已从草稿删除；原始关卡版本未改变。", failed: false);
	}

	private void DuplicateSelectedInitialAssetGroup()
	{
		if (_session is null)
			return;
		string[] selectedRequestIds = _assetGrid.SelectedRows.Cast<DataGridViewRow>()
			.Select(row => row.Tag as string).Where(id => !string.IsNullOrWhiteSpace(id))
			.Cast<string>().Distinct(StringComparer.Ordinal).ToArray();
		if (!_session.TryCloneInitialAssetGroup(selectedRequestIds,
			decimal.ToDouble(_assetCopyOffsetX.Value), decimal.ToDouble(_assetCopyOffsetY.Value),
			out IReadOnlyList<string> clonedRequestIds, out string reason))
		{
			SetStatus("未复制资产组；原草稿保持不变：" + reason, failed: true);
			return;
		}

		_dirty = true;
		LoadScenarioDataViews(reloadObjectiveDraft: false);
		if (clonedRequestIds.Count > 0)
			SelectAsset(clonedRequestIds[0]);
		BudgetScenarioPlacementPreview preview = _initialAssetPlacementPreview
			?? _session.GetInitialAssetPlacementPreview();
		if (!preview.IsValid)
			SetStatus("已复制为新身份；复制范围外的关系未继承，请按预览补齐："
				+ string.Join("；", preview.ValidationIssues), failed: true);
		else
			SetStatus($"已复制 {clonedRequestIds.Count} 项并生成独立身份；组内关系已重绑，Core 预览校验通过。", failed: false);
	}

	private void RefreshInitialAssetPlacementPreview()
	{
		if (_session is null)
		{
			_initialAssetPlacementPreview = null;
			_assetPlacementPreview.Clear();
			_copyAssetGroup.Enabled = false;
			return;
		}

		BudgetScenarioPlacementPreview preview = _session.GetInitialAssetPlacementPreview();
		_initialAssetPlacementPreview = preview;
		List<string> lines =
		[
			$"资产 {preview.AssetCount} 项 / Core 实体 {preview.UnitCount} 个",
			$"按当前成本目录估值：${preview.EstimatedCompositionValueUsd:N0}；预算采购：${preview.InitialPurchaseCostUsd:N0}",
			$"阵地组 {preview.CommandGroupCount} 个；已验证直接供电边 {preview.DirectPowerConnectionCount} 条",
			"完整组成：" + (preview.Composition.Count == 0 ? "无" : string.Join("；",
				preview.Composition.Select(item => $"{item.Name} × {item.Count}")))
		];
		if (preview.Relationships.Count > 0)
			lines.Add("关系：" + string.Join("；", preview.Relationships));
		if (preview.LogisticsNeeds.Count > 0)
			lines.Add("补给需求：" + string.Join("；", preview.LogisticsNeeds.Select(need =>
				$"{need.Name} × {need.Quantity} {need.CountUnitLabel}"
				+ (double.IsFinite(need.GrossMassKg) ? $"（{need.GrossMassKg:0.###} kg）" : "（质量未建模）")
				+ $" — {need.Purpose}")));
		lines.Add(preview.IsValid
			? "Core 关系/地图/部署/任务校验：通过"
			: "Core 校验问题：" + string.Join("；", preview.ValidationIssues));
		_assetPlacementPreview.Text = string.Join(Environment.NewLine, lines);
		_copyAssetGroup.Enabled = _assetGrid.SelectedRows.Count > 0;
	}

	private void RefreshInitialAssetCanvas()
	{
		if (_loading)
			return;
		if (_session is null)
		{
			_assetCanvas.SetScene(0.0, 0.0, Array.Empty<BudgetScenarioInitialAsset>(), null,
				null, null, null, 1, false, null, false);
			_applyAssetMapPosition.Enabled = false;
			return;
		}

		double? draftXKm = _assetKind.SelectedItem is null ? null : decimal.ToDouble(_assetX.Value);
		double? draftYKm = _assetKind.SelectedItem is null ? null : decimal.ToDouble(_assetY.Value);
		BudgetScenarioInitialAsset? selected = _selectedAssetRequestId is null ? null
			: _session.GetInitialAssets().FirstOrDefault(asset => asset.RequestId == _selectedAssetRequestId);
		_applyAssetMapPosition.Enabled = selected is not null
			&& (Math.Abs(selected.XKm - decimal.ToDouble(_assetX.Value)) > 1e-9
				|| Math.Abs(selected.YKm - decimal.ToDouble(_assetY.Value)) > 1e-9);
		bool editEventTaskWaypoint = _editEventTaskWaypointOnMap.Checked;
		BudgetScenarioInitialAiTask? selectedTask = editEventTaskWaypoint
			? GetEventTaskMapPreview() : GetTaskMapPreview();
		int waypointIndex = decimal.ToInt32(_mapTaskWaypointIndex.Value);
		bool editTaskWaypoint = (_editTaskWaypointOnMap.Checked || editEventTaskWaypoint) && selectedTask is not null
			&& waypointIndex <= ScenarioMapTaskEditing.GetWaypointCount(selectedTask);
		editEventTaskWaypoint &= editTaskWaypoint;
		if (editTaskWaypoint)
			draftXKm = draftYKm = null;
		_assetCanvas.SetScene(_session.MapWidthKm, _session.MapHeightKm,
			_session.GetInitialAssets(), _selectedAssetRequestId, draftXKm, draftYKm,
			selectedTask, waypointIndex, editTaskWaypoint,
			(_objectiveAsset.SelectedItem as BudgetScenarioObjectiveAssetOption)?.RequestId,
			_selectObjectiveTargetOnMap.Checked, editEventTaskWaypoint);
	}

	private void SelectAsset(string requestId)
	{
		_assetGrid.ClearSelection();
		foreach (DataGridViewRow row in _assetGrid.Rows)
			if (row.Tag as string == requestId)
			{
				row.Selected = true;
				_assetGrid.CurrentCell = row.Cells[0];
				SelectAssetRow();
				return;
		}
	}

	private void HandleMapAssetSelected(string requestId)
	{
		if (!_selectObjectiveTargetOnMap.Checked)
		{
			SelectAsset(requestId);
			return;
		}
		if (_objectiveKind.SelectedItem is not ObjectiveKindChoice kind
			|| kind.Value is not (BudgetScenarioObjectiveKind.DestroyAsset
				or BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime))
		{
			SetStatus("当前胜负条件不引用单个资产；目标未更改。", failed: true);
			return;
		}
		BudgetScenarioObjectiveAssetOption? option = ScenarioMapTaskEditing.FindObjectiveTargetOption(
			_objectiveAsset.Items.Cast<BudgetScenarioObjectiveAssetOption>(), requestId);
		if (option is null)
		{
			SetStatus("所点资产不属于当前胜负目标可引用的合法阵营资产；目标未更改。", failed: true);
			return;
		}
		UpdateObjectiveInputs(option.RequestId);
		RefreshInitialAssetCanvas();
		SetStatus($"已将地图资产 {option.RequestId} 填入所选胜负目标；点击“应用目标”后由 Core 校验并写入关卡草稿。", failed: false);
	}

	private void SelectObjectiveRow()
	{
		if (_loading || _session is null || _objectiveGrid.CurrentRow?.Tag is not string objectiveId
			|| _objectiveVictoryFaction.SelectedItem is not FactionChoice faction)
			return;
		if (!_objectiveDraft.TryGetValue(faction.Value, out List<BudgetScenarioObjective>? objectives))
			return;
		BudgetScenarioObjective? objective = objectives.FirstOrDefault(candidate => candidate.Id == objectiveId);
		if (objective is null)
			return;
		_selectedObjectiveId = objective.Id;
		_loading = true;
		try
		{
			_objectiveId.Text = objective.Id;
			_objectiveMode.SelectedItem = _objectiveMode.Items.Cast<ObjectiveModeChoice>()
				.FirstOrDefault(choice => choice.Value == _objectiveModes.GetValueOrDefault(faction.Value));
			_objectiveKind.SelectedItem = _objectiveKind.Items.Cast<ObjectiveKindChoice>()
				.FirstOrDefault(choice => choice.Value == objective.Kind);
			_objectiveTime.Value = Math.Clamp((decimal)objective.RequiredSimulationSeconds,
				_objectiveTime.Minimum, _objectiveTime.Maximum);
			_objectiveTargetFaction.SelectedItem = _objectiveTargetFaction.Items.Cast<FactionChoice>()
				.FirstOrDefault(choice => choice.Value == objective.TargetFaction);
		}
		finally { _loading = false; }
		UpdateObjectiveInputs(objective.AssetRequestId, objective.TargetFaction);
	}

	private void UpdateObjectiveInputs(string? assetRequestId = null, Faction? targetFaction = null)
	{
		if (_loading)
			return;
		if (_objectiveVictoryFaction.SelectedItem is not FactionChoice faction
			|| _objectiveKind.SelectedItem is not ObjectiveKindChoice kind || _session is null)
		{
			_applyObjective.Enabled = false;
			_applyObjectiveSets.Enabled = false;
			_removeObjective.Enabled = false;
			_objectiveAsset.Enabled = false;
			_selectObjectiveTargetOnMap.Enabled = false;
			_selectObjectiveTargetOnMap.Checked = false;
			_objectiveTargetFaction.Enabled = false;
			_objectiveTime.Enabled = false;
			return;
		}
		bool usesAsset = kind.Value is BudgetScenarioObjectiveKind.DestroyAsset
			or BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime;
		bool usesTime = kind.Value == BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime;
		_loading = true;
		try
		{
			_objectiveAsset.Items.Clear();
			if (usesAsset)
				foreach (BudgetScenarioObjectiveAssetOption option in _session.GetObjectiveAssetOptions(faction.Value, kind.Value))
					_objectiveAsset.Items.Add(option);
			_objectiveAsset.SelectedItem = _objectiveAsset.Items.Cast<BudgetScenarioObjectiveAssetOption>()
				.FirstOrDefault(option => option.RequestId == assetRequestId);
			if (kind.Value == BudgetScenarioObjectiveKind.EliminateFaction)
			{
				Faction enemy = faction.Value == Faction.Attacker ? Faction.Defender : Faction.Attacker;
				_objectiveTargetFaction.SelectedItem = _objectiveTargetFaction.Items.Cast<FactionChoice>()
					.FirstOrDefault(choice => choice.Value == (targetFaction ?? enemy));
			}
		}
		finally { _loading = false; }
		_objectiveAsset.Enabled = usesAsset;
		_selectObjectiveTargetOnMap.Enabled = _session is not null && usesAsset
			&& _selectedObjectiveId is not null && _objectiveAsset.Items.Count > 0;
		if (!_selectObjectiveTargetOnMap.Enabled && _selectObjectiveTargetOnMap.Checked)
			_selectObjectiveTargetOnMap.Checked = false;
		_objectiveTargetFaction.Enabled = kind.Value == BudgetScenarioObjectiveKind.EliminateFaction;
		_objectiveTime.Enabled = usesTime;
		_applyObjective.Enabled = _session is not null && (!usesAsset || _objectiveAsset.SelectedItem is BudgetScenarioObjectiveAssetOption)
			&& (kind.Value != BudgetScenarioObjectiveKind.EliminateFaction
				|| _objectiveTargetFaction.SelectedItem is FactionChoice target && target.Value != faction.Value);
		_removeObjective.Enabled = _selectedObjectiveId is not null;
		_applyObjectiveSets.Enabled = _session is not null;
		RefreshInitialAssetCanvas();
	}

	private void SelectObjective(string objectiveId)
	{
		foreach (DataGridViewRow row in _objectiveGrid.Rows)
			if (row.Tag as string == objectiveId)
			{
				row.Selected = true;
				_objectiveGrid.CurrentCell = row.Cells[0];
				SelectObjectiveRow();
				return;
			}
	}

	private void StageObjective()
	{
		if (_session is null || _objectiveVictoryFaction.SelectedItem is not FactionChoice faction
			|| _objectiveKind.SelectedItem is not ObjectiveKindChoice kind
			|| _objectiveMode.SelectedItem is not ObjectiveModeChoice mode)
			return;
		var objective = new BudgetScenarioObjective
		{
			Id = _objectiveId.Text.Trim(),
			Kind = kind.Value,
			RequiredSimulationSeconds = kind.Value == BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime
				? decimal.ToDouble(_objectiveTime.Value) : 0.0
		};
		if (kind.Value is BudgetScenarioObjectiveKind.DestroyAsset or BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime)
		{
			if (_objectiveAsset.SelectedItem is not BudgetScenarioObjectiveAssetOption asset)
			{
				SetStatus("所选目标类型没有可引用的己方/敌方初始授予资产。", failed: true);
				return;
			}
			objective.AssetRequestId = asset.RequestId;
		}
		else if (kind.Value == BudgetScenarioObjectiveKind.EliminateFaction
			&& _objectiveTargetFaction.SelectedItem is FactionChoice targetFaction)
			objective.TargetFaction = targetFaction.Value;

		List<BudgetScenarioObjective> conditions = _objectiveDraft[faction.Value];
		List<BudgetScenarioObjective> candidate = conditions.Select(CloneObjective).ToList();
		int existingIndex = _selectedObjectiveId is null ? -1
			: candidate.FindIndex(item => item.Id == _selectedObjectiveId);
		if (existingIndex >= 0)
			candidate[existingIndex] = objective;
		else
			candidate.Add(objective);
		if (_objectiveDraft.Any(pair => pair.Key != faction.Value
			&& pair.Value.Any(item => item.Id == objective.Id))
			|| candidate.Count(item => item.Id == objective.Id) > 1)
		{
			SetStatus("胜负目标 ID 必须在双方目标组中全局唯一。", failed: true);
			return;
		}
		_objectiveDraft[faction.Value] = candidate;
		_objectiveModes[faction.Value] = mode.Value;
		_selectedObjectiveId = objective.Id;
		_dirty = true;
		LoadObjectiveGridForFaction(faction.Value);
		SelectObjective(objective.Id);
		SetStatus("目标条件已暂存；点击“应用双方胜负目标”后才会写入经 Core 验证的关卡草稿。", failed: false);
	}

	private void RemoveObjective()
	{
		if (_selectedObjectiveId is null || _objectiveVictoryFaction.SelectedItem is not FactionChoice faction)
			return;
		_objectiveDraft[faction.Value].RemoveAll(objective => objective.Id == _selectedObjectiveId);
		_selectedObjectiveId = null;
		_objectiveId.Clear();
		_dirty = true;
		LoadObjectiveGridForFaction(faction.Value);
		UpdateObjectiveInputs();
		SetStatus("目标条件已从作者草稿暂存删除；需应用双方目标后才进入 Core 草稿。", failed: false);
	}

	private void ApplyObjectiveSets()
	{
		if (_session is null)
			return;
		BudgetScenarioObjectiveSet[] candidate = _objectiveDraft.Values.All(conditions => conditions.Count == 0)
			? Array.Empty<BudgetScenarioObjectiveSet>()
			: Enum.GetValues<Faction>().Select(faction => new BudgetScenarioObjectiveSet
			{
				VictoryFaction = faction,
				CompletionMode = _objectiveModes[faction],
				Conditions = _objectiveDraft[faction].Select(CloneObjective).ToList()
			}).ToArray();
		if (!_session.TryReplaceMissionObjectiveSets(candidate, out string reason))
		{
			SetStatus("双方胜负目标未应用；Core 校验失败，已应用规则保持不变：" + reason, failed: true);
			return;
		}
		_dirty = true;
		string? selectedEventObjectiveId = (_reinforcementObjective.SelectedItem as BudgetScenarioEventObjectiveOption)?.ObjectiveId;
		LoadEventObjectiveChoices(selectedEventObjectiveId);
		SetStatus("双方胜负目标已通过 Core 和正式场景工厂验证；尚未发布为新版本。", failed: false);
	}

	private void StageObjectiveMode()
	{
		if (_loading || _session is null || _objectiveVictoryFaction.SelectedItem is not FactionChoice faction
			|| _objectiveMode.SelectedItem is not ObjectiveModeChoice mode)
			return;
		_objectiveModes[faction.Value] = mode.Value;
		_dirty = true;
		LoadObjectiveGridForFaction(faction.Value);
		UpdateObjectiveInputs();
	}

	private void ApplyScenarioRules()
	{
		if (_session is null || _playerFaction.SelectedItem is not FactionChoice playerFaction
			|| _recommendedDifficulty.SelectedItem is not BudgetScenarioDifficultyOption recommendedDifficulty)
			return;
		_deploymentZones.EndEdit();
		var zones = new List<BudgetDeploymentZone>();
		foreach (DataGridViewRow row in _deploymentZones.Rows)
		{
			if (row.IsNewRow)
				continue;
			if (!Enum.TryParse(row.Cells[0].Value?.ToString(), ignoreCase: false, out Faction faction)
				|| !TryReadCoordinateCell(row.Cells[1].Value, out double minX)
				|| !TryReadCoordinateCell(row.Cells[2].Value, out double maxX)
				|| !TryReadCoordinateCell(row.Cells[3].Value, out double minY)
				|| !TryReadCoordinateCell(row.Cells[4].Value, out double maxY))
			{
				SetStatus("部署区表格包含无效阵营或坐标；坐标必须是有限公里数。", failed: true);
				return;
			}
			zones.Add(new BudgetDeploymentZone
			{
				Faction = faction,
				MinimumXKm = minX,
				MaximumXKm = maxX,
				MinimumYKm = minY,
				MaximumYKm = maxY
			});
		}
		string[] allowed = _allowedUnits.CheckedItems.OfType<BudgetScenarioUnitOption>()
			.Select(option => option.DefinitionId).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		if (!_session.TryReplaceScenarioRules(_briefing.Text, _playerObjectiveText.Text,
			playerFaction.Value, decimal.ToInt64(_defenderBudget.Value), decimal.ToInt64(_attackerBudget.Value),
			allowed, zones, decimal.ToInt32(_preparationPurchaseRefundPercent.Value),
		recommendedDifficulty.Value, out string reason))
		{
			SetStatus("关卡规则未应用；现有草稿规则保持不变：" + reason, failed: true);
			return;
		}
		_dirty = true;
		LoadScenarioDataViews(reloadObjectiveDraft: false);
		SetStatus("Core 已校验预算、阵营、推荐难度、退款、许可目录、部署区及文本规则。推荐难度只作作者标注，不修改模拟参数。", failed: false);
	}

	private void EditTechnologyTree()
	{
		if (_session is null)
			return;
		using var dialog = new BudgetTechnologyTreeAuthoringDialog(_session);
		if (dialog.ShowDialog(this) != DialogResult.OK)
			return;

		_dirty = true;
		LoadScenarioDataViews(reloadObjectiveDraft: false);
		RefreshValidationReport(force: true);
		UpdateHistoryControls();
		SetStatus("科技树与双方开局规则已作为单一可撤销事务通过 Core 作者校验；源包未被覆盖，发布时将创建新版本。", failed: false);
	}

	internal bool ApplyRecommendedDifficultyForSelfTest(BudgetScenarioDifficulty difficulty, out string reason)
	{
		if (_session is null || !Enum.IsDefined(typeof(BudgetScenarioDifficulty), difficulty))
		{
			reason = "作者窗未绑定草稿或推荐难度值无效。";
			return false;
		}
		_recommendedDifficulty.SelectedItem = _recommendedDifficulty.Items.Cast<BudgetScenarioDifficultyOption>()
			.FirstOrDefault(option => option.Value == difficulty);
		ApplyScenarioRules();
		bool applied = _session.RecommendedDifficulty == difficulty;
		reason = applied ? string.Empty : _status.Text;
		return applied;
	}

	internal bool BindDraftForSelfTest(BudgetScenarioAuthoringSession session, out string reason)
	{
		_session = session;
		_dirty = session.IsDirty;
		try
		{
			PopulateBattlefieldChoices();
			LoadScenarioDataViews();
			RefreshValidationReport(force: true);
			UpdateHistoryControls();
			int expectedAttackerObjectives = session.GetMissionObjectiveSets()
				.FirstOrDefault(set => set.VictoryFaction == Faction.Attacker)?.Conditions.Count ?? 0;
			bool dataBound = _assetGrid.Rows.Count == session.GetInitialAssets().Count
				&& _editorTabs.TabPages.Cast<TabPage>().Any(page => page.Text == "科技树与1980开局")
				&& _editTechnologyTree.Enabled
				&& (_session.GetTechnologyTreeRulesSnapshot() is null
					? _technologyTreeSummary.Text.Contains("未启用科技树", StringComparison.Ordinal)
					: _technologyTreeSummary.Text.Contains("Core 规则", StringComparison.Ordinal))
				&& _assetGrid.MultiSelect
				&& _assetGrid.Columns.Contains("commandRoot")
				&& _assetGrid.Columns.Contains("powerSource")
				&& _assetPlacementPreview.Text.Contains("完整组成：", StringComparison.Ordinal)
				&& _assetPlacementPreview.Text.Contains("Core 关系/地图/部署/任务校验：通过", StringComparison.Ordinal)
				&& _assetCanvas.AssetCount == session.GetInitialAssets().Count
				&& Math.Abs(_assetCanvas.MapWidthKm - session.MapWidthKm) < 1e-9
				&& Math.Abs(_assetCanvas.MapHeightKm - session.MapHeightKm) < 1e-9
				&& _assetCanvas.SelectedRequestId == session.GetInitialAssets()[0].RequestId
				&& _copyAssetGroup.Enabled
				&& _objectiveGrid.Rows.Count == expectedAttackerObjectives
				&& _reinforcementGrid.Rows.Count == session.GetReinforcementEvents().Count
				&& _reinforcementAction.Items.Count == Enum.GetValues<BudgetScenarioEventActionKind>().Length
				&& _reinforcementTrigger.Items.Count == Enum.GetValues<BudgetScenarioReinforcementTriggerKind>().Length
				&& _recommendedDifficulty.Items.Count == Enum.GetValues<BudgetScenarioDifficulty>().Length
				&& _reinforcementTriggerAsset.Items.Count == session.GetReinforcementConditionAssets().Count
				&& _reinforcementTriggerTask.Items.Count == session.GetTaskCompletionEventTriggers().Count
				&& _reinforcementTriggerEvent.Items.Count == session.GetEventCompletionTriggerOptions().Count
				&& _reinforcementCancelAsset.Items.Count == session.GetReinforcementConditionAssets().Count + 1
				&& _taskKind.Items.Count == Enum.GetValues<UnitMissionTaskKind>().Length
				&& _taskGrid.Rows.Count == session.GetInitialAiTasks().Count
				&& _reinforcementObjective.Items.Count == session.GetEventCompletionObjectives().Count
				&& decimal.ToInt32(_preparationPurchaseRefundPercent.Value) == session.PreparationPurchaseRefundPercent
				&& (_recommendedDifficulty.SelectedItem as BudgetScenarioDifficultyOption)?.Value == session.RecommendedDifficulty
				&& _allowedUnits.Items.Count >= session.GetAllowedUnitDefinitionIds().Count
				&& _deploymentZones.Rows.Cast<DataGridViewRow>().Count(row => !row.IsNewRow)
					== session.GetDeploymentZones().Count
				&& _assetKind.Items.Count == Enum.GetValues<BudgetScenarioAssetKind>().Length
				&& _assetInitialRadarEmission.Items.Count == 3
				&& _assetInitialEsm.Items.Count == 3
				&& _assetDefinition.Items.Cast<object>().Any(option => option is BudgetScenarioUnitOption unit
					&& unit.DefinitionId == "hq")
				&& _briefing.Text == session.ScenarioBriefing
				&& _playerObjectiveText.Text == session.PlayerObjective
				&& (_battlefieldMap.SelectedItem as BattlefieldChoice)?.SelectionKey == session.BattlefieldSelectionKey;
			if (session.GetInitialAiTasks().FirstOrDefault() is BudgetScenarioInitialAiTask expectedTask)
			{
				DataGridViewRow? row = _taskGrid.Rows.Cast<DataGridViewRow>()
					.FirstOrDefault(candidate => candidate.Tag as string == expectedTask.Id);
				if (row is null)
					dataBound = false;
				else
				{
					_taskGrid.CurrentCell = row.Cells[0];
					row.Selected = true;
					SelectTaskRow();
					dataBound &= _taskKind.SelectedItem is BudgetScenarioAiTaskKindOption selectedTaskKind
						&& selectedTaskKind.Kind == expectedTask.Kind
						&& decimal.ToDouble(_waypointX.Value) == expectedTask.WaypointXKm
						&& decimal.ToDouble(_waypointY.Value) == expectedTask.WaypointYKm
						&& decimal.ToDouble(_secondaryWaypointX.Value) == expectedTask.SecondaryWaypointXKm
						&& decimal.ToDouble(_secondaryWaypointY.Value) == expectedTask.SecondaryWaypointYKm
						&& (expectedTask.Kind != UnitMissionTaskKind.PatrolWithinArea
							|| decimal.ToDouble(_patrolRadius.Value) == expectedTask.PatrolRadiusKm);
				}
			}
			foreach (BudgetScenarioInitialAiTask expectedRouteTask in session.GetInitialAiTasks()
				.Where(task => task.Kind == UnitMissionTaskKind.FollowWaypointRoute))
			{
				DataGridViewRow? row = _taskGrid.Rows.Cast<DataGridViewRow>()
					.FirstOrDefault(candidate => candidate.Tag as string == expectedRouteTask.Id);
				if (row is null)
				{
					dataBound = false;
					continue;
				}
				_taskGrid.CurrentCell = row.Cells[0];
				row.Selected = true;
				SelectTaskRow();
				dataBound &= _taskKind.SelectedItem is BudgetScenarioAiTaskKindOption selectedRouteKind
					&& selectedRouteKind.Kind == UnitMissionTaskKind.FollowWaypointRoute
					&& _routeWaypoints.Text == FormatRouteWaypoints(expectedRouteTask.RouteWaypoints);
			}
			foreach (BudgetScenarioReinforcementEvent expectedEvent in session.GetReinforcementEvents())
			{
				DataGridViewRow? row = _reinforcementGrid.Rows.Cast<DataGridViewRow>()
					.FirstOrDefault(candidate => candidate.Tag as string == expectedEvent.Id);
				if (row is null)
				{
					dataBound = false;
					continue;
				}
				_reinforcementGrid.CurrentCell = row.Cells[0];
				row.Selected = true;
				SelectReinforcementRow();
				dataBound &= _reinforcementAction.SelectedItem is BudgetScenarioEventActionOption selectedAction
					&& selectedAction.Kind == expectedEvent.ActionKind
					&& _reinforcementActions.Items.Count == expectedEvent.Actions.Count
					&& _selectedReinforcementActionIndex == 0
					&& _reinforcementTrigger.SelectedItem is BudgetScenarioReinforcementTriggerOption selectedTrigger
					&& selectedTrigger.Kind == expectedEvent.TriggerKind
					&& decimal.ToInt32(_reinforcementMaximumOccurrences.Value) == expectedEvent.MaximumOccurrences
					&& decimal.ToDouble(_reinforcementRepeatInterval.Value) == expectedEvent.RepeatIntervalSeconds
					&& _reinforcementContinueAfterFailure.Checked == expectedEvent.ContinueAfterFailure;
				if (expectedEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted)
					dataBound &= _reinforcementTriggerTask.SelectedItem is BudgetScenarioTaskCompletionTriggerOption selectedTaskTrigger
						&& selectedTaskTrigger.TaskId == expectedEvent.TriggerMissionTaskId
						&& selectedTaskTrigger.AssetRequestId == expectedEvent.TriggerAssetRequestId;
				if (expectedEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted)
					dataBound &= _reinforcementTriggerEvent.SelectedItem is BudgetScenarioEventCompletionTriggerOption selectedEventTrigger
						&& selectedEventTrigger.EventId == expectedEvent.TriggerEventId;
				if (expectedEvent.ActionKind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint)
					dataBound &= _reinforcementAiActor.SelectedItem is BudgetScenarioEventAiActorOption selectedActor
						&& selectedActor.RequestId == expectedEvent.TargetAssetRequestId
						&& _reinforcementTaskKind.SelectedItem is BudgetScenarioAiTaskKindOption selectedEventTaskKind
						&& selectedEventTaskKind.Kind == expectedEvent.MissionTaskKind
						&& _reinforcementTaskId.Text == expectedEvent.MissionTaskId
						&& decimal.ToDouble(_reinforcementWaypointX.Value) == expectedEvent.MissionTaskWaypointXKm
						&& decimal.ToDouble(_reinforcementWaypointY.Value) == expectedEvent.MissionTaskWaypointYKm
						&& decimal.ToDouble(_reinforcementSecondaryWaypointX.Value)
							== expectedEvent.MissionTaskSecondaryWaypointXKm.GetValueOrDefault()
						&& decimal.ToDouble(_reinforcementSecondaryWaypointY.Value)
							== expectedEvent.MissionTaskSecondaryWaypointYKm.GetValueOrDefault()
						&& (expectedEvent.MissionTaskKind != UnitMissionTaskKind.PatrolWithinArea
							|| decimal.ToDouble(_reinforcementPatrolRadius.Value) == expectedEvent.MissionTaskPatrolRadiusKm)
						&& (expectedEvent.MissionTaskKind != UnitMissionTaskKind.FollowWaypointRoute
							|| _reinforcementRouteWaypoints.Text == FormatRouteWaypoints(expectedEvent.MissionTaskRouteWaypoints));
				if (expectedEvent.ActionKind == BudgetScenarioEventActionKind.CompleteMissionObjective)
					dataBound &= _reinforcementObjective.SelectedItem is BudgetScenarioEventObjectiveOption selectedObjective
						&& selectedObjective.ObjectiveId == expectedEvent.TargetObjectiveId
						&& selectedObjective.VictoryFaction == expectedEvent.Faction;
				if (expectedEvent.ActionKind == BudgetScenarioEventActionKind.GrantBudgetIncome)
					dataBound &= _reinforcementIncomeFaction.SelectedItem is BudgetScenarioIncomeFactionOption selectedIncomeFaction
						&& selectedIncomeFaction.Faction == expectedEvent.BudgetIncomeFaction
						&& decimal.ToInt64(_reinforcementIncomeAmount.Value) == expectedEvent.BudgetIncomeAmountUsd;
			}
			if (_objectiveGrid.Rows.Count > 0)
			{
				_objectiveGrid.CurrentCell = _objectiveGrid.Rows[0].Cells[0];
				_objectiveGrid.Rows[0].Selected = true;
				SelectObjectiveRow();
				BudgetScenarioObjective expected = session.GetMissionObjectiveSets()
					.Single(set => set.VictoryFaction == Faction.Attacker).Conditions[0];
				dataBound &= _objectiveKind.SelectedItem is ObjectiveKindChoice selectedKind
					&& selectedKind.Value == expected.Kind
					&& _objectiveId.Text == expected.Id;
			}
			UpdateHistoryControls();
			ScheduleRecoveryAfterDocumentChange();
			reason = dataBound ? string.Empty : "作者窗体没有呈现Core资产/组复制/指挥与供电关系/部署预览/目标/任务完成触发/事件动作/许可目录快照。";
			return dataBound;
		}
		catch (Exception exception)
		{
			reason = exception.Message;
			return false;
		}
	}

	internal bool ApplyPurchaseRefundPercentForSelfTest(int refundPercent, out string reason)
	{
		if (_session is null || refundPercent < 0 || refundPercent > 100)
		{
			reason = "作者窗体退款比例测试值必须在 0–100% 范围内。";
			return false;
		}
		_preparationPurchaseRefundPercent.Value = refundPercent;
		ApplyScenarioRules();
		bool applied = _session.PreparationPurchaseRefundPercent == refundPercent;
		reason = applied ? string.Empty : _status.Text;
		return applied;
	}

	internal bool UndoForSelfTest(out string reason)
	{
		if (!_undoDocument.Enabled)
		{
			reason = "作者窗撤销控件当前不可用。";
			return false;
		}
		UndoDocumentEdit();
		bool applied = _session?.CanRedo == true;
		reason = applied ? string.Empty : _status.Text;
		return applied;
	}

	internal bool RedoForSelfTest(out string reason)
	{
		if (!_redoDocument.Enabled)
		{
			reason = "作者窗重做控件当前不可用。";
			return false;
		}
		RedoDocumentEdit();
		bool applied = _session?.CanUndo == true;
		reason = applied ? string.Empty : _status.Text;
		return applied;
	}

	internal bool ApplyIncomeEventForSelfTest(string eventId, Faction beneficiaryFaction,
		long amountUsd, int maximumOccurrences, double repeatIntervalSeconds, out string reason)
		=> ApplyIncomeEventForSelfTest(eventId, beneficiaryFaction, amountUsd, maximumOccurrences,
			repeatIntervalSeconds, BudgetScenarioReinforcementTriggerKind.SimulationTime,
			null, null, null, out reason);

	internal bool ApplyIncomeEventForSelfTest(string eventId, Faction beneficiaryFaction,
		long amountUsd, int maximumOccurrences, double repeatIntervalSeconds,
		BudgetScenarioReinforcementTriggerKind triggerKind, string? triggerEventId,
		string? triggerTaskId, out string reason)
		=> ApplyIncomeEventForSelfTest(eventId, beneficiaryFaction, amountUsd, maximumOccurrences,
			repeatIntervalSeconds, triggerKind, triggerEventId, triggerTaskId, null, out reason);

	internal bool ApplyIncomeEventForSelfTest(string eventId, Faction beneficiaryFaction,
		long amountUsd, int maximumOccurrences, double repeatIntervalSeconds,
		BudgetScenarioReinforcementTriggerKind triggerKind, string? triggerEventId,
		string? triggerTaskId, string? triggerAssetRequestId, out string reason)
	{
		if (_session is null || string.IsNullOrWhiteSpace(eventId)
			|| amountUsd < 1 || amountUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd
			|| maximumOccurrences < 1 || maximumOccurrences > BudgetMatchScenarioFactory.MaximumScenarioReinforcementOccurrences
			|| !double.IsFinite(repeatIntervalSeconds) || repeatIntervalSeconds < 0.0
			|| (triggerKind switch
			{
				BudgetScenarioReinforcementTriggerKind.SimulationTime =>
					!string.IsNullOrWhiteSpace(triggerAssetRequestId)
					|| !string.IsNullOrWhiteSpace(triggerEventId) || !string.IsNullOrWhiteSpace(triggerTaskId),
				BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed =>
					string.IsNullOrWhiteSpace(triggerAssetRequestId)
					|| !string.IsNullOrWhiteSpace(triggerEventId) || !string.IsNullOrWhiteSpace(triggerTaskId),
				BudgetScenarioReinforcementTriggerKind.EventCompleted =>
					string.IsNullOrWhiteSpace(triggerEventId)
					|| !string.IsNullOrWhiteSpace(triggerAssetRequestId) || !string.IsNullOrWhiteSpace(triggerTaskId),
				BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted =>
					string.IsNullOrWhiteSpace(triggerTaskId)
					|| !string.IsNullOrWhiteSpace(triggerAssetRequestId) || !string.IsNullOrWhiteSpace(triggerEventId),
				_ => true
			}))
		{
			reason = "作者窗体收入测试参数无效。";
			return false;
		}
		_selectedReinforcementId = null;
		_selectedReinforcementActionIndex = -1;
		_reinforcementId.Text = eventId;
		_reinforcementActions.ClearSelected();
		_reinforcementAction.SelectedItem = _reinforcementAction.Items.Cast<BudgetScenarioEventActionOption>()
			.FirstOrDefault(option => option.Kind == BudgetScenarioEventActionKind.GrantBudgetIncome);
		_reinforcementTrigger.SelectedItem = _reinforcementTrigger.Items.Cast<BudgetScenarioReinforcementTriggerOption>()
			.FirstOrDefault(option => option.Kind == triggerKind);
		_reinforcementTime.Value = Math.Clamp(triggerKind == BudgetScenarioReinforcementTriggerKind.SimulationTime
			? 1M : 0M, _reinforcementTime.Minimum, _reinforcementTime.Maximum);
		_reinforcementTriggerEvent.SelectedItem = _reinforcementTriggerEvent.Items
			.Cast<BudgetScenarioEventCompletionTriggerOption>()
			.FirstOrDefault(option => option.EventId == triggerEventId);
		_reinforcementTriggerAsset.SelectedItem = _reinforcementTriggerAsset.Items
			.Cast<BudgetScenarioEventAssetOption>()
			.FirstOrDefault(option => option.RequestId == triggerAssetRequestId);
		_reinforcementTriggerTask.SelectedItem = _reinforcementTriggerTask.Items
			.Cast<BudgetScenarioTaskCompletionTriggerOption>()
			.FirstOrDefault(option => option.TaskId == triggerTaskId);
		_reinforcementIncomeFaction.SelectedItem = _reinforcementIncomeFaction.Items.Cast<BudgetScenarioIncomeFactionOption>()
			.FirstOrDefault(option => option.Faction == beneficiaryFaction);
		_reinforcementIncomeAmount.Value = Math.Clamp((decimal)amountUsd,
			_reinforcementIncomeAmount.Minimum, _reinforcementIncomeAmount.Maximum);
		_reinforcementMaximumOccurrences.Value = maximumOccurrences;
		_reinforcementRepeatInterval.Value = maximumOccurrences > 1
			? Math.Clamp((decimal)repeatIntervalSeconds, _reinforcementRepeatInterval.Minimum, _reinforcementRepeatInterval.Maximum)
			: 0M;
		_reinforcementContinueAfterFailure.Checked = false;
		_reinforcementCancelAsset.SelectedItem = _reinforcementCancelAsset.Items.Cast<BudgetScenarioEventAssetOption>()
			.FirstOrDefault(option => string.IsNullOrEmpty(option.RequestId));
		UpdateReinforcementControls();
		if (!_applyReinforcement.Enabled)
		{
			reason = "作者窗体未允许提交已配置的 Core 收入动作。";
			return false;
		}
		BudgetScenarioTaskCompletionTriggerOption? selectedTriggerTask =
			_reinforcementTriggerTask.SelectedItem as BudgetScenarioTaskCompletionTriggerOption;
		BudgetScenarioEventAssetOption? selectedTriggerAsset =
			_reinforcementTriggerAsset.SelectedItem as BudgetScenarioEventAssetOption;
		ApplyReinforcement();
		BudgetScenarioReinforcementEvent? authoredEvent = _session.GetReinforcementEvents()
			.SingleOrDefault(item => item.Id == eventId);
		bool success = authoredEvent is not null
			&& authoredEvent.TriggerKind == triggerKind
			&& authoredEvent.TriggerAtSimulationSeconds ==
				(triggerKind == BudgetScenarioReinforcementTriggerKind.SimulationTime ? 1.0 : 0.0)
			&& authoredEvent.TriggerEventId == (triggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
				? triggerEventId : string.Empty)
			&& authoredEvent.TriggerAssetRequestId == (triggerKind switch
			{
				BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed => selectedTriggerAsset?.RequestId,
				BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted => selectedTriggerTask?.AssetRequestId,
				_ => string.Empty
			})
			&& authoredEvent.TriggerMissionTaskId == (triggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
				? triggerTaskId : string.Empty)
			&& authoredEvent.Faction != _session.PlayerFaction
			&& authoredEvent.MaximumOccurrences == maximumOccurrences
			&& authoredEvent.RepeatIntervalSeconds == (maximumOccurrences > 1 ? repeatIntervalSeconds : 0.0)
			&& authoredEvent.Actions.Count == 1
			&& authoredEvent.Actions[0].Kind == BudgetScenarioEventActionKind.GrantBudgetIncome
			&& authoredEvent.Actions[0].BudgetIncomeFaction == beneficiaryFaction
			&& authoredEvent.Actions[0].BudgetIncomeAmountUsd == amountUsd;
		reason = success ? string.Empty : "作者窗体没有将收入事件写入统一场景草稿。";
		return success;
	}

	internal bool ApplyMissionTaskAircraftReinforcementForSelfTest(string eventId,
		string airportRequestId, string aircraftDefinitionId, string missionTaskId, out string reason)
		=> ApplyAircraftReinforcementEventForSelfTest(eventId, airportRequestId, aircraftDefinitionId,
			BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted, missionTaskId, null, out reason);

	internal bool ApplyDestroyedAssetAiTaskEventForSelfTest(string eventId, string triggerAssetRequestId,
		string actorRequestId, string missionTaskId, double waypointXKm, double waypointYKm, out string reason)
	{
		if (_session is null || string.IsNullOrWhiteSpace(eventId)
			|| string.IsNullOrWhiteSpace(triggerAssetRequestId)
			|| string.IsNullOrWhiteSpace(actorRequestId)
			|| string.IsNullOrWhiteSpace(missionTaskId)
			|| !double.IsFinite(waypointXKm) || !double.IsFinite(waypointYKm)
			|| waypointXKm < 0.0 || waypointXKm > _session.MapWidthKm
			|| waypointYKm < 0.0 || waypointYKm > _session.MapHeightKm)
		{
			reason = "初始资产摧毁 AI 改派自测参数无效。";
			return false;
		}
		_selectedReinforcementId = null;
		_selectedReinforcementActionIndex = -1;
		_reinforcementId.Text = eventId;
		_reinforcementActions.ClearSelected();
		_reinforcementAction.SelectedItem = _reinforcementAction.Items.Cast<BudgetScenarioEventActionOption>()
			.FirstOrDefault(option => option.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint);
		_reinforcementAiActor.SelectedItem = _reinforcementAiActor.Items.Cast<BudgetScenarioEventAiActorOption>()
			.FirstOrDefault(option => option.RequestId == actorRequestId);
		_reinforcementTaskKind.SelectedItem = _reinforcementTaskKind.Items.Cast<BudgetScenarioAiTaskKindOption>()
			.FirstOrDefault(option => option.Kind == UnitMissionTaskKind.MoveToWaypoint);
		_reinforcementTaskId.Text = missionTaskId;
		_reinforcementWaypointX.Value = Math.Clamp((decimal)waypointXKm,
			_reinforcementWaypointX.Minimum, _reinforcementWaypointX.Maximum);
		_reinforcementWaypointY.Value = Math.Clamp((decimal)waypointYKm,
			_reinforcementWaypointY.Minimum, _reinforcementWaypointY.Maximum);
		_reinforcementTrigger.SelectedItem = _reinforcementTrigger.Items.Cast<BudgetScenarioReinforcementTriggerOption>()
			.FirstOrDefault(option => option.Kind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed);
		_reinforcementTriggerAsset.SelectedItem = _reinforcementTriggerAsset.Items
			.Cast<BudgetScenarioEventAssetOption>()
			.FirstOrDefault(option => option.RequestId == triggerAssetRequestId);
		_reinforcementTriggerTask.SelectedIndex = -1;
		_reinforcementTriggerEvent.SelectedIndex = -1;
		_reinforcementTime.Value = 0M;
		_reinforcementMaximumOccurrences.Value = 1M;
		_reinforcementRepeatInterval.Value = 0M;
		_reinforcementContinueAfterFailure.Checked = false;
		_reinforcementCancelAsset.SelectedItem = _reinforcementCancelAsset.Items
			.Cast<BudgetScenarioEventAssetOption>()
			.FirstOrDefault(option => string.IsNullOrEmpty(option.RequestId));
		UpdateReinforcementControls();
		if (!_applyReinforcement.Enabled)
		{
			reason = "作者窗体未允许提交已配置的初始资产摧毁 AI 改派动作。";
			return false;
		}
		BudgetScenarioEventAiActorOption? selectedActor =
			_reinforcementAiActor.SelectedItem as BudgetScenarioEventAiActorOption;
		BudgetScenarioEventAssetOption? selectedTriggerAsset =
			_reinforcementTriggerAsset.SelectedItem as BudgetScenarioEventAssetOption;
		ApplyReinforcement();
		BudgetScenarioReinforcementEvent? authoredEvent = _session.GetReinforcementEvents()
			.SingleOrDefault(item => item.Id == eventId);
		BudgetScenarioEventAction? authoredAction = authoredEvent?.Actions.SingleOrDefault();
		bool success = authoredEvent is not null
			&& selectedActor is not null
			&& selectedTriggerAsset is not null
			&& authoredAction is not null
			&& authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
			&& authoredEvent.TriggerAssetRequestId == selectedTriggerAsset.RequestId
			&& authoredEvent.Faction == selectedActor.Faction
			&& authoredEvent.MaximumOccurrences == 1
			&& authoredEvent.RepeatIntervalSeconds == 0.0
			&& authoredAction.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
			&& authoredAction.TargetAssetRequestId == actorRequestId
			&& authoredAction.MissionTaskId == missionTaskId
			&& authoredAction.MissionTaskKind == UnitMissionTaskKind.MoveToWaypoint
			&& Math.Abs(authoredAction.MissionTaskWaypointXKm - waypointXKm) <= 1e-9
			&& Math.Abs(authoredAction.MissionTaskWaypointYKm - waypointYKm) <= 1e-9;
		reason = success ? string.Empty : _status.Text;
		return success;
	}

	internal bool ApplyObjectiveCompletionEventForSelfTest(string eventId, string objectiveId,
		BudgetScenarioReinforcementTriggerKind triggerKind, string? triggerAssetRequestId,
		string? triggerEventId, out string reason)
	{
		bool validTrigger = triggerKind switch
		{
			BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed =>
				!string.IsNullOrWhiteSpace(triggerAssetRequestId) && string.IsNullOrWhiteSpace(triggerEventId),
			BudgetScenarioReinforcementTriggerKind.EventCompleted =>
				!string.IsNullOrWhiteSpace(triggerEventId) && string.IsNullOrWhiteSpace(triggerAssetRequestId),
			_ => false
		};
		if (_session is null || string.IsNullOrWhiteSpace(eventId)
			|| string.IsNullOrWhiteSpace(objectiveId) || !validTrigger)
		{
			reason = "事件目标完成自测参数无效。";
			return false;
		}
		_selectedReinforcementId = null;
		_selectedReinforcementActionIndex = -1;
		_reinforcementId.Text = eventId;
		_reinforcementActions.ClearSelected();
		_reinforcementAction.SelectedItem = _reinforcementAction.Items.Cast<BudgetScenarioEventActionOption>()
			.FirstOrDefault(option => option.Kind == BudgetScenarioEventActionKind.CompleteMissionObjective);
		_reinforcementObjective.SelectedItem = _reinforcementObjective.Items
			.Cast<BudgetScenarioEventObjectiveOption>()
			.FirstOrDefault(option => option.ObjectiveId == objectiveId);
		_reinforcementTrigger.SelectedItem = _reinforcementTrigger.Items.Cast<BudgetScenarioReinforcementTriggerOption>()
			.FirstOrDefault(option => option.Kind == triggerKind);
		_reinforcementTriggerAsset.SelectedItem = _reinforcementTriggerAsset.Items
			.Cast<BudgetScenarioEventAssetOption>()
			.FirstOrDefault(option => option.RequestId == triggerAssetRequestId);
		_reinforcementTriggerEvent.SelectedItem = _reinforcementTriggerEvent.Items
			.Cast<BudgetScenarioEventCompletionTriggerOption>()
			.FirstOrDefault(option => option.EventId == triggerEventId);
		_reinforcementTriggerTask.SelectedIndex = -1;
		_reinforcementTime.Value = 0M;
		_reinforcementMaximumOccurrences.Value = 1M;
		_reinforcementRepeatInterval.Value = 0M;
		_reinforcementContinueAfterFailure.Checked = false;
		_reinforcementCancelAsset.SelectedItem = _reinforcementCancelAsset.Items
			.Cast<BudgetScenarioEventAssetOption>()
			.FirstOrDefault(option => string.IsNullOrEmpty(option.RequestId));
		UpdateReinforcementControls();
		if (!_applyReinforcement.Enabled)
		{
			reason = "作者窗体未允许提交已配置的事件目标完成动作。";
			return false;
		}
		BudgetScenarioEventObjectiveOption? selectedObjective =
			_reinforcementObjective.SelectedItem as BudgetScenarioEventObjectiveOption;
		BudgetScenarioEventAssetOption? selectedTriggerAsset =
			_reinforcementTriggerAsset.SelectedItem as BudgetScenarioEventAssetOption;
		BudgetScenarioEventCompletionTriggerOption? selectedTriggerEvent =
			_reinforcementTriggerEvent.SelectedItem as BudgetScenarioEventCompletionTriggerOption;
		ApplyReinforcement();
		BudgetScenarioReinforcementEvent? authoredEvent = _session.GetReinforcementEvents()
			.SingleOrDefault(item => item.Id == eventId);
		BudgetScenarioEventAction? authoredAction = authoredEvent?.Actions.SingleOrDefault();
		bool success = authoredEvent is not null
			&& authoredAction is not null
			&& selectedObjective is not null
			&& authoredEvent.TriggerKind == triggerKind
			&& authoredEvent.TriggerAssetRequestId == (triggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
				? selectedTriggerAsset?.RequestId : string.Empty)
			&& authoredEvent.TriggerEventId == (triggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
				? selectedTriggerEvent?.EventId : string.Empty)
			&& authoredEvent.Faction == selectedObjective.VictoryFaction
			&& authoredEvent.Actions.Count == 1
			&& authoredAction.Kind == BudgetScenarioEventActionKind.CompleteMissionObjective
			&& authoredAction.TargetObjectiveId == selectedObjective.ObjectiveId;
		reason = success ? string.Empty : _status.Text;
		return success;
	}

	internal bool ApplyEventCompletedAircraftReinforcementForSelfTest(string eventId,
		string airportRequestId, string aircraftDefinitionId, string triggerEventId, out string reason)
		=> ApplyAircraftReinforcementEventForSelfTest(eventId, airportRequestId, aircraftDefinitionId,
			BudgetScenarioReinforcementTriggerKind.EventCompleted, null, triggerEventId, out reason);

	private bool ApplyAircraftReinforcementEventForSelfTest(string eventId,
		string airportRequestId, string aircraftDefinitionId,
		BudgetScenarioReinforcementTriggerKind triggerKind, string? triggerTaskId,
		string? triggerEventId, out string reason)
	{
		if (_session is null || string.IsNullOrWhiteSpace(eventId)
			|| string.IsNullOrWhiteSpace(airportRequestId)
			|| string.IsNullOrWhiteSpace(aircraftDefinitionId)
			|| (triggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
				? string.IsNullOrWhiteSpace(triggerTaskId) || !string.IsNullOrWhiteSpace(triggerEventId)
				: triggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
					? string.IsNullOrWhiteSpace(triggerEventId) || !string.IsNullOrWhiteSpace(triggerTaskId)
					: true))
		{
			reason = "作者窗体机场增援自测参数无效。";
			return false;
		}
		_selectedReinforcementId = null;
		_selectedReinforcementActionIndex = -1;
		_reinforcementId.Text = eventId;
		_reinforcementActions.ClearSelected();
		_reinforcementAction.SelectedItem = _reinforcementAction.Items.Cast<BudgetScenarioEventActionOption>()
			.FirstOrDefault(option => option.Kind == BudgetScenarioEventActionKind.AircraftReinforcement);
		_reinforcementAirport.SelectedItem = _reinforcementAirport.Items.Cast<BudgetScenarioAirportOption>()
			.FirstOrDefault(option => option.RequestId == airportRequestId);
		_reinforcementAircraft.SelectedItem = _reinforcementAircraft.Items.Cast<BudgetScenarioAircraftOption>()
			.FirstOrDefault(option => string.Equals(option.DefinitionId, aircraftDefinitionId,
				StringComparison.OrdinalIgnoreCase));
		_reinforcementTrigger.SelectedItem = _reinforcementTrigger.Items.Cast<BudgetScenarioReinforcementTriggerOption>()
			.FirstOrDefault(option => option.Kind == triggerKind);
		_reinforcementTriggerEvent.SelectedItem = _reinforcementTriggerEvent.Items
			.Cast<BudgetScenarioEventCompletionTriggerOption>()
			.FirstOrDefault(option => option.EventId == triggerEventId);
		_reinforcementTriggerAsset.SelectedIndex = -1;
		_reinforcementTriggerTask.SelectedItem = _reinforcementTriggerTask.Items
			.Cast<BudgetScenarioTaskCompletionTriggerOption>()
			.FirstOrDefault(option => option.TaskId == triggerTaskId);
		_reinforcementTime.Value = 0M;
		_reinforcementMaximumOccurrences.Value = 1M;
		_reinforcementRepeatInterval.Value = 0M;
		_reinforcementContinueAfterFailure.Checked = false;
		_reinforcementCancelAsset.SelectedItem = _reinforcementCancelAsset.Items.Cast<BudgetScenarioEventAssetOption>()
			.FirstOrDefault(option => string.IsNullOrEmpty(option.RequestId));
		UpdateReinforcementControls();
		if (!_applyReinforcement.Enabled)
		{
			reason = "作者窗体未允许提交该同阵营任务触发的付费机场增援。";
			return false;
		}
		BudgetScenarioAirportOption? selectedAirport = _reinforcementAirport.SelectedItem as BudgetScenarioAirportOption;
		BudgetScenarioAircraftOption? selectedAircraft = _reinforcementAircraft.SelectedItem as BudgetScenarioAircraftOption;
		BudgetScenarioTaskCompletionTriggerOption? selectedTask =
			_reinforcementTriggerTask.SelectedItem as BudgetScenarioTaskCompletionTriggerOption;
		BudgetScenarioEventCompletionTriggerOption? selectedEvent =
			_reinforcementTriggerEvent.SelectedItem as BudgetScenarioEventCompletionTriggerOption;
		ApplyReinforcement();
		BudgetScenarioReinforcementEvent? authoredEvent = _session.GetReinforcementEvents()
			.SingleOrDefault(item => item.Id == eventId);
		bool success = authoredEvent is not null
			&& selectedAirport is not null
			&& selectedAircraft is not null
			&& authoredEvent.Faction == selectedAirport.Faction
			&& authoredEvent.TriggerKind == triggerKind
			&& authoredEvent.TriggerAssetRequestId == (triggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
				? selectedTask?.AssetRequestId : string.Empty)
			&& authoredEvent.TriggerMissionTaskId == (triggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
				? triggerTaskId : string.Empty)
			&& authoredEvent.TriggerEventId == (triggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
				? selectedEvent?.EventId : string.Empty)
			&& authoredEvent.MaximumOccurrences == 1
			&& authoredEvent.RepeatIntervalSeconds == 0.0
			&& authoredEvent.Actions.Count == 1
			&& authoredEvent.Actions[0].Kind == BudgetScenarioEventActionKind.AircraftReinforcement
			&& authoredEvent.Actions[0].EntryAirportAssetRequestId == airportRequestId
			&& string.Equals(authoredEvent.Actions[0].AircraftDefinitionId, aircraftDefinitionId,
				StringComparison.OrdinalIgnoreCase);
		reason = success ? string.Empty : _status.Text;
		return success;
	}

	internal bool DuplicateInitialAssetGroupForSelfTest(IEnumerable<string> requestIds,
		double offsetXKm, double offsetYKm, out IReadOnlyList<string> clonedRequestIds, out string reason)
	{
		clonedRequestIds = Array.Empty<string>();
		if (_session is null || requestIds is null || !double.IsFinite(offsetXKm) || !double.IsFinite(offsetYKm)
			|| offsetXKm < decimal.ToDouble(_assetCopyOffsetX.Minimum)
			|| offsetXKm > decimal.ToDouble(_assetCopyOffsetX.Maximum)
			|| offsetYKm < decimal.ToDouble(_assetCopyOffsetY.Minimum)
			|| offsetYKm > decimal.ToDouble(_assetCopyOffsetY.Maximum))
		{
			reason = "自测组复制参数必须绑定有效草稿并落在界面偏移范围内。";
			return false;
		}
		string[] selectedIds = requestIds.Where(id => !string.IsNullOrWhiteSpace(id))
			.Distinct(StringComparer.Ordinal).ToArray();
		if (selectedIds.Length == 0)
		{
			reason = "自测组复制至少需要一个资产。";
			return false;
		}
		HashSet<string> selected = new(selectedIds, StringComparer.Ordinal);
		DataGridViewRow[] rows = _assetGrid.Rows.Cast<DataGridViewRow>()
			.Where(row => row.Tag is string requestId && selected.Contains(requestId)).ToArray();
		if (rows.Length != selectedIds.Length)
		{
			reason = "作者窗列表没有完整绑定自测选择的资产。";
			return false;
		}

		HashSet<string> previousIds = new(_session.GetInitialAssets().Select(asset => asset.RequestId), StringComparer.Ordinal);
		_assetGrid.ClearSelection();
		_assetGrid.CurrentCell = rows[0].Cells[0];
		_assetGrid.ClearSelection();
		foreach (DataGridViewRow row in rows)
			row.Selected = true;
		_assetCopyOffsetX.Value = decimal.Round((decimal)offsetXKm, _assetCopyOffsetX.DecimalPlaces,
			MidpointRounding.AwayFromZero);
		_assetCopyOffsetY.Value = decimal.Round((decimal)offsetYKm, _assetCopyOffsetY.DecimalPlaces,
			MidpointRounding.AwayFromZero);
		SelectAssetRow();
		UpdateAssetControls();
		if (!_copyAssetGroup.Enabled)
		{
			reason = "多选资产后作者窗仍未启用组复制操作。";
			return false;
		}

		DuplicateSelectedInitialAssetGroup();
		string[] created = _session.GetInitialAssets().Select(asset => asset.RequestId)
			.Where(requestId => !previousIds.Contains(requestId)).ToArray();
		if (created.Length != selectedIds.Length || !_status.Text.StartsWith("已复制", StringComparison.Ordinal))
		{
			reason = _status.Text;
			return false;
		}
		clonedRequestIds = Array.AsReadOnly(created);
		reason = string.Empty;
		return true;
	}

	internal bool ApplyInitialAirStateForSelfTest(string requestId, double? headingDegrees,
		BudgetScenarioInitialAirState state, out string reason)
	{
		if (_session is null)
		{
			reason = "作者窗尚未绑定关卡草稿。";
			return false;
		}
		SelectAsset(requestId);
		if (_selectedAssetRequestId != requestId)
		{
			reason = "自测所需的初始飞行资产没有加载。";
			return false;
		}
		_assetInitialHeading.Text = FormatInitialAirStateValue(headingDegrees);
		_assetInitialAltitude.Text = FormatInitialAirStateValue(state.AltitudeKm);
		_assetInitialTrueAirspeed.Text = FormatInitialAirStateValue(state.TrueAirspeedKph);
		_assetInitialFuelMass.Text = FormatInitialAirStateValue(state.FuelMassKg);
		ApplyInitialAsset();
		BudgetScenarioInitialAsset? appliedAsset = _session.GetInitialAssets()
			.FirstOrDefault(asset => asset.RequestId == requestId);
		BudgetScenarioInitialAirState? applied = appliedAsset?.InitialAirState;
		bool hasNonHeadingState = state.AltitudeKm.HasValue || state.TrueAirspeedKph.HasValue || state.FuelMassKg.HasValue;
		bool matches = appliedAsset is not null
			&& appliedAsset.InitialHeadingDegrees == headingDegrees
			&& (hasNonHeadingState ? applied is not null : applied is null)
			&& applied?.HeadingDegrees is null
			&& applied?.AltitudeKm == state.AltitudeKm
			&& applied?.TrueAirspeedKph == state.TrueAirspeedKph
			&& applied?.FuelMassKg == state.FuelMassKg;
		reason = matches ? string.Empty : _status.Text;
		return matches;
	}

	internal bool ApplyInitialHealthForSelfTest(string requestId, double healthPercent, out string reason)
	{
		if (_session is null)
		{
			reason = "作者窗尚未绑定关卡草稿。";
			return false;
		}
		SelectAsset(requestId);
		if (_selectedAssetRequestId != requestId)
		{
			reason = "自测所需的初始单位资产没有加载。";
			return false;
		}
		_assetInitialHealthPercent.Text = FormatInitialAirStateValue(healthPercent);
		ApplyInitialAsset();
		double? applied = _session.GetInitialAssets()
			.FirstOrDefault(asset => asset.RequestId == requestId)?.InitialHealthFraction;
		bool matches = applied == healthPercent / 100.0;
		reason = matches ? string.Empty : _status.Text;
		return matches;
	}

	internal bool ApplyInitialSensorStateForSelfTest(string requestId,
		BudgetScenarioInitialSensorState state, out string reason)
	{
		if (_session is null)
		{
			reason = "作者窗尚未绑定关卡草稿。";
			return false;
		}
		SelectAsset(requestId);
		if (_selectedAssetRequestId != requestId)
		{
			reason = "自测所需的初始传感器资产没有加载。";
			return false;
		}
		SetInitialSensorStateChoice(_assetInitialRadarEmission, state.RadarEmissionEnabled);
		SetInitialSensorStateChoice(_assetInitialEsm, state.EsmEnabled);
		ApplyInitialAsset();
		BudgetScenarioInitialSensorState? applied = _session.GetInitialAssets()
			.FirstOrDefault(asset => asset.RequestId == requestId)?.InitialSensorState;
		bool matches = applied is not null
			&& applied.RadarEmissionEnabled == state.RadarEmissionEnabled
			&& applied.EsmEnabled == state.EsmEnabled;
		reason = matches ? string.Empty : _status.Text;
		return matches;
	}

	internal bool ApplyInitialAutoControlForSelfTest(string requestId, bool? autoControlEnabled, out string reason)
	{
		if (_session is null)
		{
			reason = "作者窗尚未绑定关卡草稿。";
			return false;
		}
		SelectAsset(requestId);
		if (_selectedAssetRequestId != requestId)
		{
			reason = "自测所需的初始控制资产没有加载。";
			return false;
		}
		SetInitialAutoControlChoice(_assetInitialAutoControl, autoControlEnabled);
		ApplyInitialAsset();
		bool? applied = _session.GetInitialAssets()
			.FirstOrDefault(asset => asset.RequestId == requestId)?.InitialAutoControlEnabled;
		bool matches = applied == autoControlEnabled;
		reason = matches ? string.Empty : _status.Text;
		return matches;
	}

	internal bool SelectInitialAssetForSelfTest(string requestId)
	{
		if (_session is null)
			return false;
		SelectAsset(requestId);
		return _selectedAssetRequestId == requestId;
	}

	internal bool ApplyAssetMapPositionForSelfTest(string requestId, double xKm, double yKm, out string reason)
	{
		reason = string.Empty;
		if (_session is null || !double.IsFinite(xKm) || !double.IsFinite(yKm)
			|| xKm < 0.0 || xKm > _session.MapWidthKm
			|| yKm < 0.0 || yKm > _session.MapHeightKm
			|| xKm > (double)_assetX.Maximum || yKm > (double)_assetY.Maximum)
		{
			reason = "自测地图坐标无效或超出地图边界。";
			return false;
		}
		if (!SelectInitialAssetForSelfTest(requestId))
		{
			reason = "自测资产没有出现在当前关卡地图中。";
			return false;
		}

		_assetX.Value = (decimal)xKm;
		_assetY.Value = (decimal)yKm;
		if (!_applyAssetMapPosition.Enabled)
		{
			reason = "地图坐标未形成有效变更。";
			return false;
		}
		ApplySelectedAssetMapPosition();
		BudgetScenarioInitialAsset? applied = _session.GetInitialAssets()
			.FirstOrDefault(asset => asset.RequestId == requestId);
		bool success = applied is not null && applied.XKm == xKm && applied.YKm == yKm;
		reason = success ? string.Empty : _status.Text;
		return success;
	}

	internal bool InitialRadarControlEnabledForSelfTest => _assetInitialRadarEmission.Enabled;

	internal bool InitialEsmControlEnabledForSelfTest => _assetInitialEsm.Enabled;

	internal bool InitialHeadingControlEnabledForSelfTest => _assetInitialHeading.Enabled;

	internal bool ApplyInitialHeadingForSelfTest(string requestId, double? headingDegrees, out string reason)
	{
		if (_session is null)
		{
			reason = "作者窗尚未绑定关卡草稿。";
			return false;
		}
		SelectAsset(requestId);
		if (_selectedAssetRequestId != requestId)
		{
			reason = "自测所需的初始单位资产没有加载。";
			return false;
		}
		_assetInitialHeading.Text = FormatInitialAirStateValue(headingDegrees);
		ApplyInitialAsset();
		BudgetScenarioInitialAsset? applied = _session.GetInitialAssets()
			.FirstOrDefault(asset => asset.RequestId == requestId);
		bool matches = applied?.InitialHeadingDegrees == headingDegrees;
		reason = matches ? string.Empty : _status.Text;
		return matches;
	}

	private static bool TryParseLoadout(string? text, out List<LoadoutEntry> entries, out string reason)
	{
		entries = new List<LoadoutEntry>();
		if (string.IsNullOrWhiteSpace(text))
		{
			reason = string.Empty;
			return true;
		}
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string token in text.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
		{
			string[] parts = token.Split('=', StringSplitOptions.TrimEntries);
			if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0])
				|| !int.TryParse(parts[1], System.Globalization.NumberStyles.None,
					System.Globalization.CultureInfo.InvariantCulture, out int count)
				|| count <= 0 || count > 100_000 || !ids.Add(parts[0]))
			{
				entries.Clear();
				reason = "每项必须是唯一的 weaponId=正整数，多个项目用分号分隔。";
				return false;
			}
			entries.Add(new LoadoutEntry(parts[0], count));
		}
		reason = string.Empty;
		return true;
	}

	private static bool TryParseOptionalFiniteDouble(string? text, string fieldName, out double? value, out string reason)
	{
		value = null;
		if (string.IsNullOrWhiteSpace(text))
		{
			reason = string.Empty;
			return true;
		}
		if (!double.TryParse(text, System.Globalization.NumberStyles.Float,
			System.Globalization.CultureInfo.InvariantCulture, out double parsed) || !double.IsFinite(parsed))
		{
			reason = $"{fieldName}必须是有限数字，且使用小数点格式。";
			return false;
		}
		value = parsed;
		reason = string.Empty;
		return true;
	}

	private static string FormatInitialAirStateValue(double? value) => value?.ToString("G",
		System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;

	private static ComboBox CreateInitialSensorStateChoice()
	{
		var choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
		choice.Items.AddRange(new object[] { "沿用 Core 默认", "开启", "关闭" });
		choice.SelectedIndex = 0;
		return choice;
	}

	private static ComboBox CreateInitialAutoControlChoice()
	{
		var choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
		choice.Items.AddRange(new object[] { "沿用 Core 默认", "AI 自动控制", "玩家手动指挥" });
		choice.SelectedIndex = 0;
		return choice;
	}

	private static bool? ReadInitialSensorStateChoice(ComboBox choice) => choice.SelectedIndex switch
	{
		1 => true,
		2 => false,
		_ => null
	};

	private static bool? ReadInitialAutoControlChoice(ComboBox choice) => choice.SelectedIndex switch
	{
		1 => true,
		2 => false,
		_ => null
	};

	private static void SetInitialSensorStateChoice(ComboBox choice, bool? enabled) =>
		choice.SelectedIndex = enabled.HasValue ? enabled.Value ? 1 : 2 : 0;

	private static void SetInitialAutoControlChoice(ComboBox choice, bool? autoControlEnabled) =>
		choice.SelectedIndex = autoControlEnabled.HasValue ? autoControlEnabled.Value ? 1 : 2 : 0;

	private static string FormatInitialAssetState(BudgetScenarioInitialAsset asset)
	{
		var values = new List<string>(6);
		if (asset.InitialHealthFraction is double healthFraction)
			values.Add($"完整度 {FormatInitialAirStateValue(healthFraction * 100.0)}%");
		if (asset.InitialAutoControlEnabled is bool autoControlEnabled)
			values.Add(autoControlEnabled ? "AI自动控制" : "玩家手动指挥");
		if (asset.InitialSensorState?.RadarEmissionEnabled is bool radarEmissionEnabled)
			values.Add($"雷达 {(radarEmissionEnabled ? "开" : "关")}");
		if (asset.InitialSensorState?.EsmEnabled is bool esmEnabled)
			values.Add($"ESM {(esmEnabled ? "开" : "关")}");
		BudgetScenarioInitialAirState? state = asset.InitialAirState;
		if (state is null && values.Count == 0)
			return string.Empty;
		if (state?.HeadingDegrees is double heading)
			values.Add($"航向 {FormatInitialAirStateValue(heading)}°");
		if (state?.AltitudeKm is double altitude)
			values.Add($"高度 {FormatInitialAirStateValue(altitude)} km");
		if (state?.TrueAirspeedKph is double speed)
			values.Add($"真空速 {FormatInitialAirStateValue(speed)} km/h");
		if (state?.FuelMassKg is double fuel)
			values.Add($"燃油 {FormatInitialAirStateValue(fuel)} kg");
		return string.Join("；", values);
	}

	private static string FormatLoadout(IEnumerable<LoadoutEntry> loadout) => string.Join(";",
		loadout.Select(entry => $"{entry.WeaponId}={entry.Count}"));

	private static BudgetScenarioObjective CloneObjective(BudgetScenarioObjective objective) => new()
	{
		Id = objective.Id,
		Kind = objective.Kind,
		AssetRequestId = objective.AssetRequestId,
		TargetFaction = objective.TargetFaction,
		RequiredSimulationSeconds = objective.RequiredSimulationSeconds
	};

	private static string DisplayAssetKind(BudgetScenarioAssetKind kind) => kind switch
	{
		BudgetScenarioAssetKind.ScenarioGrant => "初始授予",
		BudgetScenarioAssetKind.PurchasedUnit => "预算购买单位",
		BudgetScenarioAssetKind.PurchasedBattery => "预算购买防空编组",
		_ => kind.ToString()
	};

	private static string DisplayObjectiveKind(BudgetScenarioObjectiveKind kind) => kind switch
	{
		BudgetScenarioObjectiveKind.DestroyAsset => "摧毁资产",
		BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime => "坚守至时刻",
		BudgetScenarioObjectiveKind.EliminateFaction => "歼灭阵营",
		BudgetScenarioObjectiveKind.EventTriggered => "由事件完成",
		_ => kind.ToString()
	};

	private static bool TryReadCoordinateCell(object? value, out double coordinate)
	{
		string? text = value?.ToString();
		return double.TryParse(text, System.Globalization.NumberStyles.Float,
			System.Globalization.CultureInfo.InvariantCulture, out coordinate) && double.IsFinite(coordinate);
	}

	private static string FormatCoordinate(double coordinate) =>
		coordinate.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

	private static TextBox CreateRouteWaypointEditor() => new()
	{
		Dock = DockStyle.Fill,
		Multiline = true,
		Height = 96,
		ScrollBars = ScrollBars.Vertical,
		AcceptsReturn = true,
		PlaceholderText = "每行一个 X,Y（km），例如：\r\n120.5, 80.25\r\n145.0, 92.0"
	};

	private static NumericUpDown CreateCopyOffsetControl() => new()
	{
		Minimum = -50000,
		Maximum = 50000,
		DecimalPlaces = 2,
		Increment = 0.5M,
		Value = 5.0M
	};

	private static bool TryParseRouteWaypoints(string? text, out List<UnitMissionWaypoint> waypoints, out string reason)
	{
		waypoints = new List<UnitMissionWaypoint>();
		string[] lines = (text ?? string.Empty).Split(
			new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach (string line in lines)
		{
			string[] coordinates = line.Split(',', StringSplitOptions.TrimEntries);
			if (coordinates.Length != 2
				|| !double.TryParse(coordinates[0], System.Globalization.NumberStyles.Float,
					System.Globalization.CultureInfo.InvariantCulture, out double xKm)
				|| !double.TryParse(coordinates[1], System.Globalization.NumberStyles.Float,
					System.Globalization.CultureInfo.InvariantCulture, out double yKm)
				|| !double.IsFinite(xKm) || !double.IsFinite(yKm))
			{
				reason = $"航点“{line}”不是合法的 X,Y 数值对；使用小数点并以逗号分隔。";
				return false;
			}
			waypoints.Add(new UnitMissionWaypoint(xKm, yKm));
		}
		if (!UnitMissionTaskRoute.HasValidShape(waypoints))
		{
			reason = $"有序航路需要 {UnitMissionTaskRoute.MinimumWaypointCount}–{UnitMissionTaskRoute.MaximumWaypointCount} 个有限坐标，且相邻航段必须大于 {UnitMissionTaskRoute.MinimumLegDistanceKm:0.0} km。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static string FormatRouteWaypoints(IReadOnlyList<UnitMissionWaypoint>? waypoints) =>
		waypoints is null ? string.Empty : string.Join(Environment.NewLine,
			waypoints.Select(waypoint => $"{FormatCoordinate(waypoint.XKm)}, {FormatCoordinate(waypoint.YKm)}"));

	private static string FormatEventMissionTask(BudgetScenarioReinforcementEvent authoredEvent)
	{
		string taskKind = authoredEvent.MissionTaskKind switch
		{
			UnitMissionTaskKind.PatrolBetweenWaypoints => "双点巡逻",
			UnitMissionTaskKind.PatrolWithinArea => "区域巡逻",
			UnitMissionTaskKind.FollowWaypointRoute => $"有序航路（{authoredEvent.MissionTaskRouteWaypoints?.Count ?? 0} 点）",
			_ => "单航点"
		};
		string primary = $"({FormatCoordinate(authoredEvent.MissionTaskWaypointXKm)}, {FormatCoordinate(authoredEvent.MissionTaskWaypointYKm)}) km";
		return authoredEvent.MissionTaskKind switch
		{
			UnitMissionTaskKind.PatrolBetweenWaypoints =>
				$"{taskKind} {authoredEvent.MissionTaskId}: {primary} ↔ ({FormatCoordinate(authoredEvent.MissionTaskSecondaryWaypointXKm ?? 0.0)}, {FormatCoordinate(authoredEvent.MissionTaskSecondaryWaypointYKm ?? 0.0)}) km",
			UnitMissionTaskKind.PatrolWithinArea =>
				$"{taskKind} {authoredEvent.MissionTaskId}: 中心 {primary}，半径 {FormatCoordinate(authoredEvent.MissionTaskPatrolRadiusKm)} km",
			UnitMissionTaskKind.FollowWaypointRoute =>
				$"{taskKind} {authoredEvent.MissionTaskId}: "
				+ string.Join(" → ", (authoredEvent.MissionTaskRouteWaypoints ?? new List<UnitMissionWaypoint>())
					.Select(waypoint => $"({FormatCoordinate(waypoint.XKm)}, {FormatCoordinate(waypoint.YKm)}) km")),
			_ => $"{taskKind} {authoredEvent.MissionTaskId} → {primary}"
		};
	}

	private static string FormatEventAction(BudgetScenarioEventAction action) => action.Kind switch
	{
		BudgetScenarioEventActionKind.AircraftReinforcement =>
			$"机场增援 {action.EntryAirportAssetRequestId} → {action.AircraftDefinitionId}",
		BudgetScenarioEventActionKind.AssignAiMoveToWaypoint =>
			$"AI 单位 {action.TargetAssetRequestId}：{FormatEventMissionTask(new BudgetScenarioReinforcementEvent
			{
				MissionTaskId = action.MissionTaskId,
				MissionTaskKind = action.MissionTaskKind,
				MissionTaskWaypointXKm = action.MissionTaskWaypointXKm,
				MissionTaskWaypointYKm = action.MissionTaskWaypointYKm,
				MissionTaskSecondaryWaypointXKm = action.MissionTaskSecondaryWaypointXKm,
				MissionTaskSecondaryWaypointYKm = action.MissionTaskSecondaryWaypointYKm,
				MissionTaskPatrolRadiusKm = action.MissionTaskPatrolRadiusKm,
				MissionTaskRouteWaypoints = action.MissionTaskRouteWaypoints
			})}",
		BudgetScenarioEventActionKind.CompleteMissionObjective => $"完成目标 {action.TargetObjectiveId}",
		BudgetScenarioEventActionKind.GrantBudgetIncome =>
			$"预算收入 {(action.BudgetIncomeFaction == Faction.Defender ? "蓝方/防守方" : "红方/进攻方")} +{action.BudgetIncomeAmountUsd:N0} USD",
		_ => "未知动作"
	};

	private static BudgetScenarioEventAction CloneEventAction(BudgetScenarioEventAction action) => new()
	{
		Kind = action.Kind,
		EntryAirportAssetRequestId = action.EntryAirportAssetRequestId,
		AircraftDefinitionId = action.AircraftDefinitionId,
		TargetAssetRequestId = action.TargetAssetRequestId,
		TargetObjectiveId = action.TargetObjectiveId,
		MissionTaskId = action.MissionTaskId,
		MissionTaskKind = action.MissionTaskKind,
		MissionTaskWaypointXKm = action.MissionTaskWaypointXKm,
		MissionTaskWaypointYKm = action.MissionTaskWaypointYKm,
		MissionTaskSecondaryWaypointXKm = action.MissionTaskSecondaryWaypointXKm,
		MissionTaskSecondaryWaypointYKm = action.MissionTaskSecondaryWaypointYKm,
		MissionTaskPatrolRadiusKm = action.MissionTaskPatrolRadiusKm,
		MissionTaskRouteWaypoints = action.MissionTaskRouteWaypoints?.ToList(),
		BudgetIncomeFaction = action.BudgetIncomeFaction,
		BudgetIncomeAmountUsd = action.BudgetIncomeAmountUsd
	};

	private void SelectTaskRow()
	{
		if (_loading || _session is null || _taskGrid.CurrentRow?.Tag is not string taskId)
			return;
		BudgetScenarioInitialAiTask? task = _session.GetInitialAiTasks().FirstOrDefault(candidate => candidate.Id == taskId);
		if (task is null)
			return;
		_loading = true;
		try
		{
			_selectedTaskId = task.Id;
			_taskId.Text = task.Id;
			_actor.SelectedItem = _actor.Items.Cast<BudgetScenarioAiActorOption>()
				.FirstOrDefault(option => option.RequestId == task.UnitAssetRequestId);
			_taskKind.SelectedItem = _taskKind.Items.Cast<BudgetScenarioAiTaskKindOption>()
				.FirstOrDefault(option => option.Kind == task.Kind);
			_waypointX.Value = (decimal)Math.Clamp(task.WaypointXKm, 0.0, (double)_waypointX.Maximum);
			_waypointY.Value = (decimal)Math.Clamp(task.WaypointYKm, 0.0, (double)_waypointY.Maximum);
			_secondaryWaypointX.Value = (decimal)Math.Clamp(task.SecondaryWaypointXKm, 0.0, (double)_secondaryWaypointX.Maximum);
			_secondaryWaypointY.Value = (decimal)Math.Clamp(task.SecondaryWaypointYKm, 0.0, (double)_secondaryWaypointY.Maximum);
			_patrolRadius.Value = Math.Clamp((decimal)task.PatrolRadiusKm, _patrolRadius.Minimum, _patrolRadius.Maximum);
			_routeWaypoints.Text = task.Kind == UnitMissionTaskKind.FollowWaypointRoute
				? FormatRouteWaypoints(task.RouteWaypoints) : string.Empty;
		}
		finally { _loading = false; }
		UpdateTaskControls();
	}

	private void SelectReinforcementRow()
	{
		if (_loading || _session is null || _reinforcementGrid.CurrentRow?.Tag is not string eventId)
			return;
		BudgetScenarioReinforcementEvent? authoredEvent = _session.GetReinforcementEvents()
			.FirstOrDefault(candidate => candidate.Id == eventId);
		if (authoredEvent is null)
			return;
		_loading = true;
		try
		{
			_selectedReinforcementId = authoredEvent.Id;
			_reinforcementId.Text = authoredEvent.Id;
			_selectedReinforcementActionIndex = -1;
			_reinforcementActions.Items.Clear();
			for (int i = 0; i < authoredEvent.Actions.Count; i++)
				_reinforcementActions.Items.Add($"{i + 1}. {FormatEventAction(authoredEvent.Actions[i])}");
			_reinforcementTime.Value = Math.Clamp((decimal)authoredEvent.TriggerAtSimulationSeconds,
				_reinforcementTime.Minimum, _reinforcementTime.Maximum);
			_reinforcementTrigger.SelectedItem = _reinforcementTrigger.Items.Cast<BudgetScenarioReinforcementTriggerOption>()
				.FirstOrDefault(option => option.Kind == authoredEvent.TriggerKind);
			_reinforcementTriggerAsset.SelectedItem = _reinforcementTriggerAsset.Items
				.Cast<BudgetScenarioEventAssetOption>()
				.FirstOrDefault(option => option.RequestId == authoredEvent.TriggerAssetRequestId);
			_reinforcementTriggerTask.SelectedItem = _reinforcementTriggerTask.Items
				.Cast<BudgetScenarioTaskCompletionTriggerOption>()
				.FirstOrDefault(option => option.TaskId == authoredEvent.TriggerMissionTaskId
					&& option.AssetRequestId == authoredEvent.TriggerAssetRequestId);
			_reinforcementTriggerEvent.SelectedItem = _reinforcementTriggerEvent.Items
				.Cast<BudgetScenarioEventCompletionTriggerOption>()
				.FirstOrDefault(option => option.EventId == authoredEvent.TriggerEventId);
			_reinforcementMaximumOccurrences.Value = Math.Clamp((decimal)authoredEvent.MaximumOccurrences,
				_reinforcementMaximumOccurrences.Minimum, _reinforcementMaximumOccurrences.Maximum);
			_reinforcementRepeatInterval.Value = Math.Clamp((decimal)authoredEvent.RepeatIntervalSeconds,
				_reinforcementRepeatInterval.Minimum, _reinforcementRepeatInterval.Maximum);
			_reinforcementCancelAsset.SelectedItem = _reinforcementCancelAsset.Items
				.Cast<BudgetScenarioEventAssetOption>()
				.FirstOrDefault(option => option.RequestId == authoredEvent.CancelIfAssetDestroyedRequestId)
				?? _reinforcementCancelAsset.Items.Cast<BudgetScenarioEventAssetOption>().FirstOrDefault();
			_reinforcementContinueAfterFailure.Checked = authoredEvent.ContinueAfterFailure;
			if (authoredEvent.Actions.Count > 0)
			{
				_selectedReinforcementActionIndex = 0;
				_reinforcementActions.SelectedIndex = 0;
				LoadReinforcementActionFields(authoredEvent.Actions[0]);
			}
		}
		finally { _loading = false; }
		UpdateReinforcementControls();
	}

	private void SelectReinforcementAction()
	{
		if (_loading || _session is null || _selectedReinforcementId is null
			|| _reinforcementActions.SelectedIndex < 0)
			return;
		BudgetScenarioReinforcementEvent? authoredEvent = _session.GetReinforcementEvents()
			.FirstOrDefault(candidate => candidate.Id == _selectedReinforcementId);
		if (authoredEvent is null || _reinforcementActions.SelectedIndex >= authoredEvent.Actions.Count)
			return;
		_selectedReinforcementActionIndex = _reinforcementActions.SelectedIndex;
		_loading = true;
		try { LoadReinforcementActionFields(authoredEvent.Actions[_selectedReinforcementActionIndex]); }
		finally { _loading = false; }
		UpdateReinforcementControls();
	}

	private void LoadReinforcementActionFields(BudgetScenarioEventAction action)
	{
		_reinforcementAction.SelectedItem = _reinforcementAction.Items.Cast<BudgetScenarioEventActionOption>()
			.FirstOrDefault(option => option.Kind == action.Kind);
		_reinforcementAirport.SelectedItem = _reinforcementAirport.Items.Cast<BudgetScenarioAirportOption>()
			.FirstOrDefault(option => option.RequestId == action.EntryAirportAssetRequestId);
		_reinforcementAircraft.SelectedItem = _reinforcementAircraft.Items.Cast<BudgetScenarioAircraftOption>()
			.FirstOrDefault(option => string.Equals(option.DefinitionId, action.AircraftDefinitionId,
				StringComparison.OrdinalIgnoreCase));
		_reinforcementAiActor.SelectedItem = _reinforcementAiActor.Items.Cast<BudgetScenarioEventAiActorOption>()
			.FirstOrDefault(option => option.RequestId == action.TargetAssetRequestId);
		_reinforcementObjective.SelectedItem = _reinforcementObjective.Items.Cast<BudgetScenarioEventObjectiveOption>()
			.FirstOrDefault(option => option.ObjectiveId == action.TargetObjectiveId);
		_reinforcementIncomeFaction.SelectedItem = _reinforcementIncomeFaction.Items.Cast<BudgetScenarioIncomeFactionOption>()
			.FirstOrDefault(option => option.Faction == action.BudgetIncomeFaction);
		_reinforcementIncomeAmount.Value = Math.Clamp((decimal)action.BudgetIncomeAmountUsd,
			_reinforcementIncomeAmount.Minimum, _reinforcementIncomeAmount.Maximum);
		_reinforcementTaskId.Text = action.MissionTaskId;
		_reinforcementTaskKind.SelectedItem = _reinforcementTaskKind.Items.Cast<BudgetScenarioAiTaskKindOption>()
			.FirstOrDefault(option => option.Kind == action.MissionTaskKind);
		_reinforcementWaypointX.Value = Math.Clamp((decimal)action.MissionTaskWaypointXKm,
			_reinforcementWaypointX.Minimum, _reinforcementWaypointX.Maximum);
		_reinforcementWaypointY.Value = Math.Clamp((decimal)action.MissionTaskWaypointYKm,
			_reinforcementWaypointY.Minimum, _reinforcementWaypointY.Maximum);
		_reinforcementSecondaryWaypointX.Value = Math.Clamp((decimal)(action.MissionTaskSecondaryWaypointXKm ?? 0.0),
			_reinforcementSecondaryWaypointX.Minimum, _reinforcementSecondaryWaypointX.Maximum);
		_reinforcementSecondaryWaypointY.Value = Math.Clamp((decimal)(action.MissionTaskSecondaryWaypointYKm ?? 0.0),
			_reinforcementSecondaryWaypointY.Minimum, _reinforcementSecondaryWaypointY.Maximum);
		_reinforcementPatrolRadius.Value = Math.Clamp((decimal)action.MissionTaskPatrolRadiusKm,
			_reinforcementPatrolRadius.Minimum, _reinforcementPatrolRadius.Maximum);
		_reinforcementRouteWaypoints.Text = action.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
			&& action.MissionTaskKind == UnitMissionTaskKind.FollowWaypointRoute
			? FormatRouteWaypoints(action.MissionTaskRouteWaypoints) : string.Empty;
	}

	private void BeginNewReinforcementAction()
	{
		if (_session is null)
			return;
		_loading = true;
		try
		{
			_selectedReinforcementActionIndex = -1;
			_reinforcementActions.ClearSelected();
			_reinforcementAction.SelectedIndex = _reinforcementAction.Items.Count > 0 ? 0 : -1;
			_reinforcementAirport.SelectedIndex = _reinforcementAirport.Items.Count > 0 ? 0 : -1;
			_reinforcementAircraft.SelectedIndex = _reinforcementAircraft.Items.Count > 0 ? 0 : -1;
			_reinforcementAiActor.SelectedIndex = _reinforcementAiActor.Items.Count > 0 ? 0 : -1;
			_reinforcementObjective.SelectedIndex = _reinforcementObjective.Items.Count > 0 ? 0 : -1;
			_reinforcementIncomeFaction.SelectedItem = _reinforcementIncomeFaction.Items.Cast<BudgetScenarioIncomeFactionOption>()
				.FirstOrDefault(option => option.Faction == _session.PlayerFaction)
				?? (_reinforcementIncomeFaction.Items.Count > 0 ? _reinforcementIncomeFaction.Items[0] : null);
			_reinforcementIncomeAmount.Value = 5_000_000;
			_reinforcementTaskId.Clear();
			_reinforcementWaypointX.Value = _reinforcementWaypointX.Minimum;
			_reinforcementWaypointY.Value = _reinforcementWaypointY.Minimum;
			_reinforcementSecondaryWaypointX.Value = _reinforcementSecondaryWaypointX.Minimum;
			_reinforcementSecondaryWaypointY.Value = _reinforcementSecondaryWaypointY.Minimum;
			_reinforcementPatrolRadius.Value = _reinforcementPatrolRadius.Minimum;
			_reinforcementRouteWaypoints.Clear();
		}
		finally { _loading = false; }
		UpdateReinforcementControls();
	}

	private void RemoveReinforcementAction()
	{
		if (_session is null || _selectedReinforcementId is null || _selectedReinforcementActionIndex < 0)
			return;
		List<BudgetScenarioReinforcementEvent> candidate = _session.GetReinforcementEvents().ToList();
		int eventIndex = candidate.FindIndex(item => item.Id == _selectedReinforcementId);
		if (eventIndex < 0)
			return;
		BudgetScenarioReinforcementEvent selected = candidate[eventIndex];
		if (selected.Actions.Count <= 1)
		{
			SetStatus("事件至少需要一个动作；若要整体删除，请使用“删除所选事件”。", failed: true);
			return;
		}
		candidate[eventIndex].Actions.RemoveAt(_selectedReinforcementActionIndex);
		if (!_session.TryReplaceReinforcementEvents(candidate, out string reason))
		{
			SetStatus("事件动作未删除：" + reason, failed: true);
			return;
		}
		int nextIndex = Math.Min(_selectedReinforcementActionIndex, candidate[eventIndex].Actions.Count - 1);
		_dirty = true;
		LoadTasks();
		LoadReinforcementEvents();
		SelectReinforcement(_selectedReinforcementId);
		if (_reinforcementActions.Items.Count > nextIndex)
			_reinforcementActions.SelectedIndex = nextIndex;
		SetStatus("所选事件动作已删除；其余动作顺序保持不变。", failed: false);
	}

	private void ApplyReinforcement()
	{
		if (_session is null
			|| _reinforcementAction.SelectedItem is not BudgetScenarioEventActionOption action
			|| _reinforcementTrigger.SelectedItem is not BudgetScenarioReinforcementTriggerOption trigger)
			return;
		bool isReinforcement = action.Kind == BudgetScenarioEventActionKind.AircraftReinforcement;
		bool isIncome = action.Kind == BudgetScenarioEventActionKind.GrantBudgetIncome;
		bool isWaypointAction = action.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint;
		bool isObjectiveAction = action.Kind == BudgetScenarioEventActionKind.CompleteMissionObjective;
		BudgetScenarioAiTaskKindOption? taskKind = _reinforcementTaskKind.SelectedItem as BudgetScenarioAiTaskKindOption;
		bool isPatrolAction = isWaypointAction && taskKind?.Kind == UnitMissionTaskKind.PatrolBetweenWaypoints;
		bool isAreaPatrolAction = isWaypointAction && taskKind?.Kind == UnitMissionTaskKind.PatrolWithinArea;
		bool isRouteAction = isWaypointAction && taskKind?.Kind == UnitMissionTaskKind.FollowWaypointRoute;
		BudgetScenarioAirportOption? airport = _reinforcementAirport.SelectedItem as BudgetScenarioAirportOption;
		BudgetScenarioAircraftOption? aircraft = _reinforcementAircraft.SelectedItem as BudgetScenarioAircraftOption;
		BudgetScenarioEventAiActorOption? actor = _reinforcementAiActor.SelectedItem as BudgetScenarioEventAiActorOption;
		BudgetScenarioEventObjectiveOption? objective = _reinforcementObjective.SelectedItem as BudgetScenarioEventObjectiveOption;
		BudgetScenarioIncomeFactionOption? incomeFaction =
			_reinforcementIncomeFaction.SelectedItem as BudgetScenarioIncomeFactionOption;
		int existingIndex = _selectedReinforcementId is null
			? -1 : _session.GetReinforcementEvents().ToList().FindIndex(item => item.Id == _selectedReinforcementId);
		BudgetScenarioReinforcementEvent? existingEvent = existingIndex >= 0
			? _session.GetReinforcementEvents().ElementAt(existingIndex) : null;
		BudgetScenarioTaskCompletionTriggerOption? triggerTask =
			_reinforcementTriggerTask.SelectedItem as BudgetScenarioTaskCompletionTriggerOption;
		BudgetScenarioEventCompletionTriggerOption? triggerEvent =
			_reinforcementTriggerEvent.SelectedItem as BudgetScenarioEventCompletionTriggerOption;
		if ((isReinforcement && (airport is null || aircraft is null))
			|| (isIncome && incomeFaction is null)
			|| (isWaypointAction && (actor is null || taskKind is null))
			|| (isObjectiveAction && objective is null)
			|| (!isReinforcement && !isIncome && !isWaypointAction && !isObjectiveAction))
			return;
		List<UnitMissionWaypoint> routeWaypoints = new();
		if (isRouteAction && !TryParseRouteWaypoints(_reinforcementRouteWaypoints.Text,
			out routeWaypoints, out string routeReason))
		{
			SetStatus("事件有序航路未应用：" + routeReason, failed: true);
			return;
		}
		BudgetScenarioEventAssetOption? triggerAsset = _reinforcementTriggerAsset.SelectedItem as BudgetScenarioEventAssetOption;
		if (trigger.Kind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
			&& string.IsNullOrWhiteSpace(triggerAsset?.RequestId))
		{
			SetStatus("资产触发事件必须选择一个初始授予资产。", failed: true);
			return;
		}
		Faction eventFaction = isReinforcement ? airport!.Faction
			: isWaypointAction ? actor!.Faction
			: isObjectiveAction ? objective!.VictoryFaction
			: existingEvent?.Faction ?? (_session.PlayerFaction == Faction.Defender ? Faction.Attacker : Faction.Defender);
		if (trigger.Kind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
			&& (triggerTask is null || triggerTask.Faction != eventFaction))
		{
			SetStatus("任务完成触发必须选择一个与事件动作同阵营的有效 AI 航路任务。", failed: true);
			return;
		}
		if (trigger.Kind == BudgetScenarioReinforcementTriggerKind.EventCompleted
			&& (triggerEvent is null || triggerEvent.Faction != eventFaction
				|| string.Equals(triggerEvent.EventId, _reinforcementId.Text.Trim(), StringComparison.Ordinal)))
		{
			SetStatus("前置事件必须是另一个同阵营事件；不能引用当前事件自身。", failed: true);
			return;
		}
		bool repeatableAction = isReinforcement || isIncome;
		int maximumOccurrences = repeatableAction ? decimal.ToInt32(_reinforcementMaximumOccurrences.Value) : 1;
		double repeatIntervalSeconds = maximumOccurrences > 1
			? decimal.ToDouble(_reinforcementRepeatInterval.Value) : 0.0;
		BudgetScenarioEventAction eventAction = new()
		{
			Kind = action.Kind,
			EntryAirportAssetRequestId = isReinforcement ? airport!.RequestId : string.Empty,
			AircraftDefinitionId = isReinforcement ? aircraft!.DefinitionId : string.Empty,
			TargetAssetRequestId = isWaypointAction ? actor!.RequestId : string.Empty,
			TargetObjectiveId = isObjectiveAction ? objective!.ObjectiveId : string.Empty,
			MissionTaskId = isWaypointAction ? _reinforcementTaskId.Text.Trim() : string.Empty,
			MissionTaskKind = isWaypointAction ? taskKind!.Kind : UnitMissionTaskKind.MoveToWaypoint,
			MissionTaskWaypointXKm = isRouteAction ? routeWaypoints[0].XKm
				: isWaypointAction ? decimal.ToDouble(_reinforcementWaypointX.Value) : 0.0,
			MissionTaskWaypointYKm = isRouteAction ? routeWaypoints[0].YKm
				: isWaypointAction ? decimal.ToDouble(_reinforcementWaypointY.Value) : 0.0,
			MissionTaskSecondaryWaypointXKm = isPatrolAction
				? decimal.ToDouble(_reinforcementSecondaryWaypointX.Value) : null,
			MissionTaskSecondaryWaypointYKm = isPatrolAction
				? decimal.ToDouble(_reinforcementSecondaryWaypointY.Value) : null,
			MissionTaskPatrolRadiusKm = isAreaPatrolAction
				? decimal.ToDouble(_reinforcementPatrolRadius.Value) : 0.0,
			MissionTaskRouteWaypoints = isRouteAction ? routeWaypoints : null,
			BudgetIncomeFaction = isIncome ? incomeFaction!.Faction : Faction.Defender,
			BudgetIncomeAmountUsd = isIncome ? decimal.ToInt64(_reinforcementIncomeAmount.Value) : 0
		};
		List<BudgetScenarioReinforcementEvent> candidate = _session.GetReinforcementEvents().ToList();
		existingEvent = existingIndex >= 0 ? candidate[existingIndex] : null;
		if (existingEvent is not null && existingEvent.Faction != eventFaction)
		{
			SetStatus("同一事件的所有动作必须属于同一阵营。", failed: true);
			return;
		}
		List<BudgetScenarioEventAction> eventActions = existingEvent is null
			? new List<BudgetScenarioEventAction>()
			: existingEvent.Actions.Select(CloneEventAction).ToList();
		int actionIndex = existingEvent is null ? -1 : _reinforcementActions.SelectedIndex;
		if (actionIndex < 0)
		{
			if (eventActions.Count >= BudgetMatchScenarioFactory.MaximumScenarioActionsPerEvent)
			{
				SetStatus($"每个事件最多 {BudgetMatchScenarioFactory.MaximumScenarioActionsPerEvent} 个动作。", failed: true);
				return;
			}
			actionIndex = eventActions.Count;
			eventActions.Add(eventAction);
		}
		else if (actionIndex < eventActions.Count)
			eventActions[actionIndex] = eventAction;
		else
		{
			SetStatus("所选事件动作已失效，请重新选择。", failed: true);
			return;
		}
		var authoredEvent = new BudgetScenarioReinforcementEvent
		{
			Id = _reinforcementId.Text.Trim(),
			TriggerKind = trigger.Kind,
			TriggerAtSimulationSeconds = trigger.Kind == BudgetScenarioReinforcementTriggerKind.SimulationTime
				? decimal.ToDouble(_reinforcementTime.Value) : 0.0,
			TriggerAssetRequestId = trigger.Kind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
				? triggerAsset!.RequestId
				: trigger.Kind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
					? triggerTask!.AssetRequestId : string.Empty,
			TriggerMissionTaskId = trigger.Kind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
				? triggerTask!.TaskId : string.Empty,
			TriggerEventId = trigger.Kind == BudgetScenarioReinforcementTriggerKind.EventCompleted
				? triggerEvent!.EventId : string.Empty,
			Faction = eventFaction,
			MaximumOccurrences = maximumOccurrences,
			RepeatIntervalSeconds = repeatIntervalSeconds,
			CancelIfAssetDestroyedRequestId = (_reinforcementCancelAsset.SelectedItem as BudgetScenarioEventAssetOption)?.RequestId
				?? string.Empty,
			ContinueAfterFailure = maximumOccurrences > 1 && _reinforcementContinueAfterFailure.Checked,
			Actions = eventActions
		};
		if (existingIndex >= 0)
			candidate[existingIndex] = authoredEvent;
		else
			candidate.Add(authoredEvent);
		if (!_session.TryReplaceReinforcementEvents(candidate, out string reason))
		{
			SetStatus("场景事件未应用：" + reason, failed: true);
			return;
		}
		_dirty = true;
		_selectedReinforcementId = authoredEvent.Id;
		_selectedReinforcementActionIndex = actionIndex;
		LoadTasks();
		LoadReinforcementEvents();
		SelectReinforcement(authoredEvent.Id);
		if (actionIndex >= 0 && actionIndex < _reinforcementActions.Items.Count)
			_reinforcementActions.SelectedIndex = actionIndex;
		SetStatus(isReinforcement
			? "机场增援事件已应用；Core 将评估条件并按有限次数通过预算账本和机场链执行。"
			: isIncome
				? $"关卡收入事件已应用；每次成功触发会向{(incomeFaction!.Faction == Faction.Defender ? "蓝方/防守方" : "红方/进攻方")}账本记入 {decimal.ToInt64(_reinforcementIncomeAmount.Value):N0} USD。"
			: isWaypointAction
				? isRouteAction
					? $"AI 有序航路事件已应用（{routeWaypoints.Count} 个航点）；Core 会在触发时替换任务并顺序执行。"
				: isPatrolAction
					? "AI 双点巡逻事件已应用；Core 将在触发时更新目标单位现有任务并沿两端往返。"
					: isAreaPatrolAction
						? "AI 区域巡逻事件已应用；Core 将在触发时以中心和半径生成四点循环航路。"
						: "AI 单航点事件已应用；Core 将在触发时更新目标单位现有任务。"
				: "目标完成事件已应用；Core 将在触发后更新目标状态并参与胜负结算。", failed: false);
	}

	private void RemoveReinforcement()
	{
		if (_session is null || _selectedReinforcementId is null)
			return;
		List<BudgetScenarioReinforcementEvent> candidate = _session.GetReinforcementEvents()
			.Where(authoredEvent => authoredEvent.Id != _selectedReinforcementId).ToList();
		if (!_session.TryReplaceReinforcementEvents(candidate, out string reason))
		{
			SetStatus("场景事件未删除：" + reason, failed: true);
			return;
		}
		_dirty = true;
		_selectedReinforcementId = null;
		_selectedReinforcementActionIndex = -1;
		_reinforcementId.Clear();
		_reinforcementActions.Items.Clear();
		LoadTasks();
		LoadReinforcementEvents();
		SetStatus("场景事件已从草稿删除；原关卡版本未改变。", failed: false);
	}

	private void SelectReinforcement(string eventId)
	{
		foreach (DataGridViewRow row in _reinforcementGrid.Rows)
			if (row.Tag as string == eventId)
			{
				row.Selected = true;
				_reinforcementGrid.CurrentCell = row.Cells[0];
				SelectReinforcementRow();
				return;
			}
	}

	private void ApplyTask()
	{
		BudgetScenarioAuthoringSession? session = _session;
		if (session is null)
			return;
		if (!TryBuildTaskFromControls(out BudgetScenarioInitialAiTask task, out string buildReason))
		{
			SetStatus("任务未应用：" + buildReason, failed: true);
			return;
		}
		bool isRoute = task.Kind == UnitMissionTaskKind.FollowWaypointRoute;
		bool isAreaPatrol = task.Kind == UnitMissionTaskKind.PatrolWithinArea;
		List<UnitMissionWaypoint> routeWaypoints = task.RouteWaypoints;
		List<BudgetScenarioInitialAiTask> candidate = session.GetInitialAiTasks().ToList();
		int existingIndex = _selectedTaskId is null ? -1 : candidate.FindIndex(item => item.Id == _selectedTaskId);
		if (existingIndex >= 0)
			candidate[existingIndex] = task;
		else
			candidate.Add(task);
		if (!session.TryReplaceInitialAiTasks(candidate, out string reason))
		{
			SetStatus("任务未应用：" + reason, failed: true);
			return;
		}
		_dirty = true;
		_selectedTaskId = task.Id;
		LoadTasks();
		SelectTask(task.Id);
		SetStatus(isRoute
			? $"AI 有序航路已应用（{routeWaypoints.Count} 个航点）；按顺序推进并在末点完成。"
			: isAreaPatrol
			? "AI 区域巡逻任务已应用到草稿；Core 将使用中心与半径生成四点循环航路。"
			: "AI 航路任务已应用到草稿；尚未写入关卡包。", failed: false);
	}

	private void RemoveTask()
	{
		if (_session is null || _selectedTaskId is null)
			return;
		List<BudgetScenarioInitialAiTask> candidate = _session.GetInitialAiTasks()
			.Where(task => task.Id != _selectedTaskId).ToList();
		if (!_session.TryReplaceInitialAiTasks(candidate, out string reason))
		{
			SetStatus("任务未删除：" + reason, failed: true);
			return;
		}
		_dirty = true;
		_selectedTaskId = null;
		_taskId.Clear();
		LoadTasks();
		SetStatus("航路任务已从草稿删除；原关卡版本未改变。", failed: false);
	}

	private void Publish()
	{
		if (_session is null)
			return;
		if (!_session.TryPublishNewVersion(_publishVersion.Text, out BudgetScenarioPackageIdentity? identity,
			out string reason) || identity is null)
		{
			SetStatus("发布未完成；现有版本不会被覆盖：" + reason, failed: true);
			return;
		}
		_dirty = false;
		_publishVersion.Text = NextVersion(identity.Version);
		RefreshPackagesAfterPublish(identity);
		string recoveryNotice = RemoveCurrentRecoveryDraft(out string recoveryReason)
			? string.Empty : " 恢复草稿仍保留：" + recoveryReason;
		SetStatus($"已发布 {identity.Id} {identity.Version}；Core 重载与内容指纹校验通过。{recoveryNotice}", failed: false);
	}

	internal bool SaveAsCopyForSelfTest(string scenarioId, string scenarioName, out string reason)
	{
		_newScenarioId.Text = scenarioId;
		_newScenarioName.Text = scenarioName;
		return TrySaveAsCopy(scenarioId, scenarioName, out reason);
	}

	internal void PublishForSelfTest() => Publish();

	private void ValidateAndTestDraft()
	{
		BudgetScenarioAuthoringSession? authoringSession = _session;
		if (authoringSession is null)
			return;

		RefreshValidationReport(force: true);
		UpdateHistoryControls();
		if (_validationReport?.CanPublish != true)
		{
			_status.Text = "试运行未启动：当前文档未通过正式 Core 场景校验；请先修复问题列表中的阻止项。";
			_status.ForeColor = Color.DarkRed;
			return;
		}
		if (!TryCaptureAuthoringState(authoringSession, out string beforeState, out string reason))
		{
			_status.Text = "试运行未启动：无法确认当前草稿/撤销历史快照。" + reason;
			_status.ForeColor = Color.DarkRed;
			return;
		}
		if (!BudgetScenarioTestRunSession.TryCreate(authoringSession,
			out BudgetScenarioTestRunSession? testRun, out reason) || testRun is null)
		{
			_status.Text = "试运行世界创建失败；作者文档保持不变：" + reason;
			_status.ForeColor = Color.DarkRed;
			return;
		}

		int originalRevision = authoringSession.DocumentRevision;
		bool originalCanUndo = authoringSession.CanUndo;
		bool originalCanRedo = authoringSession.CanRedo;
		bool originalDirty = authoringSession.IsDirty;
		bool restartRecoveryTimer = _recoveryTimer.Enabled;
		_recoveryTimer.Stop();
		try
		{
			_status.Text = "隔离试运行已打开。运行使用 Core 实例；作者草稿与撤销历史保持冻结。";
			_status.ForeColor = SystemColors.ControlText;
			using var testForm = new BudgetScenarioTestRunForm(testRun);
			testForm.ShowDialog(this);
		}
		finally
		{
			testRun.End();
			if (restartRecoveryTimer && !_recoveryResourcesDisposed)
				_recoveryTimer.Start();
		}

		bool stateUnchanged = ReferenceEquals(_session, authoringSession)
			&& authoringSession.DocumentRevision == originalRevision
			&& authoringSession.CanUndo == originalCanUndo
			&& authoringSession.CanRedo == originalCanRedo
			&& authoringSession.IsDirty == originalDirty
			&& TryCaptureAuthoringState(authoringSession, out string afterState, out _)
			&& string.Equals(beforeState, afterState, StringComparison.Ordinal);
		_status.Text = stateUnchanged
			? $"试运行已结束并返回；模拟时间 {testRun.World.ElapsedSimulationSeconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} s，作者草稿与撤销历史保持不变。"
			: "试运行已返回，但作者文档或撤销历史状态发生变化，请检查恢复快照。";
		_status.ForeColor = stateUnchanged ? SystemColors.ControlText : Color.DarkRed;
		UpdateHistoryControls();
	}

	private static bool TryCaptureAuthoringState(BudgetScenarioAuthoringSession session,
		out string serializedState, out string reason)
	{
		serializedState = string.Empty;
		if (!session.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? snapshot, out reason)
			|| snapshot is null)
			return false;
		serializedState = System.Text.Json.JsonSerializer.Serialize(snapshot);
		return true;
	}

	private void RefreshPackagesAfterPublish(BudgetScenarioPackageIdentity identity)
	{
		_suppressPackageSelection = true;
		try
		{
			_packages.Items.Clear();
			if (BudgetScenarioLibrary.TryOpen(_scenarioRoot.Text, _catalog, _mapLibrary,
				out BudgetScenarioLibrary? library, out _) && library is not null)
				foreach (BudgetScenarioPackageEntry entry in library.Entries)
					_packages.Items.Add(new PackageChoice(entry));
				_packages.SelectedItem = _packages.Items.Cast<PackageChoice>()
					.FirstOrDefault(choice => choice.Entry.Identity == identity);
		}
		finally { _suppressPackageSelection = false; }
		LoadScenarioDataViews();
	}

	private void SelectTask(string taskId)
	{
		foreach (DataGridViewRow row in _taskGrid.Rows)
			if (row.Tag as string == taskId)
			{
				row.Selected = true;
				_taskGrid.CurrentCell = row.Cells[0];
				SelectTaskRow();
				return;
			}
	}

	private void UpdateTaskControls()
	{
		bool hasSession = _session is not null;
		bool isPatrol = _taskKind.SelectedItem is BudgetScenarioAiTaskKindOption
			{ Kind: UnitMissionTaskKind.PatrolBetweenWaypoints };
		bool isAreaPatrol = _taskKind.SelectedItem is BudgetScenarioAiTaskKindOption
			{ Kind: UnitMissionTaskKind.PatrolWithinArea };
		bool isRoute = _taskKind.SelectedItem is BudgetScenarioAiTaskKindOption
			{ Kind: UnitMissionTaskKind.FollowWaypointRoute };
		_waypointX.Enabled = hasSession && !isRoute;
		_waypointY.Enabled = hasSession && !isRoute;
		_secondaryWaypointX.Enabled = hasSession && isPatrol;
		_secondaryWaypointY.Enabled = hasSession && isPatrol;
		_patrolRadius.Enabled = hasSession && isAreaPatrol;
		_routeWaypoints.Enabled = hasSession && isRoute;
		_applyTask.Enabled = hasSession && _actor.SelectedItem is BudgetScenarioAiActorOption selectedActor
			&& _taskKind.SelectedItem is BudgetScenarioAiTaskKindOption
			&& (!isRoute || TryParseRouteWaypoints(_routeWaypoints.Text, out _, out _))
			&& (!isAreaPatrol || IsAreaPatrolActor(selectedActor.RequestId));
		_publish.Enabled = hasSession && _validationReport?.CanPublish == true;
		_saveAsCopy.Enabled = hasSession;
		_removeTask.Enabled = hasSession && _selectedTaskId is not null;
		UpdateReinforcementControls();
		UpdateAssetControls();
		UpdateObjectiveInputs();
		_applyScenarioRules.Enabled = hasSession;
		UpdateMapTaskControls();
		RefreshInitialAssetCanvas();
	}

	private void UpdateMapTaskControls()
	{
		if (_loading)
			return;
		int initialWaypointCount = ScenarioMapTaskEditing.GetWaypointCount(GetTaskMapPreview());
		int eventWaypointCount = ScenarioMapTaskEditing.GetWaypointCount(GetEventTaskMapPreview());
		bool canEditInitialTask = initialWaypointCount > 0;
		bool canEditEventTask = eventWaypointCount > 0;
		_editTaskWaypointOnMap.Enabled = canEditInitialTask;
		if (!canEditInitialTask && _editTaskWaypointOnMap.Checked)
			_editTaskWaypointOnMap.Checked = false;
		_editEventTaskWaypointOnMap.Enabled = canEditEventTask;
		if (!canEditEventTask && _editEventTaskWaypointOnMap.Checked)
			_editEventTaskWaypointOnMap.Checked = false;
		int waypointCount = _editEventTaskWaypointOnMap.Checked ? eventWaypointCount : initialWaypointCount;
		_mapTaskWaypointIndex.Enabled = waypointCount > 1;
		decimal maximum = Math.Max(1, waypointCount);
		_mapTaskWaypointIndex.Maximum = maximum;
		if (_mapTaskWaypointIndex.Value > maximum)
			_mapTaskWaypointIndex.Value = maximum;
	}

	private BudgetScenarioInitialAiTask? GetTaskMapPreview() =>
		TryBuildTaskFromControls(out BudgetScenarioInitialAiTask task, out _) ? task : null;

	private BudgetScenarioInitialAiTask? GetEventTaskMapPreview() =>
		TryBuildEventTaskMapPreview(out BudgetScenarioInitialAiTask task, out _) ? task : null;

	private bool TryBuildEventTaskMapPreview(out BudgetScenarioInitialAiTask task, out string reason)
	{
		task = new BudgetScenarioInitialAiTask();
		if (_session is null
			|| _reinforcementAction.SelectedItem is not BudgetScenarioEventActionOption
				{ Kind: BudgetScenarioEventActionKind.AssignAiMoveToWaypoint }
			|| _reinforcementAiActor.SelectedItem is not BudgetScenarioEventAiActorOption actor
			|| _reinforcementTaskKind.SelectedItem is not BudgetScenarioAiTaskKindOption taskKind)
		{
			reason = "先选择场景事件的 AI 航路动作和单位。";
			return false;
		}

		List<UnitMissionWaypoint> routeWaypoints = new();
		if (taskKind.Kind == UnitMissionTaskKind.PatrolWithinArea
			&& !IsAreaPatrolActor(actor.RequestId))
		{
			reason = "区域巡逻仅支持已授予的飞机或直升机。";
			return false;
		}
		if (taskKind.Kind == UnitMissionTaskKind.FollowWaypointRoute
			&& !TryParseRouteWaypoints(_reinforcementRouteWaypoints.Text, out routeWaypoints, out reason))
			return false;
		if (!ScenarioMapTaskEditing.TryCreateTaskPreview(_reinforcementTaskId.Text, actor.RequestId,
			taskKind.Kind, decimal.ToDouble(_reinforcementWaypointX.Value),
			decimal.ToDouble(_reinforcementWaypointY.Value),
			decimal.ToDouble(_reinforcementSecondaryWaypointX.Value),
			decimal.ToDouble(_reinforcementSecondaryWaypointY.Value),
			decimal.ToDouble(_reinforcementPatrolRadius.Value), routeWaypoints,
			out BudgetScenarioInitialAiTask? preview, out reason) || preview is null)
		{
			task = new BudgetScenarioInitialAiTask();
			return false;
		}
		task = preview;
		return true;
	}

	private bool TryBuildTaskFromControls(out BudgetScenarioInitialAiTask task, out string reason)
	{
		task = new BudgetScenarioInitialAiTask();
		if (_session is null || _actor.SelectedItem is not BudgetScenarioAiActorOption actor
			|| _taskKind.SelectedItem is not BudgetScenarioAiTaskKindOption taskKind)
		{
			reason = "先选择有效关卡、AI 单位和任务类型。";
			return false;
		}
		bool isPatrol = taskKind.Kind == UnitMissionTaskKind.PatrolBetweenWaypoints;
		bool isAreaPatrol = taskKind.Kind == UnitMissionTaskKind.PatrolWithinArea;
		bool isRoute = taskKind.Kind == UnitMissionTaskKind.FollowWaypointRoute;
		List<UnitMissionWaypoint> routeWaypoints = new();
		if (isRoute && !TryParseRouteWaypoints(_routeWaypoints.Text, out routeWaypoints, out reason))
			return false;
		task = new BudgetScenarioInitialAiTask
		{
			Id = _taskId.Text.Trim(),
			UnitAssetRequestId = actor.RequestId,
			Kind = taskKind.Kind,
			WaypointXKm = isRoute ? routeWaypoints[0].XKm : decimal.ToDouble(_waypointX.Value),
			WaypointYKm = isRoute ? routeWaypoints[0].YKm : decimal.ToDouble(_waypointY.Value),
			SecondaryWaypointXKm = isPatrol ? decimal.ToDouble(_secondaryWaypointX.Value) : 0.0,
			SecondaryWaypointYKm = isPatrol ? decimal.ToDouble(_secondaryWaypointY.Value) : 0.0,
			PatrolRadiusKm = isAreaPatrol ? decimal.ToDouble(_patrolRadius.Value) : 0.0,
			RouteWaypoints = routeWaypoints
		};
		reason = string.Empty;
		return true;
	}

	private void UpdateAssetControls()
	{
		if (_loading)
			return;
		bool isBattery = _assetKind.SelectedItem is AssetKindChoice { Value: BudgetScenarioAssetKind.PurchasedBattery };
		string? desiredCommandRoot = (_assetCommandRoot.SelectedItem as BudgetScenarioRelationOption)?.RequestId;
		string? desiredPowerSource = (_assetPowerSource.SelectedItem as BudgetScenarioRelationOption)?.RequestId;
		_assetLoadout.Enabled = _session is not null && !isBattery;
		bool supportsInitialUnitState = _session is not null && !isBattery
			&& _assetDefinition.SelectedItem is BudgetScenarioUnitOption;
		_assetInitialHealthPercent.Enabled = supportsInitialUnitState;
		if (!supportsInitialUnitState)
			_assetInitialHealthPercent.Clear();
		_assetInitialAutoControl.Enabled = supportsInitialUnitState;
		if (!supportsInitialUnitState)
			SetInitialAutoControlChoice(_assetInitialAutoControl, null);
		bool supportsRadarEmissionState = supportsInitialUnitState
			&& _assetDefinition.SelectedItem is BudgetScenarioUnitOption radarOption
			&& _session!.SupportsInitialRadarEmissionState(radarOption.DefinitionId);
		_assetInitialRadarEmission.Enabled = supportsRadarEmissionState;
		if (!supportsRadarEmissionState)
			SetInitialSensorStateChoice(_assetInitialRadarEmission, null);
		bool supportsEsmState = supportsInitialUnitState
			&& _assetDefinition.SelectedItem is BudgetScenarioUnitOption esmOption
			&& _session!.SupportsInitialEsmState(esmOption.DefinitionId);
		_assetInitialEsm.Enabled = supportsEsmState;
		if (!supportsEsmState)
			SetInitialSensorStateChoice(_assetInitialEsm, null);
		_assetInitialHeading.Enabled = supportsInitialUnitState;
		if (!supportsInitialUnitState)
			_assetInitialHeading.Clear();
		bool supportsAirState = _session is not null && !isBattery
			&& _assetDefinition.SelectedItem is BudgetScenarioUnitOption unit
			&& _session.SupportsInitialAirState(unit.DefinitionId);
		_assetInitialAltitude.Enabled = supportsAirState;
		_assetInitialTrueAirspeed.Enabled = supportsAirState;
		_assetInitialFuelMass.Enabled = supportsAirState;
		if (!supportsAirState)
		{
			_assetInitialAltitude.Clear();
			_assetInitialTrueAirspeed.Clear();
			_assetInitialFuelMass.Clear();
		}
		IReadOnlyList<BudgetScenarioRelationOption> rootOptions =
			_session is not null && !isBattery && _assetDefinition.SelectedItem is BudgetScenarioUnitOption rootMember
				&& _assetFaction.SelectedItem is FactionChoice memberFaction
			? _session.GetCommandRootOptions(rootMember.DefinitionId, memberFaction.Value, _selectedAssetRequestId)
			: [new BudgetScenarioRelationOption(null, "无（独立平台 / 暂不关联）")];
		IReadOnlyList<BudgetScenarioRelationOption> powerOptions =
			_session is not null && _assetFaction.SelectedItem is FactionChoice powerFaction
			? _session.GetPowerSourceOptions(powerFaction.Value, _selectedAssetRequestId)
			: [new BudgetScenarioRelationOption(null, "无（不需要外接电源 / 暂不连接）")];
		ResetRelationOptions(_assetCommandRoot, rootOptions, desiredCommandRoot);
		ResetRelationOptions(_assetPowerSource, powerOptions, desiredPowerSource);
		bool requiresCommandAssociation = !isBattery && _assetDefinition.SelectedItem is BudgetScenarioUnitOption commandMember
			&& _catalog.TryGetUnit(commandMember.DefinitionId, out UnitDefinition commandDefinition)
			&& (commandDefinition.AirDefenseRole != AirDefenseComponentRole.None
				|| commandDefinition.Kind is UnitKind.LogisticsVehicle or UnitKind.CommunicationsVehicle);
		bool requiresExternalPower = isBattery
			? _assetDefinition.SelectedItem is BudgetScenarioBatteryOption batteryOption
				&& _catalog.AirDefenseBatteryTemplates.FirstOrDefault(template => template.Id == batteryOption.TemplateId)
				?.Components.Any(component => _catalog.TryGetUnit(component.UnitDefinitionId, out UnitDefinition componentDefinition)
					&& componentDefinition.PowerDemandKw > 0.0) == true
			: _assetDefinition.SelectedItem is BudgetScenarioUnitOption powerConsumer
				&& _catalog.TryGetUnit(powerConsumer.DefinitionId, out UnitDefinition powerDefinition)
				&& powerDefinition.PowerDemandKw > 0.0;
		_assetCommandRoot.Enabled = requiresCommandAssociation && rootOptions.Count > 1;
		_assetPowerSource.Enabled = requiresExternalPower && powerOptions.Count > 1;
		_applyAsset.Enabled = _session is not null && _assetKind.SelectedItem is AssetKindChoice
			&& _assetFaction.SelectedItem is FactionChoice
			&& (isBattery ? _assetDefinition.SelectedItem is BudgetScenarioBatteryOption
				: _assetDefinition.SelectedItem is BudgetScenarioUnitOption);
		_removeAsset.Enabled = _session is not null && _selectedAssetRequestId is not null;
		_copyAssetGroup.Enabled = _session is not null && _assetGrid.SelectedRows.Count > 0;
	}

	private static void ResetRelationOptions(ComboBox combo,
		IReadOnlyList<BudgetScenarioRelationOption> options, string? selectedRequestId)
	{
		combo.BeginUpdate();
		try
		{
			combo.Items.Clear();
			foreach (BudgetScenarioRelationOption option in options)
				combo.Items.Add(option);
			combo.SelectedItem = options.FirstOrDefault(option => option.RequestId == selectedRequestId)
				?? options.FirstOrDefault(option => option.RequestId is null);
		}
		finally { combo.EndUpdate(); }
	}

	private static void SelectRelationOption(ComboBox combo, string? requestId)
	{
		combo.SelectedItem = combo.Items.Cast<BudgetScenarioRelationOption>()
			.FirstOrDefault(option => option.RequestId == requestId)
			?? combo.Items.Cast<BudgetScenarioRelationOption>().FirstOrDefault(option => option.RequestId is null);
	}

	private bool IsAreaPatrolActor(string requestId)
	{
		if (_session is null)
			return false;
		BudgetScenarioInitialAsset? asset = _session.GetInitialAssets()
			.FirstOrDefault(candidate => candidate.RequestId == requestId);
		return asset is { Kind: BudgetScenarioAssetKind.ScenarioGrant }
			&& _catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
			&& definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter;
	}

	private void UpdateReinforcementControls()
	{
		if (_loading)
			return;
		bool hasSession = _session is not null;
		BudgetScenarioEventActionKind? actionKind =
			(_reinforcementAction.SelectedItem as BudgetScenarioEventActionOption)?.Kind;
		BudgetScenarioReinforcementTriggerKind? triggerKind =
			(_reinforcementTrigger.SelectedItem as BudgetScenarioReinforcementTriggerOption)?.Kind;
		bool isReinforcement = actionKind == BudgetScenarioEventActionKind.AircraftReinforcement;
		bool isIncome = actionKind == BudgetScenarioEventActionKind.GrantBudgetIncome;
		bool isRepeatableAction = isReinforcement || isIncome;
		bool isWaypointAction = actionKind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint;
		bool isObjectiveAction = actionKind == BudgetScenarioEventActionKind.CompleteMissionObjective;
		bool isPatrolAction = isWaypointAction
			&& (_reinforcementTaskKind.SelectedItem as BudgetScenarioAiTaskKindOption)?.Kind
				== UnitMissionTaskKind.PatrolBetweenWaypoints;
		bool isAreaPatrolAction = isWaypointAction
			&& (_reinforcementTaskKind.SelectedItem as BudgetScenarioAiTaskKindOption)?.Kind
				== UnitMissionTaskKind.PatrolWithinArea;
		bool isRouteAction = isWaypointAction
			&& (_reinforcementTaskKind.SelectedItem as BudgetScenarioAiTaskKindOption)?.Kind
				== UnitMissionTaskKind.FollowWaypointRoute;
		BudgetScenarioReinforcementEvent? selectedEvent = _session?.GetReinforcementEvents()
			.FirstOrDefault(item => item.Id == _selectedReinforcementId);
		bool otherActionsAreRepeatable = selectedEvent is null
			|| selectedEvent.Actions.Where((_, index) => index != _reinforcementActions.SelectedIndex)
				.All(item => item.Kind is BudgetScenarioEventActionKind.AircraftReinforcement
					or BudgetScenarioEventActionKind.GrantBudgetIncome);
		Faction? actionFaction = isReinforcement
			? (_reinforcementAirport.SelectedItem as BudgetScenarioAirportOption)?.Faction
			: isWaypointAction
				? (_reinforcementAiActor.SelectedItem as BudgetScenarioEventAiActorOption)?.Faction
				: isObjectiveAction
					? (_reinforcementObjective.SelectedItem as BudgetScenarioEventObjectiveOption)?.VictoryFaction
				: isIncome
					? selectedEvent?.Faction ?? (_session?.PlayerFaction == Faction.Defender ? Faction.Attacker : Faction.Defender)
					: null;
		bool hasCompatibleTaskTrigger = _reinforcementTriggerTask.SelectedItem
			is BudgetScenarioTaskCompletionTriggerOption taskTrigger
			&& actionFaction == taskTrigger.Faction;
		bool hasCompatibleEventTrigger = _reinforcementTriggerEvent.SelectedItem
			is BudgetScenarioEventCompletionTriggerOption eventTrigger
			&& actionFaction == eventTrigger.Faction
			&& !string.Equals(eventTrigger.EventId, _reinforcementId.Text.Trim(), StringComparison.Ordinal);
		if ((!isRepeatableAction || !otherActionsAreRepeatable) && _reinforcementMaximumOccurrences.Value != 1)
			_reinforcementMaximumOccurrences.Value = 1;
		bool repeats = isRepeatableAction && otherActionsAreRepeatable && _reinforcementMaximumOccurrences.Value > 1;
		_reinforcementAirport.Enabled = isReinforcement;
		_reinforcementAircraft.Enabled = isReinforcement;
		_reinforcementAiActor.Enabled = isWaypointAction;
		_reinforcementObjective.Enabled = isObjectiveAction;
		_reinforcementIncomeFaction.Enabled = isIncome;
		_reinforcementIncomeAmount.Enabled = isIncome;
			_reinforcementTaskId.Enabled = isWaypointAction;
			_reinforcementTaskKind.Enabled = isWaypointAction;
		_reinforcementWaypointX.Enabled = isWaypointAction && !isRouteAction;
		_reinforcementWaypointY.Enabled = isWaypointAction && !isRouteAction;
		_reinforcementSecondaryWaypointX.Enabled = isPatrolAction;
		_reinforcementSecondaryWaypointY.Enabled = isPatrolAction;
		_reinforcementPatrolRadius.Enabled = isAreaPatrolAction;
		_reinforcementRouteWaypoints.Enabled = isRouteAction;
		_reinforcementMaximumOccurrences.Enabled = isRepeatableAction && otherActionsAreRepeatable;
		_reinforcementTime.Enabled = triggerKind == BudgetScenarioReinforcementTriggerKind.SimulationTime;
		_reinforcementTriggerAsset.Enabled = triggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed;
		_reinforcementTriggerTask.Enabled = triggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted;
		_reinforcementTriggerEvent.Enabled = triggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted;
		_reinforcementRepeatInterval.Enabled = repeats;
		_reinforcementContinueAfterFailure.Enabled = repeats;
		_applyReinforcement.Enabled = hasSession
			&& actionKind.HasValue
			&& triggerKind.HasValue
			&& (selectedEvent is null || _reinforcementActions.SelectedIndex >= 0
				|| selectedEvent.Actions.Count < BudgetMatchScenarioFactory.MaximumScenarioActionsPerEvent)
			&& (triggerKind != BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
				|| _reinforcementTriggerAsset.SelectedItem is BudgetScenarioEventAssetOption)
			&& (triggerKind != BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
				|| hasCompatibleTaskTrigger)
			&& (triggerKind != BudgetScenarioReinforcementTriggerKind.EventCompleted
				|| hasCompatibleEventTrigger)
			&& (!repeats || _reinforcementRepeatInterval.Value
				>= (decimal)BudgetMatchScenarioFactory.MinimumScenarioReinforcementRepeatIntervalSeconds)
			&& (isReinforcement
				? _reinforcementAirport.SelectedItem is BudgetScenarioAirportOption
					&& _reinforcementAircraft.SelectedItem is BudgetScenarioAircraftOption
			: isIncome
					? _reinforcementIncomeFaction.SelectedItem is BudgetScenarioIncomeFactionOption
						&& _reinforcementIncomeAmount.Value > 0
			: isWaypointAction
					? _reinforcementAiActor.SelectedItem is BudgetScenarioEventAiActorOption
						&& _reinforcementTaskKind.SelectedItem is BudgetScenarioAiTaskKindOption
						&& (!isRouteAction || TryParseRouteWaypoints(_reinforcementRouteWaypoints.Text, out _, out _))
						&& (!isAreaPatrolAction
							|| _reinforcementAiActor.SelectedItem is BudgetScenarioEventAiActorOption areaPatrolActor
								&& IsAreaPatrolActor(areaPatrolActor.RequestId))
						&& !string.IsNullOrWhiteSpace(_reinforcementTaskId.Text)
					: isObjectiveAction && _reinforcementObjective.SelectedItem is BudgetScenarioEventObjectiveOption);
		_removeReinforcement.Enabled = hasSession && _selectedReinforcementId is not null;
		_newReinforcementAction.Enabled = hasSession
			&& (selectedEvent is null
				|| selectedEvent.Actions.Count < BudgetMatchScenarioFactory.MaximumScenarioActionsPerEvent);
		_removeReinforcementAction.Enabled = selectedEvent is not null
			&& selectedEvent.Actions.Count > 1 && _selectedReinforcementActionIndex >= 0;
		UpdateMapTaskControls();
		if (_editEventTaskWaypointOnMap.Checked)
			RefreshInitialAssetCanvas();
	}

	private bool ConfirmDraftExit(string? preserveRecoveryDraftId = null)
	{
		bool hasDocumentChanges = _dirty || _session?.IsDirty == true;
		bool preserveCurrentRecovery = false;
		if (hasDocumentChanges)
		{
			BudgetScenarioDraftExitChoice choice = _draftExitChoiceOverrideForSelfTest
				?? PromptDraftExitChoice();
			switch (choice)
			{
				case BudgetScenarioDraftExitChoice.SaveRecoveryAndContinue:
					if (!SaveRecoveryDraft(automatic: false))
						return false;
					preserveCurrentRecovery = true;
					break;
				case BudgetScenarioDraftExitChoice.DiscardAndContinue:
					break;
				default:
					return false;
			}
		}
		if (!preserveCurrentRecovery
			&& !string.Equals(_session?.RecoveryDraftId, preserveRecoveryDraftId, StringComparison.Ordinal)
			&& !RemoveCurrentRecoveryDraft(out string reason))
		{
			SetStatus("未切换草稿；为保护恢复文件而停止丢弃：" + reason, failed: true);
			return false;
		}
		_dirty = false;
		return true;
	}

	private BudgetScenarioDraftExitChoice PromptDraftExitChoice()
	{
		DialogResult answer = MessageBox.Show(this,
			"当前关卡有未发布的已应用修改。选择“是”保存为可恢复草稿后继续；选择“否”丢弃修改及其恢复点后继续；选择“取消”留在当前关卡。尚未点击“应用”的控件输入不会包含在保存内容中。",
			Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button3);
		return answer switch
		{
			DialogResult.Yes => BudgetScenarioDraftExitChoice.SaveRecoveryAndContinue,
			DialogResult.No => BudgetScenarioDraftExitChoice.DiscardAndContinue,
			_ => BudgetScenarioDraftExitChoice.Cancel
		};
	}

	private void SetStatus(string message, bool failed)
	{
		_status.Text = message;
		_status.ForeColor = failed ? Color.DarkRed : SystemColors.ControlText;
		RefreshValidationReport();
		UpdateHistoryControls();
		ScheduleRecoveryAfterDocumentChange();
	}

	private void RefreshValidationReport(bool force = false)
	{
		if (_session is null)
		{
			_lastValidatedSession = null;
			_lastValidatedRevision = -1;
			_validationReport = null;
			_validationGrid.Rows.Clear();
			_validationSummary.Text = "打开关卡后显示 Core 校验结果。";
			_validateDraft.Enabled = false;
			_testDraft.Enabled = false;
			return;
		}

		_validateDraft.Enabled = true;
		if (!force && ReferenceEquals(_lastValidatedSession, _session)
			&& _lastValidatedRevision == _session.DocumentRevision && _validationReport is not null)
			return;

		_validationReport = _session.GetValidationReport();
		_lastValidatedSession = _session;
		_lastValidatedRevision = _session.DocumentRevision;
		_validationGrid.Rows.Clear();
		foreach (BudgetScenarioValidationIssue issue in _validationReport.Issues)
		{
			string target = issue.TargetId is null
				? issue.TargetKind.ToString()
				: $"{issue.TargetKind}/{issue.TargetId}";
			if (issue.XKm.HasValue && issue.YKm.HasValue)
				target += $" @ {issue.XKm.Value:0.####}, {issue.YKm.Value:0.####} km";
			int rowIndex = _validationGrid.Rows.Add(
				issue.Severity == BudgetScenarioValidationSeverity.Error ? "错误" : "警告",
				issue.Message, target, issue.FieldPath);
			_validationGrid.Rows[rowIndex].Tag = issue;
			_validationGrid.Rows[rowIndex].DefaultCellStyle.ForeColor =
				issue.Severity == BudgetScenarioValidationSeverity.Error ? Color.DarkRed : Color.DarkGoldenrod;
		}

		int errorCount = _validationReport.Issues.Count(issue => issue.Severity == BudgetScenarioValidationSeverity.Error);
		int warningCount = _validationReport.Issues.Count(issue => issue.Severity == BudgetScenarioValidationSeverity.Warning);
		_validationSummary.Text = _validationReport.CanPublish
			? "Core 校验通过：草稿可保存，且可发布为新版本。"
			: _validationReport.CanSaveDraft
				? $"草稿可保存；正式发布被阻止。错误 {errorCount} 项，警告 {warningCount} 项。"
				: $"Core 错误阻止草稿保存与发布。错误 {errorCount} 项，警告 {warningCount} 项。";
	}

	private void NavigateToValidationIssue(BudgetScenarioValidationIssue issue)
	{
		switch (issue.TargetKind)
		{
			case BudgetScenarioValidationTargetKind.InitialAsset:
				_scenarioDataTabs.SelectedIndex = 2;
			if (issue.TargetId is not null)
				SelectAsset(issue.TargetId);
				break;
			case BudgetScenarioValidationTargetKind.InitialAiTask:
				_scenarioDataTabs.SelectedIndex = 0;
			if (issue.TargetId is not null)
				SelectTask(issue.TargetId);
				break;
			case BudgetScenarioValidationTargetKind.ReinforcementEvent:
				_scenarioDataTabs.SelectedIndex = 1;
			if (issue.TargetId is not null)
				SelectReinforcement(issue.TargetId);
				break;
			case BudgetScenarioValidationTargetKind.MissionObjective:
				_scenarioDataTabs.SelectedIndex = 3;
			if (issue.TargetId is not null)
				SelectObjective(issue.TargetId);
				break;
			case BudgetScenarioValidationTargetKind.Map:
				_battlefieldMap.Focus();
				break;
			case BudgetScenarioValidationTargetKind.Rules:
				if (issue.FieldPath.Contains("missionObjective", StringComparison.Ordinal))
					_scenarioDataTabs.SelectedIndex = 3;
				else if (issue.FieldPath.Contains("reinforcementEvents", StringComparison.Ordinal))
					_scenarioDataTabs.SelectedIndex = 1;
				else
				{
					_editorTabs.SelectedIndex = 4;
					if (issue.FieldPath.Contains("initialBudget", StringComparison.Ordinal))
						_defenderBudget.Focus();
					else
						_deploymentZones.Focus();
				}
				break;
			case BudgetScenarioValidationTargetKind.Scenario:
				if (issue.FieldPath.Contains("initialAssets", StringComparison.Ordinal))
					_scenarioDataTabs.SelectedIndex = 2;
				else
					_scenarioInfo.Focus();
				break;
		}
	}

	private void UpdateHistoryControls()
	{
		_undoDocument.Enabled = _session?.CanUndo == true;
		_redoDocument.Enabled = _session?.CanRedo == true;
		_saveRecoveryDraft.Enabled = _session?.IsDirty == true && _validationReport?.CanSaveDraft == true;
		_publish.Enabled = _session is not null && _validationReport?.CanPublish == true;
		_saveAsCopy.Enabled = _session is not null;
		_testDraft.Enabled = _session is not null && _validationReport?.CanPublish == true;
		_draftState.Text = _session is null
			? "未打开关卡"
			: _dirty ? "草稿有未发布修改" : "与已发布版本一致";
	}

	internal bool SaveRecoveryDraftForSelfTest() => SaveRecoveryDraft(automatic: false);
	internal string StatusTextForSelfTest => _status.Text;

	internal BudgetScenarioValidationReport? ValidationReportForSelfTest => _validationReport;

	internal BudgetScenarioAuthoringSession? CurrentSessionForSelfTest => _session;
	internal string? SelectedScenarioPackageForSelfTest => _packages.SelectedItem is PackageChoice selected
		? $"{selected.Entry.Identity.Id}@{selected.Entry.Identity.Version}"
		: null;
	internal int InitialAssetGridRowCountForSelfTest =>
		_assetGrid.Rows.Cast<DataGridViewRow>().Count(row => !row.IsNewRow);
	internal bool HasUnsavedDocumentForSelfTest => _dirty || _session?.IsDirty == true;

	internal bool TestRunEnabledForSelfTest => _testDraft.Enabled;

	internal bool InitializeDocumentLibraryForSelfTest(string scenarioRoot, string mapRoot, out string reason)
	{
		if (_session is not null)
		{
			reason = "文档库性能回归必须从未打开文档的窗体开始。";
			return false;
		}
		_scenarioRoot.Text = scenarioRoot;
		_mapRoot.Text = mapRoot;
		RefreshPackages();
		if (_session is null)
		{
			reason = _status.Text;
			return false;
		}
		reason = string.Empty;
		return true;
	}

	internal bool SelectScenarioPackageForSelfTest(string scenarioId, string version, out string reason)
	{
		if (_dirty || _session?.IsDirty == true)
		{
			reason = "性能回归只允许在文档干净时切换已发布包。";
			return false;
		}

		PackageChoice? choice = _packages.Items.Cast<PackageChoice>().FirstOrDefault(item =>
			string.Equals(item.Entry.Identity.Id, scenarioId, StringComparison.Ordinal)
			&& string.Equals(item.Entry.Identity.Version, version, StringComparison.Ordinal));
		if (choice is null)
		{
			reason = $"文档库中找不到 {scenarioId} {version}。";
			return false;
		}

		bool priorSuppression = _suppressPackageSelection;
		_suppressPackageSelection = true;
		try
		{
			_packages.SelectedItem = choice;
		}
		finally
		{
			_suppressPackageSelection = priorSuppression;
		}
		LoadSelectedPackage();
		if (_session is not null
			&& string.Equals(_session.ScenarioId, scenarioId, StringComparison.Ordinal)
			&& string.Equals(_session.Version, version, StringComparison.Ordinal))
		{
			reason = string.Empty;
			return true;
		}

		reason = _status.Text;
		return false;
	}

	internal bool RequestScenarioPackageSwitchForSelfTest(string scenarioId, string version,
		BudgetScenarioDraftExitChoice exitChoice, out bool switched, out string reason)
	{
		switched = false;
		PackageChoice? choice = _packages.Items.Cast<PackageChoice>().FirstOrDefault(item =>
			string.Equals(item.Entry.Identity.Id, scenarioId, StringComparison.Ordinal)
			&& string.Equals(item.Entry.Identity.Version, version, StringComparison.Ordinal));
		if (choice is null)
		{
			reason = $"文档库中找不到 {scenarioId} {version}。";
			return false;
		}

		_draftExitChoiceOverrideForSelfTest = exitChoice;
		bool priorSuppression = _suppressPackageSelection;
		_suppressPackageSelection = true;
		try
		{
			_packages.SelectedItem = choice;
		}
		finally
		{
			_suppressPackageSelection = priorSuppression;
		}
		try
		{
			LoadSelectedPackage();
		}
		finally
		{
			_draftExitChoiceOverrideForSelfTest = null;
		}

		switched = _session is not null
			&& string.Equals(_session.ScenarioId, scenarioId, StringComparison.Ordinal)
			&& string.Equals(_session.Version, version, StringComparison.Ordinal);
		reason = switched ? string.Empty : _status.Text;
		return true;
	}

	internal bool LocateValidationIssueForSelfTest(string code, string targetId)
	{
		BudgetScenarioValidationIssue? issue = _validationReport?.Issues.FirstOrDefault(candidate =>
			candidate.Code == code && candidate.TargetId == targetId);
		if (issue is null)
			return false;
		NavigateToValidationIssue(issue);
		return true;
	}

	internal int SelectedScenarioDataTabForSelfTest => _scenarioDataTabs.SelectedIndex;
	internal string? SelectedObjectiveForSelfTest => _selectedObjectiveId;

	internal bool RecoverySaveEnabledForSelfTest => _saveRecoveryDraft.Enabled;

	internal bool RecoveryTimerEnabledForSelfTest => _recoveryTimer.Enabled;

	internal bool WaitForRecoveryTimerForSelfTest(TimeSpan timeout)
	{
		_recoveryTimer.Interval = 1;
		System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
		while (timer.Elapsed < timeout)
		{
			Application.DoEvents();
			if (_session?.RecoveryFileSha256 is not null)
				return true;
			Thread.Sleep(1);
		}
		return _session?.RecoveryFileSha256 is not null;
	}

	private static string NextVersion(string current)
	{
		string[] parts = current.Split('.');
		if (parts.Length != 3 || !int.TryParse(parts[2], out int patch) || patch == int.MaxValue)
			return "1.0.0";
		return $"{parts[0]}.{parts[1]}.{patch + 1}";
	}

	private static DataGridView CreateValidationIssueGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToResizeRows = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			MultiSelect = false,
			ReadOnly = true,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect
		};
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "severity",
			HeaderText = "级别",
			AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
			Width = 64,
			SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "message",
			HeaderText = "原因",
			FillWeight = 180,
			SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "target",
			HeaderText = "对象 / 位置",
			FillWeight = 110,
			SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "fieldPath",
			HeaderText = "稳定字段路径",
			FillWeight = 110,
			SortMode = DataGridViewColumnSortMode.NotSortable
		});
		return grid;
	}

	private static DataGridView CreateTaskGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToResizeRows = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			MultiSelect = false,
			ReadOnly = true,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect
		};
		grid.Columns.Add("taskId", "任务 ID");
		grid.Columns.Add("actor", "AI 单位请求 ID");
		grid.Columns.Add("kind", "任务类型");
		grid.Columns.Add("x", "航点 / 中心 X (km)");
		grid.Columns.Add("y", "航点 / 中心 Y (km)");
		grid.Columns.Add("x2", "航点 2 X (km)");
		grid.Columns.Add("y2", "航点 2 Y (km)");
		grid.Columns.Add("radius", "区域半径 (km)");
		return grid;
	}

	private static DataGridView CreateReinforcementGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToResizeRows = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			MultiSelect = false,
			ReadOnly = true,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect
		};
		grid.Columns.Add("eventId", "事件 ID");
		grid.Columns.Add("trigger", "Core 条件");
		grid.Columns.Add("occurrences", "次数 / 间隔");
		grid.Columns.Add("actionTarget", "动作目标");
		grid.Columns.Add("actionDetails", "动作参数");
		return grid;
	}

	private static DataGridView CreateAssetGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToResizeRows = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			MultiSelect = true,
			ReadOnly = true,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect
		};
		grid.Columns.Add("requestId", "稳定请求 ID");
		grid.Columns.Add("kind", "类型");
		grid.Columns.Add("faction", "阵营");
		grid.Columns.Add("definition", "单位 / 编组");
		grid.Columns.Add("commandRoot", "指挥根");
		grid.Columns.Add("powerSource", "直接电源");
		grid.Columns.Add("x", "X (km)");
		grid.Columns.Add("y", "Y (km)");
		grid.Columns.Add("initialState", "初始状态");
		return grid;
	}

	private static DataGridView CreateObjectiveGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToResizeRows = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			MultiSelect = false,
			ReadOnly = true,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect
		};
		grid.Columns.Add("objectiveId", "条件 ID");
		grid.Columns.Add("kind", "条件");
		grid.Columns.Add("mode", "组关系");
		grid.Columns.Add("asset", "稳定资产 ID");
		grid.Columns.Add("targetFaction", "阵营");
		grid.Columns.Add("time", "仿真秒");
		return grid;
	}

	private static DataGridView CreateDeploymentZoneGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			AllowUserToAddRows = true,
			AllowUserToDeleteRows = true,
			AllowUserToResizeRows = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			MultiSelect = false,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.CellSelect,
			Height = 120
		};
		var faction = new DataGridViewComboBoxColumn { Name = "faction", HeaderText = "阵营", DataSource = Enum.GetValues<Faction>() };
		grid.Columns.Add(faction);
		grid.Columns.Add("minX", "最小 X");
		grid.Columns.Add("maxX", "最大 X");
		grid.Columns.Add("minY", "最小 Y");
		grid.Columns.Add("maxY", "最大 Y");
		return grid;
	}

	private static NumericUpDown CreateCoordinateControl() => new()
	{
		Minimum = 0,
		Maximum = 50_000,
		DecimalPlaces = 4,
		Increment = 0.1M,
		ThousandsSeparator = true,
		Dock = DockStyle.Fill
	};

	private static NumericUpDown CreatePatrolRadiusControl() => new()
	{
		Minimum = 0.6M,
		Maximum = 50_000,
		Value = 5,
		DecimalPlaces = 4,
		Increment = 0.1M,
		ThousandsSeparator = true,
		Dock = DockStyle.Fill
	};

	private static NumericUpDown CreateSimulationTimeControl() => new()
	{
		Minimum = 0,
		Maximum = 604_800,
		DecimalPlaces = 2,
		Increment = 1M,
		ThousandsSeparator = true,
		Dock = DockStyle.Fill
	};

	private static NumericUpDown CreateBudgetControl() => new()
	{
		Minimum = 0,
		Maximum = 1_000_000_000_000M,
		DecimalPlaces = 0,
		Increment = 1_000_000M,
		ThousandsSeparator = true,
		Dock = DockStyle.Fill
	};

	private static NumericUpDown CreatePercentControl() => new()
	{
		Minimum = 0,
		Maximum = 100,
		DecimalPlaces = 0,
		Increment = 1,
		Dock = DockStyle.Fill
	};

	private sealed record FactionChoice(Faction Value)
	{
		public override string ToString() => Value == Faction.Attacker ? "进攻方" : "防守方";
	}

	private sealed record AssetKindChoice(BudgetScenarioAssetKind Value, string Label)
	{
		public override string ToString() => Label;
	}

	private sealed record ObjectiveKindChoice(BudgetScenarioObjectiveKind Value)
	{
		public override string ToString() => DisplayObjectiveKind(Value);
	}

	private sealed record ObjectiveModeChoice(BudgetScenarioObjectiveCompletionMode Value)
	{
		public override string ToString() => Value == BudgetScenarioObjectiveCompletionMode.All ? "全部达成（All）" : "任一达成（Any）";
	}

	private sealed record PackageChoice(BudgetScenarioPackageEntry Entry)
	{
		public override string ToString() => $"{Entry.Identity.Id} {Entry.Identity.Version}  —  {Entry.Name}";
	}

	private sealed record BattlefieldChoice(string SelectionKey, string Label)
	{
		public override string ToString() => Label;
	}

	private sealed record StarterChoice(string Id, string Name)
	{
		public override string ToString() => Name;
	}
}
