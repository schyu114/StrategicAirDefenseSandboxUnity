using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

/// <summary>Publishes the two shipped first-launch missions through the real authoring/Core pipeline.</summary>
internal static class BudgetScenarioStarterPackExporter
{
	private const string DefenseScenarioId = "campaign-defense-russia-ukraine";
	private const string AttackScenarioId = "campaign-attack-english-channel";

	public static int Run(string outputDirectory)
	{
		if (string.IsNullOrWhiteSpace(outputDirectory) || !Path.IsPathFullyQualified(outputDirectory))
		{
			Console.Error.WriteLine("场景包输出目录必须是显式的绝对路径；没有写入任何内容。");
			return 2;
		}

		string root;
		try
		{
			root = Path.GetFullPath(outputDirectory);
			if (File.Exists(root))
				throw new IOException("输出路径是普通文件。");
		}
		catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException
			or PathTooLongException)
		{
			Console.Error.WriteLine("场景包输出路径无效：" + exception.Message);
			return 2;
		}

		SimulationContentCatalog catalog = SimulationContentCatalog.BuiltIn;
		try
		{
			Directory.CreateDirectory(root);
			if (!PublishOne(root, catalog, DefenseScenarioId, "俄乌战区 · 预警与防空",
				BudgetMatchScenarioFactory.StarterDefenseScenarioId, "russia_ukraine_theater", out string defenseReason))
			{
				Console.Error.WriteLine("防御关卡未发布：" + defenseReason);
				return 1;
			}
			if (!PublishOne(root, catalog, AttackScenarioId, "英吉利海峡 · 突防任务",
				BudgetMatchScenarioFactory.StarterAttackScenarioId, "english_channel", out string attackReason))
			{
				Console.Error.WriteLine("进攻关卡未发布：" + attackReason);
				return 1;
			}

			if (!BudgetScenarioLibrary.TryOpen(root, catalog, mapLibrary: null,
				out BudgetScenarioLibrary? library, out string openReason) || library is null)
				throw new InvalidDataException("Core 无法重开导出的关卡库：" + openReason);
			if (library.LoadWarnings.Count != 0 || library.LatestEntries.Count != 2
				|| !library.TryGetLatest(DefenseScenarioId, out _)
				|| !library.TryGetLatest(AttackScenarioId, out _))
				throw new InvalidDataException("导出的关卡包未通过双包身份、依赖与冲突检查。");

			VerifyPlayableScenario(library, catalog, DefenseScenarioId, Faction.Defender,
				"russia_ukraine_theater", "f16c");
			VerifyPlayableScenario(library, catalog, AttackScenarioId, Faction.Attacker,
				"english_channel", "f16c");
			Console.WriteLine($"BUDGET SCENARIO STARTER PACKS EXPORTED: {DefenseScenarioId}, {AttackScenarioId}");
			Console.WriteLine("两份不可变 .sasmission 包已通过独立作者窗验证、Core 重载、正式战局创建和玩家采购报价检查。");
			return 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("预算关卡包导出失败：" + exception);
			return 1;
		}
	}

	private static bool PublishOne(string root, SimulationContentCatalog catalog, string id, string name,
		string starterId, string battlefieldId, out string reason)
	{
		if (!BudgetScenarioAuthoringSession.TryCreateFromStarter(root, id, name, starterId, catalog,
			mapLibrary: null, out BudgetScenarioAuthoringSession? draft, out reason) || draft is null)
			return false;

		if (!draft.TrySetBattlefieldSelection("builtin:" + battlefieldId, out reason))
			return false;
		double width = draft.MapWidthKm;
		double height = draft.MapHeightKm;
		bool defense = string.Equals(id, DefenseScenarioId, StringComparison.Ordinal);
		string[] unitIds = defense
			? ["hq", "airport", "fps117", "f16c", "typhoon", "rafale_c", "su30sm", "su34"]
			: ["hq", "airport", "f16c", "f15e", "fa18ef", "su30sm", "su34", "b52h", "tu22m3"];
		string[] batteryIds = defense
			? ["nasams_component_fire_unit", "sky_sabre_component_fire_unit"]
			: ["s300pmu2_component_fire_unit"];
		if (!TryBuildAllowedUnitIds(catalog, unitIds, batteryIds, out string[] allowedUnitIds, out reason))
			return false;

		BudgetDeploymentZone[] finalZones = defense
			? [
				new() { Faction = Faction.Defender, MinimumXKm = 0.0, MaximumXKm = width * .48, MinimumYKm = 0.0, MaximumYKm = height },
				new() { Faction = Faction.Attacker, MinimumXKm = width * .52, MaximumXKm = width, MinimumYKm = 0.0, MaximumYKm = height }
			]
			: [
				new() { Faction = Faction.Attacker, MinimumXKm = 0.0, MaximumXKm = width * .42, MinimumYKm = 0.0, MaximumYKm = height },
				new() { Faction = Faction.Defender, MinimumXKm = width * .58, MaximumXKm = width, MinimumYKm = 0.0, MaximumYKm = height }
			];
		string briefing = defense
			? "在俄乌—黑海北部战区建立分层防空。FPS-117 提供远程预警；红方 Su-34 编队依照 Core AI 航路向防区接近。预算有限，部署区和初始资金均受本关规则约束。"
			: "在英吉利海峡战区组织突防。法方 S-300PMU2 火力单元由 Core 规则自动交战；玩家从英格兰一侧机场部署航空兵，在有限预算内摧毁对方大本营。";
		string objective = defense
			? "保护蓝方大本营；摧毁全部红方作战单位及其仍在飞行的攻击武器。"
			: "摧毁蓝方大本营；若己方所有作战单位及其仍在飞行的攻击武器均失效，则任务失败。";
		BudgetDeploymentZone[] stagingZones =
		[
			new() { Faction = Faction.Defender, MinimumXKm = 0.0, MaximumXKm = width, MinimumYKm = 0.0, MaximumYKm = height },
			new() { Faction = Faction.Attacker, MinimumXKm = 0.0, MaximumXKm = width, MinimumYKm = 0.0, MaximumYKm = height }
		];
		if (!draft.TryReplaceScenarioRules(briefing, objective, draft.PlayerFaction,
			draft.DefenderInitialBudgetUsd, draft.AttackerInitialBudgetUsd, allowedUnitIds, stagingZones,
			out reason))
			return false;

		List<BudgetScenarioInitialAsset> assets = draft.GetInitialAssets().ToList();
		if (defense)
		{
			SetAssetPosition(assets, "starter-headquarters", width * .15, height * .50);
			SetAssetPosition(assets, "starter-warning-radar", width * .25, height * .50);
			SetAssetPosition(assets, "starter-hostile-aircraft", width * .89, height * .50);
			SetAssetPosition(assets, "starter-attacker-airport", width * .82, height * .28);
			assets.Add(NewAirport("defender-airport", Faction.Defender, width * .17, height * .58));
			BudgetScenarioInitialAiTask[] tasks = draft.GetInitialAiTasks().Select(task =>
			{
				task.WaypointXKm = width * .76;
				task.WaypointYKm = height * .50;
				return task;
			}).ToArray();
			if (!draft.TryReplaceInitialAiTasks(tasks, out reason))
				return false;
		}
		else
		{
			SetAssetPosition(assets, "attack-starter-headquarters", width * .74, height * .31);
			SetAssetPosition(assets, "attack-starter-ai-airport", width * .77, height * .27);
			SetAssetPosition(assets, "attack-starter-ai-defense-purchase", width * .66, height * .35);
			assets.Add(NewAirport("attacker-airport", Faction.Attacker, width * .29, height * .67));
		}
		if (!draft.TryReplaceInitialAssets(assets, out reason))
			return false;
		if (!draft.TryReplaceScenarioRules(briefing, objective, draft.PlayerFaction,
			draft.DefenderInitialBudgetUsd, draft.AttackerInitialBudgetUsd, allowedUnitIds, finalZones,
			out reason))
			return false;

		using (var authoringForm = new BudgetScenarioAuthoringForm(catalog))
		{
			if (!authoringForm.BindDraftForSelfTest(draft, out reason)
				|| authoringForm.ValidationReportForSelfTest?.CanPublish != true)
			{
				if (string.IsNullOrWhiteSpace(reason))
					reason = "独立作者窗/Core 未允许发布最终关卡文档。";
				return false;
			}
		}
		return draft.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null;
	}

	private static bool TryBuildAllowedUnitIds(SimulationContentCatalog catalog, IEnumerable<string> unitIds,
		IEnumerable<string> batteryIds, out string[] allowedUnitIds, out string reason)
	{
		var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		reason = string.Empty;
		foreach (string unitId in unitIds)
		{
			if (!catalog.TryGetUnit(unitId, out UnitDefinition definition)
				|| !catalog.GetDeployableUnits().Any(candidate =>
					string.Equals(candidate.Id, definition.Id, StringComparison.OrdinalIgnoreCase))
				|| !catalog.UnitCosts.TryBuildUnitLines(definition, definition.DefaultLoadout,
					out _, out _, out reason))
			{
				allowedUnitIds = Array.Empty<string>();
				if (string.IsNullOrWhiteSpace(reason))
					reason = $"关卡计划许可的单位 {unitId} 不存在、不可部署或没有可用的成本报价。";
				return false;
			}
			result.Add(definition.Id);
		}
		foreach (string batteryId in batteryIds)
		{
			AirDefenseBatteryTemplate? battery = catalog.AirDefenseBatteryTemplates.FirstOrDefault(candidate =>
				string.Equals(candidate.Id, batteryId, StringComparison.OrdinalIgnoreCase));
			if (battery is null || !catalog.UnitCosts.TryBuildBatteryLines(battery, catalog,
				out _, out _, out reason))
			{
				allowedUnitIds = Array.Empty<string>();
				if (string.IsNullOrWhiteSpace(reason))
					reason = $"关卡计划许可的防空编组 {batteryId} 不存在或没有可用的成本报价。";
				return false;
			}
			foreach (AirDefenseBatteryComponent component in battery.Components)
				result.Add(component.UnitDefinitionId);
		}
		allowedUnitIds = result.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray();
		reason = string.Empty;
		return true;
	}

	private static void SetAssetPosition(IEnumerable<BudgetScenarioInitialAsset> assets, string requestId,
		double xKm, double yKm)
	{
		BudgetScenarioInitialAsset? asset = assets.FirstOrDefault(candidate =>
			string.Equals(candidate.RequestId, requestId, StringComparison.Ordinal));
		if (asset is null)
			throw new InvalidDataException($"Starter 模板缺少预期初始资产 {requestId}。");
		asset.XKm = xKm;
		asset.YKm = yKm;
	}

	private static BudgetScenarioInitialAsset NewAirport(string requestId, Faction faction,
		double xKm, double yKm) => new()
	{
		RequestId = requestId,
		Kind = BudgetScenarioAssetKind.ScenarioGrant,
		DefinitionId = "airport",
		Faction = faction,
		XKm = xKm,
		YKm = yKm
	};

	private static void VerifyPlayableScenario(BudgetScenarioLibrary library,
		SimulationContentCatalog catalog, string scenarioId, Faction expectedPlayerFaction,
		string expectedBattlefieldId, string purchasableAircraftId)
	{
		if (!BudgetMatchScenarioFactory.TryCreateScenario(scenarioId, catalog, mapLibrary: null, library,
			out SimulationWorld? world, out string reason) || world is null)
			throw new InvalidDataException($"正式 Core 工厂无法创建 {scenarioId}：{reason}");
		if (!world.HasBudgetMatch || world.ActiveBudgetRules?.ScenarioId != scenarioId
			|| world.PlayerFaction != expectedPlayerFaction
			|| world.ActiveBudgetRules?.ScenarioPackageVersion != "1.0.0"
			|| !string.Equals(world.ActiveTerrainProfile?.Id, expectedBattlefieldId, StringComparison.Ordinal)
			|| world.Units.Count < 4)
			throw new InvalidDataException($"{scenarioId} 的地图、阵营、包身份或双方初始战力不符。");
		double purchaseX = expectedPlayerFaction == Faction.Defender
			? world.MapWidthKm * .30 : world.MapWidthKm * .32;
		if (!world.TryGetBudgetPurchaseQuote(purchasableAircraftId, expectedPlayerFaction,
			purchaseX, world.MapHeightKm * .5, null, out BudgetPurchaseQuote? quote, out reason)
			|| quote is null)
			throw new InvalidDataException($"{scenarioId} 未通过玩家预算采购报价校验：{reason}");
	}
}
