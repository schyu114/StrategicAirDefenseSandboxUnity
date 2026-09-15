namespace StrategicAirDefenseSandbox;

/// <summary>
/// 本地 JSON 存档 DTO。只记录动态战场状态；基础型号定义仍来自随 EXE 发布的公开资料目录。
/// </summary>
public sealed class SavedGameState
{
    public int Version { get; set; } = 9;
    public double MapWidthKm { get; set; }
    public double MapHeightKm { get; set; }
    public string? TerrainProfileId { get; set; }
    public GameMode Mode { get; set; }
    public Faction PlayerFaction { get; set; }
    public bool BattleStarted { get; set; }
    public bool IsPaused { get; set; }
    public string? Outcome { get; set; }
    public double ElapsedSimulationSeconds { get; set; }
    public List<SavedTerrainZoneState> TerrainZones { get; set; } = [];
    public List<SavedWeatherZoneState> WeatherZones { get; set; } = [];
    public List<SavedUnitState> Units { get; set; } = [];
    public List<SavedProjectileState> Projectiles { get; set; } = [];
    public List<SavedBallisticLaunchState> QueuedBallisticLaunches { get; set; } = [];
    public List<SavedAirportLaunchOrderState> AirportLaunchOrders { get; set; } = [];
}

public sealed class SavedUnitState
{
    public int Id { get; set; }
    public string DefinitionId { get; set; } = string.Empty;
    public Faction Faction { get; set; }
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
    public List<RadarBand> RwrDetectableBands { get; set; } = [];
    public RwrBearingResolution RwrBearingResolution { get; set; }
    public double RwrCoverageDegrees { get; set; }
    public RwrEmitterRecognition RwrEmitterRecognition { get; set; }
    public double RadarLastScanSimulationSeconds { get; set; }
    public int? RadarLockTargetId { get; set; }
    public double RadarLockSeconds { get; set; }
    public bool AutoControl { get; set; }
    public int? ManualTargetId { get; set; }
    public double CooldownSeconds { get; set; }
    public double AccuracyMultiplier { get; set; }
    public double DamageMultiplier { get; set; }
    public int AutoEngagementChannels { get; set; }
    public int AutoMissilesPerTarget { get; set; }
    public int RadarTrackChannels { get; set; }
    public int InitialCountermeasureCount { get; set; }
    public int CountermeasureCount { get; set; }
    public double CountermeasureCooldownSeconds { get; set; }
    public double CountermeasureEffectSeconds { get; set; }
    public bool IsEvading { get; set; }
    public double EvasionSpeedMultiplier { get; set; }
    public double ElectronicWarfareRadiusKm { get; set; }
    public double ElectronicWarfareEffect { get; set; }
    public string HullNumber { get; set; } = string.Empty;
    public SonarMode SonarMode { get; set; }
    public double ActiveSonarDetectionKm { get; set; }
    public double PassiveSonarDetectionKm { get; set; }
    public double SonarSignatureScale { get; set; } = 1;
    public bool IsSubmerged { get; set; }
    public double SubmergedDepthKm { get; set; }
    public double? EmptySinceSimulationSeconds { get; set; }
    public int? HomeAirportId { get; set; }
    public AirMissionState AirMission { get; set; }
    public double? ServiceCompleteSimulationSeconds { get; set; }
    public bool IsAlive { get; set; }
    public List<SavedMountedWeaponState> Loadout { get; set; } = [];
}

public sealed class SavedTerrainZoneState
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public TerrainSurface Surface { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double RadiusKm { get; set; }
    public double ElevationKm { get; set; }
    public double ForestDensity { get; set; }
}

public sealed class SavedWeatherZoneState
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public WeatherType Type { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double RadiusKm { get; set; }
    public double Intensity { get; set; }
}

public sealed class SavedMountedWeaponState
{
    public string WeaponId { get; set; } = string.Empty;
    public int InitialCount { get; set; }
    public int RemainingCount { get; set; }
}

public sealed class SavedProjectileState
{
    public int Id { get; set; }
    public string WeaponId { get; set; } = string.Empty;
    public Faction Faction { get; set; }
    public int SourceUnitId { get; set; }
    public string? SourceLabel { get; set; }
    public int? TargetUnitId { get; set; }
    public int? TargetProjectileId { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double StartX { get; set; }
    public double StartY { get; set; }
    public double StartAltitudeKm { get; set; }
    public double AltitudeKm { get; set; }
    public double InitialDistanceKm { get; set; }
    public double Progress { get; set; }
    public double AgeSeconds { get; set; }
    public double CurrentSpeedKmPerSecond { get; set; }
    public double LastGuidedTargetX { get; set; }
    public double LastGuidedTargetY { get; set; }
    public double LastGuidedTargetAltitudeKm { get; set; }
    public ProjectileGuidancePhase GuidancePhase { get; set; }
    public ProjectilePropulsionPhase PropulsionPhase { get; set; }
    public bool IsAlive { get; set; }
    public List<SavedPointState> Trail { get; set; } = [];
}

public sealed class SavedBallisticLaunchState
{
    public int Id { get; set; }
    public string WeaponId { get; set; } = string.Empty;
    public Faction Faction { get; set; }
    public double LaunchX { get; set; }
    public double LaunchY { get; set; }
    public int TargetUnitId { get; set; }
}

public sealed class SavedAirportLaunchOrderState
{
    public int Id { get; set; }
    public int AirportUnitId { get; set; }
    public string AircraftDefinitionId { get; set; } = string.Empty;
    public double IntervalSeconds { get; set; }
    public double NextLaunchSimulationSeconds { get; set; }
    public bool Enabled { get; set; }
}

public sealed class SavedPointState
{
    public float X { get; set; }
    public float Y { get; set; }
}
