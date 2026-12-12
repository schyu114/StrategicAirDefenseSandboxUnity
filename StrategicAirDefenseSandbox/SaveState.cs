namespace StrategicAirDefenseSandbox;

/// <summary>
/// 本地 JSON 存档 DTO。动态状态引用随包内置目录或明确指纹化的启用内容包。
/// </summary>
public sealed class SavedGameState
{
    public const int CurrentVersion = 134;
    public const int InfraredSearchTrackPolicyVersion = 134;
    public const int BudgetDestructionRewardVersion = 119;
    public const int TechnologyTreeResearchVersion = 116;
    public const int TechnologyResearchCancellationVersion = 117;
    public const int AircraftProductionOrderVersion = 118;
    public const int BudgetScenarioPatrolTaskEventVersion = 93;
    public const int MissionTaskAreaPatrolVersion = 94;
    public const int MissionTaskRouteVersion = 95;
    public const int MissionTaskPatrolLaneVersion = 120;
    public const int LogisticsMim104cPackagingVersion = 121;
    public const int LogisticsAim54cPackagingVersion = 122;
    public const int LogisticsAim9lPackagingVersion = 123;
    public const int LogisticsAim120dPackagingVersion = 124;
    public const int LogisticsAgm65bPackagingVersion = 125;
    public const int LogisticsAgm65fPackagingVersion = 126;
    public const int LogisticsAgm114l5PackagingVersion = 127;
    public const int LogisticsAgm114k2PackagingVersion = 128;
    public const int LogisticsAgm114n5PackagingVersion = 129;
    public const int LogisticsF92StingerPackagingVersion = 130;
    public const int LogisticsAim7fPackagingVersion = 131;
    public const int LogisticsAgm65hPackagingVersion = 132;
    public const int LogisticsAgm65dPackagingVersion = 133;
    public const int MissionTaskCompletedEventTriggerVersion = 96;
    public const int EventCompletedEventTriggerVersion = 97;
    public const int OrderedEventActionsVersion = 98;
    public const int ScenarioBudgetIncomeVersion = 114;
    public const int ScenarioPreparationRefundRuleVersion = 115;
    public const int LogisticsWreckRecoverySourceVersion = 99;
    public const int LogisticsFixedWingTransportVersion = 100;
    public const int LogisticsHelicopterTransportVersion = 101;
    public const int LogisticsGenericMaterialsVersion = 102;
    public const int LogisticsMixedManifestVersion = 103;
    public const int LogisticsBulkAviationFuelVersion = 104;
    public const int LogisticsCountermeasureRepairSupplyVersion = 105;
    public const int GroundMaintenanceSpareProgressVersion = 106;
    public const int LogisticsAmmunitionPackagingVersion = 107;
    public const int LogisticsAim9xPackagingVersion = 108;
    public const int CommandRootAssociationVersion = 109;
    public const int CommandRootStorageTransferVersion = 110;
    public const int GroundWeaponReloadQueueVersion = 111;
    public const int GroundWeaponReloadSourceStorageVersion = 112;
    public const int DirectPowerConnectionVersion = 113;

    public int Version { get; set; } = CurrentVersion;
    public double MapWidthKm { get; set; }
    public double MapHeightKm { get; set; }
    public string? TerrainProfileId { get; set; }
    public string? TerrainMapId { get; set; }
    public string? TerrainMapVersion { get; set; }
    public string? TerrainMapContentSha256 { get; set; }
    /// <summary>Fixed world-space width/height used to map the selected DEM; independent of later battlefield resizing.</summary>
    public double TerrainProfileFrameWidthKm { get; set; }
    public double TerrainProfileFrameHeightKm { get; set; }
    public GameMode Mode { get; set; }
    public Faction PlayerFaction { get; set; }
    public string? CatalogContentFingerprint { get; set; }
    /// <summary>Separately pins packaging and non-weapon cargo definitions without rewriting historic catalog fingerprints.</summary>
    public string? LogisticsMaterialFingerprint { get; set; }
    public List<ModPackageIdentity> EnabledContentMods { get; set; } = new();
    public SavedBudgetMatchState? BudgetMatch { get; set; }
    public bool BattleStarted { get; set; }
    public bool IsPaused { get; set; }
    public string? Outcome { get; set; }
    public double ElapsedSimulationSeconds { get; set; }
    /// <summary>World-level fixed-step remainder, kept across save/load for deterministic replay.</summary>
    public double SimulationTimeRemainderSeconds { get; set; }
    /// <summary>Authoritative simulation random-stream state, kept across save/load for deterministic combat continuation.</summary>
    public ulong RandomState { get; set; }
    public List<SavedTerrainZoneState> TerrainZones { get; set; } = [];
    public List<SavedWeatherZoneState> WeatherZones { get; set; } = [];
    public List<SavedUnitState> Units { get; set; } = [];
    public List<SavedProjectileState> Projectiles { get; set; } = [];
    public List<SavedCountermeasureState> Countermeasures { get; set; } = [];
    public List<SavedBallisticLaunchState> QueuedBallisticLaunches { get; set; } = [];
    public List<SavedAirportLaunchOrderState> AirportLaunchOrders { get; set; } = [];
    public List<SavedGroundConvoyState> GroundConvoys { get; set; } = [];
}

public sealed class SavedGroundConvoyState
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Faction Faction { get; set; }
    public List<SavedGroundConvoyMemberState> Members { get; set; } = [];
    public int LeaderUnitId { get; set; }
    public double MemberSpacingKm { get; set; } = 0.25;
    public GroundConvoyState State { get; set; }
    public GroundConvoyState ResumeState { get; set; }
    public double? DestinationX { get; set; }
    public double? DestinationY { get; set; }
    public string BlockedReason { get; set; } = string.Empty;
}

public sealed class SavedGroundConvoyMemberState
{
    public int UnitId { get; set; }
    public bool RestoreAutoControl { get; set; }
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
    public bool RadarEmissionEnabled { get; set; } = true;
    public bool InfraredSearchTrackEnabled { get; set; } = true;
    public SensorSelectionPolicy SensorSelectionPolicy { get; set; }
    public bool AdaptiveIrstSuppressedRadar { get; set; }
    public double SensorPolicyLastChangeSeconds { get; set; }
    public bool EsmEnabled { get; set; } = true;
    public double RwrDetectionKm { get; set; }
    public List<RadarBand> RwrDetectableBands { get; set; } = [];
    public RwrBearingResolution RwrBearingResolution { get; set; }
    public double RwrCoverageDegrees { get; set; }
    public RwrEmitterRecognition RwrEmitterRecognition { get; set; }
    public double RadarLastScanSimulationSeconds { get; set; }
    public double RadarLastScanHeadingDegrees { get; set; }
    public RadarOperatingMode RadarOperatingMode { get; set; }
    public int? RadarLockTargetId { get; set; }
    public double RadarLockSeconds { get; set; }
    public RadarLockStage RadarLockStage { get; set; }
    public double RadarLockAcquisitionSeconds { get; set; }
    public bool AutoControl { get; set; }
    public bool DirectFlightControl { get; set; }
    public double DirectFlightBankInput { get; set; }
    public double DirectFlightPitchInput { get; set; }
    public double DirectFlightYawInput { get; set; }
    public double DirectFlightThrottle { get; set; } = .78;
    public bool DirectFlightAfterburner { get; set; }
    public double PhysicsVelocityXKmPerSecond { get; set; }
    public double PhysicsVelocityYKmPerSecond { get; set; }
    public double PhysicsVerticalVelocityKmPerSecond { get; set; }
    public double PhysicsSpeedKph { get; set; }
    public double PhysicsPitchDegrees { get; set; }
    public double PhysicsRollDegrees { get; set; }
    public double PhysicsPitchRateDegreesPerSecond { get; set; }
    public double PhysicsRollRateDegreesPerSecond { get; set; }
    public double PhysicsYawRateDegreesPerSecond { get; set; }
    public double PhysicsControlPitch { get; set; }
    public double PhysicsControlRoll { get; set; }
    public double PhysicsControlYaw { get; set; }
    public double PhysicsOrientationW { get; set; } = 1.0;
    public double PhysicsOrientationX { get; set; }
    public double PhysicsOrientationY { get; set; }
    public double PhysicsOrientationZ { get; set; }
    public double PhysicsVerticalSpeedKmPerSecond { get; set; }
    public double PhysicsAngleOfAttackDegrees { get; set; }
    public double PhysicsFlightPathAngleDegrees { get; set; }
    public double PhysicsGLoad { get; set; }
    public double PhysicsFuelMassKg { get; set; }
    public double PhysicsThrottle { get; set; } = .78;
    public bool PhysicsAfterburner { get; set; }
    public double PhysicsStallFactor { get; set; } = 1;
    public double PhysicsTimeRemainderSeconds { get; set; }
    public AircraftGroundState PhysicsGroundState { get; set; }
    public int? PhysicsGroundAirportId { get; set; }
    public bool PhysicsAirportGoAroundRecoveryActive { get; set; }
    public int? ManualTargetId { get; set; }
    public int? AutomaticEngagementTargetId { get; set; }
    public AutomaticEngagementPhase? AutomaticEngagementPhase { get; set; }
    public double AutomaticEngagementUpdatedAtSimulationSeconds { get; set; }
    public double? ManualMoveDestinationX { get; set; }
    public double? ManualMoveDestinationY { get; set; }
    public SavedUnitMissionTaskState? MissionTask { get; set; }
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
    public bool AutomaticCountermeasureProgramActive { get; set; }
    public double NextAutomaticCountermeasureReleaseSimulationSeconds { get; set; } = -1.0;
    public int? AutomaticCountermeasureThreatProjectileId { get; set; }
    public double InfraredSignatureScale { get; set; } = 1.0;
    public bool IsEvading { get; set; }
    public double EvasionSpeedMultiplier { get; set; }
    public double ElectronicWarfareRadiusKm { get; set; }
    public double ElectronicWarfareEffect { get; set; }
    public double CommunicationJammingRadiusKm { get; set; }
    public double CommunicationJammingEffect { get; set; }
    public double NavigationJammingRadiusKm { get; set; }
    public double NavigationJammingEffect { get; set; }
    public double FuelMinutesCapacity { get; set; }
    public double FuelMinutesRemaining { get; set; }
    public double FuelBurnMultiplier { get; set; } = 1;
    public double DataLinkJammingResistance { get; set; }
    public int? AirDefenseBatteryId { get; set; }
    public string? AirDefenseBatteryTemplateId { get; set; }
    /// <summary>Explicit direct command-root unit ID. Null means unassociated; never inferred from proximity.</summary>
    public int? CommandRootUnitId { get; set; }
    public int? PowerSourceUnitId { get; set; }
    public double PowerFuelBurnRemainderKg { get; set; }
    public double PowerBackupEnergyKwh { get; set; }
    public string HullNumber { get; set; } = string.Empty;
    public SonarMode SonarMode { get; set; }
    public double ActiveSonarDetectionKm { get; set; }
    public double PassiveSonarDetectionKm { get; set; }
    public double SonarSignatureScale { get; set; } = 1;
    public bool IsSubmerged { get; set; }
    public double SubmergedDepthKm { get; set; }
    public double? EmptySinceSimulationSeconds { get; set; }
    public int? HomeAirportId { get; set; }
    public string? AircraftProductionOrderRequestId { get; set; }
    public AirMissionState AirMission { get; set; }
    public double? ServiceCompleteSimulationSeconds { get; set; }
    public string AirServiceBlockReason { get; set; } = string.Empty;
    public double GroundMaintenanceRepairRemainderHitPoints { get; set; }
    public SavedGroundWeaponReloadTask? GroundWeaponReloadTask { get; set; }
    public bool IsAlive { get; set; }
    public List<SavedMountedWeaponState> Loadout { get; set; } = [];
    public double LogisticsStorageCapacityKg { get; set; }
    public List<SavedLogisticsInventoryStack> LogisticsInventory { get; set; } = [];
    public List<SavedLogisticsInventoryStack> LogisticsCargo { get; set; } = [];
    public SavedLogisticsTransferTask? LogisticsTransferTask { get; set; }
}

public sealed class SavedGroundWeaponReloadTask
{
    public List<SavedGroundWeaponReloadLine> Items { get; set; } = [];
    public int? SourceStorageUnitId { get; set; }
    public int? SupportUnitId { get; set; }
    public double QueuedAtSimulationSeconds { get; set; }
    public bool ContinueUntilFull { get; set; }
    public GroundWeaponReloadState State { get; set; }
    public string StatusReason { get; set; } = string.Empty;
}

public sealed class SavedGroundWeaponReloadLine
{
    public string MaterialId { get; set; } = string.Empty;
    public int RequestedCount { get; set; }
    public int ReservedCount { get; set; }
    public int CompletedCount { get; set; }
    public double ProgressKg { get; set; }
}

public sealed class SavedLogisticsInventoryStack
{
    public string MaterialId { get; set; } = string.Empty;
    public int Count { get; set; }
}

public sealed class SavedLogisticsTransferTask
{
    public int SourceUnitId { get; set; }
    public LogisticsTransferSourceKind SourceKind { get; set; } = LogisticsTransferSourceKind.StorageInventory;
    public int DestinationUnitId { get; set; }
    public int? SourceCommandRootUnitId { get; set; }
    public int? DestinationCommandRootUnitId { get; set; }
    public double? FixedWingApproachHeadingDegrees { get; set; }
    public string MaterialId { get; set; } = string.Empty;
    public int RequestedCount { get; set; }
    public int PlannedCount { get; set; }
    public List<SavedLogisticsTransferLine> Items { get; set; } = [];
    public LogisticsTransferState State { get; set; }
    public bool CargoLoaded { get; set; }
    public bool RestoreAutoControl { get; set; }
    public LogisticsTransferState ResumeState { get; set; } = LogisticsTransferState.MovingToSource;
    public double HandlingProgressKg { get; set; }
    public double NoProgressSeconds { get; set; }
    public double LastObservedXKm { get; set; }
    public double LastObservedYKm { get; set; }
    public string StatusReason { get; set; } = string.Empty;
}

public sealed class SavedLogisticsTransferLine
{
    public string MaterialId { get; set; } = string.Empty;
    public int RequestedCount { get; set; }
    public int PlannedCount { get; set; }
    public string StatusReason { get; set; } = string.Empty;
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

public sealed class SavedUnitMissionTaskState
{
    public string TaskId { get; set; } = string.Empty;
    public UnitMissionTaskKind Kind { get; set; }
    public UnitMissionTaskStatus Status { get; set; }
    public double WaypointXKm { get; set; }
    public double WaypointYKm { get; set; }
    public double SecondaryWaypointXKm { get; set; }
    public double SecondaryWaypointYKm { get; set; }
    public double PatrolRadiusKm { get; set; }
    public int PatrolLegIndex { get; set; }
    public AreaPatrolPattern AreaPatrolPattern { get; set; }
    public int PatrolLaneIndex { get; set; }
    public int PatrolLaneCount { get; set; } = 1;
    public List<UnitMissionWaypoint> RouteWaypoints { get; set; } = new();
    public int ActiveWaypointIndex { get; set; }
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
    public bool IsForwardShot { get; set; }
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
    public double InitialInertialSpeedKmPerSecond { get; set; }
    public int BallisticFlightModelVersion { get; set; }
    public bool BallisticTerminalGuidanceActive { get; set; }
    public int BallisticStageIndex { get; set; }
    public double BallisticStageElapsedSeconds { get; set; }
    public double VelocityXKmPerSecond { get; set; }
    public double VelocityYKmPerSecond { get; set; }
    public double VerticalVelocityKmPerSecond { get; set; }
    public double EnergyFraction { get; set; } = 1;
    public double GuidanceQuality { get; set; }
    public double LastGuidedTargetX { get; set; }
    public double LastGuidedTargetY { get; set; }
    public double LastGuidedTargetAltitudeKm { get; set; }
    public bool HasTargetCoordinate { get; set; }
    public double? LastGuidedTargetUpdateAgeSeconds { get; set; }
    public bool TargetReferenceLost { get; set; }
    public int? GuidanceCountermeasureId { get; set; }
    public ProjectileGuidancePhase GuidancePhase { get; set; }
    public ProjectilePropulsionPhase PropulsionPhase { get; set; }
    public string TerminalReason { get; set; } = string.Empty;
    public double DataLinkLastUpdateSimulationSeconds { get; set; } = -1;
    public double DataLinkLastX { get; set; }
    public double DataLinkLastY { get; set; }
    public double DataLinkLastAltitudeKm { get; set; }
    public bool IsAlive { get; set; }
    public List<SavedPointState> Trail { get; set; } = [];
}

public sealed class SavedCountermeasureState
{
    public int Id { get; set; }
    public CountermeasureType Type { get; set; }
    public int SourceUnitId { get; set; }
    public Faction Faction { get; set; }
    public double ReleasedSimulationSeconds { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double AltitudeKm { get; set; }
    public double VelocityXKmPerSecond { get; set; }
    public double VelocityYKmPerSecond { get; set; }
    public double VerticalVelocityKmPerSecond { get; set; }
    public double AgeSeconds { get; set; }
    public double LifetimeSeconds { get; set; }
    public double InitialRadarSignature { get; set; }
    public double InitialInfraredSignature { get; set; }
    public double RadarSignature { get; set; }
    public double InfraredSignature { get; set; }
    public bool IsAlive { get; set; }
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
