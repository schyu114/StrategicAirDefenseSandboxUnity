using System.Drawing;

namespace StrategicAirDefenseSandbox;

public enum Faction
{
    Defender,
    Attacker
}

public enum GameMode
{
    Sandbox,
    FreeBattle
}

public enum AirMissionState
{
    Combat,
    ReturningForRearm,
    Rearming,
    ReturningForRepair,
    Repairing
}

public enum UnitKind
{
    Headquarters,
    LongRangeSam,
    MediumRangeSam,
    ShortRangeSam,
    Radar,
    ElectronicWarfare,
    Spaag,
    Airport,
    Aircraft,
    Helicopter,
    Destroyer,
    Cruiser,
    AircraftCarrier,
    Submarine,
    // 保留枚举值以便旧存档能给出清晰提示；新版本不再允许部署发射车。
    MrbmLauncher
}

public enum WeaponRole
{
    AirToAir,
    AirToGround,
    SurfaceToAir,
    Ballistic,
    Gun,
    AntiShip,
    Torpedo
}

/// <summary>
/// 导弹/制导弹药的公开制导类别。它不试图复刻保密的导引头参数，而是明确区分
/// 发射平台持续照射、数据链中制导、末段自主寻的和坐标/光电制导的行为条件。
/// </summary>
public enum WeaponGuidanceType
{
    Ballistic,
    ActiveRadar,
    SemiActiveRadar,
    Infrared,
    ImagingInfrared,
    Command,
    AntiRadiation,
    LaserOrOptical,
    InertialOrSatellite,
    Gun,
    RadarCommand,
    Acoustic,
    Generic
}

/// <summary>
/// 海军传感器的公开能力层级。主动声纳给出较稳定的局部分类，拖曳阵/被动声纳则在
/// 目标噪声、海况与距离允许时提供较远但较模糊的接触；不涉及保密声呐方程参数。
/// </summary>
public enum SonarMode
{
    None,
    HullMounted,
    TowedArray,
    VariableDepth,
    HullAndTowed
}

public enum ProjectileGuidancePhase
{
    Midcourse,
    TerminalAutonomous,
    ContinuousIllumination,
    CommandGuidance,
    PassiveHoming,
    CoordinateFlight,
    GuidanceLost
}

public enum ProjectilePropulsionPhase
{
    Boost,
    Sustain,
    Coast,
    BallisticMidcourse,
    TerminalDive
}

/// <summary>
/// 雷达工作波段的游戏化分组。它用于区分超视距短波、米波/分米波预警与厘米波火控的
/// 探测、低可探测目标敏感度、地平线和识别特性；不是对任一真实系统的保密性能建模。
/// </summary>
public enum RadarBand
{
    None,
    Hf,
    Vhf,
    Uhf,
    L,
    S,
    C,
    X,
    Ku
}

/// <summary>
/// 传感器可向指挥界面提供的最高航迹信息级别。实际可获得的信息仍会受距离、目标高度、
/// 特征尺度、干扰与雷达地平线影响。
/// </summary>
public enum RadarRecognitionCapability
{
    TrackOnly,
    Classify,
    Identify
}

public enum RadarContactDetail
{
    Track,
    Classified,
    Identified
}

/// <summary>
/// 战场地表的简化分类。地形并非纯显示层：高地可遮挡直视雷达/制导线，
/// 树林和水面会引入杂波与遮蔽修正。
/// </summary>
public enum TerrainSurface
{
    Plain,
    Forest,
    Water,
    Highland
}

/// <summary>
/// 可部署的局部天气单元。不同天气不会改变单位本身的公开目录参数，
/// 而是在其覆盖范围内对传感器和制导链路施加可见、可复现的修正。
/// </summary>
public enum WeatherType
{
    Clear,
    Rain,
    HeavyRain,
    Fog,
    Storm,
    Snow
}

public sealed record TerrainZone(
    int Id,
    string Label,
    TerrainSurface Surface,
    double X,
    double Y,
    double RadiusKm,
    double ElevationKm,
    double ForestDensity);

public sealed record WeatherZone(
    int Id,
    string Label,
    WeatherType Type,
    double X,
    double Y,
    double RadiusKm,
    double Intensity);

public sealed record TerrainTemplate(
    string Label,
    TerrainSurface Surface,
    double XRatio,
    double YRatio,
    double RadiusRatio,
    double ElevationKm,
    double ForestDensity);

public sealed record WeatherTemplate(
    string Label,
    WeatherType Type,
    double XRatio,
    double YRatio,
    double RadiusRatio,
    double Intensity);

public sealed record BattlefieldPreset(
    string Id,
    string Name,
    double WidthKm,
    double HeightKm,
    string Notes,
    IReadOnlyList<TerrainTemplate> Terrain,
    IReadOnlyList<WeatherTemplate> Weather,
    string? TerrainProfileId = null);

public sealed record TerrainSample(
    TerrainSurface Surface,
    double ElevationKm,
    double ForestDensity,
    double WaterCoverage);

public sealed record WeatherCondition(WeatherType Type, double Intensity, string Label)
{
    public static readonly WeatherCondition Clear = new(WeatherType.Clear, 0, "晴朗");
}

/// <summary>
/// RWR 的方位能力。前四级代表告警/方位分辨率，另外由覆盖弧度决定安装盲区；
/// 全向表示连续的 360° 方位信息。它们是公开能力层级的游戏化表示，不对应任何保密接收机参数。
/// </summary>
public enum RwrBearingResolution
{
    None,
    // 能报告“被跟踪/雷达导弹来袭”，但不能给出可用于定位或地图建点的方位。
    MissileWarningOnly,
    FourDirections,
    TwelveDirections,
    TwentyFourDirections,
    AllAspect
}

/// <summary>
/// RWR 威胁库对辐射源的辨识层级。只有 Model 才能把被动截获的辐射源作为地图上的敌方雷达目标。
/// </summary>
public enum RwrEmitterRecognition
{
    None,
    Category,
    Model
}

public enum RwrThreatStage
{
    RadarTrack,
    RadarMissileGuidance
}

public sealed record WeaponDefinition(
    string Id,
    string Name,
    WeaponRole Role,
    double RangeKm,
    double SpeedKmPerSecond,
    double WarheadKg,
    double BaseHitChance,
    double CooldownSeconds,
    bool InterceptsBallistic,
    string Guidance,
    string PublicSourceUrl);

public sealed record LoadoutEntry(string WeaponId, int Count);

public sealed record UnitDefinition(
    string Id,
    string Name,
    string Country,
    string ServicePeriod,
    UnitKind Kind,
    double HitPoints,
    double MaxSpeedKph,
    double DetectionKm,
    double SignatureScale,
    bool HasRwr,
    bool HasEcm,
    int Hardpoints,
    IReadOnlyList<LoadoutEntry> DefaultLoadout,
    IReadOnlyList<string> CompatibleWeaponIds,
    string Notes,
    string PublicSourceUrl,
    int AutoEngagementChannels = 1,
    int AutoMissilesPerTarget = 2,
    int RadarTrackChannels = 0,
    double DefaultAltitudeKm = 0,
    int DefaultCountermeasureCount = 0,
    double ElectronicWarfareRadiusKm = 0,
    double ElectronicWarfareEffect = 0,
    RadarBand RadarBand = RadarBand.None,
    RadarRecognitionCapability RadarRecognition = RadarRecognitionCapability.Identify,
    double RwrDetectionKm = 0,
    IReadOnlyList<RadarBand>? RwrDetectableBands = null,
    RwrBearingResolution RwrBearingResolution = RwrBearingResolution.None,
    double RwrCoverageDegrees = 0,
    RwrEmitterRecognition RwrEmitterRecognition = RwrEmitterRecognition.None,
    double RadarAzimuthDegrees = 0,
    double RadarRotationPeriodSeconds = 0,
    double RadarBeamWidthDegrees = 0,
    SonarMode SonarMode = SonarMode.None,
    double ActiveSonarDetectionKm = 0,
    double PassiveSonarDetectionKm = 0,
    double SonarSignatureScale = 1,
    string? HullNumberPrefix = null,
    int HullNumberStart = 1,
    double SubmergedDepthKm = 0);

public sealed class MountedWeapon
{
    public MountedWeapon(WeaponDefinition definition, int count)
    {
        Definition = definition;
        InitialCount = Math.Max(0, count);
        RemainingCount = Math.Max(0, count);
    }

    public WeaponDefinition Definition { get; }
    public int InitialCount { get; }
    public int RemainingCount { get; set; }
    public override string ToString() => $"{Definition.Name} × {RemainingCount}/{InitialCount}";
}

public sealed class Unit
{
    public int Id { get; init; }
    public required UnitDefinition Definition { get; init; }
    public Faction Faction { get; init; }
    public double X { get; set; }
    public double Y { get; set; }
    public double AltitudeKm { get; set; }
    public double HeadingDegrees { get; set; }
    public double HitPoints { get; set; }
    public double MaxHitPoints { get; set; }
    public double MaxSpeedKph { get; set; }
    public double DetectionKm { get; set; }
    public double SignatureScale { get; set; }
    public bool HasRwr { get; set; }
    public bool HasEcm { get; set; }
    public double RwrDetectionKm { get; set; }
    public IReadOnlyList<RadarBand> RwrDetectableBands { get; set; } = [];
    public RwrBearingResolution RwrBearingResolution { get; set; }
    public double RwrCoverageDegrees { get; set; }
    public RwrEmitterRecognition RwrEmitterRecognition { get; set; }
    /// <summary>上一次完成搜索波束更新的模拟时刻；地图航迹以该时刻的观测值为准。</summary>
    public double RadarLastScanSimulationSeconds { get; set; } = -1;
    public int? RadarLockTargetId { get; set; }
    public double RadarLockSeconds { get; set; }
    public bool AutoControl { get; set; } = true;
    public int? ManualTargetId { get; set; }
    public double CooldownSeconds { get; set; }
    public double AccuracyMultiplier { get; set; } = 1.0;
    public double DamageMultiplier { get; set; } = 1.0;
    public int AutoEngagementChannels { get; set; }
    public int AutoMissilesPerTarget { get; set; }
    public int RadarTrackChannels { get; set; }
    public int InitialCountermeasureCount { get; set; }
    public int CountermeasureCount { get; set; }
    public double CountermeasureCooldownSeconds { get; set; }
    public double CountermeasureEffectSeconds { get; set; }
    public bool IsEvading { get; set; }
    public double EvasionSpeedMultiplier { get; set; } = 1.0;
    public double ElectronicWarfareRadiusKm { get; set; }
    public double ElectronicWarfareEffect { get; set; }
    /// <summary>舰艇/潜艇的部署序号，按公开舰级的舷号前缀生成并写入本地存档。</summary>
    public string HullNumber { get; set; } = string.Empty;
    public SonarMode SonarMode { get; set; }
    public double ActiveSonarDetectionKm { get; set; }
    public double PassiveSonarDetectionKm { get; set; }
    public double SonarSignatureScale { get; set; } = 1;
    public bool IsSubmerged { get; set; }
    public double SubmergedDepthKm { get; set; }
    public double? EmptySinceSimulationSeconds { get; set; }
    public int? HomeAirportId { get; set; }
    public AirMissionState AirMission { get; set; } = AirMissionState.Combat;
    public double? ServiceCompleteSimulationSeconds { get; set; }
    public bool IsAlive { get; set; } = true;
    public List<MountedWeapon> Loadout { get; } = [];

    public bool IsAirUnit => Definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter;
    public bool IsNavalUnit => Definition.Kind is UnitKind.Destroyer or UnitKind.Cruiser or UnitKind.AircraftCarrier or UnitKind.Submarine;
    public bool IsSurfaceShip => Definition.Kind is UnitKind.Destroyer or UnitKind.Cruiser or UnitKind.AircraftCarrier;
    public bool IsGroundUnit => !IsAirUnit && !IsNavalUnit;
    public bool HasSonar => ActiveSonarDetectionKm > 0 || PassiveSonarDetectionKm > 0;
    public string Label => string.IsNullOrWhiteSpace(HullNumber) ? $"{Definition.Name} #{Id}" : $"{Definition.Name} {HullNumber}";
    public override string ToString() => $"[{(Faction == Faction.Defender ? "蓝" : "红")}] {Label}";
}

public sealed class Projectile
{
    public int Id { get; init; }
    public required WeaponDefinition Weapon { get; init; }
    public Faction Faction { get; init; }
    public int SourceUnitId { get; init; }
    public string? SourceLabel { get; init; }
    public int? TargetUnitId { get; init; }
    public int? TargetProjectileId { get; init; }
    public double X { get; set; }
    public double Y { get; set; }
    public double StartX { get; set; }
    public double StartY { get; set; }
    public double StartAltitudeKm { get; set; }
    public double AltitudeKm { get; set; }
    public double InitialDistanceKm { get; set; }
    public double Progress { get; set; }
    public double AgeSeconds { get; set; }
    /// <summary>由助推、续航和滑翔/末段阶段每个仿真切片更新的当前速度。</summary>
    public double CurrentSpeedKmPerSecond { get; set; }
    /// <summary>上一次有效制导或坐标更新的位置；失去制导时导弹会飞向该点而非追踪真值。</summary>
    public double LastGuidedTargetX { get; set; }
    public double LastGuidedTargetY { get; set; }
    public double LastGuidedTargetAltitudeKm { get; set; }
    public ProjectileGuidancePhase GuidancePhase { get; set; }
    public ProjectilePropulsionPhase PropulsionPhase { get; set; }
    public bool IsAlive { get; set; } = true;
    public List<PointF> Trail { get; } = [];
}

/// <summary>
/// 部署阶段的弹道导弹指令。它不是地图上的发射车单位，而是在开战/取消暂停时直接生成在途导弹。
/// </summary>
public sealed class BallisticLaunchOrder
{
    public int Id { get; init; }
    public required WeaponDefinition Weapon { get; init; }
    public Faction Faction { get; init; }
    public double LaunchX { get; set; }
    public double LaunchY { get; set; }
    public int TargetUnitId { get; init; }
    public string Label => $"{Weapon.Name} → 目标 #{TargetUnitId}";
}

/// <summary>
/// 机场的无限制起飞队列。每一条记录代表一种可重复的飞机/直升机出动，不消耗库存；
/// 它适用于持续空中巡逻和压力测试，发射频率仍由模拟时间与机场存活状态控制。
/// </summary>
public sealed class AirportLaunchOrder
{
    public int Id { get; init; }
    public int AirportUnitId { get; init; }
    public required UnitDefinition AircraftDefinition { get; init; }
    public double IntervalSeconds { get; set; }
    public double NextLaunchSimulationSeconds { get; set; }
    public bool Enabled { get; set; } = true;
    public string Label => $"{AircraftDefinition.Name} · 每 {IntervalSeconds:0}s";
}

public sealed record RadarContact(
    string Key,
    string Label,
    Faction? Faction,
    double X,
    double Y,
    double AltitudeKm,
    double RangeKm,
    double BearingDegrees,
    int? UnitId,
    int? ProjectileId,
    bool IsBallistic,
    RadarContactDetail Detail,
    string Classification,
    RadarBand SensorBand,
    bool IsNetworkTrack,
    bool IsPassiveRwr,
    double AgeSeconds = 0,
    bool IsSonarTrack = false)
{
    public bool IsIdentified => Detail == RadarContactDetail.Identified;
    public bool IsClassified => Detail >= RadarContactDetail.Classified;
}

/// <summary>
/// 供引擎 PPI 雷达屏使用的公开、游戏化扫描状态。它复用仿真中的搜索扇区、波束宽度和转动周期，
/// 而不是另行维护一套 UI 专用雷达参数。
/// </summary>
public sealed record RadarScanPresentation(
    double DisplayRangeKm,
    double AzimuthDegrees,
    double BeamWidthDegrees,
    double RotationPeriodSeconds,
    double BeamBearingDegrees);

/// <summary>
/// 小型离散雷达线束的公开、游戏化摘要。三个直达束用于近似有限的俯仰覆盖，两个近地
/// 候选束分别检查陆地与水面反射；它不是电磁传播或保密雷达包线的替代品。
/// </summary>
public sealed record RadarRayBundlePresentation(
    int TotalRays,
    int DirectReturns,
    int ReflectedReturns,
    double DirectReturnStrength,
    double ReflectedReturnStrength,
    double ClutterFactor)
{
    public double CombinedReturnStrength => Math.Clamp(DirectReturnStrength + ReflectedReturnStrength, 0, 1);
    public bool HasUsableReturn => DirectReturns > 0 || ReflectedReturns > 0 && ReflectedReturnStrength >= .05;
}

public sealed record RwrThreatContact(
    string Label,
    RadarBand Band,
    RwrThreatStage Stage,
    double? BearingDegrees,
    RwrBearingResolution BearingResolution,
    bool IsEmitterIdentified,
    int? EmitterUnitId,
    int? ProjectileId,
    double HitChanceFactor,
    double EvasionSpeedMultiplier);

public sealed class SimulationWorld
{
    public const double DefaultMapWidthKm = 1000;
    public const double DefaultMapHeightKm = 700;
    public const double MinimumMapWidthKm = 200;
    public const double MinimumMapHeightKm = 140;
    public const double MaximumMapWidthKm = 6000;
    public const double MaximumMapHeightKm = 4200;
    // 地面系统的发射筒/弹箱补给是战略地图的可见节奏参数。集中在这里，避免
    // 仿真逻辑、状态面板与回归测试各自维护不同的补给时长。
    public const double GroundResupplyDurationSeconds = 10 * 60;
    /// <summary>
    /// 传感器评估只读取本帧快照，结果由主线程统一合并，因此可使用当前进程可见的全部
    /// 逻辑核心。任务数小于核心数时并不会人为创建空线程；Unity 的渲染线程仍不写入核心状态。
    /// </summary>
    public static int ParallelWorkerLimit => Math.Max(1, Environment.ProcessorCount);

    private readonly Random _random;
    private int _nextUnitId = 1;
    private int _nextProjectileId = 1;
    private int _nextBallisticLaunchId = 1;
    private int _nextAirportLaunchOrderId = 1;
    private int _nextTerrainZoneId = 1;
    private int _nextWeatherZoneId = 1;
    // 正常帧会限额分批处理传感器。游标保证大规模部署中不是永远只扫描单位列表最前面的几部雷达。
    private int _nextNormalSensorScanStartIndex;

    private sealed record SensorDetection(
        bool Detected,
        RadarContactDetail Detail,
        double Quality,
        RadarBand Band,
        Unit? Sensor,
        bool IsPassiveRwr,
        bool IsSonar = false)
    {
        public static readonly SensorDetection None = new(false, RadarContactDetail.Track, 0, RadarBand.None, null, false);
    }

    // 雷达评估可在后台工作线程只读执行；航迹字典始终由主仿真线程统一写回。
    private sealed record UnitScanDetection(Unit Target, SensorDetection Detection);
    private sealed record ProjectileScanDetection(Projectile Target, SensorDetection Detection);

    /// <summary>
    /// 每台本轮待扫描传感器都占用独立缓冲区。并行阶段只写自己的槽位，所有缓冲区
    /// 在下一次扫描前由主线程清空并复用，避免大规模战局按扫描周期持续分配 List/数组。
    /// </summary>
    private sealed class SensorScanBuffer
    {
        public Unit? Sensor;
        public readonly List<UnitScanDetection> Units = [];
        public readonly List<ProjectileScanDetection> Projectiles = [];

        public void Reset(Unit sensor)
        {
            Sensor = sensor;
            Units.Clear();
            Projectiles.Clear();
        }
    }

    private sealed record RwrProfile(
        double DetectionKm,
        IReadOnlyList<RadarBand> DetectableBands,
        RwrBearingResolution BearingResolution,
        double CoverageDegrees,
        RwrEmitterRecognition EmitterRecognition);

    /// <summary>
    /// 数据链中的最后一次雷达观测。坐标有意保留在观测时刻，使战略地图上的航迹刷新
    /// 能体现搜索雷达的转动/重访间隔，而不泄露实时真值。
    /// </summary>
    private sealed record UnitTrack(
        SensorDetection Detection,
        double SeenSimulationSeconds,
        double X,
        double Y,
        double AltitudeKm);

    private sealed record ProjectileTrack(
        SensorDetection Detection,
        double SeenSimulationSeconds,
        double X,
        double Y,
        double AltitudeKm);

    private sealed record WeatherExposure(double Rain, double Fog, double Storm, double Snow)
    {
        public static readonly WeatherExposure Clear = new(0, 0, 0, 0);
    }

    private readonly Dictionary<(Faction Faction, int TargetId), UnitTrack> _unitTracks = [];
    private readonly Dictionary<(Faction Faction, int TargetId), ProjectileTrack> _projectileTracks = [];
    // 航迹过期清理每个仿真切片都会运行。复用这些主线程缓冲区，避免大规模战场在
    // ToHashSet/ToArray 上持续制造短命对象并触发 GC 卡顿。
    private readonly HashSet<int> _aliveUnitIdsScratch = [];
    private readonly HashSet<int> _aliveProjectileIdsScratch = [];
    private readonly List<(Faction Faction, int TargetId)> _staleUnitTrackKeys = [];
    private readonly List<(Faction Faction, int TargetId)> _staleProjectileTrackKeys = [];

    /// <summary>
    /// 一个仿真切片内的只读查询索引。自动火控会在同一切片内多次询问同一航迹、
    /// 导弹预约和 RWR 威胁；缓存这些结果能避免大兵力场景退化成多次全表扫描。
    /// 状态本身仍只由主仿真线程在切片内写入。
    /// </summary>
    private sealed class StepQueryCache
    {
        public Dictionary<(Faction Faction, int TargetId), SensorDetection> UnitDetections { get; } = [];
        public Dictionary<(Faction Faction, int ProjectileId), SensorDetection> ProjectileDetections { get; } = [];
        public Dictionary<(Faction Faction, int TargetId), int> PendingUnitMissiles { get; } = [];
        public Dictionary<(Faction Faction, int ProjectileId), int> PendingInterceptors { get; } = [];
        public Dictionary<int, HashSet<int>> UnitAssignmentsBySource { get; } = [];
        public Dictionary<int, HashSet<int>> ProjectileAssignmentsBySource { get; } = [];
        public Dictionary<Faction, HashSet<int>> UnitTargetsByFaction { get; } = [];
        public Dictionary<Faction, HashSet<int>> ProjectileTargetsByFaction { get; } = [];
        public Dictionary<(Faction Faction, int TargetId), int> RadarTrackingCapacityByUnitTarget { get; } = [];
        public Dictionary<(Faction Faction, int ProjectileId), int> RadarTrackingCapacityByProjectileTarget { get; } = [];
        // 自动火控的威胁优先级会反复询问“目标离哪一个己方关键节点最近”。同一切片内
        // 此答案只与阵营和目标有关，不应为每一个发射单元重复遍历/排序整个友军列表。
        public Dictionary<(Faction Faction, int TargetId), Unit?> NearestProtectedAssetByTarget { get; } = [];
        public Dictionary<(int SourceUnitId, int TargetUnitId), List<Projectile>> RadarGuidedMissiles { get; } = [];
        // 同一切片内 UpdateEvasion、MoveUnit 和命中率计算都会读取同一架飞机的 RWR 告警。
        // 保留列表实例并复用本帧结果，避免在大规模齐射时反复扫描全体导弹。
        public Dictionary<int, List<RwrThreatContact>> RwrThreatsByReceiver { get; } = [];
        public HashSet<int> RwrThreatsCalculatedReceivers { get; } = [];

        // 每个策略切片都会重新建立这些只读索引。保留字典和常见的 HashSet 实例，
        // 仅清空内容，可避免 1×/2×/5× 下稳定产生 GC 峰值。
        public void Clear()
        {
            UnitDetections.Clear();
            ProjectileDetections.Clear();
            PendingUnitMissiles.Clear();
            PendingInterceptors.Clear();
            ClearSetValues(UnitAssignmentsBySource);
            ClearSetValues(ProjectileAssignmentsBySource);
            ClearSetValues(UnitTargetsByFaction);
            ClearSetValues(ProjectileTargetsByFaction);
            RadarTrackingCapacityByUnitTarget.Clear();
            RadarTrackingCapacityByProjectileTarget.Clear();
            NearestProtectedAssetByTarget.Clear();
            foreach (var missiles in RadarGuidedMissiles.Values)
            {
                missiles.Clear();
            }
            RadarGuidedMissiles.Clear();
            foreach (var threats in RwrThreatsByReceiver.Values)
            {
                threats.Clear();
            }
            RwrThreatsCalculatedReceivers.Clear();
        }

        private static void ClearSetValues<TKey>(Dictionary<TKey, HashSet<int>> map) where TKey : notnull
        {
            foreach (var values in map.Values)
            {
                values.Clear();
            }
        }
    }

    private StepQueryCache? _stepQueryCache;
    private Dictionary<int, Unit>? _stepUnitIndex;
    private readonly StepQueryCache _stepQueryCacheScratch = new();
    private readonly Dictionary<int, Unit> _stepUnitIndexScratch = [];
    private readonly Dictionary<int, Projectile> _projectilesByIdScratch = [];
    // 以下缓冲区只在主线程准备，然后由每个并行扫描工作项读取自己的索引槽位。
    // 不在工作线程修改 Unit、航迹字典或这些集合。
    private readonly List<(Unit Sensor, bool InitialScan)> _sensorScanCandidates = [];
    private SensorScanBuffer[] _sensorScanBuffers = [];
    private readonly List<Unit> _sensorScanEwEmitterScratch = [];
    private IReadOnlyList<Unit>? _sensorScanEwEmitters;
    private static readonly Comparison<RwrThreatContact> RwrThreatComparison = (left, right) =>
    {
        var stage = right.Stage.CompareTo(left.Stage);
        if (stage != 0)
        {
            return stage;
        }
        var hitChance = left.HitChanceFactor.CompareTo(right.HitChanceFactor);
        if (hitChance != 0)
        {
            return hitChance;
        }
        return (left.BearingDegrees ?? 361).CompareTo(right.BearingDegrees ?? 361);
    };

    /// <summary>最近一次传感器刷新中实际评估的传感器数量，供引擎界面显示运行状态。</summary>
    public int LastSensorScanCount { get; private set; }
    /// <summary>最近一次传感器刷新是否走并行只读评估路径。</summary>
    public bool LastSensorScanUsedParallel { get; private set; }

    public SimulationWorld(int? seed = null)
    {
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    private void BeginStepQueryCache()
    {
        var cache = _stepQueryCacheScratch;
        cache.Clear();
        var unitsById = _stepUnitIndexScratch;
        unitsById.Clear();
        foreach (var unit in Units)
        {
            if (unit.IsAlive)
            {
                unitsById[unit.Id] = unit;
            }
        }

        _stepUnitIndex = unitsById;
        _stepQueryCache = cache;
        foreach (var projectile in Projectiles)
        {
            if (projectile.IsAlive)
            {
                AddProjectileToStepQueryCache(cache, projectile);
            }
        }
    }

    private void EndStepQueryCache()
    {
        _stepQueryCache = null;
        _stepUnitIndex = null;
    }

    private static void IncrementUnitTargetCount(Dictionary<(Faction Faction, int TargetId), int> counts, (Faction Faction, int TargetId) key)
    {
        counts.TryGetValue(key, out var current);
        counts[key] = current + 1;
    }

    private static void IncrementProjectileTargetCount(Dictionary<(Faction Faction, int ProjectileId), int> counts, (Faction Faction, int ProjectileId) key)
    {
        counts.TryGetValue(key, out var current);
        counts[key] = current + 1;
    }

    private static void AddTargetAssignment(Dictionary<int, HashSet<int>> assignments, int sourceUnitId, int targetId)
    {
        if (sourceUnitId <= 0)
        {
            return;
        }

        if (!assignments.TryGetValue(sourceUnitId, out var targets))
        {
            targets = [];
            assignments[sourceUnitId] = targets;
        }
        targets.Add(targetId);
    }

    private static void AddFactionTarget(Dictionary<Faction, HashSet<int>> targetsByFaction, Faction faction, int targetId)
    {
        if (!targetsByFaction.TryGetValue(faction, out var targets))
        {
            targets = [];
            targetsByFaction[faction] = targets;
        }
        targets.Add(targetId);
    }

    private static void AddProjectileToStepQueryCache(StepQueryCache cache, Projectile projectile)
    {
        if (projectile.TargetUnitId is int unitTargetId)
        {
            IncrementUnitTargetCount(cache.PendingUnitMissiles, (projectile.Faction, unitTargetId));
            AddTargetAssignment(cache.UnitAssignmentsBySource, projectile.SourceUnitId, unitTargetId);
            AddFactionTarget(cache.UnitTargetsByFaction, projectile.Faction, unitTargetId);

            if (projectile.SourceUnitId > 0 && UsesRadarGuidance(projectile.Weapon))
            {
                var key = (projectile.SourceUnitId, unitTargetId);
                if (!cache.RadarGuidedMissiles.TryGetValue(key, out var missiles))
                {
                    missiles = [];
                    cache.RadarGuidedMissiles[key] = missiles;
                }
                missiles.Add(projectile);
            }
        }

        if (projectile.TargetProjectileId is int projectileTargetId)
        {
            IncrementProjectileTargetCount(cache.PendingInterceptors, (projectile.Faction, projectileTargetId));
            AddTargetAssignment(cache.ProjectileAssignmentsBySource, projectile.SourceUnitId, projectileTargetId);
            AddFactionTarget(cache.ProjectileTargetsByFaction, projectile.Faction, projectileTargetId);
        }
    }

    private void AddProjectileToActiveStepCache(Projectile projectile)
    {
        if (_stepQueryCache is { } cache)
        {
            AddProjectileToStepQueryCache(cache, projectile);
        }
    }

    private void InvalidateRwrThreatCacheForProjectile(Projectile projectile)
    {
        if (projectile.TargetUnitId is int receiverId && _stepQueryCache is { } cache)
        {
            // 新发射、命中、拦截或超时都会改变该机可接收的来袭制导告警；不能让
            // 同一切片内后续的规避/命中率读取到发射前或已失效的旧缓存。
            cache.RwrThreatsCalculatedReceivers.Remove(receiverId);
        }
    }

    public List<Unit> Units { get; } = [];
    public List<Projectile> Projectiles { get; } = [];
    public List<BallisticLaunchOrder> QueuedBallisticLaunches { get; } = [];
    public List<AirportLaunchOrder> AirportLaunchOrders { get; } = [];
    public List<TerrainZone> TerrainZones { get; } = [];
    public List<WeatherZone> WeatherZones { get; } = [];
    public TerrainProfile? ActiveTerrainProfile { get; private set; }
    public double MapWidthKm { get; private set; } = DefaultMapWidthKm;
    public double MapHeightKm { get; private set; } = DefaultMapHeightKm;
    public GameMode Mode { get; set; } = GameMode.Sandbox;
    public Faction PlayerFaction { get; set; } = Faction.Defender;
    public bool BattleStarted { get; private set; }
    public bool IsPaused { get; set; } = true;
    public string? Outcome { get; private set; }
    public double ElapsedSimulationSeconds { get; private set; }
    public event Action<string>? LogAdded;

    public Unit? GetUnit(int id)
    {
        if (_stepUnitIndex is not null && _stepUnitIndex.TryGetValue(id, out var indexed))
        {
            return indexed.IsAlive ? indexed : null;
        }

        foreach (var unit in Units)
        {
            if (unit.Id == id && unit.IsAlive)
            {
                return unit;
            }
        }

        return null;
    }

    public bool UsesFogOfWar => Mode == GameMode.FreeBattle && BattleStarted;

    public bool IsUnitVisibleToPlayer(Unit unit)
    {
        return !UsesFogOfWar || unit.Faction == PlayerFaction || GetFactionUnitContact(PlayerFaction, unit) is not null;
    }

    /// <summary>
    /// 返回指挥阵营当前能在地图上看到的单位信息。自由对抗的敌方航迹不会因为内部对象
    /// 仍保有真实型号而泄露名称、阵营或 NATO 功能图标。
    /// </summary>
    public RadarContact? GetPlayerUnitContact(Unit unit)
    {
        if (!unit.IsAlive)
        {
            return null;
        }

        return !UsesFogOfWar || unit.Faction == PlayerFaction
            ? CreateKnownUnitContact(unit)
            : GetFactionUnitContact(PlayerFaction, unit);
    }

    public bool IsProjectileVisibleToPlayer(Projectile projectile)
    {
        return GetPlayerProjectileContact(projectile) is not null;
    }

    public RadarContact? GetPlayerProjectileContact(Projectile projectile)
    {
        if (!projectile.IsAlive)
        {
            return null;
        }

        // 友军发射的武器属于己方已知状态；敌方在途武器即便处于沙盒，也必须由当前
        // 阵营的传感器先建轨才显示。这样“看见导弹/制导炸弹”与实际雷达探测一致。
        if (projectile.Faction == PlayerFaction)
        {
            return CreateKnownProjectileContact(projectile);
        }

        var detected = GetFactionProjectileContact(PlayerFaction, projectile);
        if (detected is not null)
        {
            return detected;
        }

        // 对准己方的弹道导弹会产生本地来袭告警，但告警本身不能反推出导弹型号或阵营。
        var target = projectile.TargetUnitId is int targetId ? GetUnit(targetId) : null;
        return target?.Faction == PlayerFaction && projectile.Weapon.Role == WeaponRole.Ballistic
            ? CreateWarningProjectileContact(projectile)
            : null;
    }

    public bool CanUseRadarConsole(Unit unit)
    {
        return unit.IsAlive && (unit.IsGroundUnit || unit.IsSurfaceShip || unit.Definition.Kind == UnitKind.Submarine)
            && (unit.Definition.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam or UnitKind.Spaag
                or UnitKind.Destroyer or UnitKind.Cruiser or UnitKind.AircraftCarrier or UnitKind.Submarine)
            && (unit.HasSonar || unit.Loadout.Any(mounted => mounted.Definition.Role is WeaponRole.SurfaceToAir or WeaponRole.Gun));
    }

    public IReadOnlyList<RadarContact> GetRadarContacts(Unit controller)
    {
        if (!controller.IsAlive)
        {
            return [];
        }

        var contacts = new List<RadarContact>();
        foreach (var target in Units.Where(unit => unit.IsAlive && unit.Faction != controller.Faction))
        {
            // 机载显示必须只使用本机建轨：此前读取阵营共享航迹，会把友军地面雷达
            // 建立的 360° 后方目标画进普通飞机的前向扇区。地面防空/雷达控制台则仍可
            // 显示网络化火控航迹，保留战术数据链的原有行为。
            if (controller.IsAirUnit)
            {
                if (!CanUnitDetect(controller, target))
                {
                    continue;
                }
                var ownTrack = _unitTracks[(controller.Faction, target.Id)];
                contacts.Add(CreateUnitContact(controller, target, ownTrack.Detection, false, ownTrack));
                continue;
            }

            var assessment = GetBestUnitDetection(controller.Faction, target);
            if (!assessment.Detected)
            {
                continue;
            }
            contacts.Add(CreateUnitContact(controller, target, assessment, assessment.Sensor?.Id != controller.Id, GetUsableUnitTrack(controller.Faction, target, assessment)));
        }

        // 雷达屏和战略地图共用同一批“已建轨”在途武器：巡航/反辐射/空地导弹与制导炸弹
        // 不能再只在弹道导弹模式下出现。未识别航迹仍不会泄露武器型号或敌我信息。
        foreach (var projectile in Projectiles.Where(projectile => projectile.IsAlive && projectile.Faction != controller.Faction))
        {
            if (controller.IsAirUnit)
            {
                if (!CanDetectProjectile(controller, projectile))
                {
                    continue;
                }
                var ownTrack = _projectileTracks[(controller.Faction, projectile.Id)];
                contacts.Add(CreateProjectileContact(controller, projectile, ownTrack.Detection, false, ownTrack));
                continue;
            }

            var assessment = GetBestProjectileDetection(controller.Faction, projectile);
            if (!assessment.Detected)
            {
                continue;
            }
            contacts.Add(CreateProjectileContact(controller, projectile, assessment, assessment.Sensor?.Id != controller.Id, GetUsableProjectileTrack(controller.Faction, projectile, assessment)));
        }

        return contacts.OrderBy(contact => contact.RangeKm).ToArray();
    }

    /// <summary>
    /// Returns the same scan geometry used by sensor-track refresh. The visual PPI smooths the
    /// rotation for readability, while contacts still come from the simulation's actual scan updates.
    /// </summary>
    public RadarScanPresentation GetRadarScanPresentation(Unit sensor)
    {
        var azimuth = ResolveRadarAzimuthDegrees(sensor);
        var rotation = ResolveRadarRotationPeriodSeconds(sensor);
        var beamWidth = ResolveRadarBeamWidthDegrees(sensor);
        var sweepStart = NormalizeBearing(sensor.HeadingDegrees - azimuth / 2);
        var phaseOffset = ((sensor.Id * 47) % 360) / 360.0;
        var phase = (ElapsedSimulationSeconds / Math.Max(.25, rotation) + phaseOffset) % 1.0;
        var beamBearing = NormalizeBearing(sweepStart + phase * azimuth);
        return new RadarScanPresentation(Math.Max(10, Math.Max(sensor.DetectionKm, Math.Max(sensor.ActiveSonarDetectionKm, sensor.PassiveSonarDetectionKm))), azimuth, beamWidth, rotation, beamBearing);
    }

    /// <summary>
    /// 提供某一方位的本机线束摘要，供雷达屏和测试读取。超视距短波台不把此摘要用于
    /// 发现判定，因为其传播模型不等同于常规直视/近地反射路径。
    /// </summary>
    public RadarRayBundlePresentation GetRadarRayBundlePresentation(Unit sensor, double targetX, double targetY, double targetAltitudeKm, bool targetAirborne)
    {
        if (!sensor.IsAlive || sensor.DetectionKm <= 0 || GetRadarProfile(sensor).IsOverTheHorizon)
        {
            return new RadarRayBundlePresentation(0, 0, 0, 0, 0, 0);
        }

        return EvaluateRadarRayBundle(sensor, targetX, targetY, targetAltitudeKm, targetAirborne, GetRadarProfile(sensor));
    }

    private RadarContact? GetFactionUnitContact(Faction faction, Unit target)
    {
        var assessment = GetBestUnitDetection(faction, target);
        return assessment.Detected && assessment.Sensor is not null
            ? CreateUnitContact(assessment.Sensor, target, assessment, false, GetUsableUnitTrack(faction, target, assessment))
            : null;
    }

    private RadarContact? GetFactionProjectileContact(Faction faction, Projectile projectile)
    {
        var assessment = GetBestProjectileDetection(faction, projectile);
        return assessment.Detected && assessment.Sensor is not null
            ? CreateProjectileContact(assessment.Sensor, projectile, assessment, false, GetUsableProjectileTrack(faction, projectile, assessment))
            : null;
    }

    private static RadarContact CreateKnownUnitContact(Unit target)
    {
        return new RadarContact(
            $"U:{target.Id}", target.Label, target.Faction, target.X, target.Y, target.AltitudeKm,
            0, 0, target.Id, null, false, RadarContactDetail.Identified,
            DescribeUnitClassification(target), RadarBand.None, false, false);
    }

    private RadarContact CreateUnitContact(Unit controller, Unit target, SensorDetection assessment, bool isNetworkTrack, UnitTrack? track)
    {
        var contactX = track?.X ?? target.X;
        var contactY = track?.Y ?? target.Y;
        var contactAltitude = track?.AltitudeKm ?? target.AltitudeKm;
        var dx = contactX - controller.X;
        var dy = contactY - controller.Y;
        var classification = DescribeUnitClassification(target);
        var label = assessment.Detail switch
        {
            RadarContactDetail.Identified => target.Label,
            RadarContactDetail.Classified => $"{classification}航迹 #{target.Id}",
            _ => $"未知{DescribeUnitTrackDomain(target)}航迹 #{target.Id}"
        };
        return new RadarContact(
            $"U:{target.Id}", label, assessment.Detail == RadarContactDetail.Identified ? target.Faction : null, contactX, contactY, contactAltitude,
            Math.Sqrt(dx * dx + dy * dy), NormalizeBearing(Math.Atan2(dy, dx) * 180 / Math.PI), target.Id, null, false,
            assessment.Detail, classification, assessment.Band, isNetworkTrack, assessment.IsPassiveRwr,
            track is null ? 0 : Math.Max(0, ElapsedSimulationSeconds - track.SeenSimulationSeconds), assessment.IsSonar);
    }

    private static RadarContact CreateKnownProjectileContact(Projectile projectile)
    {
        return new RadarContact(
            $"P:{projectile.Id}", $"{projectile.Weapon.Name} #{projectile.Id}", projectile.Faction, projectile.X, projectile.Y, projectile.AltitudeKm,
            0, 0, null, projectile.Id, projectile.Weapon.Role == WeaponRole.Ballistic,
            RadarContactDetail.Identified, DescribeProjectileClassification(projectile), RadarBand.None, false, false);
    }

    private static RadarContact CreateWarningProjectileContact(Projectile projectile)
    {
        return new RadarContact(
            $"P:{projectile.Id}", "来袭未知弹道航迹", null, projectile.X, projectile.Y, projectile.AltitudeKm,
            0, 0, null, projectile.Id, true,
            RadarContactDetail.Track, "未知弹道航迹", RadarBand.None, false, false);
    }

    private RadarContact CreateProjectileContact(Unit controller, Projectile projectile, SensorDetection assessment, bool isNetworkTrack, ProjectileTrack? track)
    {
        var contactX = track?.X ?? projectile.X;
        var contactY = track?.Y ?? projectile.Y;
        var contactAltitude = track?.AltitudeKm ?? projectile.AltitudeKm;
        var dx = contactX - controller.X;
        var dy = contactY - controller.Y;
        var classification = DescribeProjectileClassification(projectile);
        var label = assessment.Detail switch
        {
            RadarContactDetail.Identified => $"{projectile.Weapon.Name} #{projectile.Id}",
            RadarContactDetail.Classified => $"{classification} #{projectile.Id}",
            _ => $"未知在途武器航迹 #{projectile.Id}"
        };
        return new RadarContact(
            $"P:{projectile.Id}", label, assessment.Detail == RadarContactDetail.Identified ? projectile.Faction : null, contactX, contactY, contactAltitude,
            Math.Sqrt(dx * dx + dy * dy), NormalizeBearing(Math.Atan2(dy, dx) * 180 / Math.PI), null, projectile.Id, projectile.Weapon.Role == WeaponRole.Ballistic,
            assessment.Detail, classification, assessment.Band, isNetworkTrack, assessment.IsPassiveRwr,
            track is null ? 0 : Math.Max(0, ElapsedSimulationSeconds - track.SeenSimulationSeconds));
    }

    private static string DescribeUnitTrackDomain(Unit target) => target.Definition.Kind switch
    {
        UnitKind.Aircraft => "空中",
        UnitKind.Helicopter => "空中",
        UnitKind.Submarine => "水下",
        UnitKind.Destroyer or UnitKind.Cruiser or UnitKind.AircraftCarrier => "海上",
        _ => "地面"
    };

    private static string DescribeUnitClassification(Unit target) => target.Definition.Kind switch
    {
        UnitKind.Aircraft => "固定翼航空器",
        UnitKind.Helicopter => "旋翼航空器",
        UnitKind.Headquarters => "指挥设施",
        UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam => "地面防空阵地",
        UnitKind.Spaag => "防空炮兵阵地",
        UnitKind.Radar => "雷达/传感器节点",
        UnitKind.ElectronicWarfare => "电子战节点",
        UnitKind.Airport => "机场设施",
        UnitKind.Destroyer => "导弹驱逐舰",
        UnitKind.Cruiser => "导弹巡洋舰",
        UnitKind.AircraftCarrier => "航空母舰",
        UnitKind.Submarine => "潜艇",
        _ => "地面目标"
    };

    private static string DescribeProjectileClassification(Projectile projectile) => projectile.Weapon.Role switch
    {
        WeaponRole.Ballistic => "弹道导弹航迹",
        WeaponRole.AirToAir => "空空导弹航迹",
        WeaponRole.AirToGround => "空地导弹/制导炸弹航迹",
        WeaponRole.SurfaceToAir => "防空导弹航迹",
        WeaponRole.AntiShip => "反舰导弹航迹",
        WeaponRole.Torpedo => "鱼雷/反潜武器航迹",
        _ => "在途武器航迹"
    };

    private static double NormalizeBearing(double bearing) => (bearing % 360 + 360) % 360;

    private static double NormalizeSignedBearing(double bearing)
    {
        var normalized = NormalizeBearing(bearing);
        return normalized > 180 ? normalized - 360 : normalized;
    }

    private static RwrProfile DefaultRwrProfile(UnitKind kind) => kind switch
    {
        UnitKind.Helicopter => new RwrProfile(110, new[] { RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku }, RwrBearingResolution.FourDirections, 270, RwrEmitterRecognition.None),
        UnitKind.Aircraft => new RwrProfile(180, new[] { RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku }, RwrBearingResolution.TwelveDirections, 360, RwrEmitterRecognition.None),
        _ => new RwrProfile(100, new[] { RadarBand.S, RadarBand.C, RadarBand.X }, RwrBearingResolution.FourDirections, 270, RwrEmitterRecognition.None)
    };

    private static RwrProfile CreateRwrProfile(UnitDefinition definition)
    {
        if (!definition.HasRwr)
        {
            return new RwrProfile(0, Array.Empty<RadarBand>(), RwrBearingResolution.None, 0, RwrEmitterRecognition.None);
        }

        var fallback = DefaultRwrProfile(definition.Kind);
        var bands = definition.RwrDetectableBands?
            .Where(band => band != RadarBand.None)
            .Distinct()
            .ToArray();
        return new RwrProfile(
            definition.RwrDetectionKm > 0 ? definition.RwrDetectionKm : fallback.DetectionKm,
            bands is { Length: > 0 } ? bands : fallback.DetectableBands,
            definition.RwrBearingResolution != RwrBearingResolution.None ? definition.RwrBearingResolution : fallback.BearingResolution,
            definition.RwrCoverageDegrees > 0 ? Math.Clamp(definition.RwrCoverageDegrees, 1, 360) : fallback.CoverageDegrees,
            definition.RwrEmitterRecognition);
    }

    /// <summary>
    /// 为运行时编辑或旧版存档补齐 RWR 轮廓。关闭 RWR 时会清空其告警状态，
    /// 不会因一个旧的 HasRwr 布尔值而获得无条件减命中率。
    /// </summary>
    public static void EnsureRwrProfile(Unit unit)
    {
        if (!unit.HasRwr)
        {
            unit.RwrDetectionKm = 0;
            unit.RwrDetectableBands = Array.Empty<RadarBand>();
            unit.RwrBearingResolution = RwrBearingResolution.None;
            unit.RwrCoverageDegrees = 0;
            unit.RwrEmitterRecognition = RwrEmitterRecognition.None;
            unit.RadarLockTargetId = null;
            unit.RadarLockSeconds = 0;
            return;
        }

        var configured = CreateRwrProfile(unit.Definition);
        var fallback = configured.BearingResolution == RwrBearingResolution.None
            ? DefaultRwrProfile(unit.Definition.Kind)
            : configured;
        unit.RwrDetectionKm = unit.RwrDetectionKm > 0 ? unit.RwrDetectionKm : fallback.DetectionKm;
        unit.RwrDetectableBands = unit.RwrDetectableBands.Where(band => band != RadarBand.None).Distinct().ToArray() is { Length: > 0 } bands
            ? bands
            : fallback.DetectableBands.ToArray();
        unit.RwrBearingResolution = unit.RwrBearingResolution != RwrBearingResolution.None
            ? unit.RwrBearingResolution
            : fallback.BearingResolution;
        unit.RwrCoverageDegrees = unit.RwrCoverageDegrees > 0
            ? Math.Clamp(unit.RwrCoverageDegrees, 1, 360)
            : fallback.CoverageDegrees;
        // 动态状态中的辨识等级是可保存的；尚未设置时采用目录中的公开能力层级。
        if (unit.RwrEmitterRecognition == RwrEmitterRecognition.None && configured.EmitterRecognition != RwrEmitterRecognition.None)
        {
            unit.RwrEmitterRecognition = configured.EmitterRecognition;
        }
    }

    public void SetBattlefieldSize(double widthKm, double heightKm)
    {
        MapWidthKm = Math.Clamp(widthKm, MinimumMapWidthKm, MaximumMapWidthKm);
        MapHeightKm = Math.Clamp(heightKm, MinimumMapHeightKm, MaximumMapHeightKm);
        foreach (var unit in Units)
        {
            unit.X = Math.Clamp(unit.X, 0, MapWidthKm);
            unit.Y = Math.Clamp(unit.Y, 0, MapHeightKm);
        }
        foreach (var projectile in Projectiles)
        {
            projectile.X = Math.Clamp(projectile.X, 0, MapWidthKm);
            projectile.Y = Math.Clamp(projectile.Y, 0, MapHeightKm);
            projectile.StartX = Math.Clamp(projectile.StartX, 0, MapWidthKm);
            projectile.StartY = Math.Clamp(projectile.StartY, 0, MapHeightKm);
            for (var index = 0; index < projectile.Trail.Count; index++)
            {
                var point = projectile.Trail[index];
                projectile.Trail[index] = new PointF(
                    (float)Math.Clamp(point.X, 0, MapWidthKm),
                    (float)Math.Clamp(point.Y, 0, MapHeightKm));
            }

            var unitTarget = projectile.TargetUnitId is int unitId ? GetUnit(unitId) : null;
            var incomingTarget = projectile.TargetProjectileId is int projectileId
                ? Projectiles.FirstOrDefault(candidate => candidate.Id == projectileId && candidate.IsAlive)
                : null;
            if (unitTarget is not null)
            {
                projectile.InitialDistanceKm = Math.Max(1, Distance(projectile.StartX, projectile.StartY, unitTarget.X, unitTarget.Y));
                projectile.Progress = Math.Clamp(projectile.Progress, 0, 1);
            }
            else if (incomingTarget is not null)
            {
                projectile.InitialDistanceKm = Math.Max(1, Distance(projectile.StartX, projectile.StartY, incomingTarget.X, incomingTarget.Y));
                projectile.Progress = Math.Clamp(projectile.Progress, 0, 1);
            }
        }
        foreach (var order in QueuedBallisticLaunches)
        {
            order.LaunchX = Math.Clamp(order.LaunchX, 0, MapWidthKm);
            order.LaunchY = Math.Clamp(order.LaunchY, 0, MapHeightKm);
        }
        for (var index = 0; index < TerrainZones.Count; index++)
        {
            var zone = TerrainZones[index];
            TerrainZones[index] = zone with
            {
                X = Math.Clamp(zone.X, 0, MapWidthKm),
                Y = Math.Clamp(zone.Y, 0, MapHeightKm),
                RadiusKm = Math.Clamp(zone.RadiusKm, 5, Math.Max(MapWidthKm, MapHeightKm))
            };
        }
        for (var index = 0; index < WeatherZones.Count; index++)
        {
            var zone = WeatherZones[index];
            WeatherZones[index] = zone with
            {
                X = Math.Clamp(zone.X, 0, MapWidthKm),
                Y = Math.Clamp(zone.Y, 0, MapHeightKm),
                RadiusKm = Math.Clamp(zone.RadiusKm, 5, Math.Max(MapWidthKm, MapHeightKm))
            };
        }
        InvalidateSensorTracks();
        Log($"战场尺寸已设为 {MapWidthKm:0} × {MapHeightKm:0} km。" );
    }

    public bool CanEditEnvironment => Mode != GameMode.FreeBattle || !BattleStarted;

    public bool AddTerrainZone(TerrainSurface surface, double x, double y, double radiusKm, double elevationKm, double forestDensity, out string reason)
    {
        if (!CanEditEnvironment)
        {
            reason = "自由对抗已经开战，不能再改变地形或天气。";
            return false;
        }

        var normalizedRadius = Math.Clamp(radiusKm, 5, Math.Max(MapWidthKm, MapHeightKm));
        var normalizedElevation = surface == TerrainSurface.Water
            ? 0
            : Math.Clamp(elevationKm, 0, 3.5);
        var normalizedForest = surface == TerrainSurface.Forest
            ? Math.Clamp(forestDensity <= 0 ? .75 : forestDensity, .05, 1)
            : 0;
        var label = surface switch
        {
            TerrainSurface.Forest => "树林",
            TerrainSurface.Water => "水面",
            TerrainSurface.Highland => "高地",
            _ => "开阔地"
        };
        TerrainZones.Add(new TerrainZone(
            _nextTerrainZoneId++,
            $"{label} #{_nextTerrainZoneId - 1}",
            surface,
            Math.Clamp(x, 0, MapWidthKm),
            Math.Clamp(y, 0, MapHeightKm),
            normalizedRadius,
            normalizedElevation,
            normalizedForest));
        InvalidateSensorTracks();
        RefreshSensorTracks(force: Units.Count <= 24);
        Log($"地形已布设：{label}，半径 {normalizedRadius:0} km，高程 {normalizedElevation:0.00} km。" );
        reason = string.Empty;
        return true;
    }

    public bool AddWeatherZone(WeatherType type, double x, double y, double radiusKm, double intensity, out string reason)
    {
        if (!CanEditEnvironment)
        {
            reason = "自由对抗已经开战，不能再改变地形或天气。";
            return false;
        }
        if (type == WeatherType.Clear)
        {
            reason = "晴朗不是可布设的局部天气；可使用清空环境。";
            return false;
        }

        var normalizedRadius = Math.Clamp(radiusKm, 5, Math.Max(MapWidthKm, MapHeightKm));
        var normalizedIntensity = Math.Clamp(intensity, .1, 1);
        var label = DescribeWeather(type);
        WeatherZones.Add(new WeatherZone(
            _nextWeatherZoneId++,
            $"{label} #{_nextWeatherZoneId - 1}",
            type,
            Math.Clamp(x, 0, MapWidthKm),
            Math.Clamp(y, 0, MapHeightKm),
            normalizedRadius,
            normalizedIntensity));
        InvalidateSensorTracks();
        RefreshSensorTracks(force: Units.Count <= 24);
        Log($"局部天气已布设：{label}，强度 {normalizedIntensity:P0}，半径 {normalizedRadius:0} km。" );
        reason = string.Empty;
        return true;
    }

    public bool ClearEnvironment(out string reason)
    {
        if (!CanEditEnvironment)
        {
            reason = "自由对抗已经开战，不能再改变地形或天气。";
            return false;
        }

        TerrainZones.Clear();
        WeatherZones.Clear();
        ActiveTerrainProfile = null;
        _nextTerrainZoneId = 1;
        _nextWeatherZoneId = 1;
        InvalidateSensorTracks();
        RefreshSensorTracks(force: Units.Count <= 24);
        Log("地形与局部天气已清空。" );
        reason = string.Empty;
        return true;
    }

    public bool ApplyBattlefieldPreset(BattlefieldPreset preset, out string reason)
    {
        if (!CanEditEnvironment)
        {
            reason = "自由对抗已经开战，不能应用战场预设。";
            return false;
        }
        if (preset is null)
        {
            reason = "战场预设无效。";
            return false;
        }

        TerrainProfile? terrainProfile = null;
        if (!string.IsNullOrWhiteSpace(preset.TerrainProfileId) && !TerrainProfiles.TryGet(preset.TerrainProfileId, out terrainProfile))
        {
            reason = "战场预设引用的离线高程数据不可用。";
            return false;
        }

        // 预设不会删除已部署单位；尺寸变化时单位坐标由 SetBattlefieldSize 安全钳制。
        TerrainZones.Clear();
        WeatherZones.Clear();
        ActiveTerrainProfile = terrainProfile;
        _nextTerrainZoneId = 1;
        _nextWeatherZoneId = 1;
        SetBattlefieldSize(preset.WidthKm, preset.HeightKm);
        foreach (var template in preset.Terrain)
        {
            TerrainZones.Add(new TerrainZone(
                _nextTerrainZoneId++,
                template.Label,
                template.Surface,
                Math.Clamp(template.XRatio, 0, 1) * MapWidthKm,
                Math.Clamp(template.YRatio, 0, 1) * MapHeightKm,
                Math.Clamp(template.RadiusRatio, .01, 1) * Math.Min(MapWidthKm, MapHeightKm),
                Math.Clamp(template.ElevationKm, 0, 3.5),
                Math.Clamp(template.ForestDensity, 0, 1)));
        }
        foreach (var template in preset.Weather)
        {
            WeatherZones.Add(new WeatherZone(
                _nextWeatherZoneId++,
                template.Label,
                template.Type,
                Math.Clamp(template.XRatio, 0, 1) * MapWidthKm,
                Math.Clamp(template.YRatio, 0, 1) * MapHeightKm,
                Math.Clamp(template.RadiusRatio, .01, 1) * Math.Min(MapWidthKm, MapHeightKm),
                Math.Clamp(template.Intensity, .1, 1)));
        }
        InvalidateSensorTracks();
        RefreshSensorTracks(force: Units.Count <= 24);
        Log($"已应用战场预设：{preset.Name}（{preset.Notes}）。" );
        reason = string.Empty;
        return true;
    }

    public TerrainSample GetTerrainAt(double x, double y)
    {
        var baseTerrain = ActiveTerrainProfile?.SampleNormalized(
            MapWidthKm <= 0 ? 0 : x / MapWidthKm,
            MapHeightKm <= 0 ? 0 : y / MapHeightKm) ?? new TerrainSample(TerrainSurface.Plain, 0, 0, 0);
        var elevation = baseTerrain.ElevationKm;
        var forest = 0d;
        var water = baseTerrain.WaterCoverage;
        foreach (var zone in TerrainZones)
        {
            var distance = Distance(x, y, zone.X, zone.Y);
            if (distance > zone.RadiusKm)
            {
                continue;
            }
            var influence = SmoothZoneInfluence(distance / Math.Max(1, zone.RadiusKm));
            elevation = Math.Max(elevation, zone.ElevationKm * influence);
            if (zone.Surface == TerrainSurface.Forest)
            {
                forest = Math.Max(forest, zone.ForestDensity * influence);
            }
            if (zone.Surface == TerrainSurface.Water)
            {
                water = Math.Max(water, influence);
            }
        }
        var surface = water >= .45
            ? TerrainSurface.Water
            : forest >= .12
                ? TerrainSurface.Forest
                : elevation >= .05
                    ? TerrainSurface.Highland
                    : TerrainSurface.Plain;
        return new TerrainSample(surface, elevation, forest, water);
    }

    public WeatherCondition GetWeatherAt(double x, double y)
    {
        WeatherZone? dominant = null;
        var strength = 0d;
        foreach (var zone in WeatherZones)
        {
            var distance = Distance(x, y, zone.X, zone.Y);
            if (distance > zone.RadiusKm)
            {
                continue;
            }
            var candidate = zone.Intensity * SmoothZoneInfluence(distance / Math.Max(1, zone.RadiusKm));
            if (candidate > strength)
            {
                strength = candidate;
                dominant = zone;
            }
        }
        return dominant is null
            ? WeatherCondition.Clear
            : new WeatherCondition(dominant.Type, strength, dominant.Label);
    }

    public bool CanDeploy(UnitDefinition definition, Faction faction, out string reason)
    {
        if (Mode == GameMode.FreeBattle && BattleStarted)
        {
            reason = "自由对抗已经开战，不能再部署或修改单位。";
            return false;
        }

        if (faction == Faction.Attacker && definition.Kind == UnitKind.Headquarters)
        {
            reason = "进攻方没有大本营；它以所有进攻单位被摧毁作为失败条件。";
            return false;
        }

        if (definition.Kind == UnitKind.MrbmLauncher)
        {
            reason = "弹道导弹已改为直接部署并指定目标，不再以发射车单位放置。";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    public Unit? Deploy(UnitDefinition definition, Faction faction, double x, double y, out string reason)
    {
        if (!CanDeploy(definition, faction, out reason))
        {
            return null;
        }

        if (IsNavalDefinition(definition) && !IsNavigableWater(x, y))
        {
            reason = "舰艇和潜艇只能部署在水面区域；请先选择海峡/海岸地图或放置水面地形。";
            return null;
        }

        var unit = CreateUnitInstance(definition, faction, x, y, definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter
            ? GetNearestFriendlyAirport(faction, x, y)?.Id
            : null);
        Units.Add(unit);
        // 小规模部署阶段可立即给指挥界面初始航迹；大规模沙盒不在每放一个单位时
        // 全量重扫，避免无单位数量上限时出现 O(n²) 部署卡顿。开战后会按扫描周期分批建轨。
        RefreshSensorTracks(force: Units.Count <= 24);
        Log($"部署：{unit}。" );
        reason = string.Empty;
        return unit;
    }

    private Unit CreateUnitInstance(UnitDefinition definition, Faction faction, double x, double y, int? homeAirportId)
    {
        var defaultCountermeasureCount = definition.DefaultCountermeasureCount > 0
            ? definition.DefaultCountermeasureCount
            : definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter ? 24 : 0;
        var rwrProfile = CreateRwrProfile(definition);
        var unit = new Unit
        {
            Id = _nextUnitId++,
            Definition = definition,
            Faction = faction,
            X = Math.Clamp(x, 0, MapWidthKm),
            Y = Math.Clamp(y, 0, MapHeightKm),
            AltitudeKm = definition.DefaultAltitudeKm,
            HeadingDegrees = faction == Faction.Defender ? 0 : 180,
            HitPoints = definition.HitPoints,
            MaxHitPoints = definition.HitPoints,
            MaxSpeedKph = definition.MaxSpeedKph,
            DetectionKm = definition.DetectionKm,
            SignatureScale = definition.SignatureScale,
            HasRwr = definition.HasRwr,
            HasEcm = definition.HasEcm,
            RwrDetectionKm = rwrProfile.DetectionKm,
            RwrDetectableBands = rwrProfile.DetectableBands.ToArray(),
            RwrBearingResolution = rwrProfile.BearingResolution,
            RwrCoverageDegrees = rwrProfile.CoverageDegrees,
            RwrEmitterRecognition = rwrProfile.EmitterRecognition,
            AutoEngagementChannels = Math.Max(1, definition.AutoEngagementChannels),
            AutoMissilesPerTarget = Math.Clamp(definition.AutoMissilesPerTarget, 1, 2),
            RadarTrackChannels = Math.Max(0, definition.RadarTrackChannels),
            InitialCountermeasureCount = Math.Max(0, defaultCountermeasureCount),
            CountermeasureCount = Math.Max(0, defaultCountermeasureCount),
            ElectronicWarfareRadiusKm = Math.Max(0, definition.ElectronicWarfareRadiusKm),
            ElectronicWarfareEffect = Math.Clamp(definition.ElectronicWarfareEffect, 0, .65),
            HullNumber = ResolveHullNumber(definition, faction),
            SonarMode = definition.SonarMode,
            ActiveSonarDetectionKm = Math.Max(0, definition.ActiveSonarDetectionKm),
            PassiveSonarDetectionKm = Math.Max(0, definition.PassiveSonarDetectionKm),
            SonarSignatureScale = Math.Clamp(definition.SonarSignatureScale, .15, 3.0),
            IsSubmerged = definition.Kind == UnitKind.Submarine,
            SubmergedDepthKm = definition.Kind == UnitKind.Submarine ? Math.Clamp(definition.SubmergedDepthKm > 0 ? definition.SubmergedDepthKm : .08, .01, .50) : 0,
            HomeAirportId = homeAirportId
        };

        SetLoadout(unit, definition.DefaultLoadout);
        return unit;
    }

    private static bool IsNavalDefinition(UnitDefinition definition)
        => definition.Kind is UnitKind.Destroyer or UnitKind.Cruiser or UnitKind.AircraftCarrier or UnitKind.Submarine;

    private bool IsNavigableWater(double x, double y)
        => GetTerrainAt(Math.Clamp(x, 0, MapWidthKm), Math.Clamp(y, 0, MapHeightKm)).WaterCoverage >= .45;

    private string ResolveHullNumber(UnitDefinition definition, Faction faction)
    {
        if (!IsNavalDefinition(definition) || string.IsNullOrWhiteSpace(definition.HullNumberPrefix))
        {
            return string.Empty;
        }

        var prefix = definition.HullNumberPrefix.Trim();
        var next = Math.Max(1, definition.HullNumberStart);
        foreach (var unit in Units)
        {
            if (unit.Faction != faction || !string.Equals(unit.Definition.Id, definition.Id, StringComparison.OrdinalIgnoreCase)
                || !unit.HullNumber.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            var suffix = unit.HullNumber[prefix.Length..];
            if (int.TryParse(suffix, out var number))
            {
                next = Math.Max(next, number + 1);
            }
        }
        return prefix + next;
    }

    /// <summary>
    /// 为机场添加一条无限制、可重复的出动计划。首架在下一个间隔到达时起飞；计划可在
    /// 自由对抗部署阶段或沙盒配置，开战后持续由模拟核心执行而非 UI 计时器执行。
    /// </summary>
    public bool AddAirportLaunchOrder(Unit airport, UnitDefinition aircraftDefinition, double intervalSeconds, out AirportLaunchOrder? order, out string reason)
    {
        order = null;
        if (airport is null || !airport.IsAlive || airport.Definition.Kind != UnitKind.Airport)
        {
            reason = "请选择仍在运行的己方机场。";
            return false;
        }
        if (aircraftDefinition is null || aircraftDefinition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
        {
            reason = "机场起飞列表只支持固定翼飞机和直升机。";
            return false;
        }
        if (Mode == GameMode.FreeBattle && BattleStarted)
        {
            reason = "自由对抗开战后不能修改机场起飞计划。";
            return false;
        }

        var interval = Math.Clamp(intervalSeconds, 5, 24 * 60 * 60);
        order = new AirportLaunchOrder
        {
            Id = _nextAirportLaunchOrderId++,
            AirportUnitId = airport.Id,
            AircraftDefinition = aircraftDefinition,
            IntervalSeconds = interval,
            NextLaunchSimulationSeconds = ElapsedSimulationSeconds + interval,
            Enabled = true
        };
        AirportLaunchOrders.Add(order);
        Log($"机场计划：{airport.Label} 将每 {interval:0} 秒无限制起飞 {aircraftDefinition.Name}。" );
        reason = string.Empty;
        return true;
    }

    public bool RemoveAirportLaunchOrder(int orderId, out string reason)
    {
        var order = AirportLaunchOrders.FirstOrDefault(candidate => candidate.Id == orderId);
        if (order is null)
        {
            reason = "找不到机场起飞计划。";
            return false;
        }
        if (Mode == GameMode.FreeBattle && BattleStarted)
        {
            reason = "自由对抗开战后不能修改机场起飞计划。";
            return false;
        }

        AirportLaunchOrders.Remove(order);
        Log($"已移除机场计划：{order.Label}。" );
        reason = string.Empty;
        return true;
    }

    public bool SetAirportLaunchOrderEnabled(int orderId, bool enabled, out string reason)
    {
        var order = AirportLaunchOrders.FirstOrDefault(candidate => candidate.Id == orderId);
        if (order is null)
        {
            reason = "找不到机场起飞计划。";
            return false;
        }
        if (Mode == GameMode.FreeBattle && BattleStarted)
        {
            reason = "自由对抗开战后不能修改机场起飞计划。";
            return false;
        }

        order.Enabled = enabled;
        if (enabled)
        {
            order.NextLaunchSimulationSeconds = Math.Max(order.NextLaunchSimulationSeconds, ElapsedSimulationSeconds + Math.Min(order.IntervalSeconds, 5));
        }
        Log($"机场计划：{order.Label} 已{(enabled ? "启用" : "暂停")}。" );
        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// 挂载修改必须在提交前全部通过校验；失败时保留原挂载，避免一次错误编辑把飞机变成空载。
    /// 飞机/直升机的非机炮武器数量受到公开挂点数的游戏化限制，其他单位只允许其目录定义的武器。
    /// </summary>
    public bool TrySetLoadout(Unit unit, IEnumerable<LoadoutEntry> entries, out string reason)
        => TrySetLoadoutInternal(unit, entries, allowSandboxExperimental: false, out reason);

    /// <summary>
    /// 沙盒专用的实验挂载。它保留“弹道导弹必须走目标指定部署流程”的边界，但允许飞机或
    /// 直升机临时测试资料库中的其他非弹道武器，并不受真实兼容性/挂点数约束。自由对抗
    /// 永远不能调用此路径，以免实验载荷进入有胜负规则的部署阶段。
    /// </summary>
    public bool TrySetSandboxExperimentalLoadout(Unit unit, IEnumerable<LoadoutEntry> entries, out string reason)
    {
        if (Mode != GameMode.Sandbox)
        {
            reason = "实验挂载仅允许在沙盒模式使用。";
            return false;
        }

        if (unit is null || !unit.IsAirUnit)
        {
            reason = "实验挂载只适用于固定翼飞机和直升机。";
            return false;
        }

        return TrySetLoadoutInternal(unit, entries, allowSandboxExperimental: true, out reason);
    }

    private static bool IsExperimentalLoadoutWeaponAllowed(WeaponDefinition weapon)
        => weapon.Role != WeaponRole.Ballistic;

    private bool TrySetLoadoutInternal(Unit unit, IEnumerable<LoadoutEntry> entries, bool allowSandboxExperimental, out string reason)
    {
        if (unit is null)
        {
            reason = "没有可修改挂载的单位。";
            return false;
        }

        var rawEntries = entries?.ToArray() ?? [];
        if (rawEntries.Any(entry => string.IsNullOrWhiteSpace(entry.WeaponId) || entry.Count < 0))
        {
            reason = "挂载包含空武器编号或负数量。";
            return false;
        }

        var normalized = rawEntries
            .Where(entry => entry.Count > 0)
            .GroupBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase)
            .Select(group => new LoadoutEntry(group.Key, checked(group.Sum(entry => entry.Count))))
            .ToArray();

        foreach (var entry in normalized)
        {
            if (!DataCatalog.TryGetWeapon(entry.WeaponId, out var weapon))
            {
                reason = $"资料库中不存在武器：{entry.WeaponId}。";
                return false;
            }

            if (allowSandboxExperimental && !IsExperimentalLoadoutWeaponAllowed(weapon))
            {
                reason = "弹道导弹必须通过地图上的发射点与目标指定流程部署，不能作为飞机实验挂载。";
                return false;
            }

            if (!allowSandboxExperimental && !unit.Definition.CompatibleWeaponIds.Contains(weapon.Id, StringComparer.OrdinalIgnoreCase))
            {
                reason = $"{unit.Definition.Name} 不兼容 {weapon.Name}。";
                return false;
            }
        }

        if (unit.IsAirUnit && !allowSandboxExperimental)
        {
            var stores = normalized
                .Where(entry => DataCatalog.GetWeapon(entry.WeaponId).Role != WeaponRole.Gun)
                .Sum(entry => (long)entry.Count);
            if (stores > unit.Definition.Hardpoints)
            {
                reason = $"{unit.Definition.Name} 最多可挂载 {unit.Definition.Hardpoints} 个非机炮武器位，当前请求 {stores} 个。";
                return false;
            }
        }

        unit.Loadout.Clear();
        unit.EmptySinceSimulationSeconds = null;
        foreach (var entry in normalized)
        {
            unit.Loadout.Add(new MountedWeapon(DataCatalog.GetWeapon(entry.WeaponId), entry.Count));
        }

        reason = string.Empty;
        return true;
    }

    public void SetLoadout(Unit unit, IEnumerable<LoadoutEntry> entries)
    {
        if (!TrySetLoadout(unit, entries, out var reason))
        {
            throw new ArgumentException(reason, nameof(entries));
        }
    }

    public bool QueueBallisticLaunch(WeaponDefinition weapon, Faction faction, double launchX, double launchY, Unit target, out string reason)
    {
        if (Mode == GameMode.FreeBattle && BattleStarted)
        {
            reason = "自由对抗已经开战，不能再部署弹道导弹。";
            return false;
        }

        if (weapon.Role != WeaponRole.Ballistic)
        {
            reason = "只能部署弹道导弹。";
            return false;
        }

        if (!target.IsAlive || target.Faction == faction || !target.IsGroundUnit)
        {
            reason = "弹道导弹必须指定一个仍存活的敌方地面目标。";
            return false;
        }

        var order = new BallisticLaunchOrder
        {
            Id = _nextBallisticLaunchId++,
            Weapon = weapon,
            Faction = faction,
            LaunchX = Math.Clamp(launchX, 0, MapWidthKm),
            LaunchY = Math.Clamp(launchY, 0, MapHeightKm),
            TargetUnitId = target.Id
        };
        QueuedBallisticLaunches.Add(order);
        Log($"预置弹道导弹：{weapon.Name} 已指定 {target.Label}；开战时直接发射。" );
        reason = string.Empty;
        return true;
    }

    public bool CancelQueuedBallisticLaunch(int orderId, out string reason)
    {
        var order = QueuedBallisticLaunches.FirstOrDefault(candidate => candidate.Id == orderId);
        if (order is null)
        {
            reason = "找不到该预置弹道导弹。";
            return false;
        }

        QueuedBallisticLaunches.Remove(order);
        Log($"已取消预置弹道导弹：{order.Weapon.Name}。" );
        reason = string.Empty;
        return true;
    }

    private void LaunchQueuedBallisticMissiles()
    {
        foreach (var order in QueuedBallisticLaunches.ToArray())
        {
            var target = GetUnit(order.TargetUnitId);
            if (target is null || target.Faction == order.Faction || !target.IsGroundUnit)
            {
                Log($"取消发射：{order.Weapon.Name} 的指定目标已无效。" );
                QueuedBallisticLaunches.Remove(order);
                continue;
            }

            var distance = Distance(order.LaunchX, order.LaunchY, target.X, target.Y);
            var projectile = new Projectile
            {
                Id = _nextProjectileId++,
                Weapon = order.Weapon,
                Faction = order.Faction,
                SourceUnitId = 0,
                SourceLabel = "预置弹道导弹",
                TargetUnitId = target.Id,
                X = order.LaunchX,
                Y = order.LaunchY,
                StartX = order.LaunchX,
                StartY = order.LaunchY,
                StartAltitudeKm = 0,
                AltitudeKm = 0,
                InitialDistanceKm = Math.Max(1, distance)
            };
            projectile.LastGuidedTargetX = target.X;
            projectile.LastGuidedTargetY = target.Y;
            projectile.LastGuidedTargetAltitudeKm = target.AltitudeKm;
            projectile.CurrentSpeedKmPerSecond = ResolveInitialProjectileSpeed(projectile.Weapon);
            projectile.Trail.Add(new PointF((float)projectile.X, (float)projectile.Y));
            Projectiles.Add(projectile);
            QueuedBallisticLaunches.Remove(order);
            Log($"弹道发射：{order.Weapon.Name} → {target.Label}。" );
        }
    }

    public bool RemoveUnit(Unit unit, out string reason)
    {
        if (Mode == GameMode.FreeBattle && BattleStarted)
        {
            reason = "自由对抗开始后只能下达指令，不能删除单位。";
            return false;
        }

        if (!Units.Remove(unit))
        {
            reason = "该单位已经不存在。";
            return false;
        }

        unit.IsAlive = false;
        AirportLaunchOrders.RemoveAll(order => order.AirportUnitId == unit.Id);
        InvalidateSensorTracks();
        Log($"已移除：{unit.Label}。" );
        reason = string.Empty;
        return true;
    }

    public void Clear()
    {
        Units.Clear();
        Projectiles.Clear();
        QueuedBallisticLaunches.Clear();
        AirportLaunchOrders.Clear();
        TerrainZones.Clear();
        WeatherZones.Clear();
        ActiveTerrainProfile = null;
        _unitTracks.Clear();
        _projectileTracks.Clear();
        _nextUnitId = 1;
        _nextProjectileId = 1;
        _nextBallisticLaunchId = 1;
        _nextAirportLaunchOrderId = 1;
        _nextTerrainZoneId = 1;
        _nextWeatherZoneId = 1;
        _nextNormalSensorScanStartIndex = 0;
        _sensorScanCandidates.Clear();
        _sensorScanEwEmitterScratch.Clear();
        _sensorScanEwEmitters = null;
        _aliveUnitIdsScratch.Clear();
        _aliveProjectileIdsScratch.Clear();
        _staleUnitTrackKeys.Clear();
        _staleProjectileTrackKeys.Clear();
        _projectilesByIdScratch.Clear();
        LastSensorScanCount = 0;
        LastSensorScanUsedParallel = false;
        BattleStarted = false;
        IsPaused = true;
        Outcome = null;
        ElapsedSimulationSeconds = 0;
        Log("战场已清空。" );
    }

    public bool StartFreeBattle(out string reason)
    {
        if (Mode != GameMode.FreeBattle)
        {
            reason = "当前是沙盒模式，不需要锁定部署。";
            return false;
        }

        if (BattleStarted)
        {
            reason = "对抗已经开始。";
            return false;
        }

        if (!Units.Any(unit => unit.IsAlive && unit.Faction == Faction.Defender && unit.Definition.Kind == UnitKind.Headquarters))
        {
            reason = "自由对抗需要至少一个防守方大本营。";
            return false;
        }

        if (!Units.Any(unit => unit.IsAlive && unit.Faction == Faction.Attacker) && !QueuedBallisticLaunches.Any(order => order.Faction == Faction.Attacker))
        {
            reason = "自由对抗需要至少一个进攻方单位或预置弹道导弹。";
            return false;
        }

        BattleStarted = true;
        Outcome = null;
        IsPaused = false;
        LaunchQueuedBallisticMissiles();
        Log($"自由对抗开始：{(PlayerFaction == Faction.Defender ? "蓝方防守" : "红方进攻")}为指挥阵营，部署已锁定；地图仅显示己方与已探测航迹。" );
        reason = string.Empty;
        return true;
    }

    public bool SetManualTarget(Unit source, Unit target, out string reason)
    {
        if (source.Faction == target.Faction)
        {
            reason = "只能指定敌方目标。";
            return false;
        }

        if (!source.IsAlive || !target.IsAlive)
        {
            reason = "发射单位或目标已经不存在。";
            return false;
        }

        source.ManualTargetId = target.Id;
        RegisterRadarLock(source, target);
        Log($"手动命令：{source.Label} 锁定 {target.Label}。" );
        reason = string.Empty;
        return true;
    }

    private void RegisterRadarLock(Unit source, Unit target, WeaponDefinition? weapon = null)
    {
        if (!source.IsAlive || !target.IsAlive || source.DetectionKm <= 0)
        {
            return;
        }

        var hasRadarGuidedWeapon = weapon is not null
            ? UsesRadarGuidance(weapon)
            : source.Loadout.Any(mounted => mounted.RemainingCount > 0 && UsesRadarGuidance(mounted.Definition));
        if (!hasRadarGuidedWeapon)
        {
            return;
        }

        var distance = Distance(source.X, source.Y, target.X, target.Y);
        var travelSeconds = weapon is null
            ? 10
            : distance / Math.Max(.5, weapon.SpeedKmPerSecond);
        source.RadarLockTargetId = target.Id;
        // 半主动雷达弹在全程都需要照射；不能沿用早期 30 秒的短锁定计时，
        // 否则中远程 Fox-1 会在仍然可见时凭空失去照射。这里不是秘密雷达数据，
        // 而是按本局计算出的飞行时间保留一个有限的战术照射窗口。
        source.RadarLockSeconds = Math.Max(source.RadarLockSeconds, Math.Clamp(travelSeconds + 12, 8, 180));
    }

    public void SetAutomatic(Unit unit, bool automatic)
    {
        unit.AutoControl = automatic;
        if (automatic)
        {
            unit.ManualTargetId = null;
            unit.RadarLockTargetId = null;
            unit.RadarLockSeconds = 0;
            Log($"{unit.Label} 已切换为自动控制。" );
        }
        else
        {
            Log($"{unit.Label} 已切换为手动控制；请右键敌方单位下达目标命令。" );
        }
    }

    public bool CommandFire(Unit source, Unit target, out string reason)
    {
        if (!source.IsAlive || !target.IsAlive || source.Faction == target.Faction)
        {
            reason = "发射单位或敌方目标无效。";
            return false;
        }

        if (source.IsAirUnit && source.AirMission != AirMissionState.Combat)
        {
            reason = "该飞机正在返场、补给或维修，无法执行攻击。";
            return false;
        }

        if (source.CooldownSeconds > .05)
        {
            reason = $"火控冷却中，还需 {source.CooldownSeconds:0.0} 秒模拟时间。";
            return false;
        }

        if (!CanFactionDetect(source.Faction, target))
        {
            reason = "雷达/传感器网络尚未发现该目标。";
            return false;
        }

        var weapon = FindWeaponForUnit(source, target);
        if (weapon is null)
        {
            reason = "没有可用于该目标的在射程武器或弹药。";
            return false;
        }

        source.AutoControl = false;
        source.ManualTargetId = target.Id;
        Launch(source, weapon, target, null);
        reason = string.Empty;
        return true;
    }

    public bool CommandIntercept(Unit source, Projectile incoming, out string reason)
    {
        if (!source.IsAlive || !incoming.IsAlive || source.Faction == incoming.Faction || !IsTrackableInFlightWeapon(incoming))
        {
            reason = "来袭在途武器目标无效。";
            return false;
        }

        if (!CanGroundUnitIntercept(source, incoming))
        {
            reason = "只有地面中/近程防空、防空炮可拦截导弹或制导炸弹；弹道目标还需要反导能力。";
            return false;
        }

        if (source.CooldownSeconds > .05)
        {
            reason = $"火控冷却中，还需 {source.CooldownSeconds:0.0} 秒模拟时间。";
            return false;
        }

        if (!CanFactionDetect(source.Faction, incoming))
        {
            reason = "雷达/传感器网络尚未建立该来袭武器航迹。";
            return false;
        }

        var interceptor = FindWeaponForProjectile(source, incoming);
        if (interceptor is null)
        {
            reason = "没有可拦截该在途武器的在射程弹药。";
            return false;
        }

        source.AutoControl = false;
        Launch(source, interceptor, null, incoming);
        reason = string.Empty;
        return true;
    }

    public bool ReleaseCountermeasures(Unit unit, out string reason)
    {
        if (!unit.IsAirUnit)
        {
            reason = "只有飞机和直升机可释放干扰弹。";
            return false;
        }

        if (unit.CountermeasureCount <= 0)
        {
            reason = "干扰弹已经耗尽。";
            return false;
        }

        if (unit.CountermeasureCooldownSeconds > .05)
        {
            reason = $"干扰弹投放器冷却中，还需 {unit.CountermeasureCooldownSeconds:0.0} 秒模拟时间。";
            return false;
        }

        ReleaseCountermeasuresInternal(unit, "手动");
        reason = string.Empty;
        return true;
    }

    public SavedGameState ExportState()
    {
        return new SavedGameState
        {
            MapWidthKm = MapWidthKm,
            MapHeightKm = MapHeightKm,
            TerrainProfileId = ActiveTerrainProfile?.Id,
            Mode = Mode,
            PlayerFaction = PlayerFaction,
            BattleStarted = BattleStarted,
            IsPaused = IsPaused,
            Outcome = Outcome,
            ElapsedSimulationSeconds = ElapsedSimulationSeconds,
            TerrainZones = TerrainZones.Select(zone => new SavedTerrainZoneState
            {
                Id = zone.Id,
                Label = zone.Label,
                Surface = zone.Surface,
                X = zone.X,
                Y = zone.Y,
                RadiusKm = zone.RadiusKm,
                ElevationKm = zone.ElevationKm,
                ForestDensity = zone.ForestDensity
            }).ToList(),
            WeatherZones = WeatherZones.Select(zone => new SavedWeatherZoneState
            {
                Id = zone.Id,
                Label = zone.Label,
                Type = zone.Type,
                X = zone.X,
                Y = zone.Y,
                RadiusKm = zone.RadiusKm,
                Intensity = zone.Intensity
            }).ToList(),
            Units = Units.Select(unit => new SavedUnitState
            {
                Id = unit.Id,
                DefinitionId = unit.Definition.Id,
                Faction = unit.Faction,
                X = unit.X,
                Y = unit.Y,
                AltitudeKm = unit.AltitudeKm,
                HeadingDegrees = unit.HeadingDegrees,
                HitPoints = unit.HitPoints,
                MaxHitPoints = unit.MaxHitPoints,
                MaxSpeedKph = unit.MaxSpeedKph,
                DetectionKm = unit.DetectionKm,
                SignatureScale = unit.SignatureScale,
                HasRwr = unit.HasRwr,
                HasEcm = unit.HasEcm,
                RwrDetectionKm = unit.RwrDetectionKm,
                RwrDetectableBands = unit.RwrDetectableBands.ToList(),
                RwrBearingResolution = unit.RwrBearingResolution,
                RwrCoverageDegrees = unit.RwrCoverageDegrees,
                RwrEmitterRecognition = unit.RwrEmitterRecognition,
                RadarLastScanSimulationSeconds = unit.RadarLastScanSimulationSeconds,
                RadarLockTargetId = unit.RadarLockTargetId,
                RadarLockSeconds = unit.RadarLockSeconds,
                AutoControl = unit.AutoControl,
                ManualTargetId = unit.ManualTargetId,
                CooldownSeconds = unit.CooldownSeconds,
                AccuracyMultiplier = unit.AccuracyMultiplier,
                DamageMultiplier = unit.DamageMultiplier,
                AutoEngagementChannels = unit.AutoEngagementChannels,
                AutoMissilesPerTarget = unit.AutoMissilesPerTarget,
                RadarTrackChannels = unit.RadarTrackChannels,
                InitialCountermeasureCount = unit.InitialCountermeasureCount,
                CountermeasureCount = unit.CountermeasureCount,
                CountermeasureCooldownSeconds = unit.CountermeasureCooldownSeconds,
                CountermeasureEffectSeconds = unit.CountermeasureEffectSeconds,
                IsEvading = unit.IsEvading,
                EvasionSpeedMultiplier = unit.EvasionSpeedMultiplier,
                ElectronicWarfareRadiusKm = unit.ElectronicWarfareRadiusKm,
                ElectronicWarfareEffect = unit.ElectronicWarfareEffect,
                HullNumber = unit.HullNumber,
                SonarMode = unit.SonarMode,
                ActiveSonarDetectionKm = unit.ActiveSonarDetectionKm,
                PassiveSonarDetectionKm = unit.PassiveSonarDetectionKm,
                SonarSignatureScale = unit.SonarSignatureScale,
                IsSubmerged = unit.IsSubmerged,
                SubmergedDepthKm = unit.SubmergedDepthKm,
                EmptySinceSimulationSeconds = unit.EmptySinceSimulationSeconds,
                HomeAirportId = unit.HomeAirportId,
                AirMission = unit.AirMission,
                ServiceCompleteSimulationSeconds = unit.ServiceCompleteSimulationSeconds,
                IsAlive = unit.IsAlive,
                Loadout = unit.Loadout.Select(mounted => new SavedMountedWeaponState
                {
                    WeaponId = mounted.Definition.Id,
                    InitialCount = mounted.InitialCount,
                    RemainingCount = mounted.RemainingCount
                }).ToList()
            }).ToList(),
            Projectiles = Projectiles.Select(projectile => new SavedProjectileState
            {
                Id = projectile.Id,
                WeaponId = projectile.Weapon.Id,
                Faction = projectile.Faction,
                SourceUnitId = projectile.SourceUnitId,
                SourceLabel = projectile.SourceLabel,
                TargetUnitId = projectile.TargetUnitId,
                TargetProjectileId = projectile.TargetProjectileId,
                X = projectile.X,
                Y = projectile.Y,
                StartX = projectile.StartX,
                StartY = projectile.StartY,
                StartAltitudeKm = projectile.StartAltitudeKm,
                AltitudeKm = projectile.AltitudeKm,
                InitialDistanceKm = projectile.InitialDistanceKm,
                Progress = projectile.Progress,
                AgeSeconds = projectile.AgeSeconds,
                CurrentSpeedKmPerSecond = projectile.CurrentSpeedKmPerSecond,
                LastGuidedTargetX = projectile.LastGuidedTargetX,
                LastGuidedTargetY = projectile.LastGuidedTargetY,
                LastGuidedTargetAltitudeKm = projectile.LastGuidedTargetAltitudeKm,
                GuidancePhase = projectile.GuidancePhase,
                PropulsionPhase = projectile.PropulsionPhase,
                IsAlive = projectile.IsAlive,
                Trail = projectile.Trail.Select(point => new SavedPointState { X = point.X, Y = point.Y }).ToList()
            }).ToList(),
            QueuedBallisticLaunches = QueuedBallisticLaunches.Select(order => new SavedBallisticLaunchState
            {
                Id = order.Id,
                WeaponId = order.Weapon.Id,
                Faction = order.Faction,
                LaunchX = order.LaunchX,
                LaunchY = order.LaunchY,
                TargetUnitId = order.TargetUnitId
            }).ToList(),
            AirportLaunchOrders = AirportLaunchOrders.Select(order => new SavedAirportLaunchOrderState
            {
                Id = order.Id,
                AirportUnitId = order.AirportUnitId,
                AircraftDefinitionId = order.AircraftDefinition.Id,
                IntervalSeconds = order.IntervalSeconds,
                NextLaunchSimulationSeconds = order.NextLaunchSimulationSeconds,
                Enabled = order.Enabled
            }).ToList()
        };
    }

    public bool ImportState(SavedGameState state, out string reason)
    {
        if (state.Version is not 1 and not 2 and not 3 and not 4 and not 5 and not 6 and not 7 and not 8 and not 9)
        {
            reason = "不支持的存档版本。";
            return false;
        }

        if (!Enum.IsDefined(typeof(GameMode), state.Mode) || !Enum.IsDefined(typeof(Faction), state.PlayerFaction))
        {
            reason = "存档包含无效的模式或指挥阵营。";
            return false;
        }

        var savedUnits = state.Units ?? [];
        var savedProjectiles = state.Projectiles ?? [];
        var savedBallisticLaunches = state.QueuedBallisticLaunches ?? [];
        var savedAirportLaunchOrders = state.Version >= 7 ? state.AirportLaunchOrders ?? [] : [];
        TerrainProfile? savedTerrainProfile = null;
        if (state.Version >= 8 && !string.IsNullOrWhiteSpace(state.TerrainProfileId)
            && !TerrainProfiles.TryGet(state.TerrainProfileId, out savedTerrainProfile))
        {
            reason = "存档引用的离线高程数据不可用。";
            return false;
        }
        var savedTerrain = state.TerrainZones ?? [];
        var savedWeather = state.WeatherZones ?? [];
        if (savedUnits.GroupBy(unit => unit.Id).Any(group => group.Key <= 0 || group.Count() != 1))
        {
            reason = "存档包含重复或无效的单位编号。";
            return false;
        }

        // 在触碰当前战场前验证所有动态对象的身份。重复的在途导弹/预置导弹编号会使
        // 目标指向、存档再导出和下一次加载都变得不确定；必须像单位编号一样拒绝。
        if (savedProjectiles.GroupBy(projectile => projectile.Id).Any(group => group.Key <= 0 || group.Count() != 1)
            || savedBallisticLaunches.GroupBy(order => order.Id).Any(group => group.Key <= 0 || group.Count() != 1)
            || savedAirportLaunchOrders.GroupBy(order => order.Id).Any(group => group.Key <= 0 || group.Count() != 1))
        {
            reason = "存档包含重复或无效的动态对象编号。";
            return false;
        }

        if (savedUnits.Any(unit => !Enum.IsDefined(typeof(Faction), unit.Faction))
            || savedProjectiles.Any(projectile => !Enum.IsDefined(typeof(Faction), projectile.Faction))
            || savedBallisticLaunches.Any(order => !Enum.IsDefined(typeof(Faction), order.Faction)))
        {
            reason = "存档包含无效的单位或导弹阵营。";
            return false;
        }

        foreach (var saved in savedUnits)
        {
            if (!DataCatalog.TryGetUnit(saved.DefinitionId, out _))
            {
                reason = $"当前资料库找不到单位型号：{saved.DefinitionId}";
                return false;
            }

            foreach (var mounted in saved.Loadout ?? [])
            {
                if (!DataCatalog.TryGetWeapon(mounted.WeaponId, out _))
                {
                    reason = $"当前资料库找不到武器：{mounted.WeaponId}";
                    return false;
                }
            }
        }

        foreach (var saved in savedProjectiles)
        {
            if (saved.Id <= 0 || !DataCatalog.TryGetWeapon(saved.WeaponId, out _))
            {
                reason = "存档包含无效的在途导弹数据。";
                return false;
            }
        }

        foreach (var saved in savedBallisticLaunches)
        {
            if (saved.Id <= 0 || !DataCatalog.TryGetWeapon(saved.WeaponId, out var weapon) || weapon.Role != WeaponRole.Ballistic)
            {
                reason = "存档包含无效的预置弹道导弹数据。";
                return false;
            }
        }

        foreach (var saved in savedAirportLaunchOrders)
        {
            if (saved.Id <= 0
                || saved.AirportUnitId <= 0
                || !DataCatalog.TryGetUnit(saved.AircraftDefinitionId, out var definition)
                || definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)
                || !double.IsFinite(saved.IntervalSeconds)
                || !double.IsFinite(saved.NextLaunchSimulationSeconds)
                || saved.IntervalSeconds < 5
                || saved.IntervalSeconds > 24 * 60 * 60
                || saved.NextLaunchSimulationSeconds < 0)
            {
                reason = "存档包含无效的机场起飞计划。";
                return false;
            }
        }

        // 所有目标引用同样必须在载入前闭合。否则一个外部编辑或损坏的文件会留下
        // “飞向不存在对象”的导弹，或让预置弹道导弹在开战后指向同阵营单位。
        var savedUnitById = savedUnits.ToDictionary(unit => unit.Id);
        var savedProjectileById = savedProjectiles.ToDictionary(projectile => projectile.Id);
        foreach (var saved in savedProjectiles)
        {
            var targetsUnit = saved.TargetUnitId.HasValue;
            var targetsProjectile = saved.TargetProjectileId.HasValue;
            if (targetsUnit == targetsProjectile)
            {
                reason = "存档包含无效的导弹目标引用。";
                return false;
            }

            if (targetsUnit)
            {
                if (!savedUnitById.TryGetValue(saved.TargetUnitId!.Value, out var target) || target.Faction == saved.Faction)
                {
                    reason = "存档包含无效的导弹目标引用。";
                    return false;
                }
            }
            else if (!savedProjectileById.TryGetValue(saved.TargetProjectileId!.Value, out var targetProjectile) || targetProjectile.Faction == saved.Faction)
            {
                reason = "存档包含无效的导弹目标引用。";
                return false;
            }
        }

        foreach (var saved in savedBallisticLaunches)
        {
            if (!savedUnitById.TryGetValue(saved.TargetUnitId, out var target)
                || target.Faction == saved.Faction
                || !IsGroundUnitDefinition(DataCatalog.GetUnit(target.DefinitionId)))
            {
                reason = "存档包含无效的预置弹道导弹目标引用。";
                return false;
            }
        }

        foreach (var saved in savedAirportLaunchOrders)
        {
            if (!savedUnitById.TryGetValue(saved.AirportUnitId, out var airport)
                || DataCatalog.GetUnit(airport.DefinitionId).Kind != UnitKind.Airport)
            {
                reason = "存档包含指向无效机场的起飞计划。";
                return false;
            }
        }

        if (savedTerrain.GroupBy(zone => zone.Id).Any(group => group.Key <= 0 || group.Count() != 1)
            || savedWeather.GroupBy(zone => zone.Id).Any(group => group.Key <= 0 || group.Count() != 1)
            || savedTerrain.Any(zone => !Enum.IsDefined(typeof(TerrainSurface), zone.Surface))
            || savedWeather.Any(zone => !Enum.IsDefined(typeof(WeatherType), zone.Type) || zone.Type == WeatherType.Clear))
        {
            reason = "存档包含无效或重复的地形/天气数据。";
            return false;
        }

        SetBattlefieldSize(state.MapWidthKm, state.MapHeightKm);
        Units.Clear();
        Projectiles.Clear();
        QueuedBallisticLaunches.Clear();
        AirportLaunchOrders.Clear();
        TerrainZones.Clear();
        WeatherZones.Clear();
        ActiveTerrainProfile = savedTerrainProfile;
        _unitTracks.Clear();
        _projectileTracks.Clear();
        Mode = state.Mode;
        PlayerFaction = state.PlayerFaction;
        BattleStarted = state.BattleStarted;
        IsPaused = state.IsPaused;
        Outcome = state.Outcome;
        ElapsedSimulationSeconds = Math.Max(0, state.ElapsedSimulationSeconds);

        foreach (var saved in savedTerrain)
        {
            TerrainZones.Add(new TerrainZone(
                saved.Id,
                string.IsNullOrWhiteSpace(saved.Label) ? $"地形 #{saved.Id}" : saved.Label,
                saved.Surface,
                Math.Clamp(saved.X, 0, MapWidthKm),
                Math.Clamp(saved.Y, 0, MapHeightKm),
                Math.Clamp(saved.RadiusKm, 5, Math.Max(MapWidthKm, MapHeightKm)),
                saved.Surface == TerrainSurface.Water ? 0 : Math.Clamp(saved.ElevationKm, 0, 3.5),
                saved.Surface == TerrainSurface.Forest ? Math.Clamp(saved.ForestDensity, .05, 1) : 0));
        }
        foreach (var saved in savedWeather)
        {
            WeatherZones.Add(new WeatherZone(
                saved.Id,
                string.IsNullOrWhiteSpace(saved.Label) ? $"天气 #{saved.Id}" : saved.Label,
                saved.Type,
                Math.Clamp(saved.X, 0, MapWidthKm),
                Math.Clamp(saved.Y, 0, MapHeightKm),
                Math.Clamp(saved.RadiusKm, 5, Math.Max(MapWidthKm, MapHeightKm)),
                Math.Clamp(saved.Intensity, .1, 1)));
        }

        foreach (var saved in savedUnits)
        {
            var definition = DataCatalog.GetUnit(saved.DefinitionId);
            var unit = new Unit
            {
                Id = saved.Id,
                Definition = definition,
                Faction = saved.Faction,
                X = Math.Clamp(saved.X, 0, MapWidthKm),
                Y = Math.Clamp(saved.Y, 0, MapHeightKm),
                AltitudeKm = Math.Max(0, saved.AltitudeKm),
                HeadingDegrees = saved.HeadingDegrees,
                HitPoints = Math.Max(0, saved.HitPoints),
                MaxHitPoints = Math.Max(1, saved.MaxHitPoints),
                MaxSpeedKph = Math.Max(0, saved.MaxSpeedKph),
                DetectionKm = Math.Max(0, saved.DetectionKm),
                SignatureScale = Math.Max(.1, saved.SignatureScale),
                HasRwr = saved.HasRwr,
                HasEcm = saved.HasEcm,
                RwrDetectionKm = Math.Max(0, saved.RwrDetectionKm),
                RwrDetectableBands = (saved.RwrDetectableBands ?? []).Where(band => Enum.IsDefined(typeof(RadarBand), band) && band != RadarBand.None).Distinct().ToArray(),
                RwrBearingResolution = Enum.IsDefined(typeof(RwrBearingResolution), saved.RwrBearingResolution) ? saved.RwrBearingResolution : RwrBearingResolution.None,
                RwrCoverageDegrees = Math.Clamp(saved.RwrCoverageDegrees, 0, 360),
                RwrEmitterRecognition = Enum.IsDefined(typeof(RwrEmitterRecognition), saved.RwrEmitterRecognition) ? saved.RwrEmitterRecognition : RwrEmitterRecognition.None,
                RadarLastScanSimulationSeconds = state.Version >= 4 ? Math.Clamp(saved.RadarLastScanSimulationSeconds, -1, Math.Max(0, state.ElapsedSimulationSeconds)) : -1,
                RadarLockTargetId = saved.RadarLockTargetId,
                RadarLockSeconds = Math.Max(0, saved.RadarLockSeconds),
                AutoControl = saved.AutoControl,
                ManualTargetId = saved.ManualTargetId,
                CooldownSeconds = Math.Max(0, saved.CooldownSeconds),
                AccuracyMultiplier = Math.Max(.1, saved.AccuracyMultiplier),
                DamageMultiplier = Math.Max(.1, saved.DamageMultiplier),
                AutoEngagementChannels = Math.Max(1, saved.AutoEngagementChannels),
                AutoMissilesPerTarget = Math.Clamp(saved.AutoMissilesPerTarget, 1, 2),
                RadarTrackChannels = Math.Max(0, saved.RadarTrackChannels),
                InitialCountermeasureCount = Math.Max(0, saved.InitialCountermeasureCount),
                CountermeasureCount = Math.Clamp(saved.CountermeasureCount, 0, Math.Max(0, saved.InitialCountermeasureCount)),
                CountermeasureCooldownSeconds = Math.Max(0, saved.CountermeasureCooldownSeconds),
                CountermeasureEffectSeconds = Math.Max(0, saved.CountermeasureEffectSeconds),
                IsEvading = saved.IsEvading,
                EvasionSpeedMultiplier = Math.Clamp(saved.EvasionSpeedMultiplier, .30, 1.0),
                ElectronicWarfareRadiusKm = Math.Max(0, saved.ElectronicWarfareRadiusKm),
                ElectronicWarfareEffect = Math.Clamp(saved.ElectronicWarfareEffect, 0, .65),
                HullNumber = state.Version >= 9 && IsNavalDefinition(definition) ? (saved.HullNumber ?? string.Empty).Trim() : string.Empty,
                SonarMode = state.Version >= 9 && Enum.IsDefined(typeof(SonarMode), saved.SonarMode) ? saved.SonarMode : definition.SonarMode,
                ActiveSonarDetectionKm = state.Version >= 9 ? Math.Max(0, saved.ActiveSonarDetectionKm) : Math.Max(0, definition.ActiveSonarDetectionKm),
                PassiveSonarDetectionKm = state.Version >= 9 ? Math.Max(0, saved.PassiveSonarDetectionKm) : Math.Max(0, definition.PassiveSonarDetectionKm),
                SonarSignatureScale = state.Version >= 9 ? Math.Clamp(saved.SonarSignatureScale, .15, 3.0) : Math.Clamp(definition.SonarSignatureScale, .15, 3.0),
                IsSubmerged = definition.Kind == UnitKind.Submarine && (state.Version < 9 || saved.IsSubmerged),
                SubmergedDepthKm = definition.Kind == UnitKind.Submarine
                    ? Math.Clamp(state.Version >= 9 ? saved.SubmergedDepthKm : definition.SubmergedDepthKm, .01, .50)
                    : 0,
                EmptySinceSimulationSeconds = saved.EmptySinceSimulationSeconds,
                HomeAirportId = saved.HomeAirportId,
                AirMission = Enum.IsDefined(typeof(AirMissionState), saved.AirMission) ? saved.AirMission : AirMissionState.Combat,
                ServiceCompleteSimulationSeconds = saved.ServiceCompleteSimulationSeconds,
                IsAlive = saved.IsAlive
            };
            if (IsNavalDefinition(definition) && string.IsNullOrWhiteSpace(unit.HullNumber))
            {
                unit.HullNumber = ResolveHullNumber(definition, unit.Faction);
            }
            EnsureRwrProfile(unit);
            foreach (var mounted in saved.Loadout ?? [])
            {
                var weapon = DataCatalog.TryGetWeapon(mounted.WeaponId, out var value) ? value : throw new InvalidOperationException();
                var restored = new MountedWeapon(weapon, Math.Max(0, mounted.InitialCount))
                {
                    RemainingCount = Math.Clamp(mounted.RemainingCount, 0, Math.Max(0, mounted.InitialCount))
                };
                unit.Loadout.Add(restored);
            }
            Units.Add(unit);
        }

        foreach (var unit in Units)
        {
            var lockTarget = unit.RadarLockTargetId is int targetId ? GetUnit(targetId) : null;
            if (lockTarget is null || !lockTarget.IsAlive || lockTarget.Faction == unit.Faction)
            {
                unit.RadarLockTargetId = null;
                unit.RadarLockSeconds = 0;
            }
        }

        foreach (var saved in savedProjectiles)
        {
            var weapon = DataCatalog.TryGetWeapon(saved.WeaponId, out var value) ? value : throw new InvalidOperationException();
            var projectile = new Projectile
            {
                Id = saved.Id,
                Weapon = weapon,
                Faction = saved.Faction,
                SourceUnitId = saved.SourceUnitId,
                SourceLabel = saved.SourceLabel,
                TargetUnitId = saved.TargetUnitId,
                TargetProjectileId = saved.TargetProjectileId,
                X = saved.X,
                Y = saved.Y,
                StartX = saved.StartX,
                StartY = saved.StartY,
                StartAltitudeKm = Math.Max(0, saved.StartAltitudeKm),
                AltitudeKm = Math.Max(0, saved.AltitudeKm),
                InitialDistanceKm = Math.Max(1, saved.InitialDistanceKm),
                Progress = Math.Max(0, saved.Progress),
                AgeSeconds = Math.Max(0, saved.AgeSeconds),
                CurrentSpeedKmPerSecond = state.Version >= 5 ? Math.Max(0, saved.CurrentSpeedKmPerSecond) : 0,
                LastGuidedTargetX = state.Version >= 5 ? Math.Clamp(saved.LastGuidedTargetX, 0, MapWidthKm) : Math.Clamp(saved.X, 0, MapWidthKm),
                LastGuidedTargetY = state.Version >= 5 ? Math.Clamp(saved.LastGuidedTargetY, 0, MapHeightKm) : Math.Clamp(saved.Y, 0, MapHeightKm),
                LastGuidedTargetAltitudeKm = state.Version >= 5 ? Math.Max(0, saved.LastGuidedTargetAltitudeKm) : Math.Max(0, saved.AltitudeKm),
                GuidancePhase = state.Version >= 6 ? saved.GuidancePhase : ProjectileGuidancePhase.Midcourse,
                PropulsionPhase = state.Version >= 6 ? saved.PropulsionPhase : ProjectilePropulsionPhase.Boost,
                IsAlive = saved.IsAlive
            };
            foreach (var point in saved.Trail ?? [])
            {
                projectile.Trail.Add(new PointF(point.X, point.Y));
            }
            Projectiles.Add(projectile);
        }

        foreach (var saved in savedBallisticLaunches)
        {
            var weapon = DataCatalog.TryGetWeapon(saved.WeaponId, out var value) ? value : throw new InvalidOperationException();
            QueuedBallisticLaunches.Add(new BallisticLaunchOrder
            {
                Id = saved.Id,
                Weapon = weapon,
                Faction = saved.Faction,
                LaunchX = Math.Clamp(saved.LaunchX, 0, MapWidthKm),
                LaunchY = Math.Clamp(saved.LaunchY, 0, MapHeightKm),
                TargetUnitId = saved.TargetUnitId
            });
        }

        foreach (var saved in savedAirportLaunchOrders)
        {
            AirportLaunchOrders.Add(new AirportLaunchOrder
            {
                Id = saved.Id,
                AirportUnitId = saved.AirportUnitId,
                AircraftDefinition = DataCatalog.GetUnit(saved.AircraftDefinitionId),
                IntervalSeconds = Math.Clamp(saved.IntervalSeconds, 5, 24 * 60 * 60),
                NextLaunchSimulationSeconds = Math.Max(0, saved.NextLaunchSimulationSeconds),
                Enabled = saved.Enabled
            });
        }

        _nextUnitId = Math.Max(1, Units.Select(unit => unit.Id).DefaultIfEmpty(0).Max() + 1);
        _nextProjectileId = Math.Max(1, Projectiles.Select(projectile => projectile.Id).DefaultIfEmpty(0).Max() + 1);
        _nextBallisticLaunchId = Math.Max(1, QueuedBallisticLaunches.Select(order => order.Id).DefaultIfEmpty(0).Max() + 1);
        _nextAirportLaunchOrderId = Math.Max(1, AirportLaunchOrders.Select(order => order.Id).DefaultIfEmpty(0).Max() + 1);
        _nextTerrainZoneId = Math.Max(1, TerrainZones.Select(zone => zone.Id).DefaultIfEmpty(0).Max() + 1);
        _nextWeatherZoneId = Math.Max(1, WeatherZones.Select(zone => zone.Id).DefaultIfEmpty(0).Max() + 1);
        RefreshSensorTracks(force: true);
        Log("已加载本地存档。" );
        reason = string.Empty;
        return true;
    }

    private static bool IsGroundUnitDefinition(UnitDefinition definition)
    {
        return definition.Kind != UnitKind.Aircraft && definition.Kind != UnitKind.Helicopter;
    }

    public void Update(double simulationSeconds)
    {
        if (IsPaused || !string.IsNullOrEmpty(Outcome) || (Mode == GameMode.FreeBattle && !BattleStarted))
        {
            return;
        }

        // 沙盒也允许预置导弹；用户取消暂停后，它们直接按已指定的目标发射。
        if (QueuedBallisticLaunches.Count > 0)
        {
            LaunchQueuedBallisticMissiles();
        }

        var slices = Math.Max(1, (int)Math.Ceiling(simulationSeconds / 0.25));
        var dt = simulationSeconds / slices;
        for (var i = 0; i < slices; i++)
        {
            Step(dt);
            if (!string.IsNullOrEmpty(Outcome))
            {
                break;
            }
        }
    }

    private void Step(double dt)
    {
        BeginStepQueryCache();
        try
        {
            ElapsedSimulationSeconds += dt;
            UpdateAirportLaunchOrders();

            // 本帧只在循环末尾移除失效对象，因此可直接遍历列表，避免高倍速下每个切片
            // 为两次 LINQ Where/ToArray 分配临时数组。
            foreach (var unit in Units)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }
                unit.RadarLockSeconds = Math.Max(0, unit.RadarLockSeconds - dt);
                if (unit.RadarLockSeconds <= .05)
                {
                    unit.RadarLockTargetId = null;
                }
                UpdateGroundResupply(unit);
                UpdateAirService(unit);
                UpdateEvasion(unit, dt);
                unit.CooldownSeconds = Math.Max(0, unit.CooldownSeconds - dt);
                MoveUnit(unit, dt);
            }

            // 先按雷达各自的扇区/转速更新航迹，再由自动火控使用网络中最后一次有效观测。
            // 这使“地图刷新延迟”与真实交战可用的传感器信息保持一致。
            RefreshSensorTracks(force: false);

            foreach (var unit in Units)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }
                if (unit.IsAirUnit && unit.AirMission != AirMissionState.Combat)
                {
                    continue;
                }

                if (unit.CooldownSeconds > 0)
                {
                    continue;
                }

                TryFire(unit);
            }

            UpdateProjectiles(dt);
            Units.RemoveAll(unit => !unit.IsAlive);
            Projectiles.RemoveAll(projectile => !projectile.IsAlive);
            PruneSensorTracks();
            CheckVictory();
        }
        finally
        {
            EndStepQueryCache();
        }
    }

    private void UpdateAirportLaunchOrders()
    {
        // 不设飞机库存或总出动数量上限；只限制单个 0.25 秒积分切片的追赶批次，防止
        // 从长时间暂停恢复时一次性创建数千单位而阻塞主线程。遗漏的历史批次不会补刷。
        const int maximumLaunchesPerOrderPerStep = 8;
        foreach (var order in AirportLaunchOrders)
        {
            if (!order.Enabled)
            {
                continue;
            }

            var airport = GetUnit(order.AirportUnitId);
            if (airport is null || airport.Definition.Kind != UnitKind.Airport)
            {
                // 被摧毁/移除的机场不会累积出动债务；若存档中机场恢复，可从下一周期重新计时。
                order.NextLaunchSimulationSeconds = Math.Max(order.NextLaunchSimulationSeconds, ElapsedSimulationSeconds + order.IntervalSeconds);
                continue;
            }

            var launches = 0;
            while (ElapsedSimulationSeconds >= order.NextLaunchSimulationSeconds && launches < maximumLaunchesPerOrderPerStep)
            {
                var aircraft = CreateUnitInstance(order.AircraftDefinition, airport.Faction, airport.X, airport.Y, airport.Id);
                var terrain = GetTerrainAt(airport.X, airport.Y);
                aircraft.AltitudeKm = Math.Max(terrain.ElevationKm + .03, .03);
                aircraft.HeadingDegrees = airport.Faction == Faction.Defender ? 0 : 180;
                Units.Add(aircraft);
                order.NextLaunchSimulationSeconds += order.IntervalSeconds;
                launches++;
                Log($"机场起飞：{airport.Label} 出动 {aircraft.Label}（无限制计划 {order.Id}）。" );
            }

            if (launches == maximumLaunchesPerOrderPerStep && order.NextLaunchSimulationSeconds <= ElapsedSimulationSeconds)
            {
                order.NextLaunchSimulationSeconds = ElapsedSimulationSeconds + order.IntervalSeconds;
                Log($"机场计划 {order.Id} 已跳过暂停期间的积压批次，下一架按正常间隔起飞。" );
            }
        }
    }

    private void MoveUnit(Unit unit, double dt)
    {
        if (unit.IsNavalUnit)
        {
            MoveNavalUnit(unit, dt);
            return;
        }

        if (!unit.IsAirUnit || unit.MaxSpeedKph <= 0)
        {
            return;
        }

        if (unit.AirMission is AirMissionState.Rearming or AirMissionState.Repairing)
        {
            return;
        }

        var returningToBase = unit.AirMission is AirMissionState.ReturningForRearm or AirMissionState.ReturningForRepair;
        var target = returningToBase
            ? GetHomeAirport(unit)
            : ResolveCommandTarget(unit) ?? (unit.AutoControl
                ? FindPreferredTarget(unit, ignoreDistance: true) ?? FindNavigationTarget(unit)
                : null);
        var evasionThreat = unit.IsEvading ? GetBestRwrThreat(unit) : null;
        if (target is null && evasionThreat is null)
        {
            return;
        }

        UpdateAircraftAltitude(unit, target, returningToBase, evasionThreat, dt);

        // 先进入实际的脱离机动，再降低速度：RWR 被动建点或普通搜索辐射不会进入这里。
        // 有方位信息时向威胁反向做一个侧向 break；只有告警而无方位时才以当前航向作保守转向。
        if (evasionThreat is not null)
        {
            var evasionHeading = ResolveEvasionHeading(unit, evasionThreat);
            var headingRadians = evasionHeading * Math.PI / 180;
            var evasionReturnSpeed = unit.AirMission == AirMissionState.ReturningForRepair ? .5 : 1.0;
            var evasionEffectiveSpeed = unit.MaxSpeedKph * Math.Clamp(unit.EvasionSpeedMultiplier, .30, 1.0) * evasionReturnSpeed;
            var evasionTravel = evasionEffectiveSpeed / 3600.0 * dt;
            unit.X = Math.Clamp(unit.X + Math.Cos(headingRadians) * evasionTravel, 0, MapWidthKm);
            unit.Y = Math.Clamp(unit.Y + Math.Sin(headingRadians) * evasionTravel, 0, MapHeightKm);
            unit.HeadingDegrees = evasionHeading;
            return;
        }

        var movementTarget = target!;
        var dx = movementTarget.X - unit.X;
        var dy = movementTarget.Y - unit.Y;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance < 1)
        {
            if (returningToBase)
            {
                BeginAirService(unit, movementTarget);
            }
            return;
        }

        // 受损返场采用 1/2 最大速度；补弹返场保持正常航速，仍会受规避状态影响。
        var repairReturnSpeed = unit.AirMission == AirMissionState.ReturningForRepair ? .5 : 1.0;
        var effectiveSpeed = unit.MaxSpeedKph * Math.Clamp(unit.EvasionSpeedMultiplier, .30, 1.0) * repairReturnSpeed;
        var travel = Math.Min(distance, effectiveSpeed / 3600.0 * dt);
        unit.X += dx / distance * travel;
        unit.Y += dy / distance * travel;
        unit.HeadingDegrees = Math.Atan2(dy, dx) * 180 / Math.PI;

        if (returningToBase && travel >= distance - .01)
        {
            BeginAirService(unit, movementTarget);
        }
    }

    /// <summary>
    /// 水面舰艇与潜艇在自动/手动目标超出武器射程时向目标航渡。每一个移动候选都要
    /// 留在水面内；遇到海岸时会尝试左右偏转，而不是穿过陆地或卡在不可见的边界上。
    /// </summary>
    private void MoveNavalUnit(Unit unit, double dt)
    {
        if (!unit.IsAlive || unit.MaxSpeedKph <= 0 || !IsNavigableWater(unit.X, unit.Y))
        {
            return;
        }

        var target = ResolveCommandTarget(unit) ?? (unit.AutoControl ? FindPreferredTarget(unit, ignoreDistance: true) : null);
        if (target is null)
        {
            return;
        }

        var distance = Distance(unit.X, unit.Y, target.X, target.Y);
        if (distance < 1)
        {
            return;
        }

        var travel = Math.Min(distance, unit.MaxSpeedKph / 3600.0 * dt);
        var directHeading = Math.Atan2(target.Y - unit.Y, target.X - unit.X) * 180 / Math.PI;
        foreach (var offset in new[] { 0d, 25d, -25d, 55d, -55d, 90d, -90d })
        {
            var heading = directHeading + offset;
            var radians = heading * Math.PI / 180;
            var candidateX = Math.Clamp(unit.X + Math.Cos(radians) * travel, 0, MapWidthKm);
            var candidateY = Math.Clamp(unit.Y + Math.Sin(radians) * travel, 0, MapHeightKm);
            if (!IsNavigableWater(candidateX, candidateY))
            {
                continue;
            }

            unit.X = candidateX;
            unit.Y = candidateY;
            unit.HeadingDegrees = NormalizeBearing(heading);
            return;
        }
    }

    /// <summary>
    /// 飞机高度不是固定展示值：战斗机按截击/对地任务选择高度，预警和轰炸平台保持
    /// 高空巡航；明确的 RWR 规避后才会压低高度寻求地形遮蔽。高度变化受一个保守的
    /// 爬升率限制，避免每个 0.25 秒仿真切片瞬移到另一高度层。
    /// </summary>
    private void UpdateAircraftAltitude(Unit unit, Unit? target, bool returningToBase, RwrThreatContact? evasionThreat, double dt)
    {
        var terrain = GetTerrainAt(unit.X, unit.Y);
        var floor = terrain.ElevationKm + (unit.Definition.Kind == UnitKind.Helicopter ? .05 : .12);
        var defaultAltitude = Math.Max(floor, unit.Definition.DefaultAltitudeKm);
        double desired;

        if (returningToBase)
        {
            // 返场时在接近机场的最后一段逐步下降；进入 BeginAirService 后再真正落地。
            var rangeToBase = target is null ? 80 : Distance(unit.X, unit.Y, target.X, target.Y);
            desired = Math.Max(floor, Math.Min(defaultAltitude, .12 + rangeToBase * .018));
        }
        else if (evasionThreat is not null)
        {
            // 降速和低空规避同一时刻发生，绝不会在仅有搜索雷达回波时提前降低速度/高度。
            desired = Math.Max(floor, Math.Min(defaultAltitude, terrain.ElevationKm + (unit.Definition.Kind == UnitKind.Helicopter ? .12 : .32)));
        }
        else if (unit.Definition.Kind == UnitKind.Helicopter)
        {
            desired = Math.Max(floor, Math.Min(.7, defaultAltitude));
        }
        else if (unit.Loadout.Count == 0)
        {
            // 预警、电子战等无挂载平台优先维持雷达地平线。
            desired = Math.Max(floor, Math.Max(7.5, defaultAltitude));
        }
        else if (target is not null && target.IsGroundUnit)
        {
            var standOffRange = unit.Loadout.Where(m => m.RemainingCount > 0 && m.Definition.Role == WeaponRole.AirToGround)
                .Select(m => m.Definition.RangeKm).DefaultIfEmpty(0).Max();
            desired = standOffRange >= 90
                ? Math.Max(floor, Math.Max(5.5, defaultAltitude))
                : Math.Max(floor, Math.Min(defaultAltitude, 1.8));
        }
        else if (target is not null && target.IsAirUnit)
        {
            // 截击保持比目标稍高的能量高度，但不把低空目标的高度直接复制给己机。
            desired = Math.Max(floor, Math.Clamp(target.AltitudeKm + .7, 2.0, Math.Max(3.5, defaultAltitude + 2.5)));
        }
        else
        {
            desired = defaultAltitude;
        }

        var altitudeRateKmPerSecond = evasionThreat is not null ? .16 : returningToBase ? .08 : .11;
        var change = Math.Clamp(desired - unit.AltitudeKm, -altitudeRateKmPerSecond * dt, altitudeRateKmPerSecond * dt);
        unit.AltitudeKm = Math.Max(floor, unit.AltitudeKm + change);
    }

    private static double ResolveEvasionHeading(Unit unit, RwrThreatContact threat)
    {
        var breakSide = unit.Id % 2 == 0 ? 55 : -55;
        var baseHeading = threat.BearingDegrees is double bearing
            ? bearing + 180
            : unit.HeadingDegrees;
        return NormalizeBearing(baseHeading + breakSide);
    }

    private Unit? FindNavigationTarget(Unit source)
    {
        var hasRemainingAttackWeapon = false;
        foreach (var mounted in source.Loadout)
        {
            if (mounted.RemainingCount > 0 && mounted.Definition.Role is WeaponRole.AirToAir or WeaponRole.AirToGround or WeaponRole.Gun)
            {
                hasRemainingAttackWeapon = true;
                break;
            }
        }
        if (!hasRemainingAttackWeapon)
        {
            // 预警机/无武器平台，以及没有机场可返但已耗尽弹药的飞机，不能把敌方
            // 作为“导航目标”冲向敌阵。它们应靠近最近的己方地面节点待机；这样既不会
            // 因没有攻击目标卡住，也不会泄露出不合理的自杀式自动飞行行为。
            Unit? nearestFriendlyGround = null;
            var nearestDistance = double.MaxValue;
            foreach (var target in Units)
            {
                if (!target.IsAlive || target.Faction != source.Faction || !target.IsGroundUnit)
                {
                    continue;
                }

                var distance = Distance(source.X, source.Y, target.X, target.Y);
                if (distance < nearestDistance)
                {
                    nearestFriendlyGround = target;
                    nearestDistance = distance;
                }
            }
            return nearestFriendlyGround;
        }

        // 仍有可用武器的空中单位按交战优先级向敌方威胁机动。
        Unit? preferred = null;
        var highestPriority = int.MinValue;
        var shortestDistance = double.MaxValue;
        foreach (var target in Units)
        {
            if (!target.IsAlive || target.Faction == source.Faction)
            {
                continue;
            }

            var priority = TargetPriority(source, target);
            var distance = Distance(source.X, source.Y, target.X, target.Y);
            if (preferred is null || priority > highestPriority || priority == highestPriority && distance < shortestDistance)
            {
                preferred = target;
                highestPriority = priority;
                shortestDistance = distance;
            }
        }
        return preferred;
    }

    private Unit? GetNearestFriendlyAirport(Faction faction, double x, double y)
    {
        Unit? nearest = null;
        var shortestDistance = double.MaxValue;
        foreach (var unit in Units)
        {
            if (!unit.IsAlive || unit.Faction != faction || unit.Definition.Kind != UnitKind.Airport)
            {
                continue;
            }

            var distance = Distance(x, y, unit.X, unit.Y);
            if (distance < shortestDistance)
            {
                nearest = unit;
                shortestDistance = distance;
            }
        }
        return nearest;
    }

    private Unit? GetHomeAirport(Unit unit)
    {
        if (unit.HomeAirportId is int airportId)
        {
            var assigned = GetUnit(airportId);
            if (assigned is not null && assigned.Faction == unit.Faction && assigned.Definition.Kind == UnitKind.Airport)
            {
                return assigned;
            }
        }

        var nearest = GetNearestFriendlyAirport(unit.Faction, unit.X, unit.Y);
        unit.HomeAirportId = nearest?.Id;
        return nearest;
    }

    private void UpdateAirService(Unit unit)
    {
        if (!unit.IsAirUnit)
        {
            return;
        }

        if (unit.AirMission is AirMissionState.Rearming or AirMissionState.Repairing)
        {
            if (!unit.ServiceCompleteSimulationSeconds.HasValue || ElapsedSimulationSeconds < unit.ServiceCompleteSimulationSeconds.Value)
            {
                return;
            }

            if (unit.AirMission == AirMissionState.Rearming)
            {
                foreach (var mounted in unit.Loadout)
                {
                    mounted.RemainingCount = mounted.InitialCount;
                }
                unit.EmptySinceSimulationSeconds = null;
                Log($"补给完成：{unit.Label} 已在机场补满弹药，恢复任务。" );
            }
            else
            {
                unit.HitPoints = unit.MaxHitPoints;
                Log($"维修完成：{unit.Label} 已在机场修复，恢复任务。" );
            }

            unit.AirMission = AirMissionState.Combat;
            unit.ServiceCompleteSimulationSeconds = null;
            // 完成整备后恢复该机型的正常任务高度。否则曾经落地的飞机会长期以 0 km
            // 飞行，错误地获得低空遮蔽并降低自身雷达地平线。
            unit.AltitudeKm = Math.Max(0, unit.Definition.DefaultAltitudeKm);
            return;
        }

        if (unit.AirMission != AirMissionState.Combat || unit.Loadout.Count == 0 || unit.Loadout.Any(mounted => mounted.RemainingCount > 0))
        {
            return;
        }

        if (GetHomeAirport(unit) is null)
        {
            if (!unit.EmptySinceSimulationSeconds.HasValue)
            {
                unit.EmptySinceSimulationSeconds = ElapsedSimulationSeconds;
                Log($"返场等待：{unit.Label} 弹药耗尽，但尚未部署同阵营机场。" );
            }
            return;
        }

        unit.EmptySinceSimulationSeconds = ElapsedSimulationSeconds;
        unit.AirMission = AirMissionState.ReturningForRearm;
        Log($"返场补给：{unit.Label} 弹药耗尽，立即返回己方机场。" );
    }

    private void BeginAirService(Unit unit, Unit airport)
    {
        if (airport.Definition.Kind != UnitKind.Airport || airport.Faction != unit.Faction)
        {
            return;
        }

        unit.X = airport.X;
        unit.Y = airport.Y;
        unit.AltitudeKm = 0;
        unit.IsEvading = false;
        unit.EvasionSpeedMultiplier = 1.0;
        unit.ServiceCompleteSimulationSeconds = ElapsedSimulationSeconds + 15 * 60;

        if (unit.AirMission == AirMissionState.ReturningForRearm)
        {
            unit.AirMission = AirMissionState.Rearming;
            Log($"机场补给：{unit.Label} 已抵达 {airport.Label}，15 分钟模拟时间后补满弹药。" );
        }
        else if (unit.AirMission == AirMissionState.ReturningForRepair)
        {
            unit.AirMission = AirMissionState.Repairing;
            Log($"机场维修：{unit.Label} 已抵达 {airport.Label}，15 分钟模拟时间后完成维修。" );
        }
    }

    private void UpdateEvasion(Unit unit, double dt)
    {
        unit.CountermeasureCooldownSeconds = Math.Max(0, unit.CountermeasureCooldownSeconds - dt);
        unit.CountermeasureEffectSeconds = Math.Max(0, unit.CountermeasureEffectSeconds - dt);

        if (!unit.IsAirUnit)
        {
            unit.IsEvading = false;
            unit.EvasionSpeedMultiplier = 1.0;
            return;
        }

        if (unit.AirMission is AirMissionState.Rearming or AirMissionState.Repairing)
        {
            unit.IsEvading = false;
            unit.EvasionSpeedMultiplier = 1.0;
            return;
        }

        var rwrThreat = GetBestRwrThreat(unit);
        // 不以“在途导弹存在”替代实际告警：频段不匹配、处在接收盲区或没有对应告警能力时，
        // 飞机不能自动规避、减速或投放干扰弹。
        unit.IsEvading = rwrThreat is not null;
        unit.EvasionSpeedMultiplier = rwrThreat?.EvasionSpeedMultiplier ?? 1.0;

        if (rwrThreat is not null && unit.CountermeasureCount > 0 && unit.CountermeasureCooldownSeconds <= .05)
        {
            ReleaseCountermeasuresInternal(unit, "自动");
        }
    }

    private void ReleaseCountermeasuresInternal(Unit unit, string mode)
    {
        unit.CountermeasureCount = Math.Max(0, unit.CountermeasureCount - 1);
        unit.CountermeasureEffectSeconds = Math.Max(unit.CountermeasureEffectSeconds, 6.0);
        unit.CountermeasureCooldownSeconds = 5.0;
        Log($"{mode}干扰：{unit.Label} 释放干扰弹（剩余 {unit.CountermeasureCount}/{unit.InitialCountermeasureCount}）。");
    }

    private void UpdateGroundResupply(Unit unit)
    {
        if (!unit.IsGroundUnit || unit.Loadout.Count == 0)
        {
            return;
        }

        if (unit.Loadout.Any(mounted => mounted.RemainingCount > 0))
        {
            unit.EmptySinceSimulationSeconds = null;
            return;
        }

        if (!unit.EmptySinceSimulationSeconds.HasValue)
        {
            unit.EmptySinceSimulationSeconds = ElapsedSimulationSeconds;
            Log($"补给计时：{unit.Label} 弹药耗尽，10 分钟模拟时间后补满。" );
            return;
        }

        if (ElapsedSimulationSeconds - unit.EmptySinceSimulationSeconds.Value < GroundResupplyDurationSeconds)
        {
            return;
        }

        foreach (var mounted in unit.Loadout)
        {
            mounted.RemainingCount = mounted.InitialCount;
        }
        unit.EmptySinceSimulationSeconds = null;
        Log($"补给完成：{unit.Label} 已在 10 分钟模拟时间后重新补满导弹。" );
    }

    private void TryFire(Unit source)
    {
        if (Projectiles.Count >= 1200)
        {
            return;
        }

        if (source.IsAirUnit && source.AirMission != AirMissionState.Combat)
        {
            return;
        }

        // 自动拦截只交给地面中/近程防空和自行防空炮；飞机不会自行转去追逐在途武器。
        // 弹道导弹仍允许具备反导弹药的地面远程系统处理。
        var interceptorTarget = source.AutoControl && !source.IsAirUnit ? FindIncomingThreat(source) : null;
        if (interceptorTarget is not null)
        {
            var interceptor = FindWeaponForProjectile(source, interceptorTarget);
            if (interceptor is not null)
            {
                Launch(source, interceptor, null, interceptorTarget);
                return;
            }
        }

        var manualTarget = ResolveCommandTarget(source);
        var automaticOrder = source.AutoControl && manualTarget is null;
        var target = manualTarget ?? (automaticOrder ? FindPreferredTarget(source, ignoreDistance: false) : null);
        if (target is null)
        {
            return;
        }

        if (!target.IsAlive)
        {
            source.ManualTargetId = null;
            return;
        }

        var weapon = FindWeaponForUnit(source, target);
        if (weapon is null)
        {
            return;
        }

        if (!source.AutoControl && source.ManualTargetId is null)
        {
            return;
        }

        if (automaticOrder && !CanAutomaticEngage(source, target))
        {
            return;
        }

        if (automaticOrder && weapon.Definition.Role != WeaponRole.Ballistic && !CanFactionDetect(source.Faction, target))
        {
            return;
        }

        Launch(source, weapon, target, null);
    }

    private Unit? ResolveCommandTarget(Unit source)
    {
        if (!source.ManualTargetId.HasValue)
        {
            return null;
        }

        var target = GetUnit(source.ManualTargetId.Value);
        if (target is null || target.Faction == source.Faction)
        {
            source.ManualTargetId = null;
            source.RadarLockTargetId = null;
            source.RadarLockSeconds = 0;
            return null;
        }

        return target;
    }

    private Unit? FindPreferredTarget(Unit source, bool ignoreDistance)
    {
        Unit? preferred = null;
        var bestFirstCoverage = int.MaxValue;
        var bestPending = int.MaxValue;
        var bestScore = double.NegativeInfinity;
        var bestDistance = double.MaxValue;

        foreach (var target in Units)
        {
            if (!target.IsAlive || target.Faction == source.Faction || !HasTargetCapableWeapon(source, target))
            {
                continue;
            }

            if (!ignoreDistance)
            {
                // 自动火控只使用传感器网络中已建立的航迹，不会读取敌方实时对象坐标。
                if (!CanFactionDetect(source.Faction, target)
                    || !CanAutomaticEngage(source, target)
                    || FindWeaponForUnit(source, target) is null)
                {
                    continue;
                }
            }

            var pending = PendingMissilesForFaction(source.Faction, target);
            // 先保证每一个可交战目标获得一发预约，之后才允许按威胁度补第二发。
            var firstCoverage = pending == 0 ? 0 : 1;
            var score = AutomaticTargetScore(source, target);
            var distance = Distance(source.X, source.Y, target.X, target.Y);
            if (preferred is null
                || firstCoverage < bestFirstCoverage
                || firstCoverage == bestFirstCoverage && pending < bestPending
                || firstCoverage == bestFirstCoverage && pending == bestPending && score > bestScore
                || firstCoverage == bestFirstCoverage && pending == bestPending && score == bestScore && distance < bestDistance)
            {
                preferred = target;
                bestFirstCoverage = firstCoverage;
                bestPending = pending;
                bestScore = score;
                bestDistance = distance;
            }
        }

        return preferred;
    }

    private static bool HasTargetCapableWeapon(Unit source, Unit target)
    {
        foreach (var mounted in source.Loadout)
        {
            if (mounted.RemainingCount > 0 && CanWeaponTarget(mounted.Definition, target))
            {
                return true;
            }
        }
        return false;
    }

    private bool CanAutomaticEngage(Unit source, Unit target)
    {
        // 自动模式中的 1–2 枚是阵营级目标预约上限；手动命令仍可由玩家突破该上限。
        var missilesOnTarget = PendingMissilesForFaction(source.Faction, target);
        if (missilesOnTarget >= Math.Max(1, source.AutoMissilesPerTarget))
        {
            return false;
        }

        var assignedTargetIds = _stepQueryCache is { } cache && cache.UnitAssignmentsBySource.TryGetValue(source.Id, out var cachedAssignments)
            ? cachedAssignments
            : Projectiles
                .Where(projectile => projectile.IsAlive && projectile.SourceUnitId == source.Id && projectile.TargetUnitId.HasValue)
                .Select(projectile => projectile.TargetUnitId!.Value)
                .Distinct()
                .ToHashSet();
        if (!assignedTargetIds.Contains(target.Id) && assignedTargetIds.Count >= Math.Max(1, source.AutoEngagementChannels))
        {
            return false;
        }

        return HasRadarTrackingCapacity(source.Faction, target);
    }

    private int PendingMissilesForFaction(Faction faction, Unit target)
    {
        if (_stepQueryCache is { } cache && cache.PendingUnitMissiles.TryGetValue((faction, target.Id), out var pending))
        {
            return pending;
        }
        return Projectiles.Count(projectile => projectile.IsAlive && projectile.Faction == faction && projectile.TargetUnitId == target.Id);
    }

    private bool HasRadarTrackingCapacity(Faction faction, Unit target)
    {
        var key = (faction, target.Id);
        if (_stepQueryCache is { } cache)
        {
            if (!cache.RadarTrackingCapacityByUnitTarget.TryGetValue(key, out var capacity))
            {
                capacity = GetRadarTrackingCapacity(faction, target);
                cache.RadarTrackingCapacityByUnitTarget[key] = capacity;
            }
            if (capacity <= 0)
            {
                return true;
            }

            return !cache.UnitTargetsByFaction.TryGetValue(faction, out var trackedTargets)
                || trackedTargets.Contains(target.Id)
                || trackedTargets.Count < capacity;
        }

        var trackingCapacity = GetRadarTrackingCapacity(faction, target);
        if (trackingCapacity <= 0)
        {
            // 没有外部雷达时，保留单位自身传感器/导弹导引的自主交战能力。
            return true;
        }

        var trackedTargetIds = Projectiles
            .Where(projectile => projectile.IsAlive && projectile.Faction == faction && projectile.TargetUnitId.HasValue)
            .Select(projectile => projectile.TargetUnitId!.Value)
            .Distinct()
            .ToHashSet();
        return trackedTargetIds.Contains(target.Id) || trackedTargetIds.Count < trackingCapacity;
    }

    private bool HasRadarTrackingCapacity(Faction faction, Projectile target)
    {
        var key = (faction, target.Id);
        if (_stepQueryCache is { } cache)
        {
            if (!cache.RadarTrackingCapacityByProjectileTarget.TryGetValue(key, out var capacity))
            {
                capacity = GetRadarTrackingCapacity(faction, target);
                cache.RadarTrackingCapacityByProjectileTarget[key] = capacity;
            }
            if (capacity <= 0)
            {
                return true;
            }

            return !cache.ProjectileTargetsByFaction.TryGetValue(faction, out var trackedTargets)
                || trackedTargets.Contains(target.Id)
                || trackedTargets.Count < capacity;
        }

        var trackingCapacity = GetRadarTrackingCapacity(faction, target);
        if (trackingCapacity <= 0)
        {
            // 没有外部雷达时，保留发射单元自身传感器/导弹导引的自主拦截能力。
            return true;
        }

        var trackedProjectileIds = Projectiles
            .Where(projectile => projectile.IsAlive && projectile.Faction == faction && projectile.TargetProjectileId.HasValue)
            .Select(projectile => projectile.TargetProjectileId!.Value)
            .Distinct()
            .ToHashSet();
        return trackedProjectileIds.Contains(target.Id) || trackedProjectileIds.Count < trackingCapacity;
    }

    private int GetRadarTrackingCapacity(Faction faction, Unit target)
    {
        var capacity = 0;
        foreach (var radar in Units)
        {
            if (radar.IsAlive && radar.Faction == faction && radar.Definition.Kind == UnitKind.Radar && radar.RadarTrackChannels > 0 && CanUnitDetect(radar, target))
            {
                capacity += radar.RadarTrackChannels;
            }
        }
        return capacity;
    }

    private int GetRadarTrackingCapacity(Faction faction, Projectile target)
    {
        var capacity = 0;
        foreach (var radar in Units)
        {
            if (radar.IsAlive && radar.Faction == faction && radar.Definition.Kind == UnitKind.Radar && radar.RadarTrackChannels > 0 && CanDetectProjectile(radar, target))
            {
                capacity += radar.RadarTrackChannels;
            }
        }
        return capacity;
    }

    private double AutomaticTargetScore(Unit source, Unit target)
    {
        var track = GetBestUnitDetection(source.Faction, target);
        var trackQuality = track.Detected ? track.Quality : 0;
        var availableWeapon = FindWeaponForUnit(source, target);
        var weaponQuality = availableWeapon?.Definition.BaseHitChance ?? 0;
        var distance = Distance(source.X, source.Y, target.X, target.Y);
        var range = availableWeapon?.Definition.RangeKm ?? Math.Max(1, source.DetectionKm);
        var rangeFactor = Math.Clamp(1 - distance / Math.Max(1, range) * .35, .55, 1.0);
        return TargetPriority(source, target) * (.70 + trackQuality * .30) * (.72 + weaponQuality * .28) * rangeFactor;
    }

    private int TargetPriority(Unit source, Unit target)
    {
        if (source.Definition.Kind == UnitKind.MrbmLauncher && target.Definition.Kind == UnitKind.Headquarters)
        {
            return 10000;
        }

        if (target.Definition.Kind == UnitKind.Headquarters && source.Faction == Faction.Attacker)
        {
            return 9000;
        }

        var priority = target.IsAirUnit ? 500 : target.Definition.Kind switch
        {
            UnitKind.Radar => 350,
            UnitKind.ElectronicWarfare => 330,
            UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam => 260,
            UnitKind.Airport => 180,
            UnitKind.AircraftCarrier => 440,
            UnitKind.Cruiser => 360,
            UnitKind.Destroyer => 300,
            UnitKind.Submarine => 340,
            _ => 100
        };

        // 对己方核心节点逼近、且带有对地武器的敌机，比远离战场的同类目标优先级更高；
        // 这让自动火控在多目标场景中先保护大本营/机场/雷达，而不是平均消耗所有弹药。
        var protectedAsset = GetNearestProtectedAsset(source.Faction, target);
        if (protectedAsset is not null)
        {
            var distance = Distance(target.X, target.Y, protectedAsset.X, protectedAsset.Y);
            var assetBearing = Math.Atan2(protectedAsset.Y - target.Y, protectedAsset.X - target.X) * 180 / Math.PI;
            var headingToAsset = Math.Cos((target.HeadingDegrees - assetBearing) * Math.PI / 180);
            var approaching = Math.Clamp((headingToAsset + 1) / 2, 0, 1);
            priority += (int)(Math.Clamp(210 - distance * .36, 0, 210) * (target.IsAirUnit ? 1 : .55));
            priority += (int)(approaching * (target.IsAirUnit ? 115 : 45));
        }
        if (target.IsAirUnit && target.Loadout.Any(mounted => mounted.RemainingCount > 0 && mounted.Definition.Role == WeaponRole.AirToGround))
        {
            priority += 150;
        }
        if (target.IsSurfaceShip && target.Loadout.Any(mounted => mounted.RemainingCount > 0 && mounted.Definition.Role == WeaponRole.AntiShip))
        {
            priority += 180;
        }
        if (target.RadarLockSeconds > .05)
        {
            priority += 70;
        }
        return priority;
    }

    private Unit? GetNearestProtectedAsset(Faction faction, Unit target)
    {
        var key = (faction, target.Id);
        if (_stepQueryCache is { } cache && cache.NearestProtectedAssetByTarget.TryGetValue(key, out var cached))
        {
            return cached;
        }

        Unit? nearest = null;
        var shortestDistance = double.MaxValue;
        foreach (var unit in Units)
        {
            if (!unit.IsAlive || unit.Faction != faction
                || unit.Definition.Kind is not (UnitKind.Headquarters or UnitKind.Airport or UnitKind.Radar))
            {
                continue;
            }

            var distance = Distance(target.X, target.Y, unit.X, unit.Y);
            if (distance < shortestDistance)
            {
                nearest = unit;
                shortestDistance = distance;
            }
        }

        if (_stepQueryCache is { } activeCache)
        {
            activeCache.NearestProtectedAssetByTarget[key] = nearest;
        }
        return nearest;
    }

    private Projectile? FindIncomingThreat(Unit source)
    {
        if (!source.AutoControl || !CanGroundUnitIntercept(source, null))
        {
            return null;
        }

        Projectile? preferred = null;
        var bestProtectionRank = int.MinValue;
        var bestPending = int.MaxValue;
        var bestThreat = int.MinValue;
        var bestDistance = double.MaxValue;
        foreach (var projectile in Projectiles)
        {
            if (!projectile.IsAlive || projectile.Faction == source.Faction || !IsTrackableInFlightWeapon(projectile))
            {
                continue;
            }

            if (!CanFactionDetect(source.Faction, projectile)
                || FindWeaponForProjectile(source, projectile) is null
                || !CanAutomaticIntercept(source, projectile))
            {
                continue;
            }

            // 先保护火力单元自身，再保护大本营，最后才分配到其它己方资产。
            // 在同一保护等级内，仍按“一目标先一发”和威胁度分摊拦截弹。
            var protectionRank = IncomingProtectionRank(source, projectile);
            var pending = PendingInterceptorsForFaction(source.Faction, projectile);
            var threat = InFlightThreatPriority(source.Faction, projectile);
            var distance = Distance(source.X, source.Y, projectile.X, projectile.Y);
            if (preferred is null
                || protectionRank > bestProtectionRank
                || protectionRank == bestProtectionRank && pending < bestPending
                || protectionRank == bestProtectionRank && pending == bestPending && threat > bestThreat
                || protectionRank == bestProtectionRank && pending == bestPending && threat == bestThreat && distance < bestDistance)
            {
                preferred = projectile;
                bestProtectionRank = protectionRank;
                bestPending = pending;
                bestThreat = threat;
                bestDistance = distance;
            }
        }

        return preferred;
    }

    private static bool IsTrackableInFlightWeapon(Projectile projectile)
        => projectile.Weapon.Role is WeaponRole.Ballistic or WeaponRole.AirToAir or WeaponRole.AirToGround or WeaponRole.SurfaceToAir or WeaponRole.AntiShip;

    /// <summary>
    /// 地面短/中程系统和 SPAAG 可以处理被雷达建轨的战术在途武器；长程系统只在自身
    /// 挂载具备反导标记的弹药时处理弹道目标。飞机永不进入这个拦截决策树。
    /// </summary>
    private static bool CanGroundUnitIntercept(Unit source, Projectile? incoming)
    {
        if (!source.IsAlive || source.IsAirUnit)
        {
            return false;
        }

        if (source.IsSurfaceShip)
        {
            if (incoming is null)
            {
                return source.Loadout.Any(mounted => mounted.RemainingCount > 0
                    && mounted.Definition.Role is WeaponRole.SurfaceToAir or WeaponRole.Gun);
            }
            if (incoming.Weapon.Role == WeaponRole.Ballistic)
            {
                return source.Loadout.Any(mounted => mounted.RemainingCount > 0 && mounted.Definition.InterceptsBallistic);
            }
            return source.Loadout.Any(mounted => mounted.RemainingCount > 0
                && mounted.Definition.Role is WeaponRole.SurfaceToAir or WeaponRole.Gun);
        }

        if (!source.IsGroundUnit)
        {
            return false;
        }

        if (incoming is null)
        {
            return source.Definition.Kind is UnitKind.MediumRangeSam or UnitKind.ShortRangeSam or UnitKind.Spaag
                || source.Definition.Kind == UnitKind.LongRangeSam && source.Loadout.Any(mounted => mounted.RemainingCount > 0 && mounted.Definition.InterceptsBallistic);
        }

        if (incoming.Weapon.Role == WeaponRole.Ballistic)
        {
            return source.Definition.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam
                && source.Loadout.Any(mounted => mounted.RemainingCount > 0 && mounted.Definition.InterceptsBallistic);
        }

        return source.Definition.Kind is UnitKind.MediumRangeSam or UnitKind.ShortRangeSam or UnitKind.Spaag;
    }

    private bool CanAutomaticIntercept(Unit source, Projectile incoming)
    {
        var interceptorsOnTarget = PendingInterceptorsForFaction(source.Faction, incoming);
        if (interceptorsOnTarget >= Math.Max(1, source.AutoMissilesPerTarget))
        {
            return false;
        }

        var assignedIncomingIds = _stepQueryCache is { } cache && cache.ProjectileAssignmentsBySource.TryGetValue(source.Id, out var cachedAssignments)
            ? cachedAssignments
            : Projectiles
                .Where(projectile => projectile.IsAlive && projectile.SourceUnitId == source.Id && projectile.TargetProjectileId.HasValue)
                .Select(projectile => projectile.TargetProjectileId!.Value)
                .Distinct()
                .ToHashSet();
        // 自身/大本营的直接来袭武器不能被已经占用在低优先级目标上的通道饿死；
        // 雷达实际可提供的跟踪通道仍由 HasRadarTrackingCapacity 限制。
        var protectsCriticalAsset = IncomingProtectionRank(source, incoming) >= 2;
        if (!assignedIncomingIds.Contains(incoming.Id)
            && assignedIncomingIds.Count >= Math.Max(1, source.AutoEngagementChannels)
            && !protectsCriticalAsset)
        {
            return false;
        }

        return HasRadarTrackingCapacity(source.Faction, incoming);
    }

    private int PendingInterceptorsForFaction(Faction faction, Projectile incoming)
    {
        if (_stepQueryCache is { } cache && cache.PendingInterceptors.TryGetValue((faction, incoming.Id), out var pending))
        {
            return pending;
        }
        return Projectiles.Count(projectile => projectile.IsAlive && projectile.Faction == faction && projectile.TargetProjectileId == incoming.Id);
    }

    private int InFlightThreatPriority(Faction defenderFaction, Projectile incoming)
    {
        var target = incoming.TargetUnitId is int targetId ? GetUnit(targetId) : null;
        var targetPriority = target?.Faction == defenderFaction ? target.Definition.Kind switch
        {
            UnitKind.Headquarters => 10_000,
            UnitKind.Airport => 900,
            UnitKind.Radar => 500,
            _ when target is not null => 100,
            _ => 0
        } : 0;
        var weaponPriority = incoming.Weapon.Role switch
        {
            WeaponRole.Ballistic => 3_000,
            WeaponRole.AirToGround => 700,
            WeaponRole.AntiShip => 850,
            WeaponRole.AirToAir => 500,
            _ => 250
        };
        return targetPriority + weaponPriority + (int)Math.Clamp(incoming.Weapon.WarheadKg * .15, 0, 250);
    }

    private int IncomingProtectionRank(Unit source, Projectile incoming)
    {
        var target = incoming.TargetUnitId is int targetId ? GetUnit(targetId) : null;
        if (target is null || target.Faction != source.Faction)
        {
            return 0;
        }

        // 顺序为：自身 > 大本营 > 其它己方目标。
        if (target.Id == source.Id)
        {
            return 3;
        }

        return target.Definition.Kind == UnitKind.Headquarters ? 2 : 1;
    }

    private MountedWeapon? FindWeaponForProjectile(Unit source, Projectile target)
    {
        if (!CanGroundUnitIntercept(source, target))
        {
            return null;
        }

        MountedWeapon? best = null;
        MountedWeapon? pointDefenseGun = null;
        foreach (var mounted in source.Loadout)
        {
            var canIntercept = target.Weapon.Role == WeaponRole.Ballistic
                ? mounted.Definition.InterceptsBallistic
                : mounted.Definition.Role is WeaponRole.Gun or WeaponRole.SurfaceToAir;
            if (mounted.RemainingCount > 0
                && canIntercept
                && IsWithinWeaponRange(source, mounted.Definition, target.X, target.Y, target.AltitudeKm))
            {
                // 有效射程内优先使用防空炮处理非弹道在途武器，保存宝贵的导弹。
                if (mounted.Definition.Role == WeaponRole.Gun)
                {
                    if (pointDefenseGun is null || mounted.Definition.BaseHitChance > pointDefenseGun.Definition.BaseHitChance)
                    {
                        pointDefenseGun = mounted;
                    }
                }
                else if (best is null || mounted.Definition.BaseHitChance > best.Definition.BaseHitChance)
                {
                    best = mounted;
                }
            }
        }
        return pointDefenseGun ?? best;
    }

    private MountedWeapon? FindWeaponForUnit(Unit source, Unit target)
    {
        MountedWeapon? best = null;
        MountedWeapon? pointDefenseGun = null;
        foreach (var mounted in source.Loadout)
        {
            if (mounted.RemainingCount <= 0
                || !CanWeaponTarget(mounted.Definition, target)
                || !IsWithinWeaponRange(source, mounted.Definition, target.X, target.Y, GetEngagementAltitudeKm(target)))
            {
                continue;
            }

            if ((source.IsGroundUnit || source.IsSurfaceShip) && target.IsAirUnit && mounted.Definition.Role == WeaponRole.Gun)
            {
                if (pointDefenseGun is null
                    || mounted.Definition.BaseHitChance > pointDefenseGun.Definition.BaseHitChance)
                {
                    pointDefenseGun = mounted;
                }
                continue;
            }

            if (best is null
                || mounted.Definition.BaseHitChance > best.Definition.BaseHitChance
                || mounted.Definition.BaseHitChance == best.Definition.BaseHitChance && mounted.Definition.WarheadKg > best.Definition.WarheadKg)
            {
                best = mounted;
            }
        }
        // 地面复合防空系统在炮射程内先用机炮打飞机，导弹留给远距离/高机动目标。
        return pointDefenseGun ?? best;
    }

    private static bool CanWeaponTarget(WeaponDefinition weapon, Unit target)
    {
        return weapon.Role switch
        {
            WeaponRole.AirToAir or WeaponRole.SurfaceToAir => target.IsAirUnit,
            WeaponRole.AirToGround or WeaponRole.Ballistic => target.IsGroundUnit,
            WeaponRole.AntiShip => target.IsSurfaceShip,
            WeaponRole.Torpedo => target.IsNavalUnit,
            WeaponRole.Gun => target.IsAirUnit || target.IsGroundUnit || target.IsSurfaceShip,
            _ => false
        };
    }

    private static bool IsWithinWeaponRange(Unit source, WeaponDefinition weapon, double x, double y, double targetAltitudeKm = 0)
    {
        var range = weapon.RangeKm;
        var horizontalDistance = Distance(source.X, source.Y, x, y);
        var altitudeDifference = targetAltitudeKm - source.AltitudeKm;
        var distance = Math.Sqrt(horizontalDistance * horizontalDistance + altitudeDifference * altitudeDifference);
        return distance <= range && distance >= Math.Min(1.5, range * 0.02);
    }

    private static double GetEngagementAltitudeKm(Unit unit)
        => unit.IsSubmerged ? -Math.Max(.01, unit.SubmergedDepthKm) : unit.AltitudeKm;

    private bool CanFactionDetect(Faction faction, Unit target) => GetBestUnitDetection(faction, target).Detected;

    private bool CanFactionDetect(Faction faction, Projectile projectile) => GetBestProjectileDetection(faction, projectile).Detected;

    /// <summary>
    /// 供雷达屏与确定性测试主动请求一次当前扫描。正常运行不需要调用它：Step 会按各雷达
    /// 的重访周期刷新，因此地图上显示的是最后观测位置，不是单位真实位置。
    /// </summary>
    public void RefreshSensorTracksNow()
    {
        InvalidateSensorTracks();
        RefreshSensorTracks(force: true);
    }

    private void InvalidateSensorTracks()
    {
        _unitTracks.Clear();
        _projectileTracks.Clear();
        foreach (var sensor in Units)
        {
            sensor.RadarLastScanSimulationSeconds = -1;
        }
    }

    private void RefreshSensorTracks(bool force)
    {
        // 正常仿真中将到期雷达分摊到多个帧，避免大量雷达同一时刻转到同一方位时冻结主线程。
        // 玩家主动请求的雷达刷新和确定性测试仍使用 force 全量扫描。
        // 正常帧按“每个可用核心最多两个传感器”分批；规模小时仍保持 8 个，以避免
        // 雷达转速不同步导致的过大航迹延迟。每部雷达的真实重访周期仍由下方条件控制。
        var maxNormalSensorScansPerRefresh = Math.Max(8, ParallelWorkerLimit * 2);
        var sensorsToScan = _sensorScanCandidates;
        sensorsToScan.Clear();
        var unitCount = Units.Count;
        var startIndex = force || unitCount == 0
            ? 0
            : Math.Clamp(_nextNormalSensorScanStartIndex, 0, unitCount - 1);
        var lastVisitedIndex = startIndex;
        for (var offset = 0; offset < unitCount; offset++)
        {
            var index = force ? offset : (startIndex + offset) % unitCount;
            lastVisitedIndex = index;
            var sensor = Units[index];
            if (!sensor.IsAlive || (sensor.DetectionKm <= 0 && !sensor.HasSonar))
            {
                continue;
            }
            var initialScan = sensor.RadarLastScanSimulationSeconds < 0;
            var updateInterval = ResolveRadarScanUpdateIntervalSeconds(sensor);
            if (!force && !initialScan && ElapsedSimulationSeconds - sensor.RadarLastScanSimulationSeconds < updateInterval)
            {
                continue;
            }
            if (!force && sensorsToScan.Count >= maxNormalSensorScansPerRefresh)
            {
                // 下一批从本次未处理的单位继续，避免大量同周期雷达下后半段永远饥饿。
                _nextNormalSensorScanStartIndex = index;
                break;
            }

            sensor.RadarLastScanSimulationSeconds = ElapsedSimulationSeconds;
            sensorsToScan.Add((sensor, initialScan));
        }
        if (!force && unitCount > 0 && sensorsToScan.Count < maxNormalSensorScansPerRefresh)
        {
            // 即便本轮没有填满配额，也向前推进起点；下一个到期周期不会固定偏向列表开头。
            _nextNormalSensorScanStartIndex = (lastVisitedIndex + 1) % unitCount;
        }

        if (sensorsToScan.Count == 0)
        {
            // 这是当前刷新周期的诊断值，不能沿用上一次并行扫描的数量；否则在雷达
            // 等待下一次转动时，界面会错误显示仍有后台扫描正在进行。
            LastSensorScanCount = 0;
            LastSensorScanUsedParallel = false;
            PruneSensorTracks();
            return;
        }

        EnsureSensorScanBufferCapacity(sensorsToScan.Count);
        LastSensorScanCount = sensorsToScan.Count;
        var useParallelScan = sensorsToScan.Count >= 2 && Units.Count + Projectiles.Count >= 8;
        LastSensorScanUsedParallel = useParallelScan;
        void ScanOne(int index)
        {
            var (sensor, initialScan) = sensorsToScan[index];
            var result = _sensorScanBuffers[index];
            result.Reset(sensor);
            var unitDetections = result.Units;
            var projectileDetections = result.Projectiles;
            foreach (var target in Units)
            {
                if (!target.IsAlive || target.Faction == sensor.Faction)
                {
                    continue;
                }
                if (!CanSearchPointThisRefresh(sensor, target.X, target.Y, force || initialScan))
                {
                    continue;
                }
                var detection = EvaluateUnitDetection(sensor, target);
                if (!detection.Detected)
                {
                    continue;
                }
                unitDetections.Add(new UnitScanDetection(target, detection));
            }

            foreach (var projectile in Projectiles)
            {
                if (!projectile.IsAlive || projectile.Faction == sensor.Faction || !IsTrackableInFlightWeapon(projectile))
                {
                    continue;
                }
                if (!CanSearchPointThisRefresh(sensor, projectile.X, projectile.Y, force || initialScan))
                {
                    continue;
                }
                var detection = EvaluateProjectileDetection(sensor, projectile);
                if (!detection.Detected)
                {
                    continue;
                }
                projectileDetections.Add(new ProjectileScanDetection(projectile, detection));
            }

        }

        // 小规模扫描留在当前线程，避免线程池调度开销；多雷达场景使用所有可用工作核心。
        var previousEwEmitters = _sensorScanEwEmitters;
        _sensorScanEwEmitterScratch.Clear();
        foreach (var unit in Units)
        {
            if (unit.IsAlive && unit.ElectronicWarfareRadiusKm > 0 && unit.ElectronicWarfareEffect > 0)
            {
                _sensorScanEwEmitterScratch.Add(unit);
            }
        }
        _sensorScanEwEmitters = _sensorScanEwEmitterScratch;
        try
        {
            if (useParallelScan)
            {
                Parallel.For(0, sensorsToScan.Count, new ParallelOptions { MaxDegreeOfParallelism = ParallelWorkerLimit }, ScanOne);
            }
            else
            {
                for (var index = 0; index < sensorsToScan.Count; index++)
                {
                    ScanOne(index);
                }
            }
        }
        finally
        {
            _sensorScanEwEmitters = previousEwEmitters;
        }

        // 后台阶段完成后才合并航迹，保证游戏状态、存档和 UI 始终只由主线程修改。
        for (var resultIndex = 0; resultIndex < sensorsToScan.Count; resultIndex++)
        {
            var result = _sensorScanBuffers[resultIndex];
            if (result.Sensor is not { } resultSensor)
            {
                continue;
            }
            foreach (var entry in result.Units)
            {
                var key = (resultSensor.Faction, entry.Target.Id);
                if (!_unitTracks.TryGetValue(key, out var existing)
                    || existing.Detection.Sensor?.Id == resultSensor.Id
                    || IsBetterDetection(entry.Detection, existing.Detection)
                    || ElapsedSimulationSeconds - existing.SeenSimulationSeconds > ResolveRadarTrackRetentionSeconds(resultSensor))
                {
                    _unitTracks[key] = new UnitTrack(entry.Detection, ElapsedSimulationSeconds, entry.Target.X, entry.Target.Y, entry.Target.AltitudeKm);
                }
            }

            foreach (var entry in result.Projectiles)
            {
                var key = (resultSensor.Faction, entry.Target.Id);
                if (!_projectileTracks.TryGetValue(key, out var existing)
                    || existing.Detection.Sensor?.Id == resultSensor.Id
                    || IsBetterDetection(entry.Detection, existing.Detection)
                    || ElapsedSimulationSeconds - existing.SeenSimulationSeconds > ResolveRadarTrackRetentionSeconds(resultSensor))
                {
                    _projectileTracks[key] = new ProjectileTrack(entry.Detection, ElapsedSimulationSeconds, entry.Target.X, entry.Target.Y, entry.Target.AltitudeKm);
                }
            }
        }

        PruneSensorTracks();
    }

    private void EnsureSensorScanBufferCapacity(int requiredCount)
    {
        if (_sensorScanBuffers.Length >= requiredCount)
        {
            return;
        }

        var newLength = Math.Max(requiredCount, Math.Max(8, _sensorScanBuffers.Length * 2));
        var expanded = new SensorScanBuffer[newLength];
        Array.Copy(_sensorScanBuffers, expanded, _sensorScanBuffers.Length);
        for (var index = _sensorScanBuffers.Length; index < expanded.Length; index++)
        {
            expanded[index] = new SensorScanBuffer();
        }
        _sensorScanBuffers = expanded;
    }

    private void PruneSensorTracks()
    {
        _aliveUnitIdsScratch.Clear();
        foreach (var unit in Units)
        {
            if (unit.IsAlive)
            {
                _aliveUnitIdsScratch.Add(unit.Id);
            }
        }

        _staleUnitTrackKeys.Clear();
        foreach (var entry in _unitTracks)
        {
            if (!_aliveUnitIdsScratch.Contains(entry.Key.TargetId) || !IsTrackFresh(entry.Value))
            {
                _staleUnitTrackKeys.Add(entry.Key);
            }
        }
        foreach (var key in _staleUnitTrackKeys)
        {
            _unitTracks.Remove(key);
        }

        _aliveProjectileIdsScratch.Clear();
        foreach (var projectile in Projectiles)
        {
            if (projectile.IsAlive)
            {
                _aliveProjectileIdsScratch.Add(projectile.Id);
            }
        }

        _staleProjectileTrackKeys.Clear();
        foreach (var entry in _projectileTracks)
        {
            if (!_aliveProjectileIdsScratch.Contains(entry.Key.TargetId) || !IsTrackFresh(entry.Value))
            {
                _staleProjectileTrackKeys.Add(entry.Key);
            }
        }
        foreach (var key in _staleProjectileTrackKeys)
        {
            _projectileTracks.Remove(key);
        }
    }

    private bool IsTrackFresh(UnitTrack track)
        => track.Detection.Sensor is { IsAlive: true } sensor
            && ElapsedSimulationSeconds - track.SeenSimulationSeconds <= ResolveRadarTrackRetentionSeconds(sensor);

    private bool IsTrackFresh(ProjectileTrack track)
        => track.Detection.Sensor is { IsAlive: true } sensor
            && ElapsedSimulationSeconds - track.SeenSimulationSeconds <= ResolveRadarTrackRetentionSeconds(sensor);

    private UnitTrack? GetUsableUnitTrack(Faction faction, Unit target, SensorDetection assessment)
    {
        if (assessment.IsPassiveRwr || !_unitTracks.TryGetValue((faction, target.Id), out var track) || !IsTrackFresh(track))
        {
            return null;
        }
        return track.Detection.Sensor?.Id == assessment.Sensor?.Id ? track : null;
    }

    private ProjectileTrack? GetUsableProjectileTrack(Faction faction, Projectile target, SensorDetection assessment)
    {
        if (assessment.IsPassiveRwr || !_projectileTracks.TryGetValue((faction, target.Id), out var track) || !IsTrackFresh(track))
        {
            return null;
        }
        return track.Detection.Sensor?.Id == assessment.Sensor?.Id ? track : null;
    }

    private SensorDetection GetBestUnitDetection(Faction faction, Unit target)
    {
        var cacheKey = (faction, target.Id);
        if (_stepQueryCache is { } cache && cache.UnitDetections.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var best = _unitTracks.TryGetValue((faction, target.Id), out var track) && IsTrackFresh(track)
            ? track.Detection
            : SensorDetection.None;

        // RWR 是被动截获器而非普通搜索雷达。只有威胁库能识别到具体辐射源型号时，
        // 才允许把敌方雷达/火控节点作为地图目标发现；普通告警不会泄露敌雷达位置或型号。
        foreach (var receiver in Units.Where(unit => unit.IsAlive && unit.Faction == faction && unit.HasRwr))
        {
            var candidate = EvaluateRwrEmitterDetection(receiver, target);
            if (candidate.Detected && IsBetterDetection(candidate, best))
            {
                best = candidate;
            }
        }

        if (_stepQueryCache is { } activeCache)
        {
            activeCache.UnitDetections[cacheKey] = best;
        }
        return best;
    }

    private SensorDetection GetBestProjectileDetection(Faction faction, Projectile projectile)
    {
        var cacheKey = (faction, projectile.Id);
        if (_stepQueryCache is { } cache && cache.ProjectileDetections.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var result = _projectileTracks.TryGetValue((faction, projectile.Id), out var track) && IsTrackFresh(track)
            ? track.Detection
            : SensorDetection.None;
        if (_stepQueryCache is { } activeCache)
        {
            activeCache.ProjectileDetections[cacheKey] = result;
        }
        return result;
    }

    private static bool IsBetterDetection(SensorDetection candidate, SensorDetection current)
    {
        return !current.Detected
            || candidate.Detail > current.Detail
            || candidate.Detail == current.Detail && candidate.Quality > current.Quality;
    }

    private bool CanUnitDetect(Unit sensor, Unit target)
        => _unitTracks.TryGetValue((sensor.Faction, target.Id), out var track)
            && track.Detection.Sensor?.Id == sensor.Id
            && IsTrackFresh(track);

    private bool CanDetectProjectile(Unit sensor, Projectile projectile)
        => _projectileTracks.TryGetValue((sensor.Faction, projectile.Id), out var track)
            && track.Detection.Sensor?.Id == sensor.Id
            && IsTrackFresh(track);

    private SensorDetection EvaluateUnitDetection(Unit sensor, Unit target)
    {
        if (!sensor.IsAlive || !target.IsAlive)
        {
            return SensorDetection.None;
        }

        var sonar = EvaluateSonarDetection(sensor, target);
        // 潜艇下潜后不再给雷达一个“贴海面目标”的替代回波；只有声纳接触才可供交战。
        if (target.IsSubmerged)
        {
            return sonar;
        }

        if (sensor.DetectionKm <= 0)
        {
            return sonar;
        }

        // 固定翼/直升机机载雷达不再默认全向：仅能在本机雷达给定的前向方位扇区内搜索。
        // 预警机等旋转天线平台可在目录中显式给出 360° 覆盖。
        if (sensor.IsAirUnit && !IsWithinSensorAzimuth(sensor, target.X, target.Y))
        {
            return sonar;
        }

        var profile = GetRadarProfile(sensor);
        var distance = Distance(sensor.X, sensor.Y, target.X, target.Y);
        var targetAltitudeKm = target.IsAirUnit ? Math.Max(.02, target.AltitudeKm) : .02;
        var signatureFactor = Math.Clamp(.48 + target.SignatureScale * .095, .45, 1.25);
        var altitudeFactor = AltitudeDetectionFactor(profile.Band, targetAltitudeKm, target.IsAirUnit);
        var terrainFactor = TerrainDetectionFactor(sensor, target);
        var weather = GetWeatherExposureAlongLine(sensor.X, sensor.Y, target.X, target.Y);
        var weatherFactor = WeatherRadarFactor(profile.Band, weather);
        RadarRayBundlePresentation? rayBundle = null;
        var effectiveRange = sensor.DetectionKm
            * profile.DetectionMultiplier
            * signatureFactor
            * LowObservableResponse(profile.Band, target.SignatureScale)
            * ElectronicCounterCountermeasureFactor(profile, target)
            * altitudeFactor
            * terrainFactor
            * weatherFactor;

        if (profile.IsOverTheHorizon)
        {
            // 短波超视距台站的近距盲区是地图尺度化参数；它不使用常规直视地平线，
            // 但对低空目标的传播/杂波惩罚仍由高度因子反映。
            if (distance < profile.MinimumTrackRangeKm)
            {
                return sonar;
            }
        }
        else
        {
            // 常规雷达不再以一根中心直线决定可见性。小型线束会分别抽样上下偏置直达束，
            // 再检查陆地/水面的近地反射候选束；反射仍必须有两段未被地形遮挡的路径。
            rayBundle = EvaluateRadarRayBundle(sensor, target.X, target.Y, targetAltitudeKm, target.IsAirUnit, profile);
            if (!rayBundle.HasUsableReturn)
            {
                return sonar;
            }
            effectiveRange *= RadarRayBundleRangeFactor(rayBundle);
            var horizon = RadarHorizonKm(sensor, target.X, target.Y, targetAltitudeKm, target.IsAirUnit, profile.AntennaHeightMeters);
            effectiveRange = Math.Min(effectiveRange, horizon);
        }

        if (distance > Math.Max(.5, effectiveRange))
        {
            return sonar;
        }

        var quality = ContactQuality(profile, distance, effectiveRange, targetAltitudeKm, target.SignatureScale, target.HasEcm, 1 - ElectronicWarfareScreeningFactor(target))
            * Math.Clamp(.72 + terrainFactor * .20 + weatherFactor * .18, .48, 1.08);
        if (rayBundle is not null)
        {
            quality *= RadarRayBundleQualityFactor(rayBundle);
        }
        var radar = new SensorDetection(true, DetailFromQuality(ResolveRecognitionCapability(sensor), quality), quality, profile.Band, sensor, false);
        return sonar.Detected && IsBetterDetection(sonar, radar) ? sonar : radar;
    }

    private SensorDetection EvaluateSonarDetection(Unit sensor, Unit target)
    {
        if (!sensor.HasSonar || !sensor.IsNavalUnit || !target.IsNavalUnit
            || !IsNavigableWater(sensor.X, sensor.Y) || !IsNavigableWater(target.X, target.Y))
        {
            return SensorDetection.None;
        }

        var distance = Distance(sensor.X, sensor.Y, target.X, target.Y);
        var weather = GetWeatherExposureAlongLine(sensor.X, sensor.Y, target.X, target.Y);
        // 海况、暴雨和风暴会抬升背景噪声；树林/陆地没有被当作水声传播介质。
        var seaStateFactor = Math.Clamp(1 - weather.Storm * .27 - weather.Rain * .08, .58, 1.0);
        var targetNoise = Math.Clamp(.50 + target.SonarSignatureScale * .19 + (target.IsSurfaceShip ? .13 : 0), .42, 1.30);
        var passiveRange = sensor.PassiveSonarDetectionKm * targetNoise * seaStateFactor;
        var activeRange = sensor.ActiveSonarDetectionKm * Math.Clamp(.78 + target.SonarSignatureScale * .12, .68, 1.10) * seaStateFactor;
        var active = activeRange > 0 && distance <= activeRange;
        var passive = passiveRange > 0 && distance <= passiveRange;
        if (!active && !passive)
        {
            return SensorDetection.None;
        }

        var range = active ? activeRange : passiveRange;
        var quality = Math.Clamp(.28 + (1 - distance / Math.Max(1, range)) * (active ? .62 : .42)
                                 + (target.IsSurfaceShip ? .08 : 0), .22, .92);
        var detail = active
            ? DetailFromQuality(RadarRecognitionCapability.Classify, quality)
            : quality >= .70 ? RadarContactDetail.Classified : RadarContactDetail.Track;
        return new SensorDetection(true, detail, quality, RadarBand.None, sensor, false, true);
    }

    private SensorDetection EvaluateProjectileDetection(Unit sensor, Projectile projectile)
    {
        if (sensor.DetectionKm <= 0 || !sensor.IsAlive || !projectile.IsAlive)
        {
            return SensorDetection.None;
        }

        if (sensor.IsAirUnit && !IsWithinSensorAzimuth(sensor, projectile.X, projectile.Y))
        {
            return SensorDetection.None;
        }

        var profile = GetRadarProfile(sensor);
        var distance = Distance(sensor.X, sensor.Y, projectile.X, projectile.Y);
        var altitudeKm = Math.Max(.02, projectile.AltitudeKm);
        var warheadFactor = Math.Clamp(.70 + Math.Log10(Math.Max(10, projectile.Weapon.WarheadKg)) * .18, .72, 1.18);
        var altitudeFactor = AltitudeDetectionFactor(profile.Band, altitudeKm, true);
        var terrainFactor = TerrainDetectionFactor(sensor, projectile.X, projectile.Y, altitudeKm, airborne: true);
        var weather = GetWeatherExposureAlongLine(sensor.X, sensor.Y, projectile.X, projectile.Y);
        var weatherFactor = WeatherRadarFactor(profile.Band, weather);
        RadarRayBundlePresentation? rayBundle = null;
        var effectiveRange = sensor.DetectionKm * profile.DetectionMultiplier * profile.ProjectileResponse * warheadFactor * altitudeFactor * terrainFactor * weatherFactor;

        if (profile.IsOverTheHorizon)
        {
            if (distance < profile.MinimumTrackRangeKm)
            {
                return SensorDetection.None;
            }
        }
        else
        {
            rayBundle = EvaluateRadarRayBundle(sensor, projectile.X, projectile.Y, altitudeKm, true, profile);
            if (!rayBundle.HasUsableReturn)
            {
                return SensorDetection.None;
            }
            effectiveRange *= RadarRayBundleRangeFactor(rayBundle);
            effectiveRange = Math.Min(effectiveRange, RadarHorizonKm(sensor, projectile.X, projectile.Y, altitudeKm, true, profile.AntennaHeightMeters));
        }

        if (distance > Math.Max(.5, effectiveRange))
        {
            return SensorDetection.None;
        }

        var quality = ContactQuality(profile, distance, effectiveRange, altitudeKm, Math.Max(1, projectile.Weapon.WarheadKg / 120), false, 0)
            * Math.Clamp(.72 + terrainFactor * .20 + weatherFactor * .18, .48, 1.08);
        if (rayBundle is not null)
        {
            quality *= RadarRayBundleQualityFactor(rayBundle);
        }
        return new SensorDetection(true, DetailFromQuality(ResolveRecognitionCapability(sensor), quality), quality, profile.Band, sensor, false);
    }

    private SensorDetection EvaluateRwrEmitterDetection(Unit receiver, Unit emitter)
    {
        if (!receiver.HasRwr || receiver.RwrEmitterRecognition != RwrEmitterRecognition.Model || !IsRwrDiscoverableEmitter(emitter))
        {
            return SensorDetection.None;
        }

        var band = ResolveRadarBand(emitter);
        if (!CanRwrReceiveEmission(receiver, emitter.X, emitter.Y, emitter.AltitudeKm, band, RwrThreatStage.RadarTrack, allowSearchEmission: true))
        {
            return SensorDetection.None;
        }

        var distance = Distance(receiver.X, receiver.Y, emitter.X, emitter.Y);
        var quality = Math.Clamp(.68 + (1 - distance / Math.Max(1, receiver.RwrDetectionKm)) * .24, .68, .92);
        return new SensorDetection(true, RadarContactDetail.Identified, quality, band, receiver, true);
    }

    private static bool IsRwrDiscoverableEmitter(Unit emitter)
    {
        if (!emitter.IsAlive || emitter.DetectionKm <= 0)
        {
            return false;
        }

        return emitter.Definition.Kind == UnitKind.Radar
            || (emitter.Definition.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam or UnitKind.Spaag
                && (emitter.RadarLockSeconds > .05 || emitter.ManualTargetId.HasValue));
    }

    /// <summary>
    /// 返回本机 RWR 实际能接收的威胁告警。频段、接收弧、接收距离、雷达地平线和
    /// 方位能力均会先于规避/干扰弹逻辑进行判定。
    /// </summary>
    public IReadOnlyList<RwrThreatContact> GetRwrThreats(Unit receiver)
    {
        if (!receiver.IsAlive || !receiver.IsAirUnit || !receiver.HasRwr)
        {
            return [];
        }

        List<RwrThreatContact> threats;
        if (_stepQueryCache is { } cache)
        {
            if (!cache.RwrThreatsByReceiver.TryGetValue(receiver.Id, out threats!))
            {
                threats = [];
                cache.RwrThreatsByReceiver[receiver.Id] = threats;
            }
            else if (cache.RwrThreatsCalculatedReceivers.Contains(receiver.Id))
            {
                // 同一切片内已经计算过，发射/移动/命中率读取的是同一时刻的状态。
                return threats;
            }
            cache.RwrThreatsCalculatedReceivers.Add(receiver.Id);
        }
        else
        {
            threats = [];
        }
        foreach (var emitter in Units)
        {
            if (!emitter.IsAlive || emitter.Faction == receiver.Faction)
            {
                continue;
            }

            var incomingRadarMissile = FindNearestIncomingRadarMissile(emitter, receiver);
            var isTracking = emitter.RadarLockTargetId == receiver.Id && emitter.RadarLockSeconds > .05;
            if (!isTracking && incomingRadarMissile is null)
            {
                continue;
            }

            var stage = incomingRadarMissile is null ? RwrThreatStage.RadarTrack : RwrThreatStage.RadarMissileGuidance;
            var emissionX = incomingRadarMissile?.X ?? emitter.X;
            var emissionY = incomingRadarMissile?.Y ?? emitter.Y;
            var emissionAltitude = incomingRadarMissile?.AltitudeKm ?? emitter.AltitudeKm;
            var band = incomingRadarMissile is null
                ? ResolveRadarBand(emitter)
                : ResolveRadarGuidanceBand(incomingRadarMissile.Weapon, emitter);
            if (!CanRwrReceiveEmission(receiver, emissionX, emissionY, emissionAltitude, band, stage, allowSearchEmission: false))
            {
                continue;
            }

            threats.Add(CreateRwrThreatContact(receiver, emitter, incomingRadarMissile, band, stage, emissionX, emissionY));
        }

        threats.Sort(RwrThreatComparison);
        return threats;
    }

    private Projectile? FindNearestIncomingRadarMissile(Unit emitter, Unit receiver)
    {
        IEnumerable<Projectile> candidates;
        if (_stepQueryCache is { } cache)
        {
            // BeginStepQueryCache 已索引全部在途雷达制导弹，且本切片新发射的导弹会
            // 由 Launch 立即加入索引。因此没有键即代表该发射源没有指向本机的此类导弹，
            // 不应再为每个敌方辐射源线性扫描整个 Projectiles 列表。
            if (!cache.RadarGuidedMissiles.TryGetValue((emitter.Id, receiver.Id), out var indexed))
            {
                return null;
            }
            candidates = indexed;
        }
        else
        {
            candidates = Projectiles;
        }

        Projectile? nearest = null;
        var nearestDistance = double.MaxValue;
        foreach (var projectile in candidates)
        {
            if (!projectile.IsAlive || projectile.SourceUnitId != emitter.Id || projectile.TargetUnitId != receiver.Id || !UsesRadarGuidance(projectile.Weapon))
            {
                continue;
            }

            var distance = Distance(receiver.X, receiver.Y, projectile.X, projectile.Y);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = projectile;
            }
        }

        return nearest;
    }

    private RwrThreatContact? GetBestRwrThreat(Unit receiver)
    {
        RwrThreatContact? best = null;
        foreach (var threat in GetRwrThreats(receiver))
        {
            if (best is null || threat.HitChanceFactor < best.HitChanceFactor)
            {
                best = threat;
            }
        }
        return best;
    }

    private static RwrThreatContact CreateRwrThreatContact(Unit receiver, Unit emitter, Projectile? projectile, RadarBand band, RwrThreatStage stage, double emissionX, double emissionY)
    {
        var identified = receiver.RwrEmitterRecognition == RwrEmitterRecognition.Model;
        var bearing = NormalizeBearing(Math.Atan2(emissionY - receiver.Y, emissionX - receiver.X) * 180 / Math.PI);
        var displayedBearing = receiver.RwrBearingResolution == RwrBearingResolution.MissileWarningOnly
            ? (double?)null
            : QuantizeRwrBearing(bearing, receiver.RwrBearingResolution);
        var label = identified
            ? emitter.Label
            : receiver.RwrEmitterRecognition == RwrEmitterRecognition.Category
                ? $"{DescribeRwrEmitterCategory(emitter)}"
                : stage == RwrThreatStage.RadarMissileGuidance ? "未知雷达导弹告警" : "未知雷达锁定";
        var (hitChanceFactor, evasionSpeedMultiplier) = RwrReactionModifiers(receiver.RwrBearingResolution);
        return new RwrThreatContact(
            label,
            band,
            stage,
            displayedBearing,
            receiver.RwrBearingResolution,
            identified,
            identified ? emitter.Id : null,
            projectile?.Id,
            hitChanceFactor,
            evasionSpeedMultiplier);
    }

    private bool CanRwrReceiveEmission(Unit receiver, double emissionX, double emissionY, double emissionAltitudeKm, RadarBand band, RwrThreatStage stage, bool allowSearchEmission)
    {
        if (!receiver.HasRwr || receiver.RwrDetectionKm <= 0 || receiver.RwrBearingResolution == RwrBearingResolution.None)
        {
            return false;
        }

        if (receiver.RwrBearingResolution == RwrBearingResolution.MissileWarningOnly && allowSearchEmission)
        {
            return false;
        }

        if (!receiver.RwrDetectableBands.Contains(band))
        {
            return false;
        }

        var distance = Distance(receiver.X, receiver.Y, emissionX, emissionY);
        var weatherFactor = WeatherRadarFactor(band, GetWeatherExposureAlongLine(receiver.X, receiver.Y, emissionX, emissionY));
        if (distance > receiver.RwrDetectionKm * Math.Clamp(.82 + weatherFactor * .18, .78, 1.0) || !IsWithinRwrCoverage(receiver, emissionX, emissionY))
        {
            return false;
        }

        // 被动接收也受直视传播限制；HF 超视距辐射源在本模型中免除此限。
        if (band != RadarBand.Hf)
        {
            var receiverHeightKm = receiver.IsAirUnit ? Math.Max(.02, receiver.AltitudeKm) : .02;
            var emitterAntennaHeight = GetRwrEmitterAntennaHeightMeters(band);
            var emittingHeight = Math.Max(emitterAntennaHeight, emissionAltitudeKm * 1000);
            if (distance > RadioHorizonKm(emittingHeight, receiverHeightKm * 1000))
            {
                return false;
            }
            if (TerrainBlocksLineOfSight(receiver, emissionX, emissionY, emissionAltitudeKm, true, GetRwrEmitterAntennaHeightMeters(band)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsWithinRwrCoverage(Unit receiver, double emissionX, double emissionY)
    {
        var coverage = Math.Clamp(receiver.RwrCoverageDegrees, 0, 360);
        if (coverage >= 359.9)
        {
            return true;
        }
        if (coverage <= 0)
        {
            return false;
        }

        var bearing = NormalizeBearing(Math.Atan2(emissionY - receiver.Y, emissionX - receiver.X) * 180 / Math.PI);
        var delta = NormalizeSignedBearing(bearing - receiver.HeadingDegrees);
        return Math.Abs(delta) <= coverage / 2;
    }

    private static double GetRwrEmitterAntennaHeightMeters(RadarBand band) => band switch
    {
        RadarBand.Hf => 35,
        RadarBand.Vhf => 28,
        RadarBand.Uhf or RadarBand.L => 24,
        RadarBand.S => 18,
        RadarBand.C or RadarBand.X => 13,
        RadarBand.Ku => 12,
        _ => 12
    };

    private static double RadioHorizonKm(double firstHeightMeters, double secondHeightMeters)
        => 4.12 * (Math.Sqrt(Math.Max(1, firstHeightMeters)) + Math.Sqrt(Math.Max(1, secondHeightMeters))) * 1.07;

    private static double QuantizeRwrBearing(double bearing, RwrBearingResolution resolution)
    {
        var sectors = resolution switch
        {
            RwrBearingResolution.FourDirections => 4,
            RwrBearingResolution.TwelveDirections => 12,
            RwrBearingResolution.TwentyFourDirections => 24,
            _ => 0
        };
        if (sectors == 0 || resolution == RwrBearingResolution.AllAspect)
        {
            return bearing;
        }

        var step = 360.0 / sectors;
        return NormalizeBearing(Math.Round(bearing / step) * step);
    }

    private static (double HitChanceFactor, double EvasionSpeedMultiplier) RwrReactionModifiers(RwrBearingResolution resolution) => resolution switch
    {
        RwrBearingResolution.MissileWarningOnly => (.94, .86),
        RwrBearingResolution.FourDirections => (.88, .78),
        RwrBearingResolution.TwelveDirections => (.81, .72),
        RwrBearingResolution.TwentyFourDirections => (.76, .67),
        RwrBearingResolution.AllAspect => (.71, .62),
        _ => (1.0, 1.0)
    };

    private static string DescribeRwrEmitterCategory(Unit emitter) => emitter.Definition.Kind switch
    {
        UnitKind.Radar => "雷达预警辐射源",
        UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam => "地面防空火控辐射源",
        UnitKind.Spaag => "近程防空火控辐射源",
        UnitKind.Aircraft or UnitKind.Helicopter => "机载雷达辐射源",
        _ => "未知雷达辐射源"
    };

    private static bool UsesRadarGuidance(WeaponDefinition weapon)
        => weapon.Guidance.Contains("雷达", StringComparison.Ordinal);

    private static RadarBand ResolveRadarGuidanceBand(WeaponDefinition weapon, Unit emitter)
    {
        if (weapon.Guidance.Contains("Ka", StringComparison.OrdinalIgnoreCase))
        {
            return RadarBand.Ku;
        }

        return weapon.Guidance.Contains("主动", StringComparison.Ordinal)
            ? RadarBand.X
            : ResolveRadarBand(emitter);
    }

    private sealed record RadarBandProfile(
        RadarBand Band,
        double DetectionMultiplier,
        double JamResistance,
        double Resolution,
        double AntennaHeightMeters,
        bool IsOverTheHorizon,
        double MinimumTrackRangeKm,
        double ProjectileResponse);

    private sealed record TerrainRayPath(bool Clear, double Clutter);

    private sealed record ReflectionRay(bool Returned, double Strength, double Clutter)
    {
        public static readonly ReflectionRay None = new(false, 0, 0);
    }

    private static RadarBand ResolveRadarBand(Unit sensor)
    {
        if (sensor.Definition.RadarBand != RadarBand.None)
        {
            return sensor.Definition.RadarBand;
        }

        return sensor.Definition.Kind switch
        {
            UnitKind.ElectronicWarfare => RadarBand.Uhf,
            UnitKind.Aircraft or UnitKind.Helicopter => RadarBand.X,
            UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam or UnitKind.Spaag => RadarBand.X,
            _ => RadarBand.S
        };
    }

    private static RadarRecognitionCapability ResolveRecognitionCapability(Unit sensor)
    {
        // 电子支援系统可报告存在与大致方位，但不会在本模型中替代 IFF/目标识别链路。
        return sensor.Definition.Kind is UnitKind.ElectronicWarfare or UnitKind.Headquarters or UnitKind.Airport
            ? RadarRecognitionCapability.TrackOnly
            : sensor.Definition.RadarRecognition;
    }

    private static RadarBandProfile GetRadarProfile(Unit sensor)
    {
        return ResolveRadarBand(sensor) switch
        {
            RadarBand.Hf => new(RadarBand.Hf, .92, .65, .08, 35, true, 90, .78),
            RadarBand.Vhf => new(RadarBand.Vhf, 1.00, .55, .18, 28, false, 0, .94),
            RadarBand.Uhf => new(RadarBand.Uhf, .98, .45, .26, 25, false, 0, 1.02),
            RadarBand.L => new(RadarBand.L, 1.00, .40, .32, 24, false, 0, 1.04),
            RadarBand.S => new(RadarBand.S, 1.00, .20, .40, 18, false, 0, 1.10),
            RadarBand.C => new(RadarBand.C, .96, .20, .50, 14, false, 0, 1.12),
            RadarBand.X => new(RadarBand.X, .95, .25, .62, 13, false, 0, 1.18),
            RadarBand.Ku => new(RadarBand.Ku, .90, .18, .72, 12, false, 0, 1.16),
            _ => new(RadarBand.None, 1.00, .30, .34, 12, false, 0, 1.00)
        };
    }

    private static double ResolveRadarAzimuthDegrees(Unit sensor)
    {
        if (sensor.Definition.RadarAzimuthDegrees > 0)
        {
            return Math.Clamp(sensor.Definition.RadarAzimuthDegrees, 5, 360);
        }

        // 机载火控/搜索雷达默认是前向扇区，而非把整张战略地图当作全向传感器。
        return sensor.IsAirUnit ? 120 : 360;
    }

    private static double ResolveRadarBeamWidthDegrees(Unit sensor)
    {
        if (sensor.Definition.RadarBeamWidthDegrees > 0)
        {
            return Math.Clamp(sensor.Definition.RadarBeamWidthDegrees, 3, ResolveRadarAzimuthDegrees(sensor));
        }

        if (sensor.IsAirUnit)
        {
            return ResolveRadarAzimuthDegrees(sensor);
        }

        return sensor.Definition.Kind switch
        {
            UnitKind.Spaag => 55,
            UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam => 34,
            _ => ResolveRadarBand(sensor) switch
            {
                RadarBand.Hf => 20,
                RadarBand.Vhf => 24,
                RadarBand.Uhf or RadarBand.L => 28,
                RadarBand.S => 32,
                RadarBand.C or RadarBand.X => 38,
                _ => 30
            }
        };
    }

    /// <summary>地面雷达完成一圈扫描的游戏化周期；机载雷达在其前向扇区内按更短的重访周期更新。</summary>
    private static double ResolveRadarRotationPeriodSeconds(Unit sensor)
    {
        if (sensor.Definition.RadarRotationPeriodSeconds > 0)
        {
            return Math.Clamp(sensor.Definition.RadarRotationPeriodSeconds, .25, 30);
        }
        if (sensor.IsAirUnit)
        {
            return sensor.Definition.DetectionKm >= 400 ? 1.4 : .85;
        }
        if (sensor.Definition.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam)
        {
            return 3.0;
        }
        if (sensor.Definition.Kind == UnitKind.Spaag)
        {
            return 1.7;
        }
        return ResolveRadarBand(sensor) switch
        {
            RadarBand.Hf => 14,
            RadarBand.Vhf => 9,
            RadarBand.Uhf => 7,
            RadarBand.L => 6,
            RadarBand.S => 5,
            RadarBand.C => 4,
            RadarBand.X or RadarBand.Ku => 3,
            _ => 6
        };
    }

    private static double ResolveRadarScanUpdateIntervalSeconds(Unit sensor)
    {
        var rotation = ResolveRadarRotationPeriodSeconds(sensor);
        if (sensor.IsAirUnit)
        {
            return Math.Clamp(rotation, .25, 1.4);
        }
        var beamFraction = ResolveRadarBeamWidthDegrees(sensor) / Math.Max(1, ResolveRadarAzimuthDegrees(sensor));
        return Math.Clamp(rotation * beamFraction * .82, .20, 1.20);
    }

    private static double ResolveRadarTrackRetentionSeconds(Unit sensor)
        => Math.Clamp(ResolveRadarRotationPeriodSeconds(sensor) * 1.35 + ResolveRadarScanUpdateIntervalSeconds(sensor), 2.0, 35.0);

    private bool CanSearchPointThisRefresh(Unit sensor, double targetX, double targetY, bool force)
    {
        // 舰载/潜艇声纳以本舰周围水体为搜索域，不沿用旋转雷达的窄波束扫描门；
        // 声纳接触仍会在各传感器的刷新周期内更新，而不是每帧读取真值。
        if (sensor.HasSonar && sensor.IsNavalUnit)
        {
            return true;
        }
        if (sensor.IsAirUnit)
        {
            return IsWithinSensorAzimuth(sensor, targetX, targetY);
        }
        if (force)
        {
            return true;
        }

        var azimuth = ResolveRadarAzimuthDegrees(sensor);
        if (azimuth >= 359.9)
        {
            azimuth = 360;
        }
        var sweepStart = NormalizeBearing(sensor.HeadingDegrees - azimuth / 2);
        var phaseOffset = ((sensor.Id * 47) % 360) / 360.0;
        var phase = (ElapsedSimulationSeconds / Math.Max(.25, ResolveRadarRotationPeriodSeconds(sensor)) + phaseOffset) % 1.0;
        var beamBearing = NormalizeBearing(sweepStart + phase * azimuth);
        var bearing = NormalizeBearing(Math.Atan2(targetY - sensor.Y, targetX - sensor.X) * 180 / Math.PI);
        return Math.Abs(NormalizeSignedBearing(bearing - beamBearing)) <= ResolveRadarBeamWidthDegrees(sensor) / 2;
    }

    private static bool IsWithinSensorAzimuth(Unit sensor, double targetX, double targetY)
    {
        var azimuth = ResolveRadarAzimuthDegrees(sensor);
        if (azimuth >= 359.9)
        {
            return true;
        }
        var bearing = NormalizeBearing(Math.Atan2(targetY - sensor.Y, targetX - sensor.X) * 180 / Math.PI);
        return Math.Abs(NormalizeSignedBearing(bearing - sensor.HeadingDegrees)) <= azimuth / 2;
    }

    private static double LowObservableResponse(RadarBand band, double signatureScale)
    {
        var lowObservable = Math.Clamp((1.6 - signatureScale) / 1.6, 0, 1);
        return band switch
        {
            // 米波/分米波通常能缓解部分低可探测外形优势，但分辨率并不因此等价于火控识别。
            RadarBand.Hf => 1.00 + lowObservable * .10,
            RadarBand.Vhf => 1.00 + lowObservable * .35,
            RadarBand.Uhf => 1.00 + lowObservable * .16,
            RadarBand.L => 1.00 + lowObservable * .06,
            RadarBand.S => 1.00 - lowObservable * .15,
            RadarBand.C => 1.00 - lowObservable * .20,
            RadarBand.X => 1.00 - lowObservable * .30,
            RadarBand.Ku => 1.00 - lowObservable * .35,
            _ => 1.00 - lowObservable * .10
        };
    }

    private static double AltitudeDetectionFactor(RadarBand band, double altitudeKm, bool airborne)
    {
        if (!airborne)
        {
            return .62;
        }

        return band switch
        {
            RadarBand.Hf => Math.Clamp(.50 + altitudeKm * .055, .45, 1.02),
            RadarBand.Vhf => Math.Clamp(.38 + altitudeKm * .090, .32, 1.20),
            RadarBand.Uhf => Math.Clamp(.48 + altitudeKm * .075, .42, 1.18),
            RadarBand.L => Math.Clamp(.52 + altitudeKm * .070, .46, 1.18),
            RadarBand.S => Math.Clamp(.58 + altitudeKm * .065, .50, 1.20),
            RadarBand.C => Math.Clamp(.58 + altitudeKm * .060, .50, 1.16),
            // 低空仍受地平线和杂波约束，但近距火控雷达不应把可见的低空直升机全部判为不可探测。
            RadarBand.X => Math.Clamp(.72 + altitudeKm * .045, .60, 1.14),
            RadarBand.Ku => Math.Clamp(.62 + altitudeKm * .045, .56, 1.08),
            _ => Math.Clamp(.55 + altitudeKm * .060, .48, 1.15)
        };
    }

    private double ElectronicCounterCountermeasureFactor(RadarBandProfile profile, Unit target)
    {
        var activeJamming = 1 - ElectronicWarfareScreeningFactor(target);
        var selfProtection = target.HasEcm ? .30 : 0;
        var interference = Math.Clamp(activeJamming + selfProtection, 0, .75);
        return Math.Clamp(1 - interference * (1 - profile.JamResistance), .40, 1.0);
    }

    private static double SmoothZoneInfluence(double normalizedDistance)
    {
        var normalized = Math.Clamp(normalizedDistance, 0, 1);
        return Math.Clamp(1 - normalized * normalized, 0, 1);
    }

    private WeatherExposure GetWeatherExposureAlongLine(double startX, double startY, double endX, double endY)
    {
        if (WeatherZones.Count == 0)
        {
            return WeatherExposure.Clear;
        }

        const int samples = 7;
        var rain = 0d;
        var fog = 0d;
        var storm = 0d;
        var snow = 0d;
        for (var sample = 0; sample < samples; sample++)
        {
            var t = sample / (double)(samples - 1);
            var x = startX + (endX - startX) * t;
            var y = startY + (endY - startY) * t;
            var localRain = 0d;
            var localFog = 0d;
            var localStorm = 0d;
            var localSnow = 0d;
            foreach (var zone in WeatherZones)
            {
                var distance = Distance(x, y, zone.X, zone.Y);
                if (distance > zone.RadiusKm)
                {
                    continue;
                }
                var influence = zone.Intensity * SmoothZoneInfluence(distance / Math.Max(1, zone.RadiusKm));
                switch (zone.Type)
                {
                    case WeatherType.Rain:
                        localRain = Math.Max(localRain, influence);
                        break;
                    case WeatherType.HeavyRain:
                        localRain = Math.Max(localRain, Math.Min(1, influence * 1.30));
                        break;
                    case WeatherType.Fog:
                        localFog = Math.Max(localFog, influence);
                        break;
                    case WeatherType.Storm:
                        localStorm = Math.Max(localStorm, influence);
                        localRain = Math.Max(localRain, influence * .70);
                        break;
                    case WeatherType.Snow:
                        localSnow = Math.Max(localSnow, influence);
                        break;
                }
            }
            rain += localRain;
            fog += localFog;
            storm += localStorm;
            snow += localSnow;
        }
        return new WeatherExposure(
            Math.Clamp(rain / samples, 0, 1),
            Math.Clamp(fog / samples, 0, 1),
            Math.Clamp(storm / samples, 0, 1),
            Math.Clamp(snow / samples, 0, 1));
    }

    private static double WeatherRadarFactor(RadarBand band, WeatherExposure weather)
    {
        var precipitationSensitivity = band switch
        {
            RadarBand.Hf => .35,
            RadarBand.Vhf => .45,
            RadarBand.Uhf => .58,
            RadarBand.L => .68,
            RadarBand.S => .84,
            RadarBand.C => 1.00,
            RadarBand.X => 1.18,
            RadarBand.Ku => 1.34,
            _ => .85
        };
        var attenuation = weather.Rain * .14 * precipitationSensitivity
            + weather.Storm * .20 * precipitationSensitivity
            + weather.Snow * .10 * precipitationSensitivity
            + weather.Fog * (band is RadarBand.X or RadarBand.Ku ? .075 : .035)
            + weather.Storm * .06;
        return Math.Clamp(1 - attenuation, .42, 1.0);
    }

    /// <summary>
    /// 一个刻意很小的线束集合：低/中/高三条直达束，加上一条陆地和一条水面近地
    /// 反射候选束。其目的是避免单根中心线把所有边缘遮挡都二元化；不是完整的波束
    /// 传播、散射截面或多径求解。
    /// </summary>
    private RadarRayBundlePresentation EvaluateRadarRayBundle(
        Unit sensor,
        double targetX,
        double targetY,
        double targetAltitudeKm,
        bool targetAirborne,
        RadarBandProfile profile)
    {
        const int totalRayCount = 5;
        const double directWeightTotal = 2.38;
        var distance = Distance(sensor.X, sensor.Y, targetX, targetY);
        if (distance < 4)
        {
            return new RadarRayBundlePresentation(totalRayCount, 3, 0, 1, 0, 0);
        }

        // 只有真正的空白战场才能跳过采样。加载了实地 DEM 的战场即使没有额外放置
        // 圆形地形区，也必须让低/中/高三条直达束和反射束经过完整高程剖面。
        if (TerrainZones.Count == 0 && ActiveTerrainProfile is null)
        {
            return new RadarRayBundlePresentation(
                totalRayCount,
                3,
                1,
                1,
                .055 * RadarSurfaceReflectionFactor(profile.Band, water: false),
                0);
        }

        var sensorTerrain = GetTerrainAt(sensor.X, sensor.Y);
        var targetTerrain = GetTerrainAt(targetX, targetY);
        var sourceHeight = sensor.IsAirUnit
            ? Math.Max(Math.Max(.02, sensor.AltitudeKm), sensorTerrain.ElevationKm + .03)
            : sensorTerrain.ElevationKm + profile.AntennaHeightMeters / 1000.0;
        var targetHeight = targetAirborne
            ? Math.Max(Math.Max(.02, targetAltitudeKm), targetTerrain.ElevationKm + .02)
            : targetTerrain.ElevationKm + .02;
        var verticalOffset = ResolveRadarRayVerticalOffsetKm(profile.Band, distance, targetAirborne);
        var rayOffsets = new[] { -verticalOffset, 0d, verticalOffset };
        var rayWeights = new[] { .66, 1.00, .72 };
        var directReturns = 0;
        var directStrength = 0d;
        var directClutter = 0d;

        for (var index = 0; index < rayOffsets.Length; index++)
        {
            var sampledTargetHeight = Math.Max(targetTerrain.ElevationKm + .014, targetHeight + rayOffsets[index]);
            var path = TraceTerrainRay(sensor.X, sensor.Y, sourceHeight, targetX, targetY, sampledTargetHeight);
            directClutter += path.Clutter * rayWeights[index];
            if (!path.Clear)
            {
                continue;
            }

            directReturns++;
            directStrength += rayWeights[index];
        }

        var landReflection = EvaluateRadarReflectionRay(
            sensor,
            targetX,
            targetY,
            sourceHeight,
            targetHeight,
            profile,
            preferWater: false);
        var waterReflection = EvaluateRadarReflectionRay(
            sensor,
            targetX,
            targetY,
            sourceHeight,
            targetHeight,
            profile,
            preferWater: true);
        var reflectedReturns = (landReflection.Returned ? 1 : 0) + (waterReflection.Returned ? 1 : 0);
        var reflectedStrength = Math.Min(.22, landReflection.Strength + waterReflection.Strength);
        var clutter = Math.Clamp(
            directClutter / directWeightTotal
            + (landReflection.Clutter + waterReflection.Clutter) * .22,
            0,
            .72);
        return new RadarRayBundlePresentation(
            totalRayCount,
            directReturns,
            reflectedReturns,
            Math.Clamp(directStrength / directWeightTotal, 0, 1),
            reflectedStrength,
            clutter);
    }

    private static double ResolveRadarRayVerticalOffsetKm(RadarBand band, double distanceKm, bool targetAirborne)
    {
        // 公开频段的抽象化波束发散差异：低频/宽波束采样体积略大，高频火控束更集中。
        var divergence = band switch
        {
            RadarBand.Vhf => .00135,
            RadarBand.Uhf => .00115,
            RadarBand.L => .00100,
            RadarBand.S => .00086,
            RadarBand.C => .00076,
            RadarBand.X => .00066,
            RadarBand.Ku => .00056,
            _ => .00090
        };
        var cap = targetAirborne ? .18 : .07;
        return Math.Clamp(.010 + distanceKm * divergence, .012, cap);
    }

    private ReflectionRay EvaluateRadarReflectionRay(
        Unit sensor,
        double targetX,
        double targetY,
        double sourceHeight,
        double targetHeight,
        RadarBandProfile profile,
        bool preferWater)
    {
        var sensorTerrain = GetTerrainAt(sensor.X, sensor.Y);
        var targetTerrain = GetTerrainAt(targetX, targetY);
        var sourceAboveGround = Math.Max(.006, sourceHeight - sensorTerrain.ElevationKm);
        var targetAboveGround = Math.Max(.006, targetHeight - targetTerrain.ElevationKm);
        var specularFraction = sourceAboveGround / (sourceAboveGround + targetAboveGround);
        // 两个候选束在理想反射点两侧做极小偏移，用于表现有限的俯仰采样而非全图铺开射线。
        var fraction = Math.Clamp(specularFraction + (preferWater ? .045 : -.045), .025, .975);
        var bounceX = sensor.X + (targetX - sensor.X) * fraction;
        var bounceY = sensor.Y + (targetY - sensor.Y) * fraction;
        var bounceTerrain = GetTerrainAt(bounceX, bounceY);
        var isWater = bounceTerrain.WaterCoverage >= .45;
        if (isWater != preferWater || !isWater && bounceTerrain.ForestDensity > .58)
        {
            return ReflectionRay.None;
        }

        var bounceHeight = bounceTerrain.ElevationKm + .004;
        if (sourceHeight <= bounceHeight + .006 || targetHeight <= bounceHeight + .006)
        {
            return ReflectionRay.None;
        }

        var outbound = TraceTerrainRay(sensor.X, sensor.Y, sourceHeight, bounceX, bounceY, bounceHeight);
        var inbound = TraceTerrainRay(bounceX, bounceY, bounceHeight, targetX, targetY, targetHeight);
        if (!outbound.Clear || !inbound.Clear)
        {
            return ReflectionRay.None;
        }

        var sourceClearance = Math.Max(.004, sourceHeight - bounceHeight);
        var targetClearance = Math.Max(.004, targetHeight - bounceHeight);
        var grazingFactor = Math.Clamp(
            .30 + Math.Min(sourceClearance, targetClearance) / Math.Max(.03, Math.Max(sourceClearance, targetClearance)) * .56,
            .30,
            .86);
        var roughness = isWater
            ? .90
            : Math.Clamp(.78 - bounceTerrain.ForestDensity * .72 - (bounceTerrain.Surface == TerrainSurface.Highland ? .24 : 0), .24, .78);
        var surfaceResponse = isWater ? .19 : .13;
        var strength = surfaceResponse * RadarSurfaceReflectionFactor(profile.Band, isWater) * roughness * grazingFactor;
        var clutter = Math.Clamp((outbound.Clutter + inbound.Clutter) / 2 + (isWater ? .10 : .03), 0, .72);
        return new ReflectionRay(strength >= .018, strength, clutter);
    }

    private TerrainRayPath TraceTerrainRay(
        double sourceX,
        double sourceY,
        double sourceHeight,
        double targetX,
        double targetY,
        double targetHeight)
    {
        var distance = Distance(sourceX, sourceY, targetX, targetY);
        if (distance < 2 || (TerrainZones.Count == 0 && ActiveTerrainProfile is null))
        {
            return new TerrainRayPath(true, 0);
        }

        var samples = Math.Clamp((int)Math.Ceiling(distance / 24), 3, 20);
        var blocked = false;
        var clutter = 0d;
        for (var index = 1; index < samples; index++)
        {
            var t = index / (double)samples;
            var x = sourceX + (targetX - sourceX) * t;
            var y = sourceY + (targetY - sourceY) * t;
            var terrain = GetTerrainAt(x, y);
            var rayHeight = sourceHeight + (targetHeight - sourceHeight) * t;
            var obstructingHeight = terrain.ElevationKm + terrain.ForestDensity * .025;
            if (obstructingHeight > rayHeight + .012)
            {
                blocked = true;
            }

            clutter += terrain.ForestDensity * .38 + terrain.WaterCoverage * .14;
        }

        return new TerrainRayPath(!blocked, Math.Clamp(clutter / Math.Max(1, samples - 1), 0, .72));
    }

    private static double RadarSurfaceReflectionFactor(RadarBand band, bool water)
    {
        var bandFactor = band switch
        {
            RadarBand.Vhf => 1.00,
            RadarBand.Uhf => .93,
            RadarBand.L => .86,
            RadarBand.S => .74,
            RadarBand.C => .67,
            RadarBand.X => .60,
            RadarBand.Ku => .52,
            _ => .72
        };
        return bandFactor * (water ? 1.15 : 1.0);
    }

    private static double RadarRayBundleRangeFactor(RadarRayBundlePresentation bundle)
    {
        var reflectedSupport = Math.Min(.10, bundle.ReflectedReturnStrength * .45);
        return Math.Clamp(.36 + bundle.DirectReturnStrength * .64 + reflectedSupport - bundle.ClutterFactor * .12, .34, 1.0);
    }

    private static double RadarRayBundleQualityFactor(RadarRayBundlePresentation bundle)
    {
        return Math.Clamp(
            .68 + bundle.DirectReturnStrength * .32 + bundle.ReflectedReturnStrength * .08 - bundle.ClutterFactor * .21,
            .42,
            1.0);
    }

    private double TerrainDetectionFactor(Unit sensor, Unit target)
        => TerrainDetectionFactor(sensor, target.X, target.Y, target.AltitudeKm, target.IsAirUnit);

    private double TerrainDetectionFactor(Unit sensor, double targetX, double targetY, double targetAltitudeKm, bool airborne)
    {
        var targetTerrain = GetTerrainAt(targetX, targetY);
        var sensorTerrain = GetTerrainAt(sensor.X, sensor.Y);
        var factor = 1.0 + Math.Min(.045, sensorTerrain.ElevationKm * .025);
        if (!airborne)
        {
            factor -= targetTerrain.ForestDensity * .25;
            factor -= targetTerrain.WaterCoverage * .08;
        }
        else
        {
            var heightAboveTerrain = Math.Max(0, targetAltitudeKm - targetTerrain.ElevationKm);
            if (heightAboveTerrain < .65)
            {
                factor -= (.65 - heightAboveTerrain) * .30;
                factor -= targetTerrain.ForestDensity * .14;
                factor -= targetTerrain.WaterCoverage * .08;
            }
            else
            {
                factor -= targetTerrain.ForestDensity * .03;
            }
        }
        return Math.Clamp(factor, .40, 1.05);
    }

    private bool TerrainBlocksLineOfSight(Unit sensor, double targetX, double targetY, double targetAltitudeKm, bool targetAirborne, double configuredAntennaHeightMeters)
    {
        var distance = Distance(sensor.X, sensor.Y, targetX, targetY);
        // 实地 DEM 与手动添加的地形区同样能够遮挡雷达。此前只检查 TerrainZones，
        // 会让“只加载高程地图、未额外放置圆形高地”的战场错误地变成无地形遮蔽。
        if (distance < 4 || (TerrainZones.Count == 0 && ActiveTerrainProfile is null))
        {
            return false;
        }

        var sensorTerrain = GetTerrainAt(sensor.X, sensor.Y);
        var targetTerrain = GetTerrainAt(targetX, targetY);
        var sourceHeight = sensor.IsAirUnit
            ? Math.Max(sensor.AltitudeKm, sensorTerrain.ElevationKm + .03)
            : sensorTerrain.ElevationKm + configuredAntennaHeightMeters / 1000.0;
        var targetHeight = targetAirborne
            ? Math.Max(targetAltitudeKm, targetTerrain.ElevationKm + .02)
            : targetTerrain.ElevationKm + .02;

        var samples = Math.Clamp((int)Math.Ceiling(distance / 18), 4, 28);
        for (var index = 1; index < samples; index++)
        {
            var t = index / (double)samples;
            var x = sensor.X + (targetX - sensor.X) * t;
            var y = sensor.Y + (targetY - sensor.Y) * t;
            var terrain = GetTerrainAt(x, y);
            var obstructingHeight = terrain.ElevationKm + terrain.ForestDensity * .025;
            var rayHeight = sourceHeight + (targetHeight - sourceHeight) * t;
            if (obstructingHeight > rayHeight + .012)
            {
                return true;
            }
        }
        return false;
    }

    private double RadarHorizonKm(Unit sensor, double targetX, double targetY, double targetAltitudeKm, bool targetAirborne, double configuredAntennaHeightMeters)
    {
        var sensorTerrain = GetTerrainAt(sensor.X, sensor.Y);
        var targetTerrain = GetTerrainAt(targetX, targetY);
        var sensorHeightMeters = sensor.IsAirUnit
            ? Math.Max(configuredAntennaHeightMeters, Math.Max(.02, sensor.AltitudeKm) * 1000)
            : sensorTerrain.ElevationKm * 1000 + configuredAntennaHeightMeters;
        var targetHeightMeters = targetAirborne
            ? Math.Max(20, Math.Max(.02, targetAltitudeKm) * 1000)
            : targetTerrain.ElevationKm * 1000 + 20;
        // 4.12 是使用标准大气折射近似的 km/m 形式；额外 1.07 代表常规雷达折射修正。
        return 4.12 * (Math.Sqrt(Math.Max(1, sensorHeightMeters)) + Math.Sqrt(targetHeightMeters)) * 1.07;
    }

    private static double ContactQuality(RadarBandProfile profile, double distanceKm, double effectiveRangeKm, double altitudeKm, double signatureScale, bool hasEcm, double activeJamming)
    {
        var rangeQuality = Math.Clamp(1 - distanceKm / Math.Max(1, effectiveRangeKm), 0, 1);
        var altitudeQuality = Math.Clamp(.24 + altitudeKm * .075, .20, 1);
        var featureQuality = Math.Clamp(.05 + signatureScale * .025, .06, .22);
        var interferencePenalty = (hasEcm ? .08 : 0) + Math.Clamp(activeJamming, 0, .55) * .18 * (1 - profile.JamResistance);
        return Math.Clamp(.08 + rangeQuality * .47 + altitudeQuality * .18 + profile.Resolution * .52 + featureQuality * .60 - interferencePenalty, 0, 1);
    }

    private static RadarContactDetail DetailFromQuality(RadarRecognitionCapability capability, double quality)
    {
        return capability switch
        {
            RadarRecognitionCapability.TrackOnly => RadarContactDetail.Track,
            RadarRecognitionCapability.Classify => quality >= .25 ? RadarContactDetail.Classified : RadarContactDetail.Track,
            RadarRecognitionCapability.Identify when quality >= .64 => RadarContactDetail.Identified,
            RadarRecognitionCapability.Identify when quality >= .32 => RadarContactDetail.Classified,
            _ => RadarContactDetail.Track
        };
    }

    public static string DescribeRadarBand(RadarBand band) => band switch
    {
        RadarBand.Hf => "HF 短波（超视距）",
        RadarBand.Vhf => "VHF 米波（长波）",
        RadarBand.Uhf => "UHF 分米波",
        RadarBand.L => "L 波段",
        RadarBand.S => "S 波段",
        RadarBand.C => "C 波段",
        RadarBand.X => "X 波段",
        RadarBand.Ku => "Ku 波段",
        _ => "通用传感器"
    };

    public static string DescribeRadarRecognition(RadarRecognitionCapability capability) => capability switch
    {
        RadarRecognitionCapability.TrackOnly => "仅发现/建轨",
        RadarRecognitionCapability.Classify => "可类别判别",
        RadarRecognitionCapability.Identify => "可精确识别",
        _ => capability.ToString()
    };

    public static string DescribeWeather(WeatherType type) => type switch
    {
        WeatherType.Rain => "降雨",
        WeatherType.HeavyRain => "强降雨",
        WeatherType.Fog => "浓雾",
        WeatherType.Storm => "雷暴",
        WeatherType.Snow => "降雪",
        _ => "晴朗"
    };

    public static string DescribeTerrain(TerrainSurface surface) => surface switch
    {
        TerrainSurface.Forest => "树林",
        TerrainSurface.Water => "水面",
        TerrainSurface.Highland => "高地",
        _ => "开阔地"
    };

    public static string DescribeSensorProfile(Unit unit)
        => $"{DescribeRadarBand(ResolveRadarBand(unit))} · {DescribeRadarRecognition(ResolveRecognitionCapability(unit))} · 搜索 {ResolveRadarAzimuthDegrees(unit):0}° / {ResolveRadarRotationPeriodSeconds(unit):0.0}s";

    public static string DescribeRwrProfile(Unit unit)
    {
        if (!unit.HasRwr)
        {
            return "未装备";
        }

        var bands = unit.RwrDetectableBands.Count == 0
            ? "未配置"
            : string.Join("/", unit.RwrDetectableBands.Select(DescribeRwrBandShort));
        return $"{unit.RwrDetectionKm:0} km · {bands} · 覆盖 {unit.RwrCoverageDegrees:0}° · {DescribeRwrBearingResolution(unit.RwrBearingResolution)} · {DescribeRwrEmitterRecognition(unit.RwrEmitterRecognition)}";
    }

    public static string DescribeRwrBearingResolution(RwrBearingResolution resolution) => resolution switch
    {
        RwrBearingResolution.MissileWarningOnly => "仅跟踪/导弹告警（无方位）",
        RwrBearingResolution.FourDirections => "4 向方位",
        RwrBearingResolution.TwelveDirections => "12 向方位",
        RwrBearingResolution.TwentyFourDirections => "24 向方位",
        RwrBearingResolution.AllAspect => "全向连续方位",
        _ => "无告警能力"
    };

    public static string DescribeRwrEmitterRecognition(RwrEmitterRecognition recognition) => recognition switch
    {
        RwrEmitterRecognition.None => "不辨识辐射源",
        RwrEmitterRecognition.Category => "仅辐射源类别",
        RwrEmitterRecognition.Model => "可辨识型号/被动建点",
        _ => recognition.ToString()
    };

    private static string DescribeRwrBandShort(RadarBand band) => band switch
    {
        RadarBand.Hf => "HF",
        RadarBand.Vhf => "VHF",
        RadarBand.Uhf => "UHF",
        RadarBand.L => "L",
        RadarBand.S => "S",
        RadarBand.C => "C",
        RadarBand.X => "X",
        RadarBand.Ku => "Ku",
        _ => "?"
    };

    private double ElectronicWarfareScreeningFactor(Unit target)
    {
        // 扫描阶段已把电子战发射源缩成小型只读数组；普通查询仍可安全回退到完整单位表。
        // 这项判定会在每一条雷达线束上运行，不能为每个目标重复分配 LINQ 查询链。
        IEnumerable<Unit> candidates = _sensorScanEwEmitters is { } emitters ? emitters : Units;
        var strongestEffect = 0.0;
        foreach (var unit in candidates)
        {
            if (!unit.IsAlive || unit.Faction != target.Faction || unit.ElectronicWarfareRadiusKm <= 0)
            {
                continue;
            }

            if (Distance(unit.X, unit.Y, target.X, target.Y) <= unit.ElectronicWarfareRadiusKm)
            {
                strongestEffect = Math.Max(strongestEffect, unit.ElectronicWarfareEffect);
            }
        }
        return 1.0 - Math.Clamp(strongestEffect, 0, .55);
    }

    private void Launch(Unit source, MountedWeapon mounted, Unit? unitTarget, Projectile? projectileTarget)
    {
        mounted.RemainingCount--;
        var distance = unitTarget is not null
            ? Distance(source.X, source.Y, unitTarget.X, unitTarget.Y)
            : projectileTarget is not null
                ? Distance(source.X, source.Y, projectileTarget.X, projectileTarget.Y)
                : 1;

        var projectile = new Projectile
        {
            Id = _nextProjectileId++,
            Weapon = mounted.Definition,
            Faction = source.Faction,
            SourceUnitId = source.Id,
            TargetUnitId = unitTarget?.Id,
            TargetProjectileId = projectileTarget?.Id,
            X = source.X,
            Y = source.Y,
            StartX = source.X,
            StartY = source.Y,
            StartAltitudeKm = GetEngagementAltitudeKm(source),
            AltitudeKm = GetEngagementAltitudeKm(source),
            InitialDistanceKm = Math.Max(1, distance)
        };
        projectile.LastGuidedTargetX = unitTarget?.X ?? projectileTarget?.X ?? source.X;
        projectile.LastGuidedTargetY = unitTarget?.Y ?? projectileTarget?.Y ?? source.Y;
        projectile.LastGuidedTargetAltitudeKm = unitTarget is not null
            ? GetEngagementAltitudeKm(unitTarget)
            : projectileTarget?.AltitudeKm ?? GetEngagementAltitudeKm(source);
        projectile.CurrentSpeedKmPerSecond = ResolveInitialProjectileSpeed(projectile.Weapon);
        projectile.Trail.Add(new PointF((float)projectile.X, (float)projectile.Y));
        Projectiles.Add(projectile);
        AddProjectileToActiveStepCache(projectile);
        InvalidateRwrThreatCacheForProjectile(projectile);
        source.CooldownSeconds = mounted.Definition.CooldownSeconds;
        if (unitTarget is not null)
        {
            RegisterRadarLock(source, unitTarget, mounted.Definition);
        }
        var targetName = unitTarget?.Label ?? $"来袭弹道导弹 #{projectileTarget?.Id}";
        Log($"发射：{source.Label} → {targetName}，使用 {mounted.Definition.Name}。" );
    }

    private void UpdateProjectiles(double dt)
    {
        // 在途导弹上限可达千枚。按 ID 建立一次索引，避免每枚导弹在本切片内再次线性
        // 搜索所有单位/导弹；失效状态仍直接读对象本身，因此同切片拦截后的行为保持一致。
        var projectilesById = _projectilesByIdScratch;
        projectilesById.Clear();
        foreach (var candidate in Projectiles)
        {
            if (candidate.IsAlive)
            {
                projectilesById[candidate.Id] = candidate;
            }
        }

        foreach (var projectile in Projectiles)
        {
            if (!projectile.IsAlive)
            {
                continue;
            }

            projectile.AgeSeconds += dt;
            Unit? unitTarget = projectile.TargetUnitId is int unitId ? GetUnit(unitId) : null;
            Projectile? projectileTarget = projectile.TargetProjectileId is int projectileId
                && projectilesById.TryGetValue(projectileId, out var indexedTarget)
                && indexedTarget.IsAlive
                    ? indexedTarget
                    : null;

            if (unitTarget is null && projectileTarget is null)
            {
                InvalidateRwrThreatCacheForProjectile(projectile);
                projectile.IsAlive = false;
                continue;
            }

            var actualTargetX = unitTarget?.X ?? projectileTarget!.X;
            var actualTargetY = unitTarget?.Y ?? projectileTarget!.Y;
            var actualTargetAltitude = unitTarget is not null
                ? GetEngagementAltitudeKm(unitTarget)
                : projectileTarget!.AltitudeKm;
            var source = projectile.SourceUnitId > 0 ? GetUnit(projectile.SourceUnitId) : null;
            var profile = ResolveProjectileFlightProfile(projectile.Weapon);
            var hasGuidance = TryRefreshProjectileGuidance(
                projectile, profile, source, unitTarget, projectileTarget,
                actualTargetX, actualTargetY, actualTargetAltitude);
            var targetX = projectile.LastGuidedTargetX;
            var targetY = projectile.LastGuidedTargetY;
            var targetAltitude = projectile.LastGuidedTargetAltitudeKm;
            var speed = ResolveProjectileSpeed(projectile, profile);
            projectile.CurrentSpeedKmPerSecond = speed;

            if (projectile.Weapon.Role == WeaponRole.Ballistic)
            {
                projectile.Progress += speed * dt / projectile.InitialDistanceKm;
                var t = Math.Min(1.0, projectile.Progress);
                projectile.X = projectile.StartX + (targetX - projectile.StartX) * t;
                projectile.Y = projectile.StartY + (targetY - projectile.StartY) * t;
                var peakAltitude = Math.Min(1200, Math.Max(50, projectile.InitialDistanceKm * .35));
                projectile.AltitudeKm = projectile.StartAltitudeKm + (targetAltitude - projectile.StartAltitudeKm) * t + 4 * peakAltitude * t * (1 - t);
            }
            else
            {
                var dx = targetX - projectile.X;
                var dy = targetY - projectile.Y;
                var distance = Math.Sqrt(dx * dx + dy * dy);
                var step = speed * dt;
                if (distance > .001)
                {
                    projectile.X += dx / distance * Math.Min(step, distance);
                    projectile.Y += dy / distance * Math.Min(step, distance);
                }
                projectile.Progress = Math.Min(1.2, projectile.Progress + step / Math.Max(1, projectile.InitialDistanceKm));
                var flightProgress = Math.Min(1.0, projectile.Progress);
                projectile.AltitudeKm = projectile.StartAltitudeKm + (targetAltitude - projectile.StartAltitudeKm) * flightProgress;
            }

            projectile.Trail.Add(new PointF((float)projectile.X, (float)projectile.Y));
            if (projectile.Trail.Count > 18)
            {
                projectile.Trail.RemoveAt(0);
            }

            var hitRadius = unitTarget is not null
                ? Math.Max(2.0, unitTarget.SignatureScale * 1.4)
                : 3.0;
            var actualDistance = Distance(projectile.X, projectile.Y, actualTargetX, actualTargetY);
            var plannedDistance = Distance(projectile.X, projectile.Y, targetX, targetY);
            if (actualDistance <= hitRadius)
            {
                if (unitTarget is not null)
                {
                    ResolveUnitImpact(projectile, unitTarget);
                }
                else if (projectileTarget is not null)
                {
                    ResolveProjectileImpact(projectile, projectileTarget);
                }

                InvalidateRwrThreatCacheForProjectile(projectile);
                projectile.IsAlive = false;
                continue;
            }

            // 坐标/失锁导弹会飞到最后一个有效指令点，但绝不以目标的实时真值结算命中。
            // 这样 Fox-1 失照、Fox-3 中段失联以及反辐射源关机都能成为可观察的脱靶。
            if (plannedDistance <= hitRadius || (projectile.Progress >= 1 && !hasGuidance))
            {
                InvalidateRwrThreatCacheForProjectile(projectile);
                projectile.IsAlive = false;
                Log($"脱靶：{projectile.Weapon.Name} {DescribeGuidanceLoss(projectile.GuidancePhase)}。" );
                continue;
            }

            var maximumFlightTime = projectile.Weapon.RangeKm / Math.Max(0.1, projectile.Weapon.SpeedKmPerSecond) * 1.4;
            if (projectile.AgeSeconds > maximumFlightTime)
            {
                InvalidateRwrThreatCacheForProjectile(projectile);
                projectile.IsAlive = false;
                Log($"{projectile.Weapon.Name} 超出可用飞行时间，目标丢失。" );
            }
        }
    }

    // value type: 每一枚导弹每个 0.25 秒切片都会读取它，不能在大规模齐射时创建堆对象。
    private readonly record struct ProjectileFlightProfile(
        WeaponGuidanceType Guidance,
        double BoostSeconds,
        double SustainSeconds,
        double TerminalActivationRangeKm,
        double CoastSpeedFloor,
        double CoastDecayPerSecond);

    /// <summary>
    /// 仅按公开的制导类别、公开标称速度和射程生成游戏用飞行阶段；不假装拥有厂商未公布的
    /// 发动机燃烧曲线。阶段值决定在途速度、制导窗口和可被 RWR 感知的照射行为。
    /// </summary>
    private static ProjectileFlightProfile ResolveProjectileFlightProfile(WeaponDefinition weapon)
    {
        var guidance = ResolveWeaponGuidanceType(weapon);
        var nominalFlightSeconds = weapon.RangeKm / Math.Max(.08, weapon.SpeedKmPerSecond);
        if (guidance == WeaponGuidanceType.Ballistic)
        {
            return new ProjectileFlightProfile(guidance,
                Math.Clamp(nominalFlightSeconds * .10, 8, 75),
                Math.Clamp(nominalFlightSeconds * .16, 6, 110), 0, .62, .0007);
        }
        if (guidance == WeaponGuidanceType.Gun)
        {
            return new ProjectileFlightProfile(guidance, .05, 0, 0, .96, .02);
        }

        var boost = Math.Clamp(nominalFlightSeconds * .08, 1.2, 9);
        var sustain = weapon.Id.Equals("meteor", StringComparison.OrdinalIgnoreCase)
            ? Math.Clamp(nominalFlightSeconds * .42, 5, 70)
            : Math.Clamp(nominalFlightSeconds * .12, 1.0, 24);
        var terminalRange = guidance switch
        {
            WeaponGuidanceType.ActiveRadar => Math.Clamp(weapon.RangeKm * .20, 8, 45),
            WeaponGuidanceType.Infrared or WeaponGuidanceType.ImagingInfrared => Math.Clamp(weapon.RangeKm * .65, 3, 28),
            WeaponGuidanceType.AntiRadiation => Math.Clamp(weapon.RangeKm * .30, 8, 60),
            WeaponGuidanceType.Acoustic => Math.Clamp(weapon.RangeKm * .55, 2, 18),
            _ => 0
        };
        return new ProjectileFlightProfile(guidance, boost, sustain, terminalRange, .48, .0015);
    }

    private static WeaponGuidanceType ResolveWeaponGuidanceType(WeaponDefinition weapon)
    {
        var guidance = weapon.Guidance;
        if (weapon.Role == WeaponRole.Ballistic) return WeaponGuidanceType.Ballistic;
        if (weapon.Role == WeaponRole.Gun) return WeaponGuidanceType.Gun;
        if (weapon.Role == WeaponRole.Torpedo || guidance.Contains("声自导", StringComparison.Ordinal) || guidance.Contains("声纳", StringComparison.Ordinal)) return WeaponGuidanceType.Acoustic;
        if (guidance.Contains("半主动", StringComparison.Ordinal)) return WeaponGuidanceType.SemiActiveRadar;
        if (guidance.Contains("主动", StringComparison.Ordinal) && guidance.Contains("雷达", StringComparison.Ordinal)) return WeaponGuidanceType.ActiveRadar;
        if (guidance.Contains("反辐射", StringComparison.Ordinal)) return WeaponGuidanceType.AntiRadiation;
        if (guidance.Contains("成像红外", StringComparison.Ordinal)) return WeaponGuidanceType.ImagingInfrared;
        if (guidance.Contains("红外", StringComparison.Ordinal)) return WeaponGuidanceType.Infrared;
        if (guidance.Contains("激光", StringComparison.Ordinal) || guidance.Contains("电视", StringComparison.Ordinal) || guidance.Contains("光电", StringComparison.Ordinal)) return WeaponGuidanceType.LaserOrOptical;
        if (guidance.Contains("惯导", StringComparison.Ordinal) || guidance.Contains("GPS", StringComparison.Ordinal) || guidance.Contains("卫星", StringComparison.Ordinal) || guidance.Contains("地形匹配", StringComparison.Ordinal)) return WeaponGuidanceType.InertialOrSatellite;
        if (guidance.Contains("指令", StringComparison.Ordinal)) return WeaponGuidanceType.RadarCommand;
        return guidance.Contains("雷达", StringComparison.Ordinal) ? WeaponGuidanceType.Command : WeaponGuidanceType.Generic;
    }

    private static double ResolveInitialProjectileSpeed(WeaponDefinition weapon)
        => Math.Max(.015, weapon.SpeedKmPerSecond * (weapon.Role == WeaponRole.Gun ? .94 : .22));

    private static double ResolveProjectileSpeed(Projectile projectile, ProjectileFlightProfile profile)
    {
        var nominal = Math.Max(.015, projectile.Weapon.SpeedKmPerSecond);
        if (profile.Guidance == WeaponGuidanceType.Gun)
        {
            projectile.PropulsionPhase = ProjectilePropulsionPhase.Sustain;
            return nominal;
        }
        if (projectile.AgeSeconds <= profile.BoostSeconds)
        {
            projectile.PropulsionPhase = ProjectilePropulsionPhase.Boost;
            return nominal * (.22 + .78 * projectile.AgeSeconds / Math.Max(.05, profile.BoostSeconds));
        }
        if (projectile.AgeSeconds <= profile.BoostSeconds + profile.SustainSeconds)
        {
            projectile.PropulsionPhase = profile.Guidance == WeaponGuidanceType.Ballistic ? ProjectilePropulsionPhase.BallisticMidcourse : ProjectilePropulsionPhase.Sustain;
            return nominal;
        }
        var coastAge = projectile.AgeSeconds - profile.BoostSeconds - profile.SustainSeconds;
        var coast = Math.Max(profile.CoastSpeedFloor, 1.0 - coastAge * profile.CoastDecayPerSecond);
        projectile.PropulsionPhase = profile.Guidance == WeaponGuidanceType.Ballistic && projectile.Progress >= .78
            ? ProjectilePropulsionPhase.TerminalDive
            : profile.Guidance == WeaponGuidanceType.Ballistic ? ProjectilePropulsionPhase.BallisticMidcourse : ProjectilePropulsionPhase.Coast;
        return nominal * (projectile.PropulsionPhase == ProjectilePropulsionPhase.TerminalDive ? Math.Min(1.22, coast * 1.18) : coast);
    }

    private bool TryRefreshProjectileGuidance(Projectile projectile, ProjectileFlightProfile profile, Unit? source, Unit? unitTarget, Projectile? projectileTarget, double actualX, double actualY, double actualAltitude)
    {
        var distance = Distance(projectile.X, projectile.Y, actualX, actualY);
        var sourceHasIllumination = source is not null && source.IsAlive && unitTarget is not null
            && source.RadarLockTargetId == unitTarget.Id && source.RadarLockSeconds > 0;
        // 弹道导弹拦截目标没有 Unit.RadarLockTargetId 槽位；对这类目标，来自发射单元/网络的
        // 有效航迹就是指令/半主动制导继续修正所需的最低条件。
        var sourceHasProjectileTrack = source is not null && source.IsAlive && projectileTarget is not null
            && CanFactionDetect(source.Faction, projectileTarget);
        var update = profile.Guidance switch
        {
            WeaponGuidanceType.Ballistic or WeaponGuidanceType.InertialOrSatellite => false,
            WeaponGuidanceType.SemiActiveRadar => sourceHasIllumination || sourceHasProjectileTrack,
            WeaponGuidanceType.ActiveRadar => distance <= profile.TerminalActivationRangeKm || sourceHasIllumination || sourceHasProjectileTrack,
            WeaponGuidanceType.RadarCommand or WeaponGuidanceType.Command => sourceHasIllumination || sourceHasProjectileTrack,
            WeaponGuidanceType.Acoustic => distance <= profile.TerminalActivationRangeKm
                                           || source is not null && source.IsAlive && unitTarget is not null && CanUnitDetect(source, unitTarget),
            WeaponGuidanceType.AntiRadiation => unitTarget is not null && IsRadiatingTarget(unitTarget),
            WeaponGuidanceType.LaserOrOptical => source is not null && source.IsAlive && unitTarget is not null && CanFactionDetect(source.Faction, unitTarget),
            WeaponGuidanceType.Infrared or WeaponGuidanceType.ImagingInfrared => true,
            _ => true
        };

        projectile.GuidancePhase = profile.Guidance switch
        {
            WeaponGuidanceType.Ballistic or WeaponGuidanceType.InertialOrSatellite => ProjectileGuidancePhase.CoordinateFlight,
            WeaponGuidanceType.SemiActiveRadar when update => ProjectileGuidancePhase.ContinuousIllumination,
            WeaponGuidanceType.ActiveRadar when distance <= profile.TerminalActivationRangeKm => ProjectileGuidancePhase.TerminalAutonomous,
            WeaponGuidanceType.ActiveRadar when update => ProjectileGuidancePhase.Midcourse,
            WeaponGuidanceType.Acoustic when update => ProjectileGuidancePhase.TerminalAutonomous,
            WeaponGuidanceType.RadarCommand or WeaponGuidanceType.Command when update => ProjectileGuidancePhase.CommandGuidance,
            WeaponGuidanceType.AntiRadiation when update => ProjectileGuidancePhase.PassiveHoming,
            _ when update => ProjectileGuidancePhase.TerminalAutonomous,
            _ => ProjectileGuidancePhase.GuidanceLost
        };
        if (update)
        {
            projectile.LastGuidedTargetX = actualX;
            projectile.LastGuidedTargetY = actualY;
            projectile.LastGuidedTargetAltitudeKm = actualAltitude;
        }
        return update;
    }

    private static bool IsRadiatingTarget(Unit target)
        => target.DetectionKm > 0 && (target.Definition.Kind is UnitKind.Radar or UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam or UnitKind.Spaag || target.RadarLockSeconds > 0);

    private static string DescribeGuidanceLoss(ProjectileGuidancePhase phase) => phase switch
    {
        ProjectileGuidancePhase.GuidanceLost => "已失去制导并飞过最后制导点",
        _ => "到达预定坐标但未捕获目标"
    };

    private void ResolveUnitImpact(Projectile projectile, Unit target)
    {
        var source = GetUnit(projectile.SourceUnitId);
        var hitChance = ComputeHitChance(projectile, target, source);
        if (_random.NextDouble() <= hitChance)
        {
            if (target.IsAirUnit)
            {
                // 飞机一旦被有效命中，70% 直接坠毁；其余 30% 进入受损返场流程。
                if (_random.NextDouble() < .70)
                {
                    target.HitPoints = 0;
                    target.IsAlive = false;
                    Log($"击落：{projectile.Weapon.Name} 命中 {target.Label}，毁伤判定为直接摧毁（70% 规则）。" );
                    return;
                }

                target.HitPoints = Math.Max(1, Math.Min(target.HitPoints, target.MaxHitPoints * .45));
                // 未被直接摧毁也必须立即退出战斗。即使用户尚未部署机场，也不能让
                // 已受损飞机继续自动交战；之后部署机场时 GetHomeAirport 会重新取得基地并返航。
                target.AirMission = AirMissionState.ReturningForRepair;
                target.ServiceCompleteSimulationSeconds = null;
                var airport = GetHomeAirport(target);
                if (airport is not null)
                {
                    Log($"受损返航：{projectile.Weapon.Name} 命中 {target.Label}；其未被直接摧毁，正以半速返回 {airport.Label} 维修。" );
                }
                else
                {
                    Log($"受损待返航：{projectile.Weapon.Name} 命中 {target.Label}；未部署同阵营机场，已退出战斗并等待机场。" );
                }
                return;
            }

            var damage = Math.Max(20, projectile.Weapon.WarheadKg * 1.25) * (source?.DamageMultiplier ?? 1);
            if (projectile.Weapon.Role == WeaponRole.Ballistic)
            {
                damage *= 3.5;
            }

            target.HitPoints -= damage;
            Log($"命中：{projectile.Weapon.Name} 命中 {target.Label}（命中率 {hitChance:P0}，伤害 {damage:F0}）。" );
            if (target.HitPoints <= 0)
            {
                target.HitPoints = 0;
                target.IsAlive = false;
                Log($"摧毁：{target.Label} 已被摧毁。" );
            }
        }
        else
        {
            Log($"规避：{target.Label} 避开了 {projectile.Weapon.Name}（计算命中率 {hitChance:P0}）。" );
        }
    }

    private void ResolveProjectileImpact(Projectile interceptor, Projectile incoming)
    {
        var source = GetUnit(interceptor.SourceUnitId);
        // 拦截弹与来袭弹在不同高度相交时，导引/机动窗口会缩小；相同高度的交会没有额外惩罚。
        var altitudeMismatch = Math.Abs(interceptor.AltitudeKm - incoming.AltitudeKm);
        var altitudeFactor = Math.Clamp(1.0 - altitudeMismatch * .0012, .72, 1.0);
        var weather = GetWeatherExposureAlongLine(interceptor.StartX, interceptor.StartY, incoming.X, incoming.Y);
        var weatherFactor = WeaponWeatherHitFactor(interceptor.Weapon, weather);
        var chance = Math.Clamp(interceptor.Weapon.BaseHitChance * (source?.AccuracyMultiplier ?? 1) * 0.88 * altitudeFactor * weatherFactor, 0.05, 0.95);
        if (_random.NextDouble() <= chance)
        {
            incoming.IsAlive = false;
            InvalidateRwrThreatCacheForProjectile(incoming);
            Log($"拦截成功：{interceptor.Weapon.Name} 摧毁来袭 {incoming.Weapon.Name}（{chance:P0}）。" );
        }
        else
        {
            Log($"拦截失败：{interceptor.Weapon.Name} 未命中来袭 {incoming.Weapon.Name}（{chance:P0}）。" );
        }
    }

    private double ComputeHitChance(Projectile projectile, Unit target, Unit? source)
    {
        var sourceAccuracy = source?.AccuracyMultiplier ?? 1;
        var targetSpeed = target.IsAirUnit || target.IsNavalUnit ? target.MaxSpeedKph / 3600.0 : 0;
        var speedFactor = Math.Clamp(0.82 + projectile.Weapon.SpeedKmPerSecond / Math.Max(0.4, targetSpeed + 0.5) * 0.12, 0.78, 1.18);
        var sizeFactor = Math.Clamp(0.72 + target.SignatureScale * 0.10, 0.60, 1.35);
        var incomingDirection = Math.Atan2(target.Y - projectile.StartY, target.X - projectile.StartX);
        var targetDirection = target.HeadingDegrees * Math.PI / 180;
        var aspect = (1 - Math.Cos(incomingDirection - targetDirection)) / 2;
        var aspectFactor = 0.86 + aspect * 0.20;
        // RWR 不是常驻命中率减成。只有该次雷达照射/制导在接收频段、距离、地平线和安装方位内
        // 被实际接收后，方位分辨率才会影响规避质量与导弹命中率。
        var rwrThreat = target.IsAirUnit ? GetBestRwrThreat(target) : null;
        var rwrFactor = rwrThreat?.HitChanceFactor ?? 1.0;
        var ecmFactor = target.HasEcm ? 0.67 : 1.0;
        var sourceAltitude = source is null ? projectile.StartAltitudeKm : GetEngagementAltitudeKm(source);
        var altitudeDelta = GetEngagementAltitudeKm(target) - sourceAltitude;
        var climbFactor = altitudeDelta > 0
            ? Math.Clamp(1.0 - altitudeDelta * .012, .80, 1.0)
            : Math.Clamp(1.0 + Math.Min(Math.Abs(altitudeDelta) * .006, .08), 1.0, 1.08);
        var lowAltitudeMasking = target.IsAirUnit && target.AltitudeKm < .5 && projectile.Weapon.Guidance.Contains("雷达", StringComparison.Ordinal)
            ? .76
            : 1.0;
        var highAltitudeVisibility = target.IsAirUnit && target.AltitudeKm >= 9 ? 1.05 : 1.0;
        var countermeasureFactor = target.CountermeasureEffectSeconds > 0 && projectile.Weapon.Role != WeaponRole.Ballistic ? .62 : 1.0;
        var evasionFactor = target.IsEvading ? .88 : 1.0;
        var altitudeFactor = climbFactor * lowAltitudeMasking * highAltitudeVisibility;
        var terrainFactor = TerrainHitFactor(projectile.Weapon, source, target);
        var weather = GetWeatherExposureAlongLine(projectile.StartX, projectile.StartY, target.X, target.Y);
        var weatherFactor = WeaponWeatherHitFactor(projectile.Weapon, weather);
        return Math.Clamp(projectile.Weapon.BaseHitChance * sourceAccuracy * speedFactor * sizeFactor * aspectFactor * rwrFactor * ecmFactor * countermeasureFactor * evasionFactor * ElectronicWarfareScreeningFactor(target) * altitudeFactor * terrainFactor * weatherFactor, 0.04, 0.96);
    }

    /// <summary>公开给界面/自测的同一套环境命中率估算；不消耗弹药也不推进随机数。</summary>
    public double EstimateHitChance(Unit source, WeaponDefinition weapon, Unit target)
    {
        var probe = new Projectile
        {
            Id = 0,
            Weapon = weapon,
            Faction = source.Faction,
            SourceUnitId = source.Id,
            TargetUnitId = target.Id,
            X = source.X,
            Y = source.Y,
            StartX = source.X,
            StartY = source.Y,
            StartAltitudeKm = source.AltitudeKm,
            AltitudeKm = source.AltitudeKm,
            InitialDistanceKm = Math.Max(1, Distance(source.X, source.Y, target.X, target.Y))
        };
        return ComputeHitChance(probe, target, source);
    }

    private double TerrainHitFactor(WeaponDefinition weapon, Unit? source, Unit target)
    {
        var terrain = GetTerrainAt(target.X, target.Y);
        var factor = 1.0;
        if (target.IsNavalUnit)
        {
            // 近岸浅水、风暴和下潜深度都会改变鱼雷/反潜武器的末段条件；这里不把陆地
            // 地形遮挡错误套到海上目标，也不宣称公开资料未提供的声学细节。
            var waterFactor = terrain.WaterCoverage >= .45 ? 1.0 : .60;
            if (target.IsSubmerged)
            {
                return Math.Clamp(waterFactor * (weapon.Role == WeaponRole.Torpedo ? 1.0 : .40), .30, 1.0);
            }
            return Math.Clamp(waterFactor * (weapon.Role == WeaponRole.AntiShip ? 1.0 : .88), .52, 1.0);
        }
        if (target.IsGroundUnit)
        {
            factor -= terrain.ForestDensity * (weapon.Role == WeaponRole.Gun ? .25 : .16);
            factor -= terrain.WaterCoverage * .05;
        }
        else
        {
            var altitudeAboveTerrain = Math.Max(0, target.AltitudeKm - terrain.ElevationKm);
            if (altitudeAboveTerrain < .55)
            {
                factor -= (.55 - altitudeAboveTerrain) * .20;
                factor -= terrain.ForestDensity * .10;
                factor -= terrain.WaterCoverage * .06;
            }
        }
        if (source is not null && weapon.Role == WeaponRole.Gun)
        {
            var sourceTerrain = GetTerrainAt(source.X, source.Y);
            factor += Math.Min(.04, sourceTerrain.ElevationKm * .02);
        }
        return Math.Clamp(factor, .62, 1.04);
    }

    private static double WeaponWeatherHitFactor(WeaponDefinition weapon, WeatherExposure weather)
    {
        var guidance = weapon.Guidance;
        var optical = guidance.Contains("红外", StringComparison.Ordinal)
            || guidance.Contains("光电", StringComparison.Ordinal)
            || guidance.Contains("电视", StringComparison.Ordinal)
            || guidance.Contains("激光", StringComparison.Ordinal)
            || guidance.Contains("火控", StringComparison.Ordinal);
        var radar = guidance.Contains("雷达", StringComparison.Ordinal);
        var acoustic = guidance.Contains("声", StringComparison.Ordinal);
        var inertial = guidance.Contains("惯导", StringComparison.Ordinal) || guidance.Contains("GPS", StringComparison.Ordinal);
        var penalty = acoustic
            ? weather.Storm * .18 + weather.Rain * .06
            : optical
            ? weather.Fog * .32 + weather.Rain * .17 + weather.Storm * .25 + weather.Snow * .16
            : radar
                ? weather.Rain * .08 + weather.Fog * .03 + weather.Storm * .13 + weather.Snow * .06
                : inertial
                    ? weather.Storm * .05 + weather.Snow * .03
                    : weather.Rain * .06 + weather.Storm * .10 + weather.Fog * .05;
        return Math.Clamp(1 - penalty, .55, 1.0);
    }

    private void CheckVictory()
    {
        if (Mode != GameMode.FreeBattle || !BattleStarted || !string.IsNullOrEmpty(Outcome))
        {
            return;
        }

        var defenderHqAlive = Units.Any(unit => unit.IsAlive && unit.Faction == Faction.Defender && unit.Definition.Kind == UnitKind.Headquarters);
        var attackersAlive = Units.Any(unit => unit.IsAlive && unit.Faction == Faction.Attacker)
            || Projectiles.Any(projectile => projectile.IsAlive && projectile.Faction == Faction.Attacker && projectile.Weapon.Role == WeaponRole.Ballistic)
            || QueuedBallisticLaunches.Any(order => order.Faction == Faction.Attacker);
        if (!defenderHqAlive)
        {
            Outcome = "进攻方胜利：防守方大本营已被摧毁。";
        }
        else if (!attackersAlive)
        {
            Outcome = "防守方胜利：全部进攻方单位已被消灭。";
        }

        if (!string.IsNullOrEmpty(Outcome))
        {
            IsPaused = true;
            Log(Outcome);
        }
    }

    private void Log(string message) => LogAdded?.Invoke($"[{ElapsedSimulationSeconds / 60:F1} 分] {message}");

    public static double Distance(double ax, double ay, double bx, double by)
    {
        var dx = bx - ax;
        var dy = by - ay;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
