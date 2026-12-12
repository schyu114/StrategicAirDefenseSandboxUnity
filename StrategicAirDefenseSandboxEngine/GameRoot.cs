using System.Text.Json;
using Godot;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// Godot game root. All presentation, input and panels below are engine-native Godot nodes;
/// the former WinForms surface is not hosted or embedded here.
/// </summary>
public partial class GameRoot : Node2D
{
    private enum MapAction
    {
        Inspect,
        PlaceUnit,
        PlaceBallistic,
        AssignAttack,
        PlaceTerrain,
        PlaceWeather
    }

    private static readonly Color MapColor = new(1.0f, 1.0f, .985f);
    private static readonly Color OutsideMapColor = new(.055f, .070f, .080f, 1f);
    private static readonly Color GridColor = new(.34f, .39f, .41f, .20f);
    private static readonly Color MapBorderColor = new(.20f, .27f, .30f, .90f);
    private static readonly Color HoverOutlineColor = new(.05f, .08f, .11f, .92f);
    private static readonly Color DefenderColor = new(.12f, .40f, .78f);
    private static readonly Color AttackerColor = new(.80f, .16f, .15f);
    private static readonly Color AccentColor = new(1.0f, .78f, .20f);
    private static readonly Color PanelColor = new(.075f, .105f, .13f, .96f);

    private readonly SimulationWorld _world = new();
    private readonly List<UnitDefinition> _catalogDefinitions = [];
    private readonly List<WeaponDefinition> _ballisticDefinitions = [];
    private readonly List<RadarContact> _radarContacts = [];
    private readonly List<string> _logLines = [];

    private CanvasLayer _interface = null!;
    private PanelContainer _toolbarPanel = null!;
    private PanelContainer _catalogPanel = null!;
    private PanelContainer _detailPanel = null!;
    private PanelContainer _radarPanel = null!;
    private Label _headline = null!;
    private Label _instruction = null!;
    private Label _detail = null!;
    private TextEdit _eventLog = null!;
    private ItemList _catalogList = null!;
    private Button _simulationToggleButton = null!;
    private Button _radarToolbarButton = null!;
    private Button _radarCloseButton = null!;
    private Button _radarBottomCloseButton = null!;
    private OptionButton _unitKindFilterPicker = null!;
    private OptionButton _ballisticPicker = null!;
    private OptionButton _factionPicker = null!;
    private OptionButton _modePicker = null!;
    private OptionButton _speedPicker = null!;
    private OptionButton _saveSlotPicker = null!;
    private OptionButton _loadoutWeaponPicker = null!;
    private OptionButton _mapPresetPicker = null!;
    private OptionButton _terrainPicker = null!;
    private OptionButton _weatherPicker = null!;
    private SpinBox _loadoutCount = null!;
    private SpinBox _terrainRadius = null!;
    private SpinBox _terrainElevation = null!;
    private SpinBox _forestDensity = null!;
    private SpinBox _weatherRadius = null!;
    private SpinBox _weatherIntensity = null!;
    private VBoxContainer _loadoutSection = null!;
    private Label _radarTitle = null!;
    private RadarPpiDisplay _radarPpi = null!;
    private Label _radarPpiInfo = null!;
    private ItemList _radarContactList = null!;

    private UnitDefinition? _unitToPlace;
    private WeaponDefinition? _ballisticToPlace;
    private readonly List<BattlefieldPreset> _battlefieldPresets = [];
    private Vector2? _ballisticLaunchPoint;
    private MapAction _action = MapAction.Inspect;
    private Faction _deploymentFaction = Faction.Defender;
    private int? _selectedUnitId;
    private int? _attackSourceId;
    private int? _radarControllerId;
    private Vector2 _viewCenter = new((float)SimulationWorld.DefaultMapWidthKm / 2, (float)SimulationWorld.DefaultMapHeightKm / 2);
    // zoom=1 表示完整战场刚好在地图视窗内；不允许再缩小以免视角越过战场边界。
    private float _zoom = 1f;
    private double _simulationRate = 1;
    private Vector2 _lastViewportSize;
    private double _uiRefreshElapsed;
    private double _redrawElapsed;
    private bool _forceMapRedraw = true;
    private string _status = "选择单位并点击“部署单位”，或先创建示例战场。";

    public override void _Ready()
    {
        // Accept diagnostic flags with or without Godot's '--' separator so a mistyped
        // headless test cannot silently start an endless invisible game instance.
        var userArguments = OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()).ToArray();
        if (userArguments.Contains("--performance-self-test", StringComparer.OrdinalIgnoreCase))
        {
            GetTree().Quit(EngineSelfTest.RunPerformanceSelfTest());
            return;
        }
        if (userArguments.Contains("--direct-flight-performance-self-test", StringComparer.OrdinalIgnoreCase))
        {
            GetTree().Quit(EngineSelfTest.RunDirectFlightPerformanceSelfTest());
            return;
        }
        if (userArguments.Contains("--long-direct-flight-input-replay-self-test", StringComparer.OrdinalIgnoreCase))
        {
            GetTree().Quit(EngineSelfTest.RunLongDirectFlightInputReplaySelfTest());
            return;
        }
        if (userArguments.Contains("--self-test", StringComparer.OrdinalIgnoreCase))
        {
            GetTree().Quit(EngineSelfTest.Run());
            return;
        }
        var runUiSelfTest = userArguments.Contains("--ui-self-test", StringComparer.OrdinalIgnoreCase);

        _world.LogAdded += AddLog;
        _lastViewportSize = GetViewportRect().Size;
        BuildInterface();
        ConstrainMapView();
        RebuildCatalog();
        UpdateUi();
        AddLog("Godot 引擎战略地图已就绪。白底地图以褐色等高线显示高程，树林为奶白、水面为蓝色；滚轮缩放，WASD 移动视角。名称只在悬停时显示。");
        if (runUiSelfTest)
        {
            RunRadarConsoleUiSelfTest();
            return;
        }
        QueueRedraw();
        GD.Print("GAME READY: native interface and catalogue initialized.");
    }

    public override void _ExitTree()
    {
        _world.LogAdded -= AddLog;
    }

    public override void _Process(double delta)
    {
        if (_interface is null)
        {
            return;
        }

        if (_world.IsPaused == false)
        {
            // 不追赶卡顿期间积累的整段时间：高倍速/大量单位时，追赶会让下一帧更慢，
            // 形成“CPU 未满但窗口无响应”的主线程死亡螺旋。每帧最多处理 50 ms 现实时间。
            _world.Update(Math.Min(delta, .05) * _simulationRate);
        }

        var viewChanged = PanCamera(delta);
        var viewport = GetViewportRect().Size;
        if (viewport != _lastViewportSize)
        {
            _lastViewportSize = viewport;
            LayoutInterface();
            ConstrainMapView();
            _forceMapRedraw = true;
        }

        _uiRefreshElapsed += delta;
        var uiInterval = _world.IsPaused ? .35 : .15;
        if (_uiRefreshElapsed >= uiInterval)
        {
            _uiRefreshElapsed = 0;
            UpdateUi();
        }
        RequestMapRedraw(delta, viewChanged);
    }

    public override void _Input(InputEvent @event)
    {
        if (_radarPanel is null || !_radarPanel.Visible || @event is not InputEventKey key || !key.Pressed || key.Echo || key.Keycode != Key.Escape)
        {
            return;
        }

        CloseRadarConsole();
        GetViewport().SetInputAsHandled();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouse && mouse.Pressed)
        {
            if (mouse.ButtonIndex == MouseButton.WheelUp && VisibleBattlefieldRect().HasPoint(mouse.Position))
            {
                _zoom = Math.Clamp(_zoom * 1.14f, MinimumZoom, 4.5f);
                ConstrainMapView();
                _forceMapRedraw = true;
                GetViewport().SetInputAsHandled();
                return;
            }

            if (mouse.ButtonIndex == MouseButton.WheelDown && VisibleBattlefieldRect().HasPoint(mouse.Position))
            {
                _zoom = Math.Clamp(_zoom / 1.14f, MinimumZoom, 4.5f);
                ConstrainMapView();
                _forceMapRedraw = true;
                GetViewport().SetInputAsHandled();
                return;
            }

            if (mouse.ButtonIndex == MouseButton.Left && VisibleBattlefieldRect().HasPoint(mouse.Position))
            {
                HandleMapClick(mouse.Position);
                _forceMapRedraw = true;
                GetViewport().SetInputAsHandled();
            }
        }
    }

    public override void _Draw()
    {
        if (_interface is null)
        {
            return;
        }

        var mapViewport = MapRect();
        var battlefield = VisibleBattlefieldRect();
        DrawRect(mapViewport, OutsideMapColor);
        DrawRect(battlefield, MapColor);
        DrawBattlefieldEnvironment(mapViewport);
        DrawMapGrid(mapViewport);

        foreach (var projectile in _world.Projectiles.Where(_world.IsProjectileVisibleToPlayer))
        {
            DrawProjectile(projectile);
        }

        Unit? hovered = UnitAtScreen(GetViewport().GetMousePosition());
        foreach (var unit in _world.Units.Where(_world.IsUnitVisibleToPlayer))
        {
            var presentation = _world.GetPlayerUnitContact(unit);
            if (presentation.HasValue)
            {
                DrawNatoUnit(unit, presentation.Value, unit.Id == _selectedUnitId, unit.Id == hovered?.Id);
            }
        }

        if (_ballisticLaunchPoint is Vector2 launchPoint)
        {
            var point = WorldToScreen(launchPoint);
            DrawCircle(point, 9, AccentColor, false, 2);
            DrawLine(point + new Vector2(-14, 0), point + new Vector2(14, 0), AccentColor, 2);
            DrawLine(point + new Vector2(0, -14), point + new Vector2(0, 14), AccentColor, 2);
        }

        // 所有地形、航迹和单位先绘制，再以战场外遮罩裁掉；这样缩放或贴边浏览时
        // 不会将地图外的空白区域误当成可部署、可交战的战场。
        DrawOutsideBattlefieldMask(mapViewport, battlefield);
        DrawRect(BattlefieldScreenRect(), MapBorderColor, false, 2.5f);

        if (hovered is not null)
        {
            DrawHoverTooltip(hovered, _world.GetPlayerUnitContact(hovered));
        }
    }

    private void BuildInterface()
    {
        _interface = new CanvasLayer { Layer = 2 };
        AddChild(_interface);

        _toolbarPanel = CreatePanel();
        var toolbar = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _toolbarPanel.AddChild(toolbar);
        _headline = new Label
        {
            Text = "战略防空沙盒 · Godot 引擎版",
            CustomMinimumSize = new Vector2(245, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        toolbar.AddChild(_headline);
        _simulationToggleButton = AddButton(toolbar, "开始 / 暂停", ToggleSimulation, "自由对抗部署阶段开始对抗；其他时候暂停或继续模拟。");
        AddButton(toolbar, "示例战场", CreateDemoBattlefield, "生成包含机场、雷达、反导和预置弹道导弹的示例。" );
        _radarToolbarButton = AddButton(toolbar, "雷达控制 / 关闭", ToggleRadarConsole, "打开选中防空系统的雷达屏；雷达屏已打开时直接关闭。" );
        AddButton(toolbar, "保存", SaveGame, "保存到所选本地槽位。" );
        AddButton(toolbar, "加载", LoadGame, "加载所选本地槽位。" );
        AddButton(toolbar, "地图尺寸", CycleMapSize, "循环 1000×700、1600×1120、2500×1750 km 战场。" );
        AddButton(toolbar, "取消操作", CancelMapAction, "返回查看/选择模式。" );

        _modePicker = new OptionButton { CustomMinimumSize = new Vector2(104, 0), TooltipText = "开始前选择沙盒或自由对抗。" };
        _modePicker.AddItem("沙盒");
        _modePicker.AddItem("自由对抗");
        _modePicker.ItemSelected += OnModeSelected;
        toolbar.AddChild(_modePicker);

        _speedPicker = new OptionButton { CustomMinimumSize = new Vector2(86, 0), TooltipText = "模拟时间倍率：1×、2×或5×。" };
        _speedPicker.AddItem("1×", 1);
        _speedPicker.AddItem("2×", 2);
        _speedPicker.AddItem("5×", 5);
        _speedPicker.Select(0);
        _speedPicker.ItemSelected += OnSimulationSpeedSelected;
        toolbar.AddChild(_speedPicker);

        _saveSlotPicker = new OptionButton { CustomMinimumSize = new Vector2(72, 0), TooltipText = "保存槽位。" };
        _saveSlotPicker.AddItem("槽位 1", 1);
        _saveSlotPicker.AddItem("槽位 2", 2);
        _saveSlotPicker.AddItem("槽位 3", 3);
        toolbar.AddChild(_saveSlotPicker);

        _catalogPanel = CreatePanel();
        var catalogScroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _catalogPanel.AddChild(catalogScroll);
        var catalog = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(235, 900) };
        catalogScroll.AddChild(catalog);
        catalog.AddChild(SectionTitle("部署与阵营"));
        _factionPicker = new OptionButton { TooltipText = "部署方；自由对抗开始时也成为指挥阵营。" };
        _factionPicker.AddItem("蓝方 / 防守方");
        _factionPicker.AddItem("红方 / 进攻方");
        _factionPicker.ItemSelected += index => _deploymentFaction = index == 0 ? Faction.Defender : Faction.Attacker;
        catalog.AddChild(_factionPicker);

        catalog.AddChild(SectionTitle("单位目录"));
        _unitKindFilterPicker = new OptionButton { TooltipText = "按单位类别筛选可部署单位；弹道导弹保持在下方独立目录。" };
        _unitKindFilterPicker.AddItem("全部单位类型", -1);
        foreach (var kind in Enum.GetValues<UnitKind>().Where(kind => kind != UnitKind.MrbmLauncher))
        {
            _unitKindFilterPicker.AddItem(DataCatalog.DisplayKind(kind), (int)kind);
        }
        _unitKindFilterPicker.Select(0);
        catalog.AddChild(_unitKindFilterPicker);
        _catalogList = new ItemList
        {
            CustomMinimumSize = new Vector2(0, 190),
            TooltipText = "选择单位后点击“部署单位”，再点击战略地图。"
        };
        _catalogList.ItemSelected += SelectCatalogUnit;
        catalog.AddChild(_catalogList);
        _unitKindFilterPicker.ItemSelected += SelectUnitKindFilter;
        AddButton(catalog, "部署单位 → 地图", BeginUnitPlacement, "进入持续部署模式；地图左键放置所选单位。" );

        catalog.AddChild(SectionTitle("直接部署弹道导弹"));
        _ballisticPicker = new OptionButton { TooltipText = "选择导弹后：先点发射位置，再点敌方地面目标；开战时直接发射。" };
        _ballisticPicker.ItemSelected += SelectBallisticMissile;
        catalog.AddChild(_ballisticPicker);
        AddButton(catalog, "部署弹道导弹 → 点位置与目标", BeginBallisticPlacement, "不放置发射车；按位置、目标两步预置导弹。" );

        catalog.AddChild(SectionTitle("战场环境"));
        _mapPresetPicker = new OptionButton { TooltipText = "小/中/大型预设会调整地图并布设可继续编辑的高地、树林、水面与局部天气。" };
        _mapPresetPicker.ItemSelected += index =>
        {
            if (index >= 0 && index < _battlefieldPresets.Count)
            {
                _status = $"已选择战场预设：{_battlefieldPresets[(int)index].Name}。";
            }
        };
        catalog.AddChild(_mapPresetPicker);
        AddButton(catalog, "应用预设地图", ApplySelectedBattlefieldPreset, "不删除已部署单位；坐标会在新地图边界内安全钳制。" );

        catalog.AddChild(new Label { Text = "地形：类型 / 半径 km / 高程 km / 树林密度（高程以等高线显示）", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        _terrainPicker = new OptionButton { TooltipText = "高地会遮挡直视雷达和制导线；地图以等高线显示高程，树林为奶白、水面为蓝色；树林/水面增加低空杂波与遮蔽。" };
        _terrainPicker.AddItem("开阔地 / 高程区", (int)TerrainSurface.Plain);
        _terrainPicker.AddItem("树林", (int)TerrainSurface.Forest);
        _terrainPicker.AddItem("水面", (int)TerrainSurface.Water);
        _terrainPicker.AddItem("高地", (int)TerrainSurface.Highland);
        catalog.AddChild(_terrainPicker);
        _terrainRadius = new SpinBox { MinValue = 5, MaxValue = 1200, Step = 5, Value = 80, TooltipText = "地形圆形区域半径（km）。" };
        catalog.AddChild(_terrainRadius);
        _terrainElevation = new SpinBox { MinValue = 0, MaxValue = 3.5, Step = .05, Value = .45, TooltipText = "地形高度（km）。水面自动固定为 0。" };
        catalog.AddChild(_terrainElevation);
        _forestDensity = new SpinBox { MinValue = .05, MaxValue = 1, Step = .05, Value = .75, TooltipText = "树林密度；仅树林地形使用。" };
        catalog.AddChild(_forestDensity);
        AddButton(catalog, "布设地形 → 地图", BeginTerrainPlacement, "持续布设所选地形；在地图点击中心位置。" );

        catalog.AddChild(new Label { Text = "局部天气：类型 / 半径 km / 强度", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        _weatherPicker = new OptionButton { TooltipText = "天气沿传感器/导弹路径平均计算，影响雷达、RWR 与命中率。" };
        _weatherPicker.AddItem("降雨", (int)WeatherType.Rain);
        _weatherPicker.AddItem("强降雨", (int)WeatherType.HeavyRain);
        _weatherPicker.AddItem("浓雾", (int)WeatherType.Fog);
        _weatherPicker.AddItem("雷暴", (int)WeatherType.Storm);
        _weatherPicker.AddItem("降雪", (int)WeatherType.Snow);
        catalog.AddChild(_weatherPicker);
        _weatherRadius = new SpinBox { MinValue = 5, MaxValue = 1200, Step = 5, Value = 100, TooltipText = "局部天气圆形区域半径（km）。" };
        catalog.AddChild(_weatherRadius);
        _weatherIntensity = new SpinBox { MinValue = .1, MaxValue = 1, Step = .05, Value = .65, TooltipText = "局部天气强度。" };
        catalog.AddChild(_weatherIntensity);
        AddButton(catalog, "布设局部天气 → 地图", BeginWeatherPlacement, "持续布设所选天气；在地图点击中心位置。" );
        AddButton(catalog, "清空地形 / 天气", ClearEnvironment, "仅清除环境区，不删除单位或弹道导弹部署。" );

        _instruction = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Modulate = new Color(.85f, .9f, .92f),
            CustomMinimumSize = new Vector2(0, 70)
        };
        catalog.AddChild(_instruction);

        _detailPanel = CreatePanel();
        var detailContainer = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _detailPanel.AddChild(detailContainer);
        detailContainer.AddChild(SectionTitle("单位控制"));
        _detail = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 250)
        };
        detailContainer.AddChild(_detail);
        AddButton(detailContainer, "自动 / 手动", ToggleSelectedAutomation, "切换选中单位的自动火控。" );
        AddButton(detailContainer, "指定攻击目标 → 地图", BeginManualAttack, "选择本单位后，再点击地图上的敌方目标。" );
        AddButton(detailContainer, "删除选中单位", RemoveSelectedUnit, "部署阶段移除选中单位。" );

        _loadoutSection = new VBoxContainer { Visible = false };
        _loadoutSection.AddChild(SectionTitle("编辑飞机/直升机挂载"));
        _loadoutWeaponPicker = new OptionButton();
        _loadoutSection.AddChild(_loadoutWeaponPicker);
        _loadoutCount = new SpinBox { MinValue = 0, MaxValue = 1200, Step = 1, Value = 1 };
        _loadoutSection.AddChild(_loadoutCount);
        AddButton(_loadoutSection, "应用所选武器数量", ApplyLoadoutEntry, "对所选飞机/直升机修改该武器挂载数量。" );
        detailContainer.AddChild(_loadoutSection);

        detailContainer.AddChild(SectionTitle("事件记录"));
        _eventLog = new TextEdit
        {
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = new Vector2(0, 160),
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        detailContainer.AddChild(_eventLog);

        _radarPanel = CreatePanel();
        _radarPanel.Visible = false;
        var radar = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _radarPanel.AddChild(radar);
        var radarHeader = new HBoxContainer { CustomMinimumSize = new Vector2(0, 30) };
        _radarTitle = SectionTitle("雷达屏控制");
        _radarTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        radarHeader.AddChild(_radarTitle);
        _radarCloseButton = new Button
        {
            Text = "×",
            CustomMinimumSize = new Vector2(36, 0),
            TooltipText = "关闭雷达控制界面（Esc 也可关闭）。"
        };
        _radarCloseButton.Pressed += CloseRadarConsole;
        radarHeader.AddChild(_radarCloseButton);
        radar.AddChild(radarHeader);
        var radarHint = new Label
        {
            Text = "PPI 圆形雷达屏按波束转动周期显示旋转扫描；本机回波采用 3 条直达束与 2 条近地反射候选束抽样地形。光点随仿真航迹刷新并保留余辉；单击光点或列表选择航迹。",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 42)
        };
        radar.AddChild(radarHint);
        _radarPpi = new RadarPpiDisplay
        {
            CustomMinimumSize = new Vector2(0, 250),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        _radarPpi.ContactSelected += SelectRadarPpiContact;
        radar.AddChild(_radarPpi);
        _radarPpiInfo = new Label
        {
            Text = "PPI 待机：北向上，四道距离环。",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 26)
        };
        radar.AddChild(_radarPpiInfo);
        _radarContactList = new ItemList { CustomMinimumSize = new Vector2(0, 130), SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _radarContactList.ItemSelected += SelectRadarContact;
        radar.AddChild(_radarContactList);
        AddButton(radar, "发射 / 拦截所选航迹", FireRadarContact, "按照航迹类型下达手动发射或反导拦截命令。" );
        _radarBottomCloseButton = AddButton(radar, "关闭雷达屏", CloseRadarConsole, "关闭雷达控制界面。Esc、右上角 × 和顶部“雷达控制 / 关闭”也可关闭。" );

        LayoutInterface();
    }

    private PanelContainer CreatePanel()
    {
        var panel = new PanelContainer();
        var style = new StyleBoxFlat
        {
            BgColor = PanelColor,
            BorderColor = new Color(.2f, .45f, .5f, .8f),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 5,
            CornerRadiusTopRight = 5,
            CornerRadiusBottomLeft = 5,
            CornerRadiusBottomRight = 5,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 8,
            ContentMarginBottom = 8
        };
        panel.AddThemeStyleboxOverride("panel", style);
        _interface.AddChild(panel);
        return panel;
    }

    private static Label SectionTitle(string text)
    {
        var label = new Label
        {
            Text = text,
            Modulate = AccentColor,
            CustomMinimumSize = new Vector2(0, 24)
        };
        label.AddThemeFontSizeOverride("font_size", 16);
        return label;
    }

    private static Button AddButton(Container parent, string text, Action action, string tooltip)
    {
        var button = new Button { Text = text, TooltipText = tooltip };
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }

    private void LayoutInterface()
    {
        var size = GetViewportRect().Size;
        _toolbarPanel.Position = new Vector2(12, 10);
        _toolbarPanel.Size = new Vector2(Math.Max(700, size.X - 24), 46);
        _catalogPanel.Position = new Vector2(12, 68);
        _catalogPanel.Size = new Vector2(265, Math.Max(500, size.Y - 82));
        _detailPanel.Position = new Vector2(Math.Max(1110, size.X - 310), 68);
        _detailPanel.Size = new Vector2(298, Math.Max(500, size.Y - 82));
        var radarWidth = Math.Min(640, Math.Max(440, size.X - 340));
        var radarHeight = Math.Min(760, Math.Max(570, size.Y - 92));
        _radarPanel.Position = new Vector2(Math.Max(290, (size.X - radarWidth) * .5f), Math.Max(68, (size.Y - radarHeight) * .5f));
        _radarPanel.Size = new Vector2(radarWidth, radarHeight);
    }

    private Rect2 MapRect()
    {
        var size = GetViewportRect().Size;
        return new Rect2(290, 68, Math.Max(380, size.X - 620), Math.Max(300, size.Y - 88));
    }

    private float MinimumZoom => 1f;

    private Rect2 BattlefieldScreenRect()
    {
        var first = WorldToScreen(Vector2.Zero);
        var second = WorldToScreen(new Vector2((float)_world.MapWidthKm, (float)_world.MapHeightKm));
        return new Rect2(first, second - first).Abs();
    }

    private Rect2 VisibleBattlefieldRect()
    {
        return BattlefieldScreenRect().Intersection(MapRect());
    }

    private void ConstrainMapView()
    {
        _zoom = Math.Clamp(_zoom, MinimumZoom, 4.5f);
        var halfVisibleWorld = MapRect().Size / (2f * WorldScale);
        _viewCenter.X = ClampViewAxis(_viewCenter.X, (float)_world.MapWidthKm, halfVisibleWorld.X);
        _viewCenter.Y = ClampViewAxis(_viewCenter.Y, (float)_world.MapHeightKm, halfVisibleWorld.Y);
    }

    private static float ClampViewAxis(float value, float worldSize, float halfVisibleWorld)
    {
        // 当完整边界已经落入视窗时，固定在中心；否则只允许移动到刚好贴边。
        if (halfVisibleWorld >= worldSize / 2f)
        {
            return worldSize / 2f;
        }

        return Math.Clamp(value, halfVisibleWorld, worldSize - halfVisibleWorld);
    }

    private void DrawOutsideBattlefieldMask(Rect2 viewport, Rect2 battlefield)
    {
        if (battlefield.Position.X > viewport.Position.X)
        {
            DrawRect(new Rect2(viewport.Position, new Vector2(battlefield.Position.X - viewport.Position.X, viewport.Size.Y)), OutsideMapColor);
        }
        if (battlefield.End.X < viewport.End.X)
        {
            DrawRect(new Rect2(new Vector2(battlefield.End.X, viewport.Position.Y), new Vector2(viewport.End.X - battlefield.End.X, viewport.Size.Y)), OutsideMapColor);
        }
        if (battlefield.Position.Y > viewport.Position.Y)
        {
            DrawRect(new Rect2(viewport.Position, new Vector2(viewport.Size.X, battlefield.Position.Y - viewport.Position.Y)), OutsideMapColor);
        }
        if (battlefield.End.Y < viewport.End.Y)
        {
            DrawRect(new Rect2(new Vector2(viewport.Position.X, battlefield.End.Y), new Vector2(viewport.Size.X, viewport.End.Y - battlefield.End.Y)), OutsideMapColor);
        }
    }

    private void RebuildCatalog()
    {
        _battlefieldPresets.Clear();
        _mapPresetPicker.Clear();
        foreach (var preset in DataCatalog.BattlefieldPresets)
        {
            _battlefieldPresets.Add(preset);
            _mapPresetPicker.AddItem($"{preset.Name} · {preset.WidthKm:0}×{preset.HeightKm:0}");
        }
        if (_battlefieldPresets.Count > 0)
        {
            _mapPresetPicker.Select(0);
        }

        RebuildUnitCatalog();

        _ballisticDefinitions.Clear();
        _ballisticPicker.Clear();
        foreach (var missile in DataCatalog.BallisticMissiles.OrderBy(missile => missile.RangeKm))
        {
            _ballisticDefinitions.Add(missile);
            _ballisticPicker.AddItem($"{missile.Name} · {missile.RangeKm:0} km");
        }
        if (_ballisticDefinitions.Count > 0)
        {
            _ballisticPicker.Select(0);
            _ballisticToPlace = _ballisticDefinitions[0];
        }
    }

    private void SelectUnitKindFilter(long _)
    {
        RebuildUnitCatalog();
        var filterName = _unitKindFilterPicker.Selected >= 0
            ? _unitKindFilterPicker.GetItemText(_unitKindFilterPicker.Selected)
            : "全部单位类型";
        _status = $"单位目录已筛选为“{filterName}”（{_catalogDefinitions.Count} 个型号）。";
    }

    private void RebuildUnitCatalog()
    {
        var previousId = _unitToPlace?.Id;
        UnitKind? selectedKind = null;
        if (_unitKindFilterPicker.Selected >= 0)
        {
            var selectedId = _unitKindFilterPicker.GetItemId(_unitKindFilterPicker.Selected);
            if (Enum.IsDefined(typeof(UnitKind), selectedId))
            {
                selectedKind = (UnitKind)selectedId;
            }
        }

        _catalogDefinitions.Clear();
        _catalogDefinitions.AddRange(DataCatalog.GetDeployableUnits(selectedKind));
        _catalogList.Clear();
        foreach (var definition in _catalogDefinitions)
        {
            _catalogList.AddItem($"{DataCatalog.DisplayKind(definition.Kind)} · {definition.Name}");
        }

        var selectedIndex = _catalogDefinitions.FindIndex(definition => definition.Id == previousId);
        if (selectedIndex < 0 && _catalogDefinitions.Count > 0)
        {
            selectedIndex = 0;
        }

        if (selectedIndex >= 0)
        {
            _catalogList.Select(selectedIndex);
            _unitToPlace = _catalogDefinitions[selectedIndex];
        }
        else
        {
            _unitToPlace = null;
        }
    }

    private void SelectCatalogUnit(long index)
    {
        if (index >= 0 && index < _catalogDefinitions.Count)
        {
            _unitToPlace = _catalogDefinitions[(int)index];
            _status = $"已选择 {_unitToPlace.Name}。点击“部署单位”后在地图放置。";
        }
    }

    private void SelectBallisticMissile(long index)
    {
        if (index >= 0 && index < _ballisticDefinitions.Count)
        {
            _ballisticToPlace = _ballisticDefinitions[(int)index];
            _status = $"已选择 {_ballisticToPlace.Name}。部署时先点发射位置，再点敌方地面目标。";
        }
    }

    private void BeginUnitPlacement()
    {
        if (_unitToPlace is null)
        {
            return;
        }
        _action = MapAction.PlaceUnit;
        _ballisticLaunchPoint = null;
        _status = $"部署模式：{_deploymentFaction switch { Faction.Defender => "蓝方", _ => "红方" }} {_unitToPlace.Name}。点击地图放置；可连续部署。";
    }

    private void BeginBallisticPlacement()
    {
        if (_ballisticToPlace is null)
        {
            return;
        }
        _action = MapAction.PlaceBallistic;
        _ballisticLaunchPoint = null;
        _status = $"弹道导弹部署：{_ballisticToPlace.Name}。先点击发射位置，再点击敌方地面目标；开战即发射。";
    }

    private void BeginTerrainPlacement()
    {
        if (!_world.CanEditEnvironment)
        {
            _status = "自由对抗已经开战，不能再修改地形。";
            return;
        }
        _action = MapAction.PlaceTerrain;
        _ballisticLaunchPoint = null;
        _status = $"地形部署：{SelectedTerrainSurface}，半径 {_terrainRadius.Value:0} km；点击地图放置，可连续布设。";
    }

    private void BeginWeatherPlacement()
    {
        if (!_world.CanEditEnvironment)
        {
            _status = "自由对抗已经开战，不能再修改天气。";
            return;
        }
        _action = MapAction.PlaceWeather;
        _ballisticLaunchPoint = null;
        _status = $"局部天气部署：{SimulationWorld.DescribeWeather(SelectedWeatherType)}，强度 {_weatherIntensity.Value:P0}；点击地图放置，可连续布设。";
    }

    private TerrainSurface SelectedTerrainSurface => (TerrainSurface)_terrainPicker.GetItemId(_terrainPicker.Selected);
    private WeatherType SelectedWeatherType => (WeatherType)_weatherPicker.GetItemId(_weatherPicker.Selected);

    private void ApplySelectedBattlefieldPreset()
    {
        if (_mapPresetPicker.Selected < 0 || _mapPresetPicker.Selected >= _battlefieldPresets.Count)
        {
            _status = "请选择有效的战场预设。";
            return;
        }
        var preset = _battlefieldPresets[_mapPresetPicker.Selected];
        if (_world.ApplyBattlefieldPreset(preset, out var reason))
        {
            _viewCenter = new Vector2((float)_world.MapWidthKm / 2, (float)_world.MapHeightKm / 2);
            _zoom = MinimumZoom;
            ConstrainMapView();
            _status = $"已应用 {preset.Name}：{preset.Notes}";
        }
        else
        {
            _status = reason;
        }
    }

    private void ClearEnvironment()
    {
        _status = _world.ClearEnvironment(out var reason) ? "地形与局部天气已清空。" : reason;
    }

    private void BeginManualAttack()
    {
        var source = SelectedUnit;
        if (source is null)
        {
            _status = "请先在地图选中一个己方可攻击单位。";
            return;
        }
        if (_world.UsesFogOfWar && source.Faction != _world.PlayerFaction)
        {
            _status = "自由对抗中只能向指挥阵营所属单位下达攻击命令。";
            return;
        }
        if (source.IsAirUnit && source.AirMission != AirMissionState.Combat)
        {
            _status = "该飞机正在返场、补给或维修，不能指定攻击。";
            return;
        }
        _attackSourceId = source.Id;
        _action = MapAction.AssignAttack;
        _status = $"手动攻击：请点击 {source.Label} 的敌方目标。";
    }

    private void CancelMapAction()
    {
        _action = MapAction.Inspect;
        _ballisticLaunchPoint = null;
        _attackSourceId = null;
        _status = "查看/选择模式。";
    }

    private void HandleMapClick(Vector2 screenPosition)
    {
        if (!VisibleBattlefieldRect().HasPoint(screenPosition))
        {
            return;
        }

        var worldPosition = ScreenToWorld(screenPosition);
        var target = UnitAtScreen(screenPosition);
        switch (_action)
        {
            case MapAction.PlaceUnit:
                if (_unitToPlace is not null)
                {
                    var unit = _world.Deploy(_unitToPlace, _deploymentFaction, worldPosition.X, worldPosition.Y, out var reason);
                    _status = unit is null ? reason : $"已部署 {unit.Label}。";
                    if (unit is not null)
                    {
                        SelectUnit(unit);
                    }
                }
                break;
            case MapAction.PlaceBallistic:
                HandleBallisticMapClick(worldPosition, target);
                break;
            case MapAction.AssignAttack:
                HandleAttackMapClick(target);
                break;
            case MapAction.PlaceTerrain:
                if (_world.AddTerrainZone(SelectedTerrainSurface, worldPosition.X, worldPosition.Y, _terrainRadius.Value, _terrainElevation.Value, _forestDensity.Value, out var terrainReason))
                {
                    _status = $"已布设 {SelectedTerrainSurface}：中心 {worldPosition.X:0}, {worldPosition.Y:0}。";
                }
                else
                {
                    _status = terrainReason;
                }
                break;
            case MapAction.PlaceWeather:
                if (_world.AddWeatherZone(SelectedWeatherType, worldPosition.X, worldPosition.Y, _weatherRadius.Value, _weatherIntensity.Value, out var weatherReason))
                {
                    _status = $"已布设 {SimulationWorld.DescribeWeather(SelectedWeatherType)}：中心 {worldPosition.X:0}, {worldPosition.Y:0}。";
                }
                else
                {
                    _status = weatherReason;
                }
                break;
            default:
                if (target is not null && _world.UsesFogOfWar && target.Faction != _world.PlayerFaction)
                {
                    var contact = _world.GetPlayerUnitContact(target);
                    _status = !contact.HasValue
                        ? "该位置没有可用航迹。"
                        : $"已选中 {contact.Value.Label}；选择己方单位后可下达攻击命令。";
                    SelectUnit(null);
                }
                else
                {
                    SelectUnit(target);
                }
                break;
        }
    }

    private void HandleBallisticMapClick(Vector2 worldPosition, Unit? target)
    {
        if (_ballisticToPlace is null)
        {
            return;
        }
        if (_ballisticLaunchPoint is null)
        {
            _ballisticLaunchPoint = worldPosition;
            _status = "发射位置已记录；请点击一个敌方地面单位作为目标。";
            return;
        }
        if (target is null || target.Faction == _deploymentFaction || !target.IsGroundUnit)
        {
            _status = "弹道导弹目标必须是可见的敌方地面单位。";
            return;
        }

        var launch = _ballisticLaunchPoint.Value;
        if (_world.QueueBallisticLaunch(_ballisticToPlace, _deploymentFaction, launch.X, launch.Y, target, out var reason))
        {
            _status = $"已预置 {_ballisticToPlace.Name} → {target.Label}；开始后直接发射。";
            _ballisticLaunchPoint = null;
        }
        else
        {
            _status = reason;
        }
    }

    private void HandleAttackMapClick(Unit? target)
    {
        var source = _attackSourceId is int sourceId ? _world.GetUnit(sourceId) : null;
        if (source is null || target is null)
        {
            _status = "攻击命令需要仍存活的发射单位与敌方目标。";
            return;
        }
        if (_world.UsesFogOfWar && source.Faction != _world.PlayerFaction)
        {
            _status = "自由对抗中只能控制指挥阵营所属单位。";
            return;
        }
        var presentation = _world.GetPlayerUnitContact(target);
        if (_world.UsesFogOfWar && target.Faction != _world.PlayerFaction && presentation is null)
        {
            _status = "目标航迹尚未被传感器网络发现。";
            return;
        }
        if (_world.SetManualTarget(source, target, out var reason))
        {
            _status = $"已命令 {source.Label} 攻击 {presentation?.Label ?? target.Label}。";
            CancelMapAction();
        }
        else
        {
            _status = reason;
        }
    }

    private void ToggleSimulation()
    {
        if (_world.Mode == GameMode.FreeBattle && !_world.BattleStarted)
        {
            _world.PlayerFaction = _deploymentFaction;
            if (!_world.StartFreeBattle(out var reason))
            {
                _status = reason;
                return;
            }
            _status = "自由对抗已开战：部署锁定，预置导弹已直接发射。";
            UpdateUi();
            _forceMapRedraw = true;
            return;
        }
        _world.IsPaused = !_world.IsPaused;
        _status = _world.IsPaused ? "模拟已暂停。" : $"模拟以 {_simulationRate:0}× 运行中。";
        UpdateUi();
        _forceMapRedraw = true;
    }

    private void OnSimulationSpeedSelected(long index)
    {
        _simulationRate = _speedPicker.GetItemId((int)index);
        _status = _world.IsPaused
            ? $"已选择 {_simulationRate:0}×；继续模拟后生效。"
            : $"模拟速度已设为 {_simulationRate:0}×。";
        UpdateUi();
    }

    private void OnModeSelected(long index)
    {
        if (_world.BattleStarted)
        {
            _status = "自由对抗开始后不能切换模式。";
            _modePicker.Select(_world.Mode == GameMode.Sandbox ? 0 : 1);
            return;
        }
        _world.Mode = index == 0 ? GameMode.Sandbox : GameMode.FreeBattle;
        _world.IsPaused = true;
        _status = _world.Mode == GameMode.Sandbox ? "已切换到沙盒模式。" : "已切换到自由对抗部署阶段。";
    }

    private void ToggleSelectedAutomation()
    {
        var unit = SelectedUnit;
        if (unit is null)
        {
            _status = "请先选择单位。";
            return;
        }
        _world.SetAutomatic(unit, !unit.AutoControl);
        _status = $"{unit.Label} 已切换为{(unit.AutoControl ? "自动" : "手动")}控制。";
    }

    private void RemoveSelectedUnit()
    {
        var unit = SelectedUnit;
        if (unit is null)
        {
            return;
        }
        if (_world.RemoveUnit(unit, out var reason))
        {
            _status = $"已移除 {unit.Label}。";
            SelectUnit(null);
        }
        else
        {
            _status = reason;
        }
    }

    private void ToggleRadarConsole()
    {
        if (_radarPanel.Visible)
        {
            CloseRadarConsole();
            return;
        }

        OpenRadarConsole();
    }

    private void OpenRadarConsole()
    {
        var controller = SelectedUnit;
        if (controller is null || !_world.CanUseRadarConsole(controller) || (_world.UsesFogOfWar && controller.Faction != _world.PlayerFaction))
        {
            _status = "请选择带地空导弹或防空炮的己方地面防空系统。";
            return;
        }
        _radarControllerId = controller.Id;
        _radarPanel.Visible = true;
        RefreshRadarContacts();
        _status = $"已打开 {controller.Label} 的雷达屏控制。";
    }

    private void CloseRadarConsole()
    {
        _radarPanel.Visible = false;
        _radarControllerId = null;
        _radarContacts.Clear();
        _radarContactList.Clear();
        _radarPpi.ClearPresentation();
        _radarPpiInfo.Text = "PPI 已关闭。";
        _status = "已关闭雷达屏控制。";
    }

    private void RunRadarConsoleUiSelfTest()
    {
        try
        {
            ValidateMapBoundaryUi();
            _speedPicker.Select(2);
            OnSimulationSpeedSelected(2);
            if (Math.Abs(_simulationRate - 5) > .001)
            {
                throw new InvalidOperationException("速度选择器应提供并应用 5×。" );
            }
            _simulationToggleButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (_world.IsPaused || _simulationToggleButton.Text != "暂停模拟")
            {
                throw new InvalidOperationException("继续按钮应恢复模拟并切换为暂停按钮。" );
            }
            _simulationToggleButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (!_world.IsPaused || _simulationToggleButton.Text != "继续模拟")
            {
                throw new InvalidOperationException("暂停按钮应冻结模拟并切换为继续按钮。" );
            }
            var pausedElapsed = _world.ElapsedSimulationSeconds;
            _world.Update(17.5);
            if (Math.Abs(_world.ElapsedSimulationSeconds - pausedElapsed) > 1e-9)
            {
                throw new InvalidOperationException("暂停期间 SimulationWorld.Update 不得推进模拟时间或生命周期计时器。" );
            }
            var controller = _world.Deploy(DataCatalog.GetUnit("patriot_mpq65"), Faction.Defender, 500, 350, out var reason);
            if (controller is null)
            {
                throw new InvalidOperationException($"无法部署雷达控制自测单位：{reason}");
            }
            var target = _world.Deploy(DataCatalog.GetUnit("f16c"), Faction.Attacker, 540, 350, out reason);
            if (target is null)
            {
                throw new InvalidOperationException($"无法部署 PPI 航迹自测目标：{reason}");
            }
            target.HasEcm = false;
            target.AltitudeKm = 9;
            _world.RefreshSensorTracksNow();

            SelectUnit(controller);
            _radarToolbarButton.EmitSignal(BaseButton.SignalName.Pressed);
            AssertRadarConsoleState(true, "顶部按钮应打开雷达屏。");
            if (_radarPpi.ContactCount == 0 || _radarContactList.ItemCount == 0)
            {
                throw new InvalidOperationException("PPI 应接收至少一条由雷达仿真生成的航迹。");
            }
            if (!_radarPpiInfo.Text.Contains("线束", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("雷达屏应说明本机采用少量直达/反射线束进行回波采样。");
            }
            SelectRadarPpiContact(_radarContacts[0].Key);
            if (_radarPpi.SelectedContactKey != _radarContacts[0].Key || _radarContactList.GetSelectedItems().FirstOrDefault(-1) != 0)
            {
                throw new InvalidOperationException("PPI 光点与航迹列表应保持双向选中同步。");
            }

            // Aircraft radar uses a fixed screen frame: rotating ownship must move the
            // contact around the PPI, not rotate the rings/labels/container.  Check the
            // 0/360-equivalent wrap through the same presentation object used at runtime.
            var aircraftController = _world.Deploy(DataCatalog.GetUnit("e3_sentry"), Faction.Defender, 500, 350, out reason);
            if (aircraftController is null)
            {
                throw new InvalidOperationException($"无法部署机载雷达 PPI 自测单位：{reason}");
            }
            aircraftController.HeadingDegrees = 90;
            _world.RefreshSensorTracksNow();
            var aircraftContacts = _world.GetRadarContacts(aircraftController);
            _radarPpi.Present(aircraftController, _world.GetRadarScanPresentation(aircraftController), aircraftContacts, null);
            if (Math.Abs(_radarPpi.DisplayBearingForSelfTest(90) - 90) > .01)
            {
                throw new InvalidOperationException("机载 PPI 的机首方向没有保持在固定屏幕参考系。");
            }
            aircraftController.HeadingDegrees = 180;
            _radarPpi.Present(aircraftController, _world.GetRadarScanPresentation(aircraftController), aircraftContacts, null);
            if (Math.Abs(_radarPpi.DisplayBearingForSelfTest(90)) > .01)
            {
                throw new InvalidOperationException("机载 PPI 的相对方位转换或 0/360 wrap 错误。");
            }

            // Return to the original ground controller for the lock/close lifecycle checks.
            SelectUnit(controller);
            RefreshRadarContacts();
            var lockedContact = _radarContacts.Single(contact => contact.UnitId == target.Id);
            controller.RadarLockTargetId = target.Id;
            controller.RadarLockStage = RadarLockStage.Locked;
            RefreshRadarContacts();
            if (_radarPpi.LockedContactKey != lockedContact.Key)
            {
                throw new InvalidOperationException("PPI 锁定目标应保存从中心到目标的锁定线状态。");
            }
            controller.RadarLockTargetId = null;
            controller.RadarLockStage = RadarLockStage.Search;
            RefreshRadarContacts();
            if (_radarPpi.LockedContactKey is not null)
            {
                throw new InvalidOperationException("PPI 丢锁后必须立即移除锁定线状态。");
            }

            _radarCloseButton.EmitSignal(BaseButton.SignalName.Pressed);
            AssertRadarConsoleState(false, "右上角 × 应关闭雷达屏并清除控制器状态。");

            _radarToolbarButton.EmitSignal(BaseButton.SignalName.Pressed);
            AssertRadarConsoleState(true, "顶部按钮应能重新打开雷达屏。");

            _radarBottomCloseButton.EmitSignal(BaseButton.SignalName.Pressed);
            AssertRadarConsoleState(false, "底部关闭按钮应关闭雷达屏。");

            _radarToolbarButton.EmitSignal(BaseButton.SignalName.Pressed);
            AssertRadarConsoleState(true, "Esc 测试前雷达屏应已打开。");
            _Input(new InputEventKey { Pressed = true, Keycode = Key.Escape });
            AssertRadarConsoleState(false, "Esc 应关闭雷达屏。");

            const string passed = "UI SELF-TEST PASSED: map view remains inside the battlefield boundary; 1×/2×/5× speed and pause/continue work; PPI radar console renders simulated tracks, synchronizes selection, validates fixed aircraft body-frame bearing/wrap, and closes through toolbar, close button, bottom button, and Esc.";
            GD.Print(passed);
            Console.WriteLine(passed);
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            var failed = "UI SELF-TEST FAILED: " + exception.Message;
            GD.PushError(failed);
            Console.Error.WriteLine(failed);
            GetTree().Quit(1);
        }
    }

    private void ValidateMapBoundaryUi()
    {
        _zoom = .2f;
        _viewCenter = new Vector2(-500, 99999);
        ConstrainMapView();
        if (_zoom < MinimumZoom)
        {
            throw new InvalidOperationException("地图缩放不应小于完整战场视角。" );
        }

        var map = MapRect();
        var fullBattlefield = BattlefieldScreenRect();
        const float tolerance = .2f;
        if (fullBattlefield.Position.X < map.Position.X - tolerance || fullBattlefield.Position.Y < map.Position.Y - tolerance ||
            fullBattlefield.End.X > map.End.X + tolerance || fullBattlefield.End.Y > map.End.Y + tolerance)
        {
            throw new InvalidOperationException("最小缩放时完整战场边界必须位于地图视窗内。" );
        }

        var visible = VisibleBattlefieldRect();
        if (visible.Position.X < map.Position.X - tolerance || visible.Position.Y < map.Position.Y - tolerance ||
            visible.End.X > map.End.X + tolerance || visible.End.Y > map.End.Y + tolerance || visible.Size.X <= 0 || visible.Size.Y <= 0)
        {
            throw new InvalidOperationException("可交互战场区域必须被限制在地图边界内。" );
        }
    }

    private void AssertRadarConsoleState(bool visible, string message)
    {
        if (_radarPanel.Visible != visible || (visible && !_radarPpi.HasPresentation) || (!visible && (_radarControllerId is not null || _radarContacts.Count != 0 || _radarContactList.ItemCount != 0 || _radarPpi.HasPresentation)))
        {
            throw new InvalidOperationException(message);
        }
    }

    private void RefreshRadarContacts()
    {
        if (!_radarPanel.Visible)
        {
            return;
        }
        var controller = _radarControllerId is int id ? _world.GetUnit(id) : null;
        if (controller is null || !_world.CanUseRadarConsole(controller))
        {
            CloseRadarConsole();
            _status = "雷达控制系统已不可用，雷达屏已关闭。";
            return;
        }
        var selectedKey = SelectedRadarContactKey();
        _radarContacts.Clear();
        _radarContacts.AddRange(_world.GetRadarContacts(controller));
        _radarContactList.Clear();
        foreach (var contact in _radarContacts)
        {
            var kind = contact.IsBallistic ? "弹道" : "航迹";
            var detail = contact.Detail switch
            {
                RadarContactDetail.Track => "仅发现",
                RadarContactDetail.Classified => "类别判别",
                _ => "精确识别"
            };
            var source = contact.IsPassiveRwr ? "RWR 被动截获"
                : contact.IsPassiveEsm ? "ESM 被动截获"
                : contact.IsNetworkTrack ? "数据链" : "本机";
            var age = contact.AgeSeconds > .05 ? $" · 刷新前 {contact.AgeSeconds:0.0}s" : " · 刚刷新";
            var signal = contact.IsPassiveRwr ? $" · 信号 {contact.SignalStrength:P0}" : string.Empty;
            var displayDistanceKm = contact.DisplayDistanceKm;
            var distanceText = !contact.HasPreciseRange || !double.IsFinite(displayDistanceKm) || displayDistanceKm <= SimulationWorld.MinimumSimulationDistanceKm
                ? "未知距离"
                : (contact.IsDisplayDistancePredicted ? "≈" : string.Empty) + SimulationWorld.FormatDistance(displayDistanceKm);
            var altitudeText = contact.HasPrecisePosition && double.IsFinite(contact.AltitudeKm)
                ? $"{contact.AltitudeKm:0.0} km"
                : "未知高度";
            _radarContactList.AddItem($"{kind} · {contact.Label} · {detail}\n{distanceText} / 方位 {contact.BearingDegrees:0.0}° / 高 {altitudeText} · {SimulationWorld.DescribeRadarBand(contact.SensorBand)} / {source}{signal}{age}");
        }
        var selectedIndex = selectedKey is null ? -1 : _radarContacts.FindIndex(contact => contact.Key == selectedKey);
        if (selectedIndex >= 0)
        {
            _radarContactList.Select(selectedIndex);
        }
        else
        {
            selectedKey = null;
        }
        var scan = _world.GetRadarScanPresentation(controller);
        _radarPpi.Present(controller, scan, _radarContacts, selectedKey);
        RadarContact? selectedContact = selectedIndex >= 0 ? _radarContacts[selectedIndex] : null;
        var selectedTarget = selectedContact?.UnitId is int targetId ? _world.GetUnit(targetId) : null;
		RadarRayBundlePresentation? rayBundle = !selectedContact.HasValue || !selectedContact.Value.HasPrecisePosition
			? null
			: _world.GetRadarRayBundlePresentation(
                controller,
                selectedContact.Value.X,
                selectedContact.Value.Y,
                selectedContact.Value.AltitudeKm,
                selectedContact.Value.IsBallistic || selectedTarget?.IsAirUnit == true);
		var rayInfo = !rayBundle.HasValue
			? "线束 3 条直达 + 2 条近地反射候选"
			: $"本机线束 {rayBundle.Value.TotalRays} 束：直达 {rayBundle.Value.DirectReturns}/3，反射 {rayBundle.Value.ReflectedReturns}/2，杂波 {rayBundle.Value.ClutterFactor:P0}";
        _radarPpiInfo.Text = $"PPI · {SimulationWorld.DescribeRadarBand(controller.Definition.RadarBand)} · 标尺 {_radarPpi.DisplayRangeKm:0} km · 波束 {scan.BeamWidthDegrees:0}° · {scan.RotationPeriodSeconds:0.0}s/圈 · {rayInfo} · 北向上";
        _radarTitle.Text = $"雷达屏控制 · {controller.Label} · {SimulationWorld.DescribeSensorProfile(controller)} · { _radarContacts.Count } 条航迹";
    }

    private string? SelectedRadarContactKey()
    {
        var selectedIndex = _radarContactList.GetSelectedItems().FirstOrDefault(-1);
        return selectedIndex >= 0 && selectedIndex < _radarContacts.Count ? _radarContacts[selectedIndex].Key : null;
    }

    private void SelectRadarContact(long index)
    {
        if (index >= 0 && index < _radarContacts.Count)
        {
            _radarPpi.SelectContact(_radarContacts[(int)index].Key);
        }
    }

    private void SelectRadarPpiContact(string key)
    {
        var index = _radarContacts.FindIndex(contact => contact.Key == key);
        if (index < 0)
        {
            return;
        }

        _radarContactList.Select(index);
        _radarPpi.SelectContact(key);
        _status = $"PPI 已选择 {_radarContacts[index].Label}。可执行手动发射/拦截。";
    }

    private void FireRadarContact()
    {
        var controller = _radarControllerId is int id ? _world.GetUnit(id) : null;
        var index = _radarContactList.GetSelectedItems().FirstOrDefault(-1);
        if (controller is null || index < 0 || index >= _radarContacts.Count)
        {
            _status = "请先选择一个有效雷达航迹。";
            return;
        }
        var contact = _radarContacts[index];
        bool fired;
        var reason = string.Empty;
        if (contact.IsBallistic && contact.ProjectileId is int projectileId)
        {
            var incoming = _world.Projectiles.FirstOrDefault(projectile => projectile.Id == projectileId && projectile.IsAlive);
            if (incoming is null)
            {
                fired = false;
                reason = "来袭弹道导弹航迹已丢失。";
            }
            else
            {
                fired = _world.CommandIntercept(controller, incoming, out reason);
            }
        }
        else if (contact.UnitId is int targetId)
        {
            var target = _world.GetUnit(targetId);
            if (target is null)
            {
                fired = false;
                reason = "目标航迹已丢失。";
            }
            else
            {
                fired = _world.CommandFire(controller, target, out reason);
            }
        }
        else
        {
            fired = false;
            reason = "无法解析该航迹。";
        }
        _status = fired ? $"雷达屏命令已执行：{contact.Label}。" : reason;
        RefreshRadarContacts();
    }

    private void ApplyLoadoutEntry()
    {
        var unit = SelectedUnit;
        if (unit is null || !unit.IsAirUnit || _loadoutWeaponPicker.ItemCount == 0)
        {
            _status = "请选择飞机或直升机，并选择可兼容武器。";
            return;
        }
        if (_world.Mode == GameMode.FreeBattle && _world.BattleStarted)
        {
            _status = "自由对抗开战后不能修改挂载。";
            return;
        }

        var weaponId = _loadoutWeaponPicker.GetItemMetadata(_loadoutWeaponPicker.Selected).AsString();
        var entries = unit.Loadout.Select(mounted => new LoadoutEntry(mounted.Definition.Id, mounted.RemainingCount)).ToList();
        entries.RemoveAll(entry => string.Equals(entry.WeaponId, weaponId, StringComparison.OrdinalIgnoreCase));
        var count = Math.Max(0, (int)_loadoutCount.Value);
        if (count > 0)
        {
            entries.Add(new LoadoutEntry(weaponId, count));
        }
        if (_world.TrySetLoadout(unit, entries, out var reason))
        {
            _status = $"已将 {unit.Label} 的 {DataCatalog.GetWeapon(weaponId).Name} 设置为 {count} 发。";
            PopulateLoadoutEditor(unit);
        }
        else
        {
            _status = reason;
        }
    }

    private void CycleMapSize()
    {
        var options = new[] { (1000d, 700d), (1600d, 1120d), (2500d, 1750d) };
        var current = System.Array.FindIndex(options, option => Math.Abs(option.Item1 - _world.MapWidthKm) < 1 && Math.Abs(option.Item2 - _world.MapHeightKm) < 1);
        var next = options[(current + 1 + options.Length) % options.Length];
        _world.SetBattlefieldSize(next.Item1, next.Item2);
        _viewCenter = new Vector2((float)_world.MapWidthKm / 2, (float)_world.MapHeightKm / 2);
        ConstrainMapView();
        _status = $"地图尺寸已设为 {next.Item1:0} × {next.Item2:0} km。";
    }

    private void CreateDemoBattlefield()
    {
        _world.Clear();
        _world.Mode = GameMode.FreeBattle;
        _world.PlayerFaction = Faction.Defender;
        _world.IsPaused = true;
        _modePicker.Select(1);
        _factionPicker.Select(0);
        _deploymentFaction = Faction.Defender;
        var preset = DataCatalog.BattlefieldPresets.First(candidate => candidate.Id == "medium_valley");
        _world.ApplyBattlefieldPreset(preset, out _);

        var hq = DeployDemo("hq", Faction.Defender, 125, 420);
        DeployDemo("airport", Faction.Defender, 170, 625);
        DeployDemo("fps132", Faction.Defender, 245, 245);
        DeployDemoBattery("gmd_component_site", Faction.Defender, 240, 420);
        DeployDemoBattery("patriot_pac3_fire_unit", Faction.Defender, 210, 505);
        DeployDemo("e3_sentry", Faction.Defender, 300, 190);
        DeployDemo("airport", Faction.Attacker, 1030, 620);
        DeployDemo("su34", Faction.Attacker, 930, 255);
        DeployDemo("b52h", Faction.Attacker, 1005, 500);
        if (hq is not null)
        {
            _world.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 1110, 420, hq, out _);
            _world.QueueBallisticLaunch(DataCatalog.GetWeapon("minuteman3"), Faction.Attacker, 1150, 470, hq, out _);
        }
        _viewCenter = new Vector2((float)_world.MapWidthKm / 2, (float)_world.MapHeightKm / 2);
        _zoom = MinimumZoom;
        ConstrainMapView();
        _status = "示例战场已生成：山谷地形、浓雾和强降雨已接入雷达/命中率；点击开始后预置导弹会直接发射。";
    }

    private Unit? DeployDemo(string id, Faction faction, double x, double y)
    {
        return _world.Deploy(DataCatalog.GetUnit(id), faction, x, y, out _);
    }

    private void DeployDemoBattery(string templateId, Faction faction, double x, double y)
    {
        var template = DataCatalog.AirDefenseBatteryTemplates.First(candidate => candidate.Id == templateId);
        _world.DeployAirDefenseBattery(template, faction, x, y, out _);
    }

    private void SaveGame()
    {
        try
        {
            var file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Write);
            if (file is null)
            {
                _status = "无法打开本地存档文件。";
                return;
            }
            file.StoreString(JsonSerializer.Serialize(_world.ExportState(), new JsonSerializerOptions { WriteIndented = true }));
            file.Close();
            _status = $"已保存到本地槽位 {SelectedSaveSlot}。";
        }
        catch (Exception exception)
        {
            _status = $"保存失败：{exception.Message}";
        }
    }

    private void LoadGame()
    {
        try
        {
            if (!Godot.FileAccess.FileExists(SavePath))
            {
                _status = $"本地槽位 {SelectedSaveSlot} 尚无存档。";
                return;
            }
            var file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Read);
            var json = file.GetAsText();
            file.Close();
            var state = JsonSerializer.Deserialize<SavedGameState>(json);
            if (state is null)
            {
                _status = "存档格式无效。";
                return;
            }
            if (!_world.ImportState(state, out var reason))
            {
                _status = reason;
                return;
            }
            _modePicker.Select(_world.Mode == GameMode.Sandbox ? 0 : 1);
            _viewCenter = new Vector2((float)_world.MapWidthKm / 2, (float)_world.MapHeightKm / 2);
            ConstrainMapView();
            SelectUnit(null);
            _status = $"已从本地槽位 {SelectedSaveSlot} 加载。";
        }
        catch (Exception exception)
        {
            _status = $"加载失败：{exception.Message}";
        }
    }

    private int SelectedSaveSlot => _saveSlotPicker.GetItemId(_saveSlotPicker.Selected);
    private string SavePath => $"user://strategic-air-defense-slot-{SelectedSaveSlot}.sadsave";

    private void SelectUnit(Unit? unit)
    {
        _selectedUnitId = unit?.Id;
        PopulateLoadoutEditor(unit);
    }

    private Unit? SelectedUnit => _selectedUnitId is int id ? _world.GetUnit(id) : null;

    private void PopulateLoadoutEditor(Unit? unit)
    {
        _loadoutWeaponPicker.Clear();
        _loadoutSection.Visible = unit?.IsAirUnit == true;
        if (unit is null || !unit.IsAirUnit)
        {
            return;
        }
        foreach (var weaponId in unit.Definition.CompatibleWeaponIds)
        {
            if (DataCatalog.TryGetWeapon(weaponId, out var weapon))
            {
                _loadoutWeaponPicker.AddItem(weapon.Name);
                _loadoutWeaponPicker.SetItemMetadata(_loadoutWeaponPicker.ItemCount - 1, weapon.Id);
            }
        }
        if (_loadoutWeaponPicker.ItemCount > 0)
        {
            _loadoutWeaponPicker.Select(0);
        }
    }

    private void UpdateUi()
    {
        var mode = _world.Mode == GameMode.Sandbox ? "沙盒" : _world.BattleStarted ? "自由对抗 · 进行中" : "自由对抗 · 部署阶段";
        var running = _world.IsPaused ? "暂停" : "运行";
        _headline.Text = $"战略防空沙盒 · Godot 引擎版 · {mode} · {running} · {_simulationRate:0}× · 模拟 { _world.ElapsedSimulationSeconds / 60:0.0} 分";
        _simulationToggleButton.Text = _world.Mode == GameMode.FreeBattle && !_world.BattleStarted
            ? "开始对抗"
            : _world.IsPaused ? "继续模拟" : "暂停模拟";
        _instruction.Text = _status + "\n地图：WASD 移动，滚轮缩放；白底地图以褐色等高线显示高程，树林奶白、水面蓝色；图标名称仅悬停显示。顶部可选 1×、2×、5×或暂停；敌方位置按雷达最近刷新显示；地形/天气在部署阶段可编辑。";

        var unit = SelectedUnit;
        if (unit is not null && _world.UsesFogOfWar && unit.Faction != _world.PlayerFaction)
        {
            SelectUnit(null);
            unit = null;
        }
        _detail.Text = unit is null ? "点击地图图标查看单位详情。" : BuildUnitDetail(unit);
        _loadoutSection.Visible = unit?.IsAirUnit == true;
        _eventLog.Text = string.Join("\n", _logLines.TakeLast(12));
        if (_radarPanel.Visible)
        {
            RefreshRadarContacts();
        }
    }

    private string BuildUnitDetail(Unit unit)
    {
        var symbol = NatoSymbology.ForUnit(unit);
        var home = unit.HomeAirportId is int id ? _world.GetUnit(id)?.Label ?? "已失去" : "未分配";
        var terrain = _world.GetTerrainAt(unit.X, unit.Y);
        var weather = _world.GetWeatherAt(unit.X, unit.Y);
        var loadout = unit.Loadout.Count == 0 ? "无" : string.Join("\n", unit.Loadout.Select(mounted => $"• {mounted.Definition.Name}: {mounted.RemainingCount}/{mounted.InitialCount}"));
        var mission = unit.IsAirUnit ? $"\n任务：{DescribeMission(unit.AirMission)}\n机场：{home}\n干扰弹：{unit.CountermeasureCount}/{unit.InitialCountermeasureCount}" : string.Empty;
        var scanAge = unit.RadarLastScanSimulationSeconds < 0 ? "尚未扫描" : $"{Math.Max(0, _world.ElapsedSimulationSeconds - unit.RadarLastScanSimulationSeconds):0.0}s 前更新波束";
        var sensor = unit.DetectionKm > 0 ? $"\n传感器：{SimulationWorld.DescribeSensorProfile(unit)} · 标称探测 {unit.DetectionKm:0} km\n扫描：{scanAge}" : string.Empty;
        var rwrThreats = unit.IsAirUnit && unit.HasRwr ? _world.GetRwrThreats(unit) : [];
        var rwrWarning = rwrThreats.Count == 0
            ? "无"
            : string.Join("；", rwrThreats.Select(threat =>
            {
				var stage = threat.Stage switch
				{
					RwrThreatStage.RadarMissileGuidance => "导弹主动制导",
					RwrThreatStage.RadarTrack => "火控跟踪/锁定",
					RwrThreatStage.RadarSearch => "雷达搜索辐射",
					_ => "未知辐射阶段"
				};
                var bearing = threat.BearingDegrees is double value ? $"方位 {value:0}°" : "无方位";
                return $"{threat.Label} · {stage} · {bearing}";
            }));
        var rwr = unit.HasRwr
            ? $"\nRWR：{SimulationWorld.DescribeRwrProfile(unit)}\nRWR 告警：{rwrWarning}"
            : string.Empty;
        var environment = $"\n环境：{SimulationWorld.DescribeTerrain(terrain.Surface)} · 地形高 {terrain.ElevationKm:0.00} km · 林密 {terrain.ForestDensity:P0} · {SimulationWorld.DescribeWeather(weather.Type)} {weather.Intensity:P0}";
        return $"{unit.Label}\n{DataCatalog.DisplayKind(unit.Definition.Kind)} · {NatoSymbology.AffiliationText(unit.Faction)}\nSIDC：{symbol.Sidc}\nHP：{unit.HitPoints:0}/{unit.MaxHitPoints:0}\n自动：{(unit.AutoControl ? "开" : "关")}\n位置：{unit.X:0}, {unit.Y:0} · 高度 {unit.AltitudeKm:0.0} km{environment}{sensor}{rwr}{mission}\n\n武器：\n{loadout}";
    }

    private static string DescribeMission(AirMissionState state) => state switch
    {
        AirMissionState.Combat => "作战",
        AirMissionState.ReturningForRearm => "返场补弹",
        AirMissionState.Rearming => "机场补给（15 分钟）",
        AirMissionState.ReturningForRepair => "受损返场（半速）",
        AirMissionState.Repairing => "机场维修（15 分钟）",
        _ => state.ToString()
    };

    private void AddLog(string message)
    {
        _logLines.Add(message);
        if (_logLines.Count > 80)
        {
            _logLines.RemoveRange(0, _logLines.Count - 80);
        }
    }

    private void RequestMapRedraw(double delta, bool viewChanged)
    {
        // 等高线和环境图层是最昂贵的地图绘制部分。运行时保持平滑 30 FPS；
        // 暂停且镜头不动时降为 8 FPS，仍能及时响应悬停提示和按钮操作。
        var redrawInterval = _world.IsPaused && !viewChanged ? .125 : 1d / 20d;
        _redrawElapsed += delta;
        if (!_forceMapRedraw && _redrawElapsed < redrawInterval)
        {
            return;
        }

        _redrawElapsed = 0;
        _forceMapRedraw = false;
        QueueRedraw();
    }

    private bool PanCamera(double delta)
    {
        if (!VisibleBattlefieldRect().HasPoint(GetViewport().GetMousePosition()))
        {
            return false;
        }
        var previous = _viewCenter;
        var speed = (float)(_world.MapWidthKm * .42 / Math.Max(.25, _zoom) * delta);
        if (Input.IsKeyPressed(Key.W)) _viewCenter.Y -= speed;
        if (Input.IsKeyPressed(Key.S)) _viewCenter.Y += speed;
        if (Input.IsKeyPressed(Key.A)) _viewCenter.X -= speed;
        if (Input.IsKeyPressed(Key.D)) _viewCenter.X += speed;
        ConstrainMapView();
        return !previous.IsEqualApprox(_viewCenter);
    }

    private float WorldScale => Math.Min(MapRect().Size.X / (float)_world.MapWidthKm, MapRect().Size.Y / (float)_world.MapHeightKm) * _zoom;

    private Vector2 WorldToScreen(Vector2 world) => MapRect().GetCenter() + (world - _viewCenter) * WorldScale;

    private Vector2 ScreenToWorld(Vector2 screen)
    {
        var world = _viewCenter + (screen - MapRect().GetCenter()) / WorldScale;
        return new Vector2(Math.Clamp(world.X, 0, (float)_world.MapWidthKm), Math.Clamp(world.Y, 0, (float)_world.MapHeightKm));
    }

    private Unit? UnitAtScreen(Vector2 screen)
    {
        if (!VisibleBattlefieldRect().HasPoint(screen))
        {
            return null;
        }

        const float iconRadius = 19;
        Unit? closestUnit = null;
        float closestDistance = float.PositiveInfinity;
        foreach (var unit in _world.Units)
        {
            if (!unit.IsAlive)
            {
                continue;
            }
            RadarContact? contact = _world.GetPlayerUnitContact(unit);
            if (!contact.HasValue || !contact.Value.HasPrecisePosition)
            {
                continue;
            }
            // 对敌方仅按雷达最近一次刷新的位置拾取，不能通过点击真实坐标穿透扫描延迟。
            var point = WorldToScreen(new Vector2((float)contact.Value.X, (float)contact.Value.Y));
            float distance = point.DistanceTo(screen);
            if (distance <= iconRadius && (closestUnit is null || distance < closestDistance))
            {
                closestUnit = unit;
                closestDistance = distance;
            }
        }
        return closestUnit;
    }

    private void DrawBattlefieldEnvironment(Rect2 map)
    {
        // 先画高程/开阔地，再画树林和水面，使显示优先级与 TerrainSample 的水面、树林判定一致。
        foreach (var zone in _world.TerrainZones.OrderBy(zone => zone.Surface switch
        {
            TerrainSurface.Water => 2,
            TerrainSurface.Forest => 1,
            _ => 0
        }))
        {
            var center = WorldToScreen(new Vector2((float)zone.X, (float)zone.Y));
            var radius = Math.Max(3, zone.RadiusKm * WorldScale);
            var (fill, outline) = zone.Surface switch
            {
                TerrainSurface.Water => (new Color(.24f, .59f, .90f, .68f), new Color(.08f, .34f, .68f, .88f)),
                TerrainSurface.Forest => (new Color(1.0f, .965f, .875f, .94f), new Color(.68f, .56f, .38f, .86f)),
                TerrainSurface.Highland => (new Color(1.0f, .975f, .915f, .10f), new Color(.55f, .36f, .17f, .30f)),
                _ => (new Color(1.0f, .985f, .94f, .06f), new Color(.62f, .49f, .31f, .24f))
            };
            if (map.Grow((float)radius).HasPoint(center))
            {
                DrawCircle(center, (float)radius, fill);
                DrawArc(center, (float)radius, 0, Mathf.Tau, 40, outline, 1.1f);
                if (zone.Surface == TerrainSurface.Water)
                {
                    DrawArc(center, (float)(radius * .66), 0, Mathf.Tau, 32, new Color(outline.R, outline.G, outline.B, .56f), .9f);
                }
                else if (zone.Surface == TerrainSurface.Forest)
                {
                    for (var angle = 30; angle < 360; angle += 60)
                    {
                        var vector = new Vector2(Mathf.Cos(Mathf.DegToRad(angle)), Mathf.Sin(Mathf.DegToRad(angle))) * (float)(radius * .52);
                        DrawCircle(center + vector, 1.35f, outline);
                    }
                }
            }
        }

        DrawElevationContours(map);

        foreach (var zone in _world.WeatherZones)
        {
            var center = WorldToScreen(new Vector2((float)zone.X, (float)zone.Y));
            var radius = Math.Max(3, zone.RadiusKm * WorldScale);
            var (fill, outline) = zone.Type switch
            {
                WeatherType.Fog => (new Color(.72f, .77f, .80f, .18f), new Color(.82f, .88f, .90f, .48f)),
                WeatherType.Storm => (new Color(.43f, .26f, .68f, .20f), new Color(.82f, .58f, 1.0f, .68f)),
                WeatherType.Snow => (new Color(.78f, .88f, 1.0f, .18f), new Color(.88f, .95f, 1.0f, .62f)),
                WeatherType.HeavyRain => (new Color(.10f, .28f, .76f, .20f), new Color(.30f, .65f, 1.0f, .68f)),
                _ => (new Color(.16f, .42f, .88f, .15f), new Color(.38f, .72f, 1.0f, .58f))
            };
            if (map.Grow((float)radius).HasPoint(center))
            {
                DrawCircle(center, (float)radius, fill);
                DrawArc(center, (float)radius, 0, Mathf.Tau, 40, outline, 1.3f);
                DrawArc(center, (float)(radius * .74), 0, Mathf.Tau, 32, outline, .8f);
            }
        }
    }

    /// <summary>
    /// 将当前连续的高程采样绘制为等高线。它会随缩放重新采样可视区域，避免在大地图上
    /// 固定铺满高密度网格；线条只呈现游戏中的公开、可编辑地形高度，不是假装成真实 DEM。
    /// </summary>
    private void DrawElevationContours(Rect2 map)
    {
        var highestElevation = _world.TerrainZones.Select(zone => zone.ElevationKm).DefaultIfEmpty(0).Max();
        if (highestElevation < .025)
        {
            return;
        }

        var visibleTopLeft = ScreenToWorld(map.Position);
        var visibleBottomRight = ScreenToWorld(map.End);
        var minX = Math.Min(visibleTopLeft.X, visibleBottomRight.X);
        var maxX = Math.Max(visibleTopLeft.X, visibleBottomRight.X);
        var minY = Math.Min(visibleTopLeft.Y, visibleBottomRight.Y);
        var maxY = Math.Max(visibleTopLeft.Y, visibleBottomRight.Y);
        var baseCellSize = Math.Clamp(42f / Math.Max(.08f, WorldScale), 15f, 130f);
        // 战略地图优先使用可读的等高线轮廓；18×14 网格足以表达已编辑地形，
        // 又避免每次重绘在大量高程区执行数千次 marching-squares 计算。
        var cellSize = Math.Max(baseCellSize, Math.Max((maxX - minX) / 18f, (maxY - minY) / 14f));
        cellSize = Math.Clamp(cellSize, 15f, 240f);

        var left = Math.Max(0f, Mathf.Floor(minX / cellSize) * cellSize - cellSize);
        var top = Math.Max(0f, Mathf.Floor(minY / cellSize) * cellSize - cellSize);
        var right = Math.Min((float)_world.MapWidthKm, Mathf.Ceil(maxX / cellSize) * cellSize + cellSize);
        var bottom = Math.Min((float)_world.MapHeightKm, Mathf.Ceil(maxY / cellSize) * cellSize + cellSize);
        var columns = Math.Max(1, (int)Math.Ceiling((right - left) / cellSize));
        var rows = Math.Max(1, (int)Math.Ceiling((bottom - top) / cellSize));
        var elevations = new float[columns + 1, rows + 1];
        // 采样阶段不触碰 Godot 绘图 API，只读取地形区域；因此可安全占用多个核心。
        // 线段提交仍留在主线程，保证 Canvas 绘制顺序稳定。
        Parallel.For(0, columns + 1, new ParallelOptions { MaxDegreeOfParallelism = SimulationWorld.ParallelWorkerLimit }, column =>
        {
            var x = Math.Min((float)_world.MapWidthKm, left + column * cellSize);
            for (var row = 0; row <= rows; row++)
            {
                var y = Math.Min((float)_world.MapHeightKm, top + row * cellSize);
                elevations[column, row] = (float)_world.GetTerrainAt(x, y).ElevationKm;
            }
        });

        var interval = ResolveContourInterval((float)highestElevation);
        if (Math.Ceiling(highestElevation / interval) > 5)
        {
            interval = (float)(highestElevation / 5);
        }

        for (var contourIndex = 1; ; contourIndex++)
        {
            var level = interval * contourIndex;
            if (level > highestElevation + .0001)
            {
                break;
            }

            var major = contourIndex % 3 == 0;
            var color = major
                ? new Color(.46f, .27f, .10f, .74f)
                : new Color(.53f, .34f, .16f, .48f);
            var width = major ? 1.35f : .85f;
            for (var column = 0; column < columns; column++)
            {
                var x = Math.Min((float)_world.MapWidthKm, left + column * cellSize);
                var nextX = Math.Min((float)_world.MapWidthKm, left + (column + 1) * cellSize);
                for (var row = 0; row < rows; row++)
                {
                    var y = Math.Min((float)_world.MapHeightKm, top + row * cellSize);
                    var nextY = Math.Min((float)_world.MapHeightKm, top + (row + 1) * cellSize);
                    DrawElevationContourCell(
                        new Vector2(x, y),
                        new Vector2(nextX, y),
                        new Vector2(nextX, nextY),
                        new Vector2(x, nextY),
                        elevations[column, row],
                        elevations[column + 1, row],
                        elevations[column + 1, row + 1],
                        elevations[column, row + 1],
                        level,
                        color,
                        width);
                }
            }
        }
    }

    private static float ResolveContourInterval(float highestElevationKm) => highestElevationKm switch
    {
        < .20f => .025f,
        < .75f => .05f,
        < 1.50f => .10f,
        _ => .20f
    };

    private void DrawElevationContourCell(
        Vector2 topLeft,
        Vector2 topRight,
        Vector2 bottomRight,
        Vector2 bottomLeft,
        float topLeftHeight,
        float topRightHeight,
        float bottomRightHeight,
        float bottomLeftHeight,
        float contourLevel,
        Color color,
        float width)
    {
        var hasTop = TryContourIntersection(topLeft, topLeftHeight, topRight, topRightHeight, contourLevel, out var top);
        var hasRight = TryContourIntersection(topRight, topRightHeight, bottomRight, bottomRightHeight, contourLevel, out var right);
        var hasBottom = TryContourIntersection(bottomLeft, bottomLeftHeight, bottomRight, bottomRightHeight, contourLevel, out var bottom);
        var hasLeft = TryContourIntersection(topLeft, topLeftHeight, bottomLeft, bottomLeftHeight, contourLevel, out var left);
        var crossings = (hasTop ? 1 : 0) + (hasRight ? 1 : 0) + (hasBottom ? 1 : 0) + (hasLeft ? 1 : 0);
        if (crossings == 2)
        {
            var first = hasTop ? top : hasRight ? right : hasBottom ? bottom : left;
            var second = hasLeft ? left : hasBottom ? bottom : hasRight ? right : top;
            DrawLine(WorldToScreen(first), WorldToScreen(second), color, width);
            return;
        }

        if (crossings == 4)
        {
            // 鞍点以单元中心高度决定两段线的连接方式，避免把相邻高地错误连成一个闭环。
            var centerHeight = (topLeftHeight + topRightHeight + bottomRightHeight + bottomLeftHeight) / 4f;
            if (centerHeight >= contourLevel)
            {
                DrawLine(WorldToScreen(top), WorldToScreen(right), color, width);
                DrawLine(WorldToScreen(bottom), WorldToScreen(left), color, width);
            }
            else
            {
                DrawLine(WorldToScreen(top), WorldToScreen(left), color, width);
                DrawLine(WorldToScreen(right), WorldToScreen(bottom), color, width);
            }
        }
    }

    private static bool TryContourIntersection(
        Vector2 firstPoint,
        float firstHeight,
        Vector2 secondPoint,
        float secondHeight,
        float contourLevel,
        out Vector2 point)
    {
        if ((firstHeight >= contourLevel) == (secondHeight >= contourLevel))
        {
            point = default;
            return false;
        }

        var fraction = (contourLevel - firstHeight) / (secondHeight - firstHeight);
        point = firstPoint.Lerp(secondPoint, Math.Clamp(fraction, 0f, 1f));
        return true;
    }

    private void DrawMapGrid(Rect2 map)
    {
        const int step = 100;
        for (var x = 0; x <= _world.MapWidthKm; x += step)
        {
            var p = WorldToScreen(new Vector2((float)x, 0));
            if (p.X >= map.Position.X && p.X <= map.End.X)
            {
                DrawLine(new Vector2(p.X, map.Position.Y), new Vector2(p.X, map.End.Y), GridColor, 1);
            }
        }
        for (var y = 0; y <= _world.MapHeightKm; y += step)
        {
            var p = WorldToScreen(new Vector2(0, (float)y));
            if (p.Y >= map.Position.Y && p.Y <= map.End.Y)
            {
                DrawLine(new Vector2(map.Position.X, p.Y), new Vector2(map.End.X, p.Y), GridColor, 1);
            }
        }
    }

    private void DrawNatoUnit(Unit unit, RadarContact presentation, bool selected, bool hovered)
    {
        if (!presentation.HasPrecisePosition)
        {
            // RWR/ESM-only information is kept in the aircraft RWR/ESM panels as a
            // bearing cue; the strategic map has no valid range at which to place a
            // unit symbol, so it must not fall back to the hidden entity coordinates.
            return;
        }
        var center = WorldToScreen(new Vector2((float)presentation.X, (float)presentation.Y));
        if (!MapRect().Grow(20).HasPoint(center))
        {
            return;
        }

        if (!presentation.IsIdentified)
        {
            DrawUnidentifiedTrack(center, unit.IsAirUnit, presentation.IsClassified, selected, hovered);
            return;
        }

        var color = unit.Faction == Faction.Defender ? DefenderColor : AttackerColor;
        var symbol = NatoSymbology.ForUnit(unit);
        const float radius = 12;
        DrawNatoFrame(center, radius, symbol.Frame, unit.Faction, color);
        if (symbol.IsHeadquarters)
        {
            // APP-6/MIL-STD-2525 的指挥所修饰符：从框架顶部延伸的 staff，
            // 不使用把“HQ”当作图标的旧式文字替代。
            DrawLine(center + new Vector2(0, -radius * .76f), center + new Vector2(0, -radius - 7), color, 2);
        }
        DrawNatoGlyph(center, radius, symbol.Graphic, color);
        if (selected)
        {
            DrawCircle(center, radius + 6, AccentColor, false, 2.5f);
        }
        if (hovered)
        {
            DrawCircle(center, radius + 3, HoverOutlineColor, false, 1.5f);
        }
    }

    private void DrawUnidentifiedTrack(Vector2 center, bool airborne, bool classified, bool selected, bool hovered)
    {
        const float radius = 12;
        var color = new Color(1.0f, .78f, .20f);
        var fill = new Color(color.R, color.G, color.B, .15f);
        DrawCircle(center, radius, fill);
        DrawArc(center, radius, 0, Mathf.Tau, 20, color, 2);
        if (classified)
        {
            // 类别判别只画通用空中/地面图形，不泄露真实单位的 NATO 功能图标或阵营。
            if (airborne)
            {
                DrawLine(center + new Vector2(-7, 2), center + new Vector2(7, 2), color, 2);
                DrawLine(center + new Vector2(-2, 2), center + new Vector2(-5, -4), color, 2);
                DrawLine(center + new Vector2(-2, 2), center + new Vector2(-5, 6), color, 2);
            }
            else
            {
                DrawRect(new Rect2(center - new Vector2(5, 4), new Vector2(10, 8)), color, false, 1.8f);
            }
        }
        else
        {
            DrawCircle(center, 2.5f, color);
        }

        if (selected)
        {
            DrawCircle(center, radius + 6, AccentColor, false, 2.5f);
        }
        if (hovered)
        {
            DrawCircle(center, radius + 3, HoverOutlineColor, false, 1.5f);
        }
    }

    private void DrawNatoFrame(Vector2 center, float radius, NatoFrameKind frame, Faction faction, Color color)
    {
        var translucent = new Color(color.R, color.G, color.B, .14f);
        if (frame is NatoFrameKind.LandUnit or NatoFrameKind.LandEquipment)
        {
            if (faction == Faction.Defender)
            {
                var rect = new Rect2(center - new Vector2(radius, radius * .76f), new Vector2(radius * 2, radius * 1.52f));
                DrawRect(rect, translucent);
                DrawRect(rect, color, false, 2);
            }
            else
            {
                DrawDiamond(center, radius, translucent, color);
            }
        }
        else if (frame == NatoFrameKind.Air)
        {
            if (faction == Faction.Defender)
            {
                // 友军空中航迹的弧形框架；敌军使用标准敌对菱形而非简化三角形。
                DrawArc(center + new Vector2(0, 3), radius, Mathf.Pi, Mathf.Tau, 16, color, 2);
                DrawLine(center + new Vector2(-radius, 3), center + new Vector2(radius, 3), color, 2);
            }
            else
            {
                DrawDiamond(center, radius, translucent, color);
            }
        }
    }

    private void DrawDiamond(Vector2 center, float radius, Color fill, Color outline)
    {
        var points = new[]
        {
            center + new Vector2(0, -radius), center + new Vector2(radius, 0),
            center + new Vector2(0, radius), center + new Vector2(-radius, 0)
        };
        DrawColoredPolygon(points, fill);
        DrawPolyline(new[] { points[0], points[1], points[2], points[3], points[0] }, outline, 2);
    }

    private void DrawNatoGlyph(Vector2 center, float radius, NatoGraphicKind graphic, Color color)
    {
        switch (graphic)
        {
            case NatoGraphicKind.CommandAndControl:
                // HQ 身份通过框架上方的 staff 表达；此处保留一个简明 C2 节点标记。
                DrawCircle(center, 2, color, false, 1.8f);
                DrawLine(center + new Vector2(-6, 0), center + new Vector2(-2, 0), color, 1.8f);
                DrawLine(center + new Vector2(2, 0), center + new Vector2(6, 0), color, 1.8f);
                break;
            case NatoGraphicKind.AirDefenseMissileLauncher:
                DrawLine(center + new Vector2(-7, 6), center + new Vector2(7, 6), color, 2);
                DrawLine(center + new Vector2(-5, 4), center + new Vector2(5, -5), color, 2);
                DrawLine(center + new Vector2(5, -5), center + new Vector2(3, 0), color, 2);
                break;
            case NatoGraphicKind.AirDefenseGun:
                DrawCircle(center, 3, color, false, 2);
                DrawLine(center, center + new Vector2(8, -6), color, 2);
                DrawLine(center + new Vector2(1, 2), center + new Vector2(9, -4), color, 2);
                DrawLine(center + new Vector2(-6, 6), center + new Vector2(6, 6), color, 1.5f);
                break;
            case NatoGraphicKind.Radar:
                DrawLine(center + new Vector2(-7, 7), center + new Vector2(7, 7), color, 2);
                DrawLine(center, center + new Vector2(0, 7), color, 2);
                DrawArc(center + new Vector2(0, 1), 7, Mathf.Pi, Mathf.Tau, 12, color, 1.5f);
                break;
            case NatoGraphicKind.ElectronicWarfare:
                DrawLine(center + new Vector2(-4, -7), center + new Vector2(3, -1), color, 2);
                DrawLine(center + new Vector2(3, -1), center + new Vector2(-2, 1), color, 2);
                DrawLine(center + new Vector2(-2, 1), center + new Vector2(5, 8), color, 2);
                DrawArc(center, 7, -Mathf.Pi * .82f, Mathf.Pi * .82f, 12, color, 1.3f);
                break;
            case NatoGraphicKind.Airport:
                DrawRect(new Rect2(center - new Vector2(7, 2), new Vector2(14, 4)), color, false, 2);
                DrawLine(center + new Vector2(0, -8), center + new Vector2(0, 8), color, 2);
                break;
            case NatoGraphicKind.FixedWingAttack:
            case NatoGraphicKind.FixedWingFighter:
            case NatoGraphicKind.FixedWingFighterBomber:
            case NatoGraphicKind.FixedWingBomber:
            case NatoGraphicKind.FixedWingAew:
                DrawLine(center + new Vector2(-8, 2), center + new Vector2(8, 2), color, 2);
                DrawLine(center + new Vector2(-2, 2), center + new Vector2(-6, -5), color, 2);
                DrawLine(center + new Vector2(-2, 2), center + new Vector2(-6, 7), color, 2);
                DrawLine(center + new Vector2(8, 2), center + new Vector2(3, -1), color, 2);
                if (graphic == NatoGraphicKind.FixedWingAew)
                {
                    DrawArc(center + new Vector2(-1, -3), 5, Mathf.Pi, Mathf.Tau, 12, color, 1.5f);
                }
                else if (graphic == NatoGraphicKind.FixedWingBomber)
                {
                    DrawCircle(center + new Vector2(1, 2), 2, color);
                }
                break;
            case NatoGraphicKind.RotaryWing:
                DrawLine(center + new Vector2(-7, 2), center + new Vector2(7, 2), color, 2);
                DrawLine(center + new Vector2(0, -6), center + new Vector2(0, 7), color, 2);
                DrawLine(center + new Vector2(-5, -5), center + new Vector2(5, -5), color, 2);
                break;
        }
    }

    private void DrawProjectile(Projectile projectile)
    {
        var symbol = NatoSymbology.ForProjectile(projectile);
        var presentation = _world.GetPlayerProjectileContact(projectile);
        if (!presentation.HasValue)
        {
            return;
        }
        var contact = presentation.Value;
        if (!contact.HasPrecisePosition)
        {
            return;
        }
        var color = contact.IsIdentified
            ? projectile.Faction == Faction.Defender ? DefenderColor : AttackerColor
            : new Color(1, .58f, .16f);
        if (projectile.Weapon.Role == WeaponRole.Ballistic)
        {
            color = new Color(1, .58f, .16f);
        }
        var showTrueTrail = !_world.UsesFogOfWar || projectile.Faction == _world.PlayerFaction;
        var trail = showTrueTrail
            ? projectile.Trail.Select(point => WorldToScreen(new Vector2(point.X, point.Y))).Where(MapRect().Grow(24).HasPoint).ToArray()
            : [];
        if (trail.Length > 1)
        {
            DrawPolyline(trail, new Color(color.R, color.G, color.B, .65f), 1.4f);
        }
        var center = WorldToScreen(new Vector2((float)contact.X, (float)contact.Y));
        if (!MapRect().Grow(16).HasPoint(center))
        {
            return;
        }
        var points = new[]
        {
            center + new Vector2(0, -5), center + new Vector2(4, 4), center + new Vector2(-4, 4)
        };
        DrawColoredPolygon(points, color);
        if (symbol?.Graphic == NatoGraphicKind.BallisticMissile)
        {
            DrawArc(center, 8, 0, Mathf.Tau, 12, color, 1);
        }
    }

    private void DrawHoverTooltip(Unit unit, RadarContact? presentation)
    {
        if (presentation is null)
        {
            return;
        }
        var contact = presentation.Value;
        var cursor = GetViewport().GetMousePosition() + new Vector2(16, 16);
        var text = contact.IsIdentified
            ? $"{unit.Definition.Name}\n{NatoSymbology.ForUnit(unit).Sidc}"
            : $"{contact.Label}\n{(contact.IsClassified ? contact.Classification : "仅发现：型号/阵营未知")}";
        if (contact.AgeSeconds > .05)
        {
            text += $"\n航迹刷新前 {contact.AgeSeconds:0.0} 秒";
        }
        var rect = new Rect2(cursor, new Vector2(280, contact.AgeSeconds > .05 ? 59 : 43));
        DrawRect(rect, new Color(.01f, .02f, .03f, .94f));
        DrawRect(rect, Colors.White, false, 1);
        DrawString(ThemeDB.FallbackFont, cursor + new Vector2(8, 16), text, HorizontalAlignment.Left, -1, 13, Colors.White);
    }
}
