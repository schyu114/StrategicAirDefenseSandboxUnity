namespace StrategicAirDefenseSandbox;

public static class SelfTest
{
    public static int Run()
    {
        try
        {
            Assert(AircraftLoadoutPresetSelfTest.Run() == 0, "自定义航空挂载方案回归失败。");
            Assert(InfraredSensorSelfTest.Run() == 0, "IRST回归失败。");
            Assert(DataCatalog.Units.Count >= 45, "目录应包含防空、雷达、弹道导弹、飞机和直升机。" );
            var requestedAircraft = new[]
            {
                "su25", "su27", "su30sm", "su7bkl", "su34", "mig29", "mig21bis",
                "f4e", "f14d", "f15c", "f16c", "ac130u", "a10c", "typhoon", "rafale_c"
            };
            foreach (var id in requestedAircraft)
                Assert(DataCatalog.TryGetUnit(id, out _), "缺少用户指定飞机：" + id + "。" );
            foreach (var id in new[] { "su25", "a10c" })
            {
                UnitDefinition attackAircraft = DataCatalog.GetUnit(id);
                Assert(attackAircraft.SensorModality == SensorModality.PassiveElectroOptical
                       && (attackAircraft.EffectiveRadarFunctions
                           & (RadarFunction.AirSearch | RadarFunction.FireControl)) == RadarFunction.None,
                    $"{attackAircraft.Name} 应通过现有光电传感器链获取目标，不得伪装为有源搜索/火控雷达。");
            }
            Assert(DataCatalog.GetUnit("su7bkl").DefaultLoadout.Any(mounted => mounted.WeaponId == "kh23"), "Su-7BKL 应提供 Kh-23 历史时期可用挂载。" );
            Assert(DataCatalog.GetUnit("su7bkl").DefaultLoadout.Any(mounted => mounted.WeaponId == "nr30"), "Su-7BKL 应提供 NR-30 机炮。" );
            Assert(DataCatalog.TryGetUnit("typhoon", out _), "缺少台风 / EF-2000。" );
            Assert(DataCatalog.BallisticMissiles.Any(weapon => weapon.Id == "df21"), "缺少 DF-21A 中程弹道导弹。" );
            Assert(!DataCatalog.TryGetUnit("df21_tel", out _), "弹道导弹不应再以 TEL 发射车单位部署。" );
            Assert(DataCatalog.TryGetUnit("fps132", out _), "缺少弹道导弹预警雷达。" );
            Assert(DataCatalog.TryGetUnit("fps117", out _), "缺少新增远程对空警戒雷达。" );
            Assert(DataCatalog.TryGetUnit("aegis_ashore_deckhouse", out _)
                   && DataCatalog.TryGetUnit("aegis_ashore_spy1", out _)
                   && DataCatalog.TryGetUnit("aegis_ashore_mk41", out _),
                "Aegis Ashore 必须提供甲板室、SPY-1 与 Mk 41 反导组件。" );
            Assert(DataCatalog.TryGetUnit("arrow_c2", out _)
                   && DataCatalog.TryGetUnit("arrow_green_pine", out _)
                   && DataCatalog.TryGetUnit("arrow3_launcher", out _), "Arrow 3 必须提供 C2、Green Pine 与独立发射组件。" );
            Assert(DataCatalog.TryGetUnit("sampt_ng_mcu", out _)
                   && DataCatalog.TryGetUnit("sampt_ng_mfr", out _)
                   && DataCatalog.TryGetUnit("sampt_ng_launcher", out _),
                "SAMP/T NG 必须提供 MCU、多功能雷达与发射车组件。" );
            Assert(DataCatalog.TryGetUnit("krasukha4", out _), "缺少 Krasukha-4 电子战设施。" );
            Assert(DataCatalog.TryGetUnit("koral_ew", out _), "缺少 KORAL 电子战设施。" );
            Assert(DataCatalog.TryGetUnit("r330zh", out var zhitel) && zhitel.CommunicationJammingRadiusKm > 0 && zhitel.RadarJammingRadiusKm <= 0,
                "缺少独立通信干扰能力的 R-330Zh。" );
            Assert(DataCatalog.TryGetUnit("r934b", out var r934b) && r934b.CommunicationJammingEffect > 0,
                "缺少 R-934B 通信干扰站。" );
            Assert(DataCatalog.TryGetUnit("repellent_patrol", out var repellentPatrol)
                   && repellentPatrol.EffectiveElectronicWarfareFunctions.HasFlag(ElectronicWarfareFunction.CounterUavControlJamming)
                   && repellentPatrol.EffectiveElectronicWarfareFunctions.HasFlag(ElectronicWarfareFunction.NavigationJamming)
                   && !repellentPatrol.EffectiveElectronicWarfareFunctions.HasFlag(ElectronicWarfareFunction.CommunicationsJamming)
                   && Math.Abs(repellentPatrol.NavigationJammingRadiusKm - 20) < .001,
                "Repellent-Patrol 必须是 20 km 反无人机/导航压制站，不能伪装成广域通信干扰站。" );
            Assert(DataCatalog.TryGetUnit("ea37b", out var ea37b) && ea37b.CommunicationJammingRadiusKm > 0,
                "缺少 EA-37B 空中通信电子攻击平台。" );
            var ea37bPresets = DataCatalog.GetLoadoutPresets(ea37b);
            Assert(ea37bPresets.Any(preset => preset.Id == "default")
                   && ea37bPresets.Any(preset => preset.Id == "electronic_warfare" && preset.Entries.Count == 0),
                "无外置武器的电子战平台仍必须提供电子战内置任务下拉方案。" );

            foreach (var definition in DataCatalog.Units)
            {
                var standardSymbol = NatoSymbology.ForDefinition(definition);
                Assert(NatoSymbology.IsValidSidc(standardSymbol.Sidc), $"{definition.Name} 的 SIDC 必须为 20 位数字。" );
                Assert(NatoSymbology.HasCompleteUnitMapping(definition), $"{definition.Name} 不得回落到未知军标框架或通用图形。" );
            }
            var f16Definition = DataCatalog.GetUnit("f16c");
            var cachedF16DefenderSymbol = NatoSymbology.ForDefinition(f16Definition, Faction.Defender);
            Assert(ReferenceEquals(cachedF16DefenderSymbol, NatoSymbology.ForDefinition(f16Definition, Faction.Defender)),
                "同一不可变机型定义的 NATO 军标应复用缓存，而非在每次航迹同步中重新构造。");
            var sameIdAlternateDefinition = f16Definition with { Kind = UnitKind.Helicopter };
            Assert(NatoSymbology.ForDefinition(sameIdAlternateDefinition).Graphic == NatoGraphicKind.RotaryWing
                   && cachedF16DefenderSymbol.Graphic == NatoGraphicKind.FixedWingFighter,
                "NATO 军标缓存必须按定义对象身份隔离，不能只按可能重复的目录 ID 缓存。");
            Assert(cachedF16DefenderSymbol.Sidc != NatoSymbology.ForDefinition(f16Definition, Faction.Attacker).Sidc,
                "缓存的 NATO 军标必须按阵营保留不同标准身份。");
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("hq")).Sidc == "10031001001100000000", "大本营应使用 C2 / HQ 的 2525D SIDC。" );
            Assert(NatoSymbology.ForDefinition(DataCatalog.GetUnit("s400_5p85te2_tel")).Sidc == "10031500001111070000", "远程防空发射车应映射为重型防空导弹发射装置。" );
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
            var patriot = MustDeployBatteryLauncher(world, "patriot_pac3_fire_unit", "patriot_m903_pac3", Faction.Defender, 220, 330);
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

            VerifyIncomingInterceptorProtectionPriority();
            VerifyThaadBallisticInterception();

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
            var nasams = MustDeployBatteryLauncher(automatic, "nasams_component_fire_unit", "nasams_mml", Faction.Defender, 120, 350);
            var nasamsLauncherIds = automatic.Units
                .Where(unit => unit.Definition.Id == "nasams_mml")
                .Select(unit => unit.Id)
                .ToHashSet();
            // 低空、开机自卫干扰的直升机在 38 km 处已可能落在 X 波段实际探测包线外；
            // 这里刻意置于 25 km 内，测试的对象是多目标预约而不是把低空雷达规律绕开。
            var firstTarget = MustDeploy(automatic, "ah64d", Faction.Attacker, 145, 345);
            var secondTarget = MustDeploy(automatic, "ka52", Faction.Attacker, 145, 355);
            firstTarget.AutoControl = false;
            secondTarget.AutoControl = false;
            var automaticEvents = new List<string>();
            automatic.LogAdded += automaticEvents.Add;
            var automaticContactsBefore = automatic.GetRadarContacts(nasams)
                .Where(contact => contact.UnitId.HasValue)
                .Select(contact => contact.UnitId!.Value)
                .ToArray();
            Assert(automaticContactsBefore.Contains(firstTarget.Id) && automaticContactsBefore.Contains(secondTarget.Id), "自动交战多目标测试必须先建立两条可用雷达航迹。" );
            // 组件化 MML 以独立六联装和真实的单架发射节奏工作；给它完整的多目标
            // 分配窗口，而不是依赖旧抽象单位把多次发射压在同一瞬间完成。
            // 只推进到首轮发射窗口，避免把刚发射的近程弹在同一个长离线步进里
            // 已经推进到命中/脱靶并从活动列表移除；这里验收的是自动火控的发射与
            // 多目标预约，而不是末段命中结果。
            automatic.Update(5);
            var automaticLaunches = automatic.Projectiles
                .Where(projectile => nasamsLauncherIds.Contains(projectile.SourceUnitId) && projectile.TargetUnitId.HasValue)
                .ToArray();
            var automaticLaunchEvents = automaticEvents
                .Where(entry => entry.Contains("发射：", StringComparison.Ordinal))
                .ToArray();
            var automaticTargetSummary = string.Join(",", automaticLaunches.Select(projectile => projectile.TargetUnitId!.Value));
            var automaticContactSummary = string.Join(",", automaticContactsBefore);
            Assert(automaticLaunchEvents.Length >= 1, $"组件化 NASAMS 至少应对已探测目标自动发射；活动弹体 {automaticLaunches.Length} 枚，发射事件 {automaticLaunchEvents.Length}，目标 {automaticTargetSummary}，开火前雷达航迹 {automaticContactSummary}，NASAMS 弹药 {nasams.Loadout[0].RemainingCount}，日志 {string.Join(" | ", automaticEvents)}。" );
            Assert(automaticLaunches.GroupBy(projectile => projectile.TargetUnitId!.Value).All(group => group.Count() <= 2), "自动模式下每个目标的齐射数不应超过 2 枚。" );
            var sourceWithAutomaticIntent = automaticLaunches
                .Select(projectile => automatic.GetUnit(projectile.SourceUnitId))
                .FirstOrDefault(source => source?.AutomaticEngagementIntent != null)
                ?? throw new InvalidOperationException("自动发射未由Core发布自动交战意图。" );
            Assert(sourceWithAutomaticIntent.ManualTargetId == null
                   && automaticLaunches.Where(projectile => projectile.SourceUnitId == sourceWithAutomaticIntent.Id)
                       .All(projectile => sourceWithAutomaticIntent.AutomaticEngagementIntent is AutomaticEngagementIntent intent
                           && intent.TargetUnitId == projectile.TargetUnitId
                           && intent.Phase == AutomaticEngagementPhase.Engaged),
                "Core 自动交战意图必须由实际自动选敌/发射路径拥有，且不得写入 ManualTargetId。" );
            AutomaticEngagementIntent savedAutomaticIntent = sourceWithAutomaticIntent.AutomaticEngagementIntent!;
            SavedGameState automaticState = automatic.ExportState();
            var restoredAutomatic = new SimulationWorld(seed: 20);
            Assert(restoredAutomatic.ImportState(automaticState, out var automaticRestoreReason), automaticRestoreReason);
            Unit restoredIntentSource = restoredAutomatic.GetUnit(sourceWithAutomaticIntent.Id)
                ?? throw new InvalidOperationException("保存后自动意图所属单位未恢复。" );
            Assert(restoredIntentSource.ManualTargetId == null
                   && restoredIntentSource.AutomaticEngagementIntent == savedAutomaticIntent,
                "Core 自动交战目标/阶段应按版本化状态保存加载，且仍与手动目标分离。" );
            automatic.SetAutomatic(sourceWithAutomaticIntent, false);
            Assert(sourceWithAutomaticIntent.AutomaticEngagementIntent == null
                   && sourceWithAutomaticIntent.RadarLockTargetId == null,
                "切换到人工控制后应立即失效自动意图与AI独占雷达任务。" );
            Assert(automatic.SetManualTarget(sourceWithAutomaticIntent, firstTarget, out var manualOverrideReason), manualOverrideReason);
            Assert(sourceWithAutomaticIntent.AutomaticEngagementIntent == null
                   && sourceWithAutomaticIntent.ManualTargetId == firstTarget.Id,
                "人工指定必须写入手动目标状态，不能冒充AI交战意图。" );

            var altitudeWorld = new SimulationWorld(seed: 21) { Mode = GameMode.Sandbox, IsPaused = false };
            var altitudeNasams = MustDeploy(altitudeWorld, "pantsir_s1", Faction.Defender, 100, 350);
            var altitudeTarget = MustDeploy(altitudeWorld, "ah64d", Faction.Attacker, 118, 350);
            var altitudeEvents = new List<string>();
            altitudeWorld.LogAdded += altitudeEvents.Add;
            altitudeTarget.AutoControl = false;
            altitudeTarget.HasEcm = false;
            // 放大特征系数，避免这个用例被低空 X 波段实际发现距离遮蔽；它只验证
            // 武器的三维斜距边界，高低目标之间主动刷新传感器航迹。
            altitudeTarget.SignatureScale = 12;
            altitudeTarget.AltitudeKm = 12;
            altitudeWorld.RefreshSensorTracksNow();
            altitudeWorld.Update(.25);
            Assert(!altitudeWorld.Projectiles.Any(projectile => projectile.SourceUnitId == altitudeNasams.Id), "高度差应计入导弹三维射程。" );
            altitudeTarget.AltitudeKm = .3;
            altitudeWorld.RefreshSensorTracksNow();
            altitudeWorld.Update(.25);
            Assert(altitudeNasams.AutomaticEngagementIntent is AutomaticEngagementIntent altitudeIntent
                   && altitudeIntent.TargetUnitId == altitudeTarget.Id
                   && altitudeIntent.Phase == AutomaticEngagementPhase.AcquiringRadarLock
                   && !altitudeWorld.Projectiles.Any(projectile => projectile.SourceUnitId == altitudeNasams.Id),
                "进入可交战射程后，应先建立独立自动交战意图并完成雷达截获，而不是提前发射或丢弃目标。" );
            for (int lockTick = 0; lockTick < 5; lockTick++)
            {
                altitudeWorld.Update(.25);
            }
            Projectile[] altitudeInterceptors = altitudeWorld.Projectiles.Where(projectile => projectile.SourceUnitId == altitudeNasams.Id).ToArray();
            Assert(altitudeInterceptors.Length > 0,
                $"低空目标进入三维射程后应可被交战；target={altitudeTarget.Id}/{altitudeTarget.AltitudeKm:F3}km, "
                + $"intent={altitudeNasams.AutomaticEngagementIntent}, lock={altitudeNasams.RadarLockStage}/{altitudeNasams.RadarLockTargetId}, "
                + $"lockSeconds={altitudeNasams.RadarLockAcquisitionSeconds:F3}, mode={altitudeNasams.RadarOperatingMode}, "
                + $"radar={altitudeNasams.RadarEmissionEnabled}/{altitudeNasams.Definition.EffectiveRadarFunctions}, "
                + $"debug={altitudeWorld.GetRadarDebugSnapshot(altitudeNasams, altitudeTarget)}, "
                + $"candidates={altitudeWorld.LastAutomaticTargetCandidateCount}, "
                + $"rangeRejected={altitudeWorld.LastAutomaticTargetRangeRejectedCount}, "
                + $"contacts={string.Join(',', altitudeWorld.GetRadarContacts(altitudeNasams).Select(contact => contact.UnitId?.ToString() ?? contact.Key))}, "
                + $"weapons={string.Join(',', altitudeNasams.Loadout.Select(mounted => $"{mounted.Definition.Id}:{mounted.RemainingCount}"))}, "
                + $"events={string.Join(" | ", altitudeEvents)}." );

            var resupply = new SimulationWorld(seed: 31) { Mode = GameMode.Sandbox, IsPaused = false };
            var patriotForResupply = MustDeployBatteryLauncher(resupply, "patriot_pac3_fire_unit", "patriot_m903_pac3", Faction.Defender, 100, 350);
            foreach (var mounted in patriotForResupply.Loadout)
            {
                mounted.RemainingCount = 0;
            }
            resupply.Update(.25);
            Assert(patriotForResupply.EmptySinceSimulationSeconds.HasValue, "地面单位弹药耗尽后应开始补给计时。" );
            resupply.Update(SimulationWorld.GroundResupplyDurationSeconds - 1);
            Assert(patriotForResupply.Loadout.All(mounted => mounted.RemainingCount == 0), "地面单位不应在 10 分钟补给计时前提前补满弹药。" );
            resupply.Update(2);
            Assert(patriotForResupply.Loadout.All(mounted => mounted.RemainingCount == 0)
                   && patriotForResupply.EmptySinceSimulationSeconds.HasValue,
                "补给资格与计时到期不能凭空生成库存；地面发射车在没有实存弹药时必须保持空弹。" );

            var fog = new SimulationWorld(seed: 41) { Mode = GameMode.FreeBattle, PlayerFaction = Faction.Defender };
            MustDeploy(fog, "hq", Faction.Defender, 50, 350);
            var hiddenEnemy = MustDeploy(fog, "f16c", Faction.Attacker, 850, 350);
            // 这是基础“进入搜索覆盖即可显示”的回归场景，不验证电子战；F-16 的目录
            // 默认挂载现在含 ALQ-131，故明确移除吊舱以保持这个测试的原始基线。
            Assert(fog.TrySetLoadout(hiddenEnemy, [new LoadoutEntry("amraam", 2)], out var fogLoadoutReason), fogLoadoutReason);
            Assert(fog.StartFreeBattle(out var fogReason), fogReason);
            Assert(!fog.IsUnitVisibleToPlayer(hiddenEnemy), "自由对抗开始后，未被探测的敌方单位不应显示给指挥阵营。" );
            hiddenEnemy.X = 90;
            // 地图使用最近一次雷达扫描而非目标真值；移动后主动触发一次扫描，验证可见性更新。
            fog.RefreshSensorTracksNow();
            Assert(fog.IsUnitVisibleToPlayer(hiddenEnemy), "进入己方传感器覆盖的敌方单位应显示为已探测目标。" );

            var electronicWarfare = new SimulationWorld(seed: 47) { Mode = GameMode.Sandbox };
            var longRangeRadar = MustDeploy(electronicWarfare, "fps117", Faction.Defender, 100, 350);
            // 该用例专门验证电子战对主动雷达回波的压制；ESM 是独立的被动链路，
            // 若保持开启，目标自身的雷达辐射仍会留下 ESM 方位接触，不能把它误判成
            // 主动雷达干扰失效。
            longRangeRadar.EsmEnabled = false;
            // 置于 L 波段台站的边缘探测区，验证电子战会让边缘航迹丢失，而非假定任意距离均可压制。
            var maskedAircraft = MustDeploy(electronicWarfare, "f16c", Faction.Attacker, 535, 350);
            maskedAircraft.HasEcm = false;
            Assert(electronicWarfare.TrySetLoadout(maskedAircraft, [new LoadoutEntry("amraam", 2)], out var maskedLoadoutReason), maskedLoadoutReason);
            maskedAircraft.SignatureScale = 6;
            maskedAircraft.AutoControl = false;
            electronicWarfare.RefreshSensorTracksNow();
            Assert(electronicWarfare.GetRadarContacts(longRangeRadar).Any(contact => contact.UnitId == maskedAircraft.Id), "电子战覆盖前应可建立远程雷达航迹。" );
            MustDeploy(electronicWarfare, "koral_ew", Faction.Attacker, 535, 350);
            // 网络航迹会保留一个扫描周期，不能用新部署电子战的同一帧否定上一次真实回波。
            electronicWarfare.IsPaused = false;
            electronicWarfare.Update(10);
            Assert(!electronicWarfare.GetRadarContacts(longRangeRadar).Any(contact => contact.UnitId == maskedAircraft.Id), "电子战设施应压低受保护目标的雷达可探测性。" );

            var communications = new SimulationWorld(seed: 48) { Mode = GameMode.Sandbox, PlayerFaction = Faction.Defender };
            var connectedHeadquarters = MustDeploy(communications, "hq", Faction.Defender, 100, 350);
            var isolatedUnit = MustDeploy(communications, "f16c", Faction.Defender, 220, 350);
            MustDeploy(communications, "r330zh", Faction.Attacker, 220, 350);
            Assert(communications.GetCommunicationJammingStatus(Faction.Defender, isolatedUnit).MapSymbolSuppressed,
                "通信干扰覆盖应使友军节点进入地图失联状态。" );
            Assert(communications.GetPlayerUnitContact(isolatedUnit) is null && !communications.IsUnitVisibleToPlayer(isolatedUnit),
                "通信受压制的友军单位不得显示为战术地图军标。" );
            Assert(communications.GetPlayerUnitContact(connectedHeadquarters) is not null,
                "通信干扰半径外的友军单位仍应显示。" );

            var counterUavOnly = new SimulationWorld(seed: 481) { Mode = GameMode.Sandbox, PlayerFaction = Faction.Defender };
            MustDeploy(counterUavOnly, "hq", Faction.Defender, 100, 350);
            var protectedFriendly = MustDeploy(counterUavOnly, "f16c", Faction.Defender, 125, 350);
            MustDeploy(counterUavOnly, "repellent_patrol", Faction.Attacker, 100, 350);
            Assert(counterUavOnly.GetTacticalDataLinkStatus(Faction.Defender, protectedFriendly).State == TacticalDataLinkState.Connected
                   && counterUavOnly.GetPlayerUnitContact(protectedFriendly) is not null,
                "反无人机/导航压制设备不得导致敌方大本营以下的有人机数据链失联。" );

            var consoleWorld = new SimulationWorld(seed: 53) { Mode = GameMode.Sandbox, IsPaused = false };
            var consoleNasams = MustDeployBatteryLauncher(consoleWorld, "nasams_component_fire_unit", "nasams_mml", Faction.Defender, 100, 350);
            var consoleRadar = consoleWorld.Units.Single(unit => unit.Definition.Id == "nasams_mpq64f1");
            var consoleTarget = MustDeploy(consoleWorld, "f16c", Faction.Attacker, 135, 350);
            Assert(consoleWorld.CanUseRadarConsole(consoleRadar), "组件化防空系统的多功能雷达应支持雷达屏控制。" );
            Assert(consoleWorld.GetRadarContacts(consoleRadar).Any(contact => contact.UnitId == consoleTarget.Id), "雷达屏应返回已探测的目标航迹。" );
            Assert(consoleWorld.SetManualTarget(consoleNasams, consoleTarget, out var consoleSelectReason), consoleSelectReason);
            Assert(consoleWorld.TryAcquireRadarLock(consoleNasams, consoleTarget, out var consoleLockReason), consoleLockReason);
            consoleWorld.Update(3.0);
            Assert(consoleWorld.CommandFire(consoleNasams, consoleTarget, out var consoleFireReason), consoleFireReason
                + $" stage={consoleNasams.RadarLockStage} acq={consoleNasams.RadarLockAcquisitionSeconds:0.###} lock={consoleNasams.RadarLockTargetId} manual={consoleNasams.ManualTargetId} "
                + $"system={consoleNasams.Definition.AirDefenseSystemId} radarTracks={string.Join(',', consoleWorld.GetRadarContacts(consoleRadar).Select(contact => contact.UnitId?.ToString() ?? contact.Key))}");
            Assert(consoleNasams.AutomaticEngagementIntent == null && consoleNasams.ManualTargetId == consoleTarget.Id,
                "仅有人工雷达选定/锁定的防空单元不得发布AI交战意图。" );
            Assert(consoleWorld.Projectiles.Any(projectile => projectile.SourceUnitId == consoleNasams.Id), "雷达屏手动发射应产生导弹。" );

            var evasion = new SimulationWorld(seed: 59) { Mode = GameMode.Sandbox, IsPaused = false };
            var evasionLauncher = MustDeployBatteryLauncher(evasion, "nasams_component_fire_unit", "nasams_mml", Faction.Defender, 100, 350);
            var evadingAircraft = MustDeploy(evasion, "f16c", Faction.Attacker, 140, 350);
            evadingAircraft.AutoControl = false;
            evasion.RefreshSensorTracksNow();
            Assert(evasion.SetManualTarget(evasionLauncher, evadingAircraft, out var evasionTargetReason), evasionTargetReason);
            Assert(evasion.TryAcquireRadarLock(evasionLauncher, evadingAircraft, out var evasionLockReason), evasionLockReason);
            for (var step = 0; step < 40 && evasionLauncher.RadarLockStage != RadarLockStage.Locked; step++)
            {
                evasion.Update(SimulationWorld.FixedSimulationStepSeconds);
            }
            Assert(evasionLauncher.RadarLockStage == RadarLockStage.Locked
                   && evasion.GetRwrThreats(evadingAircraft).Any(threat => threat.Stage == RwrThreatStage.RadarTrack),
                "防空系统必须先通过正式雷达截获/锁定流程，才能产生可触发规避的火控威胁告警。");
            var initialCountermeasures = evadingAircraft.CountermeasureCount;
            evasion.Update(.25);
            evasion.Update(.25);
            Assert(evadingAircraft.IsEvading && evadingAircraft.EvasionSpeedMultiplier < 1, "受到有效火控跟踪/锁定威胁的飞机应进入降速规避状态。" );
            Assert(evadingAircraft.CountermeasureCount == initialCountermeasures
                   && evasion.Countermeasures.All(decoy => decoy.SourceUnitId != evadingAircraft.Id),
                "PLAYER_CONTROL 飞机只响应 RWR 规避，不得由 AI 自动释放干扰弹。" );

            var exported = evasion.ExportState();
            var serialized = System.Text.Json.JsonSerializer.Serialize(exported);
            var deserialized = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(serialized);
            Assert(deserialized is not null, "状态存档应可序列化和反序列化。" );
            var restored = new SimulationWorld(seed: 61);
            Assert(restored.ImportState(deserialized!, out var restoreReason), restoreReason);
            var restoredAircraft = restored.GetUnit(evadingAircraft.Id);
            Assert(restoredAircraft is not null && restoredAircraft.CountermeasureCount == evadingAircraft.CountermeasureCount, "保存/加载应恢复飞机干扰弹状态。" );
            Assert(restored.Projectiles.Count == evasion.Projectiles.Count && restored.PlayerFaction == evasion.PlayerFaction, "保存/加载应恢复在途导弹和指挥阵营。" );

			TestExplicitCommandRootAssociationAndPersistence();
			TestCommandRootStorageTransferPersistence();
			TestCommandGroupTargetedReceiving();
			TestMixedCommandGroupManifestDeliveryAndReload();
			TestMixedManifestCancellationAndEndpointLoss();
			TestHelicopterCommandGroupMixedLogistics();
			TestCommandGroupConcurrentCompetingReload();
			TestFixedWingAirportLogisticsDelivery();
			TestCommandGroupNearbyReloadDistribution();
			TestFiniteGroundWeaponReloadQueue();
			TestFullLauncherReserveStorageAndReload();
			TestDirectPowerConnectionsAndOutage();
            BudgetMatchSelfTest.Run();
            BudgetTechnologySelfTest.Run();
            TerrainMapDocumentSelfTest.Run();

			Console.WriteLine("SELF-TEST PASSED: catalogue/model data, APP-6D/MIL-STD-2525D SIDC subset, deployment rules, fog of war, EW, radar console, countermeasures, save/load, target allocation, altitude, resupply, free-battle lock, finite launcher reserve storage/reload, direct power outage, budget purchase/ledger/refund, scenario-package mission objectives and strict/experimental sandbox loadout verified.");
            return 0;
        }
        catch (Exception exception)
        {
			Console.Error.WriteLine("SELF-TEST FAILED: " + exception);
            return 1;
		}
	}

	public static int RunMixedCommandGroupLogisticsSelfTest()
	{
		try
		{
			TestMixedCommandGroupManifestDeliveryAndReload();
			TestMixedManifestCancellationAndEndpointLoss();
			TestHelicopterCommandGroupMixedLogistics();
			TestCommandGroupConcurrentCompetingReload();
			TestFixedWingAirportLogisticsDelivery();
			Console.WriteLine("MIXED-COMMAND-GROUP-LOGISTICS SELF-TEST PASSED.");
			return 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("MIXED-COMMAND-GROUP-LOGISTICS SELF-TEST FAILED: " + exception);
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

    private static void VerifyIncomingInterceptorProtectionPriority()
    {
        var world = new SimulationWorld(seed: 20261031) { Mode = GameMode.FreeBattle };
        Unit headquarters = MustDeploy(world, "hq", Faction.Defender, 400, 350);
        Unit radarAsset = MustDeploy(world, "fps132", Faction.Defender, 401, 350);
        Unit primaryLauncher = MustDeployBatteryLauncher(world, "patriot_pac3_fire_unit",
            "patriot_m903_pac3", Faction.Defender, 400, 350);
        Unit patriotRadar = world.Units.Single(unit => unit.Faction == Faction.Defender
            && unit.Definition.Id == "patriot_mpq65");
        Unit generator = MustDeploy(world, "mep806b_generator", Faction.Defender,
            patriotRadar.X, patriotRadar.Y);
        Assert(world.TryConnectPowerSource(generator, patriotRadar, out string reason), reason);
        Assert(world.GetPowerStatus(patriotRadar).Availability == UnitPowerAvailability.Powered,
            "拦截优先级回归必须让真实 Patriot 雷达由直连电源工作，而不是注入航迹。");

        Unit[] launchers = world.Units.Where(unit => unit.Faction == Faction.Defender
                && unit.Definition.Id == "patriot_m903_pac3")
            .OrderBy(unit => unit.Id)
            .ToArray();
        Assert(launchers.Length >= 5 && launchers[0].Id == primaryLauncher.Id,
            "拦截优先级回归需要多个独立的真实发射节点。");
        foreach (Unit launcher in launchers)
            launcher.AutoControl = false;

        WeaponDefinition ballistic = DataCatalog.GetWeapon("df21");
        Assert(world.QueueBallisticLaunch(ballistic, Faction.Attacker,
            radarAsset.X + 12, radarAsset.Y, radarAsset, out reason), reason);
        Assert(world.QueueBallisticLaunch(ballistic, Faction.Attacker,
            headquarters.X + 12, headquarters.Y, headquarters, out reason), reason);
        Assert(world.QueueBallisticLaunch(ballistic, Faction.Attacker,
            primaryLauncher.X + 12, primaryLauncher.Y, primaryLauncher, out reason), reason);
        Assert(world.StartFreeBattle(out reason), reason);

        Projectile radarThreat = world.Projectiles.Single(projectile => projectile.SourceUnitId == 0
            && projectile.TargetUnitId == radarAsset.Id);
        Projectile headquartersThreat = world.Projectiles.Single(projectile => projectile.SourceUnitId == 0
            && projectile.TargetUnitId == headquarters.Id);
        Projectile selfThreat = world.Projectiles.Single(projectile => projectile.SourceUnitId == 0
            && projectile.TargetUnitId == primaryLauncher.Id);
        Assert(radarThreat.Id < headquartersThreat.Id && headquartersThreat.Id < selfThreat.Id,
            "优先级回归必须让低优先级威胁先进入实体列表，避免依赖创建顺序通过。");

        world.RefreshSensorTracksNow();
        IReadOnlyList<RadarContact> initialContacts = world.GetRadarContacts(primaryLauncher);
        Assert(new[] { radarThreat, headquartersThreat, selfThreat }.All(threat =>
                initialContacts.Any(contact => contact.ProjectileId == threat.Id && contact.IsBallistic)),
            "实际 Patriot 火控来源必须通过上电雷达扫描获得三条弹道航迹，不能读取隐藏实体列表代替传感器。");

        int[] expectedTargetProjectileIds =
        [
            selfThreat.Id,
            headquartersThreat.Id,
            headquartersThreat.Id,
            radarThreat.Id,
            radarThreat.Id
        ];
        List<(int LauncherId, int TargetProjectileId)> actualAssignments = new(expectedTargetProjectileIds.Length);
        List<Projectile> launchedInterceptors = new(expectedTargetProjectileIds.Length);
        for (int index = 0; index < expectedTargetProjectileIds.Length; index++)
        {
            Unit source = launchers[index];
            source.AutoControl = true;
            Projectile? interceptor = null;
            for (int step = 0; step < 80 && interceptor is null; step++)
            {
                world.Update(SimulationWorld.FixedSimulationStepSeconds);
                interceptor = world.Projectiles.FirstOrDefault(projectile => projectile.IsAlive
                    && projectile.Faction == Faction.Defender
                    && projectile.SourceUnitId == source.Id
                    && projectile.TargetProjectileId.HasValue);
            }
            source.AutoControl = false;
            Assert(interceptor is not null,
                $"优先级回归的 Patriot 节点 {source.Id} 未能沿真实雷达/自动交战链发射拦截弹；"
                + $"contacts={string.Join(',', world.GetRadarContacts(source).Select(contact => $"{contact.ProjectileId}/{contact.IsBallistic}"))}; "
                + $"aliveThreats={string.Join(',', world.Projectiles.Where(projectile => projectile.IsAlive
                    && projectile.SourceUnitId == 0).Select(projectile => $"{projectile.Id}->{projectile.TargetUnitId}"))}");
            actualAssignments.Add((source.Id, interceptor!.TargetProjectileId!.Value));
            launchedInterceptors.Add(interceptor);
            Assert(interceptor.TargetProjectileId == expectedTargetProjectileIds[index],
                $"来袭拦截顺序必须是自身→大本营→其他；序号={index + 1}; "
                + $"expectedProjectile={expectedTargetProjectileIds[index]}; actualProjectile={interceptor.TargetProjectileId}; "
                + $"assignments={string.Join(',', actualAssignments.Select(assignment => $"{assignment.LauncherId}->{assignment.TargetProjectileId}"))}");
        }

        Assert(actualAssignments.Select(assignment => assignment.TargetProjectileId)
                .SequenceEqual(expectedTargetProjectileIds),
            "真实防空自动发射必须按自身、大本营、其他受保护资产顺序分配威胁。");
        Console.WriteLine($"AIR-DEFENSE-THREAT-PRIORITY: radar={radarThreat.Id}; hq={headquartersThreat.Id}; self={selfThreat.Id}; "
            + $"assignments={string.Join(',', actualAssignments.Select(assignment => $"{assignment.LauncherId}->{assignment.TargetProjectileId}"))}; "
            + "sensor=PASS; PASS");
    }

    private static void VerifyThaadBallisticInterception()
    {
        var world = new SimulationWorld(seed: 20261101) { Mode = GameMode.FreeBattle };
        Unit headquarters = MustDeploy(world, "hq", Faction.Defender, 400, 350);
        AirDefenseBatteryTemplate template = DataCatalog.AirDefenseBatteryTemplates
            .Single(candidate => candidate.Id == "thaad_six_launcher_battery");
        const double batteryOffsetFromHeadquartersKm = 16.0;
        IReadOnlyList<Unit> battery = world.DeployAirDefenseBattery(template, Faction.Defender,
            headquarters.X, headquarters.Y - batteryOffsetFromHeadquartersKm, out string deployReason);
        Assert(battery.Count > 0, deployReason);
        Unit radar = battery.Single(unit => unit.Definition.Id == "tpy2");
        Unit[] launchers = battery.Where(unit => unit.Definition.Id == "thaad_battery")
            .OrderBy(unit => unit.Id)
            .ToArray();
        var battleEvents = new List<string>();
        world.LogAdded += battleEvents.Add;
        Assert(launchers.Length == 6,
            "THAAD 实战验收应部署完整六辆发射车编组。");
        foreach (Unit launcher in launchers)
            launcher.AutoControl = true;
        Assert(launchers.All(launcher => launcher.Loadout.Any(mounted =>
                mounted.Definition.Id == "thaad" && mounted.Definition.InterceptsBallistic
                && mounted.RemainingCount > 0)
                && world.GetAirDefenseBatteryStatus(launcher).CanEngage),
            "THAAD 实战验收的每辆自动发射车必须具有可用反导弹药及完整编组火控链。");

        const double launchDistanceKm = 100.0;
        double launchBearingRadians = 0.0;
        double ballisticLaunchX = headquarters.X + launchDistanceKm * Math.Cos(launchBearingRadians);
        double ballisticLaunchY = headquarters.Y + launchDistanceKm * Math.Sin(launchBearingRadians);
        Assert(world.QueueBallisticLaunch(DataCatalog.GetWeapon("df21"), Faction.Attacker,
            ballisticLaunchX, ballisticLaunchY, headquarters, out string queueReason), queueReason);
        Assert(world.StartFreeBattle(out string startReason), startReason);
        Projectile incoming = world.Projectiles.Single(projectile => projectile.SourceUnitId == 0
            && projectile.TargetUnitId == headquarters.Id);
        world.RefreshSensorTracksNow();
        bool radarTrackAcquired = world.GetRadarContacts(radar).Any(contact =>
            contact.ProjectileId == incoming.Id && contact.IsBallistic);
        HashSet<int> launcherIds = launchers.Select(launcher => launcher.Id).ToHashSet();
        Dictionary<int, Projectile> observedInterceptors = new();
        int simulatedSteps = 0;
        for (; simulatedSteps < 12000 && incoming.IsAlive && world.Outcome is null; simulatedSteps++)
        {
            world.Update(SimulationWorld.FixedSimulationStepSeconds);
            foreach (Projectile interceptor in world.Projectiles.Where(projectile =>
                         projectile.Faction == Faction.Defender
                         && launcherIds.Contains(projectile.SourceUnitId)
                         && projectile.TargetProjectileId == incoming.Id))
            {
                observedInterceptors[interceptor.Id] = interceptor;
            }
            if (simulatedSteps % 20 == 0)
            {
                radarTrackAcquired |= world.GetRadarContacts(radar).Any(contact =>
                    contact.ProjectileId == incoming.Id && contact.IsBallistic);
            }
        }

        Projectile[] interceptors = observedInterceptors.Values.OrderBy(projectile => projectile.Id).ToArray();
        Assert(radarTrackAcquired,
            $"来袭弹道导弹升至雷达可视高度后，AN/TPY-2 应建立真实航迹；"
            + $"steps={simulatedSteps}; missile=({incoming.X:0.##},{incoming.Y:0.##},{incoming.AltitudeKm:0.##}km); "
            + $"radarEmission={radar.RadarEmissionEnabled}; radarStatus={world.GetAirDefenseBatteryStatus(radar)}; "
            + $"lastScan={radar.RadarLastScanSimulationSeconds:0.##}; candidates={world.LastSensorCandidatePairCount}; "
            + $"rangeRejected={world.LastSensorRangeRejectedCount}; contacts={string.Join(',', world.GetRadarContacts(radar).Select(contact => contact.Key))}");
        Assert(incoming.TerminalReason == "intercepted",
            $"THAAD 在真实传感器/自动交战链中应击毁来袭弹道导弹；"
            + $"range={launchDistanceKm:R}km; incoming={incoming.TerminalReason ?? (incoming.IsAlive ? "alive" : "terminal")}; "
            + $"interceptors={string.Join(',', interceptors.Select(projectile =>
                $"{projectile.Id}:{projectile.TerminalReason ?? (projectile.IsAlive ? "alive" : "terminal")}:age={projectile.AgeSeconds:0.0}s"))}; "
            + $"launcherState={string.Join(';', launchers.Select(launcher =>
                $"{launcher.Id}:auto={launcher.AutoControl}:ammo={string.Join('/', launcher.Loadout.Select(mounted => $"{mounted.Definition.Id}={mounted.RemainingCount}"))}:battery={world.GetAirDefenseBatteryStatus(launcher).CanEngage}:power={world.GetPowerStatus(launcher).Availability}"))}; "
            + $"radar={radar.RadarEmissionEnabled}/{world.GetPowerStatus(radar).Availability}; autoCandidates={world.LastAutomaticProjectileCandidateCount}/{world.LastAutomaticProjectileRangeRejectedCount}; "
            + $"events={string.Join(" | ", battleEvents.TakeLast(24))}; hqHp={headquarters.HitPoints:0.##}; outcome={world.Outcome ?? "ongoing"}");
        Assert(headquarters.IsAlive,
            "THAAD 成功拦截后，大本营必须仍存活。");
        Assert(world.Outcome == "防守方胜利：全部进攻方单位与在途攻击武器均已失效。",
            $"拦截最后一枚敌方在途弹道武器后应判定防守胜利；实际={world.Outcome ?? "ongoing"}。");
        Console.WriteLine($"AIR-DEFENSE-BMD-INTERCEPT: incoming={incoming.Id}; range={launchDistanceKm:R}km; "
            + $"bearing={launchBearingRadians * (180.0 / Math.PI):0.###}deg; radar={radar.Definition.Id}; interceptors={string.Join(',', interceptors.Select(projectile =>
                $"{projectile.Id}:{projectile.TerminalReason}"))}; threat={incoming.TerminalReason}; "
            + $"hqHp={headquarters.HitPoints:0.##}; outcome={world.Outcome}; PASS");
    }

	private static void TestExplicitCommandRootAssociationAndPersistence()
	{
		var world = new SimulationWorld(seed: 2026102701) { Mode = GameMode.Sandbox, IsPaused = true };
		Unit root = MustDeploy(world, "s400_55k6e_cp", Faction.Defender, 150, 350);
		Unit search = MustDeploy(world, "s400_91n6e_search", Faction.Defender, 150.2, 350);
		Unit tracking = MustDeploy(world, "s400_92n6e_track", Faction.Defender, 150.4, 350);
		Unit launcher = MustDeploy(world, "s400_5p85te2_tel", Faction.Defender, 150.6, 350);
		Assert(world.GetCommandRoot(launcher) is null
			&& !world.AreAirDefenseComponentsInSharedCommandTopology(launcher, search)
			&& !world.GetAirDefenseBatteryStatus(launcher).CanEngage,
			"近距离、同阵营、同系统的独立部署单位不得自动加入同一防空编组。");
		Assert(world.GetCommandRootCandidates(launcher.Definition, Faction.Defender).Any(candidate => candidate.Id == root.Id),
			"Core部署选择必须列出同阵营、同系统的有效指挥根。");
		Assert(!world.TrySetCommandRootAssociation(root, root, out _)
			&& root.CommandRootUnitId is null,
			"指挥车不能把自身关联到自身。");
		Unit enemyRoot = MustDeploy(world, "s400_55k6e_cp", Faction.Attacker, 151, 350);
		Unit incompatibleRoot = MustDeploy(world, "nasams_fdc", Faction.Defender, 152, 350);
		Assert(!world.TrySetCommandRootAssociation(launcher, enemyRoot, out _)
			&& !world.TrySetCommandRootAssociation(launcher, incompatibleRoot, out _)
			&& launcher.CommandRootUnitId is null,
			"跨阵营或异系统指挥根必须被拒绝且不能留下部分关联。");
		Assert(world.TrySetCommandRootAssociation(search, root, out string reason), reason);
		Assert(world.TrySetCommandRootAssociation(tracking, root, out reason), reason);
		Assert(world.TrySetCommandRootAssociation(launcher, root, out reason), reason);
		Assert(world.GetCommandRoot(launcher)?.Id == root.Id
			&& world.GetAirDefenseBatteryStatus(launcher).CanEngage
			&& world.AreAirDefenseComponentsInSharedCommandTopology(launcher, search),
			"明确绑定指挥、搜索和跟踪节点后，既有S-400拓扑应恢复交战能力。");

		Unit? support = world.DeployWithCommandRoot(world.Catalog.GetUnit("s400_22t6e_tl"),
			Faction.Defender, 150.8, 350, root, out reason);
		Assert(support is not null && support.CommandRootUnitId == root.Id
			&& !support.AirDefenseBatteryId.HasValue,
			"单独部署保障车应由显式关系加入阵地，不伪造模板电池编号。");
		Assert(world.ConfigureLogisticsStorage(support!, 50_000.0, out reason), reason);
		Assert(!world.ConfigureLogisticsStorage(root, 10_000.0, out _)
			&& root.LogisticsStorageCapacityKg == 0.0,
			"指挥根只拥有关系，不得变成物理仓库。");
		var material = world.Catalog.LogisticsMaterials.FirstOrDefault(candidate =>
			world.CanStoreLogisticsMaterial(support!, candidate.Id));
		Assert(material is not null, "测试保障车应能接收兼容矩阵允许的真实物资。");
		Assert(world.GetCommandGroupStorageMembers(root, material!.Id).Single().Id == support!.Id
			&& world.GetCommandGroupMembers(root).Count == 5,
			"编组库存视图只能引用实际兼容仓储单位，成员总数不得复制。");

		SavedGameState saved = world.ExportState();
		var restored = new SimulationWorld(seed: 2026102702) { Mode = GameMode.Sandbox, IsPaused = true };
		Assert(restored.ImportState(saved, out reason), reason);
		Unit restoredRoot = restored.GetUnit(root.Id)!;
		Unit restoredLauncher = restored.GetUnit(launcher.Id)!;
		Assert(restored.GetCommandRoot(restoredLauncher)?.Id == restoredRoot.Id
			&& restored.GetAirDefenseBatteryStatus(restoredLauncher).CanEngage
			&& restored.GetCommandGroupStorageMembers(restoredRoot, material!.Id).Any(unit => unit.Id == support!.Id),
			"v110保存读取必须按稳定ID恢复关联和物理仓储位置。");

		SavedGameState invalid = world.ExportState();
		invalid.Units.Single(unit => unit.Id == launcher.Id).CommandRootUnitId = int.MaxValue;
		var untouched = new SimulationWorld(seed: 2026102703) { Mode = GameMode.Sandbox, IsPaused = true };
		MustDeploy(untouched, "hq", Faction.Defender, 80, 350);
		string before = System.Text.Json.JsonSerializer.Serialize(untouched.ExportState());
		Assert(!untouched.ImportState(invalid, out _)
			&& string.Equals(before, System.Text.Json.JsonSerializer.Serialize(untouched.ExportState()), StringComparison.Ordinal),
			"非法关联引用必须在修改当前世界前原子拒绝。");

		SavedGameState legacyIndependent = world.ExportState();
		legacyIndependent.Version = 108;
		legacyIndependent.CatalogContentFingerprint = world.Catalog.LegacyContentFingerprintBeforeR803DirectPower;
		legacyIndependent.LogisticsMaterialFingerprint = world.Catalog.LegacyLogisticsMaterialFingerprintBeforeR1065Mim104cPackaging;
		foreach (SavedUnitState unit in legacyIndependent.Units)
			unit.CommandRootUnitId = null;
		var restoredLegacy = new SimulationWorld(seed: 2026102704) { Mode = GameMode.Sandbox, IsPaused = true };
		Assert(restoredLegacy.ImportState(legacyIndependent, out reason), reason);
		Assert(restoredLegacy.GetCommandRoot(restoredLegacy.GetUnit(launcher.Id)!) is null,
			"v108独立部署单位迁移时不得按距离推断关联。");

		var legacyTemplateWorld = new SimulationWorld(seed: 2026102705) { Mode = GameMode.Sandbox, IsPaused = true };
		AirDefenseBatteryTemplate template = world.Catalog.AirDefenseBatteryTemplates
			.Single(candidate => candidate.Id == "s400_export_battery");
		Assert(legacyTemplateWorld.DeployAirDefenseBattery(template, Faction.Defender, 220, 350,
			out reason).Count > 0, reason);
		SavedGameState legacyTemplate = legacyTemplateWorld.ExportState();
		legacyTemplate.Version = 108;
		legacyTemplate.CatalogContentFingerprint = legacyTemplateWorld.Catalog.LegacyContentFingerprintBeforeR803DirectPower;
		legacyTemplate.LogisticsMaterialFingerprint = legacyTemplateWorld.Catalog.LegacyLogisticsMaterialFingerprintBeforeR1065Mim104cPackaging;
		foreach (SavedUnitState unit in legacyTemplate.Units)
			unit.CommandRootUnitId = null;
		var migratedTemplateWorld = new SimulationWorld(seed: 2026102706) { Mode = GameMode.Sandbox, IsPaused = true };
		Assert(migratedTemplateWorld.ImportState(legacyTemplate, out reason), reason);
		Unit migratedRoot = migratedTemplateWorld.Units.Single(unit => unit.Definition.Id == "s400_55k6e_cp");
		Unit migratedLauncher = migratedTemplateWorld.Units.First(unit => unit.Definition.Id == "s400_5p85te2_tel");
		Assert(migratedLauncher.CommandRootUnitId == migratedRoot.Id
			&& migratedTemplateWorld.GetAirDefenseBatteryStatus(migratedLauncher).CanEngage,
			"v108已有完整模板ID应保留原编组，未标记的单车仍保持未关联。");

		root.IsAlive = false;
		Assert(world.GetCommandRoot(launcher) is null
			&& world.GetCommandGroupMembers(root).Count == 0
			&& !world.GetAirDefenseBatteryStatus(launcher).CanEngage,
			"指挥根损失后，编组关系应立刻失效而不迁移或复制库存。");
	}

	private static void TestCommandRootStorageTransferPersistence()
	{
		var world = new SimulationWorld(seed: 2026102707) { Mode = GameMode.Sandbox, IsPaused = true };
		Unit root = MustDeploy(world, "s400_55k6e_cp", Faction.Defender, 100, 350);
		Unit source = world.DeployWithCommandRoot(world.Catalog.GetUnit("s400_22t6e_tl"),
			Faction.Defender, 99.8, 350, root, out string reason)!;
		Unit storage = world.DeployWithCommandRoot(world.Catalog.GetUnit("s400_22t6e_tl"),
			Faction.Defender, 100.2, 350, root, out reason)!;
		Unit carrier = MustDeploy(world, "m1075_pls", Faction.Defender, 99.8, 350);
		Assert(world.ConfigureLogisticsStorage(source, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(storage, 50_000.0, out reason), reason);
		LogisticsMaterialDefinition? material = world.Catalog.LogisticsMaterials.FirstOrDefault(candidate =>
			world.CanStoreLogisticsMaterial(source, candidate.Id)
			&& world.CanStoreLogisticsMaterial(storage, candidate.Id));
		Assert(material is not null, "来源和指挥组成员仓储必须至少共享一种真实兼容物资。");
		Assert(world.SetLogisticsStock(source, material!.Id, 2, out reason), reason);
		Assert(world.SetLogisticsStock(storage, material.Id, 1, out reason), reason);
		Assert(world.GetCommandGroupStorageMembers(root, material.Id).Count == 2
			&& world.GetAvailableCommandGroupLogisticsStock(root, material.Id) == 3,
			"编组可用库存只汇总两个成员真实仓储，不把库存复制到指挥根。");

		Assert(world.StartLogisticsTransfer(carrier, source, storage, material.Id, 1, out reason), reason);
		LogisticsTransferTask task = carrier.LogisticsTransferTask!;
		Assert(task.SourceUnitId == source.Id && task.SourceCommandRootUnitId == root.Id
			&& task.DestinationUnitId == storage.Id && task.DestinationCommandRootUnitId == root.Id
			&& world.GetAvailableLogisticsStock(storage, material.Id) == 1
			&& world.GetAvailableCommandGroupLogisticsStock(root, material.Id) == 2,
			"现有单一物流事务必须绑定实际仓储单位及其指挥根，并继续由该单位拥有库存。");

		SavedGameState saved = world.ExportState();
		Assert(saved.Version == SavedGameState.CurrentVersion
			&& saved.Version >= SavedGameState.CommandRootStorageTransferVersion,
			"根仓储事务字段必须保留在当前显式存档版本中。");
		var restored = new SimulationWorld(seed: 2026102708) { Mode = GameMode.Sandbox, IsPaused = true };
		Assert(restored.ImportState(saved, out reason), reason);
		Unit restoredRoot = restored.GetUnit(root.Id)!;
		Unit restoredStorage = restored.GetUnit(storage.Id)!;
		Unit restoredCarrier = restored.GetUnit(carrier.Id)!;
		Assert(restoredCarrier.LogisticsTransferTask?.SourceCommandRootUnitId == restoredRoot.Id
			&& restoredCarrier.LogisticsTransferTask.DestinationCommandRootUnitId == restoredRoot.Id
			&& restored.GetCommandGroupStorageMembers(restoredRoot, material.Id).Count == 2
			&& restored.GetAvailableCommandGroupLogisticsStock(restoredRoot, material.Id) == 2,
			"v110往返必须恢复根关系、成员物理库存与在途预留，且不合并库存所有权。");

		SavedGameState legacy = world.ExportState();
		legacy.Version = SavedGameState.CommandRootAssociationVersion;
		legacy.LogisticsMaterialFingerprint = world.Catalog.LegacyLogisticsMaterialFingerprintBeforeR1065Mim104cPackaging;
		foreach (SavedUnitState savedUnit in legacy.Units)
		{
			if (savedUnit.LogisticsTransferTask is SavedLogisticsTransferTask savedTask)
			{
				savedTask.SourceCommandRootUnitId = null;
				savedTask.DestinationCommandRootUnitId = null;
			}
		}
		var restoredLegacy = new SimulationWorld(seed: 2026102709) { Mode = GameMode.Sandbox, IsPaused = true };
		Assert(restoredLegacy.ImportState(legacy, out reason), reason);
		Assert(restoredLegacy.GetUnit(carrier.Id)!.LogisticsTransferTask?.SourceCommandRootUnitId == root.Id
			&& restoredLegacy.GetUnit(carrier.Id)!.LogisticsTransferTask?.DestinationCommandRootUnitId == root.Id,
			"v109迁移只可依据存档中既有的显式成员关联恢复物流根范围，不得按距离推断。");

		SavedGameState corrupt = world.ExportState();
		corrupt.Units.Single(unit => unit.Id == carrier.Id).LogisticsTransferTask!.DestinationCommandRootUnitId = int.MaxValue;
		string beforeRejectedImport = System.Text.Json.JsonSerializer.Serialize(restored.ExportState());
		Assert(!restored.ImportState(corrupt, out _)
			&& string.Equals(beforeRejectedImport, System.Text.Json.JsonSerializer.Serialize(restored.ExportState()), StringComparison.Ordinal),
			"在途根仓储交易对不存在的指挥根引用必须原子拒绝。");

		root.IsAlive = false;
		world.IsPaused = false;
		world.Update(0.1);
		Assert(task.State == LogisticsTransferState.EndpointLost && !task.CargoLoaded
			&& world.GetAvailableLogisticsStock(source, material.Id) == 2
			&& world.GetCommandGroupStorageMembers(root, material.Id).Count == 0
			&& storage.LogisticsInventory.Single(stack => stack.MaterialId == material.Id).Count == 1,
			"指挥根失效后，未装载预留应释放；成员现存货物保留在真实仓储单位且不发生隐式转移。");
	}

	private static void TestCommandGroupTargetedReceiving()
	{
		var world = new SimulationWorld(seed: 2026102713) { Mode = GameMode.Sandbox, IsPaused = true };
		Unit selectedRoot = MustDeploy(world, "s400_55k6e_cp", Faction.Defender, 100, 350);
		Unit otherRoot = MustDeploy(world, "s400_55k6e_cp", Faction.Defender, 100.1, 350);
		Unit lowCapacityStore = world.DeployWithCommandRoot(world.Catalog.GetUnit("s400_22t6e_tl"),
			Faction.Defender, 100.2, 350, selectedRoot, out string reason)!;
		Unit preferredStore = world.DeployWithCommandRoot(world.Catalog.GetUnit("m1075_pls"),
			Faction.Defender, 100.3, 350, selectedRoot, out reason)!;
		Unit incompatibleMember = world.DeployWithCommandRoot(world.Catalog.GetUnit("s400_5p85te2_tel"),
			Faction.Defender, 100.4, 350, selectedRoot, out reason)!;
		Unit adjacentGroupStore = world.DeployWithCommandRoot(world.Catalog.GetUnit("m1075_pls"),
			Faction.Defender, 100.5, 350, otherRoot, out reason)!;
		Unit source = MustDeploy(world, "m1075_pls", Faction.Defender, 99.8, 350);
		Unit carrier = MustDeploy(world, "m1075_pls", Faction.Defender, 99.8, 350);
		Assert(world.ConfigureLogisticsStorage(lowCapacityStore, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(preferredStore, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(incompatibleMember, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(adjacentGroupStore, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(source, 50_000.0, out reason), reason);

		LogisticsMaterialDefinition? material = world.Catalog.LogisticsMaterials.FirstOrDefault(candidate =>
			world.CanStoreLogisticsMaterial(source, candidate.Id)
			&& world.CanStoreLogisticsMaterial(lowCapacityStore, candidate.Id)
			&& world.CanStoreLogisticsMaterial(preferredStore, candidate.Id)
			&& !world.CanStoreLogisticsMaterial(incompatibleMember, candidate.Id)
			&& world.CanStoreLogisticsMaterial(adjacentGroupStore, candidate.Id)
			&& world.CanTransportLogisticsMaterial(carrier, candidate.Id));
		Assert(material is not null,
			"回归场景应包含源仓库、同组真实仓库与相邻另一组仓库兼容，但组内发射单元不兼容的已建模物资。");
		Assert(world.SetLogisticsStock(source, material!.Id, 3, out reason), reason);
		double oneUnitMassKg = material.MassKgPerUnit;
		Assert(world.ConfigureLogisticsStorage(lowCapacityStore, oneUnitMassKg * 0.5, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(preferredStore, oneUnitMassKg * 0.5, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(adjacentGroupStore, 50_000.0, out reason), reason);
		Assert(world.GetCommandGroupStorageMembers(selectedRoot, material.Id).Count == 2
			&& world.GetCommandGroupStorageMembers(selectedRoot, material.Id).All(unit => unit.Id != incompatibleMember.Id)
			&& world.GetCommandGroupStorageMembers(otherRoot, material.Id).Single().Id == adjacentGroupStore.Id,
			"收货候选必须按实际兼容性筛选，并以显式根严格隔离两个相邻阵地。");

		var request = new[] { new LogisticsTransferRequestLine(material.Id, 3) };
		Assert(!world.StartLogisticsTransferToCommandGroup(carrier, source, selectedRoot, request,
			out _, out _)
			&& carrier.LogisticsTransferTask is null
			&& world.GetAvailableLogisticsStock(source, material.Id) == 3,
			"组内仓库容量均不足时必须原子拒绝，不得预留来源库存或把货物存入指挥根/相邻阵地。");

		Assert(world.ConfigureLogisticsStorage(preferredStore, oneUnitMassKg * 1.25, out reason), reason);
		Assert(world.StartLogisticsTransferToCommandGroup(carrier, source, selectedRoot, request,
			out Unit? receivingStorage, out reason), reason);
		LogisticsTransferTask task = carrier.LogisticsTransferTask!;
		Assert(receivingStorage?.Id == preferredStore.Id
			&& task.DestinationUnitId == preferredStore.Id
			&& task.DestinationCommandRootUnitId == selectedRoot.Id
			&& task.Items.Single().PlannedCount == 1
			&& world.GetAvailableLogisticsStock(source, material.Id) == 2
			&& world.GetAvailableCommandGroupLogisticsStock(selectedRoot, material.Id) == 0
			&& world.GetAvailableCommandGroupLogisticsStock(otherRoot, material.Id) == 0,
			"指挥根目标必须解析为同组容量最合适的真实兼容仓库；有限容量只允许部分交付且库存只在实体仓库记账。");

		SavedGameState saved = world.ExportState();
		var restored = new SimulationWorld(seed: 2026102714) { Mode = GameMode.Sandbox, IsPaused = true };
		Assert(restored.ImportState(saved, out reason), reason);
		LogisticsTransferTask restoredTask = restored.GetUnit(carrier.Id)!.LogisticsTransferTask!;
		Assert(restoredTask.DestinationUnitId == preferredStore.Id
			&& restoredTask.DestinationCommandRootUnitId == selectedRoot.Id
			&& restoredTask.Items.Single().PlannedCount == 1
			&& restored.GetAvailableLogisticsStock(restored.GetUnit(source.Id)!, material.Id) == 2,
			"保存恢复必须保留阵地根、具体收货仓库、部分计划及来源预留，不得重选或复制库存。");

		world.IsPaused = false;
		selectedRoot.IsAlive = false;
		world.Update(0.1);
		Assert(task.State == LogisticsTransferState.EndpointLost
			&& world.GetAvailableLogisticsStock(source, material.Id) == 3
			&& preferredStore.LogisticsInventory.Count == 0,
			"指挥根在装货前失效后应结束请求并释放来源预留；既有实体库存不转移。");

		var redirectWorld = new SimulationWorld(seed: 2026102716) { Mode = GameMode.Sandbox, IsPaused = false };
		Unit initialRoot = MustDeploy(redirectWorld, "s400_55k6e_cp", Faction.Defender, 150, 350);
		Unit redirectRoot = MustDeploy(redirectWorld, "s400_55k6e_cp", Faction.Defender, 170, 350);
		Unit initialStore = redirectWorld.DeployWithCommandRoot(redirectWorld.Catalog.GetUnit("m1075_pls"),
			Faction.Defender, 150.2, 350, initialRoot, out reason)!;
		Unit redirectStore = redirectWorld.DeployWithCommandRoot(redirectWorld.Catalog.GetUnit("m1075_pls"),
			Faction.Defender, 170.2, 350, redirectRoot, out reason)!;
		Unit redirectSource = MustDeploy(redirectWorld, "m1075_pls", Faction.Defender, 100, 350);
		Unit redirectCarrier = MustDeploy(redirectWorld, "m1075_pls", Faction.Defender, 100, 350);
		Assert(redirectWorld.ConfigureLogisticsStorage(initialStore, 50_000.0, out reason), reason);
		Assert(redirectWorld.ConfigureLogisticsStorage(redirectStore, 50_000.0, out reason), reason);
		Assert(redirectWorld.ConfigureLogisticsStorage(redirectSource, 50_000.0, out reason), reason);
		Assert(redirectWorld.SetLogisticsStock(redirectSource, material.Id, 1, out reason), reason);
		Assert(redirectWorld.StartLogisticsTransferToCommandGroup(redirectCarrier, redirectSource,
			initialRoot, material.Id, 1, out Unit? firstResolvedStore, out reason), reason);
		LogisticsTransferTask redirectTask = redirectCarrier.LogisticsTransferTask!;
		Assert(firstResolvedStore?.Id == initialStore.Id, "改派回归必须先通过阵地根解析到初始实体仓库。");
		redirectWorld.Update(material.MassKgPerUnit / SimulationWorld.LogisticsHandlingRateKgPerSecond + 1.0);
		Assert(redirectTask.CargoLoaded && redirectTask.State == LogisticsTransferState.MovingToDestination,
			"阵地改派回归必须先完成有限装载，不能直接伪造运输车货物。");
		double redirectX = redirectCarrier.X;
		double redirectY = redirectCarrier.Y;
		Assert(redirectWorld.RedirectLogisticsTransferToCommandGroup(redirectCarrier, redirectRoot,
			out Unit? redirectedStore, out reason), reason);
		Assert(redirectedStore?.Id == redirectStore.Id
			&& redirectTask.DestinationUnitId == redirectStore.Id
			&& redirectTask.DestinationCommandRootUnitId == redirectRoot.Id
			&& redirectTask.CargoLoaded
			&& redirectWorld.GetLogisticsCargoMassKg(redirectCarrier) > 0.0
			&& Math.Abs(redirectCarrier.X - redirectX) < 1e-9
			&& Math.Abs(redirectCarrier.Y - redirectY) < 1e-9,
			"携货改派必须重新选择新阵地内的兼容实体仓库，且不得瞬移或改变货物所有权。");

		var receiverLossWorld = new SimulationWorld(seed: 2026102715) { Mode = GameMode.Sandbox, IsPaused = true };
		Unit lossRoot = MustDeploy(receiverLossWorld, "s400_55k6e_cp", Faction.Defender, 100, 350);
		Unit lossStorage = receiverLossWorld.DeployWithCommandRoot(receiverLossWorld.Catalog.GetUnit("m1075_pls"),
			Faction.Defender, 100.2, 350, lossRoot, out reason)!;
		Unit lossSource = MustDeploy(receiverLossWorld, "m1075_pls", Faction.Defender, 99.8, 350);
		Unit lossCarrier = MustDeploy(receiverLossWorld, "m1075_pls", Faction.Defender, 99.8, 350);
		Assert(receiverLossWorld.ConfigureLogisticsStorage(lossStorage, 50_000.0, out reason), reason);
		Assert(receiverLossWorld.ConfigureLogisticsStorage(lossSource, 50_000.0, out reason), reason);
		Assert(receiverLossWorld.SetLogisticsStock(lossSource, material.Id, 1, out reason), reason);
		Assert(receiverLossWorld.StartLogisticsTransferToCommandGroup(lossCarrier, lossSource, lossRoot,
			material.Id, 1, out Unit? lossResolvedStorage, out reason), reason);
		Assert(lossResolvedStorage?.Id == lossStorage.Id, "接收点损失测试必须命中当前物理仓储载体。");
		AssertReceiverStorageLossReleasesReservation(lossStorage, lossCarrier, lossSource,
			receiverLossWorld, material.Id);
		Console.WriteLine($"COMMAND-GROUP-RECEIVING: root={selectedRoot.Id}; physicalStore={preferredStore.Id}; otherGroupIsolated=true; incompatibleStoreRejected=true; fullRejectIsAtomic=true; partialPlan={task.Items.Single().PlannedCount}/3; saveLoad=true; loadedCargoGroupRedirect=true; noTeleport=true; rootLossReleases=true; receiverLossReleases=true; PASS");
	}

	private static void TestMixedCommandGroupManifestDeliveryAndReload()
	{
		var world = new SimulationWorld(seed: 2026111101)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit root = MustDeploy(world, "patriot_ecs_cp", Faction.Defender, 100, 350);
		Unit firstLauncher = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m903_pac3"),
			Faction.Defender, 100, 350, [new LoadoutEntry("mim104c", 2)], root, out string reason)
			?? throw new InvalidOperationException(reason);
		Unit secondLauncher = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m903_pac3"),
			Faction.Defender, 100, 350, [new LoadoutEntry("mim104c", 2)], root, out reason)
			?? throw new InvalidOperationException(reason);
		Unit store = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m985_tl"),
			Faction.Defender, 100, 350, root, out reason)
			?? throw new InvalidOperationException(reason);
		Unit source = MustDeploy(world, "m1075_pls", Faction.Defender, 100, 350);
		Unit transporter = MustDeploy(world, "m1075_pls", Faction.Defender, 100, 350);

		LogisticsMaterialDefinition pac2Material = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
		LogisticsMaterialDefinition spareParts = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.Id, LogisticsMaterialCatalog.SparePartsGram, StringComparison.OrdinalIgnoreCase));
		Assert(world.ConfigureLogisticsStorage(store, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(source, 50_000.0, out reason), reason);
		Assert(world.SetLogisticsStock(source, pac2Material.Id, 2, out reason), reason);
		Assert(world.SetLogisticsStock(source, spareParts.Id, 1, out reason), reason);
		Assert(world.TrySetLoadout(firstLauncher, [new LoadoutEntry("mim104c", 2)], out reason), reason);
		Assert(world.TrySetLoadout(secondLauncher, [new LoadoutEntry("mim104c", 2)], out reason), reason);
		firstLauncher.Loadout.Single().RemainingCount = 0;
		secondLauncher.Loadout.Single().RemainingCount = 0;
		Assert(world.CanStoreLogisticsMaterial(store, pac2Material.Id)
			&& world.CanStoreLogisticsMaterial(store, spareParts.Id)
			&& world.CanTransportLogisticsMaterial(transporter, pac2Material.Id)
			&& world.CanTransportLogisticsMaterial(transporter, spareParts.Id),
			"同一 Patriot 实体仓与 M1075 运输车必须真实支持本次导弹与维修备件，不能靠测试夹具绕过兼容矩阵。");

		LogisticsTransferRequestLine[] request =
		[
			new LogisticsTransferRequestLine(pac2Material.Id, 2),
			new LogisticsTransferRequestLine(spareParts.Id, 1)
		];
		Assert(world.StartLogisticsTransferToCommandGroup(transporter, source, root, request,
			out Unit? receivingStore, out reason), reason);
		LogisticsTransferTask task = transporter.LogisticsTransferTask!;
		Assert(receivingStore?.Id == store.Id
			&& task.DestinationUnitId == store.Id
			&& task.DestinationCommandRootUnitId == root.Id
			&& task.Items.Count == 2
			&& task.Items.Single(item => item.MaterialId == pac2Material.Id).PlannedCount == 2
			&& task.Items.Single(item => item.MaterialId == spareParts.Id).PlannedCount == 1
			&& world.GetAvailableLogisticsStock(source, pac2Material.Id) == 0
			&& world.GetAvailableLogisticsStock(source, spareParts.Id) == 0
			&& store.LogisticsInventory.Count == 0,
			"混合货单应在一个真实实体仓内规划，并分别预留两种来源库存；编组根不得成为仓库或产生重复库存。");

		SavedGameState saved = world.ExportState();
		var restored = new SimulationWorld(seed: 2026111102);
		Assert(restored.ImportState(saved, out reason), reason);
		Unit restoredRoot = restored.GetUnit(root.Id)!;
		Unit restoredStore = restored.GetUnit(store.Id)!;
		Unit restoredSource = restored.GetUnit(source.Id)!;
		Unit restoredTransporter = restored.GetUnit(transporter.Id)!;
		LogisticsTransferTask restoredTask = restoredTransporter.LogisticsTransferTask!;
		Assert(restoredTask.DestinationCommandRootUnitId == restoredRoot.Id
			&& restoredTask.DestinationUnitId == restoredStore.Id
			&& restoredTask.Items.Count == 2
			&& restoredTask.Items.Select(item => item.MaterialId).ToHashSet(StringComparer.OrdinalIgnoreCase)
				.SetEquals([pac2Material.Id, spareParts.Id])
			&& restored.GetAvailableLogisticsStock(restoredSource, pac2Material.Id) == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, spareParts.Id) == 0,
			"保存恢复必须保留整张混合货单、来源预留、物理接收仓与独立编组根。");

		restored.IsPaused = false;
		for (int step = 0; step < 240 && restoredTask.State != LogisticsTransferState.Completed; step++)
		{
			restored.Update(0.5);
		}
		Assert(restoredTask.State == LogisticsTransferState.Completed
			&& restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == pac2Material.Id).Count == 2
			&& restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == spareParts.Id).Count == 1
			&& restoredTransporter.LogisticsCargo.Count == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, pac2Material.Id) == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, spareParts.Id) == 0,
			"恢复后的运输任务必须通过正常有限装卸流程交付导弹与备件，不能瞬移、丢失或复制库存。");

		Unit restoredFirstLauncher = restored.GetUnit(firstLauncher.Id)!;
		Unit restoredSecondLauncher = restored.GetUnit(secondLauncher.Id)!;
		Assert(restored.ReloadWeaponFromCommandGroup(restoredFirstLauncher, pac2Material.Id, 1,
			out int firstQueued, out Unit? firstSourceStore, out reason)
			&& firstQueued == 1 && firstSourceStore?.Id == restoredStore.Id,
			reason);
		Assert(restored.ReloadWeaponFromCommandGroup(restoredSecondLauncher, pac2Material.Id, 1,
			out int secondQueued, out Unit? secondSourceStore, out reason)
			&& secondQueued == 1 && secondSourceStore?.Id == restoredStore.Id,
			reason);
		Assert(restored.GetAvailableLogisticsStock(restoredStore, pac2Material.Id) == 0
			&& restored.GetAvailableLogisticsStock(restoredStore, spareParts.Id) == 1
			&& restoredFirstLauncher.GroundWeaponReloadTask?.Items.Single().ReservedCount == 1
			&& restoredSecondLauncher.GroundWeaponReloadTask?.Items.Single().ReservedCount == 1,
			"两个发射架必须分别从同一物理仓库建立独立有限预留，非弹药货单行不得误计入导弹库存。");

		for (int step = 0; step < 240
			&& (restoredFirstLauncher.Loadout.Single().RemainingCount < 1
				|| restoredSecondLauncher.Loadout.Single().RemainingCount < 1); step++)
		{
			restored.Update(0.5);
		}
		Assert(restoredFirstLauncher.Loadout.Single().RemainingCount == 1
			&& restoredSecondLauncher.Loadout.Single().RemainingCount == 1
			&& restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == spareParts.Id).Count == 1
			&& restoredStore.LogisticsInventory.All(stack => stack.MaterialId != pac2Material.Id)
			&& restored.GetAvailableLogisticsStock(restoredSource, pac2Material.Id) == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, spareParts.Id) == 0,
			"两个发射架都必须经有限速率的真实装填队列各补入一枚；备件保留为独立物资且总量守恒。");

		Console.WriteLine($"MIXED-COMMAND-GROUP-MANIFEST: root={root.Id}; physicalStore={store.Id}; items=2; sourceReservation=true; saveLoad=true; delivered=true; twoLauncherReload=true; inventoryConserved=true; PASS");
	}

	private static void TestMixedManifestCancellationAndEndpointLoss()
	{
		static (SimulationWorld World, Unit Root, Unit Store, Unit Source, Unit Transporter,
			LogisticsMaterialDefinition Missile, LogisticsMaterialDefinition SpareParts,
			LogisticsTransferRequestLine[] Manifest) CreateFixture(int seed, double storeX)
		{
			var world = new SimulationWorld(seed) { Mode = GameMode.Sandbox, IsPaused = true };
			Unit root = MustDeploy(world, "patriot_ecs_cp", Faction.Defender, 100, 350);
			Unit store = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m985_tl"),
				Faction.Defender, storeX, 350, root, out string reason)
				?? throw new InvalidOperationException(reason);
			Unit source = MustDeploy(world, "m1075_pls", Faction.Defender, 100, 350);
			Unit transporter = MustDeploy(world, "m1075_pls", Faction.Defender, 100, 350);
			LogisticsMaterialDefinition missile = world.Catalog.LogisticsMaterials.Single(material =>
				string.Equals(material.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
			LogisticsMaterialDefinition spareParts = world.Catalog.LogisticsMaterials.Single(material =>
				string.Equals(material.Id, LogisticsMaterialCatalog.SparePartsGram, StringComparison.OrdinalIgnoreCase));
			Assert(world.ConfigureLogisticsStorage(store, 50_000.0, out reason), reason);
			Assert(world.ConfigureLogisticsStorage(source, 50_000.0, out reason), reason);
			Assert(world.SetLogisticsStock(source, missile.Id, 2, out reason), reason);
			Assert(world.SetLogisticsStock(source, spareParts.Id, 1, out reason), reason);
			Assert(world.CanStoreLogisticsMaterial(store, missile.Id)
				&& world.CanStoreLogisticsMaterial(store, spareParts.Id)
				&& world.CanTransportLogisticsMaterial(transporter, missile.Id)
				&& world.CanTransportLogisticsMaterial(transporter, spareParts.Id),
				"失败路径必须使用真实可收储、可运输的异类货单，而不是绕过兼容矩阵。");
			return (world, root, store, source, transporter, missile, spareParts,
				[new LogisticsTransferRequestLine(missile.Id, 2),
					new LogisticsTransferRequestLine(spareParts.Id, 1)]);
		}

		static int StackCount(IReadOnlyList<LogisticsInventoryStack> stacks, string materialId)
			=> stacks.FirstOrDefault(stack => string.Equals(stack.MaterialId, materialId,
				StringComparison.OrdinalIgnoreCase))?.Count ?? 0;

		var cancelled = CreateFixture(2026111103, 100);
		Assert(cancelled.World.StartLogisticsTransferToCommandGroup(cancelled.Transporter,
			cancelled.Source, cancelled.Root, cancelled.Manifest, out Unit? cancelReceiver, out string reason), reason);
		LogisticsTransferTask cancelledTask = cancelled.Transporter.LogisticsTransferTask!;
		Assert(cancelReceiver?.Id == cancelled.Store.Id
			&& cancelled.World.GetAvailableLogisticsStock(cancelled.Source, cancelled.Missile.Id) == 0
			&& cancelled.World.GetAvailableLogisticsStock(cancelled.Source, cancelled.SpareParts.Id) == 0,
			"取消前两行物资都必须被实际预留。");
		Assert(cancelled.World.CancelLogisticsTransfer(cancelled.Transporter, out reason), reason);
		Assert(cancelledTask.State == LogisticsTransferState.Cancelled && !cancelledTask.CargoLoaded
			&& StackCount(cancelled.Source.LogisticsInventory, cancelled.Missile.Id) == 2
			&& StackCount(cancelled.Source.LogisticsInventory, cancelled.SpareParts.Id) == 1
			&& cancelled.Transporter.LogisticsCargo.Count == 0
			&& cancelled.World.GetAvailableLogisticsStock(cancelled.Source, cancelled.Missile.Id) == 2
			&& cancelled.World.GetAvailableLogisticsStock(cancelled.Source, cancelled.SpareParts.Id) == 1,
			"取消未装货的混合任务必须同时释放每一行预留，来源实存不变且不得生成货物。");
		SavedGameState cancelledSave = cancelled.World.ExportState();
		var restoredCancelledWorld = new SimulationWorld(seed: 2026111104);
		Assert(restoredCancelledWorld.ImportState(cancelledSave, out reason), reason);
		Unit restoredCancelledCarrier = restoredCancelledWorld.GetUnit(cancelled.Transporter.Id)!;
		Unit restoredCancelledSource = restoredCancelledWorld.GetUnit(cancelled.Source.Id)!;
		Assert(restoredCancelledCarrier.LogisticsTransferTask?.State == LogisticsTransferState.Cancelled
			&& restoredCancelledCarrier.LogisticsCargo.Count == 0
			&& restoredCancelledWorld.GetAvailableLogisticsStock(restoredCancelledSource, cancelled.Missile.Id) == 2
			&& restoredCancelledWorld.GetAvailableLogisticsStock(restoredCancelledSource, cancelled.SpareParts.Id) == 1,
			"混合任务取消后的存档恢复不得重建预留、丢失实存或生成重复货物。");

		var lostSource = CreateFixture(2026111105, 100);
		Assert(lostSource.World.StartLogisticsTransferToCommandGroup(lostSource.Transporter,
			lostSource.Source, lostSource.Root, lostSource.Manifest, out _, out reason), reason);
		LogisticsTransferTask sourceLossTask = lostSource.Transporter.LogisticsTransferTask!;
		lostSource.Source.IsAlive = false;
		lostSource.World.IsPaused = false;
		lostSource.World.Update(0.5);
		Assert(sourceLossTask.State == LogisticsTransferState.EndpointLost && !sourceLossTask.CargoLoaded
			&& StackCount(lostSource.Source.LogisticsInventory, lostSource.Missile.Id) == 2
			&& StackCount(lostSource.Source.LogisticsInventory, lostSource.SpareParts.Id) == 1
			&& lostSource.Transporter.LogisticsCargo.Count == 0,
			"来源在装货前失效时，两行库存必须仍归来源所有，全部装载预留释放且货车无货。");

		var lostReceiver = CreateFixture(2026111106, 100);
		Assert(lostReceiver.World.StartLogisticsTransferToCommandGroup(lostReceiver.Transporter,
			lostReceiver.Source, lostReceiver.Root, lostReceiver.Manifest, out Unit? originalReceiver, out reason), reason);
		LogisticsTransferTask receiverLossTask = lostReceiver.Transporter.LogisticsTransferTask!;
		lostReceiver.World.IsPaused = false;
		for (int step = 0; step < 120 && !receiverLossTask.CargoLoaded; step++)
			lostReceiver.World.Update(0.5);
		Assert(receiverLossTask.CargoLoaded
			&& StackCount(lostReceiver.Transporter.LogisticsCargo, lostReceiver.Missile.Id) == 2
			&& StackCount(lostReceiver.Transporter.LogisticsCargo, lostReceiver.SpareParts.Id) == 1,
			"到货点失效用例必须先经真实有限装载使全部货单行进入货车。");
		Unit alternateReceiver = lostReceiver.World.DeployWithCommandRoot(
			lostReceiver.World.Catalog.GetUnit("patriot_m985_tl"), Faction.Defender,
			100, 350, lostReceiver.Root, out reason)
			?? throw new InvalidOperationException(reason);
		Assert(lostReceiver.World.ConfigureLogisticsStorage(alternateReceiver, 50_000.0, out reason), reason);
		originalReceiver!.IsAlive = false;
		lostReceiver.World.Update(0.5);
		Assert(receiverLossTask.State == LogisticsTransferState.Blocked && receiverLossTask.CargoLoaded
			&& StackCount(lostReceiver.Transporter.LogisticsCargo, lostReceiver.Missile.Id) == 2
			&& StackCount(lostReceiver.Transporter.LogisticsCargo, lostReceiver.SpareParts.Id) == 1
			&& StackCount(originalReceiver.LogisticsInventory, lostReceiver.Missile.Id) == 0
			&& StackCount(originalReceiver.LogisticsInventory, lostReceiver.SpareParts.Id) == 0,
			"已装货后收货仓失效必须逐行保留车载货物，不得交给失效仓或丢失货单行。");
		Assert(lostReceiver.World.RedirectLogisticsTransfer(lostReceiver.Transporter, alternateReceiver, out reason), reason);
		for (int step = 0; step < 120 && receiverLossTask.State != LogisticsTransferState.Completed; step++)
			lostReceiver.World.Update(0.5);
		Assert(receiverLossTask.State == LogisticsTransferState.Completed
			&& lostReceiver.Transporter.LogisticsCargo.Count == 0
			&& StackCount(alternateReceiver.LogisticsInventory, lostReceiver.Missile.Id) == 2
			&& StackCount(alternateReceiver.LogisticsInventory, lostReceiver.SpareParts.Id) == 1
			&& StackCount(lostReceiver.Source.LogisticsInventory, lostReceiver.Missile.Id) == 0
			&& StackCount(lostReceiver.Source.LogisticsInventory, lostReceiver.SpareParts.Id) == 0,
			"多物资货单改派后应逐行完成卸货，来源、失效仓、运输货舱与新接收仓之间保持数量守恒。");
		Console.WriteLine("MIXED-COMMAND-GROUP-FAILURE: cancelReleasesBothLines=true; cancelSaveLoad=true; sourceLossPreservesBothLines=true; destinationLossKeepsCargo=true; redirectDeliversAllLines=true; inventoryConserved=true; PASS");
	}

	private static void TestHelicopterCommandGroupMixedLogistics()
	{
		const double mapWidthKm = 200.0;
		const double mapHeightKm = 140.0;
		const double sourceXKm = 50.0;
		const double targetXKm = 58.0;
		const double centerYKm = 70.0;

		var world = new SimulationWorld(seed: 2026111401)
		{
			Mode = GameMode.Sandbox,
			PlayerFaction = Faction.Defender,
			IsPaused = true
		};
		world.SetBattlefieldSize(mapWidthKm, mapHeightKm);

		Unit root = MustDeploy(world, "patriot_ecs_cp", Faction.Defender, targetXKm, centerYKm);
		Unit launcher = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m903_pac3"),
			Faction.Defender, targetXKm, centerYKm, [new LoadoutEntry("mim104c", 2)], root, out string reason)
			?? throw new InvalidOperationException(reason);
		Unit store = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m985_tl"),
			Faction.Defender, targetXKm, centerYKm, root, out reason)
			?? throw new InvalidOperationException(reason);
		Unit source = MustDeploy(world, "m1075_pls", Faction.Defender, sourceXKm, centerYKm);

		Unit helicopter = MustDeploy(world, "ch47f", Faction.Defender, sourceXKm, centerYKm);
		helicopter.AirMission = AirMissionState.Combat;
		helicopter.DirectFlightControl = false;
		TerrainSample padTerrain = world.GetTerrainAt(helicopter.X, helicopter.Y);
		Assert(padTerrain.IsKnown, "CH-47F 测试起飞点必须有已知平坦地形。");
		helicopter.AltitudeKm = padTerrain.ElevationKm + 0.003;
		helicopter.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		helicopter.AircraftPhysics.GroundAirportId = null;
		helicopter.AircraftPhysics.VelocityXKmPerSecond = 0.0;
		helicopter.AircraftPhysics.VelocityYKmPerSecond = 0.0;
		helicopter.AircraftPhysics.VerticalVelocityKmPerSecond = 0.0;
		helicopter.AircraftPhysics.VerticalSpeedKmPerSecond = 0.0;
		helicopter.AircraftPhysics.SpeedKph = 0.0;

		LogisticsMaterialDefinition pac2Material = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
		LogisticsMaterialDefinition spareParts = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.Id, LogisticsMaterialCatalog.SparePartsGram, StringComparison.OrdinalIgnoreCase));

		Assert(world.ConfigureLogisticsStorage(store, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(source, 50_000.0, out reason), reason);
		Assert(world.SetLogisticsStock(source, pac2Material.Id, 2, out reason), reason);
		Assert(world.SetLogisticsStock(source, spareParts.Id, 1, out reason), reason);
		Assert(world.TrySetLoadout(launcher, [new LoadoutEntry("mim104c", 2)], out reason), reason);
		launcher.Loadout.Single().RemainingCount = 0;

		Assert(world.CanStoreLogisticsMaterial(store, pac2Material.Id)
			&& world.CanStoreLogisticsMaterial(store, spareParts.Id)
			&& world.CanTransportLogisticsMaterial(helicopter, pac2Material.Id)
			&& world.CanTransportLogisticsMaterial(helicopter, spareParts.Id),
			"CH-47F 与 Patriot 实体仓必须真实支持导弹与维修备件的混合运输与存储。");

		LogisticsTransferRequestLine[] request =
		[
			new LogisticsTransferRequestLine(pac2Material.Id, 2),
			new LogisticsTransferRequestLine(spareParts.Id, 1)
		];

		Assert(world.StartLogisticsTransferToCommandGroup(helicopter, source, root, request,
			out Unit? receivingStore, out reason), reason);
		LogisticsTransferTask task = helicopter.LogisticsTransferTask!;
		Assert(receivingStore?.Id == store.Id
			&& task.DestinationUnitId == store.Id
			&& task.DestinationCommandRootUnitId == root.Id
			&& task.Items.Count == 2
			&& task.Items.Single(item => item.MaterialId == pac2Material.Id).PlannedCount == 2
			&& task.Items.Single(item => item.MaterialId == spareParts.Id).PlannedCount == 1
			&& world.GetAvailableLogisticsStock(source, pac2Material.Id) == 0
			&& world.GetAvailableLogisticsStock(source, spareParts.Id) == 0
			&& store.LogisticsInventory.Count == 0,
			"CH-47F 混合货单应解析到阵地实体仓，并锁定来源预留；编组根不得成为仓库。");

		SavedGameState saved = world.ExportState();
		var restored = new SimulationWorld(seed: 2026111402);
		Assert(restored.ImportState(saved, out reason), reason);
		Unit restoredRoot = restored.GetUnit(root.Id)!;
		Unit restoredStore = restored.GetUnit(store.Id)!;
		Unit restoredSource = restored.GetUnit(source.Id)!;
		Unit restoredHelicopter = restored.GetUnit(helicopter.Id)!;
		LogisticsTransferTask restoredTask = restoredHelicopter.LogisticsTransferTask!;

		Assert(restoredTask.DestinationCommandRootUnitId == restoredRoot.Id
			&& restoredTask.DestinationUnitId == restoredStore.Id
			&& restoredTask.Items.Count == 2
			&& restoredTask.Items.Select(item => item.MaterialId).ToHashSet(StringComparer.OrdinalIgnoreCase)
				.SetEquals([pac2Material.Id, spareParts.Id])
			&& restored.GetAvailableLogisticsStock(restoredSource, pac2Material.Id) == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, spareParts.Id) == 0,
			"旋翼跨运输域混合货单在保存与恢复后必须保留整单、来源预留、实体仓目标与编组根。");

		restored.IsPaused = false;
		for (int step = 0; step < 50_000 && restoredTask.State != LogisticsTransferState.Completed; step++)
		{
			restored.Update(SimulationWorld.FixedSimulationStepSeconds);
		}

		Assert(restoredTask.State == LogisticsTransferState.Completed
			&& restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == pac2Material.Id).Count == 2
			&& restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == spareParts.Id).Count == 1
			&& restoredHelicopter.LogisticsCargo.Count == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, pac2Material.Id) == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, spareParts.Id) == 0,
			"CH-47F 旋翼机必须通过真实固定步起降与飞行将导弹和备件安全交付到阵地实体仓，数量严格守恒。");

		Unit restoredLauncher = restored.GetUnit(launcher.Id)!;
		Assert(restored.ReloadWeaponFromCommandGroup(restoredLauncher, pac2Material.Id, 1,
			out int queuedCount, out Unit? sourceStore, out reason)
			&& queuedCount == 1 && sourceStore?.Id == restoredStore.Id,
			reason);

		Assert(restored.GetAvailableLogisticsStock(restoredStore, pac2Material.Id) == 1
			&& restored.GetAvailableLogisticsStock(restoredStore, spareParts.Id) == 1
			&& restoredLauncher.GroundWeaponReloadTask?.Items.Single().ReservedCount == 1,
			"发射架从实体仓建立有限装填队列，备件不受干扰。");

		for (int step = 0; step < 240 && restoredLauncher.Loadout.Single().RemainingCount < 1; step++)
		{
			restored.Update(0.5);
		}

		Assert(restoredLauncher.Loadout.Single().RemainingCount == 1
			&& restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == pac2Material.Id).Count == 1
			&& restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == spareParts.Id).Count == 1
			&& restored.GetAvailableLogisticsStock(restoredSource, pac2Material.Id) == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, spareParts.Id) == 0,
			"发射架完成补弹，实体仓剩余 1 枚导弹和 1 份备件，全系统数量绝对守恒。");

		Console.WriteLine($"HELICOPTER-COMMAND-GROUP-LOGISTICS: root={root.Id}; physicalStore={store.Id}; helicopter={helicopter.Id}; items=2; saveLoad=true; delivered=true; reload=true; inventoryConserved=true; PASS");
	}

	private static void TestCommandGroupConcurrentCompetingReload()
	{
		var world = new SimulationWorld(seed: 2026111401) { Mode = GameMode.Sandbox, IsPaused = true };
		LogisticsMaterialDefinition pac2Material = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
		LogisticsMaterialDefinition spareParts = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.Id, LogisticsMaterialCatalog.SparePartsGram, StringComparison.OrdinalIgnoreCase));

		Unit root = MustDeploy(world, "patriot_ecs_cp", Faction.Defender, 80.0, 160.0);
		Unit launcherA = MustDeploy(world, "patriot_m903_pac3", Faction.Defender, 80.1, 160.0);
		Unit launcherB = MustDeploy(world, "patriot_m903_pac3", Faction.Defender, 80.2, 160.0);
		Assert(world.TrySetCommandRootAssociation(launcherA, root, out string reason), reason);
		Assert(world.TrySetCommandRootAssociation(launcherB, root, out reason), reason);

		Unit store = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m985_tl"),
			Faction.Defender, 80.3, 160.0, root, out reason)
			?? throw new InvalidOperationException(reason);
		Assert(world.ConfigureLogisticsStorage(store, 50_000.0, out reason), reason);

		// 设置初始库存：实体仓中仅有 1 枚 mim104c 和 1 份备件
		Assert(world.SetLogisticsStock(store, pac2Material.Id, 1, out reason), reason);
		Assert(world.SetLogisticsStock(store, spareParts.Id, 1, out reason), reason);

		Assert(world.TrySetLoadout(launcherA, [new LoadoutEntry("mim104c", 1)], out reason), reason);
		launcherA.Loadout.Single().RemainingCount = 0;
		Assert(world.TrySetLoadout(launcherB, [new LoadoutEntry("mim104c", 1)], out reason), reason);
		launcherB.Loadout.Single().RemainingCount = 0;

		Assert(world.GetAvailableLogisticsStock(store, pac2Material.Id) == 1, "初始实体仓 MIM-104C 可用库存须为 1。");
		Assert(world.GetAvailableLogisticsStock(store, spareParts.Id) == 1, "初始实体仓备件可用库存须为 1。");

		// 1. 发射架 A 申请组级装填 1 枚
		Assert(world.ReloadWeaponFromCommandGroup(launcherA, pac2Material.Id, 1,
			out int queuedA, out Unit? storeA, out reason)
			&& queuedA == 1 && storeA?.Id == store.Id,
			$"发射架 A 申请装填应成功并预留 1 枚：{reason}");
		Assert(world.GetAvailableLogisticsStock(store, pac2Material.Id) == 0,
			"发射架 A 预留后，实体仓 MIM-104C 可用库存必须递减为 0。");
		Assert(store.LogisticsInventory.Single(stack => stack.MaterialId == pac2Material.Id).Count == 1,
			"发射架 A 尚未完成装填，物理实存仍须为 1 枚。");

		// 2. 发射架 B 紧接着申请组级装填 1 枚（并发竞争）
		Assert(world.ReloadWeaponFromCommandGroup(launcherB, pac2Material.Id, 1,
			out int queuedB, out Unit? storeB, out reason)
			&& queuedB == 0 && storeB?.Id == store.Id,
			$"发射架 B 申请装填应成功加入队列但排队预留数须为 0：{reason}");
		Assert(launcherB.GroundWeaponReloadTask != null
			&& launcherB.GroundWeaponReloadTask.Items.Single().RequestedCount == 1
			&& launcherB.GroundWeaponReloadTask.Items.Single().ReservedCount == 0,
			"发射架 B 必须进入零预留等待队列，严禁透支或重复预留可用库存。");
		Assert(world.GetAvailableLogisticsStock(store, pac2Material.Id) == 0,
			"发射架 B 排队后，可用库存仍为 0，不能为负。");

		// 3. 验证存档与恢复往返（Save & Load）
		SavedGameState saved = world.ExportState();
		Assert(saved.Version == SavedGameState.CurrentVersion, "存档版本不符合预期。");
		var restored = new SimulationWorld(seed: 2026111402) { Mode = GameMode.Sandbox, IsPaused = false };
		Assert(restored.ImportState(saved, out reason), reason);

		Unit restoredRoot = restored.GetUnit(root.Id)!;
		Unit restoredStore = restored.GetUnit(store.Id)!;
		Unit restoredLauncherA = restored.GetUnit(launcherA.Id)!;
		Unit restoredLauncherB = restored.GetUnit(launcherB.Id)!;

		Assert(restoredLauncherA.GroundWeaponReloadTask?.Items.Single().ReservedCount == 1
			&& restoredLauncherB.GroundWeaponReloadTask?.Items.Single().ReservedCount == 0
			&& restored.GetAvailableLogisticsStock(restoredStore, pac2Material.Id) == 0
			&& restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == pac2Material.Id).Count == 1,
			"存档恢复后，并发竞争排队状态（A 预留 1 枚、B 预留 0 枚、实存 1 枚、可用 0）必须完全一致。");

		// 4. 推进时间步，让发射架 A 完成装填
		restored.IsPaused = false;
		for (int step = 0; step < 240 && restoredLauncherA.Loadout.Single().RemainingCount < 1; step++)
		{
			restored.Update(0.5);
		}

		Assert(restoredLauncherA.Loadout.Single().RemainingCount == 1,
			"发射架 A 必须在工时推进后完成 1 枚导弹装填。");
		Assert(restoredLauncherB.Loadout.Single().RemainingCount == 0,
			"发射架 B 在无实存时必须保持载弹为 0，严禁虚空装填。");
		Assert(restoredStore.LogisticsInventory.All(stack => stack.MaterialId != pac2Material.Id || stack.Count == 0),
			"发射架 A 装填完成后，实体仓物理实存扣减为 0。");
		Assert(restoredLauncherB.GroundWeaponReloadTask?.State == GroundWeaponReloadState.Paused
			&& restoredLauncherB.GroundWeaponReloadTask.Items.Single().ReservedCount == 0,
			"发射架 B 的任务应转为暂停等待状态，预留量仍为 0。");

		// 验证当前弹药数量严格守恒（发射架 A: 1, 发射架 B: 0, 实体仓: 0，总数 1）
		int currentTotalPac2 = restoredLauncherA.Loadout.Single().RemainingCount
			+ restoredLauncherB.Loadout.Single().RemainingCount
			+ (restoredStore.LogisticsInventory.FirstOrDefault(s => s.MaterialId == pac2Material.Id)?.Count ?? 0);
		Assert(currentTotalPac2 == 1, $"第一阶段弹药总数必须等于初始库存 1 枚，当前为 {currentTotalPac2}。");
		Assert(restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == spareParts.Id).Count == 1,
			"备件物资未受弹药消耗干扰，保持 1 份。");

		// 5. 向实体仓补入 1 枚 MIM-104C，验证发射架 B 自动捕捉并完成装填
		Assert(restored.SetLogisticsStock(restoredStore, pac2Material.Id, 1, out reason), reason);
		Assert(restored.GetAvailableLogisticsStock(restoredStore, pac2Material.Id) == 1,
			"补充后实体仓 MIM-104C 可用库存应为 1。");

		for (int step = 0; step < 240 && restoredLauncherB.Loadout.Single().RemainingCount < 1; step++)
		{
			restored.Update(0.5);
		}

		Assert(restoredLauncherB.Loadout.Single().RemainingCount == 1,
			"实体仓到货后，排队等待的发射架 B 必须自动获取可用库存并完成装填。");
		Assert(restoredLauncherB.GroundWeaponReloadTask?.State == GroundWeaponReloadState.Completed,
			"发射架 B 的装填任务必须转为 Completed。");
		Assert(restoredStore.LogisticsInventory.All(stack => stack.MaterialId != pac2Material.Id || stack.Count == 0),
			"发射架 B 装填完成后，实体仓中的补入弹药实存再次扣除为 0。");

		// 最终守恒性断言（发射架 A: 1, 发射架 B: 1, 实体仓: 0，总计 2 枚）
		int finalTotalPac2 = restoredLauncherA.Loadout.Single().RemainingCount
			+ restoredLauncherB.Loadout.Single().RemainingCount
			+ (restoredStore.LogisticsInventory.FirstOrDefault(s => s.MaterialId == pac2Material.Id)?.Count ?? 0);
		Assert(finalTotalPac2 == 2, $"最终全系统弹药总数必须严格等于 2 枚（初始 1 + 补充 1），当前为 {finalTotalPac2}。");
		Assert(restoredStore.LogisticsInventory.Single(stack => stack.MaterialId == spareParts.Id).Count == 1,
			"备件物资全程完整保留，总量守恒。");

		Console.WriteLine($"COMMAND-GROUP-CONCURRENT-COMPETING-RELOAD: root={root.Id}; physicalStore={store.Id}; launcherA={launcherA.Id}; launcherB={launcherB.Id}; initialStock=1; queuedA=1; queuedB=0; firstReloadDone=true; secondWaited=true; resupply=1; secondReloadDone=true; inventoryConserved=true; PASS");
	}

	private static void TestFixedWingAirportLogisticsDelivery()
	{
		const double mapWidthKm = 200.0;
		const double mapHeightKm = 140.0;
		const double sourceXKm = 50.0;
		const double targetXKm = 75.0;
		const double centerYKm = 70.0;

		var world = new SimulationWorld(seed: 2026111403)
		{
			Mode = GameMode.Sandbox,
			PlayerFaction = Faction.Defender,
			IsPaused = true
		};
		world.SetBattlefieldSize(mapWidthKm, mapHeightKm);

		Unit airportA = MustDeploy(world, "airport", Faction.Defender, sourceXKm, centerYKm);
		Unit airportB = MustDeploy(world, "airport", Faction.Defender, targetXKm, centerYKm);

		Assert(world.ConfigureLogisticsStorage(airportA, 500_000.0, out string reason), reason);
		Assert(world.ConfigureLogisticsStorage(airportB, 500_000.0, out reason), reason);

		LogisticsMaterialDefinition pac2Material = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
		LogisticsMaterialDefinition spareParts = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.Id, LogisticsMaterialCatalog.SparePartsGram, StringComparison.OrdinalIgnoreCase));

		Assert(world.SetLogisticsStock(airportA, pac2Material.Id, 4, out reason), reason);
		Assert(world.SetLogisticsStock(airportA, spareParts.Id, 2, out reason), reason);

		Unit c130 = MustDeploy(world, "c130j30", Faction.Defender, sourceXKm, centerYKm);
		c130.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		c130.AircraftPhysics.GroundAirportId = airportA.Id;
		c130.AirMission = AirMissionState.Combat;
		c130.DirectFlightControl = false;
		TerrainSample terrainA = world.GetTerrainAt(airportA.X, airportA.Y);
		Assert(terrainA.IsKnown, "来源机场跑道必须有已知平坦地形。");
		c130.AltitudeKm = terrainA.ElevationKm + 0.01;

		Assert(world.CanStoreLogisticsMaterial(airportA, pac2Material.Id)
			&& world.CanStoreLogisticsMaterial(airportA, spareParts.Id)
			&& world.CanStoreLogisticsMaterial(airportB, pac2Material.Id)
			&& world.CanStoreLogisticsMaterial(airportB, spareParts.Id)
			&& world.CanTransportLogisticsMaterial(c130, pac2Material.Id)
			&& world.CanTransportLogisticsMaterial(c130, spareParts.Id),
			"C-130J-30 战术运输机与来源/目标机场必须符合通用物资兼容矩阵。");

		LogisticsTransferRequestLine[] request =
		[
			new LogisticsTransferRequestLine(pac2Material.Id, 2),
			new LogisticsTransferRequestLine(spareParts.Id, 1)
		];

		Assert(world.StartLogisticsTransfer(c130, airportA, airportB, request, out reason), reason);
		LogisticsTransferTask task = c130.LogisticsTransferTask!;
		Assert(task.State == LogisticsTransferState.Loading
			&& task.Items.Count == 2
			&& task.Items.Single(line => line.MaterialId == pac2Material.Id).PlannedCount == 2
			&& task.Items.Single(line => line.MaterialId == spareParts.Id).PlannedCount == 1
			&& world.GetAvailableLogisticsStock(airportA, pac2Material.Id) == 2
			&& world.GetAvailableLogisticsStock(airportA, spareParts.Id) == 1,
			"固定翼机场转运任务启动后，来源机场必须按货单逐行原子性锁定可用预留。");

		// 在 Loading 装载过程中验证存读档往返（Save & Load）
		SavedGameState saved = world.ExportState();
		Assert(saved.Version == SavedGameState.CurrentVersion, "存档版本不符合预期。");
		var restored = new SimulationWorld(seed: 2026111404) { Mode = GameMode.Sandbox, IsPaused = true };
		Assert(restored.ImportState(saved, out reason), reason);

		Unit restoredC130 = restored.GetUnit(c130.Id) ?? throw new InvalidOperationException("恢复世界找不到 C-130J-30。");
		Unit restoredAirportA = restored.GetUnit(airportA.Id) ?? throw new InvalidOperationException("恢复世界找不到机场 A。");
		Unit restoredAirportB = restored.GetUnit(airportB.Id) ?? throw new InvalidOperationException("恢复世界找不到机场 B。");
		LogisticsTransferTask restoredTask = restoredC130.LogisticsTransferTask
			?? throw new InvalidOperationException("恢复世界 C-130 缺少活动物流任务。");

		Assert(restoredTask.State == LogisticsTransferState.Loading
			&& restoredTask.Items.Count == 2
			&& restoredTask.Items.Single(line => line.MaterialId == pac2Material.Id).PlannedCount == 2
			&& restoredTask.Items.Single(line => line.MaterialId == spareParts.Id).PlannedCount == 1
			&& restored.GetAvailableLogisticsStock(restoredAirportA, pac2Material.Id) == 2
			&& restored.GetAvailableLogisticsStock(restoredAirportA, spareParts.Id) == 1
			&& restoredC130.AircraftPhysics.GroundAirportId == restoredAirportA.Id
			&& restoredC130.AircraftPhysics.GroundState == AircraftGroundState.Parked,
			"存档恢复后，装载中货单、跑道停靠状态及逐行预留必须完全保留。");

		// 推进仿真步进，执行真实起飞、巡航机动、进近、下滑着陆与卸载交付
		restored.IsPaused = false;
		for (int step = 0; step < 10000 && restoredTask.State != LogisticsTransferState.Completed; step++)
		{
			restored.Update(0.1);
		}

		Assert(restoredTask.State == LogisticsTransferState.Completed
			&& restoredC130.AircraftPhysics.GroundState == AircraftGroundState.Parked
			&& restoredC130.AircraftPhysics.GroundAirportId == restoredAirportB.Id
			&& restoredC130.LogisticsCargo.Count == 0,
			"C-130J-30 必须完成真实起飞滑跑、巡航、目标机场进近与着陆，并在安全停靠后完成卸载。");

		Assert(restoredAirportB.LogisticsInventory.Single(stack => stack.MaterialId == pac2Material.Id).Count == 2
			&& restoredAirportB.LogisticsInventory.Single(stack => stack.MaterialId == spareParts.Id).Count == 1
			&& restoredAirportA.LogisticsInventory.Single(stack => stack.MaterialId == pac2Material.Id).Count == 2
			&& restoredAirportA.LogisticsInventory.Single(stack => stack.MaterialId == spareParts.Id).Count == 1,
			"目标机场应精确入库 2 枚导弹与 1 份备件，来源机场实存对应扣除。");

		// 验证全系统数量严格守恒
		int totalPac2 = (restoredAirportA.LogisticsInventory.FirstOrDefault(s => s.MaterialId == pac2Material.Id)?.Count ?? 0)
			+ (restoredAirportB.LogisticsInventory.FirstOrDefault(s => s.MaterialId == pac2Material.Id)?.Count ?? 0)
			+ (restoredC130.LogisticsCargo.FirstOrDefault(s => s.MaterialId == pac2Material.Id)?.Count ?? 0);
		int totalSpares = (restoredAirportA.LogisticsInventory.FirstOrDefault(s => s.MaterialId == spareParts.Id)?.Count ?? 0)
			+ (restoredAirportB.LogisticsInventory.FirstOrDefault(s => s.MaterialId == spareParts.Id)?.Count ?? 0)
			+ (restoredC130.LogisticsCargo.FirstOrDefault(s => s.MaterialId == spareParts.Id)?.Count ?? 0);

		Assert(totalPac2 == 4 && totalSpares == 2, $"全系统弹药与备件总量严格守恒（弹药={totalPac2}/4, 备件={totalSpares}/2）。");

		Console.WriteLine($"FIXED-WING-AIRPORT-LOGISTICS: carrier={c130.Id}; sourceAirport={airportA.Id}; destAirport={airportB.Id}; items=2; saveLoad=true; takeoffLanding=true; delivered=true; inventoryConserved=true; PASS");
	}

	private static void TestCommandGroupNearbyReloadDistribution()
	{
		var preferenceWorld = new SimulationWorld(seed: 2026102716) { Mode = GameMode.Sandbox, IsPaused = true };
		Unit preferenceRoot = MustDeploy(preferenceWorld, "patriot_ecs_cp", Faction.Defender, 80, 160);
		Unit preferenceReceiver = MustDeploy(preferenceWorld, "patriot_m903_pac3", Faction.Defender, 80.1, 160);
		Assert(preferenceWorld.TrySetCommandRootAssociation(preferenceReceiver, preferenceRoot, out string preferenceReason), preferenceReason);
		Unit? nearerPartialStore = preferenceWorld.DeployWithCommandRoot(preferenceWorld.Catalog.GetUnit("patriot_m985_tl"),
			Faction.Defender, 80.2, 160, preferenceRoot, out preferenceReason);
		Unit? fartherCompleteStore = preferenceWorld.DeployWithCommandRoot(preferenceWorld.Catalog.GetUnit("patriot_m985_tl"),
			Faction.Defender, 80.5, 160, preferenceRoot, out preferenceReason);
		Assert(nearerPartialStore != null && fartherCompleteStore != null, preferenceReason);
		LogisticsMaterialDefinition preferenceMaterial = preferenceWorld.Catalog.LogisticsMaterials.Single(item =>
			string.Equals(item.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
		Assert(preferenceWorld.TrySetLoadout(preferenceReceiver, [new LoadoutEntry("mim104c", 2)], out preferenceReason), preferenceReason);
		preferenceReceiver.Loadout.Single().RemainingCount = 0;
		Assert(preferenceWorld.ConfigureLogisticsStorage(nearerPartialStore!, 50_000.0, out preferenceReason), preferenceReason);
		Assert(preferenceWorld.ConfigureLogisticsStorage(fartherCompleteStore!, 150_000.0, out preferenceReason), preferenceReason);
		Assert(preferenceWorld.SetLogisticsStock(nearerPartialStore!, preferenceMaterial.Id, 1, out preferenceReason), preferenceReason);
		Assert(preferenceWorld.SetLogisticsStock(fartherCompleteStore!, preferenceMaterial.Id, 2, out preferenceReason), preferenceReason);
		Assert(preferenceWorld.ReloadWeaponFromCommandGroup(preferenceReceiver, preferenceMaterial.Id, 2,
			out int preferredQueued, out Unit? preferredSource, out preferenceReason)
			&& preferredQueued == 2 && preferredSource?.Id == fartherCompleteStore!.Id
			&& preferenceReceiver.GroundWeaponReloadTask?.Items.Single().ReservedCount == 2
			&& preferenceWorld.GetAvailableLogisticsStock(nearerPartialStore!, preferenceMaterial.Id) == 1
			&& preferenceWorld.GetAvailableLogisticsStock(fartherCompleteStore!, preferenceMaterial.Id) == 0,
			"同组中近仓只有部分弹药而较远仓可满足整笔请求时，必须优先保留远仓足量库存，近仓不得被部分预留。");
		Console.WriteLine("COMMAND-GROUP-RELOAD-SOURCE-PREFERENCE: nearerPartial=1; fartherComplete=2; selectedFarther=true; PASS");

		var world = new SimulationWorld(seed: 2026102714) { Mode = GameMode.Sandbox, IsPaused = true };
		Unit root = MustDeploy(world, "patriot_ecs_cp", Faction.Defender, 80, 160);
		Unit adjacentRoot = MustDeploy(world, "patriot_ecs_cp", Faction.Defender, 80.3, 160);
		Unit receiver = MustDeploy(world, "patriot_m903_pac3", Faction.Defender, 80.1, 160);
		Unit competingReceiver = MustDeploy(world, "patriot_m903_pac3", Faction.Defender, 80.12, 160);
		Unit distantReceiver = MustDeploy(world, "patriot_m903_pac3", Faction.Defender, 82.7, 160);
		Assert(world.TrySetCommandRootAssociation(receiver, root, out string reason), reason);
		Assert(world.TrySetCommandRootAssociation(competingReceiver, root, out reason), reason);
		Assert(world.TrySetCommandRootAssociation(distantReceiver, root, out reason), reason);
		Unit? groupStore = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m985_tl"),
			Faction.Defender, 80.2, 160, root, out reason);
		Unit? highCapacityStore = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m985_tl"),
			Faction.Defender, 80.5, 160, root, out reason);
		Unit? adjacentStore = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m985_tl"),
			Faction.Defender, 80.21, 160, adjacentRoot, out reason);
		Unit logisticsSource = MustDeploy(world, "m1075_pls", Faction.Defender, 79.4, 160);
		Unit transporter = MustDeploy(world, "m1075_pls", Faction.Defender, 79.4, 160);
		Assert(groupStore != null && highCapacityStore != null && adjacentStore != null, reason);
		LogisticsMaterialDefinition material = world.Catalog.LogisticsMaterials.Single(item =>
			string.Equals(item.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
		foreach (Unit launcher in new[] { receiver, competingReceiver, distantReceiver })
		{
			Assert(world.TrySetLoadout(launcher, [new LoadoutEntry("mim104c", 2)], out reason), reason);
			foreach (MountedWeapon mounted in launcher.Loadout)
				mounted.RemainingCount = 0;
		}
		Assert(world.ConfigureLogisticsStorage(groupStore!, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(highCapacityStore!, 150_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(adjacentStore!, 50_000.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(logisticsSource, 50_000.0, out reason), reason);
		Assert(world.SetLogisticsStock(groupStore!, material.Id, 1, out reason), reason);
		Assert(world.SetLogisticsStock(adjacentStore!, material.Id, 1, out reason), reason);
		Assert(world.SetLogisticsStock(logisticsSource, material.Id, 1, out reason), reason);

		Assert(world.ReloadWeaponFromCommandGroup(receiver, material.Id, 2,
			out int queuedCount, out Unit? selectedStorage, out reason)
			&& queuedCount == 1 && selectedStorage?.Id == groupStore!.Id,
			reason);
		GroundWeaponReloadTask task = receiver.GroundWeaponReloadTask!;
		Assert(task.SourceStorageUnitId == groupStore!.Id
			&& groupStore.LogisticsInventory.Single(stack => stack.MaterialId == material.Id).Count == 1
			&& world.GetAvailableLogisticsStock(groupStore, material.Id) == 0
			&& world.GetAvailableLogisticsStock(adjacentStore!, material.Id) == 1
			&& task.Items.Single().RequestedCount == 2
			&& task.Items.Single().ReservedCount == 1,
			"近距离组级申请须选中真实仓库，保留完整缺弹需求并只预留现有数量；邻组库存不得混入或复制。" );
		Assert(world.ReloadWeaponFromCommandGroup(competingReceiver, material.Id, 1,
			out int competingQueuedCount, out Unit? competingStorage, out reason)
			&& competingQueuedCount == 0 && competingStorage != null
			&& world.GetCommandGroupStorageMembers(root, material.Id).Any(storage => storage.Id == competingStorage.Id)
			&& competingReceiver.GroundWeaponReloadTask?.SourceStorageUnitId == competingStorage.Id
			&& competingReceiver.GroundWeaponReloadTask.Items.Single().ReservedCount == 0
			&& world.GetAvailableLogisticsStock(adjacentStore!, material.Id) == 1,
			"同组第二名成员只能从本组真实仓库建立零库存等待申请，不能重复预留；相邻阵地的实弹不得串组。" );
		Assert(world.CancelGroundWeaponReload(competingReceiver, out reason), reason);
		Assert(world.ReloadWeaponFromCommandGroup(distantReceiver, material.Id, 1,
			out int distantQueuedCount, out Unit? distantStorage, out reason)
			&& distantQueuedCount == 0 && distantStorage?.Id == highCapacityStore!.Id
			&& distantReceiver.GroundWeaponReloadTask?.State == GroundWeaponReloadState.Paused
			&& distantReceiver.GroundWeaponReloadTask.Items.Single().ReservedCount == 0,
			"超出作业半径时申请只能暂停等待，不得隔空预留或装填。" );
		Assert(world.CancelGroundWeaponReload(distantReceiver, out reason), reason);
		competingReceiver.Loadout.Single().RemainingCount = 1;
		distantReceiver.Loadout.Single().RemainingCount = 1;

		world.IsPaused = false;
		world.Update(.25);
		Assert(task.State == GroundWeaponReloadState.Loading
			&& task.Items.Single().ProgressKg > 0.0
			&& receiver.Loadout.Single().RemainingCount == 0
			&& groupStore.LogisticsInventory.Single(stack => stack.MaterialId == material.Id).Count == 1,
			"装填申请必须经过有限吞吐；部分工时期间物理库存与挂载弹药保持未结算。" );
		groupStore.X = 82.5;
		world.Update(.05);
		Assert(task.State == GroundWeaponReloadState.Paused
			&& task.Items.Single().ReservedCount == 1
			&& world.GetAvailableLogisticsStock(groupStore, material.Id) == 0,
			"仓库离开本地范围后任务应暂停并保留预留，不得隔空继续装填。" );
		groupStore.X = 80.2;
		world.Update(.05);
		Assert(task.State == GroundWeaponReloadState.Loading,
			"实体仓库返回有效范围后，暂停的有限装填任务应恢复。" );

		SavedGameState saved = world.ExportState();
		Assert(saved.Version == SavedGameState.CurrentVersion
			&& saved.Units.Single(unit => unit.Id == receiver.Id).GroundWeaponReloadTask?.SourceStorageUnitId == groupStore.Id,
			"组级实体仓库来源必须和逐弹进度一起持久化。" );
		var restored = new SimulationWorld(seed: 2026102715) { Mode = GameMode.Sandbox, IsPaused = false };
		Assert(restored.ImportState(saved, out reason), reason);
		Unit restoredReceiver = restored.GetUnit(receiver.Id)!;
		Unit restoredStore = restored.GetUnit(groupStore.Id)!;
		Assert(restoredReceiver.GroundWeaponReloadTask?.SourceStorageUnitId == restoredStore.Id
			&& restored.GetAvailableLogisticsStock(restoredStore, material.Id) == 0,
			"加载恢复后必须保留同一物理库存所有者和未完成预留。" );
		var sourceLossWorld = new SimulationWorld(seed: 2026102717)
			{ Mode = GameMode.Sandbox, IsPaused = false };
		Assert(sourceLossWorld.ImportState(saved, out reason), reason);
		Unit sourceLossReceiver = sourceLossWorld.GetUnit(receiver.Id)!;
		Unit sourceLossStore = sourceLossWorld.GetUnit(groupStore.Id)!;
		sourceLossStore.IsAlive = false;
		sourceLossWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		GroundWeaponReloadTask? sourceLossTask = sourceLossReceiver.GroundWeaponReloadTask;
		Assert(sourceLossTask is { State: GroundWeaponReloadState.Cancelled }
			&& sourceLossTask.Items.Single().ReservedCount == 0
			&& sourceLossReceiver.Loadout.Single().RemainingCount == 0,
			"实体仓库损失须取消其未完成装填、清除预留且不得生成挂载弹药；仓储随平台损失由现有损毁规则处理。" );
		Unit carrier = world.GetUnit(transporter.Id)!;
		Unit source = world.GetUnit(logisticsSource.Id)!;
		Assert(world.StartLogisticsTransferToCommandGroup(carrier, source, root, material.Id, 1,
			out Unit? selectedDeliveryStore, out reason), reason);
		Assert(selectedDeliveryStore?.Id == groupStore.Id
			&& carrier.LogisticsTransferTask?.DestinationUnitId == groupStore.Id,
			"指挥根收货应优先选中能在作业半径内满足活动装填申请的实体仓库，即使组内另有更大空仓。" );
		Unit restoredRoot = restored.GetUnit(root.Id)!;
		Unit restoredCarrier = restored.GetUnit(transporter.Id)!;
		Unit restoredSource = restored.GetUnit(logisticsSource.Id)!;
		Assert(restored.StartLogisticsTransferToCommandGroup(restoredCarrier, restoredSource,
			restoredRoot, material.Id, 1, out Unit? restoredDeliveryStore, out reason), reason);
		Assert(restoredDeliveryStore?.Id == restoredStore.Id,
			"存档恢复后组级需求优先级与实体仓库选择必须保持一致。" );
		for (int step = 0; step < 16000
			&& (task.IsActive || restoredReceiver.GroundWeaponReloadTask?.IsActive == true
				|| carrier.LogisticsTransferTask?.IsActive == true
				|| restoredCarrier.LogisticsTransferTask?.IsActive == true); step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			restored.Update(SimulationWorld.FixedSimulationStepSeconds);
		}
		Assert(task.State == GroundWeaponReloadState.Completed
			&& restoredReceiver.GroundWeaponReloadTask?.State == GroundWeaponReloadState.Completed
			&& carrier.LogisticsTransferTask?.State == LogisticsTransferState.Completed
			&& restoredCarrier.LogisticsTransferTask?.State == LogisticsTransferState.Completed
			&& receiver.Loadout.Single().RemainingCount == 2
			&& restoredReceiver.Loadout.Single().RemainingCount == 2
			&& groupStore.LogisticsInventory.Where(stack => stack.MaterialId == material.Id).Sum(stack => stack.Count) == 0
			&& restoredStore.LogisticsInventory.Where(stack => stack.MaterialId == material.Id).Sum(stack => stack.Count) == 0
			&& world.GetAvailableLogisticsStock(source, material.Id) == 0
			&& restored.GetAvailableLogisticsStock(restoredSource, material.Id) == 0,
			"实货经既有物流运输抵达唯一实体仓库后，有限装填逐枚扣库；原世界与恢复世界守恒一致。" );
		var sufficientStockWorld = new SimulationWorld(seed: 2026102718)
			{ Mode = GameMode.Sandbox, IsPaused = true };
		Unit sufficientRoot = MustDeploy(sufficientStockWorld, "patriot_ecs_cp", Faction.Defender, 80, 160);
		Unit sufficientReceiver = MustDeploy(sufficientStockWorld, "patriot_m903_pac3", Faction.Defender, 80.1, 160);
		Assert(sufficientStockWorld.TrySetCommandRootAssociation(sufficientReceiver, sufficientRoot, out reason), reason);
		Unit partialStockStore = sufficientStockWorld.DeployWithCommandRoot(
			sufficientStockWorld.Catalog.GetUnit("patriot_m985_tl"), Faction.Defender,
			80.11, 160, sufficientRoot, out reason)!;
		Unit completeStockStore = sufficientStockWorld.DeployWithCommandRoot(
			sufficientStockWorld.Catalog.GetUnit("patriot_m985_tl"), Faction.Defender,
			80.5, 160, sufficientRoot, out reason)!;
		Assert(sufficientStockWorld.TrySetLoadout(sufficientReceiver,
			[new LoadoutEntry("mim104c", 2)], out reason), reason);
		sufficientReceiver.Loadout.Single().RemainingCount = 0;
		Assert(sufficientStockWorld.ConfigureLogisticsStorage(partialStockStore, 50_000.0, out reason), reason);
		Assert(sufficientStockWorld.ConfigureLogisticsStorage(completeStockStore, 50_000.0, out reason), reason);
		Assert(sufficientStockWorld.SetLogisticsStock(partialStockStore, material.Id, 1, out reason), reason);
		Assert(sufficientStockWorld.SetLogisticsStock(completeStockStore, material.Id, 2, out reason), reason);
		Assert(sufficientStockWorld.ReloadWeaponFromCommandGroup(sufficientReceiver, material.Id, 2,
			out int completeQueuedCount, out Unit? completeSource, out reason), reason);
		Assert(completeQueuedCount == 2 && completeSource?.Id == completeStockStore.Id
			&& sufficientReceiver.GroundWeaponReloadTask?.SourceStorageUnitId == completeStockStore.Id
			&& sufficientReceiver.GroundWeaponReloadTask.Items.Single().ReservedCount == 2
			&& sufficientStockWorld.GetAvailableLogisticsStock(partialStockStore, material.Id) == 1
			&& sufficientStockWorld.GetAvailableLogisticsStock(completeStockStore, material.Id) == 0,
			"同组装填范围内存在足量实存时，应选择能满足完整申请的仓库，而不是优先锁定更近的部分库存并等待补货。" );
		Console.WriteLine($"COMMAND-GROUP-NEARBY-RELOAD: root={root.Id}; receiver={receiver.Id}; physicalStore={groupStore.Id}; demandTargeting=true; distanceLimited=true; concurrentReservation=true; adjacentGroupIsolated=true; logisticsAndReloadSaveLoad=true; finiteRate=true; inventoryConserved=true; PASS");
	}

	private static void AssertReceiverStorageLossReleasesReservation(Unit storage, Unit carrier, Unit source,
		SimulationWorld world, string materialId)
	{
		storage.IsAlive = false;
		world.IsPaused = false;
		world.Update(0.1);
		Assert(carrier.LogisticsTransferTask?.State == LogisticsTransferState.EndpointLost
			&& world.GetAvailableLogisticsStock(source, materialId) == 1,
			"实际接收仓库失效后须释放尚未装载的来源预留，不能继续指向失效位置。");
	}

	private static void TestFiniteGroundWeaponReloadQueue()
	{
		var world = new SimulationWorld(seed: 2026102711)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit launcher = MustDeployBatteryLauncher(world, "patriot_pac3_fire_unit",
			"patriot_m903_pac3", Faction.Defender, 200, 350);
		Assert(world.TrySetLoadout(launcher, [new LoadoutEntry("mim104c", 2)], out string reason), reason);
		LogisticsMaterialDefinition material = world.Catalog.LogisticsMaterials.Single(item =>
			string.Equals(item.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
		Assert(world.ConfigureLogisticsStorage(launcher,
			material.MassKgPerUnit * 2 + 10, out reason), reason);
		Assert(world.SetLogisticsStock(launcher, material.Id, 2, out reason), reason);
		foreach (MountedWeapon mounted in launcher.Loadout)
			mounted.RemainingCount = 0;

		Assert(world.ReloadWeaponFromInventory(launcher, material.Id, 2,
			out int queuedCount, out reason) && queuedCount == 2, reason);
		Assert(launcher.Loadout.Single().RemainingCount == 0
			&& world.GetAvailableLogisticsStock(launcher, material.Id) == 0
			&& launcher.GroundWeaponReloadTask?.Items.Single().ReservedCount == 2,
			"装填请求应只预留本地实存库存，不得在命令提交时瞬间增加挂载弹药。" );
		world.IsPaused = false;
		world.Update(.25);
		GroundWeaponReloadTask task = launcher.GroundWeaponReloadTask!;
		Assert(task.State == GroundWeaponReloadState.Loading
			&& task.Items.Single().ProgressKg > 0.0
			&& task.Items.Single().ProgressKg < material.MassKgPerUnit
			&& launcher.Loadout.Single().RemainingCount == 0
			&& launcher.LogisticsInventory.Single(stack => stack.MaterialId == material.Id).Count == 2,
			"专业装填必须受有限吞吐限制，部分进度未完成前不得扣库存或上架弹药。" );

		SavedGameState saved = world.ExportState();
		Assert(saved.Version == SavedGameState.CurrentVersion
			&& saved.Units.Single(item => item.Id == launcher.Id).GroundWeaponReloadTask?.SourceStorageUnitId == launcher.Id,
			"装填队列必须保存真实物理库存来源，并在新版本中保留逐弹预留。" );
		var restored = new SimulationWorld(seed: 2026102712) { Mode = GameMode.Sandbox, IsPaused = false };
		Assert(restored.ImportState(saved, out reason), reason);
		Unit restoredLauncher = restored.GetUnit(launcher.Id)!;
		Assert(restoredLauncher.GroundWeaponReloadTask?.Items.Single().ProgressKg
			== task.Items.Single().ProgressKg
			&& restored.GetAvailableLogisticsStock(restoredLauncher, material.Id) == 0,
			"保存恢复必须保留部分装填进度及预留，不得重复扣货或释放队列库存。" );
		SavedGameState legacyReloadSave = world.ExportState();
		legacyReloadSave.Version = SavedGameState.GroundWeaponReloadQueueVersion;
		legacyReloadSave.LogisticsMaterialFingerprint = world.Catalog.LegacyLogisticsMaterialFingerprintBeforeR1065Mim104cPackaging;
		legacyReloadSave.Units.Single(item => item.Id == launcher.Id)
			.GroundWeaponReloadTask!.SourceStorageUnitId = null;
		var migratedReloadWorld = new SimulationWorld(seed: 2026102716)
			{ Mode = GameMode.Sandbox, IsPaused = false };
		Assert(migratedReloadWorld.ImportState(legacyReloadSave, out reason), reason);
		Assert(migratedReloadWorld.GetUnit(launcher.Id)?.GroundWeaponReloadTask?.SourceStorageUnitId == launcher.Id
			&& migratedReloadWorld.GetAvailableLogisticsStock(migratedReloadWorld.GetUnit(launcher.Id)!, material.Id) == 0,
			"v111装填存档没有仓库来源字段时，迁移必须将其绑定到原有本地库存所有者。" );

		SavedGameState corrupt = restored.ExportState();
		corrupt.Units.Single(item => item.Id == launcher.Id)
			.GroundWeaponReloadTask!.Items.Single().ReservedCount = 100;
		string beforeRejectedImport = System.Text.Json.JsonSerializer.Serialize(restored.ExportState());
		Assert(!restored.ImportState(corrupt, out _)
			&& string.Equals(beforeRejectedImport,
				System.Text.Json.JsonSerializer.Serialize(restored.ExportState()), StringComparison.Ordinal),
			"超出物理库存的装填预留必须在任何世界状态改写前原子拒绝。" );

		double partialAdvanceSeconds = Math.Max(.05,
			material.MassKgPerUnit * .1 / SimulationWorld.ProfessionalWeaponReloadRateKgPerSecond);
		world.Update(partialAdvanceSeconds);
		restored.Update(partialAdvanceSeconds);
		Assert(Math.Abs(launcher.GroundWeaponReloadTask!.Items.Single().ProgressKg
			- restoredLauncher.GroundWeaponReloadTask!.Items.Single().ProgressKg) < 1e-8
			&& launcher.Loadout.Single().RemainingCount == restoredLauncher.Loadout.Single().RemainingCount,
			"连续运行与恢复后续跑在相同模拟时间内必须保持装填进度和挂载状态一致。" );
		Assert(restored.CancelGroundWeaponReload(restoredLauncher, out reason), reason);
		Assert(restoredLauncher.GroundWeaponReloadTask?.State == GroundWeaponReloadState.Cancelled
			&& restoredLauncher.GroundWeaponReloadTask.Items.Single().ReservedCount == 0
			&& restored.GetAvailableLogisticsStock(restoredLauncher, material.Id) == 2
			&& restoredLauncher.Loadout.Single().RemainingCount == 0,
			"取消未完成装填只能释放未用库存预留，不能扣货或生成弹药。" );
	}

	private static void TestFullLauncherReserveStorageAndReload()
	{
		var world = new SimulationWorld(seed: 2026102704)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		world.SetBattlefieldSize(500.0, 500.0);
		Unit launcher = MustDeployBatteryLauncher(world, "nasams_component_fire_unit", "nasams_mml",
			Faction.Defender, 100.0, 350.0);
		Unit radar = world.Units.Single(unit => unit.Definition.Id == "nasams_mpq64f1");
		Unit target = MustDeploy(world, "f16c", Faction.Attacker, launcher.X + 5.0, launcher.Y);
		launcher.AutoControl = false;
		target.AutoControl = false;
		Assert(world.TrySetLoadout(launcher, [new LoadoutEntry("aim9x", 2)], out string reason), reason);
		Assert(launcher.Loadout.Single().RemainingCount == 2,
			"储备接收回归必须从弹舱已满的真实发射架开始。");

		LogisticsMaterialDefinition reserve = world.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.WeaponId, "aim9x", StringComparison.OrdinalIgnoreCase));
		Unit source = MustDeploy(world, "m1075_pls", Faction.Defender, launcher.X, launcher.Y);
		Unit transporter = MustDeploy(world, "m1075_pls", Faction.Defender, launcher.X, launcher.Y);
		Assert(world.ConfigureLogisticsStorage(source, reserve.MassKgPerUnit * 3.0, out reason), reason);
		Assert(world.ConfigureLogisticsStorage(launcher, reserve.MassKgPerUnit * 2.0 + 1.0, out reason), reason);
		Assert(world.SetLogisticsStock(source, reserve.Id, 3, out reason), reason);
		Assert(world.CanStoreLogisticsMaterial(launcher, reserve.Id),
			"已装满的MML应仍可作为兼容且有容量上限的物资储存节点。");
		Assert(world.StartLogisticsTransfer(transporter, source, launcher, reserve.Id, 3, out reason), reason);
		LogisticsTransferTask transfer = transporter.LogisticsTransferTask!;
		Assert(transfer.Items.Single().RequestedCount == 3
			&& transfer.Items.Single().PlannedCount == 2
			&& launcher.Loadout.Single().RemainingCount == 2
			&& world.GetAvailableLogisticsStock(source, reserve.Id) == 1,
			"满弹发射架应可接收两枚容量内储备；第三枚保留在来源，且仓储不得增加发射架即时弹量。");

		world.IsPaused = false;
		for (int step = 0; step < 2500 && transfer.IsActive; step++)
			world.Update(0.25);
		Assert(transfer.State == LogisticsTransferState.Completed && !transfer.CargoLoaded
			&& world.GetAvailableLogisticsStock(source, reserve.Id) == 1
			&& world.GetAvailableLogisticsStock(launcher, reserve.Id) == 2
			&& launcher.Loadout.Single().RemainingCount == 2
			&& world.GetLogisticsStorageFreeMassKg(launcher) >= -1e-6,
			$"满弹状态的兼容额外货物必须以有限任务进入发射架本地仓储，未接收部分留源且不突破容量：{transfer.StatusReason}");

		world.IsPaused = true;
		SavedGameState saved = world.ExportState();
		var restored = new SimulationWorld(seed: 2026102705)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(restored.ImportState(saved, out reason), reason);
		Unit restoredLauncher = restored.GetUnit(launcher.Id)!;
		Unit restoredTarget = restored.GetUnit(target.Id)!;
		LogisticsMaterialDefinition restoredReserve = restored.Catalog.LogisticsMaterials.Single(material =>
			string.Equals(material.WeaponId, "aim9x", StringComparison.OrdinalIgnoreCase));
		Assert(restored.GetAvailableLogisticsStock(restoredLauncher, restoredReserve.Id) == 2
			&& restoredLauncher.Loadout.Single().RemainingCount == 2
			&& restored.GetAvailableLogisticsStock(restored.GetUnit(source.Id)!, restoredReserve.Id) == 1,
			"交付后的满弹库存、来源余量和弹舱状态必须独立保存并精确恢复。");

		restored.RefreshSensorTracksNow();
		Assert(restored.GetRadarContacts(restored.GetUnit(radar.Id)!).Any(contact => contact.UnitId == restoredTarget.Id),
			"保存恢复后的真实防空雷达应能重新建立交战目标航迹。");
		Assert(restored.SetManualTarget(restoredLauncher, restoredTarget, out reason), reason);
		restored.IsPaused = false;
		restored.Update(3.0);
		int previousProjectileCount = restored.Projectiles.Count;
		Assert(restored.CommandFire(restoredLauncher, restoredTarget, "aim9x", out reason), reason);
		Assert(restored.Projectiles.Count > previousProjectileCount
			&& restoredLauncher.Loadout.Single().RemainingCount == 1,
			"测试必须由真实命令发射消耗满弹弹舱的一枚弹药，不能手改挂载数量冒充发射。");

		Assert(restored.ReloadWeaponFromInventory(restoredLauncher, restoredReserve.Id, 1,
			out int queuedCount, out reason) && queuedCount == 1, reason);
		GroundWeaponReloadTask reload = restoredLauncher.GroundWeaponReloadTask!;
		Assert(reload.SourceStorageUnitId == restoredLauncher.Id
			&& restoredLauncher.Loadout.Single().RemainingCount == 1
			&& restored.GetAvailableLogisticsStock(restoredLauncher, restoredReserve.Id) == 1,
			"发射后应从同一有限本地库存建立装填预留，不得提前增加挂载或重复分配储备。");
		for (int step = 0; step < 1000 && reload.IsActive; step++)
			restored.Update(0.25);
		Assert(reload.State == GroundWeaponReloadState.Completed
			&& restoredLauncher.Loadout.Single().RemainingCount == 2
			&& restored.GetAvailableLogisticsStock(restoredLauncher, restoredReserve.Id) == 1,
			"发射后补装必须通过有限模拟时间消费一枚储备，质量/数量不得凭空变化。");
		Console.WriteLine($"FULL-LAUNCHER-RESERVE: fullMagazine=2; requested=3; planned=2; delivered=2; sourceRemainder=1; saveLoad=true; actualShot=true; finiteReload={reload.State}; localStockAfterReload=1; PASS");
	}

	private static void TestDirectPowerConnectionsAndOutage()
	{
		var world = new SimulationWorld(seed: 2026102703)
			{ Mode = GameMode.Sandbox, IsPaused = true };
		Assert(string.Equals(world.Catalog.LegacyContentFingerprintBeforeR803DirectPower,
			"003CED29D6560B7D51FAEFF5F2FE1B57F95D0566CC816C6F77CF7959A29B025B",
			StringComparison.OrdinalIgnoreCase),
			$"R803 must preserve the exact R802 built-in catalog identity before applying power metadata; actual={world.Catalog.LegacyContentFingerprintBeforeR803DirectPower}.");
		Assert(!string.Equals(world.Catalog.LegacyContentFingerprintBeforeR924Su34ProfileUpdate,
			world.Catalog.ContentFingerprint, StringComparison.OrdinalIgnoreCase)
			&& world.Catalog.MatchesCurrentSavedContent(
				world.Catalog.LegacyContentFingerprintBeforeR924Su34ProfileUpdate,
				Array.Empty<ModPackageIdentity>())
			&& !world.Catalog.MatchesCurrentSavedContent(new string('0', 64),
				Array.Empty<ModPackageIdentity>()),
			"当前内置目录必须只接受精确的R924前身份，并继续拒绝未知目录指纹。");
		SavedGameState preR924Save = world.ExportState();
		preR924Save.CatalogContentFingerprint = world.Catalog.LegacyContentFingerprintBeforeR924Su34ProfileUpdate;
		preR924Save.LogisticsMaterialFingerprint = world.Catalog.LegacyLogisticsMaterialFingerprintBeforeR1065Mim104cPackaging;
		preR924Save.Version = SavedGameState.MissionTaskPatrolLaneVersion;
		var preR924RestoredWorld = new SimulationWorld(seed: 2026102706)
			{ Mode = GameMode.Sandbox, IsPaused = true };
		Assert(preR924RestoredWorld.ImportState(preR924Save, out string preR924RestoreReason),
			$"R924前当前版本存档必须在新目录下继续加载：{preR924RestoreReason}");
		SavedGameState preR1026GbuSave = world.ExportState();
		Assert(!string.Equals(world.Catalog.ContentFingerprint,
			world.Catalog.LegacyContentFingerprintBeforeR1026Gbu38Gbu54, StringComparison.OrdinalIgnoreCase)
			&& !string.Equals(world.Catalog.LogisticsMaterialFingerprint,
				world.Catalog.LegacyLogisticsMaterialFingerprintBeforeR1026Gbu38Gbu54, StringComparison.OrdinalIgnoreCase),
			"GBU定义必须实际改变当前目录/后勤身份，变更前身份单独保留用于精确迁移。");
		preR1026GbuSave.CatalogContentFingerprint = world.Catalog.LegacyContentFingerprintBeforeR1026Gbu38Gbu54;
		preR1026GbuSave.LogisticsMaterialFingerprint = world.Catalog.LegacyLogisticsMaterialFingerprintBeforeR1026Gbu38Gbu54;
		preR1026GbuSave.Version = SavedGameState.MissionTaskPatrolLaneVersion;
		var preR1026GbuRestoredWorld = new SimulationWorld(seed: 2026110201)
			{ Mode = GameMode.Sandbox, IsPaused = true };
		Assert(preR1026GbuRestoredWorld.ImportState(preR1026GbuSave, out string preR1026GbuRestoreReason),
			$"新增GBU-38/54前的v120存档必须以精确旧目录和后勤指纹继续加载：{preR1026GbuRestoreReason}");
		Unit commandRoot = MustDeploy(world, "patriot_ecs_cp", Faction.Defender, 80.0, 160.0);
		Unit source = MustDeploy(world, "mep806b_generator", Faction.Defender, 80.1, 160.0);
		Unit radar = MustDeploy(world, "patriot_mpq65", Faction.Defender, 80.2, 160.0);
		Unit secondRadar = MustDeploy(world, "patriot_mpq65", Faction.Defender, 80.24, 160.1);
		Unit opposingSource = MustDeploy(world, "mep806b_generator", Faction.Attacker, 80.1, 160.3);
		Unit target = MustDeploy(world, "f16c", Faction.Attacker, 82.0, 160.0);
		target.AutoControl = false;
		Assert(world.TrySetCommandRootAssociation(source, commandRoot, out string reason), reason);
		Assert(world.TrySetCommandRootAssociation(radar, commandRoot, out reason), reason);
		Assert(source.CommandRootUnitId == radar.CommandRootUnitId
			&& radar.PowerSourceUnitId is null,
			"电源车与雷达属于同一指挥根仍不得隐式形成供电关系。");

		UnitPowerStatus backupStatus = world.GetPowerStatus(radar);
		Assert(radar.Definition.PowerSupplyMode == UnitPowerSupplyMode.ExternalPowerRequired
			&& backupStatus.IsOperational && backupStatus.IsBackupPower
			&& radar.PowerBackupEnergyKwh > 0.0,
			"外接用电雷达应按目录声明的有限备用电量运行，而不是被误标为自供电。");
		world.IsPaused = false;
		world.Update(5.0);
		Assert(!world.GetPowerStatus(radar).IsOperational
			&& radar.PowerBackupEnergyKwh <= 1e-12,
			"未接直供电时备用电量耗尽后必须真实失电。");
		TacticalTrack historicalTrack = world.GetTacticalTracks(radar)
			.SingleOrDefault(track => track.EntityId == $"U:{target.Id}");
		Assert(historicalTrack.EntityId == $"U:{target.Id}"
			&& historicalTrack.Sources.HasFlag(TacticalTrackSource.Radar),
			"备用电量耗尽前的雷达测量应作为历史航迹保留。");
		double lastPoweredRadarScanSeconds = radar.RadarLastScanSimulationSeconds;
		world.Update(SimulationWorld.FixedSimulationStepSeconds);
		TacticalTrack afterUnpoweredRefresh = world.GetTacticalTracks(radar)
			.Single(track => track.EntityId == $"U:{target.Id}");
		Assert(afterUnpoweredRefresh.LastUpdate == historicalTrack.LastUpdate
			&& afterUnpoweredRefresh.RadarAgeSeconds.HasValue
			&& radar.RadarLastScanSimulationSeconds == lastPoweredRadarScanSeconds
			&& world.GetRadarDebugSnapshot(radar, target).RadarMode.Contains("NO POWER", StringComparison.Ordinal),
			"备用电量耗尽后不得产生新的有源测量；旧航迹只能继续老化。");

		double sourceX = source.X;
		source.X = 80.5;
		Assert(!world.TryConnectPowerSource(source, radar, out reason)
			&& reason.Contains("距离超限", StringComparison.Ordinal),
			"超出两端接入范围时必须拒绝直连并报告真实原因。");
		source.X = sourceX;
		Assert(!world.TryConnectPowerSource(opposingSource, radar, out reason)
			&& reason.Contains("同一阵营", StringComparison.Ordinal),
			"异阵营电源不得建立供电关系。");
		Assert(radar.PowerSourceUnitId is null, "被拒绝的供电连接不得留下部分关系。");
		Assert(world.TryConnectPowerSource(source, radar, out reason), reason);
		Assert(world.GetPowerStatus(radar).Availability == UnitPowerAvailability.Powered
			&& !world.GetPowerStatus(radar).IsBackupPower,
			"满足阵营、范围和可用容量的直接连接应恢复外部供电。");
		Assert(!world.TryConnectPowerSource(source, secondRadar, out reason)
			&& reason.Contains("容量不足", StringComparison.Ordinal)
			&& secondRadar.PowerSourceUnitId is null,
			"总负载超过 60 kW 时必须拒绝第二个 45 kW 负载，不能超配或双重计电。");

		world.RefreshSensorTracksNow();
		Assert(world.GetRadarContacts(radar).Any(contact => contact.UnitId == target.Id),
			"外部供电恢复后雷达必须通过真实扫描链重新生成目标航迹。");
		radar.RadarOperatingMode = RadarOperatingMode.Stt;
		radar.RadarLockTargetId = target.Id;
		radar.RadarLockStage = RadarLockStage.Locked;

		Assert(!string.IsNullOrWhiteSpace(source.Definition.PowerFuelMaterialId),
			"发电机必须引用现有有限燃料物资。");
		string fuelId = source.Definition.PowerFuelMaterialId!;
		int fuelBefore = world.GetAvailableLogisticsStock(source, fuelId);
		world.Update(40.0);
		Assert(world.GetAvailableLogisticsStock(source, fuelId) < fuelBefore
			&& source.PowerFuelBurnRemainderKg > 0.0
			&& radar.PowerBackupEnergyKwh > 0.0,
			"发电必须消耗真实 JP-8 库存并以固定步为备用储能充电。");

		world.IsPaused = true;
		SavedGameState saved = world.ExportState();
		SavedUnitState savedRadar = saved.Units.Single(unit => unit.Id == radar.Id);
		SavedUnitState savedSource = saved.Units.Single(unit => unit.Id == source.Id);
		Assert(saved.Version == SavedGameState.CurrentVersion
			&& saved.Version >= SavedGameState.DirectPowerConnectionVersion
			&& savedRadar.PowerSourceUnitId == source.Id
			&& Math.Abs(savedRadar.PowerBackupEnergyKwh - radar.PowerBackupEnergyKwh) < 1e-12
			&& Math.Abs(savedSource.PowerFuelBurnRemainderKg - source.PowerFuelBurnRemainderKg) < 1e-12,
			"当前供电关系、备用电量与不足一个库存单位的燃油消耗余量必须进入存档。");

		var restored = new SimulationWorld(seed: 2026102704)
			{ Mode = GameMode.Sandbox, IsPaused = false };
		Assert(restored.ImportState(saved, out reason), reason);
		Unit restoredRadar = restored.GetUnit(radar.Id)!;
		Unit restoredSource = restored.GetUnit(source.Id)!;
		Assert(restoredRadar.PowerSourceUnitId == restoredSource.Id
			&& restored.GetPowerStatus(restoredRadar).Availability == UnitPowerAvailability.Powered
			&& Math.Abs(restoredRadar.PowerBackupEnergyKwh - radar.PowerBackupEnergyKwh) < 1e-12,
			"重载后必须恢复相同的直接电源、工作状态与备用电量。");

		SavedGameState legacy = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(saved))!;
		legacy.Version = SavedGameState.DirectPowerConnectionVersion - 1;
		legacy.CatalogContentFingerprint = world.Catalog.LegacyContentFingerprintBeforeR803DirectPower;
		legacy.LogisticsMaterialFingerprint = world.Catalog.LegacyLogisticsMaterialFingerprintBeforeR1065Mim104cPackaging;
		var legacyWorld = new SimulationWorld(seed: 2026102705)
			{ Mode = GameMode.Sandbox, IsPaused = false };
		Assert(legacyWorld.ImportState(legacy, out reason), reason);
		Assert(legacyWorld.GetUnit(radar.Id)?.PowerSourceUnitId is null,
			"v112存档必须按原内容指纹兼容读取，但不能虚构v113才有的直接供电关系。");

		SavedGameState corrupt = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(saved))!;
		corrupt.Units.Single(unit => unit.Id == radar.Id).PowerSourceUnitId = int.MaxValue;
		string beforeRejectedImport = System.Text.Json.JsonSerializer.Serialize(restored.ExportState());
		Assert(!restored.ImportState(corrupt, out _)
			&& string.Equals(beforeRejectedImport,
				System.Text.Json.JsonSerializer.Serialize(restored.ExportState()), StringComparison.Ordinal),
			"引用不存在电源的存档必须在改写当前世界前原子拒绝。");

		Unit restoredRadarTarget = restored.GetUnit(target.Id)!;
		restoredRadar.RadarOperatingMode = RadarOperatingMode.Stt;
		restoredRadar.RadarLockTargetId = restoredRadarTarget.Id;
		restoredRadar.RadarLockStage = RadarLockStage.Locked;
		Assert(restored.SetLogisticsStock(restoredSource,
			restoredSource.Definition.PowerFuelMaterialId!, 0, out reason), reason);
		Assert(restored.GetPowerStatus(restoredRadar).IsBackupPower,
			"燃料断供后应优先使用尚存的短时备用电量。");
		Assert(restored.GetRadarContacts(restoredRadar).Any(contact => contact.UnitId == restoredRadarTarget.Id),
			"断电前生成的有效历史航迹应在老化期限内保留。");
		restored.IsPaused = false;
		restored.Update(5.0);
		Assert(!restored.GetPowerStatus(restoredRadar).IsOperational
			&& restoredRadar.RadarLockTargetId is null
			&& restoredRadar.RadarOperatingMode == RadarOperatingMode.Search
			&& restoredRadar.RadarLockStage == RadarLockStage.Selected,
			"燃料与备用储能耗尽后必须停止火控并清除锁定，不能维持旧照射状态。");
		Assert(restored.GetRadarContacts(restoredRadar).Any(contact => contact.UnitId == restoredRadarTarget.Id),
			"失电不能立刻清空历史航迹。");
		IReadOnlyList<TacticalTrack> tracksDuringOutage = restored.GetTacticalTracks(restoredRadar)
			.Where(track => track.EntityId == $"U:{restoredRadarTarget.Id}").ToArray();
		TacticalTrack? currentRadarTrack = tracksDuringOutage
			.Where(track => track.Sources.HasFlag(TacticalTrackSource.Radar))
			.Select(track => (TacticalTrack?)track).FirstOrDefault();
		double remainingRadarLifetime = currentRadarTrack is TacticalTrack radarTrack
			&& radarTrack.RadarTrackRetentionSeconds.HasValue
			&& radarTrack.RadarAgeSeconds.HasValue
			? Math.Max(SimulationWorld.FixedSimulationStepSeconds,
				radarTrack.RadarTrackRetentionSeconds.Value - radarTrack.RadarAgeSeconds.Value)
			: SimulationWorld.FixedSimulationStepSeconds;
		restored.Update(remainingRadarLifetime + SimulationWorld.FixedSimulationStepSeconds * 2.0);
		IReadOnlyList<TacticalTrack> tracksAfterRadarExpiry = restored.GetTacticalTracks(restoredRadar)
			.Where(track => track.EntityId == $"U:{restoredRadarTarget.Id}").ToArray();
		TacticalTrack? passiveEsmTrack = tracksAfterRadarExpiry
			.Where(track => track.Sources.HasFlag(TacticalTrackSource.Esm))
			.Select(track => (TacticalTrack?)track).FirstOrDefault();
		Assert(tracksAfterRadarExpiry.All(track => !track.Sources.HasFlag(TacticalTrackSource.Radar))
			&& passiveEsmTrack is TacticalTrack esmTrack
			&& !esmTrack.RangeKm.HasValue
			&& esmTrack.BearingDegrees.HasValue,
			"失电期间雷达来源应按保留时限老化；仍活动的被动ESM只提供方位、不伪造精确距离。");

		Assert(restored.SetLogisticsStock(restoredSource,
			restoredSource.Definition.PowerFuelMaterialId!, 1000, out reason), reason);
		restored.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(restored.GetPowerStatus(restoredRadar).Availability == UnitPowerAvailability.Powered
			&& !restored.GetPowerStatus(restoredRadar).IsBackupPower,
			"恢复真实燃料后应由明确直连电源重新供电，不依赖未授权的指挥关系。");
		restored.RefreshSensorTracksNow();
		Assert(restored.GetRadarContacts(restoredRadar).Any(contact => contact.UnitId == restoredRadarTarget.Id),
			"恢复供电后必须通过新扫描恢复航迹，而不是重放失电期间的旧火控命令。");
		Assert(restored.TryDisconnectPowerSource(restoredRadar, out reason), reason);
		Assert(restoredRadar.PowerSourceUnitId is null
			&& restored.GetPowerStatus(restoredRadar).IsBackupPower,
			"断开直接供电后只应使用显式备用电量，不能保留已断开的电源关系。");
		Console.WriteLine("DIRECT-POWER: direct command-root-independent link; range/faction/capacity rejection; finite JP-8; backup drain/recharge; radar/fire-control outage; track aging; save v113/v112 migration; atomic corrupt-save rejection; recovery; PASS");
	}

    private static Unit MustDeployBatteryLauncher(SimulationWorld world, string templateId, string launcherId, Faction faction, double x, double y)
    {
        var template = DataCatalog.AirDefenseBatteryTemplates.Single(candidate => candidate.Id == templateId);
        var units = world.DeployAirDefenseBattery(template, faction, x, y, out var reason);
        var launcher = units.FirstOrDefault(unit => unit.Definition.Id == launcherId);
        if (launcher is null)
        {
            throw new InvalidOperationException($"无法部署 {template.Name} 的 {launcherId}：{reason}");
        }
        return launcher;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
