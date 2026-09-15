namespace StrategicAirDefenseSandbox;

public static class SelfTest
{
    public static int Run()
    {
        try
        {
            Assert(DataCatalog.Units.Count >= 45, "目录应包含防空、雷达、弹道导弹、飞机和直升机。" );
            var requestedAircraft = new[]
            {
                "su25", "su27", "su30sm", "su7bkl", "su34", "mig29", "mig21bis",
                "f4e", "f14d", "f15c", "f16c", "ac130u", "a10c", "typhoon", "rafale_c"
            };
            foreach (var id in requestedAircraft)
                Assert(DataCatalog.TryGetUnit(id, out _), "缺少用户指定飞机：" + id + "。" );
            Assert(DataCatalog.GetUnit("su7bkl").DefaultLoadout.Any(mounted => mounted.WeaponId == "kh23"), "Su-7BKL 应提供 Kh-23 历史时期可用挂载。" );
            Assert(DataCatalog.GetUnit("su7bkl").DefaultLoadout.Any(mounted => mounted.WeaponId == "nr30"), "Su-7BKL 应提供 NR-30 机炮。" );
            Assert(DataCatalog.TryGetUnit("typhoon", out _), "缺少台风 / EF-2000。" );
            Assert(DataCatalog.BallisticMissiles.Any(weapon => weapon.Id == "df21"), "缺少 DF-21A 中程弹道导弹。" );
            Assert(!DataCatalog.TryGetUnit("df21_tel", out _), "弹道导弹不应再以 TEL 发射车单位部署。" );
            Assert(DataCatalog.TryGetUnit("fps132", out _), "缺少弹道导弹预警雷达。" );
            Assert(DataCatalog.TryGetUnit("fps117", out _), "缺少新增远程对空警戒雷达。" );
            Assert(DataCatalog.TryGetUnit("aegis_ashore", out _), "缺少 Aegis Ashore 反导单元。" );
            Assert(DataCatalog.TryGetUnit("arrow3_battery", out _), "缺少 Arrow 3 反导单元。" );
            Assert(DataCatalog.TryGetUnit("samp_t_b1nt", out _), "缺少 SAMP/T B1NT 反导单元。" );
            Assert(DataCatalog.TryGetUnit("krasukha4", out _), "缺少 Krasukha-4 电子战设施。" );
            Assert(DataCatalog.TryGetUnit("koral_ew", out _), "缺少 KORAL 电子战设施。" );

            foreach (var definition in DataCatalog.Units)
            {
                var standardSymbol = NatoSymbology.ForDefinition(definition);
                Assert(NatoSymbology.IsValidSidc(standardSymbol.Sidc), $"{definition.Name} 的 SIDC 必须为 20 位数字。" );
                Assert(NatoSymbology.HasCompleteUnitMapping(definition), $"{definition.Name} 不得回落到未知军标框架或通用图形。" );
            }
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("hq")).Sidc == "10031001001100000000", "大本营应使用 C2 / HQ 的 2525D SIDC。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("s400")).Sidc == "10031500001111070000", "远程防空应映射为重型防空导弹发射装置。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("fps132")).Sidc == "10031500002203000000", "雷达应映射到陆上装备 / 传感器 / 雷达。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("f16c")).Sidc == "10030100001101040000", "F-16 应映射到固定翼战斗机。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("su7bkl")).Graphic == NatoGraphicKind.FixedWingFighterBomber, "Su-7BKL 应映射到战斗轰炸机图形，而非默认战斗机图形。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("tu22m3")).Graphic == NatoGraphicKind.FixedWingBomber, "Tu-22M3 应映射到轰炸机图形，而非默认战斗机图形。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("ah64d")).Sidc == "10030100001102000000", "AH-64 应映射到军用旋翼机。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("e2d")).Graphic == NatoGraphicKind.FixedWingAew, "E-2D 应映射到空中预警机图形，而非默认战斗机图形。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("ea18g")).Graphic == NatoGraphicKind.FixedWingElectronicWarfare, "EA-18G 应映射到固定翼电子战图形，而非默认战斗机图形。" );

            var world = new SimulationWorld(seed: 20260912) { Mode = GameMode.FreeBattle };
            var redHq = world.Deploy(DataCatalog.GetUnit("hq"), Faction.Attacker, 800, 300, out var hqReason);
            Assert(redHq is null && !string.IsNullOrWhiteSpace(hqReason), "进攻方大本营应被禁止。" );

            var hq = MustDeploy(world, "hq", Faction.Defender, 120, 350);
            var radar = MustDeploy(world, "fps132", Faction.Defender, 180, 220);
            var patriot = MustDeploy(world, "patriot_pac3", Faction.Defender, 220, 330);
            var aircraft = MustDeploy(world, "su34", Faction.Attacker, 760, 240);
            Assert(world.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker, 820, 350, hq, out var ballisticReason), ballisticReason);
            Assert(NatoSymbology.ForUnit(aircraft).Sidc.StartsWith("1006", StringComparison.Ordinal), "红方单位应使用敌军标准身份。" );
            Assert(world.StartFreeBattle(out var startReason), startReason);
            Assert(world.BattleStarted && !world.IsPaused, "开战后应锁定部署并运行。" );

            Assert(world.SetManualTarget(aircraft, hq, out var manualReason), manualReason);
            world.Update(12);
            Assert(world.Projectiles.Count > 0 || !aircraft.IsAlive, "开战后应该生成导弹轨迹或发生交战。" );
            Assert(!world.CanDeploy(DataCatalog.GetUnit("f16c"), Faction.Attacker, out _), "自由对抗开战后不应允许部署。" );
            Assert(!world.RemoveUnit(radar, out _), "自由对抗开战后不应允许删除。" );

            var sandbox = new SimulationWorld(seed: 7) { Mode = GameMode.Sandbox };
            sandbox.SetBattlefieldSize(1600, 1120);
            Assert(sandbox.MapWidthKm == 1600 && sandbox.MapHeightKm == 1120, "战场尺寸应可调整。" );
            for (var i = 0; i < 150; i++)
            {
                MustDeploy(sandbox, "f16c", Faction.Defender, 20 + i % 50, 20 + i / 50 * 10);
            }
            Assert(sandbox.Units.Count == 150, "沙盒不应存在单位数量上限。" );
            var plane = sandbox.Units[0];
            sandbox.SetLoadout(plane, [new LoadoutEntry("amraam", 6), new LoadoutEntry("agm88", 2)]);
            Assert(plane.Loadout.Sum(mounted => mounted.RemainingCount) == 8, "飞机挂载应可编辑。" );
            Assert(!sandbox.TrySetLoadout(plane, [new LoadoutEntry("r77", 1)], out _), "常规挂载编辑不得绕过机型兼容性。" );
            Assert(sandbox.TrySetSandboxExperimentalLoadout(plane, [new LoadoutEntry("r77", 20)], out var experimentalReason), experimentalReason);
            Assert(plane.Loadout.Count == 1 && plane.Loadout[0].Definition.Id == "r77" && plane.Loadout[0].RemainingCount == 20, "沙盒实验挂载应允许非兼容、超挂点的非弹道武器。" );
            Assert(!sandbox.TrySetSandboxExperimentalLoadout(plane, [new LoadoutEntry("df21", 1)], out _), "实验挂载不得把弹道导弹从目标指定部署流程中绕开。" );
            sandbox.Mode = GameMode.FreeBattle;
            Assert(!sandbox.TrySetSandboxExperimentalLoadout(plane, [new LoadoutEntry("r77", 1)], out _), "自由对抗不得允许实验挂载。" );

            var automatic = new SimulationWorld(seed: 19) { Mode = GameMode.Sandbox, IsPaused = false };
            MustDeploy(automatic, "sentinel", Faction.Defender, 100, 350);
            var nasams = MustDeploy(automatic, "nasams", Faction.Defender, 120, 350);
            // 低空、开机自卫干扰的直升机在 38 km 处已可能落在 X 波段实际探测包线外；
            // 这里刻意置于 25 km 内，测试的对象是多目标预约而不是把低空雷达规律绕开。
            var firstTarget = MustDeploy(automatic, "ah64d", Faction.Attacker, 145, 345);
            var secondTarget = MustDeploy(automatic, "ka52", Faction.Attacker, 145, 355);
            firstTarget.AutoControl = false;
            secondTarget.AutoControl = false;
            var automaticContactsBefore = automatic.GetRadarContacts(nasams)
                .Where(contact => contact.UnitId.HasValue)
                .Select(contact => contact.UnitId!.Value)
                .ToArray();
            Assert(automaticContactsBefore.Contains(firstTarget.Id) && automaticContactsBefore.Contains(secondTarget.Id), "自动交战多目标测试必须先建立两条可用雷达航迹。" );
            automatic.Update(10);
            var automaticLaunches = automatic.Projectiles
                .Where(projectile => projectile.SourceUnitId == nasams.Id && projectile.TargetUnitId.HasValue)
                .ToArray();
            var automaticTargetSummary = string.Join(",", automaticLaunches.Select(projectile => projectile.TargetUnitId!.Value));
            var automaticContactSummary = string.Join(",", automaticContactsBefore);
            Assert(automaticLaunches.Select(projectile => projectile.TargetUnitId!.Value).Distinct().Count() == 2, $"自动防空应把导弹分配到多个可交战目标；实际发射 {automaticLaunches.Length} 枚，目标 {automaticTargetSummary}，开火前雷达航迹 {automaticContactSummary}，NASAMS 弹药 {nasams.Loadout[0].RemainingCount}。" );
            Assert(automaticLaunches.GroupBy(projectile => projectile.TargetUnitId!.Value).All(group => group.Count() <= 2), "自动模式下每个目标的齐射数不应超过 2 枚。" );

            var altitudeWorld = new SimulationWorld(seed: 21) { Mode = GameMode.Sandbox, IsPaused = false };
            var altitudeNasams = MustDeploy(altitudeWorld, "nasams", Faction.Defender, 100, 350);
            var altitudeTarget = MustDeploy(altitudeWorld, "ah64d", Faction.Attacker, 169, 350);
            altitudeTarget.AutoControl = false;
            altitudeTarget.HasEcm = false;
            // 放大特征系数，避免这个用例被低空 X 波段实际发现距离遮蔽；它只验证
            // 武器的三维斜距边界，高低目标之间主动刷新传感器航迹。
            altitudeTarget.SignatureScale = 12;
            altitudeTarget.AltitudeKm = 20;
            altitudeWorld.RefreshSensorTracksNow();
            altitudeWorld.Update(.25);
            Assert(!altitudeWorld.Projectiles.Any(projectile => projectile.SourceUnitId == altitudeNasams.Id), "高度差应计入导弹三维射程。" );
            altitudeTarget.AltitudeKm = .3;
            altitudeWorld.RefreshSensorTracksNow();
            altitudeWorld.Update(.25);
            Assert(altitudeWorld.Projectiles.Any(projectile => projectile.SourceUnitId == altitudeNasams.Id), "低空目标进入三维射程后应可被交战。" );

            var resupply = new SimulationWorld(seed: 31) { Mode = GameMode.Sandbox, IsPaused = false };
            var patriotForResupply = MustDeploy(resupply, "patriot_pac3", Faction.Defender, 100, 350);
            foreach (var mounted in patriotForResupply.Loadout)
            {
                mounted.RemainingCount = 0;
            }
            resupply.Update(.25);
            Assert(patriotForResupply.EmptySinceSimulationSeconds.HasValue, "地面单位弹药耗尽后应开始补给计时。" );
            resupply.Update(SimulationWorld.GroundResupplyDurationSeconds - 1);
            Assert(patriotForResupply.Loadout.All(mounted => mounted.RemainingCount == 0), "地面单位不应在 10 分钟补给计时前提前补满弹药。" );
            resupply.Update(2);
            Assert(patriotForResupply.Loadout.All(mounted => mounted.RemainingCount == mounted.InitialCount), "地面单位应在 10 分钟模拟时间后补满弹药。" );

            var fog = new SimulationWorld(seed: 41) { Mode = GameMode.FreeBattle, PlayerFaction = Faction.Defender };
            MustDeploy(fog, "hq", Faction.Defender, 50, 350);
            var hiddenEnemy = MustDeploy(fog, "f16c", Faction.Attacker, 850, 350);
            Assert(fog.StartFreeBattle(out var fogReason), fogReason);
            Assert(!fog.IsUnitVisibleToPlayer(hiddenEnemy), "自由对抗开始后，未被探测的敌方单位不应显示给指挥阵营。" );
            hiddenEnemy.X = 90;
            // 地图使用最近一次雷达扫描而非目标真值；移动后主动触发一次扫描，验证可见性更新。
            fog.RefreshSensorTracksNow();
            Assert(fog.IsUnitVisibleToPlayer(hiddenEnemy), "进入己方传感器覆盖的敌方单位应显示为已探测目标。" );

            var electronicWarfare = new SimulationWorld(seed: 47) { Mode = GameMode.Sandbox };
            var longRangeRadar = MustDeploy(electronicWarfare, "fps117", Faction.Defender, 100, 350);
            // 置于 L 波段台站的边缘探测区，验证电子战会让边缘航迹丢失，而非假定任意距离均可压制。
            var maskedAircraft = MustDeploy(electronicWarfare, "f16c", Faction.Attacker, 535, 350);
            maskedAircraft.HasEcm = false;
            maskedAircraft.SignatureScale = 6;
            maskedAircraft.AutoControl = false;
            electronicWarfare.RefreshSensorTracksNow();
            Assert(electronicWarfare.GetRadarContacts(longRangeRadar).Any(contact => contact.UnitId == maskedAircraft.Id), "电子战覆盖前应可建立远程雷达航迹。" );
            MustDeploy(electronicWarfare, "koral_ew", Faction.Attacker, 535, 350);
            // 网络航迹会保留一个扫描周期，不能用新部署电子战的同一帧否定上一次真实回波。
            electronicWarfare.IsPaused = false;
            electronicWarfare.Update(10);
            Assert(!electronicWarfare.GetRadarContacts(longRangeRadar).Any(contact => contact.UnitId == maskedAircraft.Id), "电子战设施应压低受保护目标的雷达可探测性。" );

            var consoleWorld = new SimulationWorld(seed: 53) { Mode = GameMode.Sandbox };
            var consoleNasams = MustDeploy(consoleWorld, "nasams", Faction.Defender, 100, 350);
            var consoleTarget = MustDeploy(consoleWorld, "f16c", Faction.Attacker, 135, 350);
            Assert(consoleWorld.CanUseRadarConsole(consoleNasams), "带地空武器的防空系统应支持雷达屏控制。" );
            Assert(consoleWorld.GetRadarContacts(consoleNasams).Any(contact => contact.UnitId == consoleTarget.Id), "雷达屏应返回已探测的目标航迹。" );
            Assert(consoleWorld.CommandFire(consoleNasams, consoleTarget, out var consoleFireReason), consoleFireReason);
            Assert(consoleWorld.Projectiles.Any(projectile => projectile.SourceUnitId == consoleNasams.Id), "雷达屏手动发射应产生导弹。" );

            var evasion = new SimulationWorld(seed: 59) { Mode = GameMode.Sandbox, IsPaused = false };
            MustDeploy(evasion, "nasams", Faction.Defender, 100, 350);
            var evadingAircraft = MustDeploy(evasion, "f16c", Faction.Attacker, 140, 350);
            evadingAircraft.AutoControl = false;
            var initialCountermeasures = evadingAircraft.CountermeasureCount;
            evasion.Update(.25);
            evasion.Update(.25);
            Assert(evadingAircraft.IsEvading && evadingAircraft.EvasionSpeedMultiplier < 1, "受到来袭导弹威胁的飞机应进入降速规避状态。" );
            Assert(evadingAircraft.CountermeasureCount < initialCountermeasures, "具备 RWR 的受威胁飞机应自动释放干扰弹。" );

            var exported = evasion.ExportState();
            var serialized = System.Text.Json.JsonSerializer.Serialize(exported);
            var deserialized = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(serialized);
            Assert(deserialized is not null, "状态存档应可序列化和反序列化。" );
            var restored = new SimulationWorld(seed: 61);
            Assert(restored.ImportState(deserialized!, out var restoreReason), restoreReason);
            var restoredAircraft = restored.GetUnit(evadingAircraft.Id);
            Assert(restoredAircraft is not null && restoredAircraft.CountermeasureCount == evadingAircraft.CountermeasureCount, "保存/加载应恢复飞机干扰弹状态。" );
            Assert(restored.Projectiles.Count == evasion.Projectiles.Count && restored.PlayerFaction == evasion.PlayerFaction, "保存/加载应恢复在途导弹和指挥阵营。" );

            Console.WriteLine("SELF-TEST PASSED: catalogue, APP-6D/MIL-STD-2525D SIDC subset, deployment rules, fog of war, EW, radar console, countermeasures, save/load, target allocation, altitude, resupply, free-battle lock and strict/experimental sandbox loadout verified.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("SELF-TEST FAILED: " + exception.Message);
            return 1;
        }
    }

    private static Unit MustDeploy(SimulationWorld world, string id, Faction faction, double x, double y)
    {
        var unit = world.Deploy(DataCatalog.GetUnit(id), faction, x, y, out var reason);
        if (unit is null)
        {
            throw new InvalidOperationException($"无法部署 {id}: {reason}");
        }
        return unit;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
