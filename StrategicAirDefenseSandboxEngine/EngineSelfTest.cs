using System.Text.Json;
using System.Diagnostics;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// Engine-side deterministic smoke tests. Run the exported program with --self-test.
/// These exercise the simulation rules without opening the graphical window.
/// </summary>
public static class EngineSelfTest
{
    public static int Run()
    {
        try
        {
            Assert(DataCatalog.Units.Count >= 95, "扩充后的目录应包含机场、反导、轰炸机、预警机及新增近程防空/雷达/航空单位。");
            Assert(DataCatalog.BallisticMissiles.Count >= 10, "应提供中程与洲际弹道导弹目录。");
            Assert(DataCatalog.BattlefieldPresets.Count >= 9, "应提供小型、中型、大型、超大型、巨型及俄乌/高加索/英吉利海峡可编辑战场预设。");
            Assert(DataCatalog.BattlefieldPresets.Any(preset => preset.WidthKm >= 3000 && preset.HeightKm >= 2000), "应提供跨数千公里的巨型战区预设。");
            Assert(DataCatalog.TryGetUnit("airport", out _), "缺少军用机场。");
            Assert(DataCatalog.TryGetUnit("su7bkl", out _), "缺少用户指定的 Su-7BKL 战斗轰炸机。");
            Assert(DataCatalog.TryGetUnit("b52h", out _), "缺少战略轰炸机 B-52H。");
            Assert(DataCatalog.TryGetUnit("e3_sentry", out _), "缺少 E-3 预警机。");
            Assert(DataCatalog.TryGetUnit("gmd_fire_control", out _), "缺少 GMD 反导单位。");
            Assert(DataCatalog.TryGetUnit("f35a", out _), "缺少 F-35A。");
            Assert(DataCatalog.TryGetUnit("ea18g", out _), "缺少 EA-18G 空中电子攻击机。");
            Assert(DataCatalog.TryGetUnit("giraffe4a", out _), "缺少 Giraffe 4A 远程雷达。");
            Assert(DataCatalog.TryGetUnit("avenger_shorad", out _), "缺少 Avenger 近程防空单位。");
            Assert(DataCatalog.TryGetUnit("centurion_cram", out _), "缺少 Centurion C-RAM 防空炮单位。");
            Assert(DataCatalog.TryGetUnit("s500_prometey", out _), "缺少新增的远程反导单位 S-500。" );
            Assert(DataCatalog.TryGetUnit("f15ex", out _), "缺少新增的 F-15EX。" );
            Assert(DataCatalog.TryGetUnit("e2d", out _), "缺少新增的 E-2D 预警机。" );
            Assert(DataCatalog.GetDeployableUnits(UnitKind.Destroyer).Count >= 3, "缺少可部署的驱逐舰型号。" );
            Assert(DataCatalog.GetDeployableUnits(UnitKind.Cruiser).Count >= 3, "缺少可部署的巡洋舰型号。" );
            Assert(DataCatalog.GetDeployableUnits(UnitKind.AircraftCarrier).Count >= 3, "缺少可部署的航空母舰型号。" );
            Assert(DataCatalog.GetDeployableUnits(UnitKind.Submarine).Count >= 3, "缺少可部署的潜艇型号。" );
            Assert(DataCatalog.TryGetWeapon("harpoon_blk2", out _), "缺少反舰导弹 Harpoon。" );
            Assert(DataCatalog.TryGetWeapon("mk48_mod7", out _), "缺少 Mk 48 鱼雷。" );
            Assert(!DataCatalog.TryGetUnit("df21_tel", out _), "弹道导弹不应再以 TEL 单位部署。");
            Assert(NatoSymbology.IsValidSidc(NatoSymbology.ForDefinition(DataCatalog.GetUnit("airport")).Sidc), "机场应有有效的 APP-6D/MIL-STD-2525D SIDC。");
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("b52h")).Graphic == NatoGraphicKind.FixedWingBomber, "战略轰炸机应有轰炸机图形分类。");
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("su7bkl")).Graphic == NatoGraphicKind.FixedWingFighterBomber, "Su-7BKL 应使用战斗轰炸机图形分类，而非默认战斗机图形。");
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("tu22m3")).Graphic == NatoGraphicKind.FixedWingBomber, "Tu-22M3 应使用轰炸机图形分类，而非默认战斗机图形。");
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("e3_sentry")).Graphic == NatoGraphicKind.FixedWingAew, "预警机应有预警机图形分类。");
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("e2d")).Graphic == NatoGraphicKind.FixedWingAew, "E-2D 应使用预警机图形分类，而非默认战斗机图形。");
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("ea18g")).Graphic == NatoGraphicKind.FixedWingElectronicWarfare, "EA-18G 应使用固定翼电子战图形分类，而非默认战斗机图形。");

            foreach (var definition in DataCatalog.Units)
            {
                Assert(NatoSymbology.HasCompleteUnitMapping(definition), $"{definition.Name} 不得使用未知军标框架或通用图形。");
            }

            ValidateDeployableUnitFilters();
            ValidateCatalogLoadouts();

            RunCase(nameof(TestDirectBallisticDeployment), TestDirectBallisticDeployment);
            RunCase(nameof(TestAutomaticBallisticAllocation), TestAutomaticBallisticAllocation);
            RunCase(nameof(TestProtectedAssetInterceptPriorityAndPointDefenseGuns), TestProtectedAssetInterceptPriorityAndPointDefenseGuns);
            RunCase(nameof(TestAirportRearmAndCannon), TestAirportRearmAndCannon);
            RunCase(nameof(TestAirportUnlimitedLaunchSchedule), TestAirportUnlimitedLaunchSchedule);
            RunCase(nameof(TestNonCombatAircraftNavigation), TestNonCombatAircraftNavigation);
            RunCase(nameof(TestFreeBattleVictoryLifecycle), TestFreeBattleVictoryLifecycle);
            RunCase(nameof(TestStatePersistence), TestStatePersistence);
            RunCase(nameof(TestLoadoutValidationAndMapResize), TestLoadoutValidationAndMapResize);
            RunCase(nameof(TestAirborneElectronicWarfare), TestAirborneElectronicWarfare);
            RunCase(nameof(TestRadarBandsAltitudeAndRecognition), TestRadarBandsAltitudeAndRecognition);
            RunCase(nameof(TestParallelSensorPipeline), TestParallelSensorPipeline);
            RunCase(nameof(TestSensorScanFairness), TestSensorScanFairness);
            RunCase(nameof(TestLargeForceAutomaticEngagement), TestLargeForceAutomaticEngagement);
            RunCase(nameof(TestRadarPpiScanPresentation), TestRadarPpiScanPresentation);
            RunCase(nameof(TestRadarRayBundleReflectionAndMasking), TestRadarRayBundleReflectionAndMasking);
            RunCase(nameof(TestRwrFrequencyCoverageRecognitionAndReaction), TestRwrFrequencyCoverageRecognitionAndReaction);
            RunCase(nameof(TestOfflineTerrainProfiles), TestOfflineTerrainProfiles);
            RunCase(nameof(TestTerrainWeatherAndPresetPersistence), TestTerrainWeatherAndPresetPersistence);
            RunCase(nameof(TestProfileTerrainMaskingWithoutEditableZones), TestProfileTerrainMaskingWithoutEditableZones);
            RunCase(nameof(TestAircraftForwardRadarAndTrackRefresh), TestAircraftForwardRadarAndTrackRefresh);
            RunCase(nameof(TestGuidanceStagesDynamicSpeedAndAltitudeStrategy), TestGuidanceStagesDynamicSpeedAndAltitudeStrategy);
            RunCase(nameof(TestDetectedInFlightWeaponsAndGroundInterception), TestDetectedInFlightWeaponsAndGroundInterception);
            RunCase(nameof(TestMaritimeDeploymentSonarAndCombat), TestMaritimeDeploymentSonarAndCombat);

            const string passed = "SELF-TEST PASSED: Unity simulation core, type-filtered deployment catalogue, expanded catalogue, direct ballistic deployment, 1–2 interceptor allocation, protected-asset intercept priority, point-defense gun engagement, airport rearm, cannon engagement, unlimited airport launch schedules, BMD, free-battle victory lifecycle, loadout validation, resize safety, airborne EW, radar bands/altitude/recognition, parallel large-force auto-engagement, PPI scan geometry, five-ray terrain/reflection sampling, RWR frequency/coverage/recognition, offline SRTM/Terrarium terrain profiles, terrain/weather hit and sensor effects, DEM-only terrain masking without manual zones, editable small/medium/large/giant plus Russia-Ukraine/Caucasus/English-Channel presets, aircraft forward radar sectors, scan-delayed tracks/state persistence, Fox-1/Fox-3 guidance stages, dynamic propulsion speed, aircraft altitude strategy, detected in-flight weapons and ground-only tactical interception, maritime models/hull numbers/water deployment/sonar/anti-ship and anti-submarine combat.";
            Console.WriteLine(passed);
            return 0;
        }
        catch (Exception exception)
        {
            var failed = "SELF-TEST FAILED: " + exception.Message;
            Console.Error.WriteLine(failed);
            return 1;
        }
    }

    private static void ValidateDeployableUnitFilters()
    {
        var allDeployable = DataCatalog.GetDeployableUnits();
        Assert(allDeployable.Count > 0, "可部署单位目录不应为空。");
        Assert(allDeployable.All(definition => definition.Kind != UnitKind.MrbmLauncher), "直接部署弹道导弹不应出现在单位筛选目录中。");

        var aircraft = DataCatalog.GetDeployableUnits(UnitKind.Aircraft);
        Assert(aircraft.Count > 0 && aircraft.All(definition => definition.Kind == UnitKind.Aircraft), "固定翼筛选应只返回固定翼飞机。");

        var radars = DataCatalog.GetDeployableUnits(UnitKind.Radar);
        Assert(radars.Count > 0 && radars.All(definition => definition.Kind == UnitKind.Radar), "雷达筛选应只返回预警雷达。");
    }

    private static void TestDirectBallisticDeployment()
    {
        var world = new SimulationWorld(seed: 101) { Mode = GameMode.FreeBattle };
        var headquarters = MustDeploy(world, "hq", Faction.Defender, 80, 350);
        Assert(world.QueueBallisticLaunch(DataCatalog.GetWeapon("minuteman3"), Faction.Attacker, 900, 350, headquarters, out var queueReason), queueReason);
        Assert(world.QueuedBallisticLaunches.Count == 1 && world.Projectiles.Count == 0, "预置弹道导弹应在开始前只保留部署命令。");
        Assert(world.StartFreeBattle(out var startReason), startReason);
        Assert(world.QueuedBallisticLaunches.Count == 0, "开战后预置导弹应转为在途导弹。");
        Assert(world.Projectiles.Single().Weapon.Id == "minuteman3" && world.Projectiles.Single().SourceUnitId == 0, "直接部署的洲际导弹不应依赖发射车单位。");
    }

    private static void TestAutomaticBallisticAllocation()
    {
        var world = new SimulationWorld(seed: 102) { Mode = GameMode.Sandbox, IsPaused = false };
        var headquarters = MustDeploy(world, "hq", Faction.Defender, 80, 350);
        var aegis = MustDeploy(world, "aegis_ashore", Faction.Defender, 120, 350);
        Assert(world.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 760, 330, headquarters, out var firstReason), firstReason);
        Assert(world.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 760, 370, headquarters, out var secondReason), secondReason);
        world.Update(45);

        var interceptors = world.Projectiles
            .Where(projectile => projectile.SourceUnitId == aegis.Id && projectile.TargetProjectileId.HasValue)
            .ToArray();
        Assert(interceptors.Select(projectile => projectile.TargetProjectileId!.Value).Distinct().Count() == 2, "自动反导应先覆盖两枚来袭弹，而非集中于一枚。");
        Assert(interceptors.GroupBy(projectile => projectile.TargetProjectileId!.Value).All(group => group.Count() <= 2), "自动反导对每个来袭目标只能预约 1–2 枚拦截弹。");
    }

    private static void TestProtectedAssetInterceptPriorityAndPointDefenseGuns()
    {
        var priorityWorld = new SimulationWorld(seed: 1021) { Mode = GameMode.Sandbox, IsPaused = false };
        var headquarters = MustDeploy(priorityWorld, "hq", Faction.Defender, 100, 350);
        var aegis = MustDeploy(priorityWorld, "aegis_ashore", Faction.Defender, 120, 350);
        var otherAsset = MustDeploy(priorityWorld, "airport", Faction.Defender, 145, 350);
        // 仅一条普通交战通道：保护自身/大本营的威胁仍应被优先分配，不能被低优先级目标占满。
        aegis.AutoEngagementChannels = 1;
        aegis.AutoMissilesPerTarget = 1;
        Assert(priorityWorld.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 600, 350, aegis, out var selfReason), selfReason);
        Assert(priorityWorld.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 600, 354, headquarters, out var hqReason), hqReason);
        Assert(priorityWorld.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 600, 346, otherAsset, out var otherReason), otherReason);

        // 弹道导弹先爬升至预警雷达的可见高度；自动火控只能使用完成扫描后的航迹，
        // 不能从刚离架、贴地的真实坐标直接开火。
        priorityWorld.Update(45);
        var incomingByTarget = priorityWorld.Projectiles
            .Where(projectile => projectile.Faction == Faction.Attacker && projectile.Weapon.Role == WeaponRole.Ballistic)
            .ToDictionary(projectile => projectile.TargetUnitId!.Value);
        var engagements = priorityWorld.Projectiles
            .Where(projectile => projectile.SourceUnitId == aegis.Id && projectile.TargetProjectileId.HasValue)
            .OrderBy(projectile => projectile.Id)
            .ToArray();
        Assert(engagements.Length >= 2,
            $"反导系统应在已发现的来袭弹道导弹上建立至少两次拦截；实际 {engagements.Length} 次。" );
        Assert(engagements[0].TargetProjectileId == incomingByTarget[aegis.Id].Id,
            "自动拦截必须首先处理直指防空单元自身的来袭弹道导弹。");
        // SM-3 的 13 秒冷却后，大本营来袭导弹应先于其它资产/敌方飞机获得下一次发射。
        Assert(engagements[1].TargetProjectileId == incomingByTarget[headquarters.Id].Id,
            "自身威胁处理后，前往大本营的敌方武器必须优先于其它己方资产和敌方飞机。");

        var gunWorld = new SimulationWorld(seed: 1022) { Mode = GameMode.Sandbox, IsPaused = false };
        var pantsir = MustDeploy(gunWorld, "pantsir_s1", Faction.Defender, 100, 350);
        var hostileAircraft = MustDeploy(gunWorld, "f16c", Faction.Attacker, 103, 350);
        hostileAircraft.AutoControl = false;
        hostileAircraft.AltitudeKm = .3;
        gunWorld.RefreshSensorTracksNow();
        var gunContactsBefore = gunWorld.GetRadarContacts(pantsir)
            .Where(contact => contact.UnitId.HasValue)
            .Select(contact => contact.UnitId!.Value)
            .ToArray();
        var gunAmmoBefore = pantsir.Loadout.Single(mounted => mounted.Definition.Role == WeaponRole.Gun).RemainingCount;
        var gunEvents = new List<string>();
        gunWorld.LogAdded += gunEvents.Add;
        gunWorld.Update(.25);
        var automaticGunFired = pantsir.Loadout.Single(mounted => mounted.Definition.Role == WeaponRole.Gun).RemainingCount == gunAmmoBefore - 1
            && gunEvents.Any(entry => entry.Contains("使用 Pantsir 2A38M 30mm 机炮", StringComparison.Ordinal));
        Assert(automaticGunFired,
            $"弹炮合一防空设施在机炮射程内必须能自动使用机炮攻击敌机（开火前航迹 {string.Join(',', gunContactsBefore)}，"
            + $"机炮余量 {pantsir.Loadout.Single(mounted => mounted.Definition.Role == WeaponRole.Gun).RemainingCount}，"
            + $"导弹余量 {pantsir.Loadout.Single(mounted => mounted.Definition.Role == WeaponRole.SurfaceToAir).RemainingCount}，"
            + $"冷却 {pantsir.CooldownSeconds:0.00}，事件 {string.Join(" | ", gunEvents)}）。");
    }

    private static void TestAirportRearmAndCannon()
    {
        var world = new SimulationWorld(seed: 103) { Mode = GameMode.Sandbox, IsPaused = false };
        var airport = MustDeploy(world, "airport", Faction.Defender, 100, 350);
        var fighter = MustDeploy(world, "f16c", Faction.Defender, 100, 350);
        var hostileGround = MustDeploy(world, "airport", Faction.Attacker, 102, 350);
        Assert(fighter.HomeAirportId == airport.Id, "飞机部署时应绑定最近的己方机场。");

        world.SetLoadout(fighter, [new LoadoutEntry("m61a1", 2)]);
        fighter.AltitudeKm = .1;
        Assert(world.CommandFire(fighter, hostileGround, out var gunReason), gunReason);
        Assert(world.Projectiles.Any(projectile => projectile.SourceUnitId == fighter.Id && projectile.Weapon.Role == WeaponRole.Gun), "飞机机炮应能作为可发射武器参与攻击。");

        fighter.ManualTargetId = null;
        fighter.Loadout.Single().RemainingCount = 0;
        world.Update(.5);
        Assert(fighter.AirMission == AirMissionState.Rearming, "飞机弹药耗尽后应立即抵达同址机场并开始补给。");
        world.Update(901);
        Assert(fighter.AirMission == AirMissionState.Combat
            && fighter.Loadout.All(mounted => mounted.RemainingCount == mounted.InitialCount)
            && Math.Abs(fighter.AltitudeKm - fighter.Definition.DefaultAltitudeKm) < .001,
            "机场补给应在 15 分钟模拟时间后恢复飞机弹药、默认任务高度与任务状态。");

        fighter.HitPoints = 1;
        fighter.AirMission = AirMissionState.ReturningForRepair;
        fighter.ServiceCompleteSimulationSeconds = null;
        world.Update(.5);
        Assert(fighter.AirMission == AirMissionState.Repairing && fighter.ServiceCompleteSimulationSeconds.HasValue, "受损飞机抵达机场后应进入维修状态，而不是继续交战。");
        world.Update(901);
        Assert(fighter.AirMission == AirMissionState.Combat
            && fighter.HitPoints == fighter.MaxHitPoints
            && Math.Abs(fighter.AltitudeKm - fighter.Definition.DefaultAltitudeKm) < .001,
            "机场维修应在 15 分钟模拟时间后恢复飞机生命值、默认任务高度与任务状态。");

        var spaag = MustDeploy(world, "gepard", Faction.Defender, 120, 350);
        var hostileAircraft = MustDeploy(world, "mig21bis", Faction.Attacker, 122, 350);
        hostileAircraft.AltitudeKm = .3;
        Assert(world.CommandFire(spaag, hostileAircraft, out var spaagReason), spaagReason);
        Assert(world.Projectiles.Any(projectile => projectile.SourceUnitId == spaag.Id && projectile.Weapon.Role == WeaponRole.Gun), "自行防空炮的机炮应能参与手动攻击。");

        var groundResupplyWorld = new SimulationWorld(seed: 1033) { Mode = GameMode.Sandbox, IsPaused = false };
        var groundSystem = MustDeploy(groundResupplyWorld, "patriot_pac3", Faction.Defender, 120, 350);
        foreach (var mounted in groundSystem.Loadout)
            mounted.RemainingCount = 0;
        groundResupplyWorld.Update(.25);
        Assert(groundSystem.EmptySinceSimulationSeconds.HasValue, "地面系统弹药耗尽后应开始 10 分钟补给计时。");
        groundResupplyWorld.Update(SimulationWorld.GroundResupplyDurationSeconds - 1);
        Assert(groundSystem.Loadout.All(mounted => mounted.RemainingCount == 0), "地面系统不应在 10 分钟补给时间到达前提前补弹。");
        groundResupplyWorld.Update(2);
        Assert(groundSystem.Loadout.All(mounted => mounted.RemainingCount == mounted.InitialCount)
            && !groundSystem.EmptySinceSimulationSeconds.HasValue,
            "地面系统应在 10 分钟模拟时间后补满全部弹药并清除补给计时。");
    }

    private static void TestAirportUnlimitedLaunchSchedule()
    {
        var world = new SimulationWorld(seed: 10301) { Mode = GameMode.Sandbox, IsPaused = false };
        var airport = MustDeploy(world, "airport", Faction.Defender, 100, 350);
        Assert(world.AddAirportLaunchOrder(airport, DataCatalog.GetUnit("f16c"), 5, out var schedule, out var scheduleReason), scheduleReason);
        Assert(schedule is not null && world.AirportLaunchOrders.Count == 1, "机场应保存无限制起飞计划。" );
        world.Update(15.25);
        var launched = world.Units.Where(unit => unit.IsAlive && unit.Definition.Id == "f16c" && unit.HomeAirportId == airport.Id).ToArray();
        Assert(launched.Length == 3, "机场无限制计划应按模拟时间每 5 秒持续起飞一架飞机，而不是只出动一次或受库存限制。" );
        Assert(launched.All(unit => unit.AltitudeKm > 0 && unit.AirMission == AirMissionState.Combat), "按计划起飞的飞机应绑定机场、进入战斗任务并离地。" );

        var restored = new SimulationWorld(seed: 10302);
        Assert(restored.ImportState(world.ExportState(), out var importReason), importReason);
        Assert(restored.AirportLaunchOrders.Single().AircraftDefinition.Id == "f16c"
            && Math.Abs(restored.AirportLaunchOrders.Single().IntervalSeconds - 5) < .001,
            "保存/加载应恢复机场无限制起飞计划及其时间间隔。" );
    }

    private static void TestNonCombatAircraftNavigation()
    {
        var world = new SimulationWorld(seed: 1031) { Mode = GameMode.Sandbox, IsPaused = false };
        var headquarters = MustDeploy(world, "hq", Faction.Defender, 100, 350);
        var awacs = MustDeploy(world, "e3_sentry", Faction.Defender, 300, 350);
        MustDeploy(world, "airport", Faction.Attacker, 700, 350);
        var awacsStartX = awacs.X;
        world.Update(1);
        Assert(awacs.X < awacsStartX && awacs.X > headquarters.X,
            "无武器预警机应向己方节点待机，不得自动飞向敌方单位。");

        var depletedWorld = new SimulationWorld(seed: 1032) { Mode = GameMode.Sandbox, IsPaused = false };
        var friendlyHq = MustDeploy(depletedWorld, "hq", Faction.Defender, 100, 350);
        var fighter = MustDeploy(depletedWorld, "f16c", Faction.Defender, 400, 350);
        MustDeploy(depletedWorld, "airport", Faction.Attacker, 800, 350);
        foreach (var mounted in fighter.Loadout)
        {
            mounted.RemainingCount = 0;
        }
        var fighterStartX = fighter.X;
        depletedWorld.Update(1);
        Assert(fighter.AirMission == AirMissionState.Combat && fighter.X < fighterStartX && fighter.X > friendlyHq.X,
            "无机场且耗尽弹药的飞机应维持待机飞行并靠近己方节点，而非卡住或冲向敌方。");
        Assert(!depletedWorld.Projectiles.Any(projectile => projectile.SourceUnitId == fighter.Id),
            "耗尽弹药的飞机不得继续发射武器。");
    }

    private static void TestFreeBattleVictoryLifecycle()
    {
        var defenderVictory = new SimulationWorld(seed: 1033) { Mode = GameMode.FreeBattle };
        MustDeploy(defenderVictory, "hq", Faction.Defender, 100, 350);
        var attacker = MustDeploy(defenderVictory, "f16c", Faction.Attacker, 700, 350);
        Assert(defenderVictory.StartFreeBattle(out var defenderStartReason), defenderStartReason);
        attacker.IsAlive = false;
        defenderVictory.Update(.25);
        Assert(defenderVictory.Outcome?.Contains("防守方胜利", StringComparison.Ordinal) == true && defenderVictory.IsPaused,
            "全部进攻方单位耗尽后应立即判定防守方胜利并冻结仿真。");

        var attackerVictory = new SimulationWorld(seed: 1034) { Mode = GameMode.FreeBattle };
        var headquarters = MustDeploy(attackerVictory, "hq", Faction.Defender, 100, 350);
        MustDeploy(attackerVictory, "f16c", Faction.Attacker, 700, 350);
        Assert(attackerVictory.StartFreeBattle(out var attackerStartReason), attackerStartReason);
        headquarters.IsAlive = false;
        attackerVictory.Update(.25);
        Assert(attackerVictory.Outcome?.Contains("进攻方胜利", StringComparison.Ordinal) == true && attackerVictory.IsPaused,
            "防守方大本营失效后应立即判定进攻方胜利并冻结仿真。");
    }

    private static void TestStatePersistence()
    {
        var world = new SimulationWorld(seed: 104) { Mode = GameMode.Sandbox };
        Assert(world.ApplyBattlefieldPreset(DataCatalog.BattlefieldPresets.Single(preset => preset.Id == "medium_valley"), out var presetReason), presetReason);
        var headquarters = MustDeploy(world, "hq", Faction.Defender, 80, 350);
        MustDeploy(world, "airport", Faction.Defender, 100, 350);
        var aircraft = MustDeploy(world, "a10c", Faction.Defender, 100, 350);
        aircraft.AirMission = AirMissionState.ReturningForRepair;
        Assert(world.QueueBallisticLaunch(DataCatalog.GetWeapon("df41"), Faction.Attacker, 900, 350, headquarters, out var queueReason), queueReason);

        var json = JsonSerializer.Serialize(world.ExportState());
        var restoredState = JsonSerializer.Deserialize<SavedGameState>(json) ?? throw new InvalidOperationException("状态 JSON 反序列化失败。");
        var restored = new SimulationWorld(seed: 105);
        Assert(restored.ImportState(restoredState, out var importReason), importReason);
        Assert(restored.QueuedBallisticLaunches.Single().Weapon.Id == "df41", "保存/加载应恢复预置弹道导弹。");
        Assert(restored.GetUnit(aircraft.Id)?.AirMission == AirMissionState.ReturningForRepair, "保存/加载应恢复飞机返场维修状态。");
        Assert(restored.GetUnit(aircraft.Id)?.RwrBearingResolution == aircraft.RwrBearingResolution, "保存/加载应恢复 RWR 方位告警层级。");
        Assert(restored.TerrainZones.Count == world.TerrainZones.Count && restored.WeatherZones.Count == world.WeatherZones.Count, "保存/加载应恢复地形和局部天气区域。");

        // 导入失败必须发生在清空当前战场之前；重复预置导弹编号属于外部存档可能出现的
        // 损坏情形，不能让加载界面在报错后留下半个新战场。
        var corrupt = restored.ExportState();
        var duplicatedOrder = corrupt.QueuedBallisticLaunches.Single();
        corrupt.QueuedBallisticLaunches.Add(new SavedBallisticLaunchState
        {
            Id = duplicatedOrder.Id,
            WeaponId = duplicatedOrder.WeaponId,
            Faction = duplicatedOrder.Faction,
            LaunchX = duplicatedOrder.LaunchX,
            LaunchY = duplicatedOrder.LaunchY,
            TargetUnitId = duplicatedOrder.TargetUnitId
        });
        var preservedUnitCount = restored.Units.Count;
        var preservedQueuedId = restored.QueuedBallisticLaunches.Single().Id;
        Assert(!restored.ImportState(corrupt, out var corruptReason) && corruptReason.Contains("重复或无效的动态对象编号"), "重复导弹编号的损坏存档必须被拒绝。");
        Assert(restored.Units.Count == preservedUnitCount && restored.QueuedBallisticLaunches.Single().Id == preservedQueuedId, "失败的存档导入不应改写当前战场。");

        var invalidTarget = restored.ExportState();
        invalidTarget.QueuedBallisticLaunches.Single().TargetUnitId = 999_999;
        Assert(!restored.ImportState(invalidTarget, out var invalidTargetReason) && invalidTargetReason.Contains("目标引用"), "不存在的预置导弹目标必须被拒绝。");
        Assert(restored.Units.Count == preservedUnitCount && restored.QueuedBallisticLaunches.Single().Id == preservedQueuedId, "无效目标引用的失败加载不应改写当前战场。");
    }

    private static void ValidateCatalogLoadouts()
    {
        foreach (var definition in DataCatalog.Units)
        {
            foreach (var entry in definition.DefaultLoadout)
            {
                Assert(DataCatalog.TryGetWeapon(entry.WeaponId, out var weapon), $"{definition.Name} 的默认挂载缺少武器：{entry.WeaponId}。");
                Assert(definition.CompatibleWeaponIds.Contains(weapon.Id, StringComparer.OrdinalIgnoreCase), $"{definition.Name} 的默认挂载未列为兼容武器：{weapon.Name}。");
            }

            if (definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter)
            {
                var stores = definition.DefaultLoadout
                    .Where(entry => DataCatalog.GetWeapon(entry.WeaponId).Role != WeaponRole.Gun)
                    .Sum(entry => (long)entry.Count);
                Assert(stores <= definition.Hardpoints, $"{definition.Name} 的默认非机炮武器数量超过挂点数。");
            }
        }
    }

    private static void TestLoadoutValidationAndMapResize()
    {
        var world = new SimulationWorld(seed: 106) { Mode = GameMode.Sandbox, IsPaused = false };
        var headquarters = MustDeploy(world, "hq", Faction.Defender, 180, 120);
        var fighter = MustDeploy(world, "f35a", Faction.Defender, 100, 80);
        var originalLoadout = fighter.Loadout.Select(mounted => mounted.Definition.Id).ToArray();

        Assert(!world.TrySetLoadout(fighter, [new LoadoutEntry("r77", 1)], out _), "飞机不应能安装目录外的武器。");
        Assert(fighter.Loadout.Select(mounted => mounted.Definition.Id).SequenceEqual(originalLoadout), "非法挂载不能清空或改变原有挂载。");
        Assert(!world.TrySetLoadout(fighter, [new LoadoutEntry("amraam", 7)], out _), "飞机不应超过非机炮武器挂点数。");

        Assert(world.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 920, 620, headquarters, out var queueReason), queueReason);
        world.SetBattlefieldSize(200, 140);
        var queued = world.QueuedBallisticLaunches.Single();
        Assert(queued.LaunchX <= world.MapWidthKm && queued.LaunchY <= world.MapHeightKm, "缩小战场时应钳制预置导弹发射坐标。");
        world.Update(.25);
        Assert(world.Projectiles.All(projectile => projectile.X >= 0 && projectile.X <= world.MapWidthKm && projectile.Y >= 0 && projectile.Y <= world.MapHeightKm), "缩小战场后在途导弹坐标不得越界。");
    }

    private static void TestAirborneElectronicWarfare()
    {
        var world = new SimulationWorld(seed: 107) { Mode = GameMode.Sandbox };
        var radar = MustDeploy(world, "giraffe4a", Faction.Defender, 100, 350);
        var protectedAircraft = MustDeploy(world, "f16c", Faction.Attacker, 520, 350);
        protectedAircraft.HasEcm = false;
        protectedAircraft.SignatureScale = 6;
        world.RefreshSensorTracksNow();
        Assert(world.GetRadarContacts(radar).Any(contact => contact.UnitId == protectedAircraft.Id), "空中电子战覆盖前，雷达应可建立目标航迹。");

        MustDeploy(world, "ea18g", Faction.Attacker, 510, 350);
        world.RefreshSensorTracksNow();
        Assert(!world.GetRadarContacts(radar).Any(contact => contact.UnitId == protectedAircraft.Id), "EA-18G 电子攻击覆盖应降低邻近友军的雷达可探测性。");
    }

    private static void TestRadarBandsAltitudeAndRecognition()
    {
        Assert(DataCatalog.GetUnit("container").RadarBand == RadarBand.Hf, "Container 应标为 HF 短波超视距雷达。");
        Assert(DataCatalog.GetUnit("container").RadarRecognition == RadarRecognitionCapability.TrackOnly, "Container 不应拥有目标识别能力。");
        Assert(DataCatalog.GetUnit("jy27a").RadarBand == RadarBand.Vhf, "JY-27A 应标为 VHF 米波雷达。");
        Assert(DataCatalog.GetUnit("tpy4").RadarRecognition == RadarRecognitionCapability.Identify, "TPY-4 应支持足够信号质量下的精确识别。");

        var fogWorld = new SimulationWorld(seed: 108) { Mode = GameMode.FreeBattle };
        MustDeploy(fogWorld, "hq", Faction.Defender, 80, 350);
        MustDeploy(fogWorld, "container", Faction.Defender, 100, 350);
        var distantAircraft = MustDeploy(fogWorld, "f16c", Faction.Attacker, 430, 350);
        distantAircraft.HasEcm = false;
        distantAircraft.AltitudeKm = 9;
        Assert(fogWorld.StartFreeBattle(out var startReason), startReason);
        var shortwaveTrack = fogWorld.GetPlayerUnitContact(distantAircraft);
        Assert(shortwaveTrack is not null && shortwaveTrack.Detail == RadarContactDetail.Track, "无识别能力的短波雷达应只给出发现/建轨结果。");
        Assert(shortwaveTrack!.Faction is null && !shortwaveTrack.Label.Contains(distantAircraft.Definition.Name, StringComparison.Ordinal), "仅发现航迹不得泄露阵营或精确机型名称。");
        Assert(fogWorld.IsUnitVisibleToPlayer(distantAircraft), "已被建轨的未知目标仍应在自由对抗地图上可见。" );

        var vhfWorld = new SimulationWorld(seed: 109) { Mode = GameMode.Sandbox };
        var vhfRadar = MustDeploy(vhfWorld, "jy27a", Faction.Defender, 100, 350);
        var lowObservable = MustDeploy(vhfWorld, "f35a", Faction.Attacker, 340, 350);
        lowObservable.AltitudeKm = .05;
        vhfWorld.RefreshSensorTracksNow();
        Assert(!vhfWorld.GetRadarContacts(vhfRadar).Any(contact => contact.UnitId == lowObservable.Id), "米波雷达应受低空雷达地平线限制，不能越过地平线发现超低空目标。");
        lowObservable.AltitudeKm = 11;
        vhfWorld.RefreshSensorTracksNow();
        var vhfContact = vhfWorld.GetRadarContacts(vhfRadar).SingleOrDefault(contact => contact.UnitId == lowObservable.Id);
        Assert(vhfContact is not null && vhfContact.Detail == RadarContactDetail.Classified, "高空低可探测目标应能由 VHF 预警雷达建立类别航迹。");
        Assert(vhfContact!.Faction is null && !vhfContact.Label.Contains(lowObservable.Definition.Name, StringComparison.Ordinal), "类别判别不能冒充精确型号或阵营识别。");

        var precisionWorld = new SimulationWorld(seed: 110) { Mode = GameMode.Sandbox };
        var precisionRadar = MustDeploy(precisionWorld, "tpy4", Faction.Defender, 100, 350);
        var closeAircraft = MustDeploy(precisionWorld, "f16c", Faction.Attacker, 200, 350);
        closeAircraft.HasEcm = false;
        closeAircraft.AltitudeKm = 9;
        precisionWorld.RefreshSensorTracksNow();
        var precisionContact = precisionWorld.GetRadarContacts(precisionRadar).SingleOrDefault(contact => contact.UnitId == closeAircraft.Id);
        Assert(precisionContact is not null && precisionContact.IsIdentified, "近距高质量 S 波段航迹应允许精确识别。");
        Assert(precisionContact!.Faction == Faction.Attacker && precisionContact.Label.Contains(closeAircraft.Definition.Name, StringComparison.Ordinal), "精确识别航迹应显示阵营与机型。" );

        var bmdWorld = new SimulationWorld(seed: 111) { Mode = GameMode.Sandbox, IsPaused = false };
        var bmdRadar = MustDeploy(bmdWorld, "fps132", Faction.Defender, 100, 350);
        var headquarters = MustDeploy(bmdWorld, "hq", Faction.Defender, 80, 350);
        Assert(bmdWorld.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 200, 350, headquarters, out var queueReason), queueReason);
        bmdWorld.Update(8);
        bmdWorld.RefreshSensorTracksNow();
        var ballisticTrack = bmdWorld.GetRadarContacts(bmdRadar).SingleOrDefault(contact => contact.IsBallistic);
        Assert(ballisticTrack is not null && ballisticTrack.Detail == RadarContactDetail.Track, "UHF 预警雷达应先给出未知弹道航迹，而非直接泄露导弹型号。");
        Assert(!ballisticTrack!.Label.Contains("DF-21", StringComparison.OrdinalIgnoreCase), "无目标识别能力的弹道预警航迹不得显示弹种名称。");
    }

    private static void TestParallelSensorPipeline()
    {
        // 8 部雷达与 12 个目标达到并行阈值；后台只读评估后必须仍由主线程稳定合并航迹。
        var world = new SimulationWorld(seed: 112);
        Unit? firstRadar = null;
        for (var index = 0; index < 8; index++)
        {
            var radar = MustDeploy(world, "giraffe4a", Faction.Defender, 80 + index * 4, 300 + index * 3);
            firstRadar ??= radar;
        }
        Unit? firstTarget = null;
        for (var index = 0; index < 12; index++)
        {
            var target = MustDeploy(world, "f16c", Faction.Attacker, 300 + index * 5, 300 + index * 3);
            target.HasEcm = false;
            target.AltitudeKm = 9;
            firstTarget ??= target;
        }

        world.RefreshSensorTracksNow();
        Assert(world.GetRadarContacts(firstRadar!).Any(contact => contact.UnitId == firstTarget!.Id), "并行雷达评估后应稳定合并可见目标航迹。" );
        Assert(world.LastSensorScanCount >= 8 && world.LastSensorScanUsedParallel, "多雷达场景应启用只读并行传感器评估，而非在主线程串行阻塞。" );
        world.IsPaused = false;
        world.Update(.01);
        Assert(world.LastSensorScanCount == 0 && !world.LastSensorScanUsedParallel, "没有雷达到期扫描时，诊断状态必须归零而非沿用上一帧。" );
        world.RefreshSensorTracksNow();
        Assert(world.LastSensorScanUsedParallel, "清空前应先建立一份可验证的并行扫描状态。" );
        world.Clear();
        Assert(world.LastSensorScanCount == 0 && !world.LastSensorScanUsedParallel, "清空战场后不得保留旧的雷达扫描诊断状态。" );
    }

    private static void TestSensorScanFairness()
    {
        // 正常帧每批按可用核心数扩展。超过该数量时，轮转队列必须让后部署雷达在下一批
        // 得到扫描，而非因单位列表顺序永久没有航迹刷新机会。
        var world = new SimulationWorld(seed: 1101) { Mode = GameMode.Sandbox, IsPaused = false };
        var radars = new List<Unit>();
        var normalBatchSize = Math.Max(8, SimulationWorld.ParallelWorkerLimit * 2);
        for (var index = 0; index < normalBatchSize + 4; index++)
        {
            radars.Add(MustDeploy(world, "giraffe4a", Faction.Defender, 80 + index * 4, 300));
        }
        var target = MustDeploy(world, "f16c", Faction.Attacker, 260, 300);
        target.AutoControl = false;
        target.HasEcm = false;
        target.SignatureScale = 6;
        target.AltitudeKm = 9;
        // 部署本身会即时建立一次航迹；清空各传感器的扫描时间戳后，下面验证的才是
        // 正常运行中受配额限制的分批扫描行为。
        foreach (var unit in world.Units)
            unit.RadarLastScanSimulationSeconds = -1;

        world.Update(.25);
        Assert(radars.Skip(normalBatchSize).All(radar => radar.RadarLastScanSimulationSeconds < 0),
            "首个正常扫描批次应受可用核心数对应的传感器限额约束。" );
        world.Update(.25);
        Assert(radars.All(radar => radar.RadarLastScanSimulationSeconds >= 0),
            "第二个正常扫描批次必须轮转到后部署雷达，不能让其永久得不到扫描。" );
    }

    private static void TestLargeForceAutomaticEngagement()
    {
        // 这是回归负载而非基准排名：在典型中等规模兵力下，确认自动火控不会把同一目标
        // 堆满导弹，并且航迹查询/导弹目标查找不应阻塞整个仿真切片。
        var world = new SimulationWorld(seed: 121) { Mode = GameMode.Sandbox, IsPaused = false };
        for (var index = 0; index < 12; index++)
        {
            MustDeploy(world, "giraffe4a", Faction.Defender, 80 + index % 4 * 8, 270 + index / 4 * 12);
            MustDeploy(world, "patriot_pac3", Faction.Defender, 130 + index % 4 * 10, 250 + index / 4 * 18);
        }

        for (var index = 0; index < 48; index++)
        {
            // PAC-3 / GEM-T 的默认挂载均在这一扇区内；避免把“无发射”误判为性能回归。
            var attacker = MustDeploy(world, "f16c", Faction.Attacker, 180 + index % 12 * 4, 245 + index / 12 * 12);
            attacker.AutoControl = false;
            attacker.HasEcm = false;
            attacker.SignatureScale = 6;
            attacker.AltitudeKm = 9;
        }

        world.RefreshSensorTracksNow();
        var stopwatch = Stopwatch.StartNew();
        world.Update(5);
        stopwatch.Stop();

        Assert(world.ElapsedSimulationSeconds >= 4.99, "中等规模自动交战必须完整推进所有请求的模拟时间。" );
        Assert(world.LastSensorScanUsedParallel, "中等规模自动交战应持续使用并行雷达评估。" );
        Assert(world.Projectiles.Any(projectile => projectile.IsAlive && projectile.Faction == Faction.Defender), "中等规模自动交战应实际生成防空拦截弹。" );
        Assert(world.Projectiles
            .Where(projectile => projectile.IsAlive && projectile.Faction == Faction.Defender && projectile.TargetUnitId.HasValue)
            .GroupBy(projectile => projectile.TargetUnitId!.Value)
            .All(group => group.Count() <= 2), "中等规模自动交战不得把超过两枚导弹预约给同一单位目标。" );
        Assert(stopwatch.Elapsed < TimeSpan.FromSeconds(10), "中等规模自动交战查询耗时异常；请检查索引、缓存或主线程阻塞。" );
    }

    private static void TestRadarPpiScanPresentation()
    {
        var world = new SimulationWorld(seed: 111) { Mode = GameMode.Sandbox, IsPaused = false };
        var controller = MustDeploy(world, "patriot_pac3", Faction.Defender, 300, 300);
        var first = world.GetRadarScanPresentation(controller);
        Assert(first.DisplayRangeKm >= controller.DetectionKm && first.AzimuthDegrees > 0 && first.BeamWidthDegrees > 0 && first.RotationPeriodSeconds > 0, "PPI 应复用雷达的量程、搜索扇区、波束宽度和转动周期。");
        Assert(first.BeamBearingDegrees >= 0 && first.BeamBearingDegrees < 360, "PPI 初始波束方位应规范化到 0–360°。");

        world.Update(1.0);
        var later = world.GetRadarScanPresentation(controller);
        Assert(Math.Abs(first.BeamBearingDegrees - later.BeamBearingDegrees) > 1, "PPI 波束方位应随仿真时间推进。");
    }

    private static void TestRadarRayBundleReflectionAndMasking()
    {
        var clearWorld = new SimulationWorld(seed: 119) { Mode = GameMode.Sandbox };
        var clearRadar = MustDeploy(clearWorld, "tpy4", Faction.Defender, 100, 100);
        var clearTarget = MustDeploy(clearWorld, "f16c", Faction.Attacker, 180, 100);
        clearTarget.HasEcm = false;
        clearTarget.AltitudeKm = .30;
        var clearBundle = clearWorld.GetRadarRayBundlePresentation(clearRadar, clearTarget.X, clearTarget.Y, clearTarget.AltitudeKm, targetAirborne: true);
        Assert(clearBundle.TotalRays == 5 && clearBundle.DirectReturns == 3 && clearBundle.DirectReturnStrength >= .99, "开阔地应提供低/中/高三条直达束的稳定回波。");

        Assert(clearWorld.AddTerrainZone(TerrainSurface.Highland, 140, 100, 22, 1.0, 0, out var ridgeReason), ridgeReason);
        var maskedBundle = clearWorld.GetRadarRayBundlePresentation(clearRadar, clearTarget.X, clearTarget.Y, clearTarget.AltitudeKm, targetAirborne: true);
        Assert(maskedBundle.DirectReturns < clearBundle.DirectReturns && !maskedBundle.HasUsableReturn, "高地应同时遮挡少量直达束与两段反射候选路径，不能被反射穿透。");

        var waterWorld = new SimulationWorld(seed: 120) { Mode = GameMode.Sandbox };
        var waterRadar = MustDeploy(waterWorld, "tpy4", Faction.Defender, 100, 100);
        var waterTarget = MustDeploy(waterWorld, "f16c", Faction.Attacker, 180, 100);
        waterTarget.HasEcm = false;
        waterTarget.AltitudeKm = .30;
        Assert(waterWorld.AddTerrainZone(TerrainSurface.Water, 140, 100, 100, 0, 0, out var waterReason), waterReason);
        var waterBundle = waterWorld.GetRadarRayBundlePresentation(waterRadar, waterTarget.X, waterTarget.Y, waterTarget.AltitudeKm, targetAirborne: true);
        Assert(waterBundle.DirectReturns == 3 && waterBundle.ReflectedReturns >= 1 && waterBundle.ReflectedReturnStrength > .03, "水面应提供弱的近地反射候选回波，同时保留直达束。");
        Assert(waterBundle.ClutterFactor > clearBundle.ClutterFactor, "水面多径候选应同时带来额外杂波，而非免费增加探测距离。");
    }

    private static void TestTerrainWeatherAndPresetPersistence()
    {
        var presetWorld = new SimulationWorld(seed: 115) { Mode = GameMode.Sandbox };
        var medium = DataCatalog.BattlefieldPresets.Single(preset => preset.Id == "medium_valley");
        Assert(presetWorld.ApplyBattlefieldPreset(medium, out var presetReason), presetReason);
        Assert(Math.Abs(presetWorld.MapWidthKm - medium.WidthKm) < .01 && Math.Abs(presetWorld.MapHeightKm - medium.HeightKm) < .01, "中型预设应设置对应战场尺寸。");
        Assert(presetWorld.ActiveTerrainProfile?.Id == medium.TerrainProfileId, "中型预设应加载对应的离线实地高程。" );
        Assert(presetWorld.TerrainZones.Any(zone => zone.Surface == TerrainSurface.Forest), "中型预设应保留可编辑的树林区域。");
        Assert(presetWorld.WeatherZones.Any(zone => zone.Type == WeatherType.Fog) && presetWorld.WeatherZones.Any(zone => zone.Type == WeatherType.HeavyRain), "中型预设应包含局部天气。" );

        var terrainWorld = new SimulationWorld(seed: 116) { Mode = GameMode.Sandbox };
        var terrainRadar = MustDeploy(terrainWorld, "tpy4", Faction.Defender, 100, 100);
        var terrainTarget = MustDeploy(terrainWorld, "f16c", Faction.Attacker, 180, 100);
        terrainTarget.HasEcm = false;
        terrainTarget.SignatureScale = 6;
        terrainTarget.AltitudeKm = .30;
        terrainWorld.RefreshSensorTracksNow();
        Assert(terrainWorld.GetRadarContacts(terrainRadar).Any(contact => contact.UnitId == terrainTarget.Id), "无地形遮挡时，低空目标应在雷达地平线内可建轨。" );
        var clearTerrainHit = terrainWorld.EstimateHitChance(terrainRadar, DataCatalog.GetWeapon("mim104c"), terrainTarget);
        Assert(terrainWorld.AddTerrainZone(TerrainSurface.Highland, 140, 100, 22, 1.0, 0, out var ridgeReason), ridgeReason);
        Assert(!terrainWorld.GetRadarContacts(terrainRadar).Any(contact => contact.UnitId == terrainTarget.Id), "中间高地应遮挡低空目标的直视雷达航迹。" );
        Assert(terrainWorld.ClearEnvironment(out var clearEnvironmentReason), clearEnvironmentReason);
        Assert(terrainWorld.AddTerrainZone(TerrainSurface.Forest, 180, 100, 55, 0, .95, out var forestReason), forestReason);
        var forestTerrainHit = terrainWorld.EstimateHitChance(terrainRadar, DataCatalog.GetWeapon("mim104c"), terrainTarget);
        Assert(forestTerrainHit < clearTerrainHit, "树林应降低低空目标的导弹命中率。" );

        var weatherWorld = new SimulationWorld(seed: 117) { Mode = GameMode.Sandbox };
        var weatherRadar = MustDeploy(weatherWorld, "sentinel", Faction.Defender, 100, 100);
        var weatherTarget = MustDeploy(weatherWorld, "f16c", Faction.Attacker, 180, 100);
        weatherTarget.HasEcm = false;
        weatherTarget.SignatureScale = 6;
        weatherTarget.AltitudeKm = 9;
        weatherWorld.RefreshSensorTracksNow();
        Assert(weatherWorld.GetRadarContacts(weatherRadar).Any(contact => contact.UnitId == weatherTarget.Id), "晴朗条件下边缘距离目标应可被 X 波段雷达发现。" );
        var clearWeatherHit = weatherWorld.EstimateHitChance(weatherRadar, DataCatalog.GetWeapon("amraam"), weatherTarget);
        Assert(weatherWorld.AddWeatherZone(WeatherType.Storm, 140, 100, 85, 1.0, out var stormReason), stormReason);
        Assert(!weatherWorld.GetRadarContacts(weatherRadar).Any(contact => contact.UnitId == weatherTarget.Id), "局部强雷暴应压缩边缘距离处的 X 波段有效探测范围。" );
        var stormWeatherHit = weatherWorld.EstimateHitChance(weatherRadar, DataCatalog.GetWeapon("amraam"), weatherTarget);
        Assert(stormWeatherHit < clearWeatherHit, "局部天气应降低雷达制导武器的命中率。" );
    }

    private static void TestProfileTerrainMaskingWithoutEditableZones()
    {
        var profileWorld = new SimulationWorld(seed: 1171) { Mode = GameMode.Sandbox };
        var caucasus = DataCatalog.BattlefieldPresets.Single(candidate => candidate.Id == "caucasus_mountains");
        Assert(profileWorld.ApplyBattlefieldPreset(caucasus, out var presetReason), presetReason);
        // 关键回归：不依赖可编辑圆形高地区域，纯 DEM 山脊也必须参与所有雷达视线判断。
        profileWorld.TerrainZones.Clear();
        profileWorld.WeatherZones.Clear();

        var foundRidge = false;
        var sensorX = 0d;
        var sensorY = 0d;
        var targetX = 0d;
        var targetY = 0d;
        for (var row = 3; row <= 35 && !foundRidge; row++)
        for (var column = 4; column <= 36 && !foundRidge; column++)
        {
            var middleX = caucasus.WidthKm * column / 40d;
            var middleY = caucasus.HeightKm * row / 40d;
            var offset = caucasus.WidthKm / 28d;
            var left = profileWorld.GetTerrainAt(middleX - offset, middleY).ElevationKm;
            var ridge = profileWorld.GetTerrainAt(middleX, middleY).ElevationKm;
            var right = profileWorld.GetTerrainAt(middleX + offset, middleY).ElevationKm;
            if (ridge < .65 || ridge - Math.Max(left, right) < .28)
                continue;
            sensorX = middleX - offset;
            sensorY = middleY;
            targetX = middleX + offset;
            targetY = middleY;
            foundRidge = true;
        }
        Assert(foundRidge, "高加索 DEM 应能提供一个两侧低、中央高的山脊剖面用于雷达遮蔽回归测试。");

        var terrainRadar = MustDeploy(profileWorld, "tpy4", Faction.Defender, sensorX, sensorY);
        var terrainTarget = MustDeploy(profileWorld, "f16c", Faction.Attacker, targetX, targetY);
        terrainTarget.HasEcm = false;
        terrainTarget.SignatureScale = 6;
        terrainTarget.AltitudeKm = profileWorld.GetTerrainAt(targetX, targetY).ElevationKm + .06;
        var maskedBundle = profileWorld.GetRadarRayBundlePresentation(
            terrainRadar, terrainTarget.X, terrainTarget.Y, terrainTarget.AltitudeKm, targetAirborne: true);
        Assert(maskedBundle.DirectReturns < 3, "高加索 DEM 山脊应降低低空目标的直达雷达束数量。");
        profileWorld.RefreshSensorTracksNow();
        Assert(!profileWorld.GetRadarContacts(terrainRadar).Any(contact => contact.UnitId == terrainTarget.Id),
            "没有手动地形区时，DEM 山脊仍必须遮挡低空雷达航迹。");

        var flatWorld = new SimulationWorld(seed: 1172) { Mode = GameMode.Sandbox };
        flatWorld.SetBattlefieldSize(caucasus.WidthKm, caucasus.HeightKm);
        var flatRadar = MustDeploy(flatWorld, "tpy4", Faction.Defender, sensorX, sensorY);
        var flatTarget = MustDeploy(flatWorld, "f16c", Faction.Attacker, targetX, targetY);
        flatTarget.HasEcm = false;
        flatTarget.SignatureScale = 6;
        flatTarget.AltitudeKm = .06;
        var flatBundle = flatWorld.GetRadarRayBundlePresentation(
            flatRadar, flatTarget.X, flatTarget.Y, flatTarget.AltitudeKm, targetAirborne: true);
        Assert(flatBundle.DirectReturns == 3,
            "平坦对照战场应保留同一距离、同一低空目标的三条直达束，避免把 DEM 遮蔽误判成雷达量程不足。");
    }

    private static void TestOfflineTerrainProfiles()
    {
        foreach (var preset in DataCatalog.BattlefieldPresets)
        {
            TerrainProfile? profile = null;
            var loaded = !string.IsNullOrWhiteSpace(preset.TerrainProfileId)
                && TerrainProfiles.TryGet(preset.TerrainProfileId, out profile);
            Assert(loaded && profile is not null,
                "每个实地预设必须附带离线高程数据：" + preset.Name);
            var confirmedProfile = profile ?? throw new InvalidOperationException("未加载离线高程：" + preset.Name);
            var heights = new List<double>();
            var waterSamples = 0;
            for (var y = 0; y < 9; y++)
            for (var x = 0; x < 9; x++)
            {
                var sample = confirmedProfile.SampleNormalized(x / 8d, y / 8d);
                heights.Add(sample.ElevationKm);
                if (sample.WaterCoverage > .5) waterSamples++;
            }
            Assert(heights.Max() - heights.Min() > .05, "离线实地高程不得退化为平面：" + preset.Name);
            Assert(waterSamples > 0, "海岸/海峡预设应包含真实水面高程采样：" + preset.Name);
        }

        var world = new SimulationWorld(seed: 1149) { Mode = GameMode.Sandbox };
        var theaterPreset = DataCatalog.BattlefieldPresets.Single(candidate => candidate.Id == "large_theater");
        Assert(world.ApplyBattlefieldPreset(theaterPreset, out var reason), reason);
        var exported = world.ExportState();
        Assert(exported.TerrainProfileId == theaterPreset.TerrainProfileId, "保存状态应记录当前实地高程预设。" );
        var restored = new SimulationWorld(seed: 1150);
        Assert(restored.ImportState(exported, out var importReason), importReason);
        Assert(restored.ActiveTerrainProfile?.Id == theaterPreset.TerrainProfileId, "加载状态应恢复全图高程预设。" );

        var giantPreset = DataCatalog.BattlefieldPresets.Single(candidate => candidate.Id == "giant_east_asia_west_pacific");
        Assert(world.ApplyBattlefieldPreset(giantPreset, out var giantReason), giantReason);
        Assert(world.MapWidthKm >= 3000 && world.MapHeightKm >= 2000, "巨型预设应实际应用跨数千公里的地图边界。");
        Assert(world.ActiveTerrainProfile?.Id == giantPreset.TerrainProfileId, "巨型预设应加载其对应的离线实地高程。" );
    }

    private static void TestAircraftForwardRadarAndTrackRefresh()
    {
        var world = new SimulationWorld(seed: 118) { Mode = GameMode.Sandbox, IsPaused = false };
        var fighter = MustDeploy(world, "f16c", Faction.Defender, 100, 100);
        fighter.AutoControl = false;
        fighter.HeadingDegrees = 0;
        var hostile = MustDeploy(world, "mig21bis", Faction.Attacker, 40, 100);
        hostile.AutoControl = false;
        hostile.HasEcm = false;
        hostile.SignatureScale = 6;
        hostile.AltitudeKm = 9;
        // 友军地面雷达可以看见后方目标，但其共享阵营航迹绝不能伪装成 F-16 的机载
        // 雷达回波；飞机 PPI 与前向搜索规则必须保持一致。
        var networkRadar = MustDeploy(world, "fps132", Faction.Defender, 70, 100);
        networkRadar.AutoControl = false;
        world.RefreshSensorTracksNow();
        Assert(!world.GetRadarContacts(fighter).Any(contact => contact.UnitId == hostile.Id), "机载雷达不应发现前向方位角以外的后方目标。" );
        Assert(world.GetRadarContacts(networkRadar).Any(contact => contact.UnitId == hostile.Id), "友军地面雷达应能独立建立后方目标航迹。" );

        hostile.X = 180;
        world.RefreshSensorTracksNow();
        var firstTrack = world.GetRadarContacts(fighter).SingleOrDefault(contact => contact.UnitId == hostile.Id);
        Assert(firstTrack is not null, "进入前向雷达扇区后，机载雷达应建立航迹。" );
        var firstX = firstTrack!.X;
        hostile.X = 230;
        world.Update(.25);
        var staleTrack = world.GetRadarContacts(fighter).SingleOrDefault(contact => contact.UnitId == hostile.Id);
        Assert(staleTrack is not null && Math.Abs(staleTrack.X - firstX) < .01 && staleTrack.AgeSeconds > 0, "地图航迹在下一次机载雷达刷新前必须保留最后观测位置。" );
        world.Update(1.0);
        var refreshedTrack = world.GetRadarContacts(fighter).SingleOrDefault(contact => contact.UnitId == hostile.Id);
        Assert(refreshedTrack is not null && refreshedTrack.X > firstX + 30 && refreshedTrack.AgeSeconds < .35, "机载雷达重访后应更新航迹坐标与刷新年龄。" );
    }

    private static void TestGuidanceStagesDynamicSpeedAndAltitudeStrategy()
    {
        var foxOneWorld = new SimulationWorld(seed: 119) { Mode = GameMode.Sandbox, IsPaused = false };
        var foxOneSource = MustDeploy(foxOneWorld, "f14d", Faction.Defender, 100, 350);
        var foxOneTarget = MustDeploy(foxOneWorld, "mig21bis", Faction.Attacker, 160, 350);
        foxOneSource.AutoControl = false;
        foxOneTarget.AutoControl = false;
        foxOneWorld.SetLoadout(foxOneSource, [new LoadoutEntry("aim7f", 1)]);
        Assert(foxOneWorld.CommandFire(foxOneSource, foxOneTarget, out var foxOneReason), foxOneReason);
        var sparrow = foxOneWorld.Projectiles.Single();
        var launchSpeed = sparrow.CurrentSpeedKmPerSecond;
        foxOneWorld.Update(3);
        Assert(sparrow.CurrentSpeedKmPerSecond > launchSpeed && sparrow.PropulsionPhase is ProjectilePropulsionPhase.Boost or ProjectilePropulsionPhase.Sustain,
            "导弹在助推/续航段必须更新动态速度和阶段，而非保持旧的恒定速度。");
        Assert(sparrow.GuidancePhase == ProjectileGuidancePhase.ContinuousIllumination,
            "Fox-1 在发射平台持续照射时必须处于连续照射制导阶段。");
        foxOneSource.RadarLockSeconds = 0;
        foxOneSource.RadarLockTargetId = null;
        foxOneWorld.Update(.25);
        Assert(sparrow.GuidancePhase == ProjectileGuidancePhase.GuidanceLost,
            "Fox-1 失去连续照射后必须失去制导，不能继续追踪目标真值。");

        var foxThreeWorld = new SimulationWorld(seed: 120) { Mode = GameMode.Sandbox, IsPaused = false };
        var foxThreeSource = MustDeploy(foxThreeWorld, "f16c", Faction.Defender, 100, 350);
        var foxThreeTarget = MustDeploy(foxThreeWorld, "mig21bis", Faction.Attacker, 112, 350);
        foxThreeSource.AutoControl = false;
        foxThreeTarget.AutoControl = false;
        foxThreeWorld.SetLoadout(foxThreeSource, [new LoadoutEntry("amraam", 1)]);
        Assert(foxThreeWorld.CommandFire(foxThreeSource, foxThreeTarget, out var foxThreeReason), foxThreeReason);
        foxThreeSource.RadarLockSeconds = 0;
        foxThreeSource.RadarLockTargetId = null;
        foxThreeWorld.Update(.25);
        var foxThreeMissile = foxThreeWorld.Projectiles.Single();
        Assert(foxThreeMissile.GuidancePhase == ProjectileGuidancePhase.TerminalAutonomous,
            "Fox-3 进入公开游戏模型的末段捕获距离后应可自主雷达制导，不应等同于 Fox-1。");
        var restored = new SimulationWorld(seed: 1201);
        Assert(restored.ImportState(foxThreeWorld.ExportState(), out var projectileImportReason), projectileImportReason);
        var restoredMissile = restored.Projectiles.Single();
        Assert(restoredMissile.GuidancePhase == foxThreeMissile.GuidancePhase
            && restoredMissile.PropulsionPhase == foxThreeMissile.PropulsionPhase
            && Math.Abs(restoredMissile.CurrentSpeedKmPerSecond - foxThreeMissile.CurrentSpeedKmPerSecond) < .000001
            && Math.Abs(restoredMissile.LastGuidedTargetX - foxThreeMissile.LastGuidedTargetX) < .000001,
            "保存/加载必须恢复在途导弹的制导阶段、动力阶段、实时速度和最后有效制导点。");

        var altitudeWorld = new SimulationWorld(seed: 121) { Mode = GameMode.Sandbox, IsPaused = false };
        var strike = MustDeploy(altitudeWorld, "f16c", Faction.Defender, 100, 350);
        var groundTarget = MustDeploy(altitudeWorld, "airport", Faction.Attacker, 160, 350);
        strike.AutoControl = false;
        Assert(altitudeWorld.SetManualTarget(strike, groundTarget, out var altitudeReason), altitudeReason);
        var cruiseAltitude = strike.AltitudeKm;
        altitudeWorld.Update(35);
        Assert(strike.AltitudeKm < cruiseAltitude - .5 && strike.AltitudeKm > altitudeWorld.GetTerrainAt(strike.X, strike.Y).ElevationKm,
            "对地任务的飞机应按武器策略逐步选择较低任务高度，且不得低于地表。");
    }

    private static void TestDetectedInFlightWeaponsAndGroundInterception()
    {
        var world = new SimulationWorld(seed: 122) { Mode = GameMode.Sandbox, PlayerFaction = Faction.Defender, IsPaused = false };
        var defenderAirport = MustDeploy(world, "airport", Faction.Defender, 100, 350);
        var mediumSam = MustDeploy(world, "nasams", Faction.Defender, 102, 350);
        var aircraft = MustDeploy(world, "f15c", Faction.Defender, 104, 350);
        var attacker = MustDeploy(world, "f16c", Faction.Attacker, 135, 350);
        attacker.AutoControl = false;
        attacker.HeadingDegrees = 180;
        world.SetLoadout(attacker, [new LoadoutEntry("agm88", 1)]);
        world.RefreshSensorTracksNow();
        Assert(world.CommandFire(attacker, defenderAirport, out var launchReason), launchReason);
        var incoming = world.Projectiles.Single(projectile => projectile.Faction == Faction.Attacker);
        world.RefreshSensorTracksNow();
        var contact = world.GetPlayerProjectileContact(incoming);
        Assert(contact is not null && contact.ProjectileId == incoming.Id && contact.Classification.Contains("空地导弹", StringComparison.Ordinal),
            "被雷达建轨的敌方空地导弹/制导炸弹必须作为在途武器显示在地图与雷达航迹中。");
        Assert(world.GetRadarContacts(mediumSam).Any(entry => entry.ProjectileId == incoming.Id),
            "雷达控制台必须枚举已探测到的非弹道在途武器，而不仅是弹道导弹。");

        world.Update(.25);
        Assert(world.Projectiles.Any(projectile => projectile.SourceUnitId == mediumSam.Id && projectile.TargetProjectileId == incoming.Id),
            "自动中程防空应对已探测到的敌方导弹/制导炸弹发射拦截弹。");
        Assert(!world.Projectiles.Any(projectile => projectile.SourceUnitId == aircraft.Id && projectile.TargetProjectileId.HasValue),
            "飞机不得自动尝试拦截敌方在途导弹或制导炸弹。");

        var gunWorld = new SimulationWorld(seed: 123) { Mode = GameMode.Sandbox, IsPaused = false };
        var protectedNode = MustDeploy(gunWorld, "airport", Faction.Defender, 100, 350);
        var spaag = MustDeploy(gunWorld, "gepard", Faction.Defender, 101, 350);
        var gunAttacker = MustDeploy(gunWorld, "f16c", Faction.Attacker, 103, 350);
        gunAttacker.AutoControl = false;
        gunAttacker.HeadingDegrees = 180;
        gunAttacker.AltitudeKm = .2;
        gunWorld.SetLoadout(gunAttacker, [new LoadoutEntry("agm88", 1)]);
        gunWorld.RefreshSensorTracksNow();
        Assert(gunWorld.CommandFire(gunAttacker, protectedNode, out var gunLaunchReason), gunLaunchReason);
        var gunIncoming = gunWorld.Projectiles.Single(projectile => projectile.Faction == Faction.Attacker);
        // 模拟一次已完成的雷达扫描；随后自动火控只可读取该航迹，不能依赖真值坐标。
        gunWorld.RefreshSensorTracksNow();
        Assert(gunWorld.GetRadarContacts(spaag).Any(entry => entry.ProjectileId == gunIncoming.Id),
            "自行防空炮应先通过自身或联网雷达建立低空在途导弹航迹。");
        gunWorld.Update(.25);
        Assert(spaag.Loadout.Single().RemainingCount == 119,
            $"自行防空炮在射程内应消耗一发机炮弹药来自动拦截已探测到的在途导弹（距离 {Math.Sqrt(Math.Pow(spaag.X - gunIncoming.X, 2) + Math.Pow(spaag.Y - gunIncoming.Y, 2)):0.00}km，高差 {Math.Abs(spaag.AltitudeKm - gunIncoming.AltitudeKm):0.00}km，炮弹 {spaag.Loadout.Single().RemainingCount}）。");
    }

    private static void TestRwrFrequencyCoverageRecognitionAndReaction()
    {
        var world = new SimulationWorld(seed: 112) { Mode = GameMode.Sandbox, IsPaused = false };
        var sam = MustDeploy(world, "nasams", Faction.Defender, 100, 350);
        var fighter = MustDeploy(world, "f16c", Faction.Attacker, 150, 350);
        fighter.AutoControl = false;
        fighter.HasEcm = false;
        fighter.HeadingDegrees = 0;
        fighter.RwrDetectionKm = 100;
        fighter.RwrDetectableBands = [RadarBand.X];
        fighter.RwrBearingResolution = RwrBearingResolution.TwelveDirections;
        fighter.RwrCoverageDegrees = 90;
        fighter.RwrEmitterRecognition = RwrEmitterRecognition.Category;
        fighter.InitialCountermeasureCount = 2;
        fighter.CountermeasureCount = 2;

        Assert(world.CommandFire(sam, fighter, out var fireReason), fireReason);
        Assert(world.GetRwrThreats(fighter).Count == 0, "RWR 接收扇区以外的雷达锁定不得产生告警。" );
        var beforeNoEvasion = (fighter.X, fighter.Y);
        world.Update(.25);
        Assert(!fighter.IsEvading && fighter.CountermeasureCount == 2, "接收扇区以外的雷达锁定不得触发自动规避或干扰弹。" );
        Assert(Math.Abs(fighter.X - beforeNoEvasion.X) < .001 && Math.Abs(fighter.Y - beforeNoEvasion.Y) < .001, "未进入规避状态时，不得因 RWR 逻辑产生降速或脱离机动。" );

        fighter.HeadingDegrees = 180;
        var compatibleThreat = world.GetRwrThreats(fighter).SingleOrDefault();
        Assert(compatibleThreat is not null && compatibleThreat.Band == RadarBand.X, "兼容 X 波段并处于接收扇区内的雷达锁定应产生 RWR 告警。" );
        Assert(!compatibleThreat!.IsEmitterIdentified && compatibleThreat.EmitterUnitId is null && compatibleThreat.Label.Contains("防空火控", StringComparison.Ordinal), "仅类别辨识的 RWR 不得泄露敌方雷达/防空型号。" );
        var distanceBeforeEvasion = Math.Sqrt(Math.Pow(fighter.X - sam.X, 2) + Math.Pow(fighter.Y - sam.Y, 2));
        world.Update(.25);
        Assert(fighter.IsEvading && fighter.CountermeasureCount == 1, "有效 RWR 告警应触发自动规避、速度下降和一枚干扰弹投放。" );
        var distanceAfterEvasion = Math.Sqrt(Math.Pow(fighter.X - sam.X, 2) + Math.Pow(fighter.Y - sam.Y, 2));
        Assert(distanceAfterEvasion > distanceBeforeEvasion, "速度降低必须伴随已启动的脱离规避机动，而不是仅因被动发现雷达。" );

        fighter.RwrDetectableBands = [RadarBand.L];
        world.Update(.25);
        Assert(world.GetRwrThreats(fighter).Count == 0 && !fighter.IsEvading, "RWR 接收频段以外的雷达锁定不得产生告警或规避。" );

        fighter.RwrDetectableBands = [RadarBand.X];
        fighter.HeadingDegrees = 180;
        fighter.RwrBearingResolution = RwrBearingResolution.MissileWarningOnly;
        var warningOnly = world.GetRwrThreats(fighter).SingleOrDefault();
        Assert(warningOnly is not null && warningOnly.BearingDegrees is null, "仅跟踪/导弹告警等级应能报告威胁，但不得伪造方位信息。" );
        fighter.RwrBearingResolution = RwrBearingResolution.FourDirections;
        var fourWay = world.GetRwrThreats(fighter).Single().HitChanceFactor;
        fighter.RwrBearingResolution = RwrBearingResolution.AllAspect;
        var allAspect = world.GetRwrThreats(fighter).Single().HitChanceFactor;
        Assert(allAspect < fourWay, "更高的 RWR 方位能力应带来更强的规避命中率修正。" );

        var categoryWorld = new SimulationWorld(seed: 113) { Mode = GameMode.FreeBattle, PlayerFaction = Faction.Attacker };
        MustDeploy(categoryWorld, "hq", Faction.Defender, 40, 350);
        var categoryRadar = MustDeploy(categoryWorld, "giraffe4a", Faction.Defender, 100, 350);
        MustDeploy(categoryWorld, "f16c", Faction.Attacker, 260, 350);
        Assert(categoryWorld.StartFreeBattle(out var categoryStartReason), categoryStartReason);
        Assert(categoryWorld.GetPlayerUnitContact(categoryRadar) is null, "没有型号辨识库的 RWR 不得通过被动截获在地图上发现敌方雷达。" );

        var modelWorld = new SimulationWorld(seed: 114) { Mode = GameMode.FreeBattle, PlayerFaction = Faction.Attacker };
        MustDeploy(modelWorld, "hq", Faction.Defender, 40, 350);
        var modelRadar = MustDeploy(modelWorld, "giraffe4a", Faction.Defender, 100, 350);
        MustDeploy(modelWorld, "f35a", Faction.Attacker, 260, 350);
        Assert(modelWorld.StartFreeBattle(out var modelStartReason), modelStartReason);
        var passiveContact = modelWorld.GetPlayerUnitContact(modelRadar);
        Assert(passiveContact is not null && passiveContact.IsPassiveRwr && passiveContact.IsIdentified, "具备型号辨识库且接收条件满足时，RWR 应以被动截获方式建立精确雷达目标。" );
        Assert(passiveContact!.Label.Contains(modelRadar.Definition.Name, StringComparison.Ordinal), "型号辨识 RWR 的被动航迹应显示已识别辐射源型号。" );
    }

    private static void TestMaritimeDeploymentSonarAndCombat()
    {
        var deploymentWorld = new SimulationWorld(seed: 160) { Mode = GameMode.Sandbox, IsPaused = false };
        var rejected = deploymentWorld.Deploy(DataCatalog.GetUnit("ddg51_flight_iia"), Faction.Defender, 120, 350, out var dryReason);
        Assert(rejected is null && dryReason.Contains("水面", StringComparison.Ordinal), "舰艇部署在陆地时必须被拒绝。" );
        Assert(deploymentWorld.AddTerrainZone(TerrainSurface.Water, 500, 350, 800, 0, 0, out var waterReason), waterReason);
        var firstBurke = MustDeploy(deploymentWorld, "ddg51_flight_iia", Faction.Defender, 120, 350);
        var secondBurke = MustDeploy(deploymentWorld, "ddg51_flight_iia", Faction.Defender, 130, 350);
        Assert(firstBurke.HullNumber == "DDG-51" && secondBurke.HullNumber == "DDG-52", "同阵营同舰级应按部署次序生成连续舰号。" );

        var carrier = MustDeploy(deploymentWorld, "liaoning", Faction.Attacker, 180, 350);
        deploymentWorld.RefreshSensorTracksNow();
        Assert(deploymentWorld.GetRadarContacts(firstBurke).Any(contact => contact.UnitId == carrier.Id && contact.Classification.Contains("航空母舰", StringComparison.Ordinal)),
            "驱逐舰雷达应能建立敌方航母航迹。" );
        deploymentWorld.Update(.25);
        Assert(deploymentWorld.Projectiles.Any(projectile => projectile.SourceUnitId == firstBurke.Id && projectile.TargetUnitId == carrier.Id && projectile.Weapon.Role == WeaponRole.AntiShip),
            "自动舰队火控应使用反舰导弹攻击已发现的水面舰艇。" );

        var sonarWorld = new SimulationWorld(seed: 161) { Mode = GameMode.Sandbox, IsPaused = false };
        Assert(sonarWorld.AddTerrainZone(TerrainSurface.Water, 500, 350, 800, 0, 0, out var sonarWaterReason), sonarWaterReason);
        var virginia = MustDeploy(sonarWorld, "virginia_ssn", Faction.Defender, 300, 350);
        var yasen = MustDeploy(sonarWorld, "yasen_m", Faction.Attacker, 324, 350);
        Assert(virginia.IsSubmerged && yasen.IsSubmerged, "潜艇部署后应进入下潜状态。" );
        sonarWorld.RefreshSensorTracksNow();
        var sonarContact = sonarWorld.GetRadarContacts(virginia).SingleOrDefault(contact => contact.UnitId == yasen.Id);
        Assert(sonarContact is not null && sonarContact.IsSonarTrack && sonarContact.SensorBand == RadarBand.None,
            "潜艇航迹必须由声纳建立，并明确标记为非雷达接触。" );
        sonarWorld.Update(.25);
        Assert(sonarWorld.Projectiles.Any(projectile => projectile.SourceUnitId == virginia.Id && projectile.TargetUnitId == yasen.Id && projectile.Weapon.Role == WeaponRole.Torpedo),
            "自动反潜火控应在声纳建轨后发射鱼雷。" );

        var radarWorld = new SimulationWorld(seed: 162) { Mode = GameMode.Sandbox, IsPaused = false };
        Assert(radarWorld.AddTerrainZone(TerrainSurface.Water, 500, 350, 800, 0, 0, out var radarWaterReason), radarWaterReason);
        var landRadar = MustDeploy(radarWorld, "fps132", Faction.Defender, 100, 350);
        var hiddenSubmarine = MustDeploy(radarWorld, "type093a", Faction.Attacker, 320, 350);
        radarWorld.RefreshSensorTracksNow();
        Assert(!radarWorld.GetRadarContacts(landRadar).Any(contact => contact.UnitId == hiddenSubmarine.Id),
            "下潜潜艇不得被常规空情雷达替代为海面雷达航迹。" );

        var state = sonarWorld.ExportState();
        var restoredWorld = new SimulationWorld(seed: 163);
        Assert(restoredWorld.ImportState(state, out var importReason), importReason);
        var restoredVirginia = restoredWorld.Units.Single(unit => unit.Id == virginia.Id);
        Assert(restoredVirginia.HullNumber == virginia.HullNumber && restoredVirginia.IsSubmerged
            && Math.Abs(restoredVirginia.PassiveSonarDetectionKm - virginia.PassiveSonarDetectionKm) < .001,
            "本地存档必须保留舰号、下潜状态与声纳参数。" );
    }

    private static Unit MustDeploy(SimulationWorld world, string definitionId, Faction faction, double x, double y)
    {
        var unit = world.Deploy(DataCatalog.GetUnit(definitionId), faction, x, y, out var reason);
        if (unit is null)
        {
            throw new InvalidOperationException($"无法部署 {definitionId}: {reason}");
        }
        return unit;
    }

    private static void RunCase(string name, Action test)
    {
        try
        {
            test();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"{name} 失败：{exception.Message}", exception);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
