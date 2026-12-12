using System.Globalization;
using System.Text;
using System.Text.Json;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal enum UnitDefinitionDraftExitChoice
{
	Save,
	Discard,
	Cancel
}

internal sealed class UnitDefinitionAuthoringDialog : Form
{
	private sealed record TemplateChoice(string Id, string Name, UnitKind Kind)
	{
		public override string ToString() => $"{Name} — {Kind} [{Id}]";
	}

	private sealed record SensorModalityChoice(SensorModality Value, string Label)
	{
		public override string ToString() => Label;
	}

	private sealed record LoadoutPresetChoice(LoadoutPreset Preset)
	{
		public override string ToString() =>
			$"{Preset.Name} — {Preset.Id}（{Preset.Entries.Sum(entry => (long)entry.Count)} 件挂载）";
	}

	private readonly PriceProfileEditorSession _session;
	private readonly UnitDefinitionDraftRecoveryStore _draftRecoveryStore;
	private readonly System.Windows.Forms.Timer _draftRecoveryTimer = new() { Interval = 750 };
	private readonly Func<UnitDefinitionDraftExitChoice>? _draftExitChoiceProvider;
	private readonly Func<DialogResult>? _recoverySwitchChoiceProvider;
	private readonly string _packageContentShaAtOpen;
	private readonly ComboBox _template = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly TextBox _localId = new() { Dock = DockStyle.Fill };
	private readonly TextBox _name = new() { Dock = DockStyle.Fill };
	private readonly TextBox _country = new() { Dock = DockStyle.Fill };
	private readonly TextBox _servicePeriod = new() { Dock = DockStyle.Fill };
	private readonly TextBox _authorNotes = new() { Dock = DockStyle.Fill, Multiline = true, Height = 88, MaxLength = 4096, ScrollBars = ScrollBars.Vertical };
	private readonly TextBox _publicSourceUrl = new() { Dock = DockStyle.Fill, MaxLength = 2048 };
	private readonly Label _kind = new() { AutoSize = true, Anchor = AnchorStyles.Left };
	private readonly NumericUpDown _hitPoints = NumberField(100_000_000m, 1, 1000m);
	private readonly NumericUpDown _maxSpeedKph = NumberField(20_000m, 1, 1m);
	private readonly NumericUpDown _detectionKm = NumberField(100_000m, 3, 1m);
	private readonly NumericUpDown _signature = NumberField(1_000_000m, 6, 0.1m, 0.000001m);
	private readonly NumericUpDown _infraredSignatureScale = NumberField(10m, 9, 0.01m);
	private readonly NumericUpDown _hardpoints = NumberField(256m, 0, 1m);
	private readonly NumericUpDown _defaultAltitudeKm = NumberField(100m, 3, 0.1m);
	private readonly NumericUpDown _autoEngagementChannels = NumberField(256m, 0, 1m);
	private readonly NumericUpDown _autoMissilesPerTarget = NumberField(64m, 0, 1m);
	private readonly NumericUpDown _radarTrackChannels = NumberField(512m, 0, 1m);
	private readonly NumericUpDown _countermeasureCount = NumberField(10_000m, 0, 1m);
	private readonly CheckBox _hasRwr = new() { Text = "具备 RWR", AutoSize = true };
	private readonly CheckBox _hasEcm = new() { Text = "具备 ECM", AutoSize = true };
	private readonly CheckBox _supportsAutomaticCountermeasures = new() { Text = "支持自动干扰弹程序", AutoSize = true };
	private readonly NumericUpDown _electronicWarfareRadiusKm = NumberField(100_000m, 3, 1m);
	private readonly NumericUpDown _electronicWarfareEffect = NumberField(1m, 3, 0.01m);
	private readonly ComboBox _radarBand = EnumPicker<RadarBand>();
	private readonly ComboBox _sensorModality = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly ComboBox _radarRecognition = EnumPicker<RadarRecognitionCapability>();
	private readonly CheckedListBox _radarFunctions = FlagPicker<RadarFunction>();
	private readonly ComboBox _radarScanMechanism = EnumPicker<RadarScanMechanism>();
	private readonly NumericUpDown _radarAzimuthDegrees = NumberField(360m, 1, 1m);
	private readonly NumericUpDown _radarRotationPeriodSeconds = NumberField(100_000m, 2, 0.1m);
	private readonly NumericUpDown _radarBeamWidthDegrees = NumberField(360m, 2, 0.1m);
	private readonly ComboBox _supportsTws = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _rwrDetectionKm = NumberField(100_000m, 3, 1m);
	private readonly CheckedListBox _rwrBands = new() { CheckOnClick = true, Dock = DockStyle.Fill, Height = 128 };
	private readonly ComboBox _rwrBearingResolution = EnumPicker<RwrBearingResolution>();
	private readonly NumericUpDown _rwrCoverageDegrees = NumberField(360m, 1, 1m);
	private readonly ComboBox _rwrEmitterRecognition = EnumPicker<RwrEmitterRecognition>();
	private readonly CheckedListBox _electronicWarfareFunctions = FlagPicker<ElectronicWarfareFunction>();
	private readonly NumericUpDown _communicationJammingRadiusKm = NumberField(100_000m, 3, 1m);
	private readonly NumericUpDown _communicationJammingEffect = NumberField(1m, 3, 0.01m);
	private readonly NumericUpDown _navigationJammingRadiusKm = NumberField(100_000m, 3, 1m);
	private readonly NumericUpDown _navigationJammingEffect = NumberField(1m, 3, 0.01m);
	private readonly NumericUpDown _dataLinkJammingResistance = NumberField(1m, 3, 0.01m);
	private readonly NumericUpDown _communicationRelayRangeKm = NumberField(100_000m, 3, 1m);
	private readonly NumericUpDown _dataLinkJammingResistanceBonus = NumberField(0.5m, 3, 0.01m);
	private readonly TextBox _airDefenseSystemLocalId = new() { Dock = DockStyle.Fill };
	private readonly NumericUpDown _airDefenseCoordinationRangeKm = NumberField(100_000m, 3, 1m, 0m);
	private readonly ComboBox _sonarMode = EnumPicker<SonarMode>();
	private readonly NumericUpDown _activeSonarDetectionKm = NumberField(100_000m, 2, 0.1m);
	private readonly NumericUpDown _passiveSonarDetectionKm = NumberField(100_000m, 2, 0.1m);
	private readonly NumericUpDown _sonarSignatureScale = NumberField(3m, 3, 0.01m, 0.15m);
	private readonly TextBox _hullNumberPrefix = new() { Dock = DockStyle.Fill };
	private readonly NumericUpDown _hullNumberStart = NumberField(2_147_483_647m, 0, 1m, 1m);
	private readonly NumericUpDown _submergedDepthKm = NumberField(0.5m, 3, 0.01m);
	private readonly NumericUpDown _maximumCargoMassKg = NumberField(100_000_000m, 2, 1m);
	private readonly TextBox _maximumCargoMassDataStatus = new() { Dock = DockStyle.Fill };
	private readonly TextBox _maximumCargoMassSourceUrl = new() { Dock = DockStyle.Fill };
	private readonly NumericUpDown _resupplyTimeMultiplier = NumberField(1m, 3, 0.01m, 0.2m);
	private readonly NumericUpDown _maintenanceRadiusKm = NumberField(100_000_000m, 3, 1m);
	private readonly NumericUpDown _maintenanceRateHitPointsPerMinute = NumberField(100_000_000m, 3, 1m);
	private readonly NumericUpDown _wingAreaM2 = NumberField(600m, 2, 0.5m);
	private readonly NumericUpDown _referenceMassKg = NumberField(250_000m, 1, 100m);
	private readonly NumericUpDown _fuelMassKg = NumberField(160_000m, 1, 100m);
	private readonly NumericUpDown _fuelEnduranceMinutes = NumberField(100_000_000m, 1, 1m);
	private readonly NumericUpDown _militaryThrustNewton = NumberField(2_000_000m, 0, 1_000m);
	private readonly NumericUpDown _afterburnerMultiplier = NumberField(2m, 3, 0.01m, 1m);
	private readonly NumericUpDown _afterburnerFuelMultiplier = NumberField(3m, 3, 0.01m, 1m);
	private readonly CheckBox _maximumTakeoffMassEnabled = new() { Text = "启用质量上限", AutoSize = true };
	private readonly NumericUpDown _maximumTakeoffMassKg = NumberField(500_000m, 1, 100m, 1_000m);
	private readonly CheckBox _takeoffThrustEnabled = new() { Text = "单独指定起飞推力", AutoSize = true };
	private readonly NumericUpDown _takeoffThrustNewton = NumberField(2_000_000m, 0, 1_000m, 10_000m);
	private readonly ComboBox _militaryThrustRatingCondition = EnumPicker<AircraftThrustRatingCondition>();
	private readonly ComboBox _aircraftPropulsionKind = EnumPicker<AircraftPropulsionKind>();
	private readonly NumericUpDown _supersonicDragIncrement = NumberField(0.2m, 4, 0.001m);
	private readonly NumericUpDown _positiveGLimit = NumberField(15m, 2, 0.1m, 1.5m);
	private readonly NumericUpDown _negativeGLimit = NumberField(-0.5m, 2, 0.1m, -8m);
	private readonly NumericUpDown _stallAngleOfAttack = NumberField(25m, 2, 0.1m, 5m);
	private readonly NumericUpDown _maximumAngleOfAttack = NumberField(40m, 2, 0.1m, 8m);
	private readonly NumericUpDown _liftSlopePerDegree = NumberField(0.2m, 3, 0.005m, 0.02m);
	private readonly NumericUpDown _trimLiftCoefficient = NumberField(1.2m, 3, 0.01m, 0.05m);
	private readonly NumericUpDown _maximumLiftCoefficient = NumberField(3.0m, 3, 0.01m, 0.4m);
	private readonly NumericUpDown _zeroLiftDragCoefficient = NumberField(0.18m, 4, 0.001m, 0.008m);
	private readonly NumericUpDown _inducedDragFactor = NumberField(0.25m, 4, 0.001m, 0.005m);
	private readonly NumericUpDown _maximumPitchRate = NumberField(60m, 2, 1m, 5m);
	private readonly NumericUpDown _maximumRollRate = NumberField(240m, 2, 1m, 20m);
	private readonly NumericUpDown _controlResponseSeconds = NumberField(1.2m, 3, 0.01m, 0.08m);
	private readonly NumericUpDown _maximumYawRate = NumberField(45m, 2, 0.5m, 1m);
	private readonly CheckBox _rotorPowerModelEnabled = new() { Text = "启用 Core 旋翼功率限制", AutoSize = true };
	private readonly NumericUpDown _rotorDiskAreaM2 = NumberField(10_000m, 2, 1m);
	private readonly NumericUpDown _maximumRotorShaftPowerWatts = NumberField(100_000_000m, 0, 10_000m);
	private readonly NumericUpDown _rotorUsefulPowerFractionEstimate = NumberField(1m, 3, 0.01m);
	private readonly NumericUpDown _maximumShaftPowerKilowatts = NumberField(200_000m, 6, 0.001m);
	private readonly NumericUpDown _propellerEfficiencyEstimate = NumberField(0.95m, 3, 0.01m, 0.2m);
	private readonly NumericUpDown _minimumPowerSpeedMetersPerSecond = NumberField(150m, 2, 1m, 5m);
	private readonly DataGridView _weapons = CreateWeaponGrid();
	private readonly ListBox _loadoutPresetList = new() { Dock = DockStyle.Fill, IntegralHeight = false };
	private readonly Label _loadoutPresetDescription = new() { AutoSize = true, MaximumSize = new Size(850, 0) };
	private readonly Button _addLoadoutPreset = new() { Text = "添加预设", AutoSize = true };
	private readonly Button _editLoadoutPreset = new() { Text = "编辑预设", AutoSize = true };
	private readonly Button _removeLoadoutPreset = new() { Text = "删除预设", AutoSize = true };
	private readonly Button _resumeLoadoutPresetDraft = new() { Text = "继续挂载预设草稿", AutoSize = true, Enabled = false };
	private readonly List<LoadoutPreset> _authoredLoadoutPresets = new();
	private readonly DataGridView _publicSpeedEnvelope = CreatePublicSpeedEnvelopeGrid();
	private readonly Button _addPublicSpeedEnvelopePoint = new() { Text = "添加高度点", AutoSize = true };
	private readonly Button _removePublicSpeedEnvelopePoint = new() { Text = "删除选中点", AutoSize = true };
	private readonly CheckBox _engineThrustProfileEnabled = new() { Text = "使用来源型发动机最大推力表（固定翼喷气机）", AutoSize = true };
	private readonly TextBox _engineThrustVariant = new() { Dock = DockStyle.Fill };
	private readonly TextBox _engineThrustSourceUrl = new() { Dock = DockStyle.Fill };
	private readonly TextBox _engineThrustSourceConditions = new() { Dock = DockStyle.Fill, Multiline = true, Height = 54, ScrollBars = ScrollBars.Vertical };
	private readonly TextBox _engineThrustDataReadMethod = new() { Dock = DockStyle.Fill, Multiline = true, Height = 54, ScrollBars = ScrollBars.Vertical };
	private readonly NumericUpDown _engineThrustEngineCount = NumberField(8m, 0, 1m, 1m);
	private readonly DataGridView _engineThrustPoints = CreateEngineThrustGrid();
	private readonly Button _addEngineThrustPoint = new() { Text = "添加推力点", AutoSize = true };
	private readonly Button _removeEngineThrustPoint = new() { Text = "删除选中点", AutoSize = true };
	private readonly CheckBox _engineFuelFlowProfileEnabled = new() { Text = "使用来源型发动机燃油流量曲线（固定翼喷气机）", AutoSize = true };
	private readonly TextBox _engineFuelFlowVariant = new() { Dock = DockStyle.Fill };
	private readonly TextBox _engineFuelFlowSourceUrl = new() { Dock = DockStyle.Fill };
	private readonly TextBox _engineFuelFlowSourceConditions = new() { Dock = DockStyle.Fill, Multiline = true, Height = 54, ScrollBars = ScrollBars.Vertical };
	private readonly TextBox _engineFuelFlowDataReadMethod = new() { Dock = DockStyle.Fill, Multiline = true, Height = 54, ScrollBars = ScrollBars.Vertical };
	private readonly NumericUpDown _engineFuelFlowEngineCount = NumberField(8m, 0, 1m, 1m);
	private readonly NumericUpDown _engineFuelFlowGraphResolution = NumberField(1_000_000m, 6, 0.001m, 0.001m);
	private readonly DataGridView _engineFuelFlowMilitaryCurves = CreateFuelFlowCurveGrid();
	private readonly DataGridView _engineFuelFlowMaximumAfterburnerCurves = CreateFuelFlowCurveGrid();
	private readonly Button _addEngineFuelFlowMilitaryCurve = new() { Text = "添加军用高度曲线", AutoSize = true };
	private readonly Button _removeEngineFuelFlowMilitaryCurve = new() { Text = "删除选中曲线", AutoSize = true };
	private readonly Button _addEngineFuelFlowMaximumAfterburnerCurve = new() { Text = "添加加力高度曲线", AutoSize = true };
	private readonly Button _removeEngineFuelFlowMaximumAfterburnerCurve = new() { Text = "删除选中曲线", AutoSize = true };
	private readonly CheckBox _confirmEstimatedPrice = new()
	{
		Text = "确认写入 Core 生成的 Estimated 平台单价；默认挂载由 Core 按武器价格另行报价",
		AutoSize = true,
		Anchor = AnchorStyles.Left
	};
	private readonly Label _idPreview = new() { AutoSize = true, Anchor = AnchorStyles.Left };
	private readonly Label _pricePreview = new() { AutoSize = true, Anchor = AnchorStyles.Left, MaximumSize = new Size(760, 0) };
	private readonly Button _create = new() { Text = "创建并由 Core 校验", AutoSize = true, Enabled = false };
	private readonly Button _cancel = new() { Text = "取消", AutoSize = true, DialogResult = DialogResult.Cancel };
	private readonly Button _undoDraft = new() { Text = "撤销", AutoSize = true, Enabled = false };
	private readonly Button _redoDraft = new() { Text = "重做", AutoSize = true, Enabled = false };
	private readonly Button _saveDraft = new() { Text = "保存恢复草稿", AutoSize = true, Enabled = false };
	private readonly Button _restoreDraft = new() { Text = "恢复草稿…", AutoSize = true, Enabled = false };
	private readonly Label _draftStatus = new() { AutoSize = true, MaximumSize = new Size(520, 0) };
	private readonly List<UnitDefinitionAuthoringFormState> _undoHistory = new();
	private readonly List<UnitDefinitionAuthoringFormState> _redoHistory = new();
	private string _draftId = Guid.NewGuid().ToString("N");
	private UnitDefinitionAuthoringFormState? _lastObservedState;
	private LoadoutPresetAuthoringDraftState? _pendingLoadoutPresetDraft;
	private string _baselineStateJson = string.Empty;
	private bool _draftTrackingReady;
	private bool _capturingDraftState;
	private bool _applyingDraftState;
	private bool _hasPublishedUnitType;
	private bool _loadingControls;
	private bool _previewRefreshPending;
	private static readonly JsonSerializerOptions DraftJsonOptions = new()
	{
		MaxDepth = 48,
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		WriteIndented = false
	};

	public string CreatedDefinitionId { get; private set; } = string.Empty;
	public long CreatedPlatformPrice { get; private set; }
	public long CreatedDefaultDeploymentPrice { get; private set; }

	public UnitDefinitionAuthoringDialog(PriceProfileEditorSession session)
		: this(session, draftRecoveryStore: null, draftExitChoiceProvider: null,
			recoverySwitchChoiceProvider: null)
	{
	}

	internal UnitDefinitionAuthoringDialog(PriceProfileEditorSession session,
		UnitDefinitionDraftRecoveryStore? draftRecoveryStore,
		Func<UnitDefinitionDraftExitChoice>? draftExitChoiceProvider = null,
		Func<DialogResult>? recoverySwitchChoiceProvider = null)
	{
		_session = session;
		_packageContentShaAtOpen = session.PackageContentSha256;
		string localLow = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		_draftRecoveryStore = draftRecoveryStore ?? new UnitDefinitionDraftRecoveryStore(
			Path.Combine(localLow, "StrategicAirDefenseSandbox", "UnitDefinitionDraftRecovery"));
		_draftExitChoiceProvider = draftExitChoiceProvider;
		_recoverySwitchChoiceProvider = recoverySwitchChoiceProvider;
		Text = "从 Core 模板派生并编辑单位类型";
		StartPosition = FormStartPosition.CenterParent;
		MinimumSize = new Size(820, 760);
		Size = new Size(1020, 900);
		Font = new Font("Segoe UI", 9F);
		_supportsTws.Items.AddRange(["由 Core 推导", "支持", "不支持"]);
		_sensorModality.Items.AddRange([
			new SensorModalityChoice(SensorModality.ActiveRadar, "主动雷达（发射）"),
			new SensorModalityChoice(SensorModality.PassiveElectroOptical, "无源光电/红外（不发射）")
		]);
		foreach (RadarBand band in Enum.GetValues<RadarBand>().Where(value => value != RadarBand.None))
			_rwrBands.Items.Add(band);
		BuildLayout();
		WireEvents();
		LoadTemplates();
		AttachDraftTracking();
		_lastObservedState = CaptureFormState();
		_baselineStateJson = SerializeFormState(_lastObservedState);
		_draftTrackingReady = true;
		_draftRecoveryTimer.Tick += (_, _) => SaveRecoveryDraft(automatic: true);
		_draftRecoveryTimer.Stop();
		RefreshDraftRecoveryUi();
		FormClosing += HandleFormClosing;
	}

	private void BuildLayout()
	{
		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 3,
			Padding = new Padding(12)
		};
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		Controls.Add(root);

		root.Controls.Add(new Label
		{
			Text = "新定义使用项目命名空间 ID；类别沿用所选 Core 模板。兼容武器、雷达/RWR/电子战和飞行动力参数会进入真实 Core 定义，保存前重载包并执行实际默认挂载部署校验。",
			AutoSize = true,
			MaximumSize = new Size(940, 0),
			Padding = new Padding(0, 0, 0, 10)
		}, 0, 0);

		var pages = new TabControl { Dock = DockStyle.Fill };
		pages.TabPages.Add(BuildGeneralPage());
		pages.TabPages.Add(BuildSensorPage());
		pages.TabPages.Add(BuildMaritimePage());
		pages.TabPages.Add(BuildLogisticsPage());
		pages.TabPages.Add(BuildLoadoutPage());
		pages.TabPages.Add(BuildAircraftPage());
		root.Controls.Add(pages, 0, 1);

		var buttons = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.RightToLeft,
			AutoSize = true,
			Padding = new Padding(0, 8, 0, 0)
		};
		buttons.Controls.Add(_cancel);
		buttons.Controls.Add(_create);
		buttons.Controls.Add(_redoDraft);
		buttons.Controls.Add(_undoDraft);
		buttons.Controls.Add(_restoreDraft);
		buttons.Controls.Add(_saveDraft);
		buttons.Controls.Add(_draftStatus);
		root.Controls.Add(buttons, 0, 2);
		AcceptButton = _create;
		CancelButton = _cancel;
	}

	private TabPage BuildGeneralPage()
	{
		var fields = CreateFieldsPanel();
		AddRow(fields, 0, "单位类型模板", _template);
		AddRow(fields, 1, "本地 ID（小写）", _localId);
		AddRow(fields, 2, "显示名称", _name);
		AddRow(fields, 3, "国家/地区", _country);
		AddRow(fields, 4, "服役年代/期间", _servicePeriod);
		AddRow(fields, 5, "单位类别（模板）", _kind);
		AddRow(fields, 6, "耐久值", _hitPoints);
		AddRow(fields, 7, "最大速度（km/h）", _maxSpeedKph);
		AddRow(fields, 8, "传感器探测范围（km）", _detectionKm);
		AddRow(fields, 9, "游戏内可探测特征系数", _signature);
		AddSectionHeader(fields, 10, "航空目标的热特征系数是游戏内相对代理值，只参与红外/成像红外导引头的目标与热焰弹信号比较；不是实测红外辐射或雷达截面积。");
		AddRow(fields, 11, "红外热特征系数（游戏代理值）", _infraredSignatureScale);
		AddRow(fields, 12, "挂点/非机炮槽位数", _hardpoints);
		AddRow(fields, 13, "默认高度（km）", _defaultAltitudeKm);
		AddRow(fields, 14, "自动交战并发通道", _autoEngagementChannels);
		AddRow(fields, 15, "每目标自动发射上限", _autoMissilesPerTarget);
		AddRow(fields, 16, "雷达航迹通道", _radarTrackChannels);
		AddRow(fields, 17, "干扰弹初始数量", _countermeasureCount);
		AddRow(fields, 18, "自动干扰弹能力", _supportsAutomaticCountermeasures);
		AddRow(fields, 19, "数据链抗干扰系数", _dataLinkJammingResistance);
		AddSectionHeader(fields, 20, "通信中继能力由 Core 链路系统消费；仅通信载具可以编辑，覆盖外不提供抗干扰加成。");
		AddRow(fields, 21, "通信中继范围（km）", _communicationRelayRangeKm);
		AddRow(fields, 22, "数据链抗干扰加成（Core 有效上限 0.5）", _dataLinkJammingResistanceBonus);
		AddSectionHeader(fields, 23, "防空编组由 Core 按系统 ID、阵营和三维协调距离连接；留空保持单独编组。Core 当前有效协调距离上限为 45 km。");
		AddRow(fields, 24, "包内防空编组 ID（同 ID 才共享）", _airDefenseSystemLocalId);
		AddRow(fields, 25, "防空协调距离（km；0=Core 默认）", _airDefenseCoordinationRangeKm);
		AddRow(fields, 26, "最终稳定 ID", _idPreview);
		AddRow(fields, 27, "Core 单位与默认挂载报价", _pricePreview);
		AddRow(fields, 28, "价格确认", _confirmEstimatedPrice);
		AddSectionHeader(fields, 29, "来源链接只记录作者提供的通用参考，不自动核验网页内容，也不代表所有参数均由该来源公开校准。模板说明和来源不会继承到新定义。Core 会拒绝非 HTTP(S) 来源链接。");
		AddRow(fields, 30, "单位公开来源 URL（可选）", _publicSourceUrl);
		AddRow(fields, 31, "作者补充说明（仅此新定义）", _authorNotes);
		return Page("基本与交战", fields);
	}

	private TabPage BuildSensorPage()
	{
		var fields = CreateFieldsPanel();
		AddSectionHeader(fields, 0, "传感器模式由 Core 共享探测管线消费；无源光电/红外不产生雷达辐射或 RWR 雷达告警，并受地形、天气与视距影响。仅探测范围大于零的平台可编辑。切换模式不会清除其他雷达参数。");
		AddRow(fields, 1, "主搜索传感器模式", _sensorModality);
		AddSectionHeader(fields, 2, "主动雷达参数（仅在主动雷达模式下生效；留空/默认仍按 Core 平台规则推导）");
		AddRow(fields, 3, "雷达波段", _radarBand);
		AddRow(fields, 4, "雷达功能", _radarFunctions);
		AddRow(fields, 5, "目标识别能力", _radarRecognition);
		AddRow(fields, 6, "扫描机制", _radarScanMechanism);
		AddRow(fields, 7, "方位覆盖（度）", _radarAzimuthDegrees);
		AddRow(fields, 8, "扫描周期（秒）", _radarRotationPeriodSeconds);
		AddRow(fields, 9, "波束宽度（度）", _radarBeamWidthDegrees);
		AddRow(fields, 10, "TWS", _supportsTws);
		AddSectionHeader(fields, 11, "被动 RWR（关闭 RWR 时，下面设置不产生设备能力）");
		AddRow(fields, 12, "RWR", _hasRwr);
		AddRow(fields, 13, "探测距离（km）", _rwrDetectionKm);
		AddRow(fields, 14, "可探测波段（空选沿用 Core 平台默认）", _rwrBands);
		AddRow(fields, 15, "方位分辨率", _rwrBearingResolution);
		AddRow(fields, 16, "覆盖角（度）", _rwrCoverageDegrees);
		AddRow(fields, 17, "辐射源识别能力", _rwrEmitterRecognition);
		AddSectionHeader(fields, 18, "电子战与干扰");
		AddRow(fields, 19, "ECM", _hasEcm);
		AddRow(fields, 20, "电子战功能", _electronicWarfareFunctions);
		AddRow(fields, 21, "雷达干扰范围（km）", _electronicWarfareRadiusKm);
		AddRow(fields, 22, "雷达干扰效果（0–1）", _electronicWarfareEffect);
		AddRow(fields, 23, "通信干扰范围（km）", _communicationJammingRadiusKm);
		AddRow(fields, 24, "通信干扰效果（0–1）", _communicationJammingEffect);
		AddRow(fields, 25, "导航干扰范围（km）", _navigationJammingRadiusKm);
		AddRow(fields, 26, "导航干扰效果（0–1）", _navigationJammingEffect);
		return Page("传感器与电子战", fields);
	}

	private TabPage BuildMaritimePage()
	{
		var fields = CreateFieldsPanel();
		AddSectionHeader(fields, 0, "舰艇字段写入同一 Core 单位定义；声纳参数由 Core 传感器系统消费，舰号按同阵营/同定义的部署顺序生成。非海军单位不可编辑这些字段。");
		AddRow(fields, 1, "声纳配置", _sonarMode);
		AddRow(fields, 2, "主动声纳探测范围（km）", _activeSonarDetectionKm);
		AddRow(fields, 3, "被动声纳探测范围（km）", _passiveSonarDetectionKm);
		AddRow(fields, 4, "声纳目标特征系数", _sonarSignatureScale);
		AddRow(fields, 5, "舰号前缀", _hullNumberPrefix);
		AddRow(fields, 6, "舰号起始序号", _hullNumberStart);
		AddSectionHeader(fields, 7, "潜艇专属参数；水面舰艇和其他平台保留模板原值。");
		AddRow(fields, 8, "下潜深度（km）", _submergedDepthKm);
		return Page("舰艇与声纳", fields);
	}

	private TabPage BuildLogisticsPage()
	{
		var fields = CreateFieldsPanel();
		AddSectionHeader(fields, 0, "后勤字段写入同一 Core UnitDefinition：载货质量限制真实陆运与空运（固定翼运输机/直升机）任务装载量，补弹倍率和维修覆盖由 Core 仿真消费。载货质量可由后勤车辆及具备运输能力的航空平台编辑。载货质量变更会清空继承的来源；Core 校验状态说明及公开 HTTP(S) 地址格式，但不代替人工核验来源内容。");
		AddRow(fields, 1, "最大载货质量（kg）", _maximumCargoMassKg);
		AddRow(fields, 2, "载货质量数据状态/适用范围", _maximumCargoMassDataStatus);
		AddRow(fields, 3, "载货质量公开来源 URL", _maximumCargoMassSourceUrl);
		AddRow(fields, 4, "补弹时间倍率（0.2–1.0）", _resupplyTimeMultiplier);
		AddRow(fields, 5, "维修覆盖半径（km）", _maintenanceRadiusKm);
		AddRow(fields, 6, "维修速率（HP/分钟）", _maintenanceRateHitPointsPerMinute);
		return Page("后勤保障", fields);
	}

	private TabPage BuildLoadoutPage()
	{
		var page = new TabPage("挂载");
		var pages = new TabControl { Dock = DockStyle.Fill };
		var compatiblePage = new TabPage("兼容武器与默认载荷");
		var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
		layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		layout.Controls.Add(new Label
		{
			Text = "勾选 Core 允许该单位使用的武器，并设置默认数量。机炮弹数不占挂点；飞机/直升机的其余挂载总数不能超过挂点。模板专属挂载预设不会被静默复制；Core 会按新兼容清单生成通用方案。",
			AutoSize = true,
			MaximumSize = new Size(900, 0),
			Padding = new Padding(0, 0, 0, 8)
		}, 0, 0);
		layout.Controls.Add(_weapons, 0, 1);
		compatiblePage.Controls.Add(layout);
		pages.TabPages.Add(compatiblePage);
		pages.TabPages.Add(BuildLoadoutPresetPage());
		page.Controls.Add(pages);
		return page;
	}

	private TabPage BuildLoadoutPresetPage()
	{
		var page = new TabPage("自定义挂载预设");
		var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(10) };
		layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		layout.Controls.Add(new Label
		{
			Text = "仅适用于飞机/直升机。这里定义的方案会保存到同一个 Core UnitDefinition，并由战斗中的挂载切换使用；不会复制所选模板的预设。作者方案不自动代表真实服役挂载。",
			AutoSize = true,
			MaximumSize = new Size(900, 0),
			Padding = new Padding(0, 0, 0, 8)
		}, 0, 0);
		layout.Controls.Add(_loadoutPresetList, 0, 1);
		layout.Controls.Add(_loadoutPresetDescription, 0, 2);
		var toolbar = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.LeftToRight,
			AutoSize = true,
			Padding = new Padding(0, 8, 0, 0)
		};
		toolbar.Controls.Add(_addLoadoutPreset);
		toolbar.Controls.Add(_editLoadoutPreset);
		toolbar.Controls.Add(_removeLoadoutPreset);
		toolbar.Controls.Add(_resumeLoadoutPresetDraft);
		layout.Controls.Add(toolbar, 0, 3);
		page.Controls.Add(layout);
		return page;
	}

	private TabPage BuildAircraftPage()
	{
		var fields = CreateFieldsPanel();
		AddSectionHeader(fields, 0, "飞行参数直接编辑 Core 的 AircraftConfig：升力/阻力曲线和姿态响应会进入同一固定步飞行动力学。修改性能参数但未改速度包线时，会清除继承的包线点；作者改过的包线点保留各自来源/条件，而整体配置会标记为 Estimated。任务航时沿用 Core 的 FuelEnduranceMinutes；0 表示平台默认值，正数由 Core 按 15–1440 分钟限制后用于任务油量。");
		AddRow(fields, 1, "机翼面积（m²）", _wingAreaM2);
		AddRow(fields, 2, "参考质量（kg）", _referenceMassKg);
		AddRow(fields, 3, "燃油容量（kg）", _fuelMassKg);
		AddRow(fields, 4, "任务航时（分钟；0=Core 默认）", _fuelEnduranceMinutes);
		AddRow(fields, 5, "军用推力（N）", _militaryThrustNewton);
		AddRow(fields, 6, "加力推力倍率", _afterburnerMultiplier);
		AddRow(fields, 7, "正过载限制（G）", _positiveGLimit);
		AddRow(fields, 8, "负过载限制（G）", _negativeGLimit);
		AddRow(fields, 9, "失速迎角（度）", _stallAngleOfAttack);
		AddRow(fields, 10, "最大迎角（度）", _maximumAngleOfAttack);
		AddRow(fields, 11, "升力曲线斜率（/度）", _liftSlopePerDegree);
		AddRow(fields, 12, "零迎角升力系数", _trimLiftCoefficient);
		AddRow(fields, 13, "最大升力系数", _maximumLiftCoefficient);
		AddRow(fields, 14, "零升阻力系数", _zeroLiftDragCoefficient);
		AddRow(fields, 15, "诱导阻力因子", _inducedDragFactor);
		AddRow(fields, 16, "最大俯仰速率（度/秒）", _maximumPitchRate);
		AddRow(fields, 17, "最大滚转速率（度/秒）", _maximumRollRate);
		AddRow(fields, 18, "控制响应时间（秒）", _controlResponseSeconds);
		AddRow(fields, 19, "最大偏航速率（度/秒）", _maximumYawRate);
		AddRow(fields, 20, "加力燃油倍率", _afterburnerFuelMultiplier);
		AddRow(fields, 21, "最大起飞质量（kg）", CreateOptionalNumericRow(_maximumTakeoffMassEnabled, _maximumTakeoffMassKg));
		AddRow(fields, 22, "起飞推力（N）", CreateOptionalNumericRow(_takeoffThrustEnabled, _takeoffThrustNewton));
		AddRow(fields, 23, "军用推力额定条件", _militaryThrustRatingCondition);
		AddRow(fields, 24, "跨声速附加阻力估计", _supersonicDragIncrement);
		AddSectionHeader(fields, 25, "直升机旋翼功率（仅直升机可编辑；数值直接进入 Core 固定步旋翼功率限制。功率比例是显式估计，不能代替公开来源数据。）");
		AddRow(fields, 26, "旋翼功率模型", _rotorPowerModelEnabled);
		AddRow(fields, 27, "旋翼盘面积（m²）", _rotorDiskAreaM2);
		AddRow(fields, 28, "最大旋翼轴功率（W）", _maximumRotorShaftPowerWatts);
		AddRow(fields, 29, "可用诱导功率比例（估计）", _rotorUsefulPowerFractionEstimate);
		AddSectionHeader(fields, 30, "固定翼动力模式选择会切换同一 Core AircraftConfig 的发动机物理分支；涡桨功率字段或喷气机专用参数仅在对应模式下可编辑。");
		AddRow(fields, 31, "固定翼推进类型", _aircraftPropulsionKind);
		AddSectionHeader(fields, 32, "固定翼涡桨驱动（功率、效率估计和低速速度下限进入现有固定步推力计算。）");
		AddRow(fields, 33, "最大轴功率（kW）", _maximumShaftPowerKilowatts);
		AddRow(fields, 34, "螺旋桨效率估计（0.20–0.95）", _propellerEfficiencyEstimate);
		AddRow(fields, 35, "低速推力换算速度下限（m/s）", _minimumPowerSpeedMetersPerSecond);
		AddSectionHeader(fields, 36, "公开最大平飞真空速包线（每个高度点必须记录来源与条件；速度输入 TAS km/h 或 Mach 二选一。留空表示沿用平台最大速度。修改包线会解除 AircraftConfig 的模板来源，但不改写其他数据点的来源记录。）");
		AddRow(fields, 37, "来源条件高度点", CreatePublicSpeedEnvelopeEditor());
		AddSectionHeader(fields, 38, "来源型发动机最大推力表只用于固定翼喷气机的加力指令，并通过同一 Core 固定步推力计算；表格为每台发动机 lbf。每个高度至少两个 Mach 点，至少两个严格递增高度切片，相邻切片须满足 Core 覆盖约束。表内数值不代表安装推力；超出来源范围时 Core 会标记为估算边缘保持。");
		AddRow(fields, 39, "发动机推力数据", _engineThrustProfileEnabled);
		AddRow(fields, 40, "发动机型号/子型", _engineThrustVariant);
		AddRow(fields, 41, "来源 URL", _engineThrustSourceUrl);
		AddRow(fields, 42, "来源条件", _engineThrustSourceConditions);
		AddRow(fields, 43, "读数方法与覆盖说明", _engineThrustDataReadMethod);
		AddRow(fields, 44, "发动机数量", _engineThrustEngineCount);
		AddRow(fields, 45, "高度/Mach/每台发动机 lbf", CreateEngineThrustEditor());
		AddSectionHeader(fields, 46, "燃油流量图仅对固定翼喷气机开放，接入同一AircraftConfig并由Core UpdateFuel固定步消费。两组曲线分别表示军用推力和最大加力；高度每行一条曲线，Mach样本按 first Mach + n × step 均匀排列，lb/h为每台发动机值。样本按英文逗号分隔并用小数点；表不提供区间外源数据，Core仍以原估算模型回退。");
		AddRow(fields, 47, "发动机燃油流量数据", _engineFuelFlowProfileEnabled);
		AddRow(fields, 48, "发动机型号/子型", _engineFuelFlowVariant);
		AddRow(fields, 49, "来源 URL", _engineFuelFlowSourceUrl);
		AddRow(fields, 50, "来源条件", _engineFuelFlowSourceConditions);
		AddRow(fields, 51, "读数方法与覆盖说明", _engineFuelFlowDataReadMethod);
		AddRow(fields, 52, "发动机数量", _engineFuelFlowEngineCount);
		AddRow(fields, 53, "图表读数精度（lb/h）", _engineFuelFlowGraphResolution);
		AddRow(fields, 54, "军用/MAX AB曲线", CreateEngineFuelFlowEditor());
		TabPage page = Page("飞行动力参数", fields);
		page.Tag = "aircraft";
		return page;
	}

	private static FlowLayoutPanel CreateOptionalNumericRow(CheckBox toggle, NumericUpDown value)
	{
		var row = new FlowLayoutPanel
		{
			AutoSize = true,
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false
		};
		toggle.Margin = new Padding(3, 5, 12, 3);
		value.Dock = DockStyle.None;
		value.Width = 240;
		row.Controls.Add(toggle);
		row.Controls.Add(value);
		return row;
	}

	private static TabPage Page(string title, TableLayoutPanel fields)
	{
		var page = new TabPage(title);
		var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10) };
		fields.Dock = DockStyle.Top;
		scroll.Controls.Add(fields);
		page.Controls.Add(scroll);
		return page;
	}

	private static TableLayoutPanel CreateFieldsPanel()
	{
		var fields = new TableLayoutPanel
		{
			Dock = DockStyle.Top,
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			ColumnCount = 2,
			Padding = new Padding(0, 4, 12, 8)
		};
		fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235F));
		fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		return fields;
	}

	private static void AddRow(TableLayoutPanel panel, int row, string label, Control control)
	{
		panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		panel.Controls.Add(new Label
		{
			Text = label,
			AutoSize = true,
			Anchor = AnchorStyles.Left,
			Padding = new Padding(0, 6, 8, 0)
		}, 0, row);
		control.Margin = new Padding(3, 4, 3, 4);
		if (control is TextBox textBox)
			textBox.MinimumSize = new Size(0, 26);
		panel.Controls.Add(control, 1, row);
	}

	private static void AddSectionHeader(TableLayoutPanel panel, int row, string text)
	{
		panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		var label = new Label
		{
			Text = text,
			AutoSize = true,
			Font = new Font("Segoe UI", 9F, FontStyle.Bold),
			Padding = new Padding(0, 9, 0, 3),
			MaximumSize = new Size(850, 0)
		};
		panel.Controls.Add(label, 0, row);
		panel.SetColumnSpan(label, 2);
	}

	private void LoadTemplates()
	{
		_template.Items.Clear();
		foreach (UnitDefinition unit in _session.GetUnitTemplates())
			_template.Items.Add(new TemplateChoice(unit.Id, unit.Name, unit.Kind));
		if (_template.Items.Count > 0)
			_template.SelectedIndex = 0;
	}

	private void WireEvents()
	{
		_template.SelectedIndexChanged += (_, _) =>
		{
			if (_loadingControls || _applyingDraftState)
				return;
			LoadTemplateDefaults();
			RecordFormEdit();
		};
		_loadoutPresetList.SelectedIndexChanged += (_, _) => UpdateLoadoutPresetControls();
		_addLoadoutPreset.Click += (_, _) => EditLoadoutPreset(existing: null);
		_editLoadoutPreset.Click += (_, _) =>
		{
			if (_loadoutPresetList.SelectedItem is LoadoutPresetChoice choice)
				EditLoadoutPreset(choice.Preset);
		};
		_removeLoadoutPreset.Click += (_, _) => RemoveSelectedLoadoutPreset();
		_resumeLoadoutPresetDraft.Click += (_, _) => ResumeLoadoutPresetDraft();
		_undoDraft.Click += (_, _) => UndoDraftEdit();
		_redoDraft.Click += (_, _) => RedoDraftEdit();
		_saveDraft.Click += (_, _) => SaveRecoveryDraft(automatic: false);
		_restoreDraft.Click += (_, _) => OpenRecoveryDrafts();
		foreach (TextBox field in new[] { _localId, _name, _country, _servicePeriod, _authorNotes, _publicSourceUrl, _maximumCargoMassDataStatus, _maximumCargoMassSourceUrl, _airDefenseSystemLocalId })
			field.TextChanged += (_, _) => UpdatePreview();
		foreach (TextBox field in new[] { _engineThrustVariant, _engineThrustSourceUrl, _engineThrustSourceConditions, _engineThrustDataReadMethod })
			field.TextChanged += (_, _) => UpdatePreview();
		foreach (TextBox field in new[] { _engineFuelFlowVariant, _engineFuelFlowSourceUrl, _engineFuelFlowSourceConditions, _engineFuelFlowDataReadMethod })
			field.TextChanged += (_, _) => UpdatePreview();
		_hullNumberPrefix.TextChanged += (_, _) => UpdatePreview();
		_maximumCargoMassKg.ValueChanged += (_, _) =>
		{
			if (!_loadingControls && _template.SelectedItem is TemplateChoice choice
				&& _session.Catalog.TryGetUnit(choice.Id, out UnitDefinition template)
				&& _maximumCargoMassKg.Value != ToControlValue(template.MaximumCargoMassKg, _maximumCargoMassKg.Maximum))
			{
				_maximumCargoMassDataStatus.Clear();
				_maximumCargoMassSourceUrl.Clear();
			}
			UpdateCargoProvenanceControlState();
			UpdatePreview();
		};
		foreach (NumericUpDown field in new[]
			{
				_hitPoints, _maxSpeedKph, _detectionKm, _signature, _infraredSignatureScale, _hardpoints, _defaultAltitudeKm,
				_autoEngagementChannels, _autoMissilesPerTarget, _radarTrackChannels, _countermeasureCount,
				_electronicWarfareRadiusKm, _electronicWarfareEffect, _radarAzimuthDegrees,
				_radarRotationPeriodSeconds, _radarBeamWidthDegrees, _rwrDetectionKm, _rwrCoverageDegrees,
				_communicationJammingRadiusKm, _communicationJammingEffect, _navigationJammingRadiusKm,
				_navigationJammingEffect, _dataLinkJammingResistance, _communicationRelayRangeKm,
				_dataLinkJammingResistanceBonus,
				_airDefenseCoordinationRangeKm,
				_activeSonarDetectionKm, _passiveSonarDetectionKm, _sonarSignatureScale,
				_hullNumberStart, _submergedDepthKm,
				_resupplyTimeMultiplier, _maintenanceRadiusKm, _maintenanceRateHitPointsPerMinute,
				_wingAreaM2, _referenceMassKg, _fuelMassKg, _fuelEnduranceMinutes, _militaryThrustNewton,
				_afterburnerFuelMultiplier, _maximumTakeoffMassKg, _takeoffThrustNewton, _supersonicDragIncrement,
				_afterburnerMultiplier, _positiveGLimit, _negativeGLimit, _stallAngleOfAttack, _maximumAngleOfAttack,
				_liftSlopePerDegree, _trimLiftCoefficient, _maximumLiftCoefficient, _zeroLiftDragCoefficient,
				_inducedDragFactor, _maximumPitchRate, _maximumRollRate, _controlResponseSeconds, _maximumYawRate,
				_rotorDiskAreaM2, _maximumRotorShaftPowerWatts, _rotorUsefulPowerFractionEstimate,
				_maximumShaftPowerKilowatts, _propellerEfficiencyEstimate, _minimumPowerSpeedMetersPerSecond,
				_engineThrustEngineCount, _engineFuelFlowEngineCount, _engineFuelFlowGraphResolution
			})
			field.ValueChanged += (_, _) => UpdatePreview();
		foreach (ComboBox field in new[]
			{ _radarBand, _sensorModality, _radarRecognition, _radarScanMechanism, _supportsTws, _rwrBearingResolution, _rwrEmitterRecognition, _sonarMode, _militaryThrustRatingCondition })
			field.SelectedIndexChanged += (_, _) => UpdatePreview();
		_aircraftPropulsionKind.SelectedIndexChanged += (_, _) =>
		{
			if (_loadingControls)
				return;
			UpdateAircraftOptionalControlState();
			UpdatePreview();
		};
		_detectionKm.ValueChanged += (_, _) =>
		{
			_sensorModality.Enabled = _detectionKm.Value > 0m;
			UpdatePreview();
		};
		foreach (CheckBox field in new[]
			{ _hasRwr, _hasEcm, _supportsAutomaticCountermeasures, _confirmEstimatedPrice, _maximumTakeoffMassEnabled, _takeoffThrustEnabled, _rotorPowerModelEnabled, _engineThrustProfileEnabled, _engineFuelFlowProfileEnabled })
			field.CheckedChanged += (_, _) => UpdatePreview();
		_engineThrustProfileEnabled.CheckedChanged += (_, _) => UpdateEngineThrustControlState();
		_engineFuelFlowProfileEnabled.CheckedChanged += (_, _) => UpdateEngineFuelFlowControlState();
		_publicSpeedEnvelope.CellValueChanged += (_, _) => UpdatePreview();
		_publicSpeedEnvelope.RowsAdded += (_, _) => UpdatePreview();
		_publicSpeedEnvelope.RowsRemoved += (_, _) => UpdatePreview();
		_addPublicSpeedEnvelopePoint.Click += (_, _) => AddPublicSpeedEnvelopePoint();
		_removePublicSpeedEnvelopePoint.Click += (_, _) => RemoveSelectedPublicSpeedEnvelopePoints();
		_engineThrustPoints.CellValueChanged += (_, _) => UpdatePreview();
		_engineThrustPoints.RowsAdded += (_, _) => UpdatePreview();
		_engineThrustPoints.RowsRemoved += (_, _) => UpdatePreview();
		_engineThrustPoints.DataError += (_, args) =>
		{
			args.ThrowException = false;
			_pricePreview.Text = "发动机推力表必须填写有限数值。";
			_create.Enabled = false;
		};
		foreach (DataGridView grid in new[] { _engineFuelFlowMilitaryCurves, _engineFuelFlowMaximumAfterburnerCurves })
		{
			grid.CellValueChanged += (_, _) => UpdatePreview();
			grid.RowsAdded += (_, _) => UpdatePreview();
			grid.RowsRemoved += (_, _) => UpdatePreview();
			grid.DataError += (_, args) =>
			{
				args.ThrowException = false;
				_pricePreview.Text = "燃油流量高度曲线必须包含有效数字和逗号分隔的Mach样本。";
				_create.Enabled = false;
			};
		}
		_addEngineThrustPoint.Click += (_, _) => AddEngineThrustPoint();
		_removeEngineThrustPoint.Click += (_, _) => RemoveSelectedEngineThrustPoints();
		_addEngineFuelFlowMilitaryCurve.Click += (_, _) => AddFuelFlowCurve(_engineFuelFlowMilitaryCurves);
		_removeEngineFuelFlowMilitaryCurve.Click += (_, _) => RemoveSelectedFuelFlowCurves(_engineFuelFlowMilitaryCurves);
		_addEngineFuelFlowMaximumAfterburnerCurve.Click += (_, _) => AddFuelFlowCurve(_engineFuelFlowMaximumAfterburnerCurves);
		_removeEngineFuelFlowMaximumAfterburnerCurve.Click += (_, _) => RemoveSelectedFuelFlowCurves(_engineFuelFlowMaximumAfterburnerCurves);
		_maximumTakeoffMassEnabled.CheckedChanged += (_, _) => UpdateAircraftOptionalControlState();
		_takeoffThrustEnabled.CheckedChanged += (_, _) => UpdateAircraftOptionalControlState();
		_rotorPowerModelEnabled.CheckedChanged += (_, _) => UpdateAircraftOptionalControlState();
		foreach (CheckedListBox field in new[] { _radarFunctions, _rwrBands, _electronicWarfareFunctions })
			field.ItemCheck += (_, _) => SchedulePreviewRefresh();
		_weapons.CellValueChanged += WeaponCellValueChanged;
		_weapons.CellEndEdit += (_, _) => UpdatePreview();
		_weapons.CurrentCellDirtyStateChanged += (_, _) =>
		{
			if (_weapons.IsCurrentCellDirty)
				_weapons.CommitEdit(DataGridViewDataErrorContexts.Commit);
		};
		_weapons.DataError += (_, args) =>
		{
			args.ThrowException = false;
			_pricePreview.Text = "武器数量必须是 0–10,000 的整数。";
			_create.Enabled = false;
		};
		_create.Click += (_, _) => CreateUnitType();
	}

	private void AttachDraftTracking()
	{
		foreach ((string _, Control control) in EnumerateDraftControls())
		{
			switch (control)
			{
				case TextBox textBox:
					textBox.TextChanged += (_, _) => RecordFormEdit();
					break;
				case NumericUpDown numeric:
					numeric.ValueChanged += (_, _) => RecordFormEdit();
					break;
				case CheckBox checkBox:
					checkBox.CheckedChanged += (_, _) => RecordFormEdit();
					break;
				case ComboBox comboBox:
					comboBox.SelectedIndexChanged += (_, _) => RecordFormEdit();
					break;
				case CheckedListBox checkedListBox:
					checkedListBox.ItemCheck += (_, _) => PostRecordFormEdit();
					break;
				case DataGridView grid:
					grid.CellValueChanged += (_, _) => RecordFormEdit();
					grid.CellEndEdit += (_, _) => RecordFormEdit();
					grid.RowsAdded += (_, _) => RecordFormEdit();
					grid.RowsRemoved += (_, _) => RecordFormEdit();
					break;
			}
		}
	}

	private IEnumerable<(string Name, Control Control)> EnumerateDraftControls()
	{
		return GetType().GetFields(System.Reflection.BindingFlags.Instance
			| System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly)
			.Select(field => (field.Name, field.GetValue(this) as Control))
			.Where(entry => entry.Item2 is TextBox or NumericUpDown or CheckBox or ComboBox
				or CheckedListBox or DataGridView)
			.Select(entry => (entry.Name, entry.Item2!))
			.OrderBy(entry => entry.Name, StringComparer.Ordinal)
			.ToArray();
	}

	private static string GetDraftControlKind(Control control) => control switch
	{
		TextBox => "text",
		NumericUpDown => "number",
		CheckBox => "check",
		ComboBox => "combo",
		CheckedListBox => "checked-list",
		DataGridView => "grid",
		_ => throw new InvalidOperationException($"不支持恢复控件类型 {control.GetType().Name}。")
	};

	private UnitDefinitionAuthoringFormState CaptureFormState()
	{
		if (_capturingDraftState)
			throw new InvalidOperationException("单位草稿状态不能递归快照。");
		_capturingDraftState = true;
		try
		{
			var state = new UnitDefinitionAuthoringFormState
			{
				TemplateId = (_template.SelectedItem as TemplateChoice)?.Id ?? string.Empty,
				Presets = _authoredLoadoutPresets.Select(preset => new UnitDefinitionAuthoringPresetState
				{
					Id = preset.Id,
					Name = preset.Name,
					Description = preset.Description,
					Entries = preset.Entries.Select(entry => new UnitDefinitionAuthoringPresetEntryState
					{
						WeaponId = entry.WeaponId,
						Count = entry.Count
					}).ToList()
				}).ToList()
			};
			foreach ((string name, Control control) in EnumerateDraftControls())
			{
				if (control is DataGridView grid)
				{
					state.Grids.Add(CaptureGridState(name, grid));
					continue;
				}

				var input = new UnitDefinitionAuthoringControlState
				{
					Name = name,
					Kind = GetDraftControlKind(control)
				};
				switch (control)
				{
					case TextBox textBox:
						input.Text = textBox.Text;
						break;
					case NumericUpDown numeric:
						input.Number = numeric.Value;
						break;
					case CheckBox checkBox:
						input.Checked = checkBox.Checked;
						break;
					case ComboBox comboBox:
						input.Selected = comboBox.SelectedItem is null ? null : GetSelectionKey(comboBox.SelectedItem);
						break;
					case CheckedListBox checkedList:
						input.CheckedItems = checkedList.CheckedItems.Cast<object>()
							.Select(GetSelectionKey).OrderBy(key => key, StringComparer.Ordinal).ToList();
						break;
				}
				state.Controls.Add(input);
			}
			return state;
		}
		finally
		{
			_capturingDraftState = false;
		}
	}

	private static UnitDefinitionAuthoringGridState CaptureGridState(string name, DataGridView grid)
	{
		if (grid.IsCurrentCellInEditMode)
			grid.EndEdit(DataGridViewDataErrorContexts.Commit);
		var state = new UnitDefinitionAuthoringGridState
		{
			Name = name,
			Columns = grid.Columns.Cast<DataGridViewColumn>().Select(column => column.Name).ToList()
		};
		foreach (DataGridViewRow row in grid.Rows)
		{
			if (row.IsNewRow)
				continue;
			if (row.Tag is not null and not string)
				throw new InvalidOperationException($"表格 {name} 含不支持恢复的行标记类型。");
			state.Rows.Add(new UnitDefinitionAuthoringGridRowState
			{
				Tag = row.Tag as string,
				Cells = row.Cells.Cast<DataGridViewCell>().Select(cell => CaptureCell(cell.Value)).ToList()
			});
		}
		return state;
	}

	private static UnitDefinitionAuthoringCellState CaptureCell(object? value)
	{
		if (value is null)
			return new UnitDefinitionAuthoringCellState { Kind = "null" };
		return value switch
		{
			string text => new UnitDefinitionAuthoringCellState { Kind = "string", Value = text },
			Enum enumeration => new UnitDefinitionAuthoringCellState
			{
				Kind = "enum:" + enumeration.GetType().FullName,
				Value = enumeration.ToString()
			},
			bool flag => new UnitDefinitionAuthoringCellState { Kind = "bool", Value = flag ? "true" : "false" },
			decimal number => new UnitDefinitionAuthoringCellState { Kind = "decimal", Value = number.ToString(CultureInfo.InvariantCulture) },
			double number when double.IsFinite(number) => new UnitDefinitionAuthoringCellState { Kind = "double", Value = number.ToString("R", CultureInfo.InvariantCulture) },
			float number when float.IsFinite(number) => new UnitDefinitionAuthoringCellState { Kind = "single", Value = number.ToString("R", CultureInfo.InvariantCulture) },
			short number => new UnitDefinitionAuthoringCellState { Kind = "int16", Value = number.ToString(CultureInfo.InvariantCulture) },
			int number => new UnitDefinitionAuthoringCellState { Kind = "int32", Value = number.ToString(CultureInfo.InvariantCulture) },
			long number => new UnitDefinitionAuthoringCellState { Kind = "int64", Value = number.ToString(CultureInfo.InvariantCulture) },
			byte number => new UnitDefinitionAuthoringCellState { Kind = "byte", Value = number.ToString(CultureInfo.InvariantCulture) },
			_ => throw new InvalidOperationException($"表格值类型 {value.GetType().Name} 不支持恢复。")
		};
	}

	private static object? RestoreCell(UnitDefinitionAuthoringCellState state) => state.Kind switch
	{
		"null" => null,
		"string" => state.Value ?? string.Empty,
		"bool" => bool.Parse(state.Value ?? throw new InvalidDataException("布尔单元格缺少值。")),
		"decimal" => decimal.Parse(state.Value ?? throw new InvalidDataException("数值单元格缺少值。"), CultureInfo.InvariantCulture),
		"double" => double.Parse(state.Value ?? throw new InvalidDataException("数值单元格缺少值。"), NumberStyles.Float, CultureInfo.InvariantCulture),
		"single" => float.Parse(state.Value ?? throw new InvalidDataException("数值单元格缺少值。"), NumberStyles.Float, CultureInfo.InvariantCulture),
		"int16" => short.Parse(state.Value ?? throw new InvalidDataException("整数单元格缺少值。"), NumberStyles.Integer, CultureInfo.InvariantCulture),
		"int32" => int.Parse(state.Value ?? throw new InvalidDataException("整数单元格缺少值。"), NumberStyles.Integer, CultureInfo.InvariantCulture),
		"int64" => long.Parse(state.Value ?? throw new InvalidDataException("整数单元格缺少值。"), NumberStyles.Integer, CultureInfo.InvariantCulture),
		"byte" => byte.Parse(state.Value ?? throw new InvalidDataException("整数单元格缺少值。"), NumberStyles.Integer, CultureInfo.InvariantCulture),
		_ when state.Kind.StartsWith("enum:", StringComparison.Ordinal) => RestoreEnumCell(state),
		_ => throw new InvalidDataException($"未知表格值类型 {state.Kind}。")
	};

	private static object RestoreEnumCell(UnitDefinitionAuthoringCellState state)
	{
		string typeName = state.Kind["enum:".Length..];
		Type? enumType = typeof(UnitDefinition).Assembly.GetType(typeName, throwOnError: false, ignoreCase: false);
		if (enumType?.IsEnum != true || string.IsNullOrWhiteSpace(state.Value))
			throw new InvalidDataException("恢复草稿中的枚举单元格类型或值无效。");
		return Enum.Parse(enumType, state.Value, ignoreCase: false);
	}

	private static string GetSelectionKey(object item) => item switch
	{
		TemplateChoice template => "unit:" + template.Id,
		SensorModalityChoice modality => "sensor:" + modality.Value,
		Enum value => value.GetType().FullName + ":" + value,
		string text => "text:" + text,
		_ => throw new InvalidOperationException($"下拉选项类型 {item.GetType().Name} 没有稳定恢复身份。")
	};

	private bool TryValidateFormState(UnitDefinitionAuthoringFormState? state, out string reason)
	{
		if (state is null || string.IsNullOrWhiteSpace(state.TemplateId)
			|| !_template.Items.Cast<object>().OfType<TemplateChoice>().Any(choice =>
				string.Equals(choice.Id, state.TemplateId, StringComparison.OrdinalIgnoreCase))
			|| state.Controls is null || state.Grids is null || state.Presets is null
			|| state.Controls.Any(input => input is null || string.IsNullOrWhiteSpace(input.Name)
				|| string.IsNullOrWhiteSpace(input.Kind) || input.CheckedItems is null)
			|| state.Grids.Any(grid => grid is null || string.IsNullOrWhiteSpace(grid.Name)
				|| grid.Columns is null || grid.Rows is null))
		{
			reason = "恢复草稿缺少有效模板或状态集合。";
			return false;
		}

		Dictionary<string, Control> controls = EnumerateDraftControls()
			.Where(entry => entry.Control is not DataGridView)
			.ToDictionary(entry => entry.Name, entry => entry.Control, StringComparer.Ordinal);
		if (state.Controls.Count != controls.Count
			|| state.Controls.Select(input => input.Name).Distinct(StringComparer.Ordinal).Count() != controls.Count)
		{
			reason = "恢复草稿的输入字段集合与当前编辑器版本不匹配。";
			return false;
		}
		foreach (UnitDefinitionAuthoringControlState input in state.Controls)
		{
			if (!controls.TryGetValue(input.Name, out Control? control)
				|| !string.Equals(input.Kind, GetDraftControlKind(control), StringComparison.Ordinal))
			{
				reason = $"恢复草稿字段 {input.Name} 不属于当前编辑器版本。";
				return false;
			}
			if (control is NumericUpDown numeric)
			{
				decimal maximum = numeric.Maximum;
				if (input.Name == nameof(_infraredSignatureScale)
					&& _session.Catalog.TryGetUnit(state.TemplateId, out UnitDefinition selectedTemplate))
					maximum = Math.Max(maximum, Math.Max(10m, Convert.ToDecimal(selectedTemplate.InfraredSignatureScale)));
				if (!input.Number.HasValue || input.Number.Value < numeric.Minimum || input.Number.Value > maximum)
				{
					reason = $"恢复草稿数值字段 {input.Name} 超出当前模板控件范围。";
					return false;
				}
			}
			switch (control)
			{
				case TextBox textBox when input.Text is null || (textBox.MaxLength > 0 && input.Text.Length > textBox.MaxLength):
					reason = $"恢复草稿文本字段 {input.Name} 超出当前长度边界。";
					return false;
				case CheckBox when !input.Checked.HasValue:
					reason = $"恢复草稿布尔字段 {input.Name} 缺少值。";
					return false;
				case ComboBox combo when input.Selected is not null
					&& !combo.Items.Cast<object>().Any(item => string.Equals(GetSelectionKey(item), input.Selected, StringComparison.Ordinal)):
					reason = $"恢复草稿下拉字段 {input.Name} 的选项已不存在。";
					return false;
				case CheckedListBox checkedList when input.CheckedItems is null
					|| input.CheckedItems.Distinct(StringComparer.Ordinal).Count() != input.CheckedItems.Count
					|| input.CheckedItems.Any(key => !checkedList.Items.Cast<object>().Any(item =>
						string.Equals(GetSelectionKey(item), key, StringComparison.Ordinal))):
					reason = $"恢复草稿多选字段 {input.Name} 的选项集合无效。";
					return false;
			}
		}
		UnitDefinitionAuthoringControlState? templateSelection = state.Controls.SingleOrDefault(input => input.Name == nameof(_template));
		if (!string.Equals(templateSelection?.Selected, "unit:" + state.TemplateId, StringComparison.OrdinalIgnoreCase))
		{
			reason = "恢复草稿的模板字段与文档模板身份不一致。";
			return false;
		}

		Dictionary<string, DataGridView> grids = EnumerateDraftControls()
			.Where(entry => entry.Control is DataGridView)
			.ToDictionary(entry => entry.Name, entry => (DataGridView)entry.Control, StringComparer.Ordinal);
		if (state.Grids.Count != grids.Count
			|| state.Grids.Select(grid => grid.Name).Distinct(StringComparer.Ordinal).Count() != grids.Count)
		{
			reason = "恢复草稿表格集合与当前编辑器版本不匹配。";
			return false;
		}
		foreach (UnitDefinitionAuthoringGridState savedGrid in state.Grids)
		{
			if (!grids.TryGetValue(savedGrid.Name, out DataGridView? grid)
				|| savedGrid.Columns is null || savedGrid.Rows is null
				|| !savedGrid.Columns.SequenceEqual(grid.Columns.Cast<DataGridViewColumn>().Select(column => column.Name), StringComparer.Ordinal)
				|| savedGrid.Rows.Count > 4096 || savedGrid.Rows.Any(row => row is null))
			{
				reason = $"恢复草稿表格 {savedGrid.Name} 的列或行定义不匹配。";
				return false;
			}
			foreach (UnitDefinitionAuthoringGridRowState row in savedGrid.Rows)
			{
				if (row.Cells is null || row.Cells.Count != grid.Columns.Count
					|| row.Cells.Any(cell => cell is null) || row.Tag?.Length > 128)
				{
					reason = $"恢复草稿表格 {savedGrid.Name} 的行格式无效。";
					return false;
				}
				try
				{
					foreach (UnitDefinitionAuthoringCellState cell in row.Cells)
						_ = RestoreCell(cell);
				}
				catch (Exception exception) when (exception is FormatException or OverflowException or InvalidDataException)
				{
					reason = $"恢复草稿表格 {savedGrid.Name} 含无效单元格：{exception.Message}";
					return false;
				}
			}
		}
		if (state.Presets.Count > 128
			|| state.Presets.Any(preset => preset is null || preset.Entries is null
				|| preset.Entries.Any(entry => entry is null))
			|| state.Presets.Select(preset => preset.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != state.Presets.Count
			|| state.Presets.Any(preset => string.IsNullOrWhiteSpace(preset.Id) || preset.Id.Length > 48
				|| preset.Name.Length is < 1 or > 128 || preset.Description.Length > 2048
				|| preset.Entries is null || preset.Entries.Count > 128
				|| preset.Entries.Any(entry => string.IsNullOrWhiteSpace(entry.WeaponId)
					|| entry.Count is < 1 or > 10_000)))
		{
			reason = "恢复草稿的自定义挂载预设集合无效。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static string SerializeFormState(UnitDefinitionAuthoringFormState state) =>
		JsonSerializer.Serialize(state, DraftJsonOptions);

	private bool TryApplyFormState(UnitDefinitionAuthoringFormState state, out string reason)
	{
		if (!TryValidateFormState(state, out reason))
			return false;
		TemplateChoice template = _template.Items.Cast<object>().OfType<TemplateChoice>()
			.Single(choice => string.Equals(choice.Id, state.TemplateId, StringComparison.OrdinalIgnoreCase));
		_applyingDraftState = true;
		try
		{
			_loadingControls = true;
			_template.SelectedItem = template;
			_loadingControls = false;
			LoadTemplateDefaults();
			_loadingControls = true;

			Dictionary<string, Control> controls = EnumerateDraftControls()
				.ToDictionary(entry => entry.Name, entry => entry.Control, StringComparer.Ordinal);
			foreach (UnitDefinitionAuthoringControlState saved in state.Controls)
			{
				Control control = controls[saved.Name];
				switch (control)
				{
					case TextBox textBox:
						textBox.Text = saved.Text!;
						break;
					case NumericUpDown numeric:
						numeric.Value = saved.Number!.Value;
						break;
					case CheckBox checkBox:
						checkBox.Checked = saved.Checked!.Value;
						break;
					case ComboBox combo:
						combo.SelectedItem = saved.Selected is null ? null : combo.Items.Cast<object>()
							.Single(item => string.Equals(GetSelectionKey(item), saved.Selected, StringComparison.Ordinal));
						break;
					case CheckedListBox checkedList:
						for (int index = 0; index < checkedList.Items.Count; index++)
							checkedList.SetItemChecked(index, saved.CheckedItems.Contains(
								GetSelectionKey(checkedList.Items[index]!), StringComparer.Ordinal));
						break;
				}
			}
			foreach (UnitDefinitionAuthoringGridState saved in state.Grids)
				ApplyGridState((DataGridView)controls[saved.Name], saved);

			_authoredLoadoutPresets.Clear();
			foreach (UnitDefinitionAuthoringPresetState preset in state.Presets)
				_authoredLoadoutPresets.Add(new LoadoutPreset(preset.Id, preset.Name, preset.Description,
					Array.AsReadOnly(preset.Entries.Select(entry => new LoadoutEntry(entry.WeaponId, entry.Count)).ToArray())));
			RefreshLoadoutPresetList();
		}
		catch (Exception exception) when (exception is InvalidOperationException or ArgumentException
			or FormatException or OverflowException or InvalidDataException)
		{
			reason = "单位恢复草稿无法安全应用；原有恢复文件保留：" + exception.Message;
			return false;
		}
		finally
		{
			_loadingControls = false;
			_applyingDraftState = false;
		}

		UpdateAircraftOptionalControlState();
		UpdateEngineThrustControlState();
		UpdateEngineFuelFlowControlState();
		UpdateCargoProvenanceControlState();
		UpdateLoadoutPresetControls();
		UpdatePreview();
		reason = string.Empty;
		return true;
	}

	private static void ApplyGridState(DataGridView grid, UnitDefinitionAuthoringGridState state)
	{
		if (grid.IsCurrentCellInEditMode)
			grid.CancelEdit();
		grid.Rows.Clear();
		foreach (UnitDefinitionAuthoringGridRowState savedRow in state.Rows)
		{
			int rowIndex = grid.Rows.Add();
			for (int columnIndex = 0; columnIndex < savedRow.Cells.Count; columnIndex++)
				grid.Rows[rowIndex].Cells[columnIndex].Value = RestoreCell(savedRow.Cells[columnIndex]);
			grid.Rows[rowIndex].Tag = savedRow.Tag;
		}
	}

	private void PostRecordFormEdit()
	{
		if (!IsHandleCreated || IsDisposed || Disposing)
			return;
		BeginInvoke((MethodInvoker)RecordFormEdit);
	}

	private void RecordFormEdit()
	{
		if (!_draftTrackingReady || _applyingDraftState || _loadingControls || _capturingDraftState
			|| IsDisposed || Disposing)
			return;
		try
		{
			UnitDefinitionAuthoringFormState current = CaptureFormState();
			string currentJson = SerializeFormState(current);
			if (_lastObservedState is not null
				&& string.Equals(currentJson, SerializeFormState(_lastObservedState), StringComparison.Ordinal))
				return;
			if (_lastObservedState is not null)
				_undoHistory.Add(_lastObservedState);
			_redoHistory.Clear();
			TrimDraftHistory();
			_lastObservedState = current;
			UpdateDraftHistoryControls();
			_draftStatus.Text = "有尚未发布的单位类型修改。";
			_draftRecoveryTimer.Stop();
			_draftRecoveryTimer.Start();
		}
		catch (Exception exception) when (exception is InvalidOperationException or ArgumentException
			or FormatException or OverflowException)
		{
			_draftStatus.Text = "当前编辑状态未进入自动恢复：" + exception.Message;
		}
	}

	private void TrimDraftHistory()
	{
		const int maximumHistoryCountPerDirection = 32;
		const int maximumCombinedHistoryBytes = 3 * 1024 * 1024;
		while (_undoHistory.Count > maximumHistoryCountPerDirection)
			_undoHistory.RemoveAt(0);
		while (_redoHistory.Count > maximumHistoryCountPerDirection)
			_redoHistory.RemoveAt(0);
		long size = _undoHistory.Concat(_redoHistory).Sum(state =>
			(long)Encoding.UTF8.GetByteCount(SerializeFormState(state)));
		while (size > maximumCombinedHistoryBytes && (_undoHistory.Count > 0 || _redoHistory.Count > 0))
		{
			List<UnitDefinitionAuthoringFormState> oldest = _undoHistory.Count > 0 ? _undoHistory : _redoHistory;
			size -= Encoding.UTF8.GetByteCount(SerializeFormState(oldest[0]));
			oldest.RemoveAt(0);
		}
	}

	private void UndoDraftEdit()
	{
		if (_pendingLoadoutPresetDraft is not null)
			return;
		RecordFormEdit();
		if (_undoHistory.Count == 0 || _lastObservedState is null)
			return;
		UnitDefinitionAuthoringFormState target = _undoHistory[^1];
		if (!TryValidateFormState(target, out string reason) || !TryApplyFormState(target, out reason))
		{
			_draftStatus.Text = "撤销未应用，单位草稿未改变：" + reason;
			return;
		}
		_undoHistory.RemoveAt(_undoHistory.Count - 1);
		_redoHistory.Add(_lastObservedState);
		_lastObservedState = CaptureFormState();
		TrimDraftHistory();
		AfterHistoryRestore("已撤销最近一次单位类型编辑。");
	}

	private void RedoDraftEdit()
	{
		if (_pendingLoadoutPresetDraft is not null)
			return;
		RecordFormEdit();
		if (_redoHistory.Count == 0 || _lastObservedState is null)
			return;
		UnitDefinitionAuthoringFormState target = _redoHistory[^1];
		if (!TryValidateFormState(target, out string reason) || !TryApplyFormState(target, out reason))
		{
			_draftStatus.Text = "重做未应用，单位草稿未改变：" + reason;
			return;
		}
		_redoHistory.RemoveAt(_redoHistory.Count - 1);
		_undoHistory.Add(_lastObservedState);
		_lastObservedState = CaptureFormState();
		TrimDraftHistory();
		AfterHistoryRestore("已重做单位类型编辑。");
	}

	private void AfterHistoryRestore(string status)
	{
		UpdateDraftHistoryControls();
		_draftStatus.Text = status;
		_draftRecoveryTimer.Stop();
		_draftRecoveryTimer.Start();
	}

	private void UpdateDraftHistoryControls()
	{
		_undoDraft.Enabled = _pendingLoadoutPresetDraft is null && _undoHistory.Count > 0;
		_redoDraft.Enabled = _pendingLoadoutPresetDraft is null && _redoHistory.Count > 0;
		_saveDraft.Enabled = _draftTrackingReady && _lastObservedState is not null;
	}

	private UnitDefinitionAuthoringRecoveryPayload CaptureRecoveryPayload()
	{
		RecordFormEdit();
		return new UnitDefinitionAuthoringRecoveryPayload
		{
			Current = CaptureFormState(),
			PendingLoadoutPreset = _pendingLoadoutPresetDraft,
			Undo = _undoHistory.ToList(),
			Redo = _redoHistory.ToList()
		};
	}

	private bool SaveRecoveryDraft(bool automatic)
	{
		_draftRecoveryTimer.Stop();
		if (!_draftTrackingReady || _hasPublishedUnitType || IsDisposed || Disposing)
			return false;
		try
		{
			UnitDefinitionAuthoringRecoveryPayload payload = CaptureRecoveryPayload();
			string payloadJson = JsonSerializer.Serialize(payload, DraftJsonOptions);
			if (!_draftRecoveryStore.TrySave(_session.PackageRoot, _session.PackageId,
				_packageContentShaAtOpen, _draftId, payload.Current.TemplateId, _localId.Text, payloadJson,
				out string reason))
			{
				_draftStatus.Text = (automatic ? "自动恢复未写入；" : "恢复草稿未保存；") + reason;
				return false;
			}
			_draftStatus.Text = automatic ? "单位草稿已自动保存，可在关闭后恢复。" : "单位草稿已保存到恢复区；尚未发布到模组。";
			RefreshDraftRecoveryUi(keepStatus: true);
			return true;
		}
		catch (Exception exception) when (exception is InvalidOperationException or JsonException
			or ArgumentException or OverflowException)
		{
			_draftStatus.Text = "单位草稿保存失败；内容包未修改：" + exception.Message;
			return false;
		}
	}

	private bool TryReadRecoveryPayload(RecoveredUnitDefinitionDraft draft,
		out UnitDefinitionAuthoringRecoveryPayload? payload, out string reason)
	{
		payload = null;
		if (!_draftRecoveryStore.TryLoad(_session.PackageRoot, _session.PackageId,
			_packageContentShaAtOpen, draft, out string payloadJson, out reason))
			return false;
		try
		{
			UnitDefinitionAuthoringRecoveryPayload? parsed =
				JsonSerializer.Deserialize<UnitDefinitionAuthoringRecoveryPayload>(payloadJson, DraftJsonOptions);
			if (parsed is null || parsed.SchemaVersion != 1 || parsed.Current is null
				|| parsed.Undo is null || parsed.Redo is null
				|| parsed.Undo.Count > 32 || parsed.Redo.Count > 32
				|| !TryValidateFormState(parsed.Current, out reason)
				|| parsed.Undo.Any(state => !TryValidateFormState(state, out _))
				|| parsed.Redo.Any(state => !TryValidateFormState(state, out _)))
			{
				payload = null;
				if (string.IsNullOrEmpty(reason))
					reason = "单位恢复草稿字段或版本与当前Core模板/作者窗不匹配；原文件保留。";
				return false;
			}
			if (parsed.PendingLoadoutPreset is LoadoutPresetAuthoringDraftState pending)
			{
				if (!LoadoutPresetAuthoringDialog.TryValidateDraftState(pending, out reason))
				{
					payload = null;
					return false;
				}
				if (!_session.Catalog.TryGetUnit(parsed.Current.TemplateId, out UnitDefinition pendingPlatform)
					|| pendingPlatform.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
				{
					reason = "挂载预设恢复草稿绑定的模板不再是飞机/直升机；原文件保留。";
					payload = null;
					return false;
				}
			if (pending.TargetPresetId is not null
				&& !parsed.Current.Presets.Any(preset => string.Equals(preset.Id,
					pending.TargetPresetId, StringComparison.OrdinalIgnoreCase)))
			{
				reason = "挂载预设恢复草稿引用的原预设不在父草稿中；原文件保留。";
				payload = null;
				return false;
			}
		}
		payload = parsed;
		reason = string.Empty;
		return true;
		}
		catch (Exception exception) when (exception is JsonException or InvalidOperationException
			or ArgumentException or FormatException or OverflowException)
		{
			payload = null;
			reason = "单位恢复草稿内容无效；原文件保留：" + exception.Message;
			return false;
		}
	}

	private bool RestoreRecoveryDraft(RecoveredUnitDefinitionDraft draft, out string reason)
	{
		if (!TryReadRecoveryPayload(draft, out UnitDefinitionAuthoringRecoveryPayload? payload, out reason)
			|| payload is null)
			return false;
		if (!TryApplyFormState(payload.Current, out reason))
			return false;
		_undoHistory.Clear();
		_undoHistory.AddRange(payload.Undo);
		_redoHistory.Clear();
		_redoHistory.AddRange(payload.Redo);
		_pendingLoadoutPresetDraft = payload.PendingLoadoutPreset;
		_draftId = draft.DraftId;
		_lastObservedState = CaptureFormState();
		UpdateDraftHistoryControls();
		UpdateLoadoutPresetControls();
		UpdatePreview();
		_draftStatus.Text = _pendingLoadoutPresetDraft is null
			? "已恢复未发布的单位类型草稿与撤销历史。"
			: "已恢复单位类型草稿、撤销历史和未完成的挂载预设；可继续挂载预设草稿。";
		RefreshDraftRecoveryUi(keepStatus: true);
		return true;
	}

	private void OpenRecoveryDrafts()
	{
		if (!_draftRecoveryStore.TryListMatching(_session.PackageRoot, _session.PackageId,
			_packageContentShaAtOpen, out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts,
			out IReadOnlyList<string> warnings))
		{
			_draftStatus.Text = string.Join(" ", warnings);
			return;
		}
		if (drafts.Count == 0)
		{
			_draftStatus.Text = warnings.Count > 0 ? string.Join(" ", warnings) : "没有与当前内容包版本匹配的恢复草稿。";
			return;
		}

		RecoveredUnitDefinitionDraft? selected = drafts.Count == 1 ? drafts[0] : SelectRecoveryDraft(drafts);
		if (selected is null)
			return;
		if (IsDraftDirty())
		{
			DialogResult choice = _recoverySwitchChoiceProvider?.Invoke() ?? MessageBox.Show(this,
				"当前单位草稿尚未发布。选择“是”先保存当前草稿后再恢复；选择“否”丢弃当前草稿；选择“取消”返回编辑。",
				"切换单位恢复草稿", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
			if (choice == DialogResult.Cancel)
				return;
			if (choice == DialogResult.Yes)
			{
				if (!SaveRecoveryDraft(automatic: false))
					return;
			}
			else if (selected.DraftId != _draftId
				&& !_draftRecoveryStore.TryRemove(_session.PackageRoot, _session.PackageId,
				_packageContentShaAtOpen, _draftId, out string discardReason))
			{
				_draftStatus.Text = "当前草稿未丢弃，恢复已取消：" + discardReason;
				return;
			}
		}
		if (!_draftRecoveryStore.TryListMatching(_session.PackageRoot, _session.PackageId,
			_packageContentShaAtOpen, out IReadOnlyList<RecoveredUnitDefinitionDraft> currentDrafts,
			out IReadOnlyList<string> selectionWarnings))
		{
			_draftStatus.Text = selectionWarnings.Count > 0
				? string.Join(" ", selectionWarnings) : "无法重新读取单位恢复草稿。";
			return;
		}
		RecoveredUnitDefinitionDraft? currentSelection = currentDrafts.FirstOrDefault(draft =>
			string.Equals(draft.DraftId, selected.DraftId, StringComparison.Ordinal));
		if (currentSelection is null)
		{
			_draftStatus.Text = "所选恢复草稿已不存在或已变化；原内容未覆盖。";
			return;
		}
		if (!RestoreRecoveryDraft(currentSelection, out string reason))
			_draftStatus.Text = "恢復未应用；原草稿仍保留：" + reason;
	}

	private RecoveredUnitDefinitionDraft? SelectRecoveryDraft(
		IReadOnlyList<RecoveredUnitDefinitionDraft> drafts)
	{
		using var selector = new Form
		{
			Text = "选择单位恢复草稿",
			StartPosition = FormStartPosition.CenterParent,
			MinimumSize = new Size(620, 320),
			Size = new Size(740, 420),
			Font = Font
		};
		var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
		foreach (RecoveredUnitDefinitionDraft draft in drafts)
			list.Items.Add(draft);
		list.SelectedIndex = 0;
		var restore = new Button { Text = "恢复选中草稿", AutoSize = true, DialogResult = DialogResult.OK };
		var cancel = new Button { Text = "取消", AutoSize = true, DialogResult = DialogResult.Cancel };
		restore.Click += (_, _) =>
		{
			if (list.SelectedItem is null)
				selector.DialogResult = DialogResult.None;
		};
		var buttons = new FlowLayoutPanel
		{
			Dock = DockStyle.Bottom,
			AutoSize = true,
			FlowDirection = FlowDirection.RightToLeft,
			Padding = new Padding(8)
		};
		buttons.Controls.Add(cancel);
		buttons.Controls.Add(restore);
		selector.Controls.Add(list);
		selector.Controls.Add(buttons);
		selector.AcceptButton = restore;
		selector.CancelButton = cancel;
		return selector.ShowDialog(this) == DialogResult.OK
			? list.SelectedItem as RecoveredUnitDefinitionDraft : null;
	}

	private void RefreshDraftRecoveryUi(bool keepStatus = false)
	{
		bool listed = _draftRecoveryStore.TryListMatching(_session.PackageRoot, _session.PackageId,
			_packageContentShaAtOpen, out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts,
			out IReadOnlyList<string> warnings);
		_restoreDraft.Enabled = listed && drafts.Count > 0;
		if (!keepStatus)
		{
			if (!listed && warnings.Count > 0)
				_draftStatus.Text = string.Join(" ", warnings);
			else if (drafts.Count > 0)
				_draftStatus.Text = $"检测到 {drafts.Count} 份与当前包版本匹配的单位草稿。";
			else
				_draftStatus.Text = "未发布的单位类型编辑仅在确认创建后进入Core内容包。";
		}
	}

	private bool IsDraftDirty()
	{
		if (_pendingLoadoutPresetDraft is not null)
			return true;
		if (_lastObservedState is null)
			return false;
		try
		{
			return !string.Equals(SerializeFormState(CaptureFormState()), _baselineStateJson,
				StringComparison.Ordinal);
		}
		catch (Exception exception) when (exception is InvalidOperationException or ArgumentException
			or FormatException or OverflowException)
		{
			return true;
		}
	}

	private bool TryRemoveCurrentRecoveryDraft(out string reason) =>
		_draftRecoveryStore.TryRemove(_session.PackageRoot, _session.PackageId,
			_packageContentShaAtOpen, _draftId, out reason);

	private void HandleFormClosing(object? sender, FormClosingEventArgs args)
	{
		_draftRecoveryTimer.Stop();
		if (_hasPublishedUnitType || !IsDraftDirty())
			return;
		UnitDefinitionDraftExitChoice choice = _draftExitChoiceProvider?.Invoke() ??
			MessageBox.Show(this, "此单位类型尚未发布。是否保存到恢复草稿？",
				"离开单位类型作者窗", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning) switch
			{
				DialogResult.Yes => UnitDefinitionDraftExitChoice.Save,
				DialogResult.No => UnitDefinitionDraftExitChoice.Discard,
				_ => UnitDefinitionDraftExitChoice.Cancel
			};
		switch (choice)
		{
			case UnitDefinitionDraftExitChoice.Save:
				if (!SaveRecoveryDraft(automatic: false)
					|| !_draftRecoveryStore.TryListMatching(_session.PackageRoot, _session.PackageId,
					_packageContentShaAtOpen, out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts, out _)
					|| !drafts.Any(draft => draft.DraftId == _draftId))
				{
					args.Cancel = true;
					_draftRecoveryTimer.Start();
				}
				break;
			case UnitDefinitionDraftExitChoice.Discard:
				if (!TryRemoveCurrentRecoveryDraft(out string reason))
				{
					args.Cancel = true;
					_draftRecoveryTimer.Start();
					_draftStatus.Text = "未能安全删除恢复草稿，窗口保持打开：" + reason;
				}
				break;
			default:
				args.Cancel = true;
				_draftRecoveryTimer.Start();
				break;
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
			_draftRecoveryTimer.Dispose();
		base.Dispose(disposing);
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		if (!_previewRefreshPending || IsDisposed)
			return;
		_previewRefreshPending = false;
		BeginInvoke((MethodInvoker)UpdatePreview);
	}

	private void SchedulePreviewRefresh()
	{
		if (_loadingControls)
			return;
		if (!IsHandleCreated || IsDisposed || Disposing)
		{
			_previewRefreshPending = true;
			return;
		}
		BeginInvoke((MethodInvoker)UpdatePreview);
	}

	private void LoadTemplateDefaults()
	{
		if (_template.SelectedItem is not TemplateChoice choice
			|| !_session.Catalog.TryGetUnit(choice.Id, out UnitDefinition unit))
			return;
		_authoredLoadoutPresets.Clear();
		RefreshLoadoutPresetList();
		_loadingControls = true;
		try
		{
			_localId.Text = string.Empty;
			_name.Text = unit.Name + " 自定义";
			_country.Text = unit.Country;
			_servicePeriod.Text = unit.ServicePeriod;
			_authorNotes.Clear();
			_publicSourceUrl.Clear();
			_kind.Text = unit.Kind.ToString();
			_hitPoints.Value = ToControlValue(unit.HitPoints, _hitPoints.Maximum, _hitPoints.Minimum);
			_maxSpeedKph.Value = ToControlValue(unit.MaxSpeedKph, _maxSpeedKph.Maximum, _maxSpeedKph.Minimum);
			_detectionKm.Value = ToControlValue(unit.DetectionKm, _detectionKm.Maximum, _detectionKm.Minimum);
			_signature.Value = ToControlValue(unit.SignatureScale, _signature.Maximum, _signature.Minimum);
			_infraredSignatureScale.Maximum = Math.Max(_infraredSignatureScale.Maximum,
				Math.Max(10m, Convert.ToDecimal(unit.InfraredSignatureScale)));
			_infraredSignatureScale.Value = ToControlValue(unit.InfraredSignatureScale,
				_infraredSignatureScale.Maximum, _infraredSignatureScale.Minimum);
			_hardpoints.Value = Math.Clamp(unit.Hardpoints, (int)_hardpoints.Minimum, (int)_hardpoints.Maximum);
			_defaultAltitudeKm.Value = ToControlValue(unit.DefaultAltitudeKm, _defaultAltitudeKm.Maximum, _defaultAltitudeKm.Minimum);
			_autoEngagementChannels.Value = Math.Clamp(unit.AutoEngagementChannels, (int)_autoEngagementChannels.Minimum, (int)_autoEngagementChannels.Maximum);
			_autoMissilesPerTarget.Value = Math.Clamp(unit.AutoMissilesPerTarget, (int)_autoMissilesPerTarget.Minimum, (int)_autoMissilesPerTarget.Maximum);
			_radarTrackChannels.Value = Math.Clamp(unit.RadarTrackChannels, (int)_radarTrackChannels.Minimum, (int)_radarTrackChannels.Maximum);
			_countermeasureCount.Value = Math.Clamp(unit.DefaultCountermeasureCount, (int)_countermeasureCount.Minimum, (int)_countermeasureCount.Maximum);
			_hasRwr.Checked = unit.HasRwr;
			_hasEcm.Checked = unit.HasEcm;
			_supportsAutomaticCountermeasures.Checked = unit.SupportsAutomaticCountermeasureProgram;
			_electronicWarfareRadiusKm.Value = ToControlValue(unit.ElectronicWarfareRadiusKm, _electronicWarfareRadiusKm.Maximum);
			_electronicWarfareEffect.Value = ToControlValue(unit.ElectronicWarfareEffect, _electronicWarfareEffect.Maximum);
			_radarBand.SelectedItem = unit.RadarBand;
			_sensorModality.SelectedItem = _sensorModality.Items.Cast<SensorModalityChoice>()
				.FirstOrDefault(choice => choice.Value == unit.SensorModality);
			_sensorModality.Enabled = unit.DetectionKm > 0.0;
			_radarRecognition.SelectedItem = unit.RadarRecognition;
			_radarScanMechanism.SelectedItem = unit.RadarScanMechanism;
			_radarAzimuthDegrees.Value = ToControlValue(unit.RadarAzimuthDegrees, _radarAzimuthDegrees.Maximum);
			_radarRotationPeriodSeconds.Value = ToControlValue(unit.RadarRotationPeriodSeconds, _radarRotationPeriodSeconds.Maximum);
			_radarBeamWidthDegrees.Value = ToControlValue(unit.RadarBeamWidthDegrees, _radarBeamWidthDegrees.Maximum);
			SetFlags(_radarFunctions, unit.RadarFunctions);
			_supportsTws.SelectedIndex = unit.SupportsTws switch { true => 1, false => 2, _ => 0 };
			_rwrDetectionKm.Value = ToControlValue(unit.RwrDetectionKm, _rwrDetectionKm.Maximum);
			SetCheckedValues(_rwrBands, unit.RwrDetectableBands ?? Array.Empty<RadarBand>());
			_rwrBearingResolution.SelectedItem = unit.RwrBearingResolution;
			_rwrCoverageDegrees.Value = ToControlValue(unit.RwrCoverageDegrees, _rwrCoverageDegrees.Maximum);
			_rwrEmitterRecognition.SelectedItem = unit.RwrEmitterRecognition;
			SetFlags(_electronicWarfareFunctions, unit.ElectronicWarfareFunctions);
			_communicationJammingRadiusKm.Value = ToControlValue(unit.CommunicationJammingRadiusKm, _communicationJammingRadiusKm.Maximum);
			_communicationJammingEffect.Value = ToControlValue(unit.CommunicationJammingEffect, _communicationJammingEffect.Maximum);
			_navigationJammingRadiusKm.Value = ToControlValue(unit.NavigationJammingRadiusKm, _navigationJammingRadiusKm.Maximum);
			_navigationJammingEffect.Value = ToControlValue(unit.NavigationJammingEffect, _navigationJammingEffect.Maximum);
			_dataLinkJammingResistance.Value = ToControlValue(unit.DataLinkJammingResistance, _dataLinkJammingResistance.Maximum);
			_communicationRelayRangeKm.Value = ToControlValue(unit.CommunicationRelayRangeKm, _communicationRelayRangeKm.Maximum);
			_dataLinkJammingResistanceBonus.Value = ToControlValue(unit.DataLinkJammingResistanceBonus, _dataLinkJammingResistanceBonus.Maximum);
			_airDefenseSystemLocalId.Clear();
			_airDefenseCoordinationRangeKm.Value = ToControlValue(unit.AirDefenseCoordinationRangeKm,
				_airDefenseCoordinationRangeKm.Maximum, _airDefenseCoordinationRangeKm.Minimum);
			_sonarMode.SelectedItem = unit.SonarMode;
			_activeSonarDetectionKm.Value = ToControlValue(unit.ActiveSonarDetectionKm, _activeSonarDetectionKm.Maximum, _activeSonarDetectionKm.Minimum);
			_passiveSonarDetectionKm.Value = ToControlValue(unit.PassiveSonarDetectionKm, _passiveSonarDetectionKm.Maximum, _passiveSonarDetectionKm.Minimum);
			_sonarSignatureScale.Value = ToControlValue(unit.SonarSignatureScale, _sonarSignatureScale.Maximum, _sonarSignatureScale.Minimum);
			_hullNumberPrefix.Text = unit.HullNumberPrefix ?? string.Empty;
			_hullNumberStart.Value = Math.Clamp(unit.HullNumberStart, (int)_hullNumberStart.Minimum, (int)_hullNumberStart.Maximum);
			_submergedDepthKm.Value = ToControlValue(unit.SubmergedDepthKm, _submergedDepthKm.Maximum, _submergedDepthKm.Minimum);
			_maximumCargoMassKg.Value = ToControlValue(unit.MaximumCargoMassKg, _maximumCargoMassKg.Maximum);
			_maximumCargoMassDataStatus.Text = unit.MaximumCargoMassDataStatus ?? string.Empty;
			_maximumCargoMassSourceUrl.Text = unit.MaximumCargoMassSourceUrl ?? string.Empty;
			_resupplyTimeMultiplier.Value = ToControlValue(unit.ResupplyTimeMultiplier, _resupplyTimeMultiplier.Maximum, _resupplyTimeMultiplier.Minimum);
			_maintenanceRadiusKm.Value = ToControlValue(unit.MaintenanceRadiusKm, _maintenanceRadiusKm.Maximum);
			_maintenanceRateHitPointsPerMinute.Value = ToControlValue(unit.MaintenanceRateHitPointsPerMinute, _maintenanceRateHitPointsPerMinute.Maximum);
			_fuelEnduranceMinutes.Value = ToControlValue(unit.FuelEnduranceMinutes, _fuelEnduranceMinutes.Maximum);
			_logisticsInputsEnabled = unit.Kind == UnitKind.LogisticsVehicle;
			foreach (Control control in _groundLogisticsControls)
				control.Enabled = _logisticsInputsEnabled;
			_cargoInputsEnabled = unit.Kind == UnitKind.LogisticsVehicle
				|| ((unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter) && unit.MaximumCargoMassKg > 0.0);
			foreach (Control control in _cargoControls)
				control.Enabled = _cargoInputsEnabled;
			_communicationsInputsEnabled = unit.Kind == UnitKind.CommunicationsVehicle;
			foreach (Control control in _communicationsControls)
				control.Enabled = _communicationsInputsEnabled;
			_airDefenseInputsEnabled = unit.AirDefenseRole != AirDefenseComponentRole.None
				&& !string.IsNullOrWhiteSpace(unit.AirDefenseSystemId);
			foreach (Control control in _airDefenseControls)
				control.Enabled = _airDefenseInputsEnabled;
			UpdateCargoProvenanceControlState();
			_navalInputsEnabled = unit.Kind is UnitKind.Destroyer or UnitKind.Cruiser or UnitKind.AircraftCarrier or UnitKind.Submarine;
			foreach (Control control in _navalControls)
				control.Enabled = _navalInputsEnabled;
			_submarineInputsEnabled = unit.Kind == UnitKind.Submarine;
			_submergedDepthKm.Enabled = _submarineInputsEnabled;

			AircraftConfig? config = unit.AircraftConfig;
			_aircraftInputsEnabled = config is not null && (unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter);
			foreach (Control control in _aircraftControls)
				control.Enabled = _aircraftInputsEnabled;
			_publicSpeedEnvelope.Rows.Clear();
			LoadEngineMaximumAfterburningThrustProfile(config?.EngineMaximumAfterburningThrustProfile);
			LoadEngineFuelFlowProfile(config?.EngineFuelFlowProfile);
			_fuelEnduranceInputsEnabled = unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter;
			_fuelEnduranceMinutes.Enabled = _fuelEnduranceInputsEnabled;
			if (config is not null)
			{
				_aircraftPropulsionKind.SelectedItem = config.PropulsionKind;
				foreach (AircraftSpeedEnvelopePoint point in config.PublicSpeedEnvelope ?? Array.Empty<AircraftSpeedEnvelopePoint>())
					_publicSpeedEnvelope.Rows.Add(point.AltitudeKm,
						point.MaximumTrueAirspeedKph.HasValue ? (object)point.MaximumTrueAirspeedKph.Value : string.Empty,
						point.MaximumMach.HasValue ? (object)point.MaximumMach.Value : string.Empty,
						point.Conditions);
				_wingAreaM2.Value = ToControlValue(config.WingAreaM2, _wingAreaM2.Maximum, _wingAreaM2.Minimum);
				_referenceMassKg.Value = ToControlValue(config.ReferenceMassKg, _referenceMassKg.Maximum, _referenceMassKg.Minimum);
				_fuelMassKg.Value = ToControlValue(config.FuelMassKg, _fuelMassKg.Maximum, _fuelMassKg.Minimum);
				_militaryThrustNewton.Value = ToControlValue(config.MilitaryThrustNewton, _militaryThrustNewton.Maximum, _militaryThrustNewton.Minimum);
				_afterburnerMultiplier.Value = ToControlValue(config.AfterburnerThrustMultiplier, _afterburnerMultiplier.Maximum, _afterburnerMultiplier.Minimum);
				_positiveGLimit.Value = ToControlValue(config.PositiveGLimit, _positiveGLimit.Maximum, _positiveGLimit.Minimum);
				_negativeGLimit.Value = ToControlValue(config.NegativeGLimit, _negativeGLimit.Maximum, _negativeGLimit.Minimum);
				_stallAngleOfAttack.Value = ToControlValue(config.StallAngleOfAttackDegrees, _stallAngleOfAttack.Maximum, _stallAngleOfAttack.Minimum);
				_maximumAngleOfAttack.Value = ToControlValue(config.MaximumAngleOfAttackDegrees, _maximumAngleOfAttack.Maximum, _maximumAngleOfAttack.Minimum);
				_liftSlopePerDegree.Value = ToControlValue(config.LiftSlopePerDegree, _liftSlopePerDegree.Maximum, _liftSlopePerDegree.Minimum);
				_trimLiftCoefficient.Value = ToControlValue(config.TrimLiftCoefficient, _trimLiftCoefficient.Maximum, _trimLiftCoefficient.Minimum);
				_maximumLiftCoefficient.Value = ToControlValue(config.MaximumLiftCoefficient, _maximumLiftCoefficient.Maximum, _maximumLiftCoefficient.Minimum);
				_zeroLiftDragCoefficient.Value = ToControlValue(config.ZeroLiftDragCoefficient, _zeroLiftDragCoefficient.Maximum, _zeroLiftDragCoefficient.Minimum);
				_inducedDragFactor.Value = ToControlValue(config.InducedDragFactor, _inducedDragFactor.Maximum, _inducedDragFactor.Minimum);
				_maximumPitchRate.Value = ToControlValue(config.MaximumPitchRateDegreesPerSecond, _maximumPitchRate.Maximum, _maximumPitchRate.Minimum);
				_maximumRollRate.Value = ToControlValue(config.MaximumRollRateDegreesPerSecond, _maximumRollRate.Maximum, _maximumRollRate.Minimum);
				_controlResponseSeconds.Value = ToControlValue(config.ControlResponseSeconds, _controlResponseSeconds.Maximum, _controlResponseSeconds.Minimum);
				_maximumYawRate.Value = ToControlValue(config.MaximumYawRateDegreesPerSecond, _maximumYawRate.Maximum, _maximumYawRate.Minimum);
				_afterburnerFuelMultiplier.Value = ToControlValue(config.AfterburnerFuelMultiplier,
					_afterburnerFuelMultiplier.Maximum, _afterburnerFuelMultiplier.Minimum);
				_maximumTakeoffMassEnabled.Checked = config.MaximumTakeoffMassKg.HasValue;
				_maximumTakeoffMassKg.Value = ToControlValue(config.MaximumTakeoffMassKg ?? config.ReferenceMassKg,
					_maximumTakeoffMassKg.Maximum, _maximumTakeoffMassKg.Minimum);
				_takeoffThrustEnabled.Checked = config.TakeoffThrustNewton.HasValue;
				_takeoffThrustNewton.Value = ToControlValue(config.TakeoffThrustNewton ?? config.MilitaryThrustNewton,
					_takeoffThrustNewton.Maximum, _takeoffThrustNewton.Minimum);
				_militaryThrustRatingCondition.SelectedItem = config.MilitaryThrustRatingCondition;
				_supersonicDragIncrement.Value = ToControlValue(config.SupersonicDragIncrementEstimate,
					_supersonicDragIncrement.Maximum, _supersonicDragIncrement.Minimum);
				_rotorDiskAreaM2.Value = ToControlValue(config.RotorDiskAreaM2,
					_rotorDiskAreaM2.Maximum, _rotorDiskAreaM2.Minimum);
				_maximumRotorShaftPowerWatts.Value = ToControlValue(config.MaximumRotorShaftPowerWatts,
					_maximumRotorShaftPowerWatts.Maximum, _maximumRotorShaftPowerWatts.Minimum);
				_rotorUsefulPowerFractionEstimate.Value = ToControlValue(config.RotorUsefulPowerFractionEstimate,
					_rotorUsefulPowerFractionEstimate.Maximum, _rotorUsefulPowerFractionEstimate.Minimum);
				_maximumShaftPowerKilowatts.Value = ToControlValue(config.MaximumShaftPowerWatts / 1000.0,
					_maximumShaftPowerKilowatts.Maximum, _maximumShaftPowerKilowatts.Minimum);
				_propellerEfficiencyEstimate.Value = ToControlValue(config.PropellerEfficiencyEstimate,
					_propellerEfficiencyEstimate.Maximum, _propellerEfficiencyEstimate.Minimum);
				_minimumPowerSpeedMetersPerSecond.Value = ToControlValue(config.MinimumPowerSpeedMetersPerSecond,
					_minimumPowerSpeedMetersPerSecond.Maximum, _minimumPowerSpeedMetersPerSecond.Minimum);
				_rotorPowerModelEnabled.Checked = config.RotorDiskAreaM2 > 0.0
					&& config.MaximumRotorShaftPowerWatts > 0.0
					&& config.RotorUsefulPowerFractionEstimate > 0.0;
			}
			UpdateAircraftOptionalControlState(unit);
			PopulateWeapons(unit);
		}
		finally
		{
			_loadingControls = false;
		}
		UpdateLoadoutPresetControls();
		UpdatePreview();
	}

	private Control[] _aircraftControls =>
	[
		_infraredSignatureScale,
		_aircraftPropulsionKind,
		_publicSpeedEnvelope, _addPublicSpeedEnvelopePoint, _removePublicSpeedEnvelopePoint,
		_wingAreaM2, _referenceMassKg, _fuelMassKg, _militaryThrustNewton, _afterburnerMultiplier,
		_afterburnerFuelMultiplier, _maximumTakeoffMassEnabled, _maximumTakeoffMassKg,
		_takeoffThrustEnabled, _takeoffThrustNewton, _militaryThrustRatingCondition, _supersonicDragIncrement,
		_rotorPowerModelEnabled, _rotorDiskAreaM2, _maximumRotorShaftPowerWatts, _rotorUsefulPowerFractionEstimate,
		_maximumShaftPowerKilowatts, _propellerEfficiencyEstimate, _minimumPowerSpeedMetersPerSecond,
		_positiveGLimit, _negativeGLimit, _stallAngleOfAttack, _maximumAngleOfAttack,
		_liftSlopePerDegree, _trimLiftCoefficient, _maximumLiftCoefficient, _zeroLiftDragCoefficient,
		_inducedDragFactor, _maximumPitchRate, _maximumRollRate, _controlResponseSeconds, _maximumYawRate
	];

	private void UpdateAircraftOptionalControlState(UnitDefinition? selectedUnit = null)
	{
		if (selectedUnit is null && _template.SelectedItem is TemplateChoice choice
			&& _session.Catalog.TryGetUnit(choice.Id, out UnitDefinition template))
			selectedUnit = template;
		bool fixedWing = _aircraftInputsEnabled
			&& selectedUnit?.Kind == UnitKind.Aircraft
			&& selectedUnit.AircraftConfig is not null;
		_aircraftPropulsionKind.Enabled = fixedWing;
		AircraftPropulsionKind propulsionKind = _aircraftPropulsionKind.SelectedItem is AircraftPropulsionKind selectedPropulsion
			? selectedPropulsion
			: selectedUnit?.AircraftConfig?.PropulsionKind ?? AircraftPropulsionKind.Jet;
		bool fixedWingJet = fixedWing && propulsionKind == AircraftPropulsionKind.Jet;
		bool fixedWingTurboprop = fixedWing && propulsionKind == AircraftPropulsionKind.Turboprop;
		bool helicopter = _aircraftInputsEnabled && selectedUnit?.Kind == UnitKind.Helicopter;
		_maximumTakeoffMassEnabled.Enabled = _aircraftInputsEnabled;
		_maximumTakeoffMassKg.Enabled = _aircraftInputsEnabled && _maximumTakeoffMassEnabled.Checked;
		_takeoffThrustEnabled.Enabled = fixedWingJet;
		_takeoffThrustNewton.Enabled = fixedWingJet && _takeoffThrustEnabled.Checked;
		_afterburnerFuelMultiplier.Enabled = fixedWingJet;
		_militaryThrustRatingCondition.Enabled = fixedWingJet;
		_supersonicDragIncrement.Enabled = fixedWingJet;
		_rotorPowerModelEnabled.Enabled = helicopter;
		_rotorDiskAreaM2.Enabled = helicopter && _rotorPowerModelEnabled.Checked;
		_maximumRotorShaftPowerWatts.Enabled = helicopter && _rotorPowerModelEnabled.Checked;
		_rotorUsefulPowerFractionEstimate.Enabled = helicopter && _rotorPowerModelEnabled.Checked;
		_maximumShaftPowerKilowatts.Enabled = fixedWingTurboprop;
		_propellerEfficiencyEstimate.Enabled = fixedWingTurboprop;
		_minimumPowerSpeedMetersPerSecond.Enabled = fixedWingTurboprop;
		_engineThrustProfileEnabled.Enabled = fixedWingJet;
		UpdateEngineThrustControlState();
		_engineFuelFlowProfileEnabled.Enabled = fixedWingJet;
		UpdateEngineFuelFlowControlState();
	}

	private void UpdateEngineThrustControlState()
	{
		bool enabled = _engineThrustProfileEnabled.Enabled && _engineThrustProfileEnabled.Checked;
		_engineThrustVariant.Enabled = enabled;
		_engineThrustSourceUrl.Enabled = enabled;
		_engineThrustSourceConditions.Enabled = enabled;
		_engineThrustDataReadMethod.Enabled = enabled;
		_engineThrustEngineCount.Enabled = enabled;
		_engineThrustPoints.Enabled = enabled;
		_addEngineThrustPoint.Enabled = enabled;
		_removeEngineThrustPoint.Enabled = enabled;
	}

	private void UpdateEngineFuelFlowControlState()
	{
		bool enabled = _engineFuelFlowProfileEnabled.Enabled && _engineFuelFlowProfileEnabled.Checked;
		_engineFuelFlowVariant.Enabled = enabled;
		_engineFuelFlowSourceUrl.Enabled = enabled;
		_engineFuelFlowSourceConditions.Enabled = enabled;
		_engineFuelFlowDataReadMethod.Enabled = enabled;
		_engineFuelFlowEngineCount.Enabled = enabled;
		_engineFuelFlowGraphResolution.Enabled = enabled;
		_engineFuelFlowMilitaryCurves.Enabled = enabled;
		_engineFuelFlowMaximumAfterburnerCurves.Enabled = enabled;
		_addEngineFuelFlowMilitaryCurve.Enabled = enabled;
		_removeEngineFuelFlowMilitaryCurve.Enabled = enabled;
		_addEngineFuelFlowMaximumAfterburnerCurve.Enabled = enabled;
		_removeEngineFuelFlowMaximumAfterburnerCurve.Enabled = enabled;
	}

	private Control[] _navalControls =>
	[
		_sonarMode, _activeSonarDetectionKm, _passiveSonarDetectionKm, _sonarSignatureScale,
		_hullNumberPrefix, _hullNumberStart
	];

	private Control[] _cargoControls =>
	[
		_maximumCargoMassKg, _maximumCargoMassDataStatus, _maximumCargoMassSourceUrl
	];

	private Control[] _groundLogisticsControls =>
	[
		_resupplyTimeMultiplier, _maintenanceRadiusKm, _maintenanceRateHitPointsPerMinute
	];

	private Control[] _logisticsControls =>
	[
		_maximumCargoMassKg, _maximumCargoMassDataStatus, _maximumCargoMassSourceUrl,
		_resupplyTimeMultiplier, _maintenanceRadiusKm, _maintenanceRateHitPointsPerMinute
	];

	private Control[] _communicationsControls =>
	[
		_communicationRelayRangeKm, _dataLinkJammingResistanceBonus
	];

	private Control[] _airDefenseControls =>
	[
		_airDefenseSystemLocalId, _airDefenseCoordinationRangeKm
	];

	private void UpdateCargoProvenanceControlState()
	{
		bool enabled = _cargoInputsEnabled && _maximumCargoMassKg.Value > 0m;
		_maximumCargoMassDataStatus.Enabled = enabled;
		_maximumCargoMassSourceUrl.Enabled = enabled;
	}

	private bool _aircraftInputsEnabled;
	private bool _fuelEnduranceInputsEnabled;
	private bool _navalInputsEnabled;
	private bool _submarineInputsEnabled;
	private bool _logisticsInputsEnabled;
	private bool _cargoInputsEnabled;
	private bool _communicationsInputsEnabled;
	private bool _airDefenseInputsEnabled;

	private void PopulateWeapons(UnitDefinition unit)
	{
		_weapons.Rows.Clear();
		Dictionary<string, int> defaultCounts = (unit.DefaultLoadout ?? Array.Empty<LoadoutEntry>())
			.GroupBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(group => group.Key, group => group.Sum(entry => entry.Count), StringComparer.OrdinalIgnoreCase);
		HashSet<string> compatible = new(unit.CompatibleWeaponIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
		foreach (WeaponDefinition weapon in _session.GetAuthorableWeapons())
		{
			int count = defaultCounts.GetValueOrDefault(weapon.Id);
			int row = _weapons.Rows.Add(compatible.Contains(weapon.Id), weapon.Name, weapon.Role, weapon.Id, count);
			_weapons.Rows[row].Tag = weapon.Id;
		}
	}

	private void EditLoadoutPreset(LoadoutPreset? existing)
	{
		if (_pendingLoadoutPresetDraft is not null)
		{
			_draftStatus.Text = "存在未完成的挂载预设草稿；请先继续该草稿或关闭单位作者窗后显式处理。";
			return;
		}
		if (!TryGetCurrentLoadoutEditorPlatform(out UnitDefinition platform, out string reason))
		{
			MessageBox.Show(this, reason, "挂载预设不可编辑", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}

		RunLoadoutPresetDialog(platform, existing, recoveryDraft: null);
	}

	private void ResumeLoadoutPresetDraft()
	{
		LoadoutPresetAuthoringDraftState? recoveryDraft = _pendingLoadoutPresetDraft;
		if (recoveryDraft is null)
			return;
		if (!TryGetCurrentLoadoutEditorPlatform(out UnitDefinition platform, out string reason))
		{
			_draftStatus.Text = reason;
			return;
		}

		LoadoutPreset? existing = null;
		if (recoveryDraft.TargetPresetId is not null)
		{
			existing = _authoredLoadoutPresets.FirstOrDefault(preset =>
				string.Equals(preset.Id, recoveryDraft.TargetPresetId, StringComparison.OrdinalIgnoreCase));
			if (existing is null)
			{
				_draftStatus.Text = "挂载预设草稿引用的原预设已不存在；恢复内容仍保留。";
				return;
			}
		}
		RunLoadoutPresetDialog(platform, existing, recoveryDraft);
	}

	private LoadoutPresetAuthoringDialog CreateLoadoutPresetDialog(UnitDefinition platform,
		LoadoutPreset? existing, LoadoutPresetAuthoringDraftState? recoveryDraft) =>
		new(_session, platform, existing, recoveryDraft, SetPendingLoadoutPresetDraft);

	private void RunLoadoutPresetDialog(UnitDefinition platform, LoadoutPreset? existing,
		LoadoutPresetAuthoringDraftState? recoveryDraft)
	{
		using var dialog = CreateLoadoutPresetDialog(platform, existing, recoveryDraft);
		if (dialog.ShowDialog(this) != DialogResult.OK || dialog.AuthoredPreset is not LoadoutPreset preset)
		{
			_pendingLoadoutPresetDraft = dialog.CaptureDraftState();
			UpdateDraftHistoryControls();
			UpdateLoadoutPresetControls();
			_draftRecoveryTimer.Stop();
			_draftRecoveryTimer.Start();
			UpdatePreview();
			return;
		}

		LoadoutPresetAuthoringDraftState pending = dialog.CaptureDraftState();
		_pendingLoadoutPresetDraft = null;
		UpdateDraftHistoryControls();
		UpdateLoadoutPresetControls();
		if (!TryUpsertAuthoredLoadoutPreset(preset, dialog.AuthoredTargetPresetId, out string reason))
		{
			_pendingLoadoutPresetDraft = pending;
			UpdateDraftHistoryControls();
			UpdateLoadoutPresetControls();
			_draftStatus.Text = "挂载预设未提交；未完成编辑已保留：" + reason;
			_draftRecoveryTimer.Stop();
			_draftRecoveryTimer.Start();
			UpdatePreview();
			return;
		}
		_draftRecoveryTimer.Stop();
		_draftRecoveryTimer.Start();
		UpdatePreview();
	}

	private void SetPendingLoadoutPresetDraft(LoadoutPresetAuthoringDraftState draft)
	{
		_pendingLoadoutPresetDraft = draft;
		UpdateDraftHistoryControls();
		UpdateLoadoutPresetControls();
		_draftStatus.Text = "挂载预设未完成输入已纳入单位草稿自动恢复；保存预设后才会并入单位定义。";
		_draftRecoveryTimer.Stop();
		_draftRecoveryTimer.Start();
	}

	private void RemoveSelectedLoadoutPreset()
	{
		if (_pendingLoadoutPresetDraft is not null)
			return;
		if (_loadoutPresetList.SelectedItem is not LoadoutPresetChoice selected)
			return;
		_authoredLoadoutPresets.RemoveAll(preset =>
			string.Equals(preset.Id, selected.Preset.Id, StringComparison.OrdinalIgnoreCase));
		RefreshLoadoutPresetList();
		UpdatePreview();
		RecordFormEdit();
	}

	internal bool TryUpsertAuthoredLoadoutPreset(LoadoutPreset preset, string? replacedPresetId, out string reason)
	{
		if (_pendingLoadoutPresetDraft is not null)
		{
			reason = "必须先继续或处理未完成的挂载预设草稿。";
			return false;
		}
		if (preset is null)
		{
			reason = "挂载预设不能为空。";
			return false;
		}
		if (!TryGetCurrentLoadoutEditorPlatform(out UnitDefinition platform, out reason))
			return false;

		List<LoadoutPreset> candidate = _authoredLoadoutPresets.ToList();
		if (!string.IsNullOrWhiteSpace(replacedPresetId))
		{
			int existingIndex = candidate.FindIndex(item =>
				string.Equals(item.Id, replacedPresetId, StringComparison.OrdinalIgnoreCase));
			if (existingIndex < 0)
			{
				reason = "要编辑的挂载预设已不在当前草稿中。";
				return false;
			}
			candidate[existingIndex] = preset;
		}
		else
		{
			candidate.Add(preset);
		}

		if (!TryValidateAuthoredLoadoutPresets(candidate, platform.Kind, platform.CompatibleWeaponIds,
			platform.Hardpoints, out reason))
			return false;

		_authoredLoadoutPresets.Clear();
		_authoredLoadoutPresets.AddRange(candidate.Select(item => item with
		{
			Entries = Array.AsReadOnly(item.Entries.ToArray())
		}));
		RefreshLoadoutPresetList(preset.Id);
		UpdatePreview();
		RecordFormEdit();
		reason = string.Empty;
		return true;
	}

	private bool TryGetCurrentLoadoutEditorPlatform(out UnitDefinition platform, out string reason)
	{
		if (_template.SelectedItem is not TemplateChoice choice
			|| !_session.Catalog.TryGetUnit(choice.Id, out UnitDefinition template)
			|| template.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
		{
			platform = null!;
			reason = "挂载预设只适用于当前 Core 目录中的飞机或直升机模板。";
			return false;
		}

		_weapons.EndEdit();
		var compatibleWeapons = new List<string>();
		foreach (DataGridViewRow row in _weapons.Rows)
		{
			if (row.Cells[0].Value is true && row.Tag is string weaponId && !string.IsNullOrWhiteSpace(weaponId))
				compatibleWeapons.Add(weaponId);
		}
		platform = template with
		{
			Hardpoints = decimal.ToInt32(_hardpoints.Value),
			CompatibleWeaponIds = Array.AsReadOnly(compatibleWeapons.ToArray())
		};
		reason = string.Empty;
		return true;
	}

	private bool TryValidateAuthoredLoadoutPresets(IReadOnlyList<LoadoutPreset> presets, UnitKind kind,
		IReadOnlyList<string> compatibleWeaponIds, int hardpoints, out string reason)
	{
		if (presets.Count > 128)
		{
			reason = "Core 限制每个单位最多 128 个自定义挂载预设。";
			return false;
		}
		if (presets.Count > 0 && kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
		{
			reason = "只有飞机和直升机可以保存挂载预设。";
			return false;
		}

		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var compatible = new HashSet<string>(compatibleWeaponIds, StringComparer.OrdinalIgnoreCase);
		foreach (LoadoutPreset preset in presets)
		{
			if (preset is null || !LoadoutPresetAuthoringDialog.IsValidId(preset.Id)
				|| string.Equals(preset.Id, "default", StringComparison.OrdinalIgnoreCase)
				|| !ids.Add(preset.Id))
			{
				reason = "挂载预设 ID 必须唯一，且只能使用 1–48 位小写字母/数字/连字符/下划线（default 为保留 ID）。";
				return false;
			}
			if (string.IsNullOrWhiteSpace(preset.Name) || preset.Name.Length > 128
				|| preset.Description is null || preset.Description.Length > 2048
				|| preset.Entries is null || preset.Entries.Count > 128)
			{
				reason = $"挂载预设 {preset.Id} 的名称、说明或武器条目数量无效。";
				return false;
			}

			var entryIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			long occupiedStores = 0;
			foreach (LoadoutEntry entry in preset.Entries)
			{
				if (entry is null || string.IsNullOrWhiteSpace(entry.WeaponId)
					|| entry.Count is < 1 or > 10_000 || !entryIds.Add(entry.WeaponId))
				{
					reason = $"挂载预设 {preset.Id} 含空白、重复或数量越界的武器条目。";
					return false;
				}
				if (!compatible.Contains(entry.WeaponId))
				{
					reason = $"挂载预设 {preset.Id} 使用了未列入兼容清单的武器 {entry.WeaponId}。";
					return false;
				}
				if (!_session.Catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon))
				{
					reason = $"Core 目录中已不存在武器 {entry.WeaponId}。";
					return false;
				}
				if (weapon.Role != WeaponRole.Gun)
					occupiedStores += entry.Count;
			}
			if (occupiedStores > hardpoints)
			{
				reason = $"挂载预设 {preset.Id} 占用 {occupiedStores} 个非机炮挂点，超过当前平台挂点数 {hardpoints}。";
				return false;
			}
		}

		reason = string.Empty;
		return true;
	}

	private void RefreshLoadoutPresetList(string? selectPresetId = null)
	{
		string? previousId = selectPresetId
			?? (_loadoutPresetList.SelectedItem as LoadoutPresetChoice)?.Preset.Id;
		_loadoutPresetList.BeginUpdate();
		try
		{
			_loadoutPresetList.Items.Clear();
			foreach (LoadoutPreset preset in _authoredLoadoutPresets)
				_loadoutPresetList.Items.Add(new LoadoutPresetChoice(preset));
			for (int index = 0; index < _loadoutPresetList.Items.Count; index++)
			{
				if (_loadoutPresetList.Items[index] is LoadoutPresetChoice choice
					&& string.Equals(choice.Preset.Id, previousId, StringComparison.OrdinalIgnoreCase))
				{
					_loadoutPresetList.SelectedIndex = index;
					break;
				}
			}
		}
		finally
		{
			_loadoutPresetList.EndUpdate();
		}
		UpdateLoadoutPresetControls();
	}

	private void UpdateLoadoutPresetControls()
	{
		bool aviation = _template.SelectedItem is TemplateChoice choice
			&& _session.Catalog.TryGetUnit(choice.Id, out UnitDefinition unit)
			&& unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter;
		bool selected = _loadoutPresetList.SelectedItem is LoadoutPresetChoice;
		bool pending = _pendingLoadoutPresetDraft is not null;
		_loadoutPresetList.Enabled = aviation && !pending;
		_template.Enabled = !pending;
		_addLoadoutPreset.Enabled = aviation && !pending;
		_editLoadoutPreset.Enabled = aviation && selected && !pending;
		_removeLoadoutPreset.Enabled = aviation && selected && !pending;
		_resumeLoadoutPresetDraft.Enabled = aviation && pending;
		_loadoutPresetDescription.Text = _loadoutPresetList.SelectedItem is LoadoutPresetChoice selectedChoice
			? selectedChoice.Preset.Description
			: pending ? "已有未完成挂载预设草稿；继续草稿后再更换平台。"
			: aviation ? "尚未添加自定义预设。" : "当前平台不是飞机/直升机。";
	}

	private UnitDefinitionDraft BuildDraft()
	{
		_publicSpeedEnvelope.EndEdit();
		if (_template.SelectedItem is not TemplateChoice choice
			|| !_session.Catalog.TryGetUnit(choice.Id, out UnitDefinition template))
			throw new InvalidOperationException("请选择一个仍存在于当前 Core 目录中的单位模板。");

		List<string> compatibleWeapons = new();
		List<LoadoutEntry> defaultLoadout = new();
		long nonGunStores = 0;
		foreach (DataGridViewRow row in _weapons.Rows)
		{
			string weaponId = row.Tag as string ?? throw new InvalidOperationException("挂载列表中的武器缺少稳定 ID。");
			bool isCompatible = row.Cells[0].Value is bool value && value;
			string countText = Convert.ToString(row.Cells[4].Value, CultureInfo.InvariantCulture) ?? "0";
			if (!int.TryParse(countText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count) || count < 0 || count > 10_000)
				throw new InvalidOperationException($"武器 {weaponId} 的默认数量必须是 0–10,000 的整数。");
			if (isCompatible)
				compatibleWeapons.Add(weaponId);
			if (count == 0)
				continue;
			if (!isCompatible)
				throw new InvalidOperationException($"武器 {weaponId} 有默认数量但未标为兼容；请勾选兼容或将数量设为 0。");
			if (!_session.Catalog.TryGetWeapon(weaponId, out WeaponDefinition weapon))
				throw new InvalidOperationException($"Core 目录中已不存在武器 {weaponId}。");
			defaultLoadout.Add(new LoadoutEntry(weaponId, count));
			if ((template.Kind is UnitKind.Aircraft or UnitKind.Helicopter) && weapon.Role != WeaponRole.Gun)
				nonGunStores += count;
		}
		if (compatibleWeapons.Count > 256 || defaultLoadout.Count > 128)
			throw new InvalidOperationException("Core 限制兼容武器最多 256 种、默认载荷最多 128 项。");
		if ((template.Kind is UnitKind.Aircraft or UnitKind.Helicopter) && nonGunStores > _hardpoints.Value)
			throw new InvalidOperationException($"默认挂载的非机炮武器数量 {nonGunStores} 超过 {template.Kind} 当前挂点数 {_hardpoints.Value}。");
		if (!TryValidateAuthoredLoadoutPresets(_authoredLoadoutPresets, template.Kind, compatibleWeapons,
			decimal.ToInt32(_hardpoints.Value), out string presetReason))
			throw new InvalidOperationException(presetReason);
		double fuelEnduranceMinutes = template.FuelEnduranceMinutes;
		if (_fuelEnduranceInputsEnabled)
			fuelEnduranceMinutes = decimal.ToDouble(_fuelEnduranceMinutes.Value);

		AircraftConfig? aircraftConfig = template.AircraftConfig;
		if (_aircraftInputsEnabled && aircraftConfig is not null)
		{
			AircraftPropulsionKind propulsionKind = template.Kind == UnitKind.Aircraft
				? SelectedEnum(_aircraftPropulsionKind, aircraftConfig.PropulsionKind)
				: aircraftConfig.PropulsionKind;
			aircraftConfig = aircraftConfig with
			{
				PropulsionKind = propulsionKind,
				MaximumShaftPowerWatts = template.Kind == UnitKind.Aircraft
					&& propulsionKind == AircraftPropulsionKind.Jet
					? 0.0
					: aircraftConfig.MaximumShaftPowerWatts,
				TakeoffThrustNewton = template.Kind == UnitKind.Aircraft
					&& propulsionKind == AircraftPropulsionKind.Turboprop
					? null
					: aircraftConfig.TakeoffThrustNewton,
				WingAreaM2 = decimal.ToDouble(_wingAreaM2.Value),
				ReferenceMassKg = decimal.ToDouble(_referenceMassKg.Value),
				FuelMassKg = decimal.ToDouble(_fuelMassKg.Value),
				MilitaryThrustNewton = decimal.ToDouble(_militaryThrustNewton.Value),
				AfterburnerThrustMultiplier = decimal.ToDouble(_afterburnerMultiplier.Value),
				PositiveGLimit = decimal.ToDouble(_positiveGLimit.Value),
				NegativeGLimit = decimal.ToDouble(_negativeGLimit.Value),
				StallAngleOfAttackDegrees = decimal.ToDouble(_stallAngleOfAttack.Value),
				MaximumAngleOfAttackDegrees = decimal.ToDouble(_maximumAngleOfAttack.Value),
				LiftSlopePerDegree = decimal.ToDouble(_liftSlopePerDegree.Value),
				TrimLiftCoefficient = decimal.ToDouble(_trimLiftCoefficient.Value),
				MaximumLiftCoefficient = decimal.ToDouble(_maximumLiftCoefficient.Value),
				ZeroLiftDragCoefficient = decimal.ToDouble(_zeroLiftDragCoefficient.Value),
				InducedDragFactor = decimal.ToDouble(_inducedDragFactor.Value),
				MaximumPitchRateDegreesPerSecond = decimal.ToDouble(_maximumPitchRate.Value),
				MaximumRollRateDegreesPerSecond = decimal.ToDouble(_maximumRollRate.Value),
				ControlResponseSeconds = decimal.ToDouble(_controlResponseSeconds.Value),
				MaximumYawRateDegreesPerSecond = decimal.ToDouble(_maximumYawRate.Value),
				PublicSpeedEnvelope = ReadPublicSpeedEnvelope(),
				EngineMaximumAfterburningThrustProfile = template.Kind == UnitKind.Aircraft
					&& propulsionKind == AircraftPropulsionKind.Jet
					? ReadEngineMaximumAfterburningThrustProfile()
					: null,
				EngineFuelFlowProfile = template.Kind == UnitKind.Aircraft
					&& propulsionKind == AircraftPropulsionKind.Jet
					? ReadEngineFuelFlowProfile()
					: null
			};
			if (_maximumTakeoffMassEnabled.Enabled)
				aircraftConfig = aircraftConfig with
				{
					MaximumTakeoffMassKg = _maximumTakeoffMassEnabled.Checked
						? decimal.ToDouble(_maximumTakeoffMassKg.Value)
						: null
				};
			if (_takeoffThrustEnabled.Enabled)
				aircraftConfig = aircraftConfig with
				{
					AfterburnerFuelMultiplier = decimal.ToDouble(_afterburnerFuelMultiplier.Value),
					TakeoffThrustNewton = _takeoffThrustEnabled.Checked
						? decimal.ToDouble(_takeoffThrustNewton.Value)
						: null,
					MilitaryThrustRatingCondition = SelectedEnum(_militaryThrustRatingCondition,
						AircraftThrustRatingCondition.Unspecified),
					SupersonicDragIncrementEstimate = decimal.ToDouble(_supersonicDragIncrement.Value)
				};
			if (_rotorPowerModelEnabled.Enabled)
				aircraftConfig = aircraftConfig with
				{
					RotorDiskAreaM2 = _rotorPowerModelEnabled.Checked
						? decimal.ToDouble(_rotorDiskAreaM2.Value)
						: 0.0,
					MaximumRotorShaftPowerWatts = _rotorPowerModelEnabled.Checked
						? decimal.ToDouble(_maximumRotorShaftPowerWatts.Value)
						: 0.0,
					RotorUsefulPowerFractionEstimate = _rotorPowerModelEnabled.Checked
						? decimal.ToDouble(_rotorUsefulPowerFractionEstimate.Value)
						: 0.0
				};
			if (_maximumShaftPowerKilowatts.Enabled)
				aircraftConfig = aircraftConfig with
				{
					MaximumShaftPowerWatts = decimal.ToDouble(_maximumShaftPowerKilowatts.Value) * 1000.0,
					PropellerEfficiencyEstimate = decimal.ToDouble(_propellerEfficiencyEstimate.Value),
					MinimumPowerSpeedMetersPerSecond = decimal.ToDouble(_minimumPowerSpeedMetersPerSecond.Value)
				};
		}

		UnitDefinition edited = template with
		{
			Name = _name.Text.Trim(),
			Country = _country.Text.Trim(),
			ServicePeriod = _servicePeriod.Text.Trim(),
			HitPoints = decimal.ToDouble(_hitPoints.Value),
			MaxSpeedKph = decimal.ToDouble(_maxSpeedKph.Value),
			DetectionKm = decimal.ToDouble(_detectionKm.Value),
			SignatureScale = decimal.ToDouble(_signature.Value),
			InfraredSignatureScale = _aircraftInputsEnabled
				&& _infraredSignatureScale.Value != ToControlValue(template.InfraredSignatureScale,
					_infraredSignatureScale.Maximum, _infraredSignatureScale.Minimum)
				? decimal.ToDouble(_infraredSignatureScale.Value)
				: template.InfraredSignatureScale,
			Hardpoints = decimal.ToInt32(_hardpoints.Value),
			DefaultAltitudeKm = decimal.ToDouble(_defaultAltitudeKm.Value),
			AutoEngagementChannels = decimal.ToInt32(_autoEngagementChannels.Value),
			AutoMissilesPerTarget = decimal.ToInt32(_autoMissilesPerTarget.Value),
			RadarTrackChannels = decimal.ToInt32(_radarTrackChannels.Value),
			DefaultCountermeasureCount = decimal.ToInt32(_countermeasureCount.Value),
			SupportsAutomaticCountermeasureProgram = _supportsAutomaticCountermeasures.Checked,
			HasRwr = _hasRwr.Checked,
			RwrDetectionKm = decimal.ToDouble(_rwrDetectionKm.Value),
			RwrDetectableBands = ReadCheckedValues<RadarBand>(_rwrBands),
			RwrBearingResolution = SelectedEnum(_rwrBearingResolution, RwrBearingResolution.None),
			RwrCoverageDegrees = decimal.ToDouble(_rwrCoverageDegrees.Value),
			RwrEmitterRecognition = SelectedEnum(_rwrEmitterRecognition, RwrEmitterRecognition.None),
			HasEcm = _hasEcm.Checked,
			ElectronicWarfareFunctions = ReadFlags<ElectronicWarfareFunction>(_electronicWarfareFunctions),
			ElectronicWarfareRadiusKm = decimal.ToDouble(_electronicWarfareRadiusKm.Value),
			ElectronicWarfareEffect = decimal.ToDouble(_electronicWarfareEffect.Value),
			CommunicationJammingRadiusKm = decimal.ToDouble(_communicationJammingRadiusKm.Value),
			CommunicationJammingEffect = decimal.ToDouble(_communicationJammingEffect.Value),
			NavigationJammingRadiusKm = decimal.ToDouble(_navigationJammingRadiusKm.Value),
			NavigationJammingEffect = decimal.ToDouble(_navigationJammingEffect.Value),
			DataLinkJammingResistance = decimal.ToDouble(_dataLinkJammingResistance.Value),
			CommunicationRelayRangeKm = _communicationsInputsEnabled
				? decimal.ToDouble(_communicationRelayRangeKm.Value)
				: template.CommunicationRelayRangeKm,
			DataLinkJammingResistanceBonus = _communicationsInputsEnabled
				? decimal.ToDouble(_dataLinkJammingResistanceBonus.Value)
				: template.DataLinkJammingResistanceBonus,
			AirDefenseCoordinationRangeKm = _airDefenseInputsEnabled
				? decimal.ToDouble(_airDefenseCoordinationRangeKm.Value)
				: template.AirDefenseCoordinationRangeKm,
			RadarBand = SelectedEnum(_radarBand, RadarBand.None),
			SensorModality = _detectionKm.Value > 0m
				? SelectedSensorModality(_sensorModality, template.SensorModality)
				: template.SensorModality,
			RadarFunctions = ReadFlags<RadarFunction>(_radarFunctions),
			RadarRecognition = SelectedEnum(_radarRecognition, RadarRecognitionCapability.Identify),
			RadarScanMechanism = SelectedEnum(_radarScanMechanism, RadarScanMechanism.Mechanical),
			RadarAzimuthDegrees = decimal.ToDouble(_radarAzimuthDegrees.Value),
			RadarRotationPeriodSeconds = decimal.ToDouble(_radarRotationPeriodSeconds.Value),
			RadarBeamWidthDegrees = decimal.ToDouble(_radarBeamWidthDegrees.Value),
			SupportsTws = _supportsTws.SelectedIndex switch { 1 => true, 2 => false, _ => null },
			SonarMode = _navalInputsEnabled ? SelectedEnum(_sonarMode, template.SonarMode) : template.SonarMode,
			ActiveSonarDetectionKm = _navalInputsEnabled ? decimal.ToDouble(_activeSonarDetectionKm.Value) : template.ActiveSonarDetectionKm,
			PassiveSonarDetectionKm = _navalInputsEnabled ? decimal.ToDouble(_passiveSonarDetectionKm.Value) : template.PassiveSonarDetectionKm,
			SonarSignatureScale = _navalInputsEnabled ? decimal.ToDouble(_sonarSignatureScale.Value) : template.SonarSignatureScale,
			HullNumberPrefix = _navalInputsEnabled
				? (string.IsNullOrWhiteSpace(_hullNumberPrefix.Text) ? null : _hullNumberPrefix.Text.Trim())
				: template.HullNumberPrefix,
			HullNumberStart = _navalInputsEnabled ? decimal.ToInt32(_hullNumberStart.Value) : template.HullNumberStart,
			SubmergedDepthKm = _submarineInputsEnabled ? decimal.ToDouble(_submergedDepthKm.Value) : template.SubmergedDepthKm,
			MaximumCargoMassKg = _cargoInputsEnabled ? decimal.ToDouble(_maximumCargoMassKg.Value) : template.MaximumCargoMassKg,
			FuelEnduranceMinutes = fuelEnduranceMinutes,
			MaximumCargoMassDataStatus = _cargoInputsEnabled
				? (_maximumCargoMassKg.Value <= 0m || string.IsNullOrWhiteSpace(_maximumCargoMassDataStatus.Text)
					? null : _maximumCargoMassDataStatus.Text.Trim())
				: template.MaximumCargoMassDataStatus,
			MaximumCargoMassSourceUrl = _cargoInputsEnabled
				? (_maximumCargoMassKg.Value <= 0m || string.IsNullOrWhiteSpace(_maximumCargoMassSourceUrl.Text)
					? null : _maximumCargoMassSourceUrl.Text.Trim())
				: template.MaximumCargoMassSourceUrl,
			ResupplyTimeMultiplier = _logisticsInputsEnabled ? decimal.ToDouble(_resupplyTimeMultiplier.Value) : template.ResupplyTimeMultiplier,
			MaintenanceRadiusKm = _logisticsInputsEnabled ? decimal.ToDouble(_maintenanceRadiusKm.Value) : template.MaintenanceRadiusKm,
			MaintenanceRateHitPointsPerMinute = _logisticsInputsEnabled
				? decimal.ToDouble(_maintenanceRateHitPointsPerMinute.Value)
				: template.MaintenanceRateHitPointsPerMinute,
			CompatibleWeaponIds = compatibleWeapons.ToArray(),
			DefaultLoadout = defaultLoadout.ToArray(),
			LoadoutPresets = Array.Empty<LoadoutPreset>(),
			AircraftConfig = aircraftConfig
		};
		return new UnitDefinitionDraft(choice.Id, _localId.Text.Trim(), edited,
			_airDefenseInputsEnabled ? _airDefenseSystemLocalId.Text.Trim() : string.Empty,
			_authorNotes.Text.Trim(), _publicSourceUrl.Text.Trim(),
			Array.AsReadOnly(_authoredLoadoutPresets.ToArray()));
	}

	private void UpdatePreview()
	{
		if (_loadingControls)
			return;
		_idPreview.Text = string.IsNullOrWhiteSpace(_localId.Text)
			? _session.PackageId + ":<local-id>"
			: _session.PackageId + ":" + _localId.Text.Trim();
		try
		{
			UnitDefinitionDraft draft = BuildDraft();
			long platformPrice = _session.EstimateUnitTypePlatformPrice(draft);
			if (!_session.TryBuildUnitTypeQuote(draft, out _, out long total, out string reason))
				throw new InvalidOperationException(reason);
			long storesPrice = checked(total - platformPrice);
			_pricePreview.Text = $"Estimated 平台 ${platformPrice:N0} + 默认挂载 ${storesPrice:N0} = Core 采购报价 ${total:N0}（武器按 Core 价格目录计价）";
			_create.Enabled = _confirmEstimatedPrice.Checked && _pendingLoadoutPresetDraft is null;
			if (_pendingLoadoutPresetDraft is not null)
				_pricePreview.Text += "；先继续或显式处理未完成的挂载预设草稿。";
		}
		catch (Exception exception)
		{
			_pricePreview.Text = "当前草稿不能报价/部署：" + exception.Message;
			_create.Enabled = false;
		}
	}

	private void WeaponCellValueChanged(object? sender, DataGridViewCellEventArgs args)
	{
		if (_loadingControls || args.RowIndex < 0)
			return;
		if (args.ColumnIndex == 0 && _weapons.Rows[args.RowIndex].Cells[0].Value is not true)
			_weapons.Rows[args.RowIndex].Cells[4].Value = 0;
		UpdatePreview();
	}

	private void CreateUnitType()
	{
		try
		{
			if (!_confirmEstimatedPrice.Checked || _pendingLoadoutPresetDraft is not null)
				return;
			UnitDefinitionDraft draft = BuildDraft();
			if (!_session.TryCreateUnitType(draft, out string id, out long price, out long quote, out string reason))
			{
				MessageBox.Show(this, reason, "单位类型未保存", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			CreatedDefinitionId = id;
			CreatedPlatformPrice = price;
			CreatedDefaultDeploymentPrice = quote;
			_hasPublishedUnitType = true;
			_draftRecoveryTimer.Stop();
			if (!TryRemoveCurrentRecoveryDraft(out string cleanupReason))
				MessageBox.Show(this,
					"单位类型已通过Core校验并写入内容包，但对应恢复草稿未能清理。该草稿绑定旧包版本，不会覆盖本次发布：" + cleanupReason,
					"恢复草稿清理提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
			DialogResult = DialogResult.OK;
			Close();
		}
		catch (Exception exception)
		{
			MessageBox.Show(this, exception.Message, "单位类型未保存", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
	}

	private static DataGridView CreateWeaponGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToOrderColumns = false,
			AutoGenerateColumns = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			EditMode = DataGridViewEditMode.EditOnEnter,
			MultiSelect = false
		};
		grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Compatible", HeaderText = "兼容", FillWeight = 55, MinimumWidth = 58 });
		grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "武器", ReadOnly = true, FillWeight = 100, MinimumWidth = 110 });
		grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Role", HeaderText = "用途", ReadOnly = true, FillWeight = 70, MinimumWidth = 85 });
		grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "稳定 ID", ReadOnly = true, FillWeight = 125, MinimumWidth = 150 });
		grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "DefaultCount", HeaderText = "默认数量", FillWeight = 65, MinimumWidth = 80 });
		return grid;
	}

	private Control CreatePublicSpeedEnvelopeEditor()
	{
		var editor = new Panel
		{
			Dock = DockStyle.Top,
			Height = 278,
			MinimumSize = new Size(560, 278)
		};
		var toolbar = new FlowLayoutPanel
		{
			Dock = DockStyle.Top,
			Height = 34,
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false,
			Padding = new Padding(0, 0, 0, 3)
		};
		toolbar.Controls.Add(_addPublicSpeedEnvelopePoint);
		toolbar.Controls.Add(_removePublicSpeedEnvelopePoint);
		_publicSpeedEnvelope.Dock = DockStyle.Fill;
		editor.Controls.Add(_publicSpeedEnvelope);
		editor.Controls.Add(toolbar);
		toolbar.BringToFront();
		return editor;
	}

	private Control CreateEngineThrustEditor()
	{
		var editor = new Panel
		{
			Dock = DockStyle.Top,
			Height = 292,
			MinimumSize = new Size(560, 292)
		};
		var toolbar = new FlowLayoutPanel
		{
			Dock = DockStyle.Top,
			Height = 34,
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false,
			Padding = new Padding(0, 0, 0, 3)
		};
		toolbar.Controls.Add(_addEngineThrustPoint);
		toolbar.Controls.Add(_removeEngineThrustPoint);
		_engineThrustPoints.Dock = DockStyle.Fill;
		editor.Controls.Add(_engineThrustPoints);
		editor.Controls.Add(toolbar);
		toolbar.BringToFront();
		return editor;
	}

	private Control CreateEngineFuelFlowEditor()
	{
		var editor = new Panel
		{
			Dock = DockStyle.Top,
			Height = 390,
			MinimumSize = new Size(560, 390)
		};
		var tabs = new TabControl { Dock = DockStyle.Fill };
		tabs.TabPages.Add(CreateFuelFlowMapTab("军用推力", _engineFuelFlowMilitaryCurves,
			_addEngineFuelFlowMilitaryCurve, _removeEngineFuelFlowMilitaryCurve));
		tabs.TabPages.Add(CreateFuelFlowMapTab("最大加力", _engineFuelFlowMaximumAfterburnerCurves,
			_addEngineFuelFlowMaximumAfterburnerCurve, _removeEngineFuelFlowMaximumAfterburnerCurve));
		editor.Controls.Add(tabs);
		return editor;
	}

	private static TabPage CreateFuelFlowMapTab(string title, DataGridView grid, Button add, Button remove)
	{
		var page = new TabPage(title);
		var toolbar = new FlowLayoutPanel
		{
			Dock = DockStyle.Top,
			Height = 34,
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false,
			Padding = new Padding(0, 0, 0, 3)
		};
		toolbar.Controls.Add(add);
		toolbar.Controls.Add(remove);
		grid.Dock = DockStyle.Fill;
		page.Controls.Add(grid);
		page.Controls.Add(toolbar);
		toolbar.BringToFront();
		return page;
	}

	private static DataGridView CreatePublicSpeedEnvelopeGrid()
	{
		var grid = new DataGridView
		{
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToOrderColumns = false,
			AutoGenerateColumns = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			EditMode = DataGridViewEditMode.EditOnEnter,
			MultiSelect = true
		};
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "AltitudeKm", HeaderText = "高度 (km)", ValueType = typeof(double),
			FillWeight = 62, MinimumWidth = 82, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "MaximumTrueAirspeedKph", HeaderText = "最大 TAS (km/h)", ValueType = typeof(double),
			FillWeight = 86, MinimumWidth = 105, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "MaximumMach", HeaderText = "最大 Mach", ValueType = typeof(double),
			FillWeight = 66, MinimumWidth = 90, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "Conditions", HeaderText = "来源与飞行条件（必填）", FillWeight = 190, MinimumWidth = 210,
			SortMode = DataGridViewColumnSortMode.NotSortable
		});
		return grid;
	}

	private static DataGridView CreateEngineThrustGrid()
	{
		var grid = new DataGridView
		{
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToOrderColumns = false,
			AutoGenerateColumns = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			EditMode = DataGridViewEditMode.EditOnEnter,
			MultiSelect = true
		};
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "AltitudeKm", HeaderText = "高度 (km)", ValueType = typeof(double),
			FillWeight = 76, MinimumWidth = 95, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "Mach", HeaderText = "Mach", ValueType = typeof(double),
			FillWeight = 76, MinimumWidth = 80, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "ThrustPoundsForce", HeaderText = "每台推力 (lbf)", ValueType = typeof(double),
			FillWeight = 100, MinimumWidth = 125, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		return grid;
	}

	private static DataGridView CreateFuelFlowCurveGrid()
	{
		var grid = new DataGridView
		{
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToOrderColumns = false,
			AutoGenerateColumns = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			RowHeadersVisible = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			EditMode = DataGridViewEditMode.EditOnEnter,
			MultiSelect = true
		};
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "AltitudeKm", HeaderText = "高度 (km)", ValueType = typeof(double),
			FillWeight = 62, MinimumWidth = 82, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "FirstMach", HeaderText = "首个 Mach", ValueType = typeof(double),
			FillWeight = 72, MinimumWidth = 82, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "MachStep", HeaderText = "Mach 步进", ValueType = typeof(double),
			FillWeight = 72, MinimumWidth = 82, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		grid.Columns.Add(new DataGridViewTextBoxColumn
		{
			Name = "PoundsPerHourSamples", HeaderText = "每台发动机样本 (lb/h, 逗号分隔)",
			FillWeight = 200, MinimumWidth = 220, SortMode = DataGridViewColumnSortMode.NotSortable
		});
		return grid;
	}

	private void AddPublicSpeedEnvelopePoint()
	{
		if (!_publicSpeedEnvelope.Enabled)
			return;
		int rowIndex = _publicSpeedEnvelope.Rows.Add(string.Empty, string.Empty, string.Empty, string.Empty);
		_publicSpeedEnvelope.ClearSelection();
		_publicSpeedEnvelope.Rows[rowIndex].Selected = true;
		_publicSpeedEnvelope.CurrentCell = _publicSpeedEnvelope.Rows[rowIndex].Cells[0];
		_publicSpeedEnvelope.BeginEdit(selectAll: true);
	}

	private void RemoveSelectedPublicSpeedEnvelopePoints()
	{
		foreach (DataGridViewRow row in _publicSpeedEnvelope.SelectedRows.Cast<DataGridViewRow>()
			.OrderByDescending(row => row.Index).ToArray())
		{
			if (!row.IsNewRow)
				_publicSpeedEnvelope.Rows.RemoveAt(row.Index);
		}
	}

	private void AddEngineThrustPoint()
	{
		if (!_engineThrustPoints.Enabled)
			return;
		int rowIndex = _engineThrustPoints.Rows.Add(string.Empty, string.Empty, string.Empty);
		_engineThrustPoints.ClearSelection();
		_engineThrustPoints.Rows[rowIndex].Selected = true;
		_engineThrustPoints.CurrentCell = _engineThrustPoints.Rows[rowIndex].Cells[0];
		_engineThrustPoints.BeginEdit(selectAll: true);
	}

	private void RemoveSelectedEngineThrustPoints()
	{
		foreach (DataGridViewRow row in _engineThrustPoints.SelectedRows.Cast<DataGridViewRow>()
			.OrderByDescending(row => row.Index).ToArray())
		{
			if (!row.IsNewRow)
				_engineThrustPoints.Rows.RemoveAt(row.Index);
		}
	}

	private void LoadEngineMaximumAfterburningThrustProfile(
		AircraftEngineMaximumAfterburningThrustProfile? profile)
	{
		_engineThrustPoints.Rows.Clear();
		_engineThrustProfileEnabled.Checked = profile is not null;
		_engineThrustVariant.Text = profile?.EngineVariant ?? string.Empty;
		_engineThrustSourceUrl.Text = profile?.SourceUrl ?? string.Empty;
		_engineThrustSourceConditions.Text = profile?.SourceConditions ?? string.Empty;
		_engineThrustDataReadMethod.Text = profile?.DataReadMethod ?? string.Empty;
		_engineThrustEngineCount.Value = Math.Clamp(profile?.EngineCount ?? 1,
			(int)_engineThrustEngineCount.Minimum, (int)_engineThrustEngineCount.Maximum);
		if (profile is null)
			return;

		foreach (AircraftEngineMaximumThrustCurve curve in profile.MaximumAfterburningThrust.Curves)
		{
			foreach (AircraftEngineMaximumThrustPoint point in curve.Points)
				_engineThrustPoints.Rows.Add(curve.AltitudeKm, point.Mach, point.ThrustPoundsForce);
		}
	}

	private AircraftEngineMaximumAfterburningThrustProfile? ReadEngineMaximumAfterburningThrustProfile()
	{
		if (!_engineThrustProfileEnabled.Checked)
			return null;
		_engineThrustPoints.EndEdit();
		string engineVariant = _engineThrustVariant.Text.Trim();
		string sourceUrl = _engineThrustSourceUrl.Text.Trim();
		string sourceConditions = _engineThrustSourceConditions.Text.Trim();
		string dataReadMethod = _engineThrustDataReadMethod.Text.Trim();
		if (engineVariant.Length == 0 || sourceUrl.Length == 0
			|| sourceConditions.Length == 0 || dataReadMethod.Length == 0)
		{
			throw new InvalidOperationException("启用发动机推力表时，发动机子型、来源 URL、来源条件和读数/覆盖说明均为必填项。");
		}
		if (_engineThrustPoints.Rows.Count < 4)
			throw new InvalidOperationException("发动机推力表至少需要 4 个点，并由 Core 验证高度切片与 Mach 覆盖。");

		var rows = new List<(double AltitudeKm, double Mach, double ThrustPoundsForce)>();
		for (int rowIndex = 0; rowIndex < _engineThrustPoints.Rows.Count; rowIndex++)
		{
			DataGridViewRow row = _engineThrustPoints.Rows[rowIndex];
			string rowLabel = $"推力表第 {rowIndex + 1} 行";
			double altitudeKm = ReadRequiredEngineThrustNumber(row.Cells["AltitudeKm"].Value, rowLabel + "高度 (km)");
			double mach = ReadRequiredEngineThrustNumber(row.Cells["Mach"].Value, rowLabel + "Mach");
			double thrustPoundsForce = ReadRequiredEngineThrustNumber(row.Cells["ThrustPoundsForce"].Value, rowLabel + "每台推力 (lbf)");
			rows.Add((altitudeKm, mach, thrustPoundsForce));
		}

		List<AircraftEngineMaximumThrustCurve> curves = rows
			.GroupBy(row => row.AltitudeKm)
			.OrderBy(group => group.Key)
			.Select(group => new AircraftEngineMaximumThrustCurve(group.Key,
				group.OrderBy(row => row.Mach)
					.Select(row => new AircraftEngineMaximumThrustPoint(row.Mach, row.ThrustPoundsForce))))
			.ToList();
		AircraftEngineMaximumThrustMap map = new(curves);
		return new AircraftEngineMaximumAfterburningThrustProfile(engineVariant, sourceUrl,
			sourceConditions, dataReadMethod, decimal.ToInt32(_engineThrustEngineCount.Value), map);
	}

	private static double ReadRequiredEngineThrustNumber(object? value, string fieldName)
	{
		double? number = ReadOptionalEnvelopeNumber(value, fieldName);
		if (!number.HasValue)
			throw new InvalidOperationException($"{fieldName}不能为空。");
		return number.Value;
	}

	private void AddFuelFlowCurve(DataGridView grid)
	{
		if (!grid.Enabled)
			return;
		int rowIndex = grid.Rows.Add(string.Empty, string.Empty, string.Empty, string.Empty);
		grid.ClearSelection();
		grid.Rows[rowIndex].Selected = true;
		grid.CurrentCell = grid.Rows[rowIndex].Cells[0];
		grid.BeginEdit(selectAll: true);
	}

	private static void RemoveSelectedFuelFlowCurves(DataGridView grid)
	{
		foreach (DataGridViewRow row in grid.SelectedRows.Cast<DataGridViewRow>()
			.OrderByDescending(row => row.Index).ToArray())
		{
			if (!row.IsNewRow)
				grid.Rows.RemoveAt(row.Index);
		}
	}

	private void LoadEngineFuelFlowProfile(AircraftEngineFuelFlowProfile? profile)
	{
		_engineFuelFlowMilitaryCurves.Rows.Clear();
		_engineFuelFlowMaximumAfterburnerCurves.Rows.Clear();
		_engineFuelFlowProfileEnabled.Checked = profile is not null;
		_engineFuelFlowVariant.Text = profile?.EngineVariant ?? string.Empty;
		_engineFuelFlowSourceUrl.Text = profile?.SourceUrl ?? string.Empty;
		_engineFuelFlowSourceConditions.Text = profile?.SourceConditions ?? string.Empty;
		_engineFuelFlowDataReadMethod.Text = profile?.DataReadMethod ?? string.Empty;
		_engineFuelFlowEngineCount.Value = Math.Clamp(profile?.EngineCount ?? 1,
			(int)_engineFuelFlowEngineCount.Minimum, (int)_engineFuelFlowEngineCount.Maximum);
		_engineFuelFlowGraphResolution.Value = ToControlValue(profile?.GraphReadResolutionPoundsPerHour ?? 1.0,
			_engineFuelFlowGraphResolution.Maximum, _engineFuelFlowGraphResolution.Minimum);
		if (profile is null)
			return;
		LoadFuelFlowMap(profile.Military, _engineFuelFlowMilitaryCurves);
		LoadFuelFlowMap(profile.MaximumAfterburner, _engineFuelFlowMaximumAfterburnerCurves);
	}

	private static void LoadFuelFlowMap(AircraftFuelFlowMap map, DataGridView grid)
	{
		foreach (AircraftFuelFlowCurve curve in map.Curves)
		{
			string sampleText = string.Join(", ", curve.PoundsPerHourSamples.Select(value =>
				value.ToString("R", CultureInfo.InvariantCulture)));
			grid.Rows.Add(curve.AltitudeKm, curve.FirstMach, curve.MachStep, sampleText);
		}
	}

	private AircraftEngineFuelFlowProfile? ReadEngineFuelFlowProfile()
	{
		if (!_engineFuelFlowProfileEnabled.Checked)
			return null;
		_engineFuelFlowMilitaryCurves.EndEdit();
		_engineFuelFlowMaximumAfterburnerCurves.EndEdit();
		string engineVariant = _engineFuelFlowVariant.Text.Trim();
		string sourceUrl = _engineFuelFlowSourceUrl.Text.Trim();
		string sourceConditions = _engineFuelFlowSourceConditions.Text.Trim();
		string dataReadMethod = _engineFuelFlowDataReadMethod.Text.Trim();
		if (engineVariant.Length == 0 || sourceUrl.Length == 0
			|| sourceConditions.Length == 0 || dataReadMethod.Length == 0)
		{
			throw new InvalidOperationException("启用燃油流量表时，发动机子型、来源URL、来源条件和读数/覆盖说明均为必填项。");
		}
		AircraftFuelFlowMap military = ReadFuelFlowMap(_engineFuelFlowMilitaryCurves, "军用推力");
		AircraftFuelFlowMap maximumAfterburner = ReadFuelFlowMap(_engineFuelFlowMaximumAfterburnerCurves, "最大加力");
		return new AircraftEngineFuelFlowProfile(engineVariant, sourceUrl, sourceConditions, dataReadMethod,
			decimal.ToDouble(_engineFuelFlowGraphResolution.Value),
			decimal.ToInt32(_engineFuelFlowEngineCount.Value), military, maximumAfterburner);
	}

	private static AircraftFuelFlowMap ReadFuelFlowMap(DataGridView grid, string mapName)
	{
		if (grid.Rows.Count < 2)
			throw new InvalidOperationException($"{mapName}燃油图至少需要两个高度曲线。");
		var curves = new List<(double AltitudeKm, AircraftFuelFlowCurve Curve)>(grid.Rows.Count);
		for (int rowIndex = 0; rowIndex < grid.Rows.Count; rowIndex++)
		{
			DataGridViewRow row = grid.Rows[rowIndex];
			string rowLabel = $"{mapName}曲线第 {rowIndex + 1} 行";
			double altitudeKm = ReadRequiredEngineThrustNumber(row.Cells["AltitudeKm"].Value, rowLabel + "高度 (km)");
			double firstMach = ReadRequiredEngineThrustNumber(row.Cells["FirstMach"].Value, rowLabel + "首个Mach");
			double machStep = ReadRequiredEngineThrustNumber(row.Cells["MachStep"].Value, rowLabel + "Mach步进");
			string sampleText = Convert.ToString(row.Cells["PoundsPerHourSamples"].Value, CultureInfo.CurrentCulture)?.Trim() ?? string.Empty;
			string[] sampleTokens = sampleText.Split(',', StringSplitOptions.TrimEntries);
			if (sampleTokens.Length < 2)
				throw new InvalidOperationException($"{rowLabel}至少需要两个逗号分隔的lb/h样本值。");
			double[] samples = new double[sampleTokens.Length];
			for (int sampleIndex = 0; sampleIndex < sampleTokens.Length; sampleIndex++)
			{
				if (!double.TryParse(sampleTokens[sampleIndex], NumberStyles.Float,
						CultureInfo.InvariantCulture, out double sample) || !double.IsFinite(sample))
				{
					throw new InvalidOperationException($"{rowLabel}第 {sampleIndex + 1} 个lb/h样本必须使用小数点和有限数值。");
				}
				samples[sampleIndex] = sample;
			}
			curves.Add((altitudeKm, new AircraftFuelFlowCurve(altitudeKm, firstMach, machStep, samples)));
		}
		return new AircraftFuelFlowMap(curves.OrderBy(item => item.AltitudeKm)
			.Select(item => item.Curve));
	}

	private IReadOnlyList<AircraftSpeedEnvelopePoint> ReadPublicSpeedEnvelope()
	{
		if (!_aircraftInputsEnabled)
			return Array.Empty<AircraftSpeedEnvelopePoint>();

		var points = new List<AircraftSpeedEnvelopePoint>(_publicSpeedEnvelope.Rows.Count);
		for (int rowIndex = 0; rowIndex < _publicSpeedEnvelope.Rows.Count; rowIndex++)
		{
			DataGridViewRow row = _publicSpeedEnvelope.Rows[rowIndex];
			if (row.IsNewRow)
				continue;
			string rowLabel = $"第 {rowIndex + 1} 个高度点";
			double? altitudeKm = ReadOptionalEnvelopeNumber(row.Cells["AltitudeKm"].Value, rowLabel + "的高度");
			double? trueAirspeedKph = ReadOptionalEnvelopeNumber(row.Cells["MaximumTrueAirspeedKph"].Value, rowLabel + "的 TAS");
			double? mach = ReadOptionalEnvelopeNumber(row.Cells["MaximumMach"].Value, rowLabel + "的 Mach");
			string conditions = Convert.ToString(row.Cells["Conditions"].Value, CultureInfo.CurrentCulture)?.Trim() ?? string.Empty;
			if (!altitudeKm.HasValue)
				throw new InvalidOperationException($"{rowLabel}必须填写高度（km）。");
			if (trueAirspeedKph.HasValue == mach.HasValue)
				throw new InvalidOperationException($"{rowLabel}必须且只能填写最大 TAS（km/h）或最大 Mach 之一。");
			if (conditions.Length == 0)
				throw new InvalidOperationException($"{rowLabel}必须填写来源和飞行条件。");
			points.Add(new AircraftSpeedEnvelopePoint(altitudeKm.Value, trueAirspeedKph, mach, conditions));
		}
		if (points.Count == 1)
			throw new InvalidOperationException("公开速度包线至少需要两个高度点；不使用包线时请删除全部高度点。");
		return Array.AsReadOnly(points.ToArray());
	}

	private static double? ReadOptionalEnvelopeNumber(object? value, string fieldName)
	{
		if (value is null)
			return null;
		if (value is double number)
		{
			if (double.IsFinite(number))
				return number;
			throw new InvalidOperationException($"{fieldName}必须是有效的有限数字。");
		}
		if (value is decimal decimalNumber)
			return decimal.ToDouble(decimalNumber);
		string text = Convert.ToString(value, CultureInfo.CurrentCulture)?.Trim() ?? string.Empty;
		if (text.Length == 0)
			return null;
		if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out number)
			&& double.IsFinite(number))
			return number;
		throw new InvalidOperationException($"{fieldName}必须是有效的有限数字。");
	}

	private static ComboBox EnumPicker<TEnum>() where TEnum : struct, Enum
	{
		var picker = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
		picker.Items.AddRange(Enum.GetValues<TEnum>().Cast<object>().ToArray());
		return picker;
	}

	private static CheckedListBox FlagPicker<TEnum>() where TEnum : struct, Enum
	{
		var picker = new CheckedListBox { CheckOnClick = true, Dock = DockStyle.Fill, Height = 142 };
		foreach (TEnum value in Enum.GetValues<TEnum>())
		{
			ulong bits = Convert.ToUInt64(value, CultureInfo.InvariantCulture);
			if (bits != 0 && (bits & (bits - 1)) == 0)
				picker.Items.Add(value);
		}
		return picker;
	}

	private static void SetFlags<TEnum>(CheckedListBox picker, TEnum value) where TEnum : struct, Enum
	{
		ulong bits = Convert.ToUInt64(value, CultureInfo.InvariantCulture);
		for (int index = 0; index < picker.Items.Count; index++)
		{
			ulong flag = Convert.ToUInt64(picker.Items[index], CultureInfo.InvariantCulture);
			picker.SetItemChecked(index, (bits & flag) != 0);
		}
	}

	private static TEnum ReadFlags<TEnum>(CheckedListBox picker) where TEnum : struct, Enum
	{
		ulong bits = 0;
		foreach (object value in picker.CheckedItems)
			bits |= Convert.ToUInt64(value, CultureInfo.InvariantCulture);
		return (TEnum)Enum.ToObject(typeof(TEnum), bits);
	}

	private static void SetCheckedValues<T>(CheckedListBox picker, IEnumerable<T> values)
	{
		HashSet<T> selected = new(values);
		for (int index = 0; index < picker.Items.Count; index++)
			picker.SetItemChecked(index, picker.Items[index] is T value && selected.Contains(value));
	}

	private static IReadOnlyList<T> ReadCheckedValues<T>(CheckedListBox picker) =>
		picker.CheckedItems.Cast<T>().ToArray();

	private static TEnum SelectedEnum<TEnum>(ComboBox picker, TEnum fallback) where TEnum : struct, Enum =>
		picker.SelectedItem is TEnum value ? value : fallback;

	private static SensorModality SelectedSensorModality(ComboBox picker, SensorModality fallback) =>
		picker.SelectedItem is SensorModalityChoice choice ? choice.Value : fallback;

	private static NumericUpDown NumberField(decimal maximum, int decimals, decimal increment, decimal minimum = 0m) => new()
	{
		Minimum = minimum,
		Maximum = maximum,
		DecimalPlaces = decimals,
		Increment = increment,
		ThousandsSeparator = decimals == 0,
		Dock = DockStyle.Fill
	};

	private static decimal ToControlValue(double value, decimal maximum, decimal minimum = 0m)
	{
		if (!double.IsFinite(value))
			return minimum;
		try { return Math.Clamp(Convert.ToDecimal(value), minimum, maximum); }
		catch (OverflowException) { return maximum; }
	}
}
