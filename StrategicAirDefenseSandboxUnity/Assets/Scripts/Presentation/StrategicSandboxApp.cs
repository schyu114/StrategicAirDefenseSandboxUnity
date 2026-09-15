using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Core = StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandbox.Unity
{
    /// <summary>
    /// Unity 运行时的战略地图壳层。它不使用浏览器控件：地图、PPI、军标和状态屏由
    /// Unity 的本地渲染循环绘制。完整目录/交战模型会逐步接入这里的观测快照接口。
    /// </summary>
    public sealed class StrategicSandboxApp : MonoBehaviour
    {
        // 等高线是在当前视野上即时重建的矢量线，而非放大一张低分辨率图片。
        // 采样密度在可读性和主线程成本之间取平衡；完整 DEM 仍由核心逐点参与雷达计算。
        // 轮廓采样与雷达用的完整 DEM 分开：战略图需要的是可读、连续的地形概览，
        // 不是把每个高程像元的微小噪声都画成折线。
        // 全图缓存必须比“当前视口一次采样”更密：俄乌/高加索等大图若只用 96×64
        // 网格，局部山脊会被平均进一个格而整段等高线消失。160×108 仍保持一次性缓存，
        // 但将战略图上的采样间距降到可辨识的水平。
        // 这张网格只在切换地图/地形时生成一次；它必须足够密，才能保留山前、
        // 河谷和低丘的真实等高线，而不是只留下最高山峰的几条粗线。
        private const int ContourColumns = 256;
        private const int ContourRows = 172;
        // DEM 本身已经是经过处理的高程数据。显示层的平滑会把窄山脊和浅谷直接
        // 平掉，造成“等高线消失”，因此保留原始采样高程。
        private const int ContourSmoothingPasses = 0;
        private const int MaximumContourLevels = 120;
        private const int TerrainMapTextureSize = 1024;
        // IMGUI 的每条矢量线都会切换 GUI 矩阵。大量齐射时若对每枚导弹完整绘制
        // 18 个历史点，会在单次 Repaint 中产生数万次绘制调用，造成“硬件没满载但
        // 窗口卡住”的主线程瓶颈。这里限制的是装饰细节，不会限制仿真、命中或单位显示。
        private const int ProjectileTrailRenderBudget = 3200;
        private const int SensorDecorationRenderBudget = 48;
        // 战略级仿真不应在一次迟到的渲染帧中无限追赶历史时间，否则高倍速下会形成
        // “越卡越追、越追越卡”的主线程螺旋。上限只丢弃不可见的追赶量，不改变稳定帧率下的模拟倍率。
        // 高倍率下允许积累一小段真实时间的模拟工作；这仍限制“补帧风暴”，但不会把
        // 10×以上的设置悄悄压回不足 1×。每个积分步保持有限长度，以免漏过短程交战。
        private const int MaximumSimulationStepsPerFrame = 64;
        private const float ContactRefreshIntervalRealtime = .10f;
        private enum DisplayKind { Radar, Sam, Aircraft, ElectronicWarfare, Headquarters, Airport, HostileAircraft, Helicopter, SurfaceShip, Submarine, Unknown }

        // IMGUI 会在 Layout/Repaint 等多个事件阶段重复执行；把静态标签表放到常驻数组，
        // 避免仅打开侧栏就产生数十个短命数组和 GC 尖峰。
        private static readonly string[] InspectorTabs = { "传感器", "详情", "事件" };
        private static readonly string[] KindFilterLabels = { "全部", "雷达", "防空", "飞机", "电子战", "司令部", "敌机", "机场", "海军" };
        private static readonly Core.UnitKind[] DeploymentKinds =
        {
            Core.UnitKind.LongRangeSam, Core.UnitKind.MediumRangeSam, Core.UnitKind.ShortRangeSam, Core.UnitKind.Radar,
            Core.UnitKind.ElectronicWarfare, Core.UnitKind.Spaag, Core.UnitKind.Airport, Core.UnitKind.Aircraft,
            Core.UnitKind.Helicopter, Core.UnitKind.Destroyer, Core.UnitKind.Cruiser, Core.UnitKind.AircraftCarrier,
            Core.UnitKind.Submarine, Core.UnitKind.Headquarters
        };
        private static readonly string[] DeploymentKindLabels = { "远程", "中程", "近程", "雷达", "电子战", "防空炮", "机场", "飞机", "直升机", "驱逐", "巡洋", "航母", "潜艇", "大本营" };
        private static readonly Core.WeatherType[] WeatherPlacementTypes =
        {
            Core.WeatherType.Rain, Core.WeatherType.HeavyRain, Core.WeatherType.Fog, Core.WeatherType.Storm, Core.WeatherType.Snow
        };
        private static readonly string[] WeatherPlacementLabels = { "雨", "暴雨", "雾", "风暴", "雪" };
        private static readonly Core.TerrainSurface[] TerrainPlacementTypes =
        {
            Core.TerrainSurface.Forest, Core.TerrainSurface.Water, Core.TerrainSurface.Highland
        };
        private static readonly string[] TerrainPlacementLabels = { "树林", "水面", "高地" };
        private static readonly float[] SimulationRatePresets = { 1f, 2f, 5f, 10f, 20f, 50f };

        private sealed class Contact
        {
            public Core.Unit CoreUnit;
            public string Name;
            public DisplayKind Kind;
            public bool Friendly;
            public Vector2 Position;
            public float AltitudeKm;
            public float Heading;
            public bool HeadingKnown;
            public float Signature;
            public float DetectionKm;
            public float ScanPeriod;
            public float RwrRange;
            public float RwrCoverage;
            public bool HasModelLibrary;
            public bool Visible;
            public bool AffiliationKnown;
            public Core.RadarContactDetail Detail;
            public string Classification;
            public Core.NatoFrameKind NatoFrame;
            public Core.NatoGraphicKind NatoGraphic;
            public float LastSeen;
            public float Threat;
        }

        // 原版参数窗口在“应用”前不会改写战场单位。保留一份草稿既使取消真正可逆，
        // 也避免在滚动条/按钮的每次点击中触发传感器与交战状态的中间态。
        private sealed class ParameterDraft
        {
            public double MaxHitPoints;
            public double DetectionKm;
            public double MaxSpeedKph;
            public double AltitudeKm;
            public double SignatureScale;
            public double AccuracyMultiplier;
            public double DamageMultiplier;
            public int AutoEngagementChannels;
            public int AutoMissilesPerTarget;
            public int RadarTrackChannels;
            public int InitialCountermeasureCount;
            public double ElectronicWarfareRadiusKm;
            public double ElectronicWarfareEffect;
            public bool HasRwr;
            public bool HasEcm;
            public bool AutoControl;

            public static ParameterDraft FromUnit(Core.Unit unit)
            {
                return new ParameterDraft
                {
                    MaxHitPoints = unit.MaxHitPoints,
                    DetectionKm = unit.DetectionKm,
                    MaxSpeedKph = unit.MaxSpeedKph,
                    AltitudeKm = unit.AltitudeKm,
                    SignatureScale = unit.SignatureScale,
                    AccuracyMultiplier = unit.AccuracyMultiplier,
                    DamageMultiplier = unit.DamageMultiplier,
                    AutoEngagementChannels = unit.AutoEngagementChannels,
                    AutoMissilesPerTarget = unit.AutoMissilesPerTarget,
                    RadarTrackChannels = unit.RadarTrackChannels,
                    InitialCountermeasureCount = unit.InitialCountermeasureCount,
                    ElectronicWarfareRadiusKm = unit.ElectronicWarfareRadiusKm,
                    ElectronicWarfareEffect = unit.ElectronicWarfareEffect,
                    HasRwr = unit.HasRwr,
                    HasEcm = unit.HasEcm,
                    AutoControl = unit.AutoControl
                };
            }
        }

        private readonly struct ContourSegment
        {
            public ContourSegment(Vector2 start, Vector2 end, Color color)
            {
                Start = start;
                End = end;
                Color = color;
            }

            public Vector2 Start { get; }
            public Vector2 End { get; }
            public Color Color { get; }
        }

        /// <summary>
        /// 一条等高线的连续折线。先用 marching-squares 生成单格线段，再依共享端点
        /// 拼接为这里的折线，才能避免把相邻格独立绘制时出现“断线/乱线”的视觉效果。
        /// </summary>
        private sealed class ContourPolyline
        {
            public ContourPolyline(List<Vector2> points, Color color)
            {
                Points = points;
                Color = color;
            }

            public List<Vector2> Points { get; }
            public Color Color { get; }
        }

        private readonly List<Contact> _contacts = new List<Contact>();
        // 雷达屏、侧栏 PPI 与航迹列表常在同一帧读取同一台传感器。核心查询会遍历
        // 全部单位并做探测评估，因此按战略图快照缓存，等下一次同步时再统一失效。
        private readonly Dictionary<int, IReadOnlyList<Core.RadarContact>> _radarContactCache = new Dictionary<int, IReadOnlyList<Core.RadarContact>>();
        // PPI 上的每一个亮点还会显示地形反射/旁瓣回波。它的计算包含地形线束采样，
        // 因而必须和航迹快照共用生命周期；否则 IMGUI 的每次 Repaint 都会重复求解。
        private readonly Dictionary<int, Dictionary<string, Core.RadarRayBundlePresentation>> _radarRayBundleCache = new Dictionary<int, Dictionary<string, Core.RadarRayBundlePresentation>>();
        private Color _ink = new Color(.09f, .13f, .17f);
        private Color _paper = new Color(.97f, .97f, .94f);
        private Color _mapBackground = Color.white;
        private Color _sidebarBackground = new Color(.93f, .94f, .93f);
        private Color _blue = new Color(.08f, .34f, .73f);
        private Color _red = new Color(.73f, .12f, .12f);
        private Color _cream = new Color(.93f, .89f, .76f);
        private Color _water = new Color(.65f, .82f, .93f);
        private Texture2D _circleTexture;
        private Texture2D _natoEquipmentFrameTexture;
        private Texture2D _diamondFillTexture;
        private Texture2D _friendlyAirFillTexture;
        private Texture2D _hostileAirFillTexture;
        // 全图地形先缓存在一张纹理中。缩放和平移只修改 UV，不会重新遍历每个地形像素；
        // 只有切换预设、编辑环境或主题时才用多核心重新栅格化。
        private Texture2D _terrainMapTexture;
        private int _terrainMapFingerprint = int.MinValue;
        // 当前可见范围的 DEM 矢量等高线数。底色纹理只表达水面、树林和极浅阴影；
        // 地形轮廓本身永远由地图坐标绘制，因此缩放不会被图片插值弄糊。
        private int _terrainContourPixelCount;
        private readonly float[] _contourElevations = new float[(ContourColumns + 1) * (ContourRows + 1)];
        private readonly float[] _contourSmoothedElevations = new float[(ContourColumns + 1) * (ContourRows + 1)];
        private readonly float[] _contourSmoothingScratch = new float[(ContourColumns + 1) * (ContourRows + 1)];
        private readonly Vector2[] _contourIntersections = new Vector2[4];
        private readonly List<ContourSegment> _contourSegments = new List<ContourSegment>(ContourColumns * ContourRows * 3);
        private readonly List<ContourPolyline> _contourPolylines = new List<ContourPolyline>(256);
        private bool _contourCacheValid;
        private Vector2 _contourCacheCenter;
        private float _contourCacheViewWidth;
        private float _contourCacheMapWidth;
        private float _contourCacheMapHeight;
        private float _contourCacheWorldWidth;
        private float _contourCacheWorldHeight;
        private int _contourCacheTerrainFingerprint;
        private Contact _selected;
        private float _simulationSeconds;
        private float _accumulator;
        private float _nextContactRefreshRealtime;
        private float _simulationRate = 1f;
        private bool _showSimulationRateMenu;
        private string _customSimulationRateText = "1";
        private bool _darkMode;
        private bool _paused;
        private Vector2 _mapCenter = new Vector2(500f, 350f);
        private float _viewWidthKm = 1000f;
        private int _kindFilter;
        private GUIStyle _label;
        private GUIStyle _title;
        private GUIStyle _small;
        private GUIStyle _smallLight;
        private GUIStyle _natoGlyph;
        private GUIStyle _natoGlyphCompact;
        private ParallelRadarPipeline _radarPipeline;
        private Core.SimulationWorld _world;
        private Core.Unit _manualSource;
        private string _commandStatus = "选择一个单位查看状态；名称只会在已显示图标悬停时出现。";
        private bool _showDeploymentPanel;
        private bool _deployForDefender = true;
        private int _deploymentKindIndex;
        private Core.UnitDefinition _pendingDeployment;
        private Core.WeaponDefinition _pendingBallistic;
        private Vector2? _pendingBallisticLaunch;
        private bool _selectingBallistic;
        private Vector2 _deploymentScroll;
        private bool _showLoadoutEditor;
        private bool _sandboxExperimentalLoadout;
        private readonly Dictionary<string, int> _loadoutDraft = new Dictionary<string, int>();
        private Vector2 _loadoutScroll;
        private bool _showEnvironmentPanel;
        private bool _showBattlefieldPresetMenu;
        private Rect _battlefieldPresetMenuAnchor;
        private bool _placingEnvironment;
        private bool _environmentWeather;
        private int _battlefieldPresetIndex;
        private int _terrainTypeIndex;
        private int _weatherTypeIndex;
        private float _environmentRadiusKm = 90f;
        private float _terrainElevationKm = .8f;
        private float _forestDensity = .7f;
        private float _weatherIntensity = .65f;
        private bool _showParameterEditor;
        private Core.Unit _parameterEditingUnit;
        private ParameterDraft _parameterDraft;
        private bool _showRadarConsole;
        private bool _showSavePanel;
        private bool _showHelpPanel;
        // 原版在部署前就能查看目录条目的参数和出处；Unity 版保留一份预览，避免为了
        // 核对公开资料而必须先把单位放进战场。
        private bool _showCatalogDetails;
        private bool _showAirportLaunchEditor;
        private Core.Unit _airportLaunchEditingUnit;
        private int _airportLaunchAircraftIndex;
        private float _airportLaunchIntervalSeconds = 60f;
        private Vector2 _airportLaunchScroll;
        private Core.UnitDefinition _catalogPreviewUnit;
        private Core.WeaponDefinition _catalogPreviewBallistic;
        private Vector2 _catalogDetailsScroll;
        private string _saveSlotName = string.Empty;
        private string _externalStatePath = string.Empty;
        private string _selectedSavePath;
        private Vector2 _saveSlotScroll;
        private string _selectedRadarKey;
        private Vector2 _radarContactScroll;
        private readonly List<string> _events = new List<string>();
        private int _inspectorTab;
        private Vector2 _inspectorScroll;
        private Vector2 _parameterScroll;
        private Vector2 _helpScroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindFirstObjectByType<StrategicSandboxApp>() != null)
                return;

            var host = new GameObject("战略防空沙盒 - Unity 运行时");
            DontDestroyOnLoad(host);
            host.AddComponent<StrategicSandboxApp>();
        }

        private void Awake()
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 60;
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = _paper;
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
            }
            _radarPipeline = gameObject.AddComponent<ParallelRadarPipeline>();
            _circleTexture = CreateCircleTexture();
            _natoEquipmentFrameTexture = CreateNatoEquipmentFrameTexture();
            _diamondFillTexture = CreateDiamondFillTexture();
            _friendlyAirFillTexture = CreateFriendlyAirFillTexture();
            _hostileAirFillTexture = CreateHostileAirFillTexture();
            // 与原版一致：进入游戏先给出可自由部署的空白沙盒；演示战场仅由顶部“示例”显式载入。
            CreateEmptyWorld(Core.GameMode.Sandbox);
            _externalStatePath = CoreStatePersistence.CreateSuggestedExternalPath();
        }

        private void OnDestroy()
        {
            if (_circleTexture != null)
                Destroy(_circleTexture);
            if (_natoEquipmentFrameTexture != null)
                Destroy(_natoEquipmentFrameTexture);
            if (_diamondFillTexture != null)
                Destroy(_diamondFillTexture);
            if (_friendlyAirFillTexture != null)
                Destroy(_friendlyAirFillTexture);
            if (_hostileAirFillTexture != null)
                Destroy(_hostileAirFillTexture);
            if (_terrainMapTexture != null)
                Destroy(_terrainMapTexture);
        }

        private void Start()
        {
            foreach (var argument in Environment.GetCommandLineArgs())
            {
                if (argument == "--core-save-self-test")
                {
                    var passed = CoreStatePersistence.VerifyRoundTrip(_world, out var message);
                    Debug.Log((passed ? "UNITY CORE SAVE SELF-TEST PASSED: " : "UNITY CORE SAVE SELF-TEST FAILED: ") + message);
                    Application.Quit(passed ? 0 : 1);
                    return;
                }
                if (argument == "--full-core-self-test")
                {
                    var exitCode = Core.SelfTest.Run();
                    Debug.Log(exitCode == 0 ? "UNITY FULL CORE SELF-TEST PASSED." : "UNITY FULL CORE SELF-TEST FAILED.");
                    Application.Quit(exitCode);
                    return;
                }
                if (argument == "--extended-core-self-test")
                {
                    var exitCode = Core.EngineSelfTest.Run();
                    Debug.Log(exitCode == 0 ? "UNITY EXTENDED CORE SELF-TEST PASSED." : "UNITY EXTENDED CORE SELF-TEST FAILED.");
                    Application.Quit(exitCode);
                    return;
                }
                if (argument == "--named-save-self-test")
                {
                    var passed = CoreStatePersistence.VerifyNamedSlotRoundTrip(_world, out var message);
                    Debug.Log((passed ? "UNITY NAMED-SAVE SELF-TEST PASSED: " : "UNITY NAMED-SAVE SELF-TEST FAILED: ") + message);
                    Application.Quit(passed ? 0 : 1);
                    return;
                }
                if (argument == "--external-save-self-test")
                {
                    var passed = CoreStatePersistence.VerifyExternalPathRoundTrip(_world, out var message);
                    Debug.Log((passed ? "UNITY EXTERNAL-SAVE SELF-TEST PASSED: " : "UNITY EXTERNAL-SAVE SELF-TEST FAILED: ") + message);
                    Application.Quit(passed ? 0 : 1);
                    return;
                }
                if (argument == "--demo-self-test")
                {
                    CreateDemonstrationScenario();
                    var passed = VerifyDemonstrationScenario(out var message);
                    Debug.Log((passed ? "UNITY DEMO SELF-TEST PASSED: " : "UNITY DEMO SELF-TEST FAILED: ") + message);
                    Application.Quit(passed ? 0 : 1);
                    return;
                }
                if (argument == "--startup-self-test")
                {
                    var passed = VerifyDefaultStartupScenario(out var message);
                    Debug.Log((passed ? "UNITY STARTUP SELF-TEST PASSED: " : "UNITY STARTUP SELF-TEST FAILED: ") + message);
                    Application.Quit(passed ? 0 : 1);
                    return;
                }
                if (argument == "--unity-presentation-self-test")
                {
                    var passed = VerifyUnityPresentationFlow(out var message);
                    Debug.Log((passed ? "UNITY PRESENTATION SELF-TEST PASSED: " : "UNITY PRESENTATION SELF-TEST FAILED: ") + message);
                    Application.Quit(passed ? 0 : 1);
                    return;
                }
            }
        }

        private bool VerifyDefaultStartupScenario(out string message)
        {
            if (_world.Mode != Core.GameMode.Sandbox || _world.BattleStarted || !_world.IsPaused)
            {
                message = "默认启动不在暂停的空白沙盒阶段。";
                return false;
            }
            if (_world.Units.Count != 0 || _world.Projectiles.Count != 0 || _world.QueuedBallisticLaunches.Count != 0)
            {
                message = "默认启动不应自动部署单位、在途导弹或预置弹道导弹。";
                return false;
            }
            if (!_showDeploymentPanel)
            {
                message = "默认启动没有打开部署目录。";
                return false;
            }
            message = "默认空白沙盒与部署目录均已就绪。";
            return true;
        }

        private bool VerifyDemonstrationScenario(out string message)
        {
            if (_world.Mode != Core.GameMode.FreeBattle || _world.BattleStarted || !_world.IsPaused)
            {
                message = "示例未停在自由对抗部署阶段。";
                return false;
            }
            if (_world.Units.Find(unit => unit.IsAlive && unit.Faction == Core.Faction.Defender && unit.Definition.Kind == Core.UnitKind.Headquarters) == null)
            {
                message = "示例缺少防守方大本营。";
                return false;
            }
            var queued = _world.QueuedBallisticLaunches.Count;
            if (queued < 2)
            {
                message = "示例缺少预置中程/洲际弹道导弹。";
                return false;
            }
            _mapCenter = new Vector2(-500, WorldHeight + 500);
            _viewWidthKm = MaximumViewWidth * 1.5f;
            ClampMapCenter();
            var viewHeight = _viewWidthKm / MapAspect;
            if (_mapCenter.x - _viewWidthKm * .5f < -.01f || _mapCenter.x + _viewWidthKm * .5f > WorldWidth + .01f
                || _mapCenter.y - viewHeight * .5f < -.01f || _mapCenter.y + viewHeight * .5f > WorldHeight + .01f)
            {
                message = "地图视角未被限制在战场边界内。";
                return false;
            }
            FitViewToMap();
            if (!_world.StartFreeBattle(out var reason))
            {
                message = "示例无法开始对抗：" + reason;
                return false;
            }
            var launchedBallistics = 0;
            foreach (var projectile in _world.Projectiles)
            {
                if (projectile.IsAlive && projectile.Weapon.Role == Core.WeaponRole.Ballistic)
                    launchedBallistics++;
            }
            if (launchedBallistics != queued)
            {
                message = string.Format("开始后弹道导弹数量不符：预置 {0}，在途 {1}。", queued, launchedBallistics);
                return false;
            }
            message = string.Format("部署阶段、反导示例与 {0} 枚开局弹道导弹均通过。", launchedBallistics);
            return true;
        }

        private bool VerifyUnityPresentationFlow(out string message)
        {
            try
            {
                if (Math.Abs(GetSimulationTickSeconds(1) - .10f) > .0001f
                    || Math.Abs(GetSimulationTickSeconds(2) - .15f) > .0001f
                    || Math.Abs(GetSimulationTickSeconds(5) - .25f) > .0001f)
                {
                    message = "Unity 高倍速自适应模拟步长配置错误。";
                    return false;
                }
                if (Math.Abs(TacticalGridStepKm(800) - 50) > .01f
                    || Math.Abs(TacticalGridStepKm(801) - 100) > .01f
                    || Math.Abs(TacticalGridStepKm(1801) - 200) > .01f
                    || Math.Abs(TacticalGridStepKm(3601) - 400) > .01f)
                {
                    message = "Unity 战术网格未按可见战场尺度自适应。";
                    return false;
                }
                if (_diamondFillTexture == null || _friendlyAirFillTexture == null || _hostileAirFillTexture == null)
                {
                    message = "Unity 军标填充纹理未初始化。";
                    return false;
                }
                if (ToolbarHeightForWidth(1919) != 48 || ToolbarHeightForWidth(1280) != 86)
                {
                    message = "Unity 工具栏没有在常见窗口宽度下切换到可用布局。";
                    return false;
                }
                var compactMapViewport = MapViewportForScreen(1280, 720);
                if (Math.Abs(compactMapViewport.y - 100) > .01f || Math.Abs(compactMapViewport.height - 604) > .01f)
                {
                    message = "Unity 紧凑工具栏没有同步更新地图视口。";
                    return false;
                }
                if (Math.Abs(SensorDisplayHeight(new Rect(0, 0, 358, 604)) - 255) > .01f)
                {
                    message = "Unity 紧凑窗口没有为雷达屏和图例预留可用高度。";
                    return false;
                }
                SetSimulationRate(50);
                if (Math.Abs(_simulationRate - 50) > .001 || _showSimulationRateMenu)
                {
                    message = "Unity 倍速下拉菜单无法选择 50× 预设。";
                    return false;
                }
                SetSimulationRate(17.5f);
                if (Math.Abs(_simulationRate - 17.5f) > .001)
                {
                    message = "Unity 倍速下拉菜单无法应用自定义倍速。";
                    return false;
                }
                ToggleDarkMode();
                if (!_darkMode || _terrainMapFingerprint != int.MinValue)
                {
                    message = "Unity 深色模式没有刷新主题或地形纹理缓存。";
                    return false;
                }
                ToggleDarkMode();
                var catalogPreview = BuildCatalogUnitDetails(Core.DataCatalog.GetUnit("su7bkl"));
                var ballisticPreview = BuildCatalogBallisticDetails(Core.DataCatalog.GetWeapon("df41"));
                if (!catalogPreview.Contains("NR-30") || !catalogPreview.Contains(Core.DataCatalog.GetUnit("su7bkl").PublicSourceUrl)
                    || !ballisticPreview.Contains("直接指定发射点与目标") || !ballisticPreview.Contains(Core.DataCatalog.GetWeapon("df41").PublicSourceUrl))
                {
                    message = "Unity 部署前目录资料没有显示默认挂载、规则或公开来源。";
                    return false;
                }
                if (NatoGraphicLabel(Core.NatoGraphicKind.FixedWingFighter) != "F"
                    || NatoGraphicLabel(Core.NatoGraphicKind.FixedWingFighterBomber) != "F/B"
                    || NatoGraphicLabel(Core.NatoGraphicKind.CommandAndControl) != "C2"
                    || NatoGraphicLabel(Core.NatoGraphicKind.ElectronicWarfare) != "EW"
                    || !UsesVectorFixedWingGraphic(Core.NatoGraphicKind.FixedWingFighter)
                    || !UsesVectorFixedWingGraphic(Core.NatoGraphicKind.FixedWingAttack)
                    || !UsesVectorFixedWingGraphic(Core.NatoGraphicKind.FixedWingFighterBomber)
                    || !UsesVectorFixedWingGraphic(Core.NatoGraphicKind.FixedWingBomber)
                    || !UsesVectorFixedWingGraphic(Core.NatoGraphicKind.FixedWingAew)
                    || !UsesVectorFixedWingGraphic(Core.NatoGraphicKind.FixedWingElectronicWarfare)
                    || !UsesVectorGroundFunctionalGraphic(Core.NatoGraphicKind.CommandAndControl)
                    || !UsesVectorGroundFunctionalGraphic(Core.NatoGraphicKind.ElectronicWarfare)
                    || !UsesInfrastructureStatus(DisplayKind.Airport)
                    || !UsesInfrastructureStatus(DisplayKind.Headquarters)
                    || UsesInfrastructureStatus(DisplayKind.Radar))
                {
                    message = "Unity 未保留公开军标功能分类或固定翼功能图形。";
                    return false;
                }
                foreach (var definition in Core.DataCatalog.Units)
                {
                    var symbol = Core.NatoSymbology.ForDefinition(definition);
                    if (!Core.NatoSymbology.HasCompleteUnitMapping(definition) || !CanRenderUnitGraphic(symbol.Graphic))
                    {
                        message = "Unity 缺少单位军标映射或绘制路径：" + definition.Name;
                        return false;
                    }
                }
                CreateEmptyWorld(Core.GameMode.FreeBattle);
                RecordEvent("[0.0 分] 部署阶段历史记录测试。");
                var deploymentEventsBeforeRejectedStart = _events.ToArray();
                ToggleSimulation();
                if (_world.BattleStarted || !_events.SequenceEqual(deploymentEventsBeforeRejectedStart))
                {
                    message = "Unity 在自由对抗开战条件不满足时错误清除了部署日志。";
                    return false;
                }
                CreateEmptyWorld(Core.GameMode.Sandbox);
                var tacticalTerrainPreset = Core.DataCatalog.BattlefieldPresets.Single(candidate => candidate.Id == "caucasus_mountains");
                if (!_world.ApplyBattlefieldPreset(tacticalTerrainPreset, out var tacticalTerrainReason))
                {
                    message = "Unity 无法应用高加索实地战区预设：" + tacticalTerrainReason;
                    return false;
                }
                var tacticalProfile = _world.ActiveTerrainProfile;
                if (tacticalProfile == null || tacticalProfile.Width < 1024 || tacticalProfile.Height < 1024)
                {
                    message = "Unity 未加载高分辨率离线 DEM 战术地形。";
                    return false;
                }
                foreach (var profileId in new[]
                         {
                             "russia_ukraine_theater", "caucasus_mountains", "english_channel"
                         })
                {
                    if (!Core.TerrainProfiles.TryGet(profileId, out var profile) || profile == null
                        || profile.Width < 1024 || profile.Height < 1024)
                    {
                        message = "Unity 缺少高分辨率 DEM 战术地形资源：" + profileId;
                        return false;
                    }
                }

                var channelIndex = Core.DataCatalog.BattlefieldPresets
                    .Select((preset, index) => new { preset, index })
                    .Single(item => item.preset.Id == "english_channel").index;
                _showBattlefieldPresetMenu = true;
                ApplyBattlefieldPresetFromMenu(channelIndex);
                if (_showBattlefieldPresetMenu || _battlefieldPresetIndex != channelIndex
                    || _world.ActiveTerrainProfile?.Id != "english_channel")
                {
                    message = "Unity 地图下拉选择没有应用英吉利海峡 DEM 或没有在选择后关闭。";
                    return false;
                }
                if (!_world.ApplyBattlefieldPreset(tacticalTerrainPreset, out tacticalTerrainReason))
                {
                    message = "Unity 无法从下拉菜单地图返回高加索实地战区：" + tacticalTerrainReason;
                    return false;
                }

                var tacticalMap = new Rect(0, 0, 1200, 700);
                var tacticalFingerprint = GetTerrainFingerprint();
                RebuildContourCache(tacticalMap, tacticalFingerprint);
                EnsureTerrainMapTexture(tacticalFingerprint);
                if (!_contourCacheValid || _contourSegments.Count < 720 || !HasStableContourPolylines() || _terrainMapTexture == null
                    || _terrainMapTexture.width != TerrainMapTextureSize || _terrainMapTexture.filterMode != FilterMode.Point)
                {
                    message = "Unity 未能生成足够密度的 DEM 矢量等高线；实际线段数：" + _contourSegments.Count
                              + "，缓存=" + _contourCacheValid
                              + "，折线有效=" + HasStableContourPolylines()
                              + "，" + DescribeContourIntegrity()
                              + "，地形纹理=" + (_terrainMapTexture == null ? "空" : _terrainMapTexture.width + " / " + _terrainMapTexture.filterMode) + "。";
                    return false;
                }
                var fixedContourSegmentCount = _contourSegments.Count;
                _viewWidthKm = Mathf.Max(MinimumViewWidth, MaximumViewWidth * .56f);
                _mapCenter = new Vector2(WorldWidth * .69f, WorldHeight * .38f);
                ClampMapCenter();
                if (NeedsContourRebuild(tacticalMap, tacticalFingerprint)
                    || _contourSegments.Count != fixedContourSegmentCount
                    || !HasStableContourPolylines())
                {
                    message = "Unity 平移或缩放镜头时重新采样了等高线，可能导致线条跳变或消失。";
                    return false;
                }
                var clipStart = new Vector2(-40, 80);
                var clipEnd = new Vector2(180, 80);
                var clipBounds = new Rect(0, 0, 120, 120);
                if (!TryClipLineToRect(clipBounds, ref clipStart, ref clipEnd)
                    || Mathf.Abs(clipStart.x) > .01f || Mathf.Abs(clipEnd.x - 120) > .01f)
                {
                    message = "Unity 等高线没有被裁切在地图视口内。";
                    return false;
                }

                CreateEmptyWorld(Core.GameMode.Sandbox);
                if (!_world.AddTerrainZone(Core.TerrainSurface.Highland, 500, 350, 220, 1.1, 0, out var contourReason))
                {
                    message = "Unity 等高线缓存测试无法添加高地：" + contourReason;
                    return false;
                }
                var contourMap = new Rect(0, 0, 1200, 700);
                var contourFingerprint = GetTerrainFingerprint();
                RebuildContourCache(contourMap, contourFingerprint);
                if (!_contourCacheValid || _contourSegments.Count == 0 || !HasStableContourPolylines() || NeedsContourRebuild(contourMap, contourFingerprint))
                {
                    message = "Unity 等高线缓存未生成或未能复用。";
                    return false;
                }
                EnsureTerrainMapTexture(contourFingerprint);
                if (_terrainMapTexture == null || _terrainMapFingerprint != contourFingerprint || _terrainContourPixelCount != _contourSegments.Count)
                {
                    message = "Unity 未能生成与 DEM 矢量等高线同步的战术底色缓存。";
                    return false;
                }
                var airport = _world.Deploy(Core.DataCatalog.GetUnit("airport"), Core.Faction.Defender, 120, 330, out var airportReason);
                var radar = _world.Deploy(Core.DataCatalog.GetUnit("fps132"), Core.Faction.Defender, 170, 330, out var radarReason);
                var radarConsoleUnit = _world.Deploy(Core.DataCatalog.GetUnit("tunguska"), Core.Faction.Defender, 195, 330, out var radarConsoleReason);
                var plane = _world.Deploy(Core.DataCatalog.GetUnit("f16c"), Core.Faction.Defender, 130, 330, out var planeReason);
                var electronicWarfare = _world.Deploy(Core.DataCatalog.GetUnit("koral_ew"), Core.Faction.Defender, 210, 330, out var ewReason);
                var hostileAircraft = _world.Deploy(Core.DataCatalog.GetUnit("su27"), Core.Faction.Attacker, 260, 330, out var hostileAircraftReason);
                if (airport == null || radar == null || radarConsoleUnit == null || plane == null || electronicWarfare == null || hostileAircraft == null)
                {
                    message = "演示界面流测试无法部署基础单位：" + airportReason + radarReason + radarConsoleReason + planeReason + ewReason + hostileAircraftReason;
                    return false;
                }
                var planeAzimuth = ResolveDisplayRadarAzimuthDegrees(plane);
                if (!UsesForwardRadarSector(plane) || Mathf.Abs(planeAzimuth - 120) > .01f
                    || !IsInsideDisplayRadarSector(CoreBearingToGui((float)plane.HeadingDegrees), (float)plane.HeadingDegrees, planeAzimuth)
                    || IsInsideDisplayRadarSector(CoreBearingToGui((float)plane.HeadingDegrees + 180), (float)plane.HeadingDegrees, planeAzimuth))
                {
                    message = "Unity 将普通飞机机载雷达错误显示为全向，或前向扇区方位计算错误。";
                    return false;
                }
                SynchronizeCoreContacts();
                var airportContact = _contacts.Find(contact => contact.CoreUnit == airport);
                if (airportContact == null || airportContact.Kind != DisplayKind.Airport)
                {
                    message = "Unity 将机场错误归类为防空或通用地面单位。";
                    return false;
                }
                OpenAirportLaunchEditor(airport);
                if (!_showAirportLaunchEditor || _airportLaunchEditingUnit != airport || !IsMapInputBlockedByOverlay)
                {
                    message = "Unity 机场无限制起飞计划窗口未正确打开为模态面板。";
                    return false;
                }
                CloseSidebarOverlays();
                _kindFilter = 7;
                if (!MatchesKindFilter(airportContact) || _contacts.Any(contact => contact.CoreUnit != airport && MatchesKindFilter(contact)))
                {
                    message = "Unity 机场类型筛选没有只保留机场单位。";
                    return false;
                }
                _kindFilter = 0;
                var firstRadarSnapshot = GetCachedRadarContacts(radar);
                if (!ReferenceEquals(firstRadarSnapshot, GetCachedRadarContacts(radar)))
                {
                    message = "Unity 雷达屏没有复用同一战略快照，可能造成重复探测开销。";
                    return false;
                }
                var hostileRadarContact = firstRadarSnapshot.FirstOrDefault(contact => contact.Key == "U:" + hostileAircraft.Id);
                if (hostileRadarContact == null)
                {
                    message = "Unity 雷达屏缓存测试未能建立敌机航迹。";
                    return false;
                }
                var firstRayBundle = GetCachedRadarRayBundle(radar, hostileRadarContact);
                if (!ReferenceEquals(firstRayBundle, GetCachedRadarRayBundle(radar, hostileRadarContact)))
                {
                    message = "Unity 雷达屏没有复用同一航迹的反射线束缓存。";
                    return false;
                }
                OpenLoadoutEditor(radar);
                if (_showLoadoutEditor)
                {
                    message = "Unity 不应为非飞行单位开放挂载编辑。";
                    return false;
                }

                var deployedBeforeModeSwitch = _world.Units.Count;
                // 模式切换不能把上一个菜单遗留的“待部署”点击解释为地图操作；否则进入
                // 自由对抗后左键现有单位也会被部署工具吞掉，只能先手动取消部署。
                _pendingDeployment = Core.DataCatalog.GetUnit("tunguska");
                _pendingBallistic = Core.DataCatalog.GetWeapon("df21");
                _pendingBallisticLaunch = new Vector2(200, 330);
                _placingEnvironment = true;
                SwitchMode(Core.GameMode.FreeBattle);
                if (_world.Mode != Core.GameMode.FreeBattle || _world.BattleStarted || !_world.IsPaused || _world.Units.Count != deployedBeforeModeSwitch
                    || !_world.Units.Contains(radar) || !_world.Units.Contains(plane)
                    || _pendingDeployment != null || _pendingBallistic != null || _pendingBallisticLaunch.HasValue || _placingEnvironment)
                {
                    message = "Unity 模式切换未清除遗留部署操作，或错误地改变了已有部署。";
                    return false;
                }
                TogglePlayerFaction();
                if (_world.PlayerFaction != Core.Faction.Attacker)
                {
                    message = "Unity 未能在部署阶段切换指挥阵营。";
                    return false;
                }
                TogglePlayerFaction();
                SwitchMode(Core.GameMode.Sandbox);
                if (_world.Mode != Core.GameMode.Sandbox || !_world.IsPaused || _world.Units.Count != deployedBeforeModeSwitch)
                {
                    message = "Unity 切回沙盒时没有保留已有战场。";
                    return false;
                }

                var radarDetectionBeforeEditor = radar.DetectionKm;
                var radarAutomaticBeforeEditor = radar.AutoControl;
                OpenParameterEditor(radar);
                if (!_showParameterEditor || _parameterDraft == null || !IsMapInputBlockedByOverlay)
                {
                    message = "Unity 参数编辑窗口未正确建立模态草稿。";
                    return false;
                }
                _parameterDraft.DetectionKm = Math.Min(2000, radarDetectionBeforeEditor + 37);
                _parameterDraft.AutoControl = !radarAutomaticBeforeEditor;
                CancelParameterEditor();
                if (Math.Abs(radar.DetectionKm - radarDetectionBeforeEditor) > .001 || radar.AutoControl != radarAutomaticBeforeEditor)
                {
                    message = "Unity 取消参数编辑后仍改写了单位。";
                    return false;
                }

                radar.HitPoints = radar.MaxHitPoints * .5;
                var radarMaximumBeforeApply = radar.MaxHitPoints;
                OpenParameterEditor(radar);
                _parameterDraft.MaxHitPoints = Math.Min(10000, radarMaximumBeforeApply + 500);
                _parameterDraft.DetectionKm = Math.Min(2000, radarDetectionBeforeEditor + 31);
                _parameterDraft.RadarTrackChannels = 61;
                _parameterDraft.AutoEngagementChannels = 14;
                _parameterDraft.AutoMissilesPerTarget = 1;
                _parameterDraft.AutoControl = true;
                if (!ApplyParameterEditor() || Math.Abs(radar.HitPoints / radar.MaxHitPoints - .5) > .001
                    || radar.RadarTrackChannels != 61 || radar.AutoEngagementChannels != 14 || radar.AutoMissilesPerTarget != 1)
                {
                    message = "Unity 参数编辑应用没有保留原版耐久比例或交战参数。";
                    return false;
                }
                if (!TryOpenRadarConsole(radarConsoleUnit) || !_showRadarConsole || _selected == null || _selected.CoreUnit != radarConsoleUnit)
                {
                    message = "Unity 雷达控制台无法通过受控防空系统打开。";
                    return false;
                }
                _selectedRadarKey = "self-test-track";
                CloseRadarConsole();
                if (_showRadarConsole || _selectedRadarKey != null)
                {
                    message = "Unity 雷达控制台无法完整关闭并释放选择状态。";
                    return false;
                }

                electronicWarfare.ElectronicWarfareRadiusKm = 333;
                electronicWarfare.ElectronicWarfareEffect = .42;
                plane.InitialCountermeasureCount = 88;
                plane.CountermeasureCount = 47;
                plane.RwrBearingResolution = Core.RwrBearingResolution.TwentyFourDirections;
                plane.RwrCoverageDegrees = 360;
                Core.SimulationWorld.EnsureRwrProfile(plane);
                if (!_world.TrySetSandboxExperimentalLoadout(plane, new[] { new Core.LoadoutEntry("r77", 20) }, out var experimentalReason))
                {
                    message = "Unity 沙盒实验挂载无法应用：" + experimentalReason;
                    return false;
                }
                var manualTarget = _world.Deploy(Core.DataCatalog.GetUnit("tunguska"), Core.Faction.Attacker, 260, 330, out var manualTargetReason);
                if (manualTarget == null || !IssueManualAttack(radar, manualTarget, out _) || radar.ManualTargetId != manualTarget.Id)
                {
                    message = "Unity 地图右键等价的手动目标命令无法保留。" + manualTargetReason;
                    return false;
                }
                radar.ManualTargetId = null;

                SynchronizeCoreContacts();
                _selected = _contacts.Find(contact => contact.CoreUnit == radar);
                CloneSelected(radar);
                var radarClone = _world.Units.LastOrDefault(unit => unit.Id != radar.Id && unit.Definition.Id == radar.Definition.Id && Math.Abs(unit.X - (radar.X + 12)) < .01 && Math.Abs(unit.Y - (radar.Y + 12)) < .01);
                if (radarClone == null || radarClone.RadarTrackChannels != 61 || radarClone.AutoEngagementChannels != 14 || radarClone.AutoMissilesPerTarget != 1)
                {
                    message = "Unity 复制单位未保留雷达或自动交战参数。";
                    return false;
                }

                _selected = _contacts.Find(contact => contact.CoreUnit == electronicWarfare);
                CloneSelected(electronicWarfare);
                var ewClone = _world.Units.LastOrDefault(unit => unit.Id != electronicWarfare.Id && unit.Definition.Id == electronicWarfare.Definition.Id && Math.Abs(unit.X - (electronicWarfare.X + 12)) < .01 && Math.Abs(unit.Y - (electronicWarfare.Y + 12)) < .01);
                if (ewClone == null || Math.Abs(ewClone.ElectronicWarfareRadiusKm - 333) > .01 || Math.Abs(ewClone.ElectronicWarfareEffect - .42) > .001)
                {
                    message = "Unity 复制单位未保留电子战参数。";
                    return false;
                }

                _selected = _contacts.Find(contact => contact.CoreUnit == plane);
                OpenLoadoutEditor(plane);
                if (!_showLoadoutEditor || !_sandboxExperimentalLoadout || !_loadoutDraft.TryGetValue("r77", out var r77Count) || r77Count != 20)
                {
                    message = "Unity 挂载编辑器未识别现有实验挂载。";
                    return false;
                }
                ResetLoadoutDraftToDefault(plane);
                if (_loadoutDraft.Count != plane.Definition.DefaultLoadout.Count
                    || plane.Definition.DefaultLoadout.Any(entry => !_loadoutDraft.TryGetValue(entry.WeaponId, out var count) || count != entry.Count))
                {
                    message = "Unity 挂载编辑器无法恢复资料库默认挂载。";
                    return false;
                }
                OpenLoadoutEditor(plane);
                if (!_sandboxExperimentalLoadout || !_loadoutDraft.TryGetValue("r77", out r77Count) || r77Count != 20)
                {
                    message = "Unity 恢复默认草稿错误地改写了已部署飞机。";
                    return false;
                }
                CloneSelected(plane);
                var planeClone = _world.Units.LastOrDefault(unit => unit.Id != plane.Id && unit.Definition.Id == plane.Definition.Id && Math.Abs(unit.X - (plane.X + 12)) < .01 && Math.Abs(unit.Y - (plane.Y + 12)) < .01);
                if (planeClone == null || planeClone.InitialCountermeasureCount != 88 || planeClone.CountermeasureCount != 47
                    || planeClone.Loadout.Count != 1 || planeClone.Loadout[0].Definition.Id != "r77" || planeClone.Loadout[0].InitialCount != 20)
                {
                    message = "Unity 复制飞机未保留干扰弹或实验挂载。";
                    return false;
                }

                _showDeploymentPanel = true;
                _showLoadoutEditor = true;
                _showEnvironmentPanel = true;
                _showParameterEditor = true;
                _showRadarConsole = true;
                _showSavePanel = true;
                _showHelpPanel = true;
                _showCatalogDetails = true;
                _showAirportLaunchEditor = true;
                CloseSidebarOverlays();
                if (_showDeploymentPanel || _showLoadoutEditor || _showEnvironmentPanel || _showParameterEditor || _showRadarConsole || _showSavePanel || _showHelpPanel || _showCatalogDetails || _showAirportLaunchEditor)
                {
                    message = "Unity 侧栏面板未能互斥关闭。";
                    return false;
                }

                var headquarters = _world.Deploy(Core.DataCatalog.GetUnit("hq"), Core.Faction.Defender, 88, 330, out var headquartersReason);
                var opposingUnit = _world.Deploy(Core.DataCatalog.GetUnit("tunguska"), Core.Faction.Attacker, 270, 330, out var opposingReason);
                if (headquarters == null || opposingUnit == null)
                {
                    message = "自由对抗控制权限测试无法部署单位：" + headquartersReason + opposingReason;
                    return false;
                }
                SwitchMode(Core.GameMode.FreeBattle);
                _selected = _contacts.Find(contact => contact.CoreUnit == radar);
                _showRadarConsole = true;
                _showParameterEditor = true;
                _showLoadoutEditor = true;
                _pendingDeployment = Core.DataCatalog.GetUnit("tunguska");
                ToggleSimulation();
                if (!_world.BattleStarted)
                {
                    message = "自由对抗控制权限测试无法开始：" + _commandStatus;
                    return false;
                }
                if (_showRadarConsole || _showParameterEditor || _showLoadoutEditor || _showDeploymentPanel || _pendingDeployment != null || _pendingBallistic != null || _pendingBallisticLaunch.HasValue || _placingEnvironment)
                {
                    message = "自由对抗开始后仍保留了部署阶段控制或待部署地图操作。";
                    return false;
                }
                if (_events.Any(entry => entry.Contains(opposingUnit.Label)))
                {
                    message = "Unity 自由对抗事件日志泄露了敌方部署或行动。";
                    return false;
                }
                if (!CanControlUnit(radar) || CanControlUnit(opposingUnit))
                {
                    message = "Unity 自由对抗没有正确限制非指挥阵营控制权。";
                    return false;
                }
                _selected = _contacts.Find(contact => contact.CoreUnit == opposingUnit);
                SynchronizeCoreContacts();
                if (_selected == null || !_selected.Friendly || _selected.CoreUnit == opposingUnit)
                {
                    message = "Unity 自由对抗仍保留了敌方单位的完整选择状态。";
                    return false;
                }
                foreach (var enemyTrack in _contacts.Where(contact => !contact.Friendly))
                {
                    if (CanRenderFullUnitState(enemyTrack)
                        || (enemyTrack.Detail != Core.RadarContactDetail.Identified && enemyTrack.HeadingKnown))
                    {
                        message = "Unity 战争迷雾泄露了敌方单位状态或未识别航向。";
                        return false;
                    }
                }
                SwitchMode(Core.GameMode.Sandbox);
                if (_world.Mode != Core.GameMode.FreeBattle)
                {
                    message = "Unity 允许在进行中的自由对抗中切换模式。";
                    return false;
                }

                ClearWorld();
                if (_world.Units.Count != 0 || _world.Projectiles.Count != 0 || _world.QueuedBallisticLaunches.Count != 0
                    || !_world.IsPaused || !_paused || Math.Abs(_world.ElapsedSimulationSeconds) > .001 || _selected != null)
                {
                    message = "Unity 工具栏清空未将动态战场与本地选择状态复位。";
                    return false;
                }

                message = "高倍速节流、战术网格、DEM 驱动的矢量等高线、离线高分辨率实地高程、目录公开资料、模式保留、右键手动目标、参数编辑、沙盒实验挂载、复制、工具栏清空、侧栏互斥、地图下拉选择与自由对抗控制权限均通过。";
                return true;
            }
            catch (Exception exception)
            {
                message = exception.Message;
                return false;
            }
        }

        private void CreateDemonstrationScenario()
        {
            SetWorld(new Core.SimulationWorld(7919)
            {
                Mode = Core.GameMode.FreeBattle,
                PlayerFaction = Core.Faction.Defender,
                IsPaused = true
            });
            var preset = Core.DataCatalog.BattlefieldPresets[0];
            foreach (var candidate in Core.DataCatalog.BattlefieldPresets)
            {
                if (candidate.Id == "medium_valley")
                {
                    preset = candidate;
                    break;
                }
            }
            _world.ApplyBattlefieldPreset(preset, out _);

            var headquarters = _world.Deploy(Core.DataCatalog.GetUnit("hq"), Core.Faction.Defender, 125, 420, out _);
            DeployCore("airport", Core.Faction.Defender, 170, 625, 0);
            DeployCore("fps132", Core.Faction.Defender, 245, 245, 0);
            DeployCore("gmd_fire_control", Core.Faction.Defender, 240, 420, 0);
            DeployCore("patriot_pac3", Core.Faction.Defender, 210, 505, 0);
            DeployCore("91n6e", Core.Faction.Defender, 370, 305, 0);
            DeployCore("s400", Core.Faction.Defender, 390, 270, 0);
            DeployCore("e3_sentry", Core.Faction.Defender, 300, 190, 40);
            DeployCore("krasukha4", Core.Faction.Defender, 285, 345, 0);
            DeployCore("airport", Core.Faction.Attacker, 1030, 620, 0);
            DeployCore("su34", Core.Faction.Attacker, 930, 255, 220);
            DeployCore("b52h", Core.Faction.Attacker, 1005, 500, 210);
            if (headquarters != null)
            {
                _world.QueueBallisticLaunch(Core.DataCatalog.GetWeapon("df21"), Core.Faction.Attacker, 1110, 420, headquarters, out _);
                _world.QueueBallisticLaunch(Core.DataCatalog.GetWeapon("minuteman3"), Core.Faction.Attacker, 1150, 470, headquarters, out _);
            }

            _paused = true;
            _accumulator = 0;
            _simulationSeconds = 0;
            FitViewToMap();
            _showDeploymentPanel = true;
            _showLoadoutEditor = false;
            _showEnvironmentPanel = false;
            _showParameterEditor = false;
            _showRadarConsole = false;
            _showSavePanel = false;
            _showHelpPanel = false;
            _commandStatus = "示例战场已生成：点击“开始”后，预置中程与洲际弹道导弹将直接发射；防守方反导网与机场已部署。";
            SynchronizeCoreContacts();
        }

        private void DeployCore(string definitionId, Core.Faction faction, double x, double y, double heading)
        {
            var unit = _world.Deploy(Core.DataCatalog.GetUnit(definitionId), faction, x, y, out _);
            if (unit != null)
                unit.HeadingDegrees = heading;
        }

        private void CreateEmptyWorld(Core.GameMode mode)
        {
            SetWorld(new Core.SimulationWorld(7919)
            {
                Mode = mode,
                PlayerFaction = Core.Faction.Defender,
                IsPaused = true
            });
            _world.SetBattlefieldSize(1000, 700);
            _contacts.Clear();
            _selected = null;
            _manualSource = null;
            _pendingDeployment = null;
            _pendingBallistic = null;
            _pendingBallisticLaunch = null;
            _placingEnvironment = false;
            _showEnvironmentPanel = false;
            _paused = true;
            _simulationSeconds = 0;
            FitViewToMap();
            _showDeploymentPanel = true;
            _showHelpPanel = false;
            _commandStatus = mode == Core.GameMode.Sandbox
                ? "已创建沙盒：可不受数量限制部署任意阵营单位。"
                : "已创建自由对抗：放置防守方大本营及进攻方单位后开始。";
        }

        // 原版的模式选择器会保留当前的战场，而不是把已经部署的单位重置掉。
        // Unity 版也按这一约定转换：只有正在进行的自由对抗才锁定模式。
        private void SwitchMode(Core.GameMode desiredMode)
        {
            if (_world == null)
            {
                CreateEmptyWorld(desiredMode);
                return;
            }

            if (_world.BattleStarted && desiredMode != _world.Mode)
            {
                _commandStatus = "对抗进行中，不能切换模式；请清空战场后切换。";
                return;
            }

            if (_world.Mode == desiredMode)
            {
                if (desiredMode == Core.GameMode.FreeBattle && !_world.BattleStarted)
                {
                    // 再次点击“自由对抗”视为回到选择/指挥状态，而不是保留一个隐藏的
                    // 部署工具继续截获地图左键。
                    CancelPendingMapAction(announce: false);
                    CloseSidebarOverlays();
                }
                _commandStatus = desiredMode == Core.GameMode.Sandbox
                    ? "当前已是沙盒模式；可在部署面板清空或继续编辑现有战场。"
                    : "当前已是自由对抗部署阶段；已清除待部署操作，可选择现有单位或重新打开部署面板。";
                return;
            }

            _world.Mode = desiredMode;
            _world.IsPaused = true;
            _paused = true;
            // 切换模式的菜单动作必须拥有地图工具的输入焦点。保留待部署单位/弹道导弹
            // 会让下一次左键仍然被部署分支提前消费，造成“自由对抗不能选择单位”的假死。
            CancelPendingMapAction(announce: false);
            CloseSidebarOverlays();
            SynchronizeCoreContacts();
            _commandStatus = desiredMode == Core.GameMode.Sandbox
                ? "已切换为沙盒：已部署单位和环境均已保留，可继续编辑。"
                : "已切换为自由对抗：已部署单位和环境均已保留；开始后部署将锁定。";
        }

        private void TogglePlayerFaction()
        {
            if (_world.Mode == Core.GameMode.FreeBattle && _world.BattleStarted)
            {
                _commandStatus = "自由对抗已开始，指挥阵营已锁定。";
                return;
            }

            _world.PlayerFaction = _world.PlayerFaction == Core.Faction.Defender
                ? Core.Faction.Attacker
                : Core.Faction.Defender;
            _commandStatus = _world.PlayerFaction == Core.Faction.Defender
                ? "已选择蓝方作为指挥阵营。"
                : "已选择红方作为指挥阵营。";
            SynchronizeCoreContacts();
        }

        private void SetWorld(Core.SimulationWorld world)
        {
            if (_world != null)
                _world.LogAdded -= RecordEvent;
            _world = world;
            _events.Clear();
            _radarContactCache.Clear();
            _radarRayBundleCache.Clear();
            _world.LogAdded += RecordEvent;
            _nextContactRefreshRealtime = 0;
            _contourCacheValid = false;
            _contourSegments.Clear();
        }

        private void RecordEvent(string message)
        {
            // 核心事件是完整仿真日志，不能在自由对抗中原样投射到指挥界面，否则会
            // 通过敌方发射/命中记录绕过传感器与战争迷雾。玩家的直接操作仍由状态栏
            // 反馈；事件页只保留不含目标情报的开局与结局提示。
            if (_world != null && _world.UsesFogOfWar)
            {
                var isStartNotice = message.Contains("自由对抗开始");
                var isOutcomeNotice = !string.IsNullOrWhiteSpace(_world.Outcome) && message.Contains(_world.Outcome);
                if (!isStartNotice && !isOutcomeNotice)
                    return;
            }
            _events.Insert(0, message);
            while (_events.Count > 160)
                _events.RemoveAt(_events.Count - 1);
        }

        private void SynchronizeCoreContacts()
        {
            _radarContactCache.Clear();
            _radarRayBundleCache.Clear();
            var selectedId = _selected == null || _selected.CoreUnit == null ? -1 : _selected.CoreUnit.Id;
            _contacts.Clear();
            foreach (var unit in _world.Units)
            {
                if (!unit.IsAlive)
                    continue;
                var friendly = unit.Faction == _world.PlayerFaction;
                var playerContact = _world.GetPlayerUnitContact(unit);
                // 在自由对抗的战争迷雾中，绝不把内部 Unit 直接投射到地图：尚未发现的敌方
                // 不进显示列表，已发现的敌方则严格使用核心给出的航迹坐标、名称和信息等级。
                if (playerContact == null)
                    continue;
                var displayKind = ToDisplayKind(unit, friendly, playerContact);
                var useActualNatoSymbol = friendly || playerContact.Detail == Core.RadarContactDetail.Identified;
                var nato = useActualNatoSymbol ? Core.NatoSymbology.ForUnit(unit) : null;
                var threat = 0f;
                if (friendly && unit.HasRwr)
                {
                    foreach (var warning in _world.GetRwrThreats(unit))
                        threat = Mathf.Max(threat, (float)warning.HitChanceFactor);
                }
                _contacts.Add(new Contact
                {
                    CoreUnit = unit,
                    Name = playerContact.Label,
                    Kind = displayKind,
                    Friendly = friendly,
                    Position = new Vector2((float)playerContact.X, (float)playerContact.Y),
                    AltitudeKm = (float)playerContact.AltitudeKm,
                    Heading = friendly || playerContact.Detail == Core.RadarContactDetail.Identified ? (float)unit.HeadingDegrees : 0f,
                    HeadingKnown = friendly || playerContact.Detail == Core.RadarContactDetail.Identified,
                    Signature = (float)unit.SignatureScale,
                    DetectionKm = friendly ? (float)unit.DetectionKm : 0f,
                    ScanPeriod = friendly ? (float)Math.Max(.5, unit.Definition.RadarRotationPeriodSeconds <= 0 ? 5 : unit.Definition.RadarRotationPeriodSeconds) : 0f,
                    RwrRange = friendly ? (float)unit.RwrDetectionKm : 0f,
                    RwrCoverage = friendly ? (float)unit.RwrCoverageDegrees : 0f,
                    HasModelLibrary = friendly && unit.RwrEmitterRecognition == Core.RwrEmitterRecognition.Model,
                    Visible = true,
                    AffiliationKnown = friendly || playerContact.Faction.HasValue,
                    Detail = playerContact.Detail,
                    Classification = playerContact.Classification,
                    NatoFrame = nato == null && (displayKind == DisplayKind.Aircraft || displayKind == DisplayKind.HostileAircraft || displayKind == DisplayKind.Helicopter)
                        ? Core.NatoFrameKind.Air
                        : nato == null ? Core.NatoFrameKind.None : nato.Frame,
                    NatoGraphic = nato == null ? Core.NatoGraphicKind.Unknown : nato.Graphic,
                    LastSeen = (float)(_world.ElapsedSimulationSeconds - playerContact.AgeSeconds),
                    Threat = threat
                });
            }
            var preservedSelection = _contacts.Find(contact => contact.CoreUnit.Id == selectedId);
            if (_world.UsesFogOfWar && preservedSelection != null && !preservedSelection.Friendly)
                preservedSelection = null;
            _selected = preservedSelection
                ?? (_world.UsesFogOfWar ? _contacts.FirstOrDefault(contact => contact.Friendly) : _contacts.FirstOrDefault());
        }

        private IReadOnlyList<Core.RadarContact> GetCachedRadarContacts(Core.Unit controller)
        {
            if (controller == null || !controller.IsAlive)
                return Array.Empty<Core.RadarContact>();
            if (_radarContactCache.TryGetValue(controller.Id, out var cached))
                return cached;
            var contacts = _world.GetRadarContacts(controller);
            _radarContactCache[controller.Id] = contacts;
            return contacts;
        }

        private Core.RadarRayBundlePresentation GetCachedRadarRayBundle(Core.Unit controller, Core.RadarContact contact)
        {
            if (!_radarRayBundleCache.TryGetValue(controller.Id, out var bundles))
            {
                bundles = new Dictionary<string, Core.RadarRayBundlePresentation>(StringComparer.Ordinal);
                _radarRayBundleCache[controller.Id] = bundles;
            }
            if (bundles.TryGetValue(contact.Key, out var cached))
                return cached;

            var computed = _world.GetRadarRayBundlePresentation(
                controller, contact.X, contact.Y, contact.AltitudeKm, !contact.IsBallistic);
            bundles[contact.Key] = computed;
            return computed;
        }

        private static DisplayKind ToDisplayKind(Core.Unit unit, bool friendly, Core.RadarContact playerContact)
        {
            if (!friendly && playerContact.Detail == Core.RadarContactDetail.Track)
                return DisplayKind.Unknown;
            if (!friendly && playerContact.Detail == Core.RadarContactDetail.Classified)
            {
                if (playerContact.Classification == "固定翼航空器") return DisplayKind.HostileAircraft;
                if (playerContact.Classification == "旋翼航空器") return DisplayKind.Helicopter;
                return DisplayKind.Unknown;
            }
            switch (unit.Definition.Kind)
            {
                case Core.UnitKind.Radar: return DisplayKind.Radar;
                case Core.UnitKind.LongRangeSam:
                case Core.UnitKind.MediumRangeSam:
                case Core.UnitKind.ShortRangeSam:
                case Core.UnitKind.Spaag: return DisplayKind.Sam;
                case Core.UnitKind.ElectronicWarfare: return DisplayKind.ElectronicWarfare;
                case Core.UnitKind.Headquarters: return DisplayKind.Headquarters;
                case Core.UnitKind.Airport: return DisplayKind.Airport;
                case Core.UnitKind.Aircraft: return friendly ? DisplayKind.Aircraft : DisplayKind.HostileAircraft;
                case Core.UnitKind.Helicopter: return DisplayKind.Helicopter;
                case Core.UnitKind.Destroyer:
                case Core.UnitKind.Cruiser:
                case Core.UnitKind.AircraftCarrier: return DisplayKind.SurfaceShip;
                case Core.UnitKind.Submarine: return DisplayKind.Submarine;
                default: return DisplayKind.Sam;
            }
        }

        private bool MatchesKindFilter(Contact contact)
        {
            switch (_kindFilter)
            {
                case 0: return true;
                case 1: return contact.Kind == DisplayKind.Radar;
                case 2: return contact.Kind == DisplayKind.Sam;
                case 3: return contact.Kind == DisplayKind.Aircraft || contact.Kind == DisplayKind.HostileAircraft || contact.Kind == DisplayKind.Helicopter;
                case 4: return contact.Kind == DisplayKind.ElectronicWarfare;
                case 5: return contact.Kind == DisplayKind.Headquarters;
                case 6: return !contact.Friendly && (contact.Kind == DisplayKind.HostileAircraft || contact.Kind == DisplayKind.Helicopter);
                case 7: return contact.Kind == DisplayKind.Airport;
                case 8: return contact.Kind == DisplayKind.SurfaceShip || contact.Kind == DisplayKind.Submarine;
                default: return true;
            }
        }

        private bool CanControlUnit(Core.Unit unit)
        {
            return unit != null && (!_world.UsesFogOfWar || unit.Faction == _world.PlayerFaction);
        }

        private bool IsReadOnlyEnemyTrack(Contact contact)
        {
            return contact != null && contact.CoreUnit != null && !CanControlUnit(contact.CoreUnit);
        }

        private bool CanRenderFullUnitState(Contact contact)
        {
            return contact != null && (!_world.UsesFogOfWar || contact.Friendly);
        }

        private void Update()
        {
            var input = Vector2.zero;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    if (_showSimulationRateMenu)
                    {
                        _showSimulationRateMenu = false;
                    }
                    else if (_showAirportLaunchEditor)
                    {
                        _showAirportLaunchEditor = false;
                        _airportLaunchEditingUnit = null;
                        _commandStatus = "已关闭机场起飞计划。";
                    }
                    else if (_showRadarConsole)
                    {
                        CloseRadarConsole();
                    }
                    else if (_showCatalogDetails)
                    {
                        _showCatalogDetails = false;
                        _commandStatus = "已返回部署目录。";
                    }
                    else if (_showSavePanel)
                    {
                        _showSavePanel = false;
                    }
                    else if (_showHelpPanel)
                    {
                        _showHelpPanel = false;
                    }
                    else if (_showLoadoutEditor)
                    {
                        _showLoadoutEditor = false;
                        _commandStatus = "已取消挂载编辑。";
                    }
                    else if (_showParameterEditor)
                    {
                        CancelParameterEditor();
                    }
                    else if (_showEnvironmentPanel)
                    {
                        _showEnvironmentPanel = false;
                        _placingEnvironment = false;
                    }
                    else if (_showDeploymentPanel)
                    {
                        _showDeploymentPanel = false;
                        CancelPendingMapAction();
                    }
                    else
                    {
                        CancelPendingMapAction();
                    }
                }
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1;
            }
            if (input.sqrMagnitude > 0.01f)
            {
                _mapCenter += input.normalized * Time.unscaledDeltaTime * _viewWidthKm * .55f;
                ClampMapCenter();
            }

            var mouse = Mouse.current;
            var wheel = mouse == null ? 0f : mouse.scroll.ReadValue().y;
            if (mouse != null && Mathf.Abs(wheel) > .01f && !IsMapInputBlockedByOverlay && MapViewport.Contains(mouse.position.ReadValue()))
            {
                _viewWidthKm = Mathf.Clamp(_viewWidthKm * (wheel > 0 ? .86f : 1.16f), MinimumViewWidth, MaximumViewWidth);
                ClampMapCenter();
            }

            _world.IsPaused = _paused;
            if (_paused)
                return;

            var simulationStep = GetSimulationTickSeconds(_simulationRate);
            // 留出最多约半秒真实时间的追赶余量。稳定帧率时，该值不会限制倍率；掉帧时
            // 它会丢弃过旧的展示时间，而不是让主线程无限回放，从而保证菜单与地图可响应。
            var maximumBufferedSimulationSeconds = Mathf.Max(1f, _simulationRate * .5f);
            _accumulator = Mathf.Min(
                _accumulator + Time.unscaledDeltaTime * _simulationRate,
                maximumBufferedSimulationSeconds);
            var simulatedSteps = 0;
            while (_accumulator >= simulationStep && simulatedSteps < MaximumSimulationStepsPerFrame)
            {
                _accumulator -= simulationStep;
                StepSimulation(simulationStep);
                simulatedSteps++;
            }
        }

        private static float GetSimulationTickSeconds(float simulationRate)
        {
            // 5×仍每秒推进完整的 5 秒模拟时间，但以 0.25 秒策略粒度减少不必要的
            // 雷达/火控重算；1× 则保留原有的 0.1 秒精度。
            if (simulationRate >= 20f)
                return .5f;
            if (simulationRate >= 4.5f)
                return .25f;
            if (simulationRate >= 1.5f)
                return .15f;
            return .10f;
        }

        private void StepSimulation(float delta)
        {
            _world.Update(delta);
            _simulationSeconds = (float)_world.ElapsedSimulationSeconds;
            // 战略图不需要随每一个内部积分步刷新；限制为 10 Hz 可显著降低大量单位时
            // 的字符串、RWR 告警和军标快照分配，同时交战模型仍按完整仿真步推进。
            if (Time.unscaledTime >= _nextContactRefreshRealtime)
            {
                SynchronizeCoreContacts();
                _nextContactRefreshRealtime = Time.unscaledTime + ContactRefreshIntervalRealtime;
            }
        }

        /// <summary>
        /// 仅读取当前单位快照来安排 Job；所有 Visible/LastSeen 写回都集中在这里完成。
        /// 这避免了雷达线程与武器、存档或 UI 同时修改同一单位。
        /// </summary>
        private void RefreshVisibleTracksParallel()
        {
            var inputs = new List<ParallelRadarPipeline.RadarObservationInput>();
            var affectedTargets = new List<Contact>();
            foreach (var target in _contacts)
            {
                if (target.Friendly)
                    continue;

                foreach (var sensor in _contacts)
                {
                    if (!sensor.Friendly || sensor.DetectionKm <= 0 || sensor.ScanPeriod <= 0)
                        continue;

                    var bearing = Bearing(sensor.Position, target.Position);
                    var beamBearing = Mathf.Repeat(_simulationSeconds, sensor.ScanPeriod) / sensor.ScanPeriod * 360f;
                    var beamOffset = Mathf.Abs(Mathf.DeltaAngle(beamBearing, bearing));
                    inputs.Add(new ParallelRadarPipeline.RadarObservationInput
                    {
                        RangeKm = Vector2.Distance(sensor.Position, target.Position),
                        TargetAltitudeKm = target.AltitudeKm,
                        TerrainElevationKm = TerrainClutter(target.Position) * .35f,
                        Rain = WeatherClutter(target.Position),
                        ForestDensity = TerrainClutter(target.Position),
                        WaterCoverage = target.Position.x < 350 && target.Position.y < 250 ? .45f : 0f,
                        PrimaryBeamGain = beamOffset < 3.5f ? 1f : 0f,
                        SidelobeGain = beamOffset < 28f ? .17f : 0f,
                        TargetSignature = target.Signature,
                        IsInsidePrimaryBeam = (byte)(beamOffset < 3.5f ? 1 : 0)
                    });
                    affectedTargets.Add(target);
                }
            }

            if (inputs.Count > 0)
            {
                var snapshot = new NativeArray<ParallelRadarPipeline.RadarObservationInput>(inputs.Count, Allocator.Temp);
                for (var index = 0; index < inputs.Count; index++)
                    snapshot[index] = inputs[index];
                _radarPipeline.Schedule(snapshot);
                snapshot.Dispose();
                var results = _radarPipeline.Complete();
                for (var index = 0; index < results.Length; index++)
                {
                    if (results[index].IsDetectable != 0)
                        affectedTargets[index].LastSeen = _simulationSeconds;
                }
            }

            foreach (var target in _contacts)
            {
                if (!target.Friendly)
                    target.Visible = _simulationSeconds - target.LastSeen < 4.5f;
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (_world != null) ClampMapCenter();
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            var repaint = Event.current.type == EventType.Repaint;
            if (repaint) Fill(screen, _paper);
            var top = new Rect(0, 0, Screen.width, ToolbarHeight);
            if (repaint) Fill(top, _ink);
            GUI.Label(new Rect(16, 9, Screen.width < 1420 ? 228 : 360, 28), "战略防空沙盒  ·  Unity 引擎版", _title);
            DrawToolbar();

            var map = MapViewport;
            DrawMap(map);
            DrawSidebar(new Rect(map.xMax + 12, map.y, Mathf.Clamp(Screen.width * .28f, 315, 430), map.height));
            DrawSimulationRateMenu();
            DrawBattlefieldPresetDropdown();
        }

        private float ToolbarHeight => ToolbarHeightForWidth(Screen.width);

        private static float ToolbarHeightForWidth(int width) => width < 1420 ? 86f : 48f;

        private Rect MapViewport => MapViewportForScreen(Screen.width, Screen.height);

        private static Rect MapViewportForScreen(float width, float height)
        {
            var sidebarWidth = Mathf.Clamp(width * .28f, 315, 430);
            var mapTop = ToolbarHeightForWidth((int)width) + 14f;
            return new Rect(16, mapTop, Mathf.Max(1, width - sidebarWidth - 36), Mathf.Max(1, height - mapTop - 16));
        }

        private void DrawToolbar()
        {
            if (Screen.width < 1420)
            {
                DrawCompactToolbar();
                return;
            }
            var x = 385f;
            var simulationText = _world.Mode == Core.GameMode.FreeBattle && !_world.BattleStarted ? "开始" : _paused ? "继续" : "暂停";
            if (GUI.Button(new Rect(x, 9, 76, 29), simulationText)) ToggleSimulation();
            x += 86;
            _simulationRateMenuAnchor = new Rect(x, 9, 84, 29);
            if (GUI.Button(_simulationRateMenuAnchor, string.Format("速度 {0:0.##}× ▾", _simulationRate)))
                _showSimulationRateMenu = !_showSimulationRateMenu;
            x += 92;
            if (GUI.Button(new Rect(x, 9, 50, 29), "保存"))
                _commandStatus = CoreStatePersistence.Save(_world, out var saveMessage) ? saveMessage : saveMessage;
            if (GUI.Button(new Rect(x + 55, 9, 50, 29), "存档"))
            {
                var open = !_showSavePanel;
                CloseSidebarOverlays();
                _showSavePanel = open;
                if (open)
                {
                    _commandStatus = "本地战局存档：可快速保存、创建命名状态或读取已有状态。";
                }
            }
            GUI.Label(new Rect(x + 110, 13, 180, 22), string.Format("模拟 {0:0.0}s  ·  {1:0.##}×", _simulationSeconds, _simulationRate), _smallLight);
            if (GUI.Button(new Rect(x + 295, 9, 58, 29), "部署"))
            {
                var open = !_showDeploymentPanel;
                CloseSidebarOverlays();
                _showDeploymentPanel = open;
            }
            if (GUI.Button(new Rect(x + 358, 9, 54, 29), "沙盒")) SwitchMode(Core.GameMode.Sandbox);
            if (GUI.Button(new Rect(x + 417, 9, 74, 29), "自由对抗")) SwitchMode(Core.GameMode.FreeBattle);
            if (GUI.Button(new Rect(x + 496, 9, 58, 29), "环境"))
            {
                var open = !_showEnvironmentPanel;
                CloseSidebarOverlays();
                _showEnvironmentPanel = open;
            }
            if (GUI.Button(new Rect(x + 559, 9, 58, 29), "示例")) CreateDemonstrationScenario();
            if (GUI.Button(new Rect(x + 622, 9, 46, 29), "帮助"))
            {
                var open = !_showHelpPanel;
                CloseSidebarOverlays();
                _showHelpPanel = open;
                if (open)
                {
                    _commandStatus = "已打开使用说明。";
                }
            }
            if (GUI.Button(new Rect(x + 673, 9, 48, 29), "缩−")) ChangeMapZoom(1.16f);
            if (GUI.Button(new Rect(x + 726, 9, 48, 29), "缩+")) ChangeMapZoom(.86f);
            if (GUI.Button(new Rect(x + 779, 9, 56, 29), "适配"))
            {
                FitViewToMap();
                _commandStatus = "已将视角适配到完整战场边界。";
            }
            if (GUI.Button(new Rect(x + 840, 9, 58, 29), "清空")) ClearWorld();
            if (GUI.Button(new Rect(x + 903, 9, 54, 29), _darkMode ? "浅色" : "深色")) ToggleDarkMode();
        }

        private void DrawCompactToolbar()
        {
            var simulationText = _world.Mode == Core.GameMode.FreeBattle && !_world.BattleStarted ? "开始" : _paused ? "继续" : "暂停";
            if (GUI.Button(new Rect(250, 8, 70, 28), simulationText)) ToggleSimulation();
            _simulationRateMenuAnchor = new Rect(325, 8, 84, 28);
            if (GUI.Button(_simulationRateMenuAnchor, string.Format("{0:0.##}× ▾", _simulationRate)))
                _showSimulationRateMenu = !_showSimulationRateMenu;
            if (GUI.Button(new Rect(414, 8, 46, 28), "保存"))
                _commandStatus = CoreStatePersistence.Save(_world, out var saveMessage) ? saveMessage : saveMessage;
            if (GUI.Button(new Rect(465, 8, 50, 28), "存档"))
            {
                var open = !_showSavePanel;
                CloseSidebarOverlays();
                _showSavePanel = open;
                if (open)
                    _commandStatus = "本地战局存档：可快速保存、创建命名状态或读取已有状态。";
            }
            if (GUI.Button(new Rect(520, 8, 58, 28), "部署"))
            {
                var open = !_showDeploymentPanel;
                CloseSidebarOverlays();
                _showDeploymentPanel = open;
            }

            if (GUI.Button(new Rect(16, 48, 54, 27), "沙盒")) SwitchMode(Core.GameMode.Sandbox);
            if (GUI.Button(new Rect(75, 48, 74, 27), "自由对抗")) SwitchMode(Core.GameMode.FreeBattle);
            if (GUI.Button(new Rect(154, 48, 58, 27), "环境"))
            {
                var open = !_showEnvironmentPanel;
                CloseSidebarOverlays();
                _showEnvironmentPanel = open;
            }
            if (GUI.Button(new Rect(217, 48, 58, 27), "示例")) CreateDemonstrationScenario();
            if (GUI.Button(new Rect(280, 48, 46, 27), "帮助"))
            {
                var open = !_showHelpPanel;
                CloseSidebarOverlays();
                _showHelpPanel = open;
                if (open)
                    _commandStatus = "已打开使用说明。";
            }
            if (GUI.Button(new Rect(331, 48, 46, 27), "缩−")) ChangeMapZoom(1.16f);
            if (GUI.Button(new Rect(382, 48, 46, 27), "缩+")) ChangeMapZoom(.86f);
            if (GUI.Button(new Rect(433, 48, 56, 27), "适配"))
            {
                FitViewToMap();
                _commandStatus = "已将视角适配到完整战场边界。";
            }
            if (GUI.Button(new Rect(494, 48, 58, 27), "清空")) ClearWorld();
            if (GUI.Button(new Rect(557, 48, 54, 27), _darkMode ? "浅色" : "深色")) ToggleDarkMode();
            GUI.Label(new Rect(616, 51, Mathf.Max(120, Screen.width - 624), 20), string.Format("模拟 {0:0.0}s  ·  {1:0.##}×", _simulationSeconds, _simulationRate), _smallLight);
        }

        private Rect _simulationRateMenuAnchor;

        private void DrawSimulationRateMenu()
        {
            if (!_showSimulationRateMenu)
                return;

            var menu = GetSimulationRateMenuRect();
            GUI.Box(menu, "模拟倍速");
            GUI.Label(new Rect(menu.x + 12, menu.y + 28, menu.width - 24, 22), "选择预设，或输入 0.1—200×：", _small);
            for (var index = 0; index < SimulationRatePresets.Length; index++)
            {
                var rate = SimulationRatePresets[index];
                var col = index % 3;
                var row = index / 3;
                if (GUI.Button(new Rect(menu.x + 12 + col * 61, menu.y + 53 + row * 31, 56, 26), string.Format("{0:0}×", rate)))
                    SetSimulationRate(rate);
            }
            GUI.Label(new Rect(menu.x + 12, menu.y + 124, 62, 23), "自定义", _small);
            _customSimulationRateText = GUI.TextField(new Rect(menu.x + 70, menu.y + 121, 72, 25), _customSimulationRateText);
            if (GUI.Button(new Rect(menu.x + 147, menu.y + 121, 45, 25), "应用"))
            {
                if (float.TryParse(_customSimulationRateText, out var customRate))
                    SetSimulationRate(customRate);
                else
                    _commandStatus = "自定义倍速必须是数字。";
            }
            GUI.Label(new Rect(menu.x + 12, menu.y + 154, menu.width - 24, 38), "暂停不会改变已选倍速。高倍率仍保留雷达、制导与命中计算。", _small);
            if (GUI.Button(new Rect(menu.x + 12, menu.yMax - 34, menu.width - 24, 25), "关闭"))
                _showSimulationRateMenu = false;
        }

        private void DrawBattlefieldPresetDropdown()
        {
            if (!_showBattlefieldPresetMenu)
                return;
            var presets = Core.DataCatalog.BattlefieldPresets;
            var rowHeight = 28f;
            var height = presets.Count * rowHeight + 8f;
            var x = Mathf.Clamp(_battlefieldPresetMenuAnchor.x, 8, Mathf.Max(8, Screen.width - _battlefieldPresetMenuAnchor.width - 8));
            var y = _battlefieldPresetMenuAnchor.yMax + 3f;
            if (y + height > Screen.height - 8)
                y = Mathf.Max(8, _battlefieldPresetMenuAnchor.y - height - 3f);
            var menu = new Rect(x, y, _battlefieldPresetMenuAnchor.width, height);
            GUI.Box(menu, "地图选择");
            for (var index = 0; index < presets.Count; index++)
            {
                var selected = index == _battlefieldPresetIndex ? "✓ " : string.Empty;
                if (GUI.Button(new Rect(menu.x + 5, menu.y + 4 + index * rowHeight, menu.width - 10, 25), selected + presets[index].Name))
                {
                    ApplyBattlefieldPresetFromMenu(index);
                    return;
                }
            }
        }

        private Rect GetSimulationRateMenuRect()
        {
            const float width = 204f;
            var x = Mathf.Clamp(_simulationRateMenuAnchor.x, 8, Mathf.Max(8, Screen.width - width - 8));
            return new Rect(x, _simulationRateMenuAnchor.yMax + 4, width, 260);
        }

        private void SetSimulationRate(float rate)
        {
            _simulationRate = Mathf.Clamp(rate, .1f, 200f);
            _customSimulationRateText = _simulationRate.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            _showSimulationRateMenu = false;
            _commandStatus = string.Format("模拟倍速已设为 {0:0.##}×。", _simulationRate);
        }

        private void ToggleDarkMode()
        {
            _darkMode = !_darkMode;
            if (_darkMode)
            {
                _ink = new Color(.82f, .88f, .92f);
                _paper = new Color(.055f, .07f, .085f);
                _mapBackground = new Color(.075f, .105f, .12f);
                _sidebarBackground = new Color(.09f, .115f, .13f);
                _blue = new Color(.24f, .64f, 1f);
                _red = new Color(1f, .34f, .30f);
                _cream = new Color(.72f, .67f, .51f);
                _water = new Color(.12f, .30f, .46f);
            }
            else
            {
                _ink = new Color(.09f, .13f, .17f);
                _paper = new Color(.97f, .97f, .94f);
                _mapBackground = Color.white;
                _sidebarBackground = new Color(.93f, .94f, .93f);
                _blue = new Color(.08f, .34f, .73f);
                _red = new Color(.73f, .12f, .12f);
                _cream = new Color(.93f, .89f, .76f);
                _water = new Color(.65f, .82f, .93f);
            }
            if (Camera.main != null)
                Camera.main.backgroundColor = _paper;
            _label = _title = _small = _smallLight = _natoGlyph = _natoGlyphCompact = null;
            _terrainMapFingerprint = int.MinValue;
            _commandStatus = _darkMode ? "已启用深色模式。" : "已切换为浅色模式。";
        }

        private void ChangeMapZoom(float multiplier)
        {
            _viewWidthKm = Mathf.Clamp(_viewWidthKm * multiplier, MinimumViewWidth, MaximumViewWidth);
            ClampMapCenter();
            _commandStatus = string.Format("地图缩放：当前视野宽度 {0:0} km。", _viewWidthKm);
        }

        private void ClearWorld()
        {
            _world.Clear();
            _paused = true;
            _simulationSeconds = 0;
            _accumulator = 0;
            _selected = null;
            _selectedRadarKey = null;
            CancelPendingMapAction();
            FitViewToMap();
            SynchronizeCoreContacts();
            _commandStatus = "战场已清空，可重新部署。";
        }

        private void ToggleSimulation()
        {
            if (!string.IsNullOrWhiteSpace(_world.Outcome))
            {
                _paused = true;
                _world.IsPaused = true;
                _commandStatus = _world.Outcome + " 本局已结束；可清空战场、载入存档或打开示例重新开始。";
                return;
            }
            if (_world.Mode == Core.GameMode.FreeBattle && !_world.BattleStarted)
            {
                // 部署期能看到完整目录与布置记录。只有真正开战成功后才清除这些记录；
                // 若大本营等条件不满足，用户应仍能看到自己的部署操作历史。
                var deploymentEvents = _events.ToArray();
                if (_world.StartFreeBattle(out var reason))
                {
                    // 开战后改用战争迷雾事件策略，不能让部署期的配置或预置目标继续泄露。
                    _events.Clear();
                    RecordEvent(string.Format("[{0:F1} 分] 自由对抗开始：指挥界面已切换为己方与已探测航迹视图。", _world.ElapsedSimulationSeconds / 60d));
                    _paused = false;
                    // 开战瞬间统一关闭部署/编辑/雷控面板，防止部署阶段已经打开的面板在
                    // 迷雾启用后继续向非指挥阵营单位写入命令或参数。
                    CancelPendingMapAction(announce: false);
                    CloseSidebarOverlays();
                    _commandStatus = "自由对抗已开始，预置弹道导弹已发射，部署已锁定。";
                    SynchronizeCoreContacts();
                }
                else
                {
                    _events.Clear();
                    for (var index = deploymentEvents.Length - 1; index >= 0; index--)
                        _events.Insert(0, deploymentEvents[index]);
                    _commandStatus = reason;
                }
                return;
            }
            _paused = !_paused;
            _commandStatus = _paused ? "模拟已暂停。" : string.Format("模拟以 {0:0}× 运行。", _simulationRate);
        }

        private void CancelPendingMapAction(bool announce = true)
        {
            var hadPendingAction = _manualSource != null || _pendingDeployment != null || _pendingBallistic != null || _pendingBallisticLaunch.HasValue || _placingEnvironment;
            _manualSource = null;
            _pendingDeployment = null;
            _pendingBallistic = null;
            _pendingBallisticLaunch = null;
            _placingEnvironment = false;
            if (hadPendingAction && announce)
                _commandStatus = "已取消当前地图操作。";
        }

        private void CloseSidebarOverlays()
        {
            _showDeploymentPanel = false;
            _showLoadoutEditor = false;
            _showEnvironmentPanel = false;
            _showBattlefieldPresetMenu = false;
            _showParameterEditor = false;
            _parameterEditingUnit = null;
            _parameterDraft = null;
            _showRadarConsole = false;
            _selectedRadarKey = null;
            _radarContactScroll = Vector2.zero;
            _showSavePanel = false;
            _showHelpPanel = false;
            _showCatalogDetails = false;
            _showAirportLaunchEditor = false;
            _airportLaunchEditingUnit = null;
            _airportLaunchScroll = Vector2.zero;
        }

        private void CloseRadarConsole(bool announce = true)
        {
            _showRadarConsole = false;
            _selectedRadarKey = null;
            _radarContactScroll = Vector2.zero;
            if (announce)
                _commandStatus = "已关闭雷达控制台。";
        }

        /// <summary>
        /// Opens the PPI console through one checked path.  Keeping this separate from the GUI
        /// button prevents a stale selection, a destroyed unit, or an enemy contact in fog of war
        /// from leaving the inspector in a panel that it cannot actually render.
        /// </summary>
        private bool TryOpenRadarConsole(Core.Unit unit)
        {
            if (unit == null || !CanControlUnit(unit))
            {
                _commandStatus = "自由对抗中只能控制指挥阵营所属的防空系统。";
                return false;
            }
            if (!_world.CanUseRadarConsole(unit))
            {
                _commandStatus = "该单位不支持地面防空雷达控制。";
                return false;
            }

            // A core tick may have rebuilt the contact list since the click; resolve the current
            // display object before opening instead of retaining a stale one.
            SynchronizeCoreContacts();
            var selected = _contacts.Find(contact => contact.CoreUnit == unit);
            if (selected == null)
            {
                _commandStatus = "雷达控制对象已不存在。";
                return false;
            }

            _selected = selected;
            CloseSidebarOverlays();
            _showRadarConsole = true;
            _selectedRadarKey = null;
            _commandStatus = "已打开雷达控制台。";
            return true;
        }

        private bool IsMapInputBlockedByOverlay => _showSimulationRateMenu || _showBattlefieldPresetMenu || _showAirportLaunchEditor || _showLoadoutEditor || _showParameterEditor || _showRadarConsole || _showSavePanel || _showHelpPanel || _showCatalogDetails;

        private void DrawMap(Rect map)
        {
            var repaint = Event.current.type == EventType.Repaint;
            if (repaint)
            {
                Fill(map, _mapBackground);
                DrawTerrain(map);
                DrawContours(map);
                DrawWeatherZones(map);
                DrawGrid(map);
                DrawMapBorder(map);
                DrawClutterPatches(map);
                DrawRadarEmission(map);
                DrawSelectedCoverage(map);
                DrawProjectiles(map);
            }

            var mouse = Event.current.mousePosition;
            if (IsMapInputBlockedByOverlay && map.Contains(mouse)
                && (!_showSimulationRateMenu || !GetSimulationRateMenuRect().Contains(mouse))
                && (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseUp || Event.current.type == EventType.ScrollWheel))
            {
                Event.current.Use();
                return;
            }
            if (_placingEnvironment && Event.current.type == EventType.MouseDown && Event.current.button == 0 && map.Contains(mouse))
            {
                var worldPoint = ScreenToWorld(mouse, map);
                if (_environmentWeather)
                {
                    var weather = WeatherPlacementTypes[_weatherTypeIndex];
                    _world.AddWeatherZone(weather, worldPoint.x, worldPoint.y, _environmentRadiusKm, _weatherIntensity, out _commandStatus);
                }
                else
                {
                    var terrain = TerrainPlacementTypes[_terrainTypeIndex];
                    var elevation = terrain == Core.TerrainSurface.Highland ? _terrainElevationKm : 0;
                    var density = terrain == Core.TerrainSurface.Forest ? _forestDensity : 0;
                    _world.AddTerrainZone(terrain, worldPoint.x, worldPoint.y, _environmentRadiusKm, elevation, density, out _commandStatus);
                }
                _placingEnvironment = false;
                Event.current.Use();
                return;
            }
            if (_pendingBallistic != null && !_pendingBallisticLaunch.HasValue && Event.current.type == EventType.MouseDown && Event.current.button == 0 && map.Contains(mouse))
            {
                _pendingBallisticLaunch = ScreenToWorld(mouse, map);
                _commandStatus = "已指定弹道导弹发射点；请点击一个敌方目标。";
                Event.current.Use();
                return;
            }
            if (_pendingDeployment != null && Event.current.type == EventType.MouseDown && Event.current.button == 0 && map.Contains(mouse))
            {
                var worldPoint = ScreenToWorld(mouse, map);
                var faction = _deployForDefender ? Core.Faction.Defender : Core.Faction.Attacker;
                var unit = _world.Deploy(_pendingDeployment, faction, worldPoint.x, worldPoint.y, out var reason);
                if (unit == null)
                {
                    _commandStatus = reason;
                }
                else
                {
                    _commandStatus = string.Format("已部署 {0}；可继续放置同型号或重新选择。", unit.Label);
                    SynchronizeCoreContacts();
                }
                Event.current.Use();
                return;
            }
            Contact hovered = null;
            foreach (var contact in _contacts)
            {
                if (!contact.Friendly && !contact.Visible)
                    continue;
                if (!MatchesKindFilter(contact))
                    continue;
                var point = WorldToScreen(contact.Position, map);
                if (!map.Contains(point))
                    continue;
                if (repaint)
                {
                    DrawNatoSymbol(point, contact);
                    DrawHealthBar(point, contact);
                }
                if (Vector2.Distance(point, mouse) < 16)
                    hovered = contact;
            }

            if (hovered != null)
            {
                if (repaint) GUI.Label(new Rect(mouse.x + 14, mouse.y + 8, 220, 24), hovered.Name, _label);
                if (Event.current.type == EventType.MouseDown && Event.current.button == 1)
                {
                    var source = _manualSource ?? (_selected == null ? null : _selected.CoreUnit);
                    if (source == null)
                    {
                        _commandStatus = "请先左键选择己方发射/攻击单位。";
                    }
                    else
                    {
                        IssueManualAttack(source, hovered.CoreUnit, out _commandStatus);
                        _selected = _contacts.Find(contact => contact.CoreUnit == source) ?? hovered;
                        _manualSource = null;
                        SynchronizeCoreContacts();
                    }
                    Event.current.Use();
                    return;
                }
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
                {
                    if (_pendingBallistic != null && _pendingBallisticLaunch.HasValue)
                    {
                        var faction = _deployForDefender ? Core.Faction.Defender : Core.Faction.Attacker;
                        if (_world.QueueBallisticLaunch(_pendingBallistic, faction, _pendingBallisticLaunch.Value.x, _pendingBallisticLaunch.Value.y, hovered.CoreUnit, out var ballisticReason))
                        {
                            _commandStatus = string.Format("已预置 {0}，目标为 {1}。", _pendingBallistic.Name, hovered.Name);
                            _pendingBallistic = null;
                            _pendingBallisticLaunch = null;
                        }
                        else
                        {
                            _commandStatus = ballisticReason;
                        }
                    }
                    else if (_manualSource != null && hovered.CoreUnit != _manualSource)
                    {
                        IssueManualAttack(_manualSource, hovered.CoreUnit, out _commandStatus);
                        _selected = _contacts.Find(contact => contact.CoreUnit == _manualSource) ?? hovered;
                        _manualSource = null;
                        SynchronizeCoreContacts();
                    }
                    else
                    {
                        if (_world.UsesFogOfWar && hovered.CoreUnit.Faction != _world.PlayerFaction)
                        {
                            _commandStatus = "已探测敌方航迹；请选择己方单位后指定攻击。";
                        }
                        else
                        {
                            _selected = hovered;
                            _commandStatus = "已选中：" + hovered.Name;
                        }
                    }
                    Event.current.Use();
                    return;
                }
            }

            if (repaint)
            {
                GUI.Label(new Rect(map.x + 10, map.y + 8, 360, 22), "WASD 平移  ·  滚轮缩放  ·  仅显示已探测目标", _small);
                var fog = _world.UsesFogOfWar
                    ? (_world.PlayerFaction == Core.Faction.Defender ? "蓝方视角 · 己方/已探测目标" : "红方视角 · 己方/已探测目标")
                    : "沙盒全图态势";
                var simulationStatus = !string.IsNullOrWhiteSpace(_world.Outcome)
                    ? _world.Outcome
                    : _paused
                        ? "模拟已暂停"
                        : string.Format("模拟 {0:0.0} 分 · 在途 {1} 枚", _world.ElapsedSimulationSeconds / 60d, _world.Projectiles.Count);
                GUI.Label(new Rect(map.x + 10, map.yMax - 48, map.width - 20, 20), fog + "  ·  " + simulationStatus, _small);
                GUI.Label(new Rect(map.x + 10, map.yMax - 27, 360, 20), string.Format("视野 {0:0} km × {1:0} km", _viewWidthKm, _viewWidthKm * map.height / map.width), _small);
            }
        }

        private bool IssueManualAttack(Core.Unit source, Core.Unit target, out string message)
        {
            if (!source.IsAlive || !target.IsAlive || source == target)
            {
                message = "发射单位或目标无效。";
                return false;
            }
            if (_world.UsesFogOfWar && source.Faction != _world.PlayerFaction)
            {
                message = "自由对抗开始后只能向指挥阵营所属单位下达命令。";
                return false;
            }
            if (!_world.SetManualTarget(source, target, out var targetReason))
            {
                message = targetReason;
                return false;
            }

            if (_world.CommandFire(source, target, out var fireReason))
            {
                message = string.Format("已命令 {0} 攻击 {1}。", source.Label, _world.GetPlayerUnitContact(target)?.Label ?? "已指定目标");
            }
            else
            {
                // 锁定仍然会保留：例如目标暂时在射程外、火控冷却或等待下一次雷达扫描时，
                // 自动的下一次可交战时刻会继续执行该手动命令。
                message = "已锁定手动目标；当前未发射：" + fireReason;
            }
            return true;
        }

        private void DrawSidebar(Rect side)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Fill(side, _sidebarBackground);
                DrawLine(new Vector2(side.x, side.y), new Vector2(side.x, side.yMax), _ink, 1);
            }
            GUI.Label(new Rect(side.x + 12, side.y + 10, side.width - 24, 26), "状态 / 传感器屏", _label);
            if (_showCatalogDetails)
            {
                DrawCatalogDetails(side);
                return;
            }
            if (_showDeploymentPanel)
            {
                DrawDeploymentPanel(side);
                return;
            }
            if (_showLoadoutEditor)
            {
                DrawLoadoutEditor(side);
                return;
            }
            if (_showEnvironmentPanel)
            {
                DrawEnvironmentPanel(side);
                return;
            }
            if (_showParameterEditor)
            {
                DrawParameterEditor(side);
                return;
            }
            if (_showRadarConsole)
            {
                DrawRadarConsole(side);
                return;
            }
            if (_showSavePanel)
            {
                DrawSavePanel(side);
                return;
            }
            if (_showHelpPanel)
            {
                DrawHelpPanel(side);
                return;
            }
            if (_showAirportLaunchEditor)
            {
                DrawAirportLaunchEditor(side);
                return;
            }
            if (_selected == null)
            {
                GUI.Label(new Rect(side.x + 12, side.y + 44, side.width - 24, 50), "战场暂无单位。点击顶部“部署”后从公开目录选择单位并在地图上放置。", _small);
                return;
            }
            _inspectorTab = GUI.Toolbar(new Rect(side.x + 12, side.y + 40, side.width - 24, 25), _inspectorTab, InspectorTabs);
            if (_inspectorTab == 1)
            {
                DrawUnitDetails(side);
                return;
            }
            if (_inspectorTab == 2)
            {
                DrawEventLog(side);
                return;
            }
            _kindFilter = GUI.SelectionGrid(new Rect(side.x + 12, side.y + 72, side.width - 24, 48), _kindFilter, KindFilterLabels, 3);
            GUI.Label(new Rect(side.x + 12, side.y + 129, side.width - 24, 25), _selected.Name, _label);
            var readOnlyEnemyTrack = IsReadOnlyEnemyTrack(_selected);
            GUI.Label(new Rect(side.x + 12, side.y + 154, side.width - 24, 20), readOnlyEnemyTrack ? DescribeReadOnlyTrackSummary(_selected) : DescribeSelected(), _small);
            if (readOnlyEnemyTrack)
            {
                DrawReadOnlyEnemyTrack(side, _selected);
                return;
            }
            DrawCommandControls(new Rect(side.x + 12, side.y + 177, side.width - 24, 80));
            var display = new Rect(side.x + 14, side.y + 265, side.width - 28, SensorDisplayHeight(side));
            if (_selected.Kind == DisplayKind.Aircraft || _selected.Kind == DisplayKind.HostileAircraft || _selected.Kind == DisplayKind.Helicopter)
                DrawAircraftFan(display, _selected);
            else if (UsesInfrastructureStatus(_selected.Kind))
                DrawInfrastructureStatus(display, _selected);
            else
                DrawPpi(display, _selected);
            if (!UsesInfrastructureStatus(_selected.Kind))
                DrawLegend(new Rect(side.x + 12, display.yMax + 10, side.width - 24, Mathf.Max(0, side.yMax - display.yMax - 14)));
        }

        private static float SensorDisplayHeight(Rect side)
        {
            const float displayTopOffset = 265f;
            const float legendReserve = 84f;
            var available = Mathf.Max(110f, side.height - displayTopOffset - legendReserve);
            return Mathf.Min(side.width - 28, available);
        }

        private void DrawUnitDetails(Rect side)
        {
            var unit = _selected == null ? null : _selected.CoreUnit;
            if (unit == null) return;
            if (IsReadOnlyEnemyTrack(_selected))
            {
                DrawReadOnlyEnemyTrack(side, _selected);
                return;
            }
            GUI.Label(new Rect(side.x + 12, side.y + 73, side.width - 124, 23), unit.Label, _label);
            if (GUI.Button(new Rect(side.xMax - 106, side.y + 71, 94, 25), "复制资料链接"))
            {
                GUIUtility.systemCopyBuffer = unit.Definition.PublicSourceUrl;
                _commandStatus = "已复制 " + unit.Label + " 的公开资料链接。";
            }
            var text = BuildUnitDetails(unit);
            var view = new Rect(side.x + 12, side.y + 101, side.width - 24, side.height - 113);
            var content = new Rect(0, 0, view.width - 18, Mathf.Max(view.height - 2, text.Length * 6.2f));
            _inspectorScroll = GUI.BeginScrollView(view, _inspectorScroll, content);
            GUI.Label(new Rect(2, 2, content.width - 4, content.height - 4), text, _small);
            GUI.EndScrollView();
        }

        private void DrawReadOnlyEnemyTrack(Rect side, Contact contact)
        {
            var detail = contact.Detail switch
            {
                Core.RadarContactDetail.Identified => "型号已识别",
                Core.RadarContactDetail.Classified => "类别已判定",
                _ => "仅有探测航迹"
            };
            var affiliation = contact.AffiliationKnown ? "敌方" : "阵营未确认";
            var age = Math.Max(0, _world.ElapsedSimulationSeconds - contact.LastSeen);
            var text = string.Format(
                "已探测目标（只读）\n\n状态：{0}\n阵营：{1}\n类别：{2}\n坐标：{3:0} km, {4:0} km\n高度：{5:0.0} km\n航迹年龄：{6:0.0} s\n\n自由对抗中只能控制指挥阵营所属单位。非指挥阵营目标的武器、雷达、挂载、耐久和电子战参数不会从这条航迹公开。",
                detail, affiliation, string.IsNullOrWhiteSpace(contact.Classification) ? "未知" : contact.Classification,
                contact.Position.x, contact.Position.y, contact.AltitudeKm, age);
            var view = new Rect(side.x + 12, side.y + 188, side.width - 24, side.height - 245);
            GUI.Label(new Rect(side.x + 12, side.y + 177, side.width - 24, 26), "已探测航迹：仅可观察，不能下达命令。", _small);
            GUI.Label(view, text, _small);
        }

        private static string DescribeReadOnlyTrackSummary(Contact contact)
        {
            if (contact == null)
                return "无有效航迹。";
            return contact.Detail switch
            {
                Core.RadarContactDetail.Identified => "已识别敌方航迹：仅可观察。",
                Core.RadarContactDetail.Classified => "已分类敌方航迹：仅可观察。",
                _ => "未知雷达航迹：仅可观察。"
            };
        }

        private string BuildUnitDetails(Core.Unit unit)
        {
            var symbol = Core.NatoSymbology.ForUnit(unit);
            var weapons = unit.Loadout.Count == 0 ? "无" : string.Join("\n", unit.Loadout.ConvertAll(mounted => "  • " + mounted));
            var manualTarget = unit.ManualTargetId.HasValue ? _world.GetUnit(unit.ManualTargetId.Value) : null;
            var manualContact = manualTarget == null ? null : _world.GetPlayerUnitContact(manualTarget);
            var manual = manualContact == null ? (manualTarget == null ? "无" : "已失去航迹") : manualContact.Label;
            var effectiveSpeed = unit.MaxSpeedKph * unit.EvasionSpeedMultiplier;
            var service = unit.IsAirUnit
                ? string.Format("飞行任务：{0}  |  干扰弹：{1}/{2}  |  规避：{3}", DescribeAirMission(unit.AirMission), unit.CountermeasureCount, unit.InitialCountermeasureCount, unit.IsEvading ? "进行中，速度降低" : "正常")
                : GroundResupplyText(unit);
            var maritime = unit.IsNavalUnit
                ? string.Format(
                    "\n海上状态：{0}{1}\n声纳：{2}  |  主动 {3:0} km  |  被动 {4:0} km  |  声学特征 {5:0.00}",
                    string.IsNullOrWhiteSpace(unit.HullNumber) ? "未编号" : "舷号 " + unit.HullNumber,
                    unit.IsSubmerged ? string.Format("  |  下潜 {0:0} m", unit.SubmergedDepthKm * 1000d) : "  |  水面航行",
                    DescribeSonarMode(unit.SonarMode), unit.ActiveSonarDetectionKm, unit.PassiveSonarDetectionKm, unit.SonarSignatureScale)
                : string.Empty;
            var ew = unit.ElectronicWarfareRadiusKm > 0
                ? string.Format("电子战覆盖：{0:0} km  |  压制：{1:P0}\n", unit.ElectronicWarfareRadiusKm, unit.ElectronicWarfareEffect)
                : string.Empty;
            var terrain = _world.GetTerrainAt(unit.X, unit.Y);
            var weather = _world.GetWeatherAt(unit.X, unit.Y);
            var airport = unit.HomeAirportId.HasValue && _world.GetUnit(unit.HomeAirportId.Value) is Core.Unit homeAirport ? homeAirport.Label : "未分配 / 已失去";
            var scanAge = unit.RadarLastScanSimulationSeconds < 0
                ? "尚未完成搜索扫描"
                : string.Format("{0:0.0}s 前刷新", Math.Max(0, _world.ElapsedSimulationSeconds - unit.RadarLastScanSimulationSeconds));
            var sensorExecution = _world.LastSensorScanCount <= 0
                ? "等待下一批传感器扫描"
                : _world.LastSensorScanUsedParallel
                    ? string.Format("最近扫描 {0} 部传感器 · 并行只读评估（最多 {1} 个工作核心）", _world.LastSensorScanCount, Core.SimulationWorld.ParallelWorkerLimit)
                    : string.Format("最近扫描 {0} 部传感器 · 小规模串行评估", _world.LastSensorScanCount);
            var rwrWarnings = string.Empty;
            if (unit.HasRwr)
            {
                var warnings = _world.GetRwrThreats(unit);
                if (warnings.Count == 0)
                {
                    rwrWarnings = "无";
                }
                else
                {
                    var lines = new List<string>();
                    foreach (var warning in warnings)
                    {
                        var stage = warning.Stage == Core.RwrThreatStage.RadarMissileGuidance ? "导弹制导" : "雷达跟踪";
                        var bearing = warning.BearingDegrees.HasValue ? string.Format("方位 {0:0}°", warning.BearingDegrees.Value) : "无可靠方位";
                        lines.Add(string.Format("{0} · {1} · {2}", warning.Label, stage, bearing));
                    }
                    rwrWarnings = string.Join("；", lines);
                }
            }
            var text = string.Format(
                "阵营：{0}\n类型：{1}\n军事符号：{2}\nSIDC：{3}  ({4})\n国家/年代：{5} · {6}\n\n坐标：{7:0} km, {8:0} km\n高度：{9:0.0} km  |  航向：{10:0}°\n耐久：{11:0}/{12:0}\n最大速度：{13:0} km/h  |  当前：{14:0} km/h\n探测：{15:0} km  |  特征系数：{16:0.0}\n\nRWR：{17}（{18}）\nECM：{19}\n控制：{20}  |  手动目标：{21}\n自动并行交战：{22}  |  每目标：{23} 枚\n雷达跟踪通道：{24}\n命中率修正：×{25:0.00}  |  伤害修正：×{26:0.00}\n\n{27}\n{28}\n当前弹药：\n{29}\n\n说明：{30}\n\n公开资料：\n{31}",
                unit.Faction == Core.Faction.Defender ? "蓝方 / 防守" : "红方 / 进攻",
                Core.DataCatalog.DisplayKind(unit.Definition.Kind), symbol.EntityLabel, symbol.Sidc, Core.NatoSymbology.StandardName,
                unit.Definition.Country, unit.Definition.ServicePeriod, unit.X, unit.Y, unit.AltitudeKm, unit.HeadingDegrees,
                unit.HitPoints, unit.MaxHitPoints, unit.MaxSpeedKph, effectiveSpeed, unit.DetectionKm, unit.SignatureScale,
                unit.HasRwr ? "有" : "无", Core.SimulationWorld.DescribeRwrProfile(unit), unit.HasEcm ? "有" : "无",
                unit.AutoControl ? "自动" : "手动", manual, unit.AutoEngagementChannels, unit.AutoMissilesPerTarget, unit.RadarTrackChannels,
                unit.AccuracyMultiplier, unit.DamageMultiplier, service, ew, weapons, unit.Definition.Notes, unit.Definition.PublicSourceUrl);
            var environment = string.Format("\n\n环境：{0} · 地形高 {1:0.00} km · 林密 {2:P0} · 水面 {3:P0}\n局部天气：{4} {5:P0}\n传感器扫描：{6}\n执行：{7}\n机场：{8}",
                Core.SimulationWorld.DescribeTerrain(terrain.Surface), terrain.ElevationKm, terrain.ForestDensity, terrain.WaterCoverage,
                Core.SimulationWorld.DescribeWeather(weather.Type), weather.Intensity, scanAge, sensorExecution, airport);
            var rwr = unit.HasRwr ? "\nRWR 当前告警：" + rwrWarnings : string.Empty;
            return text + maritime + environment + rwr + BuildManualEngagementEstimate(unit, manualTarget, manualContact);
        }

        private string BuildManualEngagementEstimate(Core.Unit source, Core.Unit target, Core.RadarContact contact)
        {
            if (source == null || target == null || contact == null)
                return string.Empty;
            if (contact.Detail != Core.RadarContactDetail.Identified)
                return "\n手动交战预估：航迹尚未完成型号识别，等待更可靠的识别或雷达控制台锁定。";
            var distance = Math.Sqrt((source.X - target.X) * (source.X - target.X) + (source.Y - target.Y) * (source.Y - target.Y));
            Core.MountedWeapon best = null;
            var bestChance = 0d;
            foreach (var mounted in source.Loadout)
            {
                if (mounted.RemainingCount <= 0 || mounted.Definition.RangeKm < distance)
                    continue;
                var chance = _world.EstimateHitChance(source, mounted.Definition, target);
                if (best == null || chance > bestChance)
                {
                    best = mounted;
                    bestChance = chance;
                }
            }
            return best == null
                ? string.Format("\n手动交战预估：目标距离 {0:0} km，当前无可用射程内武器。", distance)
                : string.Format("\n手动交战预估：{0} · 距离 {1:0} km · 计算命中率 {2:P0}。", best.Definition.Name, distance, bestChance);
        }

        private static string DescribeAirMission(Core.AirMissionState state)
        {
            switch (state)
            {
                case Core.AirMissionState.Combat: return "作战";
                case Core.AirMissionState.ReturningForRearm: return "返场补弹";
                case Core.AirMissionState.Rearming: return "机场补给（15 分钟）";
                case Core.AirMissionState.ReturningForRepair: return "受损返场（半速）";
                case Core.AirMissionState.Repairing: return "机场维修（15 分钟）";
                default: return state.ToString();
            }
        }

        private static string DescribeSonarMode(Core.SonarMode mode)
        {
            return mode switch
            {
                Core.SonarMode.HullMounted => "舰壳声纳",
                Core.SonarMode.TowedArray => "拖曳阵列",
                Core.SonarMode.VariableDepth => "变深声纳",
                Core.SonarMode.HullAndTowed => "舰壳 + 拖曳阵列",
                _ => "无"
            };
        }

        private string GroundResupplyText(Core.Unit unit)
        {
            if (!unit.IsGroundUnit || unit.Loadout.Count == 0) return string.Empty;
            var durationMinutes = Core.SimulationWorld.GroundResupplyDurationSeconds / 60d;
            if (!unit.EmptySinceSimulationSeconds.HasValue) return string.Format("地面补给：全部弹药耗尽后 {0:0} 分钟模拟时间自动补满。", durationMinutes);
            var remaining = Math.Max(0, durationMinutes - (_world.ElapsedSimulationSeconds - unit.EmptySinceSimulationSeconds.Value) / 60d);
            return string.Format("地面补给：弹药耗尽，预计 {0:0.0} 分钟后补满。", remaining);
        }

        private void DrawEventLog(Rect side)
        {
            GUI.Label(new Rect(side.x + 12, side.y + 73, side.width - 24, 23), "战场事件（最近 160 条）", _label);
            var view = new Rect(side.x + 12, side.y + 101, side.width - 24, side.height - 113);
            var content = new Rect(0, 0, view.width - 18, Mathf.Max(view.height - 4, _events.Count * 35 + 8));
            _inspectorScroll = GUI.BeginScrollView(view, _inspectorScroll, content);
            for (var index = 0; index < _events.Count; index++)
                GUI.Label(new Rect(2, 3 + index * 35, content.width - 5, 32), _events[index], _small);
            if (_events.Count == 0)
                GUI.Label(new Rect(2, 3, content.width - 4, 44), _world.UsesFogOfWar
                    ? "自由对抗中，详细事件仅能由己方传感器和状态栏确认；未探测敌情不会写入这里。"
                    : "暂无事件。", _small);
            GUI.EndScrollView();
        }

        private void DrawDeploymentPanel(Rect side)
        {
            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 24, 22), "部署阶段：从公开单位目录放置", _small);
            if (GUI.Button(new Rect(side.x + 12, side.y + 68, 96, 25), _deployForDefender ? "蓝方 / 防守" : "红方 / 进攻"))
                _deployForDefender = !_deployForDefender;
            if (!(_world.Mode == Core.GameMode.FreeBattle && _world.BattleStarted)
                && GUI.Button(new Rect(side.x + 114, side.y + 68, 84, 25), _world.PlayerFaction == Core.Faction.Defender ? "指挥：蓝方" : "指挥：红方"))
                TogglePlayerFaction();
            if (GUI.Button(new Rect(side.x + 204, side.y + 68, 78, 25), "清空战场"))
            {
                ClearWorld();
            }
            if (_world.Mode == Core.GameMode.FreeBattle && !_world.BattleStarted && GUI.Button(new Rect(side.x + 288, side.y + 68, side.width - 300, 25), "开始对抗"))
            {
                ToggleSimulation();
            }

            _deploymentKindIndex = GUI.SelectionGrid(new Rect(side.x + 12, side.y + 99, side.width - 24, 76), _deploymentKindIndex, DeploymentKindLabels, 5);
            if (GUI.Button(new Rect(side.x + 12, side.y + 178, side.width - 24, 24), _selectingBallistic ? "切换为单位目录" : "弹道导弹（指定发射点与目标）"))
                _selectingBallistic = !_selectingBallistic;
            var definitions = _selectingBallistic ? null : Core.DataCatalog.GetDeployableUnits(DeploymentKinds[_deploymentKindIndex]);
            var ballistics = _selectingBallistic ? Core.DataCatalog.BallisticMissiles : null;
            const float catalogRowHeight = 50f;
            var entryCount = _selectingBallistic ? ballistics.Count : definitions.Count;
            var scrollArea = new Rect(side.x + 12, side.y + 207, side.width - 24, side.height - 276);
            var content = new Rect(0, 0, scrollArea.width - 18, Mathf.Max(scrollArea.height - 4, entryCount * catalogRowHeight + 6));
            _deploymentScroll = GUI.BeginScrollView(scrollArea, _deploymentScroll, content);
            for (var index = 0; index < entryCount; index++)
            {
                var name = _selectingBallistic ? ballistics[index].Name : definitions[index].Name;
                var selected = _selectingBallistic
                    ? _pendingBallistic != null && _pendingBallistic.Id == ballistics[index].Id
                    : _pendingDeployment != null && _pendingDeployment.Id == definitions[index].Id;
                var detail = _selectingBallistic
                    ? string.Format("射程 {0:0} km · {1}", ballistics[index].RangeKm, ballistics[index].Guidance)
                    : string.Format("{0} · {1} · {2}", Core.DataCatalog.DisplayKind(definitions[index].Kind), definitions[index].Country, definitions[index].ServicePeriod);
                var text = (selected ? "▶ " : string.Empty) + name + "\n" + detail;
                if (GUI.Button(new Rect(2, 3 + index * catalogRowHeight, content.width - 4, catalogRowHeight - 4), text))
                {
                    if (_selectingBallistic)
                    {
                        _pendingBallistic = ballistics[index];
                        _pendingBallisticLaunch = null;
                        _pendingDeployment = null;
                        _catalogPreviewBallistic = ballistics[index];
                        _catalogPreviewUnit = null;
                        _commandStatus = string.Format("已选择 {0}，请先点击地图内的发射位置。", ballistics[index].Name);
                    }
                    else
                    {
                        _pendingDeployment = definitions[index];
                        _pendingBallistic = null;
                        _pendingBallisticLaunch = null;
                        _catalogPreviewUnit = definitions[index];
                        _catalogPreviewBallistic = null;
                        _commandStatus = string.Format("已选择 {0}，请在地图内点击部署位置。", definitions[index].Name);
                    }
                }
            }
            GUI.EndScrollView();
            if (GUI.Button(new Rect(side.x + 12, side.yMax - 57, 86, 25), "取消部署"))
            {
                _pendingDeployment = null;
                _pendingBallistic = null;
                _pendingBallisticLaunch = null;
                _commandStatus = "已取消待部署对象。";
            }
            if (GUI.Button(new Rect(side.x + 104, side.yMax - 57, 108, 25), "撤销最后弹道"))
            {
                if (_world.QueuedBallisticLaunches.Count == 0)
                {
                    _commandStatus = "没有可撤销的预置弹道导弹。";
                }
                else
                {
                    var order = _world.QueuedBallisticLaunches[_world.QueuedBallisticLaunches.Count - 1];
                    _commandStatus = _world.CancelQueuedBallisticLaunch(order.Id, out var cancelReason)
                        ? "已撤销：" + order.Weapon.Name
                        : cancelReason;
                }
            }
            if (GUI.Button(new Rect(side.x + 218, side.yMax - 57, 84, 25), "查看资料"))
            {
                if (_catalogPreviewUnit != null || _catalogPreviewBallistic != null)
                {
                    _catalogDetailsScroll = Vector2.zero;
                    _showCatalogDetails = true;
                    _commandStatus = "正在查看目录公开资料；返回后可继续部署。";
                }
                else
                {
                    _commandStatus = "请先从目录选择一个单位或弹道导弹。";
                }
            }
            var pending = _pendingBallistic != null
                ? (_pendingBallisticLaunch.HasValue ? "待指定目标：" : "待指定发射点：") + _pendingBallistic.Name
                : _pendingDeployment == null
                    ? string.Format("预置弹道：{0} 枚 · {1}", _world.QueuedBallisticLaunches.Count, _commandStatus)
                    : "待部署：" + _pendingDeployment.Name;
            GUI.Label(new Rect(side.x + 12, side.yMax - 29, side.width - 24, 24), pending, _small);
        }

        private void DrawCatalogDetails(Rect side)
        {
            var definition = _catalogPreviewUnit;
            var ballistic = _catalogPreviewBallistic;
            if (definition == null && ballistic == null)
            {
                _showCatalogDetails = false;
                _commandStatus = "目录资料已失效，请重新选择条目。";
                return;
            }

            var title = definition != null ? "目录资料：" + definition.Name : "弹道导弹资料：" + ballistic.Name;
            var sourceUrl = definition != null ? definition.PublicSourceUrl : ballistic.PublicSourceUrl;
            var text = definition != null ? BuildCatalogUnitDetails(definition) : BuildCatalogBallisticDetails(ballistic);
            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 126, 23), title, _label);
            if (GUI.Button(new Rect(side.xMax - 106, side.y + 41, 94, 25), "复制资料链接"))
            {
                GUIUtility.systemCopyBuffer = sourceUrl;
                _commandStatus = "已复制该目录条目的公开资料链接。";
            }

            var view = new Rect(side.x + 12, side.y + 72, side.width - 24, side.height - 141);
            var content = new Rect(0, 0, view.width - 18, Mathf.Max(view.height - 2, text.Length * 6.35f));
            _catalogDetailsScroll = GUI.BeginScrollView(view, _catalogDetailsScroll, content);
            GUI.Label(new Rect(2, 2, content.width - 4, content.height - 4), text, _small);
            GUI.EndScrollView();

            if (GUI.Button(new Rect(side.x + 12, side.yMax - 57, 82, 25), "返回目录"))
            {
                _showCatalogDetails = false;
                _commandStatus = "已返回部署目录；可继续选择位置部署。";
            }
            GUI.Label(new Rect(side.x + 102, side.yMax - 53, side.width - 114, 22), "目录参数为公开资料与透明游戏化数值。", _small);
        }

        private static string BuildCatalogUnitDetails(Core.UnitDefinition definition)
        {
            var symbol = Core.NatoSymbology.ForDefinition(definition);
            var defaultLoadout = definition.DefaultLoadout.Count == 0
                ? "无武器（传感器、机场或目标单位）"
                : string.Join("\n", definition.DefaultLoadout.Select(entry =>
                {
                    var weapon = Core.DataCatalog.GetWeapon(entry.WeaponId);
                    return string.Format("  • {0} ×{1}  ·  {2}  ·  {3:0} km  ·  {4}", weapon.Name, entry.Count, DescribeWeaponRole(weapon.Role), weapon.RangeKm, weapon.Guidance);
                }));
            var compatible = definition.CompatibleWeaponIds.Count == 0
                ? "无"
                : string.Join("、", definition.CompatibleWeaponIds.Select(id => Core.DataCatalog.GetWeapon(id).Name));
            var countermeasures = definition.DefaultCountermeasureCount > 0
                ? definition.DefaultCountermeasureCount
                : definition.Kind is Core.UnitKind.Aircraft or Core.UnitKind.Helicopter ? 24 : 0;
            var sensor = definition.RadarBand == Core.RadarBand.None
                ? "传感器：无专用雷达 / 使用单位探测模型"
                : string.Format("传感器：{0}  ·  {1}  ·  搜索方位 {2:0}°  ·  重访 {3:0.0}s  ·  波束 {4:0}°",
                    Core.SimulationWorld.DescribeRadarBand(definition.RadarBand),
                    Core.SimulationWorld.DescribeRadarRecognition(definition.RadarRecognition),
                    definition.RadarAzimuthDegrees <= 0 ? 360 : definition.RadarAzimuthDegrees,
                    definition.RadarRotationPeriodSeconds,
                    definition.RadarBeamWidthDegrees);
            var rwr = definition.HasRwr
                ? string.Format("RWR：有  ·  接收 {0:0} km  ·  覆盖 {1:0}°  ·  方位 {2}  ·  辐射源辨识 {3}",
                    definition.RwrDetectionKm, definition.RwrCoverageDegrees,
                    Core.SimulationWorld.DescribeRwrBearingResolution(definition.RwrBearingResolution),
                    Core.SimulationWorld.DescribeRwrEmitterRecognition(definition.RwrEmitterRecognition))
                : "RWR：无";
            var ew = definition.ElectronicWarfareRadiusKm > 0
                ? string.Format("电子战：覆盖 {0:0} km  ·  公开游戏压制系数 {1:P0}", definition.ElectronicWarfareRadiusKm, definition.ElectronicWarfareEffect)
                : "电子战：无专用覆盖";
            return string.Format(
                "类别：{0}\n国家/年代：{1} · {2}\n军事符号：{3}\nSIDC：{4}  ({5})\n\n公开基础参数\n耐久（游戏）：{6:0}\n最大速度：{7:0} km/h\n基础探测：{8:0} km\n默认高度：{9:0.0} km\n特征系数（游戏）：{10:0.0}\n挂点：{11}\n默认干扰弹：{12}\n自动交战：{13} 个目标 · 每目标最多 {14} 枚 · 雷达跟踪 {15} 通道\n\n{16}\n{17}\n{18}\n\n默认挂载\n{19}\n\n资料库允许的真实兼容武器\n{20}\n\n说明\n{21}\n\n{22}\n\n公开资料\n{23}",
                Core.DataCatalog.DisplayKind(definition.Kind), definition.Country, definition.ServicePeriod,
                symbol.EntityLabel, symbol.Sidc, Core.NatoSymbology.StandardName,
                definition.HitPoints, definition.MaxSpeedKph, definition.DetectionKm, definition.DefaultAltitudeKm,
                definition.SignatureScale, definition.Hardpoints, countermeasures,
                definition.AutoEngagementChannels, definition.AutoMissilesPerTarget, definition.RadarTrackChannels,
                sensor, rwr, ew, defaultLoadout, compatible, definition.Notes,
                Core.DataCatalog.CatalogNotice, definition.PublicSourceUrl);
        }

        private static string BuildCatalogBallisticDetails(Core.WeaponDefinition ballistic)
        {
            return string.Format(
                "类别：弹道导弹（直接指定发射点与目标）\n\n公开基础参数\n射程：{0:0} km\n速度（游戏轨迹）：{1:0.00} km/s\n战斗部：{2:0.#} kg\n制导：{3}\n基础命中率（透明游戏模型）：{4:P0}\n发射间隔：{5:0.0}s\n\n部署规则\n选择后先在地图点击发射位置，再点击敌方目标；在自由对抗开始瞬间直接发射，不以发射车单位占位。\n\n{6}\n\n公开资料\n{7}",
                ballistic.RangeKm, ballistic.SpeedKmPerSecond, ballistic.WarheadKg, ballistic.Guidance,
                ballistic.BaseHitChance, ballistic.CooldownSeconds, Core.DataCatalog.CatalogNotice, ballistic.PublicSourceUrl);
        }

        private static string DescribeWeaponRole(Core.WeaponRole role)
        {
            switch (role)
            {
                case Core.WeaponRole.AirToAir: return "空对空";
                case Core.WeaponRole.AirToGround: return "空对地";
                case Core.WeaponRole.SurfaceToAir: return "地对空";
                case Core.WeaponRole.Ballistic: return "弹道";
                case Core.WeaponRole.Gun: return "机炮";
                default: return role.ToString();
            }
        }

        private void DrawSavePanel(Rect side)
        {
            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 24, 23), "本地战局存档", _label);
            GUI.Label(new Rect(side.x + 12, side.y + 68, side.width - 24, 29), "快速/命名状态保留在游戏目录内；也可按下方路径导出或加载原版兼容文件。", _small);
            GUI.Label(new Rect(side.x + 12, side.y + 101, side.width - 24, 20), "新存档名称（可留空自动命名）", _small);
            _saveSlotName = GUI.TextField(new Rect(side.x + 12, side.y + 122, side.width - 24, 25), _saveSlotName ?? string.Empty);
            if (GUI.Button(new Rect(side.x + 12, side.y + 152, 94, 25), "创建存档"))
            {
                if (CoreStatePersistence.SaveNamed(_world, _saveSlotName, out var savedPath, out var saveMessage))
                {
                    _selectedSavePath = savedPath;
                    _saveSlotName = string.Empty;
                }
                _commandStatus = saveMessage;
            }
            if (GUI.Button(new Rect(side.x + 112, side.y + 152, 94, 25), "快速保存"))
                _commandStatus = CoreStatePersistence.Save(_world, out var quickMessage) ? quickMessage : quickMessage;

            GUI.Label(new Rect(side.x + 12, side.y + 184, side.width - 24, 20), "外部 .sadsave / .json 路径（可粘贴；导出会覆盖同名文件）", _small);
            _externalStatePath = GUI.TextField(new Rect(side.x + 12, side.y + 205, side.width - 24, 25), _externalStatePath ?? string.Empty);
            if (GUI.Button(new Rect(side.x + 12, side.y + 235, 112, 25), "导出到此路径"))
                _commandStatus = CoreStatePersistence.SaveToExternalPath(_world, _externalStatePath, out var exportMessage) ? exportMessage : exportMessage;
            if (GUI.Button(new Rect(side.x + 130, side.y + 235, 112, 25), "从路径加载"))
            {
                if (CoreStatePersistence.LoadFromExternalPath(_world, _externalStatePath, out var externalLoadMessage))
                {
                    _commandStatus = externalLoadMessage;
                    ApplyLoadedState();
                    _showSavePanel = false;
                }
                else
                {
                    _commandStatus = externalLoadMessage;
                }
            }

            var slots = CoreStatePersistence.ListSlots();
            GUI.Label(new Rect(side.x + 12, side.y + 267, side.width - 24, 20), string.Format("游戏目录内的可读取状态（{0}）", slots.Count), _small);
            var scrollArea = new Rect(side.x + 12, side.y + 289, side.width - 24, side.height - 382);
            var content = new Rect(0, 0, scrollArea.width - 18, Mathf.Max(scrollArea.height - 4, slots.Count * 44 + 6));
            _saveSlotScroll = GUI.BeginScrollView(scrollArea, _saveSlotScroll, content);
            for (var index = 0; index < slots.Count; index++)
            {
                var slot = slots[index];
                var selected = string.Equals(slot.FullPath, _selectedSavePath, StringComparison.OrdinalIgnoreCase);
                var title = (selected ? "▶ " : string.Empty) + slot.Label;
                var detail = string.Format("{0:MM-dd HH:mm:ss}  ·  {1:0.0} KiB", slot.UpdatedAtLocal, slot.SizeBytes / 1024d);
                if (GUI.Button(new Rect(2, 3 + index * 44, content.width - 4, 39), title + "\n" + detail))
                    _selectedSavePath = slot.FullPath;
            }
            if (slots.Count == 0)
                GUI.Label(new Rect(2, 3, content.width - 4, 34), "还没有可读取的本地存档。", _small);
            GUI.EndScrollView();

            if (GUI.Button(new Rect(side.x + 12, side.yMax - 57, 76, 25), "读取"))
            {
                if (string.IsNullOrEmpty(_selectedSavePath))
                {
                    _commandStatus = "请先从列表中选择一个存档。";
                }
                else if (CoreStatePersistence.LoadSlot(_world, _selectedSavePath, out var loadMessage))
                {
                    _commandStatus = loadMessage;
                    ApplyLoadedState();
                    _showSavePanel = false;
                }
                else
                {
                    _commandStatus = loadMessage;
                }
            }
            if (GUI.Button(new Rect(side.x + 94, side.yMax - 57, 76, 25), "关闭")) _showSavePanel = false;
            GUI.Label(new Rect(side.x + 12, side.yMax - 29, side.width - 24, 24), _commandStatus, _small);
        }

        private void DrawHelpPanel(Rect side)
        {
            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 24, 23), "战略防空沙盒 · 使用说明", _label);
            const string help =
                "模式\n" +
                "• 沙盒：无限制部署、复制、删除和编辑参数；可随时暂停、继续、保存或加载。\n" +
                "• 自由对抗：开战前选择指挥阵营并部署；防守方必须有大本营，进攻方没有大本营。开战后不能改部署或参数，地图仅显示己方和已探测航迹。\n\n" +
                "• 顶部“沙盒 / 自由对抗”会保留当前的单位、地形和存档状态，仅转换规则；进行中的自由对抗必须先清空战场才能转换。\n\n" +
                "地图与部署\n" +
                "• 顶部“部署”打开单位目录；选择单位后左键地图放置。弹道导弹先指定发射点，再点击敌方地面目标；开战时会直接发射。\n" +
                "• WASD 或方向键平移视角；鼠标滚轮或顶部“缩−/缩+”缩放，“适配”回到完整地图。视角不会越过地图边界。名称仅在鼠标悬停到已显示图标时出现。\n" +
                "• 环境面板可选择小/中/大预设，或添加高地、树林、水面与局部天气。它们会影响雷达、制导与命中概率。\n\n" +
                "交战\n" +
                "• 选中己方单位后可切换自动/手动、指定攻击目标、释放干扰弹或打开雷达控制。\n" +
                "• 自动系统只使用己方已建立的传感器航迹；会优先覆盖更多目标，并将每个目标的自动预约限制为 1–2 枚导弹。具备反导拦截弹的系统会优先处理来袭弹道导弹。\n" +
                "• 飞机或直升机弹药耗尽后会返回己方机场补给 15 分钟模拟时间；受命中后有概率被摧毁，否则半速返场维修。地面单位全部弹药耗尽后 10 分钟自动补满。\n\n" +
                "传感器与雷达控制\n" +
                "• 侧栏默认显示选中单位的 PPI 或飞机前向雷达扇区。雷达 PPI 会显示转动主瓣、旁瓣、杂波、低可信回波和反射候选回波。\n" +
                "• “雷控”可对已探测单位航迹或来袭弹道航迹进行锁定与手动发射。RWR 是否告警取决于接收频段、覆盖角、方位分辨率和辐射源识别能力。\n\n" +
                "存档与资料\n" +
                "• “保存”写入快速本地存档；“存档”可创建和读取多个状态，也可按路径导出或加载原版兼容的 .sadsave / JSON 文件。不会上传数据。\n" +
                "• 参数和性能采用公开资料的透明游戏化数值；APP-6D / MIL-STD-2525D 仅实现本游戏需要的公开符号子集。\n\n" +
                "Esc 可关闭当前面板或取消地图操作。";
            var view = new Rect(side.x + 12, side.y + 75, side.width - 24, side.height - 144);
            var content = new Rect(0, 0, view.width - 18, 920);
            _helpScroll = GUI.BeginScrollView(view, _helpScroll, content);
            GUI.Label(new Rect(2, 2, content.width - 5, content.height - 5), help, _small);
            GUI.EndScrollView();
            if (GUI.Button(new Rect(side.x + 12, side.yMax - 57, 76, 25), "关闭")) _showHelpPanel = false;
            GUI.Label(new Rect(side.x + 96, side.yMax - 53, side.width - 108, 22), "按 Esc 也可返回战略地图。", _small);
        }

        private void ApplyLoadedState()
        {
            _paused = _world.IsPaused;
            _simulationSeconds = (float)_world.ElapsedSimulationSeconds;
            _accumulator = 0;
            _manualSource = null;
            _pendingDeployment = null;
            _pendingBallistic = null;
            _pendingBallisticLaunch = null;
            _placingEnvironment = false;
            _selectedRadarKey = null;
            FitViewToMap();
            SynchronizeCoreContacts();
        }

        private void DrawEnvironmentPanel(Rect side)
        {
            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 24, 23), "战场地形与局部天气", _label);
            GUI.Label(new Rect(side.x + 12, side.y + 67, side.width - 24, 22), "地图下拉选择会重设边界、离线 DEM、树林、水面与天气。", _small);
            var presets = Core.DataCatalog.BattlefieldPresets;
            _battlefieldPresetIndex = Mathf.Clamp(_battlefieldPresetIndex, 0, presets.Count - 1);
            var mapMenuRect = new Rect(side.x + 12, side.y + 94, side.width - 24, 27);
            if (GUI.Button(mapMenuRect, "地图：" + presets[_battlefieldPresetIndex].Name + "  ▾"))
            {
                ToggleBattlefieldPresetMenu(mapMenuRect);
            }
            GUI.Label(new Rect(side.x + 12, side.y + 126, side.width - 24, 40), presets[_battlefieldPresetIndex].Notes, _small);
            GUI.Label(new Rect(side.x + 12, side.y + 170, side.width - 24, 20), string.Format("当前尺寸：{0:0} × {1:0} km", _world.MapWidthKm, _world.MapHeightKm), _small);
            if (GUI.Button(new Rect(side.x + 12, side.y + 193, 45, 24), "宽−")) AdjustBattlefieldSize(-50, 0);
            if (GUI.Button(new Rect(side.x + 62, side.y + 193, 45, 24), "宽+")) AdjustBattlefieldSize(50, 0);
            if (GUI.Button(new Rect(side.x + 112, side.y + 193, 45, 24), "高−")) AdjustBattlefieldSize(0, -50);
            if (GUI.Button(new Rect(side.x + 162, side.y + 193, 45, 24), "高+")) AdjustBattlefieldSize(0, 50);
            if (GUI.Button(new Rect(side.x + 12, side.y + 225, 95, 25), _environmentWeather ? "添加天气" : "添加地形"))
                _environmentWeather = !_environmentWeather;
            if (_environmentWeather)
            {
                _weatherTypeIndex = GUI.SelectionGrid(new Rect(side.x + 12, side.y + 256, side.width - 24, 48), _weatherTypeIndex, WeatherPlacementLabels, 3);
            }
            else
            {
                _terrainTypeIndex = GUI.SelectionGrid(new Rect(side.x + 12, side.y + 256, side.width - 24, 26), _terrainTypeIndex, TerrainPlacementLabels, 3);
            }
            var controlY = side.y + 312;
            DrawEnvironmentAdjustment(side, ref controlY, "区域半径", ref _environmentRadiusKm, 10, 10, 450, "km");
            if (_environmentWeather)
            {
                DrawEnvironmentAdjustment(side, ref controlY, "天气强度", ref _weatherIntensity, .05f, .1f, 1f, string.Empty);
            }
            else if (_terrainTypeIndex == 0)
            {
                DrawEnvironmentAdjustment(side, ref controlY, "树林密度", ref _forestDensity, .05f, .05f, 1f, string.Empty);
            }
            else if (_terrainTypeIndex == 2)
            {
                DrawEnvironmentAdjustment(side, ref controlY, "高地高度", ref _terrainElevationKm, .1f, .1f, 3f, "km");
            }
            if (GUI.Button(new Rect(side.x + 12, controlY + 4, 130, 27), "在地图点击添加"))
            {
                _placingEnvironment = true;
                _commandStatus = "请在地图上点击环境区中心。";
            }
            if (GUI.Button(new Rect(side.x + 148, controlY + 4, 110, 27), "清除环境"))
            {
                _world.ClearEnvironment(out _commandStatus);
                _placingEnvironment = false;
            }
            GUI.Label(new Rect(side.x + 12, controlY + 38, side.width - 24, 52), _placingEnvironment ? "正在等待地图位置；Esc 可取消。" : _commandStatus, _small);
        }

        private void ToggleBattlefieldPresetMenu(Rect anchor)
        {
            if (_world.Mode == Core.GameMode.FreeBattle && _world.BattleStarted)
            {
                _commandStatus = "自由对抗开战后不能切换地图。";
                return;
            }
            _battlefieldPresetMenuAnchor = anchor;
            _showBattlefieldPresetMenu = !_showBattlefieldPresetMenu;
        }

        private void ApplyBattlefieldPresetFromMenu(int index)
        {
            var presets = Core.DataCatalog.BattlefieldPresets;
            if (index < 0 || index >= presets.Count)
                return;
            if (_world.ApplyBattlefieldPreset(presets[index], out var reason))
            {
                _battlefieldPresetIndex = index;
                _showBattlefieldPresetMenu = false;
                FitViewToMap();
                SynchronizeCoreContacts();
                _commandStatus = "已应用地图：" + presets[index].Name;
            }
            else
            {
                _commandStatus = reason;
            }
        }

        private static void DrawEnvironmentAdjustment(Rect side, ref float y, string label, ref float value, float step, float minimum, float maximum, string suffix)
        {
            GUI.Label(new Rect(side.x + 12, y + 4, side.width - 132, 22), string.Format("{0}：{1:0.##}{2}", label, value, suffix), GUI.skin.label);
            if (GUI.Button(new Rect(side.xMax - 118, y, 42, 25), "−")) value = Mathf.Max(minimum, value - step);
            if (GUI.Button(new Rect(side.xMax - 70, y, 42, 25), "+")) value = Mathf.Min(maximum, value + step);
            y += 29;
        }

        private void AdjustBattlefieldSize(double widthDelta, double heightDelta)
        {
            if (_world.Mode == Core.GameMode.FreeBattle && _world.BattleStarted)
            {
                _commandStatus = "自由对抗开战后不能改变战场尺寸。";
                return;
            }
            var width = Math.Max(Core.SimulationWorld.MinimumMapWidthKm, Math.Min(Core.SimulationWorld.MaximumMapWidthKm, _world.MapWidthKm + widthDelta));
            var height = Math.Max(Core.SimulationWorld.MinimumMapHeightKm, Math.Min(Core.SimulationWorld.MaximumMapHeightKm, _world.MapHeightKm + heightDelta));
            _world.SetBattlefieldSize(width, height);
            FitViewToMap();
            _commandStatus = string.Format("战场尺寸已调整为 {0:0} × {1:0} km。", width, height);
            SynchronizeCoreContacts();
        }

        private void DrawCommandControls(Rect area)
        {
            if (_selected == null || _selected.CoreUnit == null)
                return;
            var unit = _selected.CoreUnit;
            if (!CanControlUnit(unit))
            {
                _commandStatus = "自由对抗中只能控制指挥阵营所属单位。";
                return;
            }
            var deploymentLocked = _world.Mode == Core.GameMode.FreeBattle && _world.BattleStarted;
            var automaticText = unit.AutoControl ? "自动：开" : "自动：关";
            if (GUI.Button(new Rect(area.x, area.y, 76, 25), automaticText))
            {
                _world.SetAutomatic(unit, !unit.AutoControl);
                _commandStatus = unit.AutoControl ? "已启用自动控制。" : "已停用自动控制。";
            }
            if (GUI.Button(new Rect(area.x + 81, area.y, 90, 25), "指定攻击目标"))
            {
                _manualSource = unit;
                _commandStatus = string.Format("已选择 {0}；请在地图上点击一个已探测敌方目标。", unit.Label);
            }
            if (unit.IsAirUnit && GUI.Button(new Rect(area.x + 176, area.y, 70, 25), "干扰弹"))
            {
                _commandStatus = _world.ReleaseCountermeasures(unit, out var reason) ? "已释放干扰弹。" : reason;
            }
            if (_world.CanUseRadarConsole(unit))
            {
                if (GUI.Button(new Rect(area.x + 251, area.y, 66, 25), "雷控"))
                {
                    TryOpenRadarConsole(unit);
                }
            }
            else if (unit.IsAirUnit && GUI.Button(new Rect(area.x + 251, area.y, 66, 25), "挂载"))
            {
                if (deploymentLocked) _commandStatus = "自由对抗开战后不能调整挂载。";
                else
                {
                    CloseSidebarOverlays();
                    OpenLoadoutEditor(unit);
                }
            }
            else if (unit.Definition.Kind == Core.UnitKind.Airport && GUI.Button(new Rect(area.x + 251, area.y, 78, 25), "起飞计划"))
            {
                OpenAirportLaunchEditor(unit);
            }
            var pending = _manualSource == null ? _commandStatus : "正在指定：" + _manualSource.Label;
            GUI.Label(new Rect(area.x, area.y + 28, area.width, 24), pending, _small);
            if (GUI.Button(new Rect(area.x, area.y + 53, 70, 24), "参数"))
            {
                if (deploymentLocked) _commandStatus = "自由对抗开战后不能改写单位参数。";
                else
                {
                    CloseSidebarOverlays();
                    OpenParameterEditor(unit);
                }
            }
            if (GUI.Button(new Rect(area.x + 75, area.y + 53, 70, 24), "复制"))
            {
                if (deploymentLocked) _commandStatus = "自由对抗开战后不能复制单位。";
                else CloneSelected(unit);
            }
            if (GUI.Button(new Rect(area.x + 150, area.y + 53, 70, 24), "删除"))
            {
                if (deploymentLocked) _commandStatus = "自由对抗开战后不能删除单位。";
                else DeleteSelected(unit);
            }
        }

        private void OpenAirportLaunchEditor(Core.Unit airport)
        {
            if (airport == null || airport.Definition.Kind != Core.UnitKind.Airport || !CanControlUnit(airport))
            {
                _commandStatus = "请选择可指挥的机场。";
                return;
            }
            if (_world.Mode == Core.GameMode.FreeBattle && _world.BattleStarted)
            {
                _commandStatus = "自由对抗开战后不能修改机场起飞计划。";
                return;
            }
            CloseSidebarOverlays();
            _airportLaunchEditingUnit = airport;
            _showAirportLaunchEditor = true;
            _airportLaunchScroll = Vector2.zero;
            _commandStatus = "机场起飞计划：按模拟时间无限制循环起飞；不会消耗机场库存。";
        }

        private void DrawAirportLaunchEditor(Rect side)
        {
            var airport = _airportLaunchEditingUnit;
            if (airport == null || !_world.Units.Contains(airport) || !airport.IsAlive || airport.Definition.Kind != Core.UnitKind.Airport)
            {
                _showAirportLaunchEditor = false;
                _airportLaunchEditingUnit = null;
                _commandStatus = "机场已不可用，已关闭起飞计划。";
                return;
            }

            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 108, 24), "机场起飞计划：" + airport.Label, _label);
            if (GUI.Button(new Rect(side.xMax - 92, side.y + 42, 80, 25), "关闭"))
            {
                _showAirportLaunchEditor = false;
                _airportLaunchEditingUnit = null;
                return;
            }
            GUI.Label(new Rect(side.x + 12, side.y + 69, side.width - 24, 38), "每条计划持续有效，首架在下一个间隔起飞。沙盒或自由对抗部署阶段均可配置。", _small);

            var candidates = Core.DataCatalog.GetDeployableUnits()
                .Where(definition => definition.Kind is Core.UnitKind.Aircraft or Core.UnitKind.Helicopter)
                .ToList();
            if (candidates.Count == 0)
            {
                GUI.Label(new Rect(side.x + 12, side.y + 112, side.width - 24, 30), "目录中没有可由机场起飞的飞机。", _small);
                return;
            }
            _airportLaunchAircraftIndex = Mathf.Clamp(_airportLaunchAircraftIndex, 0, candidates.Count - 1);
            var selectedDefinition = candidates[_airportLaunchAircraftIndex];
            GUI.Label(new Rect(side.x + 12, side.y + 112, side.width - 24, 20), "待加入型号", _small);
            if (GUI.Button(new Rect(side.x + 12, side.y + 137, 32, 26), "‹"))
                _airportLaunchAircraftIndex = (_airportLaunchAircraftIndex - 1 + candidates.Count) % candidates.Count;
            GUI.Label(new Rect(side.x + 49, side.y + 139, side.width - 98, 42), selectedDefinition.Name + "\n" + selectedDefinition.Country + " · " + selectedDefinition.ServicePeriod, _small);
            if (GUI.Button(new Rect(side.xMax - 44, side.y + 137, 32, 26), "›"))
                _airportLaunchAircraftIndex = (_airportLaunchAircraftIndex + 1) % candidates.Count;

            GUI.Label(new Rect(side.x + 12, side.y + 188, side.width - 24, 21), string.Format("起飞间隔：{0:0} 秒模拟时间", _airportLaunchIntervalSeconds), _small);
            if (GUI.Button(new Rect(side.x + 12, side.y + 213, 42, 25), "−5")) _airportLaunchIntervalSeconds = Mathf.Max(5, _airportLaunchIntervalSeconds - 5);
            if (GUI.Button(new Rect(side.x + 59, side.y + 213, 42, 25), "+5")) _airportLaunchIntervalSeconds = Mathf.Min(86400, _airportLaunchIntervalSeconds + 5);
            if (GUI.Button(new Rect(side.x + 106, side.y + 213, 46, 25), "+30")) _airportLaunchIntervalSeconds = Mathf.Min(86400, _airportLaunchIntervalSeconds + 30);
            if (GUI.Button(new Rect(side.x + 157, side.y + 213, side.width - 169, 25), "加入无限制计划"))
            {
                _commandStatus = _world.AddAirportLaunchOrder(airport, selectedDefinition, _airportLaunchIntervalSeconds, out _, out var reason)
                    ? string.Format("已加入：每 {0:0} 秒起飞 {1}。", _airportLaunchIntervalSeconds, selectedDefinition.Name)
                    : reason;
            }

            var orders = _world.AirportLaunchOrders.Where(order => order.AirportUnitId == airport.Id).ToList();
            GUI.Label(new Rect(side.x + 12, side.y + 247, side.width - 24, 22), string.Format("现有计划（{0}）", orders.Count), _label);
            var view = new Rect(side.x + 12, side.y + 274, side.width - 24, side.height - 342);
            var content = new Rect(0, 0, view.width - 18, Mathf.Max(view.height - 4, orders.Count * 65 + 5));
            _airportLaunchScroll = GUI.BeginScrollView(view, _airportLaunchScroll, content);
            for (var index = 0; index < orders.Count; index++)
            {
                var order = orders[index];
                var y = 3 + index * 65;
                var secondsToLaunch = Math.Max(0, order.NextLaunchSimulationSeconds - _world.ElapsedSimulationSeconds);
                GUI.Label(new Rect(2, y, content.width - 112, 42), string.Format("{0}\n每 {1:0}s · 下次 {2:0.0}s · {3}", order.AircraftDefinition.Name, order.IntervalSeconds, secondsToLaunch, order.Enabled ? "运行" : "暂停"), _small);
                if (GUI.Button(new Rect(content.width - 104, y + 2, 48, 24), order.Enabled ? "暂停" : "启用"))
                    _commandStatus = _world.SetAirportLaunchOrderEnabled(order.Id, !order.Enabled, out var reason) ? "已更新起飞计划。" : reason;
                if (GUI.Button(new Rect(content.width - 52, y + 2, 48, 24), "移除"))
                    _commandStatus = _world.RemoveAirportLaunchOrder(order.Id, out var reason) ? "已移除起飞计划。" : reason;
            }
            GUI.EndScrollView();
            GUI.Label(new Rect(side.x + 12, side.yMax - 62, side.width - 24, 52), _commandStatus, _small);
        }

        private void CloneSelected(Core.Unit unit)
        {
            var clone = _world.Deploy(unit.Definition, unit.Faction, unit.X + 12, unit.Y + 12, out var reason);
            if (clone == null)
            {
                _commandStatus = reason;
                return;
            }
            clone.HeadingDegrees = unit.HeadingDegrees;
            clone.AltitudeKm = unit.AltitudeKm;
            clone.MaxHitPoints = unit.MaxHitPoints;
            clone.HitPoints = Math.Clamp(unit.HitPoints / Math.Max(1, unit.MaxHitPoints) * clone.MaxHitPoints, 0, clone.MaxHitPoints);
            clone.MaxSpeedKph = unit.MaxSpeedKph;
            clone.DetectionKm = unit.DetectionKm;
            clone.SignatureScale = unit.SignatureScale;
            clone.HasRwr = unit.HasRwr;
            clone.HasEcm = unit.HasEcm;
            clone.RwrDetectionKm = unit.RwrDetectionKm;
            clone.RwrDetectableBands = unit.RwrDetectableBands.ToArray();
            clone.RwrBearingResolution = unit.RwrBearingResolution;
            clone.RwrCoverageDegrees = unit.RwrCoverageDegrees;
            clone.RwrEmitterRecognition = unit.RwrEmitterRecognition;
            clone.AutoControl = unit.AutoControl;
            clone.AccuracyMultiplier = unit.AccuracyMultiplier;
            clone.DamageMultiplier = unit.DamageMultiplier;
            clone.AutoEngagementChannels = unit.AutoEngagementChannels;
            clone.AutoMissilesPerTarget = unit.AutoMissilesPerTarget;
            clone.RadarTrackChannels = unit.RadarTrackChannels;
            clone.InitialCountermeasureCount = unit.InitialCountermeasureCount;
            clone.CountermeasureCount = Math.Min(unit.CountermeasureCount, clone.InitialCountermeasureCount);
            clone.ElectronicWarfareRadiusKm = unit.ElectronicWarfareRadiusKm;
            clone.ElectronicWarfareEffect = unit.ElectronicWarfareEffect;
            if (unit.HomeAirportId.HasValue && _world.GetUnit(unit.HomeAirportId.Value) is Core.Unit airport && airport.Faction == clone.Faction)
                clone.HomeAirportId = airport.Id;
            var entries = new List<Core.LoadoutEntry>();
            foreach (var mounted in unit.Loadout) entries.Add(new Core.LoadoutEntry(mounted.Definition.Id, mounted.InitialCount));
            if (_world.Mode == Core.GameMode.Sandbox && UsesExperimentalLoadout(unit))
                _world.TrySetSandboxExperimentalLoadout(clone, entries, out _);
            else
                _world.TrySetLoadout(clone, entries, out _);
            Core.SimulationWorld.EnsureRwrProfile(clone);
            _commandStatus = "已复制：" + clone.Label;
            SynchronizeCoreContacts();
        }

        private void DeleteSelected(Core.Unit unit)
        {
            if (_world.RemoveUnit(unit, out var reason))
            {
                _commandStatus = "已删除单位。";
                _selected = null;
                SynchronizeCoreContacts();
            }
            else _commandStatus = reason;
        }

        private void DrawParameterEditor(Rect side)
        {
            var unit = _parameterEditingUnit;
            var draft = _parameterDraft;
            if (unit == null || draft == null || !_world.Units.Contains(unit))
            {
                CancelParameterEditor(false);
                return;
            }
            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 24, 23), "编辑参数：" + unit.Label, _label);
            GUI.Label(new Rect(side.x + 12, side.y + 66, side.width - 24, 20), "修改保留在草稿中；点击应用后才写入战场。", _small);
            var view = new Rect(side.x + 12, side.y + 89, side.width - 24, side.height - 176);
            var content = new Rect(0, 0, view.width - 18, 530);
            _parameterScroll = GUI.BeginScrollView(view, _parameterScroll, content);
            var y = 4f;
            DrawScrollableAdjustment(content.width, ref y, "耐久上限", draft.MaxHitPoints, 25, 1, 10000, value => draft.MaxHitPoints = value);
            DrawScrollableAdjustment(content.width, ref y, "探测 km", draft.DetectionKm, 10, 0, 2000, value => draft.DetectionKm = value);
            DrawScrollableAdjustment(content.width, ref y, "速度 km/h", draft.MaxSpeedKph, 50, 0, 12000, value => draft.MaxSpeedKph = value);
            DrawScrollableAdjustment(content.width, ref y, "高度 km", draft.AltitudeKm, .5, 0, 100, value => draft.AltitudeKm = value);
            DrawScrollableAdjustment(content.width, ref y, "特征系数", draft.SignatureScale, .1, .2, 12, value => draft.SignatureScale = value);
            DrawScrollableAdjustment(content.width, ref y, "命中率修正", draft.AccuracyMultiplier, .05, .2, 3, value => draft.AccuracyMultiplier = value);
            DrawScrollableAdjustment(content.width, ref y, "伤害修正", draft.DamageMultiplier, .05, .2, 5, value => draft.DamageMultiplier = value);
            DrawScrollableAdjustment(content.width, ref y, "交战通道", draft.AutoEngagementChannels, 1, 1, 32, value => draft.AutoEngagementChannels = (int)value);
            DrawScrollableAdjustment(content.width, ref y, "每目标导弹", draft.AutoMissilesPerTarget, 1, 1, 2, value => draft.AutoMissilesPerTarget = (int)value);

            var enabled = GUI.enabled;
            GUI.enabled = unit.Definition.Kind == Core.UnitKind.Radar;
            DrawScrollableAdjustment(content.width, ref y, "雷达跟踪通道（仅雷达）", draft.RadarTrackChannels, 1, 0, 128, value => draft.RadarTrackChannels = (int)value);
            GUI.enabled = unit.IsAirUnit;
            DrawScrollableAdjustment(content.width, ref y, "干扰弹总数（仅飞行器）", draft.InitialCountermeasureCount, 1, 0, 200, value => draft.InitialCountermeasureCount = (int)value);
            GUI.enabled = unit.Definition.Kind == Core.UnitKind.ElectronicWarfare;
            DrawScrollableAdjustment(content.width, ref y, "电子战覆盖 km（仅电子战）", draft.ElectronicWarfareRadiusKm, 5, 0, 1000, value => draft.ElectronicWarfareRadiusKm = value);
            DrawScrollableAdjustment(content.width, ref y, "电子战压制（仅电子战）", draft.ElectronicWarfareEffect, .01, 0, .65, value => draft.ElectronicWarfareEffect = value);
            GUI.enabled = enabled;

            if (GUI.Button(new Rect(3, y + 4, 82, 25), draft.HasRwr ? "RWR：开" : "RWR：关")) draft.HasRwr = !draft.HasRwr;
            if (GUI.Button(new Rect(90, y + 4, 82, 25), draft.HasEcm ? "ECM：开" : "ECM：关")) draft.HasEcm = !draft.HasEcm;
            if (GUI.Button(new Rect(177, y + 4, 92, 25), draft.AutoControl ? "自动：开" : "自动：关")) draft.AutoControl = !draft.AutoControl;
            GUI.EndScrollView();
            if (GUI.Button(new Rect(side.x + 12, side.yMax - 57, 80, 25), "应用")) ApplyParameterEditor();
            if (GUI.Button(new Rect(side.x + 97, side.yMax - 57, 80, 25), "取消")) CancelParameterEditor();
            GUI.Label(new Rect(side.x + 12, side.yMax - 29, side.width - 24, 24), _commandStatus, _small);
        }

        private void OpenParameterEditor(Core.Unit unit)
        {
            if (unit == null || !CanControlUnit(unit))
            {
                CancelParameterEditor(false);
                _commandStatus = "当前航迹不可编辑参数。";
                return;
            }
            _parameterEditingUnit = unit;
            _parameterDraft = ParameterDraft.FromUnit(unit);
            _parameterScroll = Vector2.zero;
            _showParameterEditor = true;
            _commandStatus = "调整参数后点击应用；取消不会改写单位。";
        }

        private void CancelParameterEditor(bool announce = true)
        {
            _showParameterEditor = false;
            _parameterEditingUnit = null;
            _parameterDraft = null;
            if (announce)
                _commandStatus = "已取消参数编辑，未写入修改。";
        }

        private bool ApplyParameterEditor()
        {
            var unit = _parameterEditingUnit;
            var draft = _parameterDraft;
            if (unit == null || draft == null || !_world.Units.Contains(unit))
            {
                CancelParameterEditor(false);
                _commandStatus = "参数编辑对象已不存在。";
                return false;
            }

            var oldMaximum = Math.Max(1, unit.MaxHitPoints);
            var healthRatio = Math.Clamp(unit.HitPoints / oldMaximum, 0, 1);
            unit.MaxHitPoints = draft.MaxHitPoints;
            unit.HitPoints = unit.MaxHitPoints * healthRatio;
            unit.DetectionKm = draft.DetectionKm;
            unit.MaxSpeedKph = draft.MaxSpeedKph;
            unit.AltitudeKm = draft.AltitudeKm;
            unit.SignatureScale = draft.SignatureScale;
            unit.AccuracyMultiplier = draft.AccuracyMultiplier;
            unit.DamageMultiplier = draft.DamageMultiplier;
            unit.AutoEngagementChannels = Math.Max(1, draft.AutoEngagementChannels);
            unit.AutoMissilesPerTarget = Math.Clamp(draft.AutoMissilesPerTarget, 1, 2);
            unit.RadarTrackChannels = Math.Max(0, draft.RadarTrackChannels);
            unit.InitialCountermeasureCount = Math.Max(0, draft.InitialCountermeasureCount);
            unit.CountermeasureCount = unit.InitialCountermeasureCount;
            unit.ElectronicWarfareRadiusKm = Math.Max(0, draft.ElectronicWarfareRadiusKm);
            unit.ElectronicWarfareEffect = Math.Clamp(draft.ElectronicWarfareEffect, 0, .65);
            unit.HasRwr = draft.HasRwr;
            Core.SimulationWorld.EnsureRwrProfile(unit);
            unit.HasEcm = draft.HasEcm;
            _world.SetAutomatic(unit, draft.AutoControl);
            _showParameterEditor = false;
            _parameterEditingUnit = null;
            _parameterDraft = null;
            _commandStatus = "单位参数已应用。";
            SynchronizeCoreContacts();
            return true;
        }

        private void DrawScrollableAdjustment(float width, ref float y, string label, double value, double step, double minimum, double maximum, Action<double> apply)
        {
            GUI.Label(new Rect(3, y + 4, width - 140, 22), label + "  " + value.ToString("0.##"), _small);
            if (GUI.Button(new Rect(width - 124, y, 44, 25), "−")) apply(Math.Max(minimum, value - step));
            if (GUI.Button(new Rect(width - 74, y, 44, 25), "+")) apply(Math.Min(maximum, value + step));
            y += 29;
        }

        private void DrawRadarConsole(Rect side)
        {
            var controller = _selected == null ? null : _selected.CoreUnit;
            if (controller == null || !CanControlUnit(controller) || !_world.CanUseRadarConsole(controller))
            {
                CloseRadarConsole(false);
                if (controller != null && !CanControlUnit(controller))
                    _commandStatus = "自由对抗中只能控制指挥阵营所属的防空系统。";
                else if (controller == null)
                    _commandStatus = "雷达控制对象已不存在。";
                else
                    _commandStatus = "该单位不支持地面防空雷达控制。";
                return;
            }
            var hasRadar = controller.DetectionKm > 0;
            var screenName = controller.HasSonar ? (hasRadar ? "雷达 / 声纳屏" : "声纳屏") : "雷达屏";
            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 24, 23), screenName + "控制：" + controller.Label, _label);
            GUI.Label(new Rect(side.x + 12, side.y + 68, side.width - 24, 22), controller.HasSonar
                ? "显示传感器网络已发现的水面/水下航迹、空情和来袭武器。青色点为声纳航迹。"
                : "仅列出己方传感器网络已发现的单位和来袭弹道航迹。", _small);
            var contacts = GetCachedRadarContacts(controller);
            var ammunition = controller.Loadout.Count == 0
                ? "无武器"
                : string.Join("；", controller.Loadout.Select(mounted => string.Format("{0} {1}/{2}", mounted.Definition.Name, mounted.RemainingCount, mounted.InitialCount)));
            var systemStatus = string.Format("控制：{0}  ·  冷却：{1:0.0}s  ·  航迹：{2}\n弹药：{3}",
                controller.AutoControl ? "自动" : "手动", controller.CooldownSeconds, contacts.Count, ammunition);
            GUI.Label(new Rect(side.x + 12, side.y + 88, side.width - 24, 38), systemStatus, _small);
            var ppiHeight = Mathf.Clamp(Mathf.Min(side.width - 28, side.height - 245), 96, 230);
            var ppi = new Rect(side.x + 14, side.y + 128, side.width - 28, ppiHeight);
            DrawPpi(ppi, _selected, true, contacts);
            var contactArea = new Rect(side.x + 12, ppi.yMax + 5, side.width - 24, Mathf.Max(0, side.height - (ppi.yMax - side.y) - 115));
            var content = new Rect(0, 0, contactArea.width - 18, Mathf.Max(contactArea.height - 4, contacts.Count * 34 + 5));
            _radarContactScroll = GUI.BeginScrollView(contactArea, _radarContactScroll, content);
            for (var index = 0; index < contacts.Count; index++)
            {
                var contact = contacts[index];
                var selected = contact.Key == _selectedRadarKey;
                var type = contact.IsSonarTrack ? "声纳" : contact.IsBallistic ? "弹道" : contact.Detail == Core.RadarContactDetail.Track ? "未知航迹" : contact.Classification;
                var text = (selected ? "▶ " : "") + string.Format("{0}  ·  {1:0}km  方位{2:0}°", type, contact.RangeKm, contact.BearingDegrees);
                if (GUI.Button(new Rect(2, 3 + index * 34, content.width - 4, 29), text)) _selectedRadarKey = contact.Key;
            }
            GUI.EndScrollView();
            Core.RadarContact chosen = null;
            foreach (var contact in contacts)
            {
                if (contact.Key == _selectedRadarKey)
                {
                    chosen = contact;
                    break;
                }
            }
            var actionY = side.yMax - 57;
            const float actionGap = 4f;
            var actionWidth = Mathf.Max(42f, (side.width - 24 - actionGap * 4) / 5f);
            var actionX = side.x + 12;
            if (GUI.Button(new Rect(actionX, actionY, actionWidth, 25), "自动"))
            {
                _world.SetAutomatic(controller, true);
                _commandStatus = "已切换为自动交战。";
            }
            actionX += actionWidth + actionGap;
            if (GUI.Button(new Rect(actionX, actionY, actionWidth, 25), "解锁"))
            {
                controller.AutoControl = false;
                controller.ManualTargetId = null;
                _commandStatus = "已解除手动锁定。";
            }
            actionX += actionWidth + actionGap;
            if (GUI.Button(new Rect(actionX, actionY, actionWidth, 25), "锁定"))
            {
                if (chosen != null && chosen.UnitId.HasValue && _world.GetUnit(chosen.UnitId.Value) is Core.Unit target && _world.SetManualTarget(controller, target, out var lockReason))
                {
                    _world.SetAutomatic(controller, false);
                    _commandStatus = "已锁定：" + chosen.Label;
                }
                else _commandStatus = chosen == null ? "请选择单位航迹。" : "无法锁定该航迹。";
            }
            actionX += actionWidth + actionGap;
            if (GUI.Button(new Rect(actionX, actionY, actionWidth, 25), "发射"))
            {
                if (chosen != null && chosen.UnitId.HasValue && _world.GetUnit(chosen.UnitId.Value) is Core.Unit target)
                    _commandStatus = _world.CommandFire(controller, target, out var fireReason) ? "已发射：" + chosen.Label : fireReason;
                else if (chosen != null && chosen.ProjectileId.HasValue)
                {
                    Core.Projectile incoming = null;
                    foreach (var projectile in _world.Projectiles) if (projectile.Id == chosen.ProjectileId.Value && projectile.IsAlive) { incoming = projectile; break; }
                    if (incoming == null)
                    {
                        _commandStatus = "无法拦截该航迹。";
                    }
                    else
                    {
                        _commandStatus = _world.CommandIntercept(controller, incoming, out var interceptReason)
                            ? "已发射拦截弹。"
                            : interceptReason;
                    }
                }
                else _commandStatus = "请选择可交战航迹。";
                SynchronizeCoreContacts();
            }
            actionX += actionWidth + actionGap;
            if (GUI.Button(new Rect(actionX, actionY, actionWidth, 25), "关闭")) CloseRadarConsole();
            GUI.Label(new Rect(side.x + 12, side.yMax - 29, side.width - 24, 24), _commandStatus, _small);
        }

        private void DrawAdjustment(Rect side, ref float y, string label, double value, double step, double minimum, double maximum, Action<double> apply)
        {
            GUI.Label(new Rect(side.x + 12, y + 4, side.width - 150, 22), label + "  " + value.ToString("0.##"), _small);
            if (GUI.Button(new Rect(side.xMax - 124, y, 44, 25), "−")) apply(Math.Max(minimum, value - step));
            if (GUI.Button(new Rect(side.xMax - 74, y, 44, 25), "+")) apply(Math.Min(maximum, value + step));
            y += 29;
        }

        private void OpenLoadoutEditor(Core.Unit unit)
        {
            if (unit == null || !unit.IsAirUnit)
            {
                _showLoadoutEditor = false;
                _commandStatus = "挂载编辑仅适用于固定翼飞机和直升机。";
                return;
            }
            _loadoutDraft.Clear();
            foreach (var mounted in unit.Loadout)
                _loadoutDraft[mounted.Definition.Id] = mounted.InitialCount;
            _sandboxExperimentalLoadout = _world.Mode == Core.GameMode.Sandbox && UsesExperimentalLoadout(unit);
            foreach (var weaponId in unit.Definition.CompatibleWeaponIds)
            {
                if (!_loadoutDraft.ContainsKey(weaponId))
                    _loadoutDraft[weaponId] = 0;
            }
            _showLoadoutEditor = true;
            _commandStatus = "调整挂载后点击应用；核心将校验兼容性与挂点。";
        }

        private void ResetLoadoutDraftToDefault(Core.Unit unit)
        {
            _loadoutDraft.Clear();
            foreach (var entry in unit.Definition.DefaultLoadout)
                _loadoutDraft[entry.WeaponId] = entry.Count;
            _loadoutScroll = Vector2.zero;
        }

        private static bool UsesExperimentalLoadout(Core.Unit unit)
        {
            var externalStores = 0L;
            foreach (var mounted in unit.Loadout)
            {
                if (!unit.Definition.CompatibleWeaponIds.Contains(mounted.Definition.Id, StringComparer.OrdinalIgnoreCase))
                    return true;
                if (mounted.Definition.Role != Core.WeaponRole.Gun)
                    externalStores += mounted.InitialCount;
            }
            return unit.Definition.Hardpoints > 0 && externalStores > unit.Definition.Hardpoints;
        }

        private void DrawLoadoutEditor(Rect side)
        {
            var unit = _selected == null ? null : _selected.CoreUnit;
            if (unit == null || !unit.IsAirUnit)
            {
                _showLoadoutEditor = false;
                _commandStatus = "挂载编辑仅适用于固定翼飞机和直升机。";
                return;
            }
            GUI.Label(new Rect(side.x + 12, side.y + 43, side.width - 24, 23), "编辑挂载：" + unit.Label, _label);
            var sandbox = _world.Mode == Core.GameMode.Sandbox;
            GUI.Label(new Rect(side.x + 12, side.y + 68, side.width - 24, 22), _sandboxExperimentalLoadout ? "实验模式：可测试任意非弹道武器，不代表真实兼容性或挂点。" : "真实模式：非机炮武器按公开兼容性和挂点数校验。", _small);
            var top = side.y + 96;
            if (sandbox)
            {
                if (GUI.Button(new Rect(side.x + 12, top, 124, 25), _sandboxExperimentalLoadout ? "实验挂载：开" : "实验挂载：关"))
                {
                    _sandboxExperimentalLoadout = !_sandboxExperimentalLoadout;
                    _loadoutScroll = Vector2.zero;
                    if (!_sandboxExperimentalLoadout)
                    {
                        ResetLoadoutDraftToDefault(unit);
                        _commandStatus = "已回到真实兼容模式，并恢复资料库默认挂载。";
                    }
                    else
                    {
                        _commandStatus = "实验挂载已开启：仅沙盒可用，弹道导弹仍必须在地图上指定目标部署。";
                    }
                }
                GUI.Label(new Rect(side.x + 142, top + 4, side.width - 166, 22), "自由对抗始终强制真实模式。", _small);
                top += 30;
            }
            var ids = _sandboxExperimentalLoadout
                ? Core.DataCatalog.Weapons.Where(weapon => weapon.Role != Core.WeaponRole.Ballistic).Select(weapon => weapon.Id).OrderBy(id => id).ToArray()
                : unit.Definition.CompatibleWeaponIds;
            var scrollArea = new Rect(side.x + 12, top, side.width - 24, side.height - (top - side.y) - 165);
            var content = new Rect(0, 0, scrollArea.width - 18, Mathf.Max(scrollArea.height - 4, ids.Count * 34 + 6));
            _loadoutScroll = GUI.BeginScrollView(scrollArea, _loadoutScroll, content);
            for (var index = 0; index < ids.Count; index++)
            {
                var weapon = Core.DataCatalog.GetWeapon(ids[index]);
                var count = _loadoutDraft.ContainsKey(weapon.Id) ? _loadoutDraft[weapon.Id] : 0;
                var y = 3 + index * 34;
                GUI.Label(new Rect(3, y + 6, content.width - 112, 24), weapon.Name + "  " + weapon.Guidance, _small);
                if (GUI.Button(new Rect(content.width - 105, y + 3, 25, 25), "−"))
                    _loadoutDraft[weapon.Id] = Mathf.Max(0, count - 1);
                GUI.Label(new Rect(content.width - 76, y + 6, 28, 22), count.ToString(), _label);
                if (GUI.Button(new Rect(content.width - 45, y + 3, 25, 25), "+"))
                    _loadoutDraft[weapon.Id] = Mathf.Min(999, count + 1);
            }
            GUI.EndScrollView();
            if (GUI.Button(new Rect(side.x + 12, side.yMax - 57, 74, 25), "应用"))
            {
                var entries = new List<Core.LoadoutEntry>();
                foreach (var pair in _loadoutDraft)
                {
                    if (pair.Value > 0)
                        entries.Add(new Core.LoadoutEntry(pair.Key, pair.Value));
                }
                string reason;
                var applied = _sandboxExperimentalLoadout
                    ? _world.TrySetSandboxExperimentalLoadout(unit, entries, out reason)
                    : _world.TrySetLoadout(unit, entries, out reason);
                if (applied)
                {
                    _commandStatus = _sandboxExperimentalLoadout ? "实验挂载已应用（仅沙盒）。" : "挂载已应用。";
                    _showLoadoutEditor = false;
                    SynchronizeCoreContacts();
                }
                else
                {
                    _commandStatus = reason;
                }
            }
            if (GUI.Button(new Rect(side.x + 91, side.yMax - 57, 74, 25), "取消"))
            {
                _showLoadoutEditor = false;
                _commandStatus = "已取消挂载编辑。";
            }
            if (GUI.Button(new Rect(side.x + 170, side.yMax - 57, 100, 25), "恢复默认"))
            {
                ResetLoadoutDraftToDefault(unit);
                _commandStatus = "已恢复资料库默认挂载；尚未应用。";
            }
            GUI.Label(new Rect(side.x + 12, side.yMax - 29, side.width - 24, 24), _commandStatus, _small);
        }

        private string DescribeSelected()
        {
            if (_selected == null || _selected.CoreUnit == null)
                return "未选择单位。";
            if (_selected.Kind == DisplayKind.Aircraft || _selected.Kind == DisplayKind.HostileAircraft || _selected.Kind == DisplayKind.Helicopter)
                return string.Format("高度 {0:0.0} km  ·  RWR {1:0}%  ·  {2}", _selected.AltitudeKm, _selected.Threat * 100, Core.SimulationWorld.DescribeRwrProfile(_selected.CoreUnit));
            return Core.SimulationWorld.DescribeSensorProfile(_selected.CoreUnit);
        }

        private void DrawPpi(Rect area, Contact owner, bool allowContactSelection = false, IReadOnlyList<Core.RadarContact> suppliedContacts = null)
        {
            var repaint = Event.current.type == EventType.Repaint;
            var picking = allowContactSelection && Event.current.type == EventType.MouseDown && Event.current.button == 0;
            if (!repaint && !picking)
                return;
            var center = area.center;
            var radius = Mathf.Min(area.width, area.height) * .43f;
            var scan = _world.GetRadarScanPresentation(owner.CoreUnit);
            var displayRange = Mathf.Max(10f, (float)scan.DisplayRangeKm);
            if (repaint)
            {
                Fill(area, new Color(.025f, .07f, .055f));
                DrawCircle(center, radius, new Color(.2f, .72f, .5f), 2);
                DrawCircle(center, radius * .66f, new Color(.1f, .34f, .24f), 1);
                DrawCircle(center, radius * .33f, new Color(.1f, .34f, .24f), 1);
                DrawLine(new Vector2(center.x - radius, center.y), new Vector2(center.x + radius, center.y), new Color(.12f, .4f, .28f), 1);
                DrawLine(new Vector2(center.x, center.y - radius), new Vector2(center.x, center.y + radius), new Color(.12f, .4f, .28f), 1);
                var sweep = CoreBearingToGui((float)scan.BeamBearingDegrees);
                var sidelobeOffset = Mathf.Max(12f, (float)scan.BeamWidthDegrees * 1.5f);
                DrawPpiBeam(center, radius, sweep, new Color(.25f, 1f, .62f, .7f), Mathf.Max(2, (float)scan.BeamWidthDegrees * .14f), 1f);
                DrawPpiBeam(center, radius, sweep - sidelobeOffset, new Color(.25f, 1f, .62f, .18f), 2, .22f);
                DrawPpiBeam(center, radius, sweep + sidelobeOffset, new Color(.25f, 1f, .62f, .18f), 2, .22f);
                DrawPpiBeam(center, radius, sweep + 180, new Color(.25f, 1f, .62f, .10f), 2, .11f);
                for (var i = 0; i < 52; i++)
                {
                    var angle = i * 137.5f;
                    var fraction = .38f + Mathf.Repeat(i * .173f, .55f);
                    var p = center + HeadingVector(angle) * radius * fraction;
                    var c = i % 3 == 0 ? new Color(.42f, .82f, .51f, .22f) : new Color(.31f, .58f, .41f, .11f);
                    Fill(new Rect(p.x, p.y, 2, 2), c);
                }
            }

            string pickedContactKey = null;
            var mouse = Event.current.mousePosition;
            var contacts = suppliedContacts ?? GetCachedRadarContacts(owner.CoreUnit);
            foreach (var contact in contacts)
            {
                if (contact.RangeKm > displayRange)
                    continue;
                var bearing = CoreBearingToGui((float)contact.BearingDegrees);
                var p = center + HeadingVector(bearing) * radius * Mathf.Clamp01((float)contact.RangeKm / displayRange);
                if (repaint)
                {
                    var isTrackOnly = contact.Detail == Core.RadarContactDetail.Track;
                    var color = contact.IsSonarTrack
                        ? new Color(.28f, .88f, 1f, isTrackOnly ? .58f : .92f)
                        : isTrackOnly ? new Color(.9f, .8f, .25f, .55f) : new Color(.55f, 1f, .7f);
                    Fill(new Rect(p.x - 3, p.y - 3, 6, 6), color);
                    if (contact.IsSonarTrack)
                    {
                        DrawCircle(p, 6.5f, new Color(.28f, .88f, 1f, .5f), 1);
                    }
                    else
                    {
                        var rays = GetCachedRadarRayBundle(owner.CoreUnit, contact);
                        if (rays.ReflectedReturns > 0)
                        {
                            var ghost = p + HeadingVector(bearing + 7f) * 8f;
                            Fill(new Rect(ghost.x - 2, ghost.y - 2, 4, 4), new Color(.95f, .65f, .18f, (float)Mathf.Clamp((float)rays.ReflectedReturnStrength, .16f, .6f)));
                        }
                    }
                }
                if (picking && Vector2.Distance(mouse, p) <= 10)
                    pickedContactKey = contact.Key;
            }
            if (!string.IsNullOrEmpty(pickedContactKey))
            {
                _selectedRadarKey = pickedContactKey;
                _commandStatus = "已在雷达屏选择航迹。";
                Event.current.Use();
            }
            if (repaint)
            {
                var sensor = owner.CoreUnit.HasSonar
                    ? (owner.CoreUnit.DetectionKm > 0 ? "雷达 + 声纳" : "声纳全周扫描")
                    : Core.SimulationWorld.DescribeRadarBand(owner.CoreUnit.Definition.RadarBand);
                GUI.Label(new Rect(area.x + 8, area.y + 7, 260, 21), string.Format("PPI · {0} · {1:0} km", sensor, displayRange), _smallLight);
            }
        }

        private void DrawAircraftFan(Rect area, Contact aircraft)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Fill(area, new Color(.027f, .065f, .08f));
            var origin = new Vector2(area.center.x, area.yMax - 20);
            var radius = Mathf.Min(area.width * .46f, area.height - 35);
            var azimuth = ResolveDisplayRadarAzimuthDegrees(aircraft.CoreUnit);
            var heading = CoreBearingToGui(aircraft.Heading);
            DrawArc(origin, radius, heading - azimuth * .5f, azimuth, new Color(.25f, .72f, 1f), 2);
            DrawArc(origin, radius * .66f, heading - azimuth * .5f, azimuth, new Color(.14f, .42f, .62f), 1);
            DrawLine(origin, origin + HeadingVector(heading - azimuth * .5f) * radius, new Color(.17f, .5f, .7f), 1);
            DrawLine(origin, origin + HeadingVector(heading + azimuth * .5f) * radius, new Color(.17f, .5f, .7f), 1);
            DrawLine(origin, origin + HeadingVector(heading) * radius, new Color(.35f, .9f, 1f), 2);

            foreach (var contact in GetCachedRadarContacts(aircraft.CoreUnit))
            {
                var range = (float)contact.RangeKm;
                var bearing = CoreBearingToGui((float)contact.BearingDegrees);
                if (range > aircraft.DetectionKm || Mathf.Abs(Mathf.DeltaAngle(heading, bearing)) > azimuth * .5f)
                    continue;
                var p = origin + HeadingVector(bearing) * radius * range / Mathf.Max(aircraft.DetectionKm, 1);
                Fill(new Rect(p.x - 3, p.y - 3, 6, 6), contact.Detail == Core.RadarContactDetail.Track ? new Color(.9f, .8f, .25f) : _red);
            }
            if (aircraft.Threat > 0)
                GUI.Label(new Rect(area.x + 8, area.y + 7, area.width - 16, 20), aircraft.Threat > .6f ? "RWR：主瓣照射 / 跟踪告警" : "RWR：旁瓣辐射告警（方位较粗）", _smallLight);
            else
                GUI.Label(new Rect(area.x + 8, area.y + 7, area.width - 16, 20), "飞机前向雷达扇区 / RWR 覆盖", _smallLight);
        }

        private static float ResolveDisplayRadarAzimuthDegrees(Core.Unit sensor)
        {
            if (sensor?.Definition?.RadarAzimuthDegrees > 0)
                return Mathf.Clamp((float)sensor.Definition.RadarAzimuthDegrees, 5f, 360f);
            // 与核心 ResolveRadarAzimuthDegrees 的默认值严格一致：普通机载雷达前向
            // 120°，只有目录明确声明旋转/全向雷达的预警机等平台才显示 360°。
            return sensor != null && sensor.IsAirUnit ? 120f : 360f;
        }

        private static bool UsesForwardRadarSector(Core.Unit sensor)
            => sensor != null && sensor.IsAirUnit && ResolveDisplayRadarAzimuthDegrees(sensor) < 359.9f;

        private static bool IsInsideDisplayRadarSector(float guiBearing, float coreHeading, float azimuth)
        {
            if (azimuth >= 359.9f)
                return true;
            return Mathf.Abs(Mathf.DeltaAngle(CoreBearingToGui(coreHeading), guiBearing)) <= azimuth * .5f + .01f;
        }

        private static void DrawRadarSectorOutline(Vector2 center, float radius, float coreHeading, float azimuth, Color color, float width)
        {
            if (radius <= 0)
                return;
            if (azimuth >= 359.9f)
            {
                DrawCircle(center, radius, color, width);
                return;
            }

            var heading = CoreBearingToGui(coreHeading);
            var start = heading - azimuth * .5f;
            DrawArc(center, radius, start, azimuth, color, width);
            DrawLine(center, center + HeadingVector(start) * radius, color, Mathf.Max(.7f, width * .8f));
            DrawLine(center, center + HeadingVector(start + azimuth) * radius, color, Mathf.Max(.7f, width * .8f));
        }

        private static bool UsesInfrastructureStatus(DisplayKind kind)
        {
            return kind is DisplayKind.Airport or DisplayKind.Headquarters;
        }

        private void DrawInfrastructureStatus(Rect area, Contact contact)
        {
            if (Event.current.type != EventType.Repaint || contact?.CoreUnit == null)
                return;

            var unit = contact.CoreUnit;
            Fill(area, new Color(.045f, .075f, .09f));
            var accent = contact.Friendly ? _blue : _red;
            DrawNatoFrame(area.center + new Vector2(0, -36), accent, new Color(accent.r, accent.g, accent.b, .18f), contact.Friendly, false, contact.NatoFrame);
            DrawNatoGraphic(area.center + new Vector2(0, -36), accent, contact.Kind, contact.NatoGraphic);

            string headline;
            string details;
            if (contact.Kind == DisplayKind.Airport)
            {
                var assignedAir = _world.Units.Count(candidate => candidate.IsAlive && candidate.IsAirUnit && candidate.HomeAirportId == unit.Id);
                var servicingAir = _world.Units.Count(candidate => candidate.IsAlive && candidate.IsAirUnit
                    && candidate.HomeAirportId == unit.Id
                    && candidate.AirMission is Core.AirMissionState.Rearming or Core.AirMissionState.Repairing);
                headline = "机场状态 / 起降与补给节点";
                details = string.Format("归属飞机：{0}  ·  当前补给/维修：{1}\n耐久：{2:0}/{3:0}\n弹药耗尽的己方飞机会在此补给；受损飞机会在此维修 15 分钟模拟时间。",
                    assignedAir, servicingAir, unit.HitPoints, unit.MaxHitPoints);
                DrawLine(area.center + new Vector2(-55, 36), area.center + new Vector2(55, -14), accent, 2);
                DrawLine(area.center + new Vector2(-16, 25), area.center + new Vector2(1, 8), accent, 1);
                DrawLine(area.center + new Vector2(10, 4), area.center + new Vector2(27, -13), accent, 1);
            }
            else
            {
                var nearbyDefenders = _world.Units.Count(candidate => candidate.IsAlive && candidate.Faction == unit.Faction && candidate.Id != unit.Id);
                headline = "大本营状态 / 受保护核心";
                details = string.Format("友方部署节点：{0}\n耐久：{1:0}/{2:0}\n自由对抗中，防守方大本营被摧毁即判进攻方胜利。",
                    nearbyDefenders, unit.HitPoints, unit.MaxHitPoints);
                DrawLine(area.center + new Vector2(0, -4), area.center + new Vector2(0, 30), accent, 2);
                DrawLine(area.center + new Vector2(0, -4), area.center + new Vector2(26, 8), accent, 1.5f);
                DrawLine(area.center + new Vector2(0, 5), area.center + new Vector2(-24, 17), accent, 1.5f);
            }

            GUI.Label(new Rect(area.x + 10, area.y + 8, area.width - 20, 22), headline, _smallLight);
            GUI.Label(new Rect(area.x + 12, area.yMax - 88, area.width - 24, 76), details, _smallLight);
        }

        private void DrawLegend(Rect area)
        {
            if (area.height < 20)
                return;
            GUI.Label(new Rect(area.x, area.y, area.width, 20), "图例", _label);
            if (Event.current.type == EventType.Repaint && area.height >= 48)
            {
                var blueFill = new Color(.32f, .58f, 1f, .34f);
                var redFill = new Color(1f, .46f, .46f, .30f);
                var friendlyPoint = new Vector2(area.x + 16, area.y + 40);
                var hostilePoint = new Vector2(area.x + 118, area.y + 40);
                var trackPoint = new Vector2(area.x + 224, area.y + 40);
                DrawNatoFrame(friendlyPoint, _blue, blueFill, true, false, Core.NatoFrameKind.LandEquipment);
                DrawNatoGraphic(friendlyPoint, _ink, DisplayKind.Sam, Core.NatoGraphicKind.AirDefenseMissileLauncher);
                DrawNatoFrame(hostilePoint, _red, redFill, false, true, Core.NatoFrameKind.Air);
                DrawCenteredNatoLabel(hostilePoint, "F", false);
                DrawUnknownNatoTrack(trackPoint, new Color(.82f, .62f, .08f));
            }
            if (area.height >= 48)
                GUI.Label(new Rect(area.x + 31, area.y + 28, 72, 25), "己方防空", _small);
            if (area.height >= 48)
                GUI.Label(new Rect(area.x + 134, area.y + 28, 82, 25), "敌方已识别", _small);
            if (area.height >= 48)
                GUI.Label(new Rect(area.x + 240, area.y + 28, area.width - 240, 25), "未知航迹", _small);
            if (area.height >= 72)
                GUI.Label(new Rect(area.x, area.y + 58, area.width, area.height - 58), "亮绿：主瓣稳定回波；暗黄：旁瓣/多径低可信回波；散点：地形与天气杂波。", _small);
        }

        private Rect GetTerrainTextureCoordinates(Rect map)
        {
            var viewHeight = _viewWidthKm * map.height / Mathf.Max(1f, map.width);
            var minX = Mathf.Clamp(_mapCenter.x - _viewWidthKm * .5f, 0, WorldWidth);
            var minY = Mathf.Clamp(_mapCenter.y - viewHeight * .5f, 0, WorldHeight);
            var maxX = Mathf.Clamp(_mapCenter.x + _viewWidthKm * .5f, 0, WorldWidth);
            var maxY = Mathf.Clamp(_mapCenter.y + viewHeight * .5f, 0, WorldHeight);
            return new Rect(
                minX / Mathf.Max(1f, WorldWidth),
                minY / Mathf.Max(1f, WorldHeight),
                Mathf.Max(.0001f, (maxX - minX) / Mathf.Max(1f, WorldWidth)),
                Mathf.Max(.0001f, (maxY - minY) / Mathf.Max(1f, WorldHeight)));
        }

        private void DrawTerrainZoneOverlays(Rect map)
        {
            foreach (var zone in _world.TerrainZones)
            {
                var center = WorldToScreen(new Vector2((float)zone.X, (float)zone.Y), map);
                var radius = (float)zone.RadiusKm / _viewWidthKm * map.width;
                var color = zone.Surface switch
                {
                    Core.TerrainSurface.Water => new Color(.31f, .66f, .90f, .23f),
                    Core.TerrainSurface.Forest => new Color(.94f, .90f, .78f, .28f),
                    Core.TerrainSurface.Highland => new Color(.49f, .39f, .23f, .16f),
                    _ => new Color(.5f, .5f, .5f, .10f)
                };
                FillDisk(center, radius, color);
                DrawCircle(center, radius, new Color(color.r, color.g, color.b, .50f), 1);
            }
        }

        private void DrawTerrainMapAttribution(Rect map)
        {
            var profileName = _world?.ActiveTerrainProfile?.Name ?? "手动地形";
            var attribution = "战术地形：" + profileName + " · 离线 DEM · 平滑矢量等高线";
            var labelRect = new Rect(map.x + 5, map.yMax - 22, Mathf.Min(map.width - 10, 320), 18);
            Fill(labelRect, new Color(.96f, .96f, .94f, .72f));
            GUI.Label(labelRect, attribution, _small);
        }

        private void DrawTerrain(Rect map)
        {
            if (_world == null)
                return;
            var textureCoordinates = GetTerrainTextureCoordinates(map);
            var fingerprint = GetTerrainFingerprint();
            EnsureTerrainMapTexture(fingerprint);
            if (_terrainMapTexture == null)
                return;
            GUI.DrawTextureWithTexCoords(map, _terrainMapTexture, textureCoordinates, true);
            DrawTerrainZoneOverlays(map);
            DrawTerrainMapAttribution(map);
        }

        private void EnsureTerrainMapTexture(int fingerprint)
        {
            if (_terrainMapTexture != null && _terrainMapFingerprint == fingerprint)
                return;

            if (_terrainMapTexture == null)
            {
                _terrainMapTexture = new Texture2D(TerrainMapTextureSize, TerrainMapTextureSize, TextureFormat.RGBA32, false, true)
                {
                    name = "Strategic tactical terrain color cache",
                    wrapMode = TextureWrapMode.Clamp,
                    // 底色不做双线性放大；清晰轮廓由下方的矢量等高线负责。
                    filterMode = FilterMode.Point
                };
            }
            var pixels = new Color32[TerrainMapTextureSize * TerrainMapTextureSize];
            var world = _world;
            var water = _water;
            var forest = _cream;
            var mapBackground = _mapBackground;
            var darkMode = _darkMode;
            var worldWidth = WorldWidth;
            var worldHeight = WorldHeight;
            System.Threading.Tasks.Parallel.For(0, TerrainMapTextureSize, y =>
            {
                var worldY = y / (float)(TerrainMapTextureSize - 1) * worldHeight;
                for (var x = 0; x < TerrainMapTextureSize; x++)
                {
                    var worldX = x / (float)(TerrainMapTextureSize - 1) * worldWidth;
                    var terrain = world.GetTerrainAt(worldX, worldY);
                    Color color;
                    if (terrain.WaterCoverage >= .45)
                    {
                        color = water;
                    }
                    else if (terrain.ForestDensity >= .12)
                    {
                        color = forest;
                    }
                    else
                    {
                        var elevation = Mathf.Clamp01((float)terrain.ElevationKm / 2.8f);
                        var highland = darkMode ? new Color(.32f, .35f, .31f) : new Color(.82f, .78f, .67f);
                        color = Color.Lerp(mapBackground, highland, elevation * .58f);
                    }
                    pixels[y * TerrainMapTextureSize + x] = color;
                }
            });
            // 不在纹理上栅格化等高线：缩放后的线条会变糊，也会产生一堆断裂的像素段。
            // RebuildContourCache 会以当前视野的地图坐标生成锐利、可复用的矢量线段。
            _terrainMapTexture.SetPixels32(pixels);
            _terrainMapTexture.Apply(false, false);
            _terrainMapFingerprint = fingerprint;
        }

        private void DrawWeatherZones(Rect map)
        {
            foreach (var zone in _world.WeatherZones)
            {
                var center = WorldToScreen(new Vector2((float)zone.X, (float)zone.Y), map);
                var radius = (float)zone.RadiusKm / _viewWidthKm * map.width;
                var color = zone.Type switch
                {
                    Core.WeatherType.Fog => new Color(.72f, .74f, .75f, .18f),
                    Core.WeatherType.Storm => new Color(.30f, .33f, .40f, .22f),
                    Core.WeatherType.HeavyRain => new Color(.29f, .47f, .67f, .18f),
                    Core.WeatherType.Snow => new Color(.78f, .85f, .92f, .24f),
                    _ => new Color(.42f, .59f, .74f, .13f)
                };
                FillDisk(center, radius, color);
                DrawCircle(center, radius, new Color(color.r * .7f, color.g * .7f, color.b * .7f, .55f), 1);
            }
        }

        /// <summary>
        /// 与旧版 MapCanvas 一致的战术坐标网格。网格按当前可见尺度自适应，避免超大
        /// 战场或高缩放时产生过密的标签；它只表示地图坐标，不额外暴露迷雾中的单位。
        /// </summary>
        private void DrawGrid(Rect map)
        {
            var viewHeight = _viewWidthKm * map.height / Mathf.Max(1f, map.width);
            var minX = Mathf.Max(0f, _mapCenter.x - _viewWidthKm * .5f);
            var maxX = Mathf.Min(WorldWidth, _mapCenter.x + _viewWidthKm * .5f);
            var minY = Mathf.Max(0f, _mapCenter.y - viewHeight * .5f);
            var maxY = Mathf.Min(WorldHeight, _mapCenter.y + viewHeight * .5f);
            var step = TacticalGridStepKm(_viewWidthKm);
            var lineColor = new Color(.42f, .48f, .53f, .22f);
            var labelColor = GUI.color;

            for (var x = Mathf.Floor(minX / step) * step; x <= maxX + .01f; x += step)
            {
                var top = WorldToScreen(new Vector2(x, maxY), map);
                var bottom = WorldToScreen(new Vector2(x, minY), map);
                DrawLine(top, bottom, lineColor, 1);
                GUI.color = new Color(.2f, .26f, .31f, .72f);
                GUI.Label(new Rect(top.x + 3, map.y + 27, 72, 18), string.Format("{0:0} km", x), _small);
            }
            for (var y = Mathf.Floor(minY / step) * step; y <= maxY + .01f; y += step)
            {
                var left = WorldToScreen(new Vector2(minX, y), map);
                var right = WorldToScreen(new Vector2(maxX, y), map);
                DrawLine(left, right, lineColor, 1);
                GUI.color = new Color(.2f, .26f, .31f, .72f);
                GUI.Label(new Rect(map.x + 4, left.y + 2, 70, 18), string.Format("{0:0}", y), _small);
            }
            GUI.color = labelColor;
        }

        private static float TacticalGridStepKm(float viewWidthKm)
        {
            if (viewWidthKm <= 800f) return 50f;
            if (viewWidthKm <= 1800f) return 100f;
            if (viewWidthKm <= 3600f) return 200f;
            return 400f;
        }

        private void DrawContours(Rect map)
        {
            if (_world == null || (_world.TerrainZones.Count == 0 && _world.ActiveTerrainProfile == null))
            {
                _contourSegments.Clear();
                _contourPolylines.Clear();
                _terrainContourPixelCount = 0;
                _contourCacheValid = false;
                return;
            }

            var terrainFingerprint = GetTerrainFingerprint();
            if (NeedsContourRebuild(map, terrainFingerprint))
                RebuildContourCache(map, terrainFingerprint);

            foreach (var polyline in _contourPolylines)
            {
                for (var pointIndex = 1; pointIndex < polyline.Points.Count; pointIndex++)
                {
                    var worldFrom = polyline.Points[pointIndex - 1];
                    var worldTo = polyline.Points[pointIndex];
                    if (!SegmentMayOverlapVisibleWorld(worldFrom, worldTo, map))
                        continue;
                    var screenFrom = WorldToScreen(worldFrom, map);
                    var screenTo = WorldToScreen(worldTo, map);
                    if (TryClipLineToRect(map, ref screenFrom, ref screenTo))
                        DrawLine(screenFrom, screenTo, polyline.Color, 1.15f);
                }
            }
        }

        private bool NeedsContourRebuild(Rect map, int terrainFingerprint)
        {
            // 等高线始终锚定在完整战场的世界坐标，而不是当前镜头的局部网格。这样平移、
            // 缩放或改变窗口宽高时，镜头只裁切同一批线，绝不会重新分级导致线条跳变。
            return !_contourCacheValid || terrainFingerprint != _contourCacheTerrainFingerprint
                   || Mathf.Abs(WorldWidth - _contourCacheWorldWidth) > .01f
                   || Mathf.Abs(WorldHeight - _contourCacheWorldHeight) > .01f;
        }

        private void RebuildContourCache(Rect map, int terrainFingerprint)
        {
            _contourSegments.Clear();
            _contourPolylines.Clear();

            // 采样范围固定为整个世界。高程点和等高线级别均不会随镜头改变。
            var viewHeight = WorldHeight;
            var minX = 0f;
            var maxY = WorldHeight;
            var maximumElevation = 0f;
            for (var row = 0; row <= ContourRows; row++)
            {
                var worldY = Mathf.Clamp(maxY - row / (float)ContourRows * viewHeight, 0, WorldHeight);
                for (var column = 0; column <= ContourColumns; column++)
                {
                    var worldX = minX + column / (float)ContourColumns * WorldWidth;
                    _contourElevations[row * (ContourColumns + 1) + column] =
                        (float)_world.GetTerrainAt(worldX, worldY).ElevationKm;
                }
            }
            SmoothContourElevations();
            for (var index = 0; index < _contourSmoothedElevations.Length; index++)
                maximumElevation = Mathf.Max(maximumElevation, _contourSmoothedElevations[index]);
            if (maximumElevation >= .03f)
            {
                // 使用真实公里高程的固定“整档”间隔。原先的间隔由当前视野最大高度
                // 推导，镜头靠近山峰时会改变全图所有等高线的级别，造成缩放时消失。
                var levelStep = SelectStableContourIntervalKm(maximumElevation);
                var levelCount = Mathf.CeilToInt(maximumElevation / levelStep) - 1;
                for (var levelIndex = 1; levelIndex <= levelCount; levelIndex++)
                {
                    var level = levelIndex * levelStep;
                    var segmentStart = _contourSegments.Count;
                    // 主/辅等高线都保持可读；不能让高峰地图的低级等高线因透明度过低而
                    // 在缩小地图时看起来“消失”。每五条一根主等高线，级别本身恒定不随镜头改变。
                    var major = levelIndex % 5 == 0;
                    var color = major
                        ? new Color(.34f, .27f, .17f, .86f)
                        : new Color(.47f, .38f, .25f, .68f);
                    for (var row = 0; row < ContourRows; row++)
                    {
                        var y0 = Mathf.Clamp(maxY - row / (float)ContourRows * viewHeight, 0, WorldHeight);
                        var y1 = Mathf.Clamp(maxY - (row + 1) / (float)ContourRows * viewHeight, 0, WorldHeight);
                        for (var column = 0; column < ContourColumns; column++)
                        {
                            var x0 = minX + column / (float)ContourColumns * WorldWidth;
                            var x1 = minX + (column + 1) / (float)ContourColumns * WorldWidth;
                            var topLeft = _contourSmoothedElevations[row * (ContourColumns + 1) + column];
                            var topRight = _contourSmoothedElevations[row * (ContourColumns + 1) + column + 1];
                            var bottomRight = _contourSmoothedElevations[(row + 1) * (ContourColumns + 1) + column + 1];
                            var bottomLeft = _contourSmoothedElevations[(row + 1) * (ContourColumns + 1) + column];
                            var p0 = new Vector2(x0, y0);
                            var p1 = new Vector2(x1, y0);
                            var p2 = new Vector2(x1, y1);
                            var p3 = new Vector2(x0, y1);
                            AddMarchingSquaresSegments(topLeft, topRight, bottomRight, bottomLeft, p0, p1, p2, p3, level, color);
                        }
                    }
                    StitchContourPolylines(segmentStart, _contourSegments.Count, color);
                }
            }

            _contourCacheValid = true;
            _terrainContourPixelCount = _contourSegments.Count;
            _contourCacheCenter = new Vector2(WorldWidth * .5f, WorldHeight * .5f);
            _contourCacheViewWidth = WorldWidth;
            _contourCacheMapWidth = 0;
            _contourCacheMapHeight = 0;
            _contourCacheWorldWidth = WorldWidth;
            _contourCacheWorldHeight = WorldHeight;
            _contourCacheTerrainFingerprint = terrainFingerprint;
        }

        private static float SelectStableContourIntervalKm(float maximumElevationKm)
        {
            // 之前按整张图的最高峰把高加索/俄乌的等高距提高到 250 m，结果绝大多数
            // 低丘、河谷与山前地貌完全没有可穿越的高程级别。这里从 50 m 起，并仅在
            // 极高山地图上按 2 倍档位抬升，严格限制总级别数；级别只依赖地形本身，
            // 不会随镜头缩放或平移改变。
            var intervalKm = maximumElevationKm <= .20f ? .025f : .05f;
            while (Mathf.CeilToInt(maximumElevationKm / intervalKm) > MaximumContourLevels)
                intervalKm *= 2f;
            return intervalKm;
        }

        private bool SegmentMayOverlapVisibleWorld(Vector2 from, Vector2 to, Rect map)
        {
            var viewHeight = _viewWidthKm * map.height / Mathf.Max(1f, map.width);
            var minX = Mathf.Max(0f, _mapCenter.x - _viewWidthKm * .5f);
            var maxX = Mathf.Min(WorldWidth, _mapCenter.x + _viewWidthKm * .5f);
            var minY = Mathf.Max(0f, _mapCenter.y - viewHeight * .5f);
            var maxY = Mathf.Min(WorldHeight, _mapCenter.y + viewHeight * .5f);
            return Mathf.Max(from.x, to.x) >= minX && Mathf.Min(from.x, to.x) <= maxX
                   && Mathf.Max(from.y, to.y) >= minY && Mathf.Min(from.y, to.y) <= maxY;
        }

        private static bool TryClipLineToRect(Rect rect, ref Vector2 from, ref Vector2 to)
        {
            var delta = to - from;
            var t0 = 0f;
            var t1 = 1f;
            if (!ClipLineBoundary(-delta.x, from.x - rect.xMin, ref t0, ref t1)
                || !ClipLineBoundary(delta.x, rect.xMax - from.x, ref t0, ref t1)
                || !ClipLineBoundary(-delta.y, from.y - rect.yMin, ref t0, ref t1)
                || !ClipLineBoundary(delta.y, rect.yMax - from.y, ref t0, ref t1))
                return false;
            var originalFrom = from;
            from = originalFrom + delta * t0;
            to = originalFrom + delta * t1;
            return true;
        }

        private static bool ClipLineBoundary(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < .000001f)
                return q >= 0;
            var ratio = q / p;
            if (p < 0)
            {
                if (ratio > t1) return false;
                if (ratio > t0) t0 = ratio;
            }
            else
            {
                if (ratio < t0) return false;
                if (ratio < t1) t1 = ratio;
            }
            return true;
        }

        /// <summary>
        /// 以中心权重更高的 3×3 核平滑显示用高程场。雷达、地平线与命中计算仍读取
        /// 核心的完整 1024² DEM；这里只消除在几百公里总览中没有意义的像元级锯齿。
        /// </summary>
        private void SmoothContourElevations()
        {
            System.Array.Copy(_contourElevations, _contourSmoothedElevations, _contourElevations.Length);
            var stride = ContourColumns + 1;
            for (var pass = 0; pass < ContourSmoothingPasses; pass++)
            {
                for (var row = 0; row <= ContourRows; row++)
                {
                    for (var column = 0; column <= ContourColumns; column++)
                    {
                        var index = row * stride + column;
                        var center = _contourSmoothedElevations[index];
                        if (center <= .002f)
                        {
                            _contourSmoothingScratch[index] = 0;
                            continue;
                        }

                        var total = center * 4f;
                        var weight = 4f;
                        for (var yOffset = -1; yOffset <= 1; yOffset++)
                        {
                            var neighbourRow = row + yOffset;
                            if (neighbourRow < 0 || neighbourRow > ContourRows)
                                continue;
                            for (var xOffset = -1; xOffset <= 1; xOffset++)
                            {
                                if (xOffset == 0 && yOffset == 0)
                                    continue;
                                var neighbourColumn = column + xOffset;
                                if (neighbourColumn < 0 || neighbourColumn > ContourColumns)
                                    continue;
                                var elevation = _contourSmoothedElevations[neighbourRow * stride + neighbourColumn];
                                if (elevation <= .002f)
                                    continue;
                                var neighbourWeight = xOffset == 0 || yOffset == 0 ? 1f : .5f;
                                total += elevation * neighbourWeight;
                                weight += neighbourWeight;
                            }
                        }
                        _contourSmoothingScratch[index] = total / weight;
                    }
                }
                System.Array.Copy(_contourSmoothingScratch, _contourSmoothedElevations, _contourSmoothedElevations.Length);
            }
        }

        /// <summary>
        /// 把每个格产生的线段依世界坐标端点串成连续折线。这样消除了旧绘制方式中
        /// 多个独立线段浮点端点相邻却不连续的视觉断裂，也使后续平滑在整条线上完成。
        /// </summary>
        private void StitchContourPolylines(int segmentStart, int segmentEnd, Color color)
        {
            if (segmentEnd <= segmentStart)
                return;

            var incidentByPoint = new Dictionary<Vector2Int, List<int>>();
            for (var segmentIndex = segmentStart; segmentIndex < segmentEnd; segmentIndex++)
            {
                var segment = _contourSegments[segmentIndex];
                AddContourIncident(incidentByPoint, ToContourNode(segment.Start), segmentIndex);
                AddContourIncident(incidentByPoint, ToContourNode(segment.End), segmentIndex);
            }

            var consumed = new bool[segmentEnd - segmentStart];
            for (var segmentIndex = segmentStart; segmentIndex < segmentEnd; segmentIndex++)
            {
                if (consumed[segmentIndex - segmentStart])
                    continue;
                consumed[segmentIndex - segmentStart] = true;
                var seed = _contourSegments[segmentIndex];
                var points = new List<Vector2> { seed.Start, seed.End };
                ExtendContourPolyline(points, false, segmentStart, consumed, incidentByPoint);
                ExtendContourPolyline(points, true, segmentStart, consumed, incidentByPoint);
                SmoothContourPolyline(points);
                if (points.Count >= 2)
                    _contourPolylines.Add(new ContourPolyline(points, color));
            }
        }

        private void ExtendContourPolyline(
            List<Vector2> points,
            bool prepend,
            int segmentStart,
            bool[] consumed,
            Dictionary<Vector2Int, List<int>> incidentByPoint)
        {
            while (true)
            {
                var connection = prepend ? points[0] : points[points.Count - 1];
                if (!incidentByPoint.TryGetValue(ToContourNode(connection), out var candidates))
                    return;
                var nextIndex = -1;
                for (var candidateIndex = 0; candidateIndex < candidates.Count; candidateIndex++)
                {
                    var candidate = candidates[candidateIndex];
                    if (!consumed[candidate - segmentStart])
                    {
                        nextIndex = candidate;
                        break;
                    }
                }
                if (nextIndex < 0)
                    return;

                consumed[nextIndex - segmentStart] = true;
                var next = _contourSegments[nextIndex];
                var nextPoint = ToContourNode(next.Start) == ToContourNode(connection) ? next.End : next.Start;
                if (prepend)
                    points.Insert(0, nextPoint);
                else
                    points.Add(nextPoint);
            }
        }

        private static void AddContourIncident(Dictionary<Vector2Int, List<int>> incidentByPoint, Vector2Int node, int segmentIndex)
        {
            if (!incidentByPoint.TryGetValue(node, out var incident))
            {
                incident = new List<int>(2);
                incidentByPoint[node] = incident;
            }
            incident.Add(segmentIndex);
        }

        private static Vector2Int ToContourNode(Vector2 point)
            => new Vector2Int(Mathf.RoundToInt(point.x * 1000f), Mathf.RoundToInt(point.y * 1000f));

        private static void SmoothContourPolyline(List<Vector2> points)
        {
            if (points.Count < 4)
                return;
            var closed = ToContourNode(points[0]) == ToContourNode(points[points.Count - 1]);
            var uniqueCount = closed ? points.Count - 1 : points.Count;
            if (uniqueCount < 3)
                return;
            var source = new List<Vector2>(points);
            for (var pointIndex = 0; pointIndex < uniqueCount; pointIndex++)
            {
                if (!closed && (pointIndex == 0 || pointIndex == uniqueCount - 1))
                    continue;
                var previous = source[(pointIndex - 1 + uniqueCount) % uniqueCount];
                var current = source[pointIndex];
                var next = source[(pointIndex + 1) % uniqueCount];
                points[pointIndex] = previous * .20f + current * .60f + next * .20f;
            }
            if (closed)
                points[points.Count - 1] = points[0];
        }

        private bool HasStableContourPolylines()
        {
            if (_contourPolylines.Count == 0)
                return false;
            foreach (var polyline in _contourPolylines)
            {
                if (polyline.Points.Count < 2)
                    return false;
                for (var index = 0; index < polyline.Points.Count; index++)
                {
                    var point = polyline.Points[index];
                    if (float.IsNaN(point.x) || float.IsNaN(point.y)
                        || float.IsInfinity(point.x) || float.IsInfinity(point.y))
                        return false;
                }
            }
            // 在高分辨率 DEM 中，某个高程级可能恰好穿过格点；两段相邻折线会在该
            // 格点拥有相同端点。这是合法拓扑，不能因为一个零长度“连接边”而判定
            // 整张图不可用，更不能因此把完整的等高线缓存丢掉。
            return true;
        }

        private string DescribeContourIntegrity()
        {
            if (_contourPolylines.Count == 0)
                return "折线数=0";

            var edgeCount = 0;
            for (var polylineIndex = 0; polylineIndex < _contourPolylines.Count; polylineIndex++)
            {
                var polyline = _contourPolylines[polylineIndex];
                if (polyline.Points.Count < 2)
                    return "第 " + polylineIndex + " 条折线点数不足";
                for (var pointIndex = 0; pointIndex < polyline.Points.Count; pointIndex++)
                {
                    var point = polyline.Points[pointIndex];
                    if (float.IsNaN(point.x) || float.IsNaN(point.y)
                        || float.IsInfinity(point.x) || float.IsInfinity(point.y))
                        return "第 " + polylineIndex + " 条折线含无效点";
                    if (pointIndex > 0)
                    {
                        if ((point - polyline.Points[pointIndex - 1]).sqrMagnitude < .0000001f)
                            return "第 " + polylineIndex + " 条折线含重合点";
                        edgeCount++;
                    }
                }
            }

            return "折线=" + _contourPolylines.Count + "，边=" + edgeCount + "，期望边=" + _contourSegments.Count;
        }

        /// <summary>
        /// 标准 marching-squares 连接表。旧逻辑只按“交点出现的顺序”配对，鞍点格会
        /// 形成交叉的碎线；这里按四角掩码连接，中心高低决定两种鞍点的非交叉走向。
        /// </summary>
        private void AddMarchingSquaresSegments(
            float topLeft,
            float topRight,
            float bottomRight,
            float bottomLeft,
            Vector2 p0,
            Vector2 p1,
            Vector2 p2,
            Vector2 p3,
            float level,
            Color color)
        {
            var hasTop = TryContourEdgeIntersection(topLeft, topRight, p0, p1, level, out var top);
            var hasRight = TryContourEdgeIntersection(topRight, bottomRight, p1, p2, level, out var right);
            var hasBottom = TryContourEdgeIntersection(bottomRight, bottomLeft, p2, p3, level, out var bottom);
            var hasLeft = TryContourEdgeIntersection(bottomLeft, topLeft, p3, p0, level, out var left);
            var mask = (topLeft >= level ? 1 : 0)
                       | (topRight >= level ? 2 : 0)
                       | (bottomRight >= level ? 4 : 0)
                       | (bottomLeft >= level ? 8 : 0);
            var centerAbove = (topLeft + topRight + bottomRight + bottomLeft) * .25f >= level;

            switch (mask)
            {
                case 1: AddContourSegmentIfValid(hasLeft, left, hasTop, top, color); break;
                case 2: AddContourSegmentIfValid(hasTop, top, hasRight, right, color); break;
                case 3: AddContourSegmentIfValid(hasLeft, left, hasRight, right, color); break;
                case 4: AddContourSegmentIfValid(hasRight, right, hasBottom, bottom, color); break;
                case 5:
                    if (centerAbove)
                    {
                        AddContourSegmentIfValid(hasTop, top, hasRight, right, color);
                        AddContourSegmentIfValid(hasBottom, bottom, hasLeft, left, color);
                    }
                    else
                    {
                        AddContourSegmentIfValid(hasTop, top, hasLeft, left, color);
                        AddContourSegmentIfValid(hasRight, right, hasBottom, bottom, color);
                    }
                    break;
                case 6: AddContourSegmentIfValid(hasTop, top, hasBottom, bottom, color); break;
                case 7: AddContourSegmentIfValid(hasLeft, left, hasBottom, bottom, color); break;
                case 8: AddContourSegmentIfValid(hasBottom, bottom, hasLeft, left, color); break;
                case 9: AddContourSegmentIfValid(hasTop, top, hasBottom, bottom, color); break;
                case 10:
                    if (centerAbove)
                    {
                        AddContourSegmentIfValid(hasTop, top, hasLeft, left, color);
                        AddContourSegmentIfValid(hasRight, right, hasBottom, bottom, color);
                    }
                    else
                    {
                        AddContourSegmentIfValid(hasTop, top, hasRight, right, color);
                        AddContourSegmentIfValid(hasBottom, bottom, hasLeft, left, color);
                    }
                    break;
                case 11: AddContourSegmentIfValid(hasRight, right, hasBottom, bottom, color); break;
                case 12: AddContourSegmentIfValid(hasLeft, left, hasRight, right, color); break;
                case 13: AddContourSegmentIfValid(hasTop, top, hasRight, right, color); break;
                case 14: AddContourSegmentIfValid(hasLeft, left, hasTop, top, color); break;
            }
        }

        private void AddContourSegmentIfValid(bool hasFirst, Vector2 first, bool hasSecond, Vector2 second, Color color)
        {
            if (hasFirst && hasSecond)
                _contourSegments.Add(new ContourSegment(first, second, color));
        }

        private static bool TryContourEdgeIntersection(float firstHeight, float secondHeight, Vector2 firstPoint, Vector2 secondPoint, float level, out Vector2 intersection)
        {
            intersection = default;
            if ((firstHeight >= level) == (secondHeight >= level))
                return false;
            var denominator = secondHeight - firstHeight;
            if (Mathf.Abs(denominator) < .001f)
                return false;
            var fraction = Mathf.Clamp01((level - firstHeight) / denominator);
            intersection = Vector2.Lerp(firstPoint, secondPoint, fraction);
            return true;
        }

        private int GetTerrainFingerprint()
        {
            unchecked
            {
                var fingerprint = 17;
                fingerprint = fingerprint * 31 + (_world.ActiveTerrainProfile?.Id?.GetHashCode() ?? 0);
                fingerprint = fingerprint * 31 + (int)Math.Round(_world.MapWidthKm * 10);
                fingerprint = fingerprint * 31 + (int)Math.Round(_world.MapHeightKm * 10);
                fingerprint = fingerprint * 31 + _world.TerrainZones.Count;
                foreach (var zone in _world.TerrainZones)
                {
                    fingerprint = fingerprint * 31 + zone.Id;
                    fingerprint = fingerprint * 31 + (int)zone.Surface;
                    fingerprint = fingerprint * 31 + (int)Math.Round(zone.X * 10);
                    fingerprint = fingerprint * 31 + (int)Math.Round(zone.Y * 10);
                    fingerprint = fingerprint * 31 + (int)Math.Round(zone.RadiusKm * 10);
                    fingerprint = fingerprint * 31 + (int)Math.Round(zone.ElevationKm * 100);
                    fingerprint = fingerprint * 31 + (int)Math.Round(zone.ForestDensity * 100);
                }
                return fingerprint;
            }
        }

        private int AddContourIntersection(float firstHeight, float secondHeight, Vector2 firstPoint, Vector2 secondPoint, float level, int count)
        {
            var firstAbove = firstHeight >= level;
            var secondAbove = secondHeight >= level;
            if (firstAbove == secondAbove || count >= _contourIntersections.Length)
                return count;
            var denominator = secondHeight - firstHeight;
            if (Mathf.Abs(denominator) < .0001f)
                return count;
            // 旧版把负斜率分母钳成正数，所有向下穿越的边会被吸到顶点，最终形成大量
            // 锯齿短线和交叉。保留分母的符号才能在四条边上正确求交。
            var fraction = Mathf.Clamp01((level - firstHeight) / denominator);
            _contourIntersections[count] = Vector2.Lerp(firstPoint, secondPoint, fraction);
            return count + 1;
        }

        private int RasterizeTerrainContours(Color32[] pixels, float[] elevationsMeters)
        {
            var highest = 0f;
            for (var index = 0; index < elevationsMeters.Length; index++)
                highest = Mathf.Max(highest, elevationsMeters[index]);
            if (highest < 8f)
                return 0;

            var interval = highest >= 3000f ? 500f
                : highest >= 1500f ? 250f
                : highest >= 600f ? 100f
                : highest >= 250f ? 50f
                : highest >= 80f ? 25f
                : 10f;
            var levelCount = Mathf.CeilToInt(highest / interval);
            var pixelCount = 0;
            for (var levelIndex = 1; levelIndex <= levelCount; levelIndex++)
            {
                var level = levelIndex * interval;
                var major = levelIndex % 5 == 0;
                var color = major ? new Color32(91, 72, 47, 210) : new Color32(123, 101, 68, 132);
                for (var y = 0; y < TerrainMapTextureSize - 1; y++)
                {
                    var row = y * TerrainMapTextureSize;
                    var nextRow = (y + 1) * TerrainMapTextureSize;
                    for (var x = 0; x < TerrainMapTextureSize - 1; x++)
                    {
                        var topLeft = elevationsMeters[row + x];
                        var topRight = elevationsMeters[row + x + 1];
                        var bottomRight = elevationsMeters[nextRow + x + 1];
                        var bottomLeft = elevationsMeters[nextRow + x];
                        var count = 0;
                        count = AddRasterContourIntersection(topLeft, topRight, new Vector2(x, y), new Vector2(x + 1, y), level, count);
                        count = AddRasterContourIntersection(topRight, bottomRight, new Vector2(x + 1, y), new Vector2(x + 1, y + 1), level, count);
                        count = AddRasterContourIntersection(bottomRight, bottomLeft, new Vector2(x + 1, y + 1), new Vector2(x, y + 1), level, count);
                        count = AddRasterContourIntersection(bottomLeft, topLeft, new Vector2(x, y + 1), new Vector2(x, y), level, count);
                        if (count == 2)
                        {
                            pixelCount += DrawRasterContourLine(pixels, _contourIntersections[0], _contourIntersections[1], color, major);
                        }
                        else if (count == 4)
                        {
                            // 鞍点的两种连接都不能交叉；按单元中心的高低选择连接方式。
                            var centerAbove = (topLeft + topRight + bottomRight + bottomLeft) * .25f >= level;
                            if (centerAbove)
                            {
                                pixelCount += DrawRasterContourLine(pixels, _contourIntersections[0], _contourIntersections[1], color, major);
                                pixelCount += DrawRasterContourLine(pixels, _contourIntersections[2], _contourIntersections[3], color, major);
                            }
                            else
                            {
                                pixelCount += DrawRasterContourLine(pixels, _contourIntersections[0], _contourIntersections[3], color, major);
                                pixelCount += DrawRasterContourLine(pixels, _contourIntersections[1], _contourIntersections[2], color, major);
                            }
                        }
                    }
                }
            }
            return pixelCount;
        }

        private int AddRasterContourIntersection(float firstHeight, float secondHeight, Vector2 firstPoint, Vector2 secondPoint, float level, int count)
        {
            if ((firstHeight >= level) == (secondHeight >= level) || count >= _contourIntersections.Length)
                return count;
            var denominator = secondHeight - firstHeight;
            if (Mathf.Abs(denominator) < .001f)
                return count;
            var fraction = Mathf.Clamp01((level - firstHeight) / denominator);
            _contourIntersections[count] = Vector2.Lerp(firstPoint, secondPoint, fraction);
            return count + 1;
        }

        private static int DrawRasterContourLine(Color32[] pixels, Vector2 from, Vector2 to, Color32 color, bool major)
        {
            var x0 = Mathf.RoundToInt(from.x);
            var y0 = Mathf.RoundToInt(from.y);
            var x1 = Mathf.RoundToInt(to.x);
            var y1 = Mathf.RoundToInt(to.y);
            var dx = Mathf.Abs(x1 - x0);
            var sx = x0 < x1 ? 1 : -1;
            var dy = -Mathf.Abs(y1 - y0);
            var sy = y0 < y1 ? 1 : -1;
            var error = dx + dy;
            var touched = 0;
            while (true)
            {
                touched += BlendTerrainContourPixel(pixels, x0, y0, color);
                if (major)
                    touched += BlendTerrainContourPixel(pixels, x0 + 1, y0, new Color32(color.r, color.g, color.b, 96));
                if (x0 == x1 && y0 == y1)
                    break;
                var twiceError = error * 2;
                if (twiceError >= dy)
                {
                    error += dy;
                    x0 += sx;
                }
                if (twiceError <= dx)
                {
                    error += dx;
                    y0 += sy;
                }
            }
            return touched;
        }

        private static int BlendTerrainContourPixel(Color32[] pixels, int x, int y, Color32 contour)
        {
            if (x < 0 || y < 0 || x >= TerrainMapTextureSize || y >= TerrainMapTextureSize)
                return 0;
            var index = y * TerrainMapTextureSize + x;
            var background = pixels[index];
            var alpha = contour.a / 255f;
            pixels[index] = new Color32(
                (byte)Mathf.RoundToInt(background.r + (contour.r - background.r) * alpha),
                (byte)Mathf.RoundToInt(background.g + (contour.g - background.g) * alpha),
                (byte)Mathf.RoundToInt(background.b + (contour.b - background.b) * alpha),
                255);
            return 1;
        }

        private void DrawMapBorder(Rect map)
        {
            DrawLine(new Vector2(map.x, map.y), new Vector2(map.xMax, map.y), _ink, 2);
            DrawLine(new Vector2(map.xMax, map.y), new Vector2(map.xMax, map.yMax), _ink, 2);
            DrawLine(new Vector2(map.xMax, map.yMax), new Vector2(map.x, map.yMax), _ink, 2);
            DrawLine(new Vector2(map.x, map.yMax), new Vector2(map.x, map.y), _ink, 2);
        }

        private void DrawClutterPatches(Rect map)
        {
            var rendered = 0;
            foreach (var sensor in _contacts)
            {
                if (!sensor.Friendly || sensor.DetectionKm <= 0)
                    continue;
                if (rendered >= SensorDecorationRenderBudget && (_selected == null || sensor.CoreUnit != _selected.CoreUnit))
                    continue;
                var center = WorldToScreen(sensor.Position, map);
                if (!map.Contains(center))
                    continue;
                var r = sensor.DetectionKm / _viewWidthKm * map.width;
                if (UsesForwardRadarSector(sensor.CoreUnit))
                {
                    var heading = CoreBearingToGui(sensor.Heading);
                    var azimuth = ResolveDisplayRadarAzimuthDegrees(sensor.CoreUnit);
                    DrawArc(center, r * .48f, heading - azimuth * .24f, azimuth * .30f, new Color(.8f, .65f, .2f, .18f), 1);
                    DrawArc(center, r * .7f, heading + azimuth * .04f, azimuth * .22f, new Color(.8f, .65f, .2f, .12f), 1);
                }
                else
                {
                    DrawArc(center, r * .48f, 25, 65, new Color(.8f, .65f, .2f, .18f), 1);
                    DrawArc(center, r * .7f, 168, 42, new Color(.8f, .65f, .2f, .12f), 1);
                }
                rendered++;
            }
        }

        private void DrawRadarEmission(Rect map)
        {
            var rendered = 0;
            foreach (var sensor in _contacts)
            {
                if (!sensor.Friendly || sensor.DetectionKm <= 0 || sensor.ScanPeriod <= 0)
                    continue;
                if (rendered >= SensorDecorationRenderBudget && (_selected == null || sensor.CoreUnit != _selected.CoreUnit))
                    continue;
                var c = WorldToScreen(sensor.Position, map);
                if (!map.Contains(c))
                    continue;
                var range = sensor.DetectionKm / _viewWidthKm * map.width;
                var scan = _world.GetRadarScanPresentation(sensor.CoreUnit);
                var sweep = CoreBearingToGui((float)scan.BeamBearingDegrees);
                var azimuth = ResolveDisplayRadarAzimuthDegrees(sensor.CoreUnit);
                var sidelobeOffset = Mathf.Min(Mathf.Max(9f, (float)scan.BeamWidthDegrees * 1.5f), azimuth * .46f);
                DrawLine(c, c + HeadingVector(sweep) * range, new Color(.13f, .75f, .45f, .42f), 1);
                if (!UsesForwardRadarSector(sensor.CoreUnit) || IsInsideDisplayRadarSector(sweep - sidelobeOffset, sensor.Heading, azimuth))
                    DrawLine(c, c + HeadingVector(sweep - sidelobeOffset) * range * .35f, new Color(.13f, .75f, .45f, .18f), 1);
                if (!UsesForwardRadarSector(sensor.CoreUnit) || IsInsideDisplayRadarSector(sweep + sidelobeOffset, sensor.Heading, azimuth))
                    DrawLine(c, c + HeadingVector(sweep + sidelobeOffset) * range * .35f, new Color(.13f, .75f, .45f, .18f), 1);
                if (UsesForwardRadarSector(sensor.CoreUnit))
                    DrawRadarSectorOutline(c, range, sensor.Heading, azimuth, new Color(.13f, .75f, .45f, sensor == _selected ? .54f : .20f), sensor == _selected ? 1.2f : .8f);
                rendered++;
            }
        }

        private void DrawSelectedCoverage(Rect map)
        {
            if (_selected == null || _selected.CoreUnit == null || !_selected.CoreUnit.IsAlive)
                return;
            if (!CanRenderFullUnitState(_selected))
                return;
            var unit = _selected.CoreUnit;
            var center = WorldToScreen(_selected.Position, map);
            if (!map.Contains(center))
                return;
            var sensorRadius = (float)unit.DetectionKm / _viewWidthKm * map.width;
            if (sensorRadius > 2)
            {
                var coverageColor = new Color(.15f, .63f, .41f, .46f);
                if (UsesForwardRadarSector(unit))
                    DrawRadarSectorOutline(center, sensorRadius, (float)unit.HeadingDegrees, ResolveDisplayRadarAzimuthDegrees(unit), coverageColor, 1.25f);
                else
                    DrawCircle(center, sensorRadius, coverageColor, 1);
            }
            var weaponRange = 0d;
            foreach (var mounted in unit.Loadout)
                if (mounted.RemainingCount > 0) weaponRange = Math.Max(weaponRange, mounted.Definition.RangeKm);
            var weaponRadius = (float)weaponRange / _viewWidthKm * map.width;
            if (weaponRadius > 2) DrawCircle(center, weaponRadius, new Color(1f, .68f, .1f, .48f), 1);
            var ewRadius = (float)unit.ElectronicWarfareRadiusKm / _viewWidthKm * map.width;
            if (ewRadius > 2) DrawCircle(center, ewRadius, new Color(.65f, .26f, .82f, .55f), 1);
        }

        private void DrawProjectiles(Rect map)
        {
            // 以世界中在途总数决定采样步长；即使屏幕内正好集中了全部 1200 枚导弹，
            // 也只会绘制近似受限数量的轨迹段。每枚导弹的当前位置和方向标记始终绘制。
            var trailStride = Mathf.Max(1, Mathf.CeilToInt(_world.Projectiles.Count * 17f / ProjectileTrailRenderBudget));
            foreach (var projectile in _world.Projectiles)
            {
                if (!projectile.IsAlive || !_world.IsProjectileVisibleToPlayer(projectile))
                    continue;
                var ballistic = projectile.Weapon.Role == Core.WeaponRole.Ballistic;
                var color = ballistic ? new Color(1f, .69f, .07f) : projectile.Faction == Core.Faction.Defender ? _blue : _red;
                var current = WorldToScreen(new Vector2((float)projectile.X, (float)projectile.Y), map);
                if (!map.Contains(current))
                    continue;
                if (projectile.Trail.Count > 1)
                {
                    var previous = WorldToScreen(new Vector2(projectile.Trail[0].X, projectile.Trail[0].Y), map);
                    var lastDrawnIndex = 0;
                    for (var index = trailStride; index < projectile.Trail.Count; index += trailStride)
                    {
                        var point = projectile.Trail[index];
                        var next = WorldToScreen(new Vector2(point.X, point.Y), map);
                        DrawLine(previous, next, new Color(color.r, color.g, color.b, ballistic ? .84f : .64f), ballistic ? 2 : 1);
                        previous = next;
                        lastDrawnIndex = index;
                    }
                    var finalIndex = projectile.Trail.Count - 1;
                    if (lastDrawnIndex != finalIndex)
                    {
                        var finalPoint = projectile.Trail[finalIndex];
                        var final = WorldToScreen(new Vector2(finalPoint.X, finalPoint.Y), map);
                        DrawLine(previous, final, new Color(color.r, color.g, color.b, ballistic ? .84f : .64f), ballistic ? 2 : 1);
                    }
                }
                var direction = new Vector2(0, -1);
                if (projectile.Trail.Count > 1)
                {
                    var previousTrail = projectile.Trail[projectile.Trail.Count - 2];
                    var previous = WorldToScreen(new Vector2(previousTrail.X, previousTrail.Y), map);
                    var candidate = current - previous;
                    if (candidate.sqrMagnitude > .001f)
                        direction = candidate.normalized;
                }
                var normal = new Vector2(-direction.y, direction.x);
                var nose = current + direction * (ballistic ? 7 : 5);
                var left = current - direction * 3 + normal * 4;
                var right = current - direction * 3 - normal * 4;
                DrawLine(nose, left, color, 2); DrawLine(left, right, color, 2); DrawLine(right, nose, color, 2);
                if (ballistic) DrawArc(current - direction * 2, 8, 195, 145, color, 1);
            }
        }

        private void DrawNatoSymbol(Vector2 point, Contact contact)
        {
            var color = contact.Friendly ? _blue : contact.AffiliationKnown ? _red : new Color(.82f, .62f, .08f);
            var fillColor = contact.Friendly
                ? new Color(.32f, .58f, 1f, .34f)
                : contact.AffiliationKnown
                    ? new Color(1f, .46f, .46f, .30f)
                    : new Color(.94f, .75f, .22f, .24f);
            var airTrack = contact.Kind == DisplayKind.Aircraft || contact.Kind == DisplayKind.HostileAircraft || contact.Kind == DisplayKind.Helicopter;
            if (contact.Kind == DisplayKind.Unknown)
            {
                DrawUnknownNatoTrack(point, color);
            }
            else
            {
                DrawNatoFrame(point, color, fillColor, contact.Friendly, airTrack, contact.NatoFrame);
                // 军标的框架与功能图形必须使用同一敌我颜色；此前内部图形固定为黑色，
                // 在白底战略图上会削弱红/蓝阵营辨识，也不像标准态势图的统一着色。
                DrawNatoGraphic(point, color, contact.Kind, contact.NatoGraphic);
            }
            if (contact.CoreUnit != null && contact.CoreUnit.IsAirUnit && contact.HeadingKnown)
                DrawHeadingIndicator(point, contact.Heading, color);
            if (contact == _selected)
                DrawCircle(point, 15, new Color(1f, .72f, .08f), 2);
            if (_manualSource != null && contact.CoreUnit == _manualSource)
                DrawCircle(point, 19, new Color(.18f, .85f, .98f), 2);
        }

        private void DrawHealthBar(Vector2 point, Contact contact)
        {
            if (contact == null || contact.CoreUnit == null)
                return;
            if (!CanRenderFullUnitState(contact))
                return;
            const float width = 26f;
            var ratio = Mathf.Clamp01((float)(contact.CoreUnit.HitPoints / Math.Max(1d, contact.CoreUnit.MaxHitPoints)));
            var color = contact.Friendly ? _blue : contact.AffiliationKnown ? _red : new Color(.82f, .62f, .08f);
            Fill(new Rect(point.x - width * .5f, point.y + 15f, width, 3f), new Color(.05f, .06f, .07f, .58f));
            Fill(new Rect(point.x - width * .5f, point.y + 15f, width * ratio, 3f), new Color(color.r, color.g, color.b, .92f));
        }

        private static void DrawHeadingIndicator(Vector2 point, float coreHeading, Color color)
        {
            var heading = CoreBearingToGui(coreHeading);
            var direction = HeadingVector(heading);
            var tail = point + direction * 14f;
            var tip = point + direction * 21f;
            DrawLine(tail, tip, new Color(color.r, color.g, color.b, .78f), 1.2f);
            DrawLine(tip, tip + HeadingVector(heading + 150f) * 4f, new Color(color.r, color.g, color.b, .78f), 1f);
            DrawLine(tip, tip + HeadingVector(heading - 150f) * 4f, new Color(color.r, color.g, color.b, .78f), 1f);
        }

        private static void DrawUnknownNatoTrack(Vector2 point, Color color)
        {
            // 未知目标只使用通用航迹标志，不显示真实阵营、型号或功能图形。
            DrawCircle(point, 9, color, 2);
            DrawLine(point + new Vector2(0, -5), point + new Vector2(0, 2), color, 2);
            Fill(new Rect(point.x - 1, point.y + 5, 2, 2), color);
        }

        /// <summary>
        /// 采用旧版已实现的公开 APP-6D / 2525D 基础框架几何：友军地面单位为矩形、
        /// 友军地面装备为圆形，敌军地面目标为菱形；空中目标分别使用友军开口弧框与
        /// 敌军屋顶框。这里不复制任何第三方游戏资源。
        /// </summary>
        private void DrawNatoFrame(Vector2 point, Color color, Color fillColor, bool friendly, bool airTrack, Core.NatoFrameKind frame)
        {
            if (airTrack || frame == Core.NatoFrameKind.Air)
            {
                if (friendly)
                {
                    FillNatoShape(new Rect(point.x - 16, point.y - 14, 32, 25), _friendlyAirFillTexture, fillColor);
                    DrawFriendlyAirFrame(point, color);
                }
                else
                {
                    FillNatoShape(new Rect(point.x - 16, point.y - 15, 32, 26), _hostileAirFillTexture, fillColor);
                    DrawHostileAirFrame(point, color);
                }
                return;
            }

            if (frame == Core.NatoFrameKind.SeaSurface)
            {
                // 海面平台使用公开 APP-6D 海上符号集的水面舰框语义：尖艏、平艉的舰体
                // 外框，而非把舰艇伪装成陆上矩形或敌方菱形。敌我仍由标准颜色区分。
                var bow = point + new Vector2(0, -15);
                var rightShoulder = point + new Vector2(16, -6);
                var rightStern = point + new Vector2(16, 11);
                var leftStern = point + new Vector2(-16, 11);
                var leftShoulder = point + new Vector2(-16, -6);
                Fill(new Rect(point.x - 15, point.y - 5, 30, 15), fillColor);
                DrawLine(bow, rightShoulder, color, 2);
                DrawLine(rightShoulder, rightStern, color, 2);
                DrawLine(rightStern, leftStern, color, 2);
                DrawLine(leftStern, leftShoulder, color, 2);
                DrawLine(leftShoulder, bow, color, 2);
                return;
            }

            if (frame == Core.NatoFrameKind.Subsurface)
            {
                // 水下平台不带水面舰尖艏，采用细长胶囊外框；声纳仅建轨时仍会保留
                // 识别等级约束，战略图不会因此泄露型号或阵营。
                var body = new Rect(point.x - 13, point.y - 7, 26, 14);
                Fill(body, fillColor);
                FillDisk(point + new Vector2(-13, 0), 7, fillColor);
                FillDisk(point + new Vector2(13, 0), 7, fillColor);
                DrawLine(point + new Vector2(-13, -7), point + new Vector2(13, -7), color, 2);
                DrawLine(point + new Vector2(-13, 7), point + new Vector2(13, 7), color, 2);
                DrawArc(point + new Vector2(-13, 0), 7, 90, 180, color, 2);
                DrawArc(point + new Vector2(13, 0), 7, 270, 180, color, 2);
                return;
            }

            if (!friendly)
            {
                FillNatoShape(new Rect(point.x - 18, point.y - 15, 36, 30), _diamondFillTexture, fillColor);
                var up = point + new Vector2(0, -15);
                var right = point + new Vector2(18, 0);
                var down = point + new Vector2(0, 15);
                var left = point + new Vector2(-18, 0);
                DrawLine(up, right, color, 2); DrawLine(right, down, color, 2); DrawLine(down, left, color, 2); DrawLine(left, up, color, 2);
                return;
            }

            if (frame == Core.NatoFrameKind.LandEquipment)
            {
                FillDisk(point, 14, fillColor);
                // 设备框在大兵力下会出现数百次。用同样的圆形 NATO 框轮廓纹理替代
                // 45 段即时折线，保留标准框形与敌我颜色，同时避免 GUI 矩阵切换风暴。
                FillNatoShape(new Rect(point.x - 14, point.y - 14, 28, 28), _natoEquipmentFrameTexture, color);
                return;
            }

            var rect = new Rect(point.x - 16, point.y - 11, 32, 22);
            Fill(rect, fillColor);
            DrawLine(new Vector2(rect.x, rect.y), new Vector2(rect.xMax, rect.y), color, 2);
            DrawLine(new Vector2(rect.xMax, rect.y), new Vector2(rect.xMax, rect.yMax), color, 2);
            DrawLine(new Vector2(rect.xMax, rect.yMax), new Vector2(rect.x, rect.yMax), color, 2);
            DrawLine(new Vector2(rect.x, rect.yMax), new Vector2(rect.x, rect.y), color, 2);
        }

        private static void DrawFriendlyAirFrame(Vector2 point, Color color)
        {
            // 从左下端到右下端的上半椭圆，不画底边，等价于旧版的公开友军空中框。
            const int steps = 18;
            var previous = new Vector2(point.x - 16, point.y + 11);
            for (var index = 1; index <= steps; index++)
            {
                var t = Mathf.PI - Mathf.PI * index / steps;
                var next = new Vector2(point.x + Mathf.Cos(t) * 16f, point.y + 11f - Mathf.Sin(t) * 25f);
                DrawLine(previous, next, color, 2);
                previous = next;
            }
        }

        private static void DrawHostileAirFrame(Vector2 point, Color color)
        {
            var leftBottom = point + new Vector2(-16, 11);
            var leftTop = point + new Vector2(-16, -5);
            var roof = point + new Vector2(0, -15);
            var rightTop = point + new Vector2(16, -5);
            var rightBottom = point + new Vector2(16, 11);
            DrawLine(leftBottom, leftTop, color, 2);
            DrawLine(leftTop, roof, color, 2);
            DrawLine(roof, rightTop, color, 2);
            DrawLine(rightTop, rightBottom, color, 2);
        }

        private void DrawNatoGraphic(Vector2 point, Color color, DisplayKind kind, Core.NatoGraphicKind graphic)
        {
            if (kind == DisplayKind.Helicopter || graphic == Core.NatoGraphicKind.RotaryWing)
            {
                DrawLine(point + new Vector2(-8, -2), point + new Vector2(8, -2), color, 2);
                DrawLine(point + new Vector2(0, -6), point + new Vector2(0, 7), color, 2);
                DrawLine(point + new Vector2(-6, 4), point + new Vector2(7, 4), color, 2);
                return;
            }
            if (UsesVectorFixedWingGraphic(graphic))
            {
                DrawFixedWingNatoGraphic(point, color, graphic);
                return;
            }
            if (UsesVectorGroundFunctionalGraphic(graphic))
            {
                DrawGroundFunctionalGraphic(point, color, graphic);
                return;
            }
            if (UsesVectorNavalGraphic(graphic))
            {
                DrawNavalNatoGraphic(point, color, graphic);
                return;
            }
            var label = NatoGraphicLabel(graphic);
            if (!string.IsNullOrEmpty(label))
            {
                DrawCenteredNatoLabel(point, label, label.Length > 2);
                return;
            }

            // 只有传感器尚无法判定具体型号的空中航迹，才使用无功能代号的通用机形。
            if (kind == DisplayKind.Aircraft || kind == DisplayKind.HostileAircraft)
            {
                DrawLine(point + new Vector2(-8, 2), point + new Vector2(8, 2), color, 2);
                DrawLine(point + new Vector2(-8, 2), point + new Vector2(-3, -4), color, 2);
                DrawLine(point + new Vector2(8, 2), point + new Vector2(3, -4), color, 2);
                return;
            }

            switch (graphic)
            {
                case Core.NatoGraphicKind.CommandAndControl:
                    break;
                case Core.NatoGraphicKind.AirDefenseMissileLauncher:
                    DrawArc(point + new Vector2(0, -7), 6, 270, 180, color, 1.45f);
                    DrawLine(point + new Vector2(-6, -7), point + new Vector2(-6, 9), color, 1.45f);
                    DrawLine(point + new Vector2(6, -7), point + new Vector2(6, 9), color, 1.45f);
                    DrawLine(point + new Vector2(0, -12), point + new Vector2(0, 7), color, 1.45f);
                    DrawLine(point + new Vector2(-6, 4), point + new Vector2(6, 4), color, 1.45f);
                    DrawArc(point + new Vector2(0, 8.5f), 6, 270, 180, color, 1.45f);
                    break;
                case Core.NatoGraphicKind.AirDefenseGun:
                    DrawLine(point + new Vector2(0, -12), point + new Vector2(0, 9), color, 1.45f);
                    DrawLine(point + new Vector2(-7, -5), point + new Vector2(7, -5), color, 1.45f);
                    DrawLine(point + new Vector2(-7, 1), point + new Vector2(7, 1), color, 1.45f);
                    DrawLine(point + new Vector2(-7, 7), point + new Vector2(7, 7), color, 1.45f);
                    DrawArc(point + new Vector2(0, 10), 7, 270, 180, color, 1.45f);
                    break;
                case Core.NatoGraphicKind.Radar:
                    DrawArc(point + new Vector2(-2.5f, 0), 9.5f, 245, 110, color, 1.45f);
                    DrawLine(point + new Vector2(-9, -1), point + new Vector2(1, -5), color, 1.45f);
                    DrawLine(point + new Vector2(1, -5), point + new Vector2(1, 2), color, 1.45f);
                    DrawLine(point + new Vector2(1, 2), point + new Vector2(10, -3), color, 1.45f);
                    break;
                case Core.NatoGraphicKind.ElectronicWarfare:
                    break;
                case Core.NatoGraphicKind.Airport:
                    DrawLine(point + new Vector2(-7, 6), point + new Vector2(7, -6), color, 2);
                    DrawLine(point + new Vector2(-2, 5), point + new Vector2(2, 1), color, 1);
                    break;
                case Core.NatoGraphicKind.SurfaceToSurfaceMissileLauncher:
                    DrawArc(point + new Vector2(0, -7), 8, 270, 180, color, 1.45f);
                    DrawLine(point + new Vector2(-8, -7), point + new Vector2(-8, 9), color, 1.45f);
                    DrawLine(point + new Vector2(8, -7), point + new Vector2(8, 9), color, 1.45f);
                    DrawLine(point + new Vector2(0, -12), point + new Vector2(0, 9), color, 1.45f);
                    DrawLine(point + new Vector2(-8, 0), point + new Vector2(8, 0), color, 1.45f);
                    DrawLine(point + new Vector2(-8, 6), point + new Vector2(8, 6), color, 1.45f);
                    break;
                default:
                    DrawLine(point + new Vector2(-4, 0), point + new Vector2(4, 0), color, 1);
                    break;
            }
        }

        /// <summary>
        /// 空中符号保留 APP-6D/MIL-STD-2525D 的阵营框和任务分类，不再以大号字母
        /// 充当图形本体。以下是本项目自行绘制的简化功能图形：机身、翼面、雷达罩、
        /// 电子战波束和投弹标志分别对应任务用途，并不复制任何第三方游戏图标。
        /// </summary>
        private static bool UsesVectorFixedWingGraphic(Core.NatoGraphicKind graphic)
        {
            return graphic is Core.NatoGraphicKind.FixedWingAttack
                or Core.NatoGraphicKind.FixedWingFighter
                or Core.NatoGraphicKind.FixedWingFighterBomber
                or Core.NatoGraphicKind.FixedWingBomber
                or Core.NatoGraphicKind.FixedWingAew
                or Core.NatoGraphicKind.FixedWingElectronicWarfare;
        }

        private static bool UsesVectorNavalGraphic(Core.NatoGraphicKind graphic)
        {
            return graphic is Core.NatoGraphicKind.Destroyer
                or Core.NatoGraphicKind.Cruiser
                or Core.NatoGraphicKind.AircraftCarrier
                or Core.NatoGraphicKind.Submarine;
        }

        private static void DrawNavalNatoGraphic(Vector2 point, Color color, Core.NatoGraphicKind graphic)
        {
            switch (graphic)
            {
                case Core.NatoGraphicKind.Destroyer:
                    DrawLine(point + new Vector2(0, -10), point + new Vector2(0, 8), color, 1.55f);
                    DrawLine(point + new Vector2(-8, 4), point + new Vector2(8, 4), color, 1.4f);
                    DrawLine(point + new Vector2(-5, -2), point + new Vector2(5, -2), color, 1.25f);
                    DrawLine(point + new Vector2(0, -8), point + new Vector2(4, -5), color, 1.1f);
                    break;
                case Core.NatoGraphicKind.Cruiser:
                    DrawLine(point + new Vector2(0, -10), point + new Vector2(0, 8), color, 1.65f);
                    DrawLine(point + new Vector2(-10, 4), point + new Vector2(10, 4), color, 1.45f);
                    DrawLine(point + new Vector2(-7, -3), point + new Vector2(7, -3), color, 1.35f);
                    DrawLine(point + new Vector2(-7, 0), point + new Vector2(7, 0), color, 1.15f);
                    DrawLine(point + new Vector2(0, -9), point + new Vector2(5, -6), color, 1.1f);
                    break;
                case Core.NatoGraphicKind.AircraftCarrier:
                    DrawLine(point + new Vector2(0, -11), point + new Vector2(0, 9), color, 1.6f);
                    DrawLine(point + new Vector2(-10, -5), point + new Vector2(10, -5), color, 1.4f);
                    DrawLine(point + new Vector2(-10, 5), point + new Vector2(10, 5), color, 1.4f);
                    DrawLine(point + new Vector2(4, -3), point + new Vector2(7, -3), color, 1.5f);
                    DrawLine(point + new Vector2(7, -3), point + new Vector2(7, 2), color, 1.5f);
                    break;
                case Core.NatoGraphicKind.Submarine:
                    DrawLine(point + new Vector2(-9, 2), point + new Vector2(9, 2), color, 1.55f);
                    DrawLine(point + new Vector2(-2, 2), point + new Vector2(-2, -5), color, 1.35f);
                    DrawLine(point + new Vector2(-2, -5), point + new Vector2(3, -5), color, 1.35f);
                    DrawLine(point + new Vector2(7, 2), point + new Vector2(10, -1), color, 1.15f);
                    DrawLine(point + new Vector2(7, 2), point + new Vector2(10, 5), color, 1.15f);
                    break;
            }
        }

        private static void DrawFixedWingNatoGraphic(Vector2 point, Color color, Core.NatoGraphicKind graphic)
        {
            var nose = point + new Vector2(0, -10);
            var center = point + new Vector2(0, 1);
            var tail = point + new Vector2(0, 9);
            var wingY = graphic == Core.NatoGraphicKind.FixedWingBomber ? 1f : 0f;
            var halfSpan = graphic is Core.NatoGraphicKind.FixedWingBomber or Core.NatoGraphicKind.FixedWingAew ? 11f : 9f;
            var wingRoot = point + new Vector2(0, wingY);
            DrawLine(nose, tail, color, 1.6f);
            DrawLine(wingRoot, point + new Vector2(-halfSpan, wingY + 4), color, 1.6f);
            DrawLine(wingRoot, point + new Vector2(halfSpan, wingY + 4), color, 1.6f);
            DrawLine(point + new Vector2(-4, 6), point + new Vector2(4, 6), color, 1.2f);

            switch (graphic)
            {
                case Core.NatoGraphicKind.FixedWingAttack:
                    DrawLine(center + new Vector2(-4, 4), center + new Vector2(0, 8), color, 1.25f);
                    DrawLine(center + new Vector2(4, 4), center + new Vector2(0, 8), color, 1.25f);
                    break;
                case Core.NatoGraphicKind.FixedWingFighterBomber:
                    DrawLine(point + new Vector2(-10, -1), point + new Vector2(-5, 2), color, 1.1f);
                    DrawLine(point + new Vector2(10, -1), point + new Vector2(5, 2), color, 1.1f);
                    DrawCircle(point + new Vector2(0, 10), 2.2f, color, 1.1f);
                    break;
                case Core.NatoGraphicKind.FixedWingBomber:
                    Fill(new Rect(point.x - 7, point.y + 2, 2.5f, 2.5f), color);
                    Fill(new Rect(point.x + 4.5f, point.y + 2, 2.5f, 2.5f), color);
                    DrawCircle(point + new Vector2(-4, 9), 1.7f, color, 1f);
                    DrawCircle(point + new Vector2(4, 9), 1.7f, color, 1f);
                    break;
                case Core.NatoGraphicKind.FixedWingAew:
                    DrawCircle(point + new Vector2(0, -2.5f), 4.2f, color, 1.15f);
                    DrawArc(point + new Vector2(0, -2.5f), 6.2f, 205, 130, color, .9f);
                    break;
                case Core.NatoGraphicKind.FixedWingElectronicWarfare:
                    DrawArc(point + new Vector2(-8, 0), 4f, 235, 250, color, 1f);
                    DrawArc(point + new Vector2(8, 0), 4f, 55, 250, color, 1f);
                    DrawArc(point + new Vector2(-10, 0), 6.1f, 245, 230, color, .8f);
                    DrawArc(point + new Vector2(10, 0), 6.1f, 65, 230, color, .8f);
                    break;
            }
        }

        private static void DrawGroundFunctionalGraphic(Vector2 point, Color color, Core.NatoGraphicKind graphic)
        {
            if (graphic == Core.NatoGraphicKind.CommandAndControl)
            {
                // 指挥节点：中心指挥杆、上方标志和两侧联络线。
                DrawLine(point + new Vector2(0, -10), point + new Vector2(0, 10), color, 1.6f);
                DrawLine(point + new Vector2(0, -10), point + new Vector2(7, -7), color, 1.35f);
                DrawLine(point + new Vector2(0, -5), point + new Vector2(-8, 1), color, 1.15f);
                DrawLine(point + new Vector2(0, -5), point + new Vector2(8, 1), color, 1.15f);
                DrawLine(point + new Vector2(-6, 7), point + new Vector2(6, 7), color, 1.35f);
                return;
            }

            // 电子支援/攻击节点：天线杆与左右分离的辐射波束。
            DrawLine(point + new Vector2(0, -8), point + new Vector2(0, 9), color, 1.55f);
            DrawLine(point + new Vector2(-5, 9), point + new Vector2(5, 9), color, 1.2f);
            DrawArc(point + new Vector2(-3, -1), 5.2f, 210, 120, color, 1.2f);
            DrawArc(point + new Vector2(3, -1), 5.2f, 30, 120, color, 1.2f);
            DrawArc(point + new Vector2(-5, -1), 8f, 220, 100, color, .85f);
            DrawArc(point + new Vector2(5, -1), 8f, 40, 100, color, .85f);
        }

        private static bool UsesVectorGroundFunctionalGraphic(Core.NatoGraphicKind graphic)
        {
            return graphic is Core.NatoGraphicKind.CommandAndControl or Core.NatoGraphicKind.ElectronicWarfare;
        }

        private static bool CanRenderUnitGraphic(Core.NatoGraphicKind graphic)
        {
            return graphic is Core.NatoGraphicKind.CommandAndControl
                or Core.NatoGraphicKind.AirDefenseMissileLauncher
                or Core.NatoGraphicKind.AirDefenseGun
                or Core.NatoGraphicKind.Radar
                or Core.NatoGraphicKind.ElectronicWarfare
                or Core.NatoGraphicKind.SurfaceToSurfaceMissileLauncher
                or Core.NatoGraphicKind.Airport
                or Core.NatoGraphicKind.FixedWingAttack
                or Core.NatoGraphicKind.FixedWingFighter
                or Core.NatoGraphicKind.FixedWingFighterBomber
                or Core.NatoGraphicKind.FixedWingBomber
                or Core.NatoGraphicKind.FixedWingAew
                or Core.NatoGraphicKind.FixedWingElectronicWarfare
                or Core.NatoGraphicKind.RotaryWing
                or Core.NatoGraphicKind.Destroyer
                or Core.NatoGraphicKind.Cruiser
                or Core.NatoGraphicKind.AircraftCarrier
                or Core.NatoGraphicKind.Submarine;
        }

        private static string NatoGraphicLabel(Core.NatoGraphicKind graphic)
        {
            return graphic switch
            {
                Core.NatoGraphicKind.CommandAndControl => "C2",
                Core.NatoGraphicKind.ElectronicWarfare => "EW",
                Core.NatoGraphicKind.FixedWingAttack => "A",
                Core.NatoGraphicKind.FixedWingFighter => "F",
                Core.NatoGraphicKind.FixedWingFighterBomber => "F/B",
                Core.NatoGraphicKind.FixedWingBomber => "B",
                Core.NatoGraphicKind.FixedWingAew => "AEW",
                Core.NatoGraphicKind.FixedWingElectronicWarfare => "EW",
                _ => string.Empty
            };
        }

        private void DrawCenteredNatoLabel(Vector2 point, string value, bool compact)
        {
            var style = compact ? _natoGlyphCompact : _natoGlyph;
            GUI.Label(new Rect(point.x - 14, point.y - 10, 28, 20), value, style);
            if (value == "EW")
            {
                DrawArc(point + new Vector2(-7.5f, -8), 4.5f, 270, 180, _ink, 1);
                DrawArc(point + new Vector2(0, -9), 5f, 270, 180, _ink, 1);
                DrawArc(point + new Vector2(7.5f, -8), 4.5f, 270, 180, _ink, 1);
            }
        }

        private Vector2 WorldToScreen(Vector2 world, Rect map)
        {
            var viewHeight = _viewWidthKm * map.height / map.width;
            return new Vector2(map.center.x + (world.x - _mapCenter.x) / _viewWidthKm * map.width, map.center.y - (world.y - _mapCenter.y) / viewHeight * map.height);
        }

        private Vector2 ScreenToWorld(Vector2 screen, Rect map)
        {
            var viewHeight = _viewWidthKm * map.height / map.width;
            return new Vector2(
                Mathf.Clamp(_mapCenter.x + (screen.x - map.center.x) / map.width * _viewWidthKm, 0, WorldWidth),
                Mathf.Clamp(_mapCenter.y - (screen.y - map.center.y) / map.height * viewHeight, 0, WorldHeight));
        }

        private void ClampMapCenter()
        {
            _viewWidthKm = Mathf.Clamp(_viewWidthKm, MinimumViewWidth, MaximumViewWidth);
            var viewHeight = _viewWidthKm / MapAspect;
            _mapCenter.x = Mathf.Clamp(_mapCenter.x, _viewWidthKm * .5f, WorldWidth - _viewWidthKm * .5f);
            _mapCenter.y = Mathf.Clamp(_mapCenter.y, viewHeight * .5f, WorldHeight - viewHeight * .5f);
        }

        private void FitViewToMap()
        {
            _mapCenter = new Vector2(WorldWidth * .5f, WorldHeight * .5f);
            _viewWidthKm = MaximumViewWidth;
            ClampMapCenter();
        }

        private float MapAspect
        {
            get
            {
                var map = MapViewport;
                return map.width / map.height;
            }
        }

        private float MaximumViewWidth
        {
            get { return Mathf.Max(1f, Mathf.Min(WorldWidth, WorldHeight * MapAspect)); }
        }

        private float MinimumViewWidth
        {
            get { return Mathf.Min(220f, MaximumViewWidth); }
        }

        private float WorldWidth { get { return _world == null ? 1000f : (float)_world.MapWidthKm; } }
        private float WorldHeight { get { return _world == null ? 700f : (float)_world.MapHeightKm; } }

        private static float Bearing(Vector2 from, Vector2 to)
        {
            var direction = to - from;
            return Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        }

        private static float CoreBearingToGui(float coreBearing)
        {
            return 90f - coreBearing;
        }

        private static Vector2 HeadingVector(float bearing)
        {
            var radians = bearing * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
        }

        private static float TerrainClutter(Vector2 position)
        {
            return position.x > 560 && position.x < 800 && position.y > 440 ? .62f : .12f;
        }

        private static float WeatherClutter(Vector2 position)
        {
            return position.x > 600 && position.x < 850 && position.y > 100 && position.y < 285 ? .38f : .04f;
        }

        private void EnsureStyles()
        {
            if (_label != null)
                return;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = _ink } };
            _title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = _ink } };
            _smallLight = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = new Color(.76f, .93f, .82f) } };
            _natoGlyph = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = _ink } };
            _natoGlyphCompact = new GUIStyle(GUI.skin.label) { fontSize = 8, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = _ink } };
        }

        private static Texture2D CreateCircleTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "Strategic map circular zone",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + .5f) / size * 2 - 1;
                    var dy = (y + .5f) / size * 2 - 1;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = Mathf.Clamp01((1.0f - distance) * 12f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateNatoEquipmentFrameTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "APP-6D land-equipment circular frame",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + .5f) / size * 2f - 1f;
                    var dy = (y + .5f) / size * 2f - 1f;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    // 以约两像素的半透明过渡生成圆形框线；白色纹理由 GUI.color 着色。
                    var inside = Mathf.Clamp01((1f - distance) * 18f);
                    var outsideInnerEdge = Mathf.Clamp01((distance - .78f) * 18f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(inside * outsideInnerEdge * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateDiamondFillTexture()
        {
            return CreateAlphaShapeTexture("APP-6D hostile land-equipment fill", (x, y) => Mathf.Abs(x) + Mathf.Abs(y) <= 1f);
        }

        private static Texture2D CreateFriendlyAirFillTexture()
        {
            // 与公开友军空中开口弧框一致：顶部为尖端、底部为完整开口宽度的椭圆帽。
            return CreateAlphaShapeTexture("APP-6D friendly air-frame fill", (x, y) => x * x + (y - 1f) * (y - 1f) <= 4f);
        }

        private static Texture2D CreateHostileAirFillTexture()
        {
            // 敌方空中框是无底边屋顶形；填充仅存在于公开框形的内部。
            return CreateAlphaShapeTexture("APP-6D hostile air-frame fill", (x, y) => y >= -1f && y <= 1f
                && Mathf.Abs(x) <= (y <= -.23f ? Mathf.Clamp01((y + 1f) / .77f) : 1f));
        }

        private static Texture2D CreateAlphaShapeTexture(string name, Func<float, float, bool> contains)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var normalizedX = (x + .5f) / size * 2f - 1f;
                    var normalizedY = (y + .5f) / size * 2f - 1f;
                    pixels[y * size + x] = contains(normalizedX, normalizedY)
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void FillDisk(Vector2 center, float radius, Color color)
        {
            if (_circleTexture == null || radius <= 0)
                return;
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2, radius * 2), _circleTexture);
            GUI.color = previous;
        }

        private static void FillNatoShape(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null || rect.width <= 0 || rect.height <= 0)
                return;
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = previous;
        }

        private static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void DrawLine(Vector2 from, Vector2 to, Color color, float width)
        {
            var direction = to - from;
            var previousMatrix = GUI.matrix;
            var previousColor = GUI.color;
            GUI.color = color;
            GUIUtility.RotateAroundPivot(Vector2.SignedAngle(Vector2.right, direction), from);
            GUI.DrawTexture(new Rect(from.x, from.y - width * .5f, direction.magnitude, width), Texture2D.whiteTexture);
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        private static void DrawCircle(Vector2 center, float radius, Color color, float width)
        {
            DrawArc(center, radius, 0, 360, color, width);
        }

        private static void DrawArc(Vector2 center, float radius, float start, float sweep, Color color, float width)
        {
            var steps = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(sweep) / 8));
            var previous = center + HeadingVector(start) * radius;
            for (var index = 1; index <= steps; index++)
            {
                var next = center + HeadingVector(start + sweep * index / steps) * radius;
                DrawLine(previous, next, color, width);
                previous = next;
            }
        }

        private static void DrawPpiBeam(Vector2 center, float radius, float bearing, Color color, float width, float lengthFraction)
        {
            DrawLine(center, center + HeadingVector(bearing) * radius * lengthFraction, color, width);
        }
    }
}
