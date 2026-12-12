using System.Text.Json;
using System.IO;
using System.Globalization;

namespace StrategicAirDefenseSandbox;

internal static class BudgetTechnologySelfTest
{
	private const long StartingFundsUsd = 200_000_000;
	private const long TorResearchCostUsd = 5_000_000;
	private const string BaselineNodeId = "baseline-1980";
	private const string TorNodeId = "tech-tor-m1";
	private const string TechnologyScenarioPackageId = "technology-tree-1980-russia-ukraine";
	private const string TechnologyScenarioPackageVersion = "1.4.5";

	internal static void RunPackagedResearchGateSelfTest()
	{
		SimulationContentCatalog catalog = SimulationContentCatalog.BuiltIn;
		Assert(catalog.UnitCosts.IsCompatibleFingerprint(UnitCostCatalog.CurrentPolicyVersion,
			UnitCostCatalog.LegacyTechnologyScenario145Policy58Fingerprint),
			"schema-1科技树包1.4.5的精确policy 58指纹必须兼容。");
		Assert(!catalog.UnitCosts.IsCompatibleFingerprint(UnitCostCatalog.CurrentPolicyVersion,
			"FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF"),
			"旧价格兼容必须使用精确白名单，不能接受任意64位指纹。");
		Console.WriteLine("LEGACY TECHNOLOGY SCENARIO PRICE FINGERPRINT SELF-TEST PASSED.");
		VerifyPreBattleFactionAuthorizationCore();
		Console.WriteLine("PREBATTLE TECHNOLOGY FACTION AUTHORIZATION CORE SELF-TEST PASSED.");

		string scenarioDirectory = FindPackagedScenarioDirectory()
			?? throw new InvalidOperationException("无法从测试执行目录定位正式随包场景库。" );
		bool libraryOpened = BudgetScenarioLibrary.TryOpen(scenarioDirectory, catalog, null,
			out BudgetScenarioLibrary? openedLibrary, out string reason);
		if (!libraryOpened || openedLibrary is null)
			throw new InvalidOperationException($"正式场景库无法通过Core加载器校验：{reason}");
		bool latestPackageFound = openedLibrary.TryGetLatest(TechnologyScenarioPackageId,
			out BudgetScenarioPackageEntry? packageEntry);
		string packageDiagnostics = $"entries=[{string.Join(", ", openedLibrary.Entries
			.Where(entry => string.Equals(entry.Identity.Id, TechnologyScenarioPackageId, StringComparison.Ordinal))
			.Select(entry => entry.Identity.Version + "/technology=" + entry.HasTechnologyTree))}]; "
			+ $"warnings=[{string.Join(" | ", openedLibrary.LoadWarnings.Where(warning => warning.StartsWith(
				$"{TechnologyScenarioPackageId}-{TechnologyScenarioPackageVersion}.sasmission：",
				StringComparison.OrdinalIgnoreCase)))}]";
		if (!latestPackageFound || packageEntry is null || !packageEntry.HasTechnologyTree
			|| packageEntry.Identity.Version != TechnologyScenarioPackageVersion
			|| openedLibrary.LoadWarnings.Any(warning => warning.StartsWith(
				$"{TechnologyScenarioPackageId}-{TechnologyScenarioPackageVersion}.sasmission：",
				StringComparison.OrdinalIgnoreCase)))
			throw new InvalidOperationException($"正式场景库缺少可校验的最新科技树包 "
				+ $"{TechnologyScenarioPackageId}@{TechnologyScenarioPackageVersion}：{reason}; {packageDiagnostics}");

		VerifyPackagedResearchUnlockGate(packageEntry, catalog);
		VerifyPackagedPreBattleFactionAuthorization(packageEntry, catalog);
		VerifyTechnologyBattleBatteryReinforcement(packageEntry, catalog);
		Console.WriteLine("TECHTREE-TRM01-TRM03-RESEARCH-GATE-SELF-TEST PASSED.");
	}

	private static void VerifyPreBattleFactionAuthorizationCore()
	{
		VerifyPreBattleFactionAuthorizationCore(Faction.Defender, 202611071);
		VerifyPreBattleFactionAuthorizationCore(Faction.Attacker, 202611072);
	}

	private static void VerifyPreBattleFactionAuthorizationCore(Faction playerFaction, int seed)
	{
		Faction enemyFaction = playerFaction == Faction.Defender ? Faction.Attacker : Faction.Defender;
		SimulationWorld world = new(seed) { Mode = GameMode.FreeBattle };
		BudgetMatchRules rules = CreateRules(world, StartingFundsUsd);
		rules.PlayerFaction = playerFaction;
		Assert(world.TryBeginBudgetMatch(rules, out string reason), reason);
		double playerX = world.MapWidthKm * (playerFaction == Faction.Defender ? 0.2 : 0.8);
		double enemyX = world.MapWidthKm * (enemyFaction == Faction.Defender ? 0.2 : 0.8);
		double middleY = world.MapHeightKm * 0.5;
		Assert(!world.BattleStarted && world.PlayerFaction == playerFaction,
			"准备阶段授权回归必须验证Core保持所选玩家阵营且尚未开战。");
		Assert(!world.TryGetBudgetPurchaseQuote("buk_m1", enemyFaction, enemyX, middleY,
			null, out _, out reason) && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"准备阶段公开单位报价入口必须拒绝替敌方阵营出价。");
		Assert(!world.TryGetBudgetBatteryPurchaseQuote("not-a-real-battery", enemyFaction,
			enemyX, middleY, out _, out reason) && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"准备阶段公开防空编组报价入口必须先拒绝敌方阵营，而不是泄露模板查询结果。");
		Assert(world.TryGetBudgetPurchaseQuote("buk_m1", playerFaction, playerX, middleY,
			null, out BudgetPurchaseQuote? quotedPlayerPurchase, out reason)
			&& quotedPlayerPurchase is not null, reason);
		BudgetPurchaseQuote playerQuote = quotedPlayerPurchase
			?? throw new InvalidOperationException("准备阶段授权回归没有取得合法玩家报价。");
		Assert(world.TryGetBudgetScenarioSetupPurchaseQuote("buk_m1", enemyFaction,
			enemyX, middleY, null, out BudgetPurchaseQuote? authoredEnemyQuote, out reason)
			&& authoredEnemyQuote is not null,
			"Core场景构建授权必须仍可为作者配置的敌方初始单位形成可信报价：" + reason);
		string authoredEnemyRequestId = $"authorization.core.{playerFaction.ToString().ToLowerInvariant()}.initial-buk";
		Assert(world.TryCommitBudgetScenarioSetupPurchase(authoredEnemyRequestId, authoredEnemyQuote!, null,
			out Unit? authoredEnemyUnit, out _, out reason)
			&& authoredEnemyUnit is not null && authoredEnemyUnit.Faction == enemyFaction,
			"Core场景构建授权必须把作者配置的敌方初始单位写入真实世界与统一账本：" + reason);
		BudgetLedgerEntry authoredEnemyLedgerEntry = world.GetBudgetLedgerSnapshot()
			.Single(entry => entry.RequestId == authoredEnemyRequestId);
		Assert(authoredEnemyLedgerEntry.Kind == BudgetLedgerEntryKind.Purchase
			&& authoredEnemyLedgerEntry.Faction == enemyFaction
			&& authoredEnemyLedgerEntry.Units.Count == 1
			&& authoredEnemyLedgerEntry.Units[0].UnitId == authoredEnemyUnit!.Id,
			"作者配置的非玩家初始采购必须写入一致的购买账本资产快照。");
		BudgetPurchaseQuote forgedUnitQuote = new(playerQuote.WorldSessionId, playerQuote.RequestFingerprint,
			playerQuote.DefinitionId, enemyFaction, enemyX, middleY, playerQuote.InitialLoadout,
			playerQuote.Lines, playerQuote.TotalUsd, playerQuote.PricePolicyVersion,
			playerQuote.PriceCatalogFingerprint);
		BudgetPurchaseQuote forgedBatteryQuote = new(playerQuote.WorldSessionId,
			"forged.prebattle.enemy.battery", string.Empty, enemyFaction, enemyX, middleY,
			Array.Empty<LoadoutEntry>(), Array.Empty<BudgetCostLine>(), 1,
			playerQuote.PricePolicyVersion, playerQuote.PriceCatalogFingerprint,
			batteryTemplateId: "not-a-real-battery", batteryUnitCount: 1);
		int unitsBefore = world.Units.Count;
		int ledgerBefore = world.GetBudgetLedgerSnapshot().Count;
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long defenderFundsBefore, out reason), reason);
		Assert(world.TryGetBudgetBalance(Faction.Attacker, out long attackerFundsBefore, out reason), reason);
		Assert(!world.TryAddScenarioGrant("forged.prebattle.enemy.grant", "buk_m1", enemyFaction,
			enemyX, middleY, null, out Unit? unauthorizedEnemyGrant, out reason)
			&& unauthorizedEnemyGrant is null && reason.Contains("可信场景构建入口", StringComparison.Ordinal),
			"科技树的公开免费关卡授予入口不得绕过作者场景配置给敌方生成单位。");
		Assert(!world.TryAddScenarioGrant("forged.prebattle.player.grant", "buk_m1", playerFaction,
			playerX, middleY, null, out Unit? unauthorizedPlayerGrant, out reason)
			&& unauthorizedPlayerGrant is null && reason.Contains("可信场景构建入口", StringComparison.Ordinal),
			"科技树的公开免费关卡授予入口不得绕过玩家采购为本方免费生成单位。");
		Assert(!world.TryCommitBudgetPurchase("forged.prebattle.enemy.unit", forgedUnitQuote,
			out Unit? unauthorizedUnit, out _, out reason) && unauthorizedUnit is null
			&& reason.Contains("玩家阵营", StringComparison.Ordinal),
			"伪造为敌方的玩家单位报价必须在创建单位或扣款前被Core拒绝。");
		Assert(!world.TryCommitBudgetPurchase(authoredEnemyRequestId, authoredEnemyQuote!,
			out Unit? replayedAuthoredEnemyUnit, out _, out reason)
			&& replayedAuthoredEnemyUnit is null && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"公开Core提交不得通过重放作者配置的非玩家初始采购编号读取或重复生成敌方单位。");
		Assert(!world.TryCommitBudgetBatteryPurchase("forged.prebattle.enemy.battery", forgedBatteryQuote,
			out IReadOnlyList<Unit> unauthorizedBattery, out _, out reason)
			&& unauthorizedBattery.Count == 0 && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"伪造为敌方的玩家防空编组报价必须在展开组件或扣款前被Core拒绝。");
		Assert(world.Units.Count == unitsBefore && world.GetBudgetLedgerSnapshot().Count == ledgerBefore
			&& world.TryGetBudgetBalance(Faction.Defender, out long defenderFundsAfter, out reason)
			&& defenderFundsAfter == defenderFundsBefore
			&& world.TryGetBudgetBalance(Faction.Attacker, out long attackerFundsAfter, out reason)
			&& attackerFundsAfter == attackerFundsBefore,
			"被拒绝的敌方准备阶段采购不得改变实体、双方余额或统一账本。");
	}

	private static void VerifyPackagedPreBattleFactionAuthorization(BudgetScenarioPackageEntry packageEntry,
		SimulationContentCatalog catalog)
	{
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		template.Rules.PlayerFaction = Faction.Defender;
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		template.Rules.AttackerInitialBudgetUsd = BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd;
		BudgetTechnologyTreeRules technology = template.Rules.TechnologyTree
			?? throw new InvalidOperationException("场景采购授权回归缺少正式科技树规则。");
		BudgetFactionTechnologySetup attackerTechnology = technology.Factions.Single(setup =>
			setup.Faction == Faction.Attacker);
		attackerTechnology.InitiallyCompletedNodeIds.AddRange(
			["air-defense-point-defense", "air-defense-ballistic-layer"]);
		template.InitialAssets.Add(new BudgetScenarioInitialAsset
		{
			RequestId = "authorization.attacker.baseline-purchase",
			Kind = BudgetScenarioAssetKind.PurchasedUnit,
			DefinitionId = "fps117",
			Faction = Faction.Attacker,
			XKm = 900.0,
			YKm = 500.0
		});
		const string authoredBatteryRequestId = "authorization.attacker.baseline-battery";
		template.InitialAssets.Add(new BudgetScenarioInitialAsset
		{
			RequestId = authoredBatteryRequestId,
			Kind = BudgetScenarioAssetKind.PurchasedBattery,
			BatteryTemplateId = "s400_export_battery",
			Faction = Faction.Attacker,
			XKm = 900.0,
			YKm = 500.0
		});
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out string reason) && candidate is not null,
			$"场景Core构建阶段必须保留作者配置的非玩家阵营初始采购：{reason}");
		SimulationWorld world = candidate!;
		BudgetLedgerEntry setupPurchase = world.GetBudgetLedgerSnapshot().Single(entry =>
			entry.RequestId == "authorization.attacker.baseline-purchase");
		Assert(setupPurchase.Kind == BudgetLedgerEntryKind.Purchase
			&& setupPurchase.Faction == Faction.Attacker
			&& setupPurchase.Units.Count == 1
			&& world.GetUnit(setupPurchase.Units[0].UnitId)?.Definition.Id == "fps117",
			"受信任的场景构建入口必须继续通过统一采购账本生成非玩家阵营初始采购实体。");
		BudgetLedgerEntry setupBatteryPurchase = world.GetBudgetLedgerSnapshot().Single(entry =>
			entry.RequestId == authoredBatteryRequestId);
		Assert(setupBatteryPurchase.Kind == BudgetLedgerEntryKind.Purchase
			&& setupBatteryPurchase.Faction == Faction.Attacker
			&& setupBatteryPurchase.Units.Count == 15
			&& setupBatteryPurchase.Units.All(snapshot => world.GetUnit(snapshot.UnitId)
				?.AirDefenseBatteryTemplateId == "s400_export_battery"),
			"受信任的场景构建入口必须继续通过统一采购账本生成非玩家阵营初始防空编组。");

		double attackerX = 900.0;
		double attackerY = 500.0;
		Assert(!world.TryGetBudgetPurchaseQuote("fps117", Faction.Attacker, attackerX, attackerY,
			null, out _, out reason) && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"科技树战局开始前，公开单位报价入口也必须拒绝非玩家阵营。");
		Assert(!world.TryGetBudgetBatteryPurchaseQuote("not-a-real-battery", Faction.Attacker,
			attackerX, attackerY, out _, out reason) && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"科技树战局开始前，公开防空编组报价入口也必须拒绝非玩家阵营。");

		Assert(world.TryGetBudgetPurchaseQuote("fps117", Faction.Defender, 500.0, 500.0,
			null, out BudgetPurchaseQuote? playerQuote, out reason) && playerQuote is not null, reason);
		BudgetPurchaseQuote confirmedPlayerQuote = playerQuote
			?? throw new InvalidOperationException("授权回归没有得到合法的玩家单位报价。");
		BudgetPurchaseQuote forgedUnitQuote = new(confirmedPlayerQuote.WorldSessionId,
			confirmedPlayerQuote.RequestFingerprint, confirmedPlayerQuote.DefinitionId, Faction.Attacker,
			attackerX, attackerY, confirmedPlayerQuote.InitialLoadout, confirmedPlayerQuote.Lines,
			confirmedPlayerQuote.TotalUsd, confirmedPlayerQuote.PricePolicyVersion,
			confirmedPlayerQuote.PriceCatalogFingerprint);
		BudgetPurchaseQuote forgedBatteryQuote = new(confirmedPlayerQuote.WorldSessionId,
			"forged.unauthorized.attacker.battery", string.Empty, Faction.Attacker,
			attackerX, attackerY, Array.Empty<LoadoutEntry>(), Array.Empty<BudgetCostLine>(), 1,
			confirmedPlayerQuote.PricePolicyVersion, confirmedPlayerQuote.PriceCatalogFingerprint,
			batteryTemplateId: "not-a-real-battery", batteryUnitCount: 1);
		int unitCountBefore = world.Units.Count;
		int ledgerCountBefore = world.GetBudgetLedgerSnapshot().Count;
		Assert(world.TryGetBudgetBalance(Faction.Attacker, out long attackerBalanceBefore, out reason), reason);
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long defenderBalanceBefore, out reason), reason);
		Assert(!world.TryCommitBudgetPurchase("forged.unauthorized.attacker.unit", forgedUnitQuote,
			out Unit? unauthorizedUnit, out _, out reason) && unauthorizedUnit is null
			&& reason.Contains("玩家阵营", StringComparison.Ordinal),
			"伪造玩家报价字段不能绕过科技树模式的敌方单位提交授权。");
		Assert(!world.TryCommitBudgetBatteryPurchase("forged.unauthorized.attacker.battery",
			forgedBatteryQuote, out IReadOnlyList<Unit> unauthorizedBattery, out _, out reason)
			&& unauthorizedBattery.Count == 0 && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"伪造玩家报价字段不能绕过科技树模式的敌方防空编组提交授权。");
		Assert(world.TryGetBudgetScenarioSetupPurchaseQuote("fps117", Faction.Attacker,
			attackerX, attackerY, null, out BudgetPurchaseQuote? authoredUnitQuote, out reason)
			&& authoredUnitQuote is not null, reason);
		Assert(!world.TryCommitBudgetPurchase("authorization.attacker.baseline-purchase",
			authoredUnitQuote!, out Unit? replayedUnit, out _, out reason)
			&& replayedUnit is null && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"公开单位提交不能借助受信任场景采购的既有请求编号重放非玩家资产。");
		BudgetPurchaseQuote authoredBatteryReplayQuote = new(confirmedPlayerQuote.WorldSessionId,
			setupBatteryPurchase.RequestFingerprint, string.Empty, Faction.Attacker,
			attackerX, attackerY, Array.Empty<LoadoutEntry>(), setupBatteryPurchase.Lines,
			setupBatteryPurchase.AmountUsd, setupBatteryPurchase.PricePolicyVersion,
			setupBatteryPurchase.PriceCatalogFingerprint,
			batteryTemplateId: "s400_export_battery",
			batteryUnitCount: setupBatteryPurchase.Units.Count);
		Assert(!world.TryCommitBudgetBatteryPurchase(authoredBatteryRequestId, authoredBatteryReplayQuote,
			out IReadOnlyList<Unit> replayedBattery, out _, out reason)
			&& replayedBattery.Count == 0 && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"公开防空编组提交不能借助受信任场景采购的既有请求编号重放非玩家资产。");
		Assert(world.Units.Count == unitCountBefore
			&& world.GetBudgetLedgerSnapshot().Count == ledgerCountBefore
			&& world.TryGetBudgetBalance(Faction.Attacker, out long attackerBalanceAfter, out reason)
			&& attackerBalanceAfter == attackerBalanceBefore
			&& world.TryGetBudgetBalance(Faction.Defender, out long defenderBalanceAfter, out reason)
			&& defenderBalanceAfter == defenderBalanceBefore,
			"科技树敌方单位/编组采购被拒绝时不得改动实体、双方余额或统一账本。");
	}

	public static void Run()
	{
		SimulationWorld world = CreateStartedWorld(technologyEnabled: true, StartingFundsUsd);
		string reason;
		double defenderX = world.MapWidthKm * 0.2;
		double defenderY = world.MapHeightKm * 0.5;
		Assert(world.HasTechnologyTreeMatch, "科技树模式必须由Core持有的正式预算规则启用。" );
		Assert(!world.TryGetBudgetPurchaseQuote("tor_m1", Faction.Defender, defenderX, defenderY, null,
			out _, out reason) && reason.Contains("尚未", StringComparison.Ordinal),
			"研发前的真实目录系统必须在正式Core报价入口被锁定。" );
		Assert(!world.TryGetBudgetPurchaseQuote("tor_m1", Faction.Attacker,
			world.MapWidthKm * 0.8, defenderY, null, out _, out reason)
			&& reason.Contains("玩家阵营", StringComparison.Ordinal),
			"战中公开报价入口必须拒绝把玩家的购买权限切换到敌方阵营。" );
		Assert(!world.TryGetBudgetPurchaseQuote("su34", Faction.Defender, defenderX, defenderY,
			null, out _, out reason) && reason.Contains("机场订单", StringComparison.Ordinal),
			$"战中航空单位不能通过任意地图坐标报价，必须经机场订单入口；实际拒绝原因：{reason}" );
		Assert(world.TryGetBudgetBalance(Faction.Attacker, out long opponentOpeningBalance, out reason), reason);
		Assert(!world.TryStartBudgetResearch("research.unauthorized.attacker", Faction.Attacker, TorNodeId,
			out _, out reason) && reason.Contains("玩家阵营", StringComparison.Ordinal)
			&& world.TryGetBudgetBalance(Faction.Attacker, out long opponentBalanceAfterRejectedResearch, out _)
			&& opponentBalanceAfterRejectedResearch == opponentOpeningBalance
			&& world.GetBudgetLedgerSnapshot().All(entry => entry.RequestId != "research.unauthorized.attacker"),
			"Core公开研发命令必须拒绝替对手阵营启动研究，且不能扣款或写入账本。" );
		BudgetTechnologyResearchNodeSnapshot initialTorOption =
			world.GetBudgetTechnologyResearchNodeSnapshots(Faction.Defender)
				.Single(option => option.Node.Id == TorNodeId);
		Assert(initialTorOption.Status == BudgetTechnologyResearchNodeStatus.Available
			&& initialTorOption.CanStart && initialTorOption.BlockingReason is null,
			"Core研发面板投影必须将满足前置且资金充足的科技标记为可研发。" );

		Assert(world.TryGetBudgetBalance(Faction.Defender, out long startingBalance, out reason), reason);
		Assert(world.TryStartBudgetResearch("research.defender.tor", Faction.Defender, TorNodeId,
			out bool alreadyStarted, out reason) && !alreadyStarted, reason);
		BudgetTechnologyResearchNodeSnapshot activeTorOption =
			world.GetBudgetTechnologyResearchNodeSnapshots(Faction.Defender)
				.Single(option => option.Node.Id == TorNodeId);
		Assert(activeTorOption.Status == BudgetTechnologyResearchNodeStatus.Researching
			&& !activeTorOption.CanStart && activeTorOption.BlockingReason is null,
			"正式研发命令提交后，Core面板投影必须显示研究中而不是第二次可研发。" );
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long chargedBalance, out reason)
			&& chargedBalance == startingBalance - TorResearchCostUsd, "研发接受时必须仅从共享预算账本扣款一次。" );
		Assert(world.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Research) == 1,
			"研发扣款必须记录为可审计的正式账本交易。" );
		Assert(world.TryStartBudgetResearch("research.defender.tor", Faction.Defender, TorNodeId,
			out alreadyStarted, out reason) && alreadyStarted,
			"同一研发请求重放必须幂等且不能重复扣款。" );
		Assert(!world.TryStartBudgetResearch("research.defender.tor-again", Faction.Defender, TorNodeId,
			out _, out _), "同一阵营不能用第二个请求编号重复购买相同研发。" );
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long replayBalance, out reason)
			&& replayBalance == chargedBalance, "研发重放或拒绝不能改变余额。" );

		BudgetTechnologyFactionSnapshot pausedSnapshot = world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)
			?? throw new InvalidOperationException("缺少Core研发状态快照。" );
		double pausedAt = world.ElapsedSimulationSeconds;
		world.IsPaused = true;
		world.Update(3.0);
		Assert(world.ElapsedSimulationSeconds == pausedAt
			&& world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.ProgressSeconds == pausedSnapshot.ProgressSeconds,
			"暂停时不得推进仿真时钟或研发进度。" );
		world.IsPaused = false;
		world.Update(1.0);
		BudgetTechnologyFactionSnapshot inProgress = world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)
			?? throw new InvalidOperationException("推进后缺少Core研发状态快照。" );
		Assert(Math.Abs(inProgress.ProgressSeconds - 1.0) < 1e-8 && inProgress.ActiveNodeId == TorNodeId,
			"研发只能按仿真固定步累计，首秒不应提前完成。" );

		SavedGameState midResearchState = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("科技树战局存档序列化失败。" );
		SimulationWorld restored = new(seed: 202610311) { Mode = GameMode.FreeBattle };
		Assert(restored.ImportState(midResearchState, out reason), reason);
		Assert(restored.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.ActiveNodeId == TorNodeId
			&& Math.Abs(restored.GetBudgetTechnologyFactionSnapshot(Faction.Defender)!.ProgressSeconds - 1.0) < 1e-8,
			"活动节点和部分研发进度必须随存档恢复。" );
		BudgetTechnologyResearchNodeSnapshot restoredTorOption =
			restored.GetBudgetTechnologyResearchNodeSnapshots(Faction.Defender)
				.Single(option => option.Node.Id == TorNodeId);
		double restoredProjectionProgress = restored.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.ProgressSeconds
			?? double.NaN;
		Assert(restoredTorOption.Status == BudgetTechnologyResearchNodeStatus.Researching
			&& !restoredTorOption.CanStart
			&& Math.Abs(restoredProjectionProgress - 1.0) < 1e-8,
			$"研发面板投影必须在存档恢复后继续显示同一活动节点与进度。status={restoredTorOption.Status}, canStart={restoredTorOption.CanStart}, progress={restoredProjectionProgress:R}。" );
		Assert(restored.TryGetBudgetBalance(Faction.Defender, out long restoredBalance, out reason)
			&& restoredBalance == chargedBalance, "存档恢复不能重复扣研发费用。" );
		Assert(restored.TryStartBudgetResearch("research.defender.tor", Faction.Defender, TorNodeId,
			out alreadyStarted, out reason) && alreadyStarted,
			"加载后重放原研发请求必须识别已接受事务而不重启计时。" );
		restored.Update(1.0);
		BudgetTechnologyFactionSnapshot completed = restored.GetBudgetTechnologyFactionSnapshot(Faction.Defender)
			?? throw new InvalidOperationException("完成后缺少Core研发状态快照。" );
		Assert(completed.ActiveNodeId is null && completed.CompletedNodeIds.Contains(TorNodeId, StringComparer.OrdinalIgnoreCase),
			"研究时长必须由固定步真实推进，完成结果只提交一次。" );
		Assert(restored.GetBudgetTechnologyResearchNodeSnapshots(Faction.Defender)
				.Single(option => option.Node.Id == TorNodeId).Status == BudgetTechnologyResearchNodeStatus.Completed,
			"Core研发面板投影必须在固定步完成后显示已研发。" );
		Assert(!restored.TryGetBudgetPurchaseQuote("tor_m1", Faction.Attacker,
			world.MapWidthKm * 0.8, defenderY, null, out _, out _),
			"守方研究完成不能自动改变进攻方自己的科技树。" );

		Assert(restored.TryGetBudgetPurchaseQuote("tor_m1", Faction.Defender, defenderX, defenderY,
			null, out BudgetPurchaseQuote? quote, out reason) && quote is not null, reason);
		Assert(restored.TryCommitBudgetPurchase("purchase.defender.tor", quote!,
			out Unit? purchased, out alreadyStarted, out reason) && !alreadyStarted && purchased is not null, reason);
		Assert(restored.TryGetBudgetBalance(Faction.Defender, out long postPurchaseBalance, out reason)
			&& postPurchaseBalance == chargedBalance - quote!.TotalUsd,
			"解锁后的实际系统采购必须复用正式报价和同一预算账本。" );
		Assert(restored.BattleStarted && restored.Outcome is null && purchased!.Definition.Id == "tor_m1",
			"科技树解锁后的付费地面增援须在战斗中真实生成且不能改写战局终态。" );

		SavedGameState purchasedState = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(restored.ExportState()))
			?? throw new InvalidOperationException("科技树采购存档序列化失败。" );
		SimulationWorld restoredPurchase = new(seed: 202610312);
		Assert(restoredPurchase.ImportState(purchasedState, out reason), reason);
		Assert(restoredPurchase.GetUnit(purchased!.Id)?.Definition.Id == "tor_m1"
			&& restoredPurchase.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.CompletedNodeIds
				.Contains(TorNodeId, StringComparer.OrdinalIgnoreCase) == true,
			"解锁科技、真实购买实体和统一账本必须可共同保存/恢复。" );

		SimulationWorld insufficient = CreateStartedWorld(technologyEnabled: true,
			StartingFundsUsd, TorResearchCostUsd - 1);
		Assert(!insufficient.TryStartBudgetResearch("research.defender.tor-insufficient", Faction.Defender,
			TorNodeId, out _, out reason) && reason.Contains("不足", StringComparison.Ordinal),
			"余额不足时Core必须拒绝研发且不得建立活动节点。" );
		Assert(insufficient.GetBudgetLedgerSnapshot().All(entry => entry.Kind != BudgetLedgerEntryKind.Research)
			&& insufficient.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.ActiveNodeId is null,
			"余额不足的研发拒绝不能留下扣款、活动任务或半提交状态。" );
		BudgetTechnologyResearchNodeSnapshot insufficientTorOption =
			insufficient.GetBudgetTechnologyResearchNodeSnapshots(Faction.Defender)
				.Single(option => option.Node.Id == TorNodeId);
		Assert(insufficientTorOption.Status == BudgetTechnologyResearchNodeStatus.Locked
			&& !insufficientTorOption.CanStart
			&& insufficientTorOption.BlockingReason?.Contains("不足", StringComparison.Ordinal) == true,
			"Core研发面板必须从真实余额投影资金不足原因，不能让UI自行估算。" );

		SimulationWorld legacy = CreateStartedWorld(technologyEnabled: false, StartingFundsUsd);
		Assert(!legacy.HasTechnologyTreeMatch
			&& !legacy.TryGetBudgetPurchaseQuote("tor_m1", Faction.Defender,
				legacy.MapWidthKm * 0.2, legacy.MapHeightKm * 0.5, null, out _, out _),
			"科技树关闭时旧预算作战继续拒绝战中购买，不能被全局放宽。" );

		VerifyBattleGroundPurchaseAuthorization();
		VerifyAirportAircraftProductionOrders();
		VerifyTechnologyAirLogisticsSupplyChain();
		VerifyIntegratedFireUnitRwrSearchEmitter();

		VerifyResearchCancellationAndRestart();
		VerifyPackagedTechnologyMode();

		SimulationWorld invalid = new(seed: 202610313) { Mode = GameMode.FreeBattle };
		BudgetMatchRules invalidRules = CreateRules(invalid, StartingFundsUsd);
		invalidRules.TechnologyTree!.Nodes.Single(node => node.Id == TorNodeId).PrerequisiteNodeIds.Add(TorNodeId);
		Assert(!invalid.TryBeginBudgetMatch(invalidRules, out _ ) && !invalid.HasBudgetMatch,
			"科技树规则校验必须拒绝节点自循环，且不能部分初始化战局。" );
		SimulationWorld overAllocated = new(seed: 202610315) { Mode = GameMode.FreeBattle };
		BudgetMatchRules overAllocatedRules = CreateRules(overAllocated, StartingFundsUsd);
		overAllocatedRules.TechnologyTree!.AiResearchBudgetFraction = 0.46;
		overAllocatedRules.TechnologyTree.AiProcurementBudgetFraction = 0.45;
		Assert(!overAllocated.TryBeginBudgetMatch(overAllocatedRules, out reason)
			&& !overAllocated.HasBudgetMatch && reason.Contains("90%", StringComparison.Ordinal),
			"Core规则必须拒绝AI研发与采购上限合计超过90%的资金配置，避免两项预算侵蚀保留余额。" );

		Console.WriteLine("TECH-TREE-CORE-VERTICAL: 1980 baseline; Core-only faction research state; shared budget debit/idempotency; pause/fixed-step; airport aircraft order, reserved capacity, parked fulfillment, cancellation/airport-loss full refund and save/resume; cancellation without research refund; full-price restart; locked quote/commit; real Tor-M1 purchase; packaged six-branch battle for both player factions; opponent AI paid research for both player sides, faction budget isolation, no free purchase, and research save/resume; faction-preserving retry; insufficient funds/cycle rejection; legacy mode isolation=PASS");
	}

	internal static void RunAim9lLogisticsSelfTest()
	{
		VerifySidewinderPackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AIM9L-SELF-TEST PASSED.");
	}

	internal static void RunAim120dLogisticsSelfTest()
	{
		VerifyAim120dPackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AIM120D-SELF-TEST PASSED.");
	}

	internal static void RunAgm65bLogisticsSelfTest()
	{
		SimulationContentCatalog catalog = SimulationContentCatalog.BuiltIn;
		VerifyAgm65bPackagingLogistics(catalog);
		VerifyFiniteA10Rearm(catalog);
		Console.WriteLine("LOGISTICS-AGM65B-SELF-TEST PASSED.");
	}

	internal static void RunAgm65fLogisticsSelfTest()
	{
		VerifyAgm65fPackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AGM65F-SELF-TEST PASSED.");
	}

	internal static void RunAgm114l5LogisticsSelfTest()
	{
		VerifyAgm114l5PackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AGM114L5-SELF-TEST PASSED.");
	}

	internal static void RunAgm114k2LogisticsSelfTest()
	{
		VerifyAgm114k2PackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AGM114K2-SELF-TEST PASSED.");
	}

	internal static void RunAgm114n5LogisticsSelfTest()
	{
		VerifyAgm114n5PackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AGM114N5-SELF-TEST PASSED.");
	}

	internal static void RunF92StingerLogisticsSelfTest()
	{
		VerifyF92StingerPackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-F92-STINGER-SELF-TEST PASSED.");
	}

	internal static void RunAim7fLogisticsSelfTest()
	{
		VerifyAim7fPackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AIM7F-SELF-TEST PASSED.");
	}

	internal static void RunAgm65hLogisticsSelfTest()
	{
		VerifyAgm65hPackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AGM65H-SELF-TEST PASSED.");
	}

	internal static void RunAgm65dLogisticsSelfTest()
	{
		VerifyAgm65dPackagingLogistics(SimulationContentCatalog.BuiltIn);
		Console.WriteLine("LOGISTICS-AGM65D-SELF-TEST PASSED.");
	}

	private static void VerifyIntegratedFireUnitRwrSearchEmitter()
	{
		string reason;
		SimulationWorld world = new(seed: 202611021)
		{
			Mode = GameMode.Sandbox,
			IsPaused = false
		};
		Unit hawk = world.Deploy(DataCatalog.GetUnit("improved_hawk_m192"), Faction.Defender,
			100.0, 350.0, out reason)
			?? throw new InvalidOperationException($"无法部署正式 HAWK 发射单元用于 RWR 回归：{reason}");
		Unit receiver = world.Deploy(DataCatalog.GetUnit("f16c"), Faction.Attacker,
			110.0, 350.0, out reason)
			?? throw new InvalidOperationException($"无法部署正式 F-16C 用于 RWR 回归：{reason}");
		hawk.AutoControl = false;
		receiver.AutoControl = false;
		receiver.EsmEnabled = false;
		Assert(world.SetRadarEmission(receiver, false, out reason), reason);
		receiver.RwrDetectionKm = 100.0;
		receiver.RwrDetectableBands = [RadarBand.S];
		receiver.RwrBearingResolution = RwrBearingResolution.TwelveDirections;
		receiver.RwrCoverageDegrees = 360.0;
		receiver.RwrEmitterRecognition = RwrEmitterRecognition.Category;
		Assert(world.SetRadarEmission(hawk, true, out reason), reason);

		IReadOnlyList<RwrThreatContact> activeWarnings = world.GetRwrThreatSnapshot([receiver])[receiver.Id];
		TacticalTrack[] activeTracks = world.GetTacticalTracks(receiver)
			.Where(track => track.Sources.HasFlag(TacticalTrackSource.Rwr))
			.ToArray();
		string activeWarningSummary = string.Join(" | ", activeWarnings.Select(warning =>
			$"entity={warning.EmitterUnitId};stage={warning.Stage};band={warning.Band};bearing={warning.BearingDegrees:R}"));
		string activeTrackSummary = string.Join(" | ", activeTracks.Select(track =>
			$"entity={track.EntityId};sources={track.Sources};range={track.RangeKm:R};bearing={track.BearingDegrees:R}"));
		Assert(activeWarnings.Count(warning => warning.EmitterUnitId is null
				&& warning.Stage == RwrThreatStage.RadarSearch
				&& warning.Band == RadarBand.S) == 1
			&& activeTracks.Length == 1
			&& activeTracks[0].Sources.HasFlag(TacticalTrackSource.Rwr)
			&& !activeTracks[0].Sources.HasFlag(TacticalTrackSource.Esm)
			&& !activeTracks[0].Sources.HasFlag(TacticalTrackSource.Radar)
			&& activeTracks[0].EntityId.StartsWith("RWR:S:", StringComparison.Ordinal)
			&& activeTracks[0].BearingDegrees.HasValue
			&& activeTracks[0].RangeKm is null,
			$"不具备型号识别的 F-16C 应只获得集成式 HAWK 的类别/方位 RWR 航迹，不能伪造实体 ID 或精确距离。"
			+ $" hawk={hawk.Definition.Id}/{hawk.RadarEmissionEnabled}/{hawk.Definition.SensorModality}/"
			+ $"{hawk.Definition.RadarBand}/{hawk.Definition.EffectiveRadarFunctions}; "
			+ $"receiver={receiver.Definition.Id}/RWR={receiver.HasRwr}:{receiver.RwrDetectionKm:R}/"
			+ $"{string.Join(",", receiver.RwrDetectableBands)}/coverage={receiver.RwrCoverageDegrees:R}/"
			+ $"radar={receiver.RadarEmissionEnabled}/ESM={receiver.EsmEnabled}; "
			+ $"rangeKm={world.MeasureSurfaceDistanceKm(hawk.X, hawk.Y, receiver.X, receiver.Y):R}; "
			+ $"warnings={activeWarningSummary}; tracks={activeTrackSummary}");

		receiver.RwrEmitterRecognition = RwrEmitterRecognition.Model;
		IReadOnlyList<RwrThreatContact> identifiedWarnings = world.GetRwrThreatSnapshot([receiver])[receiver.Id];
		TacticalTrack[] identifiedTracks = world.GetTacticalTracks(receiver)
			.Where(track => string.Equals(track.EntityId, hawk.TacticalEntityId, StringComparison.Ordinal))
			.ToArray();
		Assert(identifiedWarnings.Count(warning => warning.EmitterUnitId == hawk.Id
				&& warning.IsEmitterIdentified
				&& warning.BearingDegrees.HasValue) == 1
			&& identifiedTracks.Length == 1
			&& identifiedTracks[0].Sources.HasFlag(TacticalTrackSource.Rwr)
			&& identifiedTracks[0].BearingDegrees.HasValue
			&& identifiedTracks[0].RangeKm is null,
			"只有具备型号识别的 RWR 才可把已知辐射源合并到其实体 TacticalTrack，仍不得得到精确距离。");

		Assert(world.SetRadarEmission(hawk, false, out reason), reason);
		IReadOnlyList<RwrThreatContact> silentWarnings = world.GetRwrThreatSnapshot([receiver])[receiver.Id];
		Assert(!silentWarnings.Any(warning => warning.EmitterUnitId == hawk.Id),
			"集成防空火力单元关闭主动雷达后，不得继续产生 RWR 搜索告警。");
		Assert(world.SetRadarEmission(hawk, true, out reason), reason);
		IReadOnlyList<RwrThreatContact> restoredWarnings = world.GetRwrThreatSnapshot([receiver])[receiver.Id];
		Assert(restoredWarnings.Count(warning => warning.EmitterUnitId == hawk.Id
				&& warning.Stage == RwrThreatStage.RadarSearch) == 1,
			"集成防空雷达重新开机后必须恢复一个而不是重复的 RWR 搜索告警。");
		Console.WriteLine("RWR-INTEGRATED-FIRE-UNIT-SEARCH: improved_hawk_m192 -> f16c; S-band; bearing-only unified track; emission off/on; duplicate-free=PASS");
	}

	private static void VerifyAirportAircraftProductionOrders()
	{
		string reason;
		SimulationWorld world = CreateStartedAirportOrderWorld(StartingFundsUsd, parkingCapacity: 1,
			productionSeconds: 2.0);
		Unit airport = world.Units.Single(unit => unit.Definition.Kind == UnitKind.Airport
			&& unit.Faction == Faction.Defender);
		LoadoutEntry[] emptyLoadout = Array.Empty<LoadoutEntry>();
		IReadOnlyList<string> unlockedAircraft = world.GetBudgetTechnologyUnlockedAircraftDefinitionIds(Faction.Defender);
		IReadOnlyList<BudgetAircraftProductionAirportSnapshot> airportSnapshots =
			world.GetBudgetAircraftProductionAirportSnapshots(Faction.Defender);
		Assert(unlockedAircraft.Contains("f16c", StringComparer.OrdinalIgnoreCase)
			&& airportSnapshots.Count == 1
			&& airportSnapshots[0].AirportUnitId == airport.Id
			&& airportSnapshots[0].IsAvailable
			&& airportSnapshots[0].OccupiedParkingSlots == 0
			&& airportSnapshots[0].ParkingCapacity == 1
			&& airportSnapshots[0].ProductionSeconds == 2.0,
			"战中只读投影必须使用本阵营已解锁航空目录，并准确反映机场资格、生产时长和停机容量。");
		Assert(!world.TryGetBudgetAircraftOrderQuote("f16c", Faction.Attacker, airport.Id,
			emptyLoadout, out _, out reason) && reason.Contains("玩家阵营", StringComparison.Ordinal),
			"机场订单报价不得越权采购敌方阵营飞机。");
		Assert(!world.TryGetBudgetPurchaseQuote("f16c", Faction.Defender, airport.X, airport.Y,
			emptyLoadout, out _, out reason) && reason.Contains("机场订单", StringComparison.Ordinal),
			$"普通坐标报价入口仍不得绕过机场生产流程；实际拒绝原因：{reason}");
		Assert(world.TryGetBudgetAircraftOrderQuote("f16c", Faction.Defender, airport.Id,
			emptyLoadout, out BudgetPurchaseQuote? quote, out reason) && quote is not null, reason);
		Assert(world.TryGetBudgetAircraftOrderLoadoutCostPreview("f16c", Faction.Defender,
			emptyLoadout, out _, out long previewTotalUsd, out reason)
			&& previewTotalUsd == quote!.TotalUsd,
			"订单挂载编辑使用的Core预览必须复用真实兼容性、科技解锁与成本规则，但不预占容量。");
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long initialBalance, out reason), reason);
		int initialUnitCount = world.Units.Count;
		int initialLedgerCount = world.GetBudgetLedgerSnapshot().Count;
		Assert(world.TryCommitBudgetAircraftOrder("air-order.main", quote!, out bool alreadyCommitted, out reason)
			&& !alreadyCommitted, reason);
		Assert(!world.TryGetBudgetAircraftOrderQuote("f16c", Faction.Defender, airport.Id,
			emptyLoadout, out _, out reason) && reason.Contains("容量已满", StringComparison.Ordinal),
			"已提交的待生产订单必须立即占用一个停机容量名额。");
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long chargedBalance, out reason)
			&& chargedBalance == initialBalance - quote!.TotalUsd,
			"订单接收必须从统一预算账本扣除平台与挂载费用。");
		Assert(world.GetBudgetLedgerSnapshot().Count == initialLedgerCount + 1
			&& world.GetBudgetLedgerSnapshot().Last().Kind == BudgetLedgerEntryKind.AircraftOrder
			&& world.Units.Count == initialUnitCount
			&& world.GetBudgetAircraftProductionAirportSnapshots(Faction.Defender).Single().OccupiedParkingSlots == 1,
			"订单接收只能增加账本订单，不能立刻在地图生成飞机实体。");
		double pausedAt = world.ElapsedSimulationSeconds;
		world.IsPaused = true;
		world.Update(3.0);
		Assert(world.ElapsedSimulationSeconds == pausedAt
			&& world.GetBudgetAircraftOrderSnapshots().Single().Status == BudgetAircraftOrderStatus.Pending,
			"暂停状态必须冻结生产时间且保留订单容量预留。");

		SavedGameState pendingState = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("待生产航空订单存档序列化失败。");
		SimulationWorld pendingRestore = new(seed: 202610319) { Mode = GameMode.FreeBattle };
		Assert(pendingRestore.ImportState(pendingState, out reason), reason);
		Assert(pendingRestore.GetBudgetAircraftOrderSnapshots().Single().Status == BudgetAircraftOrderStatus.Pending
			&& pendingRestore.TryGetBudgetBalance(Faction.Defender, out long pendingBalance, out reason)
			&& pendingBalance == chargedBalance,
			"待生产订单、容量预留与已扣金额必须随存档恢复且不得重复收费。");
		Assert(pendingRestore.TryCommitBudgetAircraftOrder("air-order.main", quote!, out alreadyCommitted, out reason)
			&& alreadyCommitted, "恢复后重放同一订单请求必须幂等。");
		pendingRestore.IsPaused = false;
		pendingRestore.Update(2.25);
		BudgetAircraftOrderSnapshot completedOrder = pendingRestore.GetBudgetAircraftOrderSnapshots().Single();
		Unit producedAircraft = pendingRestore.GetUnit(completedOrder.FulfilledUnitId ?? 0)
			?? throw new InvalidOperationException("机场生产完成但没有创建真实飞机实体。");
		Assert(completedOrder.Status == BudgetAircraftOrderStatus.Fulfilled
			&& producedAircraft.Definition.Id == "f16c"
			&& producedAircraft.AircraftPhysics.GroundState == AircraftGroundState.Parked
			&& producedAircraft.AircraftPhysics.GroundAirportId == airport.Id
			&& producedAircraft.HomeAirportId == airport.Id
			&& producedAircraft.AircraftProductionOrderRequestId == "air-order.main"
			&& Math.Abs(producedAircraft.X - airport.X) < 1e-9
			&& Math.Abs(producedAircraft.Y - airport.Y) < 1e-9,
			"fixed-step生产完成必须生成真正停放并关联到机场/订单的飞机，而非坐标增援或虚拟状态。");
		Assert(pendingRestore.GetBudgetAircraftProductionAirportSnapshots(Faction.Defender).Single()
			.OccupiedParkingSlots == 1,
			"订单交付后的停放飞机必须继续占用真实机场容量投影。");
		Assert(pendingRestore.TryGetBudgetBalance(Faction.Defender, out long finalBalance, out reason)
			&& finalBalance == chargedBalance
			&& pendingRestore.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.AircraftOrder) == 1
			&& pendingRestore.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.AircraftOrderFulfillment) == 1,
			"订单完成只追加一次零金额交付事件，不得再次扣款或退款。");
		Assert(!pendingRestore.TryGetBudgetAircraftOrderQuote("f16c", Faction.Defender, airport.Id,
			emptyLoadout, out _, out reason) && reason.Contains("容量已满", StringComparison.Ordinal),
			"真实停放飞机必须继续占用机场容量。");

		SavedGameState completedState = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(pendingRestore.ExportState()))
			?? throw new InvalidOperationException("已完成航空订单存档序列化失败。");
		SimulationWorld completedRestore = new(seed: 202610320) { Mode = GameMode.FreeBattle };
		Assert(completedRestore.ImportState(completedState, out reason), reason);
		BudgetAircraftOrderSnapshot restoredOrder = completedRestore.GetBudgetAircraftOrderSnapshots().Single();
		Assert(restoredOrder.Status == BudgetAircraftOrderStatus.Fulfilled
			&& restoredOrder.FulfilledUnitId == producedAircraft.Id
			&& completedRestore.GetUnit(producedAircraft.Id)?.AircraftProductionOrderRequestId == "air-order.main",
			"已完成飞机、订单交付事件和实体订单关联必须共同往返存档。");
		Unit restoredAirport = completedRestore.GetUnit(airport.Id)
			?? throw new InvalidOperationException("已完成订单存档丢失了关联机场。");
		Unit restoredAircraft = completedRestore.GetUnit(producedAircraft.Id)
			?? throw new InvalidOperationException("已完成订单存档丢失了待起飞飞机。");
		double moveTargetX = Math.Min(completedRestore.MapWidthKm - 20.0, restoredAirport.X + 35.0);
		double moveTargetY = Math.Clamp(restoredAirport.Y + 18.0, 20.0, completedRestore.MapHeightKm - 20.0);
		double parkedX = restoredAircraft.X;
		double parkedY = restoredAircraft.Y;
		Assert(completedRestore.SetManualMoveDestination(restoredAircraft, moveTargetX, moveTargetY, out reason)
			&& restoredAircraft.AircraftPhysics.GroundState == AircraftGroundState.TakeoffRoll
			&& restoredAircraft.AircraftPhysics.GroundAirportId == restoredAirport.Id
			&& restoredAircraft.HasManualMoveDestination && !restoredAircraft.AutoControl,
			$"战中手动航路必须让生产完成的停场飞机使用现有机场起飞状态机，而不能把停放实体留在原地：{reason}");
		for (int step = 0; step < 600
			&& restoredAircraft.AircraftPhysics.GroundState != AircraftGroundState.Airborne; step++)
		{
			completedRestore.Update(0.5);
		}
		Assert(restoredAircraft.AircraftPhysics.GroundState == AircraftGroundState.Airborne
			&& restoredAircraft.AircraftPhysics.GroundAirportId is null
			&& Math.Abs(restoredAircraft.X - parkedX) + Math.Abs(restoredAircraft.Y - parkedY) > 0.25
			&& restoredAircraft.HasManualMoveDestination,
			"机场订单飞机必须由固定步起飞动力学离地，并保留同一手动航路指令。");

		SimulationWorld cancellation = CreateStartedAirportOrderWorld(StartingFundsUsd, 1, 20.0);
		Unit cancellationAirport = cancellation.Units.Single(unit => unit.Definition.Kind == UnitKind.Airport
			&& unit.Faction == Faction.Defender);
		Assert(cancellation.TryGetBudgetAircraftOrderQuote("f16c", Faction.Defender,
			cancellationAirport.Id, emptyLoadout, out BudgetPurchaseQuote? cancelQuote, out reason)
			&& cancelQuote is not null, reason);
		Assert(cancellation.TryGetBudgetBalance(Faction.Defender, out long beforeCancellation, out reason), reason);
		Assert(cancellation.TryCommitBudgetAircraftOrder("air-order.cancel", cancelQuote!, out _, out reason), reason);
		Assert(cancellation.TryCancelBudgetAircraftOrder("air-order.cancel", out bool alreadyCancelled, out reason)
			&& !alreadyCancelled, reason);
		Assert(cancellation.TryCancelBudgetAircraftOrder("air-order.cancel", out alreadyCancelled, out reason)
			&& alreadyCancelled
			&& cancellation.TryGetBudgetBalance(Faction.Defender, out long afterCancellation, out reason)
			&& afterCancellation == beforeCancellation
			&& cancellation.GetBudgetAircraftOrderSnapshots().Single().Status == BudgetAircraftOrderStatus.Refunded
			&& cancellation.GetBudgetAircraftProductionAirportSnapshots(Faction.Defender).Single()
				.OccupiedParkingSlots == 0,
			"取消未交付订单必须一次性全额退款，重放不能二次退款。");

		SimulationWorld airportLoss = CreateStartedAirportOrderWorld(StartingFundsUsd, 1, 20.0);
		Unit lostAirport = airportLoss.Units.Single(unit => unit.Definition.Kind == UnitKind.Airport
			&& unit.Faction == Faction.Defender);
		Assert(airportLoss.TryGetBudgetAircraftOrderQuote("f16c", Faction.Defender, lostAirport.Id,
			emptyLoadout, out BudgetPurchaseQuote? lossQuote, out reason) && lossQuote is not null, reason);
		Assert(airportLoss.TryGetBudgetBalance(Faction.Defender, out long beforeAirportLoss, out reason), reason);
		Assert(airportLoss.TryCommitBudgetAircraftOrder("air-order.airport-loss", lossQuote!, out _, out reason), reason);
		lostAirport.IsAlive = false;
		airportLoss.Update(0.1);
		IReadOnlyList<BudgetAircraftProductionAirportSnapshot> lostAirportSnapshots =
			airportLoss.GetBudgetAircraftProductionAirportSnapshots(Faction.Defender);
		Assert(airportLoss.GetBudgetAircraftOrderSnapshots().Single().Status == BudgetAircraftOrderStatus.Refunded
			&& airportLoss.TryGetBudgetBalance(Faction.Defender, out long afterAirportLoss, out reason)
			&& afterAirportLoss == beforeAirportLoss
			&& (lostAirportSnapshots.Count == 0 || lostAirportSnapshots.All(snapshot => !snapshot.IsAvailable))
			&& !airportLoss.Units.Any(unit => unit.Definition.Id == "f16c"),
			"机场在飞机实体生成前失效时必须取消订单并全额退款。");

		SimulationWorld insufficient = CreateStartedAirportOrderWorld(defenderFundsUsd: 1,
			parkingCapacity: 1, productionSeconds: 2.0);
		Unit poorAirport = insufficient.Units.Single(unit => unit.Definition.Kind == UnitKind.Airport
			&& unit.Faction == Faction.Defender);
		Assert(insufficient.TryGetBudgetAircraftOrderQuote("f16c", Faction.Defender, poorAirport.Id,
			emptyLoadout, out BudgetPurchaseQuote? poorQuote, out reason) && poorQuote is not null, reason);
		int poorUnitCount = insufficient.Units.Count;
		int poorLedgerCount = insufficient.GetBudgetLedgerSnapshot().Count;
		Assert(!insufficient.TryCommitBudgetAircraftOrder("air-order.insufficient", poorQuote!,
			out _, out reason) && reason.Contains("预算不足", StringComparison.Ordinal)
			&& insufficient.Units.Count == poorUnitCount
			&& insufficient.GetBudgetLedgerSnapshot().Count == poorLedgerCount,
			"余额不足的飞机生产订单必须无实体、无账本变更地原子失败。");
	}

	public static void RunTechnologyAirLogisticsSelfTest()
	{
		VerifyTechnologyAirLogisticsSupplyChain();
		Console.WriteLine("TECHTREE-AIR-LOGISTICS-SELF-TEST PASSED.");
	}

	private static void VerifyTechnologyAirLogisticsSupplyChain()
	{
		string reason;
		SimulationWorld world = new(seed: 2026111405) { Mode = GameMode.FreeBattle, IsPaused = true };
		BudgetMatchRules rules = CreateRules(world, StartingFundsUsd, 800_000_000);
		rules.AllowedUnitDefinitionIds.AddRange(new[]
		{
			"airport", "c130j30", "ch47f",
			"patriot_ecs_cp", "patriot_m903_pac3", "patriot_m985_tl"
		});
		rules.TechnologyTree!.AircraftProductionSeconds = 2.0;
		rules.TechnologyTree.AirportParkingCapacity = 3;
		foreach (BudgetFactionTechnologySetup faction in rules.TechnologyTree.Factions)
		{
			faction.InitiallyUnlockedUnitDefinitionIds.AddRange(new[]
			{
				"airport", "c130j30", "ch47f",
				"patriot_ecs_cp", "patriot_m903_pac3", "patriot_m985_tl"
			});
			faction.InitiallyUnlockedWeaponDefinitionIds.AddRange(new[]
			{
				"mim104c", "pac3_mse"
			});
		}
		Assert(world.TryBeginBudgetMatch(rules, out reason), reason);

		double midY = world.MapHeightKm * 0.5;
		// 部署基地机场 A (x=30, y=midY) 与 前进机场 B (x=60, y=midY)
		Assert(world.TryAddBudgetScenarioSetupGrant("logistics.airport-a", "airport", Faction.Defender,
			30.0, midY, null, out Unit? airportA, out reason) && airportA is not null, reason);
		Assert(world.TryAddBudgetScenarioSetupGrant("logistics.airport-b", "airport", Faction.Defender,
			60.0, midY, null, out Unit? airportB, out reason) && airportB is not null, reason);

		// 部署野战前沿 Patriot 阵地（ECS 指挥根 + M985 实体仓 + PAC-3 发射架，位于 x=45, y=midY）
		double fieldX = 45.0;
		double fieldY = midY;
		Assert(world.TryAddBudgetScenarioSetupGrant("logistics.field-ecs", "patriot_ecs_cp", Faction.Defender,
			fieldX, fieldY, null, out Unit? fieldEcs, out reason) && fieldEcs is not null, reason);
		Assert(world.TryAddBudgetScenarioSetupGrant("logistics.field-m985", "patriot_m985_tl", Faction.Defender,
			fieldX, fieldY, null, out Unit? fieldM985, out reason) && fieldM985 is not null, reason);
		Assert(world.TryAddBudgetScenarioSetupGrant("logistics.field-launcher", "patriot_m903_pac3", Faction.Defender,
			fieldX, fieldY, [new LoadoutEntry("mim104c", 4)], out Unit? launcher, out reason) && launcher is not null, reason);

		// 敌方靶标与基地司令部
		Assert(world.TryAddBudgetScenarioSetupGrant("logistics.defender-hq", "hq", Faction.Defender,
			world.MapWidthKm * 0.1, midY, null, out _, out reason), reason);
		Assert(world.TryAddBudgetScenarioSetupGrant("logistics.attacker-buk", "buk_m1", Faction.Attacker,
			world.MapWidthKm * 0.9, midY, null, out _, out reason), reason);

		LogisticsMaterialDefinition pac2Material = world.Catalog.LogisticsMaterials.Single(m =>
			string.Equals(m.WeaponId, "mim104c", StringComparison.OrdinalIgnoreCase));
		LogisticsMaterialDefinition spareParts = world.Catalog.LogisticsMaterials.Single(m =>
			string.Equals(m.Id, LogisticsMaterialCatalog.SparePartsGram, StringComparison.OrdinalIgnoreCase));

		// 配置机场仓储与实体仓容量及初始库存（在开战前通过场景资产安全接口注入）
		Assert(world.TryApplyScenarioInitialLogisticsState("logistics.airport-a", airportA, 500_000.0,
			[new LogisticsInventoryStack(pac2Material.Id, 4), new LogisticsInventoryStack(spareParts.Id, 2)], out reason), reason);
		Assert(world.TryApplyScenarioInitialLogisticsState("logistics.airport-b", airportB, 500_000.0,
			Array.Empty<LogisticsInventoryStack>(), out reason), reason);
		Assert(world.TryApplyScenarioInitialLogisticsState("logistics.field-m985", fieldM985, 20_000.0,
			Array.Empty<LogisticsInventoryStack>(), out reason), reason);

		// 在开战前建立野战阵地指挥根关联
		Assert(world.TrySetInitialScenarioCommandRootAssociation(fieldM985, fieldEcs, out reason), reason);
		Assert(world.TrySetInitialScenarioCommandRootAssociation(launcher, fieldEcs, out reason), reason);

		Assert(world.StartFreeBattle(out reason), reason);

		// 2. 玩家在科技树战局中订购 C-130J-30 战术运输机
		LoadoutEntry[] emptyLoadout = Array.Empty<LoadoutEntry>();
		Assert(world.TryGetBudgetAircraftOrderQuote("c130j30", Faction.Defender, airportA.Id,
			emptyLoadout, out BudgetPurchaseQuote? c130Quote, out reason) && c130Quote is not null, reason);
		Assert(c130Quote!.TotalUsd == 148_000_000, "C-130J-30 订单金额必须与官方Proxy采购基线 ($148M) 一致。");

		Assert(world.TryGetBudgetBalance(Faction.Defender, out long balanceBeforeC130, out reason), reason);
		Assert(world.TryCommitBudgetAircraftOrder("tech-air-c130", c130Quote, out bool committed, out reason)
			&& !committed, reason);
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long balanceAfterC130, out reason)
			&& balanceAfterC130 == balanceBeforeC130 - 148_000_000, "提交 C-130J-30 订单必须从账本原子扣款。");

		// 推进生产时间完成 C-130J-30 排产交付
		world.Update(2.25);
		BudgetAircraftOrderSnapshot c130Order = world.GetBudgetAircraftOrderSnapshots()
			.Single(o => o.RequestId == "tech-air-c130");
		Assert(c130Order.Status == BudgetAircraftOrderStatus.Fulfilled && c130Order.FulfilledUnitId.HasValue,
			"C-130J-30 订单生产完成必须履约。");
		Unit c130 = world.GetUnit(c130Order.FulfilledUnitId.Value)
			?? throw new InvalidOperationException("未找到生成的 C-130J-30 实体。");
		Assert(c130.Definition.Id == "c130j30"
			&& c130.AircraftPhysics.GroundState == AircraftGroundState.Parked
			&& c130.AircraftPhysics.GroundAirportId == airportA.Id,
			"生成的 C-130J-30 必须停放在机场 A。");
		Assert(LogisticsMaterialCompatibility.TryGetTransportDomain(c130.Definition, out var c130Domain)
			&& c130Domain == LogisticsTransportDomain.FixedWing
			&& c130.Definition.MaximumCargoMassKg == 21183,
			"生成的 C-130J-30 必须具备合法的固定翼跨运输域后勤能力。");

		// 3. 玩家向 C-130J-30 下达转运货单：将 2 枚 MIM-104C 和 1 份备件从机场 A 转运至机场 B
		c130.AirMission = AirMissionState.Combat;
		c130.DirectFlightControl = false;
		LogisticsTransferRequestLine[] c130Manifest =
		[
			new LogisticsTransferRequestLine(pac2Material.Id, 2),
			new LogisticsTransferRequestLine(spareParts.Id, 1)
		];
		Assert(world.StartLogisticsTransfer(c130, airportA, airportB, c130Manifest, out reason), reason);
		Assert(world.GetAvailableLogisticsStock(airportA, pac2Material.Id) == 2
			&& world.GetAvailableLogisticsStock(airportA, spareParts.Id) == 1,
			"下达转运货单后来源机场 A 必须原子锁定可用预留。");

		for (int step = 0; step < 10000 && c130.LogisticsTransferTask?.State != LogisticsTransferState.Completed; step++)
		{
			world.Update(0.1);
		}
		Assert(c130.LogisticsTransferTask?.State == LogisticsTransferState.Completed
			&& c130.AircraftPhysics.GroundState == AircraftGroundState.Parked
			&& c130.AircraftPhysics.GroundAirportId == airportB.Id
			&& c130.LogisticsCargo.Count == 0,
			"C-130J-30 必须完成机场转运并停靠在机场 B。");
		Assert(world.GetAvailableLogisticsStock(airportB, pac2Material.Id) == 2
			&& world.GetAvailableLogisticsStock(airportB, spareParts.Id) == 1
			&& world.GetAvailableLogisticsStock(airportA, pac2Material.Id) == 2
			&& world.GetAvailableLogisticsStock(airportA, spareParts.Id) == 1,
			"机场 B 必须精确入库 2 枚导弹与 1 份备件，机场 A 扣除对应实存。");

		// 4. 订购 CH-47F 旋翼直升机在机场 A 生产
		Assert(world.TryGetBudgetAircraftOrderQuote("ch47f", Faction.Defender, airportA.Id,
			emptyLoadout, out BudgetPurchaseQuote? ch47Quote, out reason) && ch47Quote is not null, reason);
		Assert(world.TryCommitBudgetAircraftOrder("tech-air-ch47", ch47Quote!, out committed, out reason)
			&& !committed, reason);
		world.Update(2.25);
		BudgetAircraftOrderSnapshot ch47Order = world.GetBudgetAircraftOrderSnapshots()
			.Single(o => o.RequestId == "tech-air-ch47");
		Assert(ch47Order.Status == BudgetAircraftOrderStatus.Fulfilled && ch47Order.FulfilledUnitId.HasValue,
			"CH-47F 订单必须在排产完成后履约。");
		Unit ch47 = world.GetUnit(ch47Order.FulfilledUnitId.Value)
			?? throw new InvalidOperationException("未找到生成的 CH-47F 实体。");
		Assert(LogisticsMaterialCompatibility.TryGetTransportDomain(ch47.Definition, out var ch47Domain)
			&& ch47Domain == LogisticsTransportDomain.RotaryWing,
			"CH-47F 必须具备合法的旋翼跨运输域后勤能力。");

		// 5. CH-47F 承运机场 A 剩余的 1 枚 MIM-104C 到野战 Patriot 阵地（fieldEcs）
		ch47.AirMission = AirMissionState.Combat;
		ch47.DirectFlightControl = false;
		LogisticsTransferRequestLine[] ch47Manifest =
		[
			new LogisticsTransferRequestLine(pac2Material.Id, 1)
		];
		Assert(world.StartLogisticsTransferToCommandGroup(ch47, airportA, fieldEcs, ch47Manifest,
			out Unit? receivingStorage, out reason) && receivingStorage?.Id == fieldM985.Id,
			$"CH-47F 调度到防空编组根阵地时必须自动绑定同组内的实体仓 fieldM985：{reason}");

		for (int step = 0; step < 10000 && ch47.LogisticsTransferTask?.State != LogisticsTransferState.Completed; step++)
		{
			world.Update(0.1);
		}
		Assert(ch47.LogisticsTransferTask?.State == LogisticsTransferState.Completed
			&& world.GetAvailableLogisticsStock(fieldM985, pac2Material.Id) == 1,
			$"CH-47F 必须完成野战交付并准确将弹药入库至 fieldM985 实体仓。taskState={ch47.LogisticsTransferTask?.State}; groundState={ch47.AircraftPhysics.GroundState}; x={ch47.X:F2}; y={ch47.Y:F2}; alt={ch47.AltitudeKm:F3}; taskReason={ch47.LogisticsTransferTask?.StatusReason}; destStock={world.GetAvailableLogisticsStock(fieldM985, pac2Material.Id)}");

		// 6. 前方发射架模拟消耗弹药清空为 0，并从 fieldM985 实体仓申请有限再装填
		launcher.Loadout.Single().RemainingCount = 0;
		launcher.EmptySinceSimulationSeconds = null;
		Assert(world.ReloadWeaponFromCommandGroup(launcher, pac2Material.Id, 1,
			out int queuedCount, out Unit? reloadSource, out reason)
			&& queuedCount == 1 && reloadSource?.Id == fieldM985.Id,
			$"发射架必须成功从实体仓建立有限再装填并锁定该枚弹药：{reason}");
		for (int step = 0; step < 2000 && launcher.GroundWeaponReloadTask != null
			&& launcher.GroundWeaponReloadTask.State != GroundWeaponReloadState.Completed; step++)
		{
			world.Update(0.1);
		}
		Assert(launcher.Loadout.Single().RemainingCount == 1
			&& world.GetAvailableLogisticsStock(fieldM985, pac2Material.Id) == 0,
			"发射架必须完成装填，弹药数增加为 1，实体仓库存扣减为 0。");

		// 7. 全流程全系统库存绝对守恒验证
		int totalPac2 = world.GetAvailableLogisticsStock(airportA, pac2Material.Id)
			+ world.GetAvailableLogisticsStock(airportB, pac2Material.Id)
			+ world.GetAvailableLogisticsStock(fieldM985, pac2Material.Id)
			+ (c130.LogisticsCargo.FirstOrDefault(s => s.MaterialId == pac2Material.Id)?.Count ?? 0)
			+ (ch47.LogisticsCargo.FirstOrDefault(s => s.MaterialId == pac2Material.Id)?.Count ?? 0)
			+ launcher.Loadout.Single().RemainingCount;
		int totalSpares = world.GetAvailableLogisticsStock(airportA, spareParts.Id)
			+ world.GetAvailableLogisticsStock(airportB, spareParts.Id)
			+ world.GetAvailableLogisticsStock(fieldM985, spareParts.Id)
			+ (c130.LogisticsCargo.FirstOrDefault(s => s.MaterialId == spareParts.Id)?.Count ?? 0)
			+ (ch47.LogisticsCargo.FirstOrDefault(s => s.MaterialId == spareParts.Id)?.Count ?? 0);

		Assert(totalPac2 == 4 && totalSpares == 2,
			$"科技树战中航空物流全流程物资绝对守恒（MIM-104C={totalPac2}/4, 备件={totalSpares}/2）。");

		Console.WriteLine("TECHTREE-AIR-LOGISTICS-DELIVERY: c130j30=fixed_wing; ch47f=rotary_wing; orders=2; transfers=2; reload=1; inventoryConserved=true; PASS");
	}

	private static SimulationWorld CreateStartedAirportOrderWorld(long defenderFundsUsd,
		int parkingCapacity, double productionSeconds)
	{
		SimulationWorld world = new(seed: 202610321) { Mode = GameMode.FreeBattle };
		BudgetMatchRules rules = CreateRules(world, StartingFundsUsd, defenderFundsUsd);
		rules.AllowedUnitDefinitionIds.Add("airport");
		rules.AllowedUnitDefinitionIds.Add("f16c");
		rules.TechnologyTree!.AircraftProductionSeconds = productionSeconds;
		rules.TechnologyTree.AirportParkingCapacity = parkingCapacity;
		foreach (BudgetFactionTechnologySetup faction in rules.TechnologyTree.Factions)
		{
			faction.InitiallyUnlockedUnitDefinitionIds.Add("airport");
			faction.InitiallyUnlockedUnitDefinitionIds.Add("f16c");
		}
		Assert(world.TryBeginBudgetMatch(rules, out string reason), reason);
		double midY = world.MapHeightKm * 0.5;
		Assert(world.TryAddBudgetScenarioSetupGrant("order-test.defender-hq", "hq", Faction.Defender,
			world.MapWidthKm * 0.2, midY, null, out _, out reason), reason);
		Assert(world.TryAddBudgetScenarioSetupGrant("order-test.attacker-buk", "buk_m1", Faction.Attacker,
			world.MapWidthKm * 0.8, midY, null, out _, out reason), reason);
		Assert(world.TryAddBudgetScenarioSetupGrant("order-test.airport", "airport", Faction.Defender,
			world.MapWidthKm * 0.3, midY, null, out _, out reason), reason);
		Assert(world.StartFreeBattle(out reason), reason);
		return world;
	}

	private static void VerifyPackagedTechnologyMode()
	{
		string scenarioDirectory = FindPackagedScenarioDirectory()
			?? throw new InvalidOperationException("无法从测试执行目录向上定位随包 StreamingAssets/Scenarios 内容目录。" );
		SimulationContentCatalog catalog = SimulationContentCatalog.BuiltIn;
		bool libraryOpened = BudgetScenarioLibrary.TryOpen(scenarioDirectory, catalog, null,
			out BudgetScenarioLibrary? openedLibrary, out string reason);
		Assert(libraryOpened && openedLibrary is not null,
			$"正式随包内容目录必须由现有 Core 场景加载器校验：{reason}");
		BudgetScenarioLibrary library = openedLibrary
			?? throw new InvalidOperationException($"正式随包内容目录加载器未返回可用库：{reason}");
		foreach ((string CampaignId, string Version) expectedCampaign in new[]
		{
			("campaign-attack-english-channel", "1.0.1"),
			("campaign-defense-russia-ukraine", "1.0.6")
		})
		{
			bool campaignFound = library.TryGetLatest(expectedCampaign.CampaignId,
				out BudgetScenarioPackageEntry? campaignEntry);
			if (campaignEntry is null)
			{
				string packageWarnings = string.Join(" | ", library.LoadWarnings.Where(warning =>
					warning.StartsWith(expectedCampaign.CampaignId + "-", StringComparison.OrdinalIgnoreCase)));
				throw new InvalidOperationException($"正式战役包 {expectedCampaign.CampaignId} 缺少可校验模板。加载诊断：{packageWarnings}");
			}
			BudgetScenarioTemplate campaignTemplate = campaignEntry.CreateTemplateCopy();
			string campaignFile = expectedCampaign.CampaignId + "-" + expectedCampaign.Version + ".sasmission";
			Assert(campaignFound && campaignEntry!.Identity.Version == expectedCampaign.Version
				&& campaignTemplate.Rules.PricePolicyVersion == catalog.UnitCosts.PolicyVersion
				&& catalog.UnitCosts.IsCompatibleFingerprint(campaignTemplate.Rules.PricePolicyVersion,
					campaignTemplate.Rules.PriceCatalogFingerprint)
				&& library.LoadWarnings.All(warning => !warning.StartsWith(campaignFile + "：",
					StringComparison.OrdinalIgnoreCase)),
				$"正式战役包 {expectedCampaign.CampaignId}@{expectedCampaign.Version} 必须使用当前价格政策及精确兼容的目录身份，并通过正式库加载。");
		}
		const string scenarioId = TechnologyScenarioPackageId;
		bool scenarioFound = library.TryGetLatest(scenarioId, out BudgetScenarioPackageEntry? entry);
		string scenarioPackageFile = scenarioId + "-" + TechnologyScenarioPackageVersion + ".sasmission";
		string? scenarioPackageWarning = library.LoadWarnings.FirstOrDefault(warning =>
			warning.StartsWith(scenarioPackageFile + "：", StringComparison.OrdinalIgnoreCase));
		string[] historicalPackagesWithInsufficientStorage = ["1.4.2", "1.4.3", "1.4.4"];
		bool historicalPackageFilesRetained = historicalPackagesWithInsufficientStorage.All(version =>
			File.Exists(Path.Combine(scenarioDirectory, scenarioId + "-" + version + ".sasmission")));
		bool historicalCapacityWarningsReported = historicalPackagesWithInsufficientStorage.All(version =>
			library.LoadWarnings.Any(warning =>
				warning.StartsWith(scenarioId + "-" + version + ".sasmission：", StringComparison.OrdinalIgnoreCase)
				&& warning.Contains("初始后勤库存质量超过", StringComparison.Ordinal)));
		Assert(scenarioPackageWarning is null && scenarioFound
			&& entry is not null && entry.HasTechnologyTree
			&& entry.Identity.Version == TechnologyScenarioPackageVersion
			&& historicalPackageFilesRetained && historicalCapacityWarningsReported
			&& library.Entries.Any(package => package.Identity.Id == scenarioId
				&& package.Identity.Version == "1.4.1")
			&& library.Entries.Any(package => package.Identity.Id == scenarioId
				&& package.Identity.Version == "1.4.0")
			&& library.Entries.Any(package => package.Identity.Id == scenarioId
				&& package.Identity.Version == "1.3.1")
			&& library.Entries.Any(package => package.Identity.Id == scenarioId
				&& package.Identity.Version == "1.3.0")
			&& library.Entries.Any(package => package.Identity.Id == scenarioId
				&& package.Identity.Version == "1.2.0")
			&& library.Entries.Any(package => package.Identity.Id == scenarioId
				&& package.Identity.Version == "1.1.0")
			&& library.Entries.Any(package => package.Identity.Id == scenarioId
				&& package.Identity.Version == "1.0.0"),
			$"正式库必须接受最新科技树内容包；旧版1.4.2–1.4.4保留原文件但因当前单元毛重超出旧仓储容量而隔离；found={scenarioFound}; "
			+ $"latest={entry?.Identity.Version}; warning={scenarioPackageWarning}; historicalFilesRetained={historicalPackageFilesRetained}; "
			+ $"historicalCapacityWarnings={historicalCapacityWarningsReported}; unrelatedQuarantinedPackages={library.LoadWarnings.Count}" );
		BudgetScenarioPackageEntry technologyEntry = entry
			?? throw new InvalidOperationException("正式场景库没有返回科技树包快照。" );
		BudgetScenarioTemplate template = technologyEntry.CreateTemplateCopy();
		BudgetScenarioPackageDocument previousFuelDocument = System.Text.Json.JsonSerializer.Deserialize<BudgetScenarioPackageDocument>(
			File.ReadAllText(Path.Combine(scenarioDirectory, scenarioId + "-1.4.2.sasmission")),
			BudgetScenarioPackageJson.Options)
			?? throw new InvalidOperationException("保留的1.4.2精确包文件不能读取。");
		BudgetScenarioTemplate previousFuelTemplate = previousFuelDocument.Scenario;
		var previousAttackerAirport = previousFuelTemplate.InitialAssets.Single(asset =>
			asset.RequestId == "attacker-airport");
		Assert(previousAttackerAirport.InitialLogisticsStorageCapacityKg == 65000.0
			&& previousAttackerAirport.InitialLogisticsInventory.Single(stack =>
				stack.MaterialId == LogisticsMaterialCatalog.AviationFuelTenthKg).Count == 400000,
			"1.4.3有限燃油储备调整必须新增版本，不得覆写1.4.2历史场景包的仓储或库存。");
		BudgetTechnologyTreeRules technology = template.Rules.TechnologyTree
			?? throw new InvalidOperationException("随包科技树规则未进入经过校验的包快照。" );
		BudgetScenarioInitialAsset[] initialAirports = template.InitialAssets
			.Where(asset => asset.DefinitionId == "airport" && asset.InitialLogisticsInventory.Count > 0)
			.ToArray();
		double[] initialAirportInventoryMassesKg = initialAirports.Select(asset => asset.InitialLogisticsInventory
			.Sum(stack => catalog.LogisticsMaterials.Single(material => material.Id == stack.MaterialId).MassKgPerUnit
				* stack.Count)).ToArray();
		bool eachAirportInventoryFitsStorage = initialAirports.Length == initialAirportInventoryMassesKg.Length;
		for (int airportIndex = 0; airportIndex < initialAirports.Length && eachAirportInventoryFitsStorage;
			airportIndex++)
		{
			eachAirportInventoryFitsStorage = initialAirportInventoryMassesKg[airportIndex]
				< (initialAirports[airportIndex].InitialLogisticsStorageCapacityKg ?? 0.0);
		}
		Assert(initialAirports.Length == 2
			&& initialAirports.All(asset => asset.InitialLogisticsStorageCapacityKg == 125_000.0)
			&& initialAirportInventoryMassesKg.All(massKg => Math.Abs(massKg - 121_124.50097975653) < 1e-6)
			&& eachAirportInventoryFitsStorage,
			$"科技树1.4.5机场仓储必须覆盖含AGM-65B/GAU-8/A单元包装的现有有限库存；airports={initialAirports.Length}; "
			+ $"inventoryKgPerAirport=[{string.Join(',', initialAirportInventoryMassesKg.Select(massKg => massKg.ToString("R", System.Globalization.CultureInfo.InvariantCulture)))}]; "
			+ $"capacities=[{string.Join(',', initialAirports.Select(asset => asset.InitialLogisticsStorageCapacityKg))}]");
		BudgetScenarioPackageDocument previousTechnologyDocument = System.Text.Json.JsonSerializer.Deserialize<BudgetScenarioPackageDocument>(
			File.ReadAllText(Path.Combine(scenarioDirectory, scenarioId + "-1.4.3.sasmission")),
			BudgetScenarioPackageJson.Options)
			?? throw new InvalidOperationException("保留的1.4.3精确包文件不能读取。");
		BudgetTechnologyTreeRules previousPackageTechnology = previousTechnologyDocument.Scenario.Rules.TechnologyTree
			?? throw new InvalidOperationException("科技树1.4.3兼容版本没有返回原始武器解锁规则。" );
		BudgetFactionTechnologySetup attackerTechnologySetup = technology.Factions.Single(setup =>
			setup.Faction == Faction.Attacker);
		BudgetFactionTechnologySetup previousAttackerTechnologySetup = previousPackageTechnology.Factions.Single(setup =>
			setup.Faction == Faction.Attacker);
		Assert(attackerTechnologySetup.InitiallyUnlockedWeaponDefinitionIds.Contains("m61a1",
			StringComparer.OrdinalIgnoreCase)
			&& !previousAttackerTechnologySetup.InitiallyUnlockedWeaponDefinitionIds.Contains("m61a1",
				StringComparer.OrdinalIgnoreCase),
			"1.4.5必须向攻击方提供既有M61A1机炮弹药池，使研发后的F-16C可报价SEAD挂载，同时保留1.4.3原包。" );
		BudgetTechnologyTreeRules legacyTechnology = library.Entries.Single(package =>
			package.Identity.Id == scenarioId && package.Identity.Version == "1.1.0")
			.CreateTemplateCopy().Rules.TechnologyTree
			?? throw new InvalidOperationException("旧版科技树包没有返回兼容规则。" );
		BudgetTechnologyTreeRules previousTechnology = library.Entries.Single(package =>
			package.Identity.Id == scenarioId && package.Identity.Version == "1.2.0")
			.CreateTemplateCopy().Rules.TechnologyTree
			?? throw new InvalidOperationException("上一版科技树包没有返回兼容规则。" );
		BudgetTechnologyTreeRules previousReleaseTechnology = library.Entries.Single(package =>
			package.Identity.Id == scenarioId && package.Identity.Version == "1.3.1")
			.CreateTemplateCopy().Rules.TechnologyTree
			?? throw new InvalidOperationException("科技树1.3.1兼容版本没有返回原始AI预算规则。" );
		string[] branches = technology.Nodes.Select(node => node.BranchId)
			.Where(branch => !string.Equals(branch, "baseline", StringComparison.OrdinalIgnoreCase))
			.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		BudgetScenarioObjective[] targetObjectives = template.Rules.MissionObjectiveSets
			.SelectMany(set => set.Conditions)
			.Where(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset).ToArray();
		Assert(template.SchemaVersion == BudgetScenarioTemplate.StrategicTargetRewardSchemaVersion
			&& technology.SchemaVersion == BudgetTechnologyTreeRules.SupportedSchemaVersion
			&& technology.OpponentAiPolicy == BudgetTechnologyAiPolicy.Standard
			&& technology.AiResearchBudgetFraction == 0.15
			&& technology.AiProcurementBudgetFraction == 0.75
			&& legacyTechnology.OpponentAiPolicy == BudgetTechnologyAiPolicy.Disabled
			&& previousTechnology.OpponentAiPolicy == BudgetTechnologyAiPolicy.Standard
			&& previousTechnology.AiProcurementBudgetFraction == 0.0
			&& previousReleaseTechnology.AiResearchBudgetFraction == 0.45
			&& previousReleaseTechnology.AiProcurementBudgetFraction == 0.45
			&& technology.UnitKillRewardPercent == 30
			&& targetObjectives.Length == 6
			&& targetObjectives.All(objective => objective.StrategicValueUsd > 0
				&& objective.TargetRewardUsd > 0 && objective.RequiredForVictory
				&& objective.VictoryWeight > 0 && !objective.StackWithUnitKillReward)
			&& branches.Length >= 6
			&& technology.Nodes.Any(node => node.PrerequisiteNodeIds.Count > 0
				&& technology.Nodes.Any(parent => parent.Id == node.PrerequisiteNodeIds[0]
					&& parent.PrerequisiteNodeIds.Count > 0))
			&& template.Rules.MissionObjectiveSets.Count == 2
			&& template.Rules.MissionObjectiveSets.All(set => set.Conditions.Count == 3
				&& set.Conditions.All(objective => template.InitialAssets.Any(asset =>
					asset.RequestId == objective.AssetRequestId && asset.Faction != set.VictoryFaction)))
			&& template.InitialAssets.Count(asset => catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
				&& definition.Kind == UnitKind.Airport) == 2
			&& !template.InitialAssets.Any(asset => asset.Faction == Faction.Attacker
				&& catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
				&& definition.Kind == UnitKind.Headquarters)
			&& template.InitialAssets.All(asset => !catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
				|| definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)),
			"正式包必须包含六个有效后续分支、至少两级前置、双方各三个敌方实际资产目标与机场，攻击方没有大本营，且不开局空中刷出飞机。" );
		(string RequestId, string WeaponId, int Count)[] expectedInitialAirDefenseLoadouts =
		[
			("defender-hawk", "mim23k", 3),
			("defender-gepard", "gepard", 120),
			("attacker-osa", "9m33m3_osa", 6),
			("attacker-buk", "buk", 4)
		];
		foreach ((string requestId, string weaponId, int count) in expectedInitialAirDefenseLoadouts)
		{
			BudgetScenarioInitialAsset asset = template.InitialAssets.Single(item => item.RequestId == requestId);
			Assert(asset.InitialLoadout is { Count: 1 } loadout
				&& loadout[0].WeaponId == weaponId && loadout[0].Count == count,
				$"版本化正式场景必须为 {requestId} 明确配置有效起始弹药 {weaponId}×{count}，不能用空挂载冒充防空守备。");
		}
		Assert(!BudgetMatchScenarioFactory.TryCreateTechnologyScenarioForFaction(
			"campaign-defense-russia-ukraine", Faction.Attacker, catalog, null, library,
			out _, out _), "阵营选择专用工厂不得把旧的非科技树预算关伪装成科技树模式。" );

		foreach (Faction playerFaction in Enum.GetValues(typeof(Faction)).Cast<Faction>())
		{
			Assert(BudgetMatchScenarioFactory.TryCreateTechnologyScenarioForFaction(scenarioId,
				playerFaction, catalog, null, library, out SimulationWorld? candidate, out reason)
				&& candidate is not null, $"正式包必须能由玩家选择 {playerFaction} 阵营创建Core战局：{reason}");
			SimulationWorld world = candidate!;
			BudgetMatchRules rules = world.ActiveBudgetRules
				?? throw new InvalidOperationException("创建的科技树战局缺少权威规则。" );
			Assert(world.HasTechnologyTreeMatch && world.PlayerFaction == playerFaction
				&& rules.ScenarioPackageVersion == technologyEntry.Identity.Version
				&& rules.ScenarioPackageContentSha256 == technologyEntry.Identity.ContentSha256
				&& rules.PricePolicyVersion == catalog.UnitCosts.PolicyVersion
				&& string.Equals(rules.PriceCatalogFingerprint, catalog.UnitCosts.Fingerprint,
					StringComparison.Ordinal)
				&& world.GetBudgetLedgerSnapshot().Count == template.InitialAssets.Count
				&& world.GetBudgetLedgerSnapshot().All(ledgerEntry =>
					ledgerEntry.PricePolicyVersion == catalog.UnitCosts.PolicyVersion
					&& string.Equals(ledgerEntry.PriceCatalogFingerprint, catalog.UnitCosts.Fingerprint,
						StringComparison.Ordinal))
				&& world.TryGetBudgetBalance(Faction.Defender, out long defenderBalance, out reason)
				&& defenderBalance == StartingFundsUsd
				&& world.TryGetBudgetBalance(Faction.Attacker, out long attackerBalance, out reason)
				&& attackerBalance == StartingFundsUsd
				&& world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.CompletedNodeIds.Contains(BaselineNodeId,
					StringComparer.OrdinalIgnoreCase) == true
				&& world.GetBudgetTechnologyFactionSnapshot(Faction.Attacker)?.CompletedNodeIds.Contains(BaselineNodeId,
					StringComparer.OrdinalIgnoreCase) == true,
				"玩家阵营选择只能改变本局操作者；双方初始资金、独立1980完成态及精确内容包身份必须由同一Core战局保存。" );
			foreach ((string grantRequestId, string weaponId, int count) in expectedInitialAirDefenseLoadouts)
			{
				BudgetLedgerEntry grant = world.GetBudgetLedgerSnapshot().Single(entry =>
					entry.Kind == BudgetLedgerEntryKind.ScenarioGrant && entry.RequestId == grantRequestId);
				Unit grantedUnit = world.GetUnit(grant.Units.Single().UnitId)
					?? throw new InvalidOperationException($"正式场景初始防空单位 {grantRequestId} 缺失。");
				Assert(grantedUnit.Loadout.Any(mounted => mounted.Definition.Id == weaponId
					&& mounted.RemainingCount == count),
					$"正式包创建的 {grantRequestId} 实体必须由Core实际持有 {weaponId}×{count}，不能只在作者文档显示挂载。");
			}

			Assert(BudgetMatchScenarioFactory.TryCreateTechnologyScenarioForFaction(scenarioId,
				playerFaction, catalog, null, library, out SimulationWorld? aiCandidate, out reason)
				&& aiCandidate is not null, $"AI 运行态回归必须能创建 {playerFaction} 玩家路线：{reason}");
			SimulationWorld aiWorld = aiCandidate!;
			Faction aiFaction = playerFaction == Faction.Defender ? Faction.Attacker : Faction.Defender;
			Assert(aiWorld.StartFreeBattle(out reason), $"{aiFaction} AI 对战必须正常开战：{reason}");
			Assert(!aiWorld.GetBudgetLedgerSnapshot().Any(entry => entry.Kind == BudgetLedgerEntryKind.Research),
				"启用的 AI 策略必须等到 Core 固定步读取本方状态后才提交研发，不得在菜单/部署阶段提前扣款。" );
			aiWorld.Update(0.05);
			BudgetLedgerEntry aiResearch = aiWorld.GetBudgetLedgerSnapshot()
				.SingleOrDefault(entry => entry.Kind == BudgetLedgerEntryKind.Research && entry.Faction == aiFaction
					&& entry.RequestId.StartsWith("ai-tech-", StringComparison.Ordinal))
				?? throw new InvalidOperationException($"{aiFaction} AI 未通过统一研发账本提交首个研究事务。" );
			Assert(!aiWorld.TryCancelBudgetResearch("player.cancel.opponent-ai-research", aiFaction,
				aiResearch.RequestId, out _, out reason)
				&& reason.Contains("玩家阵营", StringComparison.Ordinal)
				&& aiWorld.GetBudgetTechnologyFactionSnapshot(aiFaction)?.ActiveRequestId == aiResearch.RequestId
				&& aiWorld.GetBudgetLedgerSnapshot().All(entry => entry.RequestId != "player.cancel.opponent-ai-research"),
				"玩家控制的Core取消命令必须拒绝取消AI阵营研发，且不得修改任务或账本。" );
			bool hasAiBalance = aiWorld.TryGetBudgetBalance(aiFaction, out long aiBalance, out reason);
			bool hasPlayerBalance = aiWorld.TryGetBudgetBalance(playerFaction, out long playerBalance, out reason);
			Assert(aiWorld.GetBudgetTechnologyFactionSnapshot(aiFaction)?.ActiveRequestId == aiResearch.RequestId
				&& aiWorld.GetBudgetTechnologyFactionSnapshot(aiFaction)?.ActiveNodeId == aiResearch.RelatedRequestId
				&& aiWorld.GetBudgetTechnologyFactionSnapshot(playerFaction)?.ActiveNodeId is null
				&& hasAiBalance
				&& aiBalance == StartingFundsUsd - aiResearch.AmountUsd
				&& hasPlayerBalance
				&& playerBalance == StartingFundsUsd
				&& !aiWorld.GetBudgetLedgerSnapshot().Any(entry => entry.Kind is BudgetLedgerEntryKind.Purchase
					or BudgetLedgerEntryKind.AircraftOrder),
				$"AI 的首次研发必须使用本方资金和统一账本，不能改动玩家账户或免费生成单位：{reason}");
			SavedGameState aiResearchSave = JsonSerializer.Deserialize<SavedGameState>(
				JsonSerializer.Serialize(aiWorld.ExportState()))
				?? throw new InvalidOperationException("AI 研发状态无法序列化。" );
			SimulationWorld aiRestored = new(seed: 19801033, catalog: catalog) { Mode = GameMode.FreeBattle };
			Assert(aiRestored.ImportState(aiResearchSave, out reason)
				&& aiRestored.GetBudgetTechnologyFactionSnapshot(aiFaction)?.ActiveRequestId == aiResearch.RequestId
				&& aiRestored.TryGetBudgetBalance(aiFaction, out long restoredAiBalance, out reason)
				&& restoredAiBalance == aiBalance
				&& aiRestored.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Research
					&& entry.Faction == aiFaction) == 1,
				$"AI 已开始研发的节点、阵营身份与已扣资金必须通过同一运行存档精确恢复：{reason}");

			double sideX = playerFaction == Faction.Defender ? world.MapWidthKm * 0.25 : world.MapWidthKm * 0.75;
			double middleY = world.MapHeightKm * 0.5;
			Assert(!world.TryGetBudgetPurchaseQuote("tor_m1", playerFaction, sideX, middleY,
				null, out _, out reason) && reason.Contains("尚未", StringComparison.Ordinal),
				$"所选阵营 {playerFaction} 在研究前必须由Core拒绝锁定的Tor-M1。" );
			string initialUnitId = playerFaction == Faction.Defender ? "improved_hawk_m192" : "osa_akm_9a33";
			Assert(world.TryGetBudgetPurchaseQuote(initialUnitId, playerFaction, sideX, middleY,
				null, out BudgetPurchaseQuote? initialQuote, out reason) && initialQuote is not null,
				$"所选阵营 {playerFaction} 的真实初始科技应允许为初始火力报价：{reason}");
			Assert(world.StartFreeBattle(out reason), $"随包科技树战局必须进入统一Core交战阶段：{reason}");
			string requestId = "package-faction-research-" + playerFaction.ToString().ToLowerInvariant();
			Assert(world.TryStartBudgetResearch(requestId, playerFaction, "fighter-modern-1980s",
				out bool alreadyStarted, out reason) && !alreadyStarted,
				$"同一正式包中的阵营必须能提交有价研发命令：{reason}");
			Assert(world.TryGetBudgetBalance(playerFaction, out long chargedBalance, out reason)
				&& chargedBalance == StartingFundsUsd - 22_000_000
				&& world.GetBudgetTechnologyFactionSnapshot(playerFaction)?.ActiveNodeId == "fighter-modern-1980s"
				&& world.GetBudgetTechnologyFactionSnapshot(playerFaction == Faction.Defender
					? Faction.Attacker : Faction.Defender)?.ActiveNodeId is null,
				"真实包的研发必须只扣所选阵营同一账本并保留对方独立状态。" );
			SavedGameState researchSave = JsonSerializer.Deserialize<SavedGameState>(
				JsonSerializer.Serialize(world.ExportState()))
				?? throw new InvalidOperationException("正式科技树包的运行态序列化失败。" );
			SimulationWorld restored = new(seed: 19801032) { Mode = GameMode.FreeBattle };
			Assert(restored.ImportState(researchSave, out reason)
				&& restored.PlayerFaction == playerFaction
				&& restored.ActiveBudgetRules?.ScenarioPackageContentSha256 == technologyEntry.Identity.ContentSha256
				&& restored.GetBudgetTechnologyFactionSnapshot(playerFaction)?.ActiveNodeId == "fighter-modern-1980s"
				&& restored.TryGetBudgetBalance(playerFaction, out long restoredBalance, out reason)
				&& restoredBalance == chargedBalance,
				$"包身份、玩家阵营、研发进度和扣费必须通过既有运行存档恢复：{reason}");

			foreach (BudgetScenarioObjective objective in rules.MissionObjectiveSets
				.Single(set => set.VictoryFaction == playerFaction).Conditions)
			{
				Unit target = world.GetBudgetLedgerSnapshot()
					.Single(entry => entry.RequestId == objective.AssetRequestId).Units
					.Select(snapshot => world.GetUnit(snapshot.UnitId)).Single(unit => unit is not null)!;
				target.IsAlive = false;
			}
			world.Update(0.05);
			Assert(!world.GetBudgetLedgerSnapshot().Any(ledgerEntry =>
				ledgerEntry.Kind is BudgetLedgerEntryKind.UnitKillReward or BudgetLedgerEntryKind.StrategicTargetReward)
				&& world.TryGetBudgetBalance(playerFaction, out long noHitRewardBalance, out reason)
				&& noHitRewardBalance == chargedBalance,
				"仅直接改写目标存活状态以验收胜利条件时不能伪造毁伤归因或发放击毁奖励。");
			bool restartSucceeded = BudgetMatchScenarioFactory.TryRestart(world, catalog,
				out SimulationWorld? restarted, out reason, null, library);
			Assert(!string.IsNullOrWhiteSpace(world.Outcome) && restartSucceeded && restarted is not null,
				"正式包的干净重试必须按精确版本身份重建，测试触发的终态只用于验证重启入口。" );
			SimulationWorld restartedWorld = restarted
				?? throw new InvalidOperationException("正式包重试没有返回新战局实例。" );
			Assert(restartedWorld.PlayerFaction == playerFaction
				&& restartedWorld.ActiveBudgetRules?.ScenarioPackageContentSha256 == technologyEntry.Identity.ContentSha256
				&& restartedWorld.GetBudgetTechnologyFactionSnapshot(playerFaction)?.CompletedNodeIds
					.SequenceEqual(new[] { BaselineNodeId }, StringComparer.OrdinalIgnoreCase) == true
				&& restartedWorld.TryGetBudgetBalance(Faction.Defender, out long restartedDefender, out reason)
				&& restartedDefender == StartingFundsUsd
				&& restartedWorld.TryGetBudgetBalance(Faction.Attacker, out long restartedAttacker, out reason)
				&& restartedAttacker == StartingFundsUsd,
				"按正式包重试必须保留所选玩家阵营并重置双方科技、资金、损失与研发历史。" );

			VerifyAiGroundProcurement(technologyEntry, playerFaction, catalog);
		}

		VerifyPackagedResearchUnlockGate(technologyEntry, catalog);
		VerifyFormalThreeObjectiveAiBattle(technologyEntry, catalog);
	}

	private static void VerifyFormalThreeObjectiveAiBattle(BudgetScenarioPackageEntry packageEntry,
		SimulationContentCatalog catalog)
	{
		string reason;
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		template.Rules.PlayerFaction = Faction.Defender;
		BudgetScenarioObjective[] objectives = template.Rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == Faction.Attacker).Conditions
			.Where(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
				&& objective.RequiredForVictory).ToArray();
		Assert(packageEntry.Identity.Version == "1.4.5" && objectives.Length == 3
			&& objectives.All(objective => objective.TargetRewardUsd > 0
				&& template.InitialAssets.Any(asset => asset.RequestId == objective.AssetRequestId
					&& asset.Faction == Faction.Defender)),
			"正式科技树三目标回归必须保留最新科技树包的三个真实守方战略资产及其作者奖励，不得裁剪目标集合。");
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out reason) && candidate is not null,
			$"完整三目标AI战局必须通过正式Core工厂创建：{reason}");
		SimulationWorld world = candidate!;
		string agm65bMaterialId = SimulationWorld.GetLogisticsMaterialId("agm65b");
		string gau8aMaterialId = SimulationWorld.GetLogisticsMaterialId("gau8a");
		double gau8aPublishedPackageMassPerRoundKg = 1200.0 * 0.45359237 / 575.0;
		Assert(catalog.TryGetLogisticsMaterial(agm65bMaterialId, out LogisticsMaterialDefinition agm65bMaterial)
			&& agm65bMaterial.PayloadMassKgPerUnit > 0.0
			&& catalog.TryGetLogisticsMaterial(gau8aMaterialId, out LogisticsMaterialDefinition gau8aMaterial)
			&& gau8aMaterial.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(gau8aMaterial.MassKgPerUnit - gau8aPublishedPackageMassPerRoundKg) < 1e-9
			&& gau8aMaterial.EmptyPackagingMaterialId == LogisticsMaterialCatalog.Gau8aEmptyPackagingMaterialId,
			"1.4.5航空补给必须为AGM-65B与GAU-8/A完整弹药定义可追溯质量；GAU-8/A库存需保留公开CNU-332包装毛重及拆包余件。" );
		VerifyFiniteA10Rearm(catalog);
		VerifyPhoenixPackagingLogistics(catalog);
		VerifySidewinderPackagingLogistics(catalog);
		VerifyAim120dPackagingLogistics(catalog);
		VerifyAgm65bPackagingLogistics(catalog);
		VerifyAgm65fPackagingLogistics(catalog);
		VerifyAgm114l5PackagingLogistics(catalog);
		VerifyAgm114k2PackagingLogistics(catalog);
		VerifyAgm114n5PackagingLogistics(catalog);
		Unit[] initialAirports = world.Units.Where(unit => unit.Definition.Kind == UnitKind.Airport).ToArray();
		Assert(initialAirports.Length == 2
			&& initialAirports.Select(airport => airport.Faction).Distinct().Count() == 2
			&& initialAirports.All(airport => Math.Abs(airport.LogisticsStorageCapacityKg - 125000.0) < 1e-9
				&& airport.LogisticsInventory.Count == 4
				&& airport.LogisticsInventory.SingleOrDefault(stack => stack.MaterialId ==
					LogisticsMaterialCatalog.AviationFuelTenthKg)?.Count == 800000
				&& airport.LogisticsInventory.SingleOrDefault(stack => stack.MaterialId ==
					LogisticsMaterialCatalog.SparePartsGram)?.Count == 3000
				&& airport.LogisticsInventory.SingleOrDefault(stack => stack.MaterialId == agm65bMaterialId)?.Count == 72
				&& airport.LogisticsInventory.SingleOrDefault(stack => stack.MaterialId == gau8aMaterialId)?.Count == 4800),
			"1.4.5三目标战局必须从Core实际部署双方对称、容量有限且有限量的航空燃油、备件与GAU-8/AGM-65B补给库存；额外燃油仍受仓储容量约束且不是无限补给。");
		BudgetScenarioObjectiveSet attackerSet = template.Rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == Faction.Attacker);
		BudgetScenarioObjectiveSet defenderSet = template.Rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == Faction.Defender);
		Assert(world.StartFreeBattle(out reason), $"三目标正式科技树战局必须进入固定步战斗：{reason}");
		Dictionary<string, int> targetUnitIds = new(StringComparer.OrdinalIgnoreCase);
		foreach (BudgetScenarioObjective objective in objectives)
		{
			BudgetLedgerEntry grant = world.GetBudgetLedgerSnapshot().Single(entry =>
				entry.RequestId == objective.AssetRequestId && entry.Kind == BudgetLedgerEntryKind.ScenarioGrant);
			Assert(grant.Faction == Faction.Defender && grant.Units.Count == 1,
				$"正式战略目标必须对应一个实际授予单位：objective={objective.Id}; request={objective.AssetRequestId}");
			Unit target = world.GetUnit(grant.Units.Single().UnitId)
				?? throw new InvalidOperationException($"三目标战局缺少实际资产：{objective.AssetRequestId}");
			Assert(target.IsAlive && target.HitPoints > 0.0,
				$"正式战局开始时的战略目标必须真实存活：{objective.AssetRequestId}/{target.Definition.Id}");
			targetUnitIds.Add(objective.Id, target.Id);
		}
		HashSet<int> targetIds = targetUnitIds.Values.ToHashSet();
		HashSet<int> seenProjectileIds = new();
		Dictionary<int, (int SourceUnitId, int TargetUnitId, string WeaponId)> capturedStrikes = new();
		Dictionary<int, Projectile> capturedStrikeEntities = new();
		List<string> strikeLaunches = new();
		Dictionary<int, int> initialStrikePatrolLegs = new();
		List<(int UnitId, int LaneIndex, int LaneCount, double CenterXKm, double CenterYKm,
			double RadiusKm)> bestStrikePatrolLaneSnapshot = new();
	List<string> combatEvents = new();
	List<string> goAroundTransitions = new();
	int actualAirDefenseInterceptions = 0;
	int attackerA10TerrainCrashes = 0;
	HashSet<int> observedA10TerrainCrashUnitIds = new();
	List<string> trace = new();
		bool savedAtPartialObjectiveProgress = false;
		void ObserveCombatEvents(SimulationWorld observedWorld)
		{
		observedWorld.LogAdded += message =>
		{
			string a10CrashFlightState = string.Empty;
			if (message.Contains("固定翼复飞启动：", StringComparison.Ordinal)
				|| message.Contains("固定翼复飞结束：", StringComparison.Ordinal)
				|| message.Contains("固定翼复飞解除：", StringComparison.Ordinal))
			{
				if (goAroundTransitions.Count < 96)
					goAroundTransitions.Add($"t={observedWorld.ElapsedSimulationSeconds:R}:{message}");
			}
			if (message.Contains("拦截成功：Gepard 35mm", StringComparison.Ordinal)
				&& message.Contains("AGM-65B Maverick", StringComparison.Ordinal))
				actualAirDefenseInterceptions++;
			const string a10TerrainCrashPrefix = "地形撞击坠毁：A-10C Thunderbolt II #";
			int a10TerrainCrashPrefixIndex = message.IndexOf(a10TerrainCrashPrefix,
				StringComparison.Ordinal);
			if (a10TerrainCrashPrefixIndex >= 0)
			{
				int unitIdStart = a10TerrainCrashPrefixIndex + a10TerrainCrashPrefix.Length;
				int unitIdLength = 0;
				while (unitIdStart + unitIdLength < message.Length
					&& message[unitIdStart + unitIdLength] is >= '0' and <= '9')
					unitIdLength++;
				if (unitIdLength > 0 && int.TryParse(message.AsSpan(unitIdStart, unitIdLength),
					out int crashedUnitId))
				{
					// Resolve faction/platform against the durable purchase ledger after the
					// battle. At impact time the order may still be transitioning to fulfilled.
					observedA10TerrainCrashUnitIds.Add(crashedUnitId);
					Unit? crashedAircraft = observedWorld.Units.FirstOrDefault(unit => unit.Id == crashedUnitId);
					if (crashedAircraft?.AircraftPhysics is AircraftPhysicsState crashedPhysics)
					{
						a10CrashFlightState = $"[flightState mission={crashedAircraft.AirMission};"
							+ $"goAround={crashedPhysics.AirportGoAroundRecoveryActive};"
							+ $"vs={crashedPhysics.VerticalVelocityKmPerSecond * 1000.0:R}m/s;"
							+ $"fpa={crashedPhysics.FlightPathAngleDegrees:R};"
							+ $"pitch={crashedPhysics.PitchDegrees:R};"
							+ $"roll={crashedPhysics.RollDegrees:R}]";
					}
				}
			}
			if (combatEvents.Count >= 128 || !(message.Contains("击落：", StringComparison.Ordinal)
					|| message.Contains("命中：", StringComparison.Ordinal)
					|| message.Contains("规避：", StringComparison.Ordinal)
					|| message.Contains("受损返航：", StringComparison.Ordinal)
					|| message.Contains("地形撞击坠毁：", StringComparison.Ordinal)
					|| message.Contains("燃油耗尽：", StringComparison.Ordinal)
					|| message.Contains("燃油返场：", StringComparison.Ordinal)
					|| message.Contains("机场加油暂停：", StringComparison.Ordinal)
					|| message.Contains("机场补给暂停：", StringComparison.Ordinal)
					|| message.Contains("补给完成：", StringComparison.Ordinal)
					|| message.Contains("机场维修暂停：", StringComparison.Ordinal)
					|| message.Contains("维修完成：", StringComparison.Ordinal)
					|| message.Contains("击毁奖励：", StringComparison.Ordinal)
					|| message.Contains("拦截成功：", StringComparison.Ordinal)
					|| message.Contains("拦截失败：", StringComparison.Ordinal)))
					return;
			combatEvents.Add($"t={observedWorld.ElapsedSimulationSeconds:R}:{message}{a10CrashFlightState}");
			};
		}
		string CapturedStrikeState(int projectileId)
		{
			if (!capturedStrikeEntities.TryGetValue(projectileId, out Projectile? projectile)
				|| projectile is null)
				return "not-observed";
			if (projectile.IsAlive)
				return "in-flight";
			return string.IsNullOrWhiteSpace(projectile.TerminalReason)
				? "terminal-empty"
				: projectile.TerminalReason;
		}
		string DescribeTargetStrikes(string objectiveId, int targetId)
		{
			KeyValuePair<int, (int SourceUnitId, int TargetUnitId, string WeaponId)>[] targetStrikes =
				capturedStrikes.Where(entry => entry.Value.TargetUnitId == targetId)
					.OrderBy(entry => entry.Key).ToArray();
			string stateCounts = string.Join(',', targetStrikes
				.GroupBy(entry => CapturedStrikeState(entry.Key), StringComparer.Ordinal)
				.OrderBy(group => group.Key, StringComparer.Ordinal)
				.Select(group => $"{group.Key}:{group.Count()}"));
			string recent = string.Join(',', targetStrikes.TakeLast(3).Select(entry =>
			{
				if (!capturedStrikeEntities.TryGetValue(entry.Key, out Projectile? projectile)
					|| projectile is null)
					return $"{entry.Key}/{entry.Value.WeaponId}:not-observed";
				return $"{entry.Key}/{entry.Value.WeaponId}:{CapturedStrikeState(entry.Key)}"
					+ $"/{projectile.GuidancePhase}/age={projectile.AgeSeconds:R}"
					+ $"/pos=({projectile.X:R},{projectile.Y:R},{projectile.AltitudeKm:R})";
			}));
			return $"{objectiveId}#{targetId}:shots={targetStrikes.Length};states=[{stateCounts}];recent=[{recent}]";
		}
		ObserveCombatEvents(world);
		void CaptureInitialStrikePatrolLegs()
		{
			var currentStrikePatrols = world.Units.Where(unit => unit.IsAlive
				&& unit.Faction == Faction.Attacker && unit.IsAirUnit
				&& unit.MissionTask is { Status: UnitMissionTaskStatus.Active,
					Kind: UnitMissionTaskKind.PatrolWithinArea,
					AreaPatrolPattern: AreaPatrolPattern.ForwardLawnmowerSweep } task
				&& task.TaskId.StartsWith("ai-air-mission-", StringComparison.Ordinal))
				.Select(unit => (Unit: unit, Task: unit.MissionTask!))
				.ToArray();
			foreach ((Unit aircraft, UnitMissionTaskState task) in currentStrikePatrols)
			{
				initialStrikePatrolLegs[aircraft.Id] = UnitMissionTaskState.GetForwardLawnmowerRowIndex(
					task.PatrolLegIndex / 2, task.PatrolLaneIndex, task.PatrolLaneCount);
			}

			foreach (var patrolGroup in currentStrikePatrols.GroupBy(patrol =>
				(patrol.Task.WaypointXKm, patrol.Task.WaypointYKm, patrol.Task.PatrolRadiusKm,
					patrol.Task.PatrolLaneCount)))
			{
				var candidate = patrolGroup.Select(patrol =>
						(UnitId: patrol.Unit.Id, LaneIndex: patrol.Task.PatrolLaneIndex,
							LaneCount: patrol.Task.PatrolLaneCount,
							CenterXKm: patrol.Task.WaypointXKm, CenterYKm: patrol.Task.WaypointYKm,
							RadiusKm: patrol.Task.PatrolRadiusKm))
					.OrderBy(patrol => patrol.UnitId)
					.ToList();
				int candidateDistinctLanes = candidate.Select(patrol => patrol.LaneIndex).Distinct().Count();
				int bestDistinctLanes = bestStrikePatrolLaneSnapshot
					.Select(patrol => patrol.LaneIndex).Distinct().Count();
				if (candidate.Count > bestStrikePatrolLaneSnapshot.Count
					|| (candidate.Count == bestStrikePatrolLaneSnapshot.Count
						&& candidateDistinctLanes > bestDistinctLanes))
					bestStrikePatrolLaneSnapshot = candidate;
			}
		}
		void CaptureTargetStrikes()
		{
			foreach (Projectile projectile in world.Projectiles)
			{
				if (projectile.Faction != Faction.Attacker || projectile.TargetUnitId is not int targetId
					|| !targetIds.Contains(targetId)
					|| projectile.Weapon.Role is not (WeaponRole.AirToGround or WeaponRole.AntiRadiation
						or WeaponRole.AntiShip or WeaponRole.Ballistic))
					continue;
				// The test retains only the real entity object so terminal state remains observable after cleanup.
				// Refresh references every step because ImportState replaces live projectiles during the save/load case.
				capturedStrikeEntities[projectile.Id] = projectile;
				if (!seenProjectileIds.Add(projectile.Id))
					continue;
				capturedStrikes.Add(projectile.Id,
					(projectile.SourceUnitId, targetId, projectile.Weapon.Id));
				if (strikeLaunches.Count < 96)
				{
					Unit? source = world.GetUnit(projectile.SourceUnitId);
					Unit? target = world.GetUnit(targetId);
					string objectiveId = targetUnitIds.FirstOrDefault(entry => entry.Value == targetId).Key ?? "unknown";
					strikeLaunches.Add($"t={world.ElapsedSimulationSeconds:R}:{source?.Definition.Id ?? "removed"}#"
						+ $"{projectile.SourceUnitId}->{objectiveId}/{target?.Definition.Id ?? "removed"}#"
						+ $"{targetId};targetAlive={target?.IsAlive};projectileAlive={projectile.IsAlive};"
						+ $"weapon={projectile.Weapon.Id}");
				}
			}
		}
		void CaptureRewardAttributedTargetStrikes()
		{
			foreach (BudgetLedgerEntry reward in world.GetBudgetLedgerSnapshot().Where(entry =>
				entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
				&& targetIds.Contains(entry.RewardVictimUnitId)))
			{
				if (reward.RewardSourceProjectileId <= 0 || reward.RewardSourceUnitId <= 0
					|| string.IsNullOrWhiteSpace(reward.RewardWeaponDefinitionId)
					|| !targetIds.Contains(reward.RewardVictimUnitId))
				{
					throw new InvalidOperationException("Core目标奖励缺少实际命中弹体、来源单位、武器或受击目标归因。");
				}
				if (!seenProjectileIds.Add(reward.RewardSourceProjectileId))
					continue;
				capturedStrikes.Add(reward.RewardSourceProjectileId,
					(reward.RewardSourceUnitId, reward.RewardVictimUnitId,
						reward.RewardWeaponDefinitionId));
			}
		}
		const double maximumSimulationHours = 20.0;
		int maximumSteps = (int)Math.Ceiling(maximumSimulationHours * 3600.0
			/ SimulationWorld.FixedSimulationStepSeconds);
		int observedDestroyedTargetCount = 0;
		for (int step = 0; step < maximumSteps && world.Outcome is null; step++)
		{
			CaptureInitialStrikePatrolLegs();
			CaptureTargetStrikes();
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			CaptureInitialStrikePatrolLegs();
			CaptureTargetStrikes();

		int destroyedTargetCount = world.GetBudgetScenarioObjectiveProgressSnapshot().Count(item =>
			item.VictoryFaction == Faction.Attacker && item.Kind == BudgetScenarioObjectiveKind.DestroyAsset
				&& targetUnitIds.ContainsKey(item.ObjectiveId) && item.IsComplete);
			if (destroyedTargetCount > observedDestroyedTargetCount)
			{
				CaptureRewardAttributedTargetStrikes();
				observedDestroyedTargetCount = destroyedTargetCount;
			}
			if (!savedAtPartialObjectiveProgress && destroyedTargetCount == 1 && world.Outcome is null)
			{
				long balanceBeforeSave = world.TryGetBudgetBalance(Faction.Attacker,
					out long attackerBalance, out reason) ? attackerBalance
					: throw new InvalidOperationException(reason);
				int targetRewardCountBeforeSave = world.GetBudgetLedgerSnapshot().Count(entry =>
					entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
					&& targetIds.Contains(entry.RewardVictimUnitId));
				string[] progressBeforeSave = world.GetBudgetScenarioObjectiveProgressSnapshot()
					.Where(item => item.VictoryFaction == Faction.Attacker)
					.OrderBy(item => item.ObjectiveId, StringComparer.OrdinalIgnoreCase)
					.Select(item => item.ObjectiveId + "=" + item.IsComplete).ToArray();
				string[] patrolRoutesBeforeSave = world.Units
					.Where(unit => unit.MissionTask is { Status: UnitMissionTaskStatus.Active } task
						&& task.TaskId.StartsWith("ai-air-mission-", StringComparison.Ordinal))
					.OrderBy(unit => unit.Id)
					.Select(unit =>
					{
						UnitMissionTaskState task = unit.MissionTask!;
						return $"{unit.Id}:{task.PatrolLaneIndex}/{task.PatrolLaneCount}/{task.PatrolLegIndex}";
					}).ToArray();
				SavedGameState state = JsonSerializer.Deserialize<SavedGameState>(
					JsonSerializer.Serialize(world.ExportState()))
					?? throw new InvalidOperationException("单目标真实毁伤后的科技树运行态无法序列化。");
				SimulationWorld restored = new(seed: template.WorldSeed, catalog: catalog)
				{
					Mode = GameMode.FreeBattle
				};
				Assert(restored.ImportState(state, out reason),
					$"单目标已毁、其余目标仍可交战时必须恢复同一运行态：{reason}");
				world = restored;
				ObserveCombatEvents(world);
				foreach (int projectileId in capturedStrikeEntities
					.Where(entry => entry.Value.IsAlive)
					.Select(entry => entry.Key).ToArray())
					capturedStrikeEntities.Remove(projectileId);
				CaptureTargetStrikes();
				bool balanceRestored = world.TryGetBudgetBalance(Faction.Attacker,
					out long restoredBalance, out reason);
				int targetRewardCountAfterRestore = world.GetBudgetLedgerSnapshot().Count(entry =>
					entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
					&& targetIds.Contains(entry.RewardVictimUnitId));
				string[] progressAfterRestore = world.GetBudgetScenarioObjectiveProgressSnapshot()
					.Where(item => item.VictoryFaction == Faction.Attacker)
					.OrderBy(item => item.ObjectiveId, StringComparer.OrdinalIgnoreCase)
					.Select(item => item.ObjectiveId + "=" + item.IsComplete).ToArray();
				string[] patrolRoutesAfterRestore = world.Units
					.Where(unit => unit.MissionTask is { Status: UnitMissionTaskStatus.Active } task
						&& task.TaskId.StartsWith("ai-air-mission-", StringComparison.Ordinal))
					.OrderBy(unit => unit.Id)
					.Select(unit =>
					{
						UnitMissionTaskState task = unit.MissionTask!;
						return $"{unit.Id}:{task.PatrolLaneIndex}/{task.PatrolLaneCount}/{task.PatrolLegIndex}";
					}).ToArray();
				Assert(world.BattleStarted && world.Outcome is null && balanceRestored
					&& restoredBalance == balanceBeforeSave
					&& targetRewardCountAfterRestore == targetRewardCountBeforeSave
					&& progressAfterRestore.SequenceEqual(progressBeforeSave, StringComparer.Ordinal)
					&& patrolRoutesAfterRestore.SequenceEqual(patrolRoutesBeforeSave, StringComparer.Ordinal),
					$"单目标真实奖励、两项未完成目标、分区航线、账户和战局时钟必须在中途读档后保持一致：{reason}; "
					+ $"patrolBefore=[{string.Join(',', patrolRoutesBeforeSave)}]; "
					+ $"patrolAfter=[{string.Join(',', patrolRoutesAfterRestore)}]");
				savedAtPartialObjectiveProgress = true;
			}
			if ((step + 1) % 2000 == 0)
			{
				string targetState = string.Join(',', targetUnitIds.Select(entry =>
					$"{entry.Key}#{entry.Value}:{world.GetUnit(entry.Value)?.IsAlive}/{world.GetUnit(entry.Value)?.HitPoints:R}"));
				string aircraftStateAtTrace = string.Join('|', world.Units.Where(unit =>
					unit.Faction == Faction.Attacker && unit.IsAirUnit).Select(unit =>
					{
						Unit? hq = world.GetUnit(targetUnitIds["attacker.destroy-defender-hq"]);
						var radarContacts = world.GetRadarContacts(unit).ToArray();
						(double hqRangeKm, double hqBearingDegrees) = hq is null
							? (double.NaN, double.NaN)
							: world.MeasureSurfaceRangeAndHeading(unit.X, unit.Y, hq.X, hq.Y);
						double groundSpeedKmPerSecond = Math.Sqrt(
							unit.AircraftPhysics.VelocityXKmPerSecond * unit.AircraftPhysics.VelocityXKmPerSecond
							+ unit.AircraftPhysics.VelocityYKmPerSecond * unit.AircraftPhysics.VelocityYKmPerSecond);
						double groundTrackDegrees = groundSpeedKmPerSecond > 1E-06
							? Math.Atan2(unit.AircraftPhysics.VelocityYKmPerSecond,
								unit.AircraftPhysics.VelocityXKmPerSecond) * 180.0 / Math.PI
							: unit.HeadingDegrees;
						string hqContact = string.Join(',', radarContacts.Where(contact =>
							contact.UnitId == hq?.Id).Select(contact =>
							$"{contact.RangeKm:R}km/{contact.Detail}/{contact.Sources}/"
							+ $"esmBearing={contact.EsmObservation.BearingDegrees:R}"
							+ $"/signal={contact.EsmObservation.SignalStrength:R}/age={contact.EsmObservation.AgeSeconds:R}s"));
						string objectiveTracks = string.Join(',', radarContacts
							.Where(contact => contact.UnitId is int contactUnitId
								&& targetIds.Contains(contactUnitId))
							.OrderBy(contact => contact.UnitId)
							.Select(contact => $"{contact.UnitId}/{contact.Detail}/{contact.Sources}"
								+ $"@{contact.RangeKm:R}km/age={contact.AgeSeconds:R}s"));
						string esmCues = string.Join(',', radarContacts
							.Where(contact => contact.IsPassiveEsm && contact.EsmObservation.HasBearing)
							.OrderByDescending(contact => contact.EsmObservation.SignalStrength)
							.ThenBy(contact => contact.EsmObservation.AgeSeconds)
							.Take(3)
							.Select(contact => $"{contact.UnitId}:{contact.Classification}"
								+ $"@{contact.EsmObservation.BearingDegrees:R}"
								+ $"/{contact.EsmObservation.SignalStrength:R}/{contact.EsmObservation.AgeSeconds:R}s"));
						string task = unit.MissionTask is UnitMissionTaskState missionTask
							? $"{missionTask.Kind}/{missionTask.Status};center={missionTask.WaypointXKm:R}/{missionTask.WaypointYKm:R};"
								+ $"radius={missionTask.PatrolRadiusKm:R};leg={missionTask.PatrolLegIndex};"
								+ $"lane={missionTask.PatrolLaneIndex + 1}/{missionTask.PatrolLaneCount}"
							: "none";
						return $"{unit.Id}:{unit.Definition.Id}@{unit.X:R}/{unit.Y:R}/{unit.AltitudeKm:R};"
							+ $"heading={unit.HeadingDegrees:R};groundTrack={groundTrackDegrees:R};"
							+ $"hqRange={hqRangeKm:R};hqBearing={hqBearingDegrees:R};"
							+ $"hqRelative={Math.IEEERemainder(hqBearingDegrees - unit.HeadingDegrees, 360.0):R};"
							+ $"speed={unit.AircraftPhysics.SpeedKph:R};fuel={unit.AircraftPhysics.FuelMassKg:R};"
							+ $"goAround={unit.AircraftPhysics.AirportGoAroundRecoveryActive};"
							+ $"verticalSpeed={unit.AircraftPhysics.VerticalVelocityKmPerSecond * 1000.0:R};"
							+ $"fpa={unit.AircraftPhysics.FlightPathAngleDegrees:R};"
							+ $"pitch={unit.AircraftPhysics.PitchDegrees:R};roll={unit.AircraftPhysics.RollDegrees:R};"
							+ $"mission={unit.AirMission};task={task};intent={unit.AutomaticEngagementIntent?.Phase}/{unit.AutomaticEngagementIntent?.TargetUnitId};"
							+ $"stores={string.Join('/', unit.Loadout.Where(mounted => mounted.Definition.Role is
								WeaponRole.AirToGround or WeaponRole.AntiRadiation or WeaponRole.AntiShip or WeaponRole.Ballistic)
								.Select(mounted => mounted.Definition.Id + '=' + mounted.RemainingCount))};"
							+ $"hqTrack=[{hqContact}];objectiveTracks=[{objectiveTracks}];esmCues=[{esmCues}]";
					}));
			string targetStrikeState = string.Join(" | ", objectives.Select(objective =>
				DescribeTargetStrikes(objective.Id, targetUnitIds[objective.Id])));
			string traceEntry = $"t={world.ElapsedSimulationSeconds:R}; targets={targetState}; "
					+ $"strikes={capturedStrikes.Count}; attackerOrders={world.GetBudgetAircraftOrderSnapshots()
						.Count(order => order.Faction == Faction.Attacker)}; aircraft=[{aircraftStateAtTrace}]; "
					+ $"strikeStates=[{targetStrikeState}]; "
					+ $"outcome={world.Outcome ?? "ongoing"}";
				trace.Add(traceEntry);
				Console.WriteLine($"TECHTREE-AI-TRACE: {traceEntry}");
			}
		}

		BudgetScenarioObjectiveProgress[] finalProgress = world.GetBudgetScenarioObjectiveProgressSnapshot().ToArray();
		bool attackerObjectivesComplete = finalProgress.Where(item => item.VictoryFaction == Faction.Attacker)
			.All(item => item.IsComplete);
		bool defenderObjectivesComplete = finalProgress.Where(item => item.VictoryFaction == Faction.Defender)
			.All(item => item.IsComplete);
		BudgetLedgerEntry[] targetRewards = world.GetBudgetLedgerSnapshot()
			.Where(entry => entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
				&& targetIds.Contains(entry.RewardVictimUnitId)).ToArray();
		foreach (BudgetScenarioObjective objective in objectives)
		{
			int targetId = targetUnitIds[objective.Id];
			Unit? target = world.GetUnit(targetId);
			bool targetAlive = target?.IsAlive == true;
			bool targetDestroyed = !targetAlive;
			BudgetScenarioObjectiveProgress progress = finalProgress.Single(item =>
				item.VictoryFaction == Faction.Attacker && item.ObjectiveId == objective.Id);
			BudgetLedgerEntry[] rewardsForTarget = targetRewards.Where(entry =>
				entry.RewardVictimUnitId == targetId).ToArray();
			Assert(progress.IsComplete == targetDestroyed
				&& rewardsForTarget.Length == (targetAlive ? 0 : 1)
				&& (targetAlive || (rewardsForTarget[0].Faction == Faction.Attacker
					&& rewardsForTarget[0].AmountUsd == objective.TargetRewardUsd
					&& rewardsForTarget[0].RelatedRequestId == objective.AssetRequestId
					&& capturedStrikes.TryGetValue(rewardsForTarget[0].RewardSourceProjectileId,
						out var strike) && strike.SourceUnitId == rewardsForTarget[0].RewardSourceUnitId
					&& strike.TargetUnitId == targetId)),
				$"真实三目标战局中，目标进度/归因奖励/实际攻击弹体必须一一对应且只结算一次："
				+ $"objective={objective.Id}; target={(target is null ? "removed" : $"alive/{target.HitPoints:R}")}; "
				+ $"progress={progress.IsComplete}; rewards={string.Join(',', rewardsForTarget.Select(entry =>
					$"{entry.Faction}:{entry.AmountUsd}/P{entry.RewardSourceProjectileId}"))}");
		}
		bool attackerVictory = world.Outcome == "预算作战胜利：进攻方完成关卡目标。";
		bool draw = world.Outcome == "预算作战和局：双方在同一仿真步达成关卡目标。";
		int[] strikePatrolRows = initialStrikePatrolLegs.Values
			.ToArray();
		int largestStrikeLaneCount = bestStrikePatrolLaneSnapshot
			.Select(lane => lane.LaneCount).DefaultIfEmpty(0).Max();
		int distinctLargestStrikeLanes = bestStrikePatrolLaneSnapshot
			.Select(lane => lane.LaneIndex).Distinct().Count();
		int[] plannedStrikeRows = bestStrikePatrolLaneSnapshot
			.SelectMany(lane => Enumerable.Range(0,
				UnitMissionTaskState.GetPatrolWaypointCount(AreaPatrolPattern.ForwardLawnmowerSweep,
					lane.LaneIndex, lane.LaneCount) / 2)
				.Select(ordinal => UnitMissionTaskState.GetForwardLawnmowerRowIndex(ordinal,
					lane.LaneIndex, lane.LaneCount)))
			.ToArray();
		int[] uniquePlannedStrikeRows = plannedStrikeRows.Distinct().ToArray();
		var laneSnapshotReference = bestStrikePatrolLaneSnapshot.FirstOrDefault();
		Assert(initialStrikePatrolLegs.Count >= 3 && strikePatrolRows.Distinct().Count() >= 3
			&& bestStrikePatrolLaneSnapshot.Count >= 3
			&& bestStrikePatrolLaneSnapshot.Count == largestStrikeLaneCount
			&& largestStrikeLaneCount >= 3 && distinctLargestStrikeLanes == largestStrikeLaneCount
			&& uniquePlannedStrikeRows.Length == UnitMissionTaskState.ForwardLawnmowerSearchRowCount
			&& plannedStrikeRows.Length == uniquePlannedStrikeRows.Length,
			$"同场科技树AI的攻击机编组必须动态占用互不重复的公开部署区分区航线，不能只错开起始航点后重复扫同一完整区域；"
			+ $"aircraft={string.Join(',', initialStrikePatrolLegs.OrderBy(pair => pair.Key)
				.Select(pair => $"{pair.Key}:row{pair.Value}"))}; "
			+ $"cohort={bestStrikePatrolLaneSnapshot.Count}/{largestStrikeLaneCount}"
				+ $"@{laneSnapshotReference.CenterXKm:R}/{laneSnapshotReference.CenterYKm:R}"
				+ $"/r={laneSnapshotReference.RadiusKm:R}; "
			+ $"lanes={string.Join(',', bestStrikePatrolLaneSnapshot.OrderBy(patrol => patrol.UnitId)
				.Select(patrol => $"{patrol.UnitId}:{patrol.LaneIndex + 1}/{patrol.LaneCount}"))}; "
			+ $"plannedRows={uniquePlannedStrikeRows.Length}/{UnitMissionTaskState.ForwardLawnmowerSearchRowCount}; "
			+ $"duplicateRows={plannedStrikeRows.Length - uniquePlannedStrikeRows.Length}");
		string aircraftState = string.Join(" | ", world.Units.Where(unit => unit.Faction == Faction.Attacker
			&& unit.IsAirUnit).Select(unit =>
		{
			Unit? hq = world.GetUnit(targetUnitIds["attacker.destroy-defender-hq"]);
			RadarDebugSnapshot hqDebug = hq is null
				? new RadarDebugSnapshot(0, 0, string.Empty, double.NaN, double.NaN,
					double.NaN, double.NaN, RadarBand.None, "NO-HQ", 0.0, 0.0, 0.0,
					0.0, false, 0.0, TacticalTrackSource.None)
				: world.GetRadarDebugSnapshot(unit, hq);
			(double hqRangeKm, double hqBearingDegrees) = hq is null
				? (double.NaN, double.NaN)
				: world.MeasureSurfaceRangeAndHeading(unit.X, unit.Y, hq.X, hq.Y);
			double groundTrackDegrees = Math.Sqrt(
				unit.AircraftPhysics.VelocityXKmPerSecond * unit.AircraftPhysics.VelocityXKmPerSecond
				+ unit.AircraftPhysics.VelocityYKmPerSecond * unit.AircraftPhysics.VelocityYKmPerSecond) > 1E-6
				? Math.Atan2(unit.AircraftPhysics.VelocityYKmPerSecond,
					unit.AircraftPhysics.VelocityXKmPerSecond) * 180.0 / Math.PI
				: unit.HeadingDegrees;
			string gau8 = string.Join(',', unit.Loadout.Where(mounted =>
				mounted.Definition.Id.Equals("gau8a", StringComparison.OrdinalIgnoreCase))
				.Select(mounted => mounted.RemainingCount));
			string hqTracks = string.Join(',', world.GetRadarContacts(unit).Where(contact =>
				contact.UnitId == hq?.Id).Select(contact =>
				$"{contact.Detail}/{contact.Sources}@{contact.RangeKm:R}km/esm={contact.EsmObservation.BearingDegrees:R}+/-{contact.EsmObservation.SignalStrength:R}/age={contact.AgeSeconds:R}s"));
			string esmCues = string.Join(',', world.GetRadarContacts(unit)
				.Where(contact => contact.IsPassiveEsm && contact.EsmObservation.HasBearing)
				.OrderByDescending(contact => contact.EsmObservation.SignalStrength)
				.ThenBy(contact => contact.EsmObservation.AgeSeconds)
				.Take(8)
				.Select(contact => $"{contact.UnitId}:{contact.Classification}/{contact.EsmObservation.Band}"
					+ $"@{contact.EsmObservation.BearingDegrees:R}/signal={contact.EsmObservation.SignalStrength:R}"
					+ $"/age={contact.EsmObservation.AgeSeconds:R}s"));
			string missionTask = unit.MissionTask is UnitMissionTaskState task
				? $"{task.TaskId}/{task.Kind}:{task.Status};center={task.WaypointXKm:R}/{task.WaypointYKm:R};"
					+ $"radius={task.PatrolRadiusKm:R};leg={task.PatrolLegIndex};lane={task.PatrolLaneIndex + 1}/{task.PatrolLaneCount}"
				: "none";
			return $"{unit.Id}:{unit.Definition.Id};alive={unit.IsAlive};pos={unit.X:R}/{unit.Y:R}/{unit.AltitudeKm:R};"
				+ $"heading={unit.HeadingDegrees:R};groundTrack={groundTrackDegrees:R};hqRange={hqRangeKm:R};hqBearing={hqBearingDegrees:R};"
				+ $"hqRelative={Math.IEEERemainder(hqBearingDegrees - unit.HeadingDegrees, 360.0):R};"
				+ $"hqDebug={hqDebug.Detected}/{hqDebug.Source}/{hqDebug.AspectDegrees:R}/{hqDebug.TrackQuality:R};"
				+ $"speed={unit.AircraftPhysics.SpeedKph:R};fuel={unit.AircraftPhysics.FuelMassKg:R};"
				+ $"ground={unit.AircraftPhysics.GroundState};mission={unit.AirMission};"
				+ $"serviceDue={unit.ServiceCompleteSimulationSeconds:R};serviceBlock={unit.AirServiceBlockReason};"
				+ $"task={missionTask};"
				+ $"intent={unit.AutomaticEngagementIntent?.Phase}/{unit.AutomaticEngagementIntent?.TargetUnitId};"
				+ $"gau8={gau8};stores={string.Join('/', unit.Loadout.Where(mounted => mounted.Definition.Role is
					WeaponRole.AirToGround or WeaponRole.AntiRadiation or WeaponRole.AntiShip or WeaponRole.Ballistic)
					.Select(mounted => mounted.Definition.Id + '=' + mounted.RemainingCount))};"
				+ $"targetTracks={hqTracks};strongestEsmCues=[{esmCues}]";
		}));
		string aircraftOrders = string.Join(" | ", world.GetBudgetAircraftOrderSnapshots()
			.Where(order => order.Faction == Faction.Attacker).Select(order =>
			$"{order.RequestId}:{order.DefinitionId}/{order.Status}/unit={order.FulfilledUnitId}"));
	BudgetAircraftOrderSnapshot[] attackerAircraftOrders = world.GetBudgetAircraftOrderSnapshots()
		.Where(order => order.Faction == Faction.Attacker && order.Status == BudgetAircraftOrderStatus.Fulfilled
			&& order.DefinitionId.Equals("a10c", StringComparison.OrdinalIgnoreCase)).ToArray();
	HashSet<int> attackerA10UnitIds = attackerAircraftOrders
		.Where(order => order.FulfilledUnitId.HasValue)
		.Select(order => order.FulfilledUnitId!.Value).ToHashSet();
	attackerA10TerrainCrashes = observedA10TerrainCrashUnitIds.Count(attackerA10UnitIds.Contains);
	string failureTraceSummary = trace.Count <= 36
		? string.Join(" | ", trace)
		: string.Join(" | ", trace.Take(12).Concat(trace.TakeLast(24)));
	Assert(attackerAircraftOrders.Length > 0 && attackerAircraftOrders.All(order =>
			order.InitialLoadout.SingleOrDefault(entry => entry.WeaponId == "agm65b")?.Count == 9
			&& order.InitialLoadout.SingleOrDefault(entry => entry.WeaponId == "gau8a")?.Count == 800),
			"正式科技树AI采购A-10C时必须使用含公开质量的AGM-65B与GAU-8/A任务挂载，确保机场库存能够按实际型号补弹。");
		string airportLogistics = string.Join(" | ", world.Units.Where(unit => unit.Faction == Faction.Attacker
			&& unit.Definition.Kind == UnitKind.Airport).Select(unit =>
			$"{unit.Id}:{unit.Label};capacity={unit.LogisticsStorageCapacityKg:R}kg;"
			+ $"inventory={string.Join(',', unit.LogisticsInventory.Select(stack => stack.MaterialId + '=' + stack.Count))}"));
		BudgetTechnologyFactionSnapshot? attackerTechnology =
			world.GetBudgetTechnologyFactionSnapshot(Faction.Attacker);
		string technologyState = attackerTechnology is null ? "unavailable"
			: $"active={attackerTechnology.ActiveNodeId}/{attackerTechnology.ProgressSeconds:R};"
				+ $"completed={string.Join(',', attackerTechnology.CompletedNodeIds)}";
		string strikeTargetSummary = string.Join(" | ", objectives.Select(objective =>
			DescribeTargetStrikes(objective.Id, targetUnitIds[objective.Id])));
	Assert(attackerObjectivesComplete && (attackerVictory || draw)
		&& actualAirDefenseInterceptions > 0
		&& attackerA10TerrainCrashes == 0
		&& (!defenderObjectivesComplete || world.Outcome is "预算作战胜利：防守方完成关卡目标。" or "预算作战和局：双方在同一仿真步达成关卡目标。")
			&& capturedStrikes.Count > 0
			&& objectives.All(objective => capturedStrikes.Values.Any(strike =>
				strike.TargetUnitId == targetUnitIds[objective.Id])),
			$"二十小时长战真实AI战局必须完成三个公开目标且只在Core条件完整时结束；"
			+ $"attackerComplete={attackerObjectivesComplete}; defenderComplete={defenderObjectivesComplete}; "
			+ $"strikes={capturedStrikes.Count}; actualGepardA10MissileInterceptions={actualAirDefenseInterceptions}; "
			+ $"attackerA10TerrainCrashes={attackerA10TerrainCrashes}"
			+ $"(unitIds={string.Join(',', observedA10TerrainCrashUnitIds.Intersect(attackerA10UnitIds).OrderBy(static id => id))}); "
			+ $"outcome={world.Outcome ?? "ongoing"}; "
			+ $"attackerTechnology=[{technologyState}]; attackerAircraft=[{aircraftState}]; "
			+ $"orders=[{aircraftOrders}]; attackerAirports=[{airportLogistics}]; "
			+ $"objectiveStrikeSummary=[{strikeTargetSummary}]; strikeLaunches=[{string.Join(" | ", strikeLaunches)}]; "
			+ $"goAroundTransitions=[{string.Join(" | ", goAroundTransitions)}]; "
			+ $"combatEvents=[{string.Join(" | ", combatEvents.TakeLast(40))}]; "
			+ $"traceSamples={trace.Count}; traceHeadAndTail=[{failureTraceSummary}]");
		string objectiveResults = string.Join("; ", objectives.Select(objective =>
		{
			int targetId = targetUnitIds[objective.Id];
			BudgetScenarioObjectiveProgress progress = finalProgress.Single(item =>
				item.VictoryFaction == Faction.Attacker && item.ObjectiveId == objective.Id);
			Unit? target = world.GetUnit(targetId);
			int strikeCount = capturedStrikes.Values.Count(strike => strike.TargetUnitId == targetId);
			int rewardCount = targetRewards.Count(reward => reward.RewardVictimUnitId == targetId);
			return $"{objective.Id}:target={targetId};alive={target?.IsAlive};progress={progress.IsComplete};"
				+ $"strikes={strikeCount};rewards={rewardCount}";
		}));
		Console.WriteLine($"TECHTREE-AI-THREE-TARGETS: objectives={objectives.Length}; "
			+ $"strikes={capturedStrikes.Count}; destroyed={finalProgress.Count(item =>
				item.VictoryFaction == Faction.Attacker && item.Kind == BudgetScenarioObjectiveKind.DestroyAsset
					&& item.IsComplete)}; "
			+ $"targetRewards={targetRewards.Length}; actualGepardA10MissileInterceptions={actualAirDefenseInterceptions}; "
			+ $"savedAfterPartialProgress={savedAtPartialObjectiveProgress}; "
			+ $"outcome={world.Outcome ?? "ongoing"}; targets=[{objectiveResults}]; PASS");
		Console.WriteLine($"TECHTREE-AI-THREE-TARGETS-DETAIL: aircraft=[{aircraftState}]; "
			+ $"orders=[{aircraftOrders}]; trace=[{string.Join(" | ", trace)}]");
	}

	private static void VerifyFiniteA10Rearm(SimulationContentCatalog catalog)
	{
		string reason;
		SimulationWorld world = new(seed: 1980142, catalog: catalog) { Mode = GameMode.FreeBattle };
		world.SetBattlefieldSize(1600, 1120);
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100, out reason)
			?? throw new InvalidOperationException($"GAU-8/A有限补给回归无法部署机场：{reason}");
		_ = world.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException($"GAU-8/A有限补给回归无法部署自由对抗所需的防守方大本营：{reason}");
		airport.LogisticsStorageCapacityKg = 6000.0;
		Unit aircraft = world.Deploy(catalog.GetUnit("a10c"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("agm65b", 9), new LoadoutEntry("gau8a", 800)], out reason)
			?? throw new InvalidOperationException($"有限补给回归无法部署兼容的A-10挂载：{reason}");
		string agm65bMaterialId = SimulationWorld.GetLogisticsMaterialId("agm65b");
		string gau8aMaterialId = SimulationWorld.GetLogisticsMaterialId("gau8a");
		Assert(world.SetLogisticsStock(airport, agm65bMaterialId, 9, out reason), reason);
		Assert(world.SetLogisticsStock(airport, gau8aMaterialId, 800, out reason), reason);
		Assert(world.StartFreeBattle(out reason), $"有限弹药补给回归无法启动固定步战斗：{reason}");

		aircraft.HomeAirportId = airport.Id;
		aircraft.AircraftPhysics.GroundAirportId = airport.Id;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		foreach (MountedWeapon mounted in aircraft.Loadout)
			mounted.RemainingCount = 0;
		aircraft.AirMission = AirMissionState.Rearming;
		aircraft.ServiceCompleteSimulationSeconds = world.ElapsedSimulationSeconds;
		world.Update(SimulationWorld.FixedSimulationStepSeconds);

		MountedWeapon agm65b = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "agm65b");
		MountedWeapon gau8a = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "gau8a");
		Assert(aircraft.AirMission == AirMissionState.Combat
			&& agm65b.RemainingCount == agm65b.InitialCount
			&& gau8a.RemainingCount == gau8a.InitialCount
			&& world.GetAvailableLogisticsStock(airport, agm65bMaterialId) == 0
			&& world.GetAvailableLogisticsStock(airport, gau8aMaterialId) == 0
			&& airport.LogisticsInventory.SingleOrDefault(stack => stack.MaterialId ==
				LogisticsMaterialCatalog.Gau8aEmptyPackagingMaterialId)?.Count == gau8a.InitialCount,
			$"A-10C必须只消耗机场有限库存完成AGM-65B与GAU-8/A补弹，并保留拆出的空包装；mission={aircraft.AirMission}; "
			+ $"AGM65B={agm65b.RemainingCount}/{agm65b.InitialCount}; GAU8A={gau8a.RemainingCount}/{gau8a.InitialCount}; "
			+ $"airport=[{string.Join(',', airport.LogisticsInventory.Select(stack => stack.MaterialId + '=' + stack.Count))}]");
		Console.WriteLine($"AIRCRAFT-FINITE-REARM: aircraft=a10c; agm65b=9; gau8a=800; "
			+ $"consumedFiniteStock=true; emptyPackagingReturned=true; PASS");
		VerifyA10StrikeStoreExhaustionTriggersReturn(catalog);
	}

	private static void VerifyA10StrikeStoreExhaustionTriggersReturn(SimulationContentCatalog catalog)
	{
		string reason;
		SimulationWorld world = new(seed: 1980143, catalog: catalog) { Mode = GameMode.FreeBattle };
		world.SetBattlefieldSize(1600, 1120);
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100, out reason)
			?? throw new InvalidOperationException($"A-10C任务弹药返场回归无法部署机场：{reason}");
		Unit aircraft = world.Deploy(catalog.GetUnit("a10c"), Faction.Attacker, 500, 100,
			[new LoadoutEntry("agm65b", 9), new LoadoutEntry("gau8a", 800)], out reason)
			?? throw new InvalidOperationException($"A-10C任务弹药返场回归无法部署固定挂载：{reason}");
		_ = world.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException($"A-10C任务弹药返场回归无法部署自由对抗所需的防守方大本营：{reason}");
		airport.LogisticsStorageCapacityKg = 6000.0;
		string agm65bMaterialId = SimulationWorld.GetLogisticsMaterialId("agm65b");
		string gau8aMaterialId = SimulationWorld.GetLogisticsMaterialId("gau8a");
		Assert(world.SetLogisticsStock(airport, agm65bMaterialId, 9, out reason), reason);
		Assert(world.SetLogisticsStock(airport, gau8aMaterialId, 800, out reason), reason);
		Assert(world.StartFreeBattle(out reason), $"A-10C任务弹药返场回归无法启动固定步战斗：{reason}");

		aircraft.HomeAirportId = airport.Id;
		aircraft.AutoControl = true;
		aircraft.DirectFlightControl = false;
		aircraft.AirMission = AirMissionState.Combat;
		aircraft.AltitudeKm = 1.0;
		aircraft.AircraftPhysics.GroundAirportId = null;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Airborne;
		MountedWeapon agm65b = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "agm65b");
		MountedWeapon gau8a = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "gau8a");
		agm65b.RemainingCount = 0;
		gau8a.RemainingCount = 1;
		world.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AirMission == AirMissionState.ReturningForRearm
			&& agm65b.RemainingCount == 0 && gau8a.RemainingCount == 1
			&& world.GetAvailableLogisticsStock(airport, agm65bMaterialId) == 9,
			$"自动攻击机的任务弹药耗尽后，即使机炮还有余弹，也必须返场补充而不能把机炮当作对地挂载；"
			+ $"mission={aircraft.AirMission}; AGM65B={agm65b.RemainingCount}; GAU8A={gau8a.RemainingCount}; "
			+ $"airportAGM65B={world.GetAvailableLogisticsStock(airport, agm65bMaterialId)}");
		Console.WriteLine("AIRCRAFT-STRIKE-REARM-TRIGGER: strikeStores=0; gunRounds=1; automaticReturn=true; finiteStockUntouched=true; PASS");
	}

	private static void VerifyPhoenixPackagingLogistics(SimulationContentCatalog catalog)
	{
		const int packagesPerUnitLoad = 2;
		const double unitLoadMassPounds = 3_115.0;
		const double poundsToKilograms = 0.45359237;
		string materialId = SimulationWorld.GetLogisticsMaterialId("aim54c");
		double expectedUnitLoadMassKgPerMissile = unitLoadMassPounds / packagesPerUnitLoad * poundsToKilograms;
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.PayloadMassKgPerUnit == 463.0
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedUnitLoadMassKgPerMissile) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Aim54cPackagingPublicSourceUrl
			&& material.EmptyPackagingMaterialId is null,
			"AIM-54C后勤毛重必须按公开发射质量与CAPULDI单元载荷分摊，且不得把估值误报为空箱皮重。");

		var world = new SimulationWorld(seed: 2026110401, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out string reason) ?? throw new InvalidOperationException("AIM-54C物资测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, material.MassKgPerUnit - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储容量仅覆盖导弹净重、未覆盖包装分摊时必须拒绝入库且不留库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, material.MassKgPerUnit, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedUnitLoadMassKgPerMissile) < 1e-9,
			"Core库存容量与质量查询必须使用包含包装分摊的实际毛重。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110402, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			"v122当前存档必须保留AIM-54C库存并通过当前物资指纹校验：" + reason);
		Unit currentRestoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v122恢复后缺少AIM-54C库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(currentRestoredAirport)
			- expectedUnitLoadMassKgPerMissile) < 1e-9,
			"v122存读档后AIM-54C库存毛重必须与保存前一致。");

		SavedGameState legacyV121 = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(currentSave))
			?? throw new InvalidOperationException("v121物资兼容测试无法复制存档。");
		legacyV121.Version = SavedGameState.LogisticsAim54cPackagingVersion - 1;
		legacyV121.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1072Aim54cPackaging;
		var legacyRestored = new SimulationWorld(seed: 2026110403, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(legacyRestored.ImportState(legacyV121, out reason),
			"v121存档必须用精确的AIM-54C改动前物资指纹迁移：" + reason);
		Unit legacyRestoredAirport = legacyRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v121恢复后缺少AIM-54C库存机场。");
		Assert(Math.Abs(legacyRestored.GetLogisticsInventoryMassKg(legacyRestoredAirport)
			- expectedUnitLoadMassKgPerMissile) < 1e-9,
			"v121迁移后当前AIM-54C物资必须按现行目录质量重新计量。");
		Console.WriteLine($"LOGISTICS-AIM54C-PACKAGING: grossMassKgPerMissile={expectedUnitLoadMassKgPerMissile:R}; "
			+ $"capacityRejectsPayloadOnly=true; currentSave=v122; legacySave=v121; emptyPackReturned=false; PASS");
	}

	private static void VerifySidewinderPackagingLogistics(SimulationContentCatalog catalog)
	{
		const int packagesPerUnitLoad = 4;
		const double unitLoadMassPounds = 1_380.0;
		const double sidewinderFamilyLaunchMassPounds = 190.0;
		const double poundsToKilograms = 0.45359237;
		string materialId = SimulationWorld.GetLogisticsMaterialId("aim9l");
		double expectedGrossMassKgPerMissile = unitLoadMassPounds / packagesPerUnitLoad * poundsToKilograms;
		double expectedPayloadMassKg = sidewinderFamilyLaunchMassPounds * poundsToKilograms;
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.PayloadMassKgPerUnit == expectedPayloadMassKg
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerMissile) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - (expectedGrossMassKgPerMissile - expectedPayloadMassKg)) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Aim9lPackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("RDS/PACK 留空", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("假设", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AIM-9L后勤质量必须按CAPULDI/CNU-310单元载荷与已标注的家族发射质量近似计算，不能伪造单包弹数或空包装回收。");

		var world = new SimulationWorld(seed: 2026110404, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out string reason) ?? throw new InvalidOperationException("AIM-9L物资测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, material.MassKgPerUnit - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储容量仅覆盖AIM-9L净载荷、未覆盖包装分摊时必须拒绝入库且不留库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, material.MassKgPerUnit, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerMissile) < 1e-9,
			"Core库存容量与质量查询必须使用包含AIM-9L包装分摊的实际毛重。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110405, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			"v123当前存档必须保留AIM-9L库存并通过当前物资指纹校验：" + reason);
		Unit currentRestoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v123恢复后缺少AIM-9L库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(currentRestoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"v123存读档后AIM-9L库存毛重必须与保存前一致。");

		SavedGameState legacyV122 = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(currentSave))
			?? throw new InvalidOperationException("v122物资兼容测试无法复制存档。");
		legacyV122.Version = SavedGameState.LogisticsAim9lPackagingVersion - 1;
		legacyV122.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1073Aim9lPackaging;
		var legacyRestored = new SimulationWorld(seed: 2026110406, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(legacyRestored.ImportState(legacyV122, out reason),
			"v122存档必须用精确的AIM-9L改动前物资指纹迁移：" + reason);
		Unit legacyRestoredAirport = legacyRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v122迁移后缺少AIM-9L库存机场。");
		Assert(Math.Abs(legacyRestored.GetLogisticsInventoryMassKg(legacyRestoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"v122迁移后当前AIM-9L物资必须按现行目录质量重新计量。");

		var rearmWorld = new SimulationWorld(seed: 2026110407, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AIM-9L有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AIM-9L有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit aircraft = rearmWorld.Deploy(catalog.GetUnit("f4e"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("aim9l", 1)], out reason)
			?? throw new InvalidOperationException("AIM-9L有限补给回归无法部署F-4E挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AIM-9L有限补给回归无法启动固定步战斗：" + reason);
		aircraft.HomeAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon sidewinder = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "aim9l");
		sidewinder.RemainingCount = 0;
		aircraft.AirMission = AirMissionState.Rearming;
		aircraft.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AirMission == AirMissionState.Combat
			&& sidewinder.RemainingCount == sidewinder.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"F-4E必须从有限机场库存补入AIM-9L，且不免费补弹或返还未建模空包装；mission={aircraft.AirMission}; "
			+ $"stores={sidewinder.RemainingCount}/{sidewinder.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}; "
			+ $"inventory=[{string.Join(',', rearmAirport.LogisticsInventory.Select(stack => stack.MaterialId + '=' + stack.Count))}]");
		Console.WriteLine($"LOGISTICS-AIM9L-PACKAGING: grossMassKgPerMissile={expectedGrossMassKgPerMissile:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; capacityRejectsPayloadOnly=true; currentSave=v123; "
			+ $"legacySave=v122; emptyPackReturned=false; finiteRearmConsumesGrossStock=true; PASS");
	}

	private static void VerifyAim120dPackagingLogistics(SimulationContentCatalog catalog)
	{
		const int packagesPerUnitLoad = 4;
		const double c7UnitLoadMassPounds = 2_219.0;
		const double c7LaunchMassPounds = 356.0;
		const double aim120dLaunchMassPounds = 358.0;
		const double poundsToKilograms = 0.45359237;
		string materialId = SimulationWorld.GetLogisticsMaterialId("aim120d");
		double expectedGrossMassKgPerMissile = (c7UnitLoadMassPounds / packagesPerUnitLoad
			+ (aim120dLaunchMassPounds - c7LaunchMassPounds)) * poundsToKilograms;
		double expectedPayloadMassKg = aim120dLaunchMassPounds * poundsToKilograms;
		double expectedPackagingMassKg = (c7UnitLoadMassPounds / packagesPerUnitLoad - c7LaunchMassPounds)
			* poundsToKilograms;
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerMissile) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Aim120dPackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("邻近型号", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("假设", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId == LogisticsMaterialCatalog.Aim120dEmptyPackagingMaterialId,
			"AIM-120D后勤毛重必须用CAPULDI C-7/CNU-415B代理、NAVAIR公开发射质量及明确的一包一弹估算，不能伪称D型实测包装或空箱皮重。");

		var world = new SimulationWorld(seed: 2026110408, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out string reason) ?? throw new InvalidOperationException("AIM-120D物资测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, material.MassKgPerUnit - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储容量仅覆盖AIM-120D净载荷、未覆盖包装分摊时必须拒绝入库且不留库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, material.MassKgPerUnit, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerMissile) < 1e-9,
			"Core库存容量与质量查询必须使用包含AIM-120D包装分摊的实际毛重。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110409, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			"v124当前存档必须保留AIM-120D库存并通过当前物资指纹校验：" + reason);
		Unit currentRestoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v124恢复后缺少AIM-120D库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(currentRestoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"v124存读档后AIM-120D库存毛重必须与保存前一致。");

		SavedGameState legacyV123 = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(currentSave))
			?? throw new InvalidOperationException("v123物资兼容测试无法复制存档。");
		legacyV123.Version = SavedGameState.LogisticsAim120dPackagingVersion - 1;
		legacyV123.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1074Aim120dPackaging;
		var legacyRestored = new SimulationWorld(seed: 2026110410, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(legacyRestored.ImportState(legacyV123, out reason),
			"v123存档必须用精确的AIM-120D改动前物资指纹迁移：" + reason);
		Unit legacyRestoredAirport = legacyRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v123迁移后缺少AIM-120D库存机场。");
		Assert(Math.Abs(legacyRestored.GetLogisticsInventoryMassKg(legacyRestoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"v123迁移后当前AIM-120D物资必须按现行目录质量重新计量。");

		var rearmWorld = new SimulationWorld(seed: 2026110411, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AIM-120D有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AIM-120D有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit aircraft = rearmWorld.Deploy(catalog.GetUnit("f15ex"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("aim120d", 1)], out reason)
			?? throw new InvalidOperationException("AIM-120D有限补给回归无法部署F-15EX挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AIM-120D有限补给回归无法启动固定步战斗：" + reason);
		aircraft.HomeAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon amraam = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "aim120d");
		amraam.RemainingCount = 0;
		aircraft.AirMission = AirMissionState.Rearming;
		aircraft.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AirMission == AirMissionState.Combat
			&& amraam.RemainingCount == amraam.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.SingleOrDefault(stack =>
				stack.MaterialId == LogisticsMaterialCatalog.Aim120dEmptyPackagingMaterialId)?.Count == 1,
			$"F-15EX必须从有限机场库存补入AIM-120D，消耗整枚单元毛重并保留一份估算包装余件；mission={aircraft.AirMission}; "
			+ $"stores={amraam.RemainingCount}/{amraam.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}; "
			+ $"inventory=[{string.Join(',', rearmAirport.LogisticsInventory.Select(stack => stack.MaterialId + '=' + stack.Count))}]");
		Console.WriteLine($"LOGISTICS-AIM120D-PACKAGING: grossMassKgPerMissile={expectedGrossMassKgPerMissile:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; capacityRejectsPayloadOnly=true; currentSave=v124; "
			+ $"legacySave=v123; emptyPackReturned=true; finiteF15exRearmConsumesGrossStock=true; proxy=C7-CNU415B; PASS");
	}

	private static void VerifyAgm65bPackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 1_120.0;
		const double agm65bLaunchMassPounds = 462.0;
		const double poundsToKilograms = 0.45359237;
		string materialId = SimulationWorld.GetLogisticsMaterialId("agm65b");
		double expectedGrossMassKgPerMissile = unitLoadMassPounds * poundsToKilograms;
		double expectedPayloadMassKg = agm65bLaunchMassPounds * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerMissile - expectedPayloadMassKg;
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerMissile) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Agm65bPackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("PA31", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("RDS/PACK 留空", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("估算", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AGM-65B包装必须依据匹配的CAPULDI PA31/CNU-445单位载荷，明确一包一弹是假设，且不得伪造空包装回收。");

		var world = new SimulationWorld(seed: 2026110412, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out string reason) ?? throw new InvalidOperationException("AGM-65B物资测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储容量仅覆盖AGM-65B净载荷而未覆盖单元包装分摊时必须拒绝入库且不留库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerMissile) < 1e-9,
			"Core库存容量与质量查询必须使用AGM-65B单元载荷毛重。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110413, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			"v125当前存档必须保留AGM-65B库存并通过当前物资指纹校验：" + reason);
		Unit currentRestoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v125恢复后缺少AGM-65B库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(currentRestoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"v125存读档后AGM-65B库存毛重必须与保存前一致。");

		SavedGameState legacyV124 = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(currentSave))
			?? throw new InvalidOperationException("v124物资兼容测试无法复制存档。");
		legacyV124.Version = SavedGameState.LogisticsAgm65bPackagingVersion - 1;
		legacyV124.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1075Agm65bPackaging;
		var legacyRestored = new SimulationWorld(seed: 2026110414, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(legacyRestored.ImportState(legacyV124, out reason),
			"v124存档必须用精确的AGM-65B改动前物资指纹迁移：" + reason);
		Unit legacyRestoredAirport = legacyRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v124迁移后缺少AGM-65B库存机场。");
		Assert(Math.Abs(legacyRestored.GetLogisticsInventoryMassKg(legacyRestoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"v124迁移后当前AGM-65B库存必须按现行目录质量重新计量。");

		var rearmWorld = new SimulationWorld(seed: 2026110415, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-65B有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AGM-65B有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit aircraft = rearmWorld.Deploy(catalog.GetUnit("a10c"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("agm65b", 1)], out reason)
			?? throw new InvalidOperationException("AGM-65B有限补给回归无法部署A-10C挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AGM-65B有限补给回归无法启动固定步战斗：" + reason);
		aircraft.HomeAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon maverick = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "agm65b");
		maverick.RemainingCount = 0;
		aircraft.AirMission = AirMissionState.Rearming;
		aircraft.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AirMission == AirMissionState.Combat
			&& maverick.RemainingCount == maverick.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"A-10C必须使用有限机场AGM-65B毛重库存完成真实补弹，且不凭空返还未建模包装；mission={aircraft.AirMission}; "
			+ $"stores={maverick.RemainingCount}/{maverick.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}; "
			+ $"inventory=[{string.Join(',', rearmAirport.LogisticsInventory.Select(stack => stack.MaterialId + '=' + stack.Count))}]");
		Console.WriteLine($"LOGISTICS-AGM65B-PACKAGING: grossMassKgPerMissile={expectedGrossMassKgPerMissile:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; capacityRejectsPayloadOnly=true; currentSave=v125; "
			+ $"legacySave=v124; emptyPackReturned=false; finiteA10cRearmConsumesGrossStock=true; "
			+ $"oneRoundPerUnitLoad=explicit-estimate; PASS");
	}

	private static void VerifyAgm65fPackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 1_019.0;
		const double agm65fLaunchMassPounds = 804.0;
		const double poundsToKilograms = 0.45359237;
		string materialId = SimulationWorld.GetLogisticsMaterialId("agm65f");
		double expectedGrossMassKgPerMissile = unitLoadMassPounds * poundsToKilograms;
		double expectedPayloadMassKg = agm65fLaunchMassPounds * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerMissile - expectedPayloadMassKg;
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.WeaponId == "agm65f"
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerMissile) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Agm65fPackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("PD63", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("RDS/PACK 留空", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("显式估算", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AGM-65F质量必须将CAPULDI单元载荷与USAF发射质量分开，一包一枚仅作显式估算，不得伪造空包装回收。");

		var world = new SimulationWorld(seed: 2026110416, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out string reason) ?? throw new InvalidOperationException("AGM-65F物资测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储容量只覆盖AGM-65F净载荷时必须拒绝单元包装库存且不留库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerMissile) < 1e-9,
			"Core库存容量与质量查询必须使用AGM-65F单元载荷毛重代理。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110417, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			$"v{SavedGameState.CurrentVersion}当前存档必须保留AGM-65F库存并通过当前物资指纹校验：" + reason);
		Unit restoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v126恢复后缺少AGM-65F库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(restoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"v126存读档后AGM-65F库存毛重必须保持一致。");

		SavedGameState legacyV125 = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(currentSave))
			?? throw new InvalidOperationException("v125物资兼容测试无法复制存档。");
		legacyV125.Version = SavedGameState.LogisticsAgm65fPackagingVersion - 1;
		legacyV125.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1076Agm65fPackaging;
		var legacyRestored = new SimulationWorld(seed: 2026110418, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(legacyRestored.ImportState(legacyV125, out reason),
			"v125存档必须按R1076前精确物资指纹迁移：" + reason);
		Unit legacyRestoredAirport = legacyRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v125迁移后缺少AGM-65F库存机场。");
		Assert(Math.Abs(legacyRestored.GetLogisticsInventoryMassKg(legacyRestoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"v125迁移后现行AGM-65F库存必须按当前目录重新计量。");

		var rearmWorld = new SimulationWorld(seed: 2026110419, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-65F有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AGM-65F有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit aircraft = rearmWorld.Deploy(catalog.GetUnit("f16c"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("agm65f", 1)], out reason)
			?? throw new InvalidOperationException("AGM-65F有限补给回归无法部署F-16C挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AGM-65F有限补给回归无法启动固定步战斗：" + reason);
		aircraft.HomeAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon maverick = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "agm65f");
		maverick.RemainingCount = 0;
		aircraft.AirMission = AirMissionState.Rearming;
		aircraft.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AirMission == AirMissionState.Combat
			&& maverick.RemainingCount == maverick.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"F-16C必须消耗有限AGM-65F单位载荷库存完成真实补弹且不凭空返还未建模包装；mission={aircraft.AirMission}; "
			+ $"stores={maverick.RemainingCount}/{maverick.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}; "
			+ $"inventory=[{string.Join(',', rearmAirport.LogisticsInventory.Select(stack => stack.MaterialId + '=' + stack.Count))}]");
		Console.WriteLine($"LOGISTICS-AGM65F-PACKAGING: grossMassKgPerMissile={expectedGrossMassKgPerMissile:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; capacityRejectsPayloadOnly=true; currentSave=v{SavedGameState.CurrentVersion}; "
			+ $"legacySave=v125; emptyPackReturned=false; finiteF16cRearmConsumesGrossStock=true; "
			+ $"oneRoundPerPackage=explicit-estimate; CAPULDIUnitLoadIsNotTwoContainerShippingLoad=true; PASS");
	}

	private static void VerifyAgm114l5PackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 1_884.0;
		const int packagesPerUnitLoad = 9;
		const double launchMassPounds = 108.0;
		const double poundsToKilograms = 0.45359237;
		double expectedGrossMassKgPerMissile = unitLoadMassPounds / packagesPerUnitLoad * poundsToKilograms;
		double expectedPayloadMassKg = launchMassPounds * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerMissile - expectedPayloadMassKg;
		string materialId = SimulationWorld.GetLogisticsMaterialId("agm114l5");
		WeaponDefinition longbow = catalog.GetWeapon("agm114l5");
		WeaponDefinition genericHellfire = catalog.GetWeapon("hellfire");
		UnitDefinition apacheDefinition = catalog.GetUnit("ah64d");
		Assert(longbow.Role == WeaponRole.AirToGround
			&& longbow.Guidance == "主动毫米波雷达"
			&& Math.Abs(longbow.CarriedMassKg.GetValueOrDefault() - expectedPayloadMassKg) < 1e-9
			&& longbow.CarriedMassSourceUrl == "https://asc.army.mil/docs/wsh2/2007-wsh.pdf"
			&& longbow.CarriedMassDataStatus.Contains("未说明该值专属于 L-5", StringComparison.Ordinal)
			&& catalog.UnitCosts.WeaponsById.ContainsKey("agm114l5")
			&& catalog.UnitCosts.IsCompatibleFingerprint(catalog.UnitCosts.PolicyVersion,
				catalog.UnitCosts.LegacyPolicyV58FingerprintBeforeR1078Agm114l5)
			&& genericHellfire.Guidance == "半主动激光"
			&& !genericHellfire.CarriedMassKg.HasValue,
			"AGM-114L-5必须作为独立毫米波主动雷达型号建模，使用Longbow家族质量代理且不得改写泛型Hellfire。");
		Assert(apacheDefinition.CompatibleWeaponIds.Contains("agm114l5", StringComparer.OrdinalIgnoreCase)
			&& apacheDefinition.DefaultLoadout.All(entry => !string.Equals(entry.WeaponId, "agm114l5", StringComparison.OrdinalIgnoreCase))
			&& catalog.Units.Where(unit => !string.Equals(unit.Id, "ah64d", StringComparison.OrdinalIgnoreCase))
				.All(unit => !unit.CompatibleWeaponIds.Contains("agm114l5", StringComparer.OrdinalIgnoreCase)),
			"AGM-114L-5只能作为AH-64D的显式可选挂载，默认泛型Hellfire挂载保持不变。");
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.WeaponId == "agm114l5"
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerMissile) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Agm114l5PackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("WF97", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("1 round/package", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("9 packages/unit load", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("not stated as L-5-specific", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AGM-114L-5后勤毛重必须使用CAPULDI明确的1枚/包、9包/单元和1,884 lb单位载荷，并区分家族质量代理与空包装皮重。");

		string reason;
		var world = new SimulationWorld(seed: 2026110420, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-114L-5物资测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"容量仅覆蓋弹体净质量时必须拒绝AGM-114L-5单位载荷库存且不留库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerMissile) < 1e-9,
			"Core机场库存必须使用AGM-114L-5单位载荷毛重分摊值。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110421, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			$"v{SavedGameState.CurrentVersion}存档必须保留AGM-114L-5库存并通过当前内容/物资指纹校验：" + reason);
		Unit restoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("当前版本恢复后缺少AGM-114L-5库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(restoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"当前版本存读档后AGM-114L-5库存毛重必须保持一致。");

		var legacySourceWorld = new SimulationWorld(seed: 2026110422, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit legacyAirport = legacySourceWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("v126迁移测试无法部署机场：" + reason);
		SavedGameState legacyV126 = legacySourceWorld.ExportState();
		legacyV126.Version = SavedGameState.LogisticsAgm65fPackagingVersion;
		legacyV126.CatalogContentFingerprint = catalog.LegacyContentFingerprintBeforeR1078Agm114l5;
		legacyV126.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1078Agm114l5Packaging;
		var migratedV126 = new SimulationWorld(seed: 2026110423, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(migratedV126.ImportState(legacyV126, out reason),
			"v126存档必须通过R1078前的精确内容与后勤指纹迁移：" + reason);
		Assert(migratedV126.GetUnit(legacyAirport.Id) is not null,
			"v126迁移后必须保留机场实体。");

		var rearmWorld = new SimulationWorld(seed: 2026110424, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-114L-5有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AGM-114L-5有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit apache = rearmWorld.Deploy(catalog.GetUnit("ah64d"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("agm114l5", 1)], out reason)
			?? throw new InvalidOperationException("AH-64D必须能实际选择AGM-114L-5挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AGM-114L-5有限补给回归无法启动固定步战斗：" + reason);
		apache.HomeAirportId = rearmAirport.Id;
		apache.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		apache.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon mountedLongbow = apache.Loadout.Single(mounted => mounted.Definition.Id == "agm114l5");
		mountedLongbow.RemainingCount = 0;
		apache.AirMission = AirMissionState.Rearming;
		apache.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(apache.AirMission == AirMissionState.Combat
			&& mountedLongbow.RemainingCount == mountedLongbow.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"AH-64D必须从有限库存完成真实AGM-114L-5补弹；mission={apache.AirMission}; "
			+ $"stores={mountedLongbow.RemainingCount}/{mountedLongbow.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}");
		Console.WriteLine($"LOGISTICS-AGM114L5-PACKAGING: grossMassKgPerRound={expectedGrossMassKgPerMissile:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; compatibility=AH-64D-only; "
			+ $"currentSave=v{SavedGameState.CurrentVersion}; legacySave=v126; finiteAH64dRearm=true; "
			+ "genericHellfireUnchanged=true; emptyPackageReturned=false; PASS");
	}

	private static void VerifyAgm114k2PackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 1_783.0;
		const int packagesPerUnitLoad = 9;
		const double roundsPerPackage = 1.0;
		const double packageGrossMassPounds = 188.8;
		const double launchMassPounds = 100.0;
		const double poundsToKilograms = 0.45359237;
		double roundsPerUnitLoad = packagesPerUnitLoad * roundsPerPackage;
		double expectedGrossMassKgPerMissile = unitLoadMassPounds / roundsPerUnitLoad * poundsToKilograms;
		double expectedPayloadMassKg = launchMassPounds * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerMissile - expectedPayloadMassKg;
		string materialId = SimulationWorld.GetLogisticsMaterialId("agm114k2");
		WeaponDefinition k2 = catalog.GetWeapon("agm114k2");
		WeaponDefinition genericHellfire = catalog.GetWeapon("hellfire");
		UnitDefinition apacheDefinition = catalog.GetUnit("ah64d");
		Assert(k2.Role == WeaponRole.AirToGround
			&& k2.Guidance == "半主动激光"
			&& Math.Abs(k2.RangeKm - 8.0) < 1e-12
			&& Math.Abs(k2.CarriedMassKg.GetValueOrDefault() - expectedPayloadMassKg) < 1e-9
			&& k2.CarriedMassSourceUrl == "https://asc.army.mil/docs/wsh2/2007-wsh.pdf"
			&& k2.CarriedMassDataStatus.Contains("AGM-114K/K2", StringComparison.Ordinal)
			&& catalog.UnitCosts.WeaponsById.ContainsKey("agm114k2")
			&& catalog.UnitCosts.IsCompatibleFingerprint(catalog.UnitCosts.PolicyVersion,
				catalog.UnitCosts.LegacyPolicyV58FingerprintBeforeR1079Agm114k2)
			&& genericHellfire.Guidance == "半主动激光"
			&& !genericHellfire.CarriedMassKg.HasValue,
			"AGM-114K2必须作为独立半主动激光型号使用陆军K/K2质量/范围来源与独立预算条目，同时保留泛型Hellfire旧定义。");
		Assert(apacheDefinition.CompatibleWeaponIds.Contains("agm114k2", StringComparer.OrdinalIgnoreCase)
			&& apacheDefinition.DefaultLoadout.All(entry => !string.Equals(entry.WeaponId, "agm114k2", StringComparison.OrdinalIgnoreCase))
			&& catalog.Units.Where(unit => !string.Equals(unit.Id, "ah64d", StringComparison.OrdinalIgnoreCase))
				.All(unit => !unit.CompatibleWeaponIds.Contains("agm114k2", StringComparer.OrdinalIgnoreCase)),
			"AGM-114K2应仅作为AH-64D显式可选型号；默认泛型Hellfire及其它平台挂载不变。");
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.WeaponId == "agm114k2"
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerMissile) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Agm114k2PackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("PU72", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("1410014124435", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("188.8 lb", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("RDS/PACK=1", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("9 packages per unit load", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AGM-114K2物流毛重必须使用CAPULDI逐包弹数与单位载荷质量，并且不能把推导余重冒充实测空容器皮重。");

		string reason;
		var world = new SimulationWorld(seed: 2026110425, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-114K2物资测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储容量不足一枚AGM-114K2单位载荷毛重时必须原子拒绝库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerMissile) < 1e-9,
			"Core机场库存必须使用AGM-114K2单位载荷毛重，而非仅按100 lb导弹净重计量。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110426, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			$"v{SavedGameState.CurrentVersion}存档必须保留AGM-114K2库存并通过当前内容/物资指纹校验：" + reason);
		Unit restoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("当前版本恢复后缺少AGM-114K2库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(restoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"当前版本存读档后AGM-114K2库存单位载荷毛重必须保持一致。");

		var legacySourceWorld = new SimulationWorld(seed: 2026110427, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit legacyAirport = legacySourceWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("v127迁移测试无法部署机场：" + reason);
		SavedGameState legacyV127 = legacySourceWorld.ExportState();
		legacyV127.Version = SavedGameState.LogisticsAgm114l5PackagingVersion;
		legacyV127.CatalogContentFingerprint = catalog.LegacyContentFingerprintBeforeR1079Agm114k2;
		legacyV127.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1079Agm114k2Packaging;
		var migratedV127 = new SimulationWorld(seed: 2026110428, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(migratedV127.ImportState(legacyV127, out reason),
			"v127存档必须以精确的K2改动前内容、价格和后勤指纹迁移：" + reason);
		Assert(migratedV127.GetUnit(legacyAirport.Id) is not null,
			"v127迁移后必须保留机场实体。");

		var rearmWorld = new SimulationWorld(seed: 2026110429, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-114K2有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AGM-114K2有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit apache = rearmWorld.Deploy(catalog.GetUnit("ah64d"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("agm114k2", 1)], out reason)
			?? throw new InvalidOperationException("AH-64D必须能实际选择AGM-114K2挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AGM-114K2有限补给回归无法启动固定步战斗：" + reason);
		apache.HomeAirportId = rearmAirport.Id;
		apache.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		apache.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon mountedK2 = apache.Loadout.Single(mounted => mounted.Definition.Id == "agm114k2");
		mountedK2.RemainingCount = 0;
		apache.AirMission = AirMissionState.Rearming;
		apache.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(apache.AirMission == AirMissionState.Combat
			&& mountedK2.RemainingCount == mountedK2.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"AH-64D必须从有限库存完成真实AGM-114K2补弹；mission={apache.AirMission}; "
			+ $"stores={mountedK2.RemainingCount}/{mountedK2.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}");
		Console.WriteLine($"LOGISTICS-AGM114K2-PACKAGING: grossMassKgPerRound={expectedGrossMassKgPerMissile:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; compatibility=AH-64D-only; "
			+ $"currentSave=v{SavedGameState.CurrentVersion}; legacySave=v127; finiteAH64dRearm=true; "
			+ $"unitLoad={unitLoadMassPounds:R}lb/{roundsPerUnitLoad:R}rounds; packageGross={packageGrossMassPounds:R}lb; "
			+ "genericHellfireUnchanged=true; emptyPackageReturned=false; PASS");
	}

	private static void VerifyAgm114n5PackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 1_812.0;
		const int packagesPerUnitLoad = 9;
		const double roundsPerPackage = 1.0;
		const double packageGrossMassPounds = 192.0;
		const double predecessorMassProxyPounds = 106.0;
		const double poundsToKilograms = 0.45359237;
		double roundsPerUnitLoad = packagesPerUnitLoad * roundsPerPackage;
		double expectedGrossMassKgPerMissile = unitLoadMassPounds / roundsPerUnitLoad * poundsToKilograms;
		double expectedPayloadMassKg = predecessorMassProxyPounds * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerMissile - expectedPayloadMassKg;
		string materialId = SimulationWorld.GetLogisticsMaterialId("agm114n5");
		WeaponDefinition n5 = catalog.GetWeapon("agm114n5");
		WeaponDefinition genericHellfire = catalog.GetWeapon("hellfire");
		UnitDefinition apacheDefinition = catalog.GetUnit("ah64d");
		Assert(n5.Role == WeaponRole.AirToGround
			&& n5.Guidance == "半主动激光"
			&& Math.Abs(n5.RangeKm - 8.0) < 1e-12
			&& Math.Abs(n5.CarriedMassKg.GetValueOrDefault() - expectedPayloadMassKg) < 1e-9
			&& n5.PublicSourceUrl == "https://www.secnav.navy.mil/doni/SECNAV%20Manuals1/8000.16.pdf"
			&& n5.CarriedMassSourceUrl == "https://www.nepa.navy.mil/Portals/20/Documents/aftteis1/virginia-capes/nepa-eo/vacapes-feis-vol2-appendices-full.pdf"
			&& n5.CarriedMassDataStatus.Contains("N-5 专属发射质量未公开", StringComparison.Ordinal)
			&& catalog.UnitCosts.WeaponsById.ContainsKey("agm114n5")
			&& catalog.UnitCosts.IsCompatibleFingerprint(catalog.UnitCosts.PolicyVersion,
				catalog.UnitCosts.LegacyPolicyV58FingerprintBeforeR1081Agm114n5)
			&& genericHellfire.Guidance == "半主动激光"
			&& !genericHellfire.CarriedMassKg.HasValue,
			"AGM-114N-5必须是独立SAL航空武器和预算条目，并明确N-5质量代理及未模拟的型号专属轨迹/战斗部效应；泛型Hellfire保持不变。");
		Assert(apacheDefinition.CompatibleWeaponIds.Contains("agm114n5", StringComparer.OrdinalIgnoreCase)
			&& apacheDefinition.DefaultLoadout.All(entry => !string.Equals(entry.WeaponId, "agm114n5", StringComparison.OrdinalIgnoreCase))
			&& catalog.Units.Where(unit => !string.Equals(unit.Id, "ah64d", StringComparison.OrdinalIgnoreCase))
				.All(unit => !unit.CompatibleWeaponIds.Contains("agm114n5", StringComparer.OrdinalIgnoreCase)),
			"AGM-114N-5只应作为AH-64D可选型号，不得改变默认泛型Hellfire挂载或出现在其他平台。");
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.WeaponId == "agm114n5"
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerMissile) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Agm114n5PackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("WH65", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("1410015499403", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("192 lb package gross mass", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("RDS/PACK=1", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("84 lb", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("WF96/AGM-114N row", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AGM-114N-5物流毛重必须使用自洽的CAPULDI WH65逐包弹数/单位载荷行，不得采用数值矛盾的WF96行或虚构空包装回收。");

		string reason;
		var world = new SimulationWorld(seed: 2026110431, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-114N-5物资测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储容量不足一枚AGM-114N-5单位载荷毛重时必须原子拒绝库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerMissile) < 1e-9,
			"Core机场库存必须使用AGM-114N-5单位载荷毛重，而非仅按106 lb质量代理计量。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110432, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			$"v{SavedGameState.CurrentVersion}存档必须保留AGM-114N-5库存并通过当前内容/物资指纹校验：" + reason);
		Unit restoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("当前版本恢复后缺少AGM-114N-5库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(restoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"当前版本存读档后AGM-114N-5库存单位载荷毛重必须保持一致。");

		var legacySourceWorld = new SimulationWorld(seed: 2026110433, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit legacyAirport = legacySourceWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("v128迁移测试无法部署机场：" + reason);
		string k2MaterialId = SimulationWorld.GetLogisticsMaterialId("agm114k2");
		Assert(catalog.TryGetLogisticsMaterial(k2MaterialId, out LogisticsMaterialDefinition legacyK2Material),
			"v128迁移用例必须仍能解析既有AGM-114K2物资。");
		Assert(legacySourceWorld.ConfigureLogisticsStorage(legacyAirport, legacyK2Material.MassKgPerUnit, out reason), reason);
		Assert(legacySourceWorld.SetLogisticsStock(legacyAirport, k2MaterialId, 1, out reason), reason);
		SavedGameState legacyV128 = legacySourceWorld.ExportState();
		legacyV128.Version = SavedGameState.LogisticsAgm114k2PackagingVersion;
		legacyV128.CatalogContentFingerprint = catalog.LegacyContentFingerprintBeforeR1081Agm114n5;
		legacyV128.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1081Agm114n5Packaging;
		var migratedV128 = new SimulationWorld(seed: 2026110434, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(migratedV128.ImportState(legacyV128, out reason),
			"v128存档必须按加入N-5前精确内容、物流和兼容成本指纹迁移：" + reason);
		Assert(migratedV128.GetUnit(legacyAirport.Id) is not null,
			"v128迁移后必须保留机场实体。");
		Unit migratedAirport = migratedV128.GetUnit(legacyAirport.Id)!;
		Assert(migratedV128.GetAvailableLogisticsStock(migratedAirport, k2MaterialId) == 1
			&& Math.Abs(migratedV128.GetLogisticsInventoryMassKg(migratedAirport) - legacyK2Material.MassKgPerUnit) < 1e-9,
			"v128→v129迁移必须保留原有K2库存与按原物资指纹定义的毛重。");

		var rearmWorld = new SimulationWorld(seed: 2026110435, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-114N-5有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AGM-114N-5有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit apache = rearmWorld.Deploy(catalog.GetUnit("ah64d"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("agm114n5", 1)], out reason)
			?? throw new InvalidOperationException("AH-64D必须能实际选择AGM-114N-5挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AGM-114N-5有限补给回归无法启动固定步战斗：" + reason);
		apache.HomeAirportId = rearmAirport.Id;
		apache.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		apache.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon mountedN5 = apache.Loadout.Single(mounted => mounted.Definition.Id == "agm114n5");
		mountedN5.RemainingCount = 0;
		apache.AirMission = AirMissionState.Rearming;
		apache.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(apache.AirMission == AirMissionState.Combat
			&& mountedN5.RemainingCount == mountedN5.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"AH-64D必须从有限库存完成真实AGM-114N-5补弹；mission={apache.AirMission}; "
			+ $"stores={mountedN5.RemainingCount}/{mountedN5.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}");
		Console.WriteLine($"LOGISTICS-AGM114N5-PACKAGING: grossMassKgPerRound={expectedGrossMassKgPerMissile:R}; "
			+ $"payloadMassProxyKg={expectedPayloadMassKg:R}; compatibility=AH-64D-only; "
			+ $"currentSave=v{SavedGameState.CurrentVersion}; legacySave=v128; finiteAH64dRearm=true; "
			+ $"unitLoad={unitLoadMassPounds:R}lb/{roundsPerUnitLoad:R}rounds; packageGross={packageGrossMassPounds:R}lb; "
			+ $"ignoredInconsistentNUnitLoadDeltaLb={(1252.0 - 9.0 * packageGrossMassPounds):R}; "
			+ "genericHellfireUnchanged=true; emptyPackageReturned=false; PASS");
	}

	private static void VerifyAim7fPackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 2_855.0;
		const int packagesPerUnitLoad = 4;
		const double assumedRoundsPerPackage = 1.0;
		const double publishedFamilyLaunchMassPounds = 500.0;
		const double poundsToKilograms = 0.45359237;
		double roundsPerUnitLoad = packagesPerUnitLoad * assumedRoundsPerPackage;
		double expectedGrossMassKgPerRound = unitLoadMassPounds / roundsPerUnitLoad * poundsToKilograms;
		double expectedPayloadMassKg = publishedFamilyLaunchMassPounds * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerRound - expectedPayloadMassKg;
		string materialId = SimulationWorld.GetLogisticsMaterialId("aim7f");
		WeaponDefinition sparrow = catalog.GetWeapon("aim7f");
		Assert(sparrow.Role == WeaponRole.AirToAir
			&& sparrow.CarriedMassKg.HasValue
			&& Math.Abs(sparrow.CarriedMassKg.GetValueOrDefault() - expectedPayloadMassKg) < 1e-12
			&& sparrow.CarriedMassDataStatus.Contains("500 lb", StringComparison.Ordinal)
			&& sparrow.CarriedMassDataStatus.Contains("F-model-specific weight not stated", StringComparison.Ordinal),
			"AIM-7F必须继续使用已注明为Sparrow家族近似值的公开500 lb携行质量，而不能改称F型专属实测值。");
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.WeaponId == "aim7f"
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerRound) < 1e-9
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Aim7fPackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("PV68", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("AIM-7M", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("CNU-305", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("RDS/PACK为空", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("假设每个CNU装一枚", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AIM-7F物流毛重必须标记为CAPULDI AIM-7M/CNU-305邻型代理，明确未知RDS/PACK与一枚/包假设且不得回收未知空包装。");

		var world = new SimulationWorld(seed: 2026110446, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out string reason) ?? throw new InvalidOperationException("AIM-7F库存测试无法部署机场：" + reason);
		LogisticsMaterialDefinition stinger = catalog.LogisticsMaterials.Single(item => item.WeaponId == "f92_stinger");
		double requiredCapacityKg = expectedGrossMassKgPerRound + stinger.MassKgPerUnit;
		Assert(world.ConfigureLogisticsStorage(airport, expectedPayloadMassKg + stinger.MassKgPerUnit, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储仅覆盖AIM-7F近似弹体质量而未覆盖包装/单位化差额时，必须原子拒绝入库：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, requiredCapacityKg, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(world.SetLogisticsStock(airport, stinger.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - requiredCapacityKg) < 1e-9,
			"机场物资库存必须按AIM-7F单位载荷毛重而非净弹体质量计量。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110447, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			$"v{SavedGameState.CurrentVersion}当前存档必须保留AIM-7F与Stinger库存并通过现行物流指纹校验：" + reason);

		currentSave.Version = SavedGameState.LogisticsF92StingerPackagingVersion;
		currentSave.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1083Aim7fPackaging;
		var migratedV130 = new SimulationWorld(seed: 2026110448, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(migratedV130.ImportState(currentSave, out reason),
			"v130存档必须按添加AIM-7F包装代理前的精确物流指纹迁移：" + reason);
		Unit migratedAirport = migratedV130.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v130迁移后缺少AIM-7F库存机场。");
		Assert(migratedV130.GetAvailableLogisticsStock(migratedAirport, material.Id) == 1
			&& migratedV130.GetAvailableLogisticsStock(migratedAirport, stinger.Id) == 1
			&& Math.Abs(migratedV130.GetLogisticsInventoryMassKg(migratedAirport) - requiredCapacityKg) < 1e-9,
			"v130→v131迁移必须保留既有AIM-7F与FIM-92库存，并按当前物资定义计量。");

		var rearmWorld = new SimulationWorld(seed: 2026110449, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AIM-7F有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AIM-7F有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerRound, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit aircraft = rearmWorld.Deploy(catalog.GetUnit("f4e"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("aim7f", 1)], out reason)
			?? throw new InvalidOperationException("AIM-7F有限补给回归无法部署F-4E挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AIM-7F有限补给回归无法启动固定步战斗：" + reason);
		aircraft.HomeAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon mountedSparrow = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "aim7f");
		mountedSparrow.RemainingCount = 0;
		aircraft.AirMission = AirMissionState.Rearming;
		aircraft.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AirMission == AirMissionState.Combat
			&& mountedSparrow.RemainingCount == mountedSparrow.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"F-4E必须从有限机场库存按AIM-7F物流物资完成真实补弹；mission={aircraft.AirMission}; "
			+ $"stores={mountedSparrow.RemainingCount}/{mountedSparrow.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}");
		Console.WriteLine($"LOGISTICS-AIM7F-PACKAGING: grossMassKgPerRound={expectedGrossMassKgPerRound:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; packagingPlusUnitizationKg={expectedPackagingMassKg:R}; "
			+ $"unitLoad={unitLoadMassPounds:R}lb/{roundsPerUnitLoad:R}rounds; unitLoadVariant=AIM-7M-CNU-305; "
			+ $"currentSave=v{SavedGameState.CurrentVersion}; legacySave=v130; finiteF4eRearmConsumesGrossStock=true; "
			+ "singleRoundPerPackageAssumed=true; emptyPackageReturned=false; PASS");
	}

	private static void VerifyAgm65hPackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 1_120.0;
		const int packagesPerUnitLoad = 1;
		const double assumedRoundsPerPackage = 1.0;
		const double publishedAgm65bHLaunchMassPounds = 462.0;
		const double poundsToKilograms = 0.45359237;
		double roundsPerUnitLoad = packagesPerUnitLoad * assumedRoundsPerPackage;
		double expectedGrossMassKgPerRound = unitLoadMassPounds / roundsPerUnitLoad * poundsToKilograms;
		double expectedPayloadMassKg = publishedAgm65bHLaunchMassPounds * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerRound - expectedPayloadMassKg;
		string materialId = SimulationWorld.GetLogisticsMaterialId("agm65h");
		WeaponDefinition maverickH = catalog.GetWeapon("agm65h");
		Assert(maverickH.Role == WeaponRole.AirToGround
			&& maverickH.CarriedMassKg.HasValue
			&& Math.Abs(maverickH.CarriedMassKg.GetValueOrDefault() - expectedPayloadMassKg) < 1e-12
			&& maverickH.CarriedMassDataStatus.Contains("B/H", StringComparison.Ordinal)
			&& maverickH.CarriedMassDataStatus.Contains("462 lb", StringComparison.Ordinal),
			"AGM-65H必须继续使用USAF共同列出的B/H 462 lb公开发射质量。");
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.WeaponId == "agm65h"
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerRound) < 1e-9
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Agm65hPackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("Estimated neighboring-variant proxy", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("AGM-65B/CNU-445", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("H继续采用B", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("RDS/PACK", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AGM-65H必须明确标为B/CNU-445邻型估算，说明H型容器与单包弹数并非公开确认且不回收未知空包装。");
		string agm65bMaterialId = SimulationWorld.GetLogisticsMaterialId("agm65b");
		Assert(catalog.TryGetLogisticsMaterial(agm65bMaterialId, out LogisticsMaterialDefinition agm65bMaterial)
			&& Math.Abs(agm65bMaterial.MassKgPerUnit - expectedGrossMassKgPerRound) < 1e-9,
			"新增H型估算不得改变原AGM-65B/CNU-445的物流质量。");

		var world = new SimulationWorld(seed: 2026110450, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out string reason) ?? throw new InvalidOperationException("AGM-65H库存测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedPayloadMassKg, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"机场容量仅覆盖AGM-65H弹体质量、未覆盖估算包装/单位化重量时必须原子拒绝入库：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerRound, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerRound) < 1e-9,
			"AGM-65H库存必须按邻型单位载荷毛重计量。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110451, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			$"v{SavedGameState.CurrentVersion}当前存档必须保留AGM-65H库存并通过现行物流指纹校验：" + reason);

		currentSave.Version = SavedGameState.LogisticsAim7fPackagingVersion;
		currentSave.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1086Agm65hPackaging;
		var migratedV131 = new SimulationWorld(seed: 2026110452, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(migratedV131.ImportState(currentSave, out reason),
			"v131存档必须按新增AGM-65H包装代理前的精确物流指纹迁移：" + reason);
		Unit migratedAirport = migratedV131.GetUnit(airport.Id)
			?? throw new InvalidOperationException("v131迁移后缺少AGM-65H库存机场。");
		Assert(migratedV131.GetAvailableLogisticsStock(migratedAirport, material.Id) == 1
			&& Math.Abs(migratedV131.GetLogisticsInventoryMassKg(migratedAirport) - expectedGrossMassKgPerRound) < 1e-9,
			"v131→v132迁移必须保留H型库存并以当前估算毛重计量。");

		var rearmWorld = new SimulationWorld(seed: 2026110453, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-65H有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AGM-65H有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerRound, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit aircraft = rearmWorld.Deploy(catalog.GetUnit("a10c"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("agm65h", 1)], out reason)
			?? throw new InvalidOperationException("AGM-65H有限补给回归无法部署A-10C挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AGM-65H有限补给回归无法启动固定步战斗：" + reason);
		aircraft.HomeAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon mountedMaverick = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "agm65h");
		mountedMaverick.RemainingCount = 0;
		aircraft.AirMission = AirMissionState.Rearming;
		aircraft.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AirMission == AirMissionState.Combat
			&& mountedMaverick.RemainingCount == mountedMaverick.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"A-10C必须从有限机场库存按AGM-65H邻型物流物资真实补弹；mission={aircraft.AirMission}; "
			+ $"stores={mountedMaverick.RemainingCount}/{mountedMaverick.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}");
		Console.WriteLine($"LOGISTICS-AGM65H-PACKAGING: grossMassKgPerRound={expectedGrossMassKgPerRound:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; packagingPlusUnitizationKg={expectedPackagingMassKg:R}; "
			+ $"unitLoad={unitLoadMassPounds:R}lb/{roundsPerUnitLoad:R}rounds; unitLoadVariant=AGM-65B-CNU-445; "
			+ $"currentSave=v{SavedGameState.CurrentVersion}; legacySave=v131; finiteA10cRearmConsumesGrossStock=true; "
			+ "singleRoundPerPackageAssumed=true; emptyPackageReturned=false; PASS");
	}

	private static void VerifyAgm65dPackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 1_120.0;
		const int packagesPerUnitLoad = 1;
		const double assumedRoundsPerPackage = 1.0;
		const double publishedAgm65dLaunchMassPounds = 485.0;
		const double poundsToKilograms = 0.45359237;
		double roundsPerUnitLoad = packagesPerUnitLoad * assumedRoundsPerPackage;
		double expectedGrossMassKgPerRound = unitLoadMassPounds / roundsPerUnitLoad * poundsToKilograms;
		double expectedPayloadMassKg = publishedAgm65dLaunchMassPounds * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerRound - expectedPayloadMassKg;
		string materialId = SimulationWorld.GetLogisticsMaterialId("agm65d");
		WeaponDefinition maverickD = catalog.GetWeapon("agm65d");
		Assert(maverickD.Role == WeaponRole.AirToGround
			&& maverickD.CarriedMassKg.HasValue
			&& Math.Abs(maverickD.CarriedMassKg.GetValueOrDefault() - expectedPayloadMassKg) < 1e-12
			&& maverickD.CarriedMassDataStatus.Contains("D launch weight (485 lb", StringComparison.Ordinal),
			"AGM-65D必须继续使用USAF公布的485 lb发射质量，并按标准换算保留精度。");
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.WeaponId == "agm65d"
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerRound) < 1e-9
			&& Math.Abs(material.PayloadMassKgPerUnit - expectedPayloadMassKg) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.Agm65dPackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("Derived Proxy", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("PB68 / NSN 1410011582873", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("AGM-65D/CNU-445", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("RDS/PACK", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"AGM-65D包装代理必须对应公开PB68/CNU-445单位载荷行，同时显式保留RDS/PACK空缺与不回收未知空包装。");
		foreach (string siblingWeaponId in new[] { "agm65b", "agm65h" })
		{
			string siblingMaterialId = SimulationWorld.GetLogisticsMaterialId(siblingWeaponId);
			Assert(catalog.TryGetLogisticsMaterial(siblingMaterialId, out LogisticsMaterialDefinition siblingMaterial)
				&& Math.Abs(siblingMaterial.MassKgPerUnit - expectedGrossMassKgPerRound) < 1e-9,
				$"AGM-65D物流代理不得改变既有{siblingWeaponId}单位载荷毛重。");
		}

		var world = new SimulationWorld(seed: 2026110454, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out string reason) ?? throw new InvalidOperationException("AGM-65D库存测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedPayloadMassKg, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"机场容量仅覆盖AGM-65D弹体质量、未覆盖估算包装/单位化重量时必须原子拒绝入库：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerRound, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerRound) < 1e-9,
			"AGM-65D库存必须按邻型单位载荷毛重计量。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110455, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason)
			&& currentRestored.GetUnit(airport.Id) is Unit restoredCurrentAirport
			&& currentRestored.GetAvailableLogisticsStock(restoredCurrentAirport, materialId) == 1,
			$"v{SavedGameState.CurrentVersion}当前存档必须保留AGM-65D库存并通过现行物流指纹校验：" + reason);

		var legacyWorld = new SimulationWorld(seed: 2026110456, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit legacyAirport = legacyWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("v132物流迁移测试无法部署机场：" + reason);
		string agm65hMaterialId = SimulationWorld.GetLogisticsMaterialId("agm65h");
		if (!catalog.TryGetLogisticsMaterial(agm65hMaterialId, out LogisticsMaterialDefinition agm65hMaterial))
		{
			throw new InvalidOperationException("v132物流迁移测试缺少AGM-65H物资。");
		}
		Assert(legacyWorld.ConfigureLogisticsStorage(legacyAirport, agm65hMaterial.MassKgPerUnit, out reason), reason);
		Assert(legacyWorld.SetLogisticsStock(legacyAirport, agm65hMaterialId, 1, out reason), reason);
		SavedGameState legacySave = legacyWorld.ExportState();
		legacySave.Version = SavedGameState.LogisticsAgm65hPackagingVersion;
		legacySave.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1088Agm65dPackaging;
		var migratedV132 = new SimulationWorld(seed: 2026110457, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(migratedV132.ImportState(legacySave, out reason),
			"v132存档必须按新增AGM-65D物资前的精确物流指纹迁移：" + reason);
		Unit migratedAirport = migratedV132.GetUnit(legacyAirport.Id)
			?? throw new InvalidOperationException("v132迁移后缺少AGM-65H库存机场。");
		Assert(migratedV132.GetAvailableLogisticsStock(migratedAirport, agm65hMaterialId) == 1
			&& Math.Abs(migratedV132.GetLogisticsInventoryMassKg(migratedAirport) - agm65hMaterial.MassKgPerUnit) < 1e-9,
			"v132→v133迁移必须保留原有AGM-65H库存，不添加或伪造旧版AGM-65D库存。");

		var rearmWorld = new SimulationWorld(seed: 2026110458, catalog: catalog)
		{
			Mode = GameMode.FreeBattle
		};
		rearmWorld.SetBattlefieldSize(1600, 1120);
		Unit rearmAirport = rearmWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("AGM-65D有限补给回归无法部署机场：" + reason);
		_ = rearmWorld.Deploy(catalog.GetUnit("hq"), Faction.Defender, 1500, 1000, out reason)
			?? throw new InvalidOperationException("AGM-65D有限补给回归无法部署防守方大本营：" + reason);
		Assert(rearmWorld.ConfigureLogisticsStorage(rearmAirport, expectedGrossMassKgPerRound, out reason), reason);
		Assert(rearmWorld.SetLogisticsStock(rearmAirport, material.Id, 1, out reason), reason);
		Unit aircraft = rearmWorld.Deploy(catalog.GetUnit("a10c"), Faction.Attacker, 100, 100,
			[new LoadoutEntry("agm65d", 1)], out reason)
			?? throw new InvalidOperationException("AGM-65D有限补给回归无法部署A-10C挂载：" + reason);
		Assert(rearmWorld.StartFreeBattle(out reason), "AGM-65D有限补给回归无法启动固定步战斗：" + reason);
		aircraft.HomeAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundAirportId = rearmAirport.Id;
		aircraft.AircraftPhysics.GroundState = AircraftGroundState.Parked;
		MountedWeapon mountedMaverick = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "agm65d");
		mountedMaverick.RemainingCount = 0;
		aircraft.AirMission = AirMissionState.Rearming;
		aircraft.ServiceCompleteSimulationSeconds = rearmWorld.ElapsedSimulationSeconds;
		rearmWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AirMission == AirMissionState.Combat
			&& mountedMaverick.RemainingCount == mountedMaverick.InitialCount
			&& rearmWorld.GetAvailableLogisticsStock(rearmAirport, material.Id) == 0
			&& rearmAirport.LogisticsInventory.Count == 0,
			$"A-10C必须从有限机场库存按AGM-65D物资真实补弹；mission={aircraft.AirMission}; "
			+ $"stores={mountedMaverick.RemainingCount}/{mountedMaverick.InitialCount}; "
			+ $"airportMassKg={rearmWorld.GetLogisticsInventoryMassKg(rearmAirport):R}");
		Console.WriteLine($"LOGISTICS-AGM65D-PACKAGING: grossMassKgPerRound={expectedGrossMassKgPerRound:R}; "
			+ $"payloadMassKg={expectedPayloadMassKg:R}; packagingPlusUnitizationKg={expectedPackagingMassKg:R}; "
			+ $"unitLoad={unitLoadMassPounds:R}lb/{roundsPerUnitLoad:R}rounds; unitLoadVariant=AGM-65D-CNU-445; "
			+ $"currentSave=v{SavedGameState.CurrentVersion}; legacySave=v132; finiteA10cRearmConsumesGrossStock=true; "
			+ "singleRoundPerPackageAssumed=true; emptyPackageReturned=false; PASS");
	}

	private static void VerifyF92StingerPackagingLogistics(SimulationContentCatalog catalog)
	{
		const double unitLoadMassPounds = 758.0;
		const int packagesPerUnitLoad = 9;
		const double roundsPerPackage = 1.0;
		const double packageGrossMassPounds = 78.0;
		const double publishedMissileMassKg = 10.4;
		const double poundsToKilograms = 0.45359237;
		double roundsPerUnitLoad = packagesPerUnitLoad * roundsPerPackage;
		double expectedGrossMassKgPerMissile = unitLoadMassPounds / roundsPerUnitLoad * poundsToKilograms;
		double expectedPackagingMassKg = expectedGrossMassKgPerMissile - publishedMissileMassKg;
		double unitizationAllowancePounds = unitLoadMassPounds - packagesPerUnitLoad * packageGrossMassPounds;
		string materialId = SimulationWorld.GetLogisticsMaterialId("f92_stinger");
		WeaponDefinition stinger = catalog.GetWeapon("f92_stinger");
		UnitDefinition avengerDefinition = catalog.GetUnit("avenger_shorad");
		UnitDefinition mshoradDefinition = catalog.GetUnit("m1265_mshorad");
		Assert(stinger.Role == WeaponRole.SurfaceToAir
			&& stinger.Guidance == "红外"
			&& Math.Abs(stinger.CarriedMassKg.GetValueOrDefault() - publishedMissileMassKg) < 1e-12
			&& stinger.CarriedMassSourceUrl == "https://www.marines.mil/Portals/1/Publications/MCRP%2010-10D.1%20%28SECURED%29.pdf?ver=SCmorflLmuPoxZIWrnRpHA%3D%3D"
			&& stinger.CarriedMassDataStatus.Contains("FIM-92A Basic", StringComparison.Ordinal)
			&& stinger.CarriedMassDataStatus.Contains("baseline mass proxy", StringComparison.Ordinal)
			&& catalog.UnitCosts.WeaponsById.ContainsKey("f92_stinger")
			&& catalog.UnitCosts.IsCompatibleFingerprint(catalog.UnitCosts.PolicyVersion,
				catalog.UnitCosts.LegacyPolicyV58FingerprintBeforeR1082F92StingerMass)
			&& avengerDefinition.CompatibleWeaponIds.Contains("f92_stinger", StringComparer.OrdinalIgnoreCase)
			&& mshoradDefinition.CompatibleWeaponIds.Contains("f92_stinger", StringComparer.OrdinalIgnoreCase),
			"FIM-92通用条目必须以FIM-92A Basic的公开10.4 kg质量作为明确基线代理，同时保留两类现有地面发射平台与既有价格兼容性。");
		Assert(catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material)
			&& material.WeaponId == "f92_stinger"
			&& Math.Abs(material.PayloadMassKgPerUnit - publishedMissileMassKg) < 1e-12
			&& material.PackagingMassIncludedInLogisticsMass
			&& Math.Abs(material.MassKgPerUnit - expectedGrossMassKgPerMissile) < 1e-9
			&& Math.Abs(material.PackagingMassKgPerUnit - expectedPackagingMassKg) < 1e-9
			&& material.PackagingSourceUrl == LogisticsMaterialCatalog.F92StingerPackagingPublicSourceUrl
			&& material.PackagingMassDataStatus.Contains("PB71", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("1410010246938", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("78 lb package gross mass", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("RDS/PACK=1", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("9 packages per unit load", StringComparison.Ordinal)
			&& material.PackagingMassDataStatus.Contains("56 lb", StringComparison.Ordinal)
			&& material.EmptyPackagingMaterialId is null,
			"FIM-92物流毛重必须按CAPULDI PB71的9包/单位载荷数据计算，分清包装与单位化差额且不得伪造空箱回收。");

		string reason;
		var world = new SimulationWorld(seed: 2026110441, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit airport = world.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("FIM-92库存测试无法部署机场：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile - 0.01, out reason), reason);
		Assert(!world.SetLogisticsStock(airport, material.Id, 1, out reason)
			&& airport.LogisticsInventory.Count == 0,
			"仓储容量不足一枚FIM-92单位载荷毛重时必须原子拒绝库存：" + reason);
		Assert(world.ConfigureLogisticsStorage(airport, expectedGrossMassKgPerMissile, out reason), reason);
		Assert(world.SetLogisticsStock(airport, material.Id, 1, out reason), reason);
		Assert(Math.Abs(world.GetLogisticsInventoryMassKg(airport) - expectedGrossMassKgPerMissile) < 1e-9,
			"Core库存必须使用FIM-92单位载荷毛重，而非仅按10.4 kg导弹质量计量。");

		SavedGameState currentSave = world.ExportState();
		var currentRestored = new SimulationWorld(seed: 2026110442, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(currentSave.Version == SavedGameState.CurrentVersion
			&& currentRestored.ImportState(currentSave, out reason),
			$"v{SavedGameState.CurrentVersion}存档必须保留FIM-92库存并通过当前内容/物资指纹校验：" + reason);
		Unit restoredAirport = currentRestored.GetUnit(airport.Id)
			?? throw new InvalidOperationException("当前版本恢复后缺少FIM-92库存机场。");
		Assert(Math.Abs(currentRestored.GetLogisticsInventoryMassKg(restoredAirport)
			- expectedGrossMassKgPerMissile) < 1e-9,
			"当前版本存读档后FIM-92库存单位载荷毛重必须保持一致。");

		var legacySourceWorld = new SimulationWorld(seed: 2026110443, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Unit legacyAirport = legacySourceWorld.Deploy(catalog.GetUnit("airport"), Faction.Attacker, 100, 100,
			out reason) ?? throw new InvalidOperationException("v129迁移测试无法部署机场：" + reason);
		LogisticsMaterialDefinition k2 = catalog.LogisticsMaterials.Single(item => item.WeaponId == "agm114k2");
		LogisticsMaterialDefinition n5 = catalog.LogisticsMaterials.Single(item => item.WeaponId == "agm114n5");
		double legacyInventoryMassKg = k2.MassKgPerUnit + n5.MassKgPerUnit;
		Assert(legacySourceWorld.ConfigureLogisticsStorage(legacyAirport, legacyInventoryMassKg, out reason), reason);
		Assert(legacySourceWorld.SetLogisticsStock(legacyAirport, k2.Id, 1, out reason), reason);
		Assert(legacySourceWorld.SetLogisticsStock(legacyAirport, n5.Id, 1, out reason), reason);
		SavedGameState legacyV129 = legacySourceWorld.ExportState();
		legacyV129.Version = SavedGameState.LogisticsAgm114n5PackagingVersion;
		legacyV129.CatalogContentFingerprint = catalog.LegacyContentFingerprintBeforeR1082F92StingerMass;
		legacyV129.LogisticsMaterialFingerprint = catalog.LegacyLogisticsMaterialFingerprintBeforeR1082F92StingerPackaging;
		var migratedV129 = new SimulationWorld(seed: 2026110444, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = true
		};
		Assert(migratedV129.ImportState(legacyV129, out reason),
			"v129存档必须按精确的Stinger质量改动前内容/物资指纹迁移：" + reason);
		Unit migratedAirport = migratedV129.GetUnit(legacyAirport.Id)
			?? throw new InvalidOperationException("v129迁移后缺少机场实体。");
		Assert(migratedV129.GetAvailableLogisticsStock(migratedAirport, k2.Id) == 1
			&& migratedV129.GetAvailableLogisticsStock(migratedAirport, n5.Id) == 1
			&& Math.Abs(migratedV129.GetLogisticsInventoryMassKg(migratedAirport) - legacyInventoryMassKg) < 1e-9,
			"v129→v130迁移必须保留已存在的K2/N-5库存、数量和旧物资质量定义。");

		var reloadWorld = new SimulationWorld(seed: 2026110445, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = false
		};
		Unit avenger = reloadWorld.Deploy(avengerDefinition, Faction.Defender, 100, 100,
			out reason) ?? throw new InvalidOperationException("FIM-92地面补弹测试无法部署Avenger：" + reason);
		MountedWeapon mountedStinger = avenger.Loadout.Single(mounted => mounted.Definition.Id == "f92_stinger");
		mountedStinger.RemainingCount = 0;
		Assert(reloadWorld.ConfigureLogisticsStorage(avenger, expectedGrossMassKgPerMissile * mountedStinger.InitialCount,
			out reason), reason);
		Assert(reloadWorld.SetLogisticsStock(avenger, material.Id, mountedStinger.InitialCount, out reason), reason);
		Assert(reloadWorld.ReloadWeaponFromInventory(avenger, material.Id, mountedStinger.InitialCount,
			out int queuedCount, out reason) && queuedCount == mountedStinger.InitialCount,
			"Avenger必须从自身配置的有限、兼容FIM-92库存建立真实装填队列：" + reason);
		for (int step = 0; step < 1_000 && avenger.GroundWeaponReloadTask?.IsActive == true; step++)
			reloadWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(avenger.GroundWeaponReloadTask?.State == GroundWeaponReloadState.Completed
			&& mountedStinger.RemainingCount == mountedStinger.InitialCount
			&& reloadWorld.GetAvailableLogisticsStock(avenger, material.Id) == 0
			&& Math.Abs(reloadWorld.GetLogisticsInventoryMassKg(avenger)) < 1e-9,
			$"Avenger地面补弹必须按单位载荷毛重从有限库存逐枚完成；task={avenger.GroundWeaponReloadTask?.State}; "
			+ $"missiles={mountedStinger.RemainingCount}/{mountedStinger.InitialCount}; "
			+ $"stock={reloadWorld.GetAvailableLogisticsStock(avenger, material.Id)}; reason={reason}");
		Console.WriteLine($"LOGISTICS-F92-STINGER-PACKAGING: grossMassKgPerRound={expectedGrossMassKgPerMissile:R}; "
			+ $"payloadMassKg={publishedMissileMassKg:R}; packagePlusUnitizationKg={expectedPackagingMassKg:R}; "
			+ $"unitLoad={unitLoadMassPounds:R}lb/{roundsPerUnitLoad:R}rounds; packageGross={packageGrossMassPounds:R}lb; "
			+ $"unitizationAllowance={unitizationAllowancePounds:R}lb; currentSave=v{SavedGameState.CurrentVersion}; "
			+ "legacySave=v129; k2AndN5StockPreserved=true; finiteAvengerLocalInventoryReload=true; emptyPackageReturned=false; PASS");
	}

	private static void VerifyPackagedResearchUnlockGate(BudgetScenarioPackageEntry packageEntry,
		SimulationContentCatalog catalog)
	{
		string reason;
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		BudgetMatchRules rules = template.Rules;
		rules.PlayerFaction = Faction.Defender;
		BudgetTechnologyTreeRules technology = rules.TechnologyTree
			?? throw new InvalidOperationException("正式包研发门控回归缺少科技树规则。");
		Assert(rules.ScenarioPackageVersion == packageEntry.Identity.Version
			&& string.Equals(rules.ScenarioPackageContentSha256,
				packageEntry.Identity.ContentSha256, StringComparison.OrdinalIgnoreCase)
			&& packageEntry.HasTechnologyTree,
			"研究门控必须从Core场景库校验过的正式科技包身份和内容开始。");
		BudgetTechnologyNode node = technology.Nodes.Single(candidate =>
			candidate.Id == "air-defense-point-defense");
		Assert(node.ResearchCostUsd == 26_000_000 && node.ResearchDurationSeconds == 360.0
			&& node.UnlockUnitDefinitionIds.Contains("tor_m1", StringComparer.OrdinalIgnoreCase)
			&& node.UnlockWeaponDefinitionIds.Contains("tor", StringComparer.OrdinalIgnoreCase),
			"研发门控回归必须源自正式包的实际Tor-M1费用、时长和单位/武器映射。");

		// Keep the authored mapping and economics but shorten only this isolated test copy's timer;
		// it is deliberately unbound from the immutable source-package hash and is not balance evidence.
		node.ResearchDurationSeconds = 0.1;
		technology.OpponentAiPolicy = BudgetTechnologyAiPolicy.Disabled;
		rules.ScenarioPackageVersion = string.Empty;
		rules.ScenarioPackageContentSha256 = string.Empty;
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out reason) && candidate is not null,
			$"正式科技树规则的隔离计时副本必须经生产Core场景工厂创建：{reason}");
		SimulationWorld world = candidate!;
		Assert(world.HasTechnologyTreeMatch && world.ActiveBudgetRules?.ScenarioPackageVersion == string.Empty
			&& world.ActiveBudgetRules.ScenarioPackageContentSha256 == string.Empty,
			"缩短计时的测试副本不得冒充具有原始内容包身份的正式版本。");

		double xKm = world.MapWidthKm * 0.25;
		double yKm = world.MapHeightKm * 0.5;
		LoadoutEntry[] torLoadout = [new LoadoutEntry("tor", 8)];
		Assert(!world.TryGetBudgetPurchaseQuote("tor_m1", Faction.Defender, xKm, yKm,
			torLoadout, out _, out reason) && reason.Contains("尚未", StringComparison.Ordinal),
			"正式包定义的Tor-M1及其挂载必须在研发前由Core购买入口拒绝。");
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long openingBalanceUsd, out reason)
			&& openingBalanceUsd == StartingFundsUsd, reason);
		Assert(world.StartFreeBattle(out reason), $"正式包规则副本必须使用现有预算战斗状态机：{reason}");
		int ledgerCountBeforeLockedAircraftQuote = world.GetBudgetLedgerSnapshot().Count;
		Assert(catalog.TryGetUnit("su25", out UnitDefinition su25),
			"正式1980科技包的航空采购门回归需要目录中的Su-25定义。");
		BudgetAircraftProductionAirportSnapshot? defenderAirport = world
			.GetBudgetAircraftProductionAirportSnapshots(Faction.Defender)
			.FirstOrDefault(airport => airport.IsAvailable && airport.OccupiedParkingSlots < airport.ParkingCapacity);
		Assert(defenderAirport is not null,
			"正式1980场景必须为防守方提供可用于采购门回归的真实机场。");
		IReadOnlyList<LoadoutEntry> su25Loadout = su25.DefaultLoadout ?? Array.Empty<LoadoutEntry>();
		Assert(!world.TryGetBudgetAircraftOrderQuote(su25.Id, Faction.Defender,
			defenderAirport!.AirportUnitId, su25Loadout, out _, out reason)
			&& reason.Contains("尚未", StringComparison.Ordinal),
			"正式包尚未研发攻击航空节点时，机场航空订单入口必须拒绝尚未解锁的Su-25及其默认挂载。");
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long balanceAfterLockedAircraftQuote, out reason)
			&& balanceAfterLockedAircraftQuote == openingBalanceUsd
			&& world.GetBudgetLedgerSnapshot().Count == ledgerCountBeforeLockedAircraftQuote,
			"科技未解锁的机场航空报价不得扣款、改动账本或改变本方余额。");
		const string requestId = "tr-m01.formal-package.tor-research";
		Assert(world.TryStartBudgetResearch(requestId, Faction.Defender, node.Id,
			out bool alreadyStarted, out reason) && !alreadyStarted, reason);
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long chargedBalanceUsd, out reason)
			&& chargedBalanceUsd == openingBalanceUsd - node.ResearchCostUsd
			&& world.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Research
				&& entry.Faction == Faction.Defender && entry.RequestId == requestId
				&& entry.RelatedRequestId == node.Id && entry.AmountUsd == node.ResearchCostUsd) == 1,
			"正式包研究必须仅从本方统一账本按节点费用扣款并记录唯一交易。");
		Assert(world.TryStartBudgetResearch(requestId, Faction.Defender, node.Id,
			out alreadyStarted, out reason) && alreadyStarted
			&& world.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Research
				&& entry.RequestId == requestId) == 1,
			"正式包研究请求重放必须幂等，不能二次扣款。");
		Assert(!world.TryGetBudgetPurchaseQuote("tor_m1", Faction.Defender, xKm, yKm,
			torLoadout, out _, out reason) && reason.Contains("尚未", StringComparison.Ordinal),
			"研究进行中仍不得提前采购节点解锁的系统。");

		world.IsPaused = true;
		double pausedAt = world.ElapsedSimulationSeconds;
		world.Update(0.2);
		Assert(world.ElapsedSimulationSeconds == pausedAt
			&& world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.ProgressSeconds == 0.0,
			"隔离模式的暂停状态不得推进真实Core研发。");
		world.IsPaused = false;
		world.Update(0.05);
		BudgetTechnologyFactionSnapshot inProgress = world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)
			?? throw new InvalidOperationException("正式包研发进度快照缺失。");
		Assert(inProgress.ActiveNodeId == node.Id && Math.Abs(inProgress.ProgressSeconds - 0.05) < 1e-8
			&& !inProgress.CompletedNodeIds.Contains(node.Id, StringComparer.OrdinalIgnoreCase)
			&& !world.TryGetBudgetPurchaseQuote("tor_m1", Faction.Defender, xKm, yKm,
				torLoadout, out _, out _),
			"研发只能按Core固定步推进；未到时不得解锁采购。");
		world.Update(0.05);
		BudgetTechnologyFactionSnapshot completed = world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)
			?? throw new InvalidOperationException("正式包研发完成态快照缺失。");
		Assert(completed.ActiveNodeId is null
			&& completed.CompletedNodeIds.Contains(node.Id, StringComparer.OrdinalIgnoreCase)
			&& !world.GetBudgetTechnologyFactionSnapshot(Faction.Attacker)!.CompletedNodeIds
				.Contains(node.Id, StringComparer.OrdinalIgnoreCase),
			"研发完成只能授权当前阵营，不能写入对手研发集合。");

		Assert(world.TryGetBudgetPurchaseQuote("tor_m1", Faction.Defender, xKm, yKm,
			torLoadout, out BudgetPurchaseQuote? quote, out reason) && quote is not null, reason);
		Assert(world.TryCommitBudgetPurchase("tr-m01.formal-package.tor-purchase", quote!,
			out Unit? purchased, out alreadyStarted, out reason) && !alreadyStarted && purchased is not null
			&& purchased.Definition.Id == "tor_m1"
			&& purchased.Loadout.Any(mounted => mounted.Definition.Id == "tor" && mounted.RemainingCount == 8), reason);
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long finalBalanceUsd, out reason)
			&& finalBalanceUsd == chargedBalanceUsd - quote!.TotalUsd
			&& world.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Purchase
				&& entry.RequestId == "tr-m01.formal-package.tor-purchase") == 1,
			"解锁后必须由现有Core购买事务生成真实系统，并准确更新同一账户和账本。");
		Console.WriteLine($"TECHTREE-TRM01-RESEARCH-GATE: source={packageEntry.Identity.Id}@{packageEntry.Identity.Version}; "
			+ $"testDuration={node.ResearchDurationSeconds:R}s; paid={node.ResearchCostUsd}; unlocked=tor_m1+tor; "
			+ $"purchase={purchased!.Definition.Id}; balance={openingBalanceUsd}->{chargedBalanceUsd}->{finalBalanceUsd}; PASS");
	}

	private static void VerifyTechnologyBattleBatteryReinforcement(BudgetScenarioPackageEntry packageEntry,
		SimulationContentCatalog catalog)
	{
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		BudgetMatchRules rules = template.Rules;
		rules.PlayerFaction = Faction.Defender;
		rules.DefenderInitialBudgetUsd = BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd;
		rules.ScenarioPackageVersion = string.Empty;
		rules.ScenarioPackageContentSha256 = string.Empty;
		BudgetTechnologyTreeRules technology = rules.TechnologyTree
			?? throw new InvalidOperationException("战中编组增援回归缺少正式包科技树。");
		technology.OpponentAiPolicy = BudgetTechnologyAiPolicy.Disabled;
		string[] researchNodeIds = ["air-defense-point-defense", "air-defense-ballistic-layer"];
		foreach (string nodeId in researchNodeIds)
		{
			BudgetTechnologyNode node = technology.Nodes.Single(candidate => candidate.Id == nodeId);
			node.ResearchDurationSeconds = 0.1;
		}
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out string reason) && candidate is not null,
			$"隔离S-400编组回归必须由正式包克隆通过Core工厂创建：{reason}");
		SimulationWorld world = candidate!;
		Assert(world.StartFreeBattle(out reason), reason);
		world.IsPaused = false;
		AirDefenseBatteryTemplate battery = catalog.AirDefenseBatteryTemplates.Single(entry =>
			string.Equals(entry.Id, "s400_export_battery", StringComparison.OrdinalIgnoreCase));
		double xKm = world.MapWidthKm * 0.25;
		double yKm = world.MapHeightKm * 0.5;
		Assert(!world.TryGetBudgetBatteryPurchaseQuote(battery.Id, Faction.Defender, xKm, yKm,
			out _, out reason) && reason.Contains("尚未", StringComparison.Ordinal),
			"科技树战中未解锁的S-400组件必须在完整编组报价阶段被拒绝。");

		foreach (string nodeId in researchNodeIds)
		{
			string requestId = "tr-m03.formal-package.research." + nodeId;
			Assert(world.TryStartBudgetResearch(requestId, Faction.Defender, nodeId,
				out bool alreadyStarted, out reason) && !alreadyStarted, reason);
			for (int step = 0; step < 4
				&& !world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)!.CompletedNodeIds
					.Contains(nodeId, StringComparer.OrdinalIgnoreCase); step++)
				world.Update(SimulationWorld.FixedSimulationStepSeconds);
			Assert(world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)!.CompletedNodeIds
				.Contains(nodeId, StringComparer.OrdinalIgnoreCase),
				$"战中编组组件授权必须等待固定步研发完成：{nodeId}");
		}

		Assert(world.TryGetBudgetBatteryPurchaseQuote(battery.Id, Faction.Defender, xKm, yKm,
			out BudgetPurchaseQuote? quote, out reason) && quote is not null, reason);
		long openingBalance = world.TryGetBudgetBalance(Faction.Defender, out long currentBalance, out reason)
			? currentBalance
			: throw new InvalidOperationException(reason);
		int unitCountBefore = world.Units.Count;
		const string purchaseRequestId = "tr-m03.formal-package.s400-battery";
		Assert(world.TryCommitBudgetBatteryPurchase(purchaseRequestId, quote!,
			out IReadOnlyList<Unit> deployed, out bool alreadyCommitted, out reason)
			&& !alreadyCommitted && deployed.Count == quote!.BatteryUnitCount
			&& deployed.All(unit => unit.Faction == Faction.Defender
				&& unit.AirDefenseBatteryTemplateId == battery.Id), reason);
		BudgetLedgerEntry purchase = world.GetBudgetLedgerSnapshot().Single(entry =>
			entry.Kind == BudgetLedgerEntryKind.Purchase && entry.RequestId == purchaseRequestId);
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long balanceAfterPurchase, out reason), reason);
		Assert(deployed.Count == 15 && world.Units.Count == unitCountBefore + deployed.Count
			&& purchase.Units.Count == deployed.Count
			&& balanceAfterPurchase == openingBalance - quote!.TotalUsd,
			"战中完整编组必须按已解锁组件一次性部署，逐项记入共享账本并准确扣款。");
		Assert(world.TryCommitBudgetBatteryPurchase(purchaseRequestId, quote!,
			out IReadOnlyList<Unit> replay, out alreadyCommitted, out reason) && alreadyCommitted
			&& replay.Select(unit => unit.Id).OrderBy(id => id).SequenceEqual(deployed.Select(unit => unit.Id).OrderBy(id => id))
			&& world.Units.Count == unitCountBefore + deployed.Count,
			"战中编组购买重放必须返回同一批单位，不得重复部署或扣款。");
		Console.WriteLine($"TECHTREE-TRM03-BATTLE-BATTERY: package={packageEntry.Identity.Id}@{packageEntry.Identity.Version}; "
			+ $"research={string.Join(',', researchNodeIds)}; battery={battery.Id}; components={deployed.Count}; "
			+ $"cost={quote!.TotalUsd}; balance={openingBalance}->{balanceAfterPurchase}; idempotent=true; PASS");
	}

	private static void VerifyAiGroundProcurement(BudgetScenarioPackageEntry packageEntry,
		Faction playerFaction, SimulationContentCatalog catalog)
	{
		string reason;
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		template.Rules.PlayerFaction = playerFaction;
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		BudgetTechnologyTreeRules technology = template.Rules.TechnologyTree
			?? throw new InvalidOperationException("AI采购回归需要正式包科技树规则。" );
		technology.AiResearchBudgetFraction = 0.25;
		technology.AiProcurementBudgetFraction = 0.65;
		technology.Nodes.Single(node => node.Id == "attack-aviation-modern").ResearchDurationSeconds = 0.05;
		technology.Nodes.Single(node => node.Id == "air-defense-point-defense").ResearchDurationSeconds = 0.05;
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out reason) && candidate is not null,
			$"加速Core回归必须从正式科技树包的隔离副本创建战局：{reason}");
		SimulationWorld world = candidate!;
		Faction aiFaction = playerFaction == Faction.Defender ? Faction.Attacker : Faction.Defender;
		Assert(world.StartFreeBattle(out reason), $"{aiFaction} AI 采购回归必须正常开战：{reason}");
		world.Update(0.05);
		BudgetTechnologyFactionSnapshot researching = world.GetBudgetTechnologyFactionSnapshot(aiFaction)
			?? throw new InvalidOperationException("缺少AI科技树状态快照。" );
		Assert(researching.ActiveNodeId == "attack-aviation-modern"
			&& !world.GetBudgetLedgerSnapshot().Any(entry => entry.Faction == aiFaction
				&& entry.Kind is BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.AircraftOrder),
			$"没有有效打击机时，AI应先付费解锁具备传感器的攻击航空，不能提前采购：{researching.ActiveNodeId}");

		for (int step = 0; step < 20 && !world.GetBudgetLedgerSnapshot().Any(entry =>
			entry.Faction == aiFaction && entry.Kind == BudgetLedgerEntryKind.Purchase
				&& entry.RequestId.StartsWith("ai-ground-", StringComparison.Ordinal)); step++)
			world.Update(0.05);

		BudgetLedgerEntry purchase = world.GetBudgetLedgerSnapshot()
			.SingleOrDefault(entry => entry.Faction == aiFaction
				&& entry.Kind == BudgetLedgerEntryKind.Purchase
				&& entry.RequestId.StartsWith("ai-ground-", StringComparison.Ordinal))
			?? throw new InvalidOperationException($"{aiFaction} AI 完成研发后未使用共享账本购买地面防空单位。" );
		BudgetTechnologyFactionSnapshot completed = world.GetBudgetTechnologyFactionSnapshot(aiFaction)
			?? throw new InvalidOperationException("AI采购后缺少科技树状态快照。" );
		BudgetLedgerEntry[] aiLedgerEntries = world.GetBudgetLedgerSnapshot()
			.Where(entry => entry.Faction == aiFaction).ToArray();
		long aiResearchSpendUsd = aiLedgerEntries
			.Where(entry => entry.Kind == BudgetLedgerEntryKind.Research)
			.Sum(entry => entry.AmountUsd);
		long aiProcurementSpendUsd = aiLedgerEntries
			.Where(entry => entry.Kind is BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.AircraftOrder)
			.Sum(entry => entry.AmountUsd)
			- aiLedgerEntries.Where(entry => entry.Kind is BudgetLedgerEntryKind.Refund
				or BudgetLedgerEntryKind.AircraftOrderRefund).Sum(entry => entry.AmountUsd);
		long aiResearchBudgetCapUsd = (long)Math.Floor(
			StartingFundsUsd * technology.AiResearchBudgetFraction);
		long aiProcurementBudgetCapUsd = (long)Math.Floor(
			StartingFundsUsd * technology.AiProcurementBudgetFraction);
		Unit purchasedUnit = purchase.Units.Select(snapshot => world.GetUnit(snapshot.UnitId))
			.Single(unit => unit is not null)!;
		bool hasAiBalance = world.TryGetBudgetBalance(aiFaction, out long aiBalance, out reason);
		bool hasPlayerBalance = world.TryGetBudgetBalance(playerFaction, out long playerBalance, out reason);
		BudgetMatchRules rules = world.ActiveBudgetRules
			?? throw new InvalidOperationException("AI采购战局缺少Core预算规则。" );
		Faction protectedAssetVictoryFaction = playerFaction;
		bool isNearOwnObjective = rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == protectedAssetVictoryFaction).Conditions
			.Where(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset)
			.SelectMany(objective => world.GetBudgetLedgerSnapshot()
				.Where(entry => entry.Kind == BudgetLedgerEntryKind.ScenarioGrant
					&& entry.RequestId == objective.AssetRequestId)
				.SelectMany(entry => entry.Units)
				.Select(snapshot => world.GetUnit(snapshot.UnitId)))
			.Any(asset => asset is not null && asset.Faction == aiFaction
				&& SquareDistanceKmForTest(asset.X, asset.Y, purchasedUnit.X, purchasedUnit.Y) <= 18.1 * 18.1);
		bool isInOwnDeploymentZone = rules.DeploymentZones.Any(zone => zone.Faction == aiFaction
			&& purchasedUnit.X >= zone.MinimumXKm && purchasedUnit.X <= zone.MaximumXKm
			&& purchasedUnit.Y >= zone.MinimumYKm && purchasedUnit.Y <= zone.MaximumYKm);
		double nearestOwnObjectiveDistanceKm = rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == protectedAssetVictoryFaction).Conditions
			.Where(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset)
			.SelectMany(objective => world.GetBudgetLedgerSnapshot()
				.Where(entry => entry.Kind == BudgetLedgerEntryKind.ScenarioGrant
					&& entry.RequestId == objective.AssetRequestId)
				.SelectMany(entry => entry.Units)
				.Select(snapshot => world.GetUnit(snapshot.UnitId)))
			.Where(asset => asset is not null && asset.Faction == aiFaction)
			.Select(asset => Math.Sqrt(SquareDistanceKmForTest(asset!.X, asset.Y,
				purchasedUnit.X, purchasedUnit.Y)))
			.DefaultIfEmpty(double.PositiveInfinity)
			.Min();
		Assert(completed.CompletedNodeIds.Contains("air-defense-point-defense", StringComparer.OrdinalIgnoreCase)
			&& purchasedUnit.Faction == aiFaction && purchasedUnit.IsAlive
			&& (purchasedUnit.Definition.AirDefenseRole is AirDefenseComponentRole.IntegratedFireUnit
				or AirDefenseComponentRole.AutonomousFireUnit)
			&& purchase.AmountUsd > 0 && purchase.AssetValueUsd == purchase.AmountUsd
			&& hasAiBalance && aiBalance == StartingFundsUsd - aiResearchSpendUsd - aiProcurementSpendUsd
			&& aiResearchSpendUsd >= 26_000_000 && aiResearchSpendUsd <= aiResearchBudgetCapUsd
			&& aiProcurementSpendUsd >= purchase.AmountUsd
			&& aiProcurementSpendUsd <= aiProcurementBudgetCapUsd
			&& aiLedgerEntries.Where(entry => entry.Kind is BudgetLedgerEntryKind.Purchase
				or BudgetLedgerEntryKind.AircraftOrder).All(entry => entry.AmountUsd > 0
				&& (entry.Kind != BudgetLedgerEntryKind.Purchase || entry.AssetValueUsd == entry.AmountUsd))
			&& aiResearchSpendUsd + aiProcurementSpendUsd <= StartingFundsUsd * 90 / 100
			&& hasPlayerBalance && playerBalance == StartingFundsUsd
			&& isNearOwnObjective && isInOwnDeploymentZone,
			$"AI增援必须在完成付费研发后，按统一资产估值/预算/领土规则部署于本方目标附近；"
			+ $"nodeComplete={completed.CompletedNodeIds.Contains("air-defense-point-defense", StringComparer.OrdinalIgnoreCase)};"
			+ $" faction={purchasedUnit.Faction}; alive={purchasedUnit.IsAlive}; role={purchasedUnit.Definition.AirDefenseRole};"
			+ $" purchase={purchase.AmountUsd}/{purchase.AssetValueUsd}; balance={aiBalance}; playerBalance={playerBalance};"
			+ $" researchSpend={aiResearchSpendUsd}; procurementSpend={aiProcurementSpendUsd};"
			+ $" researchCap={aiResearchBudgetCapUsd}; procurementCap={aiProcurementBudgetCapUsd};"
			+ $" combinedSpend={aiResearchSpendUsd + aiProcurementSpendUsd}; combinedCap={StartingFundsUsd * 90 / 100};"
			+ $" nearestOwnObjectiveKm={nearestOwnObjectiveDistanceKm}; near={isNearOwnObjective}; zone={isInOwnDeploymentZone}; {reason}");
		Assert(!world.TryGetBudgetPurchaseQuote(purchasedUnit.Definition.Id, aiFaction,
			purchasedUnit.X, purchasedUnit.Y, null, out _, out reason)
			&& reason.Contains("玩家阵营", StringComparison.Ordinal),
			"AI内部权限不得扩宽科技树战中公开采购API，玩家仍不能替敌方报价购买。" );

		SavedGameState purchaseSave = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("AI地面增援状态无法序列化。" );
		SimulationWorld restored = new(seed: 19801034, catalog: catalog) { Mode = GameMode.FreeBattle };
		Assert(restored.ImportState(purchaseSave, out reason)
			&& restored.GetUnit(purchasedUnit.Id)?.Definition.Id == purchasedUnit.Definition.Id
			&& restored.GetBudgetLedgerSnapshot().Any(entry => entry.RequestId == purchase.RequestId
				&& entry.Kind == BudgetLedgerEntryKind.Purchase && entry.AmountUsd == purchase.AmountUsd)
			&& restored.TryGetBudgetBalance(aiFaction, out long restoredAiBalance, out reason)
			&& restoredAiBalance == aiBalance,
			$"AI真实采购、单位、阵营账本和余额必须从同一运行存档恢复：{reason}");

		VerifyAiAircraftProcurement(packageEntry, playerFaction, catalog);
	}

	private static void VerifyAiAircraftProcurement(BudgetScenarioPackageEntry packageEntry,
		Faction playerFaction, SimulationContentCatalog catalog)
	{
		if (playerFaction == Faction.Attacker)
		{
			VerifyAiDefenderResponseToPlayerSortie(packageEntry, catalog);
			VerifyPlayerAttackerManualStrikeAgainstAiDefense(packageEntry, catalog);
			VerifyPlayerAttackerManualThreeObjectiveVictoryAgainstAiDefense(packageEntry, catalog);
		}

		string reason;
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		template.Rules.PlayerFaction = playerFaction;
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		BudgetTechnologyTreeRules technology = template.Rules.TechnologyTree
			?? throw new InvalidOperationException("AI航空采购回归需要正式包科技树规则。");
		technology.AiResearchBudgetFraction = 0.15;
		technology.AiProcurementBudgetFraction = 0.75;
		technology.AircraftProductionSeconds = 1.0;
		technology.AirportParkingCapacity = 4;
		BudgetTechnologyNode attackAviation = technology.Nodes.Single(node => node.Id == "attack-aviation-modern");
		attackAviation.ResearchDurationSeconds = SimulationWorld.FixedSimulationStepSeconds;
		foreach (BudgetScenarioObjectiveSet objectiveSet in template.Rules.MissionObjectiveSets)
		{
			BudgetScenarioObjective firstObjective = objectiveSet.Conditions[0];
			objectiveSet.Conditions.Clear();
			objectiveSet.Conditions.Add(firstObjective);
		}

		Faction aiFaction = playerFaction == Faction.Defender ? Faction.Attacker : Faction.Defender;
		BudgetScenarioTemplate? airDefenseResponseTemplate = null;
		HashSet<string> technologyUnlockedAircraftIds = technology.Nodes
			.SelectMany(node => node.UnlockUnitDefinitionIds)
			.Where(id => catalog.TryGetUnit(id, out UnitDefinition definition)
				&& definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);
		HashSet<string> initialOnlyAircraftIds = technology.Factions
			.SelectMany(setup => setup.InitiallyUnlockedUnitDefinitionIds)
			.Where(id => catalog.TryGetUnit(id, out UnitDefinition definition)
				&& definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter
				&& !technologyUnlockedAircraftIds.Contains(id))
			.ToHashSet(StringComparer.OrdinalIgnoreCase);
		foreach (BudgetFactionTechnologySetup setup in technology.Factions)
			setup.InitiallyUnlockedUnitDefinitionIds.RemoveAll(initialOnlyAircraftIds.Contains);
		template.Rules.AllowedUnitDefinitionIds.RemoveAll(initialOnlyAircraftIds.Contains);
		BudgetFactionTechnologySetup aiSetup = technology.Factions.Single(setup => setup.Faction == aiFaction);
		aiSetup.InitiallyUnlockedUnitDefinitionIds.RemoveAll(id =>
			catalog.TryGetUnit(id, out UnitDefinition definition)
			&& definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter);
		aiSetup.InitiallyUnlockedWeaponDefinitionIds.RemoveAll(id =>
			catalog.TryGetWeapon(id, out WeaponDefinition weapon)
			&& weapon.Role is WeaponRole.AirToGround or WeaponRole.AntiRadiation
				or WeaponRole.AntiShip or WeaponRole.Ballistic);
		if (aiFaction == Faction.Attacker)
		{
			CompactTechnologyTreeAirDefenseTestLayout(template);
			airDefenseResponseTemplate = JsonSerializer.Deserialize<BudgetScenarioTemplate>(
				JsonSerializer.Serialize(template))
				?? throw new InvalidOperationException("科技树 AI 防空响应场景副本无法复制。");
			template.InitialAssets.RemoveAll(asset => asset.RequestId is "defender-hawk" or "defender-gepard");
		}
		if (airDefenseResponseTemplate is not null)
			VerifyAiAirDefenseResponse(airDefenseResponseTemplate, catalog);

		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out reason) && candidate is not null,
			$"AI航空订单回归必须从正式科技树包的隔离副本创建战局：{reason}");
		SimulationWorld world = candidate!;
		Assert(world.StartFreeBattle(out reason), $"{aiFaction} AI航空采购回归必须正常开战：{reason}");

		BudgetAircraftOrderSnapshot? pendingOrder = null;
		for (int step = 0; step < 120; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			pendingOrder = world.GetBudgetAircraftOrderSnapshots().SingleOrDefault(order =>
				order.Faction == aiFaction && order.RequestId.StartsWith("ai-air-", StringComparison.Ordinal));
			if (pendingOrder is not null)
				break;
		}

		BudgetTechnologyFactionSnapshot aiTechnology = world.GetBudgetTechnologyFactionSnapshot(aiFaction)
			?? throw new InvalidOperationException("AI航空采购后缺少科技树状态快照。");
		Assert(pendingOrder is not null
			&& aiTechnology.CompletedNodeIds.Contains("attack-aviation-modern", StringComparer.OrdinalIgnoreCase)
			&& aiTechnology.ActiveNodeId is null
			&& pendingOrder.Status == BudgetAircraftOrderStatus.Pending
			&& attackAviation.UnlockUnitDefinitionIds.Contains(pendingOrder.DefinitionId, StringComparer.OrdinalIgnoreCase)
			&& pendingOrder.CostUsd > 0
			&& pendingOrder.InitialLoadout.Any(entry =>
				attackAviation.UnlockWeaponDefinitionIds.Contains(entry.WeaponId, StringComparer.OrdinalIgnoreCase)
				&& catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
				&& weapon.Role is WeaponRole.AirToGround or WeaponRole.AntiRadiation
					or WeaponRole.AntiShip or WeaponRole.Ballistic),
			$"AI必须先完成实际打击航空研发，再用新解锁机型/武器提交付费机场订单；node={aiTechnology.ActiveNodeId}; orders={world.GetBudgetAircraftOrderSnapshots().Count}; {reason}");
		BudgetAircraftOrderSnapshot order = pendingOrder!;
		IReadOnlyList<BudgetAircraftProductionAirportSnapshot> airportSnapshots =
			world.GetBudgetAircraftProductionAirportSnapshots(aiFaction);
		BudgetAircraftProductionAirportSnapshot airportSnapshot = airportSnapshots.Single(snapshot =>
			snapshot.AirportUnitId == order.AirportUnitId);
		Assert(airportSnapshot.IsAvailable && airportSnapshot.OccupiedParkingSlots == 1
			&& airportSnapshot.ParkingCapacity == 4
			&& world.GetBudgetLedgerSnapshot().Count(entry => entry.RequestId == order.RequestId
				&& entry.Kind == BudgetLedgerEntryKind.AircraftOrder && entry.AmountUsd == order.CostUsd) == 1,
			"AI航空订单必须通过有效机场容量和共享账本交易，不得生成免费地图飞机。");

		Assert(!world.TryGetBudgetAircraftOrderQuote(order.DefinitionId, aiFaction, order.AirportUnitId,
			order.InitialLoadout, out _, out reason)
			&& reason.Contains("玩家阵营", StringComparison.Ordinal),
			"AI航空采购内部权限不得开放公开敌方报价API。");
		Assert(world.TryGetBudgetTechnologyAiAircraftOrderQuote(order.DefinitionId, aiFaction,
			order.AirportUnitId, order.InitialLoadout, out BudgetPurchaseQuote? aiQuote, out reason)
			&& aiQuote is not null && aiQuote.TotalUsd == order.CostUsd, reason);
		int ledgerCountBeforeSpoof = world.GetBudgetLedgerSnapshot().Count;
		Assert(world.TryGetBudgetBalance(aiFaction, out long balanceBeforeSpoof, out reason), reason);
		Assert(!world.TryCommitBudgetAircraftOrder("test.public-ai-aircraft-spoof", aiQuote!,
			out _, out reason) && reason.Contains("玩家阵营", StringComparison.Ordinal)
			&& world.GetBudgetLedgerSnapshot().Count == ledgerCountBeforeSpoof
			&& world.TryGetBudgetBalance(aiFaction, out long balanceAfterSpoof, out reason)
			&& balanceAfterSpoof == balanceBeforeSpoof,
			"持有有效Core报价也不能经公开提交入口代替敌方航空AI下单或改变账本/余额。");

		SavedGameState pendingSave = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("AI待生产航空订单无法序列化。");
		SimulationWorld restored = new(seed: 19801035, catalog: catalog) { Mode = GameMode.FreeBattle };
		Assert(restored.ImportState(pendingSave, out reason), reason);
		BudgetAircraftOrderSnapshot restoredPendingOrder = restored.GetBudgetAircraftOrderSnapshots()
			.Single(snapshot => snapshot.RequestId == order.RequestId);
		bool hasRestoredBalance = restored.TryGetBudgetBalance(aiFaction, out long restoredBalance, out reason);
		Assert(restoredPendingOrder.Status == BudgetAircraftOrderStatus.Pending
			&& restoredPendingOrder.FulfilledUnitId is null
			&& restored.GetBudgetAircraftOrderSnapshots().Count(snapshot => snapshot.Faction == aiFaction
				&& snapshot.RequestId.StartsWith("ai-air-", StringComparison.Ordinal)) == 1
			&& hasRestoredBalance
			&& restoredBalance == balanceBeforeSpoof,
			$"AI待产飞机和已扣预算必须按唯一订单在存档恢复后保持等待状态：{reason}");

		for (int step = 0; step < 80
			&& restored.GetBudgetAircraftOrderSnapshots().Single(snapshot => snapshot.RequestId == order.RequestId).Status
				== BudgetAircraftOrderStatus.Pending; step++)
		{
			restored.Update(SimulationWorld.FixedSimulationStepSeconds);
		}
		BudgetAircraftOrderSnapshot fulfilledOrder = restored.GetBudgetAircraftOrderSnapshots()
			.Single(snapshot => snapshot.RequestId == order.RequestId);
		Unit aircraft = restored.GetUnit(fulfilledOrder.FulfilledUnitId ?? 0)
			?? throw new InvalidOperationException("AI机场订单已履约但没有真实航空实体。");
		Unit airport = restored.GetUnit(order.AirportUnitId)
			?? throw new InvalidOperationException("AI航空订单的来源机场在存档恢复后丢失。");
		Assert(fulfilledOrder.Status == BudgetAircraftOrderStatus.Fulfilled
			&& aircraft.Faction == aiFaction && aircraft.Definition.Id == order.DefinitionId
			&& aircraft.AircraftProductionOrderRequestId == order.RequestId
			&& aircraft.HomeAirportId == airport.Id
			&& aircraft.AircraftPhysics.GroundAirportId == airport.Id
			&& aircraft.AircraftPhysics.GroundState == AircraftGroundState.TakeoffRoll
			&& restored.GetBudgetLedgerSnapshot().Count(entry => entry.RelatedRequestId == order.RequestId
				&& entry.Kind == BudgetLedgerEntryKind.AircraftOrderFulfillment) == 1
			&& restored.TryGetBudgetBalance(aiFaction, out long fulfilledBalance, out reason)
			&& fulfilledBalance == restoredBalance
			&& !restored.Projectiles.Any(projectile => projectile.SourceUnitId == aircraft.Id),
			$"生产完成必须只履约一次并进入既有固定步起飞；尚未离地时不能从跑道发射武器："
			+ $"status={fulfilledOrder.Status}; faction={aircraft.Faction}; definition={aircraft.Definition.Id};"
			+ $" order={aircraft.AircraftProductionOrderRequestId}; homeAirport={aircraft.HomeAirportId};"
			+ $" groundAirport={aircraft.AircraftPhysics.GroundAirportId}; groundState={aircraft.AircraftPhysics.GroundState};"
			+ $" fulfillmentEvents={restored.GetBudgetLedgerSnapshot().Count(entry => entry.RelatedRequestId == order.RequestId
				&& entry.Kind == BudgetLedgerEntryKind.AircraftOrderFulfillment)};"
			+ $" prematureProjectiles={restored.Projectiles.Count(projectile => projectile.SourceUnitId == aircraft.Id)}; {reason}");

		for (int step = 0; step < 1200
			&& aircraft.AircraftPhysics.GroundState != AircraftGroundState.Airborne; step++)
		{
			restored.Update(SimulationWorld.FixedSimulationStepSeconds);
		}
		Assert(aircraft.AircraftPhysics.GroundState == AircraftGroundState.Airborne
			&& (aircraft.X != airport.X || aircraft.Y != airport.Y)
			&& string.IsNullOrEmpty(restored.Outcome),
			$"AI生产飞机必须通过真实跑道滑跑和固定步物理离地，而非直接设置空中坐标；state={aircraft.AircraftPhysics.GroundState}; speed={aircraft.AircraftPhysics.SpeedKph:0.##}kph。");

		UnitMissionTaskState patrolTask = aircraft.MissionTask
			?? throw new InvalidOperationException("AI攻击航空单位离开跑道后没有获得Core任务状态。" );
		BudgetDeploymentZone opposingZone = template.Rules.DeploymentZones.Single(zone => zone.Faction == playerFaction);
		double expectedCenterXKm = (opposingZone.MinimumXKm + opposingZone.MaximumXKm) * 0.5;
		double expectedCenterYKm = (opposingZone.MinimumYKm + opposingZone.MaximumYKm) * 0.5;
		double expectedRadiusKm = Math.Min(opposingZone.MaximumXKm - opposingZone.MinimumXKm,
			opposingZone.MaximumYKm - opposingZone.MinimumYKm) * 0.30;
		string missionPrefix = $"ai-air-mission-{(int)aiFaction}-";
		int assignedStrikeMissionCount = restored.Units.Count(unit => unit.Id != aircraft.Id
			&& unit.Faction == aiFaction && unit.MissionTask is { Status: UnitMissionTaskStatus.Active } task
			&& task.TaskId.StartsWith(missionPrefix, StringComparison.Ordinal));
		Unit[] assignedStrikeAircraft = restored.Units.Where(unit => unit.IsAlive
			&& unit.Faction == aiFaction && unit.IsAirUnit
			&& unit.MissionTask is { Status: UnitMissionTaskStatus.Active,
				AreaPatrolPattern: AreaPatrolPattern.ForwardLawnmowerSweep } task
			&& task.TaskId.StartsWith(missionPrefix, StringComparison.Ordinal)
			&& Math.Abs(task.WaypointXKm - expectedCenterXKm) <= 1e-6
			&& Math.Abs(task.WaypointYKm - expectedCenterYKm) <= 1e-6
			&& Math.Abs(task.PatrolRadiusKm - expectedRadiusKm) <= 1e-6)
			.OrderBy(unit => unit.Id).ToArray();
		int expectedLaneCount = Math.Min(UnitMissionTaskState.ForwardLawnmowerSearchRowCount,
			assignedStrikeAircraft.Length);
		int expectedLaneIndex = Array.FindIndex(assignedStrikeAircraft,
			candidateAircraft => candidateAircraft.Id == aircraft.Id) % expectedLaneCount;
		int selectedSearchRowOrdinal = UnitMissionTaskState.GetForwardLawnmowerRowOrdinalNearestToCenter(
			expectedLaneIndex, expectedLaneCount);
		int selectedSearchRow = UnitMissionTaskState.GetForwardLawnmowerRowIndex(
			selectedSearchRowOrdinal, expectedLaneIndex, expectedLaneCount);
		int selectedSearchRowFirstLeg = selectedSearchRowOrdinal * 2;
		int oppositeSearchLeg = selectedSearchRowFirstLeg + 1;
		(double expectedFirstLegXKm, double expectedFirstLegYKm) =
			(patrolTask with { PatrolLegIndex = selectedSearchRowFirstLeg }).GetActiveWaypoint();
		(double expectedOppositeLegXKm, double expectedOppositeLegYKm) =
			(patrolTask with { PatrolLegIndex = oppositeSearchLeg }).GetActiveWaypoint();
		double firstLegDistanceKm = restored.MeasureSurfaceDistanceKm(aircraft.X, aircraft.Y,
			expectedFirstLegXKm, expectedFirstLegYKm);
		double oppositeLegDistanceKm = restored.MeasureSurfaceDistanceKm(aircraft.X, aircraft.Y,
			expectedOppositeLegXKm, expectedOppositeLegYKm);
		int expectedPatrolLegIndex = firstLegDistanceKm <= oppositeLegDistanceKm + 1e-9
			? selectedSearchRowFirstLeg : oppositeSearchLeg;
		Assert(patrolTask.Kind == UnitMissionTaskKind.PatrolWithinArea
			&& patrolTask.Status == UnitMissionTaskStatus.Active
			&& patrolTask.AreaPatrolPattern == AreaPatrolPattern.ForwardLawnmowerSweep
			&& patrolTask.TaskId == $"ai-air-mission-{(int)aiFaction}-{aircraft.Id}"
			&& Math.Abs(patrolTask.WaypointXKm - expectedCenterXKm) < 1e-9
			&& Math.Abs(patrolTask.WaypointYKm - expectedCenterYKm) < 1e-9
			&& Math.Abs(patrolTask.PatrolRadiusKm - expectedRadiusKm) < 1e-9
			&& patrolTask.PatrolLaneIndex == expectedLaneIndex
			&& patrolTask.PatrolLaneCount == expectedLaneCount
			&& patrolTask.PatrolLegIndex == expectedPatrolLegIndex
			&& !restored.Projectiles.Any(projectile => projectile.SourceUnitId == aircraft.Id),
			$"AI攻击任务必须只使用公开对方部署区生成可存档巡逻区域，并从分配搜索行中离本机最近的航点开始；"
			+ $"不能注入目标实体坐标或在地面/无授权航迹时开火。pattern={patrolTask.AreaPatrolPattern};"
			+ $"missionSlot={assignedStrikeMissionCount};lane={patrolTask.PatrolLaneIndex + 1}/{patrolTask.PatrolLaneCount};"
			+ $"row={selectedSearchRow};expectedLeg={expectedPatrolLegIndex};"
			+ $"actualLeg={patrolTask.PatrolLegIndex};firstLegDistance={firstLegDistanceKm:R};"
			+ $"oppositeLegDistance={oppositeLegDistanceKm:R}");
		UnitMissionTaskState[] searchWaypoints = Enumerable.Range(0,
			patrolTask.GetActiveWaypointCount())
			.Select(index => patrolTask with { PatrolLegIndex = index }).ToArray();
		int searchRowCount = searchWaypoints.Length / 2;
		int[] assignedRows = Enumerable.Range(0, searchRowCount)
			.Select(ordinal => UnitMissionTaskState.GetForwardLawnmowerRowIndex(ordinal,
				patrolTask.PatrolLaneIndex, patrolTask.PatrolLaneCount)).ToArray();
		double[] rowYCoordinatesKm = Enumerable.Range(0, searchRowCount).Select(ordinal =>
			(patrolTask with { PatrolLegIndex = ordinal * 2 }).GetActiveWaypoint().YKm).ToArray();
		double maximumRowSpacingKm = rowYCoordinatesKm.Length < 2 ? 0.0
			: rowYCoordinatesKm.Zip(rowYCoordinatesKm.Skip(1),
				(firstRowYKm, secondRowYKm) => Math.Abs(firstRowYKm - secondRowYKm)).Max();
		bool allWaypointsWithinSearchCircle = searchWaypoints.All(task =>
		{
			(double xKm, double yKm) = task.GetActiveWaypoint();
			double dxKm = xKm - patrolTask.WaypointXKm;
			double dyKm = yKm - patrolTask.WaypointYKm;
			return dxKm * dxKm + dyKm * dyKm <= patrolTask.PatrolRadiusKm * patrolTask.PatrolRadiusKm + 1e-8;
		});
		bool eachRowSpansItsPublicCircleChord = Enumerable.Range(0, searchRowCount).All(ordinal =>
		{
			(double x1Km, double y1Km) = (patrolTask with { PatrolLegIndex = ordinal * 2 }).GetActiveWaypoint();
			(double x2Km, double y2Km) = (patrolTask with { PatrolLegIndex = ordinal * 2 + 1 }).GetActiveWaypoint();
			double normalizedRow = assignedRows[ordinal]
				/ (double)(UnitMissionTaskState.ForwardLawnmowerSearchRowCount - 1);
			double expectedYOffsetKm = (normalizedRow * 2.0 - 1.0) * patrolTask.PatrolRadiusKm;
			double expectedHalfWidthKm = Math.Sqrt(Math.Max(0.0,
				patrolTask.PatrolRadiusKm * patrolTask.PatrolRadiusKm - expectedYOffsetKm * expectedYOffsetKm));
			bool firstIsEast = (ordinal & 1) != 0;
			double expectedFirstXKm = patrolTask.WaypointXKm + (firstIsEast ? expectedHalfWidthKm : -expectedHalfWidthKm);
			double expectedSecondXKm = patrolTask.WaypointXKm + (firstIsEast ? -expectedHalfWidthKm : expectedHalfWidthKm);
			return Math.Abs(y1Km - y2Km) <= 1e-9
				&& Math.Abs(y1Km - (patrolTask.WaypointYKm + expectedYOffsetKm)) <= 1e-8
				&& Math.Abs(x1Km - expectedFirstXKm) <= 1e-8
				&& Math.Abs(x2Km - expectedSecondXKm) <= 1e-8;
		});
		double baseSearchRowSpacingKm = patrolTask.PatrolRadiusKm * 2.0
			/ (UnitMissionTaskState.ForwardLawnmowerSearchRowCount - 1);
		Assert(searchWaypoints.Length == searchRowCount * 2
			&& assignedRows.Distinct().Count() == assignedRows.Length
			&& maximumRowSpacingKm <= baseSearchRowSpacingKm * (patrolTask.PatrolLaneCount + 1) + 1e-8
			&& allWaypointsWithinSearchCircle && eachRowSpansItsPublicCircleChord,
			$"攻击机分区搜索航线必须以部署区几何生成平行往复式覆盖，且不重扫重复行或拉大队形搜索间隙："
			+ $"rows={searchRowCount}; waypoints={searchWaypoints.Length}; maxRowSpacing={maximumRowSpacingKm:R}km; "
			+ $"allInside={allWaypointsWithinSearchCircle}; eachChord={eachRowSpansItsPublicCircleChord}; "
			+ $"lane={patrolTask.PatrolLaneIndex + 1}/{patrolTask.PatrolLaneCount}");

		SavedGameState patrolTaskSave = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(restored.ExportState()))
			?? throw new InvalidOperationException("AI机场起飞后的巡逻任务无法序列化。" );
		SimulationWorld patrolTaskRestored = new(seed: 19801036, catalog: catalog) { Mode = GameMode.FreeBattle };
		Assert(patrolTaskRestored.ImportState(patrolTaskSave, out reason),
			$"AI飞机的有效区域任务必须随运行存档恢复：{reason}");
		Unit restoredMissionAircraft = patrolTaskRestored.GetUnit(aircraft.Id)
			?? throw new InvalidOperationException("AI区域巡逻存档恢复后缺少航空单位。" );
		UnitMissionTaskState restoredPatrolTask = restoredMissionAircraft.MissionTask
			?? throw new InvalidOperationException("AI区域巡逻存档恢复后缺少任务所有权。" );
		(double activeWaypointXKm, double activeWaypointYKm) = restoredPatrolTask.GetActiveWaypoint();
		double distanceBeforePatrolStepKm = patrolTaskRestored.MeasureSurfaceDistanceKm(
			restoredMissionAircraft.X, restoredMissionAircraft.Y, activeWaypointXKm, activeWaypointYKm);
		double xBeforePatrolStepKm = restoredMissionAircraft.X;
		double yBeforePatrolStepKm = restoredMissionAircraft.Y;
		double fuelBeforePatrolStepKg = restoredMissionAircraft.AircraftPhysics.FuelMassKg;
		for (int step = 0; step < 200; step++)
			patrolTaskRestored.Update(SimulationWorld.FixedSimulationStepSeconds);
		double distanceAfterPatrolStepKm = patrolTaskRestored.MeasureSurfaceDistanceKm(
			restoredMissionAircraft.X, restoredMissionAircraft.Y, activeWaypointXKm, activeWaypointYKm);
		Assert(restoredPatrolTask.Kind == UnitMissionTaskKind.PatrolWithinArea
			&& restoredPatrolTask.Status == UnitMissionTaskStatus.Active
			&& restoredPatrolTask.AreaPatrolPattern == AreaPatrolPattern.ForwardLawnmowerSweep
			&& restoredPatrolTask.TaskId == patrolTask.TaskId
			&& restoredPatrolTask.PatrolLegIndex == patrolTask.PatrolLegIndex
			&& restoredMissionAircraft.AircraftPhysics.GroundState == AircraftGroundState.Airborne
			&& (restoredMissionAircraft.X != xBeforePatrolStepKm || restoredMissionAircraft.Y != yBeforePatrolStepKm)
			&& double.IsFinite(distanceAfterPatrolStepKm) && distanceAfterPatrolStepKm < distanceBeforePatrolStepKm
			&& restoredMissionAircraft.AircraftPhysics.FuelMassKg < fuelBeforePatrolStepKg,
			"AI航空巡逻必须在运行态存档恢复后继续用固定步飞行动力学接近任务航点，不能瞬移或丢失任务。" );
		if (aiFaction == Faction.Attacker)
		{
			BudgetScenarioObjective strikeObjective = template.Rules.MissionObjectiveSets
				.Single(set => set.VictoryFaction == aiFaction).Conditions.Single();
			BudgetLedgerEntry strikeTargetGrant = patrolTaskRestored.GetBudgetLedgerSnapshot()
				.Single(entry => entry.RequestId == strikeObjective.AssetRequestId);
			Unit strikeTarget = patrolTaskRestored.GetUnit(strikeTargetGrant.Units.Single().UnitId)
				?? throw new InvalidOperationException("AI攻击任务的正式目标在Core世界中不存在。");
			bool targetFireControlTrackObserved = false;
			RadarContact targetSensorContact = default;
			List<string> targetSearchTrace = new();
			for (int step = 0; step < 12000 && !targetFireControlTrackObserved; step++)
			{
				patrolTaskRestored.Update(SimulationWorld.FixedSimulationStepSeconds);
				targetSensorContact = patrolTaskRestored.GetRadarContacts(restoredMissionAircraft)
					.FirstOrDefault(contact => contact.UnitId == strikeTarget.Id);
				targetFireControlTrackObserved = targetSensorContact.UnitId == strikeTarget.Id
					&& targetSensorContact.Detail == RadarContactDetail.Identified
					&& (targetSensorContact.Sources.HasFlag(TacticalTrackSource.Radar)
						|| targetSensorContact.Sources.HasFlag(TacticalTrackSource.ElectroOptical))
					&& !targetSensorContact.IsPassiveSensorContact;
				if (!targetFireControlTrackObserved && (step + 1) % 2000 == 0)
				{
					string contacts = string.Join(',', patrolTaskRestored.GetRadarContacts(restoredMissionAircraft)
						.Select(contact => $"{contact.UnitId}:{contact.Classification}/{contact.Detail}/{contact.Sources}@{contact.RangeKm:R}km"));
					string groundStores = string.Join(',', restoredMissionAircraft.Loadout
						.Where(mounted => mounted.Definition.Role is WeaponRole.AirToGround or WeaponRole.AntiRadiation)
						.Select(mounted => mounted.Definition.Id + ':' + mounted.RemainingCount));
					targetSearchTrace.Add($"step={step + 1}; pos={restoredMissionAircraft.X:R}/{restoredMissionAircraft.Y:R}; "
						+ $"heading={restoredMissionAircraft.HeadingDegrees:R}; range={patrolTaskRestored.MeasureSurfaceDistanceKm(restoredMissionAircraft.X, restoredMissionAircraft.Y, strikeTarget.X, strikeTarget.Y):R}; "
						+ $"mode={restoredMissionAircraft.RadarOperatingMode}; emit={restoredMissionAircraft.RadarEmissionEnabled}; "
						+ $"auto={restoredMissionAircraft.AutoControl}; direct={restoredMissionAircraft.DirectFlightControl}; airMission={restoredMissionAircraft.AirMission}; "
						+ $"radarFunctions={restoredMissionAircraft.Definition.EffectiveRadarFunctions}; modality={restoredMissionAircraft.Definition.SensorModality}; "
						+ $"groundRange={SimulationWorld.GetLongestRemainingGroundAttackRangeKm(restoredMissionAircraft):R}; stores={groundStores}; "
						+ $"contacts=[{contacts}]; shots={string.Join(',', patrolTaskRestored.Projectiles.Where(projectile => projectile.SourceUnitId == restoredMissionAircraft.Id)
							.Select(projectile => projectile.Weapon.Id + "->" + projectile.TargetUnitId + ":" + projectile.GuidancePhase))}");
				}
			}
			Assert(targetFireControlTrackObserved
				&& restoredMissionAircraft.MissionTask is UnitMissionTaskState strikePatrol
				&& strikePatrol.Status == UnitMissionTaskStatus.Active
				&& strikePatrol.Kind == UnitMissionTaskKind.PatrolWithinArea
				&& SquareDistanceKmForTest(targetSensorContact.X, targetSensorContact.Y,
					strikePatrol.WaypointXKm, strikePatrol.WaypointYKm)
					<= strikePatrol.PatrolRadiusKm * strikePatrol.PatrolRadiusKm,
				$"AI strike sortie must observe its authored objective through a fresh local Radar/EO fire-control track inside its assigned patrol area; "
				+ $"target={strikeTarget.Definition.Id}; aircraft={restoredMissionAircraft.Definition.Id}; "
				+ $"rangeKm={patrolTaskRestored.MeasureSurfaceDistanceKm(restoredMissionAircraft.X, restoredMissionAircraft.Y, strikeTarget.X, strikeTarget.Y):R}; "
				+ $"track={targetSensorContact.UnitId}/{targetSensorContact.Detail}/{targetSensorContact.Sources}; "
				+ $"mission={restoredMissionAircraft.MissionTask?.Kind}/{restoredMissionAircraft.MissionTask?.Status}; "
				+ $"mode={restoredMissionAircraft.RadarOperatingMode}; emit={restoredMissionAircraft.RadarEmissionEnabled}; "
				+ $"auto={restoredMissionAircraft.AutoControl}; direct={restoredMissionAircraft.DirectFlightControl}; airMission={restoredMissionAircraft.AirMission}; "
				+ $"radarFunctions={restoredMissionAircraft.Definition.EffectiveRadarFunctions}; modality={restoredMissionAircraft.Definition.SensorModality}; "
				+ $"groundRange={SimulationWorld.GetLongestRemainingGroundAttackRangeKm(restoredMissionAircraft):R}; "
				+ $"contacts={string.Join(',', patrolTaskRestored.GetRadarContacts(restoredMissionAircraft).Select(contact => $"{contact.UnitId}:{contact.Classification}/{contact.Detail}/{contact.Sources}@{contact.RangeKm:R}km"))}; "
				+ $"trace={string.Join(" | ", targetSearchTrace)}; {reason}");

			Projectile? strikeProjectile = null;
			for (int step = 0; step < 6000 && strikeProjectile is null; step++)
			{
				patrolTaskRestored.Update(SimulationWorld.FixedSimulationStepSeconds);
				strikeProjectile = patrolTaskRestored.Projectiles.FirstOrDefault(projectile => projectile.IsAlive
					&& projectile.SourceUnitId == restoredMissionAircraft.Id
					&& projectile.TargetUnitId == strikeTarget.Id
					&& projectile.Weapon.Role == WeaponRole.AirToGround);
			}
			Assert(strikeProjectile is not null,
				$"已识别目标仍未形成武器发射：target={strikeTarget.Definition.Id}; "
				+ $"aircraft={restoredMissionAircraft.Definition.Id}; "
				+ $"loadout={string.Join(',', restoredMissionAircraft.Loadout.Select(mounted => mounted.Definition.Id + ':' + mounted.RemainingCount))}; "
				+ $"rangeKm={patrolTaskRestored.MeasureSurfaceDistanceKm(restoredMissionAircraft.X, restoredMissionAircraft.Y, strikeTarget.X, strikeTarget.Y):R}; "
				+ $"radar={restoredMissionAircraft.RadarOperatingMode}/{restoredMissionAircraft.RadarEmissionEnabled}; "
				+ $"intent={restoredMissionAircraft.AutomaticEngagementIntent?.Phase}/{restoredMissionAircraft.AutomaticEngagementIntent?.TargetUnitId}; "
				+ $"projectiles={patrolTaskRestored.Projectiles.Count}; outcome={patrolTaskRestored.Outcome}; {reason}");
		double strikeLaunchRangeFraction = strikeProjectile!.InitialDistanceKm
			/ Math.Max(1e-9, strikeProjectile.Weapon.RangeKm);
		Assert(strikeLaunchRangeFraction <= 0.80 + 1e-9,
			$"自动攻击机必须依据新鲜本机航迹在对地武器较稳妥的射程段发射，且不改变武器射程或命中模型："
			+ $"weapon={strikeProjectile.Weapon.Id}; initialRange={strikeProjectile.InitialDistanceKm:R}km;"
			+ $"weaponRange={strikeProjectile.Weapon.RangeKm:R}km;fraction={strikeLaunchRangeFraction:R}");
		double targetHitPointsBeforeImpact = strikeTarget.HitPoints;
			for (int step = 0; step < 8000 && strikeTarget.HitPoints >= targetHitPointsBeforeImpact; step++)
				patrolTaskRestored.Update(SimulationWorld.FixedSimulationStepSeconds);
				patrolTaskRestored.Update(SimulationWorld.FixedSimulationStepSeconds);
			Assert(strikeTarget.HitPoints < targetHitPointsBeforeImpact || !strikeTarget.IsAlive,
				$"AI实际空地弹药未能命中已由本机Radar/EO火控航迹识别的战略目标：weapon={strikeProjectile!.Weapon.Id}; "
				+ $"targetHp={targetHitPointsBeforeImpact:R}->{strikeTarget.HitPoints:R}; "
				+ $"projectileAlive={strikeProjectile.IsAlive}; outcome={patrolTaskRestored.Outcome}");
			double targetHitPointsAfterFirstStrike = strikeTarget.HitPoints;
			List<string> postStrikeTrace = new();
			for (int step = 0; step < 24000 && strikeTarget.IsAlive
				&& patrolTaskRestored.Outcome is null; step++)
			{
				patrolTaskRestored.Update(SimulationWorld.FixedSimulationStepSeconds);
				if ((step + 1) % 3000 == 0)
				{
					RadarContact contact = patrolTaskRestored.GetRadarContacts(restoredMissionAircraft)
						.FirstOrDefault(candidate => candidate.UnitId == strikeTarget.Id);
					postStrikeTrace.Add($"step={step + 1}; t={patrolTaskRestored.ElapsedSimulationSeconds:R}; "
						+ $"mission={restoredMissionAircraft.AirMission}/{restoredMissionAircraft.MissionTask?.Kind}:{restoredMissionAircraft.MissionTask?.Status}; "
						+ $"fuelKg={restoredMissionAircraft.AircraftPhysics.FuelMassKg:R}; "
						+ $"rangeKm={patrolTaskRestored.MeasureSurfaceDistanceKm(restoredMissionAircraft.X, restoredMissionAircraft.Y, strikeTarget.X, strikeTarget.Y):R}; "
						+ $"intent={restoredMissionAircraft.AutomaticEngagementIntent?.Phase}/{restoredMissionAircraft.AutomaticEngagementIntent?.TargetUnitId}; "
						+ $"contact={contact.UnitId}/{contact.Detail}/{contact.Sources}/age={contact.AgeSeconds:R}; "
						+ $"stores={string.Join('/', restoredMissionAircraft.Loadout.Where(mounted => IsBudgetTechnologyAiStrikeWeaponForTest(mounted.Definition.Role)).Select(mounted => mounted.Definition.Id + '=' + mounted.RemainingCount))}; "
						+ $"pos={restoredMissionAircraft.X:R}/{restoredMissionAircraft.Y:R}/{restoredMissionAircraft.AltitudeKm:R}; "
						+ $"speed={restoredMissionAircraft.AircraftPhysics.SpeedKph:R}; projectiles={patrolTaskRestored.Projectiles.Count(projectile => projectile.SourceUnitId == restoredMissionAircraft.Id && projectile.IsAlive)}");
				}
			}
			Assert(!strikeTarget.IsAlive
				&& patrolTaskRestored.Outcome == "预算作战胜利：进攻方完成关卡目标。",
				$"AI应在同一Core传感器、挂载、采购和毁伤规则下继续执行已授权攻击并完成本场目标；"
				+ $"targetHp={targetHitPointsAfterFirstStrike:R}->{strikeTarget.HitPoints:R}; "
				+ $"alive={strikeTarget.IsAlive}; outcome={patrolTaskRestored.Outcome ?? "ongoing"}; "
				+ $"aircraft={string.Join(',', patrolTaskRestored.Units.Where(unit => unit.Faction == aiFaction
					&& unit.IsAirUnit).Select(unit => $"{unit.Definition.Id}:{unit.AircraftPhysics.GroundState}:{unit.IsAlive}"))}; "
				+ $"stores={string.Join(',', patrolTaskRestored.Units.Where(unit => unit.Faction == aiFaction
					&& unit.IsAirUnit).Select(unit => $"{unit.Id}:{string.Join('/', unit.Loadout.Where(mounted => mounted.Definition.Role
						is WeaponRole.AirToGround or WeaponRole.AntiRadiation or WeaponRole.AntiShip or WeaponRole.Ballistic)
						.Select(mounted => $"{mounted.Definition.Id}={mounted.RemainingCount}"))}"))}; "
				+ $"mission={restoredMissionAircraft.AirMission}/{restoredMissionAircraft.MissionTask?.Kind}:{restoredMissionAircraft.MissionTask?.Status}; "
				+ $"auto={restoredMissionAircraft.AutoControl}; intent={restoredMissionAircraft.AutomaticEngagementIntent?.Phase}/"
				+ $"{restoredMissionAircraft.AutomaticEngagementIntent?.TargetUnitId}; "
				+ $"rangeKm={patrolTaskRestored.MeasureSurfaceDistanceKm(restoredMissionAircraft.X,
					restoredMissionAircraft.Y, strikeTarget.X, strikeTarget.Y):R}; "
				+ $"contact={patrolTaskRestored.GetRadarContacts(restoredMissionAircraft).FirstOrDefault(contact => contact.UnitId == strikeTarget.Id)}; "
				+ $"aiOrders={string.Join(',', patrolTaskRestored.GetBudgetAircraftOrderSnapshots()
					.Where(order => order.Faction == aiFaction).Select(order => $"{order.RequestId}:{order.Status}"))}; "
				+ $"projectiles={string.Join(',', patrolTaskRestored.Projectiles.Where(projectile => projectile.Faction == aiFaction
					&& projectile.Weapon.Role == WeaponRole.AirToGround).Select(projectile => $"{projectile.Weapon.Id}->{projectile.TargetUnitId}:{projectile.GuidancePhase}"))}; "
				+ $"trace={string.Join(" | ", postStrikeTrace)}");
			Console.WriteLine($"TECHTREE-AI-AIR-STRIKE: aircraft={restoredMissionAircraft.Definition.Id}; weapon={strikeProjectile!.Weapon.Id}; target={strikeTarget.Definition.Id}; "
				+ $"track={targetSensorContact.Sources}; launchRange={strikeProjectile.InitialDistanceKm:R}/{strikeProjectile.Weapon.RangeKm:R}km; "
				+ $"launch=PASS; firstHp={targetHitPointsBeforeImpact:R}->{targetHitPointsAfterFirstStrike:R}; "
				+ $"finalHp={strikeTarget.HitPoints:R}; outcome={patrolTaskRestored.Outcome}; PASS");
		}
		Console.WriteLine($"TECHTREE-AI-AIR-PATROL: faction={aiFaction}; zoneFaction={playerFaction}; pattern={patrolTask.AreaPatrolPattern}; waypoints={UnitMissionTaskState.GetPatrolWaypointCount(patrolTask.AreaPatrolPattern)}; radiusKm={patrolTask.PatrolRadiusKm:R}; leg={patrolTask.PatrolLegIndex}; distanceKm={distanceBeforePatrolStepKm:R}->{distanceAfterPatrolStepKm:R}; save=PASS; PASS");
	}

	private static void CompactTechnologyTreeAirDefenseTestLayout(BudgetScenarioTemplate template)
	{
		// Keep the real scenario placements inside valid deployment geometry while making
		// the opposing airport sortie and local radar response bounded and deterministic.
		BudgetDeploymentZone defenderZone = template.Rules.DeploymentZones.Single(zone => zone.Faction == Faction.Defender);
		defenderZone.MinimumXKm = 320.0;
		defenderZone.MaximumXKm = 335.0;
		defenderZone.MinimumYKm = 530.0;
		defenderZone.MaximumYKm = 545.0;
		BudgetDeploymentZone attackerZone = template.Rules.DeploymentZones.Single(zone => zone.Faction == Faction.Attacker);
		attackerZone.MinimumXKm = 335.0;
		attackerZone.MaximumXKm = 350.0;
		attackerZone.MinimumYKm = 530.0;
		attackerZone.MaximumYKm = 545.0;
		Dictionary<string, (double XKm, double YKm)> positions = new(StringComparer.OrdinalIgnoreCase)
		{
			["defender-hq"] = (327.5, 537.5),
			["defender-airport"] = (321.0, 531.0),
			["defender-warning-radar"] = (330.0, 544.0),
			["defender-hawk"] = (328.0, 538.5),
			["defender-gepard"] = (328.0, 536.5),
			["attacker-airport"] = (342.5, 530.0),
			["attacker-warning-radar"] = (349.0, 544.0),
			["attacker-osa"] = (349.0, 531.0),
			["attacker-buk"] = (336.0, 544.0)
		};
		foreach (BudgetScenarioInitialAsset asset in template.InitialAssets)
		{
			if (positions.TryGetValue(asset.RequestId, out (double XKm, double YKm) position))
			{
				asset.XKm = position.XKm;
				asset.YKm = position.YKm;
			}
		}
	}

	private static void VerifyAiDefenderResponseToPlayerSortie(BudgetScenarioPackageEntry packageEntry,
		SimulationContentCatalog catalog)
	{
		string reason;
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		template.Rules.PlayerFaction = Faction.Attacker;
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		BudgetTechnologyTreeRules technology = template.Rules.TechnologyTree
			?? throw new InvalidOperationException("角色反向防空回归缺少正式科技树规则。");
		technology.AiResearchBudgetFraction = 0.15;
		technology.AiProcurementBudgetFraction = 0.75;
		technology.AircraftProductionSeconds = 1.0;
		technology.AirportParkingCapacity = Math.Max(4, technology.AirportParkingCapacity);
		CompactTechnologyTreeAirDefenseTestLayout(template);
		Assert(template.Rules.PlayerFaction == Faction.Attacker
			&& template.InitialAssets.Any(asset => asset.RequestId == "defender-hawk")
			&& template.InitialAssets.Any(asset => asset.RequestId == "defender-gepard"),
			"角色反向回归必须以玩家进攻、AI守方且保留正式Hawk/Gepard资产启动。");
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out reason) && candidate is not null,
			$"正式包派生的角色反向战局必须通过Core工厂：{reason}");
		SimulationWorld world = candidate!;
		Assert(world.StartFreeBattle(out reason), $"角色反向战局必须真实进入Core固定步战斗：{reason}");

		BudgetAircraftProductionAirportSnapshot[] airports = world
			.GetBudgetAircraftProductionAirportSnapshots(Faction.Attacker)
			.Where(airport => airport.IsAvailable && airport.OccupiedParkingSlots < airport.ParkingCapacity)
			.OrderBy(airport => airport.OccupiedParkingSlots)
			.ThenBy(airport => airport.AirportUnitId)
			.ToArray();
		Assert(airports.Length > 0, "玩家进攻阵营必须从正式初始资产获得可用机场，不得在地图空投飞机。");
		BudgetAircraftProductionAirportSnapshot airport = airports[0];
		BudgetFactionTechnologySetup attackerTechnology = technology.Factions
			.Single(setup => setup.Faction == Faction.Attacker);
		List<BudgetPurchaseQuote> strikeQuotes = new();
		foreach (string definitionId in attackerTechnology.InitiallyUnlockedUnitDefinitionIds)
		{
			if (!catalog.TryGetUnit(definitionId, out UnitDefinition definition)
				|| definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
				continue;
			foreach (LoadoutPreset preset in catalog.GetLoadoutPresets(definition))
			{
				if (!preset.Entries.Any(entry => entry.Count > 0
					&& catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
					&& (weapon.Role is WeaponRole.AirToGround or WeaponRole.AntiRadiation
						or WeaponRole.AntiShip or WeaponRole.Ballistic)))
					continue;
				if (world.TryGetBudgetAircraftOrderQuote(definition.Id, Faction.Attacker,
					airport.AirportUnitId, preset.Entries, out BudgetPurchaseQuote? quote, out _)
					&& quote is not null && quote.TotalUsd > 0)
					strikeQuotes.Add(quote);
			}
		}
		BudgetPurchaseQuote? strikeQuote = strikeQuotes
			.OrderBy(quote => quote.TotalUsd)
			.ThenBy(quote => quote.DefinitionId, StringComparer.OrdinalIgnoreCase)
			.FirstOrDefault();
		Assert(strikeQuote is not null,
			"1980开局玩家必须能从真实初始科技与兼容挂载中报价一架有空地武器的攻击机。");
		const string playerAirOrderId = "trm05-reversed-player-aircraft-order";
		Assert(world.TryCommitBudgetAircraftOrder(playerAirOrderId, strikeQuote!,
			out bool alreadyCommitted, out reason) && !alreadyCommitted,
			$"玩家阵营攻击机必须走正式Core机场订单付费提交：{reason}");
		BudgetAircraftOrderSnapshot? playerAirOrder = null;
		Unit? playerAircraft = null;
		for (int step = 0; step < 160; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			playerAirOrder = world.GetBudgetAircraftOrderSnapshots()
				.Single(snapshot => snapshot.RequestId == playerAirOrderId);
			if (playerAirOrder.Status == BudgetAircraftOrderStatus.Fulfilled
				&& playerAirOrder.FulfilledUnitId is int fulfilledUnitId)
			{
				playerAircraft = world.GetUnit(fulfilledUnitId);
				if (playerAircraft is not null)
					break;
			}
		}
		Assert(playerAirOrder is { Status: BudgetAircraftOrderStatus.Fulfilled, FulfilledUnitId: not null }
			&& playerAircraft is not null && playerAircraft.Faction == Faction.Attacker
			&& playerAircraft.AircraftProductionOrderRequestId == playerAirOrderId
			&& playerAircraft.HomeAirportId == airport.AirportUnitId
			&& playerAircraft.AircraftPhysics.GroundAirportId == airport.AirportUnitId,
			$"玩家攻击机必须由其正式机场订单履约生成：order={playerAirOrder?.Status}; "
			+ $"aircraft={playerAircraft?.Definition.Id}/{playerAircraft?.Faction}; {reason}");
		Unit playerAircraftForSortie = playerAircraft
			?? throw new InvalidOperationException("玩家阵营攻击机订单履约后缺少可操控实体。");

		BudgetScenarioObjective targetObjective = template.Rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == Faction.Attacker).Conditions
			.First(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
				&& objective.RequiredForVictory);
		BudgetLedgerEntry targetGrant = world.GetBudgetLedgerSnapshot()
			.Single(entry => entry.RequestId == targetObjective.AssetRequestId);
		Unit target = world.GetUnit(targetGrant.Units.Single().UnitId)
			?? throw new InvalidOperationException("角色反向玩家进攻目标无法解析到真实任务资产。");
		Assert(world.SetManualMoveDestination(playerAircraftForSortie, target.X, target.Y, out reason),
			$"玩家必须能对机场生成的攻击机下达指向公开战略目标的真实移动/出动命令：{reason}");
		double initialTargetRangeKm = world.MeasureSurfaceDistanceKm(
			playerAircraftForSortie.X, playerAircraftForSortie.Y, target.X, target.Y);
		Unit[] aiDefenders = world.Units.Where(unit => unit.IsAlive && unit.Faction == Faction.Defender
			&& (unit.Definition.Id is "improved_hawk_m192" or "gepard")).ToArray();
		Unit? aiHawk = aiDefenders.SingleOrDefault(unit => unit.Definition.Id == "improved_hawk_m192");
		Unit? aiGepard = aiDefenders.SingleOrDefault(unit => unit.Definition.Id == "gepard");
		Assert(aiDefenders.Length == 2 && aiHawk is not null && aiGepard is not null
			&& aiDefenders.All(unit => unit.AutoControl),
			"角色反向战局的防空响应必须由AI守方的实际Hawk/Gepard实体自动控制。");
		bool hasAirborneSortie = false;
		bool fireQualityTrackObserved = false;
		bool hawkFireQualityTrackAtShot = false;
		Projectile? defensiveShot = null;
		List<Projectile> defensiveShots = new();
		HashSet<int> defensiveShotIds = new();
		List<Projectile> defensiveInterceptorShots = new();
		HashSet<int> defensiveInterceptorShotIds = new();
		Dictionary<int, (Faction Faction, UnitKind Kind)> defensiveInterceptorLaunchers = new();
		string lastLocalTrackSummary = "none";
		List<string> trace = new();
		void CaptureHawkShots()
		{
			if (aiHawk is null)
				return;
			foreach (Projectile projectile in world.Projectiles.Where(projectile =>
				projectile.SourceUnitId == aiHawk.Id
				&& projectile.Faction == Faction.Defender
				&& projectile.TargetUnitId == playerAircraftForSortie.Id
				&& projectile.Weapon.Id == "mim23k"
				&& projectile.Weapon.Role == WeaponRole.SurfaceToAir))
			{
				if (defensiveShotIds.Add(projectile.Id))
					defensiveShots.Add(projectile);
			}
			defensiveShot ??= defensiveShots.FirstOrDefault();
		}
		void CaptureHawkInterceptors()
		{
			if (defensiveShotIds.Count == 0)
				return;
			foreach (Projectile projectile in world.Projectiles.Where(projectile =>
				projectile.TargetProjectileId is int targetProjectileId
				&& defensiveShotIds.Contains(targetProjectileId)))
			{
				if (!defensiveInterceptorShotIds.Add(projectile.Id))
					continue;
				defensiveInterceptorShots.Add(projectile);
				Unit? launcher = world.GetUnit(projectile.SourceUnitId);
				if (launcher is not null)
					defensiveInterceptorLaunchers[projectile.Id] = (launcher.Faction, launcher.Definition.Kind);
			}
		}
		for (int step = 0; step < 44000 && world.Outcome is null; step++)
		{
			CaptureHawkShots();
			CaptureHawkInterceptors();
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			bool hawkHasCurrentFireQualityTrack = false;
			hasAirborneSortie |= playerAircraftForSortie.IsAlive
				&& playerAircraftForSortie.AircraftPhysics.GroundState == AircraftGroundState.Airborne;
			List<string> localTracks = new();
			foreach (Unit defender in aiDefenders)
			{
				foreach (RadarContact contact in world.GetRadarContacts(defender)
					.Where(item => item.UnitId == playerAircraftForSortie.Id))
				{
					localTracks.Add($"{defender.Definition.Id}:{contact.Detail}/{contact.Sources}/{contact.SensorBand}/network={contact.IsNetworkTrack}/passive={contact.IsPassiveSensorContact}/"
						+ $"range={contact.RangeKm:R}/age={contact.AgeSeconds:R}");
					if (defender.Id == aiHawk?.Id
						&& !contact.IsNetworkTrack
						&& (contact.Detail is RadarContactDetail.Classified or RadarContactDetail.Identified)
						&& contact.HasPreciseRange && !contact.IsPassiveSensorContact
						&& contact.SensorBand == RadarBand.S
						&& contact.Sources.HasFlag(TacticalTrackSource.Radar))
					{
						hawkHasCurrentFireQualityTrack = true;
						fireQualityTrackObserved = true;
					}
				}
			}
			lastLocalTrackSummary = localTracks.Count == 0 ? "none" : string.Join(',', localTracks);
			CaptureHawkShots();
			CaptureHawkInterceptors();
			if (defensiveShot is not null)
			{
				hawkFireQualityTrackAtShot = hawkHasCurrentFireQualityTrack;
				break;
			}
			if (!playerAircraftForSortie.IsAlive)
				break;
			if ((step + 1) % 200 == 0)
				trace.Add($"step={step + 1}; sortie={playerAircraftForSortie.AircraftPhysics.GroundState}; "
					+ $"range={world.MeasureSurfaceDistanceKm(playerAircraftForSortie.X, playerAircraftForSortie.Y, target.X, target.Y):R}; "
					+ $"speed={playerAircraftForSortie.AircraftPhysics.SpeedKph:R}; "
					+ $"tracks={lastLocalTrackSummary}");
		}
		Assert(hasAirborneSortie && fireQualityTrackObserved && hawkFireQualityTrackAtShot
			&& defensiveShot is not null
			&& aiHawk is not null && defensiveShot.SourceUnitId == aiHawk.Id
			&& defensiveShot.Weapon.Id == "mim23k"
			&& (!playerAircraftForSortie.IsAlive
				|| playerAircraftForSortie.AircraftPhysics.GroundState == AircraftGroundState.Airborne),
			$"玩家阵营攻击机必须经机场付费/固定步真实起飞，AI Hawk须依据本地火控航迹实际发射MIM-23K；"
			+ $"aircraft={playerAircraftForSortie.Definition.Id}/{playerAircraftForSortie.IsAlive}/"
			+ $"{playerAircraftForSortie.AircraftPhysics.GroundState}; track={fireQualityTrackObserved}/atShot={hawkFireQualityTrackAtShot}; "
			+ $"shot={defensiveShot?.Weapon.Id ?? "none"}; range={world.MeasureSurfaceDistanceKm(
				playerAircraftForSortie.X, playerAircraftForSortie.Y, target.X, target.Y):R}/{initialTargetRangeKm:R}; "
			+ $"worldSeed={template.WorldSeed}; elapsed={world.ElapsedSimulationSeconds:R}; outcome={world.Outcome ?? "ongoing"}; "
			+ $"lastTracks={lastLocalTrackSummary}; "
			+ $"order={playerAirOrder?.RequestId}/{playerAirOrder?.CostUsd}; trace={string.Join(" | ", trace)}; {reason}");
		Projectile interceptingShot = defensiveShot!;
		double aircraftHitPointsBeforeIntercept = playerAircraftForSortie.HitPoints;
		// Mirror Core's maximum projectile lifetime (range / speed * 1.4), then
		// budget for sequential launches of every remaining round in this launcher.
		int remainingHawkMissiles = aiHawk!.Loadout
			.Where(mounted => mounted.Definition.Id == "mim23k")
			.Sum(mounted => mounted.RemainingCount);
		int maximumHawkMissileLaunches = defensiveShots.Count + remainingHawkMissiles;
		double maximumHawkMissileFlightSeconds = interceptingShot.Weapon.RangeKm
			/ Math.Max(0.1, interceptingShot.Weapon.SpeedKmPerSecond) * 1.4;
		double maximumSequentialLaunchDelaySeconds = Math.Max(0, maximumHawkMissileLaunches - 1)
			* Math.Max(0.0, interceptingShot.Weapon.CooldownSeconds);
		const double engagementResolutionMarginSeconds = 30.0;
		int maximumInterceptFlightSteps = (int)Math.Ceiling((maximumHawkMissileFlightSeconds
			+ maximumSequentialLaunchDelaySeconds + engagementResolutionMarginSeconds)
			/ SimulationWorld.FixedSimulationStepSeconds);
		int interceptFlightSteps = 0;
		for (; interceptFlightSteps < maximumInterceptFlightSteps && world.Outcome is null; interceptFlightSteps++)
		{
			CaptureHawkShots();
			CaptureHawkInterceptors();
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			CaptureHawkShots();
			CaptureHawkInterceptors();
			bool allTrackedShotsResolved = defensiveShots.Count > 0 && defensiveShots.All(projectile =>
				!projectile.IsAlive && !string.IsNullOrWhiteSpace(projectile.TerminalReason));
			bool anyHawkMissileHit = defensiveShots.Any(projectile => projectile.TerminalReason == "proximity_hit");
			bool hasHawkMissileStores = aiHawk!.Loadout.Any(mounted =>
				mounted.Definition.Id == "mim23k" && mounted.RemainingCount > 0);
			if (allTrackedShotsResolved
				&& (anyHawkMissileHit || !playerAircraftForSortie.IsAlive || !hasHawkMissileStores))
				break;
		}
		bool hasHawkMissileHit = defensiveShots.Any(projectile => projectile.TerminalReason == "proximity_hit");
		bool allHawkShotsResolved = defensiveShots.Count > 0 && defensiveShots.All(projectile =>
			!projectile.IsAlive && !string.IsNullOrWhiteSpace(projectile.TerminalReason));
		bool aircraftImpactStateConsistent = !playerAircraftForSortie.IsAlive
			? playerAircraftForSortie.HitPoints <= 0.0
			: (playerAircraftForSortie.AirMission is AirMissionState.ReturningForRepair or AirMissionState.Repairing)
				&& playerAircraftForSortie.HitPoints > 0.0
				&& playerAircraftForSortie.HitPoints <= playerAircraftForSortie.MaxHitPoints * 0.45 + 1e-9;
		bool aircraftUnaffectedByHawkShot = playerAircraftForSortie.IsAlive
			&& Math.Abs(playerAircraftForSortie.HitPoints - aircraftHitPointsBeforeIntercept) <= 1e-9;
		Projectile[] successfulAttackerInterceptors = defensiveInterceptorShots.Where(projectile =>
			projectile.TerminalReason == "intercept_hit"
			&& defensiveInterceptorLaunchers.TryGetValue(projectile.Id,
				out (Faction Faction, UnitKind Kind) launcher)
			&& launcher.Faction == Faction.Attacker
			&& (launcher.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam
				or UnitKind.ShortRangeSam or UnitKind.Spaag)).ToArray();
		bool hasAttackerAirDefenseInterception = defensiveShots.Any(shot =>
			shot.TerminalReason == "intercepted"
			&& successfulAttackerInterceptors.Any(interceptor => interceptor.TargetProjectileId == shot.Id));
		bool defensiveExchangeValid = allHawkShotsResolved
			&& ((hasHawkMissileHit && aircraftImpactStateConsistent)
				|| (hasAttackerAirDefenseInterception && !hasHawkMissileHit && aircraftUnaffectedByHawkShot));
		Assert(defensiveExchangeValid,
			$"反向战局的AI中程防空弹体组必须全部完成并给出终态，且产生真实飞机命中/毁伤，或被玩家阵营防空实体真实拦截；"
			+ $"shooter={world.GetUnit(interceptingShot.SourceUnitId)?.Definition.Id}; "
			+ $"weapon={interceptingShot.Weapon.Id}; flightSteps={interceptFlightSteps}/{maximumInterceptFlightSteps}; "
			+ $"shots={string.Join(',', defensiveShots.Select(projectile =>
				$"{projectile.Id}:{projectile.Weapon.Id}/alive={projectile.IsAlive}/{projectile.TerminalReason}/{projectile.GuidancePhase}"))}; "
			+ $"resolvedShots={defensiveShots.Count(projectile => !projectile.IsAlive
				&& !string.IsNullOrWhiteSpace(projectile.TerminalReason))}/{defensiveShots.Count}; "
			+ $"hitCount={defensiveShots.Count(projectile => projectile.TerminalReason == "proximity_hit")}; "
			+ $"attackerInterceptors={string.Join(',', successfulAttackerInterceptors.Select(projectile =>
				$"{projectile.Id}:{projectile.Weapon.Id}/P{projectile.TargetProjectileId}/{projectile.TerminalReason}"))}; "
			+ $"aircraft={playerAircraftForSortie.Definition.Id}/{playerAircraftForSortie.IsAlive}/"
			+ $"hp={aircraftHitPointsBeforeIntercept:R}->{playerAircraftForSortie.HitPoints:R}; "
			+ $"range={world.MeasureSurfaceDistanceKm(playerAircraftForSortie.X, playerAircraftForSortie.Y,
				target.X, target.Y):R}; outcome={world.Outcome ?? "ongoing"}; reason={reason}");
		Assert(target.IsAlive && world.Outcome is null,
			$"本次AI防空交战结算后，仍未被摧毁的战略目标必须保持存活，Core不得提前结算任何一方胜利；"
			+ $"objective={targetObjective.Id}; target={target.Definition.Id}/{target.HitPoints:R}; "
			+ $"aircraft={playerAircraftForSortie.Definition.Id}/{playerAircraftForSortie.IsAlive}/"
			+ $"{playerAircraftForSortie.HitPoints:R}; outcome={world.Outcome ?? "ongoing"}");
		Console.WriteLine($"TECHTREE-AI-REVERSED-DEFENSE: playerAircraft={playerAircraftForSortie.Definition.Id}; "
			+ $"airport={airport.AirportUnitId}; takeoff={hasAirborneSortie}; "
			+ $"localTrack={fireQualityTrackObserved}; shooter={world.GetUnit(defensiveShot!.SourceUnitId)?.Definition.Id}; "
			+ $"weapon={interceptingShot.Weapon.Id}; hits={defensiveShots.Count(projectile => projectile.TerminalReason == "proximity_hit")}; "
			+ $"attackerInterceptors={successfulAttackerInterceptors.Length}; "
			+ $"resolvedShots={defensiveShots.Count(projectile => !projectile.IsAlive
				&& !string.IsNullOrWhiteSpace(projectile.TerminalReason))}/{defensiveShots.Count}; "
			+ $"shots={string.Join(',', defensiveShots.Select(projectile => $"{projectile.Id}:{projectile.TerminalReason}/{projectile.IsAlive}"))}; "
			+ $"aircraftHp={aircraftHitPointsBeforeIntercept:R}->{playerAircraftForSortie.HitPoints:R}; "
			+ $"worldSeed={template.WorldSeed}; outcome={world.Outcome ?? "ongoing"}; PASS");
	}

	private static void VerifyPlayerAttackerManualStrikeAgainstAiDefense(
		BudgetScenarioPackageEntry packageEntry, SimulationContentCatalog catalog)
	{
		string reason;
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		template.Rules.PlayerFaction = Faction.Attacker;
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		BudgetTechnologyTreeRules technology = template.Rules.TechnologyTree
			?? throw new InvalidOperationException("玩家进攻/AI防守攻击回归缺少正式科技树规则。");
		CompactTechnologyTreeAirDefenseTestLayout(template);
		BudgetScenarioObjective[] objectives = template.Rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == Faction.Attacker).Conditions
			.Where(objective => objective.RequiredForVictory
				&& objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset).ToArray();
		Assert(objectives.Length == 3
			&& objectives.All(objective => template.InitialAssets.Any(asset =>
				asset.RequestId == objective.AssetRequestId && asset.Faction == Faction.Defender)),
			"玩家攻击切片必须保留正式包派生的全部三个守方任务目标。");
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out reason) && candidate is not null,
			$"玩家攻击切片必须通过正式Core场景工厂：{reason}");
		SimulationWorld world = candidate!;
		Assert(world.StartFreeBattle(out reason), $"玩家攻击切片必须进入Core固定步战斗：{reason}");

		BudgetScenarioObjective attackObjective = objectives
			.OrderByDescending(objective => objective.VictoryWeight)
			.ThenBy(objective => objective.Id, StringComparer.OrdinalIgnoreCase).First();
		BudgetLedgerEntry targetGrant = world.GetBudgetLedgerSnapshot().Single(entry =>
			entry.RequestId == attackObjective.AssetRequestId
			&& entry.Kind == BudgetLedgerEntryKind.ScenarioGrant);
		Unit target = world.GetUnit(targetGrant.Units.Single().UnitId)
			?? throw new InvalidOperationException("玩家攻击目标没有对应Core实体。");
		Assert(target.IsAlive && target.Faction == Faction.Defender,
			"玩家只能攻击正式任务目标对应的真实敌方实体。");

		BudgetTechnologyNode attackAviation = technology.Nodes.Single(node => node.Id == "attack-aviation-modern");
		Assert(world.TryStartBudgetResearch("trm05.player-attacker.attack-aviation", Faction.Attacker,
			attackAviation.Id, out bool researchReplay, out reason) && !researchReplay,
			$"玩家必须经Core统一预算账本真实研发攻击航空节点：{reason}");
		int researchSteps = (int)Math.Ceiling(attackAviation.ResearchDurationSeconds
			/ SimulationWorld.FixedSimulationStepSeconds) + 2;
		for (int step = 0; step < researchSteps && world.Outcome is null; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			if (world.GetBudgetTechnologyFactionSnapshot(Faction.Attacker)?.CompletedNodeIds
				.Contains(attackAviation.Id, StringComparer.OrdinalIgnoreCase) == true)
				break;
		}
		Assert(world.Outcome is null
			&& world.GetBudgetTechnologyFactionSnapshot(Faction.Attacker)?.CompletedNodeIds
				.Contains(attackAviation.Id, StringComparer.OrdinalIgnoreCase) == true,
			$"玩家攻击航空研发必须由Core fixed-step完成并解锁Su-25/Kh-29：outcome={world.Outcome ?? "ongoing"}; {reason}");

		BudgetAircraftProductionAirportSnapshot? airport = world
			.GetBudgetAircraftProductionAirportSnapshots(Faction.Attacker)
			.Where(item => item.IsAvailable && item.OccupiedParkingSlots < item.ParkingCapacity)
			.OrderBy(item => item.OccupiedParkingSlots).ThenBy(item => item.AirportUnitId)
			.FirstOrDefault();
		if (airport is null)
			throw new InvalidOperationException("玩家攻击方必须使用正式初始资产中的可用机场。");
		UnitDefinition su25Definition = catalog.GetUnit("su25");
		LoadoutPreset strikePreset = catalog.GetLoadoutPresets(su25Definition)
			.Single(preset => preset.Id.Equals("strike", StringComparison.OrdinalIgnoreCase));
		Assert(strikePreset.Entries.Any(entry => entry.WeaponId == "kh29" && entry.Count > 0),
			"Su-25攻击预设必须来自真实目录并含有可用于对地打击的Kh-29。");
		Assert(world.TryGetBudgetAircraftOrderQuote(su25Definition.Id, Faction.Attacker,
			airport.AirportUnitId, strikePreset.Entries, out BudgetPurchaseQuote? quote, out reason)
			&& quote is not null,
			$"研发解锁后玩家必须通过Core对Su-25攻击挂载重新报价：{reason}");
		const string orderId = "trm05.player-attacker.su25-strike-order";
		Assert(world.TryCommitBudgetAircraftOrder(orderId, quote!, out bool orderReplay, out reason)
			&& !orderReplay,
			$"Su-25必须经玩家正式预算交易扣款并排入机场生产：{reason}");
		BudgetAircraftOrderSnapshot? order = null;
		int maximumProductionSteps = (int)Math.Ceiling((technology.AircraftProductionSeconds + 600.0)
			/ SimulationWorld.FixedSimulationStepSeconds);
		for (int step = 0; step < maximumProductionSteps && world.Outcome is null; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			order = world.GetBudgetAircraftOrderSnapshots().SingleOrDefault(item => item.RequestId == orderId);
			if (order?.Status == BudgetAircraftOrderStatus.Fulfilled)
				break;
		}
		Assert(order is { Status: BudgetAircraftOrderStatus.Fulfilled, FulfilledUnitId: not null }
			&& world.Outcome is null,
			$"玩家机场必须按正式生产时长履约真实Su-25攻击订单：order={order?.Status}; outcome={world.Outcome ?? "ongoing"}; {reason}");
		Unit aircraft = world.GetUnit(order!.FulfilledUnitId!.Value)
			?? throw new InvalidOperationException("已履约攻击订单缺少Su-25实体。");
		Assert(aircraft.Definition.Id == "su25" && aircraft.Faction == Faction.Attacker
			&& aircraft.HomeAirportId == airport.AirportUnitId
			&& aircraft.Loadout.Single(mounted => mounted.Definition.Id == "kh29").RemainingCount > 0,
			"机场订单必须生成挂载真实Kh-29、绑定玩家机场的Su-25。");
		Assert(world.SetManualMoveDestination(aircraft, target.X, target.Y, out reason),
			$"玩家必须用公开战略目标位置下达真实航路并开始机场起飞：{reason}");
		double initialTargetHitPoints = target.HitPoints;
		bool airborne = false;
		bool targetSelected = false;
		bool localTargetContactObserved = false;
		List<Projectile> playerStrikes = new();
		HashSet<int> capturedStrikeIds = new();
		string lastFireReason = "尚未进入有效攻击包线。";
		WeaponDefinition kh29Definition = catalog.GetWeapon("kh29");
		double maximumMissileResolutionSeconds = kh29Definition.RangeKm
			/ Math.Max(0.1, kh29Definition.SpeedKmPerSecond) * 1.4
			+ Math.Max(0, strikePreset.Entries.Single(entry => entry.WeaponId == "kh29").Count - 1)
				* kh29Definition.CooldownSeconds + 120.0;
		int maximumStrikeSteps = (int)Math.Ceiling((maximumMissileResolutionSeconds + 240.0)
			/ SimulationWorld.FixedSimulationStepSeconds);
		for (int step = 0; step < maximumStrikeSteps && world.Outcome is null; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			airborne |= aircraft.IsAlive
				&& aircraft.AircraftPhysics.GroundState == AircraftGroundState.Airborne;
			if (airborne && !targetSelected)
			{
				targetSelected = world.SetManualTarget(aircraft, target, out reason);
				if (!targetSelected)
					lastFireReason = reason;
			}
			if (!aircraft.IsAlive || !target.IsAlive || !targetSelected)
				continue;
			RadarContact[] contacts = world.GetRadarContacts(aircraft)
				.Where(contact => contact.UnitId == target.Id).ToArray();
			localTargetContactObserved |= contacts.Length > 0;
			double distanceKm = world.MeasureSurfaceDistanceKm(aircraft.X, aircraft.Y,
				target.X, target.Y);
			MountedWeapon kh29 = aircraft.Loadout.Single(mounted => mounted.Definition.Id == "kh29");
			if (contacts.Length > 0 && distanceKm <= kh29.Definition.RangeKm
				&& kh29.RemainingCount > 0 && aircraft.CooldownSeconds <= 0.05)
			{
				if (world.CommandFire(aircraft, target, kh29.Definition.Id, out reason))
				{
					foreach (Projectile projectile in world.Projectiles.Where(projectile =>
						projectile.SourceUnitId == aircraft.Id
						&& projectile.TargetUnitId == target.Id
						&& projectile.Weapon.Id == kh29.Definition.Id))
					{
						if (capturedStrikeIds.Add(projectile.Id))
							playerStrikes.Add(projectile);
					}
				}
				else
				{
					lastFireReason = reason;
				}
			}
			if (playerStrikes.Any(projectile => projectile.TerminalReason == "proximity_hit")
				|| target.HitPoints < initialTargetHitPoints || !target.IsAlive)
				break;
		}
		Assert(airborne && targetSelected && localTargetContactObserved && playerStrikes.Count > 0
			&& playerStrikes.Any(projectile => projectile.TerminalReason == "proximity_hit")
			&& target.HitPoints < initialTargetHitPoints,
			$"玩家攻击必须由真实机场出动Su-25基于本机接触，经手动目标/开火命令发射Kh-29并造成Core毁伤；"
			+ $"airborne={airborne}; selected={targetSelected}; localContact={localTargetContactObserved}; "
			+ $"shots={string.Join(',', playerStrikes.Select(projectile =>
				$"{projectile.Id}:{projectile.TerminalReason}/{projectile.GuidancePhase}"))}; "
			+ $"targetHp={initialTargetHitPoints:R}->{target.HitPoints:R}; "
			+ $"worldSeed={template.WorldSeed}; outcome={world.Outcome ?? "ongoing"}; reason={lastFireReason}");
		Console.WriteLine($"TECHTREE-PLAYER-ATTACK-MANUAL-STRIKE: research={attackAviation.Id}; order={orderId}; "
			+ $"aircraft={aircraft.Definition.Id}; takeoff={airborne}; localContact={localTargetContactObserved}; "
			+ $"target={attackObjective.Id}/{target.Definition.Id}; shots={playerStrikes.Count}; "
			+ $"hits={playerStrikes.Count(projectile => projectile.TerminalReason == "proximity_hit")}; "
			+ $"targetHp={initialTargetHitPoints:R}->{target.HitPoints:R}; outcome={world.Outcome ?? "ongoing"}; PASS");
	}

	private static void VerifyPlayerAttackerManualThreeObjectiveVictoryAgainstAiDefense(
		BudgetScenarioPackageEntry packageEntry, SimulationContentCatalog catalog)
	{
		string reason;
		BudgetScenarioTemplate template = packageEntry.CreateTemplateCopy();
		template.Rules.PlayerFaction = Faction.Attacker;
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		BudgetTechnologyTreeRules technology = template.Rules.TechnologyTree
			?? throw new InvalidOperationException("玩家进攻/AI防守战局缺少科技树规则。");
		CompactTechnologyTreeAirDefenseTestLayout(template);
		BudgetDeploymentZone attackerZone = template.Rules.DeploymentZones
			.Single(zone => zone.Faction == Faction.Attacker);
		attackerZone.MaximumXKm = 385.0;
		BudgetScenarioInitialAsset attackerAirport = template.InitialAssets
			.Single(asset => asset.RequestId == "attacker-airport");
		attackerAirport.XKm = 380.0;
		attackerAirport.YKm = 530.0;
		BudgetScenarioObjective[] objectives = template.Rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == Faction.Attacker).Conditions
			.Where(objective => objective.RequiredForVictory
				&& objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset)
			.OrderByDescending(objective => objective.VictoryWeight)
			.ThenBy(objective => objective.Id, StringComparer.OrdinalIgnoreCase)
			.ToArray();
		Assert(objectives.Length == 3 && objectives.All(objective =>
			template.InitialAssets.Any(asset => asset.RequestId == objective.AssetRequestId
				&& asset.Faction == Faction.Defender)),
			"反向科技树战局必须保留正式包全部三个守方战略目标及原始目标规则。");
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out reason) && candidate is not null,
			$"反向三目标战局必须通过正式Core场景工厂：{reason}");
		SimulationWorld world = candidate!;
		Assert(world.StartFreeBattle(out reason), $"反向三目标战局必须开始Core固定步模拟：{reason}");
		LogAttackerBudgetState("after-battle-start");
		Dictionary<string, int> targetUnitIds = new(StringComparer.OrdinalIgnoreCase);
		foreach (BudgetScenarioObjective objective in objectives)
		{
			BudgetLedgerEntry grant = world.GetBudgetLedgerSnapshot().Single(entry =>
				entry.RequestId == objective.AssetRequestId
				&& entry.Kind == BudgetLedgerEntryKind.ScenarioGrant);
			Unit target = world.GetUnit(grant.Units.Single().UnitId)
				?? throw new InvalidOperationException($"目标实例缺失：{objective.Id}。");
			Assert(target.IsAlive && target.Faction == Faction.Defender && target.HitPoints > 0.0,
				$"任务目标必须对应存活的守方真实实体：{objective.Id}/{target.Definition.Id}。");
			targetUnitIds.Add(objective.Id, target.Id);
		}
		objectives = objectives
			.OrderBy(objective => (world.GetUnit(targetUnitIds[objective.Id])
				?? throw new InvalidOperationException($"正式目标实体丢失：{objective.Id}。"))
				.HitPoints)
			.ThenByDescending(objective => objective.VictoryWeight)
			.ThenBy(objective => objective.Id, StringComparer.OrdinalIgnoreCase)
			.ToArray();
		Console.WriteLine("TECHTREE-PLAYER-OBJECTIVE-PRIORITY: " + string.Join(" | ",
			objectives.Select(objective =>
			{
				Unit target = world.GetUnit(targetUnitIds[objective.Id])
					?? throw new InvalidOperationException($"正式目标实体丢失：{objective.Id}。");
				return $"{objective.Id}:hp={target.HitPoints:R};reward=${objective.TargetRewardUsd:N0}";
			})));

		BudgetTechnologyNode fighterAviation = technology.Nodes.Single(node => node.Id == "fighter-modern-1980s");
		BudgetTechnologyNode attackAviation = technology.Nodes.Single(node => node.Id == "attack-aviation-modern");
		const double maximumSimulationHours = 20.0;
		int maximumBattleSteps = (int)Math.Ceiling(maximumSimulationHours * 3600.0
			/ SimulationWorld.FixedSimulationStepSeconds);
		int elapsedBattleSteps = 0;
		HashSet<int> attackerAircraftIds = new();
		HashSet<int> observedDefenderResponseIds = new();
		HashSet<int> observedDefenderInterceptors = new();
		HashSet<int> observedAttackerInterceptors = new();
		HashSet<int> capturedStrikeIds = new();
		HashSet<int> capturedSeadProjectileIds = new();
		Dictionary<int, Projectile> capturedStrikes = new();
		List<string> fulfilledOrderIds = new();
		bool savedAfterFirstObjective = false;
		void CaptureBattleProjectiles()
		{
			foreach (Projectile projectile in world.Projectiles)
			{
				if (projectile.Faction == Faction.Defender
					&& projectile.TargetUnitId is int aircraftId
					&& attackerAircraftIds.Contains(aircraftId))
					observedDefenderResponseIds.Add(projectile.Id);
				if (projectile.Faction == Faction.Defender
					&& projectile.TargetProjectileId is int interceptedProjectileId
					&& (capturedStrikeIds.Contains(interceptedProjectileId)
						|| capturedSeadProjectileIds.Contains(interceptedProjectileId)))
					observedDefenderInterceptors.Add(projectile.Id);
				if (projectile.Faction == Faction.Attacker
					&& projectile.TargetProjectileId is not null
					&& !string.IsNullOrWhiteSpace(projectile.TerminalReason))
					observedAttackerInterceptors.Add(projectile.Id);
			}
		}
		bool AdvanceBattleStep()
		{
			if (world.Outcome is not null || elapsedBattleSteps >= maximumBattleSteps)
				return false;
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			elapsedBattleSteps++;
			CaptureBattleProjectiles();
			return true;
		}
		void CompleteResearch(BudgetTechnologyNode node, string requestId)
		{
			if (!world.TryStartBudgetResearch(requestId, Faction.Attacker,
				node.Id, out bool alreadyStarted, out reason) || alreadyStarted)
				throw new InvalidOperationException($"玩家必须经Core唯一研究交易解锁 {node.Id}：{reason}");
			int nodeResearchSteps = (int)Math.Ceiling(node.ResearchDurationSeconds
				/ SimulationWorld.FixedSimulationStepSeconds) + 2;
			for (int step = 0; step < nodeResearchSteps && world.Outcome is null; step++)
			{
				if (!AdvanceBattleStep())
					break;
				if (world.GetBudgetTechnologyFactionSnapshot(Faction.Attacker)?.CompletedNodeIds
					.Contains(node.Id, StringComparer.OrdinalIgnoreCase) == true)
					break;
			}
			Assert(world.Outcome is null
				&& world.GetBudgetTechnologyFactionSnapshot(Faction.Attacker)?.CompletedNodeIds
					.Contains(node.Id, StringComparer.OrdinalIgnoreCase) == true,
				$"正式研究时长必须由Core固定步完成并解锁 {node.Id}：outcome={world.Outcome ?? "ongoing"}; {reason}");
			LogAttackerBudgetState($"after-research-{node.Id}");
		}
		CompleteResearch(fighterAviation, "trm05.reverse-manual.fighter-modern");
		CompleteResearch(attackAviation, "trm05.reverse-manual.attack-aviation");
		void LogAttackerBudgetState(string phase)
		{
			if (!world.TryGetBudgetBalance(Faction.Attacker, out long balance, out string balanceReason))
				throw new InvalidOperationException($"读取反向战局资金诊断失败：{phase}; {balanceReason}");
			string transactions = string.Join("; ", world.GetBudgetLedgerSnapshot()
				.Where(entry => entry.Faction == Faction.Attacker && entry.AmountUsd != 0)
				.Select(entry => $"t={entry.SimulationSeconds:R}:{entry.Kind}:{entry.RequestId}=${entry.AmountUsd:N0}"));
			Console.WriteLine($"TECHTREE-PLAYER-BUDGET-TRACE: phase={phase}; sim={world.ElapsedSimulationSeconds:R}; "
				+ $"balance=${balance:N0}; transactions={transactions}");
		}
		BudgetAircraftProductionAirportSnapshot[] openingAirports = world
			.GetBudgetAircraftProductionAirportSnapshots(Faction.Attacker)
			.Where(item => item.IsAvailable && item.OccupiedParkingSlots < item.ParkingCapacity)
			.OrderBy(item => item.OccupiedParkingSlots).ThenBy(item => item.AirportUnitId)
			.ToArray();
		Assert(openingAirports.Length > 0,
			"反向科技树战局必须从正式初始资产提供的玩家机场下单，不能空投航空单位。");
		Unit FulfillAircraftOrder(string requestId, UnitDefinition definition,
			LoadoutPreset preset, string requiredWeaponId)
		{
			BudgetAircraftProductionAirportSnapshot? airport = world
				.GetBudgetAircraftProductionAirportSnapshots(Faction.Attacker)
				.Where(item => item.IsAvailable && item.OccupiedParkingSlots < item.ParkingCapacity)
				.OrderBy(item => item.OccupiedParkingSlots).ThenBy(item => item.AirportUnitId)
				.FirstOrDefault();
			if (airport is null || !world.TryGetBudgetAircraftOrderQuote(definition.Id,
				Faction.Attacker, airport.AirportUnitId, preset.Entries,
				out BudgetPurchaseQuote? quote, out reason) || quote is null)
			{
				bool hasQuoteFailureBalance = world.TryGetBudgetBalance(Faction.Attacker,
					out long balanceAtQuoteFailure, out string quoteBalanceFailureReason);
				string balanceAtQuoteFailureText = hasQuoteFailureBalance
					? $"${balanceAtQuoteFailure:N0}" : $"unavailable({quoteBalanceFailureReason})";
				string quoteFailureReason = airport is null ? "没有可用生产机场。"
					: string.IsNullOrWhiteSpace(reason) ? "Core报价为空。" : reason;
				throw new InvalidOperationException($"玩家航空单位必须从当前余额经Core重新报价："
					+ $"{definition.Id}/{preset.Id}; sim={world.ElapsedSimulationSeconds:R}; "
					+ $"balance={balanceAtQuoteFailureText}; airport={airport?.AirportUnitId}; "
					+ $"transactions={DescribeAttackerBudgetTransactions()}; {quoteFailureReason}");
			}
			if (!world.TryCommitBudgetAircraftOrder(requestId, quote,
				out bool alreadyCommitted, out reason) || alreadyCommitted)
			{
				bool hasCommitFailureBalance = world.TryGetBudgetBalance(Faction.Attacker,
					out long balanceAtCommitFailure, out string balanceReadFailureReason);
				string balanceAtCommitFailureText = hasCommitFailureBalance
					? $"${balanceAtCommitFailure:N0}" : $"unavailable({balanceReadFailureReason})";
				throw new InvalidOperationException($"玩家航空订单必须由Core唯一扣款并排产：{requestId}; "
					+ $"sim={world.ElapsedSimulationSeconds:R}; balance={balanceAtCommitFailureText}; "
					+ $"quote=${quote.TotalUsd:N0}; quoteLines={DescribeBudgetQuoteLines(quote)}; "
					+ $"transactions={DescribeAttackerBudgetTransactions()}; {reason}");
			}
			BudgetAircraftOrderSnapshot? order = null;
			int productionSteps = (int)Math.Ceiling((technology.AircraftProductionSeconds + 600.0)
				/ SimulationWorld.FixedSimulationStepSeconds);
			for (int step = 0; step < productionSteps && world.Outcome is null; step++)
			{
				if (!AdvanceBattleStep())
					break;
				order = world.GetBudgetAircraftOrderSnapshots()
					.SingleOrDefault(item => item.RequestId == requestId);
				if (order?.Status == BudgetAircraftOrderStatus.Fulfilled)
					break;
			}
			if (order is not { Status: BudgetAircraftOrderStatus.Fulfilled, FulfilledUnitId: not null }
				|| world.Outcome is not null)
			{
				bool hasFulfillmentFailureBalance = world.TryGetBudgetBalance(Faction.Attacker,
					out long balanceAtFulfillmentFailure, out string fulfillmentBalanceFailureReason);
				string balanceAtFulfillmentFailureText = hasFulfillmentFailureBalance
					? $"${balanceAtFulfillmentFailure:N0}" : $"unavailable({fulfillmentBalanceFailureReason})";
				throw new InvalidOperationException($"Core机场订单必须完成实际生产："
					+ $"{requestId}; sim={world.ElapsedSimulationSeconds:R}; "
					+ $"balance={balanceAtFulfillmentFailureText}; order={order?.Status}; "
					+ $"outcome={world.Outcome ?? "ongoing"}; "
					+ $"transactions={DescribeAttackerBudgetTransactions()}; {reason}");
			}
			Unit aircraft = world.GetUnit(order.FulfilledUnitId.Value)
				?? throw new InvalidOperationException($"Core已履约订单的飞机没有保持存活：{requestId}");
			if (aircraft.Definition.Id != definition.Id || aircraft.Faction != Faction.Attacker
				|| aircraft.HomeAirportId != airport.AirportUnitId
				|| !aircraft.Loadout.Any(mounted => mounted.Definition.Id == requiredWeaponId
					&& mounted.RemainingCount > 0))
				throw new InvalidOperationException($"机场订单必须生成真实挂载{requiredWeaponId}且绑定玩家机场的航空实体：{requestId}");
			attackerAircraftIds.Add(aircraft.Id);
			return aircraft;
		}
		string DescribeAttackerBudgetTransactions() => string.Join("; ", world.GetBudgetLedgerSnapshot()
			.Where(entry => entry.Faction == Faction.Attacker && entry.AmountUsd != 0)
			.Select(entry => $"t={entry.SimulationSeconds:R}:{entry.Kind}:{entry.RequestId}=${entry.AmountUsd:N0}"));
		List<(UnitDefinition Definition, LoadoutPreset Preset, WeaponDefinition Weapon,
			BudgetPurchaseQuote Quote)> seadOptions = new();
		foreach (string definitionId in fighterAviation.UnlockUnitDefinitionIds)
		{
			if (!catalog.TryGetUnit(definitionId, out UnitDefinition definition)
				|| definition.Kind != UnitKind.Aircraft || !definition.HasRwr)
				continue;
			foreach (LoadoutPreset preset in catalog.GetLoadoutPresets(definition))
			{
				foreach (LoadoutEntry entry in preset.Entries.Where(entry => entry.Count > 0))
				{
					if (!catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
						|| weapon.Role != WeaponRole.AntiRadiation
						|| !world.TryGetBudgetAircraftOrderQuote(definition.Id, Faction.Attacker,
							openingAirports[0].AirportUnitId, preset.Entries,
							out BudgetPurchaseQuote? quote, out _)
						|| quote is null)
						continue;
					seadOptions.Add((definition, preset, weapon, quote));
				}
			}
		}
		Assert(seadOptions.Count > 0,
			"现代化战斗航空研发必须提供经Core报价的反辐射平台和挂载。");
	long availableSeadFunds = world.TryGetBudgetBalance(Faction.Attacker,
		out long currentSeadBalance, out reason)
		? currentSeadBalance : throw new InvalidOperationException(reason);
	string DescribeBudgetQuoteLines(BudgetPurchaseQuote quote) => string.Join(" | ", quote.Lines
		.Select(line => $"{line.Kind}:{line.ItemId}x{line.Quantity}@${line.UnitPriceUsd:N0}=${line.LineTotalUsd:N0}"));
	(UnitDefinition Definition, LoadoutPreset Preset, WeaponDefinition Weapon,
		BudgetPurchaseQuote Quote) cheapestSead = seadOptions
			.OrderBy(option => option.Quote.TotalUsd)
			.ThenBy(option => option.Definition.Id, StringComparer.OrdinalIgnoreCase)
			.ThenBy(option => option.Preset.Id, StringComparer.OrdinalIgnoreCase)
			.First();
		var affordableSeadOptions = seadOptions
			.Where(option => option.Quote.TotalUsd <= availableSeadFunds)
			.ToArray();
		if (affordableSeadOptions.Length == 0)
			throw new InvalidOperationException($"当前Core余额无法采购解锁的反辐射平台："
				+ $"sim={world.ElapsedSimulationSeconds:R}; balance=${availableSeadFunds:N0}; "
				+ $"transactions={DescribeAttackerBudgetTransactions()}; "
				+ $"cheapest={cheapestSead.Definition.Id}/"
				+ $"{cheapestSead.Preset.Id}/{cheapestSead.Weapon.Id}; "
				+ $"quote=${cheapestSead.Quote.TotalUsd:N0}; costs={DescribeBudgetQuoteLines(cheapestSead.Quote)}。");
		(UnitDefinition Definition, LoadoutPreset Preset, WeaponDefinition Weapon,
			BudgetPurchaseQuote Quote) selectedSead = affordableSeadOptions
			.OrderByDescending(option => option.Preset.Entries
				.Where(entry => string.Equals(entry.WeaponId, option.Weapon.Id, StringComparison.OrdinalIgnoreCase))
				.Sum(entry => entry.Count))
			.ThenByDescending(option => option.Preset.Entries.Any(entry =>
				catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
				&& weapon.Role == WeaponRole.ElectronicWarfarePod && weapon.ProvidesEcm))
			.ThenBy(option => option.Quote.TotalUsd)
			.ThenBy(option => option.Definition.Id, StringComparer.OrdinalIgnoreCase)
			.ThenBy(option => option.Preset.Id, StringComparer.OrdinalIgnoreCase)
			.First();
		int seadWeaponsPerSortie = selectedSead.Preset.Entries
			.Where(entry => string.Equals(entry.WeaponId, selectedSead.Weapon.Id, StringComparison.OrdinalIgnoreCase))
			.Sum(entry => entry.Count);
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-SELECTED: platform={selectedSead.Definition.Id}; "
			+ $"preset={selectedSead.Preset.Id}; weapon={selectedSead.Weapon.Id}; "
			+ $"stores={seadWeaponsPerSortie}; "
			+ $"costs={DescribeBudgetQuoteLines(selectedSead.Quote)}; "
			+ $"quote=${selectedSead.Quote.TotalUsd:N0}; balance=${availableSeadFunds:N0}");
		Unit seadAircraft = FulfillAircraftOrder("trm05.reverse-manual.sead-aircraft",
			selectedSead.Definition, selectedSead.Preset, selectedSead.Weapon.Id);
		LogAttackerBudgetState("after-sead-order");
		MountedWeapon? deliveredSeadWeapon = seadAircraft.Loadout.FirstOrDefault(mounted =>
			string.Equals(mounted.Definition.Id, selectedSead.Weapon.Id, StringComparison.OrdinalIgnoreCase));
		int deliveredSeadWeaponCount = deliveredSeadWeapon?.RemainingCount ?? 0;
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-AIRCRAFT: id={seadAircraft.Id}; "
			+ $"alive={seadAircraft.IsAlive}; faction={seadAircraft.Faction}; "
			+ $"platform={seadAircraft.Definition.Id}; homeAirport={seadAircraft.HomeAirportId}; "
			+ $"ground={seadAircraft.AircraftPhysics.GroundState}; weapon={selectedSead.Weapon.Id}; "
			+ $"expectedStores={seadWeaponsPerSortie}; actualStores={deliveredSeadWeaponCount}");
		if (deliveredSeadWeapon is null || deliveredSeadWeaponCount != seadWeaponsPerSortie)
			throw new InvalidOperationException($"机场订单必须按Core报价实际交付所选反辐射弹数："
				+ $"aircraft={seadAircraft.Definition.Id}; preset={selectedSead.Preset.Id}; "
				+ $"weapon={selectedSead.Weapon.Id}; expected={seadWeaponsPerSortie}; "
				+ $"actual={deliveredSeadWeaponCount}; worldSeed={template.WorldSeed}");
		int seadAircraftId = seadAircraft.Id;
		BudgetLedgerEntry[] hawkGrantEntries = world.GetBudgetLedgerSnapshot().Where(entry =>
			entry.RequestId == "defender-hawk" && entry.Kind == BudgetLedgerEntryKind.ScenarioGrant).ToArray();
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-TARGET-GRANT: matchingEntries={hawkGrantEntries.Length}");
		BudgetLedgerEntry hawkGrant = hawkGrantEntries.Single();
		int[] hawkGrantUnitIds = hawkGrant.Units.Select(unit => unit.UnitId).ToArray();
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-TARGET-GRANT: unitCount={hawkGrantUnitIds.Length}");
		int hawkId = hawkGrantUnitIds.Single();
		Unit? hawkCandidate = world.GetUnit(hawkId);
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-TARGET: unitId={hawkId}; exists={hawkCandidate is not null}");
		Unit hawk = hawkCandidate
			?? throw new InvalidOperationException("玩家SEAD任务的正式Hawk雷达/发射单元缺失。");
		double initialSeadHawkRangeKm = world.MeasureSurfaceDistanceKm(seadAircraft.X,
			seadAircraft.Y, hawk.X, hawk.Y);
		double longestHawkWeaponRangeKm = hawk.Loadout
			.Where(mounted => mounted.Definition.Role == WeaponRole.SurfaceToAir)
			.Select(mounted => mounted.Definition.RangeKm)
			.DefaultIfEmpty(0.0)
			.Max();
		double seadStandOffKm = longestHawkWeaponRangeKm + 5.0;
		if (!double.IsFinite(initialSeadHawkRangeKm) || initialSeadHawkRangeKm <= seadStandOffKm
			|| !double.IsFinite(longestHawkWeaponRangeKm) || longestHawkWeaponRangeKm <= 0.0)
			throw new InvalidOperationException($"玩家SEAD机场必须能沿目标方向提供防区外进场点："
				+ $"rangeKm={initialSeadHawkRangeKm:R}; hawkWeaponRangeKm={longestHawkWeaponRangeKm:R}; "
				+ $"requiredStandOffKm={seadStandOffKm:R}; hawk=({hawk.X:R};{hawk.Y:R}); "
				+ $"airport=({seadAircraft.X:R};{seadAircraft.Y:R})");
		double seadApproachFraction = (initialSeadHawkRangeKm - seadStandOffKm)
			/ initialSeadHawkRangeKm;
		double seadIngressWaypointXKm = seadAircraft.X
			+ (hawk.X - seadAircraft.X) * seadApproachFraction;
		double seadIngressWaypointYKm = seadAircraft.Y
			+ (hawk.Y - seadAircraft.Y) * seadApproachFraction;
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-INGRESS: targetRangeKm={initialSeadHawkRangeKm:R}; "
			+ $"hawkWeaponRangeKm={longestHawkWeaponRangeKm:R}; standOffKm={seadStandOffKm:R}; "
			+ $"hawkLoadout={string.Join("|", hawk.Loadout.Select(mounted =>
				$"{mounted.Definition.Id}:{mounted.RemainingCount}/{mounted.Definition.RangeKm:R}km"))}; "
			+ $"waypointKm=({seadIngressWaypointXKm:R};{seadIngressWaypointYKm:R})");
		bool seadRouteAccepted = world.SetManualMoveDestination(seadAircraft, seadIngressWaypointXKm,
			seadIngressWaypointYKm, out reason);
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-ROUTE: accepted={seadRouteAccepted}; "
			+ $"aircraft={seadAircraftId}; waypointKm=({seadIngressWaypointXKm:R};{seadIngressWaypointYKm:R}); "
			+ $"reason={reason}");
		if (!seadRouteAccepted)
			throw new InvalidOperationException($"SEAD战斗机必须从正式机场按手动航路起飞：{reason}");
		List<Projectile> seadProjectiles = new();
		HashSet<int> seadProjectileIds = new();
		bool seadAirborne = false;
		bool seadTargetSelected = false;
		string seadCueSource = "none";
		string lastSeadTrackDiagnostic = "尚未读取统一航迹。";
		string lastSeadRwrWarningDiagnostic = "尚未读取RWR。";
		string lastSeadEmitterDiagnostic = "尚未读取辐射源状态。";
		double? lastSeadTrackLastUpdateSeconds = null;
		string lastSeadFireReason = "尚未获得本机辐射源接触。";
		double seadIngressRouteDistanceKm = world.MeasureSurfaceDistanceKm(seadAircraft.X,
			seadAircraft.Y, seadIngressWaypointXKm, seadIngressWaypointYKm);
		double conservativeSeadCruiseSpeedKph = Math.Max(100.0, seadAircraft.MaxSpeedKph * 0.55);
		if (!double.IsFinite(seadIngressRouteDistanceKm) || seadIngressRouteDistanceKm <= 0.0
			|| !double.IsFinite(conservativeSeadCruiseSpeedKph) || conservativeSeadCruiseSpeedKph <= 0.0)
			throw new InvalidOperationException($"SEAD测试必须从真实机场位置计算有限的自有航路时限："
				+ $"routeKm={seadIngressRouteDistanceKm:R}; cruiseKph={conservativeSeadCruiseSpeedKph:R}");
		double conservativeIngressSeconds = seadIngressRouteDistanceKm
			/ conservativeSeadCruiseSpeedKph * 3600.0;
		double missileEngagementSeconds = selectedSead.Weapon.RangeKm
			/ Math.Max(0.1, selectedSead.Weapon.SpeedKmPerSecond) * 2.0
			+ selectedSead.Weapon.CooldownSeconds * 5.0 + 900.0;
		double maximumSeadWaitSeconds = conservativeIngressSeconds + missileEngagementSeconds;
		int maximumSeadSteps = (int)Math.Ceiling(maximumSeadWaitSeconds
			/ SimulationWorld.FixedSimulationStepSeconds);
		double nextSeadProgressLogSeconds = world.ElapsedSimulationSeconds + 300.0;
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-WINDOW: ingressRouteKm={seadIngressRouteDistanceKm:R}; "
			+ $"conservativeCruiseKph={conservativeSeadCruiseSpeedKph:R}; "
			+ $"ingressBoundSeconds={conservativeIngressSeconds:R}; "
			+ $"engagementBoundSeconds={missileEngagementSeconds:R}; "
			+ $"maximumWaitSeconds={maximumSeadWaitSeconds:R}");
		for (int step = 0; step < maximumSeadSteps && world.Outcome is null; step++)
		{
			if (!AdvanceBattleStep())
				break;
			seadAircraft = world.GetUnit(seadAircraftId) ?? seadAircraft;
			hawk = world.GetUnit(hawkId) ?? hawk;
			seadAirborne |= seadAircraft.IsAlive
				&& seadAircraft.AircraftPhysics.GroundState == AircraftGroundState.Airborne;
			if (!seadAircraft.IsAlive && seadProjectiles.All(projectile =>
				!projectile.IsAlive && !string.IsNullOrWhiteSpace(projectile.TerminalReason)))
				break;
			if (!seadAircraft.IsAlive)
				continue;
			if (seadAirborne && !seadTargetSelected)
			{
				IReadOnlyList<RadarContact> sensorContacts = world.GetRadarContacts(seadAircraft);
				IReadOnlyList<RwrThreatContact> rwrWarnings = world.GetRwrThreats(seadAircraft);
				double currentHawkRangeKm = world.MeasureSurfaceDistanceKm(seadAircraft.X,
					seadAircraft.Y, hawk.X, hawk.Y);
				lastSeadRwrWarningDiagnostic = string.Join("|", rwrWarnings
					.Where(contact => contact.EmitterUnitId == hawkId)
					.Select(contact => $"{contact.Stage}/{contact.Band}/bearing={contact.BearingDegrees:R}"));
				if (lastSeadRwrWarningDiagnostic.Length == 0)
					lastSeadRwrWarningDiagnostic = "none";
				lastSeadEmitterDiagnostic = $"rangeKm={currentHawkRangeKm:R}; "
					+ $"alive={hawk.IsAlive}; emission={hawk.RadarEmissionEnabled}; "
					+ $"band={hawk.Definition.RadarBand}; functions={hawk.Definition.EffectiveRadarFunctions}; "
					+ $"receiverRwr={seadAircraft.RwrDetectionKm:R}/"
					+ $"{string.Join(',', seadAircraft.RwrDetectableBands)}; "
					+ $"receiverCoverage={seadAircraft.RwrCoverageDegrees:R}";
				TacticalTrack hawkTrack = world.GetTacticalTracks(seadAircraft,
					sensorContacts, rwrWarnings).FirstOrDefault(track =>
						string.Equals(track.EntityId, hawk.TacticalEntityId, StringComparison.Ordinal));
				bool hasUnifiedHawkTrack = string.Equals(hawkTrack.EntityId,
					hawk.TacticalEntityId, StringComparison.Ordinal);
				if (hasUnifiedHawkTrack)
				{
					lastSeadTrackLastUpdateSeconds = hawkTrack.LastUpdate;
					string bearingText = hawkTrack.BearingDegrees?.ToString("R",
						CultureInfo.InvariantCulture) ?? "无方位";
					lastSeadTrackDiagnostic = $"{hawkTrack.Sources}@{bearingText}";
				}
				else
				{
					lastSeadTrackLastUpdateSeconds = null;
					lastSeadTrackDiagnostic = "缺少Hawk统一航迹。";
				}
				bool localRadarCue = false;
				bool localEsmCue = false;
				foreach (RadarContact contact in sensorContacts)
				{
					if (contact.UnitId != hawkId || contact.IsNetworkTrack)
						continue;
					localRadarCue |= contact.Sources.HasFlag(TacticalTrackSource.Radar);
					localEsmCue |= contact.Sources.HasFlag(TacticalTrackSource.Esm);
					if (localRadarCue && localEsmCue)
						break;
				}
				bool hasRwrCue = hasUnifiedHawkTrack
					&& hawkTrack.Sources.HasFlag(TacticalTrackSource.Rwr)
					&& hawkTrack.BearingDegrees.HasValue
					&& rwrWarnings.Any(contact => contact.EmitterUnitId == hawkId
						&& contact.BearingDegrees.HasValue);
				bool hasRadarCue = hasUnifiedHawkTrack
					&& hawkTrack.Sources.HasFlag(TacticalTrackSource.Radar)
					&& localRadarCue;
				bool hasEsmCue = hasUnifiedHawkTrack
					&& hawkTrack.Sources.HasFlag(TacticalTrackSource.Esm)
					&& localEsmCue;
				if (hasRwrCue || hasRadarCue || hasEsmCue)
				{
					seadTargetSelected = world.SetManualTarget(seadAircraft, hawk, out reason);
					if (seadTargetSelected)
						seadCueSource = hasRwrCue ? "RWR"
							: hasRadarCue ? "RADAR" : "ESM";
					else
						lastSeadFireReason = reason;
				}
				else
					lastSeadFireReason = "当前没有来自RWR/ESM/本机雷达的Hawk辐射航迹。";
			}
			MountedWeapon harm = seadAircraft.Loadout.Single(mounted =>
				mounted.Definition.Id == selectedSead.Weapon.Id);
			if (seadAirborne && seadTargetSelected && hawk.IsAlive && harm.RemainingCount > 0
				&& seadAircraft.CooldownSeconds <= 0.05)
			{
				if (world.CommandFire(seadAircraft, hawk, harm.Definition.Id, out reason))
				{
					foreach (Projectile projectile in world.Projectiles.Where(projectile =>
						projectile.SourceUnitId == seadAircraft.Id
						&& projectile.TargetUnitId == hawkId
						&& projectile.Weapon.Id == harm.Definition.Id))
					{
						if (seadProjectileIds.Add(projectile.Id))
						{
							seadProjectiles.Add(projectile);
							capturedSeadProjectileIds.Add(projectile.Id);
						}
					}
					lastSeadFireReason = $"{harm.Definition.Id}已由手动命令发射。";
					world.SetManualMoveDestination(seadAircraft, seadIngressWaypointXKm,
						seadIngressWaypointYKm, out _);
				}
				else if (!string.IsNullOrWhiteSpace(reason))
					lastSeadFireReason = reason;
			}
			if (world.ElapsedSimulationSeconds >= nextSeadProgressLogSeconds)
			{
				double remainingIngressKm = world.MeasureSurfaceDistanceKm(seadAircraft.X,
					seadAircraft.Y, seadIngressWaypointXKm, seadIngressWaypointYKm);
				Console.WriteLine("TECHTREE-PLAYER-SEAD-PROGRESS: "
					+ $"simSeconds={world.ElapsedSimulationSeconds.ToString("R", CultureInfo.InvariantCulture)}; "
					+ $"positionKm=({seadAircraft.X.ToString("R", CultureInfo.InvariantCulture)};"
					+ $"{seadAircraft.Y.ToString("R", CultureInfo.InvariantCulture)}); "
					+ $"altitudeKm={seadAircraft.AltitudeKm.ToString("R", CultureInfo.InvariantCulture)}; "
					+ $"speedKph={seadAircraft.AircraftPhysics.SpeedKph.ToString("R", CultureInfo.InvariantCulture)}; "
					+ $"flightPathDeg={seadAircraft.AircraftPhysics.FlightPathAngleDegrees.ToString("R", CultureInfo.InvariantCulture)}; "
					+ $"ingressRemainingKm={remainingIngressKm.ToString("R", CultureInfo.InvariantCulture)}; "
					+ $"hawkRangeKm={world.MeasureSurfaceDistanceKm(seadAircraft.X, seadAircraft.Y,
						hawk.X, hawk.Y).ToString("R", CultureInfo.InvariantCulture)}; "
					+ $"airborne={seadAirborne}; cue={seadCueSource}; selected={seadTargetSelected}; "
					+ $"unifiedTrack={lastSeadTrackDiagnostic}; rwr={lastSeadRwrWarningDiagnostic}; "
					+ $"emitter={lastSeadEmitterDiagnostic}; "
					+ $"unifiedTrackAgeSeconds={(lastSeadTrackLastUpdateSeconds is double trackUpdateSeconds
						&& double.IsFinite(trackUpdateSeconds)
						? Math.Max(0.0, world.ElapsedSimulationSeconds - trackUpdateSeconds)
							.ToString("R", CultureInfo.InvariantCulture) : "unknown")}; "
					+ $"harmRemaining={harm.RemainingCount}; "
					+ $"launches={seadProjectiles.Count}; activeMissiles={seadProjectiles.Count(projectile => projectile.IsAlive)}; "
					+ $"lastFire={lastSeadFireReason}");
				nextSeadProgressLogSeconds += 300.0;
			}
			bool allSeadResolved = seadProjectiles.All(projectile => !projectile.IsAlive
				&& !string.IsNullOrWhiteSpace(projectile.TerminalReason));
			if ((!hawk.IsAlive || harm.RemainingCount == 0) && allSeadResolved)
				break;
		}
		BudgetLedgerEntry[] seadKillRewards = world.GetBudgetLedgerSnapshot()
			.Where(entry => entry.Kind == BudgetLedgerEntryKind.UnitKillReward
				&& entry.RewardVictimUnitId == hawkId).ToArray();
		BudgetLedgerEntry? seadKillReward = seadKillRewards.Length == 1
			? seadKillRewards[0] : null;
		bool seadKillCreditVerified = seadKillReward is not null
			&& seadKillReward.Faction == Faction.Attacker
			&& seadKillReward.RewardSourceUnitId == seadAircraft.Id
			&& seadKillReward.RewardSourceProjectileId > 0
			&& seadProjectileIds.Contains(seadKillReward.RewardSourceProjectileId)
			&& string.Equals(seadKillReward.RewardWeaponDefinitionId, selectedSead.Weapon.Id,
				StringComparison.OrdinalIgnoreCase)
			&& seadKillReward.AmountUsd > 0;
		string seadFinalAircraftState = $"alive={seadAircraft.IsAlive}; "
			+ $"ground={seadAircraft.AircraftPhysics.GroundState}; "
			+ $"positionKm=({seadAircraft.X.ToString("R", CultureInfo.InvariantCulture)};"
			+ $"{seadAircraft.Y.ToString("R", CultureInfo.InvariantCulture)}); "
			+ $"altitudeKm={seadAircraft.AltitudeKm.ToString("R", CultureInfo.InvariantCulture)}; "
			+ $"speedKph={seadAircraft.AircraftPhysics.SpeedKph.ToString("R", CultureInfo.InvariantCulture)}; "
			+ $"flightPathDeg={seadAircraft.AircraftPhysics.FlightPathAngleDegrees.ToString("R", CultureInfo.InvariantCulture)}; "
			+ $"ingressRemainingKm={world.MeasureSurfaceDistanceKm(seadAircraft.X, seadAircraft.Y,
				seadIngressWaypointXKm, seadIngressWaypointYKm).ToString("R", CultureInfo.InvariantCulture)}";
		string seadProjectileOutcomes = seadProjectiles.Count == 0 ? "none"
			: string.Join(" | ", seadProjectiles.Select(projectile =>
				$"{projectile.Id}:{projectile.Weapon.Id}/alive={projectile.IsAlive}/"
				+ $"phase={projectile.GuidancePhase}/terminal={projectile.TerminalReason ?? "none"}/"
				+ $"age={projectile.AgeSeconds:R}/positionKm=({projectile.X:R};{projectile.Y:R};"
				+ $"{projectile.AltitudeKm:R})"));
		string seadFinalTrackAgeSeconds = lastSeadTrackLastUpdateSeconds is double finalTrackUpdateSeconds
			&& double.IsFinite(finalTrackUpdateSeconds)
			? Math.Max(0.0, world.ElapsedSimulationSeconds - finalTrackUpdateSeconds)
				.ToString("R", CultureInfo.InvariantCulture)
			: "unknown";
		if (!seadAirborne || !seadTargetSelected || seadProjectiles.Count == 0 || hawk.IsAlive
			|| !seadProjectiles.Any(projectile => projectile.TerminalReason == "proximity_hit")
			|| !seadKillCreditVerified
			|| seadProjectiles.Any(projectile => projectile.IsAlive
				|| string.IsNullOrWhiteSpace(projectile.TerminalReason)))
			throw new InvalidOperationException($"玩家必须通过真实RWR/ESM/本机雷达辐射接触、Core手动开火与{selectedSead.Weapon.Id}近炸命中及唯一Core击毁归因奖励压制Hawk："
				+ $"airborne={seadAirborne}; cue={seadCueSource}; selected={seadTargetSelected}; "
				+ $"unifiedTrack={lastSeadTrackDiagnostic}; "
				+ $"rwr={lastSeadRwrWarningDiagnostic}; emitter={lastSeadEmitterDiagnostic}; "
				+ $"launches={seadProjectiles.Count}; hits={seadProjectiles.Count(projectile => projectile.TerminalReason == "proximity_hit")}; "
				+ $"killCredit={seadKillCreditVerified}; killRewards={seadKillRewards.Length}; "
				+ $"killSourceFaction={seadKillReward?.Faction}; killSourceUnit={seadKillReward?.RewardSourceUnitId}; "
				+ $"killSourceProjectile={seadKillReward?.RewardSourceProjectileId}; "
				+ $"killSourceWeapon={seadKillReward?.RewardWeaponDefinitionId}; "
				+ $"ownship={seadFinalAircraftState}; projectileOutcomes={seadProjectileOutcomes}; "
				+ $"unifiedTrackAgeSeconds={seadFinalTrackAgeSeconds}; "
				+ $"targetAlive={hawk.IsAlive}; targetHp={hawk.HitPoints:R}; outcome={world.Outcome ?? "ongoing"}; "
				+ $"worldSeed={template.WorldSeed}; elapsed={world.ElapsedSimulationSeconds:R}; reason={lastSeadFireReason}");
		Console.WriteLine($"TECHTREE-PLAYER-SEAD-SUPPRESSION: platform={selectedSead.Definition.Id}; "
			+ $"weapon={selectedSead.Weapon.Id}; cue={seadCueSource}; launches={seadProjectiles.Count}; "
			+ $"rwr={lastSeadRwrWarningDiagnostic}; emitter={lastSeadEmitterDiagnostic}; "
			+ $"hits={seadProjectiles.Count(projectile => projectile.TerminalReason == "proximity_hit")}; "
			+ $"killReward=${seadKillReward!.AmountUsd:N0}; "
			+ $"target=defender-hawk; destroyed={!hawk.IsAlive}; worldSeed={template.WorldSeed}; "
			+ $"elapsed={world.ElapsedSimulationSeconds:R}; PASS");
		LogAttackerBudgetState("after-sead-suppression");
		List<(UnitDefinition Definition, LoadoutPreset Preset, WeaponDefinition Weapon,
			BudgetPurchaseQuote Quote)> strikeOptions = new();
		if (openingAirports.Length > 0)
		{
			foreach (string definitionId in attackAviation.UnlockUnitDefinitionIds)
			{
				if (!catalog.TryGetUnit(definitionId, out UnitDefinition definition)
					|| definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
					continue;
				foreach (LoadoutPreset authoredPreset in catalog.GetLoadoutPresets(definition))
				{
					// Aircraft guns remain in the simulation and on their platform definitions,
					// but they are not selectable offensive aircraft stores. Build this test's
					// actual custom missile loadout without gun ammunition and quote that exact
					// loadout through Core; air-defense gun platforms use a separate path.
					LoadoutPreset preset = authoredPreset with
					{
						Entries = authoredPreset.Entries.Where(entry =>
							!catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition mountedWeapon)
							|| mountedWeapon.Role != WeaponRole.Gun).ToArray()
					};
					foreach (LoadoutEntry entry in preset.Entries.Where(entry => entry.Count > 0))
					{
						if (!catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
							|| weapon.Role is not (WeaponRole.AirToGround or WeaponRole.AntiRadiation
								or WeaponRole.AntiShip or WeaponRole.Ballistic)
							|| !world.TryGetBudgetAircraftOrderQuote(definition.Id, Faction.Attacker,
								openingAirports[0].AirportUnitId, preset.Entries,
								out BudgetPurchaseQuote? quote, out _)
							|| quote is null)
							continue;
						strikeOptions.Add((definition, preset, weapon, quote));
					}
				}
			}
		}
		Assert(strikeOptions.Count > 0,
			$"研究解锁的航空目录必须至少有一份实际可报价的对地挂载：{reason}");
		long currentAttackBalance = world.TryGetBudgetBalance(Faction.Attacker,
			out long availableAttackFunds, out reason)
			? availableAttackFunds : throw new InvalidOperationException(reason);
		(UnitDefinition Definition, LoadoutPreset Preset, WeaponDefinition Weapon,
			BudgetPurchaseQuote Quote) cheapestStrike = strikeOptions
			.OrderBy(option => option.Quote.TotalUsd)
			.ThenBy(option => option.Definition.Id, StringComparer.OrdinalIgnoreCase)
			.ThenBy(option => option.Preset.Id, StringComparer.OrdinalIgnoreCase)
			.ThenBy(option => option.Weapon.Id, StringComparer.OrdinalIgnoreCase)
			.First();
		var affordableStrikeOptions = strikeOptions
			.Where(option => option.Quote.TotalUsd <= currentAttackBalance)
			.ToArray();
		if (affordableStrikeOptions.Length == 0)
			throw new InvalidOperationException($"当前Core余额无法采购任何解锁的航空打击配置："
				+ $"sim={world.ElapsedSimulationSeconds:R}; balance=${currentAttackBalance:N0}; "
				+ $"transactions={DescribeAttackerBudgetTransactions()}; "
				+ $"cheapest={cheapestStrike.Definition.Id}/"
				+ $"{cheapestStrike.Preset.Id}/{cheapestStrike.Weapon.Id}; "
				+ $"quote=${cheapestStrike.Quote.TotalUsd:N0}; "
				+ $"costs={DescribeBudgetQuoteLines(cheapestStrike.Quote)}。");
		// Use the Core's actual warhead-mass damage input to choose a cost-efficient
		// authored sortie for this integration test. The selector affects only the
		// loadout choice; all detection, hits, damage, and victory remain Core-driven.
		double ModeledWarheadMassPerUsd((UnitDefinition Definition, LoadoutPreset Preset,
			WeaponDefinition Weapon, BudgetPurchaseQuote Quote) option) =>
			option.Weapon.WarheadKg * option.Preset.Entries
				.Where(entry => string.Equals(entry.WeaponId, option.Weapon.Id,
					StringComparison.OrdinalIgnoreCase))
				.Sum(entry => entry.Count)
			/ Math.Max(1.0, option.Quote.TotalUsd);
		int StrikeWeaponCount((UnitDefinition Definition, LoadoutPreset Preset,
			WeaponDefinition Weapon, BudgetPurchaseQuote Quote) option) =>
			option.Preset.Entries
				.Where(entry => string.Equals(entry.WeaponId, option.Weapon.Id,
					StringComparison.OrdinalIgnoreCase))
				.Sum(entry => entry.Count);
		// The sortie selector must leave enough real Core funds to buy at least one
		// aircraft for each remaining objective, accounting only for rewards earned
		// by objectives completed before that order. Future objective rewards cannot
		// finance earlier purchases.
		long sustainableQuoteCeilingUsd = currentAttackBalance;
		long rewardsEarnedBeforePlannedOrderUsd = 0;
		for (int plannedOrder = 1; plannedOrder <= objectives.Length; plannedOrder++)
		{
			if (plannedOrder > 1)
				rewardsEarnedBeforePlannedOrderUsd += objectives[plannedOrder - 2].TargetRewardUsd;
			sustainableQuoteCeilingUsd = Math.Min(sustainableQuoteCeilingUsd,
				(currentAttackBalance + rewardsEarnedBeforePlannedOrderUsd) / plannedOrder);
		}
		var repeatablyAffordableStrikeOptions = affordableStrikeOptions
			.Where(option => option.Quote.TotalUsd <= sustainableQuoteCeilingUsd)
			.ToArray();
		if (repeatablyAffordableStrikeOptions.Length == 0)
			throw new InvalidOperationException($"当前真实预算无法为每个剩余目标至少采购一次同配置攻击机："
				+ $"balance=${currentAttackBalance:N0}; sustainableQuoteCeiling=${sustainableQuoteCeilingUsd:N0}; "
				+ $"remainingObjectives={objectives.Length}; "
				+ $"cheapestAffordable={cheapestStrike.Definition.Id}/"
				+ $"{cheapestStrike.Preset.Id}/{cheapestStrike.Weapon.Id}; "
				+ $"quote=${cheapestStrike.Quote.TotalUsd:N0}; "
				+ $"costs={DescribeBudgetQuoteLines(cheapestStrike.Quote)}。");
		(UnitDefinition Definition, LoadoutPreset Preset, WeaponDefinition Weapon,
		BudgetPurchaseQuote Quote) selectedStrike = repeatablyAffordableStrikeOptions
			.OrderByDescending(ModeledWarheadMassPerUsd)
			.ThenByDescending(StrikeWeaponCount)
			.ThenBy(option => option.Quote.TotalUsd)
			.ThenBy(option => option.Definition.Id, StringComparer.OrdinalIgnoreCase)
			.ThenBy(option => option.Preset.Id, StringComparer.OrdinalIgnoreCase)
			.ThenBy(option => option.Weapon.Id, StringComparer.OrdinalIgnoreCase)
			.First();
		UnitDefinition strikeDefinition = selectedStrike.Definition;
		LoadoutPreset strikePreset = selectedStrike.Preset;
		WeaponDefinition strikeWeapon = selectedStrike.Weapon;
		BudgetPurchaseQuote sampleQuote = selectedStrike.Quote;
		int weaponCountPerSortie = strikePreset.Entries.Single(entry => entry.WeaponId == strikeWeapon.Id).Count;
		double modeledWarheadMassPerSortieKg = strikeWeapon.WarheadKg * weaponCountPerSortie;
		double maximumMissileResolutionSeconds = strikeWeapon.RangeKm
			/ Math.Max(0.1, strikeWeapon.SpeedKmPerSecond) * 1.4
			+ Math.Max(0, weaponCountPerSortie - 1) * strikeWeapon.CooldownSeconds + 120.0;
		long sortieBudgetCeiling = (currentAttackBalance + objectives.Sum(item => item.TargetRewardUsd))
			/ Math.Max(1, sampleQuote.TotalUsd);
		Console.WriteLine($"TECHTREE-PLAYER-ATTACK-SELECTED: platform={strikeDefinition.Id}; preset={strikePreset.Id}; "
			+ $"weapon={strikeWeapon.Id}; quote=${sampleQuote.TotalUsd:N0}; balance=${currentAttackBalance:N0}; "
			+ $"weaponsPerSortie={weaponCountPerSortie}; modeledWarheadMassKg={modeledWarheadMassPerSortieKg:R}; "
			+ $"warheadKgPerUsd={ModeledWarheadMassPerUsd(selectedStrike):R}; "
			+ $"sustainableQuoteCeiling=${sustainableQuoteCeilingUsd:N0}; aircraftGunStores=excluded; "
			+ $"sortieBudgetCeiling={sortieBudgetCeiling}");
		int maximumSorties = (int)Math.Clamp(sortieBudgetCeiling + 2, 3L, 40L);
		int sortieCount = 0;
		int manualLaunchCount = 0;
		int localContactSortieCount = 0;
		int airborneSortieCount = 0;

		Unit ProcureStrikeAircraft()
		{
			sortieCount++;
			if (sortieCount > maximumSorties)
				throw new InvalidOperationException($"真实预算最多支持的{strikeDefinition.Id}出击数已耗尽："
					+ $"{sortieCount - 1}/{maximumSorties}。");
			string orderId = $"trm05.reverse-manual.{strikeDefinition.Id}-{sortieCount:D2}";
			Unit aircraft = FulfillAircraftOrder(orderId, strikeDefinition, strikePreset, strikeWeapon.Id);
			fulfilledOrderIds.Add(orderId);
			return aircraft;
		}
		void RestoreAfterFirstObjective()
		{
			if (savedAfterFirstObjective || world.Outcome is not null)
				return;
			int completeCount = world.GetBudgetScenarioObjectiveProgressSnapshot().Count(item =>
				item.VictoryFaction == Faction.Attacker
				&& item.Kind == BudgetScenarioObjectiveKind.DestroyAsset
				&& targetUnitIds.ContainsKey(item.ObjectiveId) && item.IsComplete);
			if (completeCount != 1)
				return;
			BudgetLedgerEntry[] beforeRewards = world.GetBudgetLedgerSnapshot().Where(entry =>
				entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
				&& targetUnitIds.Values.Contains(entry.RewardVictimUnitId)).ToArray();
			long balanceBefore = world.TryGetBudgetBalance(Faction.Attacker, out long currentBalance, out reason)
				? currentBalance : throw new InvalidOperationException(reason);
			string[] progressBefore = world.GetBudgetScenarioObjectiveProgressSnapshot()
				.Where(item => item.VictoryFaction == Faction.Attacker)
				.OrderBy(item => item.ObjectiveId, StringComparer.OrdinalIgnoreCase)
				.Select(item => item.ObjectiveId + "=" + item.IsComplete).ToArray();
			SavedGameState saved = JsonSerializer.Deserialize<SavedGameState>(
				JsonSerializer.Serialize(world.ExportState()))
				?? throw new InvalidOperationException("首个目标摧毁后的反向战局保存失败。");
			SimulationWorld restored = new(seed: template.WorldSeed, catalog: catalog)
			{
				Mode = GameMode.FreeBattle
			};
			if (!restored.ImportState(saved, out reason))
				throw new InvalidOperationException($"首个目标奖励后的运行态必须恢复：{reason}");
			world = restored;
			long balanceAfter = world.TryGetBudgetBalance(Faction.Attacker, out long restoredBalance, out reason)
				? restoredBalance : throw new InvalidOperationException(reason);
			BudgetLedgerEntry[] afterRewards = world.GetBudgetLedgerSnapshot().Where(entry =>
				entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
				&& targetUnitIds.Values.Contains(entry.RewardVictimUnitId)).ToArray();
			string[] progressAfter = world.GetBudgetScenarioObjectiveProgressSnapshot()
				.Where(item => item.VictoryFaction == Faction.Attacker)
				.OrderBy(item => item.ObjectiveId, StringComparer.OrdinalIgnoreCase)
				.Select(item => item.ObjectiveId + "=" + item.IsComplete).ToArray();
			if (!world.BattleStarted || world.Outcome is not null || balanceAfter != balanceBefore
				|| beforeRewards.Length != 1 || afterRewards.Length != 1
				|| afterRewards[0].RequestId != beforeRewards[0].RequestId
				|| afterRewards[0].AmountUsd != beforeRewards[0].AmountUsd
				|| !progressAfter.SequenceEqual(progressBefore, StringComparer.Ordinal))
				throw new InvalidOperationException("读档必须精确保留已摧毁目标、唯一奖励、余额与其余任务进度。");
			savedAfterFirstObjective = true;
		}

		BudgetDeploymentZone defenderDeploymentZone = template.Rules.DeploymentZones
			.Single(zone => zone.Faction == Faction.Defender);
		double defenderIngressXKm = (defenderDeploymentZone.MinimumXKm + defenderDeploymentZone.MaximumXKm) * 0.5;
		double defenderIngressYKm = (defenderDeploymentZone.MinimumYKm + defenderDeploymentZone.MaximumYKm) * 0.5;
		(double XKm, double YKm)[] defenderZoneCorners =
		[
			(defenderDeploymentZone.MinimumXKm, defenderDeploymentZone.MinimumYKm),
			(defenderDeploymentZone.MinimumXKm, defenderDeploymentZone.MaximumYKm),
			(defenderDeploymentZone.MaximumXKm, defenderDeploymentZone.MinimumYKm),
			(defenderDeploymentZone.MaximumXKm, defenderDeploymentZone.MaximumYKm)
		];
		double defenderZoneRadiusKm = defenderZoneCorners.Max(corner => world.MeasureSurfaceDistanceKm(
			defenderIngressXKm, defenderIngressYKm, corner.XKm, corner.YKm));
		foreach (BudgetScenarioObjective objective in objectives)
		{
			int targetId = targetUnitIds[objective.Id];
			while (world.Outcome is null && elapsedBattleSteps < maximumBattleSteps
				&& world.GetUnit(targetId) is Unit unfinishedTarget && unfinishedTarget.IsAlive)
			{
				Unit target = unfinishedTarget;
				Unit aircraft = ProcureStrikeAircraft();
				int aircraftId = aircraft.Id;
				if (!world.SetManualMoveDestination(aircraft, defenderIngressXKm, defenderIngressYKm, out reason))
					throw new InvalidOperationException($"攻击机必须经手动移动命令从机场出动：{reason}");
				double initialTargetHitPoints = target.HitPoints;
				bool airborne = false;
				bool targetSelected = false;
				bool localContactObserved = false;
				List<Projectile> sortieStrikes = new();
				HashSet<int> sortieProjectileIds = new();
				string lastFireReason = "未进入武器包线。";
				double transitDistanceKm = world.MeasureSurfaceDistanceKm(aircraft.X, aircraft.Y,
					defenderIngressXKm, defenderIngressYKm) + defenderZoneRadiusKm;
				double conservativeSpeedKph = Math.Max(120.0, aircraft.Definition.MaxSpeedKph * 0.55);
				double maximumSortieSeconds = transitDistanceKm / (conservativeSpeedKph / 3600.0) * 6.0
					+ maximumMissileResolutionSeconds + 1800.0;
				int maximumSortieSteps = (int)Math.Ceiling(maximumSortieSeconds
					/ SimulationWorld.FixedSimulationStepSeconds);
				for (int step = 0; step < maximumSortieSteps && world.Outcome is null; step++)
				{
					if (!AdvanceBattleStep())
						break;
					// Core removes destroyed entities from the live world at fixed-step cleanup.
					// Keep the captured references so this test can observe their real terminal state.
					aircraft = world.GetUnit(aircraftId) ?? aircraft;
					target = world.GetUnit(targetId) ?? target;
				if (!aircraft.IsAlive && sortieStrikes.Count == 0)
					break;
					airborne |= aircraft.IsAlive
						&& aircraft.AircraftPhysics.GroundState == AircraftGroundState.Airborne;
					RadarContact targetContact = default;
					bool hasPreciseLocalContact = false;
					if (aircraft.IsAlive && airborne)
					{
						targetContact = world.GetRadarContacts(aircraft).FirstOrDefault(contact =>
							contact.UnitId == target.Id && !contact.IsNetworkTrack && contact.HasPreciseRange);
						hasPreciseLocalContact = targetContact.UnitId == target.Id;
						localContactObserved |= hasPreciseLocalContact;
					}
					if (hasPreciseLocalContact && !targetSelected)
					{
						targetSelected = world.SetManualTarget(aircraft, target, out reason);
						if (!targetSelected)
							lastFireReason = reason;
					}
					if (aircraft.IsAlive && target.IsAlive && targetSelected && hasPreciseLocalContact)
					{
						MountedWeapon selectedWeapon = aircraft.Loadout.Single(mounted =>
							mounted.Definition.Id == strikeWeapon.Id);
						if (targetContact.ActualDistanceKm <= selectedWeapon.Definition.RangeKm
							&& selectedWeapon.RemainingCount > 0 && aircraft.CooldownSeconds <= 0.05)
						{
							if (world.CommandFire(aircraft, target, selectedWeapon.Definition.Id, out reason))
							{
								manualLaunchCount++;
								foreach (Projectile projectile in world.Projectiles.Where(projectile =>
									projectile.SourceUnitId == aircraft.Id
									&& projectile.TargetUnitId == target.Id
									&& projectile.Weapon.Id == selectedWeapon.Definition.Id))
								{
									if (sortieProjectileIds.Add(projectile.Id))
										sortieStrikes.Add(projectile);
									if (capturedStrikeIds.Add(projectile.Id))
										capturedStrikes.Add(projectile.Id, projectile);
								}
							}
							else
								lastFireReason = reason;
						}
					}
					bool allStrikesResolved = sortieStrikes.Count > 0
						&& sortieStrikes.All(projectile => !projectile.IsAlive
							&& !string.IsNullOrWhiteSpace(projectile.TerminalReason));
					bool storesExpended = aircraft.Loadout.Single(mounted =>
						mounted.Definition.Id == strikeWeapon.Id).RemainingCount == 0;
					if (allStrikesResolved && (!aircraft.IsAlive || !target.IsAlive || storesExpended))
						break;
				}
				if (!aircraft.IsAlive && sortieStrikes.Count == 0)
				{
					world.TryGetBudgetBalance(Faction.Attacker, out long balanceAfterLoss, out _);
					Console.WriteLine($"TECHTREE-PLAYER-ATTACK-SORTIE: target={objective.Id}; "
						+ $"aircraft={strikeDefinition.Id}/{aircraft.Id}; airborne={airborne}; launched=0; "
						+ $"aircraftAlive=False; targetHp={target.HitPoints:R}; "
						+ $"balance=${balanceAfterLoss:N0}; defenderResponses={observedDefenderResponseIds.Count}");
					continue;
				}
				if (!airborne || !targetSelected || !localContactObserved || sortieStrikes.Count == 0)
					throw new InvalidOperationException($"玩家{strikeDefinition.Id}必须起飞、依靠本机接触目标并手动发射"
						+ $"{strikeWeapon.Id}："
						+ $"aircraft={aircraft.Definition.Id}/{aircraft.IsAlive}; airborne={airborne}; selected={targetSelected}; "
						+ $"localContact={localContactObserved}; launches={sortieStrikes.Count}; reason={lastFireReason}; "
						+ $"target={objective.Id}/{target.HitPoints:R}; outcome={world.Outcome ?? "ongoing"}");
				airborneSortieCount++;
				localContactSortieCount++;
				if (sortieStrikes.Any(projectile => projectile.IsAlive
					|| string.IsNullOrWhiteSpace(projectile.TerminalReason)))
					throw new InvalidOperationException($"进入下一笔航空订单前，当前出击弹体必须由Core结算："
						+ $"target={objective.Id}; shots={string.Join(',', sortieStrikes.Select(projectile =>
							$"{projectile.Id}:{projectile.TerminalReason}/{projectile.IsAlive}"))}");
				world.TryGetBudgetBalance(Faction.Attacker, out long balanceAfterSortie, out _);
				Console.WriteLine($"TECHTREE-PLAYER-ATTACK-SORTIE: target={objective.Id}; "
					+ $"aircraft={strikeDefinition.Id}/{aircraft.Id}; airborne={airborne}; "
					+ $"launched={sortieStrikes.Count}; hits={sortieStrikes.Count(projectile => projectile.TerminalReason == "proximity_hit")}; "
					+ $"intercepted={sortieStrikes.Count(projectile => projectile.TerminalReason == "intercepted")}; "
					+ $"aircraftAlive={aircraft.IsAlive}; targetHp={target.HitPoints:R}; "
					+ $"balance=${balanceAfterSortie:N0}; defenderResponses={observedDefenderResponseIds.Count}");
				if (world.GetUnit(targetId) is not { IsAlive: true })
				{
					BudgetLedgerEntry[] rewards = world.GetBudgetLedgerSnapshot().Where(entry =>
						entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
						&& entry.RewardVictimUnitId == targetId).ToArray();
					if (rewards.Length != 1 || rewards[0].AmountUsd != objective.TargetRewardUsd)
						throw new InvalidOperationException($"目标必须通过真实Core毁伤获得一次且金额正确的奖励："
							+ $"objective={objective.Id}; count={rewards.Length}; "
							+ $"amount={(rewards.Length == 1 ? rewards[0].AmountUsd : 0)}");
					RestoreAfterFirstObjective();
				}
				else if (target.HitPoints >= initialTargetHitPoints && sortieStrikes.Count == 0)
				{
					throw new InvalidOperationException($"出击未产生弹体或目标毁伤：{objective.Id}。");
				}
			}
		}
		BudgetScenarioObjectiveProgress[] finalObjectives = world.GetBudgetScenarioObjectiveProgressSnapshot()
			.Where(item => item.VictoryFaction == Faction.Attacker
				&& item.Kind == BudgetScenarioObjectiveKind.DestroyAsset
				&& targetUnitIds.ContainsKey(item.ObjectiveId)).ToArray();
		BudgetLedgerEntry[] finalRewards = world.GetBudgetLedgerSnapshot().Where(entry =>
			entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
			&& targetUnitIds.Values.Contains(entry.RewardVictimUnitId)).ToArray();
		Assert(finalObjectives.Length == 3 && finalObjectives.All(item => item.IsComplete)
			&& targetUnitIds.Values.All(id => world.GetUnit(id) is not { IsAlive: true })
			&& world.Outcome == "预算作战胜利：进攻方完成关卡目标。"
			&& finalRewards.Length == 3
			&& finalRewards.Select(entry => entry.RewardVictimUnitId).Distinct().Count() == 3
			&& finalRewards.Select(entry => entry.RequestId).Distinct(StringComparer.Ordinal).Count() == 3
			&& fulfilledOrderIds.Count == sortieCount && sortieCount > 0
			&& manualLaunchCount == capturedStrikeIds.Count && manualLaunchCount > 0
			&& localContactSortieCount > 0 && airborneSortieCount > 0
			&& savedAfterFirstObjective
			&& (observedDefenderResponseIds.Count > 0 || observedDefenderInterceptors.Count > 0),
			$"反向战局必须经玩家真实预算/机场/传感器/手动开火流程摧毁三目标，在同场验证AI防守、存读档与唯一奖励；"
			+ $"objectives={string.Join(',', finalObjectives.Select(item => item.ObjectiveId + '=' + item.IsComplete))}; "
			+ $"orders={fulfilledOrderIds.Count}; sorties={sortieCount}; launches={manualLaunchCount}; "
			+ $"hits={capturedStrikes.Values.Count(projectile => projectile.TerminalReason == "proximity_hit")}; "
			+ $"defenderResponses={observedDefenderResponseIds.Count}; "
			+ $"defenderInterceptors={observedDefenderInterceptors.Count}; "
			+ $"attackerInterceptors={observedAttackerInterceptors.Count}; saved={savedAfterFirstObjective}; "
			+ $"elapsed={world.ElapsedSimulationSeconds:R}; steps={elapsedBattleSteps}/{maximumBattleSteps}; "
			+ $"outcome={world.Outcome ?? "ongoing"}; {reason}");
		Assert(finalRewards.All(reward => world.GetBudgetLedgerSnapshot()
			.Count(entry => entry.RequestId == reward.RequestId) == 1),
			"奖励结算请求必须唯一，存档恢复或目标重复评估不能使账本重复入账。");
		Console.WriteLine($"TECHTREE-PLAYER-ATTACK-THREE-TARGETS: research={attackAviation.Id}; "
			+ $"platform={strikeDefinition.Id}; preset={strikePreset.Id}; weapon={strikeWeapon.Id}; "
			+ $"quote=${sampleQuote.TotalUsd:N0}; objectives=3; orders={fulfilledOrderIds.Count}; "
			+ $"sorties={sortieCount}; manualLaunches={manualLaunchCount}; "
			+ $"hits={capturedStrikes.Values.Count(projectile => projectile.TerminalReason == "proximity_hit")}; "
			+ $"defenderResponses={observedDefenderResponseIds.Count}; "
			+ $"defenderInterceptors={observedDefenderInterceptors.Count}; "
			+ $"attackerInterceptors={observedAttackerInterceptors.Count}; partialSaveReload={savedAfterFirstObjective}; "
			+ $"targetRewards={finalRewards.Length}; elapsed={world.ElapsedSimulationSeconds:R}; "
			+ $"outcome={world.Outcome}; PASS");
	}

	private static void VerifyAiAirDefenseResponse(BudgetScenarioTemplate template,
		SimulationContentCatalog catalog)
	{
		string reason;
		Assert(template.Rules.PlayerFaction == Faction.Defender
			&& template.InitialAssets.Any(asset => asset.RequestId == "defender-hawk")
			&& template.InitialAssets.Any(asset => asset.RequestId == "defender-gepard"),
			"自动防空响应场景必须保留正式科技树包中的守方雷达防空与自行高炮。");
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, null,
			out SimulationWorld? candidate, out reason) && candidate is not null,
			$"正式科技树包隔离副本必须能创建AI打击/防空响应场景：{reason}");
		SimulationWorld world = candidate!;
		Assert(world.StartFreeBattle(out reason), $"AI打击/防空响应场景必须进入Core战斗：{reason}");

		BudgetAircraftOrderSnapshot? order = null;
		for (int step = 0; step < 120; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			order = world.GetBudgetAircraftOrderSnapshots().SingleOrDefault(snapshot =>
				snapshot.Faction == Faction.Attacker
				&& snapshot.RequestId.StartsWith("ai-air-", StringComparison.Ordinal));
			if (order is not null)
				break;
		}
		Assert(order is not null && order.Status == BudgetAircraftOrderStatus.Pending,
			"AI必须先依正常科研/共享账本/机场流程提交真实攻击机订单，才能触发敌方防空响应。");

		for (int step = 0; step < 100
			&& world.GetBudgetAircraftOrderSnapshots().Single(snapshot => snapshot.RequestId == order!.RequestId).Status
				== BudgetAircraftOrderStatus.Pending; step++)
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
		BudgetAircraftOrderSnapshot fulfilled = world.GetBudgetAircraftOrderSnapshots()
			.Single(snapshot => snapshot.RequestId == order!.RequestId);
		Assert(fulfilled.Status == BudgetAircraftOrderStatus.Fulfilled && fulfilled.FulfilledUnitId.HasValue,
			"AI攻击机必须由机场fixed-step生产履约进入防空响应试验，不得地图空投。");
		Unit aircraft = world.GetUnit(fulfilled.FulfilledUnitId!.Value)
			?? throw new InvalidOperationException("AI机场订单履约后缺少测试攻击机实体。");
		for (int step = 0; step < 1200
			&& aircraft.AircraftPhysics.GroundState != AircraftGroundState.Airborne; step++)
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(aircraft.AircraftPhysics.GroundState == AircraftGroundState.Airborne
			&& aircraft.Faction == Faction.Attacker && aircraft.AutoControl,
			"防空响应试验中的AI飞机必须先从合法机场实际离地并由自动控制器接管。");

		Unit[] defenders = world.Units.Where(unit => unit.IsAlive && unit.Faction == Faction.Defender
			&& unit.Definition.Id is "improved_hawk_m192" or "gepard").ToArray();
		Assert(defenders.Length == 2, "自动防空响应必须使用正式场景内的Hawk与Gepard实体。");
		HashSet<int> defenderIds = defenders.Select(unit => unit.Id).ToHashSet();
		BudgetScenarioObjective attackObjective = template.Rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == Faction.Attacker).Conditions.Single();
		BudgetLedgerEntry targetGrant = world.GetBudgetLedgerSnapshot()
			.Single(entry => entry.RequestId == attackObjective.AssetRequestId);
		Unit strikeTarget = world.GetUnit(targetGrant.Units.Single().UnitId)
			?? throw new InvalidOperationException("同场攻防目标未能从真实初始资产账本解析。");
		double strikeTargetStartingHitPoints = strikeTarget.HitPoints;
		double aircraftStartingHitPoints = aircraft.HitPoints;
		bool fireQualityTrackObserved = false;
		Projectile? defensiveShot = null;
		Projectile? offensiveShot = null;
		Dictionary<int, Projectile> defensiveProjectilesById = new();
		List<Projectile> incomingStrikeProjectiles = new();
		HashSet<int> incomingStrikeProjectileIds = new();
		List<SimulationWorld.ProjectileInterceptionSnapshot> resolvedInterceptions = new();
		world.ProjectileInterceptionResolved += resolvedInterceptions.Add;
		List<string> trace = new();
		for (int step = 0; step < 44000 && world.Outcome is null; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			foreach (Projectile candidateProjectile in world.Projectiles)
			{
				if (candidateProjectile.SourceUnitId == aircraft.Id
					&& candidateProjectile.TargetUnitId == strikeTarget.Id
					&& candidateProjectile.Weapon.Role == WeaponRole.AirToGround
					&& incomingStrikeProjectileIds.Add(candidateProjectile.Id))
					incomingStrikeProjectiles.Add(candidateProjectile);
			}
			foreach (Projectile candidateProjectile in world.Projectiles)
			{
				if (defenderIds.Contains(candidateProjectile.SourceUnitId)
					&& candidateProjectile.Faction == Faction.Defender
					&& candidateProjectile.TargetUnitId == aircraft.Id
					&& candidateProjectile.Weapon.Role is WeaponRole.SurfaceToAir or WeaponRole.Gun)
					defensiveProjectilesById[candidateProjectile.Id] = candidateProjectile;
			}
			foreach (Unit defender in defenders)
			{
				RadarContact contact = world.GetRadarContacts(defender)
					.FirstOrDefault(item => item.UnitId == aircraft.Id);
				if (contact.UnitId == aircraft.Id && contact.Detail == RadarContactDetail.Identified
					&& !contact.IsPassiveSensorContact
					&& (contact.Sources.HasFlag(TacticalTrackSource.Radar)
						|| contact.Sources.HasFlag(TacticalTrackSource.ElectroOptical)))
					fireQualityTrackObserved = true;
			}
			defensiveShot ??= world.Projectiles.FirstOrDefault(projectile => projectile.IsAlive
				&& defenderIds.Contains(projectile.SourceUnitId)
				&& projectile.Faction == Faction.Defender
				&& projectile.TargetUnitId == aircraft.Id
				&& projectile.Weapon.Role is WeaponRole.SurfaceToAir or WeaponRole.Gun);
			offensiveShot ??= world.Projectiles.FirstOrDefault(projectile =>
				projectile.SourceUnitId == aircraft.Id
				&& projectile.TargetUnitId == strikeTarget.Id
				&& projectile.Weapon.Role == WeaponRole.AirToGround);
			bool attackerHasLiveStrikeWeapon = world.Projectiles.Any(projectile => projectile.IsAlive
				&& projectile.SourceUnitId == aircraft.Id && projectile.TargetUnitId == strikeTarget.Id
				&& projectile.Weapon.Role == WeaponRole.AirToGround);
			if (strikeTarget.HitPoints < strikeTargetStartingHitPoints
				&& (!aircraft.IsAlive || world.Outcome is not null))
				break;
			if (!aircraft.IsAlive && !attackerHasLiveStrikeWeapon)
				break;
			if ((step + 1) % 4000 == 0)
				trace.Add($"step={step + 1}; sim={world.ElapsedSimulationSeconds:R}; aircraft={aircraft.IsAlive}/{aircraft.HitPoints:R}; "
					+ $"mission={aircraft.MissionTask?.Status}; targetHp={strikeTarget.HitPoints:R}; "
					+ $"attackShot={offensiveShot?.Weapon.Id ?? "none"}/{offensiveShot?.IsAlive}; "
					+ $"defenseShot={defensiveShot?.Weapon.Id ?? "none"}/{defensiveShot?.IsAlive}; "
					+ $"airToGroundInFlight={attackerHasLiveStrikeWeapon}; "
					+ $"attackStores={string.Join('/', aircraft.Loadout.Where(mounted => mounted.Definition.Role == WeaponRole.AirToGround)
						.Select(mounted => $"{mounted.Definition.Id}={mounted.RemainingCount}"))}");
			if (defensiveShot is null && (step + 1) % 2000 == 0)
			{
				trace.Add($"step={step + 1}; aircraft={aircraft.Definition.Id}/{aircraft.IsAlive}; "
					+ $"rangeKm={world.MeasureSurfaceDistanceKm(aircraft.X, aircraft.Y,
						defenders[0].X, defenders[0].Y):R}; "
					+ $"aircraftContact={string.Join(',', defenders.SelectMany(defender =>
						world.GetRadarContacts(defender).Where(contact => contact.UnitId == aircraft.Id)
							.Select(contact => $"{defender.Definition.Id}:{contact.Detail}/{contact.Sources}/age={contact.AgeSeconds:R}")))}; "
					+ $"stores={string.Join('/', defenders.SelectMany(defender => defender.Loadout
						.Select(mounted => $"{defender.Definition.Id}:{mounted.Definition.Id}={mounted.RemainingCount}")))}");
			}
		}
		world.ProjectileInterceptionResolved -= resolvedInterceptions.Add;
		BudgetLedgerEntry[] aircraftKillRewards = world.GetBudgetLedgerSnapshot()
			.Where(entry => entry.Kind == BudgetLedgerEntryKind.UnitKillReward
				&& entry.RewardVictimUnitId == aircraft.Id).ToArray();
		BudgetLedgerEntry? defenderKillReward = aircraftKillRewards.Length == 1
			? aircraftKillRewards[0] : null;
		Projectile? rewardAttributedShot = defenderKillReward is not null
			&& defensiveProjectilesById.TryGetValue(defenderKillReward.RewardSourceProjectileId,
				out Projectile? trackedRewardShot)
			? trackedRewardShot : null;
		bool defenderKillCreditVerified = !aircraft.IsAlive && aircraft.HitPoints <= 0.0
			&& aircraftKillRewards.Length == 1
			&& defenderKillReward is { Faction: Faction.Defender } reward
			&& defenderIds.Contains(reward.RewardSourceUnitId)
			&& rewardAttributedShot is { } attributedShot
			&& reward.RewardSourceProjectileId == attributedShot.Id
			&& reward.RewardSourceUnitId == attributedShot.SourceUnitId
			&& attributedShot.Faction == Faction.Defender
			&& attributedShot.TargetUnitId == aircraft.Id
			&& reward.RewardWeaponDefinitionId == attributedShot.Weapon.Id
			&& reward.AmountUsd > 0;
		var resolvedStrikeShots = resolvedInterceptions.Where(resolution =>
			resolution.IncomingSourceUnitId == aircraft.Id
			&& resolution.IncomingTargetUnitId == strikeTarget.Id
			&& resolution.IncomingWeaponRole == WeaponRole.AirToGround).ToArray();
		var resolvedStrikeInterceptions = resolvedStrikeShots
			.Where(resolution => resolution.IncomingTerminalReason == "intercepted").ToArray();
		HashSet<int> interceptedStrikeProjectileIds = resolvedStrikeInterceptions
			.Select(resolution => resolution.IncomingId)
			.ToHashSet();
		var successfulStrikeInterceptors = resolvedStrikeInterceptions.Where(resolution =>
			defenderIds.Contains(resolution.InterceptorSourceUnitId)
			&& resolution.InterceptorFaction == Faction.Defender
			&& resolution.InterceptorTargetProjectileId is int targetProjectileId
			&& interceptedStrikeProjectileIds.Contains(targetProjectileId)
			&& resolution.IncomingId == targetProjectileId
			&& resolution.InterceptorTerminalReason == "intercept_hit").ToArray();
		bool attackerWeaponIntercepted = interceptedStrikeProjectileIds.Count > 0
			&& successfulStrikeInterceptors.Length > 0;
		bool attackerWeaponObserved = offensiveShot is not null || resolvedStrikeShots.Length > 0
			|| strikeTarget.HitPoints < strikeTargetStartingHitPoints;
		bool attackerWeaponResolved = strikeTarget.HitPoints < strikeTargetStartingHitPoints
			|| (offensiveShot is { IsAlive: false, TerminalReason: "intercepted" })
			|| resolvedStrikeInterceptions.Length > 0;
		string attackerWeaponId = offensiveShot?.Weapon.Id
			?? (resolvedStrikeShots.Length > 0 ? resolvedStrikeShots[0].IncomingWeaponId : "none");
		Assert(fireQualityTrackObserved && defensiveShot is not null && attackerWeaponObserved
			&& attackerWeaponResolved && attackerWeaponIntercepted && defenderKillCreditVerified,
			$"同一科技树防空响应战局必须出现守方本地火控航迹/防空交战、AI攻击机实际发射空地弹，"
			+ $"并由真实守方拦截弹命中至少一枚来袭空地弹；"
			+ $"track={fireQualityTrackObserved}; shot={defensiveShot?.Weapon.Id ?? "none"}; "
			+ $"offensiveShot={attackerWeaponId}; "
			+ $"attackerWeaponObserved={attackerWeaponObserved}; attackerWeaponResolved={attackerWeaponResolved}; "
			+ $"attackerWeaponIntercepted={attackerWeaponIntercepted}; "
			+ $"incomingStrikeProjectiles={string.Join(',', incomingStrikeProjectiles.Select(projectile =>
				$"{projectile.Id}:{projectile.Weapon.Id}/{projectile.TerminalReason}/{projectile.IsAlive}"))}; "
			+ $"successfulStrikeInterceptors={string.Join(',', successfulStrikeInterceptors.Select(resolution =>
				$"{resolution.InterceptorId}:{resolution.InterceptorWeaponId}->projectile:"
					+ $"{resolution.InterceptorTargetProjectileId}/{resolution.InterceptorTerminalReason}; "
					+ $"incoming:{resolution.IncomingId}/{resolution.IncomingTerminalReason}"))}; "
			+ $"interceptionResolutions={string.Join(',', resolvedInterceptions.Select(resolution =>
				$"{resolution.InterceptorId}:{resolution.InterceptorWeaponId}->projectile:"
					+ $"{resolution.InterceptorTargetProjectileId}/{resolution.InterceptorTerminalReason}; "
					+ $"incoming:{resolution.IncomingId}/{resolution.IncomingWeaponId}/"
					+ $"{resolution.IncomingTerminalReason}"))}; "
			+ $"targetHp={strikeTargetStartingHitPoints:R}->{strikeTarget.HitPoints:R}; "
			+ $"aircraft={aircraft.Definition.Id}/{aircraft.IsAlive}/{aircraft.HitPoints:R}; "
			+ $"defenderKillCredit={defenderKillCreditVerified}; "
			+ $"strikeTarget={strikeTarget.Definition.Id}/{strikeTarget.Id}@({strikeTarget.X:R},{strikeTarget.Y:R})/"
				+ $"{strikeTarget.HitPoints:R}; aircraftPose=({aircraft.X:R},{aircraft.Y:R})/"
				+ $"heading={aircraft.HeadingDegrees:R}/alt={aircraft.AltitudeKm:R}/"
				+ $"ground={aircraft.AircraftPhysics.GroundState}/mission={aircraft.AirMission}/"
				+ $"task={aircraft.MissionTask?.Kind}:{aircraft.MissionTask?.Status}; "
			+ $"offensiveProjectile={(offensiveShot is null ? "none" : $"{offensiveShot.Id}:{offensiveShot.Weapon.Id}/"
				+ $"alive={offensiveShot.IsAlive}/terminal={offensiveShot.TerminalReason}/phase={offensiveShot.GuidancePhase}/"
				+ $"age={offensiveShot.AgeSeconds:R}/initialRange={offensiveShot.InitialDistanceKm:R}/"
				+ $"position=({offensiveShot.X:R},{offensiveShot.Y:R},{offensiveShot.AltitudeKm:R})/"
				+ $"target=({offensiveShot.LastGuidedTargetX:R},{offensiveShot.LastGuidedTargetY:R},"
				+ $"{offensiveShot.LastGuidedTargetAltitudeKm:R})")}; "
				+ $"killRewards={string.Join(',', aircraftKillRewards.Select(entry => $"{entry.Faction}:{entry.RewardSourceUnitId}/"
					+ $"{entry.RewardWeaponDefinitionId}:{entry.AmountUsd}:projectile={entry.RewardSourceProjectileId}"))}; "
				+ $"capturedDefenseProjectiles={string.Join(',', defensiveProjectilesById.Values.OrderBy(projectile => projectile.Id)
					.Select(projectile => $"{projectile.Id}:{projectile.SourceUnitId}/{projectile.Weapon.Id}/"
						+ $"{projectile.TerminalReason}/{projectile.IsAlive}"))}; "
				+ $"defenseProjectiles={string.Join(',', world.Projectiles.Where(projectile => defenderIds.Contains(projectile.SourceUnitId)
				&& projectile.TargetUnitId == aircraft.Id).Select(projectile => $"{projectile.Id}:{projectile.Weapon.Id}/{projectile.TerminalReason}/{projectile.GuidancePhase}"))}; "
			+ $"contacts={string.Join(',', defenders.SelectMany(defender => world.GetRadarContacts(defender)
				.Where(contact => contact.UnitId == aircraft.Id)
				.Select(contact => $"{defender.Definition.Id}:{contact.Detail}/{contact.Sources}/age={contact.AgeSeconds:R}")))}; "
				+ $"shots={string.Join(',', world.Projectiles.Where(projectile => defenderIds.Contains(projectile.SourceUnitId)
					&& projectile.TargetUnitId == aircraft.Id).Select(projectile => $"{projectile.Weapon.Id}:{projectile.GuidancePhase}"))}; "
				+ $"trace={string.Join(" | ", trace)}; {reason}");
		resolvedInterceptions.Clear();
		defensiveProjectilesById.Clear();
		incomingStrikeProjectiles.Clear();
		incomingStrikeProjectileIds.Clear();
		Assert(world.Outcome is null && strikeTarget.IsAlive,
			"AI攻击机损失后的持续回归必须仍处于未终局、目标可继续交战的同一战局。");
		string firstAircraftOrderId = order!.RequestId;
		BudgetAircraftOrderSnapshot? recoveryOrder = null;
		for (int step = 0; step < 48000 && world.Outcome is null; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			recoveryOrder = world.GetBudgetAircraftOrderSnapshots().FirstOrDefault(snapshot =>
				snapshot.Faction == Faction.Attacker
				&& snapshot.RequestId.StartsWith("ai-air-", StringComparison.Ordinal)
				&& !string.Equals(snapshot.RequestId, firstAircraftOrderId, StringComparison.Ordinal)
				&& snapshot.Status == BudgetAircraftOrderStatus.Pending);
			if (recoveryOrder is not null)
				break;
		}
		bool hasAiBalance = world.TryGetBudgetBalance(Faction.Attacker,
			out long aiBalanceAfterReplacementOrder, out string aiBalanceReason);
		BudgetLedgerEntry[] aiLedgerAtRecovery = world.GetBudgetLedgerSnapshot()
			.Where(entry => entry.Faction == Faction.Attacker).ToArray();
		long aiResearchSpendAtRecovery = aiLedgerAtRecovery
			.Where(entry => entry.Kind == BudgetLedgerEntryKind.Research)
			.Sum(entry => entry.AmountUsd);
		long aiProcurementSpendAtRecovery = aiLedgerAtRecovery
			.Where(entry => entry.Kind is BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.AircraftOrder)
			.Sum(entry => entry.AmountUsd)
			- aiLedgerAtRecovery.Where(entry => entry.Kind is BudgetLedgerEntryKind.Refund
				or BudgetLedgerEntryKind.AircraftOrderRefund).Sum(entry => entry.AmountUsd);
		Assert(recoveryOrder is not null && world.Outcome is null && strikeTarget.IsAlive
			&& !aircraft.IsAlive && recoveryOrder.CostUsd > 0
			&& world.GetBudgetAircraftOrderSnapshots().Count(snapshot => snapshot.Faction == Faction.Attacker
				&& snapshot.RequestId.StartsWith("ai-air-", StringComparison.Ordinal)) >= 2
			&& world.GetBudgetLedgerSnapshot().Count(entry => entry.RequestId == recoveryOrder.RequestId
				&& entry.Kind == BudgetLedgerEntryKind.AircraftOrder
				&& entry.AmountUsd == recoveryOrder.CostUsd) == 1
			&& hasAiBalance && aiBalanceAfterReplacementOrder >= 0,
			$"AI在真实攻击机损失、目标仍存活时，应依自身资金与现有科技/机场规则重新提交唯一付费航空订单；"
			+ $"firstOrder={firstAircraftOrderId}; replacement={recoveryOrder?.RequestId ?? "none"}; "
			+ $"activeResearch={world.GetBudgetTechnologyFactionSnapshot(Faction.Attacker)?.ActiveNodeId ?? "none"}; "
			+ $"balance={aiBalanceAfterReplacementOrder}; researchSpend={aiResearchSpendAtRecovery}; "
			+ $"procurementSpend={aiProcurementSpendAtRecovery}; "
			+ $"orders={string.Join(',', world.GetBudgetAircraftOrderSnapshots().Where(snapshot => snapshot.Faction == Faction.Attacker)
				.Select(snapshot => $"{snapshot.RequestId}:{snapshot.CostUsd}:{snapshot.Status}"))}; "
			+ $"ledger={string.Join(',', aiLedgerAtRecovery.Select(entry => $"{entry.Kind}:{entry.AmountUsd}"))}; "
			+ $"elapsed={world.ElapsedSimulationSeconds:R}; "
			+ $"outcome={world.Outcome ?? "ongoing"}; balanceReason={aiBalanceReason}; {reason}");
		BudgetAircraftOrderSnapshot replacementOrder = recoveryOrder!;
		for (int step = 0; step < 120
			&& world.GetBudgetAircraftOrderSnapshots().Single(snapshot => snapshot.RequestId == replacementOrder.RequestId).Status
				== BudgetAircraftOrderStatus.Pending; step++)
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
		BudgetAircraftOrderSnapshot fulfilledReplacement = world.GetBudgetAircraftOrderSnapshots()
			.Single(snapshot => snapshot.RequestId == replacementOrder.RequestId);
		Unit replacementAircraft = world.GetUnit(fulfilledReplacement.FulfilledUnitId ?? 0)
			?? throw new InvalidOperationException("AI损失恢复订单履约后缺少真实替补飞机实体。");
		for (int step = 0; step < 1200
			&& replacementAircraft.AircraftPhysics.GroundState != AircraftGroundState.Airborne
			&& replacementAircraft.IsAlive; step++)
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(fulfilledReplacement.Status == BudgetAircraftOrderStatus.Fulfilled
			&& replacementAircraft.Faction == Faction.Attacker
			&& replacementAircraft.AircraftPhysics.GroundState == AircraftGroundState.Airborne
			&& replacementAircraft.AutoControl
			&& replacementAircraft.MissionTask is { Status: UnitMissionTaskStatus.Active }
			&& world.GetBudgetLedgerSnapshot().Count(entry => entry.RelatedRequestId == replacementOrder.RequestId
				&& entry.Kind == BudgetLedgerEntryKind.AircraftOrderFulfillment) == 1,
			$"AI损失恢复不应停留在订单/停场状态；替补机必须经机场履约、真实离地并获得Core任务；"
			+ $"status={fulfilledReplacement.Status}; aircraft={replacementAircraft.Definition.Id}/"
			+ $"{replacementAircraft.IsAlive}/{replacementAircraft.AircraftPhysics.GroundState}; "
			+ $"task={replacementAircraft.MissionTask?.Kind}/{replacementAircraft.MissionTask?.Status}; "
			+ $"elapsed={world.ElapsedSimulationSeconds:R}; outcome={world.Outcome ?? "ongoing"}; {reason}");
		double targetHitPointsBeforeReplacementStrike = strikeTarget.HitPoints;
		List<Projectile> replacementStrikeProjectiles = new();
		HashSet<int> replacementStrikeProjectileIds = new();
		List<string> replacementStrikeTrace = new();
		bool replacementStrikeHit = false;
		bool IsResolvedReplacementStrikeProjectile(Projectile projectile) => !projectile.IsAlive
			&& !string.IsNullOrWhiteSpace(projectile.TerminalReason)
			&& (projectile.TerminalReason != "target_destroyed"
				|| (!strikeTarget.IsAlive && replacementStrikeHit));
		for (int step = 0; step < 48000 && world.Outcome is null && strikeTarget.IsAlive; step++)
		{
			world.Update(SimulationWorld.FixedSimulationStepSeconds);
			foreach (Projectile projectile in world.Projectiles.Where(projectile =>
				projectile.SourceUnitId == replacementAircraft.Id
				&& projectile.TargetUnitId == strikeTarget.Id
				&& projectile.Weapon.Role == WeaponRole.AirToGround))
			{
				if (replacementStrikeProjectileIds.Add(projectile.Id))
					replacementStrikeProjectiles.Add(projectile);
			}
			replacementStrikeHit |= replacementStrikeProjectiles.Any(projectile =>
				projectile.TerminalReason == "proximity_hit");
			if ((step + 1) % 1000 == 0)
			{
				RadarContact contact = world.GetRadarContacts(replacementAircraft)
					.FirstOrDefault(candidate => candidate.UnitId == strikeTarget.Id);
				replacementStrikeTrace.Add($"step={step + 1}; t={world.ElapsedSimulationSeconds:R}; "
					+ $"aircraft={replacementAircraft.IsAlive}/{replacementAircraft.AircraftPhysics.GroundState}; "
					+ $"mission={replacementAircraft.MissionTask?.Kind}/{replacementAircraft.MissionTask?.Status}; "
					+ $"range={world.MeasureSurfaceDistanceKm(replacementAircraft.X, replacementAircraft.Y,
						strikeTarget.X, strikeTarget.Y):R}; contact={contact.UnitId}/{contact.Detail}/{contact.Sources}/age={contact.AgeSeconds:R}; "
					+ $"stores={string.Join('/', replacementAircraft.Loadout.Where(mounted => IsBudgetTechnologyAiStrikeWeaponForTest(mounted.Definition.Role))
						.Select(mounted => mounted.Definition.Id + '=' + mounted.RemainingCount))}; "
					+ $"shots={string.Join(',', replacementStrikeProjectiles.Select(projectile =>
						$"{projectile.Id}:{projectile.Weapon.Id}:alive={projectile.IsAlive}/{projectile.GuidancePhase}/{projectile.TerminalReason}"))}");
			}
			bool allSeenReplacementShotsResolved = replacementStrikeProjectiles.Count > 0
				&& replacementStrikeProjectiles.All(IsResolvedReplacementStrikeProjectile);
			bool replacementHasStores = replacementAircraft.Loadout.Any(mounted =>
				IsBudgetTechnologyAiStrikeWeaponForTest(mounted.Definition.Role) && mounted.RemainingCount > 0);
			if (allSeenReplacementShotsResolved && !replacementHasStores)
				break;
			if (!replacementAircraft.IsAlive && allSeenReplacementShotsResolved)
				break;
		}
		bool replacementStrikeResolved = replacementStrikeProjectiles.Count > 0
			&& replacementStrikeProjectiles.All(IsResolvedReplacementStrikeProjectile);
		int replacementStrikeHitCount = replacementStrikeProjectiles.Count(projectile =>
			projectile.TerminalReason == "proximity_hit");
		int replacementStrikeInterceptedCount = replacementStrikeProjectiles.Count(projectile =>
			projectile.TerminalReason == "intercepted");
		int replacementStrikeMissCount = replacementStrikeProjectiles.Count(projectile =>
			projectile.TerminalReason == "proximity_miss");
		int replacementStrikeTargetDestroyedCount = replacementStrikeProjectiles.Count(projectile =>
			projectile.TerminalReason == "target_destroyed");
		int replacementStrikeOtherTerminalCount = replacementStrikeProjectiles.Count(projectile =>
			IsResolvedReplacementStrikeProjectile(projectile)
			&& projectile.TerminalReason is not ("proximity_hit" or "proximity_miss" or "intercepted" or "target_destroyed"));
		Assert(replacementStrikeResolved && (replacementStrikeHit
			? strikeTarget.HitPoints < targetHitPointsBeforeReplacementStrike
			: strikeTarget.HitPoints == targetHitPointsBeforeReplacementStrike),
			$"AI损失恢复后的替补机必须发射空地弹，且每枚弹体均由Core给出非空终止原因；目标摧毁后解除的弹体仅在替补机已有真实命中时接受，命中与HP变化必须一致；"
			+ $"replacement={replacementAircraft.Id}/{replacementAircraft.Definition.Id}/"
			+ $"{replacementAircraft.IsAlive}/{replacementAircraft.AircraftPhysics.GroundState}; "
			+ $"target={strikeTarget.Definition.Id}/{strikeTarget.IsAlive}/"
			+ $"{targetHitPointsBeforeReplacementStrike:R}->{strikeTarget.HitPoints:R}; "
			+ $"shots={string.Join(',', replacementStrikeProjectiles.Select(projectile =>
				$"{projectile.Id}:{projectile.Weapon.Id}/alive={projectile.IsAlive}/{projectile.TerminalReason}/{projectile.GuidancePhase}"))}; "
			+ $"elapsed={world.ElapsedSimulationSeconds:R}; outcome={world.Outcome ?? "ongoing"}; "
			+ $"trace={string.Join(" | ", replacementStrikeTrace)}; {reason}");
		Console.WriteLine($"TECHTREE-AI-LOSS-RECOVERY: killed={aircraft.Id}; firstOrder={firstAircraftOrderId}; "
			+ $"replacementOrder={replacementOrder.RequestId}/{replacementOrder.CostUsd}; "
			+ $"replacementAircraft={replacementAircraft.Id}/{replacementAircraft.Definition.Id}; "
			+ $"takeoff={replacementAircraft.AircraftPhysics.GroundState}; "
			+ $"mission={replacementAircraft.MissionTask?.Kind}/{replacementAircraft.MissionTask?.Status}; "
			+ $"elapsed={world.ElapsedSimulationSeconds:R}; outcome={world.Outcome ?? "ongoing"}; PASS");
		Console.WriteLine($"TECHTREE-AI-LOSS-RECOVERY-STRIKE: aircraft={replacementAircraft.Definition.Id}; "
			+ $"weapon={replacementStrikeProjectiles[0].Weapon.Id}; target={strikeTarget.Definition.Id}; "
			+ $"hits={replacementStrikeHitCount}; intercepts={replacementStrikeInterceptedCount}; "
			+ $"misses={replacementStrikeMissCount}; targetDestroyedReleases={replacementStrikeTargetDestroyedCount}; "
			+ $"otherTerminalReasons={replacementStrikeOtherTerminalCount}; "
			+ $"targetHp={targetHitPointsBeforeReplacementStrike:R}->{strikeTarget.HitPoints:R}; "
			+ $"outcome={world.Outcome ?? "ongoing"}; PASS");
		Console.WriteLine($"TECHTREE-AI-AIR-DEFENSE-RESPONSE: aircraft={aircraft.Definition.Id}; "
			+ $"detected={fireQualityTrackObserved}; shooter={world.GetUnit(defensiveShot!.SourceUnitId)?.Definition.Id}; "
			+ $"weapon={defensiveShot.Weapon.Id}; targetAlive={aircraft.IsAlive}; PASS");
		Console.WriteLine($"TECHTREE-AI-INBOUND-WEAPON-INTERCEPT: incoming={string.Join(',', interceptedStrikeProjectileIds)}; "
			+ $"interceptors={string.Join(',', successfulStrikeInterceptors.Select(resolution =>
				$"{world.GetUnit(resolution.InterceptorSourceUnitId)?.Definition.Id}:{resolution.InterceptorWeaponId}"
					+ $"->projectile:{resolution.InterceptorTargetProjectileId}/{resolution.InterceptorTerminalReason}"))}; PASS");
		Console.WriteLine($"TECHTREE-AI-SAME-BATTLE: defenderTrack={fireQualityTrackObserved}; "
			+ $"defenderShot={defensiveShot!.Weapon.Id}; attackerShot={attackerWeaponId}; "
			+ $"attackerWeaponIntercepted={attackerWeaponIntercepted}; "
			+ $"target={strikeTarget.Definition.Id}; targetHp={strikeTargetStartingHitPoints:R}->{strikeTarget.HitPoints:R}; "
			+ $"aircraftHp={aircraftStartingHitPoints:R}->{aircraft.HitPoints:R}; aircraftAlive={aircraft.IsAlive}; "
			+ $"killCredit={defenderKillReward!.RewardSourceUnitId}/{defenderKillReward.RewardWeaponDefinitionId}/"
			+ $"{defenderKillReward.AmountUsd}; killProjectile={defenderKillReward.RewardSourceProjectileId}; "
			+ $"outcome={world.Outcome ?? "ongoing"}; PASS");
	}

	private static double SquareDistanceKmForTest(double firstXKm, double firstYKm,
		double secondXKm, double secondYKm)
	{
		double dxKm = firstXKm - secondXKm;
		double dyKm = firstYKm - secondYKm;
		return dxKm * dxKm + dyKm * dyKm;
	}

	private static bool IsBudgetTechnologyAiStrikeWeaponForTest(WeaponRole role) =>
		role is WeaponRole.AirToGround or WeaponRole.AntiRadiation
			or WeaponRole.AntiShip or WeaponRole.Ballistic;

	private static string? FindPackagedScenarioDirectory()
	{
		string[] starts = { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
		foreach (string start in starts)
		{
			DirectoryInfo? current = new(Path.GetFullPath(start));
			while (current is not null)
			{
				string candidate = Path.Combine(current.FullName, "StrategicAirDefenseSandboxUnity",
					"Assets", "StreamingAssets", "Scenarios");
				if (Directory.Exists(candidate))
					return candidate;
				current = current.Parent;
			}
		}
		return null;
	}

	private static void VerifyResearchCancellationAndRestart()
	{
		SimulationWorld world = CreateStartedWorld(technologyEnabled: true, StartingFundsUsd);
		string reason;
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long startingBalance, out reason), reason);
		Assert(world.TryStartBudgetResearch("research.cancelled.attempt", Faction.Defender, TorNodeId,
			out _, out reason), reason);
		world.Update(1.0);
		Assert(Math.Abs(world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)!.ProgressSeconds - 1.0) < 1e-8,
			"取消前活动研发应已产生可清除的部分进度。" );
		Assert(world.TryCancelBudgetResearch("research.cancel.event", Faction.Defender,
			"research.cancelled.attempt", out bool alreadyCancelled, out reason) && !alreadyCancelled, reason);
		BudgetTechnologyFactionSnapshot cancelled = world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)
			?? throw new InvalidOperationException("取消研发后缺少Core研发状态快照。" );
		Assert(cancelled.ActiveNodeId is null && cancelled.ActiveRequestId is null
			&& cancelled.ProgressSeconds == 0.0
			&& !cancelled.CompletedNodeIds.Contains(TorNodeId, StringComparer.OrdinalIgnoreCase),
			"取消研发必须清空活动槽与进度，且不得解锁目标科技。" );
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long cancelledBalance, out reason)
			&& cancelledBalance == startingBalance - TorResearchCostUsd,
			"取消研发不得退款，已扣研发费用必须留在账本。" );
		BudgetLedgerEntry[] cancellationLedger = world.GetBudgetLedgerSnapshot()
			.Where(entry => entry.Kind is BudgetLedgerEntryKind.Research or BudgetLedgerEntryKind.ResearchCancellation).ToArray();
		Assert(cancellationLedger.Length == 2
			&& cancellationLedger.Single(entry => entry.Kind == BudgetLedgerEntryKind.ResearchCancellation).AmountUsd == 0,
			"取消只能追加零金额审计事件，不能反向修改原扣款。" );
		Assert(world.TryCancelBudgetResearch("research.cancel.event", Faction.Defender,
			"research.cancelled.attempt", out alreadyCancelled, out reason) && alreadyCancelled,
			"取消请求重放必须幂等。" );
		Assert(!world.TryStartBudgetResearch("research.cancelled.attempt", Faction.Defender,
			TorNodeId, out _, out _), "已取消的原请求不能被幂等重放伪装成活动研发。" );
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long afterReplayBalance, out reason)
			&& afterReplayBalance == cancelledBalance, "取消或拒绝原请求重放不得改变余额。" );

		Assert(world.TryStartBudgetResearch("research.restart.full-price", Faction.Defender, TorNodeId,
			out _, out reason), reason);
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long restartedBalance, out reason)
			&& restartedBalance == startingBalance - 2 * TorResearchCostUsd,
			"取消后重启必须以新请求编号重新支付完整费用。" );
		BudgetTechnologyFactionSnapshot restarted = world.GetBudgetTechnologyFactionSnapshot(Faction.Defender)
			?? throw new InvalidOperationException("重新研发后缺少Core研发状态快照。" );
		Assert(restarted.ActiveRequestId == "research.restart.full-price" && restarted.ProgressSeconds == 0.0,
			"重新研发必须建立新的活动交易并从零开始计时。" );

		SavedGameState activeState = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("取消并重新研发状态的存档序列化失败。" );
		SimulationWorld restored = new(seed: 202610314) { Mode = GameMode.FreeBattle };
		Assert(restored.ImportState(activeState, out reason), reason);
		Assert(restored.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.ActiveRequestId
			== "research.restart.full-price"
			&& restored.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.ProgressSeconds == 0.0
			&& restored.TryGetBudgetBalance(Faction.Defender, out long restoredBalance, out reason)
			&& restoredBalance == restartedBalance,
			"存档必须保留取消历史、全额重启扣款及唯一活动研发。" );
		SavedGameState tamperedState = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(activeState))
			?? throw new InvalidOperationException("研发取消篡改测试副本序列化失败。" );
		tamperedState.BudgetMatch!.Ledger.Single(entry => entry.Kind == BudgetLedgerEntryKind.ResearchCancellation)
			.RelatedRequestId = "research.missing.original";
		SimulationWorld tampered = new(seed: 202610315) { Mode = GameMode.FreeBattle };
		Assert(!tampered.ImportState(tamperedState, out _),
			"存档不能把取消事件改挂到不存在的原研发交易。" );

		restored.Update(2.0);
		Assert(restored.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.CompletedNodeIds
			.Contains(TorNodeId, StringComparer.OrdinalIgnoreCase) == true,
			"全额重启研发应按完整时长完成并真实解锁科技。" );
		SavedGameState completedState = JsonSerializer.Deserialize<SavedGameState>(
			JsonSerializer.Serialize(restored.ExportState()))
			?? throw new InvalidOperationException("重启完成后的研发存档序列化失败。" );
		SimulationWorld restoredCompleted = new(seed: 202610316) { Mode = GameMode.FreeBattle };
		Assert(restoredCompleted.ImportState(completedState, out reason), reason);
		Assert(restoredCompleted.GetBudgetTechnologyFactionSnapshot(Faction.Defender)?.CompletedNodeIds
			.Contains(TorNodeId, StringComparer.OrdinalIgnoreCase) == true
			&& restoredCompleted.TryGetBudgetBalance(Faction.Defender, out long completedBalance, out reason)
			&& completedBalance == restartedBalance,
			"完成态存档必须区分被取消的旧尝试与成功的新尝试，且不得二次收费。" );
	}

	private static SimulationWorld CreateStartedWorld(bool technologyEnabled, long attackerFundsUsd)
		=> CreateStartedWorld(technologyEnabled, attackerFundsUsd, StartingFundsUsd);

	private static SimulationWorld CreateStartedWorld(bool technologyEnabled, long attackerFundsUsd,
		long defenderFundsUsd)
	{
		SimulationWorld world = new(seed: 202610310) { Mode = GameMode.FreeBattle };
		BudgetMatchRules rules = CreateRules(world, attackerFundsUsd, defenderFundsUsd);
		if (!technologyEnabled)
			rules.TechnologyTree = null;
		Assert(world.TryBeginBudgetMatch(rules, out string reason), reason);
		double midY = world.MapHeightKm * 0.5;
		Assert(world.TryAddBudgetScenarioSetupGrant("starter.defender-hq", "hq", Faction.Defender,
			world.MapWidthKm * 0.2, midY, null, out _, out reason), reason);
		Assert(world.TryAddBudgetScenarioSetupGrant("starter.attacker-buk", "buk_m1", Faction.Attacker,
			world.MapWidthKm * 0.8, midY, null, out _, out reason), reason);
		Assert(world.StartFreeBattle(out reason), reason);
		return world;
	}

	private static BudgetMatchRules CreateRules(SimulationWorld world, long attackerFundsUsd,
		long defenderFundsUsd = StartingFundsUsd)
	{
		return new BudgetMatchRules
		{
			ScenarioId = "technology-research-self-test",
			ScenarioName = "科技研发Core纵向回归",
			ScenarioVersion = 1,
			PlayerFaction = Faction.Defender,
			DefenderInitialBudgetUsd = defenderFundsUsd,
			AttackerInitialBudgetUsd = attackerFundsUsd,
			PricePolicyVersion = world.Catalog.UnitCosts.PolicyVersion,
			PriceCatalogFingerprint = world.Catalog.UnitCosts.Fingerprint,
			AllowedUnitDefinitionIds = ["hq", "buk_m1", "tor_m1"],
			DeploymentZones =
			[
				new BudgetDeploymentZone { Faction = Faction.Defender, MinimumXKm = 0,
					MaximumXKm = world.MapWidthKm * 0.4, MinimumYKm = 0, MaximumYKm = world.MapHeightKm },
				new BudgetDeploymentZone { Faction = Faction.Attacker, MinimumXKm = world.MapWidthKm * 0.6,
					MaximumXKm = world.MapWidthKm, MinimumYKm = 0, MaximumYKm = world.MapHeightKm }
			],
			TechnologyTree = CreateTechnologyTree()
		};
	}

	private static void VerifyBattleGroundPurchaseAuthorization()
	{
		SimulationWorld preBattle = new(seed: 202610314) { Mode = GameMode.FreeBattle };
		BudgetMatchRules preBattleRules = CreateRules(preBattle, StartingFundsUsd);
		preBattleRules.TechnologyTree = null;
		Assert(preBattle.TryBeginBudgetMatch(preBattleRules, out string reason), reason);
		double middleY = preBattle.MapHeightKm * 0.5;
		Assert(preBattle.TryAddScenarioGrant("authorization.defender-hq", "hq", Faction.Defender,
			preBattle.MapWidthKm * 0.2, middleY, null, out _, out reason), reason);
		Assert(preBattle.TryAddScenarioGrant("authorization.attacker-buk", "buk_m1", Faction.Attacker,
			preBattle.MapWidthKm * 0.8, middleY, null, out _, out reason), reason);
		Assert(preBattle.TryGetBudgetPurchaseQuote("buk_m1", Faction.Attacker,
			preBattle.MapWidthKm * 0.8, middleY, null, out BudgetPurchaseQuote? attackerQuote, out reason)
			&& attackerQuote is not null, "准备阶段合法的敌方报价应可用于验证开战后权限重验：" + reason);
		Assert(preBattle.StartFreeBattle(out reason), reason);
		int unitCountBefore = preBattle.Units.Count;
		Assert(preBattle.TryGetBudgetBalance(Faction.Attacker, out long attackerBalanceBefore, out reason), reason);
		Assert(!preBattle.TryAddBudgetScenarioSetupGrant("authorization.late.trusted-grant", "buk_m1",
			Faction.Attacker, preBattle.MapWidthKm * 0.8, middleY, null, out Unit? lateTrustedGrant, out reason)
			&& lateTrustedGrant is null && reason.Contains("开战前", StringComparison.Ordinal),
			"可信场景初始资产入口在开战后必须拒绝。" + reason);
		Assert(preBattle.Units.Count == unitCountBefore
			&& preBattle.TryGetBudgetBalance(Faction.Attacker, out long balanceAfterTrustedGrantAttempt, out reason)
			&& balanceAfterTrustedGrantAttempt == attackerBalanceBefore
			&& preBattle.GetBudgetLedgerSnapshot().All(entry => entry.RequestId != "authorization.late.trusted-grant"),
			"开战后可信场景资产授予拒绝时不得生成实体、扣款或留下账本交易。" + reason);
		Assert(!preBattle.TryCommitBudgetPurchase("unauthorized.attacker.purchase", attackerQuote!,
			out Unit? unauthorizedPurchase, out _, out reason)
			&& unauthorizedPurchase is null && reason.Contains("报价", StringComparison.Ordinal),
			"旧预算模式开战后关闭采购时，不能复用准备阶段获得的敌方报价。");
		Assert(preBattle.Units.Count == unitCountBefore
			&& preBattle.TryGetBudgetBalance(Faction.Attacker, out long attackerBalanceAfter, out reason)
			&& attackerBalanceAfter == attackerBalanceBefore
			&& preBattle.GetBudgetLedgerSnapshot().All(entry => entry.RequestId != "unauthorized.attacker.purchase"),
			"敌方阵营购买被拒绝时不得生成实体、扣款或留下部分账本交易。");

		SimulationWorld insufficient = CreateStartedWorld(technologyEnabled: true,
			StartingFundsUsd, TorResearchCostUsd + 1);
		Assert(insufficient.TryStartBudgetResearch("research.defender.tor-insufficient-purchase",
			Faction.Defender, TorNodeId, out _, out reason), reason);
		insufficient.Update(2.0);
		double defenderX = insufficient.MapWidthKm * 0.2;
		double defenderY = insufficient.MapHeightKm * 0.5;
		Assert(insufficient.TryGetBudgetPurchaseQuote("tor_m1", Faction.Defender,
			defenderX, defenderY, null, out BudgetPurchaseQuote? expensiveQuote, out reason)
			&& expensiveQuote is not null && expensiveQuote.TotalUsd > 1, reason);
		int unitsBeforeInsufficientPurchase = insufficient.Units.Count;
		int ledgerBeforeInsufficientPurchase = insufficient.GetBudgetLedgerSnapshot().Count;
		Assert(insufficient.TryGetBudgetBalance(Faction.Defender, out long balanceBeforeInsufficientPurchase,
			out reason) && balanceBeforeInsufficientPurchase == 1, reason);
		Assert(!insufficient.TryCommitBudgetPurchase("purchase.defender.tor-insufficient",
			expensiveQuote!, out Unit? rejectedPurchase, out _, out reason)
			&& rejectedPurchase is null && reason.Contains("预算不足", StringComparison.Ordinal),
			"科技树战中合法但余额不足的地面增援必须在部署前拒绝：" + reason);
		Assert(insufficient.Units.Count == unitsBeforeInsufficientPurchase
			&& insufficient.GetBudgetLedgerSnapshot().Count == ledgerBeforeInsufficientPurchase
			&& insufficient.TryGetBudgetBalance(Faction.Defender, out long balanceAfterInsufficientPurchase,
				out reason)
			&& balanceAfterInsufficientPurchase == balanceBeforeInsufficientPurchase,
			"余额不足的采购必须原子失败，不能产生单位、账本或余额变化。");
	}

	private static BudgetTechnologyTreeRules CreateTechnologyTree() => new()
	{
		SchemaVersion = BudgetTechnologyTreeRules.SupportedSchemaVersion,
		Nodes =
		[
			new BudgetTechnologyNode
			{
				Id = BaselineNodeId, Name = "1980年代起始防空基线",
				Description = "提供开局指挥节点与可运行的自行防空火力。",
				BranchId = "air-defense", EraLabel = "1980起始集合",
				ResearchCostUsd = 1, ResearchDurationSeconds = 1,
				UnlockUnitDefinitionIds = ["hq", "buk_m1"],
				UnlockWeaponDefinitionIds = ["buk"]
			},
			new BudgetTechnologyNode
			{
				Id = TorNodeId, Name = "Tor-M1近程点防御",
				Description = "解锁目录中的集成式近程弹炮防空系统及其制式导弹。",
				BranchId = "air-defense", EraLabel = "1990年代",
				ResearchCostUsd = TorResearchCostUsd, ResearchDurationSeconds = 2.0,
				PrerequisiteNodeIds = [BaselineNodeId],
				UnlockUnitDefinitionIds = ["tor_m1"],
				UnlockWeaponDefinitionIds = ["tor"]
			}
		],
		Factions = Enum.GetValues(typeof(Faction)).Cast<Faction>().Select(faction => new BudgetFactionTechnologySetup
		{
			Faction = faction,
			InitiallyCompletedNodeIds = [BaselineNodeId]
		}).ToList()
	};

	private static void Assert(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
