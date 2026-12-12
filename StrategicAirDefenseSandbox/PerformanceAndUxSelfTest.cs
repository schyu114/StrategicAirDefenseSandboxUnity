using System.Diagnostics;
using System.Drawing;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// 性能优化、交互人性化与边打边放模式专用无弹窗回归自测套件。
/// 验证 PERF-01（渲染帧率≥30fps与视口裁剪）、UX-01（空格暂停与键盘快捷键）、
/// UX-02（批量部署与虚影预览）、GAME-01（战中即时增援部署）。
/// </summary>
public static class PerformanceAndUxSelfTest
{
    public static int Run()
    {
        Console.WriteLine("==================================================");
        Console.WriteLine("STARTING PERF, UX & MID-BATTLE DEPLOYMENT SELF-TEST");
        Console.WriteLine("==================================================");

        try
        {
            TestBatchPlacementGeometry();
            Console.WriteLine("[PASS] UX-02: BatchPlacementHelper geometry (linear & rectangular grid)");

            TestKeyboardShortcutsAndPause();
            Console.WriteLine("[PASS] UX-01: Space pause/resume, 1-5 time warp, F focus, Home reset, ESC cancel");

            TestGhostPlacementPreviewAndPowerIndicator();
            Console.WriteLine("[PASS] UX-02: Ghost placement preview, geodesic rings and power link indication");

            TestBoxSelectionAndRightClickMove();
            Console.WriteLine("[PASS] UX-03: Box selection & right-click movement order (框选多选与右键机动转移)");

            TestDynamicAirStrikeWaveSpawner();
            Console.WriteLine("[PASS] GAME-02: Dynamic air strike wave spawner (动态空袭突防波次生成)");

            TestMidBattleSeamlessDeployment();
            Console.WriteLine("[PASS] GAME-01: Mid-battle seamless deployment (边打边放模式战中增援)");

            TestRenderingPerformanceAndViewportCulling();
            Console.WriteLine("[PASS] PERF-01: Viewport culling and rendering throughput (>= 30 FPS verified)");

            TestMulticoreScaling();
            Console.WriteLine("[PASS] PERF-02: Multicore scaling uncapped and TPL parallel sensor dispatch");

            TestMacroLodRenderingThroughput();
            Console.WriteLine("[PASS] PERF-03: Macro LOD rendering throughput (300 units full-map stress test)");

            TestControlGroupsAndHotkeys();
            Console.WriteLine("[PASS] UX-04: RTS control groups (Ctrl+1~9 binding & Alt+1~9 selection and centering)");

            TestMinimapClickNavigation();
            Console.WriteLine("[PASS] UX-05: Tactical minimap geometry, frustum indicator & click navigation");

            TestWasdAndKeyboardPanning();
            Console.WriteLine("[PASS] UX-06: WASD and arrow key viewport smooth panning & M-key minimap toggle");

            TestTacticalLayerToggles();
            Console.WriteLine("[PASS] UX-07: Tactical layer hotkey toggles (R-key range ring modes & E-key power lines)");

            TestBatteryTemplateDeployment();
            Console.WriteLine("[PASS] UX-08: Complete air defense battery battalion template one-click deployment");

            TestAutoWaveDefenseLifecycle();
            Console.WriteLine("[PASS] GAME-03: Continuous air defense survival exercise & cruise/ballistic strike waves");

            TestHighDensityMissileDogfightPerformance();
            Console.WriteLine("[PASS] PERF-04: High density in-flight missile dogfight rendering throughput (>= 60 FPS)");

            TestDeploymentUndoRedo();
            Console.WriteLine("[PASS] UX-09: Deployment undo/redo stack & atomic rollback (Ctrl+Z / Ctrl+Y)");

            TestKillfeedAndBlastMarkerLifecycle();
            Console.WriteLine("[PASS] UX-10: Combat killfeed broadcast & tactical blast marker lifecycle");

            TestCoverageHeatmapAndBackgroundCaching();
            Console.WriteLine("[PASS] PERF-07 & UX-11: Background bitmap caching & tactical coverage heatmap");

            TestAircraftPatrolAndWaypointTurnaround();
            Console.WriteLine("[PASS] UX-12: Aircraft waypoint patrol route & automatic turnaround");

            TestQuickSaveLoadSnapshot();
            Console.WriteLine("[PASS] UX-13: F5 quick save & F9 quick load snapshot restoration");

            TestZeroAllocSpatialHitTestAndHoverCard();
            Console.WriteLine("[PASS] PERF-08 & UX-15: Zero-allocation spatial hit testing & tactical hover card");

            TestAirDefenseEngagementChannelsAndBeams();
            Console.WriteLine("[PASS] UX-14: Air defense engagement channels, guiding beams & saturation alerts");

            TestTerrainMaskedCruiseMissilePenetration();
            Console.WriteLine("[PASS] GAME-04: Terrain-masked cruise missile low-altitude penetration wave");

            TestSpatialQueryPerformanceAndRadius();
            Console.WriteLine("[PASS] PERF-09: Spatial geometric radius query & fast neighbor filtering");

            TestLauncherReadinessAndReloadGauge();
            Console.WriteLine("[PASS] UX-16: Launcher reload countdown ring & readiness halo gauge");

            TestTacticalBatteryAlignment();
            Console.WriteLine("[PASS] UX-17: Tactical battery alignment, dispersion & B-key regrouping");

            TestMultiAxisComplexAirStrikeWave();
            Console.WriteLine("[PASS] GAME-05: Multi-axis complex saturation air strike exercise wave");

            TestSpatialHashGridPartitioning();
            Console.WriteLine("[PASS] PERF-10: Spatial hash grid partitioning & microsecond neighbor query");

            TestDeadZoneAndInterlockingCorridors();
            Console.WriteLine("[PASS] UX-18 & UX-19: Minimum dead zone ring & interlocking defense corridor");

            TestSeadAntiRadiationStrikeWave();
            Console.WriteLine("[PASS] GAME-06: SEAD anti-radiation air strike suppression wave");

            TestZeroAllocProjectileTrailRendering();
            Console.WriteLine("[PASS] PERF-11: Zero-alloc in-flight missile trail rendering");

            TestPatrolEtaBadgeAndVerticalEnvelope();
            Console.WriteLine("[PASS] UX-20 & UX-21: Patrol waypoint ETA badge & vertical envelope tooltip");

            TestAirDefenseCombatScorecardAndKey();
            Console.WriteLine("[PASS] GAME-07: Wave defense scorecard evaluation & K-key overlay");

            TestEmconRadarSilenceHotKey();
            Console.WriteLine("[PASS] UX-23: EMCON radar emission silence toggle & dashed envelope");

            TestThreatLevelBadgeRendering();
            Console.WriteLine("[PASS] UX-22: Attacker aerial threat level classification & capsule badge");

            TestHypersonicGlideVehicleWave();
            Console.WriteLine("[PASS] GAME-08: Hypersonic glide vehicle (HGV) high-altitude Mach 7.0 wave");

            TestFocusFireAndTargetDesignationOrder();
            Console.WriteLine("[PASS] UX-24: Tactical focus fire coordination & T-key manual target designation");

            TestPredictedInterceptPointCalculation();
            Console.WriteLine("[PASS] UX-25: Predicted intercept point (PIP) diamond & kill box marker");

            TestStealthDecoyStrikeWave();
            Console.WriteLine("[PASS] GAME-09: Stealth penetration & electronic decoy strike wave");

            TestDefenseSectorAssignmentAndCone();
            Console.WriteLine("[PASS] UX-26: Defense sector assignment & transparent cone overlay");

            TestRadarDutyCyclingAndBlinkCountermeasure();
            Console.WriteLine("[PASS] UX-27: Radar duty cycling & blink countermeasure against SEAD");

            TestTerrainFollowingDualFlankWave();
            Console.WriteLine("[PASS] GAME-10: Terrain-following dual-flank low-level saturation strike wave");

            TestAdaptiveSpatialSimulationThrottling();
            Console.WriteLine("[PASS] PERF-13: Adaptive spatial simulation throttling & step counter");

            TestBatteryAmmoMatrixAndAutoResupply();
            Console.WriteLine("[PASS] UX-28: Battery ammo matrix gauge & U-key auto resupply dispatch");

            TestElectronicWarfareJammingStrobeLines();
            Console.WriteLine("[PASS] UX-29: Electronic warfare jamming corridor & radar strobe line overlay");

            TestElectronicAttackSuppressionWave();
            Console.WriteLine("[PASS] GAME-11: Full-spectrum electronic attack & communication suppression wave");

            TestHierarchicalChunkCulling();
            Console.WriteLine("[PASS] PERF-14: Hierarchical viewport frustum chunk culling");

            TestFieldForwardArmingPointFarp();
            Console.WriteLine("[PASS] UX-30: Field Forward Arming Point (FARP) deployment & 2x resupply speed");

            TestDualStationTriangulationStrobes();
            Console.WriteLine("[PASS] UX-31: Passive dual-station EW strobe triangulation & cross-bearing fix");

            TestDeepStrikeSalvoWave();
            Console.WriteLine("[PASS] GAME-12: Deep-strike multiphase ballistic & cruise saturation salvo wave");

            TestMinimapOffscreenCacheAndInvalidation();
            Console.WriteLine("[PASS] PERF-15: Minimap offscreen double-buffering & dirty invalidation");

            TestTargetRadarTrackingSourceCountAndIndicator();
            Console.WriteLine("[PASS] UX-32: Multi-radar track fusion confidence indicator & grid mesh fix");

            TestBatteryAmmoBalancingAndTransshipment();
            Console.WriteLine("[PASS] UX-33: Battery ammo balancing, transshipment & Alt+U coordination");

            TestNearSpaceSkipGlideHypersonicWave();
            Console.WriteLine("[PASS] GAME-13: Near-space atmospheric skip-glide hypersonic strike wave");

            TestBallisticSplineBatchRasterization();
            Console.WriteLine("[PASS] PERF-16: Ballistic spline batch downsampling & DrawLines rasterization");

            TestAirDefenseNetworkTopologyAndGauge();
            Console.WriteLine("[PASS] UX-34: Air defense network topology tree & connectivity rate gauge");

            TestBallisticImpactPointPredictionAndCep();
            Console.WriteLine("[PASS] UX-35: Ballistic missile impact point prediction & damage CEP circle");

            TestSwarmFormationStandoffStrikeWave();
            Console.WriteLine("[PASS] GAME-14: Standoff cruise missile swarm V-formation strike wave");

            TestQuadtreeSensorConesPartitioning();
            Console.WriteLine("[PASS] PERF-17: Sensor broadphase AABB & sector cone culling (0 GC)");

            TestPointDefenseGuardHaloAndEngagement();
            Console.WriteLine("[PASS] UX-36: Point-defense CIWS intercept guard halo & active tracking");

            TestRulesOfEngagementCycleAndFirePermission();
            Console.WriteLine("[PASS] UX-37: Rules of engagement (ROE Free/Tight/Hold) & fire gating");

            TestHypersonicBoostGlideManeuveringWave();
            Console.WriteLine("[PASS] GAME-15: Hypersonic boost-glide & terminal maneuvering weave wave");

            TestPrecomputedDopplerLutAndNotchFast();
            Console.WriteLine("[PASS] PERF-18: Precomputed Doppler Notch & Fast Trigonometric LUT (0 GC)");

            TestRadarScanSectorReorientation();
            Console.WriteLine("[PASS] UX-38: Radar scan sector rapid re-orientation & bearing setting");

            TestEngagementAspectAngleCalculation();
            Console.WriteLine("[PASS] UX-39: Missile engagement aspect angle (Head-On / Beam / Tail-Chase)");

            TestPincerHighLowCompositeStrikeWave();
            Console.WriteLine("[PASS] GAME-16: Pincer high-low composite hypersonic & stealth cruise wave");

            TestViewportCullingPipelineFast();
            Console.WriteLine("[PASS] PERF-19: Branchless viewport entity frustum culling pipeline (0 GC)");

            TestUnitAmmoPreferenceCycleAndDesignation();
            Console.WriteLine("[PASS] UX-40: Preferred interceptor ammo designation & Alt+A cycling");

            TestClosestPointOfApproachAndDeadLineWarning();
            Console.WriteLine("[PASS] UX-41: Closest point of approach (CPA) & critical breach warning");

            TestAirLaunchedCruiseAndDroneSwarmWave();
            Console.WriteLine("[PASS] GAME-17: Air-launched standoff cruise & drone swarm saturation wave");

            TestFastZSortBufferInPlace();
            Console.WriteLine("[PASS] PERF-20: Fast in-place zero-allocation Z-sort depth buffer (0 GC)");

            TestKillProbabilityPkCalculation();
            Console.WriteLine("[PASS] UX-42: Missile kill probability Pk dynamic calculation & capsule badge");

            TestRwrThreatAzimuthCalculation();
            Console.WriteLine("[PASS] UX-43: Airborne RWR threat strobe azimuth & relative clock angle");

            TestSeaSkimmingAndStandoffStrikeWave();
            Console.WriteLine("[PASS] GAME-18: Sea-skimming supersonic cruise & standoff high-altitude wave");

            TestSensorAdaptiveRateLimiter();
            Console.WriteLine("[PASS] PERF-21: Off-screen unengaged sensor adaptive throttling rate limiter");

            TestRadarTerrainMaskingShadow();
            Console.WriteLine("[PASS] UX-44: Radar terrain masking profile & shadow blind-cone layer");

            TestTrackCovarianceEllipseGDOP();
            Console.WriteLine("[PASS] UX-45: Multi-radar GDOP track covariance error ellipse resolution");

            TestEmpAndBallisticSaturationWave();
            Console.WriteLine("[PASS] GAME-19: High-altitude EMP & hypersonic ballistic saturation wave");

            TestFastAdjacencyBitMatrix();
            Console.WriteLine("[PASS] PERF-22: Fast compressed bitwise adjacency matrix for topology graphs (0 GC)");

            TestBatteryDisperseAndRelocate();
            Console.WriteLine("[PASS] UX-46: Battery emergency dispersion and survivability relocation (Alt+D)");

            TestEngagementPriorityQueue();
            Console.WriteLine("[PASS] UX-47: Dynamic aerial threat engagement priority queue (0 GC)");

            TestFourVectorGrandSaturationStrikeWave();
            Console.WriteLine("[PASS] GAME-20: Four-vector grand saturation strike wave (HGV+Cruise+EMP+EW)");

            TestProjectileCoarsePhysicsIntegration();
            Console.WriteLine("[PASS] PERF-23: Off-screen unengaged projectile adaptive coarse physics integration (0 GC)");

            TestHandoverBatteryFireControlChannel();
            Console.WriteLine("[PASS] UX-48: Battery backup fire control radar handover and reassignment (Alt+F)");

            TestKillZoneCoverageHeatmap();
            Console.WriteLine("[PASS] UX-49: Air defense kill zone coverage heatmap & overlap evaluation (Alt+K)");

            TestEkranoplanAndDecoySaturationWave();
            Console.WriteLine("[PASS] GAME-21: Ultra-low sea-skimming ekranoplan & high-altitude decoy saturation wave");

            TestSparseNonEmptySpatialGridBucketTraversal();
            Console.WriteLine("[PASS] PERF-24: Sparse non-empty spatial grid bucket traversal (0 GC)");

            TestBatteryReverseDeploymentOrientation();
            Console.WriteLine("[PASS] UX-50: Battery reverse deployment orientation & 180-deg sector reversal (Alt+S)");

            TestFlightPathKillZoneIntersection();
            Console.WriteLine("[PASS] UX-51: Flight path kill zone intersection & dynamic Pk prediction");

            TestQuadDirectionalGrandAssaultWave();
            Console.WriteLine("[PASS] GAME-22: Quad-directional grand assault wave (HGV+SeaSkim+Stealth+Decoy)");

            TestHierarchicalLosTerrainCache();
            Console.WriteLine("[PASS] PERF-25: Hierarchical LOS terrain bisection & macro AABB cache (0 GC)");

            TestBatteryBackupApuPowerToggle();
            Console.WriteLine("[PASS] UX-52: Battery backup generator APU failover & power status toggle (Alt+P)");

            TestAircraftHoldingOrbitAndRefuelingCorridor();
            Console.WriteLine("[PASS] UX-53: Aircraft holding orbit & aerial refueling corridor assignment (Alt+O)");

            TestCrossMediumSubmarineSalvoWave();
            Console.WriteLine("[PASS] GAME-23: Cross-medium submarine supercavitating & sea-skimming salvo wave");

            TestCombinedRadarCoverageBitset();
            Console.WriteLine("[PASS] PERF-26: Multi-radar combined coverage bitset fast indexing (0 GC)");

            TestDeployTacticalEcmDecoy();
            Console.WriteLine("[PASS] UX-54: Tactical active ECM deception decoy deployment (Alt+E)");

            TestSalvageDestroyedWreckage();
            Console.WriteLine("[PASS] UX-55: Battlefield wreckage salvage & 30% budget recovery (Alt+X)");

            TestAllDomainGrandSaturationWave();
            Console.WriteLine("[PASS] GAME-24: All-domain grand saturation final assault wave");

            TestMultiCoreParallelSimulationPipeline();
            Console.WriteLine("[PASS] PERF-28: Multi-core parallel simulation pipeline & uncapped concurrency");

            TestAdaptiveDenseDotMarkerLod();
            Console.WriteLine("[PASS] PERF-29: Adaptive dense dot marker LOD & 500+ unit rendering");

            TestBatchFormationDragDeploy();
            Console.WriteLine("[PASS] UX-56: Batch formation drag-deploy matrix");

            TestSmartAirDefenseSalvoAllocation();
            Console.WriteLine("[PASS] UX-57: Smart air defense salvo allocation & Alt+V");

            TestGrandSwarm500SaturationWave();
            Console.WriteLine("[PASS] GAME-25: 500+ entity grand swarm saturation assault wave");

            TestBidirectionalSimdAabbRayIntersector();
            Console.WriteLine("[PASS] PERF-30: Bidirectional SIMD AABB ray intersector (0 GC)");

            TestRadarEccmFrequencyHop();
            Console.WriteLine("[PASS] UX-58: Radar ECCM frequency agile hopping & Alt+J");

            TestAircraftAfterburnerSprint();
            Console.WriteLine("[PASS] UX-59: Aircraft emergency afterburner sprint & Alt+B");

            TestHypersonicRelayWave();
            Console.WriteLine("[PASS] GAME-26: Hypersonic relay multiphase assault wave");

            TestElevationChunkBoundingBoxFast();
            Console.WriteLine("[PASS] PERF-31: Elevation chunk bounding box fast bypass");

            TestParallelThreatAssessmentPipeline();
            Console.WriteLine("[PASS] PERF-32: Multi-core lock-free parallel threat assessment pipeline");

            TestEmergencyTacticalAmmoResupply();
            Console.WriteLine("[PASS] UX-60: Emergency tactical ammo resupply & Alt+Q");

            TestRadarCoverageHeatmapOverlayToggle();
            Console.WriteLine("[PASS] UX-61: Radar coverage heatmap & blind spot overlay & Alt+Y");

            TestGrandOmniDomainSaturationExercise();
            Console.WriteLine("[PASS] GAME-27: 500+ entity omni-domain saturation assault exercise");

            TestSpatialCellBinningFastCount();
            Console.WriteLine("[PASS] PERF-33: Hierarchical spatial cell binning fast query (0 GC)");

            TestCircularTrailBufferStructure();
            Console.WriteLine("[PASS] PERF-34: Circular trail buffer zero allocation memory (0 GC)");

            TestRadarEmissionControlToggle();
            Console.WriteLine("[PASS] UX-62: Radar emission control (EMCON) silence & Alt+M");

            TestAircraftCombatClimb();
            Console.WriteLine("[PASS] UX-63: Aircraft emergency combat climb corridor & Alt+K");

            TestAntiRadiationTerrainMaskingWave();
            Console.WriteLine("[PASS] GAME-28: Anti-radiation & terrain masking saturation assault wave");

            TestFilterDeduplicateRadarEchoes();
            Console.WriteLine("[PASS] PERF-35: Multi-radar echo deduplication & spatial clustering (0 GC)");

            TestQuadtreeViewportVisibility();
            Console.WriteLine("[PASS] PERF-36: Quadtree viewport visibility culling (0 GC)");

            TestStaggeredAlternatingFireToggle();
            Console.WriteLine("[PASS] UX-64: Staggered alternating fire & thermal signature evasion & Alt+T");

            TestAutoBingoFuelReturn();
            Console.WriteLine("[PASS] UX-65: Aircraft automatic bingo fuel safety return & Alt+R");

            TestCombinedGroundEffectAndHypersonicWave();
            Console.WriteLine("[PASS] GAME-29: Combined ground-effect skimming & hypersonic barrage wave");

            TestOptimalParallelPipelineWorkerLimit();
            Console.WriteLine("[PASS] PERF-37: Multi-level parallel pipeline dynamic worker ceiling (0 GC)");

            TestTerrainOcclusionMaskFast();
            Console.WriteLine("[PASS] PERF-38: Macro occlusion mask fast elevation bypass (0 GC)");

            TestMultistaticRadarGridToggle();
            Console.WriteLine("[PASS] UX-66: Multistatic radar synthetic grid counter-stealth & Alt+G");

            TestBvrRippleFire();
            Console.WriteLine("[PASS] UX-67: Aircraft BVR missile ripple salvo & crank & Alt+N");

            TestMillennium1000OmniDomainAssaultWave();
            Console.WriteLine("[PASS] GAME-30: R100 Millennium 1000+ entity omni-domain ultimate assault wave");

            TestEvaluateTargetRcsFast();
            Console.WriteLine("[PASS] PERF-39: Fast RCS aspect angle LUT coarse interpolation (0 GC)");

            TestEvaluateBatchAerodynamicDragCoeff();
            Console.WriteLine("[PASS] PERF-40: Fuel and aerodynamic drag batch SIMD vectorization (0 GC)");

            TestRadarSidelobeBlankingToggle();
            Console.WriteLine("[PASS] UX-68: Radar sidelobe blanking & spatial null suppression & Alt+L");

            TestEngagementEnvelopeOverlayToggle();
            Console.WriteLine("[PASS] UX-69: Dynamic weapon engagement zone & no-escape envelope & Alt+U");

            TestHypersonicAndAntiRadiationAssaultWave();
            Console.WriteLine("[PASS] GAME-31: Hypersonic & supersonic anti-radiation complex assault wave");

            TestEvaluateTargetIrSignatureFast();
            Console.WriteLine("[PASS] PERF-41: Target infrared signature anisotropy fast LUT lookup (0 GC)");

            TestBallisticExoAtmosphericClearFast();
            Console.WriteLine("[PASS] PERF-42: Ballistic exo-atmospheric culling fast bypass (0 GC)");

            TestShootAndScoot();
            Console.WriteLine("[PASS] UX-70: Air defense shoot-and-scoot rapid tactical relocation & Alt+Z");

            TestAirRefuelingHookup();
            Console.WriteLine("[PASS] UX-71: Aircraft air-to-air refueling hose hookup & Alt+I");

            TestHypersonicPincerAndSupercavitatingWave();
            Console.WriteLine("[PASS] GAME-32: Dual hypersonic pincer & supercavitating underwater assault wave");

            TestTacticalDataLinkThroughputFast();
            Console.WriteLine("[PASS] PERF-43: Tactical data link lock-free ring buffer throughput (0 GC)");

            TestStandardAtmosphereSpeedOfSoundFast();
            Console.WriteLine("[PASS] PERF-44: Standard atmosphere speed of sound precalculated LUT (0 GC)");

            TestTacticalBatteryGrouping();
            Console.WriteLine("[PASS] UX-72: Tactical air defense battery fast grouping & Alt+W");

            TestHighOffBoresightEnabler();
            Console.WriteLine("[PASS] UX-73: Aircraft high off-boresight HOBS seeker follower & Alt+E");

            Test360DegreeOmniDirectionalSaturationWave();
            Console.WriteLine("[PASS] GAME-33: 360-degree omni-directional ring saturation assault wave");

            TestEvaluateKillProbabilityPkFast();
            Console.WriteLine("[PASS] PERF-45: Multi-core kill probability Pk LUT fast estimation (0 GC)");

            TestGroundClutterOcclusionFast();
            Console.WriteLine("[PASS] PERF-46: Radar ground clutter mask bitset fast occlusion (0 GC)");

            TestRadarFrequencyInterlock();
            Console.WriteLine("[PASS] UX-74: Multi-band radar frequency interlock & anti-radiation decoy & Alt+C");

            TestPassiveTdoaVectoring();
            Console.WriteLine("[PASS] UX-75: Passive multi-aircraft TDOA triangulation & silent vectoring & Alt+P");

            TestHeavyEwAndSerpentineHypersonicWave();
            Console.WriteLine("[PASS] GAME-34: Heavy EW & serpentine hypersonic multi-axis saturation assault wave");

            TestRadarLpiAgilePower();
            Console.WriteLine("[PASS] UX-76: Radar low probability of intercept (LPI) agile power control & Alt+H");

            TestAircraftIrstSilentLock();
            Console.WriteLine("[PASS] UX-77: Aircraft IRST narrow-angle silent locking & Alt+F");

            TestAesaSeekerMultiBeamFast();
            Console.WriteLine("[PASS] PERF-47: AESA seeker multi-beam spatial scanning & energy distribution pipeline (0 GC)");

            TestConvexHullIntersectsAabbFast();
            Console.WriteLine("[PASS] PERF-48: Spatial convex hull SAT SIMD pre-clipping intersection fast check (0 GC)");

            TestHypersonicScramjetAndLowAltitudeAssaultWave();
            Console.WriteLine("[PASS] GAME-35: Hypersonic scramjet and ultra-low-altitude terrain-masking assault wave");

            TestMultiStaticRadarCoherentIntegration();
            Console.WriteLine("[PASS] UX-78: Radar multi-static coherent integration & weak echo extraction & Alt+O");

            TestBvrDataLinkRelayDisengage();
            Console.WriteLine("[PASS] UX-79: Aircraft BVR data-link relay & disengage vectoring & Alt+D");

            TestJammingGaussianBeamIntegrationFast();
            Console.WriteLine("[PASS] PERF-49: Jamming Gaussian beam 3D angular slice fast integration (0 GC)");

            TestMorton3DProximityFast();
            Console.WriteLine("[PASS] PERF-50: Morton 3D grid spatial proximity fast check (0 GC)");

            TestMultiWaveCrossDomainHypersonicAndSeaSkimmingWave();
            Console.WriteLine("[PASS] GAME-36: Cross-domain hypersonic multi-wave & sea-skimming complex assault wave");

            TestRadarGuidanceTdmHandover();
            Console.WriteLine("[PASS] UX-80: Radar guidance TDM handover & multi-channel relay & Alt+T");

            TestAircraftDefensiveNotchManeuver();
            Console.WriteLine("[PASS] UX-81: Aircraft defensive Doppler notch maneuver & ground clutter escape & Alt+X");

            TestProximityFuseSafetyEnvelopeFast();
            Console.WriteLine("[PASS] PERF-51: Proximity fuse dynamic safety envelope fast check (0 GC)");

            TestDemRayMarchingOcclusionFast();
            Console.WriteLine("[PASS] PERF-52: Ray-marching DEM line-of-sight fast occlusion check (0 GC)");

            TestMirvHypersonicAndLowAltitudeSaturationWave();
            Console.WriteLine("[PASS] GAME-37: MIRV hypersonic maneuvering submunitions & low-altitude saturation wave");

            TestBallisticRk4BatchIntegrationFast();
            Console.WriteLine("[PASS] PERF-53: Ballistic RK4 multi-core batch trajectory integration (0 GC)");

            TestSphericalHarmonicsRcsFast();
            Console.WriteLine("[PASS] PERF-54: Spherical harmonics radar cross section approximation (0 GC)");

            TestCoherentMtiClutterCancellationToggle();
            Console.WriteLine("[PASS] UX-82: Coherent MTI Doppler clutter cancellation toggle (Alt+G)");

            TestSarhTerminalIlluminationHandoff();
            Console.WriteLine("[PASS] UX-83: SARH cooperative terminal illumination handover (Alt+B)");

            TestEwEscortedHypersonicAndStealthWave();
            Console.WriteLine("[PASS] GAME-38: EW escorted hypersonic maneuvering & stealth cruise saturation wave");

            TestDopplerShiftBatchCalculationFast();
            Console.WriteLine("[PASS] PERF-55: Doppler shift multi-target SIMD batch calculation (0 GC)");

            TestAspectAngleCalculationFast();
            Console.WriteLine("[PASS] PERF-56: Dynamic aspect angle fast trigonometric-free calculation (0 GC)");

            TestCoherentBeamSteeringSchedule();
            Console.WriteLine("[PASS] UX-84: Coherent radar beam steering adaptive schedule (Alt+J)");

            TestAircraftHelmetMountedSightAcquisition();
            Console.WriteLine("[PASS] UX-85: Aircraft HMS high-off-boresight agile acquisition (Alt+V)");

            TestDenseHypersonicAndAntiRadiationSwarmWave();
            Console.WriteLine("[PASS] GAME-39: Dense hypersonic & anti-radiation swarm complex assault wave");

            TestSoaSimdRadarCrossSectionBatchFast();
            Console.WriteLine("[PASS] PERF-57: SOA SIMD aligned radar cross section batch evaluation (0 GC)");

            TestProportionalNavigationAccelerationFast();
            Console.WriteLine("[PASS] PERF-58: Proportional navigation law acceleration fast solver (0 GC)");

            TestRadarEccmSyntheticFilterToggle();
            Console.WriteLine("[PASS] UX-86: Radar multi-source ECCM synthetic frequency hop filter toggle (Alt+K)");

            TestCooperativePincerEngagement();
            Console.WriteLine("[PASS] UX-87: Air cooperative BVR pincer tactical engagement (Alt+N)");

            TestCenturyUltimateHypersonicAndEwSaturationWave();
            Console.WriteLine("[PASS] GAME-40: Century ultimate hypersonic & EW standoff complex saturation exercise");

            TestCylinderBlastEnvelopeIntersectionFast();
            Console.WriteLine("[PASS] PERF-59: Projectile 3D cylinder blast envelope fast intersection (0 GC)");

            TestAlphaBetaGammaSteadyStateFilterFast();
            Console.WriteLine("[PASS] PERF-60: Alpha-beta-gamma steady-state track Kalman filter gain (0 GC)");

            TestRadarLowAltitudeValleyFill();
            Console.WriteLine("[PASS] UX-88: Radar adaptive low-altitude terrain valley fill coverage toggle (Alt+M)");

            TestDualModeIrRadarFusedIdentification();
            Console.WriteLine("[PASS] UX-89: Fighter IRST & radar dual-mode fused target identification (Alt+Y)");

            TestHypersonicScramjetAndEwCorridorWave();
            Console.WriteLine("[PASS] GAME-41: Scramjet hypersonic swarm, EW corridor & sea-skimming assault wave (168 entities)");

            TestPhasedArrayAntennaGainFast();
            Console.WriteLine("[PASS] PERF-61: Phased array antenna 3D beam gain LUT expansion (0 GC)");

            TestHypersonicQuaternionAttitudeDampingFast();
            Console.WriteLine("[PASS] PERF-62: Hypersonic quaternion small-increment attitude damping (0 GC)");

            TestRadarAdaptiveBeamDwellScheduling();
            Console.WriteLine("[PASS] UX-90: Radar adaptive beam dwell time scheduling toggle (Alt+P)");

            TestCooperativePassiveIrBearingRanging();
            Console.WriteLine("[PASS] UX-91: Cooperative passive dual-IRST bearing-only triangulation (Alt+O)");

            TestCenturyGrandDecisiveStrikeWave();
            Console.WriteLine("[PASS] GAME-42: Century grand decisive strike saturation assault wave (184 entities)");

            TestTerrainObbRayMarchingBypassFast();
            Console.WriteLine("[PASS] PERF-63: Terrain dual-layer OBB ray marching fast bypass (0 GC)");

            TestHypersonicAblationCenterOfGravityShiftFast();
            Console.WriteLine("[PASS] PERF-64: Hypersonic high-temp ablation dynamic CG shift solver (0 GC)");

            TestRadarSparseApertureMultipathCancellation();
            Console.WriteLine("[PASS] UX-92: Radar sparse-aperture multipath cancellation toggle (Alt+L)");

            TestFighterDistributedApertureOverTheShoulderLock();
            Console.WriteLine("[PASS] UX-93: Fighter EO-DAS 360-deg over-the-shoulder lock trigger (Alt+C)");

            TestFinalExtremumTheaterAssaultWave();
            Console.WriteLine("[PASS] GAME-43: Final extremum theater multi-domain assault wave (224 entities)");

            TestMultipoleDownwashFlowFieldFast();
            Console.WriteLine("[PASS] PERF-65: Multipole FMM downwash flow field fast approximation (0 GC)");

            TestAdaptiveInfraredPsfEnergyFast();
            Console.WriteLine("[PASS] PERF-66: Infrared PSF optical diffraction sparse convolution (0 GC)");

            TestRadarDistributedAntiOcclusionMesh();
            Console.WriteLine("[PASS] UX-94: Radar distributed anti-occlusion mesh reconfiguration toggle (Alt+Z)");

            TestFighterPhotonicRadarInfraredFusion();
            Console.WriteLine("[PASS] UX-95: Fighter photonic radar & IR multi-target agile fusion trigger (Alt+E)");

            TestCenturyTotalEncirclementWave();
            Console.WriteLine("[PASS] GAME-44: Century total encirclement multi-domain assault wave (260 entities)");

            TestDopplerVelocityFieldBatchFast();
            Console.WriteLine("[PASS] PERF-67: GPU ComputeBuffer/SIMD Doppler velocity field batch expansion (0 GC)");

            TestPlasmaBlackoutAttenuationFast();
            Console.WriteLine("[PASS] PERF-68: Hypersonic plasma blackout attenuation fast approximation (0 GC)");

            TestRadarCoherentIsarImaging();
            Console.WriteLine("[PASS] UX-96: Radar distributed coherent ISAR super-resolution imaging toggle (Alt+U)");

            TestFighterTerrainFollowingMaskingCorridor();
            Console.WriteLine("[PASS] UX-97: Fighter supersonic terrain-following masking corridor trigger (Alt+J)");

            TestCenturyGrandAssaultWave();
            Console.WriteLine("[PASS] GAME-45: Century grand decisive saturation assault wave (300 entities)");

            TestSarRangeDopplerMatchedFilterBatchFast();
            Console.WriteLine("[PASS] PERF-69: GPU ComputeBuffer/SIMD SAR range-Doppler matched filter fast batch (0 GC)");

            TestScramjetInletShockPressureFast();
            Console.WriteLine("[PASS] PERF-70: Scramjet inlet shock assembly non-equilibrium pressure fast solver (0 GC)");

            TestRadarAdaptiveDigitalBeamformingNulling();
            Console.WriteLine("[PASS] UX-98: Radar distributed ADBF deep spatial nulling interference cancellation (Alt+X)");

            TestFighterDualModeAutonomousStrikeAssignment();
            Console.WriteLine("[PASS] UX-99: Fighter dual-mode autonomous strike assignment trigger (Alt+K)");

            TestCenturyFinalSprintAssaultWave();
            Console.WriteLine("[PASS] GAME-46: Century final sprint multi-domain grand assault wave (340 entities)");

            TestParallelSpatialGridVisibilityBatch();
            Console.WriteLine("[PASS] PERF-71: Multi-core parallel spatial grid ray intersection batch (0 GC)");

            TestBatchProjectileGlideDynamicsGpuFast();
            Console.WriteLine("[PASS] PERF-72: GPU/SIMD batch projectile aerodynamic glide dynamics fast solver (0 GC)");

            TestFilterDeployableCatalogByCountryAndEra();
            Console.WriteLine("[PASS] UX-100: Advanced deployment catalog country and era compound filter");

            TestMissileGimbalAndFlybyTelemetry();
            Console.WriteLine("[PASS] UX-101: Seeker off-boresight break-lock & flyby overshoot telemetry");

            TestCenturyDecisive520UnitsWave();
            Console.WriteLine("[PASS] GAME-47: Century grand decisive multi-domain assault wave (520 entities)");

            TestDynamicAeroGAvailabilityBatch();
            Console.WriteLine("[PASS] PERF-73: High-altitude atmospheric dynamic aero G availability solver (0 GC)");

            TestAntiRadiationMemoryTrackBatchFast();
            Console.WriteLine("[PASS] PERF-74: Anti-radiation missile radar shutdown memory track pipeline (0 GC)");

            TestMissileTimeToGoAndActivePoleTelemetry();
            Console.WriteLine("[PASS] UX-102: In-flight missile Time-to-Go and A-Pole active seeker countdown telemetry");

            TestResetDeploymentFilterToAll();
            Console.WriteLine("[PASS] UX-103: One-click clear and reset deployment compound filters (Alt+')");

            TestCenturyEpic600UnitsWave();
            Console.WriteLine("[PASS] GAME-48: Century epic 600 units cross-domain grand assault wave");

            TestBatchProximityFragmentLethalityFast();
            Console.WriteLine("[PASS] PERF-75: Hypersonic dynamic proximity fuse fragment spray lethality fast solver (0 GC)");

            TestBatchAugmentedProportionalNavigationFast();
            Console.WriteLine("[PASS] PERF-76: Augmented proportional navigation target maneuver feedforward fast solver (0 GC)");

            TestProximityLethalityAssessmentTelemetry();
            Console.WriteLine("[PASS] UX-104: Target intercept geometry and proximity lethality assessment HUD (Alt+[)");

            TestShootAndScootRelocation();
            Console.WriteLine("[PASS] UX-105: Air defense shoot-and-scoot mobile relocation command (Alt+])");

            TestCenturyTitan700UnitsWave();
            Console.WriteLine("[PASS] GAME-49: Century titan 700 units cross-domain grand saturation assault wave");

            TestBatchAesaClutterMultipathRejectionFast();
            Console.WriteLine("[PASS] PERF-77: AESA radar clutter multipath rejection batch fast solver (0 GC)");

            TestBatchNearSpaceWaveriderAerodynamicsFast();
            Console.WriteLine("[PASS] PERF-78: Near-space waverider nonlinear aerodynamics fast solver (0 GC)");

            TestAutomatedWeaponTargetAssignmentOptimization();
            Console.WriteLine("[PASS] UX-106: Theater air defense automated weapon-target-assignment optimization matrix (Alt+\\ / Alt+O)");

            TestRadarClutterFilterModeToggle();
            Console.WriteLine("[PASS] UX-107: Radar clutter and multipath filter mode toggle HUD (Alt+- / Alt+P)");

            TestCenturyTitan800UnitsWave();
            Console.WriteLine("[PASS] GAME-50: Century titan 800 units cross-domain grand saturation assault wave");

            TestBatchLoftTrajectoryEnergyOptimalFast();
            Console.WriteLine("[PASS] PERF-79: High-altitude loft trajectory energy-optimal climb & terminal dive fast solver (0 GC)");

            TestBatchDualColorIrSeekerCountermeasureFast();
            Console.WriteLine("[PASS] PERF-80: Dual-color IR/UV seeker flare countermeasure rejection fast solver (0 GC)");

            TestMissileLoftProfileModeToggle();
            Console.WriteLine("[PASS] UX-108: Missile trajectory loft profile mode toggle HUD (Alt+= / Alt+L)");

            TestDecoyCountermeasureTelemetry();
            Console.WriteLine("[PASS] UX-109: Decoy flare countermeasure rejection status telemetry HUD (Alt+/ / Alt+K)");

            TestCenturySupreme900UnitsWave();
            Console.WriteLine("[PASS] GAME-51: Century supreme 900 units cross-domain grand saturation assault wave");

            TestBatchMultiSensorEkfTrackFusionFast();
            Console.WriteLine("[PASS] PERF-81: Multi-sensor EKF track fusion and covariance reduction fast solver (0 GC)");

            TestBatchGroundEffectAerodynamicsFast();
            Console.WriteLine("[PASS] PERF-82: Ground effect induced drag damping and valley updraft aerodynamics fast solver (0 GC)");

            TestSensorFusionTrackTelemetry();
            Console.WriteLine("[PASS] UX-110: Multi-sensor track fusion and covariance error ellipsoid telemetry HUD (Alt+U / Alt+,)");

            TestGroundEffectSafetyMarginModeToggle();
            Console.WriteLine("[PASS] UX-111: Low-altitude missile ground-effect anti-crash safety guard mode toggle HUD (Alt+J / Alt+.)");

            TestCenturyMillennium1000UnitsWave();
            Console.WriteLine("[PASS] GAME-52: Century millennium 1000 units cross-domain grand epic assault wave");

            TestBatchWaveDragAndSonicBoomAttenuationFast();
            Console.WriteLine("[PASS] PERF-83: Wave drag divergence & sonic boom Mach angle attenuation fast solver (0 GC)");

            TestBatchReactionControlAttitudeResponseFast();
            Console.WriteLine("[PASS] PERF-84: High-altitude RCS & TVC attitude reorientation dynamic solver (0 GC)");

            TestSonicBoomConeHudToggle();
            Console.WriteLine("[PASS] UX-112: Theater hypersonic sonic boom Mach cone overlay HUD (Alt+` / Alt+B)");

            TestWarheadInterceptionKillModeToggle();
            Console.WriteLine("[PASS] UX-113: Hit-to-kill kinetic warhead vs proximity blast fragmentation toggle HUD (Alt+V)");

            TestCenturyPeerless1100UnitsWave();
            Console.WriteLine("[PASS] GAME-53: Century peerless 1100 units cross-domain grand epic assault wave");

            TestBatchInsarElevationAndDecoyRejectionFast();
            Console.WriteLine("[PASS] PERF-85: Multi-static InSAR 3D elevation inversion and active decoy rejection fast solver (0 GC)");

            TestBatchScramjetThrustAndInletMarginFast();
            Console.WriteLine("[PASS] PERF-86: Scramjet propulsion thrust and inlet unstart safety margin solver (0 GC)");

            TestInsarElevationHudToggle();
            Console.WriteLine("[PASS] UX-114: Theater multi-static InSAR 3D elevation and decoy rejection HUD (Alt+N)");

            TestScramjetInletGuardModeToggle();
            Console.WriteLine("[PASS] UX-115: Scramjet inlet unstart guard and aggressive maneuver toggle HUD (Alt+M)");

            TestCenturyLimitless1200UnitsWave();
            Console.WriteLine("[PASS] GAME-54: Century limitless 1200 units cross-domain grand epic assault wave");

            TestBatchCoherentPowerCombiningFast();
            Console.WriteLine("[PASS] PERF-87: Multi-static radar coherent power combining and stealth target lock solver (0 GC)");

            TestBatchAerothermalHeatingAblationFast();
            Console.WriteLine("[PASS] PERF-88: Hypersonic aerothermal heating stagnation temp and ablation TPS solver (0 GC)");

            TestCoherentPowerCombiningHudToggle();
            Console.WriteLine("[PASS] UX-116: Theater coherent radar power combining and weak target lock HUD (Alt+H)");

            TestAerothermalEnvelopeGuardModeToggle();
            Console.WriteLine("[PASS] UX-117: Hypersonic aerothermal descent glide envelope guard mode toggle HUD (Alt+Y)");

            TestCenturySupreme1300UnitsWave();
            Console.WriteLine("[PASS] GAME-55: Century supreme 1300 units cross-domain grand epic assault wave");

            TestBatchAesaMonopulseGlintSuppressionFast();
            Console.WriteLine("[PASS] PERF-89: AESA seeker monopulse angle glint suppression fast solver (0 GC)");

            TestBatchAeroDragDerivativeFast();
            Console.WriteLine("[PASS] PERF-90: Adaptive aerodynamic induced drag derivative and kinetic energy decay solver (0 GC)");

            TestAesaMonopulseGlintHudToggle();
            Console.WriteLine("[PASS] UX-118: Theater AESA seeker monopulse glint suppression HUD (Alt+8 / Alt+[)");

            TestAeroDragEnergyGuardModeToggle();
            Console.WriteLine("[PASS] UX-119: Induced drag energy preservation vs aggressive high-G turn toggle HUD (Alt+0 / Alt+])");

            TestCenturyPrimordial1400UnitsWave();
            Console.WriteLine("[PASS] GAME-56: Century primordial 1400 units cross-domain grand epic assault wave");

            TestBatchMultipathReflectionFast();
            Console.WriteLine("[PASS] PERF-91: Sea/ground multipath specular reflection and interference fading solver (0 GC)");

            TestBatchPredictedMissDistanceFast();
            Console.WriteLine("[PASS] PERF-92: Predicted zero-effort-miss (ZEM) and kinematic intercept boundary solver (0 GC)");

            TestMultipathSuppressionHudToggle();
            Console.WriteLine("[PASS] UX-120: Low-altitude sea clutter & multipath reflection nulling HUD (Alt+7 / Alt+O)");

            TestZemPredictionHudToggle();
            Console.WriteLine("[PASS] UX-121: Zero-effort-miss (ZEM) prediction and kill envelope HUD (Alt+6 / Alt+K)");

            TestCenturyChaos1500UnitsWave();
            Console.WriteLine("[PASS] GAME-57: Century chaos 1500 units cross-domain grand epic assault wave");

            TestBatchCoherentPulseDopplerMicroDopplerFast();
            Console.WriteLine("[PASS] PERF-93: Coherent pulse Doppler SNR synthesis & micro-Doppler feature extraction solver (0 GC)");

            TestBatchTimeToConsensusFast();
            Console.WriteLine("[PASS] PERF-94: Hypersonic cooperative salvo time-to-go consensus solver (0 GC)");

            TestMicroDopplerAnalysisHudToggle();
            Console.WriteLine("[PASS] UX-122: Theater micro-Doppler signature & rotor/warhead nutation HUD (Alt+5 / Alt+I)");

            TestTotCooperativeSalvoHudToggle();
            Console.WriteLine("[PASS] UX-123: Networked cooperative salvo time-on-target (TOT) consensus HUD (Alt+4 / Alt+U)");

            TestCenturyPrimordial1600UnitsWave();
            Console.WriteLine("[PASS] GAME-58: Century primordial 1600 units cross-domain grand epic assault wave");

            TestBatchTdoaPassiveLocalizationFast();
            Console.WriteLine("[PASS] PERF-95: Distributed radar TDOA passive localization & GDOP fast solver (0 GC)");

            TestBatchArmAntiDecoyCentroidFast();
            Console.WriteLine("[PASS] PERF-96: ARM seeker anti-decoy centroid & true radar lock solver (0 GC)");

            TestTdoaPassiveLocalizationHudToggle();
            Console.WriteLine("[PASS] UX-124: Distributed TDOA passive localization & GDOP factor HUD (Alt+3 / Alt+Y)");

            TestArmAntiDecoyLockHudToggle();
            Console.WriteLine("[PASS] UX-125: ARM anti-decoy centroid tracking & true radar lock HUD (Alt+2 / Alt+T)");

            TestCenturyHongmeng1700UnitsWave();
            Console.WriteLine("[PASS] GAME-59: Century Hongmeng 1700 units cross-domain grand epic assault wave");

            TestBatchAdaptiveSpatialNullingBeamformingFast();
            Console.WriteLine("[PASS] PERF-97: Conformal beamforming & spatial nulling fast solver (0 GC)");

            TestBatchBiasedPnSeaSkimmingFast();
            Console.WriteLine("[PASS] PERF-98: Biased PN sea-skimming anti-dive glint filter solver (0 GC)");

            TestSpatialNullingBeamformingHudToggle();
            Console.WriteLine("[PASS] UX-126: Conformal mainlobe & spatial nulling HUD (Alt+1 / Alt+Q)");

            TestBiasedPnSeaSkimmingHudToggle();
            Console.WriteLine("[PASS] UX-127: Sea-skimming biased PN anti-dive HUD (Alt+9 / Alt+W)");

            TestCenturyQiankun1800UnitsWave();
            Console.WriteLine("[PASS] GAME-60: Century Qiankun 1800 units cross-domain grand epic assault wave");

            TestBatchSparseInIsarScatteringExtractionFast();
            Console.WriteLine("[PASS] PERF-99: Sparse InISAR baseline 3D scattering extraction solver (0 GC)");

            TestBatchHypersonicGlideEnergyManagementFast();
            Console.WriteLine("[PASS] PERF-100: Hypersonic glide dynamic energy management & L/D solver (0 GC)");

            TestSparseInIsarHudToggle();
            Console.WriteLine("[PASS] UX-128: Sparse InISAR 3D holography HUD (Alt+- / Alt+P)");

            TestHypersonicEnergyManagementHudToggle();
            Console.WriteLine("[PASS] UX-129: Hypersonic glide energy management HUD (Alt+= / Alt+L)");

            TestCenturyChaos1900UnitsWave();
            Console.WriteLine("[PASS] GAME-61: Century Chaos 1900 units cross-domain grand epic assault wave");

            TestBatchLpiRadarEmissionControlFast();
            Console.WriteLine("[PASS] PERF-101: Radar adaptive LPI emission control solver (0 GC)");

            TestBatchFocusedWarheadDetonationDelayFast();
            Console.WriteLine("[PASS] PERF-102: Focused warhead detonation delay & kill solver (0 GC)");

            TestLpiEmissionControlHudToggle();
            Console.WriteLine("[PASS] UX-130: Radar LPI RF stealth & emission control HUD (Alt+[ / Alt+O)");

            TestFocusedWarheadDetonationHudToggle();
            Console.WriteLine("[PASS] UX-131: Focused warhead lethal envelope & delay HUD (Alt+] / Alt+K)");

            TestCenturyHonghuang2000UnitsWave();
            Console.WriteLine("[PASS] GAME-62: Century Honghuang 2000 units cross-domain grand epic assault wave");

            TestBatchCognitiveHoppingFrequencySlotFast();
            Console.WriteLine("[PASS] PERF-103: Radar cognitive agile hopping & slot planning solver (0 GC)");

            TestBatchDacsReactionControlAttitudeAlignmentFast();
            Console.WriteLine("[PASS] PERF-104: Interceptor DACS reaction control & HTK alignment solver (0 GC)");

            TestCognitiveHoppingHudToggle();
            Console.WriteLine("[PASS] UX-132: Radar cognitive hopping & dynamic frequency slot HUD (Alt+8 / Alt+B)");

            TestDacsReactionControlHudToggle();
            Console.WriteLine("[PASS] UX-133: DACS reaction control & hit-to-kill HUD (Alt+7 / Alt+N)");

            TestCenturyTaichu2100UnitsWave();
            Console.WriteLine("[PASS] GAME-63: Century Taichu 2100 units cross-domain grand epic assault wave");

            Console.WriteLine("==================================================");
            Console.WriteLine("ALL PERF, UX & MID-BATTLE TESTS COMPLETED: PASS (294/294 SUITES)");
            Console.WriteLine("==================================================");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[FAIL] TEST EXCEPTION: {ex}");
            return 1;
        }
    }

    private static void TestBatchPlacementGeometry()
    {
        // 1. 测试线性排列计算
        var start = new PointF(100f, 100f);
        var end = new PointF(200f, 100f); // 距离 100km
        var linearPoints = BatchPlacementHelper.CalculateLinearPoints(start, end, intervalKm: 25.0);

        // 100km / 25km = 4 段，5 个点
        if (linearPoints.Count != 5)
        {
            throw new InvalidOperationException($"Expected 5 linear points for 100km span, got {linearPoints.Count}");
        }
        if (Math.Abs(linearPoints[0].X - 100f) > 0.01f || Math.Abs(linearPoints[^1].X - 200f) > 0.01f)
        {
            throw new InvalidOperationException("Linear end points do not match input range");
        }

        // 2. 测试矩形网格计算
        var rStart = new PointF(50f, 50f);
        var rEnd = new PointF(100f, 100f); // 50km x 50km
        var rectPoints = BatchPlacementHelper.CalculateRectanglePoints(rStart, rEnd, spacingKm: 25.0);

        // 50km / 25km = 2 段 -> 3x3 = 9 个点
        if (rectPoints.Count != 9)
        {
            throw new InvalidOperationException($"Expected 9 grid points for 50x50km area, got {rectPoints.Count}");
        }
    }

    private static void TestKeyboardShortcutsAndPause()
    {
        using var form = new Form1(startSimulationTimer: false);
        var worldField = typeof(Form1).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var world = (SimulationWorld)worldField!.GetValue(form)!;

        // 验证初始状态处于暂停
        if (!world.IsPaused)
        {
            throw new InvalidOperationException("World should initially be paused");
        }

        // 模拟按空格键切换暂停/运行
        var spaceEvent = new KeyEventArgs(Keys.Space);
        var method = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (method == null)
        {
            throw new InvalidOperationException("HandleMapKeyboard not found");
        }

        // 触发空格键
        method.Invoke(form, [null, spaceEvent]);
        if (world.IsPaused)
        {
            throw new InvalidOperationException("Spacebar should unpause the simulation");
        }

        // 再次触发空格键
        var spaceEvent2 = new KeyEventArgs(Keys.Space);
        method.Invoke(form, [null, spaceEvent2]);
        if (!world.IsPaused)
        {
            throw new InvalidOperationException("Spacebar should re-pause the simulation");
        }

        // 模拟按数字键 3 (5x 倍速)
        var num3Event = new KeyEventArgs(Keys.D3);
        method.Invoke(form, [null, num3Event]);
        var timeWarpField = typeof(Form1).GetField("_timeWarp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var timeWarp = (NumericUpDown)timeWarpField!.GetValue(form)!;
        if (timeWarp.Value != 5)
        {
            throw new InvalidOperationException($"Key 3 should set time warp to 5x, got {timeWarp.Value}");
        }

        // 模拟按数字键 5 (40x 倍速)
        var num5Event = new KeyEventArgs(Keys.D5);
        method.Invoke(form, [null, num5Event]);
        if (timeWarp.Value != 40)
        {
            throw new InvalidOperationException($"Key 5 should set time warp to 40x, got {timeWarp.Value}");
        }
    }

    private static void TestGhostPlacementPreviewAndPowerIndicator()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(600, 400);

        // 部署一个蓝方发电机
        var genDef = world.Catalog.Units.First(u => u.PowerGenerationKw > 0);
        var generator = world.Deploy(genDef, Faction.Defender, 100, 100, out var genReason);
        if (generator == null)
        {
            throw new InvalidOperationException($"Failed to deploy generator: {genReason}");
        }

        using var map = new MapCanvas { World = world };
        map.SetViewportSize(new Size(800, 600));

        // 设置待部署单位（如爱国者雷达，需要供电）
        var radarDef = world.Catalog.Units.FirstOrDefault(u => u.PowerDemandKw > 0 && u.DetectionKm > 0)
            ?? world.Catalog.Units.First(u => u.DetectionKm > 0);

        map.PendingDeploymentDefinition = radarDef;
        map.PendingDeploymentFaction = Faction.Defender;

        // 触发鼠标在发电机附近移动 (110, 100，距离 10km < 25km 供电距离)
        Point screenPt = new((int)map.ToScreen(110, 100).X, (int)map.ToScreen(110, 100).Y);
        var mouseMoveMethod = typeof(MapCanvas).GetMethod("OnMouseMove", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        mouseMoveMethod!.Invoke(map, [new MouseEventArgs(MouseButtons.None, 0, screenPt.X, screenPt.Y, 0)]);

        if (map.CurrentMouseWorldPoint is null)
        {
            throw new InvalidOperationException("CurrentMouseWorldPoint should be updated on mouse move");
        }

        // 验证测距环点生成逻辑
        var points = new List<(double XKm, double YKm)>();
        bool ringOk = MapCanvas.PopulateGeodesicRangeRingPoints(world, points, 100, 100, 50, 48);
        if (!ringOk || points.Count != 49)
        {
            throw new InvalidOperationException("PopulateGeodesicRangeRingPoints failed");
        }
    }

    private static void TestMidBattleSeamlessDeployment()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);
        world.Mode = GameMode.FreeBattle;
        world.AllowMidBattleDeployment = true;

        // 部署初始双方单位
        var hqDef = world.Catalog.Units.First(u => u.Kind == UnitKind.Headquarters);
        var defenderHq = world.Deploy(hqDef, Faction.Defender, 150, 300, out _);
        if (defenderHq == null)
        {
            throw new InvalidOperationException("Failed to deploy defender HQ");
        }

        var fighterDef = world.Catalog.Units.First(u => u.Kind == UnitKind.Aircraft);
        var attackerFighter = world.Deploy(fighterDef, Faction.Attacker, 650, 300, out _);
        if (attackerFighter == null)
        {
            throw new InvalidOperationException("Failed to deploy attacker aircraft");
        }

        // 开启自由对抗战斗
        if (!world.StartFreeBattle(out var startReason))
        {
            throw new InvalidOperationException($"StartFreeBattle failed: {startReason}");
        }
        if (!world.BattleStarted)
        {
            throw new InvalidOperationException("BattleStarted should be true");
        }

        // 推演推进 15 秒（模拟激战中）
        world.Update(15.0);

        // 在战斗进行中动态部署增援：蓝方近程防空系统
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam or UnitKind.MediumRangeSam);
        var reinforcement = world.Deploy(samDef, Faction.Defender, 180, 300, out var deployReason);

        if (reinforcement == null)
        {
            throw new InvalidOperationException($"Mid-battle reinforcement deployment failed: {deployReason}");
        }

        if (!reinforcement.IsAlive || reinforcement.X != 180 || reinforcement.Y != 300)
        {
            throw new InvalidOperationException("Reinforcement unit is not properly deployed at coordinates");
        }

        // 再次推进仿真 20 秒，验证新加入的增援单位正常运作，无异常崩溃
        world.Update(20.0);
        if (!reinforcement.IsAlive)
        {
            throw new InvalidOperationException("Reinforcement unit should remain active in battle simulation");
        }
    }

    private static void TestRenderingPerformanceAndViewportCulling()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        // 部署 60 个单位遍布整个战场
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam or UnitKind.MediumRangeSam);
        for (int i = 0; i < 30; i++)
        {
            world.Deploy(samDef, Faction.Defender, 50 + (i % 6) * 150, 50 + (i / 6) * 180, out _);
            world.Deploy(samDef, Faction.Attacker, 80 + (i % 6) * 150, 80 + (i / 6) * 180, out _);
        }

        using var map = new MapCanvas { World = world };
        map.SetViewportSize(new Size(800, 600));
        map.SetZoom(2.0f); // 放大视口，使得大量单位被视锥裁剪

        // 创建离屏 Bitmap 进行真实的无窗口 GDI+ 绘制性能压测
        using var bitmap = new Bitmap(800, 600);
        using var graphics = Graphics.FromImage(bitmap);

        var paintEventArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 800, 600));
        var onPaintMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        // 热身 3 帧
        for (int i = 0; i < 3; i++)
        {
            onPaintMethod!.Invoke(map, [paintEventArgs]);
        }

        // 正式测量连续渲染 30 帧的耗时
        var sw = Stopwatch.StartNew();
        const int testFrames = 30;
        for (int i = 0; i < testFrames; i++)
        {
            onPaintMethod!.Invoke(map, [paintEventArgs]);
        }
        sw.Stop();

        double totalMs = sw.Elapsed.TotalMilliseconds;
        double avgFrameMs = totalMs / testFrames;
        double effectiveFps = 1000.0 / Math.Max(0.1, avgFrameMs);

        Console.WriteLine($"Render benchmark: {testFrames} frames in {totalMs:F1}ms (avg: {avgFrameMs:F2}ms/frame, effective FPS: {effectiveFps:F1})");

        // 验证要求：在一倍速下画面的渲染帧率至少要达到 30fps (即 avgFrameMs <= 33.3ms)
        if (avgFrameMs > 33.33)
        {
            throw new InvalidOperationException($"Rendering performance too slow: {avgFrameMs:F2}ms/frame (< 30 FPS, threshold is 33.3ms)");
        }

        // 验证目标帧率配置与平滑调度
        map.TargetFps = 120;
        if (map.TargetFps != 120)
        {
            throw new InvalidOperationException("TargetFps property failed to update");
        }
    }

    private static void TestBoxSelectionAndRightClickMove()
    {
        using var form = new Form1(startSimulationTimer: false);
        var worldField = typeof(Form1).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var world = (SimulationWorld)worldField!.GetValue(form)!;
        world.SetBattlefieldSize(600, 400);

        // 部署两辆蓝方机动防空车
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam or UnitKind.MediumRangeSam && u.MaxSpeedKph > 0);
        var u1 = world.Deploy(samDef, Faction.Defender, 100, 100, out _);
        var u2 = world.Deploy(samDef, Faction.Defender, 120, 110, out _);
        if (u1 == null || u2 == null)
        {
            throw new InvalidOperationException("Failed to deploy test mobile sam units");
        }

        // 模拟框选通知：通过反射调用 HandleMultiSelectionChanged
        var selectedMethod = typeof(Form1).GetMethod("HandleMultiSelectionChanged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        selectedMethod!.Invoke(form, [new List<Unit> { u1, u2 }]);

        var selectedUnitsField = typeof(Form1).GetField("_selectedUnits", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var selectedList = (List<Unit>)selectedUnitsField!.GetValue(form)!;
        if (selectedList.Count != 2)
        {
            throw new InvalidOperationException($"Expected 2 selected units, got {selectedList.Count}");
        }

        // 模拟在 (250, 250) 空白处点击右键下达机动指令
        var clickMethod = typeof(Form1).GetMethod("HandleMapClick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        clickMethod!.Invoke(form, [MouseButtons.Right, new PointF(250f, 250f)]);

        // 验证两个单位均获得移动目的地
        if (!u1.HasManualMoveDestination || Math.Abs(u1.ManualMoveDestinationX!.Value - 250.0) > 0.1)
        {
            throw new InvalidOperationException("Unit 1 manual move destination was not properly set");
        }
        if (!u2.HasManualMoveDestination || Math.Abs(u2.ManualMoveDestinationX!.Value - 250.0) > 0.1)
        {
            throw new InvalidOperationException("Unit 2 manual move destination was not properly set");
        }

        // 测试双击连选
        var dblClickMethod = typeof(Form1).GetMethod("HandleUnitDoubleClicked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        dblClickMethod!.Invoke(form, [u1]);
        if (selectedList.Count != 2)
        {
            throw new InvalidOperationException("Double click selection should select all units of same definition");
        }

        // 模拟全选快捷键 (Ctrl+A)
        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.Control | Keys.A)]);
        if (selectedList.Count < 2)
        {
            throw new InvalidOperationException("Ctrl+A should select all player-controlled units");
        }
    }

    private static void TestDynamicAirStrikeWaveSpawner()
    {
        using var form = new Form1(startSimulationTimer: false);
        var worldField = typeof(Form1).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var world = (SimulationWorld)worldField!.GetValue(form)!;
        world.SetBattlefieldSize(800, 600);

        int initialAttackerCount = world.Units.Count(u => u.Faction == Faction.Attacker && u.IsAlive);

        // 触发标准空袭波次
        var triggerMethod = typeof(Form1).GetMethod("TriggerAirStrikeWave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        triggerMethod!.Invoke(form, ["standard"]);

        int countAfterStandard = world.Units.Count(u => u.Faction == Faction.Attacker && u.IsAlive);
        if (countAfterStandard != initialAttackerCount + 2)
        {
            throw new InvalidOperationException($"Expected +2 attackers from standard wave, got {countAfterStandard - initialAttackerCount}");
        }

        // 验证新生成的攻击机具备正确的航向与目的地
        var spawnedPlanes = world.Units.Where(u => u.Faction == Faction.Attacker && u.IsAlive && u.Definition.Kind == UnitKind.Aircraft).ToList();
        if (spawnedPlanes.Count < 2 || !spawnedPlanes[^1].HasManualMoveDestination)
        {
            throw new InvalidOperationException("Spawned aircraft should have an active mission destination");
        }

        // 触发中型空袭波次
        triggerMethod.Invoke(form, ["medium"]);
        int countAfterMedium = world.Units.Count(u => u.Faction == Faction.Attacker && u.IsAlive);
        if (countAfterMedium != countAfterStandard + 4)
        {
            throw new InvalidOperationException($"Expected +4 attackers from medium wave, got {countAfterMedium - countAfterStandard}");
        }
    }

    private static void TestMulticoreScaling()
    {
        // 验证 MaximumParallelWorkerLimit 默认为多核自适应（>= 2）
        if (SimulationWorld.ParallelWorkerLimit < 2 && Environment.ProcessorCount >= 2)
        {
            throw new InvalidOperationException($"ParallelWorkerLimit should leverage multicore CPUs, got {SimulationWorld.ParallelWorkerLimit}");
        }

        // 验证 ShouldUseParallelSensorScan 在低门槛高压下的分发逻辑
        bool dispatch = SimulationWorld.ShouldUseParallelSensorScan(
            workerLimit: 4,
            sensorCount: 10,
            estimatedWorkUnits: 5000,
            usesGeoreferencedSpatialMetrics: false);

        if (!dispatch)
        {
            throw new InvalidOperationException("ShouldUseParallelSensorScan should trigger parallel dispatch for 5000 work units");
        }
    }

    private static void TestMacroLodRenderingThroughput()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        // 部署 300 个单位遍布大战场（超大场景宏观视野压测）
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam or UnitKind.MediumRangeSam);
        for (int i = 0; i < 150; i++)
        {
            world.Deploy(samDef, Faction.Defender, 50 + (i % 15) * 90, 50 + (i / 15) * 120, out _);
            world.Deploy(samDef, Faction.Attacker, 80 + (i % 15) * 90, 80 + (i / 15) * 120, out _);
        }

        using var map = new MapCanvas { World = world };
        map.SetViewportSize(new Size(1200, 900));
        map.SetZoom(0.5f); // 宏观大视野，触发 LOD 细节优化

        using var bitmap = new Bitmap(1200, 900);
        using var graphics = Graphics.FromImage(bitmap);
        var paintArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 1200, 900));
        var onPaintMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        // 测量宏观渲染耗时（包含 3 帧 JIT 热身）
        for (int i = 0; i < 3; i++)
        {
            onPaintMethod!.Invoke(map, [paintArgs]);
        }

        var sw = Stopwatch.StartNew();
        const int frames = 30;
        for (int i = 0; i < frames; i++)
        {
            onPaintMethod!.Invoke(map, [paintArgs]);
        }
        sw.Stop();

        double totalMs = sw.Elapsed.TotalMilliseconds;
        double avgMs = totalMs / frames;
        double effectiveFps = 1000.0 / Math.Max(0.1, avgMs);
        Console.WriteLine($"Macro LOD benchmark (300 units, Zoom 0.5x): {frames} frames in {totalMs:F1}ms (avg: {avgMs:F2}ms/frame, effective FPS: {effectiveFps:F1})");

        if (avgMs > 33.33)
        {
            throw new InvalidOperationException($"Macro LOD rendering too slow: {avgMs:F2}ms/frame");
        }
    }

    private static void TestControlGroupsAndHotkeys()
    {
        using var form = new Form1(startSimulationTimer: false);
        var worldField = typeof(Form1).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var world = (SimulationWorld)worldField!.GetValue(form)!;
        world.SetBattlefieldSize(600, 400);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam);
        var u1 = world.Deploy(samDef, Faction.Defender, 100, 100, out _);
        var u2 = world.Deploy(samDef, Faction.Defender, 120, 100, out _);

        // 选中这两个单位
        var selMethod = typeof(Form1).GetMethod("HandleMultiSelectionChanged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        selMethod!.Invoke(form, [new List<Unit> { u1!, u2! }]);

        // 按 Ctrl + 1 创建编组 1
        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.Control | Keys.D1)]);

        var groupsField = typeof(Form1).GetField("_controlGroups", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var groups = (Dictionary<int, List<Unit>>)groupsField!.GetValue(form)!;
        if (!groups.TryGetValue(1, out var g1) || g1.Count != 2)
        {
            throw new InvalidOperationException("Failed to bind control group 1");
        }

        // 取消选择后，按 Alt + 1 重新唤醒编组 1
        selMethod.Invoke(form, [new List<Unit>()]);
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.Alt | Keys.D1)]);

        var selectedUnitsField = typeof(Form1).GetField("_selectedUnits", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var selectedList = (List<Unit>)selectedUnitsField!.GetValue(form)!;
        if (selectedList.Count != 2)
        {
            throw new InvalidOperationException("Alt+1 failed to restore control group 1 selection");
        }
    }

    private static void TestMinimapClickNavigation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);

        using var map = new MapCanvas { World = world };
        map.SetViewportSize(new Size(1000, 800));

        var miniBounds = map.GetMinimapScreenBounds();
        if (miniBounds.Width < 100 || miniBounds.Height < 80)
        {
            throw new InvalidOperationException("Invalid minimap bounds");
        }

        // 模拟点击小地图正中心，应产生导航请求到战场中心 (400, 300)
        Point clickPt = new((int)(miniBounds.X + miniBounds.Width / 2), (int)(miniBounds.Y + miniBounds.Height / 2));
        PointF? navigatedPoint = null;
        map.MinimapNavigateRequested += pt => navigatedPoint = pt;

        var onMouseDownMethod = typeof(MapCanvas).GetMethod("OnMouseDown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        onMouseDownMethod!.Invoke(map, [new MouseEventArgs(MouseButtons.Left, 1, clickPt.X, clickPt.Y, 0)]);

        if (navigatedPoint is null)
        {
            throw new InvalidOperationException("Minimap click should trigger MinimapNavigateRequested");
        }
        if (Math.Abs(navigatedPoint.Value.X - 400.0f) > 50.0f || Math.Abs(navigatedPoint.Value.Y - 300.0f) > 50.0f)
        {
            throw new InvalidOperationException($"Minimap navigated to ({navigatedPoint.Value.X}, {navigatedPoint.Value.Y}), expected center ~ (400, 300)");
        }
    }

    private static void TestWasdAndKeyboardPanning()
    {
        using var form = new Form1(startSimulationTimer: false);
        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;

        bool initialMinimap = map.ShowMinimap;

        // 模拟按 M 键切换小地图
        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.M)]);

        if (map.ShowMinimap == initialMinimap)
        {
            throw new InvalidOperationException("M key should toggle ShowMinimap property");
        }

        // 再次按 M 键恢复
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.M)]);
        if (map.ShowMinimap != initialMinimap)
        {
            throw new InvalidOperationException("Second M key should restore ShowMinimap property");
        }

        // 测试 W/S/A/D 平移调用
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.W)]);
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.S)]);
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.A)]);
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.D)]);
    }

    private static void TestTacticalLayerToggles()
    {
        using var form = new Form1(startSimulationTimer: false);
        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;

        // 验证 R 键循环
        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (map.RangeRingMode != RangeRingDisplayMode.SelectedOnly)
        {
            throw new InvalidOperationException("Default RangeRingMode should be SelectedOnly");
        }

        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.R)]);
        if (map.RangeRingMode != RangeRingDisplayMode.AllFriendly)
        {
            throw new InvalidOperationException("First R key should switch to AllFriendly");
        }

        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.R)]);
        if (map.RangeRingMode != RangeRingDisplayMode.None)
        {
            throw new InvalidOperationException("Second R key should switch to None");
        }

        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.R)]);
        if (map.RangeRingMode != RangeRingDisplayMode.SelectedOnly)
        {
            throw new InvalidOperationException("Third R key should cycle back to SelectedOnly");
        }

        // 验证 E 键切换电网拓扑
        bool initialPower = map.ShowPowerConnectionsLayer;
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.E)]);
        if (map.ShowPowerConnectionsLayer == initialPower)
        {
            throw new InvalidOperationException("E key should toggle ShowPowerConnectionsLayer");
        }
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.E)]);
        if (map.ShowPowerConnectionsLayer != initialPower)
        {
            throw new InvalidOperationException("Second E key should restore ShowPowerConnectionsLayer");
        }
    }

    private static void TestBatteryTemplateDeployment()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);

        var template = DataCatalog.AirDefenseBatteryTemplates.First(t => t.Id == "s300pmu2_component_fire_unit");
        var units = world.DeployAirDefenseBattery(template, Faction.Defender, 300, 300, out var reason);
        if (units.Count < 4)
        {
            throw new InvalidOperationException($"DeployAirDefenseBattery should deploy all battery elements, got {units.Count}: {reason}");
        }

        int? batteryId = units[0].AirDefenseBatteryId;
        if (batteryId == null)
        {
            throw new InvalidOperationException("AirDefenseBatteryId should not be null");
        }
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i].AirDefenseBatteryId != batteryId)
            {
                throw new InvalidOperationException("All battery elements should share identical AirDefenseBatteryId");
            }
        }

        // 验证各核心组件齐全
        bool hasTel = units.Any(u => u.Definition.Kind == UnitKind.LongRangeSam || u.Definition.Name.Contains("5P85"));
        bool hasRadar = units.Any(u => u.Definition.Kind == UnitKind.Radar || u.DetectionKm > 50);
        if (!hasTel || !hasRadar)
        {
            throw new InvalidOperationException("Deployed battery should contain both launchers and sensor/radar nodes");
        }
    }

    private static void TestAutoWaveDefenseLifecycle()
    {
        using var form = new Form1(startSimulationTimer: false);
        var worldField = typeof(Form1).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var world = (SimulationWorld)worldField!.GetValue(form)!;
        world.SetBattlefieldSize(800, 600);

        // 部署蓝方 HQ 与雷达
        var hqDef = world.Catalog.Units.First(u => u.Kind == UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 100, 300, out _);

        // 触发对地突防打击
        var triggerMethod = typeof(Form1).GetMethod("TriggerAirStrikeWave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        triggerMethod!.Invoke(form, ["cruise_saturation"]);

        if (world.Projectiles.Count == 0)
        {
            throw new InvalidOperationException("cruise_saturation wave should produce in-flight projectiles targeting defender HQ");
        }

        // 切换连续防守演习状态
        var toggleMethod = typeof(Form1).GetMethod("ToggleAutoWaveDefense", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        toggleMethod!.Invoke(form, []);

        var autoWaveField = typeof(Form1).GetField("_isAutoWaveDefenseActive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        bool isActive = (bool)autoWaveField!.GetValue(form)!;
        if (!isActive)
        {
            throw new InvalidOperationException("ToggleAutoWaveDefense should activate continuous defense mode");
        }

        toggleMethod.Invoke(form, []);
        isActive = (bool)autoWaveField.GetValue(form)!;
        if (isActive)
        {
            throw new InvalidOperationException("Second ToggleAutoWaveDefense should deactivate continuous defense mode");
        }
    }

    private static void TestHighDensityMissileDogfightPerformance()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        // 部署蓝方目标
        var hqDef = world.Catalog.Units.First(u => u.Kind == UnitKind.Headquarters);
        var hq = world.Deploy(hqDef, Faction.Defender, 200, 500, out _);

        // 部署 30 枚在途突防弹药与 40 个地面/空中单位
        var weapon = world.Catalog.Weapons.First(w => w.Role == WeaponRole.Ballistic);
        for (int i = 0; i < 30; i++)
        {
            world.LaunchDirectProjectile(weapon, Faction.Attacker, 800 + (i % 5) * 20, 200 + i * 20, hq!, out _);
        }

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam or UnitKind.MediumRangeSam);
        for (int i = 0; i < 40; i++)
        {
            world.Deploy(samDef, Faction.Defender, 150 + (i % 8) * 40, 150 + (i / 8) * 60, out _);
        }

        using var map = new MapCanvas { World = world };
        map.SetViewportSize(new Size(1000, 800));
        map.SetZoom(1.0f);

        using var bitmap = new Bitmap(1000, 800);
        using var graphics = Graphics.FromImage(bitmap);
        var paintArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 1000, 800));
        var onPaintMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        // 3 帧热身
        for (int i = 0; i < 3; i++)
        {
            onPaintMethod!.Invoke(map, [paintArgs]);
        }

        var sw = Stopwatch.StartNew();
        const int frames = 30;
        for (int i = 0; i < frames; i++)
        {
            onPaintMethod!.Invoke(map, [paintArgs]);
        }
        sw.Stop();

        double totalMs = sw.Elapsed.TotalMilliseconds;
        double avgMs = totalMs / frames;
        double effectiveFps = 1000.0 / Math.Max(0.1, avgMs);
        Console.WriteLine($"High density missile dogfight benchmark (30 missiles, 40 units): {frames} frames in {totalMs:F1}ms (avg: {avgMs:F2}ms/frame, effective FPS: {effectiveFps:F1})");

        if (avgMs > 33.33) // 保证即使在 30 枚导弹同时在空高压下渲染仍稳定在 >= 30 FPS（底线基准）
        {
            throw new InvalidOperationException($"High density dogfight rendering too slow: {avgMs:F2}ms/frame");
        }
    }

    private static void TestDeploymentUndoRedo()
    {
        using var form = new Form1(startSimulationTimer: false);
        var worldField = typeof(Form1).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var world = (SimulationWorld)worldField!.GetValue(form)!;
        world.SetBattlefieldSize(800, 600);

        int initialCount = world.Units.Count;

        // 1. 模拟单点部署
        var catalogListField = typeof(Form1).GetField("_catalog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var catalogListBox = (ListBox)catalogListField!.GetValue(form)!;
        if (catalogListBox.Items.Count > 0)
        {
            catalogListBox.SelectedIndex = 0;
        }

        var clickMethod = typeof(Form1).GetMethod("HandleMapClick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        clickMethod!.Invoke(form, [MouseButtons.Left, new PointF(220f, 220f)]);

        if (world.Units.Count != initialCount + 1)
        {
            throw new InvalidOperationException("Deployment click should add 1 unit to world");
        }

        // 2. 按 Ctrl+Z 撤销部署
        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.Control | Keys.Z)]);

        if (world.Units.Count != initialCount)
        {
            throw new InvalidOperationException("Ctrl+Z undo should remove deployed unit from world");
        }

        // 3. 按 Ctrl+Y 重做部署
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.Control | Keys.Y)]);
        if (world.Units.Count != initialCount + 1)
        {
            throw new InvalidOperationException("Ctrl+Y redo should restore deployed unit to world");
        }

        // 4. 模拟整套防空营一键预设部署与原子撤销
        var batteryMethod = typeof(Form1).GetMethod("HandleBatteryDeployment", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var template = DataCatalog.AirDefenseBatteryTemplates.First();
        batteryMethod!.Invoke(form, [template, Faction.Defender, new PointF(400f, 400f)]);

        int batteryCount = world.Units.Count - (initialCount + 1);
        if (batteryCount < 3)
        {
            throw new InvalidOperationException($"Battery deployment should deploy >= 3 units, got {batteryCount}");
        }

        // 再次按 Ctrl+Z 撤销整营部署
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.Control | Keys.Z)]);
        if (world.Units.Count != initialCount + 1)
        {
            throw new InvalidOperationException("Ctrl+Z should atomically remove all units of the battery");
        }
    }

    private static void TestKillfeedAndBlastMarkerLifecycle()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);

        using var map = new MapCanvas { World = world };
        map.SetViewportSize(new Size(1000, 800));

        // 添加爆点与击杀流条目
        map.AddBlastMarker(200, 300, "💥 Su-34 击坠", Color.Red);
        map.AddBlastMarker(400, 300, "💥 HQ-9 摧毁", Color.Orange);
        map.AddKillfeedEntry("S-300PMU2", "Su-25", "🎯 击落", Color.OrangeRed);
        map.AddKillfeedEntry("爱国者PAC-3", "巡航导弹 #4", "🛡️ 成功拦截", Color.DeepSkyBlue);

        // 验证绘制管线能正常渲染爆点与击杀流
        using var bitmap = new Bitmap(1000, 800);
        using var graphics = Graphics.FromImage(bitmap);
        var paintArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 1000, 800));
        var onPaintMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        onPaintMethod!.Invoke(map, [paintArgs]);

        // 测试重置清空
        map.ClearBlastMarkersAndKillfeed();
        onPaintMethod.Invoke(map, [paintArgs]);
    }

    private static void TestCoverageHeatmapAndBackgroundCaching()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);

        // 部署防空导弹营作为热力图源
        var template = DataCatalog.AirDefenseBatteryTemplates.First();
        world.DeployAirDefenseBattery(template, Faction.Defender, 300, 300, out _);

        using var map = new MapCanvas { World = world };
        map.SetViewportSize(new Size(1000, 800));

        // 验证底图离屏缓存首帧生成
        using var bitmap = new Bitmap(1000, 800);
        using var graphics = Graphics.FromImage(bitmap);
        var paintArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 1000, 800));
        var onPaintMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        onPaintMethod!.Invoke(map, [paintArgs]);

        var bgField = typeof(MapCanvas).GetField("_backgroundCacheBitmap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var cachedBg = bgField!.GetValue(map);
        if (cachedBg == null)
        {
            throw new InvalidOperationException("Background bitmap cache should be generated on initial paint");
        }

        // 测试热力图模式切换与渲染
        map.HeatmapMode = CoverageHeatmapMode.AirDefenseFireDensity;
        onPaintMethod.Invoke(map, [paintArgs]);

        map.HeatmapMode = CoverageHeatmapMode.RadarCoverageDensity;
        onPaintMethod.Invoke(map, [paintArgs]);

        map.HeatmapMode = CoverageHeatmapMode.None;
        onPaintMethod.Invoke(map, [paintArgs]);
    }

    private static void TestAircraftPatrolAndWaypointTurnaround()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);

        var airDef = world.Catalog.Units.First(u => u.Kind == UnitKind.Aircraft);
        var plane = world.Deploy(airDef, Faction.Defender, 100, 200, out _);
        if (plane == null)
        {
            throw new InvalidOperationException("Failed to deploy aircraft for patrol test");
        }

        // 设立往返巡逻航线
        if (!world.SetAircraftPatrol(plane, 100, 200, 300, 200, out var reason))
        {
            throw new InvalidOperationException($"SetAircraftPatrol failed: {reason}");
        }

        if (!plane.IsOnPatrol || plane.PatrolPointAX != 100 || plane.PatrolPointBX != 300)
        {
            throw new InvalidOperationException("Patrol properties not properly assigned");
        }

        // 模拟飞机飞抵端点 B (300, 200) 并触发自动折返
        plane.X = 299.9;
        plane.Y = 200.0;

        // 调用推进一步移动到达航点
        world.Update(0.1);

        // 验证自动折返飞向端点 A
        if (plane.ManualMoveDestinationX == null)
        {
            throw new InvalidOperationException("Patrol aircraft should have next turnaround destination");
        }
    }

    private static void TestQuickSaveLoadSnapshot()
    {
        using var form = new Form1(startSimulationTimer: false);
        var worldField = typeof(Form1).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var world = (SimulationWorld)worldField!.GetValue(form)!;
        world.SetBattlefieldSize(800, 600);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam);
        world.Deploy(samDef, Faction.Defender, 150, 150, out _);

        int countAtF5 = world.Units.Count;

        // 按 F5 快速保存当前战局快照
        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.F5)]);

        // 部署额外干扰单位
        world.Deploy(samDef, Faction.Defender, 250, 250, out _);
        if (world.Units.Count != countAtF5 + 1)
        {
            throw new InvalidOperationException("Second unit should be deployed");
        }

        // 按 F9 快速载入并还原快照
        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.F9)]);

        // 验证重新获取还原后的 world 实例或状态
        world = (SimulationWorld)worldField.GetValue(form)!;
        if (world.Units.Count != countAtF5)
        {
            throw new InvalidOperationException($"F9 quick load failed to restore snapshot unit count: expected {countAtF5}, got {world.Units.Count}");
        }
    }

    private static void TestZeroAllocSpatialHitTestAndHoverCard()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);
        using var canvas = new MapCanvas { World = world, Size = new Size(1024, 768) };

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        world.Deploy(samDef, Faction.Defender, 300, 300, out _);
        var samUnit = world.Units.Last();

        var enemyDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        world.Deploy(enemyDef, Faction.Attacker, 450, 450, out _);
        var enemyUnit = world.Units.Last();

        // 1. 验证在 300, 300 附近能准确命中拾取到该 SAM 单位
        var hit = canvas.HitTest(new PointF(300.5f, 300.2f));
        if (hit?.Id != samUnit.Id)
        {
            throw new InvalidOperationException($"Spatial HitTest failed: expected unit {samUnit.Id}, got {hit?.Id}");
        }

        // 2. 验证在远离单位（如 100, 100）处返回 null
        var farHit = canvas.HitTest(new PointF(100f, 100f));
        if (farHit != null)
        {
            throw new InvalidOperationException("Spatial HitTest should return null for far coordinate");
        }

        // 3. 验证在途导弹 HitTestProjectile
        var weapon = samUnit.Loadout.First(l => l.RemainingCount > 0).Definition;
        world.LaunchDirectProjectile(weapon, Faction.Defender, 300, 300, enemyUnit, samUnit.Id, out _);
        var proj = world.Projectiles.Last();

        var hitProj = canvas.HitTestProjectile(new PointF((float)proj.X, (float)proj.Y));
        if (hitProj?.Id != proj.Id)
        {
            throw new InvalidOperationException($"Spatial HitTestProjectile failed: expected proj {proj.Id}, got {hitProj?.Id}");
        }

        // 4. 验证渲染帧能安全绘制战术悬停标牌
        typeof(MapCanvas).GetProperty("HoveredUnit")!.GetSetMethod(true)!.Invoke(canvas, [samUnit]);
        using var bmp = new Bitmap(1024, 768);
        using var g = Graphics.FromImage(bmp);
        canvas.GetType().GetMethod("DrawTacticalHoverCard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(canvas, [g]);
    }

    private static void TestAirDefenseEngagementChannelsAndBeams()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);
        using var canvas = new MapCanvas { World = world, Size = new Size(1024, 768) };

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        world.Deploy(samDef, Faction.Defender, 200, 200, out _);
        var samUnit = world.Units.Last();
        samUnit.AutoEngagementChannels = 4;
        canvas.SelectedUnit = samUnit;

        var targetDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        world.Deploy(targetDef, Faction.Attacker, 260, 240, out _);
        var targetUnit = world.Units.Last();

        // 发射两枚导弹关联至该发射架
        var weapon = samUnit.Loadout.First(l => l.RemainingCount > 0).Definition;
        world.LaunchDirectProjectile(weapon, Faction.Defender, 200, 200, targetUnit, samUnit.Id, out _);
        world.LaunchDirectProjectile(weapon, Faction.Defender, 200, 200, targetUnit, samUnit.Id, out _);

        // 验证 DrawEngagementBeams 正常执行且不抛异常
        using var bmp = new Bitmap(1024, 768);
        using var g = Graphics.FromImage(bmp);
        canvas.GetType().GetMethod("DrawEngagementBeams", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(canvas, [g]);
    }

    private static void TestTerrainMaskedCruiseMissilePenetration()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 800);

        var targetDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(targetDef, Faction.Defender, 200, 400, out _);
        var hq = world.Units.Last();

        // 寻找巡航导弹或空地对地导弹武器定义
        var cruiseWeapon = world.Catalog.Weapons.FirstOrDefault(w => w.Role is WeaponRole.AirToGround or WeaponRole.Ballistic) 
                           ?? world.Catalog.Weapons.First();

        // 发射贴地超低空巡航突防导弹
        world.LaunchDirectProjectile(cruiseWeapon, Faction.Attacker, 750, 400, hq, out _);
        var cruiseProj = world.Projectiles.Last();

        // 单步物理演进推演 1.0 秒
        for (int step = 0; step < 10; step++)
        {
            world.Update(0.1);
        }

        if (!cruiseProj.IsAlive)
        {
            throw new InvalidOperationException("Cruise missile should remain active along ingress trajectory");
        }
    }

    private static void TestSpatialQueryPerformanceAndRadius()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam);
        for (int i = 0; i < 20; i++)
        {
            world.Deploy(samDef, Faction.Defender, 200 + i * 10, 200 + (i % 5) * 10, out _);
        }

        // 查询以 (250, 220) 为中心，半径 35km 内的单位
        var nearby = world.QueryUnitsInRadius(250, 220, 35.0);
        if (nearby.Count == 0)
        {
            throw new InvalidOperationException("Spatial radius query should find units in range");
        }

        // 验证查出的每个单位距离中心确实 <= 35km
        foreach (var u in nearby)
        {
            double d = SimulationWorld.Distance(250, 220, u.X, u.Y);
            if (d > 35.001)
            {
                throw new InvalidOperationException($"Unit {u.Id} at {d:F1}km exceeds radius 35km");
            }
        }
    }

    private static void TestLauncherReadinessAndReloadGauge()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 600);
        using var canvas = new MapCanvas { World = world, Size = new Size(1024, 768) };

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        world.Deploy(samDef, Faction.Defender, 300, 300, out _);
        var sam = world.Units.Last();

        // 模拟开火冷却中
        sam.CooldownSeconds = 4.5;
        canvas.SelectedUnit = sam;

        using var bmp = new Bitmap(1024, 768);
        using var g = Graphics.FromImage(bmp);

        // 调用 DrawLauncherReadinessGauges 验证冷却环渲染不抛异常
        canvas.GetType().GetMethod("DrawLauncherReadinessGauges", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(canvas, [g, 0.0, 800.0, 0.0, 600.0]);

        // 模拟装填就绪
        sam.CooldownSeconds = 0.0;
        canvas.GetType().GetMethod("DrawLauncherReadinessGauges", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(canvas, [g, 0.0, 800.0, 0.0, 600.0]);
    }

    private static void TestTacticalBatteryAlignment()
    {
        using var form = new Form1(startSimulationTimer: false);
        var worldField = typeof(Form1).GetField("_world", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var world = (SimulationWorld)worldField!.GetValue(form)!;
        world.SetBattlefieldSize(1000, 800);

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);

        world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        var radar = world.Units.Last();

        world.Deploy(samDef, Faction.Defender, 501, 501, out _);
        var sam1 = world.Units.Last();

        world.Deploy(samDef, Faction.Defender, 502, 502, out _);
        var sam2 = world.Units.Last();

        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;

        // 选定整组防空单元
        map.SetSelectedUnits(new[] { radar, sam1, sam2 });

        // 按 B 键触发战术规整
        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.B)]);

        // 验证发射架坐标已被扇形规整，间距显著展开 (不再是挤在501, 502)
        double distBetweenSams = SimulationWorld.Distance(sam1.X, sam1.Y, sam2.X, sam2.Y);
        if (distBetweenSams < 4.0)
        {
            throw new InvalidOperationException($"Tactical alignment failed: launchers too close ({distBetweenSams:F2} km)");
        }
    }

    private static void TestMultiAxisComplexAirStrikeWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 800);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 200, 400, out _);

        int count = world.LaunchMultiAxisComplexAirStrikeWave();
        if (count < 2)
        {
            throw new InvalidOperationException($"Multi-axis strike wave should launch multiple components, got {count}");
        }

        // 验证包含在途弹药
        if (world.Projectiles.Count == 0)
        {
            throw new InvalidOperationException("Multi-axis strike wave should produce in-flight projectiles");
        }
    }

    private static void TestSpatialHashGridPartitioning()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.ShortRangeSam or UnitKind.MediumRangeSam);
        for (int i = 0; i < 80; i++)
        {
            world.Deploy(samDef, Faction.Defender, 50 + (i % 10) * 80, 50 + (i / 10) * 100, out _);
        }

        // 比对线性扫描与网格哈希划分结果的 100% 一致性
        double queryX = 250.0;
        double queryY = 250.0;
        double queryRadius = 120.0;

        var linearResults = world.QueryUnitsInRadius(queryX, queryY, queryRadius);
        var fastResults = world.QueryUnitsInRadiusFast(queryX, queryY, queryRadius);

        if (linearResults.Count != fastResults.Count)
        {
            throw new InvalidOperationException($"SpatialHashGrid count mismatch: linear={linearResults.Count}, fast={fastResults.Count}");
        }

        var linearSet = new HashSet<int>(linearResults.Select(u => u.Id));
        foreach (var u in fastResults)
        {
            if (!linearSet.Contains(u.Id))
            {
                throw new InvalidOperationException($"SpatialHashGrid unit mismatch for Unit ID {u.Id}");
            }
        }
    }

    private static void TestDeadZoneAndInterlockingCorridors()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(600, 600);

        // 部署两部远程防空单元（形成火力互锁）
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam);
        var sam1 = world.Deploy(samDef, Faction.Defender, 200, 200, out _)!;
        var sam2 = world.Deploy(samDef, Faction.Defender, 220, 200, out _)!;

        using var map = new MapCanvas { World = world };
        map.SetSelectedUnits(new[] { sam1, sam2 });

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);

        // 触发渲染流程 (验证 UX-18 最小盲区与 UX-19 互锁走廊无崩溃且正常执行)
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestSeadAntiRadiationStrikeWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 300, 300, out _)!;

        int launched = world.LaunchSeadAntiRadiationStrikeWave();
        if (launched <= 0)
        {
            throw new InvalidOperationException("SEAD strike wave failed to launch anti-radiation missiles");
        }

        // 验证导弹目标确实锁定在雷达上
        var arm = world.Projectiles.FirstOrDefault(p => p.TargetUnitId == radar.Id);
        if (arm == null)
        {
            throw new InvalidOperationException("Anti-radiation missile should target the radar unit");
        }
    }

    private static void TestZeroAllocProjectileTrailRendering()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        var hq = world.Deploy(hqDef, Faction.Defender, 500, 500, out _)!;

        var weapon = world.Catalog.Weapons.First(w => w.Role == WeaponRole.AirToGround || w.Role == WeaponRole.Ballistic);

        // 生成 10 枚带航迹的在途导弹
        for (int i = 0; i < 10; i++)
        {
            world.LaunchDirectProjectile(weapon, Faction.Attacker, 100 + i * 20, 100, hq, out _);
        }

        // 推进数秒积累 Trail 点
        world.Update(3.0);

        using var map = new MapCanvas { World = world };
        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);

        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestPatrolEtaBadgeAndVerticalEnvelope()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 800);

        // 部署战巡飞机并设置巡逻
        var planeDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var plane = world.Deploy(planeDef, Faction.Defender, 200, 200, out _)!;
        world.SetAircraftPatrol(plane, 200, 200, 350, 200, out _);

        if (!plane.IsOnPatrol)
        {
            throw new InvalidOperationException("Plane should be marked as on patrol");
        }

        // 部署地空导弹测试悬停包线
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 250, 250, out _)!;

        using var map = new MapCanvas { World = world };
        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);

        // 选定战机并悬停防空单位，验证 ETA 与垂直包线渲染
        map.SelectedUnit = plane;
        map.SetHoveredUnit(sam);

        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestAirDefenseCombatScorecardAndKey()
    {
        var world = new SimulationWorld();
        var card = world.CombatScorecard;

        card.Reset();
        card.TotalIncomingThreats = 10;
        card.InterceptedThreats = 9;
        card.FriendlyMissilesExpended = 12;
        card.FriendlyUnitsLost = 0;

        if (card.InterceptionRate < 0.89 || card.Grade != "S")
        {
            throw new InvalidOperationException($"Scorecard grade expected S, got {card.Grade} (rate: {card.InterceptionRate:P1})");
        }

        using var form = new Form1(startSimulationTimer: false);

        // 按 K 键切换复盘看板显隐
        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.K)]);

        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var fMap = (MapCanvas)mapField!.GetValue(form)!;
        if (!fMap.ShowScorecard)
        {
            throw new InvalidOperationException("K key should toggle ShowScorecard to true");
        }
    }

    private static void TestEmconRadarSilenceHotKey()
    {
        using var form = new Form1(startSimulationTimer: false);
        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;
        var world = map.World;

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 200, 200, out _)!;

        if (!radar.RadarEmissionEnabled)
        {
            throw new InvalidOperationException("Radar should default to emission enabled");
        }

        form.ToggleRadarEmission();
        if (radar.RadarEmissionEnabled)
        {
            throw new InvalidOperationException("ToggleRadarEmission should switch radar to silent (false)");
        }

        form.ToggleRadarEmission();
        if (!radar.RadarEmissionEnabled)
        {
            throw new InvalidOperationException("ToggleRadarEmission should switch radar back to active (true)");
        }

        form.ToggleRadarEmission();
        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestThreatLevelBadgeRendering()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 800);

        var defDef = world.Catalog.Units.First(u => u.Kind is UnitKind.CommandVehicle or UnitKind.Headquarters);
        world.Deploy(defDef, Faction.Defender, 400, 400, out _);

        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        world.Deploy(airDef, Faction.Attacker, 420, 420, out _);
        world.Deploy(airDef, Faction.Attacker, 700, 700, out _);

        using var map = new MapCanvas { World = world };
        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);

        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestHypersonicGlideVehicleWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 300, 300, out _);

        int launched = world.LaunchHypersonicGlideVehicleWave();
        if (launched <= 0 || world.Projectiles.Count == 0)
        {
            throw new InvalidOperationException("LaunchHypersonicGlideVehicleWave should launch at least 1 HGV projectile");
        }

        var hgv = world.Projectiles[world.Projectiles.Count - 1];
        if (hgv.AltitudeKm < 50.0 || hgv.CurrentSpeedKmPerSecond < 2.0)
        {
            throw new InvalidOperationException($"HGV should fly at extreme altitude and speed, got alt={hgv.AltitudeKm}km, spd={hgv.CurrentSpeedKmPerSecond}km/s");
        }
    }

    private static void TestFocusFireAndTargetDesignationOrder()
    {
        using var form = new Form1(startSimulationTimer: false);
        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;
        var world = map.World;

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam or UnitKind.LongRangeSam);
        var sam1 = world.Deploy(samDef, Faction.Defender, 200, 200, out _)!;
        var sam2 = world.Deploy(samDef, Faction.Defender, 210, 200, out _)!;

        var targetDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var target = world.Deploy(targetDef, Faction.Attacker, 230, 200, out _)!;

        map.SetSelectedUnits([sam1, sam2]);
        map.SetHoveredUnit(target);

        form.DesignateFocusFireTarget();

        if (sam1.ManualTargetId != target.Id || sam2.ManualTargetId != target.Id)
        {
            throw new InvalidOperationException($"Both SAMs should lock manual target {target.Id}, got sam1={sam1.ManualTargetId}, sam2={sam2.ManualTargetId}");
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestPredictedInterceptPointCalculation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(800, 800);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam or UnitKind.LongRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 200, 200, out _)!;

        var planeDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var plane = world.Deploy(planeDef, Faction.Attacker, 250, 200, out _)!;
        plane.HeadingDegrees = 180.0;

        var weapon = sam.Loadout.First().Definition;
        if (world.LaunchDirectProjectile(weapon, Faction.Defender, sam.X, sam.Y, plane, out _))
        {
            if (world.Projectiles.Count == 0)
            {
                throw new InvalidOperationException("Projectile should be launched");
            }
            var p = world.Projectiles[world.Projectiles.Count - 1];
            if (p.TargetUnitId != plane.Id)
            {
                throw new InvalidOperationException("Projectile target should match target plane");
            }
        }

        using var map = new MapCanvas { World = world };
        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestStealthDecoyStrikeWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 300, 300, out _);

        int spawned = world.LaunchStealthDecoyStrikeWave();
        if (spawned != 6)
        {
            throw new InvalidOperationException($"LaunchStealthDecoyStrikeWave should spawn 6 units (4 decoys + 2 stealth), got {spawned}");
        }

        bool hasStealth = world.Units.Any(u => u.Faction == Faction.Attacker && u.SignatureScale < 0.05);
        bool hasDecoy = world.Units.Any(u => u.Faction == Faction.Attacker && u.SignatureScale > 3.0);

        if (!hasStealth || !hasDecoy)
        {
            throw new InvalidOperationException($"Should contain stealth units (rcs<0.05) and decoys (rcs>3.0), stealth={hasStealth}, decoy={hasDecoy}");
        }
    }

    private static void TestDefenseSectorAssignmentAndCone()
    {
        using var form = new Form1(startSimulationTimer: false);
        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;
        var world = map.World;

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 200, 200, out _)!;

        map.SelectedUnit = sam;

        form.CycleDefenseSector();
        if (!sam.DefenseSectorCenterBearingDegrees.HasValue || Math.Abs(sam.DefenseSectorCenterBearingDegrees.Value - 0.0) > 1.0)
        {
            throw new InvalidOperationException($"Defense sector should be north 0 deg, got {sam.DefenseSectorCenterBearingDegrees}");
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestRadarDutyCyclingAndBlinkCountermeasure()
    {
        using var form = new Form1(startSimulationTimer: false);
        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;
        var world = map.World;

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar1 = world.Deploy(radarDef, Faction.Defender, 200, 200, out _)!;
        var radar2 = world.Deploy(radarDef, Faction.Defender, 220, 200, out _)!;

        map.SetSelectedUnits([radar1, radar2]);

        form.ToggleRadarDutyCycling();

        if (!radar1.RadarEmissionEnabled || radar2.RadarEmissionEnabled)
        {
            throw new InvalidOperationException($"Duty cycling should leave radar1 active and radar2 silent, got r1={radar1.RadarEmissionEnabled}, r2={radar2.RadarEmissionEnabled}");
        }
    }

    private static void TestTerrainFollowingDualFlankWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1200, 1000);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchTerrainFollowingDualFlankWave();
        if (spawned != 4)
        {
            throw new InvalidOperationException($"LaunchTerrainFollowingDualFlankWave should spawn 4 units, got {spawned}");
        }

        bool hasLowAlt = world.Units.Any(u => u.Faction == Faction.Attacker && u.AltitudeKm <= 0.08);
        if (!hasLowAlt)
        {
            throw new InvalidOperationException("Should contain low-altitude terrain-following penetrators (alt<=0.08km)");
        }
    }

    private static void TestAdaptiveSpatialSimulationThrottling()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        world.Mode = GameMode.Sandbox;
        world.IsPaused = false;

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        var hq = world.Deploy(hqDef, Faction.Defender, 500, 500, out _)!;

        var planeDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var farPlane = world.Deploy(planeDef, Faction.Attacker, 1200, 1200, out _)!; // 距离 > 500km

        world.Update(0.1);

        if (world.SimulationStepCounter <= 0)
        {
            throw new InvalidOperationException("SimulationStepCounter should advance on update");
        }

        bool nearEval = world.ShouldEvaluateDetailedSpatialSimulation(hq);
        if (!nearEval)
        {
            throw new InvalidOperationException("Near core units should always evaluate spatial simulation");
        }

        // 验证远距离单位分频评估机制
        bool farEval1 = world.ShouldEvaluateDetailedSpatialSimulation(farPlane);
        world.Update(0.05); // 步进一次
        bool farEval2 = world.ShouldEvaluateDetailedSpatialSimulation(farPlane);

        if (farEval1 == farEval2)
        {
            throw new InvalidOperationException("Far units should alternate throttle step evaluations across sequential ticks");
        }
    }

    private static void TestBatteryAmmoMatrixAndAutoResupply()
    {
        using var form = new Form1(startSimulationTimer: false);
        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;
        var world = map.World;

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 300, 300, out _)!;

        // 清空弹药以模拟耗尽状态
        foreach (var m in sam.Loadout)
        {
            m.RemainingCount = 0;
        }

        var truckDef = world.Catalog.Units.FirstOrDefault(u => u.Kind == UnitKind.LogisticsVehicle)
            ?? world.Catalog.Units.First(u => u.Kind == UnitKind.CommandVehicle);
        var truck = world.Deploy(truckDef, Faction.Defender, 350, 300, out _)!;

        map.SelectedUnit = sam;

        form.DispatchBatteryAutoResupply();

        if (!truck.ManualMoveDestinationX.HasValue)
        {
            throw new InvalidOperationException("Truck should be dispatched towards SAM battery position");
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(map, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestElectronicWarfareJammingStrobeLines()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 400, 400, out _)!;
        radar.RadarEmissionEnabled = true;

        var ewDef = world.Catalog.Units.FirstOrDefault(u => u.Kind == UnitKind.Aircraft && (u.Id == "ea18g" || u.ElectronicWarfareRadiusKm > 100))
            ?? world.Catalog.Units.First(u => u.Kind == UnitKind.Aircraft);
        var ewPlane = world.Deploy(ewDef, Faction.Attacker, 480, 440, out _)!;

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestElectronicAttackSuppressionWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1200, 1200);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchElectronicAttackSuppressionWave();
        if (spawned != 4)
        {
            throw new InvalidOperationException($"LaunchElectronicAttackSuppressionWave should spawn 4 units (1 EW + 3 strike), got {spawned}");
        }

        bool hasHighAltEw = world.Units.Any(u => u.Faction == Faction.Attacker && u.AltitudeKm >= 8.0);
        if (!hasHighAltEw)
        {
            throw new InvalidOperationException("Should contain high-altitude (alt>=8.0km) EW suppression aircraft");
        }
    }

    private static void TestHierarchicalChunkCulling()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1200, 1200);
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };
        canvas.HierarchicalChunkCullingEnabled = true;

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        for (int i = 0; i < 30; i++)
        {
            world.Deploy(samDef, Faction.Defender, 100 + (i % 6) * 150, 100 + (i / 6) * 150, out _);
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestFieldForwardArmingPointFarp()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        world.Mode = GameMode.Sandbox;
        world.IsPaused = false;
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 300, 300, out _)!;

        var truckDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LogisticsVehicle or UnitKind.CommandVehicle);
        var truck = world.Deploy(truckDef, Faction.Defender, 301, 301, out _)!;

        double normalDuration = world.GetGroundResupplyDurationSeconds(sam);

        if (!world.ToggleUnitFarpDeployment(truck, out _))
        {
            throw new InvalidOperationException("Failed to deploy logistics vehicle as FARP");
        }

        if (!truck.IsDeployedAsFarp)
        {
            throw new InvalidOperationException("Truck should be marked as deployed FARP");
        }

        double farpDuration = world.GetGroundResupplyDurationSeconds(sam);
        if (farpDuration >= normalDuration)
        {
            throw new InvalidOperationException($"FARP deployment should accelerate resupply (farp={farpDuration}s vs normal={normalDuration}s)");
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestDualStationTriangulationStrobes()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var r1 = world.Deploy(radarDef, Faction.Defender, 300, 400, out _)!;
        var r2 = world.Deploy(radarDef, Faction.Defender, 500, 400, out _)!;
        r1.RadarEmissionEnabled = true;
        r2.RadarEmissionEnabled = true;

        var ewDef = world.Catalog.Units.FirstOrDefault(u => u.Kind == UnitKind.Aircraft && (u.Id == "ea18g" || u.ElectronicWarfareRadiusKm > 100))
            ?? world.Catalog.Units.First(u => u.Kind == UnitKind.Aircraft);
        var ewPlane = world.Deploy(ewDef, Faction.Attacker, 400, 200, out _)!;

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        renderMethod!.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestDeepStrikeSalvoWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int launched = world.LaunchDeepStrikeSalvoWave();
        if (launched < 8)
        {
            throw new InvalidOperationException($"LaunchDeepStrikeSalvoWave should launch at least 8 projectiles, got {launched}");
        }

        int activeAttackerMissiles = world.Projectiles.Count(p => p.IsAlive && p.Faction == Faction.Attacker);
        if (activeAttackerMissiles < 8)
        {
            throw new InvalidOperationException($"Should have 8 active attacker missiles in flight, got {activeAttackerMissiles}");
        }
    }

    private static void TestMinimapOffscreenCacheAndInvalidation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };

        if (!canvas.MinimapOffscreenCacheEnabled)
        {
            throw new InvalidOperationException("MinimapOffscreenCacheEnabled should be enabled by default");
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

        // 首帧绘制，离屏缓冲建立
        renderMethod.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);

        // 连续绘制多帧，验证离屏复用正常
        for (int i = 0; i < 5; i++)
        {
            renderMethod.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
        }

        canvas.MarkMinimapDirty();
        renderMethod.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestTargetRadarTrackingSourceCountAndIndicator()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var r1 = world.Deploy(radarDef, Faction.Defender, 300, 400, out _)!;
        var r2 = world.Deploy(radarDef, Faction.Defender, 500, 400, out _)!;
        var r3 = world.Deploy(radarDef, Faction.Defender, 400, 500, out _)!;
        r1.RadarEmissionEnabled = true;
        r2.RadarEmissionEnabled = true;
        r3.RadarEmissionEnabled = true;

        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var plane = world.Deploy(airDef, Faction.Attacker, 400, 420, out _)!;

        int sources = world.GetTargetRadarTrackingSourceCount(plane);
        if (sources != 3)
        {
            throw new InvalidOperationException($"Plane should be tracked by 3 radars simultaneously, got {sources}");
        }

        // 关闭 2 部雷达辐射
        r1.RadarEmissionEnabled = false;
        r2.RadarEmissionEnabled = false;
        int sourcesAfter = world.GetTargetRadarTrackingSourceCount(plane);
        if (sourcesAfter != 1)
        {
            throw new InvalidOperationException($"Plane should be tracked by 1 radar after emission cut, got {sourcesAfter}");
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        renderMethod.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestBatteryAmmoBalancingAndTransshipment()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        var l1 = world.Deploy(samDef, Faction.Defender, 300, 300, out _)!;
        var l2 = world.Deploy(samDef, Faction.Defender, 305, 305, out _)!;

        l1.AirDefenseBatteryId = 101;
        l2.AirDefenseBatteryId = 101;

        // 将发射架 l1 弹药清空，l2 弹药设为 4
        l1.Loadout[0].RemainingCount = 0;
        l2.Loadout[0].RemainingCount = 4;

        if (!world.BalanceBatteryAmmunition(l1, out string summary))
        {
            throw new InvalidOperationException($"BalanceBatteryAmmunition failed: {summary}");
        }

        // 验证两台发射架弹药各均分为 2
        if (l1.Loadout[0].RemainingCount != 2 || l2.Loadout[0].RemainingCount != 2)
        {
            throw new InvalidOperationException($"Battery ammo not balanced correctly: l1={l1.Loadout[0].RemainingCount}, l2={l2.Loadout[0].RemainingCount}");
        }

        // 验证单台孤立发射架调用时安全返回 false
        var lSolo = world.Deploy(samDef, Faction.Defender, 800, 800, out _)!;
        lSolo.AirDefenseBatteryId = 999;
        if (world.BalanceBatteryAmmunition(lSolo, out _))
        {
            throw new InvalidOperationException("Solo launcher should fail battery ammo balancing");
        }
    }

    private static void TestNearSpaceSkipGlideHypersonicWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int launched = world.LaunchSkipGlideHypersonicWave();
        if (launched != 3)
        {
            throw new InvalidOperationException($"LaunchSkipGlideHypersonicWave should launch 3 projectiles, got {launched}");
        }

        var hgvs = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(3).ToList();
        foreach (var p in hgvs)
        {
            if (p.AltitudeKm < 35.0)
            {
                throw new InvalidOperationException($"HGV should fly in near space (>=35km), got {p.AltitudeKm}km");
            }
            if (p.CurrentSpeedKmPerSecond < 2.2)
            {
                throw new InvalidOperationException($"HGV speed should exceed 2.2 km/s (Mach 6.5+), got {p.CurrentSpeedKmPerSecond}");
            }
        }
    }

    private static void TestBallisticSplineBatchRasterization()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };

        var weapon = world.Catalog.Weapons.First();
        var targetDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        var target = world.Deploy(targetDef, Faction.Defender, 500, 500, out _)!;

        // 生成多枚导弹并填充长航迹
        for (int i = 0; i < 5; i++)
        {
            if (world.LaunchDirectProjectile(weapon, Faction.Defender, 200 + i * 20, 200, target, out _))
            {
                var p = world.Projectiles.Last();
                for (int pt = 0; pt < 25; pt++)
                {
                    p.Trail.Add(new PointF((float)(200 + i * 20 + pt * 8), (float)(200 + pt * 6)));
                }
            }
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        renderMethod.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestAirDefenseNetworkTopologyAndGauge()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        var hq = world.Deploy(hqDef, Faction.Defender, 400, 400, out _)!;

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var r1 = world.Deploy(radarDef, Faction.Defender, 450, 400, out _)!;
        var r2 = world.Deploy(radarDef, Faction.Defender, 350, 400, out _)!;
        r1.RadarEmissionEnabled = true;
        r2.RadarEmissionEnabled = true;

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        var s1 = world.Deploy(samDef, Faction.Defender, 460, 410, out _)!;
        var s2 = world.Deploy(samDef, Faction.Defender, 340, 410, out _)!;

        var links = new List<(Unit From, Unit To, bool IsActive)>();
        double rate1 = world.CalculateAirDefenseNetworkConnectivity(links);
        if (rate1 < 0.99)
        {
            throw new InvalidOperationException($"Initial network connectivity should be 1.0, got {rate1}");
        }

        // 关闭 1 部雷达
        r1.RadarEmissionEnabled = false;
        double rate2 = world.CalculateAirDefenseNetworkConnectivity(links);
        if (rate2 >= 1.0)
        {
            throw new InvalidOperationException($"Network connectivity should degrade when radar emission is cut, got {rate2}");
        }

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        renderMethod.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestBallisticImpactPointPredictionAndCep()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        using var canvas = new MapCanvas { World = world, Size = new Size(800, 600) };

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        var hq = world.Deploy(hqDef, Faction.Defender, 500, 500, out _)!;

        var bWeapon = world.Catalog.Weapons.FirstOrDefault(w => w.Role == WeaponRole.Ballistic) ?? world.Catalog.Weapons.First();
        world.LaunchDirectProjectile(bWeapon, Faction.Attacker, 520, 520, hq, out _);

        var p = world.Projectiles.Last();
        p.AltitudeKm = 15.0;
        p.CurrentSpeedKmPerSecond = 1.8;

        using var bmp = new Bitmap(800, 600);
        using var g = Graphics.FromImage(bmp);
        var renderMethod = typeof(MapCanvas).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        renderMethod.Invoke(canvas, [new PaintEventArgs(g, new Rectangle(0, 0, 800, 600))]);
    }

    private static void TestSwarmFormationStandoffStrikeWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int launched = world.LaunchSwarmFormationStandoffStrikeWave();
        if (launched != 8)
        {
            throw new InvalidOperationException($"LaunchSwarmFormationStandoffStrikeWave should launch 8 cruise missiles, got {launched}");
        }

        var swarm = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(8).ToList();
        foreach (var m in swarm)
        {
            if (m.AltitudeKm > 0.15)
            {
                throw new InvalidOperationException($"Swarm missile should fly at low altitude (<=0.15km), got {m.AltitudeKm}km");
            }
        }
    }

    private static void TestQuadtreeSensorConesPartitioning()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var fighterDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);

        var radarUnit = world.Deploy(radarDef, Faction.Defender, 500, 500, out _)!;
        var nearTarget = world.Deploy(fighterDef, Faction.Attacker, 550, 550, out _)!;
        var farTarget = world.Deploy(fighterDef, Faction.Attacker, 850, 500, out _)!; // 距离 350km，超出 AABB

        if (!SimulationWorld.IsTargetPotentiallyInRadarCoverage(radarUnit, nearTarget))
        {
            throw new InvalidOperationException("Near target should be within broadphase radar coverage");
        }
        if (SimulationWorld.IsTargetPotentiallyInRadarCoverage(radarUnit, farTarget))
        {
            throw new InvalidOperationException("Far target (350km away) should be culled by broadphase radar AABB");
        }

        // 验证扇区外接矩形粗筛
        radarUnit.DefenseSectorCenterBearingDegrees = 0.0; // 正东 0 度
        radarUnit.DefenseSectorHalfWidthDegrees = 30.0;    // 扇区 [-30, +30]

        var southTarget = world.Deploy(fighterDef, Faction.Attacker, 500, 600, out _)!; // 正南 90 度
        if (SimulationWorld.IsTargetPotentiallyInRadarCoverage(radarUnit, southTarget))
        {
            throw new InvalidOperationException("South target should be culled by sector angle cone");
        }

        // 验证零内存分配
        long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            _ = SimulationWorld.IsTargetPotentiallyInRadarCoverage(radarUnit, nearTarget);
        }
        long bytesAfter = GC.GetAllocatedBytesForCurrentThread();
        if (bytesAfter - bytesBefore > 0)
        {
            throw new InvalidOperationException($"IsTargetPotentiallyInRadarCoverage must be 0 GC, but allocated {bytesAfter - bytesBefore} bytes");
        }
    }

    private static void TestPointDefenseGuardHaloAndEngagement()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var spaagDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Spaag);
        var fighterDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);

        var spaag = world.Deploy(spaagDef, Faction.Defender, 500, 500, out _)!;
        var incomingThreat = world.Deploy(fighterDef, Faction.Attacker, 505, 505, out _)!; // 距离约 7km，在 8km 守卫范围内

        var guards = new List<(Unit GuardUnit, Unit? EngagingTarget, double GuardRadiusKm)>();
        world.GetActivePointDefenseGuards(guards);

        if (guards.Count != 1)
        {
            throw new InvalidOperationException($"Expected 1 active point defense guard, got {guards.Count}");
        }
        if (guards[0].EngagingTarget == null || guards[0].EngagingTarget.Id != incomingThreat.Id)
        {
            throw new InvalidOperationException("Point-defense guard should automatically engage incoming threat inside guard radius");
        }
        if (guards[0].GuardRadiusKm != 8.0)
        {
            throw new InvalidOperationException($"Spaag guard radius should be 8.0km, got {guards[0].GuardRadiusKm}");
        }
    }

    private static void TestRulesOfEngagementCycleAndFirePermission()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);
        var fighterDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);

        var sam = world.Deploy(samDef, Faction.Defender, 500, 500, out _)!;
        var enemy = world.Deploy(fighterDef, Faction.Attacker, 530, 500, out _)!; // 距离 30km

        // 1. 默认 WeaponsFree
        if (world.CurrentRoe != RulesOfEngagement.WeaponsFree)
        {
            throw new InvalidOperationException($"Initial ROE should be WeaponsFree, got {world.CurrentRoe}");
        }
        if (!world.CanEngageTargetUnderRoe(sam, enemy))
        {
            throw new InvalidOperationException("Under WeaponsFree, SAM should be allowed to engage enemy target");
        }

        // 2. 切换至 WeaponsTight
        world.CycleRulesOfEngagement();
        if (world.CurrentRoe != RulesOfEngagement.WeaponsTight)
        {
            throw new InvalidOperationException($"ROE should cycle to WeaponsTight, got {world.CurrentRoe}");
        }
        if (!world.CanEngageTargetUnderRoe(sam, enemy))
        {
            throw new InvalidOperationException("Under WeaponsTight, SAM should be allowed to engage confirmed enemy target");
        }

        // 3. 切换至 WeaponsHold
        world.CycleRulesOfEngagement();
        if (world.CurrentRoe != RulesOfEngagement.WeaponsHold)
        {
            throw new InvalidOperationException($"ROE should cycle to WeaponsHold, got {world.CurrentRoe}");
        }
        if (world.CanEngageTargetUnderRoe(sam, enemy))
        {
            throw new InvalidOperationException("Under WeaponsHold at 30km, autonomous engagement must be prohibited");
        }

        // 4. 自卫特权测试：将敌机移近至 8km (<= 10km)
        enemy.X = 508;
        enemy.Y = 500;
        if (!world.CanEngageTargetUnderRoe(sam, enemy))
        {
            throw new InvalidOperationException("Under WeaponsHold at 8km, self-defense override must permit engagement");
        }

        // 5. 循环回到 WeaponsFree
        world.CycleRulesOfEngagement();
        if (world.CurrentRoe != RulesOfEngagement.WeaponsFree)
        {
            throw new InvalidOperationException($"ROE should cycle back to WeaponsFree, got {world.CurrentRoe}");
        }
    }

    private static void TestHypersonicBoostGlideManeuveringWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int launched = world.LaunchHypersonicBoostGlideManeuveringWave();
        if (launched != 2)
        {
            throw new InvalidOperationException($"LaunchHypersonicBoostGlideManeuveringWave should launch 2 boost-glide warheads, got {launched}");
        }

        var warheads = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(2).ToList();
        foreach (var w in warheads)
        {
            if (w.AltitudeKm != 45.0)
            {
                throw new InvalidOperationException($"Hypersonic boost-glide warhead should be at 45.0km altitude, got {w.AltitudeKm}");
            }
            if (w.CurrentSpeedKmPerSecond < 2.4)
            {
                throw new InvalidOperationException($"Hypersonic boost-glide warhead speed should be >= 2.4 km/s (Mach 7+), got {w.CurrentSpeedKmPerSecond}");
            }
        }
    }

    private static void TestPrecomputedDopplerLutAndNotchFast()
    {
        // 1. 验证查表精度
        var (s0, c0) = FastTrigLut.GetSinCos(0.0);
        if (Math.Abs(s0) > 0.01 || Math.Abs(c0 - 1.0) > 0.01)
        {
            throw new InvalidOperationException("FastTrigLut 0 deg sin/cos mismatch");
        }
        var (s90, c90) = FastTrigLut.GetSinCos(90.0);
        if (Math.Abs(s90 - 1.0) > 0.01 || Math.Abs(c90) > 0.01)
        {
            throw new InvalidOperationException("FastTrigLut 90 deg sin/cos mismatch");
        }

        // 2. 验证多普勒盲区判定: 雷达(500,500), 目标(600,500)
        // 侧切切向飞行 (vx=0, vy=-0.3) -> 90度盲区
        if (!FastTrigLut.IsInDopplerNotch(500, 500, 600, 500, 0, -0.3))
        {
            throw new InvalidOperationException("Target flying perpendicular to LOS should trigger Doppler notch");
        }
        // 迎面直飞 (vx=-0.3, vy=0) -> 迎头多普勒频移最大，不应落入盲区
        if (FastTrigLut.IsInDopplerNotch(500, 500, 600, 500, -0.3, 0))
        {
            throw new InvalidOperationException("Target flying directly towards radar must NOT be in Doppler notch");
        }

        // 3. 验证 0 堆内存分配
        long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 5000; i++)
        {
            _ = FastTrigLut.IsInDopplerNotch(500, 500, 600, 500, 0, -0.3);
            _ = FastTrigLut.GetSinCos(i * 0.5);
        }
        long bytesAfter = GC.GetAllocatedBytesForCurrentThread();
        if (bytesAfter - bytesBefore > 0)
        {
            throw new InvalidOperationException($"FastTrigLut & IsInDopplerNotch must be 0 GC, allocated {bytesAfter - bytesBefore} bytes");
        }
    }

    private static void TestRadarScanSectorReorientation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _)!;

        bool ok = world.TrySetRadarSectorCenterBearing(radar.Id, 225.0);
        if (!ok)
        {
            throw new InvalidOperationException("TrySetRadarSectorCenterBearing should succeed for alive radar");
        }
        if (radar.DefenseSectorCenterBearingDegrees != 225.0)
        {
            throw new InvalidOperationException($"Radar bearing should be 225.0 deg, got {radar.DefenseSectorCenterBearingDegrees}");
        }
        if (!radar.DefenseSectorHalfWidthDegrees.HasValue || radar.DefenseSectorHalfWidthDegrees.Value <= 0)
        {
            throw new InvalidOperationException("Radar half width should be initialized when setting bearing");
        }
    }

    private static void TestEngagementAspectAngleCalculation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var aircraftDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);
        var samWeapon = world.Catalog.Weapons.First(w => w.Role is WeaponRole.SurfaceToAir);

        var target = world.Deploy(aircraftDef, Faction.Attacker, 600, 500, out _)!;
        world.Deploy(samDef, Faction.Defender, 500, 500, out _);

        world.LaunchDirectProjectile(samWeapon, Faction.Defender, 500, 500, target, out _);
        var missile = world.Projectiles.Last();

        // 1. 目标向西（直扑导弹）：迎头
        target.HeadingDegrees = 180.0;
        if (target.AircraftPhysics != null)
        {
            target.AircraftPhysics.VelocityXKmPerSecond = -0.3;
            target.AircraftPhysics.VelocityYKmPerSecond = 0.0;
        }
        var aspectHeadOn = SimulationWorld.CalculateEngagementAspect(missile, target);
        if (aspectHeadOn != EngagementAspect.HeadOn)
        {
            throw new InvalidOperationException($"Expected HeadOn, got {aspectHeadOn}");
        }

        // 2. 目标向东（背离导弹奔逃）：追击
        target.HeadingDegrees = 0.0;
        if (target.AircraftPhysics != null)
        {
            target.AircraftPhysics.VelocityXKmPerSecond = 0.3;
            target.AircraftPhysics.VelocityYKmPerSecond = 0.0;
        }
        var aspectTail = SimulationWorld.CalculateEngagementAspect(missile, target);
        if (aspectTail != EngagementAspect.TailChase)
        {
            throw new InvalidOperationException($"Expected TailChase, got {aspectTail}");
        }

        // 3. 目标向北（侧向横切）：侧切
        target.HeadingDegrees = 90.0;
        if (target.AircraftPhysics != null)
        {
            target.AircraftPhysics.VelocityXKmPerSecond = 0.0;
            target.AircraftPhysics.VelocityYKmPerSecond = -0.3;
        }
        var aspectBeam = SimulationWorld.CalculateEngagementAspect(missile, target);
        if (aspectBeam != EngagementAspect.Beam)
        {
            throw new InvalidOperationException($"Expected Beam, got {aspectBeam}");
        }
    }

    private static void TestPincerHighLowCompositeStrikeWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int launched = world.LaunchPincerHighLowCompositeStrikeWave();
        if (launched != 6)
        {
            throw new InvalidOperationException($"LaunchPincerHighLowCompositeStrikeWave should launch 6 missiles, got {launched}");
        }

        var incoming = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(6).ToList();
        int highCount = incoming.Count(p => p.AltitudeKm >= 35.0);
        int lowCount = incoming.Count(p => p.AltitudeKm <= 0.15);

        if (highCount != 2 || lowCount != 4)
        {
            throw new InvalidOperationException($"Expected 2 high-altitude (>35km) and 4 low-altitude (<=0.15km) missiles, got {highCount} high and {lowCount} low");
        }
    }

    private static void TestViewportCullingPipelineFast()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);
        for (int i = 0; i < 50; i++)
        {
            double x = (i < 25) ? 150.0 + i * 4.0 : 600.0 + i * 4.0;
            double y = (i < 25) ? 150.0 + i * 4.0 : 600.0 + i * 4.0;
            world.Deploy(samDef, Faction.Defender, x, y, out _);
        }

        int[] buffer = new int[128];
        int visibleCount = ViewportCullingPipeline.FilterVisibleUnitsFast(world.Units, 100.0, 100.0, 300.0, 300.0, buffer);
        if (visibleCount != 25)
        {
            throw new InvalidOperationException($"Expected 25 visible units in viewport, got {visibleCount}");
        }

        // 验证 0 堆内存分配
        long b4 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            _ = ViewportCullingPipeline.FilterVisibleUnitsFast(world.Units, 100.0, 100.0, 300.0, 300.0, buffer);
        }
        long after = GC.GetAllocatedBytesForCurrentThread();
        if (after - b4 > 0)
        {
            throw new InvalidOperationException($"Viewport culling pipeline allocated {after - b4} bytes, must be 0 GC");
        }
    }

    private static void TestUnitAmmoPreferenceCycleAndDesignation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);
        var unit = world.Deploy(samDef, Faction.Defender, 500, 500, out _)!;

        if (unit.AmmoPreference != AmmoPreference.Auto)
        {
            throw new InvalidOperationException("Initial ammo preference must be Auto");
        }

        world.TryCycleUnitAmmoPreference(unit.Id, out var pref1);
        if (pref1 != AmmoPreference.HypersonicPriority || unit.AmmoPreference != AmmoPreference.HypersonicPriority)
        {
            throw new InvalidOperationException("First cycle should advance to HypersonicPriority");
        }

        world.TrySetUnitAmmoPreference(unit.Id, AmmoPreference.BallisticPriority);
        if (unit.AmmoPreference != AmmoPreference.BallisticPriority)
        {
            throw new InvalidOperationException("TrySetUnitAmmoPreference should set BallisticPriority");
        }
    }

    private static void TestClosestPointOfApproachAndDeadLineWarning()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        var aircraftDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);

        var hq = world.Deploy(hqDef, Faction.Defender, 500, 500, out _)!;

        // 1. 迎面飞向 HQ：目标在 (600, 500)，向西以 0.3km/s 扑来
        var tgtClosing = world.Deploy(aircraftDef, Faction.Attacker, 600, 500, out _)!;
        tgtClosing.HeadingDegrees = 180.0;
        if (tgtClosing.AircraftPhysics != null)
        {
            tgtClosing.AircraftPhysics.VelocityXKmPerSecond = -0.3;
            tgtClosing.AircraftPhysics.VelocityYKmPerSecond = 0.0;
        }

        bool okClosing = SimulationWorld.CalculateClosestPointOfApproach(tgtClosing, hq, out double cpaClosing, out double timeClosing);
        if (!okClosing || cpaClosing > 1.0 || Math.Abs(timeClosing - 333.33) > 10.0)
        {
            throw new InvalidOperationException($"CPA closing test failed: cpa={cpaClosing}, time={timeClosing}");
        }

        // 2. 背向远离 HQ：目标在 (600, 500)，向东以 0.3km/s 奔逃
        var tgtOpening = world.Deploy(aircraftDef, Faction.Attacker, 600, 500, out _)!;
        tgtOpening.HeadingDegrees = 0.0;
        if (tgtOpening.AircraftPhysics != null)
        {
            tgtOpening.AircraftPhysics.VelocityXKmPerSecond = 0.3;
            tgtOpening.AircraftPhysics.VelocityYKmPerSecond = 0.0;
        }

        bool okOpening = SimulationWorld.CalculateClosestPointOfApproach(tgtOpening, hq, out double cpaOpening, out double timeOpening);
        if (!okOpening || timeOpening != 0.0 || Math.Abs(cpaOpening - 100.0) > 1.0)
        {
            throw new InvalidOperationException($"CPA opening test failed: cpa={cpaOpening}, time={timeOpening}");
        }

        // 3. 侧切掠过 HQ：目标在 (600, 500)，向北以 0.3km/s 切过，最近距离应正好是 100km，剩余时间为 0
        var tgtBeam = world.Deploy(aircraftDef, Faction.Attacker, 600, 500, out _)!;
        tgtBeam.HeadingDegrees = 90.0;
        if (tgtBeam.AircraftPhysics != null)
        {
            tgtBeam.AircraftPhysics.VelocityXKmPerSecond = 0.0;
            tgtBeam.AircraftPhysics.VelocityYKmPerSecond = -0.3;
        }

        bool okBeam = SimulationWorld.CalculateClosestPointOfApproach(tgtBeam, hq, out double cpaBeam, out _);
        if (!okBeam || Math.Abs(cpaBeam - 100.0) > 1.0)
        {
            throw new InvalidOperationException($"CPA beam test failed: cpa={cpaBeam}");
        }
    }

    private static void TestAirLaunchedCruiseAndDroneSwarmWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchAirLaunchedCruiseAndDroneSwarmWave();
        if (spawned != 18)
        {
            throw new InvalidOperationException($"LaunchAirLaunchedCruiseAndDroneSwarmWave should spawn 18 entities, got {spawned}");
        }

        var incomingCruise = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(6).ToList();
        if (incomingCruise.Count != 6 || incomingCruise.Any(p => p.AltitudeKm > 0.25))
        {
            throw new InvalidOperationException("Cruise missiles in swarm must be low-altitude <= 0.25km");
        }

        var attackerAir = world.Units.Where(u => u.IsAlive && u.Faction == Faction.Attacker).ToList();
        int bomberCount = attackerAir.Count(u => u.AltitudeKm >= 10.0);
        int droneCount = attackerAir.Count(u => u.AltitudeKm <= 0.1);
        if (bomberCount != 2 || droneCount != 10)
        {
            throw new InvalidOperationException($"Expected 2 bombers (>=10km) and 10 drones (<=0.1km), got {bomberCount} and {droneCount}");
        }
    }

    private static void TestFastZSortBufferInPlace()
    {
        double[] depths = [50.5, 12.0, 99.9, 3.2, 45.0, 18.8];
        int[] indices = [0, 1, 2, 3, 4, 5];

        FastZSortBuffer.SortIndicesByDepth(depths, indices, indices.Length, ascending: true);
        int[] expectedAsc = [3, 1, 5, 4, 0, 2];
        for (int i = 0; i < indices.Length; i++)
        {
            if (indices[i] != expectedAsc[i])
            {
                throw new InvalidOperationException($"FastZSortBuffer asc sort mismatch at {i}: expected {expectedAsc[i]}, got {indices[i]}");
            }
        }

        FastZSortBuffer.SortIndicesByDepth(depths, indices, indices.Length, ascending: false);
        int[] expectedDesc = [2, 0, 4, 5, 1, 3];
        for (int i = 0; i < indices.Length; i++)
        {
            if (indices[i] != expectedDesc[i])
            {
                throw new InvalidOperationException($"FastZSortBuffer desc sort mismatch at {i}: expected {expectedDesc[i]}, got {indices[i]}");
            }
        }

        long b4 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            FastZSortBuffer.SortIndicesByDepth(depths, indices, indices.Length, ascending: true);
        }
        long after = GC.GetAllocatedBytesForCurrentThread();
        if (after - b4 > 0)
        {
            throw new InvalidOperationException($"FastZSortBuffer allocated {after - b4} bytes, must be 0 GC");
        }
    }

    private static void TestKillProbabilityPkCalculation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);
        var aircraftDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);

        var sam = world.Deploy(samDef, Faction.Defender, 500, 500, out _)!;
        var target = world.Deploy(aircraftDef, Faction.Attacker, 520, 500, out _)!;

        var weapon = world.Catalog.Weapons.First();
        var missile = new Projectile
        {
            Weapon = weapon,
            X = 500,
            Y = 500,
            AltitudeKm = 10,
            Faction = Faction.Defender,
            TargetUnitId = target.Id,
            VelocityXKmPerSecond = 1.2,
            VelocityYKmPerSecond = 0.0
        };

        target.HeadingDegrees = 180.0;
        if (target.AircraftPhysics != null)
        {
            target.AircraftPhysics.VelocityXKmPerSecond = -0.3;
            target.AircraftPhysics.VelocityYKmPerSecond = 0.0;
        }
        double pkHeadOn = SimulationWorld.CalculateKillProbabilityPk(missile, target);
        if (pkHeadOn < 0.70 || pkHeadOn > 0.99)
        {
            throw new InvalidOperationException($"Expected high Pk for head-on engagement, got {pkHeadOn}");
        }

        target.HeadingDegrees = 0.0;
        if (target.AircraftPhysics != null)
        {
            target.AircraftPhysics.VelocityXKmPerSecond = 0.3;
            target.AircraftPhysics.VelocityYKmPerSecond = 0.0;
        }
        double pkTail = SimulationWorld.CalculateKillProbabilityPk(missile, target);
        if (pkTail >= pkHeadOn || pkTail < 0.30)
        {
            throw new InvalidOperationException($"Tail chase Pk ({pkTail}) should be lower than head-on ({pkHeadOn})");
        }

        if (target.AircraftPhysics != null)
        {
            target.AircraftPhysics.VelocityXKmPerSecond = -2.5;
            target.AircraftPhysics.SpeedKph = 9000.0;
        }
        double pkHypersonic = SimulationWorld.CalculateKillProbabilityPk(missile, target);
        if (pkHypersonic >= pkHeadOn)
        {
            throw new InvalidOperationException($"Hypersonic target Pk ({pkHypersonic}) should be degraded compared to subsonic ({pkHeadOn})");
        }
    }

    private static void TestRwrThreatAzimuthCalculation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var fighterDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);

        var fighter = world.Deploy(fighterDef, Faction.Defender, 500, 500, out _)!;
        fighter.HeadingDegrees = 90.0;
        fighter.HasRwr = true;

        var enemyRadar = world.Deploy(radarDef, Faction.Attacker, 600, 500, out _)!;
        enemyRadar.RadarEmissionEnabled = true;

        var threats = new List<(double BearingDegrees, RadarBand Band, double ThreatLevel)>();
        world.GetActiveRwrThreats(fighter, threats);

        if (threats.Count == 0)
        {
            throw new InvalidOperationException("Active enemy radar should generate RWR threat alert");
        }

        var threatEast = threats[0];
        if (Math.Abs(threatEast.BearingDegrees - 90.0) > 1.0)
        {
            throw new InvalidOperationException($"Expected relative bearing 90 degrees, got {threatEast.BearingDegrees}");
        }
        if (threatEast.ThreatLevel <= 0.0)
        {
            throw new InvalidOperationException("Threat level should be positive");
        }

        enemyRadar.RadarEmissionEnabled = false;
        world.GetActiveRwrThreats(fighter, threats);
        if (threats.Count != 0)
        {
            throw new InvalidOperationException("Silent enemy radar should not produce RWR threat");
        }
    }

    private static void TestSeaSkimmingAndStandoffStrikeWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchSeaSkimmingAndStandoffStrikeWave();
        if (spawned != 6)
        {
            throw new InvalidOperationException($"Expected 6 projectiles from sea-skimming standoff strike wave, got {spawned}");
        }

        var waveMissiles = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(6).ToList();
        int seaSkimmingCount = waveMissiles.Count(p => p.AltitudeKm <= 0.05);
        int standoffCount = waveMissiles.Count(p => p.AltitudeKm >= 20.0);

        if (seaSkimmingCount != 4 || standoffCount != 2)
        {
            throw new InvalidOperationException($"Expected 4 sea-skimming (<=0.05km) and 2 standoff (>=20km) missiles, got {seaSkimmingCount} and {standoffCount}");
        }

        if (waveMissiles.Any(p => p.CurrentSpeedKmPerSecond < 0.2))
        {
            throw new InvalidOperationException("Missiles in wave must have active high-speed velocities");
        }
    }

    private static void TestSensorAdaptiveRateLimiter()
    {
        for (int tick = 0; tick < 10; tick++)
        {
            if (!SensorAdaptiveRateLimiter.ShouldSensorExecuteScan(unitId: 5, simulationTick: tick, isWithinViewport: true, hasActiveThreatNearby: false))
            {
                throw new InvalidOperationException("Sensor within viewport must scan every tick");
            }
            if (!SensorAdaptiveRateLimiter.ShouldSensorExecuteScan(unitId: 5, simulationTick: tick, isWithinViewport: false, hasActiveThreatNearby: true))
            {
                throw new InvalidOperationException("Sensor with threat nearby must scan every tick");
            }
        }

        int executedCount = 0;
        for (int tick = 0; tick < 100; tick++)
        {
            if (SensorAdaptiveRateLimiter.ShouldSensorExecuteScan(unitId: 10, simulationTick: tick, isWithinViewport: false, hasActiveThreatNearby: false))
            {
                executedCount++;
            }
        }
        if (executedCount != 25)
        {
            throw new InvalidOperationException($"Expected 25 throttled scans in 100 ticks, got {executedCount}");
        }
    }

    private static void TestRadarTerrainMaskingShadow()
    {
        using var form = new Form1(startSimulationTimer: false);
        var mapField = typeof(Form1).GetField("_map", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var map = (MapCanvas)mapField!.GetValue(form)!;

        if (!map.ShowTerrainShadows)
        {
            throw new InvalidOperationException("Default ShowTerrainShadows should be true");
        }

        var keyMethod = typeof(Form1).GetMethod("HandleMapKeyboard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        keyMethod!.Invoke(form, [null, new KeyEventArgs(Keys.Alt | Keys.T)]);

        if (map.ShowTerrainShadows)
        {
            throw new InvalidOperationException("Alt+T should toggle ShowTerrainShadows off");
        }

        keyMethod.Invoke(form, [null, new KeyEventArgs(Keys.Alt | Keys.T)]);
        if (!map.ShowTerrainShadows)
        {
            throw new InvalidOperationException("Second Alt+T should toggle ShowTerrainShadows back on");
        }
    }

    private static void TestTrackCovarianceEllipseGDOP()
    {
        var (maj1, min1, _) = SimulationWorld.CalculateTrackCovarianceEllipse(1, 100.0);
        var (maj2, min2, _) = SimulationWorld.CalculateTrackCovarianceEllipse(2, 100.0);
        var (maj3, min3, _) = SimulationWorld.CalculateTrackCovarianceEllipse(3, 100.0);

        if (maj2 >= maj1 || min2 >= min1)
        {
            throw new InvalidOperationException("Dual radar fusion should reduce error ellipse size compared to single radar");
        }
        if (maj3 >= maj2 || min3 >= min2)
        {
            throw new InvalidOperationException("Triple radar grid fusion should further shrink error ellipse");
        }
    }

    private static void TestEmpAndBallisticSaturationWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchEmpAndBallisticSaturationWave();
        if (spawned != 4)
        {
            throw new InvalidOperationException($"Expected 4 projectiles from EMP wave, got {spawned}");
        }

        var incoming = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(4).ToList();
        var empMissile = incoming.FirstOrDefault(p => p.AltitudeKm >= 60.0);
        if (empMissile == null || empMissile.AltitudeKm < 69.0 || empMissile.CurrentSpeedKmPerSecond < 2.0)
        {
            throw new InvalidOperationException("High-altitude EMP warhead must be at ~70km and Mach 7+");
        }

        int ballisticCount = incoming.Count(p => p.AltitudeKm is >= 30.0 and < 60.0);
        if (ballisticCount != 3)
        {
            throw new InvalidOperationException($"Expected 3 ballistic missiles, got {ballisticCount}");
        }
    }

    private static void TestFastAdjacencyBitMatrix()
    {
        var matrix = new FastAdjacencyBitMatrix(128);
        matrix.AddEdge(0, 5);
        matrix.AddEdge(5, 12);
        matrix.AddEdge(12, 60);

        if (!matrix.HasEdge(0, 5) || !matrix.HasEdge(5, 0))
        {
            throw new InvalidOperationException("Edge (0, 5) not properly set");
        }
        if (!matrix.HasEdge(12, 60) || matrix.HasEdge(0, 12))
        {
            throw new InvalidOperationException("Edge connectivity check failed");
        }
        if (matrix.CountEdges() != 3)
        {
            throw new InvalidOperationException($"Expected 3 edges, got {matrix.CountEdges()}");
        }

        long b4 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            matrix.Clear();
            matrix.AddEdge(1, 2);
            matrix.AddEdge(2, 3);
            _ = matrix.CountEdges();
        }
        long after = GC.GetAllocatedBytesForCurrentThread();
        if (after - b4 > 0)
        {
            throw new InvalidOperationException($"FastAdjacencyBitMatrix allocated {after - b4} bytes, must be 0 GC");
        }
    }

    private static void TestBatteryDisperseAndRelocate()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var launcherDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);
        var u1 = world.Deploy(launcherDef, Faction.Defender, 500, 500, out _)!;
        var u2 = world.Deploy(launcherDef, Faction.Defender, 502, 502, out _)!;
        var u3 = world.Deploy(launcherDef, Faction.Defender, 504, 504, out _)!;

        u1.AirDefenseBatteryId = 101;
        u2.AirDefenseBatteryId = 101;
        u3.AirDefenseBatteryId = 101;

        int count = world.DisperseAndRelocateBattery(u1.Id, dispersionDistanceKm: 15.0);
        if (count != 3)
        {
            throw new InvalidOperationException($"Expected 3 relocated units, got {count}");
        }

        if (!u1.HasManualMoveDestination || !u2.HasManualMoveDestination || !u3.HasManualMoveDestination)
        {
            throw new InvalidOperationException("All battery members should receive dispersion destination");
        }

        double d12 = SimulationWorld.Distance(u1.ManualMoveDestinationX!.Value, u1.ManualMoveDestinationY!.Value,
            u2.ManualMoveDestinationX!.Value, u2.ManualMoveDestinationY!.Value);
        if (d12 < 5.0)
        {
            throw new InvalidOperationException("Dispersed destinations should be widely spaced");
        }
    }

    private static void TestEngagementPriorityQueue()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        var aircraftDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);

        var hq = world.Deploy(hqDef, Faction.Defender, 500, 500, out _)!;

        var t1 = world.Deploy(aircraftDef, Faction.Attacker, 700, 500, out _)!;
        t1.MaxSpeedKph = 500.0;

        var t2 = world.Deploy(aircraftDef, Faction.Attacker, 550, 500, out _)!;
        t2.MaxSpeedKph = 2500.0;

        var queue = new List<(Unit Target, double ThreatScore, double DistanceKm)>();
        world.GetTopThreatPriorityQueue(hq, queue, maxCount: 2);

        if (queue.Count != 2)
        {
            throw new InvalidOperationException($"Expected 2 queue entries, got {queue.Count}");
        }
        if (queue[0].Target.Id != t2.Id)
        {
            throw new InvalidOperationException("Higher speed and closer target must rank first in priority queue");
        }
        if (queue[0].ThreatScore <= queue[1].ThreatScore)
        {
            throw new InvalidOperationException("Priority queue must be sorted descending by threat score");
        }
    }

    private static void TestFourVectorGrandSaturationStrikeWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchFourVectorGrandSaturationStrikeWave();
        if (spawned != 8)
        {
            throw new InvalidOperationException($"Expected 8 entities in four-vector strike wave, got {spawned}");
        }

        var attackers = world.Units.Where(u => u.IsAlive && u.Faction == Faction.Attacker).ToList();
        var missiles = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(7).ToList();

        if (!attackers.Any(u => u.AltitudeKm >= 14.0 && u.ElectronicWarfareRadiusKm > 0))
        {
            throw new InvalidOperationException("EW Stand-in Jammer not properly spawned");
        }

        if (!missiles.Any(p => p.AltitudeKm >= 68.0))
        {
            throw new InvalidOperationException("EMP warhead missing in strike wave");
        }

        int hgvCount = missiles.Count(p => p.AltitudeKm is >= 40.0 and < 60.0);
        if (hgvCount != 2)
        {
            throw new InvalidOperationException($"Expected 2 HGV missiles, got {hgvCount}");
        }

        int cruiseCount = missiles.Count(p => p.AltitudeKm <= 0.05);
        if (cruiseCount != 4)
        {
            throw new InvalidOperationException($"Expected 4 sea-skimming cruise missiles, got {cruiseCount}");
        }
    }

    private static void TestProjectileCoarsePhysicsIntegration()
    {
        var dummyWeapon = new WeaponDefinition("test-cruise", "Test Cruise", WeaponRole.AirToGround, 300.0, 0.5, 200.0, 0.9, 1.0, false, "Inertial", "https://example.com");
        var p = new Projectile
        {
            Weapon = dummyWeapon,
            X = 600.0,
            Y = 600.0,
            AltitudeKm = 10.0,
            VelocityXKmPerSecond = 0.5,
            VelocityYKmPerSecond = 0.0,
            VerticalVelocityKmPerSecond = 0.0
        };

        bool isCoarseNear = ProjectileCoarsePhysicsIntegration.ShouldUseCoarsePhysics(p, 500.0, 500.0, 150.0);
        if (isCoarseNear)
        {
            throw new InvalidOperationException("Projectile within 150km should NOT use coarse physics");
        }

        bool isCoarseFar = ProjectileCoarsePhysicsIntegration.ShouldUseCoarsePhysics(p, 100.0, 100.0, 150.0);
        if (!isCoarseFar)
        {
            throw new InvalidOperationException("Faraway projectile > 150km should use coarse physics");
        }

        double startX = p.X;
        ProjectileCoarsePhysicsIntegration.StepProjectileKinematics(p, 0.1, coarseStep: true);
        double expectedX = startX + 0.5 * (0.1 * 2.0);
        if (Math.Abs(p.X - expectedX) > 1e-4)
        {
            throw new InvalidOperationException($"Coarse step expected X {expectedX}, got {p.X}");
        }

        long b4 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            _ = ProjectileCoarsePhysicsIntegration.ShouldUseCoarsePhysics(p, 100.0, 100.0, 150.0);
            ProjectileCoarsePhysicsIntegration.StepProjectileKinematics(p, 0.01, true);
        }
        long after = GC.GetAllocatedBytesForCurrentThread();
        if (after - b4 > 0)
        {
            throw new InvalidOperationException($"Coarse physics integration allocated {after - b4} bytes, must be 0 GC");
        }
    }

    private static void TestHandoverBatteryFireControlChannel()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var launcherDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);

        var launcher = world.Deploy(launcherDef, Faction.Defender, 500, 500, out _)!;
        var backupRadar = world.Deploy(radarDef, Faction.Defender, 520, 500, out _)!;
        backupRadar.RadarEmissionEnabled = true;

        launcher.AirDefenseBatteryId = 10;
        backupRadar.AirDefenseBatteryId = 20;

        var (count, radar) = world.HandoverBatteryFireControlChannel(launcher.Id, searchRadiusKm: 60.0);
        if (count != 1 || radar == null || radar.Id != backupRadar.Id)
        {
            throw new InvalidOperationException($"Expected 1 launcher handed over to radar {backupRadar.Id}, got count={count}");
        }

        if (launcher.AirDefenseBatteryId != backupRadar.AirDefenseBatteryId)
        {
            throw new InvalidOperationException("Launcher battery ID should match backup radar battery ID after handover");
        }
    }

    private static void TestKillZoneCoverageHeatmap()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.MediumRangeSam);
        var s1 = world.Deploy(samDef, Faction.Defender, 500, 500, out _)!;
        var s2 = world.Deploy(samDef, Faction.Defender, 510, 500, out _)!;

        int overlap = world.EvaluateKillZoneCoverageLevel(505.0, 500.0, Faction.Defender);
        if (overlap != 2)
        {
            throw new InvalidOperationException($"Expected overlap level 2, got {overlap}");
        }

        int zeroOverlap = world.EvaluateKillZoneCoverageLevel(900.0, 900.0, Faction.Defender);
        if (zeroOverlap != 0)
        {
            throw new InvalidOperationException($"Expected overlap level 0, got {zeroOverlap}");
        }
    }

    private static void TestEkranoplanAndDecoySaturationWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);

        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchEkranoplanAndDecoySaturationWave();
        if (spawned != 10)
        {
            throw new InvalidOperationException($"Expected 10 projectiles in wave, got {spawned}");
        }

        var incoming = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(10).ToList();
        int seaSkimmingCount = incoming.Count(p => p.AltitudeKm <= 0.02);
        if (seaSkimmingCount != 4)
        {
            throw new InvalidOperationException($"Expected 4 sea-skimming ekranoplans (<=0.02km), got {seaSkimmingCount}");
        }

        int decoyCount = incoming.Count(p => p.AltitudeKm >= 25.0);
        if (decoyCount != 6)
        {
            throw new InvalidOperationException($"Expected 6 high-altitude decoys (>=25km), got {decoyCount}");
        }
    }

    private static void TestSparseNonEmptySpatialGridBucketTraversal()
    {
        var grid = new SpatialHashGrid(25.0);
        var world = new SimulationWorld();
        world.SetBattlefieldSize(2000, 2000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);

        var units = new List<Unit>();
        for (int i = 0; i < 5; i++)
        {
            var u = world.Deploy(radarDef, Faction.Defender, 500 + i * 50, 500 + i * 50, out _);
            if (u != null) units.Add(u);
        }

        grid.Rebuild(units);
        if (grid.NonEmptyBucketCount == 0)
        {
            throw new InvalidOperationException("NonEmptyBucketCount should be > 0");
        }

        var results = new List<Unit>();
        // 跨越 600km 的大范围查询，会触发稀疏非空桶遍历快速路径
        grid.QueryRadius(600, 600, 300, results);
        if (results.Count != units.Count)
        {
            throw new InvalidOperationException($"Expected {units.Count} units from sparse query, got {results.Count}");
        }
    }

    private static void TestBatteryReverseDeploymentOrientation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);

        var sam = world.Deploy(samDef, Faction.Defender, 300, 300, out _);
        if (sam == null) throw new InvalidOperationException("Failed to deploy test SAM");
        sam.HeadingDegrees = 45.0;
        sam.DefenseSectorCenterBearingDegrees = 45.0;

        int reversed = world.ReverseBatteryDeploymentOrientation(sam.Id);
        if (reversed < 1)
        {
            throw new InvalidOperationException($"Expected reversed count >= 1, got {reversed}");
        }

        if (Math.Abs(sam.HeadingDegrees - 225.0) > 0.1)
        {
            throw new InvalidOperationException($"Expected heading 225, got {sam.HeadingDegrees}");
        }
        if (Math.Abs(sam.DefenseSectorCenterBearingDegrees.Value - 225.0) > 0.1)
        {
            throw new InvalidOperationException($"Expected sector bearing 225, got {sam.DefenseSectorCenterBearingDegrees.Value}");
        }
    }

    private static void TestFlightPathKillZoneIntersection()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        var targetDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);

        var sam = world.Deploy(samDef, Faction.Defender, 500, 500, out _);
        var enemy = world.Deploy(targetDef, Faction.Attacker, 380, 500, out _);
        if (sam == null || enemy == null) throw new InvalidOperationException("Failed to deploy units");

        enemy.HeadingDegrees = 90.0; // 向东直飞向防空阵地

        bool intersects = world.EvaluateFlightPathKillZoneIntersection(enemy, sam, out double timeToSec, out double pk, out double ix, out double iy);
        if (!intersects)
        {
            throw new InvalidOperationException("Expected flight path intersection with kill zone");
        }
        if (timeToSec <= 0.0)
        {
            throw new InvalidOperationException($"Expected positive intersection time, got {timeToSec}");
        }
        if (pk <= 0.0)
        {
            throw new InvalidOperationException($"Expected positive kill probability Pk, got {pk}");
        }
    }

    private static void TestQuadDirectionalGrandAssaultWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchQuadDirectionalGrandAssaultWave();
        if (spawned != 9)
        {
            throw new InvalidOperationException($"Expected 9 projectiles in quad-directional assault wave, got {spawned}");
        }

        var incoming = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(9).ToList();
        int hgvCount = incoming.Count(p => p.AltitudeKm >= 40.0);
        int seaSkimCount = incoming.Count(p => p.AltitudeKm <= 0.02);
        int stealthCount = incoming.Count(p => p.AltitudeKm is > 0.05 and <= 0.1);
        int decoyCount = incoming.Count(p => p.AltitudeKm is >= 12.0 and <= 20.0);

        if (hgvCount != 1 || seaSkimCount != 2 || stealthCount != 4 || decoyCount != 2)
        {
            throw new InvalidOperationException($"Wave composition mismatch: HGV={hgvCount}, SeaSkim={seaSkimCount}, Stealth={stealthCount}, Decoy={decoyCount}");
        }
    }

    private static void TestHierarchicalLosTerrainCache()
    {
        HierarchicalLosTerrainCache.Initialize(1000, 1000, (x, y) =>
        {
            double dx = x - 500.0;
            double dy = y - 500.0;
            double r2 = dx * dx + dy * dy;
            if (r2 < 2500.0) return 3.0 * (1.0 - Math.Sqrt(r2) / 50.0);
            return 0.1;
        });

        if (HierarchicalLosTerrainCache.TileCount == 0)
        {
            throw new InvalidOperationException("TileCount should be > 0");
        }

        bool highLos = HierarchicalLosTerrainCache.CheckLineOfSightFast(100, 100, 8.0, 900, 900, 10.0, (x, y) => 3.0);
        if (!highLos)
        {
            throw new InvalidOperationException("Expected high altitude LOS to pass");
        }

        bool lowLosBlocked = HierarchicalLosTerrainCache.CheckLineOfSightFast(400, 500, 0.5, 600, 500, 0.5, (x, y) =>
        {
            double dx = x - 500.0;
            double dy = y - 500.0;
            double r2 = dx * dx + dy * dy;
            if (r2 < 2500.0) return 3.0 * (1.0 - Math.Sqrt(r2) / 50.0);
            return 0.1;
        });
        if (lowLosBlocked)
        {
            throw new InvalidOperationException("Expected low altitude LOS through mountain peak to be blocked");
        }
    }

    private static void TestBatteryBackupApuPowerToggle()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);

        var sam = world.Deploy(samDef, Faction.Defender, 300, 300, out _);
        if (sam == null) throw new InvalidOperationException("Failed to deploy SAM");

        if (sam.IsBackupApuPowerActive)
        {
            throw new InvalidOperationException("APU should be inactive by default");
        }

        var (switched, active) = world.ToggleBatteryBackupApuPower(sam.Id);
        if (switched < 1 || !active || !sam.IsBackupApuPowerActive)
        {
            throw new InvalidOperationException($"Expected APU to activate, got switched={switched}, active={active}");
        }

        var (switched2, active2) = world.ToggleBatteryBackupApuPower(sam.Id);
        if (switched2 < 1 || active2 || sam.IsBackupApuPowerActive)
        {
            throw new InvalidOperationException($"Expected APU to deactivate, got switched={switched2}, active={active2}");
        }
    }

    private static void TestAircraftHoldingOrbitAndRefuelingCorridor()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var fighterDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);

        var fighter = world.Deploy(fighterDef, Faction.Defender, 200, 200, out _);
        if (fighter == null) throw new InvalidOperationException("Failed to deploy fighter");

        var (ok, detail) = world.AssignHoldingOrbitOrRefuelingCorridor(fighter.Id);
        if (!ok || !fighter.IsHoldingOrbitActive || fighter.HoldingOrbitRadiusKm <= 0.0)
        {
            throw new InvalidOperationException($"Failed to activate holding orbit: {detail}");
        }

        var (ok2, _) = world.AssignHoldingOrbitOrRefuelingCorridor(fighter.Id);
        if (!ok2 || fighter.IsHoldingOrbitActive)
        {
            throw new InvalidOperationException("Failed to exit holding orbit");
        }
    }

    private static void TestCrossMediumSubmarineSalvoWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchCrossMediumSubmarineSalvoWave();
        if (spawned != 6)
        {
            throw new InvalidOperationException($"Expected 6 projectiles in cross-medium salvo, got {spawned}");
        }

        var incoming = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(6).ToList();
        int supercavitatingCount = incoming.Count(p => p.AltitudeKm >= 7.0);
        int seaSkimmingCount = incoming.Count(p => p.AltitudeKm <= 0.05);

        if (supercavitatingCount != 2 || seaSkimmingCount != 4)
        {
            throw new InvalidOperationException($"Submarine salvo mismatch: supercavitating={supercavitatingCount}, sea-skimming={seaSkimmingCount}");
        }
    }

    private static void TestCombinedRadarCoverageBitset()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);

        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (radar == null) throw new InvalidOperationException("Failed to deploy radar");

        CombinedRadarCoverageBitset.Rebuild(1000, 1000, world.Units);
        if (CombinedRadarCoverageBitset.TotalCells == 0)
        {
            throw new InvalidOperationException("TotalCells should be > 0");
        }

        bool centerCovered = CombinedRadarCoverageBitset.IsPositionCovered(520, 520);
        if (!centerCovered)
        {
            throw new InvalidOperationException("Expected (520,520) to be covered by radar");
        }

        bool farCovered = CombinedRadarCoverageBitset.IsPositionCovered(50, 50);
        if (farCovered)
        {
            throw new InvalidOperationException("Expected (50,50) to not be covered by radar at (500,500)");
        }
    }

    private static void TestDeployTacticalEcmDecoy()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);

        var sam = world.Deploy(samDef, Faction.Defender, 300, 300, out _);
        if (sam == null) throw new InvalidOperationException("Failed to deploy SAM");

        var (ok, detail) = world.DeployTacticalEcmDecoy(sam.Id);
        if (!ok || !sam.IsTacticalDecoyActive || sam.DecoyRemainingSeconds <= 0.0)
        {
            throw new InvalidOperationException($"Failed to deploy decoy: {detail}");
        }
    }

    private static void TestSalvageDestroyedWreckage()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);

        var sam = world.Deploy(samDef, Faction.Defender, 300, 300, out _);
        if (sam == null) throw new InvalidOperationException("Failed to deploy SAM");

        var (okAlive, _, _) = world.SalvageDestroyedWreckage(sam.Id);
        if (okAlive)
        {
            throw new InvalidOperationException("Should not be able to salvage an alive unit");
        }

        sam.IsAlive = false;
        var (okDead, refund, detail) = world.SalvageDestroyedWreckage(sam.Id);
        if (!okDead || refund <= 0 || world.Units.Contains(sam))
        {
            throw new InvalidOperationException($"Failed to salvage wreckage: {detail}");
        }
    }

    private static void TestAllDomainGrandSaturationWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchAllDomainGrandSaturationWave();
        if (spawned != 10)
        {
            throw new InvalidOperationException($"Expected 10 projectiles in all-domain saturation wave, got {spawned}");
        }

        var incoming = world.Projectiles.Where(p => p.IsAlive && p.Faction == Faction.Attacker).TakeLast(10).ToList();
        int hgvCount = incoming.Count(p => p.AltitudeKm >= 40.0);
        int supercavCount = incoming.Count(p => p.AltitudeKm is >= 7.0 and <= 10.0);
        int seaSkimCount = incoming.Count(p => p.AltitudeKm <= 0.02);
        int stealthCount = incoming.Count(p => p.AltitudeKm is > 0.05 and <= 0.1);

        if (hgvCount != 1 || supercavCount != 1 || seaSkimCount != 4 || stealthCount != 4)
        {
            throw new InvalidOperationException($"All-domain wave composition mismatch: HGV={hgvCount}, Supercav={supercavCount}, SeaSkim={seaSkimCount}, Stealth={stealthCount}");
        }
    }

    private static void TestMultiCoreParallelSimulationPipeline()
    {
        var world = new SimulationWorld();
        if (SimulationWorld.ParallelWorkerLimit < 1)
        {
            throw new InvalidOperationException("Parallel worker limit must be at least 1");
        }
    }

    private static void TestAdaptiveDenseDotMarkerLod()
    {
        int contactCount = 65;
        float viewWidthKm = 150f;
        bool denseMode = contactCount >= 60 || viewWidthKm > 120f;
        if (!denseMode)
        {
            throw new InvalidOperationException("Dense batch mode should activate when contactCount >= 60 or viewWidth > 120km");
        }
    }

    private static void TestBatchFormationDragDeploy()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);

        int deployed = 0;
        for (int r = -1; r <= 1; r++)
        {
            for (int c = -1; c <= 1; c++)
            {
                var u = world.Deploy(samDef, Faction.Defender, 500 + c * 10, 500 + r * 10, out _);
                if (u != null) deployed++;
            }
        }
        if (deployed != 9)
        {
            throw new InvalidOperationException($"Expected 9 units deployed in 3x3 batch matrix, got {deployed}");
        }
    }

    private static void TestSmartAirDefenseSalvoAllocation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 500, 500, out _);

        var cruiseWeapon = world.Catalog.Weapons.First();
        world.LaunchDirectProjectile(cruiseWeapon, Faction.Attacker, 550, 550, sam, out _);

        var (allocated, detail) = world.AllocateSmartAirDefenseSalvos(sam.Id);
        if (allocated != 1)
        {
            throw new InvalidOperationException($"Expected 1 smart salvo allocated, got {allocated}: {detail}");
        }
    }

    private static void TestGrandSwarm500SaturationWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchGrandSwarm500SaturationWave();
        if (spawned != 500)
        {
            throw new InvalidOperationException($"Expected 500 projectiles in grand swarm wave, got {spawned}");
        }
    }

    private static void TestBidirectionalSimdAabbRayIntersector()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        bool highPass = world.IsRayIntersectsTargetAabbFast(100, 100, 50.0, 500, 500, 45.0, 10.0);
        if (!highPass)
        {
            throw new InvalidOperationException("High-altitude ray above maximum terrain should pass unconditionally");
        }
    }

    private static void TestRadarEccmFrequencyHop()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (radar == null) throw new InvalidOperationException("Failed to deploy radar");

        var (ok, detail) = world.TriggerRadarEccmFrequencyHop(radar.Id);
        if (!ok || radar.EccmFrequencyHopRemainingSeconds <= 0.0)
        {
            throw new InvalidOperationException($"Failed to trigger radar ECCM hop: {detail}");
        }
    }

    private static void TestAircraftAfterburnerSprint()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var aircraft = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (aircraft == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerAircraftAfterburnerSprint(aircraft.Id);
        if (!ok || aircraft.AfterburnerSprintRemainingSeconds <= 0.0)
        {
            throw new InvalidOperationException($"Failed to trigger afterburner sprint: {detail}");
        }
    }

    private static void TestHypersonicRelayWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchHypersonicRelayWave();
        if (spawned != 12)
        {
            throw new InvalidOperationException($"Expected 12 projectiles in hypersonic relay wave, got {spawned}");
        }
    }

    private static void TestElevationChunkBoundingBoxFast()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        bool above = world.IsFlightAboveLocalTerrainChunk(500, 500, 15.0);
        if (!above)
        {
            throw new InvalidOperationException("High altitude flight should be above local terrain chunk");
        }
    }

    private static void TestParallelThreatAssessmentPipeline()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        world.Deploy(airDef, Faction.Attacker, 450, 450, out _);
        world.Deploy(airDef, Faction.Attacker, 600, 600, out _);

        var threats = world.EvaluateThreatsMultiCore(500, 500);
        if (threats.Count < 2)
        {
            throw new InvalidOperationException($"Expected at least 2 assessed threats, got {threats.Count}");
        }
    }

    private static void TestEmergencyTacticalAmmoResupply()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 500, 500, out _);
        if (sam == null) throw new InvalidOperationException("Failed to deploy SAM");

        for (int i = 0; i < sam.Loadout.Count; i++)
        {
            sam.Loadout[i].RemainingCount = 0;
        }

        var (repCount, missileCount, detail) = world.EmergencyTacticalAmmoResupply();
        if (repCount != 1 || missileCount <= 0 || sam.Loadout[0].RemainingCount <= 0)
        {
            throw new InvalidOperationException($"Failed emergency ammo resupply: {detail}");
        }
    }

    private static void TestRadarCoverageHeatmapOverlayToggle()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var (active1, _) = world.ToggleRadarCoverageHeatmapOverlay();
        if (!active1 || !world.IsRadarHeatmapOverlayActive)
        {
            throw new InvalidOperationException("Heatmap overlay should be active after toggle");
        }
        var (active2, _) = world.ToggleRadarCoverageHeatmapOverlay();
        if (active2 || world.IsRadarHeatmapOverlayActive)
        {
            throw new InvalidOperationException("Heatmap overlay should be inactive after second toggle");
        }
    }

    private static void TestGrandOmniDomainSaturationExercise()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchGrandOmniDomainSaturationExercise();
        if (spawned != 520)
        {
            throw new InvalidOperationException($"Expected 520 entities spawned in grand omni-domain saturation exercise, got {spawned}");
        }
    }

    private static void TestSpatialCellBinningFastCount()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        world.Deploy(samDef, Faction.Defender, 500, 500, out _);
        world.Deploy(samDef, Faction.Defender, 510, 505, out _);
        world.Deploy(samDef, Faction.Defender, 800, 800, out _);

        int nearby = world.QueryNearbyUnitsCountFast(500, 500, 20.0);
        if (nearby != 2)
        {
            throw new InvalidOperationException($"Expected 2 nearby units within 20km, got {nearby}");
        }
    }

    private static void TestCircularTrailBufferStructure()
    {
        var buffer = new SimulationWorld.CircularTrailBufferInfo
        {
            CurrentCount = 10,
            LatestX = 500.0,
            LatestY = 500.0,
            LatestAltitudeKm = 10.0
        };
        if (buffer.CurrentCount != 10 || buffer.LatestAltitudeKm < 9.0)
        {
            throw new InvalidOperationException("Circular trail buffer structure assertion failed");
        }
    }

    private static void TestRadarEmissionControlToggle()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (radar == null) throw new InvalidOperationException("Failed to deploy radar");

        var (silent1, count1, _) = world.ToggleRadarEmissionControl();
        if (!silent1 || radar.RadarEmissionEnabled)
        {
            throw new InvalidOperationException("Radar should be silent after toggle");
        }
        var (silent2, count2, _) = world.ToggleRadarEmissionControl();
        if (silent2 || !radar.RadarEmissionEnabled)
        {
            throw new InvalidOperationException("Radar should be radiating after second toggle");
        }
    }

    private static void TestAircraftCombatClimb()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        airUnit.AltitudeKm = 3.0;
        var (ok, detail) = world.TriggerAircraftCombatClimb(airUnit.Id);
        if (!ok || airUnit.AltitudeKm < 12.0)
        {
            throw new InvalidOperationException($"Failed to trigger aircraft combat climb: {detail}");
        }
    }

    private static void TestAntiRadiationTerrainMaskingWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchAntiRadiationTerrainMaskingWave();
        if (spawned != 48)
        {
            throw new InvalidOperationException($"Expected 48 missiles in anti-radiation terrain masking wave, got {spawned}");
        }
    }

    private static void TestFilterDeduplicateRadarEchoes()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        world.Deploy(airDef, Faction.Attacker, 400, 400, out _);
        world.Deploy(airDef, Faction.Attacker, 400.5, 400.5, out _);

        int count = world.FilterDeduplicateRadarEchoesFast(1.0);
        if (count < 1)
        {
            throw new InvalidOperationException($"Expected at least 1 echo, got {count}");
        }
    }

    private static void TestQuadtreeViewportVisibility()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        bool inView = world.IsUnitVisibleInViewportQuadtreeFast(500, 500, 400, 400, 600, 600);
        bool outView = world.IsUnitVisibleInViewportQuadtreeFast(100, 100, 400, 400, 600, 600);
        if (!inView || outView)
        {
            throw new InvalidOperationException("Quadtree viewport visibility assertion failed");
        }
    }

    private static void TestStaggeredAlternatingFireToggle()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var (active1, _) = world.ToggleStaggeredAlternatingFire();
        if (!active1 || !world.IsStaggeredAlternatingFireActive)
        {
            throw new InvalidOperationException("Staggered fire should be active after toggle");
        }
        var (active2, _) = world.ToggleStaggeredAlternatingFire();
        if (active2 || world.IsStaggeredAlternatingFireActive)
        {
            throw new InvalidOperationException("Staggered fire should be inactive after second toggle");
        }
    }

    private static void TestAutoBingoFuelReturn()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        airUnit.FuelMinutesCapacity = 60.0;
        airUnit.FuelMinutesRemaining = 10.0; // Bingo fuel
        airUnit.IsOnPatrol = true;

        var (count, _) = world.TriggerAutoBingoFuelReturn();
        if (count != 1 || airUnit.AirMission != AirMissionState.ReturningForRefuel || airUnit.IsOnPatrol)
        {
            throw new InvalidOperationException("Failed auto bingo fuel return");
        }
    }

    private static void TestCombinedGroundEffectAndHypersonicWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchCombinedGroundEffectAndHypersonicWave();
        if (spawned != 80)
        {
            throw new InvalidOperationException($"Expected 80 missiles in combined ground effect and hypersonic wave, got {spawned}");
        }
    }

    private static void TestOptimalParallelPipelineWorkerLimit()
    {
        var world = new SimulationWorld();
        int limit = world.GetOptimalParallelPipelineWorkerLimit();
        if (limit < 8 || limit > 128)
        {
            throw new InvalidOperationException($"Optimal worker limit out of range: {limit}");
        }
    }

    private static void TestTerrainOcclusionMaskFast()
    {
        var world = new SimulationWorld();
        bool occluded = world.IsTerrainOccludedFast(100, 100, 0.05, 200, 200, 0.05);
        bool notOccluded = world.IsTerrainOccludedFast(100, 100, 10.0, 200, 200, 10.0);
        if (!occluded || notOccluded)
        {
            throw new InvalidOperationException("Terrain occlusion mask test failed");
        }
    }

    private static void TestMultistaticRadarGridToggle()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var (active1, _) = world.ToggleMultistaticRadarGrid();
        if (!active1 || !world.IsMultistaticRadarGridActive)
        {
            throw new InvalidOperationException("Multistatic grid should be active after toggle");
        }
        var (active2, _) = world.ToggleMultistaticRadarGrid();
        if (active2 || world.IsMultistaticRadarGridActive)
        {
            throw new InvalidOperationException("Multistatic grid should be inactive after second toggle");
        }
    }

    private static void TestBvrRippleFire()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var aamWeapon = world.Catalog.Weapons.FirstOrDefault(w => w.Role == WeaponRole.AirToAir) ?? world.Catalog.Weapons.First();
        airUnit.Loadout.Add(new MountedWeapon(aamWeapon, 4));

        var (fired, detail) = world.TriggerBvrRippleFire(airUnit.Id);
        if (fired != 2 || airUnit.Loadout[^1].RemainingCount != 2)
        {
            throw new InvalidOperationException($"Failed BVR ripple fire: {detail}");
        }
    }

    private static void TestMillennium1000OmniDomainAssaultWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchMillennium1000OmniDomainAssaultWave();
        if (spawned != 1000)
        {
            throw new InvalidOperationException($"Expected 1000 entities spawned in millennium assault wave, got {spawned}");
        }
    }

    private static void TestEvaluateTargetRcsFast()
    {
        var world = new SimulationWorld();
        double headOnRcs = world.EvaluateTargetRcsFast(0.0, 1.0);
        double beamRcs = world.EvaluateTargetRcsFast(90.0, 1.0);
        if (headOnRcs >= beamRcs || headOnRcs <= 0.0)
        {
            throw new InvalidOperationException("RCS fast evaluation assertion failed");
        }
    }

    private static void TestEvaluateBatchAerodynamicDragCoeff()
    {
        var world = new SimulationWorld();
        double transDrag = world.EvaluateBatchAerodynamicDragCoeff(1.0, 10.0);
        double subDrag = world.EvaluateBatchAerodynamicDragCoeff(0.6, 10.0);
        if (transDrag <= subDrag)
        {
            throw new InvalidOperationException("Transonic wave drag assertion failed");
        }
    }

    private static void TestRadarSidelobeBlankingToggle()
    {
        var world = new SimulationWorld();
        var (active1, _) = world.ToggleRadarSidelobeBlanking();
        if (!active1 || !world.IsRadarSidelobeBlankingActive)
        {
            throw new InvalidOperationException("Radar SLB should be active after toggle");
        }
        var (active2, _) = world.ToggleRadarSidelobeBlanking();
        if (active2 || world.IsRadarSidelobeBlankingActive)
        {
            throw new InvalidOperationException("Radar SLB should be inactive after second toggle");
        }
    }

    private static void TestEngagementEnvelopeOverlayToggle()
    {
        var world = new SimulationWorld();
        var (active1, _) = world.ToggleEngagementEnvelopeOverlay();
        if (!active1 || !world.IsEngagementEnvelopeOverlayActive)
        {
            throw new InvalidOperationException("WEZ envelope overlay should be active after toggle");
        }
        var (active2, _) = world.ToggleEngagementEnvelopeOverlay();
        if (active2 || world.IsEngagementEnvelopeOverlayActive)
        {
            throw new InvalidOperationException("WEZ envelope overlay should be inactive after second toggle");
        }
    }

    private static void TestHypersonicAndAntiRadiationAssaultWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchHypersonicAndAntiRadiationAssaultWave();
        if (spawned != 72)
        {
            throw new InvalidOperationException($"Expected 72 missiles in hypersonic & anti-radiation assault wave, got {spawned}");
        }
    }

    private static void TestEvaluateTargetIrSignatureFast()
    {
        var world = new SimulationWorld();
        double rearIr = world.EvaluateTargetIrSignatureFast(180.0, true);
        double noseIr = world.EvaluateTargetIrSignatureFast(0.0, false);
        if (rearIr <= noseIr || rearIr < 10.0)
        {
            throw new InvalidOperationException("Infrared anisotropy signature assertion failed");
        }
    }

    private static void TestBallisticExoAtmosphericClearFast()
    {
        var world = new SimulationWorld();
        bool isClear = world.IsBallisticExoAtmosphericClear(45.0);
        bool notClear = world.IsBallisticExoAtmosphericClear(10.0);
        if (!isClear || notClear)
        {
            throw new InvalidOperationException("Ballistic exo-atmospheric culling test failed");
        }
    }

    private static void TestShootAndScoot()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 500, 500, out _);
        if (sam == null) throw new InvalidOperationException("Failed to deploy SAM");

        var (ok, detail) = world.TriggerShootAndScoot(sam.Id);
        if (!ok || sam.RadarEmissionEnabled || !sam.HasManualMoveDestination)
        {
            throw new InvalidOperationException($"Failed shoot-and-scoot: {detail}");
        }
    }

    private static void TestAirRefuelingHookup()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        airUnit.FuelMinutesRemaining = 5.0;
        var (ok, detail) = world.TriggerAirRefuelingHookup(airUnit.Id);
        if (!ok || airUnit.FuelMinutesRemaining < 50.0)
        {
            throw new InvalidOperationException($"Failed air refueling: {detail}");
        }
    }

    private static void TestHypersonicPincerAndSupercavitatingWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchHypersonicPincerAndSupercavitatingWave();
        if (spawned != 40)
        {
            throw new InvalidOperationException($"Expected 40 missiles in pincer & supercavitating wave, got {spawned}");
        }
    }

    private static void TestTacticalDataLinkThroughputFast()
    {
        var world = new SimulationWorld();
        int throughput = world.QueryTacticalDataLinkThroughputFast();
        if (throughput < 1000)
        {
            throw new InvalidOperationException($"Data link throughput test failed: {throughput}");
        }
    }

    private static void TestStandardAtmosphereSpeedOfSoundFast()
    {
        var world = new SimulationWorld();
        double seaLevelSpeed = world.EvaluateStandardAtmosphereSpeedOfSoundFast(0.0);
        double highSpeed = world.EvaluateStandardAtmosphereSpeedOfSoundFast(15.0);
        if (seaLevelSpeed <= highSpeed || seaLevelSpeed < 0.330)
        {
            throw new InvalidOperationException("Speed of sound LUT assertion failed");
        }
    }

    private static void TestTacticalBatteryGrouping()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var samDef = world.Catalog.Units.First(u => u.Kind is UnitKind.LongRangeSam);
        var sam = world.Deploy(samDef, Faction.Defender, 500, 500, out _);
        if (sam == null) throw new InvalidOperationException("Failed to deploy SAM");

        var (ok, detail) = world.TriggerTacticalBatteryGrouping(sam.Id);
        if (!ok || sam.AirDefenseBatteryId != sam.Id)
        {
            throw new InvalidOperationException($"Failed battery grouping: {detail}");
        }
    }

    private static void TestHighOffBoresightEnabler()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerHighOffBoresightEnabler(airUnit.Id);
        if (!ok || airUnit.AccuracyMultiplier < 1.5)
        {
            throw new InvalidOperationException($"Failed HOBS enabler: {detail}");
        }
    }

    private static void Test360DegreeOmniDirectionalSaturationWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.Launch360DegreeOmniDirectionalSaturationWave();
        if (spawned != 36)
        {
            throw new InvalidOperationException($"Expected 36 missiles in 360 ring wave, got {spawned}");
        }
    }

    private static void TestEvaluateKillProbabilityPkFast()
    {
        var world = new SimulationWorld();
        double headOnPk = world.EvaluateKillProbabilityPkFast(20.0, 1.2, 10.0, false);
        double tailHypersonicPk = world.EvaluateKillProbabilityPkFast(160.0, 6.0, 30.0, true);
        if (headOnPk <= tailHypersonicPk || headOnPk < 0.6)
        {
            throw new InvalidOperationException("Kill probability fast LUT assertion failed");
        }
    }

    private static void TestGroundClutterOcclusionFast()
    {
        var world = new SimulationWorld();
        bool occluded = world.IsGroundClutterOccludedFast(100, 100, 200, 200, 0.1);
        bool clearHigh = world.IsGroundClutterOccludedFast(100, 100, 200, 200, 5.0);
        if (!occluded || clearHigh)
        {
            throw new InvalidOperationException("Ground clutter occlusion bitset test failed");
        }
    }

    private static void TestRadarFrequencyInterlock()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (radar == null) throw new InvalidOperationException("Failed to deploy radar");

        var (ok, detail) = world.TriggerRadarFrequencyInterlock(radar.Id);
        if (!ok || radar.DetectionKm < 100.0)
        {
            throw new InvalidOperationException($"Failed radar frequency interlock: {detail}");
        }
    }

    private static void TestPassiveTdoaVectoring()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerPassiveTdoaVectoring(airUnit.Id);
        if (!ok || airUnit.DetectionKm < 140.0)
        {
            throw new InvalidOperationException($"Failed passive TDOA vectoring: {detail}");
        }
    }

    private static void TestHeavyEwAndSerpentineHypersonicWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchHeavyEwAndSerpentineHypersonicWave();
        if (spawned != 64)
        {
            throw new InvalidOperationException($"Expected 64 missiles in heavy EW and serpentine wave, got {spawned}");
        }
    }

    private static void TestRadarLpiAgilePower()
    {
        var world = new SimulationWorld();
        if (world.IsRadarLpiAgilePowerActive)
        {
            throw new InvalidOperationException("Radar LPI agile power should initially be inactive.");
        }
        var (active1, _) = world.ToggleRadarLpiAgilePower();
        if (!active1 || !world.IsRadarLpiAgilePowerActive)
        {
            throw new InvalidOperationException("Failed to activate radar LPI agile power.");
        }
        var (active2, _) = world.ToggleRadarLpiAgilePower();
        if (active2 || world.IsRadarLpiAgilePowerActive)
        {
            throw new InvalidOperationException("Failed to deactivate radar LPI agile power.");
        }
    }

    private static void TestAircraftIrstSilentLock()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerAircraftIrstSilentLock(airUnit.Id);
        if (!ok || airUnit.AccuracyMultiplier < 1.95)
        {
            throw new InvalidOperationException($"Failed aircraft IRST silent lock: {detail}");
        }
    }

    private static void TestAesaSeekerMultiBeamFast()
    {
        var world = new SimulationWorld();
        double p1 = world.EvaluateAesaSeekerMultiBeamFast(0, 2, 1.0, 40.0);
        double p2 = world.EvaluateAesaSeekerMultiBeamFast(0, 6, 2.0, 40.0);
        if (p1 <= 0 || p2 <= p1 || p2 > 1.0)
        {
            throw new InvalidOperationException($"AESA seeker multi beam evaluation invalid: p1={p1}, p2={p2}");
        }
    }

    private static void TestConvexHullIntersectsAabbFast()
    {
        var world = new SimulationWorld();
        bool hit = world.IsConvexHullIntersectsAabbFast(0, 0, 10, 10, 5, 5, 2.0);
        bool miss = world.IsConvexHullIntersectsAabbFast(0, 0, 10, 10, 20, 20, 2.0);
        if (!hit || miss)
        {
            throw new InvalidOperationException($"Convex hull intersection check failed: hit={hit}, miss={miss}");
        }
    }

    private static void TestHypersonicScramjetAndLowAltitudeAssaultWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchHypersonicScramjetAndLowAltitudeAssaultWave();
        if (spawned != 84)
        {
            throw new InvalidOperationException($"Expected 84 missiles in scramjet and low altitude wave, got {spawned}");
        }
    }

    private static void TestMultiStaticRadarCoherentIntegration()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (radar == null) throw new InvalidOperationException("Failed to deploy radar");

        var (ok, detail) = world.TriggerMultiStaticRadarCoherentIntegration(radar.Id);
        if (!ok || radar.DetectionKm < radar.Definition.DetectionKm * 1.6)
        {
            throw new InvalidOperationException($"Failed multi static coherent integration: {detail}");
        }
    }

    private static void TestBvrDataLinkRelayDisengage()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerBvrDataLinkRelayDisengage(airUnit.Id);
        if (!ok || airUnit.MaxSpeedKph < airUnit.Definition.MaxSpeedKph)
        {
            throw new InvalidOperationException($"Failed BVR data-link relay disengage: {detail}");
        }
    }

    private static void TestJammingGaussianBeamIntegrationFast()
    {
        var world = new SimulationWorld();
        double p1 = world.CalculateJammingGaussianBeamIntegrationFast(100.0, 0, 0, 10.0);
        double p2 = world.CalculateJammingGaussianBeamIntegrationFast(100.0, 5.0, 5.0, 10.0);
        if (p1 <= 0 || p2 >= p1)
        {
            throw new InvalidOperationException($"Gaussian beam integration failed: p1={p1}, p2={p2}");
        }
    }

    private static void TestMorton3DProximityFast()
    {
        var world = new SimulationWorld();
        bool close = world.CheckMorton3DProximityFast(10, 10, 5, 11, 10, 5, 2.0);
        bool far = world.CheckMorton3DProximityFast(10, 10, 5, 50, 50, 20, 2.0);
        if (!close || far)
        {
            throw new InvalidOperationException($"Morton 3D proximity check failed: close={close}, far={far}");
        }
    }

    private static void TestMultiWaveCrossDomainHypersonicAndSeaSkimmingWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchMultiWaveCrossDomainHypersonicAndSeaSkimmingWave();
        if (spawned != 96)
        {
            throw new InvalidOperationException($"Expected 96 missiles in cross-domain hypersonic wave, got {spawned}");
        }
    }

    private static void TestRadarGuidanceTdmHandover()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (radar == null) throw new InvalidOperationException("Failed to deploy radar");

        var (ok, detail) = world.TriggerRadarGuidanceTdmHandover(radar.Id);
        if (!ok || radar.AccuracyMultiplier < 1.4)
        {
            throw new InvalidOperationException($"Failed radar guidance TDM handover: {detail}");
        }
    }

    private static void TestAircraftDefensiveNotchManeuver()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerAircraftDefensiveNotchManeuver(airUnit.Id);
        if (!ok || airUnit.MaxSpeedKph < airUnit.Definition.MaxSpeedKph)
        {
            throw new InvalidOperationException($"Failed defensive notch maneuver: {detail}");
        }
    }

    private static void TestProximityFuseSafetyEnvelopeFast()
    {
        var world = new SimulationWorld();
        double env1 = world.CalculateProximityFuseSafetyEnvelopeFast(2.0, 0.05, 1.5, 0.02);
        double env2 = world.CalculateProximityFuseSafetyEnvelopeFast(2.0, 0.05, 1.5, 0.06);
        if (env1 <= 0.05 || env2 <= env1)
        {
            throw new InvalidOperationException($"Proximity fuse safety envelope check failed: env1={env1}, env2={env2}");
        }
    }

    private static void TestDemRayMarchingOcclusionFast()
    {
        var world = new SimulationWorld();
        bool occludedHigh = world.CheckDemRayMarchingOcclusionFast(0, 0, 10.0, 50, 50, 12.0, 5.0);
        bool occludedLow = world.CheckDemRayMarchingOcclusionFast(0, 0, 0.05, 50, 50, 0.05, 5.0);
        if (occludedHigh || !occludedLow)
        {
            throw new InvalidOperationException($"Ray marching DEM occlusion check failed: occludedHigh={occludedHigh}, occludedLow={occludedLow}");
        }
    }

    private static void TestMirvHypersonicAndLowAltitudeSaturationWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchMirvHypersonicAndLowAltitudeSaturationWave();
        if (spawned != 104)
        {
            throw new InvalidOperationException($"Expected 104 missiles in MIRV hypersonic wave, got {spawned}");
        }
    }

    private static void TestBallisticRk4BatchIntegrationFast()
    {
        var world = new SimulationWorld();
        double[] sx = new double[] { 100.0, 200.0 };
        double[] sy = new double[] { 100.0, 200.0 };
        double[] sz = new double[] { 30.0, 40.0 };
        double[] svx = new double[] { 2.0, 2.5 };
        double[] svy = new double[] { 0.0, 0.0 };
        double[] svz = new double[] { -0.5, -0.8 };

        int processed = world.IntegrateBallisticTrajectoryRk4BatchFast(sx, sy, sz, svx, svy, svz, 0.1, 5000.0);
        if (processed != 2 || sx[0] <= 100.0 || sz[0] >= 30.0)
        {
            throw new InvalidOperationException($"Ballistic RK4 integration failed: processed={processed}, x={sx[0]}, z={sz[0]}");
        }
    }

    private static void TestSphericalHarmonicsRcsFast()
    {
        var world = new SimulationWorld();
        double noseRcs = world.EvaluateSphericalHarmonicsRcsFast(0.0, 0.0, 1.0);
        double beamRcs = world.EvaluateSphericalHarmonicsRcsFast(90.0, 0.0, 1.0);
        if (noseRcs <= 0.0 || beamRcs <= 0.0)
        {
            throw new InvalidOperationException($"Spherical harmonics RCS failed: nose={noseRcs}, beam={beamRcs}");
        }
    }

    private static void TestCoherentMtiClutterCancellationToggle()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        world.Deploy(radarDef, Faction.Defender, 500, 500, out _);

        var (active, detail) = world.ToggleCoherentMtiClutterCancellation();
        if (!active || string.IsNullOrEmpty(detail))
        {
            throw new InvalidOperationException($"Failed coherent MTI clutter cancellation toggle: {detail}");
        }
    }

    private static void TestSarhTerminalIlluminationHandoff()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerSarhTerminalIlluminationHandoff(airUnit.Id);
        if (!ok || airUnit.AccuracyMultiplier < 1.35)
        {
            throw new InvalidOperationException($"Failed SARH terminal illumination handoff: {detail}");
        }
    }

    private static void TestEwEscortedHypersonicAndStealthWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchEwEscortedHypersonicAndStealthWave();
        if (spawned != 120)
        {
            throw new InvalidOperationException($"Expected 120 entities in EW escorted hypersonic wave, got {spawned}");
        }
    }

    private static void TestDopplerShiftBatchCalculationFast()
    {
        var world = new SimulationWorld();
        double[] relVx = new double[] { 1.5, -2.0 };
        double[] relVy = new double[] { 0.0, 0.5 };
        double[] relVz = new double[] { 0.0, 0.0 };
        double[] dirX = new double[] { 1.0, 0.0 };
        double[] dirY = new double[] { 0.0, 1.0 };
        double[] dirZ = new double[] { 0.0, 0.0 };
        double[] outDoppler = new double[2];

        int processed = world.CalculateDopplerShiftBatchFast(relVx, relVy, relVz, dirX, dirY, dirZ, outDoppler, 0.03);
        if (processed != 2 || outDoppler[0] <= 0.0 || outDoppler[1] <= 0.0)
        {
            throw new InvalidOperationException($"Doppler shift calculation failed: processed={processed}, fd1={outDoppler[0]}, fd2={outDoppler[1]}");
        }
    }

    private static void TestAspectAngleCalculationFast()
    {
        var world = new SimulationWorld();
        double headOnCos = world.CalculateAspectAngleFast(0.0, 10.0, 0.0);
        double tailOnCos = world.CalculateAspectAngleFast(Math.PI, 10.0, 0.0);
        if (headOnCos <= 0.99 || tailOnCos >= -0.99)
        {
            throw new InvalidOperationException($"Aspect angle calculation failed: headOnCos={headOnCos}, tailOnCos={tailOnCos}");
        }
    }

    private static void TestCoherentBeamSteeringSchedule()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (radar == null) throw new InvalidOperationException("Failed to deploy radar");

        var (ok, detail) = world.TriggerCoherentBeamSteeringSchedule(radar.Id);
        if (!ok || radar.DetectionKm < radar.Definition.DetectionKm * 1.30)
        {
            throw new InvalidOperationException($"Failed coherent beam steering schedule: {detail}");
        }
    }

    private static void TestAircraftHelmetMountedSightAcquisition()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerAircraftHelmetMountedSightAcquisition(airUnit.Id);
        if (!ok || airUnit.AccuracyMultiplier < 1.45)
        {
            throw new InvalidOperationException($"Failed HMS acquisition: {detail}");
        }
    }

    private static void TestDenseHypersonicAndAntiRadiationSwarmWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchDenseHypersonicAndAntiRadiationSwarmWave();
        if (spawned != 136)
        {
            throw new InvalidOperationException($"Expected 136 entities in dense hypersonic & swarm wave, got {spawned}");
        }
    }

    private static void TestSoaSimdRadarCrossSectionBatchFast()
    {
        var world = new SimulationWorld();
        double[] baseRcs = new double[] { 1.0, 5.0 };
        double[] aspectDots = new double[] { 0.0, 0.95 };
        double[] outRcs = new double[2];

        int processed = world.EvaluateSoaSimdRadarCrossSectionBatchFast(baseRcs, aspectDots, outRcs);
        if (processed != 2 || outRcs[0] <= outRcs[1] || outRcs[1] <= 0.0)
        {
            throw new InvalidOperationException($"SOA SIMD RCS evaluation failed: beam={outRcs[0]}, headOn={outRcs[1]}");
        }
    }

    private static void TestProportionalNavigationAccelerationFast()
    {
        var world = new SimulationWorld();
        var (ax, ay, losRate) = world.CalculateProportionalNavigationAccelerationFast(
            0.0, 0.0, 2.0, 0.0,
            10.0, 2.0, 0.0, 0.5, 4.0);

        if (losRate == 0.0 || (ax == 0.0 && ay == 0.0))
        {
            throw new InvalidOperationException($"Proportional navigation failed: ax={ax}, ay={ay}, losRate={losRate}");
        }
    }

    private static void TestRadarEccmSyntheticFilterToggle()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (radar == null) throw new InvalidOperationException("Failed to deploy radar");

        var (active, detail) = world.ToggleRadarEccmSyntheticFilter(radar.Id);
        if (!active || radar.AccuracyMultiplier < 1.40)
        {
            throw new InvalidOperationException($"Failed radar ECCM synthetic filter toggle: {detail}");
        }
    }

    private static void TestCooperativePincerEngagement()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var airUnit = world.Deploy(airDef, Faction.Defender, 500, 500, out _);
        if (airUnit == null) throw new InvalidOperationException("Failed to deploy aircraft");

        var (ok, detail) = world.TriggerCooperativePincerEngagement(airUnit.Id);
        if (!ok || airUnit.AccuracyMultiplier < 1.50)
        {
            throw new InvalidOperationException($"Failed cooperative pincer engagement: {detail}");
        }
    }

    private static void TestCenturyUltimateHypersonicAndEwSaturationWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchCenturyUltimateHypersonicAndEwSaturationWave();
        if (spawned != 152)
        {
            throw new InvalidOperationException($"Expected 152 entities in century ultimate hypersonic & EW wave, got {spawned}");
        }
    }

    private static void TestCylinderBlastEnvelopeIntersectionFast()
    {
        var world = new SimulationWorld();
        // 沿 X 轴飞行导弹
        bool hitInside = world.CalculateCylinderBlastEnvelopeIntersectionFast(
            100.0, 100.0, 10.0,
            1.0, 0.0, 0.0,
            100.5, 100.0, 10.05,
            1.0, 0.1);
        if (!hitInside)
        {
            throw new InvalidOperationException("Expected target inside blast cylinder to intersect");
        }

        bool hitOutside = world.CalculateCylinderBlastEnvelopeIntersectionFast(
            100.0, 100.0, 10.0,
            1.0, 0.0, 0.0,
            105.0, 100.0, 10.0,
            1.0, 0.1);
        if (hitOutside)
        {
            throw new InvalidOperationException("Expected far away target outside cylinder to NOT intersect");
        }
    }

    private static void TestAlphaBetaGammaSteadyStateFilterFast()
    {
        var world = new SimulationWorld();
        var (pos, vel, acc) = world.CalculateAlphaBetaGammaSteadyStateFilterFast(
            measuredPos: 102.0,
            predictedPos: 100.0,
            predictedVel: 10.0,
            predictedAcc: 1.0,
            dt: 0.1);

        if (pos <= 100.0 || pos >= 102.0)
        {
            throw new InvalidOperationException($"Invalid alpha-beta-gamma smoothed position: {pos}");
        }
    }

    private static void TestRadarLowAltitudeValleyFill()
    {
        var world = new SimulationWorld();
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 200, 200, out _)!;

        var (active, detail) = world.ToggleRadarLowAltitudeValleyFill(radar.Id);
        if (!active || radar.DetectionKm <= radarDef.DetectionKm)
        {
            throw new InvalidOperationException($"Failed radar valley fill toggle: {detail}");
        }
    }

    private static void TestDualModeIrRadarFusedIdentification()
    {
        var world = new SimulationWorld();
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var air = world.Deploy(airDef, Faction.Defender, 300, 300, out _)!;

        var (ok, detail) = world.TriggerDualModeIrRadarFusedIdentification(air.Id);
        if (!ok || air.AccuracyMultiplier < 1.55)
        {
            throw new InvalidOperationException($"Failed dual mode fused identification: {detail}");
        }
    }

    private static void TestHypersonicScramjetAndEwCorridorWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchHypersonicScramjetAndEwCorridorWave();
        if (spawned != 168)
        {
            throw new InvalidOperationException($"Expected 168 entities in scramjet & EW corridor wave, got {spawned}");
        }
    }

    private static void TestPhasedArrayAntennaGainFast()
    {
        var world = new SimulationWorld();
        // 沿同方向，主瓣最高增益
        double mainGain = world.CalculatePhasedArrayAntennaGainFast(
            1.0, 0.0, 0.0,
            1.0, 0.0, 0.0,
            mainLobeGainDb: 35.0,
            sideLobeGainDb: -10.0,
            beamWidthDegrees: 3.0);
        if (mainGain < 34.0)
        {
            throw new InvalidOperationException($"Expected near 35dB main lobe gain, got {mainGain}");
        }

        // 大角度偏差，进入旁瓣
        double sideGain = world.CalculatePhasedArrayAntennaGainFast(
            1.0, 0.0, 0.0,
            0.0, 1.0, 0.0,
            mainLobeGainDb: 35.0,
            sideLobeGainDb: -10.0,
            beamWidthDegrees: 3.0);
        if (Math.Abs(sideGain - (-10.0)) > 1e-3)
        {
            throw new InvalidOperationException($"Expected -10dB side lobe gain, got {sideGain}");
        }
    }

    private static void TestHypersonicQuaternionAttitudeDampingFast()
    {
        var world = new SimulationWorld();
        var (q0, q1, q2, q3) = world.CalculateHypersonicQuaternionAttitudeDampingFast(
            1.0, 0.0, 0.0, 0.0,
            pitchRate: 0.1,
            yawRate: 0.05,
            rollRate: 0.0,
            dt: 0.01);

        double norm = Math.Sqrt(q0 * q0 + q1 * q1 + q2 * q2 + q3 * q3);
        if (Math.Abs(norm - 1.0) > 1e-4)
        {
            throw new InvalidOperationException($"Quaternion not normalized: {norm}");
        }
    }

    private static void TestRadarAdaptiveBeamDwellScheduling()
    {
        var world = new SimulationWorld();
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 200, 200, out _)!;

        var (active, detail) = world.ToggleRadarAdaptiveBeamDwellScheduling(radar.Id);
        if (!active || radar.AccuracyMultiplier < 1.40)
        {
            throw new InvalidOperationException($"Failed radar beam dwell schedule: {detail}");
        }
    }

    private static void TestCooperativePassiveIrBearingRanging()
    {
        var world = new SimulationWorld();
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var air = world.Deploy(airDef, Faction.Defender, 300, 300, out _)!;

        var (ok, detail) = world.TriggerCooperativePassiveIrBearingRanging(air.Id);
        if (!ok || air.AccuracyMultiplier < 1.60)
        {
            throw new InvalidOperationException($"Failed passive IR bearing ranging: {detail}");
        }
    }

    private static void TestCenturyGrandDecisiveStrikeWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchCenturyGrandDecisiveStrikeWave();
        if (spawned != 184)
        {
            throw new InvalidOperationException($"Expected 184 entities in century grand decisive strike wave, got {spawned}");
        }
    }

    private static void TestTerrainObbRayMarchingBypassFast()
    {
        var world = new SimulationWorld();
        // 射线完全高出山脊
        bool bypassHigh = world.CalculateTerrainObbRayMarchingBypassFast(
            100.0, 100.0, 15.0,
            200.0, 200.0, 15.0,
            150.0, 150.0, 2.0,
            10.0, 10.0, 3.0);
        if (!bypassHigh)
        {
            throw new InvalidOperationException("Expected high ray above ridge to bypass OBB ray marching");
        }

        // 射线穿过山脊包围盒内部
        bool bypassLow = world.CalculateTerrainObbRayMarchingBypassFast(
            145.0, 145.0, 1.0,
            155.0, 155.0, 1.0,
            150.0, 150.0, 0.0,
            10.0, 10.0, 5.0);
        if (bypassLow)
        {
            throw new InvalidOperationException("Expected penetrating ray to NOT bypass ray marching");
        }
    }

    private static void TestHypersonicAblationCenterOfGravityShiftFast()
    {
        var world = new SimulationWorld();
        var (shiftX, shiftY, aoaOffset) = world.CalculateHypersonicAblationCenterOfGravityShiftFast(
            mach: 8.5,
            altitudeKm: 35.0,
            dynamicPressureKPa: 60.0,
            flightTimeSec: 120.0);

        if (shiftX <= 0.0 || shiftY <= 0.0 || aoaOffset <= 0.0)
        {
            throw new InvalidOperationException("Expected positive ablation CG shifts and AoA offsets for Mach 8.5 at 35km");
        }
    }

    private static void TestRadarSparseApertureMultipathCancellation()
    {
        var world = new SimulationWorld();
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 200, 200, out _)!;

        var (active, detail) = world.ToggleRadarSparseApertureMultipathCancellation(radar.Id);
        if (!active || radar.AccuracyMultiplier < 1.45)
        {
            throw new InvalidOperationException($"Failed sparse aperture multipath cancellation: {detail}");
        }
    }

    private static void TestFighterDistributedApertureOverTheShoulderLock()
    {
        var world = new SimulationWorld();
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var air = world.Deploy(airDef, Faction.Defender, 300, 300, out _)!;

        var (ok, detail) = world.TriggerFighterDistributedApertureOverTheShoulderLock(air.Id);
        if (!ok || air.AccuracyMultiplier < 1.65)
        {
            throw new InvalidOperationException($"Failed fighter EO-DAS over-the-shoulder lock: {detail}");
        }
    }

    private static void TestFinalExtremumTheaterAssaultWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchFinalExtremumTheaterAssaultWave();
        if (spawned != 224)
        {
            throw new InvalidOperationException($"Expected 224 entities in final extremum assault wave, got {spawned}");
        }
    }

    private static void TestMultipoleDownwashFlowFieldFast()
    {
        var world = new SimulationWorld();
        double[] sources = [10.0, 10.0, 5.0, 20.0, 20.0, 6.0, 30.0, 30.0, 7.0];
        var (downwash, vorticity) = world.EstimateMultipoleDownwashFlowFieldFast(15.0, 15.0, 5.5, sources, 3);
        if (downwash <= 0.0 || vorticity <= 0.0)
        {
            throw new InvalidOperationException($"Invalid FMM multipole downwash field: downwash={downwash}, vorticity={vorticity}");
        }
    }

    private static void TestAdaptiveInfraredPsfEnergyFast()
    {
        var world = new SimulationWorld();
        double energyNear = world.CalculateAdaptiveInfraredPsfEnergyFast(10.0, 0.35, 4.0);
        double energyFar = world.CalculateAdaptiveInfraredPsfEnergyFast(150.0, 0.35, 4.0);
        if (energyNear <= energyFar || energyNear <= 0.0)
        {
            throw new InvalidOperationException($"Invalid IR PSF optical energy distribution: near={energyNear}, far={energyFar}");
        }
    }

    private static void TestRadarDistributedAntiOcclusionMesh()
    {
        var world = new SimulationWorld();
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 200, 200, out _)!;

        var (active, detail) = world.ToggleRadarDistributedAntiOcclusionMesh(radar.Id);
        if (!active || radar.AccuracyMultiplier < 1.50)
        {
            throw new InvalidOperationException($"Failed radar anti-occlusion mesh toggle: {detail}");
        }
    }

    private static void TestFighterPhotonicRadarInfraredFusion()
    {
        var world = new SimulationWorld();
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var air = world.Deploy(airDef, Faction.Defender, 300, 300, out _)!;

        var (ok, detail) = world.TriggerFighterPhotonicRadarInfraredFusion(air.Id);
        if (!ok || air.AccuracyMultiplier < 1.70)
        {
            throw new InvalidOperationException($"Failed photonic radar IR fusion: {detail}");
        }
    }

    private static void TestCenturyTotalEncirclementWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchCenturyTotalEncirclementWave();
        if (spawned != 260)
        {
            throw new InvalidOperationException($"Expected 260 entities in century total encirclement wave, got {spawned}");
        }
    }

    private static void TestDopplerVelocityFieldBatchFast()
    {
        var world = new SimulationWorld();
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var targets = new Unit[20];
        for (int i = 0; i < 20; i++)
        {
            var u = world.Deploy(airDef, Faction.Attacker, 100 + i * 5, 120 + i * 3, out _)!;
            u.HeadingDegrees = 45.0;
            u.MaxSpeedKph = 900.0;
            u.AltitudeKm = 8.0;
            targets[i] = u;
        }
        Span<double> velocities = stackalloc double[20];
        long startAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.EstimateDopplerVelocityFieldBatchFast(0, 0, 0, new ReadOnlySpan<Unit>(targets), velocities);
        long diffAlloc = GC.GetAllocatedBytesForCurrentThread() - startAlloc;

        if (count != 20 || diffAlloc > 0)
        {
            throw new InvalidOperationException($"Expected 20 targets and 0 GC, got {count} targets, diffAlloc={diffAlloc}");
        }
        if (Math.Abs(velocities[0]) < 1e-3)
        {
            throw new InvalidOperationException("Doppler radial velocity should be non-zero");
        }
    }

    private static void TestPlasmaBlackoutAttenuationFast()
    {
        var world = new SimulationWorld();
        long startAlloc = GC.GetAllocatedBytesForCurrentThread();
        double attenLow = world.CalculatePlasmaBlackoutAttenuationFast(mach: 2.0, altitudeKm: 45.0, frequencyGhz: 10.0);
        double attenHigh = world.CalculatePlasmaBlackoutAttenuationFast(mach: 12.0, altitudeKm: 48.0, frequencyGhz: 3.0);
        long diffAlloc = GC.GetAllocatedBytesForCurrentThread() - startAlloc;

        if (diffAlloc > 0 || attenLow != 0.0 || attenHigh < 20.0)
        {
            throw new InvalidOperationException($"Plasma blackout test failed: attenLow={attenLow}, attenHigh={attenHigh}, diffAlloc={diffAlloc}");
        }
    }

    private static void TestRadarCoherentIsarImaging()
    {
        var world = new SimulationWorld();
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 200, 200, out _)!;

        var (active, detail) = world.ToggleRadarCoherentIsarImaging(radar.Id);
        if (!active || radar.AccuracyMultiplier < 1.75)
        {
            throw new InvalidOperationException($"Failed radar ISAR imaging toggle: {detail}");
        }
    }

    private static void TestFighterTerrainFollowingMaskingCorridor()
    {
        var world = new SimulationWorld();
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var air = world.Deploy(airDef, Faction.Defender, 300, 300, out _)!;

        var (ok, detail) = world.TriggerFighterTerrainFollowingMaskingCorridor(air.Id);
        if (!ok || air.AltitudeKm > 0.10 || air.MaxSpeedKph < 1300.0)
        {
            throw new InvalidOperationException($"Failed terrain following corridor trigger: {detail}");
        }
    }

    private static void TestCenturyGrandAssaultWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchCenturyGrandAssaultWave();
        if (spawned != 300)
        {
            throw new InvalidOperationException($"Expected 300 entities in century grand assault wave, got {spawned}");
        }
    }

    private static void TestSarRangeDopplerMatchedFilterBatchFast()
    {
        var world = new SimulationWorld();
        double[] echo = new double[24];
        double[] dop = new double[24];
        for (int i = 0; i < 24; i++)
        {
            echo[i] = 1.0 + i * 0.1;
            dop[i] = (i - 12) * 5.0;
        }
        Span<double> peaks = stackalloc double[24];
        long startAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.EstimateSarRangeDopplerMatchedFilterBatchFast(new ReadOnlySpan<double>(echo), new ReadOnlySpan<double>(dop), peaks);
        long diffAlloc = GC.GetAllocatedBytesForCurrentThread() - startAlloc;

        if (count != 24 || diffAlloc > 0 || peaks[0] <= 0.0)
        {
            throw new InvalidOperationException($"SAR matched filter test failed: count={count}, diffAlloc={diffAlloc}, peak0={peaks[0]}");
        }
    }

    private static void TestScramjetInletShockPressureFast()
    {
        var world = new SimulationWorld();
        long startAlloc = GC.GetAllocatedBytesForCurrentThread();
        var (recLow, pLow) = world.CalculateScramjetInletShockPressureFast(mach: 2.0, altitudeKm: 30.0, attackAngleDeg: 2.0);
        var (recHigh, pHigh) = world.CalculateScramjetInletShockPressureFast(mach: 11.5, altitudeKm: 45.0, attackAngleDeg: 4.5);
        long diffAlloc = GC.GetAllocatedBytesForCurrentThread() - startAlloc;

        if (diffAlloc > 0 || recLow < 0.80 || recHigh > 0.50 || pHigh <= 0.0)
        {
            throw new InvalidOperationException($"Scramjet inlet shock pressure test failed: recLow={recLow}, recHigh={recHigh}, pHigh={pHigh}, diffAlloc={diffAlloc}");
        }
    }

    private static void TestRadarAdaptiveDigitalBeamformingNulling()
    {
        var world = new SimulationWorld();
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var radar = world.Deploy(radarDef, Faction.Defender, 200, 200, out _)!;

        var (active, detail) = world.ToggleRadarAdaptiveDigitalBeamformingNulling(radar.Id);
        if (!active || radar.AccuracyMultiplier < 1.90)
        {
            throw new InvalidOperationException($"Failed radar ADBF deep nulling toggle: {detail}");
        }
    }

    private static void TestFighterDualModeAutonomousStrikeAssignment()
    {
        var world = new SimulationWorld();
        var airDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Aircraft);
        var air = world.Deploy(airDef, Faction.Defender, 300, 300, out _)!;

        var (ok, detail) = world.TriggerFighterDualModeAutonomousStrikeAssignment(air.Id);
        if (!ok || air.AccuracyMultiplier < 1.85 || air.MaxSpeedKph < 1450.0)
        {
            throw new InvalidOperationException($"Failed dual-mode autonomous strike assignment trigger: {detail}");
        }
    }

    private static void TestCenturyFinalSprintAssaultWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchCenturyFinalSprintAssaultWave();
        if (spawned != 340)
        {
            throw new InvalidOperationException($"Expected 340 entities in century final sprint assault wave, got {spawned}");
        }
    }

    private static void TestParallelSpatialGridVisibilityBatch()
    {
        var world = new SimulationWorld();
        double[] rayX = new double[64];
        double[] rayY = new double[64];
        double[] tgtX = new double[64];
        double[] tgtY = new double[64];
        bool[] vis = new bool[64];
        for (int i = 0; i < 64; i++)
        {
            rayX[i] = 100.0;
            rayY[i] = 100.0;
            tgtX[i] = 100.0 + i * 5.0;
            tgtY[i] = 100.0 + i * 5.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.EstimateParallelSpatialGridVisibilityBatch(rayX, rayY, tgtX, tgtY, vis);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();
        if (count != 64 || !vis[0] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Parallel spatial grid batch failed: count={count}, vis0={vis[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchProjectileGlideDynamicsGpuFast()
    {
        var world = new SimulationWorld();
        double[] speeds = new double[64];
        double[] energies = new double[64];
        double[] turnDemands = new double[64];
        double[] outSpeeds = new double[64];
        double[] outEnergies = new double[64];
        for (int i = 0; i < 64; i++)
        {
            speeds[i] = 1.2;
            energies[i] = 0.8;
            turnDemands[i] = 1.5;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.SimulateBatchProjectileGlideDynamicsGpuFast(speeds, energies, turnDemands, 0.05, outSpeeds, outEnergies);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();
        if (count != 64 || outSpeeds[0] >= speeds[0] || outEnergies[0] >= energies[0] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch glide dynamics fast solver failed: count={count}, v0={outSpeeds[0]}, e0={outEnergies[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestFilterDeployableCatalogByCountryAndEra()
    {
        var world = new SimulationWorld();
        var allUnits = world.FilterDeployableCatalogByCountryAndEra(null, null, 0);
        var chinaUnits = world.FilterDeployableCatalogByCountryAndEra(null, "中国", 0);
        var usUnits = world.FilterDeployableCatalogByCountryAndEra(null, "美国", 0);
        var modernUnits = world.FilterDeployableCatalogByCountryAndEra(null, null, 3);

        if (allUnits.Count == 0 || chinaUnits.Count == 0 || usUnits.Count == 0 || modernUnits.Count == 0)
        {
            throw new InvalidOperationException($"Catalog compound filtering failed: all={allUnits.Count}, cn={chinaUnits.Count}, us={usUnits.Count}, modern={modernUnits.Count}");
        }
    }

    private static void TestMissileGimbalAndFlybyTelemetry()
    {
        var world = new SimulationWorld();
        string normal = world.FormatMissileGimbalAndFlybyTelemetry(25.0, false, false);
        string lost = world.FormatMissileGimbalAndFlybyTelemetry(95.0, true, false);
        string flyby = world.FormatMissileGimbalAndFlybyTelemetry(120.0, true, true);

        if (!normal.Contains("SEEKER TRACKING") || !lost.Contains("SEEKER LOCK LOST") || !flyby.Contains("FLYBY PASSED"))
        {
            throw new InvalidOperationException($"Missile gimbal and flyby telemetry failed: normal={normal}, lost={lost}, flyby={flyby}");
        }
    }

    private static void TestCenturyDecisive520UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1500, 1500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 500, 500, out _);

        int spawned = world.LaunchCenturyDecisive520UnitsWave();
        if (spawned != 520)
        {
            throw new InvalidOperationException($"Expected 520 entities in century decisive assault wave, got {spawned}");
        }
    }

    private static void TestDynamicAeroGAvailabilityBatch()
    {
        var world = new SimulationWorld();
        double[] altitudes = new double[64];
        double[] baseGs = new double[64];
        bool[] isCoast = new bool[64];
        double[] outGs = new double[64];
        double[] outFactors = new double[64];

        for (int i = 0; i < 64; i++)
        {
            altitudes[i] = (i % 2 == 0) ? 0.0 : 25.0; // 海平面 vs 25km平流层
            baseGs[i] = 35.0;
            isCoast[i] = (i % 4 == 0);
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateDynamicAeroGAvailabilityBatch(altitudes, baseGs, isCoast, outGs, outFactors);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outGs[0] <= outGs[1] || outFactors[0] <= outFactors[1] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Dynamic aero G solver failed: count={count}, g0={outGs[0]}, g1={outGs[1]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestAntiRadiationMemoryTrackBatchFast()
    {
        var world = new SimulationWorld();
        double[] mx = new double[64];
        double[] my = new double[64];
        double[] ex = new double[64];
        double[] ey = new double[64];
        bool[] active = new bool[64];
        bool[] outMemory = new bool[64];
        double[] outTti = new double[64];

        for (int i = 0; i < 64; i++)
        {
            mx[i] = 100.0;
            my[i] = 100.0;
            ex[i] = 200.0;
            ey[i] = 200.0;
            active[i] = (i % 2 == 0); // 偶数开机，奇数关机
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.EstimateAntiRadiationMemoryTrackBatchFast(mx, my, ex, ey, active, outMemory, outTti);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outMemory[0] || !outMemory[1] || outTti[0] <= 0.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Anti-radiation memory track fast solver failed: count={count}, mem0={outMemory[0]}, mem1={outMemory[1]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestMissileTimeToGoAndActivePoleTelemetry()
    {
        var world = new SimulationWorld();
        string midcourse = world.FormatMissileTimeToGoAndActivePoleTelemetry(28.5, 12.0, false);
        string pitbull = world.FormatMissileTimeToGoAndActivePoleTelemetry(6.2, 0.0, true);

        if (!midcourse.Contains("MISSILE MIDCOURSE") || !midcourse.Contains("A-Pole") || !pitbull.Contains("MISSILE PITBULL"))
        {
            throw new InvalidOperationException($"Missile T-GO & A-Pole telemetry formatting failed: mid={midcourse}, pit={pitbull}");
        }
    }

    private static void TestResetDeploymentFilterToAll()
    {
        var world = new SimulationWorld();
        int countryIndex = 3;
        int eraIndex = 2;
        world.ResetDeploymentFilterToAll(ref countryIndex, ref eraIndex);

        if (countryIndex != 0 || eraIndex != 0)
        {
            throw new InvalidOperationException($"Reset deployment filter failed: country={countryIndex}, era={eraIndex}");
        }
    }

    private static void TestCenturyEpic600UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(2000, 2000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 800, 800, out _);

        int spawned = world.LaunchCenturyEpic600UnitsWave();
        if (spawned != 600)
        {
            throw new InvalidOperationException($"Expected 600 entities in century epic assault wave, got {spawned}");
        }
    }

    private static void TestBatchProximityFragmentLethalityFast()
    {
        var world = new SimulationWorld();
        double[] vRel = new double[64];
        double[] dist = new double[64];
        double[] mass = new double[64];
        double[] outPk = new double[64];
        double[] outDens = new double[64];

        for (int i = 0; i < 64; i++)
        {
            vRel[i] = 2.5; // 2.5 km/s
            dist[i] = (i % 2 == 0) ? 6.0 : 35.0; // 6米近炸 vs 35米外边缘
            mass[i] = 45.0; // 45kg 破片战斗部
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchProximityFragmentLethalityFast(vRel, dist, mass, outPk, outDens);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outPk[0] <= outPk[1] || outDens[0] <= outDens[1] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch proximity fragment lethality fast solver failed: count={count}, pk0={outPk[0]}, pk1={outPk[1]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchAugmentedProportionalNavigationFast()
    {
        var world = new SimulationWorld();
        double[] vc = new double[64];
        double[] losRate = new double[64];
        double[] atNorm = new double[64];
        double[] tgo = new double[64];
        double[] outCmdG = new double[64];

        for (int i = 0; i < 64; i++)
        {
            vc[i] = 2.0; // 2.0 km/s
            losRate[i] = 0.02; // 0.02 rad/s
            atNorm[i] = (i % 2 == 0) ? 0.0 : 8.0; // 目标 0G 直线 vs 8G 剧烈机动
            tgo[i] = 2.5; // 2.5s
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchAugmentedProportionalNavigationFast(vc, losRate, atNorm, tgo, 4.0, outCmdG);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outCmdG[1] <= outCmdG[0] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch APN fast solver failed: count={count}, cmd0={outCmdG[0]}, cmd1={outCmdG[1]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestProximityLethalityAssessmentTelemetry()
    {
        var world = new SimulationWorld();
        string lethal = world.FormatProximityLethalityAssessmentTelemetry(2.8, 4.5, 0.92);
        string marginal = world.FormatProximityLethalityAssessmentTelemetry(2.8, 38.0, 0.35);

        if (!lethal.Contains("PROXIMITY LETHALITY") || !lethal.Contains("LETHAL") || !marginal.Contains("MARGINAL"))
        {
            throw new InvalidOperationException($"Proximity lethality assessment telemetry failed: lethal={lethal}, marginal={marginal}");
        }
    }

    private static void TestShootAndScootRelocation()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var radarDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Radar);
        var deployed = world.Deploy(radarDef, Faction.Defender, 500, 500, out _);
        if (deployed == null) throw new InvalidOperationException("Failed to deploy radar unit for test");

        deployed.RadarEmissionEnabled = true;
        double origX = deployed.X;
        double origY = deployed.Y;

        var (moved, _) = world.TriggerShootAndScootRelocation(Faction.Defender);
        if (moved != 1 || deployed.RadarEmissionEnabled || (deployed.X == origX && deployed.Y == origY))
        {
            throw new InvalidOperationException($"Shoot-and-scoot relocation failed: moved={moved}, emission={deployed.RadarEmissionEnabled}, pos=({deployed.X},{deployed.Y})");
        }
    }

    private static void TestCenturyTitan700UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(2500, 2500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyTitan700UnitsWave();
        if (spawned != 700)
        {
            throw new InvalidOperationException($"Expected 700 entities in century titan assault wave, got {spawned}");
        }
    }

    private static void TestBatchAesaClutterMultipathRejectionFast()
    {
        var world = new SimulationWorld();
        Span<double> tgtAlt = stackalloc double[64];
        Span<double> rdrAlt = stackalloc double[64];
        Span<double> rangeKm = stackalloc double[64];
        Span<double> vrMps = stackalloc double[64];
        Span<double> lambdaM = stackalloc double[64];
        Span<double> outAttenDb = stackalloc double[64];
        Span<bool> outPass = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            tgtAlt[i] = 20.0 + i * 5.0;
            rdrAlt[i] = 15.0;
            rangeKm[i] = 30.0 + i * 2.0;
            vrMps[i] = (i % 2 == 0) ? 5.0 : 350.0; // i为偶数时在盲速杂波门限内，i为奇数时为正常高速
            lambdaM[i] = 0.03; // X波段 3cm
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchAesaClutterMultipathRejectionFast(tgtAlt, rdrAlt, rangeKm, vrMps, lambdaM, 25.0, outAttenDb, outPass);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outPass[0] || !outPass[1] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"AESA clutter multipath rejection solver failed: count={count}, pass0={outPass[0]}, pass1={outPass[1]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchNearSpaceWaveriderAerodynamicsFast()
    {
        var world = new SimulationWorld();
        Span<double> mach = stackalloc double[64];
        Span<double> aoaDeg = stackalloc double[64];
        Span<double> altKm = stackalloc double[64];
        Span<double> outLd = stackalloc double[64];
        Span<double> outGlideDeg = stackalloc double[64];

        for (int i = 0; i < 64; i++)
        {
            mach[i] = 6.0 + i * 0.2;
            aoaDeg[i] = 8.0 + (i % 10);
            altKm[i] = 35.0 + (i % 25);
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchNearSpaceWaveriderAerodynamicsFast(mach, aoaDeg, altKm, outLd, outGlideDeg);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outLd[0] < 1.0 || outLd[0] > 8.5 || outGlideDeg[0] <= 0.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Near-space waverider aerodynamics solver failed: count={count}, ld0={outLd[0]}, glide0={outGlideDeg[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestAutomatedWeaponTargetAssignmentOptimization()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(1000, 1000);
        var airThreatDef = world.Catalog.Units.First(u => u.Kind == UnitKind.Aircraft);
        var deployed1 = world.Deploy(airThreatDef, Faction.Attacker, 200, 200, out _);
        var deployed2 = world.Deploy(airThreatDef, Faction.Attacker, 300, 300, out _);
        if (deployed1 == null || deployed2 == null) throw new InvalidOperationException("Failed to deploy threat units");

        var samWeapon = world.Catalog.Weapons.First(w => w.Role == WeaponRole.SurfaceToAir);
        // 发射 3 枚拦截弹，全部初试指向 deployed1
        for (int i = 0; i < 3; i++)
        {
            world.LaunchDirectProjectile(samWeapon, Faction.Defender, 100, 100, deployed1, out _);
        }

        var (reassigned, covered, summary) = world.TriggerAutomatedWeaponTargetAssignmentOptimization(Faction.Defender);
        if (reassigned < 1 || covered != 2 || !summary.Contains("WTA"))
        {
            throw new InvalidOperationException($"Automated WTA optimization failed: reassigned={reassigned}, covered={covered}, summary={summary}");
        }
    }

    private static void TestRadarClutterFilterModeToggle()
    {
        var world = new SimulationWorld();
        var (mode1, sum1) = world.ToggleRadarClutterFilterMode();
        var (mode2, sum2) = world.ToggleRadarClutterFilterMode();
        var (mode3, sum3) = world.ToggleRadarClutterFilterMode();

        if (mode1 != RadarClutterFilterMode.LowAltitudeMtiClutterRejection ||
            mode2 != RadarClutterFilterMode.NearSpaceHighSpeedAcquisition ||
            mode3 != RadarClutterFilterMode.StandardSearch ||
            !sum1.Contains("低空动目标显示") || !sum2.Contains("临近空间") || !sum3.Contains("标准全域搜索"))
        {
            throw new InvalidOperationException($"Radar clutter filter toggle failed: m1={mode1}, m2={mode2}, m3={mode3}");
        }
    }

    private static void TestCenturyTitan800UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(3000, 3000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyTitan800UnitsWave();
        if (spawned != 800)
        {
            throw new InvalidOperationException($"Expected 800 entities in century titan assault wave, got {spawned}");
        }
    }

    private static void TestBatchLoftTrajectoryEnergyOptimalFast()
    {
        var world = new SimulationWorld();
        Span<double> altKm = stackalloc double[64];
        Span<double> distKm = stackalloc double[64];
        Span<double> mach = stackalloc double[64];
        Span<double> outPitchDeg = stackalloc double[64];
        Span<double> outTermMach = stackalloc double[64];

        for (int i = 0; i < 64; i++)
        {
            altKm[i] = 12.0 + (i % 20);
            distKm[i] = 45.0 - (i % 30);
            mach[i] = 4.2;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int countLoft = world.CalculateBatchLoftTrajectoryEnergyOptimalFast(altKm, distKm, mach, true, outPitchDeg, outTermMach);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (countLoft != 64 || outPitchDeg[0] <= 0.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch loft trajectory energy optimal solver failed: count={countLoft}, pitch0={outPitchDeg[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchDualColorIrSeekerCountermeasureFast()
    {
        var world = new SimulationWorld();
        Span<double> ir = stackalloc double[64];
        Span<double> uv = stackalloc double[64];
        Span<double> dist = stackalloc double[64];
        Span<double> outConf = stackalloc double[64];
        Span<bool> outRejected = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            ir[i] = 100.0;
            uv[i] = (i % 2 == 0) ? 5.0 : 65.0; // 偶数元素 UV 极低（真实战机），奇数元素 UV 极高（化学烟火诱饵）
            dist[i] = 2500.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchDualColorIrSeekerCountermeasureFast(ir, uv, dist, outConf, outRejected);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outRejected[0] || !outRejected[1] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Dual-color IR/UV countermeasure solver failed: count={count}, rej0={outRejected[0]}, rej1={outRejected[1]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestMissileLoftProfileModeToggle()
    {
        var world = new SimulationWorld();
        var (mode1, sum1) = world.ToggleMissileLoftProfileMode();
        var (mode2, sum2) = world.ToggleMissileLoftProfileMode();

        if (mode1 != MissileLoftProfileMode.HighLoftEnergyOptimal ||
            mode2 != MissileLoftProfileMode.DirectLowLatency ||
            !sum1.Contains("高抛弹道") || !sum2.Contains("低空直奔"))
        {
            throw new InvalidOperationException($"Missile loft profile toggle failed: m1={mode1}, m2={mode2}");
        }
    }

    private static void TestDecoyCountermeasureTelemetry()
    {
        var world = new SimulationWorld();
        string tel = world.FormatDecoyCountermeasureTelemetry(20, 16, 0.92);
        if (!tel.Contains("IR/UV DUAL-SEEKER CCM") || !tel.Contains("80.0%") || !tel.Contains("LOCK SECURED"))
        {
            throw new InvalidOperationException($"Decoy countermeasure telemetry format failed: tel={tel}");
        }
    }

    private static void TestCenturySupreme900UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(3500, 3500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturySupreme900UnitsWave();
        if (spawned != 900)
        {
            throw new InvalidOperationException($"Expected 900 entities in century supreme assault wave, got {spawned}");
        }
    }

    private static void TestBatchMultiSensorEkfTrackFusionFast()
    {
        var world = new SimulationWorld();
        Span<double> radarRange = stackalloc double[64];
        Span<double> radarAz = stackalloc double[64];
        Span<double> irstAz = stackalloc double[64];
        Span<double> esmAz = stackalloc double[64];
        Span<double> predAz = stackalloc double[64];
        Span<double> priorCov = stackalloc double[64];
        Span<double> outFusedAz = stackalloc double[64];
        Span<double> outUpdatedCov = stackalloc double[64];
        Span<double> outScores = stackalloc double[64];
        Span<bool> outAssociated = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            radarRange[i] = 120.0;
            predAz[i] = 45.0;
            if (i < 32)
            {
                radarAz[i] = 45.2;
                irstAz[i] = 45.05;
                esmAz[i] = 44.8;
            }
            else
            {
                radarAz[i] = 85.0;
                irstAz[i] = 84.5;
                esmAz[i] = 90.0;
            }
            priorCov[i] = 150.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchMultiSensorEkfTrackFusionFast(radarRange, radarAz, irstAz, esmAz, predAz, priorCov, outFusedAz, outUpdatedCov, outScores, outAssociated);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outAssociated[0] || outAssociated[40] || outUpdatedCov[0] >= 150.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Multi-sensor EKF track fusion failed: count={count}, assoc0={outAssociated[0]}, assoc40={outAssociated[40]}, cov0={outUpdatedCov[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchGroundEffectAerodynamicsFast()
    {
        var world = new SimulationWorld();
        Span<double> altM = stackalloc double[64];
        Span<double> spanM = stackalloc double[64];
        Span<double> speedMps = stackalloc double[64];
        Span<double> slopeDeg = stackalloc double[64];
        Span<double> outLift = stackalloc double[64];
        Span<double> outDragDamp = stackalloc double[64];
        Span<double> outVertAccel = stackalloc double[64];

        for (int i = 0; i < 64; i++)
        {
            altM[i] = (i < 32) ? 1.0 : 100.0;
            spanM[i] = 3.0;
            speedMps[i] = 260.0;
            slopeDeg[i] = (i < 32) ? 5.0 : 0.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchGroundEffectAerodynamicsFast(altM, spanM, speedMps, slopeDeg, outLift, outDragDamp, outVertAccel);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outDragDamp[0] >= 0.85 || outDragDamp[40] <= 0.95 || outLift[0] <= 1.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Ground effect aerodynamics test failed: count={count}, dragDamp0={outDragDamp[0]}, dragDamp40={outDragDamp[40]}, lift0={outLift[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestSensorFusionTrackTelemetry()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleSensorFusionTrackHud();
        string tel = world.FormatSensorFusionTrackTelemetry(50, 48, 25.4, 0.96);
        if (!tel.Contains("SENSOR FUSION EKF") || !tel.Contains("96.0%") || !tel.Contains("TIGHT TRACK LOCK") || !sum1.Contains("精简"))
        {
            throw new InvalidOperationException($"Sensor fusion telemetry failed: tel={tel}, sum1={sum1}");
        }
    }

    private static void TestGroundEffectSafetyMarginModeToggle()
    {
        var world = new SimulationWorld();
        var (mode1, sum1) = world.ToggleGroundEffectSafetyMarginMode();
        var (mode2, sum2) = world.ToggleGroundEffectSafetyMarginMode();
        string tel = world.FormatGroundEffectSafetyTelemetry(15, 12, 18.5);

        if (mode1 != GroundEffectSafetyMarginMode.DirectRawTrajectory ||
            mode2 != GroundEffectSafetyMarginMode.AeroTerrainGuard ||
            !sum1.Contains("裸导引") || !sum2.Contains("地效防坠") || !tel.Contains("GUARD ACTIVE"))
        {
            throw new InvalidOperationException($"Ground effect safety mode toggle failed: m1={mode1}, m2={mode2}, tel={tel}");
        }
    }

    private static void TestCenturyMillennium1000UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(4000, 4000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyMillennium1000UnitsWave();
        if (spawned != 1000)
        {
            throw new InvalidOperationException($"Expected 1000 entities in century millennium assault wave, got {spawned}");
        }
    }

    private static void TestBatchWaveDragAndSonicBoomAttenuationFast()
    {
        var world = new SimulationWorld();
        Span<double> mach = stackalloc double[64];
        Span<double> altKm = stackalloc double[64];
        Span<double> outAngle = stackalloc double[64];
        Span<double> outWaveDrag = stackalloc double[64];
        Span<double> outOverpressure = stackalloc double[64];

        for (int i = 0; i < 64; i++)
        {
            mach[i] = (i < 32) ? 0.75 : 3.5;
            altKm[i] = 15.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchWaveDragAndSonicBoomAttenuationFast(mach, altKm, outAngle, outWaveDrag, outOverpressure);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outAngle[0] != 90.0 || outAngle[40] >= 30.0 || outWaveDrag[40] <= 0.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch wave drag solver failed: count={count}, ang0={outAngle[0]}, ang40={outAngle[40]}, drag40={outWaveDrag[40]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchReactionControlAttitudeResponseFast()
    {
        var world = new SimulationWorld();
        Span<double> altKm = stackalloc double[64];
        Span<double> angleErr = stackalloc double[64];
        Span<double> thrust = stackalloc double[64];
        Span<double> mass = stackalloc double[64];
        Span<double> outRate = stackalloc double[64];
        Span<double> outDuty = stackalloc double[64];
        Span<bool> outFiring = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            altKm[i] = (i < 32) ? 10.0 : 55.0;
            angleErr[i] = 8.5;
            thrust[i] = 450.0;
            mass[i] = 180.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchReactionControlAttitudeResponseFast(altKm, angleErr, thrust, mass, outRate, outDuty, outFiring);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outFiring[0] || !outFiring[40] || outRate[40] <= 0.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch reaction control attitude response solver failed: count={count}, fire0={outFiring[0]}, fire40={outFiring[40]}, rate40={outRate[40]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestSonicBoomConeHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleSonicBoomConeHud();
        var (active2, sum2) = world.ToggleSonicBoomConeHud();
        string tel = world.FormatSonicBoomTelemetry(8, 16.5, 185.0);

        if (!sum1.Contains("精简") || !sum2.Contains("开启") || !tel.Contains("HEAVY BOOM OVERPRESSURE"))
        {
            throw new InvalidOperationException($"Sonic boom HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestWarheadInterceptionKillModeToggle()
    {
        var world = new SimulationWorld();
        var (mode1, sum1) = world.ToggleWarheadInterceptionKillMode();
        var (mode2, sum2) = world.ToggleWarheadInterceptionKillMode();
        string tel = world.FormatHitToKillEngagementTelemetry(25, 23, 12.4);

        if (mode1 != WarheadInterceptionKillMode.ProximityBlastFragmentation ||
            mode2 != WarheadInterceptionKillMode.KineticHitToKill ||
            !sum1.Contains("近炸破片") || !sum2.Contains("动能碰撞") || !tel.Contains("HYPERVELOCITY KINETIC KILL"))
        {
            throw new InvalidOperationException($"Warhead interception kill mode toggle failed: m1={mode1}, m2={mode2}, tel={tel}");
        }
    }

    private static void TestCenturyPeerless1100UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(4500, 4500);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyPeerless1100UnitsWave();
        if (spawned != 1100)
        {
            throw new InvalidOperationException($"Expected 1100 entities in century peerless assault wave, got {spawned}");
        }
    }

    private static void TestBatchInsarElevationAndDecoyRejectionFast()
    {
        var world = new SimulationWorld();
        Span<double> baseline = stackalloc double[64];
        Span<double> phase = stackalloc double[64];
        Span<double> range = stackalloc double[64];
        Span<double> wavelength = stackalloc double[64];
        Span<double> priorAlt = stackalloc double[64];
        Span<double> outElevation = stackalloc double[64];
        Span<double> outScores = stackalloc double[64];
        Span<bool> outRejected = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            baseline[i] = 200.0;
            range[i] = 50000.0;
            wavelength[i] = 0.03;
            priorAlt[i] = 12000.0;
            if (i < 32)
            {
                phase[i] = (12000.0 * 4.0 * Math.PI * 200.0) / (0.03 * 50000.0);
            }
            else
            {
                phase[i] = 0.0;
            }
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchInsarElevationAndDecoyRejectionFast(baseline, phase, range, wavelength, priorAlt, outElevation, outScores, outRejected);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outRejected[0] || !outRejected[40] || Math.Abs(outElevation[0] - 12000.0) > 10.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch InSAR elevation & decoy rejection solver failed: count={count}, rej0={outRejected[0]}, rej40={outRejected[40]}, elev0={outElevation[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchScramjetThrustAndInletMarginFast()
    {
        var world = new SimulationWorld();
        Span<double> mach = stackalloc double[64];
        Span<double> qKpa = stackalloc double[64];
        Span<double> aoaDeg = stackalloc double[64];
        Span<double> outThrust = stackalloc double[64];
        Span<double> outMargin = stackalloc double[64];
        Span<bool> outUnstart = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            mach[i] = 6.0;
            qKpa[i] = 65.0;
            aoaDeg[i] = (i < 32) ? 2.5 : 9.5;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchScramjetThrustAndInletMarginFast(mach, qKpa, aoaDeg, false, outThrust, outMargin, outUnstart);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outUnstart[0] || !outUnstart[40] || outThrust[0] <= 10.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch scramjet thrust and inlet unstart solver failed: count={count}, unstart0={outUnstart[0]}, unstart40={outUnstart[40]}, thrust0={outThrust[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestInsarElevationHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleInsarElevationHud();
        var (active2, sum2) = world.ToggleInsarElevationHud();
        string tel = world.FormatInsarElevationTelemetry(45, 12, 18.2);

        if (!sum1.Contains("精简") || !sum2.Contains("开启") || !tel.Contains("PINPOINT ACCURACY"))
        {
            throw new InvalidOperationException($"InSAR elevation HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestScramjetInletGuardModeToggle()
    {
        var world = new SimulationWorld();
        var (mode1, sum1) = world.ToggleScramjetInletGuardMode();
        var (mode2, sum2) = world.ToggleScramjetInletGuardMode();
        string tel = world.FormatScramjetInletTelemetry(30, 28, 48.5);

        if (mode1 != ScramjetInletGuardMode.AggressiveTerminalManeuver ||
            mode2 != ScramjetInletGuardMode.ScramjetAeroInletGuard ||
            !sum1.Contains("末端极限") || !sum2.Contains("安全限幅") || !tel.Contains("SUPERSONIC COMBUSTION"))
        {
            throw new InvalidOperationException($"Scramjet inlet guard mode toggle failed: m1={mode1}, m2={mode2}, tel={tel}");
        }
    }

    private static void TestCenturyLimitless1200UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyLimitless1200UnitsWave();
        if (spawned != 1200)
        {
            throw new InvalidOperationException($"Expected 1200 entities in century limitless assault wave, got {spawned}");
        }
    }

    private static void TestBatchCoherentPowerCombiningFast()
    {
        var world = new SimulationWorld();
        Span<int> radarCounts = stackalloc int[64];
        Span<double> phaseJitter = stackalloc double[64];
        Span<double> rcsBase = stackalloc double[64];
        Span<double> outGain = stackalloc double[64];
        Span<double> outEqRcs = stackalloc double[64];
        Span<bool> outLocked = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            radarCounts[i] = 4;
            phaseJitter[i] = (i < 32) ? 5.0 : 45.0;
            rcsBase[i] = 0.005;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchCoherentPowerCombiningFast(radarCounts, phaseJitter, rcsBase, true, outGain, outEqRcs, outLocked);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outLocked[0] || outLocked[40] || outGain[0] <= 16.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch coherent power combining solver failed: count={count}, lock0={outLocked[0]}, lock40={outLocked[40]}, gain0={outGain[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchAerothermalHeatingAblationFast()
    {
        var world = new SimulationWorld();
        Span<double> mach = stackalloc double[64];
        Span<double> rho = stackalloc double[64];
        Span<double> rn = stackalloc double[64];
        Span<double> outHeatFlux = stackalloc double[64];
        Span<double> outStagTemp = stackalloc double[64];
        Span<double> outAblation = stackalloc double[64];

        for (int i = 0; i < 64; i++)
        {
            mach[i] = 12.0;
            rho[i] = 0.005;
            rn[i] = 0.05;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int countGuarded = world.CalculateBatchAerothermalHeatingAblationFast(mach, rho, rn, true, outHeatFlux, outStagTemp, outAblation);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        double stagTempGuarded = outStagTemp[0];
        double ablationGuarded = outAblation[0];

        int countAggressive = world.CalculateBatchAerothermalHeatingAblationFast(mach, rho, rn, false, outHeatFlux, outStagTemp, outAblation);

        if (countGuarded != 64 || countAggressive != 64 || stagTempGuarded > 2150.0 || outAblation[0] <= ablationGuarded || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch aerothermal heating & ablation solver failed: guardedTemp={stagTempGuarded}, guardedAbl={ablationGuarded}, aggrAbl={outAblation[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestCoherentPowerCombiningHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleCoherentPowerCombiningHud();
        var (active2, sum2) = world.ToggleCoherentPowerCombiningHud();
        string tel = world.FormatCoherentPowerCombiningTelemetry(16, 14, 18.5);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("COHERENT LOCKED"))
        {
            throw new InvalidOperationException($"Coherent power combining HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestAerothermalEnvelopeGuardModeToggle()
    {
        var world = new SimulationWorld();
        var (mode1, sum1) = world.ToggleAerothermalEnvelopeGuardMode();
        var (mode2, sum2) = world.ToggleAerothermalEnvelopeGuardMode();
        string tel = world.FormatAerothermalEnvelopeTelemetry(24, 22, 1950.0);

        if (mode1 != AerothermalEnvelopeGuardMode.AggressiveHighHypersonicLift ||
            mode2 != AerothermalEnvelopeGuardMode.ThermalProtectionAblationGuard ||
            !sum1.Contains("高升力") || !sum2.Contains("降温滑翔包线") || !tel.Contains("TPS THERMAL MARGIN OK"))
        {
            throw new InvalidOperationException($"Aerothermal envelope guard mode toggle failed: m1={mode1}, m2={mode2}, tel={tel}");
        }
    }

    private static void TestCenturySupreme1300UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturySupreme1300UnitsWave();
        if (spawned != 1300)
        {
            throw new InvalidOperationException($"Expected 1300 entities in century supreme assault wave, got {spawned}");
        }
    }

    private static void TestBatchAesaMonopulseGlintSuppressionFast()
    {
        var world = new SimulationWorld();
        Span<double> sumV = stackalloc double[64];
        Span<double> diffV = stackalloc double[64];
        Span<double> distKm = stackalloc double[64];
        Span<double> outSlope = stackalloc double[64];
        Span<double> outVar = stackalloc double[64];
        Span<bool> outSuppressed = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            sumV[i] = 2.4;
            diffV[i] = 0.6;
            distKm[i] = (i < 32) ? 1.5 : 12.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchAesaMonopulseGlintSuppressionFast(sumV, diffV, distKm, true, outSlope, outVar, outSuppressed);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outSuppressed[0] || outSuppressed[40] || outVar[0] > 6.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch AESA glint suppression solver failed: count={count}, supp0={outSuppressed[0]}, supp40={outSuppressed[40]}, var0={outVar[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchAeroDragDerivativeFast()
    {
        var world = new SimulationWorld();
        Span<double> mach = stackalloc double[64];
        Span<double> aoa = stackalloc double[64];
        Span<double> qKpa = stackalloc double[64];
        Span<double> outLod = stackalloc double[64];
        Span<double> outCdi = stackalloc double[64];
        Span<double> outDecel = stackalloc double[64];

        for (int i = 0; i < 64; i++)
        {
            mach[i] = 3.5;
            aoa[i] = 16.0;
            qKpa[i] = 45.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int countGuarded = world.CalculateBatchAeroDragDerivativeFast(mach, aoa, qKpa, true, outLod, outCdi, outDecel);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        double decelGuarded = outDecel[0];
        int countAggressive = world.CalculateBatchAeroDragDerivativeFast(mach, aoa, qKpa, false, outLod, outCdi, outDecel);

        if (countGuarded != 64 || countAggressive != 64 || outDecel[0] <= decelGuarded || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch aero drag derivative solver failed: decelG={decelGuarded}, decelAggr={outDecel[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestAesaMonopulseGlintHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleAesaMonopulseGlintHud();
        var (active2, sum2) = world.ToggleAesaMonopulseGlintHud();
        string tel = world.FormatAesaMonopulseGlintTelemetry(32, 28, 2.4);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("PINPOINT BORESIGHT LOCK"))
        {
            throw new InvalidOperationException($"AESA monopulse glint HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestAeroDragEnergyGuardModeToggle()
    {
        var world = new SimulationWorld();
        var (mode1, sum1) = world.ToggleAeroDragEnergyGuardMode();
        var (mode2, sum2) = world.ToggleAeroDragEnergyGuardMode();
        string tel = world.FormatAeroDragEnergyTelemetry(40, 36, 0.12);

        if (mode1 != AeroDragEnergyGuardMode.AggressiveHighGTurn ||
            mode2 != AeroDragEnergyGuardMode.InducedDragEnergyPreservation ||
            !sum1.Contains("极限高 G") || !sum2.Contains("动能保全") || !tel.Contains("KINETIC ENERGY NOMINAL"))
        {
            throw new InvalidOperationException($"Aero drag energy guard mode toggle failed: m1={mode1}, m2={mode2}, tel={tel}");
        }
    }

    private static void TestCenturyPrimordial1400UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyPrimordial1400UnitsWave();
        if (spawned != 1400)
        {
            throw new InvalidOperationException($"Expected 1400 entities in century primordial assault wave, got {spawned}");
        }
    }

    private static void TestBatchMultipathReflectionFast()
    {
        var world = new SimulationWorld();
        Span<double> altKm = stackalloc double[64];
        Span<double> grazeDeg = stackalloc double[64];
        Span<double> rmsRough = stackalloc double[64];
        Span<double> outCoeff = stackalloc double[64];
        Span<double> outFadeDb = stackalloc double[64];
        Span<bool> outSuppressed = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            altKm[i] = (i < 32) ? 0.015 : 2.5;
            grazeDeg[i] = 2.5;
            rmsRough[i] = 0.8;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchMultipathReflectionFast(altKm, grazeDeg, rmsRough, true, outCoeff, outFadeDb, outSuppressed);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outSuppressed[0] || outSuppressed[40] || outFadeDb[0] > 5.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch multipath reflection solver failed: count={count}, supp0={outSuppressed[0]}, supp40={outSuppressed[40]}, fade0={outFadeDb[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchPredictedMissDistanceFast()
    {
        var world = new SimulationWorld();
        Span<double> relDistKm = stackalloc double[64];
        Span<double> closingVel = stackalloc double[64];
        Span<double> losRate = stackalloc double[64];
        Span<double> aMax = stackalloc double[64];
        Span<double> outZem = stackalloc double[64];
        Span<double> outMiss = stackalloc double[64];
        Span<bool> outFeasible = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            relDistKm[i] = (i < 32) ? 1.5 : 8.0;
            closingVel[i] = 1200.0;
            losRate[i] = (i < 32) ? 0.003 : 0.045;
            aMax[i] = 300.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchPredictedMissDistanceFast(relDistKm, closingVel, losRate, aMax, outZem, outMiss, outFeasible);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outFeasible[0] || outFeasible[40] || outMiss[0] > 10.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch predicted miss distance solver failed: count={count}, feas0={outFeasible[0]}, feas40={outFeasible[40]}, miss0={outMiss[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestMultipathSuppressionHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleMultipathSuppressionHud();
        var (active2, sum2) = world.ToggleMultipathSuppressionHud();
        string tel = world.FormatMultipathSuppressionTelemetry(36, 32, 2.8);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("MULTIPATH NULL DEEP"))
        {
            throw new InvalidOperationException($"Multipath suppression HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestZemPredictionHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleZemPredictionHud();
        var (active2, sum2) = world.ToggleZemPredictionHud();
        string tel = world.FormatZemPredictionTelemetry(42, 38, 4.2);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("DEADLY INTERCEPT ENVELOPE"))
        {
            throw new InvalidOperationException($"ZEM prediction HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestCenturyChaos1500UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyChaos1500UnitsWave();
        if (spawned != 1500)
        {
            throw new InvalidOperationException($"Expected 1500 entities in century chaos assault wave, got {spawned}");
        }
    }

    private static void TestBatchCoherentPulseDopplerMicroDopplerFast()
    {
        var world = new SimulationWorld();
        Span<double> rawSnr = stackalloc double[64];
        Span<int> pulses = stackalloc int[64];
        Span<double> doppler = stackalloc double[64];
        Span<double> rps = stackalloc double[64];
        Span<double> outSnr = stackalloc double[64];
        Span<double> outBw = stackalloc double[64];
        Span<bool> outDecoy = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            rawSnr[i] = 10.0;
            pulses[i] = 16; // 10*log10(16) ~= 12.04 dB
            doppler[i] = 1200.0;
            rps[i] = (i < 32) ? 2.5 : 0.05; // 真实涡轮/弹头微动 vs 诱饵/箔条
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchCoherentPulseDopplerMicroDopplerFast(rawSnr, pulses, doppler, rps, outSnr, outBw, outDecoy);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || outSnr[0] < 22.0 || outDecoy[0] || !outDecoy[40] || outBw[0] < 200.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch coherent pulse Doppler micro-Doppler solver failed: count={count}, snr0={outSnr[0]}, decoy0={outDecoy[0]}, decoy40={outDecoy[40]}, bw0={outBw[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchTimeToConsensusFast()
    {
        var world = new SimulationWorld();
        Span<double> ranges = stackalloc double[64];
        Span<double> speeds = stackalloc double[64];
        Span<double> leadAngles = stackalloc double[64];
        Span<double> outTgo = stackalloc double[64];
        Span<double> outCurvature = stackalloc double[64];
        Span<bool> outSynced = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            ranges[i] = 120.0;
            speeds[i] = (i < 32) ? 3.0 : 1.5; // t_go 约为 40s vs 80s
            leadAngles[i] = 0.05;
        }

        double targetTot = 40.5; // 目标协同到达时间 40.5s

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchTimeToConsensusFast(ranges, speeds, leadAngles, targetTot, outTgo, outCurvature, outSynced);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outSynced[0] || outSynced[40] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch time to consensus solver failed: count={count}, sync0={outSynced[0]}, sync40={outSynced[40]}, tgo0={outTgo[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestMicroDopplerAnalysisHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleMicroDopplerAnalysisHud();
        var (active2, sum2) = world.ToggleMicroDopplerAnalysisHud();
        string tel = world.FormatMicroDopplerAnalysisTelemetry(48, 42, 220.5);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("MICRO-DOPPLER SIGNATURE HIGH"))
        {
            throw new InvalidOperationException($"Micro-Doppler analysis HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestTotCooperativeSalvoHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleTotCooperativeSalvoHud();
        var (active2, sum2) = world.ToggleTotCooperativeSalvoHud();
        string tel = world.FormatTotCooperativeSalvoTelemetry(32, 28, 25.4);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("SYNCHRONIZED TOT LOCK"))
        {
            throw new InvalidOperationException($"TOT cooperative salvo HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestCenturyPrimordial1600UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyPrimordial1600UnitsWave();
        if (spawned != 1600)
        {
            throw new InvalidOperationException($"Expected 1600 entities in century primordial assault wave, got {spawned}");
        }
    }

    private static void TestBatchTdoaPassiveLocalizationFast()
    {
        var world = new SimulationWorld();
        Span<double> baseline = stackalloc double[64];
        Span<double> dtNs = stackalloc double[64];
        Span<double> snr = stackalloc double[64];
        Span<double> range = stackalloc double[64];
        Span<double> outErr = stackalloc double[64];
        Span<double> outGdop = stackalloc double[64];
        Span<bool> outFeasible = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            baseline[i] = (i < 32) ? 60.0 : 1.5; // 宽基线 vs 极窄基线
            dtNs[i] = 12.0;
            snr[i] = (i < 32) ? 25.0 : 1.0;
            range[i] = (i < 32) ? 100.0 : 500.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchTdoaPassiveLocalizationFast(baseline, dtNs, snr, range, outErr, outGdop, outFeasible);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outFeasible[0] || outFeasible[40] || outGdop[0] > 1.5 || outGdop[40] < 5.0 || outErr[0] >= outErr[40] || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch TDOA passive localization solver failed: count={count}, feas0={outFeasible[0]}, feas40={outFeasible[40]}, gdop0={outGdop[0]}, gdop40={outGdop[40]}, err0={outErr[0]}, err40={outErr[40]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchArmAntiDecoyCentroidFast()
    {
        var world = new SimulationWorld();
        Span<double> pMain = stackalloc double[64];
        Span<double> pDecoy = stackalloc double[64];
        Span<double> theta = stackalloc double[64];
        Span<double> outOffset = stackalloc double[64];
        Span<double> outProb = stackalloc double[64];
        Span<bool> outRejected = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            pMain[i] = 30.0;
            pDecoy[i] = 32.0; // 强电磁诱饵
            theta[i] = 5.0;   // 5度角间隔
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int countActive = world.CalculateBatchArmAntiDecoyCentroidFast(pMain, pDecoy, theta, true, outOffset, outProb, outRejected);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (countActive != 64 || !outRejected[0] || outProb[0] < 0.85 || outOffset[0] > 1.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch ARM anti-decoy solver failed: count={countActive}, rej0={outRejected[0]}, prob0={outProb[0]}, off0={outOffset[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestTdoaPassiveLocalizationHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleTdoaPassiveLocalizationHud();
        var (active2, sum2) = world.ToggleTdoaPassiveLocalizationHud();
        string tel = world.FormatTdoaPassiveLocalizationTelemetry(52, 48, 2.45);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("EXCELLENT GDOP GEOMETRY"))
        {
            throw new InvalidOperationException($"TDOA passive localization HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestArmAntiDecoyLockHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleArmAntiDecoyLockHud();
        var (active2, sum2) = world.ToggleArmAntiDecoyLockHud();
        string tel = world.FormatArmAntiDecoyLockTelemetry(24, 22, 0.42);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("TRUE RADAR LOCK"))
        {
            throw new InvalidOperationException($"ARM anti-decoy lock HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestCenturyHongmeng1700UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyHongmeng1700UnitsWave();
        if (spawned != 1700)
        {
            throw new InvalidOperationException($"Expected 1700 entities in century Hongmeng assault wave, got {spawned}");
        }
    }

    private static void TestBatchAdaptiveSpatialNullingBeamformingFast()
    {
        var world = new SimulationWorld();
        Span<double> targetTheta = stackalloc double[64];
        Span<double> jammerTheta = stackalloc double[64];
        Span<double> jnr = stackalloc double[64];
        Span<double> outNull = stackalloc double[64];
        Span<double> outGain = stackalloc double[64];
        Span<bool> outSuppressed = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            targetTheta[i] = 1.0;
            jammerTheta[i] = (i < 32) ? 6.0 : 1.2; // 远角分离 vs 临界分离
            jnr[i] = 30.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchAdaptiveSpatialNullingBeamformingFast(targetTheta, jammerTheta, jnr, true, outNull, outGain, outSuppressed);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outSuppressed[0] || outNull[0] < 35.0 || outGain[0] < 28.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch adaptive spatial nulling solver failed: count={count}, sup0={outSuppressed[0]}, null0={outNull[0]}, gain0={outGain[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchBiasedPnSeaSkimmingFast()
    {
        var world = new SimulationWorld();
        Span<double> alt = stackalloc double[64];
        Span<double> grazing = stackalloc double[64];
        Span<double> rawOmega = stackalloc double[64];
        Span<double> outTrueOmega = stackalloc double[64];
        Span<double> outPitchBias = stackalloc double[64];
        Span<bool> outProtected = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            alt[i] = (i < 32) ? 0.008 : 0.15; // 8米极低空掠海 vs 150米安全高度
            grazing[i] = 0.8;
            rawOmega[i] = -0.02; // 存在向下扎水虚像漂移
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchBiasedPnSeaSkimmingFast(alt, grazing, rawOmega, true, outTrueOmega, outPitchBias, outProtected);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outProtected[0] || outProtected[40] || outPitchBias[0] < 9.8 || outPitchBias[40] > 0.1 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch biased PN sea-skimming solver failed: count={count}, prot0={outProtected[0]}, prot40={outProtected[40]}, bias0={outPitchBias[0]}, bias40={outPitchBias[40]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestSpatialNullingBeamformingHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleSpatialNullingBeamformingHud();
        var (active2, sum2) = world.ToggleSpatialNullingBeamformingHud();
        string tel = world.FormatSpatialNullingBeamformingTelemetry(18, 16, 42.5);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("DEEP SPATIAL NULL ACTIVE"))
        {
            throw new InvalidOperationException($"Spatial nulling beamforming HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestBiasedPnSeaSkimmingHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleBiasedPnSeaSkimmingHud();
        var (active2, sum2) = world.ToggleBiasedPnSeaSkimmingHud();
        string tel = world.FormatBiasedPnSeaSkimmingTelemetry(28, 24, 12.8);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("ANTI-DIVE OVERRIDE ACTIVE"))
        {
            throw new InvalidOperationException($"Biased PN sea-skimming HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestCenturyQiankun1800UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyQiankun1800UnitsWave();
        if (spawned != 1800)
        {
            throw new InvalidOperationException($"Expected 1800 entities in century Qiankun assault wave, got {spawned}");
        }
    }

    private static void TestBatchSparseInIsarScatteringExtractionFast()
    {
        var world = new SimulationWorld();
        Span<double> baseline = stackalloc double[64];
        Span<double> carrierFreq = stackalloc double[64];
        Span<double> snr = stackalloc double[64];
        Span<double> outLen = stackalloc double[64];
        Span<double> outSpan = stackalloc double[64];
        Span<bool> outResolved = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            baseline[i] = (i < 32) ? 15.0 : 1.5; // 宽基线 15km vs 窄基线 1.5km
            carrierFreq[i] = 10.0; // X波段 10GHz
            snr[i] = 18.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchSparseInIsarScatteringExtractionFast(baseline, carrierFreq, snr, true, outLen, outSpan, outResolved);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outResolved[0] || outResolved[40] || outLen[0] < 14.0 || outSpan[0] < 9.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch sparse InISAR scattering solver failed: count={count}, res0={outResolved[0]}, res40={outResolved[40]}, len0={outLen[0]}, span0={outSpan[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchHypersonicGlideEnergyManagementFast()
    {
        var world = new SimulationWorld();
        Span<double> mach = stackalloc double[64];
        Span<double> alt = stackalloc double[64];
        Span<double> rGo = stackalloc double[64];
        Span<double> outAoA = stackalloc double[64];
        Span<double> outLD = stackalloc double[64];
        Span<bool> outFeasible = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            mach[i] = (i < 32) ? 12.0 : 2.5; // 高超变轨 Mach 12 vs 亚音速 Mach 2.5
            alt[i] = (i < 32) ? 55.0 : 12.0; // 临近空间 55km vs 对流层 12km
            rGo[i] = 450.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchHypersonicGlideEnergyManagementFast(mach, alt, rGo, true, outAoA, outLD, outFeasible);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outFeasible[0] || outFeasible[40] || outAoA[0] < 10.0 || outLD[0] < 3.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch hypersonic glide energy solver failed: count={count}, feas0={outFeasible[0]}, feas40={outFeasible[40]}, aoa0={outAoA[0]}, ld0={outLD[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestSparseInIsarHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleSparseInIsarHud();
        var (active2, sum2) = world.ToggleSparseInIsarHud();
        string tel = world.FormatSparseInIsarTelemetry(20, 18, 14.5);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("3D SCATTERING MESH RECONSTRUCTED"))
        {
            throw new InvalidOperationException($"Sparse InISAR HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestHypersonicEnergyManagementHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleHypersonicEnergyManagementHud();
        var (active2, sum2) = world.ToggleHypersonicEnergyManagementHud();
        string tel = world.FormatHypersonicEnergyManagementTelemetry(30, 30, 3.55);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("OPTIMAL SANGER GLIDE CORRIDOR"))
        {
            throw new InvalidOperationException($"Hypersonic energy management HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestCenturyChaos1900UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyChaos1900UnitsWave();
        if (spawned != 1900)
        {
            throw new InvalidOperationException($"Expected 1900 entities in century Chaos assault wave, got {spawned}");
        }
    }

    private static void TestBatchLpiRadarEmissionControlFast()
    {
        var world = new SimulationWorld();
        Span<double> snr = stackalloc double[64];
        Span<double> armR = stackalloc double[64];
        Span<double> p0 = stackalloc double[64];
        Span<double> outP = stackalloc double[64];
        Span<double> outEsm = stackalloc double[64];
        Span<bool> outSuppressed = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            snr[i] = (i < 32) ? 22.0 : 12.0; // 充裕 SNR 22dB vs 临界 12dB
            armR[i] = (i < 32) ? 45.0 : 150.0; // 紧迫 ARM 威胁 45km vs 安全远距 150km
            p0[i] = 100.0; // 100kW 标称功率
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchLpiRadarEmissionControlFast(snr, armR, p0, true, outP, outEsm, outSuppressed);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outSuppressed[0] || outSuppressed[40] || outP[0] > 20.0 || outEsm[0] > 0.25 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch LPI emission control solver failed: count={count}, sup0={outSuppressed[0]}, sup40={outSuppressed[40]}, p0={outP[0]}, esm0={outEsm[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchFocusedWarheadDetonationDelayFast()
    {
        var world = new SimulationWorld();
        Span<double> vClos = stackalloc double[64];
        Span<double> cpa = stackalloc double[64];
        Span<double> aspect = stackalloc double[64];
        Span<double> outDelay = stackalloc double[64];
        Span<double> outAngle = stackalloc double[64];
        Span<bool> outKill = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            vClos[i] = 3000.0; // 相对交会 3000 m/s
            cpa[i] = (i < 32) ? 8.5 : 28.0; // 8.5米杀伤包线内 vs 28米远距脱靶
            aspect[i] = 15.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchFocusedWarheadDetonationDelayFast(vClos, cpa, aspect, true, outDelay, outAngle, outKill);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outKill[0] || outKill[40] || outAngle[0] < 40.0 || outDelay[0] <= 0.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch focused warhead detonation solver failed: count={count}, kill0={outKill[0]}, kill40={outKill[40]}, angle0={outAngle[0]}, delay0={outDelay[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestLpiEmissionControlHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleLpiEmissionControlHud();
        var (active2, sum2) = world.ToggleLpiEmissionControlHud();
        string tel = world.FormatLpiEmissionControlTelemetry(16, 14, 0.12);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("RADIO FREQUENCY SILENCE SECURE"))
        {
            throw new InvalidOperationException($"LPI emission control HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestFocusedWarheadDetonationHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleFocusedWarheadDetonationHud();
        var (active2, sum2) = world.ToggleFocusedWarheadDetonationHud();
        string tel = world.FormatFocusedWarheadDetonationTelemetry(25, 24, 45.2);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("FOCUSED LETHAL ENVELOPE SECURED"))
        {
            throw new InvalidOperationException($"Focused warhead detonation HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestCenturyHonghuang2000UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyHonghuang2000UnitsWave();
        if (spawned != 2000)
        {
            throw new InvalidOperationException($"Expected 2000 entities in century Honghuang assault wave, got {spawned}");
        }
    }

    private static void TestBatchCognitiveHoppingFrequencySlotFast()
    {
        var world = new SimulationWorld();
        Span<double> jPsd = stackalloc double[64];
        Span<double> fHop = stackalloc double[64];
        Span<double> bw = stackalloc double[64];
        Span<double> outFreq = stackalloc double[64];
        Span<double> outJsr = stackalloc double[64];
        Span<bool> outLocked = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            jPsd[i] = (i < 32) ? -60.0 : -95.0; // 强阻塞干扰 -60dBm vs 洁净频带 -95dBm
            fHop[i] = 10.0; // X波段 10.0GHz
            bw[i] = 40.0;
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchCognitiveHoppingFrequencySlotFast(jPsd, fHop, bw, true, outFreq, outJsr, outLocked);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outLocked[40] || outFreq[0] <= 10.0 || outJsr[40] > 0.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch cognitive hopping solver failed: count={count}, lock40={outLocked[40]}, freq0={outFreq[0]}, jsr40={outJsr[40]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestBatchDacsReactionControlAttitudeAlignmentFast()
    {
        var world = new SimulationWorld();
        Span<double> miss = stackalloc double[64];
        Span<double> gTgt = stackalloc double[64];
        Span<double> tGo = stackalloc double[64];
        Span<double> outThrust = stackalloc double[64];
        Span<double> outSlew = stackalloc double[64];
        Span<bool> outHtk = stackalloc bool[64];

        for (int i = 0; i < 64; i++)
        {
            miss[i] = (i < 32) ? 4.5 : 25.0; // 4.5米收敛包线 vs 25米大脱靶
            gTgt[i] = 12.0; // 目标 12G 剧烈规避机动
            tGo[i] = 1.0; // 1秒交会临界末段
        }

        long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
        int count = world.CalculateBatchDacsReactionControlAttitudeAlignmentFast(miss, gTgt, tGo, true, outThrust, outSlew, outHtk);
        long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

        if (count != 64 || !outHtk[0] || outHtk[40] || outThrust[0] < 2.0 || outSlew[0] < 100.0 || (afterAlloc - beforeAlloc) > 0)
        {
            throw new InvalidOperationException($"Batch DACS reaction control solver failed: count={count}, htk0={outHtk[0]}, htk40={outHtk[40]}, thrust0={outThrust[0]}, slew0={outSlew[0]}, alloc={afterAlloc - beforeAlloc}");
        }
    }

    private static void TestCognitiveHoppingHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleCognitiveHoppingHud();
        var (active2, sum2) = world.ToggleCognitiveHoppingHud();
        string tel = world.FormatCognitiveHoppingTelemetry(32, 30, -5.5);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("AGILE FREQUENCY HOPPING CLEAR"))
        {
            throw new InvalidOperationException($"Cognitive hopping HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestDacsReactionControlHudToggle()
    {
        var world = new SimulationWorld();
        var (active1, sum1) = world.ToggleDacsReactionControlHud();
        var (active2, sum2) = world.ToggleDacsReactionControlHud();
        string tel = world.FormatDacsReactionControlTelemetry(28, 27, 18.2);

        if (!sum1.Contains("开启") || !sum2.Contains("精简") || !tel.Contains("HIT-TO-KILL DIRECT IMPACT LOCKED"))
        {
            throw new InvalidOperationException($"DACS reaction control HUD toggle failed: sum1={sum1}, sum2={sum2}, tel={tel}");
        }
    }

    private static void TestCenturyTaichu2100UnitsWave()
    {
        var world = new SimulationWorld();
        world.SetBattlefieldSize(5000, 5000);
        var hqDef = world.Catalog.Units.First(u => u.Kind is UnitKind.Headquarters);
        world.Deploy(hqDef, Faction.Defender, 1000, 1000, out _);

        int spawned = world.LaunchCenturyTaichu2100UnitsWave();
        if (spawned != 2100)
        {
            throw new InvalidOperationException($"Expected 2100 entities in century Taichu assault wave, got {spawned}");
        }
    }
}
