using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal static class BudgetScenarioAuthoringSelfTest
{
	public static int RunCleanContentRootPackageClosureSelfTest()
	{
		string root = Path.GetFullPath(Path.Combine(Path.GetTempPath(),
			"SASScenarioPackageClosure_" + Guid.NewGuid().ToString("N")));
		try
		{
			RunScenarioCleanContentRootPackageClosureTests(root);
			return 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("BUDGET-SCENARIO-CLEAN-ROOT-CLOSURE SELF-TEST FAILED: " + exception);
			return 1;
		}
		finally
		{
			if (Directory.Exists(root))
				Directory.Delete(root, recursive: true);
		}
	}

	public static int Run()
	{
		string root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "SASScenarioAuthoring_" + Guid.NewGuid().ToString("N")));
		try
		{
			AssertScenarioMapProjection();
			AssertScenarioMapTaskEditing();
			SimulationContentCatalog catalog = SimulationContentCatalog.BuiltIn;
			RunScenarioMultiRootLibraryTests(Path.Combine(root, "multi-root-library"), catalog);
			Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(root, "scenario.r752-authoring",
				"R752 区域巡逻作者化回归", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
				catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
				&& draft is not null,
				"The standalone authoring session must create an isolated draft from a real Core defense template: " + reason);
			BudgetScenarioAuthoringSession session = draft!;
			Assert(session.IsNewPackage && session.Version == "1.0.0"
				&& session.GetAssignableAiActors().Any(actor => actor.RequestId == "starter-hostile-aircraft")
				&& session.GetAssignableAiActors().All(actor => actor.RequestId != "starter-headquarters")
				&& session.GetReinforcementAirports().Any(airport => airport.RequestId == "starter-attacker-airport"
					&& airport.Faction == Faction.Attacker)
				&& session.GetReinforcementAircraft().Any(aircraft => aircraft.DefinitionId == "f16c"),
				"Authoring choices must come from mobile AI assets, an explicitly granted AI airport, and the allowed priced aircraft catalog.");

			BudgetScenarioInitialAiTask authoredTask = new()
			{
				Id = "r750.ai.patrol",
				UnitAssetRequestId = "starter-hostile-aircraft",
				Kind = UnitMissionTaskKind.PatrolBetweenWaypoints,
				WaypointXKm = 220.25,
				WaypointYKm = 104.75,
				SecondaryWaypointXKm = 250.125,
				SecondaryWaypointYKm = 125.75
			};
			string[] originalInitialAiTaskIds = session.GetInitialAiTasks()
				.Select(task => task.Id).ToArray();
			long allocatedBeforeEdit = GC.GetTotalAllocatedBytes(precise: true);
			Stopwatch editTimer = Stopwatch.StartNew();
			Assert(session.TryReplaceInitialAiTasks([authoredTask], out reason),
				"A valid AI waypoint must be accepted through the same Core scenario factory validation: " + reason);
			Assert(session.CanUndo && !session.CanRedo && session.TryUndo(out reason)
				&& session.GetInitialAiTasks().Select(task => task.Id).SequenceEqual(originalInitialAiTaskIds)
				&& session.CanRedo
				&& session.TryRedo(out reason)
				&& session.GetInitialAiTasks().Single().Id == authoredTask.Id,
				"The author document history must undo and redo an initial AI task through the validated Core draft, preserving its stable ID: " + reason);

			Assert(session.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? beforeTestRun,
				out reason) && beforeTestRun is not null,
				"A test run must begin with a verifiable author-document and undo-history snapshot: " + reason);
			string authoringStateBeforeTestRun = System.Text.Json.JsonSerializer.Serialize(beforeTestRun!);
			int authoringRevisionBeforeTestRun = session.DocumentRevision;
			bool authoringCanUndoBeforeTestRun = session.CanUndo;
			bool authoringCanRedoBeforeTestRun = session.CanRedo;
			bool authoringDirtyBeforeTestRun = session.IsDirty;
			Faction configuredPlayerFaction = session.PlayerFaction;
			BudgetScenarioTestRunSession? isolatedRunA = null;
			BudgetScenarioTestRunSession? isolatedRunB = null;
			Assert(BudgetScenarioTestRunSession.TryCreate(session,
				out isolatedRunA, out reason) && isolatedRunA is not null
				&& BudgetScenarioTestRunSession.TryCreate(session,
					out isolatedRunB, out reason) && isolatedRunB is not null,
				"Each editor test-run entry must build a fresh world through the production Core factory: " + reason);
			BudgetScenarioTestRunSession firstIsolatedRun = isolatedRunA!;
			BudgetScenarioTestRunSession secondIsolatedRun = isolatedRunB!;
			SavedGameState firstInitialState = firstIsolatedRun.World.ExportState();
			SavedGameState secondInitialState = secondIsolatedRun.World.ExportState();
			string firstMatchInstanceId = firstInitialState.BudgetMatch?.MatchInstanceId ?? string.Empty;
			string secondMatchInstanceId = secondInitialState.BudgetMatch?.MatchInstanceId ?? string.Empty;
			Assert(!string.IsNullOrWhiteSpace(firstMatchInstanceId)
				&& !string.IsNullOrWhiteSpace(secondMatchInstanceId)
				&& !string.Equals(firstMatchInstanceId, secondMatchInstanceId, StringComparison.Ordinal),
				"Separate isolated test runs must receive nonempty, distinct match identities to prevent reward/request collisions.");
			string initialRunA = SerializeStateForScenarioParity(firstInitialState);
			string initialRunB = SerializeStateForScenarioParity(secondInitialState);
			Assert(initialRunA == initialRunB
				&& firstIsolatedRun.World.PlayerFaction == configuredPlayerFaction
				&& firstIsolatedRun.World.ElapsedSimulationSeconds == 0.0
				&& !firstIsolatedRun.World.BattleStarted && firstIsolatedRun.World.IsPaused,
				"Repeated test-run entry must start from the same seed and initial Core state, paused before battle.");
			Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(root, "scenario.r859-attacker-role",
				"R859 进攻方试运行角色", BudgetMatchScenarioFactory.StarterAttackScenarioId,
				catalog, null, out BudgetScenarioAuthoringSession? attackerRoleDraft, out reason)
				&& attackerRoleDraft is not null && attackerRoleDraft.PlayerFaction == Faction.Attacker
				&& BudgetScenarioTestRunSession.TryCreate(attackerRoleDraft,
					out BudgetScenarioTestRunSession? attackerRoleRun, out reason)
				&& attackerRoleRun is not null && attackerRoleRun.World.PlayerFaction == Faction.Attacker
				&& session.PlayerFaction == configuredPlayerFaction,
				"The test run must take its selectable player role from the authored rules and leave another open document untouched: " + reason);
			IReadOnlyList<BudgetScenarioObjectiveProgress> initialObjectiveProgress =
				firstIsolatedRun.World.GetBudgetScenarioObjectiveProgressSnapshot();
			Assert(initialObjectiveProgress.Count == firstIsolatedRun.World.ActiveBudgetRules!.MissionObjectiveSets
				.Sum(set => set.Conditions.Count),
				"The runtime inspector must read objective status from the same Core evaluator used for victory.");
			Assert(firstIsolatedRun.Start(out reason), "The isolated test run must start through the Core battle command: " + reason);
			firstIsolatedRun.AdvanceOneFixedStep();
			double firstTestRunElapsed = firstIsolatedRun.World.ElapsedSimulationSeconds;
			Assert(firstTestRunElapsed == SimulationWorld.FixedSimulationStepSeconds
				&& firstIsolatedRun.SetPaused(true),
				"The test-run controller must advance the real Core fixed step and support pausing it.");
			firstIsolatedRun.AdvanceOneFixedStep();
			Assert(firstIsolatedRun.World.ElapsedSimulationSeconds == firstTestRunElapsed,
				"A paused test run must not advance Core simulation time.");
			Assert(firstIsolatedRun.SetPaused(false), "The test run must resume the same Core world after pausing.");
			firstIsolatedRun.AdvanceOneFixedStep();
			Assert(firstIsolatedRun.World.ElapsedSimulationSeconds == firstTestRunElapsed
				+ SimulationWorld.FixedSimulationStepSeconds,
				"Resuming must continue the same fixed-step Core simulation rather than replacing it.");
			firstIsolatedRun.End();
			double endedTestRunElapsed = firstIsolatedRun.World.ElapsedSimulationSeconds;
			firstIsolatedRun.AdvanceOneFixedStep();
			Assert(firstIsolatedRun.IsEnded && firstIsolatedRun.World.IsPaused
				&& firstIsolatedRun.World.ElapsedSimulationSeconds == endedTestRunElapsed
				&& !secondIsolatedRun.World.BattleStarted && secondIsolatedRun.World.ElapsedSimulationSeconds == 0.0,
				"Ending one run must stop it, leave a second run clean, and prevent stale-world continuation.");
			Assert(session.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? afterTestRun,
				out reason) && afterTestRun is not null
				&& System.Text.Json.JsonSerializer.Serialize(afterTestRun!) == authoringStateBeforeTestRun
				&& session.DocumentRevision == authoringRevisionBeforeTestRun
				&& session.CanUndo == authoringCanUndoBeforeTestRun
				&& session.CanRedo == authoringCanRedoBeforeTestRun
				&& session.IsDirty == authoringDirtyBeforeTestRun
				&& session.PlayerFaction == configuredPlayerFaction,
				"Test-run simulation must not modify the author document, source state, or undo/redo history: " + reason);
			Console.WriteLine("BUDGET-SCENARIO-ISOLATED-TEST-RUN sameCoreFactory=true authoredRolePreserved=true deterministicInitialState=true pauseResume=true repeatedRunClean=true documentUndoHistoryUnchanged=true PASS");
			MeasureIsolatedTestRunLifecycle(session, "starter-authoring-draft");
			MeasureLargeScenarioAuthoringLifecycle(catalog, root);

			BudgetScenarioInitialAsset eventActorAsset = new()
			{
				RequestId = "starter-hostile-secondary",
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "f16c",
				Faction = Faction.Attacker,
				XKm = 275.0,
				YKm = 112.0
			};
			BudgetScenarioInitialAsset areaEventActorAsset = new()
			{
				RequestId = "starter-hostile-area-actor",
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "f16c",
				Faction = Faction.Attacker,
				XKm = 272.0,
				YKm = 118.0
			};
			BudgetScenarioInitialAsset moveTaskActorAsset = new()
			{
				RequestId = "starter-hostile-move-actor",
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "f16c",
				Faction = Faction.Attacker,
				XKm = 230.0,
				YKm = 72.0
			};
			BudgetScenarioInitialAsset areaPatrolTaskActorAsset = new()
			{
				RequestId = "starter-hostile-area-patrol-actor",
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "f16c",
				Faction = Faction.Attacker,
				XKm = 245.0,
				YKm = 110.0
			};
			Assert(session.TryReplaceInitialAssets(session.GetInitialAssets().Append(eventActorAsset)
				.Append(areaEventActorAsset).Append(moveTaskActorAsset).Append(areaPatrolTaskActorAsset), out reason)
			&& session.GetWaypointEventActors().Any(actor => actor.RequestId == eventActorAsset.RequestId
				&& actor.Faction == Faction.Attacker)
			&& session.GetWaypointEventActors().Any(actor => actor.RequestId == areaEventActorAsset.RequestId)
			&& session.GetWaypointEventActors().Any(actor => actor.RequestId == authoredTask.UnitAssetRequestId
				&& actor.Label.Contains("事件触发后改派", StringComparison.Ordinal)),
			"Waypoint events must offer every mobile non-player grant and disclose when its initial AI task will be replaced: " + reason);
			BudgetScenarioInitialAiTask authoredRouteTask = new()
			{
				Id = "r754.ai.ordered-route",
				UnitAssetRequestId = areaEventActorAsset.RequestId,
				Kind = UnitMissionTaskKind.FollowWaypointRoute,
				WaypointXKm = 272.0,
				WaypointYKm = 118.0,
				RouteWaypoints =
				[
					new UnitMissionWaypoint(272.0, 118.0),
					new UnitMissionWaypoint(274.0, 120.0),
					new UnitMissionWaypoint(276.0, 122.0)
				]
			};
			BudgetScenarioInitialAiTask authoredMoveTask = new()
			{
				Id = "r762.ai.move",
				UnitAssetRequestId = moveTaskActorAsset.RequestId,
				Kind = UnitMissionTaskKind.MoveToWaypoint,
				WaypointXKm = 255.0,
				WaypointYKm = 94.0
			};
			BudgetScenarioInitialAiTask authoredAreaTask = new()
			{
				Id = "r762.ai.area-patrol",
				UnitAssetRequestId = areaPatrolTaskActorAsset.RequestId,
				Kind = UnitMissionTaskKind.PatrolWithinArea,
				WaypointXKm = 245.0,
				WaypointYKm = 110.0,
				PatrolRadiusKm = 4.0
			};
			Assert(session.TryReplaceInitialAiTasks(session.GetInitialAiTasks()
				.Append(authoredRouteTask).Append(authoredMoveTask).Append(authoredAreaTask), out reason),
				"The authoring session must accept and deep-copy all supported initial task kinds, including a bounded ordered route: " + reason);
			Assert(session.GetTaskCompletionEventTriggers().Any(option => option.TaskId == authoredRouteTask.Id
				&& option.AssetRequestId == authoredRouteTask.UnitAssetRequestId
				&& option.Faction == Faction.Attacker)
				&& session.GetTaskCompletionEventTriggers().Any(option => option.TaskId == authoredMoveTask.Id)
				&& session.GetTaskCompletionEventTriggers().All(option => option.TaskId != authoredTask.Id
					&& option.TaskId != authoredAreaTask.Id),
				"Only finite, Core-owned initial AI tasks on stable grants may be offered as completion triggers; patrol tasks must remain open-ended.");
			BudgetScenarioReinforcementEvent authoredEvent = new()
			{
				Id = "r747.asset-reinforcement",
				ActionKind = BudgetScenarioEventActionKind.AircraftReinforcement,
				TriggerKind = BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed,
				TriggerAssetRequestId = eventActorAsset.RequestId,
				Faction = Faction.Attacker,
				EntryAirportAssetRequestId = "starter-attacker-airport",
				AircraftDefinitionId = "f16c",
				MaximumOccurrences = 3,
				RepeatIntervalSeconds = 60.0,
				CancelIfAssetDestroyedRequestId = "starter-headquarters",
				ContinueAfterFailure = true
			};
			BudgetScenarioReinforcementEvent authoredWaypointEvent = new()
			{
				Id = "r751.ai-patrol-event",
				ActionKind = BudgetScenarioEventActionKind.AssignAiMoveToWaypoint,
				TriggerAtSimulationSeconds = 30.0,
				Faction = Faction.Attacker,
				TargetAssetRequestId = authoredTask.UnitAssetRequestId,
				MissionTaskId = "r751.ai-patrol-task",
				MissionTaskKind = UnitMissionTaskKind.PatrolBetweenWaypoints,
				MissionTaskWaypointXKm = 230.125,
				MissionTaskWaypointYKm = 96.75,
				MissionTaskSecondaryWaypointXKm = 260.25,
				MissionTaskSecondaryWaypointYKm = 125.5
			};
			BudgetScenarioReinforcementEvent authoredAreaPatrolEvent = new()
			{
				Id = "r752.ai-area-patrol-event",
				ActionKind = BudgetScenarioEventActionKind.AssignAiMoveToWaypoint,
				TriggerAtSimulationSeconds = 45.0,
				Faction = Faction.Attacker,
				TargetAssetRequestId = areaEventActorAsset.RequestId,
				MissionTaskId = "r752.ai-area-patrol-task",
				MissionTaskKind = UnitMissionTaskKind.PatrolWithinArea,
				MissionTaskWaypointXKm = 245.0,
				MissionTaskWaypointYKm = 110.0,
				MissionTaskPatrolRadiusKm = 6.25
			};
			BudgetScenarioReinforcementEvent authoredRouteEvent = new()
			{
				Id = "r754.ai.ordered-route-event",
				ActionKind = BudgetScenarioEventActionKind.AssignAiMoveToWaypoint,
				TriggerAtSimulationSeconds = 60.0,
				Faction = Faction.Attacker,
				TargetAssetRequestId = areaEventActorAsset.RequestId,
				MissionTaskId = "r754.ai.ordered-route-event-task",
				MissionTaskKind = UnitMissionTaskKind.FollowWaypointRoute,
				MissionTaskWaypointXKm = 272.0,
				MissionTaskWaypointYKm = 118.0,
				MissionTaskRouteWaypoints =
				[
					new UnitMissionWaypoint(272.0, 118.0),
					new UnitMissionWaypoint(274.5, 120.5),
					new UnitMissionWaypoint(277.0, 123.0)
				]
			};
			Assert(session.TryReplaceReinforcementEvents(
				[authoredEvent, authoredWaypointEvent, authoredAreaPatrolEvent, authoredRouteEvent], out reason),
				"Priced reinforcement and existing-unit waypoint/patrol/ordered-route actions must pass shared Core validation: " + reason);
			BudgetScenarioInitialAsset authoredAsset = new()
			{
				RequestId = "r746.player-f16",
				Kind = BudgetScenarioAssetKind.PurchasedUnit,
				DefinitionId = "f16c",
				Faction = Faction.Defender,
				XKm = 100.125,
				YKm = 120.75,
				InitialLoadout = [new LoadoutEntry("amraam", 2)]
			};
			Assert(session.TryReplaceInitialAssets(session.GetInitialAssets().Append(authoredAsset), out reason)
				&& session.GetInitialAssets().Any(asset => asset.RequestId == authoredAsset.RequestId
					&& asset.Kind == BudgetScenarioAssetKind.PurchasedUnit
					&& asset.InitialLoadout.Single() == authoredAsset.InitialLoadout.Single()),
				"Initial asset editing must preserve the stable request ID, paid purchase kind, exact coordinates, and custom compatible loadout: " + reason);
			BudgetScenarioObjectiveSet[] authoredObjectives =
			[
				new BudgetScenarioObjectiveSet
				{
					VictoryFaction = Faction.Attacker,
					CompletionMode = BudgetScenarioObjectiveCompletionMode.Any,
					Conditions =
					[
						new BudgetScenarioObjective
						{
							Id = "r746.attacker.eliminate-defender",
							Kind = BudgetScenarioObjectiveKind.EliminateFaction,
							TargetFaction = Faction.Defender
						}
					]
				},
				new BudgetScenarioObjectiveSet
				{
					VictoryFaction = Faction.Defender,
					CompletionMode = BudgetScenarioObjectiveCompletionMode.All,
					Conditions =
					[
						new BudgetScenarioObjective
						{
							Id = "r746.defender.protect-headquarters",
							Kind = BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime,
							AssetRequestId = "starter-headquarters",
							RequiredSimulationSeconds = 60.25
						}
					]
				}
			];
			Assert(session.TryReplaceMissionObjectiveSets(authoredObjectives, out reason),
				"Initial objective authoring must atomically validate both factions, stable granted assets, and continuous simulation time: " + reason);
			BudgetScenarioObjectiveSet[] invalidObjectives = authoredObjectives.Select(CopyObjectiveSet).ToArray();
			invalidObjectives.Single(set => set.VictoryFaction == Faction.Attacker).Conditions.Add(new BudgetScenarioObjective
			{
				Id = "r746.attacker.unknown-asset",
				Kind = BudgetScenarioObjectiveKind.DestroyAsset,
				AssetRequestId = "r746.missing-target"
			});
			Assert(!session.TryReplaceMissionObjectiveSets(invalidObjectives, out _)
				&& session.GetMissionObjectiveSets().Single(set => set.VictoryFaction == Faction.Attacker).Conditions.Count == 1,
				"An invalid objective asset reference must be rejected without mutating the accepted draft.");
			Assert(!session.TryReplaceInitialAssets(session.GetInitialAssets()
				.Where(asset => asset.RequestId != "starter-headquarters"), out _)
				&& session.GetInitialAssets().Any(asset => asset.RequestId == "starter-headquarters"),
				"A stable initial asset referenced by an objective must not be deletable until the objective is edited.");
			BudgetDeploymentZone[] authoredZones = session.GetDeploymentZones().ToArray();
			string[] allowedUnits = session.GetAllowedUnitDefinitionIds().ToArray();
			long defenderBudget = session.DefenderInitialBudgetUsd;
			Assert(session.TryReplaceScenarioRules("R746 编辑后的关卡说明", "两方胜负由 Core 目标结算。",
				Faction.Defender, defenderBudget + 1, session.AttackerInitialBudgetUsd,
				allowedUnits, authoredZones, session.PreparationPurchaseRefundPercent,
				BudgetScenarioDifficulty.Advanced, out reason),
				"Scenario text, faction, budgets, recommendation, purchase allowlist, and deployment zones must update through one Core-validated transaction: " + reason);
			Assert(!session.TryReplaceScenarioRules("invalid zone", "invalid candidate", Faction.Defender,
				defenderBudget + 50, session.AttackerInitialBudgetUsd, allowedUnits,
				authoredZones.Take(1), out _)
				&& session.DefenderInitialBudgetUsd == defenderBudget + 1
				&& session.RecommendedDifficulty == BudgetScenarioDifficulty.Advanced
				&& session.ScenarioBriefing == "R746 编辑后的关卡说明",
				"Rejected rule edits must preserve the accepted text, budget, author recommendation, and complete two-faction deployment-zone rules.");
			Assert(!session.TryReplaceScenarioRules(session.ScenarioBriefing, session.PlayerObjective,
				session.PlayerFaction, session.DefenderInitialBudgetUsd, session.AttackerInitialBudgetUsd,
				session.GetAllowedUnitDefinitionIds(), session.GetDeploymentZones(),
				session.PreparationPurchaseRefundPercent, (BudgetScenarioDifficulty)999, out _)
				&& session.RecommendedDifficulty == BudgetScenarioDifficulty.Advanced,
				"Core validation must reject an undefined author recommendation without mutating the current scenario rules.");
			const double authoredInitialHeadingDegrees = 123.75;
			BudgetScenarioInitialAirState authoredInitialAirState = new()
			{
				AltitudeKm = 5.5,
				TrueAirspeedKph = 475.25,
				FuelMassKg = 1800.5
			};
			const double authoredInitialHealthFraction = 0.625;
			const bool authoredInitialAutoControlEnabled = false;
			BudgetScenarioInitialSensorState authoredInitialSensorState = new()
			{
				RadarEmissionEnabled = false,
				EsmEnabled = false
			};
			using (var hiddenForm = new BudgetScenarioAuthoringForm(catalog))
			{
				Assert(hiddenForm.BindDraftForSelfTest(session, out reason),
					"The independent authoring form must bind the current Core assets, both-side objectives, and purchase options without showing a window: " + reason);
				Assert(hiddenForm.ValidationReportForSelfTest?.CanPublish == true
					&& hiddenForm.TestRunEnabledForSelfTest,
					"The real editor test-run control must be enabled only for a draft that passed the production Core factory.");
				Assert(hiddenForm.ApplyRecommendedDifficultyForSelfTest(BudgetScenarioDifficulty.Expert, out reason)
					&& session.RecommendedDifficulty == BudgetScenarioDifficulty.Expert
					&& hiddenForm.ApplyRecommendedDifficultyForSelfTest(BudgetScenarioDifficulty.Advanced, out reason)
					&& session.RecommendedDifficulty == BudgetScenarioDifficulty.Advanced,
					"The real authoring dropdown must apply and reload an author recommendation through the validated document transaction: " + reason);
				Assert(hiddenForm.SelectInitialAssetForSelfTest("starter-headquarters")
					&& !hiddenForm.InitialRadarControlEnabledForSelfTest
					&& !hiddenForm.InitialEsmControlEnabledForSelfTest
					&& hiddenForm.InitialHeadingControlEnabledForSelfTest,
					"The real authoring controls must disable initial radar/ESM switches for a Core headquarters without those receiver/emitter capabilities.");
				Assert(hiddenForm.ApplyInitialHeadingForSelfTest("starter-headquarters", 359.75, out reason)
					&& session.GetInitialAssets().Single(asset => asset.RequestId == "starter-headquarters")
						.InitialHeadingDegrees == 359.75,
					"The all-unit heading control must author a non-rounded near-wrap heading on the Core headquarters.");
				Assert(!hiddenForm.ApplyInitialHeadingForSelfTest("starter-headquarters", 360.0, out _)
					&& session.GetInitialAssets().Single(asset => asset.RequestId == "starter-headquarters")
						.InitialHeadingDegrees == 359.75,
					"An invalid heading must be rejected without replacing the last accepted ground-unit draft.");
				Assert(hiddenForm.SelectInitialAssetForSelfTest(authoredAsset.RequestId)
					&& hiddenForm.InitialRadarControlEnabledForSelfTest
					&& hiddenForm.InitialEsmControlEnabledForSelfTest,
					"A compatible F-16 initial asset must expose both switches using the same Core capability checks.");
				Assert(hiddenForm.ApplyInitialAirStateForSelfTest(authoredAsset.RequestId,
					authoredInitialHeadingDegrees, authoredInitialAirState, out reason),
					"The real authoring controls must split shared aircraft heading from altitude, actual speed, and fuel initialization: " + reason);
				Assert(hiddenForm.ApplyInitialHealthForSelfTest(authoredAsset.RequestId,
					authoredInitialHealthFraction * 100.0, out reason),
					"The real authoring control must parse and Core-validate an optional initial integrity percentage on a purchased aircraft: " + reason);
				Assert(hiddenForm.ApplyInitialSensorStateForSelfTest(authoredAsset.RequestId,
					authoredInitialSensorState, out reason),
					"The real three-choice controls must author radar-off and ESM-off on a compatible aircraft: " + reason);
				Assert(hiddenForm.ApplyInitialAutoControlForSelfTest(authoredAsset.RequestId,
					authoredInitialAutoControlEnabled, out reason),
					"The real asset control-mode dropdown must persist player manual-command mode without conflating it with direct flight: " + reason);
				Assert(!hiddenForm.ApplyInitialAutoControlForSelfTest("starter-hostile-aircraft", false,
					out string enemyManualControlReason)
					&& enemyManualControlReason.Contains("玩家阵营", StringComparison.Ordinal)
					&& session.GetInitialAssets().Single(asset => asset.RequestId == "starter-hostile-aircraft")
						.InitialAutoControlEnabled is null,
					"The authoring form must reject manual command authority for an enemy AI asset without mutating the accepted draft.");
				Assert(!hiddenForm.ApplyInitialHealthForSelfTest(authoredAsset.RequestId, 0.0, out _)
					&& session.GetInitialAssets().Single(asset => asset.RequestId == authoredAsset.RequestId)
						.InitialHealthFraction == authoredInitialHealthFraction,
					"Zero integrity must be rejected by the authoring UI without mutating the last accepted draft.");
				BudgetScenarioInitialAsset beforeMapMove = session.GetInitialAssets()
					.Single(asset => asset.RequestId == authoredAsset.RequestId);
				BudgetScenarioInitialAsset expectedMapMove = System.Text.Json.JsonSerializer.Deserialize<BudgetScenarioInitialAsset>(
					System.Text.Json.JsonSerializer.Serialize(beforeMapMove))
					?? throw new InvalidOperationException("The Core asset snapshot could not be copied for the map-placement regression.");
				expectedMapMove.XKm = 101.25;
				expectedMapMove.YKm = 121.5;
				Assert(hiddenForm.ApplyAssetMapPositionForSelfTest(authoredAsset.RequestId,
					101.25, 121.5, out reason)
				&& System.Text.Json.JsonSerializer.Serialize(session.GetInitialAssets()
					.Single(asset => asset.RequestId == authoredAsset.RequestId))
					== System.Text.Json.JsonSerializer.Serialize(expectedMapMove),
				"Applying a map coordinate must use Core validation/undo while preserving every other authored asset field: " + reason);
			authoredAsset.XKm = expectedMapMove.XKm;
			authoredAsset.YKm = expectedMapMove.YKm;
			}
			authoredAsset.InitialHeadingDegrees = authoredInitialHeadingDegrees;
			authoredAsset.InitialAirState = authoredInitialAirState;
			authoredAsset.InitialAutoControlEnabled = authoredInitialAutoControlEnabled;
			Assert(session.GetInitialAssets().Single(asset => asset.RequestId == authoredAsset.RequestId)
				.InitialAirState is BudgetScenarioInitialAirState savedAirState
				&& savedAirState.HeadingDegrees is null
				&& savedAirState.AltitudeKm == authoredInitialAirState.AltitudeKm
				&& savedAirState.TrueAirspeedKph == authoredInitialAirState.TrueAirspeedKph
				&& savedAirState.FuelMassKg == authoredInitialAirState.FuelMassKg
				&& session.GetInitialAssets().Single(asset => asset.RequestId == authoredAsset.RequestId)
					.InitialHeadingDegrees == authoredInitialHeadingDegrees
				&& session.GetInitialAssets().Single(asset => asset.RequestId == authoredAsset.RequestId)
					.InitialSensorState is BudgetScenarioInitialSensorState savedSensorState
					&& savedSensorState.RadarEmissionEnabled == authoredInitialSensorState.RadarEmissionEnabled
					&& savedSensorState.EsmEnabled == authoredInitialSensorState.EsmEnabled
				&& session.GetInitialAssets().Single(asset => asset.RequestId == authoredAsset.RequestId)
					.InitialAutoControlEnabled == authoredInitialAutoControlEnabled
				&& session.GetInitialAssets().Single(asset => asset.RequestId == authoredAsset.RequestId)
					.InitialHealthFraction == authoredInitialHealthFraction,
				"The authoring session must retain flight, integrity, sensor, and control inputs after the form's apply action.");
			editTimer.Stop();
			Console.WriteLine($"BUDGET-SCENARIO-AUTHOR-EDIT sample=1 elapsedMs={editTimer.Elapsed.TotalMilliseconds:0.###} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - allocatedBeforeEdit) / 1048576.0:0.00} assets={session.GetInitialAssets().Count} tasks={session.GetInitialAiTasks().Count} objectives={session.GetMissionObjectiveSets().Sum(set => set.Conditions.Count)} events={session.GetReinforcementEvents().Count} mapKm=300x210 performanceClaim=none");
			Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? firstIdentity, out reason)
				&& firstIdentity is not null,
				"A new authored AI-task and reinforcement scenario must publish as a versioned Core package: " + reason);
			BudgetScenarioPackageIdentity publishedIdentity = firstIdentity!;
			string firstPackagePath = Path.Combine(root, publishedIdentity.Id + "-" + publishedIdentity.Version
				+ BudgetScenarioLibrary.PackageExtension);
			byte[] sourceVersionBytes = File.ReadAllBytes(firstPackagePath);
			Assert(BudgetScenarioLibrary.TryOpen(root, catalog, null, out BudgetScenarioLibrary? firstLibrary, out reason)
				&& firstLibrary is not null,
				"The standalone authored scenario package must pass the production Core library loader: " + reason);
			Assert(firstLibrary!.TryResolve(publishedIdentity, out BudgetScenarioPackageEntry? firstEntry)
				&& firstEntry is not null,
				"The exact published package identity must resolve in the production Core library: " + reason);
			string legacyScenarioId = "scenario.r875-legacy-rating";
			BudgetScenarioTemplate legacyRatingTemplate = firstEntry!.CreateTemplateCopy();
			legacyRatingTemplate.SchemaVersion = BudgetScenarioTemplate.PreparationPurchaseRefundSchemaVersion;
			legacyRatingTemplate.Rules.ScenarioId = legacyScenarioId;
			legacyRatingTemplate.Rules.ScenarioName = "R875 legacy rating migration";
			legacyRatingTemplate.Rules.ScenarioPackageVersion = string.Empty;
			legacyRatingTemplate.Rules.ScenarioPackageContentSha256 = string.Empty;
			legacyRatingTemplate.Rules.RecommendedDifficulty = BudgetScenarioDifficulty.Standard;
			BudgetScenarioPackageManifest legacyRatingManifest = firstEntry.CreateManifestCopy();
			legacyRatingManifest.Id = legacyScenarioId;
			legacyRatingManifest.Name = legacyRatingTemplate.Rules.ScenarioName;
			legacyRatingManifest.Version = "1.0.0";
			legacyRatingManifest.RequiredScenarioSchemaVersion = legacyRatingTemplate.SchemaVersion;
			string legacyRatingRoot = Path.Combine(root, "legacy-rating-schema");
			Assert(BudgetScenarioLibrary.TrySaveNew(legacyRatingRoot, legacyRatingManifest,
				legacyRatingTemplate, catalog, null, out _, out reason),
				"A schema-19 package with the legacy default difficulty must remain representable for migration testing: " + reason);
			string legacyRatingPath = Path.Combine(legacyRatingRoot,
				legacyScenarioId + "-1.0.0" + BudgetScenarioLibrary.PackageExtension);
			System.Text.Json.Nodes.JsonNode legacyRatingDocument = System.Text.Json.Nodes.JsonNode.Parse(
				File.ReadAllBytes(legacyRatingPath)) ?? throw new InvalidDataException("旧版难度测试关包 JSON 为空。");
			legacyRatingDocument["Scenario"]!["Rules"]!.AsObject().Remove(nameof(BudgetMatchRules.RecommendedDifficulty));
			File.WriteAllBytes(legacyRatingPath, System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(legacyRatingDocument));
			Assert(BudgetScenarioLibrary.TryOpen(legacyRatingRoot, catalog, null,
				out BudgetScenarioLibrary? legacyRatingLibrary, out reason)
				&& legacyRatingLibrary is not null && legacyRatingLibrary.LoadWarnings.Count == 0
				&& legacyRatingLibrary.TryGetLatest(legacyScenarioId, out BudgetScenarioPackageEntry? legacyRatingEntry)
				&& legacyRatingEntry?.RecommendedDifficulty == BudgetScenarioDifficulty.Standard
				&& legacyRatingEntry.CreateTemplateCopy().SchemaVersion == BudgetScenarioTemplate.CurrentSchemaVersion,
				"A pre-rating package with the field absent must load as the explicit Standard default and normalize to the current schema: " + reason);
			BudgetScenarioTemplate publishedTemplate = firstEntry!.CreateTemplateCopy();
			BudgetScenarioTemplate schema7RouteTemplate = firstEntry!.CreateTemplateCopy();
			schema7RouteTemplate.SchemaVersion = BudgetScenarioTemplate.WaypointRouteTaskSchemaVersion - 1;
			schema7RouteTemplate.Rules.ScenarioId = "scenario.schema7-route-negative";
			schema7RouteTemplate.Rules.ScenarioName = "Schema 7 route rejection";
			schema7RouteTemplate.Rules.RecommendedDifficulty = BudgetScenarioDifficulty.Standard;
			schema7RouteTemplate.Rules.ScenarioPackageVersion = string.Empty;
			schema7RouteTemplate.Rules.ScenarioPackageContentSha256 = string.Empty;
			var schema7RouteManifest = new BudgetScenarioPackageManifest
			{
				Id = schema7RouteTemplate.Rules.ScenarioId,
				Name = schema7RouteTemplate.Rules.ScenarioName,
				Version = "1.0.0",
				RequiredScenarioSchemaVersion = schema7RouteTemplate.SchemaVersion
			};
			string schema7RoutePackageDirectory = Path.Combine(root, "legacy-route-schema");
			Assert(!BudgetScenarioLibrary.TrySaveNew(schema7RoutePackageDirectory, schema7RouteManifest,
				schema7RouteTemplate, catalog, null, out _, out string schema7RouteReason)
				&& schema7RouteReason.Contains("顺序航路", StringComparison.Ordinal)
				&& !Directory.Exists(schema7RoutePackageDirectory),
				"A version-7 scenario package must reject newly introduced ordered-route data before creating a package directory.");
			BudgetScenarioReinforcementEvent? publishedEvent = publishedTemplate.Rules.ReinforcementEvents
				.SingleOrDefault(item => item.Id == authoredEvent.Id);
			BudgetScenarioReinforcementEvent? publishedWaypointEvent = publishedTemplate.Rules.ReinforcementEvents
				.SingleOrDefault(item => item.Id == authoredWaypointEvent.Id);
			BudgetScenarioReinforcementEvent? publishedAreaPatrolEvent = publishedTemplate.Rules.ReinforcementEvents
				.SingleOrDefault(item => item.Id == authoredAreaPatrolEvent.Id);
			BudgetScenarioReinforcementEvent? publishedRouteEvent = publishedTemplate.Rules.ReinforcementEvents
				.SingleOrDefault(item => item.Id == authoredRouteEvent.Id);
			BudgetScenarioInitialAsset? publishedAsset = publishedTemplate.InitialAssets.SingleOrDefault(asset => asset.RequestId == authoredAsset.RequestId);
			Assert(publishedTemplate.InitialAiTasks.Single(task => task.Id == authoredTask.Id) is BudgetScenarioInitialAiTask savedTask
				&& savedTask.Id == authoredTask.Id && savedTask.UnitAssetRequestId == authoredTask.UnitAssetRequestId
				&& savedTask.Kind == authoredTask.Kind
				&& savedTask.WaypointXKm == authoredTask.WaypointXKm
				&& savedTask.WaypointYKm == authoredTask.WaypointYKm
				&& savedTask.SecondaryWaypointXKm == authoredTask.SecondaryWaypointXKm
				&& savedTask.SecondaryWaypointYKm == authoredTask.SecondaryWaypointYKm
				&& publishedTemplate.InitialAiTasks.Single(task => task.Id == authoredRouteTask.Id) is BudgetScenarioInitialAiTask savedRouteTask
				&& savedRouteTask.Kind == UnitMissionTaskKind.FollowWaypointRoute
				&& savedRouteTask.RouteWaypoints.SequenceEqual(authoredRouteTask.RouteWaypoints)
				&& publishedTemplate.InitialAiTasks.Single(task => task.Id == authoredMoveTask.Id).Kind == UnitMissionTaskKind.MoveToWaypoint
				&& publishedTemplate.InitialAiTasks.Single(task => task.Id == authoredAreaTask.Id).Kind == UnitMissionTaskKind.PatrolWithinArea
				&& publishedTemplate.InitialAiTasks.Single(task => task.Id == authoredAreaTask.Id).PatrolRadiusKm == authoredAreaTask.PatrolRadiusKm
				&& firstEntry.CreateManifestCopy().Dependencies.Count == 0
				&& publishedEvent is not null && publishedEvent.Id == authoredEvent.Id
				&& publishedEvent.TriggerKind == authoredEvent.TriggerKind
				&& publishedEvent.TriggerAssetRequestId == authoredEvent.TriggerAssetRequestId
				&& publishedEvent.TriggerAtSimulationSeconds == authoredEvent.TriggerAtSimulationSeconds
				&& publishedEvent.MaximumOccurrences == authoredEvent.MaximumOccurrences
				&& publishedEvent.RepeatIntervalSeconds == authoredEvent.RepeatIntervalSeconds
				&& publishedEvent.CancelIfAssetDestroyedRequestId == authoredEvent.CancelIfAssetDestroyedRequestId
				&& publishedEvent.ContinueAfterFailure == authoredEvent.ContinueAfterFailure
				&& publishedEvent.Faction == authoredEvent.Faction
				&& publishedEvent.EntryAirportAssetRequestId == authoredEvent.EntryAirportAssetRequestId
				&& publishedEvent.AircraftDefinitionId == authoredEvent.AircraftDefinitionId
				&& publishedWaypointEvent is not null
				&& publishedWaypointEvent.ActionKind == authoredWaypointEvent.ActionKind
				&& publishedWaypointEvent.TargetAssetRequestId == authoredWaypointEvent.TargetAssetRequestId
				&& publishedWaypointEvent.MissionTaskId == authoredWaypointEvent.MissionTaskId
				&& publishedWaypointEvent.MissionTaskKind == authoredWaypointEvent.MissionTaskKind
				&& publishedWaypointEvent.MissionTaskWaypointXKm == authoredWaypointEvent.MissionTaskWaypointXKm
				&& publishedWaypointEvent.MissionTaskWaypointYKm == authoredWaypointEvent.MissionTaskWaypointYKm
				&& publishedWaypointEvent.MissionTaskSecondaryWaypointXKm == authoredWaypointEvent.MissionTaskSecondaryWaypointXKm
				&& publishedWaypointEvent.MissionTaskSecondaryWaypointYKm == authoredWaypointEvent.MissionTaskSecondaryWaypointYKm
				&& publishedAreaPatrolEvent is not null
				&& publishedAreaPatrolEvent.MissionTaskKind == UnitMissionTaskKind.PatrolWithinArea
				&& publishedAreaPatrolEvent.MissionTaskWaypointXKm == authoredAreaPatrolEvent.MissionTaskWaypointXKm
				&& publishedAreaPatrolEvent.MissionTaskWaypointYKm == authoredAreaPatrolEvent.MissionTaskWaypointYKm
				&& publishedAreaPatrolEvent.MissionTaskPatrolRadiusKm == authoredAreaPatrolEvent.MissionTaskPatrolRadiusKm
				&& publishedRouteEvent is not null
				&& publishedRouteEvent.MissionTaskKind == UnitMissionTaskKind.FollowWaypointRoute
				&& publishedRouteEvent.MissionTaskRouteWaypoints?.SequenceEqual(authoredRouteEvent.MissionTaskRouteWaypoints!) == true
				&& publishedAsset is not null && publishedAsset.Kind == authoredAsset.Kind
				&& publishedAsset.DefinitionId == authoredAsset.DefinitionId
				&& publishedAsset.XKm == authoredAsset.XKm && publishedAsset.YKm == authoredAsset.YKm
				&& publishedAsset.InitialLoadout.Single() == authoredAsset.InitialLoadout.Single()
				&& publishedAsset.InitialHeadingDegrees == authoredInitialHeadingDegrees
				&& publishedAsset.InitialAirState?.HeadingDegrees is null
				&& publishedAsset.InitialSensorState is BudgetScenarioInitialSensorState publishedSensorState
				&& publishedSensorState.RadarEmissionEnabled == authoredInitialSensorState.RadarEmissionEnabled
				&& publishedSensorState.EsmEnabled == authoredInitialSensorState.EsmEnabled
				&& publishedAsset.InitialAutoControlEnabled == authoredInitialAutoControlEnabled
				&& publishedTemplate.Rules.MissionObjectiveSets.Count == 2
				&& publishedTemplate.Rules.MissionObjectiveSets.Sum(set => set.Conditions.Count) == 2
				&& publishedTemplate.Rules.MissionObjectiveSets.Single(set => set.VictoryFaction == Faction.Attacker).CompletionMode
					== BudgetScenarioObjectiveCompletionMode.Any
				&& publishedTemplate.Rules.ScenarioBriefing == "R746 编辑后的关卡说明"
				&& publishedTemplate.Rules.RecommendedDifficulty == BudgetScenarioDifficulty.Advanced
				&& publishedTemplate.Rules.DefenderInitialBudgetUsd == defenderBudget + 1,
				"The published package must round-trip assets, custom loadout, both objective groups, group semantics, recommendation, and edited scenario rules: " + reason);
			Assert(BudgetMatchScenarioFactory.TryCreateScenario(publishedIdentity.Id, catalog, null, firstLibrary,
				out SimulationWorld? runtimeWorld, out reason) && runtimeWorld is not null
				&& runtimeWorld.ExportState().Units.Single(unit => unit.DefinitionId == "su34")
					.MissionTask is SavedUnitMissionTaskState runtimeTask
				&& runtimeTask.TaskId == authoredTask.Id && runtimeTask.WaypointXKm == authoredTask.WaypointXKm
				&& runtimeTask.Kind == authoredTask.Kind
				&& runtimeTask.SecondaryWaypointXKm == authoredTask.SecondaryWaypointXKm
				&& runtimeTask.SecondaryWaypointYKm == authoredTask.SecondaryWaypointYKm
				&& runtimeWorld.ActiveBudgetRules?.ScenarioPackageVersion == publishedIdentity.Version
				&& runtimeWorld.ActiveBudgetRules?.RecommendedDifficulty == BudgetScenarioDifficulty.Advanced
				&& runtimeWorld.ActiveBudgetRules?.ScenarioPackageContentSha256 == publishedIdentity.ContentSha256
				&& runtimeWorld.ActiveBudgetRules?.ReinforcementEvents.Any(item => item.Id == authoredEvent.Id
					&& item.ActionKind == authoredEvent.ActionKind && item.TriggerKind == authoredEvent.TriggerKind) == true
				&& runtimeWorld.ActiveBudgetRules?.ReinforcementEvents.Any(item => item.Id == authoredWaypointEvent.Id
					&& item.ActionKind == authoredWaypointEvent.ActionKind
					&& item.TargetAssetRequestId == authoredWaypointEvent.TargetAssetRequestId) == true
				&& runtimeWorld.ActiveBudgetRules?.ReinforcementEvents.Any(item => item.Id == authoredAreaPatrolEvent.Id
					&& item.MissionTaskKind == UnitMissionTaskKind.PatrolWithinArea
					&& item.MissionTaskPatrolRadiusKm == authoredAreaPatrolEvent.MissionTaskPatrolRadiusKm) == true
				&& runtimeWorld.ActiveBudgetRules?.MissionObjectiveSets.Sum(set => set.Conditions.Count) == 2
				&& runtimeWorld.ActiveBudgetRules?.ScenarioPackageVersion == publishedIdentity.Version
				&& runtimeWorld.Units.Any(unit => unit.Definition.Id == authoredAsset.DefinitionId
					&& unit.X == authoredAsset.XKm && unit.Y == authoredAsset.YKm
					&& unit.Loadout.Any(mounted => mounted.Definition.Id == "amraam" && mounted.InitialCount == 2)
					&& !unit.RadarEmissionEnabled && !unit.EsmEnabled),
				"The released assets, radar/ESM switch positions, objective rules, task, event, and immutable package identity must reach the normal scenario factory: " + reason);
			SimulationWorld authoredRuntime = runtimeWorld!;
			int authoredRuntimeUnitId = authoredRuntime.GetBudgetLedgerSnapshot()
				.Single(entry => entry.RequestId == authoredAsset.RequestId).Units.Single().UnitId;
			Unit authoredRuntimeControlUnit = authoredRuntime.GetUnit(authoredRuntimeUnitId)
				?? throw new InvalidOperationException("已发布的手动控制资产未进入Core世界。");
			Assert(!authoredRuntimeControlUnit.AutoControl && !authoredRuntimeControlUnit.DirectFlightControl,
				"Published control choice must reach the existing player-manual Core state without entering direct flight.");
			BudgetScenarioInitialAiTask[] allInitialAiTasks = [authoredTask, authoredRouteTask, authoredMoveTask, authoredAreaTask];
			Dictionary<string, int> taskUnitIds = allInitialAiTasks.ToDictionary(task => task.Id, task =>
				authoredRuntime.GetBudgetLedgerSnapshot().Single(entry => entry.RequestId == task.UnitAssetRequestId)
					.Units.Single().UnitId, StringComparer.Ordinal);
			SavedGameState preBattleState = authoredRuntime.ExportState();
			Dictionary<string, SavedUnitState> preBattleTaskActors = allInitialAiTasks.ToDictionary(task => task.Id,
				task => preBattleState.Units.Single(unit => unit.Id == taskUnitIds[task.Id]), StringComparer.Ordinal);
			Assert(allInitialAiTasks.All(task => preBattleTaskActors[task.Id].MissionTask is SavedUnitMissionTaskState savedTask
				&& savedTask.TaskId == task.Id && savedTask.Kind == task.Kind
				&& savedTask.Status == UnitMissionTaskStatus.Active && preBattleTaskActors[task.Id].IsAlive),
				"The formal package factory must instantiate each of the four supported initial AI task kinds on its own live scenario-grant unit.");
			long startingBalance = authoredRuntime.TryGetBudgetBalance(Faction.Attacker,
				out long attackerBalance, out reason) ? attackerBalance
				: throw new InvalidOperationException("正式关包运行预算不可读：" + reason);
			int triggerAssetId = authoredRuntime.GetBudgetLedgerSnapshot()
				.Single(entry => entry.RequestId == authoredEvent.TriggerAssetRequestId).Units.Single().UnitId;
			Assert(authoredRuntime.StartFreeBattle(out reason), "A package-authored event must start through the normal battle command: " + reason);
			authoredRuntime.Update(5.0);
			SavedGameState afterTaskExecutionState = authoredRuntime.ExportState();
			bool allInitialTasksMoved = allInitialAiTasks.All(task =>
			{
				SavedUnitState before = preBattleTaskActors[task.Id];
				SavedUnitState after = afterTaskExecutionState.Units.Single(unit => unit.Id == taskUnitIds[task.Id]);
				return after.IsAlive && after.MissionTask is SavedUnitMissionTaskState currentTask
					&& currentTask.TaskId == task.Id && currentTask.Kind == task.Kind
					&& currentTask.Status == UnitMissionTaskStatus.Active
					&& Math.Sqrt(Math.Pow(after.X - before.X, 2) + Math.Pow(after.Y - before.Y, 2)) > 0.001;
			});
			string taskMovementSummary = string.Join(", ", allInitialAiTasks.Select(task =>
			{
				SavedUnitState before = preBattleTaskActors[task.Id];
				SavedUnitState after = afterTaskExecutionState.Units.Single(unit => unit.Id == taskUnitIds[task.Id]);
				return $"{task.Kind}={Math.Sqrt(Math.Pow(after.X - before.X, 2) + Math.Pow(after.Y - before.Y, 2)):0.000}km";
			}));
			Assert(allInitialTasksMoved,
				"Starting the formal budget battle must send every supported initial AI task through the live Core movement executor, not merely leave a stored task DTO. Displacements: " + taskMovementSummary);
			Console.WriteLine("BUDGET-AI-INITIAL-TASK-MOVEMENT elapsedSimulationSeconds=5 displacementByTask=" + taskMovementSummary);
			authoredRuntime.GetUnit(triggerAssetId)!.IsAlive = false;
			authoredRuntime.Update(0.05);
			string purchaseRequestId = "scenario-reinforcement." + authoredEvent.Id;
			BudgetLedgerEntry reinforcementPurchase = authoredRuntime.GetBudgetLedgerSnapshot()
				.Single(entry => entry.RequestId == purchaseRequestId);
			int grantedAirportId = authoredRuntime.GetBudgetLedgerSnapshot()
				.Single(entry => entry.RequestId == "starter-attacker-airport").Units.Single().UnitId;
			Unit reinforcedAircraft = authoredRuntime.GetUnit(reinforcementPurchase.Units.Single().UnitId)
				?? throw new InvalidOperationException("正式关包增援账本没有对应的运行单位。");
			Assert(reinforcementPurchase.Kind == BudgetLedgerEntryKind.Purchase
				&& authoredRuntime.ExportState().BudgetMatch?.ReinforcementEventResolutions.Single().Status
					== BudgetScenarioEventResolutionStatus.Completed
				&& authoredRuntime.ExportState().BudgetMatch?.DestroyedUnitIds.Contains(triggerAssetId) == true
				&& reinforcementPurchase.AmountUsd > 0
				&& reinforcedAircraft.Definition.Id == authoredEvent.AircraftDefinitionId
				&& reinforcedAircraft.Faction == Faction.Attacker && reinforcedAircraft.AutoControl
				&& reinforcedAircraft.AircraftPhysics.GroundState == AircraftGroundState.TakeoffRoll
				&& reinforcedAircraft.AircraftPhysics.GroundAirportId == grantedAirportId
				&& authoredRuntime.TryGetBudgetBalance(Faction.Attacker, out long afterPurchaseBalance, out reason)
				&& afterPurchaseBalance == startingBalance - reinforcementPurchase.AmountUsd,
				$"A formal package event must create a paid AI aircraft in the authorized airport takeoff flow: {reason}");
			SavedGameState stateBeforeRuntimeSave = authoredRuntime.ExportState();
			SavedGameState runtimeSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
				System.Text.Json.JsonSerializer.Serialize(stateBeforeRuntimeSave))
				?? throw new InvalidOperationException("正式关包增援运行状态无法序列化。");
			var resumedRuntime = new SimulationWorld(20261029, catalog);
			Assert(resumedRuntime.ImportState(runtimeSave, out reason)
				&& resumedRuntime.ActiveBudgetRules?.ScenarioPackageContentSha256 == publishedIdentity.ContentSha256
				&& resumedRuntime.ActiveBudgetRules?.RecommendedDifficulty == BudgetScenarioDifficulty.Advanced
				&& runtimeSave.BudgetMatch?.ReinforcementEventResolutions.Single().Status
					== BudgetScenarioEventResolutionStatus.Completed,
				"The formal package identity and completed event must both survive runtime save/load: " + reason);
			SavedGameState resumedState = resumedRuntime.ExportState();
			Assert(allInitialAiTasks.All(task =>
			{
				SavedUnitState expected = stateBeforeRuntimeSave.Units.Single(unit => unit.Id == taskUnitIds[task.Id]);
				SavedUnitState actual = resumedState.Units.Single(unit => unit.Id == taskUnitIds[task.Id]);
				return actual.IsAlive && actual.X == expected.X && actual.Y == expected.Y
					&& actual.MissionTask is SavedUnitMissionTaskState restoredTask
					&& expected.MissionTask is SavedUnitMissionTaskState expectedTask
					&& restoredTask.TaskId == expectedTask.TaskId && restoredTask.Kind == expectedTask.Kind
					&& restoredTask.Status == expectedTask.Status
					&& restoredTask.PatrolLegIndex == expectedTask.PatrolLegIndex
					&& restoredTask.ActiveWaypointIndex == expectedTask.ActiveWaypointIndex;
			}), "Running AI task positions, patrol phase, route index, and stable task identities must round-trip through the real budget runtime save.");
			int savedRuntimeUnitCount = resumedRuntime.Units.Count;
			resumedRuntime.Update(0.2);
			SavedGameState resumedAfterContinuation = resumedRuntime.ExportState();
			Assert(resumedRuntime.GetBudgetLedgerSnapshot().Count(entry => entry.RequestId == purchaseRequestId) == 1
				&& resumedRuntime.Units.Count == savedRuntimeUnitCount
				&& allInitialAiTasks.All(task => resumedAfterContinuation.Units
					.Single(unit => unit.Id == taskUnitIds[task.Id]).MissionTask?.TaskId == task.Id),
				"Resuming a package-authored match must continue its live AI tasks without duplicating event purchases or units.");

			Assert(BudgetScenarioAuthoringSession.TryOpen(root, publishedIdentity.Id, publishedIdentity.Version,
				catalog, null, out BudgetScenarioAuthoringSession? reopened, out reason) && reopened is not null,
				"An immutable authored version must reopen into an isolated editable draft: " + reason);
			BudgetScenarioInitialAiTask[] invalidTasks = [CopyTask(authoredTask, assetRequestId: "starter-headquarters")];
			Assert(!reopened!.TryReplaceInitialAiTasks(invalidTasks, out _)
				&& reopened.GetInitialAiTasks().Single(task => task.Id == authoredTask.Id).UnitAssetRequestId == authoredTask.UnitAssetRequestId,
				"A rejected player/static-asset task must not corrupt the open draft.");
			Assert(!reopened.TryReplaceReinforcementEvents(
				[CopyReinforcement(authoredEvent, airportRequestId: "starter-headquarters")], out _)
				&& reopened.GetReinforcementEvents().Single(item => item.Id == authoredEvent.Id).EntryAirportAssetRequestId
					== authoredEvent.EntryAirportAssetRequestId,
				"A rejected event with a non-friendly/non-airport entry must leave the authored event draft unchanged.");
			Assert(!reopened.TryReplaceInitialAiTasks(
				[CopyTask(authoredTask, waypointXKm: 300.001)], out _)
				&& reopened.GetInitialAiTasks().Single(task => task.Id == authoredTask.Id).WaypointXKm == authoredTask.WaypointXKm,
				"A waypoint outside the actual map bounds must be rejected without changing the task draft.");
			Assert(!reopened.TryReplaceInitialAiTasks(
				[CopyTask(authoredTask, secondaryWaypointXKm: authoredTask.WaypointXKm,
					secondaryWaypointYKm: authoredTask.WaypointYKm)], out _)
				&& reopened.GetInitialAiTasks().Single(task => task.Id == authoredTask.Id).SecondaryWaypointXKm == authoredTask.SecondaryWaypointXKm,
				"A patrol whose endpoints coincide must be rejected without changing the task draft.");
			Assert(!reopened.TryReplaceInitialAiTasks(
				[CopyTask(authoredTask, secondaryWaypointXKm: 300.001)], out _)
				&& reopened.GetInitialAiTasks().Single(task => task.Id == authoredTask.Id).SecondaryWaypointXKm == authoredTask.SecondaryWaypointXKm,
				"A patrol endpoint outside the map must be rejected without changing the task draft.");
			Assert(!reopened.TryReplaceReinforcementEvents(
				reopened.GetReinforcementEvents().Select(item => item.Id == authoredWaypointEvent.Id
					? CopyReinforcement(item,
						missionTaskSecondaryWaypointXKm: item.MissionTaskWaypointXKm,
						missionTaskSecondaryWaypointYKm: item.MissionTaskWaypointYKm)
					: item), out _)
				&& reopened.GetReinforcementEvents().Single(item => item.Id == authoredWaypointEvent.Id)
					.MissionTaskSecondaryWaypointXKm == authoredWaypointEvent.MissionTaskSecondaryWaypointXKm,
				"A patrol event with coincident endpoints must be rejected without changing its event draft.");
			Assert(!reopened.TryReplaceReinforcementEvents(
				reopened.GetReinforcementEvents().Select(item => item.Id == authoredWaypointEvent.Id
					? CopyReinforcement(item, missionTaskSecondaryWaypointXKm: 300.001)
					: item), out _)
				&& reopened.GetReinforcementEvents().Single(item => item.Id == authoredWaypointEvent.Id)
					.MissionTaskSecondaryWaypointXKm == authoredWaypointEvent.MissionTaskSecondaryWaypointXKm,
				"An event patrol endpoint outside the map must be rejected without changing the event draft.");
			Assert(!reopened.TryReplaceReinforcementEvents(
				reopened.GetReinforcementEvents().Select(item => item.Id == authoredAreaPatrolEvent.Id
					? CopyReinforcement(item, missionTaskPatrolRadiusKm: 0.5)
					: item), out _)
				&& reopened.GetReinforcementEvents().Single(item => item.Id == authoredAreaPatrolEvent.Id)
					.MissionTaskPatrolRadiusKm == authoredAreaPatrolEvent.MissionTaskPatrolRadiusKm,
				"An area-patrol event with a sub-minimum radius must be rejected without changing its accepted draft.");
			Assert(!reopened.TryReplaceReinforcementEvents(
				reopened.GetReinforcementEvents().Select(item => item.Id == authoredAreaPatrolEvent.Id
					? CopyReinforcement(item, missionTaskWaypointXKm: 2.0)
					: item), out _)
				&& reopened.GetReinforcementEvents().Single(item => item.Id == authoredAreaPatrolEvent.Id)
					.MissionTaskWaypointXKm == authoredAreaPatrolEvent.MissionTaskWaypointXKm,
				"An area patrol whose radius crosses the map boundary must be rejected without changing its accepted draft.");
			Assert(reopened.TryReplaceInitialAiTasks(
				reopened.GetInitialAiTasks().Select(task => task.Id == authoredTask.Id
					? CopyTask(authoredTask, waypointXKm: 212.125) : task), out reason),
				"A valid edit to a reopened version must remain publishable: " + reason);
			Assert(reopened.TryReplaceReinforcementEvents(
				reopened.GetReinforcementEvents().Select(item => item.Id == authoredEvent.Id
					? CopyReinforcement(authoredEvent, maximumOccurrences: 4, repeatIntervalSeconds: 90.0)
					: item), out reason),
				"A valid event edit to a reopened package version must remain publishable: " + reason);
			BudgetScenarioObjectiveSet[] objectivesWithEventTarget = reopened.GetMissionObjectiveSets()
				.Select(CopyObjectiveSet).ToArray();
			objectivesWithEventTarget.Single(set => set.VictoryFaction == Faction.Attacker).Conditions.Add(
				new BudgetScenarioObjective
				{
					Id = "r749.attacker.event-completion",
					Kind = BudgetScenarioObjectiveKind.EventTriggered
				});
			Assert(reopened.TryReplaceMissionObjectiveSets(objectivesWithEventTarget, out reason)
				&& reopened.GetEventCompletionObjectives().Any(option => option.ObjectiveId == "r749.attacker.event-completion"
					&& option.VictoryFaction == Faction.Attacker),
				"The independent authoring session must expose only event-triggered objectives on the non-player side: " + reason);
			BudgetScenarioValidationReport incompleteReport = reopened.GetValidationReport();
			Assert(incompleteReport.CanSaveDraft && !incompleteReport.CanPublish
				&& incompleteReport.Issues.Count(issue => issue.Severity == BudgetScenarioValidationSeverity.Warning) == 1
				&& incompleteReport.Issues.Any(issue => issue.Code == "objective.event-action.missing"
					&& issue.TargetKind == BudgetScenarioValidationTargetKind.MissionObjective
					&& issue.TargetId == "r749.attacker.event-completion"
					&& issue.FieldPath == "rules.missionObjectiveSets.conditions.eventAction"),
				"Core must allow saving a valid incomplete event-objective draft while reporting the stable objective/field that still blocks publication.");
			string incompleteRecoveryRoot = Path.Combine(root, "r855-incomplete-objective-recovery");
			var incompleteRecoveryStore = new BudgetScenarioDraftRecoveryStore(incompleteRecoveryRoot);
			using (var incompleteForm = new BudgetScenarioAuthoringForm(catalog, incompleteRecoveryStore))
			{
				Assert(incompleteForm.BindDraftForSelfTest(reopened, out reason)
					&& incompleteForm.ValidationReportForSelfTest?.CanSaveDraft == true
					&& incompleteForm.ValidationReportForSelfTest?.CanPublish == false
					&& !incompleteForm.TestRunEnabledForSelfTest
					&& incompleteForm.RecoverySaveEnabledForSelfTest,
					"The issue panel must present Core's draft-safe warning without disabling recovery save: " + reason);
				Assert(incompleteForm.LocateValidationIssueForSelfTest("objective.event-action.missing",
					"r749.attacker.event-completion")
					&& incompleteForm.SelectedScenarioDataTabForSelfTest == 3
					&& incompleteForm.SelectedObjectiveForSelfTest == "r749.attacker.event-completion",
					"Double-click navigation must locate the stable objective in the existing objective editor.");
				Assert(incompleteForm.SaveRecoveryDraftForSelfTest(),
					"The existing recovery store must persist an allowed incomplete-but-Core-valid draft.");
			}
		Assert(incompleteRecoveryStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> incompleteDrafts,
			out IReadOnlyList<string> incompleteWarnings) && incompleteWarnings.Count == 0
			&& incompleteDrafts.Count == 1
			&& incompleteRecoveryStore.TryLoad(incompleteDrafts[0].DraftId, root, catalog, null,
				out BudgetScenarioAuthoringSession? restoredIncompleteDraft, out reason)
			&& restoredIncompleteDraft is not null && restoredIncompleteDraft.GetValidationReport().CanSaveDraft
			&& !restoredIncompleteDraft.GetValidationReport().CanPublish,
			"An incomplete event-objective draft must survive the existing atomic recovery path without becoming a publishable package: " + reason);
		Assert(!reopened.TryPublishNewVersion("1.0.1", out _, out reason)
			&& File.ReadAllBytes(firstPackagePath).SequenceEqual(sourceVersionBytes),
			"Core publication must reject the incomplete event-objective draft before writing, preserving the prior immutable package bytes: " + reason);
			BudgetScenarioReinforcementEvent authoredObjectiveEvent = new()
			{
				Id = "r749.complete-attacker-objective",
				ActionKind = BudgetScenarioEventActionKind.CompleteMissionObjective,
				TriggerAtSimulationSeconds = 120.0,
				Faction = Faction.Attacker,
				TargetObjectiveId = "r749.attacker.event-completion"
			};
			Assert(reopened.TryReplaceReinforcementEvents(
				reopened.GetReinforcementEvents().Append(authoredObjectiveEvent), out reason),
				"The authoring session must Core-validate and retain a stable objective-completion action: " + reason);
			BudgetScenarioReinforcementEvent authoredTaskCompletionEvent = new()
			{
				Id = "r755.complete-after-route",
				ActionKind = BudgetScenarioEventActionKind.AircraftReinforcement,
				TriggerKind = BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted,
				TriggerAssetRequestId = authoredRouteTask.UnitAssetRequestId,
				TriggerMissionTaskId = authoredRouteTask.Id,
				Faction = Faction.Attacker,
				EntryAirportAssetRequestId = "starter-attacker-airport",
				AircraftDefinitionId = "f16c"
			};
			Assert(reopened.TryReplaceReinforcementEvents(
				reopened.GetReinforcementEvents().Append(authoredTaskCompletionEvent), out reason)
				&& reopened.GetTaskCompletionEventTriggers().Any(option => option.TaskId == authoredTaskCompletionEvent.TriggerMissionTaskId
					&& option.AssetRequestId == authoredTaskCompletionEvent.TriggerAssetRequestId),
				"The authoring session must list, retain, and Core-validate a stable AI task completion trigger: " + reason);
			BudgetScenarioReinforcementEvent authoredEventCompletionEvent = new()
			{
				Id = "r756.follow-task-completion-event",
				ActionKind = BudgetScenarioEventActionKind.AssignAiMoveToWaypoint,
				TriggerKind = BudgetScenarioReinforcementTriggerKind.EventCompleted,
				TriggerEventId = authoredTaskCompletionEvent.Id,
				Faction = Faction.Attacker,
				TargetAssetRequestId = authoredRouteTask.UnitAssetRequestId,
				MissionTaskId = "r756.after-event-task",
				MissionTaskKind = UnitMissionTaskKind.MoveToWaypoint,
				MissionTaskWaypointXKm = 278.0,
				MissionTaskWaypointYKm = 124.0
			};
		Assert(reopened.TryReplaceReinforcementEvents(
				reopened.GetReinforcementEvents().Append(authoredEventCompletionEvent), out reason)
			&& reopened.GetEventCompletionTriggerOptions().Any(option => option.EventId == authoredTaskCompletionEvent.Id
				&& option.Faction == authoredEventCompletionEvent.Faction),
			"The authoring session must expose and retain a stable same-faction event-completion dependency: " + reason);
		string acceptedEventDraft = System.Text.Json.JsonSerializer.Serialize(reopened.GetReinforcementEvents());
		BudgetScenarioReinforcementEvent directCycleA = new()
		{
			Id = "r856.event-cycle-a",
			TriggerKind = BudgetScenarioReinforcementTriggerKind.EventCompleted,
			TriggerEventId = "r856.event-cycle-b",
			Faction = Faction.Attacker,
			Actions = [new BudgetScenarioEventAction
			{
				Kind = BudgetScenarioEventActionKind.CompleteMissionObjective,
				TargetObjectiveId = authoredObjectiveEvent.TargetObjectiveId
			}]
		};
		BudgetScenarioReinforcementEvent directCycleB = new()
		{
			Id = "r856.event-cycle-b",
			TriggerKind = BudgetScenarioReinforcementTriggerKind.EventCompleted,
			TriggerEventId = directCycleA.Id,
			Faction = Faction.Attacker,
			Actions = [new BudgetScenarioEventAction
			{
				Kind = BudgetScenarioEventActionKind.CompleteMissionObjective,
				TargetObjectiveId = authoredObjectiveEvent.TargetObjectiveId
			}]
		};
		Assert(!reopened.TryReplaceReinforcementEvents(reopened.GetReinforcementEvents()
				.Append(directCycleA).Append(directCycleB), out reason)
			&& System.Text.Json.JsonSerializer.Serialize(reopened.GetReinforcementEvents()) == acceptedEventDraft,
			"A direct event-completion cycle must fail Core validation without mutating the accepted event draft: " + reason);
		BudgetScenarioReinforcementEvent mixedCycleA = new()
		{
			Id = "r856.mixed-cycle-a",
			TriggerKind = BudgetScenarioReinforcementTriggerKind.EventCompleted,
			TriggerEventId = "r856.mixed-cycle-b",
			Faction = Faction.Attacker,
			Actions = [new BudgetScenarioEventAction
			{
				Kind = BudgetScenarioEventActionKind.AssignAiMoveToWaypoint,
				TargetAssetRequestId = authoredRouteTask.UnitAssetRequestId,
				MissionTaskId = "r856.event-created-task",
				MissionTaskKind = UnitMissionTaskKind.MoveToWaypoint,
				MissionTaskWaypointXKm = authoredRouteTask.WaypointXKm,
				MissionTaskWaypointYKm = authoredRouteTask.WaypointYKm
			}]
		};
		BudgetScenarioReinforcementEvent mixedCycleB = new()
		{
			Id = "r856.mixed-cycle-b",
			TriggerKind = BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted,
			TriggerAssetRequestId = authoredRouteTask.UnitAssetRequestId,
			TriggerMissionTaskId = "r856.event-created-task",
			Faction = Faction.Attacker,
			Actions = [new BudgetScenarioEventAction
			{
				Kind = BudgetScenarioEventActionKind.CompleteMissionObjective,
				TargetObjectiveId = authoredObjectiveEvent.TargetObjectiveId
			}]
		};
		Assert(!reopened.TryReplaceReinforcementEvents(reopened.GetReinforcementEvents()
				.Append(mixedCycleA).Append(mixedCycleB), out reason)
			&& System.Text.Json.JsonSerializer.Serialize(reopened.GetReinforcementEvents()) == acceptedEventDraft,
			"A cycle crossing an event-created AI task and a task-completion trigger must fail Core validation without mutating the accepted event draft: " + reason);
		Console.WriteLine("BUDGET-SCENARIO-EVENT-DEPENDENCIES direct-cycle=REJECT mixed-task-event-cycle=REJECT accepted-draft=UNCHANGED");
			Assert(!reopened.TryReplaceReinforcementEvents(reopened.GetReinforcementEvents().Select(item =>
				item.Id == authoredObjectiveEvent.Id
					? CopyReinforcement(item, targetObjectiveId: "r749.missing-objective") : item), out _)
				&& reopened.GetReinforcementEvents().Single(item => item.Id == authoredObjectiveEvent.Id)
					.TargetObjectiveId == authoredObjectiveEvent.TargetObjectiveId,
				"An invalid event-objective reference must be rejected without mutating the accepted authoring draft.");
			using (var objectiveEventForm = new BudgetScenarioAuthoringForm(catalog))
				Assert(objectiveEventForm.BindDraftForSelfTest(reopened, out reason),
					"The headless authoring form must bind the selected event objective and its target parameters: " + reason);
			Assert(!reopened.TryPublishNewVersion("1.0.0", out _, out _),
				"An existing immutable package version must never be overwritten or republished.");
			Assert(reopened.TryPublishNewVersion("1.0.1", out BudgetScenarioPackageIdentity? secondIdentity, out reason)
				&& secondIdentity is not null && secondIdentity.ContentSha256 != publishedIdentity.ContentSha256,
				"Editing an existing package must create a new version and content identity: " + reason);
			Assert(File.ReadAllBytes(firstPackagePath).SequenceEqual(sourceVersionBytes),
				"Publishing an edited version must preserve the exact original package bytes.");
			Assert(BudgetScenarioLibrary.TryOpen(root, catalog, null, out BudgetScenarioLibrary? finalLibrary, out reason)
				&& finalLibrary is not null && finalLibrary.Entries.Count == 2
				&& finalLibrary.TryResolve(secondIdentity!, out BudgetScenarioPackageEntry? secondEntry)
				&& secondEntry?.CreateTemplateCopy().InitialAiTasks.Single(task => task.Id == authoredTask.Id).WaypointXKm == 212.125
				&& secondEntry.CreateTemplateCopy().InitialAiTasks.Single(task => task.Id == authoredTask.Id).Kind == UnitMissionTaskKind.PatrolBetweenWaypoints
				&& secondEntry.CreateTemplateCopy().InitialAiTasks.Single(task => task.Id == authoredTask.Id).SecondaryWaypointXKm == authoredTask.SecondaryWaypointXKm
				&& secondEntry.CreateTemplateCopy().InitialAiTasks.Single(task => task.Id == authoredTask.Id).SecondaryWaypointYKm == authoredTask.SecondaryWaypointYKm
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEvent.Id).MaximumOccurrences == 4
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEvent.Id).RepeatIntervalSeconds == 90.0
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEvent.Id).TriggerAssetRequestId == authoredEvent.TriggerAssetRequestId
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEvent.Id).CancelIfAssetDestroyedRequestId == authoredEvent.CancelIfAssetDestroyedRequestId
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredWaypointEvent.Id).MissionTaskId
					== authoredWaypointEvent.MissionTaskId
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredAreaPatrolEvent.Id)
					.MissionTaskKind == UnitMissionTaskKind.PatrolWithinArea
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredAreaPatrolEvent.Id)
					.MissionTaskPatrolRadiusKm == authoredAreaPatrolEvent.MissionTaskPatrolRadiusKm
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredRouteEvent.Id)
					.MissionTaskRouteWaypoints?.SequenceEqual(authoredRouteEvent.MissionTaskRouteWaypoints!) == true
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredObjectiveEvent.Id)
					.TargetObjectiveId == authoredObjectiveEvent.TargetObjectiveId
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredTaskCompletionEvent.Id)
					.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredTaskCompletionEvent.Id)
					.TriggerMissionTaskId == authoredTaskCompletionEvent.TriggerMissionTaskId
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredTaskCompletionEvent.Id)
					.TriggerAssetRequestId == authoredTaskCompletionEvent.TriggerAssetRequestId
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEventCompletionEvent.Id)
					.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
				&& secondEntry.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEventCompletionEvent.Id)
					.TriggerEventId == authoredEventCompletionEvent.TriggerEventId
				&& secondEntry.CreateTemplateCopy().Rules.MissionObjectiveSets.SelectMany(set => set.Conditions)
					.Any(objective => objective.Id == "r749.attacker.event-completion"
						&& objective.Kind == BudgetScenarioObjectiveKind.EventTriggered)
				&& finalLibrary.TryResolve(publishedIdentity, out BudgetScenarioPackageEntry? preservedFirstEntry)
				&& preservedFirstEntry?.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEvent.Id).MaximumOccurrences
					== authoredEvent.MaximumOccurrences,
				"The game-facing library must load both immutable task/event versions without changing the original package: " + reason);

			RunAuthoredRoleLifecycleTests(catalog, root);
			RunInitialAssetGroupPlacementTests(catalog, root);
			RunScenarioMapReferenceTests(catalog, root);
			RunScenarioCleanContentRootPackageClosureTests(root);
			RunScenarioBudgetIncomeTests(catalog, root);
			RunScenarioMissionTaskIncomeTests(catalog, root);
			RunScenarioMissionTaskReinforcementTests(catalog, root);
			RunScenarioEventCompletedReinforcementTests(catalog, root);
			RunScenarioDestroyedAssetIncomeTests(catalog, root);
			RunScenarioDestroyedAssetAiTaskAssignmentTests(catalog, root);
			RunScenarioDestroyedAssetObjectiveCompletionTests(catalog, root);
			RunScenarioEventCompletedObjectiveCompletionTests(catalog, root);
			RunScenarioPurchaseRefundTests(catalog, root);
			RunScenarioUndoHistoryCapacityTests(catalog, root);
			RunScenarioDraftRecoveryTests(catalog, root);
			RunProcessLevelCrashRecoveryTest(catalog, root);
			RunStructuredValidationBoundaryTests(catalog);
			RunTechnologyTreeAuthoringRoundTripTests(Path.Combine(root, "r1053-tech-tree-authoring"), catalog);

			Console.WriteLine("BUDGET-SCENARIO-AUTHORING: Core starter copy, stable initial assets/custom loadout, both-side/event-triggered objectives, budget/refund-rule editing, Core structured validation with stable object/field/map references, draft-save versus publication gates, hidden issue-panel navigation, bounded author-document Undo/Redo with stable AI task IDs and stale-redo invalidation, atomic bounded draft recovery with Core/source-identity/history/capacity/corruption/process-crash checks, all four initial AI task kinds executed by the formal battle movement chain, live task save/load continuation, waypoint/patrol/ordered-route event actions, task/event-completion triggers and package round-trip, schema-8/9 legacy trigger rejection, paid runtime reinforcement, event save/load idempotency, bounded recurring income authoring/runtime/ledger/save-load/legacy-version rejection/balance-cap handling, event-completion-triggered income authoring/publish/runtime/fixed-step/save-restore idempotency, mission-task-completion-triggered income authoring/publish/runtime/pending-save/restore idempotency, mission-task-completion-triggered paid aircraft reinforcement authoring/publish/runtime/pending-save/restore purchase idempotency, event-completion-triggered paid aircraft reinforcement authoring/publish/runtime/source-order/pending-save/restore purchase idempotency, destroyed-initial-asset-triggered income authoring/publish/runtime/actual-interception/save-restore idempotency, configurable purchase-refund authoring/immutable package/production cancellation/partial refund/save-load/disabled cancellation, immutable versions, rejected-edit rollback, old-byte preservation, authored attack/defense victory-loss-retry lifecycle, R846 full-composition group placement/cost/power/logistics/relationship isolation/package round-trip, R850 exact user-map selection/package/factory DEM integration, and R873 clean-root multi-map/mod/scenario package closure and overwrite isolation=PASS");
			return 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("BUDGET-SCENARIO-AUTHORING SELF-TEST FAILED: " + exception);
			return 1;
		}
		finally
		{
			if (Directory.Exists(root))
				Directory.Delete(root, recursive: true);
		}
	}

	private static void RunTechnologyTreeAuthoringRoundTripTests(string root, SimulationContentCatalog catalog)
	{
		const string sourceId = "technology-tree-1980-russia-ukraine";
		const string sourceVersion = "1.4.5";
		const string authoredId = "scenario.r1053-tech-tree-authoring";
		string sourcePackage = FindTechnologyScenarioPackage();
		string scenarioRoot = Path.Combine(root, "scenarios");
		Directory.CreateDirectory(scenarioRoot);
		File.Copy(sourcePackage, Path.Combine(scenarioRoot, Path.GetFileName(sourcePackage)));
		Assert(BudgetScenarioAuthoringSession.TryOpen(scenarioRoot, sourceId, sourceVersion,
			catalog, null, out BudgetScenarioAuthoringSession? openedSource, out string reason)
			&& openedSource is not null,
			"TR-M07 must open the same valid versioned technology scenario used by the game library: " + reason);
		BudgetScenarioAuthoringSession source = openedSource!;
		BudgetTechnologyTreeRules originalRules = source.GetTechnologyTreeRulesSnapshot()
			?? throw new InvalidOperationException("The selected official technology scenario lost its Core tree.");
		Assert(originalRules.Nodes.Count > 0
			&& originalRules.Factions.Select(faction => faction.Faction).Distinct().Count() == Enum.GetValues<Faction>().Length,
			"The official technology package must supply a complete node graph and independent starting rules for both factions.");
		Assert(source.TryCreateSaveAsCopy(authoredId, "R1053 科技树作者往返测试",
			out BudgetScenarioAuthoringSession? createdCopy, out reason) && createdCopy is not null,
			"A technology scenario must be editable as an isolated new package rather than overwriting its source version: " + reason);
		BudgetScenarioAuthoringSession copy = createdCopy!;
		BudgetTechnologyNode researchNode = originalRules.Nodes.First(node => node.ResearchCostUsd <
			BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd - 100_000);
		long originalResearchCost = researchNode.ResearchCostUsd;
		long authoredResearchCost = checked(originalResearchCost + 12_345);
		using (var authorForm = new BudgetScenarioAuthoringForm(catalog,
			new BudgetScenarioDraftRecoveryStore(Path.Combine(root, "recovery"))))
			Assert(authorForm.BindDraftForSelfTest(copy, out reason),
				"The official authoring form must expose the technology-tree editor in the bound scenario workspace: " + reason);

		using (var technologyDialog = new BudgetTechnologyTreeAuthoringDialog(copy))
		{
			Assert(technologyDialog.IsEnabledForSelfTest
				&& technologyDialog.NodeCountForSelfTest == originalRules.Nodes.Count,
				"Opening the editor must project the package's actual nodes rather than a parallel/default tree.");
			Assert(technologyDialog.TrySetResearchCostAndApplyForSelfTest(researchNode.Id, authoredResearchCost, out reason),
				"A stable-node cost edit must commit through the dialog and Core scenario validation: " + reason);
			Assert(copy.GetTechnologyTreeRulesSnapshot()!.Nodes.Single(node => node.Id == researchNode.Id).ResearchCostUsd == authoredResearchCost,
				"The author dialog must persist the changed research cost in the session-owned tree.");
			Assert(copy.CanUndo && copy.TryUndo(out reason)
				&& copy.GetTechnologyTreeRulesSnapshot()!.Nodes.Single(node => node.Id == researchNode.Id).ResearchCostUsd == originalResearchCost
				&& copy.CanRedo && copy.TryRedo(out reason)
				&& copy.GetTechnologyTreeRulesSnapshot()!.Nodes.Single(node => node.Id == researchNode.Id).ResearchCostUsd == authoredResearchCost,
				"Technology rules must participate in the same atomic document undo/redo history: " + reason);

			double originalProductionSeconds = originalRules.AircraftProductionSeconds;
			int originalParkingCapacity = originalRules.AirportParkingCapacity;
			const double authoredProductionSeconds = 12.5;
			const int authoredParkingCapacity = 6;
			Assert(technologyDialog.TrySetAirportProductionParametersAndApplyForSelfTest(
				authoredProductionSeconds, authoredParkingCapacity, out reason),
				"Airport production seconds and parking capacity edits must commit through Core validation: " + reason);
			Assert(copy.GetTechnologyTreeRulesSnapshot()!.AircraftProductionSeconds == authoredProductionSeconds
				&& copy.GetTechnologyTreeRulesSnapshot()!.AirportParkingCapacity == authoredParkingCapacity,
				"The author dialog must persist authored aircraft production seconds and parking capacity in the session-owned tree.");
			Assert(copy.CanUndo && copy.TryUndo(out reason)
				&& copy.GetTechnologyTreeRulesSnapshot()!.AircraftProductionSeconds == originalProductionSeconds
				&& copy.GetTechnologyTreeRulesSnapshot()!.AirportParkingCapacity == originalParkingCapacity
				&& copy.CanRedo && copy.TryRedo(out reason)
				&& copy.GetTechnologyTreeRulesSnapshot()!.AircraftProductionSeconds == authoredProductionSeconds
				&& copy.GetTechnologyTreeRulesSnapshot()!.AirportParkingCapacity == authoredParkingCapacity,
				"Airport production rules must participate in the same atomic document undo/redo history: " + reason);

			List<string> originalDefenderUnlocked = originalRules.Factions
				.Single(f => f.Faction == Faction.Defender).InitiallyUnlockedUnitDefinitionIds.ToList();
			List<string> authoredDefenderUnlocked = originalDefenderUnlocked.Concat(new[] { "mig21bis" }).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
			Assert(technologyDialog.TrySetFactionInitiallyUnlockedUnitsAndApplyForSelfTest(
				Faction.Defender, authoredDefenderUnlocked, out reason),
				"Faction initially unlocked units must commit through Core validation: " + reason);
			Assert(copy.GetTechnologyTreeRulesSnapshot()!.Factions.Single(f => f.Faction == Faction.Defender)
				.InitiallyUnlockedUnitDefinitionIds.Contains("mig21bis"),
				"The author dialog must persist Defender initially unlocked units in the session-owned tree.");
			Assert(copy.CanUndo && copy.TryUndo(out reason)
				&& !copy.GetTechnologyTreeRulesSnapshot()!.Factions.Single(f => f.Faction == Faction.Defender)
					.InitiallyUnlockedUnitDefinitionIds.Contains("mig21bis")
				&& copy.CanRedo && copy.TryRedo(out reason)
				&& copy.GetTechnologyTreeRulesSnapshot()!.Factions.Single(f => f.Faction == Faction.Defender)
					.InitiallyUnlockedUnitDefinitionIds.Contains("mig21bis"),
				"Faction unlocked units must participate in the atomic document undo/redo history: " + reason);
		}
		List<BudgetScenarioObjectiveSet> authoredObjectives = copy.GetMissionObjectiveSets().ToList();
		BudgetScenarioObjective retargetedObjective = authoredObjectives
			.Single(set => set.VictoryFaction == Faction.Defender).Conditions
			.Single(objective => objective.Id == "defender.destroy-attacker-osa");
		retargetedObjective.AssetRequestId = "attacker-buk";
		Assert(copy.TryReplaceMissionObjectiveSets(authoredObjectives, out reason),
			"The same technology scenario must allow stable-reference target editing through Core validation: " + reason);
		List<BudgetScenarioInitialAsset> authoredAssets = copy.GetInitialAssets().ToList();
		BudgetScenarioInitialAsset garrison = authoredAssets.Single(asset => asset.RequestId == "defender-gepard");
		double authoredGarrisonXKm = garrison.XKm + 2.5;
		garrison.XKm = authoredGarrisonXKm;
		Assert(copy.TryReplaceInitialAssets(authoredAssets, out reason),
			"The same technology scenario must allow a garrison deployment edit through Core map/terrain validation: " + reason);

		Assert(copy.TryPublishNewVersion("1.0.1", out BudgetScenarioPackageIdentity? publishedIdentity, out reason)
			&& publishedIdentity is not null,
			"The edited full technology scenario must publish as a new immutable package version: " + reason);
		BudgetScenarioPackageEntry? publishedEntry = null;
		bool publishedLibraryOpened = BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? publishedLibrary, out reason);
		bool publishedEntryResolved = publishedLibraryOpened && publishedLibrary is not null
			&& publishedLibrary.TryResolve(publishedIdentity!, out publishedEntry);
		Assert(publishedEntryResolved && publishedEntry is not null && publishedEntry.HasTechnologyTree,
			"The versioned package written by the editor must reopen through the same official scenario-library loader: " + reason);
		ExportTechnologyTreePackageFixtureIfRequested(scenarioRoot, publishedIdentity!);
		BudgetScenarioTemplate imported = (publishedEntry
			?? throw new InvalidOperationException("The published Core library did not yield an entry."))
			.CreateTemplateCopy();
		long publishedCost = imported.Rules.TechnologyTree!.Nodes.Single(node => node.Id == researchNode.Id).ResearchCostUsd;
		BudgetScenarioObjective importedObjective = imported.Rules.MissionObjectiveSets
			.Single(set => set.VictoryFaction == Faction.Defender).Conditions
			.Single(objective => objective.Id == retargetedObjective.Id);
		BudgetScenarioInitialAsset importedGarrison = imported.InitialAssets.Single(asset => asset.RequestId == garrison.RequestId);
		Assert(publishedCost == authoredResearchCost
			&& imported.Rules.TechnologyTree!.AircraftProductionSeconds == 12.5
			&& imported.Rules.TechnologyTree.AirportParkingCapacity == 6
			&& imported.Rules.TechnologyTree.Factions.Single(f => f.Faction == Faction.Defender).InitiallyUnlockedUnitDefinitionIds.Contains("mig21bis")
			&& importedObjective.AssetRequestId == "attacker-buk"
			&& importedGarrison.XKm == authoredGarrisonXKm,
			"The published manifest/package round trip must preserve the exact authored technology values.");
		Assert(BudgetScenarioAuthoringSession.TryOpen(scenarioRoot, publishedIdentity!.Id, publishedIdentity.Version,
			catalog, null, out BudgetScenarioAuthoringSession? reopened, out reason) && reopened is not null
			&& reopened.TryCreateIsolatedTestWorld(out SimulationWorld? world, out reason) && world is not null
			&& world.HasTechnologyTreeMatch
			&& world.ActiveBudgetRules?.TechnologyTree?.Nodes.Single(node => node.Id == researchNode.Id).ResearchCostUsd == publishedCost
			&& world.ActiveBudgetRules?.TechnologyTree?.AircraftProductionSeconds == 12.5
			&& world.ActiveBudgetRules?.TechnologyTree?.AirportParkingCapacity == 6
			&& world.ActiveBudgetRules!.TechnologyTree!.Factions.Single(f => f.Faction == Faction.Defender).InitiallyUnlockedUnitDefinitionIds.Contains("mig21bis")
			&& world.ActiveBudgetRules.MissionObjectiveSets.Single(set => set.VictoryFaction == Faction.Defender)
				.Conditions.Single(objective => objective.Id == retargetedObjective.Id).AssetRequestId == "attacker-buk"
			&& world.Units.Single(unit => unit.Faction == Faction.Defender && unit.Definition.Id == "gepard").X == authoredGarrisonXKm,
			"The exact imported package must construct a fresh Core technology battle with the authored rules active: " + reason);
		Console.WriteLine($"TECH-TREE-AUTHORING-ROUNDTRIP source={sourceId}@{sourceVersion} published={publishedIdentity!.Id}@{publishedIdentity.Version} nodes={imported.Rules.TechnologyTree!.Nodes.Count} researchCost={publishedCost} objectiveTarget={importedObjective.AssetRequestId} garrisonXKm={importedGarrison.XKm:0.###} CORE_RUNTIME=PASS");
	}

	private static void ExportTechnologyTreePackageFixtureIfRequested(string scenarioRoot,
		BudgetScenarioPackageIdentity identity)
	{
		string? requestedOutputPath = Environment.GetEnvironmentVariable("SAS_R1053_TECH_TREE_FIXTURE_OUTPUT");
		if (string.IsNullOrWhiteSpace(requestedOutputPath))
			return;

		string sourcePath = ScenarioPackagePath(scenarioRoot, identity.Id, identity.Version);
		string destinationPath = Path.GetFullPath(requestedOutputPath);
		if (!string.Equals(Path.GetExtension(destinationPath), BudgetScenarioLibrary.PackageExtension,
			StringComparison.OrdinalIgnoreCase))
			throw new InvalidDataException("The requested R1053 Unity handoff fixture must use the .sasmission extension.");
		if (!File.Exists(sourcePath) || (File.GetAttributes(sourcePath) & FileAttributes.ReparsePoint) != 0)
			throw new InvalidDataException("The freshly published editor package is missing or is a reparse point.");
		if (File.Exists(destinationPath) || Directory.Exists(destinationPath))
			throw new IOException("Refusing to overwrite an existing R1053 editor-to-Unity package fixture.");

		string destinationDirectory = Path.GetDirectoryName(destinationPath)
			?? throw new InvalidDataException("The requested package fixture path has no parent directory.");
		Directory.CreateDirectory(destinationDirectory);
		File.Copy(sourcePath, destinationPath);
		Console.WriteLine($"TECH-TREE-AUTHORING-FIXTURE id={identity.Id}@{identity.Version} contentSha256={identity.ContentSha256} path={destinationPath}");
	}

	private static string FindTechnologyScenarioPackage()
	{
		const string relative = "StrategicAirDefenseSandboxUnity/Assets/StreamingAssets/Scenarios/technology-tree-1980-russia-ukraine-1.4.5.sasmission";
		HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);
		foreach (string start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
		{
			DirectoryInfo? directory;
			try { directory = new DirectoryInfo(Path.GetFullPath(start)); }
			catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException) { continue; }
			while (directory is not null && visited.Add(directory.FullName))
			{
				string candidate = Path.Combine(directory.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
				if (File.Exists(candidate))
					return candidate;
				directory = directory.Parent;
			}
		}
		throw new FileNotFoundException("TR-M07 authoring round-trip test could not locate the checked-in official technology scenario package.", relative);
	}

	private static void RunScenarioMultiRootLibraryTests(string root, SimulationContentCatalog catalog)
	{
		string packagedRoot = Path.Combine(root, "packaged");
		string userRoot = Path.Combine(root, "user");
		Save("scenario.multiroot-shared", "相同内容", packagedRoot);
		Save("scenario.multiroot-shipped-only", "随游戏关卡", packagedRoot);
		Save("scenario.multiroot-shared", "相同内容", userRoot);
		Save("scenario.multiroot-user-conflict", "用户版本 A", packagedRoot);
		Save("scenario.multiroot-user-conflict", "用户版本 B", userRoot);

		Assert(BudgetScenarioLibrary.TryOpenFromDirectories(
			[packagedRoot, userRoot, Path.Combine(root, "not-yet-created")], catalog, null,
			out BudgetScenarioLibrary? merged, out string reason) && merged is not null,
			"The production Core library must merge packaged, user, and absent optional roots: " + reason);
		Assert(merged!.LatestEntries.Select(entry => entry.Identity.Id).OrderBy(id => id, StringComparer.Ordinal)
			.SequenceEqual(new[] { "scenario.multiroot-shared", "scenario.multiroot-shipped-only" })
			&& merged.LoadWarnings.Count == 1
			&& merged.LoadWarnings[0].Contains("scenario.multiroot-user-conflict 1.0.0", StringComparison.Ordinal),
			"Exact cross-root package copies must deduplicate, while both differing same-version copies are quarantined with one conflict warning.");
		Assert(BudgetScenarioLibrary.TryOpenFromDirectories([userRoot, packagedRoot], catalog, null,
			out BudgetScenarioLibrary? reverseMerged, out reason) && reverseMerged is not null
			&& reverseMerged.LatestEntries.Select(entry => entry.Identity.Id).OrderBy(id => id, StringComparer.Ordinal)
				.SequenceEqual(merged.LatestEntries.Select(entry => entry.Identity.Id).OrderBy(id => id, StringComparer.Ordinal))
			&& reverseMerged.LoadWarnings.Count == merged.LoadWarnings.Count,
			"Reversing source precedence must not allow one conflicting same-version package to silently override another: " + reason);

		void Save(string scenarioId, string briefing, string destination)
		{
			Assert(BudgetMatchScenarioFactory.TryCreateStarterTemplateCopy(
				BudgetMatchScenarioFactory.StarterDefenseScenarioId, catalog,
				out BudgetScenarioTemplate? template, out string createReason) && template is not null,
				"A Core-owned starter template must be available for multi-root package validation: " + createReason);
			BudgetScenarioTemplate scenario = template!;
			scenario.Rules.ScenarioId = scenarioId;
			scenario.Rules.ScenarioName = scenarioId;
			scenario.Rules.ScenarioBriefing = briefing;
			var manifest = new BudgetScenarioPackageManifest
			{
				Id = scenarioId,
				Name = scenarioId,
				Version = "1.0.0"
			};
			Assert(BudgetScenarioLibrary.TrySaveNew(destination, manifest, scenario, catalog, null,
				out BudgetScenarioPackageIdentity? identity, out string saveReason) && identity is not null,
				"Every source fixture must be written through the immutable Core package writer: " + saveReason);
		}
	}

	private static void RunScenarioCleanContentRootPackageClosureTests(string root)
	{
		const string modId = "r873air";
		const string customUnitLocalId = "r873_sandbox_aircraft";
		const string unusedModId = "r873unused";
		const string unusedUnitLocalId = "r873_unused_aircraft";
		const string defenseScenarioId = "scenario.r873-clean-defense";
		const string attackScenarioId = "scenario.r873-clean-attack";
		const string defenseMapId = "map.r873.defense-dem";
		const string attackMapId = "map.r873.attack-dem";
		string caseRoot = Path.Combine(root, "r873-clean-root-package-closure");
		string authorModRoot = Path.Combine(caseRoot, "author-mod-packages");
		string sourceMapRoot = Path.Combine(caseRoot, "source-map-packages");
		string authorMapRoot = Path.Combine(caseRoot, "author-map-library");
		string authorScenarioRoot = Path.Combine(caseRoot, "author-scenarios");
		string cleanContentRoot = Path.Combine(caseRoot, "clean-content-root");
		string cleanMapRoot = Path.Combine(cleanContentRoot, "maps");
		string cleanScenarioRoot = Path.Combine(cleanContentRoot, "scenarios");
		string driftModRoot = Path.Combine(caseRoot, "drift-mod-packages");
		SimulationContentCatalog builtIn = SimulationContentCatalog.BuiltIn;

		Assert(PriceProfileEditorSession.TryCreateDataPackage(authorModRoot, modId,
			"R873 Clean Root Aircraft and Price Package", out PriceProfileEditorSession? createdMod,
			out string reason, Path.Combine(caseRoot, "author-backups")) && createdMod is not null,
			"R873 must create its custom unit and cost through the actual independent price/unit authoring session: " + reason);
		UnitDefinition customTemplate = builtIn.GetUnit("f16c") with { Name = "R873 可部署测试机" };
		Assert(createdMod!.TryCreateUnitType(new UnitDefinitionDraft("f16c", customUnitLocalId,
			customTemplate, AuthorNotes: "Package-closure test fixture."), out string customUnitId,
			out long estimatedPlatformPrice, out long defaultDeploymentPrice, out reason)
			&& customUnitId == modId + ":" + customUnitLocalId
			&& estimatedPlatformPrice > 0 && defaultDeploymentPrice > 0
			&& createdMod.TryGetUnitPrice(customUnitId, out UnitCostProfile authoredCost)
			&& authoredCost.PlatformPriceUsd == estimatedPlatformPrice,
			"The authored custom aircraft and its generated Core price must be persisted together: " + reason);
		Assert(PriceProfileEditorSession.TryCreateDataPackage(authorModRoot, unusedModId,
			"R873 Unreferenced Optional Package", out PriceProfileEditorSession? unusedMod,
			out reason, Path.Combine(caseRoot, "author-backups")) && unusedMod is not null,
			"The package-closure regression fixture must create an independent optional content package: " + reason);
		UnitDefinition unusedUnitTemplate = builtIn.GetUnit("f16c") with { Name = "R873 未引用测试机" };
		Assert(unusedMod!.TryCreateUnitType(new UnitDefinitionDraft("f16c", unusedUnitLocalId,
			unusedUnitTemplate, AuthorNotes: "Intentionally not referenced by the scenario."), out string unusedUnitId,
			out _, out _, out reason)
			&& unusedUnitId == unusedModId + ":" + unusedUnitLocalId,
			"The optional package must contain a valid but scenario-unreferenced priced unit: " + reason);
		ModCatalogLoadResult authorModLoad = ModPackageLoader.Load(authorModRoot, [modId, unusedModId]);
		SimulationContentCatalog authorCatalog = authorModLoad.Catalog
			?? throw new InvalidOperationException("The Core mod loader did not produce an authoring catalog.");
		UnitDefinition loadedCustomUnit = authorCatalog.GetUnit(customUnitId);
		Assert(authorModLoad.Succeeded && authorModLoad.Packages.Count == 2
			&& authorCatalog.UnitCosts.TryGetUnit(customUnitId, out UnitCostProfile loadedCustomCost)
			&& loadedCustomCost.PlatformPriceUsd == estimatedPlatformPrice
			&& loadedCustomUnit.DefaultLoadout.SequenceEqual(customTemplate.DefaultLoadout),
			"The mod loader must resolve both the custom type and matching price from the authoring output: "
			+ string.Join("; ", authorModLoad.Diagnostics.Select(diagnostic => diagnostic.Message)));
		ModPackageIdentity exactModIdentity = authorModLoad.Packages.Single(package =>
			string.Equals(package.Identity.Id, modId, StringComparison.OrdinalIgnoreCase)).Identity;
		ModPackageIdentity unusedModIdentity = authorModLoad.Packages.Single(package =>
			string.Equals(package.Identity.Id, unusedModId, StringComparison.OrdinalIgnoreCase)).Identity;

		Directory.CreateDirectory(sourceMapRoot);
		TerrainMapDocument defenseMap = CreateScenarioMap(defenseMapId, centerElevationMeters: 1_350);
		TerrainMapDocument attackMap = CreateScenarioMap(attackMapId, centerElevationMeters: 2_450);
		var sourceMaps = new (TerrainMapDocument Document, TerrainMapPackageIdentity Identity, string Path)[]
		{
			SaveMap(defenseMap),
			SaveMap(attackMap)
		};
		Assert(TerrainMapLibrary.TryOpen(authorMapRoot, out TerrainMapLibrary? authorMapLibrary, out reason)
			&& authorMapLibrary is not null,
			"The authoring side must use a fresh Core-owned user terrain library: " + reason);
		foreach ((TerrainMapDocument document, TerrainMapPackageIdentity identity, string path) in sourceMaps)
		{
			Assert(authorMapLibrary!.TryImport(path, out TerrainMapLibraryEntry? importedMap, out reason)
				&& importedMap is not null && importedMap.Package.Identity == identity
				&& importedMap.Package.Document.Id == document.Id,
				"Each authored DEM package must be imported and identified by Core before a scenario can select it: " + reason);
		}

		BudgetScenarioPackageIdentity defenseIdentity = CreateAuthoredScenario(
			defenseScenarioId, "R873 干净目录防御地图", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			defenseMapId, Faction.Defender, 120.0, authorScenarioRoot, authorModLoad.Catalog!,
			authorMapLibrary!, customUnitId, loadedCustomUnit, unusedUnitId);
		BudgetScenarioPackageIdentity attackIdentity = CreateAuthoredScenario(
			attackScenarioId, "R873 干净目录进攻地图", BudgetMatchScenarioFactory.StarterAttackScenarioId,
			attackMapId, Faction.Attacker, 60.0, authorScenarioRoot, authorModLoad.Catalog!,
			authorMapLibrary!, customUnitId, loadedCustomUnit, unusedUnitId);

		string cleanModDirectory = Path.Combine(cleanContentRoot, modId);
		CopyGeneratedDirectory(Path.Combine(authorModRoot, modId), cleanModDirectory);
		Assert(TerrainMapLibrary.TryOpen(cleanMapRoot, out TerrainMapLibrary? cleanMapLibrary, out reason)
			&& cleanMapLibrary is not null,
			"A clean map library must open without depending on the authoring-side library: " + reason);
		foreach ((TerrainMapDocument document, TerrainMapPackageIdentity identity, string path) in sourceMaps)
		{
			Assert(cleanMapLibrary!.TryImport(path, out TerrainMapLibraryEntry? importedMap, out reason)
				&& importedMap is not null && importedMap.Package.Identity == identity
				&& importedMap.Package.Document.CopyElevationGridMeters()
					.SequenceEqual(document.CopyElevationGridMeters()),
				"Both map/DEM packages must copy into and independently resolve from the clean content root: " + reason);
		}
		Directory.CreateDirectory(cleanScenarioRoot);
		foreach (BudgetScenarioPackageIdentity identity in new[] { defenseIdentity, attackIdentity })
		{
			string sourcePath = ScenarioPackagePath(authorScenarioRoot, identity.Id, identity.Version);
			File.Copy(sourcePath, Path.Combine(cleanScenarioRoot, Path.GetFileName(sourcePath)), overwrite: false);
		}
		ModCatalogLoadResult cleanModLoad = ModPackageLoader.Load(cleanContentRoot, [modId]);
		Assert(cleanModLoad.Succeeded && cleanModLoad.Catalog is not null
			&& cleanModLoad.Packages.Count == 1
			&& cleanModLoad.Packages.Single().Identity == exactModIdentity
			&& cleanModLoad.Catalog.TryGetUnit(customUnitId, out _)
			&& cleanModLoad.Catalog.UnitCosts.TryGetUnit(customUnitId, out UnitCostProfile cleanCustomCost)
			&& cleanCustomCost.PlatformPriceUsd == estimatedPlatformPrice,
			"A newly copied content root must reproduce the exact authored dependency fingerprint, unit, and price: "
			+ string.Join("; ", cleanModLoad.Diagnostics.Select(diagnostic => diagnostic.Message)));
		Assert(BudgetScenarioLibrary.TryOpen(cleanScenarioRoot, cleanModLoad.Catalog, cleanMapLibrary,
			out BudgetScenarioLibrary? cleanScenarioLibrary, out reason)
			&& cleanScenarioLibrary is not null && cleanScenarioLibrary.Entries.Count == 2
			&& cleanScenarioLibrary.LoadWarnings.Count == 0,
			"The clean root must load exactly both authored scenarios without closure or identity warnings: " + reason);
		AssertScenarioManifest(scenarioIdentity: defenseIdentity, mapIdentity: sourceMaps[0].Identity,
			customUnitId: customUnitId, modIdentity: exactModIdentity, packageRoot: cleanScenarioRoot,
			authorRoot: caseRoot, excludedPackageId: unusedModId);
		AssertScenarioManifest(scenarioIdentity: attackIdentity, mapIdentity: sourceMaps[1].Identity,
			customUnitId: customUnitId, modIdentity: exactModIdentity, packageRoot: cleanScenarioRoot,
			authorRoot: caseRoot, excludedPackageId: unusedModId);

		SimulationWorld defenseWorld = CreateCleanScenarioWorld(defenseIdentity, cleanModLoad.Catalog!,
			cleanMapLibrary!, cleanScenarioLibrary!);
		SimulationWorld attackWorld = CreateCleanScenarioWorld(attackIdentity, cleanModLoad.Catalog!,
			cleanMapLibrary!, cleanScenarioLibrary!);
		Assert(defenseWorld.ActiveTerrainMapIdentity == sourceMaps[0].Identity
			&& attackWorld.ActiveTerrainMapIdentity == sourceMaps[1].Identity
			&& defenseWorld.ActiveBudgetRules?.PriceCatalogFingerprint == cleanModLoad.Catalog!.UnitCosts.Fingerprint
			&& attackWorld.ActiveBudgetRules?.PriceCatalogFingerprint == cleanModLoad.Catalog!.UnitCosts.Fingerprint
			&& Math.Abs(defenseWorld.GetTerrainAt(150.0, 105.0).ElevationKm * 1000.0 - 1_350.0) < 1e-6
			&& Math.Abs(attackWorld.GetTerrainAt(150.0, 105.0).ElevationKm * 1000.0 - 2_450.0) < 1e-6
			&& defenseWorld.Units.Any(unit => unit.Definition.Id == customUnitId && unit.Faction == Faction.Defender)
			&& attackWorld.Units.Any(unit => unit.Definition.Id == customUnitId && unit.Faction == Faction.Attacker),
			"The formal Core factory must instantiate both correct DEMs and the custom priced aircraft on each scenario's side.");
		AssertPublishedScenarioTestRunParity(defenseIdentity, cleanScenarioRoot, cleanModLoad.Catalog!,
			cleanMapLibrary!, defenseWorld);
		AssertPublishedScenarioTestRunParity(attackIdentity, cleanScenarioRoot, cleanModLoad.Catalog!,
			cleanMapLibrary!, attackWorld);
		string defenseWorldBeforeRejections = System.Text.Json.JsonSerializer.Serialize(defenseWorld.ExportState());
		string cleanRootBeforeRejections = SnapshotFiles(cleanContentRoot);

		BudgetScenarioPackageEntry defenseEntry = cleanScenarioLibrary!.Entries.Single(entry => entry.Identity.Id == defenseIdentity.Id);
		BudgetScenarioPackageManifest missingDependencyManifest = defenseEntry.CreateManifestCopy();
		missingDependencyManifest.Version = "1.0.1";
		missingDependencyManifest.Dependencies.Clear();
		BudgetScenarioTemplate missingDependencyTemplate = ClearScenarioPackageRuntimeIdentity(
			defenseEntry.CreateTemplateCopy());
		Assert(!BudgetScenarioLibrary.TrySaveNew(cleanScenarioRoot, missingDependencyManifest,
			missingDependencyTemplate, cleanModLoad.Catalog, cleanMapLibrary,
			out _, out string missingDependencyReason)
			&& missingDependencyReason.Contains(modId, StringComparison.OrdinalIgnoreCase)
			&& !File.Exists(ScenarioPackagePath(cleanScenarioRoot, defenseIdentity.Id, "1.0.1")),
			"Core publication must reject an incomplete custom-unit/price dependency closure without writing a package.");

		BudgetScenarioPackageManifest unnecessaryDependencyManifest = defenseEntry.CreateManifestCopy();
		unnecessaryDependencyManifest.Version = "1.0.2";
		unnecessaryDependencyManifest.Dependencies.Add(new BudgetScenarioPackageDependency
		{
			Id = unusedModIdentity.Id,
			Version = unusedModIdentity.Version,
			ContentSha256 = unusedModIdentity.ContentSha256
		});
		BudgetScenarioTemplate unnecessaryDependencyTemplate = ClearScenarioPackageRuntimeIdentity(
			defenseEntry.CreateTemplateCopy());
		Assert(!BudgetScenarioLibrary.TrySaveNew(authorScenarioRoot, unnecessaryDependencyManifest,
			unnecessaryDependencyTemplate, authorModLoad.Catalog!, authorMapLibrary!,
			out _, out string unnecessaryDependencyReason)
			&& unnecessaryDependencyReason.Contains(unusedModId, StringComparison.OrdinalIgnoreCase)
			&& !File.Exists(ScenarioPackagePath(authorScenarioRoot, defenseIdentity.Id, "1.0.2")),
			"Core publication must reject even an exactly installed but scenario-unreferenced dependency in schema 2.");

		BudgetScenarioPackageManifest duplicateManifest = defenseEntry.CreateManifestCopy();
		BudgetScenarioTemplate duplicateTemplate = ClearScenarioPackageRuntimeIdentity(defenseEntry.CreateTemplateCopy());
		string originalDefensePackage = ScenarioPackagePath(cleanScenarioRoot, defenseIdentity.Id, defenseIdentity.Version);
		byte[] originalDefenseBytes = File.ReadAllBytes(originalDefensePackage);
		Assert(!BudgetScenarioLibrary.TrySaveNew(cleanScenarioRoot, duplicateManifest, duplicateTemplate,
			cleanModLoad.Catalog, cleanMapLibrary, out _, out _)
			&& File.ReadAllBytes(originalDefensePackage).SequenceEqual(originalDefenseBytes),
			"An existing scenario ID/version must remain immutable when a duplicate package publication is attempted.");

		BudgetScenarioPackageManifest reservedManifest = defenseEntry.CreateManifestCopy();
		reservedManifest.Id = BudgetMatchScenarioFactory.StarterDefenseScenarioId;
		reservedManifest.Name = "R873 rejected builtin overwrite";
		BudgetScenarioTemplate reservedTemplate = ClearScenarioPackageRuntimeIdentity(defenseEntry.CreateTemplateCopy());
		reservedTemplate.Rules.ScenarioId = BudgetMatchScenarioFactory.StarterDefenseScenarioId;
		string builtinPackagePath = ScenarioPackagePath(cleanScenarioRoot,
			BudgetMatchScenarioFactory.StarterDefenseScenarioId, reservedManifest.Version);
		Assert(!BudgetScenarioLibrary.TrySaveNew(cleanScenarioRoot, reservedManifest, reservedTemplate,
			cleanModLoad.Catalog, cleanMapLibrary, out _, out _)
			&& !File.Exists(builtinPackagePath)
			&& BudgetMatchScenarioFactory.TryCreateScenario(BudgetMatchScenarioFactory.StarterDefenseScenarioId,
				cleanModLoad.Catalog, cleanMapLibrary, cleanScenarioLibrary,
				out SimulationWorld? stillBuiltinWorld, out reason)
			&& stillBuiltinWorld is not null
			&& stillBuiltinWorld.ActiveBudgetRules?.ScenarioId == BudgetMatchScenarioFactory.StarterDefenseScenarioId
			&& string.IsNullOrEmpty(stillBuiltinWorld.ActiveBudgetRules.ScenarioPackageContentSha256),
			"The reserved starter ID must not be replaced by an authored package; the original built-in factory path must survive: " + reason);
		Assert(TryOpenCopiedScenarioAndCount(cleanScenarioRoot, SimulationContentCatalog.BuiltIn,
			cleanMapLibrary!, expectedEntries: 0, expectedWarnings: 2, out BudgetScenarioLibrary? missingModLibrary)
			&& !BudgetMatchScenarioFactory.TryCreateScenario(defenseIdentity.Id, SimulationContentCatalog.BuiltIn,
				cleanMapLibrary, missingModLibrary, out SimulationWorld? missingModWorld, out _)
			&& missingModWorld is null,
			"A copied scenario set must be quarantined and unstartable when its declared custom content dependency is absent.");

		CopyGeneratedDirectory(cleanModDirectory, Path.Combine(driftModRoot, modId));
		File.AppendAllText(Path.Combine(driftModRoot, modId, "prices.json"), Environment.NewLine);
		ModCatalogLoadResult driftModLoad = ModPackageLoader.Load(driftModRoot, [modId]);
		Assert(driftModLoad.Succeeded && driftModLoad.Packages.Count == 1
			&& driftModLoad.Packages.Single().Identity.ContentSha256 != exactModIdentity.ContentSha256,
			"A valid-but-different price package must receive a distinct content fingerprint.");
		Assert(TryOpenCopiedScenarioAndCount(cleanScenarioRoot, driftModLoad.Catalog!, cleanMapLibrary!,
			expectedEntries: 0, expectedWarnings: 2, out BudgetScenarioLibrary? driftScenarioLibrary)
			&& !BudgetMatchScenarioFactory.TryCreateScenario(defenseIdentity.Id, driftModLoad.Catalog,
				cleanMapLibrary, driftScenarioLibrary, out SimulationWorld? driftWorld, out _)
			&& driftWorld is null
			&& !BudgetMatchScenarioFactory.TryCreateScenario(attackIdentity.Id, driftModLoad.Catalog,
				cleanMapLibrary, driftScenarioLibrary, out SimulationWorld? attackDriftWorld, out _)
			&& attackDriftWorld is null
			&& System.Text.Json.JsonSerializer.Serialize(defenseWorld.ExportState()) == defenseWorldBeforeRejections
			&& SnapshotFiles(cleanContentRoot) == cleanRootBeforeRejections,
			"Missing/stale dependency rejection must leave both active simulation state and all clean-root package bytes unchanged.");
		Console.WriteLine($"BUDGET-SCENARIO-CLEAN-ROOT-CLOSURE maps=2 scenarios=2 customUnit={customUnitId} customPriceUsd={estimatedPlatformPrice} dependency={modId}/{exactModIdentity.Version}/{exactModIdentity.ContentSha256} excludedUnusedPackage={unusedModId} demCenterM={defenseMap.Id}:{defenseMap.GetElevationMeters(1, 1)},{attackMap.Id}:{attackMap.GetElevationMeters(1, 1)} missingDependencyRejected=true staleFingerprintRejected=true unrelatedEnabledPackageExcluded=true immutableVersion=true builtInOverwriteRejected=true activeWorldPreserved=true cleanRootBytesPreserved=true");

		(TerrainMapDocument Document, TerrainMapPackageIdentity Identity, string Path) SaveMap(TerrainMapDocument document)
		{
			string path = Path.Combine(sourceMapRoot, document.Id + TerrainMapPackageStore.PackageExtension);
			Assert(TerrainMapPackageStore.TrySaveNew(path, document, out TerrainMapPackageIdentity? identity,
				out string saveReason) && identity is not null,
				"The test must package each synthetic DEM with the Core map package writer: " + saveReason);
			return (document, identity!, path);
		}
	}

	private static BudgetScenarioPackageIdentity CreateAuthoredScenario(string scenarioId, string scenarioName,
		string starterScenarioId, string mapId, Faction customUnitFaction, double customUnitXKm,
		string scenarioRoot, SimulationContentCatalog catalog, TerrainMapLibrary mapLibrary,
		string customUnitId, UnitDefinition customUnit, string excludedUnitDefinitionId)
	{
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot, scenarioId, scenarioName,
			starterScenarioId, catalog, mapLibrary, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"Each attack/defense package must originate from the existing production starter and authoring session: " + reason);
		BudgetScenarioAuthoringSession session = draft!;
		Assert(session.TrySetBattlefieldSelection("map:" + mapId, out reason)
			&& session.TerrainMapIdentity is not null
			&& session.TerrainMapIdentity.Id == mapId,
			"The authoring session must bind its own exact user-map identity: " + reason);
		Assert(session.TryReplaceScenarioRules(session.ScenarioBriefing, session.PlayerObjective,
			session.PlayerFaction, session.DefenderInitialBudgetUsd, session.AttackerInitialBudgetUsd,
			session.GetAllowedUnitDefinitionIds()
				.Where(id => !string.Equals(id, excludedUnitDefinitionId, StringComparison.OrdinalIgnoreCase))
				.Append(customUnitId), session.GetDeploymentZones(), out reason),
			"The custom priced unit must be included in the scenario's real purchase allowlist: " + reason);
		BudgetScenarioInitialAsset customAircraft = new()
		{
			RequestId = scenarioId.EndsWith("defense", StringComparison.Ordinal) ? "r873-defender-aircraft" : "r873-attacker-aircraft",
			Kind = BudgetScenarioAssetKind.ScenarioGrant,
			DefinitionId = customUnitId,
			Faction = customUnitFaction,
			XKm = customUnitXKm,
			YKm = 80.0,
			InitialLoadout = customUnit.DefaultLoadout.ToList()
		};
		Assert(session.TryReplaceInitialAssets(session.GetInitialAssets().Append(customAircraft), out reason),
			"Each authored role must place the actual custom aircraft via the Core-valid initial asset path: " + reason);
		Assert(session.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? draftSnapshot,
			out reason) && draftSnapshot is not null
			&& draftSnapshot.Manifest.SchemaVersion == BudgetScenarioPackageManifest.ScenarioPriceScopeSchemaVersion
			&& draftSnapshot.Manifest.Dependencies.Count == 0,
			"An unpublished schema-2 draft must not claim every enabled mod as a dependency; Core derives the exact closure at publication: "
				+ reason);
		string recoverySnapshotSha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
			System.Text.Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(draftSnapshot))));
		Assert(BudgetScenarioAuthoringSession.TryRestoreRecoverySnapshot(draftSnapshot, scenarioRoot, catalog,
			mapLibrary, recoverySnapshotSha256, out BudgetScenarioAuthoringSession? recoveredDraft, out reason)
			&& recoveredDraft is { IsNewPackage: true }
			&& recoveredDraft.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? recoveredSnapshot,
				out reason)
			&& recoveredSnapshot is not null && recoveredSnapshot.Manifest.Dependencies.Count == 0,
			"A new schema-2 draft with Core-derived publication dependencies must survive recovery without inventing a dependency set: "
				+ reason);
		using (var form = new BudgetScenarioAuthoringForm(catalog))
			Assert(form.BindDraftForSelfTest(session, out reason)
				&& form.ValidationReportForSelfTest?.CanPublish == true,
				"The independent scenario authoring form must bind and validate both final role-specific documents without showing a window: " + reason);
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"The independently authored map-bound scenario must publish through immutable Core validation: " + reason);
		return identity!;
	}

	private static void AssertScenarioManifest(BudgetScenarioPackageIdentity scenarioIdentity,
		TerrainMapPackageIdentity mapIdentity, string customUnitId, ModPackageIdentity modIdentity,
		string packageRoot, string authorRoot, string excludedPackageId)
	{
		string path = ScenarioPackagePath(packageRoot, scenarioIdentity.Id, scenarioIdentity.Version);
		using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(path));
		System.Text.Json.JsonElement root = document.RootElement;
		System.Text.Json.JsonElement manifest = GetJsonPropertyIgnoreCase(root, "Manifest");
		System.Text.Json.JsonElement dependencies = GetJsonPropertyIgnoreCase(manifest, "Dependencies");
		bool exactDependency = dependencies.EnumerateArray().Any(dependency =>
			GetJsonPropertyIgnoreCase(dependency, "Id").GetString() == modIdentity.Id
			&& GetJsonPropertyIgnoreCase(dependency, "Version").GetString() == modIdentity.Version
			&& GetJsonPropertyIgnoreCase(dependency, "ContentSha256").GetString() == modIdentity.ContentSha256);
		bool excludesUnusedPackage = !dependencies.EnumerateArray().Any(dependency =>
			string.Equals(GetJsonPropertyIgnoreCase(dependency, "Id").GetString(), excludedPackageId,
				StringComparison.OrdinalIgnoreCase));
		string? scenarioPriceFingerprint = GetJsonPropertyIgnoreCase(manifest, "ScenarioPriceFingerprint").GetString();
		string? scenarioDefinitionFingerprint = GetJsonPropertyIgnoreCase(manifest, "ScenarioDefinitionFingerprint").GetString();
		bool validScenarioPriceIdentity = GetJsonPropertyIgnoreCase(manifest, "SchemaVersion").GetInt32()
			== BudgetScenarioPackageManifest.ScenarioPriceScopeSchemaVersion
			&& GetJsonPropertyIgnoreCase(manifest, "ScenarioPricePolicyVersion").GetInt32() > 0
			&& scenarioPriceFingerprint is { Length: 64 }
			&& scenarioPriceFingerprint.All(Uri.IsHexDigit)
			&& scenarioDefinitionFingerprint is { Length: 64 }
			&& scenarioDefinitionFingerprint.All(Uri.IsHexDigit);
		System.Text.Json.JsonElement scenario = GetJsonPropertyIgnoreCase(root, "Scenario");
		System.Text.Json.JsonElement map = GetJsonPropertyIgnoreCase(scenario, "TerrainMapIdentity");
		Assert(exactDependency && excludesUnusedPackage && validScenarioPriceIdentity
			&& GetJsonPropertyIgnoreCase(map, "Id").GetString() == mapIdentity.Id
			&& GetJsonPropertyIgnoreCase(map, "Version").GetString() == mapIdentity.Version
			&& GetJsonPropertyIgnoreCase(map, "ContentSha256").GetString() == mapIdentity.ContentSha256
			&& File.ReadAllText(path).Contains(customUnitId, StringComparison.Ordinal)
			&& !File.ReadAllText(path).Contains(Path.GetFullPath(authorRoot), StringComparison.OrdinalIgnoreCase),
			"The portable scenario file must contain its exact map and unit/price dependency identities, never author-machine paths.");
	}

	private static System.Text.Json.JsonElement GetJsonPropertyIgnoreCase(System.Text.Json.JsonElement element,
		string name)
	{
		foreach (System.Text.Json.JsonProperty property in element.EnumerateObject())
			if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
				return property.Value;
		throw new InvalidDataException($"Scenario package JSON is missing required property '{name}'.");
	}

	private static string ScenarioPackagePath(string root, string scenarioId, string version) =>
		Path.Combine(root, scenarioId + "-" + version + BudgetScenarioLibrary.PackageExtension);

	private static BudgetScenarioTemplate ClearScenarioPackageRuntimeIdentity(BudgetScenarioTemplate template)
	{
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		return template;
	}

	private static bool TryOpenCopiedScenarioAndCount(string scenarioRoot, SimulationContentCatalog catalog,
		TerrainMapLibrary mapLibrary, int expectedEntries, int expectedWarnings,
		out BudgetScenarioLibrary? library)
		=> BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, mapLibrary, out library, out _)
			&& library is not null && library.Entries.Count == expectedEntries
			&& library.LoadWarnings.Count == expectedWarnings;

	private static SimulationWorld CreateCleanScenarioWorld(BudgetScenarioPackageIdentity identity,
		SimulationContentCatalog catalog, TerrainMapLibrary mapLibrary, BudgetScenarioLibrary scenarioLibrary)
	{
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(identity.Id, catalog, mapLibrary,
			scenarioLibrary, out SimulationWorld? world, out string reason) && world is not null,
			"The game-facing factory must resolve each clean-root scenario through its exact packages: " + reason);
		return world!;
	}

	private static void AssertPublishedScenarioTestRunParity(BudgetScenarioPackageIdentity identity,
		string scenarioRoot, SimulationContentCatalog catalog, TerrainMapLibrary mapLibrary,
		SimulationWorld officialWorld)
	{
		Assert(BudgetScenarioAuthoringSession.TryOpen(scenarioRoot, identity.Id, identity.Version,
			catalog, mapLibrary, out BudgetScenarioAuthoringSession? openedSession, out string reason)
			&& openedSession is not null,
			"The editor must reopen the same immutable package identity used by the official scenario factory: " + reason);
		BudgetScenarioAuthoringSession session = openedSession!;
		Assert(session.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? beforeRun,
			out reason) && beforeRun is not null,
			"The published document and history must be snapshot-able before parity testing: " + reason);
		string documentBeforeRun = System.Text.Json.JsonSerializer.Serialize(beforeRun);
		int revisionBeforeRun = session.DocumentRevision;
		bool canUndoBeforeRun = session.CanUndo;
		bool canRedoBeforeRun = session.CanRedo;
		bool dirtyBeforeRun = session.IsDirty;
		string packageFilesBeforeRun = SnapshotFiles(scenarioRoot);

		Assert(BudgetScenarioTestRunSession.TryCreate(session, out BudgetScenarioTestRunSession? firstRun,
			out reason) && firstRun is not null,
			"The published package must enter the editor test run through the existing Core factory: " + reason);
		BudgetScenarioTestRunSession isolatedRun = firstRun!;
		SavedGameState officialInitialState = officialWorld.ExportState();
		SavedGameState testRunInitialState = isolatedRun.World.ExportState();
		officialInitialState.IsPaused = true;
		Assert(!string.Equals(officialInitialState.BudgetMatch?.MatchInstanceId,
			testRunInitialState.BudgetMatch?.MatchInstanceId, StringComparison.Ordinal)
			&& SerializeStateForScenarioParity(officialInitialState)
			== SerializeStateForScenarioParity(testRunInitialState)
			&& isolatedRun.World.PlayerFaction == officialWorld.PlayerFaction
			&& isolatedRun.World.ActiveTerrainMapIdentity == officialWorld.ActiveTerrainMapIdentity
			&& isolatedRun.World.ActiveBudgetRules?.ScenarioId == identity.Id
			&& isolatedRun.World.ActiveBudgetRules?.ScenarioPackageVersion == identity.Version
			&& isolatedRun.World.ActiveBudgetRules?.ScenarioPackageContentSha256 == identity.ContentSha256
			&& isolatedRun.World.ElapsedSimulationSeconds == 0.0
			&& !isolatedRun.World.BattleStarted && isolatedRun.World.IsPaused,
			$"Editor test run for {identity.Id}@{identity.Version} must exactly match the official package's initial Core state, including map, faction, random stream, entities, budget ledger, and clock.");
		string cleanInitialState = SerializeStateForScenarioParity(isolatedRun.World.ExportState());
		Assert(officialWorld.StartFreeBattle(out reason),
			"The formal scenario entry must start the same package through the Core battle lifecycle: " + reason);
		Assert(isolatedRun.Start(out reason),
			"The published-package test run must start through the Core battle lifecycle: " + reason);
		officialWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		isolatedRun.AdvanceOneFixedStep();
		Assert(isolatedRun.World.ElapsedSimulationSeconds == SimulationWorld.FixedSimulationStepSeconds
			&& SerializeStateForScenarioParity(officialWorld.ExportState())
				== SerializeStateForScenarioParity(isolatedRun.World.ExportState()),
			"Under the same package, seed, start command, and fixed-step input, the official and editor Core worlds must produce identical states.");
		isolatedRun.End();
		Assert(isolatedRun.IsEnded && isolatedRun.World.IsPaused
			&& session.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? afterRun, out reason)
			&& afterRun is not null
			&& System.Text.Json.JsonSerializer.Serialize(afterRun) == documentBeforeRun
			&& session.DocumentRevision == revisionBeforeRun
			&& session.CanUndo == canUndoBeforeRun && session.CanRedo == canRedoBeforeRun
			&& session.IsDirty == dirtyBeforeRun
			&& SnapshotFiles(scenarioRoot) == packageFilesBeforeRun,
			"Ending a published-package test run must preserve the editor document, undo/redo state, and immutable package bytes: " + reason);

		Assert(BudgetScenarioTestRunSession.TryCreate(session, out BudgetScenarioTestRunSession? repeatedRun,
			out reason) && repeatedRun is not null
			&& SerializeStateForScenarioParity(repeatedRun.World.ExportState()) == cleanInitialState,
			"A new published-package test run after exit must begin from the exact same clean initial world: " + reason);
		repeatedRun!.End();

		BudgetScenarioTestRunSession? editedRun = null;
		Assert(BudgetScenarioAuthoringSession.TryOpen(scenarioRoot, identity.Id, identity.Version,
			catalog, mapLibrary, out BudgetScenarioAuthoringSession? editedSession, out reason)
			&& editedSession is not null
			&& editedSession.TryReplaceScenarioRules(editedSession.ScenarioBriefing + " [R874 draft edit]",
				editedSession.PlayerObjective, editedSession.PlayerFaction,
				editedSession.DefenderInitialBudgetUsd, editedSession.AttackerInitialBudgetUsd,
				editedSession.GetAllowedUnitDefinitionIds(), editedSession.GetDeploymentZones(), out reason)
			&& editedSession.IsDirty
			&& BudgetScenarioTestRunSession.TryCreate(editedSession, out editedRun, out reason)
			&& editedRun is not null
			&& editedRun.World.ActiveBudgetRules?.ScenarioBriefing == editedSession.ScenarioBriefing
			&& string.IsNullOrEmpty(editedRun.World.ActiveBudgetRules?.ScenarioPackageVersion)
			&& string.IsNullOrEmpty(editedRun.World.ActiveBudgetRules?.ScenarioPackageContentSha256),
			"An edited published document must test its current draft without claiming the old immutable package identity: " + reason);
		editedRun!.End();
		Console.WriteLine($"BUDGET-SCENARIO-PUBLISHED-TEST-RUN-PARITY scenario={identity.Id}@{identity.Version} sha256={identity.ContentSha256} officialInitialState=true editorInitialState=true sameFixedStepResult=true dirtyDraftUsesCurrentRules=true stalePackageIdentityOmitted=true documentHistoryUnchanged=true packageBytesUnchanged=true repeatedRunClean=true PASS");
	}

	private static void CopyGeneratedDirectory(string sourceRoot, string destinationRoot)
	{
		Assert(Directory.Exists(sourceRoot) && !Directory.Exists(destinationRoot) && !File.Exists(destinationRoot),
			"Package delivery copies must use a fresh destination and an existing generated source.");
		Directory.CreateDirectory(destinationRoot);
		foreach (string sourcePath in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
		{
			string relativePath = Path.GetRelativePath(sourceRoot, sourcePath);
			string destinationPath = Path.Combine(destinationRoot, relativePath);
			Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
			File.Copy(sourcePath, destinationPath, overwrite: false);
		}
	}

	private static string SnapshotFiles(string root)
	{
		return string.Join("\n", Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
			.OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
			.Select(path => Path.GetRelativePath(root, path) + "="
				+ Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)))));
	}

	private static void RunScenarioMapReferenceTests(SimulationContentCatalog catalog, string root)
	{
		const string mapId = "map.r850.editor-scenario";
		string mapSourceDirectory = Path.Combine(root, "r850-map-source");
		string mapLibraryDirectory = Path.Combine(root, "r850-map-library");
		string changedMapSourceDirectory = Path.Combine(root, "r850-changed-map-source");
		string changedMapLibraryDirectory = Path.Combine(root, "r850-changed-map-library");
		string scenarioDirectory = Path.Combine(root, "r850-map-bound-scenario");
		Directory.CreateDirectory(mapSourceDirectory);
		Directory.CreateDirectory(changedMapSourceDirectory);
		TerrainMapDocument mapDocument = CreateScenarioMap(mapId, centerElevationMeters: 1_200);
		TerrainMapDocument changedMapDocument = CreateScenarioMap(mapId, centerElevationMeters: 1_250);
		string sourcePackagePath = Path.Combine(mapSourceDirectory, mapId + TerrainMapPackageStore.PackageExtension);
		string changedSourcePackagePath = Path.Combine(changedMapSourceDirectory, mapId + TerrainMapPackageStore.PackageExtension);
		Assert(TerrainMapPackageStore.TrySaveNew(sourcePackagePath, mapDocument,
			out TerrainMapPackageIdentity? sourceMapIdentity, out string reason)
			&& sourceMapIdentity is not null,
			"R850 must save a valid source map package before the scenario editor can reference it: " + reason);
		TerrainMapPackageIdentity exactMapIdentity = sourceMapIdentity
			?? throw new InvalidOperationException("R850 source map package did not return a validated identity.");
		Assert(TerrainMapPackageStore.TrySaveNew(changedSourcePackagePath, changedMapDocument,
			out TerrainMapPackageIdentity? changedSourceMapIdentity, out reason)
			&& changedSourceMapIdentity is not null
			&& changedSourceMapIdentity.Id == exactMapIdentity.Id
			&& changedSourceMapIdentity.Version == exactMapIdentity.Version
			&& changedSourceMapIdentity.ContentSha256 != exactMapIdentity.ContentSha256,
			"Changing only the DEM bytes at the same map ID/version must change its exact content fingerprint: " + reason);

		Assert(TerrainMapLibrary.TryOpen(mapLibraryDirectory, out TerrainMapLibrary? mapLibrary, out reason)
			&& mapLibrary is not null
			&& mapLibrary.TryImport(sourcePackagePath, out TerrainMapLibraryEntry? mapEntry, out reason)
			&& mapEntry is not null && mapEntry.Package.Identity == exactMapIdentity,
			"The editor must choose a map only after its package has been imported and validated by the Core library: " + reason);
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioDirectory,
			"scenario.r850-map-linked", "R850 固定地图关卡", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, mapLibrary, out BudgetScenarioAuthoringSession? draft, out reason)
			&& draft is not null,
			"The scenario authoring session must start from the existing Core template with the active map library: " + reason);
		BudgetScenarioAuthoringSession session = draft!;
		Assert(session.TrySetBattlefieldSelection("map:" + mapId, out reason)
			&& session.BattlefieldSelectionKey == "map:" + mapId
			&& session.TerrainMapIdentity == exactMapIdentity
			&& session.MapWidthKm == mapDocument.MapWidthKm
			&& session.MapHeightKm == mapDocument.MapHeightKm
			&& session.GetInitialAssetPlacementPreview().IsValid,
			"Selecting a user DEM must store the exact ID/version/SHA identity, resolve dimensions, and pass the shared Core placement preview: " + reason);
		string acceptedSelectionKey = session.BattlefieldSelectionKey;
		TerrainMapPackageIdentity? acceptedMapIdentity = session.TerrainMapIdentity;
		Assert(!session.TrySetBattlefieldSelection("map:map.r850.missing", out _)
			&& session.BattlefieldSelectionKey == acceptedSelectionKey
			&& session.TerrainMapIdentity == acceptedMapIdentity,
			"A missing map selection must roll back without mutating the accepted scenario draft.");
		using (var form = new BudgetScenarioAuthoringForm(catalog))
			Assert(form.BindDraftForSelfTest(session, out reason),
				"The independent authoring form must bind the exact current user-map selection and available choices: " + reason);

		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? scenarioIdentity, out reason)
			&& scenarioIdentity is not null,
			"Publishing a map-bound scenario must pass package validation and preserve the selected map identity: " + reason);
		BudgetScenarioPackageIdentity exactScenarioIdentity = scenarioIdentity
			?? throw new InvalidOperationException("R850 scenario publication did not return a validated identity.");
		Assert(BudgetScenarioAuthoringSession.TryOpen(scenarioDirectory, exactScenarioIdentity.Id,
			exactScenarioIdentity.Version, catalog, mapLibrary, out BudgetScenarioAuthoringSession? reopened, out reason)
			&& reopened is not null && reopened.TerrainMapIdentity == exactMapIdentity
			&& reopened.BattlefieldSelectionKey == acceptedSelectionKey,
			"Reopening the immutable scenario package must restore its exact map identity and authoring selection: " + reason);
		Assert(BudgetScenarioLibrary.TryOpen(scenarioDirectory, catalog, mapLibrary,
			out BudgetScenarioLibrary? scenarioLibrary, out reason)
			&& scenarioLibrary is not null
			&& scenarioLibrary.TryResolve(exactScenarioIdentity, out BudgetScenarioPackageEntry? scenarioEntry)
			&& scenarioEntry?.CreateTemplateCopy().TerrainMapIdentity == exactMapIdentity,
			"The game-facing library must retain the user map identity in the validated versioned scenario package: " + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(exactScenarioIdentity.Id, catalog, mapLibrary,
			scenarioLibrary, out SimulationWorld? runtimeWorld, out reason)
			&& runtimeWorld is not null
			&& runtimeWorld.ActiveTerrainMapIdentity == exactMapIdentity
			&& runtimeWorld.MapWidthKm == mapDocument.MapWidthKm
			&& runtimeWorld.MapHeightKm == mapDocument.MapHeightKm,
			"The formal Core scenario factory must apply the referenced map package to the new world: " + reason);
		SimulationWorld activeWorld = runtimeWorld!;
		TerrainSample center = activeWorld.GetTerrainAt(mapDocument.MapWidthKm * 0.5, mapDocument.MapHeightKm * 0.5);
		Assert(center.IsKnown && Math.Abs(center.ElevationKm * 1000.0 - 1_200.0) < 1e-6,
			"The budget scenario runtime world must query the exact authored DEM elevation, not only retain a map label.");
		var retainedUnits = activeWorld.Units.Select(unit =>
			(unit.Id, unit.X, unit.Y, unit.HitPoints, unit.IsAlive)).ToArray();
		int retainedUnitCount = activeWorld.Units.Count;
		TerrainMapPackageIdentity? retainedActiveMap = activeWorld.ActiveTerrainMapIdentity;

		Assert(TerrainMapLibrary.TryOpen(changedMapLibraryDirectory, out TerrainMapLibrary? changedMapLibrary, out reason)
			&& changedMapLibrary is not null
			&& changedMapLibrary.TryImport(changedSourcePackagePath, out _, out reason),
			"A separate changed-map fixture must load through the same Core package importer: " + reason);
		Assert(BudgetScenarioLibrary.TryOpen(scenarioDirectory, catalog, changedMapLibrary,
			out BudgetScenarioLibrary? mismatchedMapScenarios, out reason)
			&& mismatchedMapScenarios is not null && mismatchedMapScenarios.Entries.Count == 0
			&& mismatchedMapScenarios.LoadWarnings.Count == 1,
			"A same-ID/version map with changed DEM bytes must quarantine the scenario package on exact SHA mismatch: " + reason);
		Assert(!BudgetMatchScenarioFactory.TryCreateScenario(exactScenarioIdentity.Id, catalog, changedMapLibrary,
			mismatchedMapScenarios, out SimulationWorld? rejectedWorld, out _)
			&& rejectedWorld is null
			&& activeWorld.ActiveTerrainMapIdentity == retainedActiveMap
			&& activeWorld.Units.Count == retainedUnitCount
			&& activeWorld.Units.Select(unit => (unit.Id, unit.X, unit.Y, unit.HitPoints, unit.IsAlive))
				.SequenceEqual(retainedUnits),
			"A stale map-dependent scenario must fail before replacing or mutating the already active world.");
		Console.WriteLine($"BUDGET-SCENARIO-MAP-IDENTITY scenario={exactScenarioIdentity.Id} map={exactMapIdentity.Id}/{exactMapIdentity.Version}/{exactMapIdentity.ContentSha256} dimensions={activeWorld.MapWidthKm:0.##}x{activeWorld.MapHeightKm:0.##}km centerElevationM={center.ElevationKm * 1000.0:0.##} changedShaRejected=true activeWorldPreserved=true");
	}

	private static TerrainMapDocument CreateScenarioMap(string mapId, short centerElevationMeters)
	{
		short[] elevations = [0, 0, 0, 0, centerElevationMeters, 0, 0, 0, 0];
		return new TerrainMapDocument(mapId, "1.0.0", "R850 synthetic scenario DEM",
			"Synthetic 3×3 DEM used only by the hidden scenario-map integration test.",
			"Synthetic self-test terrain; not public geographic data.", 300.0, 210.0, 3, 3, elevations);
	}

	private static void RunScenarioBudgetIncomeTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r851-budget-income-scenarios");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r851-budget-income", "R851 关卡收入事务", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"R851 收入事件必须从正式 Core 防御预设建立隔离草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		Faction beneficiaryFaction = session.PlayerFaction;
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗体必须加载收入动作和现有场景草稿：" + reason);
			Assert(form.ApplyIncomeEventForSelfTest("r851.income.recurring", beneficiaryFaction,
				5_000_000, maximumOccurrences: 2, repeatIntervalSeconds: 1.0, out reason),
				"作者窗体必须通过实际控件将定时循环收入写入统一事件草稿：" + reason);
			Assert(form.ApplyIncomeEventForSelfTest("r851.income.cap", beneficiaryFaction,
				BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd, maximumOccurrences: 1,
				repeatIntervalSeconds: 0.0, out reason),
				"Core 有界收入上限应允许单笔金额达到预算上限，运行时再按余额原子拒绝超额：" + reason);
			Assert(form.ApplyIncomeEventForSelfTest("r851.a-income-after-source", beneficiaryFaction,
				7_000_000, maximumOccurrences: 1, repeatIntervalSeconds: 0.0,
				BudgetScenarioReinforcementTriggerKind.EventCompleted, "r851.income.recurring", null, out reason),
				"作者窗必须支持将有序收入动作绑定到同阵营前序事件的成功结果：" + reason);
		}
		BudgetScenarioReinforcementEvent recurringEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == "r851.income.recurring");
		BudgetScenarioReinforcementEvent capEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == "r851.income.cap");
		BudgetScenarioReinforcementEvent dependentIncomeEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == "r851.a-income-after-source");
		Assert(recurringEvent.Actions.Single().BudgetIncomeFaction == beneficiaryFaction
			&& recurringEvent.Actions.Single().BudgetIncomeAmountUsd == 5_000_000
			&& recurringEvent.MaximumOccurrences == 2 && recurringEvent.RepeatIntervalSeconds == 1.0
			&& capEvent.Actions.Single().BudgetIncomeAmountUsd == BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd
			&& dependentIncomeEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
			&& dependentIncomeEvent.TriggerEventId == recurringEvent.Id
			&& dependentIncomeEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.GrantBudgetIncome
			&& dependentIncomeEvent.Actions.Single().BudgetIncomeAmountUsd == 7_000_000
			&& dependentIncomeEvent.Faction == recurringEvent.Faction,
			"收款阵营、金额、重复次数与同阵营事件依赖必须完整保留在Core动作模型中。");
		BudgetScenarioReinforcementEvent invalidEvent = new()
		{
			Id = "r851.income.invalid",
			TriggerKind = BudgetScenarioReinforcementTriggerKind.SimulationTime,
			TriggerAtSimulationSeconds = 1.0,
			Faction = beneficiaryFaction == Faction.Defender ? Faction.Attacker : Faction.Defender,
			Actions = [new BudgetScenarioEventAction
			{
				Kind = BudgetScenarioEventActionKind.GrantBudgetIncome,
				BudgetIncomeFaction = beneficiaryFaction,
				BudgetIncomeAmountUsd = 0
			}]
		};
		int eventCountBeforeInvalidEdit = session.GetReinforcementEvents().Count;
		Assert(!session.TryReplaceReinforcementEvents(session.GetReinforcementEvents().Append(invalidEvent), out _)
			&& session.GetReinforcementEvents().Count == eventCountBeforeInvalidEdit,
			"零金额事件必须在 Core 草稿边界拒绝，且不改变先前接受的场景状态。");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"当前版本收入事件必须经过正式不可变关卡包发布校验：" + reason);
		BudgetScenarioPackageIdentity packageIdentity = identity!;
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null
			&& library.TryResolve(packageIdentity, out BudgetScenarioPackageEntry? entry)
			&& entry?.CreateTemplateCopy().SchemaVersion == BudgetScenarioTemplate.CurrentSchemaVersion
			&& entry.CreateTemplateCopy().Rules.ReinforcementEvents.Any(item => item.Id == recurringEvent.Id
				&& item.Actions.Single().BudgetIncomeAmountUsd == 5_000_000
				&& item.Actions.Single().BudgetIncomeFaction == beneficiaryFaction)
			&& entry.CreateTemplateCopy().Rules.ReinforcementEvents.Any(item => item.Id == dependentIncomeEvent.Id
				&& item.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
				&& item.TriggerEventId == recurringEvent.Id
				&& item.Actions.Single().BudgetIncomeAmountUsd == 7_000_000),
			"正式包重开必须同时保留定时收入、前序事件引用和版本化动作：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(packageIdentity.Id, catalog, null, library,
			out SimulationWorld? createdWorld, out reason) && createdWorld is not null,
			"只有正式场景工厂应将发布的收入事件绑定到可运行 Core 世界：" + reason);
		SimulationWorld world = createdWorld!;
		Assert(world.TryGetBudgetBalance(beneficiaryFaction, out long initialBalance, out reason)
			&& initialBalance > 0 && world.StartFreeBattle(out reason),
			"收入事件测试战局必须具备正的初始余额并经过正式部署锁定：" + reason);
		world.Update(1.0);
		long balanceAfterFirstTick = world.TryGetBudgetBalance(beneficiaryFaction, out long firstBalance, out reason)
			? firstBalance : throw new InvalidOperationException("第一次收入后无法读取账户余额：" + reason);
		IReadOnlyList<BudgetLedgerEntry> firstLedger = world.GetBudgetLedgerSnapshot();
		var firstMatchState = world.ExportState().BudgetMatch;
		Assert(balanceAfterFirstTick == initialBalance + 5_000_000
			&& firstLedger.Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& firstLedger.Single(item => item.Kind == BudgetLedgerEntryKind.Income).AmountUsd == 5_000_000
			&& firstLedger.Single(item => item.Kind == BudgetLedgerEntryKind.Income).AssetValueUsd == 0
			&& firstMatchState is not null
			&& firstMatchState.ReinforcementEventResolutions.Any(item => item.EventId == capEvent.Id
				&& item.Status == BudgetScenarioEventResolutionStatus.Failed)
			&& firstMatchState.ReinforcementEventResolutions.Any(item => item.EventId == recurringEvent.Id
				&& item.Status == BudgetScenarioEventResolutionStatus.Completed)
			&& firstMatchState.ReinforcementEventResolutions.All(item => item.EventId != dependentIncomeEvent.Id),
			"定时收入先入统一账本、超上限动作原子失败，而前序成功链必须等下一固定步：" + reason);
		string serializedFirstSave = System.Text.Json.JsonSerializer.Serialize(world.ExportState());
		SavedGameState firstSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(serializedFirstSave)
			?? throw new InvalidOperationException("收入事件首笔交易存档不能反序列化。");
		SimulationWorld resumedWorld = new(20261028, catalog);
		Assert(resumedWorld.ImportState(firstSave, out reason)
			&& resumedWorld.ImportState(firstSave, out reason)
			&& resumedWorld.TryGetBudgetBalance(beneficiaryFaction, out long resumedBalance, out reason)
			&& resumedBalance == balanceAfterFirstTick
			&& resumedWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1,
			"重复载入收入状态不得重复入账，且账本与余额必须一起恢复：" + reason);
		SavedGameState oldVersionIncomeSave = firstSave;
		oldVersionIncomeSave.Version = SavedGameState.ScenarioBudgetIncomeVersion - 1;
		SimulationWorld untouchedWorld = new(20261028, catalog);
		string untouchedBefore = System.Text.Json.JsonSerializer.Serialize(untouchedWorld.ExportState());
		Assert(!untouchedWorld.ImportState(oldVersionIncomeSave, out _)
			&& System.Text.Json.JsonSerializer.Serialize(untouchedWorld.ExportState()) == untouchedBefore,
			"新收入动作/账本不得被伪装成旧版存档导入，失败导入不得部分修改世界状态。");
		resumedWorld.Update(0.05);
		long balanceAfterDependentIncome = resumedWorld.TryGetBudgetBalance(beneficiaryFaction,
			out long dependentBalance, out reason)
			? dependentBalance : throw new InvalidOperationException("依赖事件收入后无法读取账户余额：" + reason);
		Assert(balanceAfterDependentIncome == balanceAfterFirstTick + 7_000_000
			&& resumedWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 2
			&& resumedWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions
				.Single(item => item.EventId == dependentIncomeEvent.Id).Status
			== BudgetScenarioEventResolutionStatus.Completed,
			"恢复后的前序事件依赖必须只执行一次收入动作并记录其完成结果：" + reason);
		SavedGameState dependentIncomeSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(resumedWorld.ExportState()))
			?? throw new InvalidOperationException("依赖事件收入状态无法序列化。");
		SimulationWorld dependencyRestoredWorld = new(20261028, catalog);
		Assert(dependencyRestoredWorld.ImportState(dependentIncomeSave, out reason)
			&& dependencyRestoredWorld.ImportState(dependentIncomeSave, out reason)
			&& dependencyRestoredWorld.TryGetBudgetBalance(beneficiaryFaction, out long dependencyRestoredBalance, out reason)
			&& dependencyRestoredBalance == balanceAfterDependentIncome
			&& dependencyRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 2
			&& dependencyRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions
				.Single(item => item.EventId == dependentIncomeEvent.Id).Status == BudgetScenarioEventResolutionStatus.Completed,
			"已结算的依赖收入再次恢复不得重复入账，且保留前置事件与动作结果：" + reason);
		dependencyRestoredWorld.Update(0.95);
		Assert(dependencyRestoredWorld.TryGetBudgetBalance(beneficiaryFaction, out long secondBalance, out reason)
			&& secondBalance == balanceAfterFirstTick + 12_000_000
			&& dependencyRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 3
			&& dependencyRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions
				.Single(item => item.EventId == recurringEvent.Id && item.OccurrenceIndex == 2).Status
			== BudgetScenarioEventResolutionStatus.Completed,
			"存档恢复后源事件的后续周期应只入账一次，且不得重放已完成的依赖收入：" + reason);
	}

	private static void RunScenarioMissionTaskIncomeTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r877-mission-task-income-scenarios");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r877-task-income", "R877 航路完成收入", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"任务完成收入关必须从正式 Core 防御预设建立隔离草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		const string taskId = "starter.attacker.approach";
		const string actorRequestId = "starter-hostile-aircraft";
		List<BudgetScenarioInitialAiTask> initialTasks = session.GetInitialAiTasks().ToList();
		BudgetScenarioInitialAiTask task = initialTasks.Single(item => item.Id == taskId);
		BudgetScenarioInitialAsset actor = session.GetInitialAssets()
			.Single(item => item.RequestId == actorRequestId);
		task.WaypointXKm = actor.XKm;
		task.WaypointYKm = actor.YKm;
		Assert(session.TryReplaceInitialAiTasks(initialTasks, out reason),
			"任务完成收入测试必须通过现有作者事务把目标设为初始位置：" + reason);
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗体必须加载航路完成触发任务：" + reason);
			Assert(form.ApplyIncomeEventForSelfTest("r877.income-after-task", session.PlayerFaction,
				3_000_000, maximumOccurrences: 1, repeatIntervalSeconds: 0.0,
				BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted, null, taskId, out reason),
				"作者窗必须通过任务完成条件绑定收入动作：" + reason);
		}
		BudgetScenarioReinforcementEvent authoredEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == "r877.income-after-task");
		Assert(authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
			&& authoredEvent.TriggerAssetRequestId == actorRequestId
			&& authoredEvent.TriggerMissionTaskId == taskId
			&& authoredEvent.Faction == Faction.Attacker
			&& authoredEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.GrantBudgetIncome
			&& authoredEvent.Actions.Single().BudgetIncomeAmountUsd == 3_000_000,
			"作者事件必须保留真实航路任务身份、阵营和原始收入金额。");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"任务完成收入必须通过正式包发布验证：" + reason);
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null
			&& library.TryResolve(identity!, out BudgetScenarioPackageEntry? entry)
			&& entry?.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEvent.Id)
				is BudgetScenarioReinforcementEvent reopenedEvent
			&& reopenedEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
			&& reopenedEvent.TriggerAssetRequestId == actorRequestId
			&& reopenedEvent.TriggerMissionTaskId == taskId,
			"发布包重开后必须保留精确任务完成触发身份：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(identity!.Id, catalog, null, library,
			out SimulationWorld? createdWorld, out reason) && createdWorld is not null,
			"正式Core工厂必须能消费发布的任务完成收入包：" + reason);
		SimulationWorld world = createdWorld!;
		int actorUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == actorRequestId)
			.Units.Single().UnitId;
		Assert(world.TryGetBudgetBalance(session.PlayerFaction, out long initialBalance, out reason)
			&& world.StartFreeBattle(out reason),
			"任务完成收入关必须从正式预算部署阶段进入战斗：" + reason);
		world.Update(0.05);
		SavedUnitState actorAfterTaskStep = world.ExportState().Units.Single(item => item.Id == actorUnitId);
		Assert(actorAfterTaskStep.MissionTask is { TaskId: taskId, Status: UnitMissionTaskStatus.Completed }
			&& world.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0
			&& world.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Income),
			"Core航路任务刚完成的固定步仍不得抢先入账；事件评估遵循后续固定步顺序。");
		SavedGameState pendingTriggerSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("待处理任务完成收入状态无法序列化。");
		SimulationWorld resumedWorld = new(20261029, catalog);
		Assert(resumedWorld.ImportState(pendingTriggerSave, out reason)
			&& resumedWorld.ImportState(pendingTriggerSave, out reason)
			&& resumedWorld.TryGetBudgetBalance(session.PlayerFaction, out long resumedInitialBalance, out reason)
			&& resumedInitialBalance == initialBalance
			&& resumedWorld.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Income),
			"任务完成但事件未结算的中间存档恢复不得提前入账：" + reason);
		resumedWorld.Update(0.05);
		Assert(resumedWorld.TryGetBudgetBalance(session.PlayerFaction, out long afterIncomeBalance, out reason)
			&& afterIncomeBalance == initialBalance + 3_000_000
			&& resumedWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& resumedWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Single(item => item.EventId == authoredEvent.Id)
				.Status == BudgetScenarioEventResolutionStatus.Completed,
			"恢复后的已完成任务必须只生成一笔收入账本事务并保留事件结果：" + reason);
		SavedGameState completedSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(resumedWorld.ExportState()))
			?? throw new InvalidOperationException("已结算任务完成收入状态无法序列化。");
		SimulationWorld completedRestoredWorld = new(20261029, catalog);
		Assert(completedRestoredWorld.ImportState(completedSave, out reason)
			&& completedRestoredWorld.ImportState(completedSave, out reason),
			"已结算任务完成收入存档必须可重复导入：" + reason);
		completedRestoredWorld.Update(0.5);
		Assert(completedRestoredWorld.TryGetBudgetBalance(session.PlayerFaction, out long finalBalance, out reason)
			&& finalBalance == initialBalance + 3_000_000
			&& completedRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& completedRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Single(item => item.EventId == authoredEvent.Id)
				.Status == BudgetScenarioEventResolutionStatus.Completed,
			"任务收入完成后再次恢复并推进时间不得重放动作或追加收入：" + reason);
		Console.WriteLine("BUDGET-SCENARIO-MISSION-TASK-INCOME: authoring/publish/reopen/formal-factory/pending-save/restore/fixed-step/exactly-once=PASS");
	}

	private static void RunScenarioMissionTaskReinforcementTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r879-mission-task-reinforcement-scenarios");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r879-task-reinforcement", "R879 航路完成付费增援", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"任务完成付费增援关必须从正式 Core 防御预设建立隔离草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		const string taskId = "starter.attacker.approach";
		const string actorRequestId = "starter-hostile-aircraft";
		const string airportRequestId = "starter-attacker-airport";
		const string aircraftDefinitionId = "su34";
		List<BudgetScenarioInitialAiTask> tasks = session.GetInitialAiTasks().ToList();
		BudgetScenarioInitialAiTask task = tasks.Single(item => item.Id == taskId);
		BudgetScenarioInitialAsset actor = session.GetInitialAssets()
			.Single(item => item.RequestId == actorRequestId);
		task.WaypointXKm = actor.XKm;
		task.WaypointYKm = actor.YKm;
		Assert(session.TryReplaceInitialAiTasks(tasks, out reason),
			"付费增援触发任务必须经现有Core AI任务作者事务设置：" + reason);
		const string eventId = "r879.reinforcement-after-task";
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗必须加载可完成任务与授权机场：" + reason);
			Assert(form.ApplyMissionTaskAircraftReinforcementForSelfTest(eventId,
				airportRequestId, aircraftDefinitionId, taskId, out reason),
				"生产作者窗必须提交与任务同阵营的付费飞机增援动作：" + reason);
		}
		BudgetScenarioReinforcementEvent authoredEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == eventId);
		Assert(authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
			&& authoredEvent.TriggerAssetRequestId == actorRequestId
			&& authoredEvent.TriggerMissionTaskId == taskId
			&& authoredEvent.Faction == Faction.Attacker
			&& authoredEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.AircraftReinforcement
			&& authoredEvent.Actions.Single().EntryAirportAssetRequestId == airportRequestId
			&& authoredEvent.Actions.Single().AircraftDefinitionId == aircraftDefinitionId,
			"作者事件必须保留任务、同阵营机场与增援单位的正式身份。");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"任务完成付费增援必须通过正式包发布验证：" + reason);
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null
			&& library.TryResolve(identity!, out BudgetScenarioPackageEntry? entry)
			&& entry?.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == eventId)
				is BudgetScenarioReinforcementEvent reopenedEvent
			&& reopenedEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
			&& reopenedEvent.TriggerAssetRequestId == actorRequestId
			&& reopenedEvent.TriggerMissionTaskId == taskId
			&& reopenedEvent.Actions.Single().EntryAirportAssetRequestId == airportRequestId
			&& reopenedEvent.Actions.Single().AircraftDefinitionId == aircraftDefinitionId,
			"发布包重开后必须保持任务触发与机场付费增援依赖：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(identity!.Id, catalog, null, library,
			out SimulationWorld? createdWorld, out reason) && createdWorld is not null,
			"正式Core工厂必须能消费发布的任务触发增援包：" + reason);
		SimulationWorld world = createdWorld!;
		int actorUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == actorRequestId)
			.Units.Single().UnitId;
		int airportUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == airportRequestId)
			.Units.Single().UnitId;
		Assert(world.TryGetBudgetBalance(Faction.Attacker, out long initialBalance, out reason)
			&& world.StartFreeBattle(out reason),
			"任务完成付费增援必须从正式预算部署状态进入战斗：" + reason);
		world.Update(0.05);
		SavedUnitState actorAfterTaskStep = world.ExportState().Units.Single(item => item.Id == actorUnitId);
		Assert(actorAfterTaskStep.MissionTask is { TaskId: taskId, Status: UnitMissionTaskStatus.Completed }
			&& world.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0
			&& world.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Purchase),
			"任务完成所在固定步不得抢先扣款或生成增援，事件仍应等待后续固定步。");
		SavedGameState pendingTriggerSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("付费增援任务触发待处理状态无法序列化。");
		SimulationWorld resumedWorld = new(20261029, catalog);
		Assert(resumedWorld.ImportState(pendingTriggerSave, out reason)
			&& resumedWorld.ImportState(pendingTriggerSave, out reason)
			&& resumedWorld.TryGetBudgetBalance(Faction.Attacker, out long resumedInitialBalance, out reason)
			&& resumedInitialBalance == initialBalance
			&& resumedWorld.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Purchase)
			&& resumedWorld.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0,
			"任务完成但事件未结算的恢复不得提前扣款、重复导入或生成飞机：" + reason);
		resumedWorld.Update(0.05);
		string expectedPurchaseRequestId = "scenario-reinforcement." + eventId;
		BudgetLedgerEntry reinforcementPurchase = resumedWorld.GetBudgetLedgerSnapshot()
			.Single(item => item.RequestId == expectedPurchaseRequestId);
		long afterPurchaseBalance = -1;
		Assert(reinforcementPurchase.Kind == BudgetLedgerEntryKind.Purchase
			&& reinforcementPurchase.Faction == Faction.Attacker
			&& reinforcementPurchase.AmountUsd > 0
			&& reinforcementPurchase.Units.Single().DefinitionId == aircraftDefinitionId
			&& resumedWorld.TryGetBudgetBalance(Faction.Attacker, out afterPurchaseBalance, out reason)
			&& afterPurchaseBalance == initialBalance - reinforcementPurchase.AmountUsd
			&& resumedWorld.GetUnit(reinforcementPurchase.Units.Single().UnitId) is Unit reinforcedAircraft
			&& reinforcedAircraft.Faction == Faction.Attacker
			&& reinforcedAircraft.Definition.Id == aircraftDefinitionId
			&& resumedWorld.GetUnit(airportUnitId)?.Definition.Kind == UnitKind.Airport
			&& resumedWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Single(item => item.EventId == eventId)
				is BudgetScenarioEventResolution { Status: BudgetScenarioEventResolutionStatus.Completed }
			&& resumedWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Single(item => item.EventId == eventId)
				.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed,
			"恢复后的任务完成必须生成一次正式付费采购、消耗对应阵营预算并保存成功结果：" + reason);
		SavedGameState completedSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(resumedWorld.ExportState()))
			?? throw new InvalidOperationException("付费增援事件完成状态无法序列化。");
		SimulationWorld completedRestoredWorld = new(20261029, catalog);
		Assert(completedRestoredWorld.ImportState(completedSave, out reason)
			&& completedRestoredWorld.ImportState(completedSave, out reason),
			"已经购买的任务触发增援状态必须允许重复恢复：" + reason);
		completedRestoredWorld.Update(0.5);
		Assert(completedRestoredWorld.TryGetBudgetBalance(Faction.Attacker, out long finalBalance, out reason)
			&& finalBalance == afterPurchaseBalance
			&& completedRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Purchase) == 1
			&& completedRestoredWorld.GetBudgetLedgerSnapshot().Single(item => item.RequestId == expectedPurchaseRequestId)
				.Units.Single().DefinitionId == aircraftDefinitionId
			&& completedRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions
				.Single(item => item.EventId == eventId).Status == BudgetScenarioEventResolutionStatus.Completed,
			"恢复已完成增援后继续推进不得重复扣款、生成单位或重放事件动作：" + reason);
		Console.WriteLine("BUDGET-SCENARIO-MISSION-TASK-REINFORCEMENT: authoring/publish/reopen/formal-factory/pending-save/restore/fixed-step/paid-purchase/exactly-once=PASS");
	}

	private static void RunScenarioEventCompletedReinforcementTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r880-event-completed-reinforcement-scenarios");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r880-event-reinforcement", "R880 前序事件付费增援", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"前序事件付费增援关必须从正式 Core 防御预设建立隔离草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		const string sourceEventId = "r880.source-income";
		const string reinforcementEventId = "r880.reinforcement-after-event";
		const string airportRequestId = "starter-attacker-airport";
		const string aircraftDefinitionId = "su34";
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗必须加载前序事件、机场和动作选择：" + reason);
			Assert(form.ApplyIncomeEventForSelfTest(sourceEventId, session.PlayerFaction,
				3_000_000, maximumOccurrences: 1, repeatIntervalSeconds: 0.0, out reason),
				"正式作者窗必须创建可执行的前置收入事件：" + reason);
			Assert(form.ApplyEventCompletedAircraftReinforcementForSelfTest(reinforcementEventId,
				airportRequestId, aircraftDefinitionId, sourceEventId, out reason),
				"正式作者窗必须绑定同阵营前序事件与付费机场增援：" + reason);
		}
		BudgetScenarioReinforcementEvent sourceEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == sourceEventId);
		BudgetScenarioReinforcementEvent reinforcementEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == reinforcementEventId);
		Assert(sourceEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.SimulationTime
			&& sourceEvent.TriggerAtSimulationSeconds == 1.0
			&& sourceEvent.Faction == Faction.Attacker
			&& sourceEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.GrantBudgetIncome
			&& reinforcementEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
			&& reinforcementEvent.TriggerEventId == sourceEventId
			&& reinforcementEvent.Faction == Faction.Attacker
			&& reinforcementEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.AircraftReinforcement
			&& reinforcementEvent.Actions.Single().EntryAirportAssetRequestId == airportRequestId
			&& reinforcementEvent.Actions.Single().AircraftDefinitionId == aircraftDefinitionId,
			"同阵营事件链必须保存前置时间事件、依赖身份和机场采购动作。");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"前序事件付费增援必须通过正式包发布验证：" + reason);
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null
			&& library.TryResolve(identity!, out BudgetScenarioPackageEntry? entry)
			&& entry?.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == reinforcementEventId)
				is BudgetScenarioReinforcementEvent reopenedEvent
			&& reopenedEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
			&& reopenedEvent.TriggerEventId == sourceEventId
			&& reopenedEvent.Actions.Single().EntryAirportAssetRequestId == airportRequestId,
			"发布包重开后必须保留前序事件成功与机场增援依赖：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(identity!.Id, catalog, null, library,
			out SimulationWorld? createdWorld, out reason) && createdWorld is not null,
			"正式Core工厂必须能消费发布的前序事件增援包：" + reason);
		SimulationWorld world = createdWorld!;
		long initialDefenderBalance = -1;
		long initialAttackerBalance = -1;
		Assert(world.TryGetBudgetBalance(Faction.Defender, out initialDefenderBalance, out reason)
			&& world.TryGetBudgetBalance(Faction.Attacker, out initialAttackerBalance, out reason)
			&& world.StartFreeBattle(out reason),
			"前序事件付费增援必须从正式预算部署状态进入战斗：" + reason);
		world.Update(0.5);
		Assert(world.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0
			&& world.GetBudgetLedgerSnapshot().All(item => item.Kind is not (BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.Income)),
			"源事件时刻未到时，依赖事件不得提前执行或购买增援。");
		SavedGameState beforeSourceEventSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("前置事件触发前的预算状态无法序列化。");
		SimulationWorld resumedWorld = new(20261029, catalog);
		Assert(resumedWorld.ImportState(beforeSourceEventSave, out reason)
			&& resumedWorld.ImportState(beforeSourceEventSave, out reason)
			&& resumedWorld.TryGetBudgetBalance(Faction.Defender, out long resumedDefenderBalance, out reason)
			&& resumedDefenderBalance == initialDefenderBalance
			&& resumedWorld.TryGetBudgetBalance(Faction.Attacker, out long resumedAttackerBalance, out reason)
			&& resumedAttackerBalance == initialAttackerBalance
			&& resumedWorld.GetBudgetLedgerSnapshot().All(item => item.Kind is not (BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.Income)),
			"前置事件未完成時重複恢復必須保留雙方餘額且不執行依賴動作：" + reason);
		for (int tick = 0; tick < 40
			&& resumedWorld.ExportState().BudgetMatch?.ReinforcementEventResolutions
				.All(item => item.EventId != reinforcementEventId) == true; tick++)
			resumedWorld.Update(0.05);
		IReadOnlyList<BudgetScenarioEventResolution> resolutions =
			resumedWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions;
		BudgetLedgerEntry sourceIncome = resumedWorld.GetBudgetLedgerSnapshot()
			.Single(item => item.Kind == BudgetLedgerEntryKind.Income && item.Faction == Faction.Defender);
		string expectedPurchaseRequestId = "scenario-reinforcement." + reinforcementEventId;
		BudgetLedgerEntry reinforcementPurchase = resumedWorld.GetBudgetLedgerSnapshot()
			.Single(item => item.RequestId == expectedPurchaseRequestId);
		long afterPurchaseBalance = -1;
		Assert(resolutions.Single(item => item.EventId == sourceEventId)
			.Status == BudgetScenarioEventResolutionStatus.Completed
			&& resolutions.Single(item => item.EventId == reinforcementEventId)
				is BudgetScenarioEventResolution { Status: BudgetScenarioEventResolutionStatus.Completed }
			&& resolutions.Single(item => item.EventId == reinforcementEventId)
				.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed
			&& sourceIncome.AmountUsd == 3_000_000
			&& reinforcementPurchase.Kind == BudgetLedgerEntryKind.Purchase
			&& reinforcementPurchase.Faction == Faction.Attacker
			&& reinforcementPurchase.Units.Single().DefinitionId == aircraftDefinitionId
			&& resumedWorld.TryGetBudgetBalance(Faction.Defender, out long defenderBalance, out reason)
			&& defenderBalance == initialDefenderBalance + 3_000_000
			&& resumedWorld.TryGetBudgetBalance(Faction.Attacker, out afterPurchaseBalance, out reason)
			&& afterPurchaseBalance == initialAttackerBalance - reinforcementPurchase.AmountUsd,
			"前置事件成功后后继事件必须执行一次真实机场采购，并分别提交正确收入/支出账本：" + reason);
		SavedGameState completedSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(resumedWorld.ExportState()))
			?? throw new InvalidOperationException("前序事件与付费增援完成态无法序列化。");
		SimulationWorld completedRestoredWorld = new(20261029, catalog);
		Assert(completedRestoredWorld.ImportState(completedSave, out reason)
			&& completedRestoredWorld.ImportState(completedSave, out reason),
			"完成的事件依赖和对应购买流水必须支持重复恢复：" + reason);
		completedRestoredWorld.Update(0.5);
		Assert(completedRestoredWorld.TryGetBudgetBalance(Faction.Defender, out long finalDefenderBalance, out reason)
			&& finalDefenderBalance == initialDefenderBalance + sourceIncome.AmountUsd
			&& completedRestoredWorld.TryGetBudgetBalance(Faction.Attacker, out long finalAttackerBalance, out reason)
			&& finalAttackerBalance == afterPurchaseBalance
			&& completedRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& completedRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Purchase) == 1
			&& completedRestoredWorld.GetBudgetLedgerSnapshot().Single(item => item.RequestId == expectedPurchaseRequestId)
				.Units.Single().DefinitionId == aircraftDefinitionId
			&& completedRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Count == 2,
			"恢复完整事件链后推进不得再次发放收入、扣款或生成增援：" + reason);
		Console.WriteLine("BUDGET-SCENARIO-EVENT-COMPLETED-REINFORCEMENT: authoring/publish/reopen/formal-factory/source-order/pending-save/restore/paid-purchase/exactly-once=PASS");
	}

	private static void RunScenarioDestroyedAssetIncomeTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r878-destroyed-asset-income-scenarios");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r878-destroyed-asset-income", "R878 初始资产摧毁收入", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"初始资产摧毁收入关必须从正式 Core 防御预设建立隔离草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		const string targetRequestId = "starter-hostile-aircraft";
		const string interceptorRequestId = "r878-defender-interceptor";
		List<BudgetScenarioInitialAsset> initialAssets = session.GetInitialAssets().ToList();
		BudgetScenarioInitialAsset target = initialAssets.Single(item => item.RequestId == targetRequestId);
		target.XKm = 190.0;
		target.YKm = 105.0;
		target.InitialHealthFraction = 0.2;
		initialAssets.Add(new BudgetScenarioInitialAsset
		{
			RequestId = interceptorRequestId,
			Kind = BudgetScenarioAssetKind.ScenarioGrant,
			DefinitionId = "f16c",
			Faction = Faction.Defender,
			XKm = 170.0,
			YKm = 105.0,
			InitialAutoControlEnabled = false,
			InitialLoadout = [new LoadoutEntry("amraam", 6), new LoadoutEntry("aim9x", 2)]
		});
		Assert(session.TryReplaceInitialAssets(initialAssets, out reason),
			"被摧毁目标和拦截机必须经过正式初始资产事务与Core校验：" + reason);
		List<BudgetScenarioInitialAiTask> tasks = session.GetInitialAiTasks().ToList();
		BudgetScenarioInitialAiTask task = tasks.Single(item => item.UnitAssetRequestId == targetRequestId);
		task.WaypointXKm = target.XKm;
		task.WaypointYKm = target.YKm;
		Assert(session.TryReplaceInitialAiTasks(tasks, out reason),
			"目标保持在战术拦截范围内必须经正式AI任务作者事务完成：" + reason);
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗必须加载资产摧毁触发选项：" + reason);
			Assert(form.ApplyIncomeEventForSelfTest("r878.income-after-destruction", session.PlayerFaction,
				3_000_000, maximumOccurrences: 1, repeatIntervalSeconds: 0.0,
				BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed, null, null, targetRequestId, out reason),
				"作者窗必须通过初始资产摧毁触发绑定收入动作：" + reason);
		}
		BudgetScenarioReinforcementEvent authoredEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == "r878.income-after-destruction");
		Assert(authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
			&& authoredEvent.TriggerAssetRequestId == targetRequestId
			&& authoredEvent.Faction == Faction.Attacker
			&& authoredEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.GrantBudgetIncome
			&& authoredEvent.Actions.Single().BudgetIncomeFaction == Faction.Defender
			&& authoredEvent.Actions.Single().BudgetIncomeAmountUsd == 3_000_000,
			"作者事件必须保留被毁初始授予资产的稳定ID、执行方和原始收入金额。");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"初始资产摧毁收入必须通过正式包发布验证：" + reason);
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null
			&& library.TryResolve(identity!, out BudgetScenarioPackageEntry? entry)
			&& entry?.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == authoredEvent.Id)
				is BudgetScenarioReinforcementEvent reopenedEvent
			&& reopenedEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
			&& reopenedEvent.TriggerAssetRequestId == targetRequestId,
			"发布包重开后必须保留精确的被毁资产触发身份：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(identity!.Id, catalog, null, library,
			out SimulationWorld? createdWorld, out reason) && createdWorld is not null,
			"正式Core工厂必须能消费发布的资产摧毁收入包：" + reason);
		SimulationWorld world = createdWorld!;
		int targetUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == targetRequestId)
			.Units.Single().UnitId;
		int interceptorUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == interceptorRequestId)
			.Units.Single().UnitId;
		Unit hostileTarget = world.GetUnit(targetUnitId)!;
		Unit defenderInterceptor = world.GetUnit(interceptorUnitId)!;
		Assert(world.TryGetBudgetBalance(session.PlayerFaction, out long initialBalance, out reason)
			&& world.StartFreeBattle(out reason),
			"资产摧毁收入关必须从正式预算部署阶段进入战斗：" + reason);
		world.Update(0.05);
		Assert(hostileTarget.IsAlive
			&& world.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Income)
			&& world.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0,
			"目标仍存活时资产摧毁事件不得提前结算或发放收入。");
		int firedAmraams = 0;
		List<Projectile> firedProjectiles = new();
		bool targetSelected = false;
		bool radarLockRequested = false;
		string lastFireRejection = "尚未获得本机雷达航迹。";
		for (int tick = 0; tick < 6000 && hostileTarget.IsAlive; tick++)
		{
			world.Update(0.05);
			bool hasOwnshipRadarTrack = world.GetTacticalTracks(defenderInterceptor).Any(track =>
				track.EntityId == hostileTarget.TacticalEntityId
				&& track.Sources.HasFlag(TacticalTrackSource.Radar));
			if (hasOwnshipRadarTrack && !targetSelected)
			{
				Assert(world.SetManualTarget(defenderInterceptor, hostileTarget, out reason), reason);
				targetSelected = true;
			}
			if (hasOwnshipRadarTrack && targetSelected && !radarLockRequested)
			{
				Assert(world.TryAcquireRadarLock(defenderInterceptor, hostileTarget, out reason), reason);
				radarLockRequested = true;
			}
			bool hasReadyAmraam = defenderInterceptor.Loadout.Any(mounted =>
				mounted.Definition.Id == "amraam" && mounted.RemainingCount > 0);
			if (hasOwnshipRadarTrack && targetSelected && radarLockRequested
				&& defenderInterceptor.RadarLockStage == RadarLockStage.Locked
				&& defenderInterceptor.RadarLockTargetId == hostileTarget.Id
				&& hasReadyAmraam && defenderInterceptor.CooldownSeconds <= 0.05
				&& world.CommandFire(defenderInterceptor, hostileTarget, "amraam", out lastFireRejection))
			{
				firedAmraams++;
				Projectile launched = world.Projectiles.Last();
				Assert(launched.SourceUnitId == defenderInterceptor.Id
					&& launched.TargetUnitId == hostileTarget.Id
					&& launched.Weapon.Id == "amraam",
					"自动化回归中的玩家火控命令必须生成指向稳定敌方目标的真实弹体。");
				firedProjectiles.Add(launched);
			}
		}
		Projectile? lethalAmraam = firedProjectiles.LastOrDefault(projectile =>
			projectile.SourceUnitId == defenderInterceptor.Id
			&& projectile.TargetUnitId == hostileTarget.Id
			&& projectile.Weapon.Id == "amraam"
			&& projectile.TerminalReason == "proximity_hit");
		Assert(firedAmraams > 0 && lethalAmraam is not null && !hostileTarget.IsAlive,
			$"收入触发源必须由真实AIM-120近炸命中摧毁；发射数={firedAmraams}，末次拒绝={lastFireRejection}，目标生命={hostileTarget.HitPoints:0.##}/{hostileTarget.MaxHitPoints:0.##}，终态={string.Join(",", firedProjectiles.Select(projectile => projectile.TerminalReason))}。");
		for (int tick = 0; tick < 2
			&& world.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Income); tick++)
			world.Update(0.05);
		Assert(world.TryGetBudgetBalance(session.PlayerFaction, out long incomeBalance, out reason)
			&& incomeBalance == initialBalance + 3_000_000
			&& world.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& world.ExportState().BudgetMatch!.ReinforcementEventResolutions.Single(item => item.EventId == authoredEvent.Id)
				.Status == BudgetScenarioEventResolutionStatus.Completed,
			"真实初始资产摧毁后，Core必须在合法固定步只发放一次收入：" + reason);
		SavedGameState completedSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("初始资产摧毁收入完成态无法序列化。");
		SimulationWorld restoredWorld = new(20261029, catalog);
		Assert(restoredWorld.ImportState(completedSave, out reason)
			&& restoredWorld.ImportState(completedSave, out reason),
			"资产摧毁收入完成态必须支持重复恢复：" + reason);
		restoredWorld.Update(0.5);
		Assert(restoredWorld.TryGetBudgetBalance(session.PlayerFaction, out long restoredBalance, out reason)
			&& restoredBalance == initialBalance + 3_000_000
			&& restoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& restoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Single(item => item.EventId == authoredEvent.Id)
				.Status == BudgetScenarioEventResolutionStatus.Completed,
			"恢复已结算的资产摧毁收入后推进时间不得重放动作或追加账本：" + reason);
		Console.WriteLine($"BUDGET-SCENARIO-DESTROYED-ASSET-INCOME: authoring/publish/reopen/formal-factory/radar-track/lock/amraams={firedAmraams}/lethal={lethalAmraam!.TerminalReason}/actual-destruction/fixed-step/exactly-once-save-restore=PASS");
	}

	private static void RunScenarioDestroyedAssetAiTaskAssignmentTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r881-destroyed-asset-task-scenarios");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r881-destroyed-asset-task", "R881 初始资产摧毁 AI 改派", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"初始资产摧毁 AI 改派关必须从正式 Core 防御预设建立隔离草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		const string triggerAssetRequestId = "starter-hostile-aircraft";
		const string interceptorRequestId = "r881-defender-interceptor";
		const string actorRequestId = "r881-attacker-wingman";
		const string initialTaskId = "r881.wingman.initial";
		const string eventTaskId = "r881.wingman.after-destruction";
		const string eventId = "r881.retask-after-destruction";
		const double eventWaypointXKm = 120.0;
		const double eventWaypointYKm = 180.0;
		List<BudgetScenarioInitialAsset> initialAssets = session.GetInitialAssets().ToList();
		BudgetScenarioInitialAsset triggerAsset = initialAssets.Single(item => item.RequestId == triggerAssetRequestId);
		triggerAsset.XKm = 190.0;
		triggerAsset.YKm = 105.0;
		triggerAsset.InitialHealthFraction = 0.2;
		initialAssets.Add(new BudgetScenarioInitialAsset
		{
			RequestId = interceptorRequestId,
			Kind = BudgetScenarioAssetKind.ScenarioGrant,
			DefinitionId = "f16c",
			Faction = Faction.Defender,
			XKm = 170.0,
			YKm = 105.0,
			InitialAutoControlEnabled = false,
			InitialLoadout = [new LoadoutEntry("amraam", 6), new LoadoutEntry("aim9x", 2)]
		});
		initialAssets.Add(new BudgetScenarioInitialAsset
		{
			RequestId = actorRequestId,
			Kind = BudgetScenarioAssetKind.ScenarioGrant,
			DefinitionId = "su34",
			Faction = Faction.Attacker,
			XKm = 220.0,
			YKm = 145.0
		});
		Assert(session.TryReplaceInitialAssets(initialAssets, out reason),
			"摧毁触发目标、拦截机和独立改派对象必须经正式初始资产事务与Core校验：" + reason);
		List<BudgetScenarioInitialAiTask> tasks = session.GetInitialAiTasks().ToList();
		BudgetScenarioInitialAiTask triggerTask = tasks.Single(item => item.UnitAssetRequestId == triggerAssetRequestId);
		triggerTask.WaypointXKm = triggerAsset.XKm;
		triggerTask.WaypointYKm = triggerAsset.YKm;
		tasks.Add(new BudgetScenarioInitialAiTask
		{
			Id = initialTaskId,
			UnitAssetRequestId = actorRequestId,
			Kind = UnitMissionTaskKind.MoveToWaypoint,
			WaypointXKm = 270.0,
			WaypointYKm = 170.0
		});
		Assert(session.TryReplaceInitialAiTasks(tasks, out reason)
			&& session.GetWaypointEventActors().Any(option => option.RequestId == actorRequestId),
			"事件改派对象必须通过Core初始任务作者事务配置为可选的敌方自动控制AI单位：" + reason);
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗必须加载初始资产摧毁触发资产与可改派AI对象：" + reason);
			Assert(form.ApplyDestroyedAssetAiTaskEventForSelfTest(eventId, triggerAssetRequestId,
				actorRequestId, eventTaskId, eventWaypointXKm, eventWaypointYKm, out reason),
				"正式作者控件必须创建初始资产摧毁触发的AI航点改派：" + reason);
		}
		BudgetScenarioReinforcementEvent authoredEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == eventId);
		BudgetScenarioEventAction authoredAction = authoredEvent.Actions.Single();
		Assert(authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
			&& authoredEvent.TriggerAssetRequestId == triggerAssetRequestId
			&& authoredEvent.Faction == Faction.Attacker
			&& authoredAction.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
			&& authoredAction.TargetAssetRequestId == actorRequestId
			&& authoredAction.MissionTaskId == eventTaskId
			&& authoredAction.MissionTaskKind == UnitMissionTaskKind.MoveToWaypoint
			&& authoredAction.MissionTaskWaypointXKm == eventWaypointXKm
			&& authoredAction.MissionTaskWaypointYKm == eventWaypointYKm,
			"作者事件必须区分被摧毁的触发资产与存活的同阵营改派单位，并保留完整任务字段。");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"初始资产摧毁 AI 改派必须经过正式不可变关卡包发布：" + reason);
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null
			&& library.TryResolve(identity!, out BudgetScenarioPackageEntry? entry)
			&& entry?.CreateTemplateCopy().Rules.ReinforcementEvents.Single(item => item.Id == eventId)
				is BudgetScenarioReinforcementEvent reopenedEvent
			&& reopenedEvent.TriggerAssetRequestId == triggerAssetRequestId
			&& reopenedEvent.Actions.Single().TargetAssetRequestId == actorRequestId
			&& reopenedEvent.Actions.Single().MissionTaskId == eventTaskId
			&& reopenedEvent.Actions.Single().MissionTaskWaypointXKm == eventWaypointXKm,
			"发布包重开后必须保留摧毁触发、改派对象和航点任务字段：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(identity!.Id, catalog, null, library,
			out SimulationWorld? createdWorld, out reason) && createdWorld is not null,
			"正式Core工厂必须消费已发布的资产摧毁改派关卡：" + reason);
		SimulationWorld world = createdWorld!;
		int triggerUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == triggerAssetRequestId)
			.Units.Single().UnitId;
		int interceptorUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == interceptorRequestId)
			.Units.Single().UnitId;
		int actorUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == actorRequestId)
			.Units.Single().UnitId;
		Unit hostileTarget = world.GetUnit(triggerUnitId)!;
		Unit defenderInterceptor = world.GetUnit(interceptorUnitId)!;
		Assert(world.StartFreeBattle(out reason),
			"资产摧毁改派必须从正式预算部署状态进入战斗：" + reason);
		world.Update(0.05);
		SavedUnitState actorBeforeDestruction = world.ExportState().Units.Single(item => item.Id == actorUnitId);
		Assert(hostileTarget.IsAlive
			&& actorBeforeDestruction.MissionTask is { TaskId: initialTaskId, Status: UnitMissionTaskStatus.Active }
			&& world.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0,
			"触发资产仍存活时不得执行任务改派，独立AI对象应继续原活动任务。");
		int firedAmraams = 0;
		List<Projectile> firedProjectiles = new();
		bool targetSelected = false;
		bool radarLockRequested = false;
		string lastFireRejection = "尚未获得本机雷达航迹。";
		for (int tick = 0; tick < 6000 && hostileTarget.IsAlive; tick++)
		{
			world.Update(0.05);
			bool hasOwnshipRadarTrack = world.GetTacticalTracks(defenderInterceptor).Any(track =>
				track.EntityId == hostileTarget.TacticalEntityId
				&& track.Sources.HasFlag(TacticalTrackSource.Radar));
			if (hasOwnshipRadarTrack && !targetSelected)
			{
				Assert(world.SetManualTarget(defenderInterceptor, hostileTarget, out reason), reason);
				targetSelected = true;
			}
			if (hasOwnshipRadarTrack && targetSelected && !radarLockRequested)
			{
				Assert(world.TryAcquireRadarLock(defenderInterceptor, hostileTarget, out reason), reason);
				radarLockRequested = true;
			}
			bool hasReadyAmraam = defenderInterceptor.Loadout.Any(mounted =>
				mounted.Definition.Id == "amraam" && mounted.RemainingCount > 0);
			if (hasOwnshipRadarTrack && targetSelected && radarLockRequested
				&& defenderInterceptor.RadarLockStage == RadarLockStage.Locked
				&& defenderInterceptor.RadarLockTargetId == hostileTarget.Id
				&& hasReadyAmraam && defenderInterceptor.CooldownSeconds <= 0.05
				&& world.CommandFire(defenderInterceptor, hostileTarget, "amraam", out lastFireRejection))
			{
				firedAmraams++;
				Projectile launched = world.Projectiles.Last();
				Assert(launched.SourceUnitId == defenderInterceptor.Id
					&& launched.TargetUnitId == hostileTarget.Id
					&& launched.Weapon.Id == "amraam",
					"事件触发前的实际拦截必须由本机火控生成指向稳定目标的真实弹体。");
				firedProjectiles.Add(launched);
			}
		}
		Projectile? lethalAmraam = firedProjectiles.LastOrDefault(projectile =>
			projectile.SourceUnitId == defenderInterceptor.Id
			&& projectile.TargetUnitId == hostileTarget.Id
			&& projectile.Weapon.Id == "amraam"
			&& projectile.TerminalReason == "proximity_hit");
		Assert(firedAmraams > 0 && lethalAmraam is not null && !hostileTarget.IsAlive,
			$"AI改派触发必须来自真实AIM-120近炸摧毁；发射数={firedAmraams}，末次拒绝={lastFireRejection}，目标生命={hostileTarget.HitPoints:0.##}/{hostileTarget.MaxHitPoints:0.##}，终态={string.Join(",", firedProjectiles.Select(projectile => projectile.TerminalReason))}。");
		SavedGameState pendingTriggerSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("初始资产已摧毁、事件待调度的状态无法序列化。");
		SimulationWorld resumedWorld = new(20261029, catalog);
		Assert(resumedWorld.ImportState(pendingTriggerSave, out reason)
			&& resumedWorld.ImportState(pendingTriggerSave, out reason)
			&& resumedWorld.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0
			&& resumedWorld.ExportState().Units.Single(item => item.Id == actorUnitId).MissionTask
				is { TaskId: initialTaskId, Status: UnitMissionTaskStatus.Active },
			"恢复尚未进入下一固定步的触发状态不能提前改派任务或重复导入：" + reason);
		resumedWorld.Update(0.05);
		SavedUnitState reassignedActor = resumedWorld.ExportState().Units.Single(item => item.Id == actorUnitId);
		BudgetScenarioEventResolution completedResolution = resumedWorld.ExportState().BudgetMatch!
			.ReinforcementEventResolutions.Single(item => item.EventId == eventId);
		Assert(reassignedActor.MissionTask is { TaskId: eventTaskId, Kind: UnitMissionTaskKind.MoveToWaypoint,
			Status: UnitMissionTaskStatus.Active, WaypointXKm: eventWaypointXKm, WaypointYKm: eventWaypointYKm }
			&& completedResolution.Status == BudgetScenarioEventResolutionStatus.Completed
			&& completedResolution.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed
			&& resumedWorld.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Income),
			"实际摧毁后，Core必须在后续固定步以统一事件执行器将幸存AI对象改派到作者航点并保存完成结果：" + reason);
		SavedGameState completedSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(resumedWorld.ExportState()))
			?? throw new InvalidOperationException("摧毁触发 AI 改派完成状态无法序列化。");
		SimulationWorld completedRestoredWorld = new(20261029, catalog);
		Assert(completedRestoredWorld.ImportState(completedSave, out reason)
			&& completedRestoredWorld.ImportState(completedSave, out reason),
			"已完成的摧毁触发改派事件必须支持重复恢复：" + reason);
		completedRestoredWorld.Update(0.5);
		SavedUnitState restoredActor = completedRestoredWorld.ExportState().Units.Single(item => item.Id == actorUnitId);
		Assert(restoredActor.MissionTask is { TaskId: eventTaskId, Status: UnitMissionTaskStatus.Active }
			&& completedRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Count(item => item.EventId == eventId) == 1
			&& completedRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Single(item => item.EventId == eventId)
				.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed
			&& completedRestoredWorld.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Income),
			"恢复已完成事件并推进不得重复改派或生成无关预算流水：" + reason);
		Console.WriteLine($"BUDGET-SCENARIO-DESTROYED-ASSET-AI-TASK: authoring/publish/reopen/formal-factory/actual-interception/lethal={lethalAmraam!.TerminalReason}/pending-save-restore/fixed-step/task-reassignment/completed-save-restore/exactly-once=PASS");
	}

	private static void RunScenarioDestroyedAssetObjectiveCompletionTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r882-destroyed-objective-scenarios");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r882-destroyed-objective", "R882 初始资产摧毁完成目标", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"初始资产摧毁完成目标关必须从正式 Core 防御预设建立隔离草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		const string triggerAssetRequestId = "starter-hostile-aircraft";
		const string interceptorRequestId = "r882-defender-interceptor";
		const string eventId = "r882.complete-objective-after-destruction";
		const string objectiveId = "r882.attacker.event-objective";
		List<BudgetScenarioInitialAsset> initialAssets = session.GetInitialAssets().ToList();
		BudgetScenarioInitialAsset triggerAsset = initialAssets.Single(item => item.RequestId == triggerAssetRequestId);
		triggerAsset.XKm = 190.0;
		triggerAsset.YKm = 105.0;
		triggerAsset.InitialHealthFraction = 0.2;
		initialAssets.Add(new BudgetScenarioInitialAsset
		{
			RequestId = interceptorRequestId,
			Kind = BudgetScenarioAssetKind.ScenarioGrant,
			DefinitionId = "f16c",
			Faction = Faction.Defender,
			XKm = 170.0,
			YKm = 105.0,
			InitialAutoControlEnabled = false,
			InitialLoadout = [new LoadoutEntry("amraam", 6), new LoadoutEntry("aim9x", 2)]
		});
		Assert(session.TryReplaceInitialAssets(initialAssets, out reason),
			"目标、触发资产和拦截机必须通过正式初始资产作者事务：" + reason);
		List<BudgetScenarioInitialAiTask> tasks = session.GetInitialAiTasks().ToList();
		BudgetScenarioInitialAiTask targetTask = tasks.Single(item => item.UnitAssetRequestId == triggerAssetRequestId);
		targetTask.WaypointXKm = triggerAsset.XKm;
		targetTask.WaypointYKm = triggerAsset.YKm;
		Assert(session.TryReplaceInitialAiTasks(tasks, out reason),
			"触发资产的测试航点应在Core校验的初始AI任务中设置：" + reason);
		BudgetScenarioObjectiveSet[] objectiveSets =
		[
			new BudgetScenarioObjectiveSet
			{
				VictoryFaction = Faction.Attacker,
				CompletionMode = BudgetScenarioObjectiveCompletionMode.All,
				Conditions =
				[
					new BudgetScenarioObjective
					{
						Id = "r882.attacker.destroy-headquarters",
						Kind = BudgetScenarioObjectiveKind.DestroyAsset,
						AssetRequestId = "starter-headquarters"
					},
					new BudgetScenarioObjective
					{
						Id = objectiveId,
						Kind = BudgetScenarioObjectiveKind.EventTriggered
					}
				]
			},
			new BudgetScenarioObjectiveSet
			{
				VictoryFaction = Faction.Defender,
				CompletionMode = BudgetScenarioObjectiveCompletionMode.All,
				Conditions =
				[
					new BudgetScenarioObjective
					{
						Id = "r882.defender.protect-headquarters",
						Kind = BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime,
						AssetRequestId = "starter-headquarters",
						RequiredSimulationSeconds = 3600.0
					}
				]
			}
		];
		Assert(session.TryReplaceMissionObjectiveSets(objectiveSets, out reason),
			"事件目标必须与双方Core目标组一同经过正式作者校验：" + reason);
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗必须加载可由场景事件完成的目标：" + reason);
			Assert(form.ApplyObjectiveCompletionEventForSelfTest(eventId, objectiveId,
				BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed,
				triggerAssetRequestId, null, out reason),
				"生产作者控件必须将初始资产摧毁触发与同阵营事件目标完成动作绑定：" + reason);
		}
		BudgetScenarioReinforcementEvent authoredEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == eventId);
		Assert(authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
			&& authoredEvent.TriggerAssetRequestId == triggerAssetRequestId
			&& authoredEvent.Faction == Faction.Attacker
			&& authoredEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.CompleteMissionObjective
			&& authoredEvent.Actions.Single().TargetObjectiveId == objectiveId,
			"作者事件必须保留被毁资产、执行阵营和目标稳定ID的精确引用。");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"初始资产摧毁目标完成关必须通过Core包发布校验：" + reason);
		BudgetScenarioPackageEntry? resolvedEntry = null;
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null
			&& library.TryResolve(identity!, out resolvedEntry) && resolvedEntry is not null,
			"初始资产摧毁事件包必须能经正式目录重新打开：" + reason);
		BudgetScenarioTemplate reopenedTemplate = (resolvedEntry
			?? throw new InvalidOperationException("初始资产摧毁事件包重开未返回有效包身份。"))
			.CreateTemplateCopy();
		BudgetScenarioReinforcementEvent reopenedEvent = reopenedTemplate.Rules.ReinforcementEvents
			.Single(item => item.Id == eventId);
		Assert(reopenedTemplate.Rules.MissionObjectiveSets.SelectMany(set => set.Conditions)
				.Any(item => item.Id == objectiveId && item.Kind == BudgetScenarioObjectiveKind.EventTriggered)
			&& reopenedEvent.TriggerAssetRequestId == triggerAssetRequestId
			&& reopenedEvent.Actions.Single().TargetObjectiveId == objectiveId,
			"发布包重开后必须保留目标定义、摧毁触发和完成动作的稳定引用。");
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(identity!.Id, catalog, null, library,
			out SimulationWorld? createdWorld, out reason) && createdWorld is not null,
			"正式Core工厂必须消费已发布的事件目标场景：" + reason);
		SimulationWorld world = createdWorld!;
		int triggerUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == triggerAssetRequestId)
			.Units.Single().UnitId;
		int interceptorUnitId = world.GetBudgetLedgerSnapshot().Single(item => item.RequestId == interceptorRequestId)
			.Units.Single().UnitId;
		Unit hostileTarget = world.GetUnit(triggerUnitId)!;
		Unit defenderInterceptor = world.GetUnit(interceptorUnitId)!;
		Assert(world.StartFreeBattle(out reason),
			"摧毁触发目标完成事件必须从正式部署状态开始：" + reason);
		world.Update(0.05);
		Assert(hostileTarget.IsAlive
			&& world.GetBudgetScenarioObjectiveProgressSnapshot().Single(item => item.ObjectiveId == objectiveId).IsComplete == false
			&& world.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0,
			"触发资产仍存活时，Core不得提前执行事件或完成事件目标。");
		int firedAmraams = 0;
		List<Projectile> firedProjectiles = new();
		bool targetSelected = false;
		bool radarLockRequested = false;
		string lastFireRejection = "尚未获得本机雷达航迹。";
		for (int tick = 0; tick < 6000 && hostileTarget.IsAlive; tick++)
		{
			world.Update(0.05);
			bool hasOwnshipRadarTrack = world.GetTacticalTracks(defenderInterceptor).Any(track =>
				track.EntityId == hostileTarget.TacticalEntityId
				&& track.Sources.HasFlag(TacticalTrackSource.Radar));
			if (hasOwnshipRadarTrack && !targetSelected)
			{
				Assert(world.SetManualTarget(defenderInterceptor, hostileTarget, out reason), reason);
				targetSelected = true;
			}
			if (hasOwnshipRadarTrack && targetSelected && !radarLockRequested)
			{
				Assert(world.TryAcquireRadarLock(defenderInterceptor, hostileTarget, out reason), reason);
				radarLockRequested = true;
			}
			bool hasReadyAmraam = defenderInterceptor.Loadout.Any(mounted =>
				mounted.Definition.Id == "amraam" && mounted.RemainingCount > 0);
			if (hasOwnshipRadarTrack && targetSelected && radarLockRequested
				&& defenderInterceptor.RadarLockStage == RadarLockStage.Locked
				&& defenderInterceptor.RadarLockTargetId == hostileTarget.Id
				&& hasReadyAmraam && defenderInterceptor.CooldownSeconds <= 0.05
				&& world.CommandFire(defenderInterceptor, hostileTarget, "amraam", out lastFireRejection))
			{
				firedAmraams++;
				Projectile launched = world.Projectiles.Last();
				Assert(launched.SourceUnitId == defenderInterceptor.Id
					&& launched.TargetUnitId == hostileTarget.Id
					&& launched.Weapon.Id == "amraam",
					"本机实际火控必须生成指向触发目标的AIM-120弹体。");
				firedProjectiles.Add(launched);
			}
		}
		Projectile? lethalAmraam = firedProjectiles.LastOrDefault(projectile =>
			projectile.SourceUnitId == defenderInterceptor.Id
			&& projectile.TargetUnitId == hostileTarget.Id
			&& projectile.Weapon.Id == "amraam"
			&& projectile.TerminalReason == "proximity_hit");
		Assert(firedAmraams > 0 && lethalAmraam is not null && !hostileTarget.IsAlive,
			$"目标完成动作的前置必须是由真实AIM-120近炸摧毁；发射数={firedAmraams}，末次拒绝={lastFireRejection}，目标生命={hostileTarget.HitPoints:0.##}/{hostileTarget.MaxHitPoints:0.##}，终态={string.Join(",", firedProjectiles.Select(projectile => projectile.TerminalReason))}。");
		SavedGameState pendingTriggerSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("摧毁后待处理的目标完成触发状态无法序列化。");
		SimulationWorld resumedWorld = new(20261029, catalog);
		Assert(resumedWorld.ImportState(pendingTriggerSave, out reason)
			&& resumedWorld.ImportState(pendingTriggerSave, out reason)
			&& resumedWorld.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0
			&& !resumedWorld.GetBudgetScenarioObjectiveProgressSnapshot()
				.Single(item => item.ObjectiveId == objectiveId).IsComplete,
			"重复恢复摧毁后待处理状态不得提前完成目标或重复结算事件：" + reason);
		resumedWorld.Update(0.05);
		BudgetScenarioEventResolution completedResolution = resumedWorld.ExportState().BudgetMatch!
			.ReinforcementEventResolutions.Single(item => item.EventId == eventId);
		Assert(completedResolution.Status == BudgetScenarioEventResolutionStatus.Completed
			&& completedResolution.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed
			&& resumedWorld.GetBudgetScenarioObjectiveProgressSnapshot()
				.Single(item => item.ObjectiveId == objectiveId).IsComplete
			&& resumedWorld.Outcome is null,
			"真实摧毁后，下一Core固定步必须完成指定目标；其他尚未达成的目标仍应阻止阵营胜利：" + reason);
		SavedGameState completedSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(resumedWorld.ExportState()))
			?? throw new InvalidOperationException("摧毁触发的目标完成状态无法序列化。");
		SimulationWorld completedRestoredWorld = new(20261029, catalog);
		Assert(completedRestoredWorld.ImportState(completedSave, out reason)
			&& completedRestoredWorld.ImportState(completedSave, out reason),
			"已完成的目标事件和ObjectiveProgress必须支持重复恢复：" + reason);
		completedRestoredWorld.Update(0.5);
		Assert(completedRestoredWorld.GetBudgetScenarioObjectiveProgressSnapshot()
				.Single(item => item.ObjectiveId == objectiveId).IsComplete
			&& completedRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Count(item => item.EventId == eventId) == 1
			&& completedRestoredWorld.ExportState().BudgetMatch!.ReinforcementEventResolutions.Single(item => item.EventId == eventId)
				.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed
			&& completedRestoredWorld.Outcome is null,
			"完成态目标恢复并推进不得撤销目标、重复结算或误判胜利：" + reason);
		Console.WriteLine($"BUDGET-SCENARIO-DESTROYED-ASSET-OBJECTIVE: authoring/publish/reopen/formal-factory/actual-interception/lethal={lethalAmraam!.TerminalReason}/pending-save-restore/fixed-step/objective-completion/completed-save-restore/exactly-once=PASS");
	}

	private static void RunScenarioEventCompletedObjectiveCompletionTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r883-event-objective-scenarios");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r883-event-objective", "R883 前序事件完成目标", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"前序事件目标完成关必须从正式 Core 防御预设建立隔离草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		const string sourceEventId = "r883.source-income";
		const string completionEventId = "r883.z-complete-objective-after-source";
		const string objectiveId = "r883.attacker.event-objective";
		BudgetScenarioObjectiveSet[] objectiveSets =
		[
			new BudgetScenarioObjectiveSet
			{
				VictoryFaction = Faction.Attacker,
				CompletionMode = BudgetScenarioObjectiveCompletionMode.All,
				Conditions =
				[
					new BudgetScenarioObjective
					{
						Id = "r883.attacker.destroy-headquarters",
						Kind = BudgetScenarioObjectiveKind.DestroyAsset,
						AssetRequestId = "starter-headquarters"
					},
					new BudgetScenarioObjective
					{
						Id = objectiveId,
						Kind = BudgetScenarioObjectiveKind.EventTriggered
					}
				]
			},
			new BudgetScenarioObjectiveSet
			{
				VictoryFaction = Faction.Defender,
				CompletionMode = BudgetScenarioObjectiveCompletionMode.All,
				Conditions =
				[
					new BudgetScenarioObjective
					{
						Id = "r883.defender.protect-headquarters",
						Kind = BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime,
						AssetRequestId = "starter-headquarters",
						RequiredSimulationSeconds = 3600.0
					}
				]
			}
		];
		Assert(session.TryReplaceMissionObjectiveSets(objectiveSets, out reason),
			"事件驱动目标必须先通过双方完整Core目标组校验：" + reason);
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗必须加载可由事件完成的目标与事件动作控件：" + reason);
			Assert(form.ApplyIncomeEventForSelfTest(sourceEventId, Faction.Defender,
				3_000_000, maximumOccurrences: 1, repeatIntervalSeconds: 0.0, out reason),
				"正式作者窗必须创建可执行的前置定时事件：" + reason);
			Assert(form.BindDraftForSelfTest(session, out reason),
				"作者窗重载已提交源事件后，必须将其暴露为依赖事件选项：" + reason);
			Assert(form.ApplyObjectiveCompletionEventForSelfTest(completionEventId, objectiveId,
				BudgetScenarioReinforcementTriggerKind.EventCompleted, null, sourceEventId, out reason),
				"生产作者控件必须将成功的同阵营前置事件绑定到目标完成动作：" + reason);
		}
		BudgetScenarioReinforcementEvent sourceEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == sourceEventId);
		BudgetScenarioReinforcementEvent completionEvent = session.GetReinforcementEvents()
			.Single(item => item.Id == completionEventId);
		Assert(sourceEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.SimulationTime
			&& sourceEvent.TriggerAtSimulationSeconds == 1.0
			&& sourceEvent.Faction == Faction.Attacker
			&& sourceEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.GrantBudgetIncome
			&& sourceEvent.Actions.Single().BudgetIncomeFaction == Faction.Defender
			&& sourceEvent.Actions.Single().BudgetIncomeAmountUsd == 3_000_000
			&& completionEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
			&& completionEvent.TriggerEventId == sourceEventId
			&& completionEvent.Faction == Faction.Attacker
			&& completionEvent.Actions.Single().Kind == BudgetScenarioEventActionKind.CompleteMissionObjective
			&& completionEvent.Actions.Single().TargetObjectiveId == objectiveId,
			"作者依赖链必须保存前置事件身份、时间、收入和后继同阵营目标完成动作。");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"前置事件目标完成链必须通过正式关卡包发布校验：" + reason);
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null,
			"前置事件目标完成关包必须能经正式目录重开：" + reason);
		BudgetScenarioPackageEntry? resolvedEntry = null;
		Assert(library!.TryResolve(identity!, out resolvedEntry) && resolvedEntry is not null,
			"正式目录必须解析前置/后继事件的精确包身份：" + reason);
		BudgetScenarioTemplate reopenedTemplate = (resolvedEntry
			?? throw new InvalidOperationException("前置事件目标完成包重开未返回有效包身份。"))
			.CreateTemplateCopy();
		Assert(reopenedTemplate.Rules.MissionObjectiveSets.SelectMany(set => set.Conditions)
				.Any(item => item.Id == objectiveId && item.Kind == BudgetScenarioObjectiveKind.EventTriggered)
			&& reopenedTemplate.Rules.ReinforcementEvents.Single(item => item.Id == sourceEventId)
				.TriggerAtSimulationSeconds == 1.0
			&& reopenedTemplate.Rules.ReinforcementEvents.Single(item => item.Id == completionEventId)
				.TriggerEventId == sourceEventId
			&& reopenedTemplate.Rules.ReinforcementEvents.Single(item => item.Id == completionEventId)
				.Actions.Single().TargetObjectiveId == objectiveId,
			"发布/重开往返必须保留目标与有向事件依赖字段。");
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(identity!.Id, catalog, null, library,
			out SimulationWorld? createdWorld, out reason) && createdWorld is not null,
			"正式Core工厂必须接入发布的前序事件目标场景：" + reason);
		SimulationWorld world = createdWorld!;
		Assert(world.TryGetBudgetBalance(Faction.Defender, out long initialDefenderBalance, out reason)
			&& world.StartFreeBattle(out reason),
			"前置事件目标关必须从正式预算部署态进入战斗：" + reason);
		world.Update(0.5);
		Assert(Math.Abs(world.ElapsedSimulationSeconds - 0.5) < 1e-9
			&& world.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0
			&& world.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Income)
			&& !world.GetBudgetScenarioObjectiveProgressSnapshot()
				.Single(item => item.ObjectiveId == objectiveId).IsComplete,
			"前置时间尚未到达时不得结算源事件、发放收入或完成目标。");
		SavedGameState pendingEventSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(world.ExportState()))
			?? throw new InvalidOperationException("前置事件尚未触发的待处理状态无法序列化。");
		SimulationWorld resumedWorld = new(20261029, catalog);
		Assert(resumedWorld.ImportState(pendingEventSave, out reason)
			&& resumedWorld.ImportState(pendingEventSave, out reason)
			&& Math.Abs(resumedWorld.ElapsedSimulationSeconds - 0.5) < 1e-9
			&& resumedWorld.ExportState().BudgetMatch?.ReinforcementEventResolutions.Count == 0
			&& resumedWorld.GetBudgetLedgerSnapshot().All(item => item.Kind != BudgetLedgerEntryKind.Income)
			&& !resumedWorld.GetBudgetScenarioObjectiveProgressSnapshot()
				.Single(item => item.ObjectiveId == objectiveId).IsComplete,
			"重复恢复前置事件尚未完成的状态不得提前执行依赖链：" + reason);
		resumedWorld.Update(0.5);
		IReadOnlyList<BudgetScenarioEventResolution> sourceCompletedResolutions =
			resumedWorld.GetBudgetScenarioEventResolutionSnapshot();
		BudgetScenarioEventResolution sourceResolution = sourceCompletedResolutions.Single(item => item.EventId == sourceEventId);
		bool hasSourceCompletedBalance = resumedWorld.TryGetBudgetBalance(Faction.Defender,
			out long sourceCompletedDefenderBalance, out _);
		bool sourceActionCompleted = sourceResolution.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed;
		bool sourceBalanceMatches = sourceCompletedDefenderBalance == initialDefenderBalance + 3_000_000;
		bool sourceTimeMatches = Math.Abs(resumedWorld.ElapsedSimulationSeconds - 1.0) < 1e-9
			&& Math.Abs(sourceResolution.ResolvedAtSimulationSeconds - 1.0) < 1e-9;
		bool sourceIncomeExactlyOnce = resumedWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1;
		bool sourceObjectiveStillPending = !resumedWorld.GetBudgetScenarioObjectiveProgressSnapshot()
			.Single(item => item.ObjectiveId == objectiveId).IsComplete;
		Assert(Math.Abs(resumedWorld.ElapsedSimulationSeconds - 1.0) < 1e-9
			&& sourceResolution.Status == BudgetScenarioEventResolutionStatus.Completed
			&& sourceTimeMatches
			&& sourceActionCompleted
			&& sourceCompletedResolutions.All(item => item.EventId != completionEventId)
			&& hasSourceCompletedBalance
			&& sourceBalanceMatches
			&& sourceIncomeExactlyOnce
			&& sourceObjectiveStillPending,
			"前置事件完成时只能入账一次；依赖事件应等待后续固定步，不能同一时间戳抢跑：" + reason);
		SavedGameState sourceCompletedSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(resumedWorld.ExportState()))
			?? throw new InvalidOperationException("前置事件已完成但依赖事件待处理的状态无法序列化。");
		SimulationWorld pendingDependentRestoredWorld = new(20261029, catalog);
		Assert(pendingDependentRestoredWorld.ImportState(sourceCompletedSave, out reason)
			&& pendingDependentRestoredWorld.ImportState(sourceCompletedSave, out reason)
			&& pendingDependentRestoredWorld.GetBudgetScenarioEventResolutionSnapshot()
				.Single(item => item.EventId == sourceEventId).Status == BudgetScenarioEventResolutionStatus.Completed
			&& pendingDependentRestoredWorld.GetBudgetScenarioEventResolutionSnapshot()
				.All(item => item.EventId != completionEventId)
			&& pendingDependentRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& !pendingDependentRestoredWorld.GetBudgetScenarioObjectiveProgressSnapshot()
				.Single(item => item.ObjectiveId == objectiveId).IsComplete,
			"重复恢复源事件完成、依赖动作待处理的状态不得重发收入或提前完成目标：" + reason);
		pendingDependentRestoredWorld.Update(0.5);
		IReadOnlyList<BudgetScenarioEventResolution> completedResolutions =
			pendingDependentRestoredWorld.GetBudgetScenarioEventResolutionSnapshot();
		BudgetScenarioEventResolution objectiveResolution = completedResolutions.Single(item => item.EventId == completionEventId);
		Assert(Math.Abs(pendingDependentRestoredWorld.ElapsedSimulationSeconds - 1.5) < 1e-9
			&& sourceResolution.Status == BudgetScenarioEventResolutionStatus.Completed
			&& Math.Abs(sourceResolution.ResolvedAtSimulationSeconds - 1.0) < 1e-9
			&& sourceResolution.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed
			&& objectiveResolution.Status == BudgetScenarioEventResolutionStatus.Completed
			&& Math.Abs(objectiveResolution.ResolvedAtSimulationSeconds - 1.05) < 1e-9
			&& objectiveResolution.ActionResults.Single().Status == BudgetScenarioEventActionResultStatus.Completed
			&& pendingDependentRestoredWorld.TryGetBudgetBalance(Faction.Defender, out long completedDefenderBalance, out reason)
			&& completedDefenderBalance == initialDefenderBalance + 3_000_000
			&& pendingDependentRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& pendingDependentRestoredWorld.GetBudgetScenarioObjectiveProgressSnapshot()
				.Single(item => item.ObjectiveId == objectiveId).IsComplete
			&& pendingDependentRestoredWorld.Outcome is null,
			"后续固定步应只执行一次依赖目标动作，且不应绕过其他胜利条件：" + reason);
		SavedGameState completedSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(pendingDependentRestoredWorld.ExportState()))
			?? throw new InvalidOperationException("前置事件目标链完成状态无法序列化。");
		SimulationWorld completedRestoredWorld = new(20261029, catalog);
		Assert(completedRestoredWorld.ImportState(completedSave, out reason)
			&& completedRestoredWorld.ImportState(completedSave, out reason),
			"完成的前置/后继事件和目标进度必须支持重复恢复：" + reason);
		completedRestoredWorld.Update(0.5);
		Assert(completedRestoredWorld.GetBudgetLedgerSnapshot().Count(item => item.Kind == BudgetLedgerEntryKind.Income) == 1
			&& completedRestoredWorld.GetBudgetLedgerSnapshot().Single(item => item.Kind == BudgetLedgerEntryKind.Income)
				.AmountUsd == 3_000_000
			&& completedRestoredWorld.GetBudgetScenarioEventResolutionSnapshot().Count(item =>
				item.EventId == sourceEventId || item.EventId == completionEventId) == 2
			&& completedRestoredWorld.GetBudgetScenarioObjectiveProgressSnapshot()
				.Single(item => item.ObjectiveId == objectiveId).IsComplete
			&& completedRestoredWorld.Outcome is null,
			"恢复完成链并推进不得重发收入、重放目标动作或误判胜利：" + reason);
		Console.WriteLine("BUDGET-SCENARIO-EVENT-COMPLETED-OBJECTIVE: authoring/publish/reopen/formal-factory/pending-save-restore/source-order/fixed-step/objective-completion/completed-save-restore/exactly-once=PASS");
	}

	private static void RunScenarioPurchaseRefundTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r852-scenario-purchase-refunds");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r852-refunds", "R852 可配置战前退款", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason)
			&& draft is not null,
			"R852 退款关卡必须从正式 Core 防御模板创建隔离作者草稿：" + reason);
		BudgetScenarioAuthoringSession session = draft!;
		BudgetScenarioPackageIdentity partialRefundIdentity;
		BudgetScenarioPackageIdentity disabledRefundIdentity;
		using (BudgetScenarioAuthoringForm form = new(catalog))
		{
			Assert(form.BindDraftForSelfTest(session, out reason),
				"隐藏作者窗必须读取预算关退款比例并绑定现有关卡规则：" + reason);
			Assert(session.IsDirty && !session.CanUndo && !session.CanRedo,
				"新关卡应标记为未发布草稿，且尚无可撤销事务。");
			Assert(form.ApplyPurchaseRefundPercentForSelfTest(50, out reason)
				&& session.PreparationPurchaseRefundPercent == 50
				&& session.CanUndo && !session.CanRedo,
				"作者必须经实际数字控件与应用动作将战前退款比例写入 Core 规则：" + reason);
			Assert(form.UndoForSelfTest(out reason)
				&& session.PreparationPurchaseRefundPercent == 100
				&& session.CanRedo && !session.CanUndo && session.IsDirty,
				"作者窗撤销按钮必须只恢复草稿规则，并在新关卡仍未发布时保持脏状态：" + reason);
			Assert(form.ApplyPurchaseRefundPercentForSelfTest(40, out reason)
				&& session.PreparationPurchaseRefundPercent == 40
				&& !session.CanRedo && session.CanUndo,
				"撤销后提交新的有效规则必须清除过期重做分支：" + reason);
			Assert(form.UndoForSelfTest(out reason)
				&& session.PreparationPurchaseRefundPercent == 100
				&& form.RedoForSelfTest(out reason)
				&& session.PreparationPurchaseRefundPercent == 40,
				"作者窗重做按钮必须恢复规则且不绕过Core文档历史：" + reason);
			Assert(form.ApplyPurchaseRefundPercentForSelfTest(50, out reason)
				&& session.PreparationPurchaseRefundPercent == 50,
				"发布前应能在已验证的草稿上设置最终50%规则：" + reason);
			Assert(!session.TryReplaceScenarioRules(session.ScenarioBriefing, session.PlayerObjective,
				session.PlayerFaction, session.DefenderInitialBudgetUsd, session.AttackerInitialBudgetUsd,
				session.GetAllowedUnitDefinitionIds(), session.GetDeploymentZones(), 101, out _)
				&& session.PreparationPurchaseRefundPercent == 50
				&& session.CanUndo && !session.CanRedo,
				"Core 拒绝越界退款比例时，已接受的作者草稿必须原子保留且失败编辑不得入历史。");
			Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? partialIdentity, out reason)
				&& partialIdentity is not null
				&& !session.IsDirty && !session.CanUndo && !session.CanRedo,
				"非默认退款规则必须作为schema 19关卡内容发布，而不是仅留在窗体内：" + reason);
			partialRefundIdentity = partialIdentity!;
			Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
				out BudgetScenarioLibrary? partialLibraryValue, out reason) && partialLibraryValue is not null,
				"已发布的退款关卡包必须能由正式游戏目录重新打开：" + reason);
			BudgetScenarioLibrary partialLibrary = partialLibraryValue!;
			Assert(partialLibrary.TryResolve(partialRefundIdentity, out BudgetScenarioPackageEntry? partialEntry)
				&& partialEntry is not null
				&& partialEntry.CreateTemplateCopy().SchemaVersion == BudgetScenarioTemplate.CurrentSchemaVersion
				&& partialEntry.CreateTemplateCopy().Rules.PreparationPurchaseRefundPercent == 50,
				"schema 19包往返必须保留精确的50%退款规则与不可变包身份：" + reason);
			Assert(BudgetMatchScenarioFactory.TryCreateScenario(partialRefundIdentity.Id, catalog, null, partialLibrary,
				out SimulationWorld? partialWorldValue, out reason) && partialWorldValue is not null,
				"正式 Core 工厂必须把作者退款规则接入运行预算战局：" + reason);
			SimulationWorld partialWorld = partialWorldValue!;
			UnitDefinition aircraft = catalog.GetUnit("f16c");
			Assert(partialWorld.ActiveBudgetRules?.PreparationPurchaseRefundPercent == 50,
				"生产战局须以50%策略初始化Core退款规则。");
			Assert(partialWorld.TryGetBudgetBalance(Faction.Attacker, out long initialBalance, out reason),
				"生产战局须以50%策略初始化单一Core预算账户：" + reason);
			Assert(partialWorld.TryGetBudgetPurchaseQuote(aircraft.Id, Faction.Attacker,
				partialWorld.MapWidthKm * .72, partialWorld.MapHeightKm * .1, aircraft.DefaultLoadout,
				out BudgetPurchaseQuote? quote, out reason) && quote is not null,
				"作者关必须允许在合法进攻部署区获取正式购买报价：" + reason);
			Assert(partialWorld.TryCommitBudgetPurchase("r852-authored-purchase", quote!,
				out _, out _, out reason),
				"退款验收必须先经正式Core报价与购买事务生成真实单位：" + reason);
			long expectedRefund = checked(quote!.TotalUsd * 50) / 100;
			Assert(partialWorld.TryCancelBudgetPurchase("r852-authored-purchase", out reason), reason);
			Assert(partialWorld.Units.All(unit => unit.Id != partialWorld.GetBudgetLedgerSnapshot()
				.Single(entry => entry.RequestId == "r852-authored-purchase").Units.Single().UnitId),
				"Core取消必须移除正式购买事务生成的单位。");
			Assert(partialWorld.TryGetBudgetBalance(Faction.Attacker, out long refundedBalance, out reason), reason);
			Assert(refundedBalance == initialBalance - quote.TotalUsd + expectedRefund
				&& partialWorld.GetBudgetLedgerSnapshot().Single(entry => entry.Kind == BudgetLedgerEntryKind.Refund).AmountUsd
					== expectedRefund,
				"Core取消须移除实际整单资产，并以原购买关联按50%入账；收入/Grant不得替代退款：" + reason);
			SavedGameState refundSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
				System.Text.Json.JsonSerializer.Serialize(partialWorld.ExportState()))
				?? throw new InvalidOperationException("作者化部分退款存档无法重载。");
			SimulationWorld resumedWorld = new(20261029, catalog);
			Assert(resumedWorld.ImportState(refundSave, out reason)
				&& resumedWorld.ImportState(refundSave, out reason)
				&& resumedWorld.ActiveBudgetRules?.PreparationPurchaseRefundPercent == 50
				&& resumedWorld.TryGetBudgetBalance(Faction.Attacker, out long resumedBalance, out reason)
				&& resumedBalance == refundedBalance
				&& resumedWorld.TryCancelBudgetPurchase("r852-authored-purchase", out reason)
				&& resumedWorld.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Refund) == 1
				&& resumedWorld.TryGetBudgetBalance(Faction.Attacker, out long replayedBalance, out reason)
				&& replayedBalance == refundedBalance,
			"发布后运行、存档恢复及重复取消必须保留同一比例、原购买身份与幂等账本余额：" + reason);

			Assert(form.ApplyPurchaseRefundPercentForSelfTest(0, out reason)
				&& session.PreparationPurchaseRefundPercent == 0,
				"作者窗必须能将退款比例改为0%：" + reason);
			Assert(session.TryPublishNewVersion("1.1.0", out BudgetScenarioPackageIdentity? disabledIdentityValue, out reason)
				&& disabledIdentityValue is not null,
			"作者窗必须能发布明确禁用退款的不可变关卡版本：" + reason);
			disabledRefundIdentity = disabledIdentityValue!;
		}
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? disabledLibraryValue, out reason) && disabledLibraryValue is not null,
			"含禁用退款版本的关卡目录必须通过正式目录加载：" + reason);
		BudgetScenarioLibrary disabledLibrary = disabledLibraryValue!;
		Assert(disabledLibrary.TryResolve(disabledRefundIdentity, out BudgetScenarioPackageEntry? disabledEntry)
			&& disabledEntry is not null
			&& disabledEntry.CreateTemplateCopy().Rules.PreparationPurchaseRefundPercent == 0,
			"正式加载的schema 19关卡必须向Core明确传递0%禁用策略：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(disabledRefundIdentity.Id, catalog, null,
			disabledLibrary, out SimulationWorld? disabledWorldValue, out reason)
			&& disabledWorldValue is not null,
			"正式Core工厂必须实例化0%退款关卡：" + reason);
		SimulationWorld disabledWorld = disabledWorldValue!;
		UnitDefinition disabledAircraft = catalog.GetUnit("f16c");
		Assert(disabledWorld.TryGetBudgetPurchaseQuote(disabledAircraft.Id, Faction.Attacker,
			disabledWorld.MapWidthKm * .72, disabledWorld.MapHeightKm * .1, disabledAircraft.DefaultLoadout,
			out BudgetPurchaseQuote? disabledQuote, out reason) && disabledQuote is not null
			&& disabledWorld.TryCommitBudgetPurchase("r852-disabled-authored-purchase", disabledQuote,
				out _, out _, out reason),
			"禁用退款场景仍须保留正常预算采购：" + reason);
		string disabledBeforeCancel = System.Text.Json.JsonSerializer.Serialize(disabledWorld.ExportState());
		Assert(!disabledWorld.TryCancelBudgetPurchase("r852-disabled-authored-purchase", out _)
			&& System.Text.Json.JsonSerializer.Serialize(disabledWorld.ExportState()) == disabledBeforeCancel,
			"作者设为0%后，Core必须拒绝取消并逐字段保留单位、余额、采购和退款账本。");
	}

	private static void RunScenarioUndoHistoryCapacityTests(SimulationContentCatalog catalog, string root)
	{
		const int MaximumRetainedEdits = 32;
		const int SubmittedEdits = 40;
		string scenarioRoot = Path.Combine(root, "r853-undo-history-capacity");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r853-undo-capacity", "R853 作者历史容量", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? draft, out string reason) && draft is not null,
			"R853 history-capacity regression must start from the real Core defense template: " + reason);
		BudgetScenarioAuthoringSession session = draft!;
		for (int edit = 0; edit < SubmittedEdits; edit++)
		{
			int refundPercent = 99 - edit;
			Assert(session.TryReplaceScenarioRules(session.ScenarioBriefing, session.PlayerObjective,
				session.PlayerFaction, session.DefenderInitialBudgetUsd, session.AttackerInitialBudgetUsd,
				session.GetAllowedUnitDefinitionIds(), session.GetDeploymentZones(), refundPercent, out reason),
				$"R853 valid author transaction {edit + 1}/{SubmittedEdits} must enter the bounded history: {reason}");
		}

		for (int undo = 0; undo < MaximumRetainedEdits; undo++)
			Assert(session.CanUndo && session.TryUndo(out reason),
				$"The newest retained undo transaction {undo + 1}/{MaximumRetainedEdits} must apply: {reason}");
		Assert(!session.CanUndo && session.PreparationPurchaseRefundPercent == 92 && session.CanRedo
			&& !session.TryUndo(out _) && session.PreparationPurchaseRefundPercent == 92,
			"History must retain exactly the newest 32 edits, evict older snapshots, and leave state unchanged when exhausted.");

		for (int redo = 0; redo < MaximumRetainedEdits; redo++)
			Assert(session.CanRedo && session.TryRedo(out reason),
				$"The newest retained redo transaction {redo + 1}/{MaximumRetainedEdits} must apply: {reason}");
		Assert(!session.CanRedo && session.PreparationPurchaseRefundPercent == 60 && session.CanUndo,
			"Redo history must be bounded to the same 32 retained transactions and restore the latest document value.");
		Console.WriteLine($"BUDGET-SCENARIO-UNDO-CAPACITY submitted={SubmittedEdits} retained={MaximumRetainedEdits} undo=32 redo=32 oldestState=92 latestState=60");
	}

	private static void RunStructuredValidationBoundaryTests(SimulationContentCatalog catalog)
	{
		Assert(BudgetMatchScenarioFactory.TryCreateStarterTemplateCopy(
			BudgetMatchScenarioFactory.StarterDefenseScenarioId, catalog,
			out BudgetScenarioTemplate? baseline, out string reason) && baseline is not null,
			"Structured validation must use a real Core starter template: " + reason);
		BudgetScenarioTemplate source = baseline!;
		BudgetScenarioValidationReport validReport = BudgetMatchScenarioFactory.ValidateForAuthoring(
			source, catalog, null);
		Assert(validReport.CanSaveDraft && validReport.CanPublish && validReport.Issues.Count == 0,
			"The valid built-in scenario must pass both Core draft and publication validation.");

		BudgetScenarioTemplate Clone() => System.Text.Json.JsonSerializer.Deserialize<BudgetScenarioTemplate>(
			System.Text.Json.JsonSerializer.Serialize(source))
			?? throw new InvalidOperationException("The Core scenario validation fixture could not be cloned.");

		BudgetScenarioTemplate invalidFunds = Clone();
		invalidFunds.Rules.DefenderInitialBudgetUsd = BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd + 1;
		BudgetScenarioValidationIssue fundsIssue = BudgetMatchScenarioFactory.ValidateForAuthoring(
			invalidFunds, catalog, null).Issues.Single(issue => issue.Severity == BudgetScenarioValidationSeverity.Error);
		Assert(fundsIssue.TargetKind == BudgetScenarioValidationTargetKind.Rules
			&& fundsIssue.FieldPath.Contains("initialBudgetUsd", StringComparison.Ordinal),
			"Out-of-range funds must be a Core error located on the stable budget rules fields.");

		BudgetScenarioTemplate missingMap = Clone();
		missingMap.BattlefieldPresetId = "r855.missing-map";
		BudgetScenarioValidationIssue mapIssue = BudgetMatchScenarioFactory.ValidateForAuthoring(
			missingMap, catalog, null).Issues.Single(issue => issue.Severity == BudgetScenarioValidationSeverity.Error);
		Assert(mapIssue.TargetKind == BudgetScenarioValidationTargetKind.Map
			&& mapIssue.TargetId == "r855.missing-map"
			&& mapIssue.FieldPath == "battlefieldPresetId",
			"A missing terrain preset must be reported against its stable map reference.");

		BudgetScenarioTemplate missingUnit = Clone();
		BudgetScenarioInitialAsset missingUnitAsset = missingUnit.InitialAssets[0];
		missingUnitAsset.DefinitionId = "r855.missing-unit";
		BudgetScenarioValidationIssue unitIssue = BudgetMatchScenarioFactory.ValidateForAuthoring(
			missingUnit, catalog, null).Issues.Single(issue => issue.Severity == BudgetScenarioValidationSeverity.Error);
		Assert(unitIssue.TargetKind == BudgetScenarioValidationTargetKind.InitialAsset
			&& unitIssue.TargetId == missingUnitAsset.RequestId && unitIssue.FieldPath == "definitionId",
			"A missing unit dependency must be attributed to the exact initial asset and definition field.");

		BudgetScenarioTemplate invalidLoadout = Clone();
		BudgetScenarioInitialAsset pricedAsset = new()
		{
			RequestId = "r855.invalid-priced-loadout",
			Kind = BudgetScenarioAssetKind.PurchasedUnit,
			DefinitionId = "f16c",
			Faction = Faction.Attacker,
			XKm = 220.0,
			YKm = 88.0,
			InitialLoadout = [new LoadoutEntry("r855.missing-weapon", 1)]
		};
		invalidLoadout.InitialAssets.Add(pricedAsset);
		BudgetScenarioValidationIssue loadoutIssue = BudgetMatchScenarioFactory.ValidateForAuthoring(
			invalidLoadout, catalog, null).Issues.Single(issue => issue.Severity == BudgetScenarioValidationSeverity.Error);
		Assert(loadoutIssue.TargetKind == BudgetScenarioValidationTargetKind.InitialAsset
			&& loadoutIssue.TargetId == pricedAsset.RequestId
			&& loadoutIssue.FieldPath.Contains("initialLoadout", StringComparison.Ordinal)
			&& loadoutIssue.XKm == pricedAsset.XKm && loadoutIssue.YKm == pricedAsset.YKm,
			"Price/loadout validation must locate the exact priced asset and preserve its map coordinates.");

		BudgetScenarioTemplate outOfBoundsAsset = Clone();
		BudgetScenarioInitialAsset outside = outOfBoundsAsset.InitialAssets[0];
		outside.XKm = outOfBoundsAsset.MapWidthKm + 1.0;
		BudgetScenarioValidationIssue placementIssue = BudgetMatchScenarioFactory.ValidateForAuthoring(
			outOfBoundsAsset, catalog, null).Issues.Single(issue => issue.Severity == BudgetScenarioValidationSeverity.Error);
		Assert(placementIssue.TargetKind == BudgetScenarioValidationTargetKind.InitialAsset
			&& placementIssue.TargetId == outside.RequestId
			&& placementIssue.XKm == outside.XKm && placementIssue.YKm == outside.YKm,
			"Out-of-bounds deployment must report the responsible asset and precise map location.");

		BudgetScenarioTemplate outOfBoundsTask = Clone();
		BudgetScenarioInitialAiTask outsideTask = outOfBoundsTask.InitialAiTasks[0];
		outsideTask.WaypointXKm = outOfBoundsTask.MapWidthKm + 1.0;
		BudgetScenarioValidationIssue taskIssue = BudgetMatchScenarioFactory.ValidateForAuthoring(
			outOfBoundsTask, catalog, null).Issues.Single(issue => issue.Severity == BudgetScenarioValidationSeverity.Error);
		Assert(taskIssue.TargetKind == BudgetScenarioValidationTargetKind.InitialAiTask
			&& taskIssue.TargetId == outsideTask.Id && taskIssue.FieldPath == "waypoints"
			&& taskIssue.XKm == outsideTask.WaypointXKm,
			"Out-of-bounds AI routes must identify their stable task ID and map coordinate.");

		BudgetScenarioTemplate invalidEvent = Clone();
		BudgetScenarioReinforcementEvent badEvent = new()
		{
			Id = "r855.invalid-event-reference",
			TriggerKind = BudgetScenarioReinforcementTriggerKind.SimulationTime,
			TriggerAtSimulationSeconds = 10,
			Faction = Faction.Attacker,
			Actions = [new BudgetScenarioEventAction
			{
				Kind = BudgetScenarioEventActionKind.CompleteMissionObjective,
				TargetObjectiveId = "r855.missing-objective"
			}]
		};
		invalidEvent.Rules.ReinforcementEvents.Add(badEvent);
		BudgetScenarioValidationIssue eventIssue = BudgetMatchScenarioFactory.ValidateForAuthoring(
			invalidEvent, catalog, null).Issues.Single(issue => issue.Severity == BudgetScenarioValidationSeverity.Error);
		Assert(eventIssue.TargetKind == BudgetScenarioValidationTargetKind.ReinforcementEvent
			&& eventIssue.TargetId == badEvent.Id
			&& eventIssue.FieldPath == "reinforcementEvents.actions.targetObjectiveId",
			$"Invalid event dependencies must be reported against the stable event/action path; got {eventIssue.TargetKind}/{eventIssue.TargetId}/{eventIssue.FieldPath} ({eventIssue.Code}).");

		Console.WriteLine("BUDGET-SCENARIO-VALIDATION funds=LOCATED map=LOCATED unit=LOCATED price-loadout=LOCATED deployment=LOCATED ai-route=LOCATED event-dependency=LOCATED draft-save=SEPARATE publication-blockers=CORE");
	}

	private static void RunScenarioDraftRecoveryTests(SimulationContentCatalog catalog, string root)
	{
		string scenarioRoot = Path.Combine(root, "r854-recovery-scenarios");
		string recoveryRoot = Path.Combine(root, "r854-recovery-store");
		var store = new BudgetScenarioDraftRecoveryStore(recoveryRoot);
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot, "scenario.r854-recovery-new",
			"R854 新建草稿恢复", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? created, out string reason) && created is not null,
			"A recovery test must begin with a real, Core-validated starter draft: " + reason);
		BudgetScenarioAuthoringSession newDraft = created!;
		Assert(TryApplyRefund(newDraft, 45, out reason) && newDraft.TryUndo(out reason)
			&& newDraft.PreparationPurchaseRefundPercent == 100 && newDraft.CanRedo,
			"Recovery must preserve a valid redo branch while the new draft returns to its baseline: " + reason);
		using (var form = new BudgetScenarioAuthoringForm(catalog, store))
		{
			Assert(form.BindDraftForSelfTest(newDraft, out reason)
				&& form.RecoverySaveEnabledForSelfTest && form.RecoveryTimerEnabledForSelfTest,
				"The hidden author window must enable manual recovery and schedule autosave for a dirty Core document: " + reason);
			Assert(!form.RecoverySaveUsesProgressForSelfTest,
				"A small recovery document must keep the existing lightweight synchronous save path.");
			Assert(form.WaitForRecoveryTimerForSelfTest(TimeSpan.FromSeconds(5))
				&& form.SaveRecoveryDraftForSelfTest(),
				"The real hidden WinForms timer and manual recovery action must write through the injected isolated store.");
		}
		Assert(store.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> firstList,
			out IReadOnlyList<string> firstWarnings) && firstWarnings.Count == 0 && firstList.Count == 1
			&& (!Directory.Exists(scenarioRoot)
				|| Directory.GetFiles(scenarioRoot, "*.sasmission", SearchOption.AllDirectories).Length == 0)
			&& Directory.GetFiles(recoveryRoot, "*.sasdraft", SearchOption.TopDirectoryOnly).Length == 1,
			"Recovery data must be isolated as a bounded .sasdraft and never masquerade as a published package.");
		RecoveredBudgetScenarioDraft firstDraft = firstList.Single();
		Assert(store.TryLoad(firstDraft.DraftId, scenarioRoot, catalog, null,
			out BudgetScenarioAuthoringSession? staleSession, out reason) && staleSession is not null
			&& staleSession.RecoveryDraftId == newDraft.RecoveryDraftId && staleSession.CanRedo
			&& staleSession.TryRedo(out reason) && staleSession.PreparationPurchaseRefundPercent == 45
			&& staleSession.TryUndo(out reason) && staleSession.PreparationPurchaseRefundPercent == 100,
			"Restoring a new draft must retain stable identity and the exact Core-validated undo/redo branch: " + reason);
		Assert(newDraft.TryRedo(out reason) && store.TrySave(newDraft, out reason),
			"The active author session must atomically advance the same recovery point after an edit: " + reason);
		string advancedSha = newDraft.RecoveryFileSha256 ?? string.Empty;
		Assert(!store.TrySave(staleSession!, out reason)
			&& store.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> advancedList, out _)
			&& advancedList.Single().FileSha256 == advancedSha,
			"An older session must not overwrite a newer recovery revision, and the newer bytes must remain intact: " + reason);
		Assert(store.TryRemove(firstDraft.DraftId, advancedSha, out reason)
			&& store.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> emptyList, out _)
			&& emptyList.Count == 0,
			"Removing the exact current recovery revision must succeed without affecting package storage: " + reason);

		string publishedScenarioRoot = Path.Combine(root, "r854-recovery-published");
		string publishedRecoveryRoot = Path.Combine(root, "r854-recovery-published-store");
		var publishedStore = new BudgetScenarioDraftRecoveryStore(publishedRecoveryRoot);
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(publishedScenarioRoot,
			"scenario.r854-recovery-source", "R854 已发布源版本恢复", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? sourceDraft, out reason) && sourceDraft is not null
			&& sourceDraft.TryPublishNewVersion("1.0.0", out _, out reason),
			"Source-identity recovery must start from a real immutable published version: " + reason);
		BudgetScenarioAuthoringSession sourceSession = sourceDraft!;
		string[] packagePaths = Directory.GetFiles(publishedScenarioRoot, "*.sasmission", SearchOption.AllDirectories);
		Assert(packagePaths.Length == 1, "The source recovery fixture must contain exactly one published package.");
		string sourcePackagePath = packagePaths[0];
		string sourcePackageHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
			File.ReadAllBytes(sourcePackagePath)));
		IReadOnlyList<RecoveredBudgetScenarioDraft> publishedDrafts = Array.Empty<RecoveredBudgetScenarioDraft>();
		BudgetScenarioAuthoringSession? restoredPublished = null;
		Assert(TryApplyRefund(sourceSession, 45, out reason)
			&& publishedStore.TrySave(sourceSession, out reason)
			&& publishedStore.TryList(out publishedDrafts, out _)
			&& publishedDrafts.Count == 1
			&& publishedStore.TryLoad(publishedDrafts[0].DraftId, publishedScenarioRoot, catalog, null,
				out restoredPublished, out reason)
			&& restoredPublished is not null && restoredPublished.CanUndo
			&& restoredPublished.TryUndo(out reason) && !restoredPublished.IsDirty
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(sourcePackagePath)))
				== sourcePackageHash,
			"A published-source recovery must restore its history, undo back to a clean baseline, and preserve source bytes: " + reason);
		Assert(restoredPublished!.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? validSnapshot,
			out reason) && validSnapshot is not null,
			"The restored source package must produce a typed recovery snapshot for tamper validation: " + reason);
		BudgetScenarioAuthoringRecoveryState identityTamper =
			System.Text.Json.JsonSerializer.Deserialize<BudgetScenarioAuthoringRecoveryState>(
				System.Text.Json.JsonSerializer.Serialize(validSnapshot!))!;
		identityTamper.SourcePackageIdentity = identityTamper.SourcePackageIdentity! with
		{
			ContentSha256 = new string('0', 64)
		};
		Assert(!BudgetScenarioAuthoringSession.TryRestoreRecoverySnapshot(identityTamper, publishedScenarioRoot,
			catalog, null, publishedDrafts[0].FileSha256, out _, out _),
			"A missing or mismatched exact source content identity must reject restore.");
		BudgetScenarioAuthoringRecoveryState manifestTamper =
			System.Text.Json.JsonSerializer.Deserialize<BudgetScenarioAuthoringRecoveryState>(
				System.Text.Json.JsonSerializer.Serialize(validSnapshot!))!;
		manifestTamper.Manifest.Name += " altered";
		Assert(!BudgetScenarioAuthoringSession.TryRestoreRecoverySnapshot(manifestTamper, publishedScenarioRoot,
			catalog, null, publishedDrafts[0].FileSha256, out _, out _)
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(sourcePackagePath)))
				== sourcePackageHash,
			"A recovery manifest must match the exact source package manifest and cannot alter its dependencies or identity.");
		byte[] corruptBytes = File.ReadAllBytes(Path.Combine(publishedRecoveryRoot,
			"scenario-draft-" + publishedDrafts[0].DraftId + ".sasdraft"));
		corruptBytes[^1] ^= 0x5A;
		File.WriteAllBytes(Path.Combine(publishedRecoveryRoot,
			"scenario-draft-" + publishedDrafts[0].DraftId + ".sasdraft"), corruptBytes);
		Assert(!publishedStore.TryLoad(publishedDrafts[0].DraftId, publishedScenarioRoot, catalog, null,
			out _, out _) && publishedStore.TryList(out _, out IReadOnlyList<string> corruptWarnings)
			&& corruptWarnings.Count == 1
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(sourcePackagePath)))
				== sourcePackageHash,
			"A damaged recovery payload must be rejected and reported without touching its immutable source package.");

		string capacityRoot = Path.Combine(root, "r854-recovery-capacity");
		var capacityStore = new BudgetScenarioDraftRecoveryStore(capacityRoot);
		for (int index = 0; index < BudgetScenarioDraftRecoveryStore.MaximumDraftCount; index++)
		{
			Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
				$"scenario.r854-capacity-{index:D2}", $"R854 容量草稿 {index:D2}",
				BudgetMatchScenarioFactory.StarterDefenseScenarioId, catalog, null,
				out BudgetScenarioAuthoringSession? capacityDraft, out reason) && capacityDraft is not null
				&& capacityStore.TrySave(capacityDraft, out reason),
				$"Recovery draft {index + 1}/{BudgetScenarioDraftRecoveryStore.MaximumDraftCount} must fit the configured cap: {reason}");
		}
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r854-capacity-overflow", "R854 容量上限", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? overflowDraft, out reason) && overflowDraft is not null
			&& !capacityStore.TrySave(overflowDraft, out reason)
			&& capacityStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> cappedDrafts, out _)
			&& cappedDrafts.Count == BudgetScenarioDraftRecoveryStore.MaximumDraftCount,
			"The recovery store must refuse a seventeenth draft and preserve all sixteen existing drafts: " + reason);
		Console.WriteLine($"BUDGET-SCENARIO-DRAFT-RECOVERY cap={BudgetScenarioDraftRecoveryStore.MaximumDraftCount} stale-write=REJECT source-manifest=VALIDATED history=RESTORED corrupted-payload=REJECT published-bytes=PRESERVED");
	}

	private static bool TryApplyRefund(BudgetScenarioAuthoringSession session, int refundPercent, out string reason) =>
		session.TryReplaceScenarioRules(session.ScenarioBriefing, session.PlayerObjective,
			session.PlayerFaction, session.DefenderInitialBudgetUsd, session.AttackerInitialBudgetUsd,
			session.GetAllowedUnitDefinitionIds(), session.GetDeploymentZones(), refundPercent, out reason);

	internal static int RunRecoveryCrashChild(string[] args)
	{
		if (args.Length != 6)
			return 2;
		string scenarioRoot = args[1];
		string scenarioId = args[2];
		string version = args[3];
		string recoveryRoot = args[4];
		string readyFilePath = args[5];
		SimulationContentCatalog catalog = SimulationContentCatalog.BuiltIn;
		if (!BudgetScenarioAuthoringSession.TryOpen(scenarioRoot, scenarioId, version,
			catalog, null, out BudgetScenarioAuthoringSession? session, out string reason) || session is null)
		{
			Console.Error.WriteLine("CRASH-RECOVERY-CHILD open failed: " + reason);
			return 3;
		}

		int refundPercent = session.PreparationPurchaseRefundPercent == 97 ? 98 : 97;
		if (!TryApplyRefund(session, refundPercent, out reason))
		{
			Console.Error.WriteLine("CRASH-RECOVERY-CHILD edit failed: " + reason);
			return 4;
		}
		var recoveryStore = new BudgetScenarioDraftRecoveryStore(recoveryRoot);
		if (!recoveryStore.TrySave(session, out reason))
		{
			Console.Error.WriteLine("CRASH-RECOVERY-CHILD save failed: " + reason);
			return 5;
		}

		Directory.CreateDirectory(Path.GetDirectoryName(readyFilePath)!);
		string readyTempPath = readyFilePath + ".pending";
		File.WriteAllText(readyTempPath, System.Text.Json.JsonSerializer.Serialize(new
		{
			draftId = session.RecoveryDraftId,
			scenarioId = session.ScenarioId,
			refundPercent,
			documentRevision = session.DocumentRevision
		}));
		File.Move(readyTempPath, readyFilePath);
		Console.WriteLine($"BUDGET-SCENARIO-RECOVERY-CHILD saved=true id={scenarioId} draft={session.RecoveryDraftId} revision={session.DocumentRevision}");
		Console.Out.Flush();
		Thread.Sleep(Timeout.Infinite);
		return 6;
	}

	private static void RunProcessLevelCrashRecoveryTest(SimulationContentCatalog catalog, string root)
	{
		const string scenarioId = "scenario.r864-process-crash";
		const string scenarioName = "R864 进程级崩溃恢复";
		string caseRoot = Path.Combine(root, "r864-process-crash-recovery");
		string scenarioRoot = Path.Combine(caseRoot, "scenarios");
		string recoveryRoot = Path.Combine(caseRoot, "recovery");
		string readyFilePath = Path.Combine(caseRoot, "writer-ready.json");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot, scenarioId, scenarioName,
			BudgetMatchScenarioFactory.StarterDefenseScenarioId, catalog, null,
			out BudgetScenarioAuthoringSession? starter, out string reason) && starter is not null,
			"Process-crash recovery must begin from a valid authored scenario draft: " + reason);
		Assert(starter!.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? sourceIdentity,
			out reason) && sourceIdentity is not null,
			"Process-crash recovery must begin with a real immutable source package: " + reason);
		BudgetScenarioPackageIdentity source = sourceIdentity!;
		string sourcePackagePath = Path.Combine(scenarioRoot,
			$"{source.Id}-{source.Version}{BudgetScenarioLibrary.PackageExtension}");
		string sourcePackageHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
			File.ReadAllBytes(sourcePackagePath)));
		BudgetScenarioAuthoringSession sourceSession = starter!;
		int sourceRefund = sourceSession.PreparationPurchaseRefundPercent;
		Assert(sourceSession.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? sourceSnapshot,
			out reason) && sourceSnapshot is not null,
			"The immutable source package must expose its exact recovery/dependency baseline: " + reason);
		string sourceDependencies = System.Text.Json.JsonSerializer.Serialize(sourceSnapshot!.Manifest.Dependencies);

		string assemblyPath = typeof(BudgetScenarioAuthoringSelfTest).Assembly.Location;
		var startInfo = new ProcessStartInfo("dotnet")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			WorkingDirectory = Environment.CurrentDirectory
		};
		startInfo.ArgumentList.Add(assemblyPath);
		startInfo.ArgumentList.Add("--budget-scenario-authoring-recovery-crash-child");
		startInfo.ArgumentList.Add(scenarioRoot);
		startInfo.ArgumentList.Add(scenarioId);
		startInfo.ArgumentList.Add(source.Version);
		startInfo.ArgumentList.Add(recoveryRoot);
		startInfo.ArgumentList.Add(readyFilePath);
		startInfo.Environment["DOTNET_PROCESSOR_COUNT"] = "1";

		Process? writer = null;
		try
		{
			writer = Process.Start(startInfo)
				?? throw new InvalidOperationException("The recovery-writer child process could not start.");
			writer.ProcessorAffinity = (IntPtr)1;
			Stopwatch readyTimer = Stopwatch.StartNew();
			while (!File.Exists(readyFilePath))
			{
				if (writer.HasExited)
					throw new InvalidOperationException($"The recovery-writer process exited before persisting its ready marker (exit={writer.ExitCode}).");
				if (readyTimer.Elapsed > TimeSpan.FromSeconds(30))
					throw new TimeoutException("The recovery-writer child did not finish its atomic recovery save within 30 seconds.");
				Thread.Sleep(25);
			}

			using System.Text.Json.JsonDocument ready = System.Text.Json.JsonDocument.Parse(File.ReadAllText(readyFilePath));
			string? draftId = ready.RootElement.GetProperty("draftId").GetString();
			string? readyScenarioId = ready.RootElement.GetProperty("scenarioId").GetString();
			int recoveredRefund = ready.RootElement.GetProperty("refundPercent").GetInt32();
			int revision = ready.RootElement.GetProperty("documentRevision").GetInt32();
			if (string.IsNullOrWhiteSpace(draftId))
				throw new InvalidOperationException("The recovery-writer child did not report a valid recovery draft identity.");
			string verifiedDraftId = draftId;
			Assert(!writer.HasExited && writer.ProcessorAffinity == (IntPtr)1
				&& readyScenarioId == scenarioId
				&& recoveredRefund != sourceRefund && revision > 0,
			"The child must still be live after flushing a dirty published-session recovery point, with the CPU limit and exact document identity verified.");

			writer.Kill(entireProcessTree: true);
			Assert(writer.WaitForExit(10_000) && writer.ExitCode != 0,
				"The recovery writer must be abruptly terminated rather than allowed to shut down normally.");

			var recoveryStore = new BudgetScenarioDraftRecoveryStore(recoveryRoot);
			Assert(recoveryStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> drafts,
				out IReadOnlyList<string> warnings) && warnings.Count == 0
				&& drafts.Count == 1 && drafts[0].DraftId == verifiedDraftId && drafts[0].ScenarioId == scenarioId
				&& Directory.EnumerateFiles(recoveryRoot, "*", SearchOption.TopDirectoryOnly).Count() == 1,
				"A separate process must discover the completed atomic recovery file after a hard writer-process termination, without stale temporary files: "
					+ string.Join("; ", warnings));
			using var recoveryDialog = new BudgetScenarioDraftRecoveryDialog(recoveryStore);
			Assert(recoveryDialog.DraftsForSelfTest.Count == 1
				&& recoveryDialog.DraftsForSelfTest[0].DraftId == verifiedDraftId,
				"The production restore dialog must discover the crashed editor's draft after restart without auto-overwriting the source package.");
			Assert(recoveryStore.TryLoad(verifiedDraftId, scenarioRoot, catalog, null,
				out BudgetScenarioAuthoringSession? restored, out reason) && restored is not null,
				"The post-crash recovery draft must reload through the production session restore path: " + reason);
			BudgetScenarioAuthoringSession restoredSession = restored!;
			Assert(!restoredSession.IsNewPackage && restoredSession.ScenarioId == scenarioId
				&& restoredSession.ScenarioName == scenarioName
				&& restoredSession.RecoveryDraftId == verifiedDraftId
				&& restoredSession.PreparationPurchaseRefundPercent == recoveredRefund
				&& restoredSession.CanUndo
				&& restoredSession.TryUndo(out reason)
				&& restoredSession.PreparationPurchaseRefundPercent == sourceRefund
				&& restoredSession.TryRedo(out reason)
				&& restoredSession.PreparationPurchaseRefundPercent == recoveredRefund
				&& restoredSession.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? restoredSnapshot, out reason)
				&& restoredSnapshot is not null
				&& restoredSnapshot.SourcePackageIdentity == source
				&& System.Text.Json.JsonSerializer.Serialize(restoredSnapshot.Manifest.Dependencies) == sourceDependencies,
				"The recovered session must retain the exact source identity/dependency baseline and full Undo/Redo content after process death: " + reason);
			Assert(restoredSession.TryPublishNewVersion("1.0.1", out BudgetScenarioPackageIdentity? recoveredIdentity,
				out reason) && recoveredIdentity is not null
				&& BudgetScenarioAuthoringSession.TryOpen(scenarioRoot, scenarioId, "1.0.1", catalog, null,
					out BudgetScenarioAuthoringSession? reopened, out reason)
				&& reopened is not null && reopened.PreparationPurchaseRefundPercent == recoveredRefund
				&& File.Exists(sourcePackagePath)
				&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(sourcePackagePath)))
					== sourcePackageHash,
				"The recovered document must publish as the next immutable version and reopen while the original source package bytes remain unchanged: " + reason);
			Console.WriteLine($"BUDGET-SCENARIO-RECOVERY-PROCESS abruptKill=true restartDialogDiscovery=true restoreUndoRedo=true publishReopen=true sourceBytes=UNCHANGED affinity=0x1 id={scenarioId} PASS");
		}
		finally
		{
			if (writer is not null)
			{
				if (!writer.HasExited)
				{
					writer.Kill(entireProcessTree: true);
					writer.WaitForExit(10_000);
				}
				writer.Dispose();
			}
		}
	}

	private static void RunInitialAssetGroupPlacementTests(SimulationContentCatalog catalog, string root)
	{
		const string headquartersId = "r846-patriot-ecs";
		const string radarId = "r846-patriot-radar";
		const string launcherId = "r846-patriot-launcher";
		const string generatorId = "r846-generator";
		const string avengerId = "r846-independent-avenger";
		const string aircraftId = "r846-purchased-f16";
		const string batteryId = "r846-purchased-korkut";
		const double groupX = 120.0;
		const double groupY = 50.0;
		const double groupOffsetX = 10.0;
		string scenarioRoot = Path.Combine(root, "r846-initial-asset-group-placement");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r846-placement", "R846 初始资产组放置回归",
			BudgetMatchScenarioFactory.StarterDefenseScenarioId, catalog, null,
			out BudgetScenarioAuthoringSession? draft, out string reason) && draft is not null,
			"R846 placement regression must start from the real Core defense template: " + reason);
		BudgetScenarioAuthoringSession session = draft!;
		Assert(session.TryReplaceScenarioRules(session.ScenarioBriefing, session.PlayerObjective,
			session.PlayerFaction, 1_000_000_000, session.AttackerInitialBudgetUsd,
			session.GetAllowedUnitDefinitionIds(), session.GetDeploymentZones(), out reason),
			"The placement test must have enough real budget for its fully priced unit and battery composition: " + reason);
		BudgetScenarioPlacementPreview basePreview = session.GetInitialAssetPlacementPreview();
		Assert(basePreview.IsValid, "Starter composition must have a valid Core placement preview before extension: "
			+ string.Join("; ", basePreview.ValidationIssues));
		BudgetScenarioInitialAsset[] starterAssets = session.GetInitialAssets().ToArray();
		AirDefenseBatteryTemplate battery = catalog.AirDefenseBatteryTemplates.Single(candidate =>
			candidate.Id == "korkut_three_vehicle_platoon");
		BudgetScenarioInitialAsset[] addedAssets =
		[
			new()
			{
				RequestId = headquartersId,
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "patriot_ecs_cp",
				Faction = Faction.Defender,
				XKm = groupX,
				YKm = groupY
			},
			new()
			{
				RequestId = radarId,
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "patriot_mpq65",
				Faction = Faction.Defender,
				XKm = groupX + 0.10,
				YKm = groupY,
				CommandRootAssetRequestId = headquartersId,
				PowerSourceAssetRequestId = generatorId
			},
			new()
			{
				RequestId = generatorId,
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "mep806b_generator",
				Faction = Faction.Defender,
				XKm = groupX + 0.12,
				YKm = groupY,
				CommandRootAssetRequestId = headquartersId
			},
			new()
			{
				RequestId = launcherId,
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "patriot_m903_pac3",
				Faction = Faction.Defender,
				XKm = groupX + 0.20,
				YKm = groupY,
				CommandRootAssetRequestId = headquartersId,
				InitialLoadout = [new LoadoutEntry("pac3_mse", 12)]
			},
			new()
			{
				RequestId = avengerId,
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = "avenger_shorad",
				Faction = Faction.Defender,
				XKm = 55.0,
				YKm = 75.0,
				InitialLoadout = catalog.GetUnit("avenger_shorad").DefaultLoadout.ToList()
			},
			new()
			{
				RequestId = aircraftId,
				Kind = BudgetScenarioAssetKind.PurchasedUnit,
				DefinitionId = "f16c",
				Faction = Faction.Defender,
				XKm = 100.125,
				YKm = 120.75,
				InitialLoadout = [new LoadoutEntry("amraam", 2)]
			},
			new()
			{
				RequestId = batteryId,
				Kind = BudgetScenarioAssetKind.PurchasedBattery,
				BatteryTemplateId = battery.Id,
				Faction = Faction.Defender,
				XKm = 75.0,
				YKm = 140.0
			}
		];
		Assert(session.TryReplaceInitialAssets(starterAssets.Concat(addedAssets), out reason),
			"A grant / purchase composition with explicit required Patriot command and power links, an independent integrated Avenger, and a real battery purchase must be stageable: " + reason);
		BudgetScenarioInitialAsset[] completeAssets = session.GetInitialAssets().ToArray();
		BudgetScenarioPlacementPreview completePreview = session.GetInitialAssetPlacementPreview();
		Assert(completePreview.IsValid,
			"Core must validate the complete initial-placement preview, including the independent-fire-unit exception: "
			+ string.Join("; ", completePreview.ValidationIssues));
		Assert(completePreview.AssetCount == basePreview.AssetCount + addedAssets.Length
			&& completePreview.UnitCount == basePreview.UnitCount + 10
			&& completePreview.DirectPowerConnectionCount == basePreview.DirectPowerConnectionCount + 1
			&& completePreview.CommandGroupCount == basePreview.CommandGroupCount + 2,
			"Placement preview must expand all seven authored assets to their real ten units and count the distinct Patriot/KORKUT command groups and one direct power edge.");
		Assert(session.GetCommandRootOptions("patriot_ecs_cp", Faction.Defender)
			.All(option => option.RequestId is null)
			&& session.GetCommandRootOptions("patriot_m903_pac3", Faction.Defender)
			.Any(option => option.RequestId == headquartersId)
			&& session.GetPowerSourceOptions(Faction.Defender).Any(option => option.RequestId == generatorId),
			"Authoring relation choices must use the Core command-member eligibility rule, expose the valid Patriot root, and expose the generator as a power source.");
		BudgetScenarioInitialAsset avengerAsset = completeAssets.Single(asset => asset.RequestId == avengerId);
		Assert(avengerAsset.CommandRootAssetRequestId is null && avengerAsset.PowerSourceAssetRequestId is null
			&& catalog.GetUnit(avengerAsset.DefinitionId).AirDefenseRole == AirDefenseComponentRole.IntegratedFireUnit,
			"An integrated Avenger remains independently engage-capable without invented external command or power links.");

		Dictionary<string, int> expectedComposition = new(StringComparer.OrdinalIgnoreCase);
		long expectedAddedValue = 0;
		long expectedAddedPurchaseCost = 0;
		HashSet<string> addedAssetIds = new(addedAssets.Select(asset => asset.RequestId), StringComparer.Ordinal);
		Dictionary<string, long> expectedAddedLogistics = new(StringComparer.OrdinalIgnoreCase);
		void AddExpectedLogistics(string weaponId, long quantity)
		{
			string materialId = SimulationWorld.GetLogisticsMaterialId(weaponId);
			expectedAddedLogistics[materialId] = checked(expectedAddedLogistics.GetValueOrDefault(materialId) + quantity);
		}
		foreach (BudgetScenarioInitialAsset asset in completeAssets)
		{
			if (asset.Kind == BudgetScenarioAssetKind.PurchasedBattery)
			{
				AirDefenseBatteryTemplate authoredBattery = catalog.AirDefenseBatteryTemplates.Single(candidate =>
					candidate.Id == asset.BatteryTemplateId);
				Assert(catalog.UnitCosts.TryBuildBatteryLines(authoredBattery, catalog,
					out IReadOnlyList<BudgetCostLine> batteryLines, out _, out string batteryReason),
					"The expected-value calculation must be based on the same source-backed battery cost catalog: " + batteryReason);
				if (addedAssetIds.Contains(asset.RequestId))
					expectedAddedValue = checked(expectedAddedValue + batteryLines.Sum(line => line.LineTotalUsd));
				if (addedAssetIds.Contains(asset.RequestId) && asset.Kind != BudgetScenarioAssetKind.ScenarioGrant)
					expectedAddedPurchaseCost = checked(expectedAddedPurchaseCost + batteryLines.Sum(line => line.LineTotalUsd));
				foreach (AirDefenseBatteryComponent component in authoredBattery.Components)
				{
					UnitDefinition componentDefinition = catalog.GetUnit(component.UnitDefinitionId);
					expectedComposition[componentDefinition.Id] = checked(expectedComposition.GetValueOrDefault(componentDefinition.Id) + component.Count);
					foreach (LoadoutEntry loadoutEntry in componentDefinition.DefaultLoadout)
						AddExpectedLogistics(loadoutEntry.WeaponId, checked((long)loadoutEntry.Count * component.Count));
				}
				continue;
			}

			UnitDefinition definition = catalog.GetUnit(asset.DefinitionId);
			Assert(catalog.UnitCosts.TryBuildUnitLines(definition, asset.InitialLoadout,
				out IReadOnlyList<BudgetCostLine> unitLines, out _, out string unitReason),
				"The expected-value calculation must use the Core unit cost catalog for " + asset.RequestId + ": " + unitReason);
			expectedComposition[definition.Id] = checked(expectedComposition.GetValueOrDefault(definition.Id) + 1);
			foreach (LoadoutEntry loadoutEntry in asset.InitialLoadout)
				AddExpectedLogistics(loadoutEntry.WeaponId, loadoutEntry.Count);
			if (addedAssetIds.Contains(asset.RequestId))
				expectedAddedValue = checked(expectedAddedValue + unitLines.Sum(line => line.LineTotalUsd));
			if (addedAssetIds.Contains(asset.RequestId) && asset.Kind != BudgetScenarioAssetKind.ScenarioGrant)
				expectedAddedPurchaseCost = checked(expectedAddedPurchaseCost + unitLines.Sum(line => line.LineTotalUsd));
		}
		Assert(expectedComposition.Count == completePreview.Composition.Count
			&& completePreview.Composition.All(line => expectedComposition.TryGetValue(line.DefinitionId, out int count)
				&& line.Count == count)
			&& completePreview.UnitCount == expectedComposition.Values.Sum(),
			"The preview must show the full definition-level composition, including all internal units in the purchased KORKUT battery.");
		Assert(completePreview.EstimatedCompositionValueUsd == basePreview.EstimatedCompositionValueUsd + expectedAddedValue
			&& completePreview.InitialPurchaseCostUsd == basePreview.InitialPurchaseCostUsd + expectedAddedPurchaseCost
			&& completePreview.CostLines.Sum(line => line.LineTotalUsd) == completePreview.EstimatedCompositionValueUsd,
			"Composition value must include grants and purchases, while initial purchase cost includes only actual paid unit/battery assets.");
		UnitDefinition generatorDefinition = catalog.GetUnit("mep806b_generator");
		Assert(!string.IsNullOrWhiteSpace(generatorDefinition.PowerFuelMaterialId),
			"The generator's fuel requirement must resolve through the real logistics material catalog.");
		Assert(catalog.TryGetLogisticsMaterial(generatorDefinition.PowerFuelMaterialId!, out LogisticsMaterialDefinition fuelMaterial),
			"The generator's fuel requirement must resolve through the real logistics material catalog.");
		long expectedFuelUnits = checked((long)Math.Floor(generatorDefinition.PowerInitialFuelKg / fuelMaterial.MassKgPerUnit + 1e-8));
		expectedAddedLogistics[ fuelMaterial.Id ] = checked(expectedAddedLogistics.GetValueOrDefault(fuelMaterial.Id) + expectedFuelUnits);
		foreach ((string materialId, long expectedDelta) in expectedAddedLogistics)
		{
			long baseQuantity = basePreview.LogisticsNeeds.Where(need => need.MaterialId == materialId).Sum(need => need.Quantity);
			long completeQuantity = completePreview.LogisticsNeeds.Where(need => need.MaterialId == materialId).Sum(need => need.Quantity);
			Assert(completeQuantity - baseQuantity == expectedDelta,
				$"Initial ammo and power-fuel logistics preview must include the exact authored delta for {materialId}: expected {expectedDelta}, got {completeQuantity - baseQuantity}.");
		}
		BudgetScenarioLogisticsNeed fuelNeed = completePreview.LogisticsNeeds.Single(need =>
			need.MaterialId == fuelMaterial.Id && need.Purpose == "电源初始燃料库存");
		Assert(Math.Abs(fuelNeed.GrossMassKg - generatorDefinition.PowerInitialFuelKg) < 1e-8,
			"Power-fuel logistics must retain its catalog mass in the initial-placement preview.");

		BudgetScenarioInitialAsset[] missingPowerAssets = session.GetInitialAssets().ToArray();
		missingPowerAssets.Single(asset => asset.RequestId == radarId).PowerSourceAssetRequestId = null;
		Assert(session.TryReplaceInitialAssets(missingPowerAssets, out reason),
			"The editor must allow a required relationship to be staged temporarily so the Core preview can explain it: " + reason);
		BudgetScenarioPlacementPreview missingPowerPreview = session.GetInitialAssetPlacementPreview();
		Assert(!missingPowerPreview.IsValid && missingPowerPreview.ValidationIssues.Any(issue =>
			issue.Contains(radarId, StringComparison.Ordinal) && issue.Contains("缺少必要直接电源", StringComparison.Ordinal)),
			"A powered radar without a direct source must fail the Core preview with an asset-specific requirement.");
		Assert(session.TryReplaceInitialAssets(completeAssets, out reason), "Restore the valid placement after testing missing power: " + reason);

		BudgetScenarioInitialAsset[] missingCommandAssets = session.GetInitialAssets().ToArray();
		missingCommandAssets.Single(asset => asset.RequestId == launcherId).CommandRootAssetRequestId = null;
		Assert(session.TryReplaceInitialAssets(missingCommandAssets, out reason),
			"The editor must allow the incomplete launcher link to be staged for an explicit Core preview failure: " + reason);
		BudgetScenarioPlacementPreview missingCommandPreview = session.GetInitialAssetPlacementPreview();
		Assert(!missingCommandPreview.IsValid && missingCommandPreview.ValidationIssues.Any(issue =>
			issue.Contains(launcherId, StringComparison.Ordinal) && issue.Contains("缺少必要的同系统指挥根", StringComparison.Ordinal)),
			"An independent Patriot launcher without its required same-system command/fire-control root must fail explicitly.");
		Assert(session.TryReplaceInitialAssets(completeAssets, out reason), "Restore the valid placement after testing missing command: " + reason);

		BudgetScenarioInitialAsset[] stalePowerAssets = session.GetInitialAssets().ToArray();
		stalePowerAssets.Single(asset => asset.RequestId == radarId).PowerSourceAssetRequestId = "r846-previous-world-generator";
		Assert(session.TryReplaceInitialAssets(stalePowerAssets, out reason),
			"A stale relationship reference must remain visible to Core validation rather than being hidden by editor staging: " + reason);
		BudgetScenarioPlacementPreview stalePowerPreview = session.GetInitialAssetPlacementPreview();
		Assert(!stalePowerPreview.IsValid && stalePowerPreview.ValidationIssues.Any(issue =>
			issue.Contains(radarId, StringComparison.Ordinal)
			&& issue.Contains("同一关卡内的单单位电源资产", StringComparison.Ordinal)),
			"A prior-world power request ID must not be rebound by name or proximity and must fail with an explicit same-scenario error.");
		Assert(session.TryReplaceInitialAssets(completeAssets, out reason), "Restore the valid placement after testing stale power: " + reason);

		BudgetScenarioInitialAsset[] staleCommandAssets = session.GetInitialAssets().ToArray();
		staleCommandAssets.Single(asset => asset.RequestId == launcherId).CommandRootAssetRequestId = "r846-neighbor-site-ecs";
		Assert(session.TryReplaceInitialAssets(staleCommandAssets, out reason),
			"A stale command-root reference must be stageable for an explicit Core validation failure: " + reason);
		BudgetScenarioPlacementPreview staleCommandPreview = session.GetInitialAssetPlacementPreview();
		Assert(!staleCommandPreview.IsValid && staleCommandPreview.ValidationIssues.Any(issue =>
			issue.Contains(launcherId, StringComparison.Ordinal)
			&& issue.Contains("同一关卡内的单单位资产", StringComparison.Ordinal)),
			"A command-root ID from another emplacement must not silently bind to a runtime entity or same-position unit.");
		Assert(session.TryReplaceInitialAssets(completeAssets, out reason), "Restore the valid placement after testing stale command root: " + reason);

		Assert(session.TryCloneInitialAssetGroup([radarId], 1.0, 0.0,
			out IReadOnlyList<string> partialCloneIds, out reason) && partialCloneIds.Count == 1,
			"Copying only one member of an externally connected group must create a separate stable asset for preview, not retain hidden old links: " + reason);
		BudgetScenarioInitialAsset partialClone = session.GetInitialAssets().Single(asset => asset.RequestId == partialCloneIds[0]);
		BudgetScenarioPlacementPreview partialClonePreview = session.GetInitialAssetPlacementPreview();
		Assert(partialClone.CommandRootAssetRequestId is null && partialClone.PowerSourceAssetRequestId is null
			&& !partialClonePreview.IsValid && partialClonePreview.ValidationIssues.Any(issue =>
				issue.Contains(partialClone.RequestId, StringComparison.Ordinal)
				&& issue.Contains("缺少必要直接电源", StringComparison.Ordinal)),
			"Relationships whose endpoints were not selected must be cleared on a clone and required links must then be reported by Core.");
		Assert(session.TryReplaceInitialAssets(completeAssets, out reason), "Remove the intentionally incomplete partial clone: " + reason);

		int assetCountBeforeRejectedCopy = session.GetInitialAssets().Count;
		Assert(!session.TryCloneInitialAssetGroup([headquartersId, radarId, generatorId, launcherId], 50_000.0, 0.0,
			out IReadOnlyList<string> rejectedCloneIds, out reason)
			&& rejectedCloneIds.Count == 0
			&& session.GetInitialAssets().Count == assetCountBeforeRejectedCopy,
			"An out-of-map group offset must reject the full copy atomically and leave the valid draft unchanged: " + reason);

		IReadOnlyList<string> copiedIds;
		using (var hiddenForm = new BudgetScenarioAuthoringForm(catalog))
		{
			Assert(hiddenForm.BindDraftForSelfTest(session, out reason),
				"The hidden authoring form must bind the Core placement preview, multi-select grid, and relationship columns: " + reason);
			Assert(hiddenForm.DuplicateInitialAssetGroupForSelfTest(
				[headquartersId, radarId, generatorId, launcherId], groupOffsetX, 0.0,
				out copiedIds, out reason),
				"The production authoring group-copy handler must place a selected full site using the requested map offset: " + reason);
		}
		Assert(copiedIds.Count == 4 && copiedIds.Distinct(StringComparer.Ordinal).Count() == 4
			&& copiedIds.All(id => completeAssets.All(asset => asset.RequestId != id)),
			"Group copy must assign a new stable request ID to every selected asset.");
		BudgetScenarioInitialAsset[] copiedAssets = session.GetInitialAssets()
			.Where(asset => copiedIds.Contains(asset.RequestId, StringComparer.Ordinal)).ToArray();
		BudgetScenarioInitialAsset copiedHeadquarters = copiedAssets.Single(asset => asset.DefinitionId == "patriot_ecs_cp");
		BudgetScenarioInitialAsset copiedRadar = copiedAssets.Single(asset => asset.DefinitionId == "patriot_mpq65");
		BudgetScenarioInitialAsset copiedGenerator = copiedAssets.Single(asset => asset.DefinitionId == "mep806b_generator");
		BudgetScenarioInitialAsset copiedLauncher = copiedAssets.Single(asset => asset.DefinitionId == "patriot_m903_pac3");
		Assert(copiedHeadquarters.RequestId != headquartersId
			&& copiedRadar.CommandRootAssetRequestId == copiedHeadquarters.RequestId
			&& copiedGenerator.CommandRootAssetRequestId == copiedHeadquarters.RequestId
			&& copiedLauncher.CommandRootAssetRequestId == copiedHeadquarters.RequestId
			&& copiedRadar.PowerSourceAssetRequestId == copiedGenerator.RequestId
			&& Math.Abs(copiedHeadquarters.XKm - groupX - groupOffsetX) < 1e-9
			&& Math.Abs(copiedRadar.XKm - groupX - 0.10 - groupOffsetX) < 1e-9
			&& Math.Abs(copiedGenerator.XKm - groupX - 0.12 - groupOffsetX) < 1e-9
			&& Math.Abs(copiedLauncher.XKm - groupX - 0.20 - groupOffsetX) < 1e-9,
			"A complete copied site must preserve exact relative placement and remap every command/power edge to the new group, never to the source site.");
		BudgetScenarioPlacementPreview copiedPreview = session.GetInitialAssetPlacementPreview();
		Assert(copiedPreview.IsValid
			&& copiedPreview.CommandGroupCount == completePreview.CommandGroupCount + 1
			&& copiedPreview.DirectPowerConnectionCount == completePreview.DirectPowerConnectionCount + 1
			&& copiedPreview.UnitCount == completePreview.UnitCount + 4,
			"A full group copy must produce a second valid independently powered/commanded site in the live Core preview.");

		if (!session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			|| identity is null)
			throw new InvalidOperationException("The copied site and full composition must publish only after formal Core scenario validation: " + reason);
		if (!BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) || library is null
			|| !library.TryResolve(identity, out BudgetScenarioPackageEntry? entry) || entry is null)
			throw new InvalidOperationException("The production package library must load the just-published group-placement package by exact identity: " + reason);
		BudgetScenarioTemplate packagedTemplate = entry.CreateTemplateCopy();
		BudgetScenarioInitialAsset[] packagedClones = packagedTemplate.InitialAssets
			.Where(asset => copiedIds.Contains(asset.RequestId, StringComparer.Ordinal)).ToArray();
		Assert(packagedTemplate.SchemaVersion == BudgetScenarioTemplate.CurrentSchemaVersion
			&& packagedClones.Length == 4
			&& packagedClones.Single(asset => asset.DefinitionId == "patriot_mpq65").CommandRootAssetRequestId
				== packagedClones.Single(asset => asset.DefinitionId == "patriot_ecs_cp").RequestId
			&& packagedClones.Single(asset => asset.DefinitionId == "patriot_mpq65").PowerSourceAssetRequestId
				== packagedClones.Single(asset => asset.DefinitionId == "mep806b_generator").RequestId,
			"Schema-17 package save/load must preserve the copied site's explicit stable command and direct-power references.");

		BudgetScenarioTemplate legacyRelationsTemplate = entry.CreateTemplateCopy();
		legacyRelationsTemplate.SchemaVersion = BudgetScenarioTemplate.InitialAssetRelationshipsSchemaVersion - 1;
		legacyRelationsTemplate.Rules.ScenarioId = "scenario.r846-legacy-relations";
		legacyRelationsTemplate.Rules.ScenarioName = "R846 legacy relation rejection";
		legacyRelationsTemplate.Rules.ScenarioPackageVersion = string.Empty;
		legacyRelationsTemplate.Rules.ScenarioPackageContentSha256 = string.Empty;
		string legacyRoot = Path.Combine(root, "r846-legacy-relations");
		BudgetScenarioPackageManifest legacyManifest = new()
		{
			Id = legacyRelationsTemplate.Rules.ScenarioId,
			Name = legacyRelationsTemplate.Rules.ScenarioName,
			Version = "1.0.0",
			RequiredScenarioSchemaVersion = legacyRelationsTemplate.SchemaVersion
		};
		Assert(!BudgetScenarioLibrary.TrySaveNew(legacyRoot, legacyManifest, legacyRelationsTemplate,
			catalog, null, out _, out string legacyReason)
			&& legacyReason.Contains("旧版预算关包不能声明尚未支持的稳定指挥根/直接供电关系", StringComparison.Ordinal)
			&& !Directory.Exists(legacyRoot),
			"Schema versions predating explicit relationships must reject relation-bearing package data before writing files.");

		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(packagedTemplate, catalog, null,
			out SimulationWorld? firstWorld, out reason) && firstWorld is not null,
			"The first fresh Core world must be constructible from the immutable package template: " + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateFromTemplate(entry.CreateTemplateCopy(), catalog, null,
			out SimulationWorld? secondWorld, out reason) && secondWorld is not null,
			"A second fresh Core world must be constructible independently from the same immutable package: " + reason);
		void AssertWorldRelationships(SimulationWorld world, double offset)
		{
			Unit ecs = world.Units.Single(unit => unit.Definition.Id == "patriot_ecs_cp"
				&& Math.Abs(unit.X - groupX - offset) < 1e-9 && Math.Abs(unit.Y - groupY) < 1e-9);
			Unit radar = world.Units.Single(unit => unit.Definition.Id == "patriot_mpq65"
				&& Math.Abs(unit.X - groupX - 0.10 - offset) < 1e-9 && Math.Abs(unit.Y - groupY) < 1e-9);
			Unit generator = world.Units.Single(unit => unit.Definition.Id == "mep806b_generator"
				&& Math.Abs(unit.X - groupX - 0.12 - offset) < 1e-9 && Math.Abs(unit.Y - groupY) < 1e-9);
			Unit launcher = world.Units.Single(unit => unit.Definition.Id == "patriot_m903_pac3"
				&& Math.Abs(unit.X - groupX - 0.20 - offset) < 1e-9 && Math.Abs(unit.Y - groupY) < 1e-9);
			Assert(radar.CommandRootUnitId == ecs.Id && launcher.CommandRootUnitId == ecs.Id
				&& generator.CommandRootUnitId == ecs.Id && radar.PowerSourceUnitId == generator.Id
				&& ReferenceEquals(world.GetUnit(radar.CommandRootUnitId.Value), ecs)
				&& ReferenceEquals(world.GetUnit(radar.PowerSourceUnitId.Value), generator),
				"Every candidate world must resolve stable request references only to that world's newly created unit identities.");
			Assert(!world.TrySetCommandRootAssociation(radar, ecs, out string runtimeEditReason)
				&& runtimeEditReason.Contains("当前战斗阶段", StringComparison.Ordinal),
				"The internal initial-scenario relation path must not open the public runtime relationship editor for a budget match.");
		}
		AssertWorldRelationships(firstWorld!, 0.0);
		AssertWorldRelationships(firstWorld!, groupOffsetX);
		AssertWorldRelationships(secondWorld!, 0.0);
		AssertWorldRelationships(secondWorld!, groupOffsetX);
		Unit firstWorldHeadquarters = firstWorld!.Units.Single(unit => unit.Definition.Id == "patriot_ecs_cp"
			&& Math.Abs(unit.X - groupX) < 1e-9 && Math.Abs(unit.Y - groupY) < 1e-9);
		Unit secondWorldHeadquarters = secondWorld!.Units.Single(unit => unit.Definition.Id == "patriot_ecs_cp"
			&& Math.Abs(unit.X - groupX) < 1e-9 && Math.Abs(unit.Y - groupY) < 1e-9);
		Assert(!ReferenceEquals(firstWorldHeadquarters, secondWorldHeadquarters),
			"Package world creation must not share mutable unit instances across matches.");
	}

	private static void RunAuthoredRoleLifecycleTests(SimulationContentCatalog catalog, string root)
	{
		string defenseRoot = Path.Combine(root, "r764-authored-defense");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(defenseRoot,
			"scenario.r764-authored-defense", "R764 作者化防守闭环", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? defenseDraft, out string reason)
			&& defenseDraft is not null,
			"防守职责回归必须从正式防御预设创建独立作者关卡：" + reason);
		BudgetScenarioAuthoringSession defenseSession = defenseDraft!;
		BudgetScenarioObjectiveSet[] defenseObjectives =
		[
			new BudgetScenarioObjectiveSet
			{
				VictoryFaction = Faction.Attacker,
				Conditions =
				[
					new BudgetScenarioObjective
					{
						Id = "r764.attacker.destroy-hq",
						Kind = BudgetScenarioObjectiveKind.DestroyAsset,
						AssetRequestId = "starter-headquarters"
					}
				]
			},
			new BudgetScenarioObjectiveSet
			{
				VictoryFaction = Faction.Defender,
				Conditions =
				[
					new BudgetScenarioObjective
					{
						Id = "r764.defender.hold-hq",
						Kind = BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime,
						AssetRequestId = "starter-headquarters",
						RequiredSimulationSeconds = 0.1
					}
				]
			}
		];
		BudgetScenarioPackageIdentity? defenseIdentity = null;
		Assert(defenseSession.TryReplaceMissionObjectiveSets(defenseObjectives, out reason)
			&& defenseSession.TryPublishNewVersion("1.0.0", out defenseIdentity, out reason)
			&& defenseIdentity is not null,
			"防守关必须经独立作者规则校验并发布不可变版本：" + reason);
		BudgetScenarioPackageIdentity defensePackageIdentity = defenseIdentity
			?? throw new InvalidOperationException("作者化防守关发布成功但未返回版本身份。");
		Assert(BudgetScenarioLibrary.TryOpen(defenseRoot, catalog, null,
			out BudgetScenarioLibrary? defenseLibrary, out reason) && defenseLibrary is not null,
			"正式游戏侧必须能够重新加载作者发布的防守关：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(defensePackageIdentity.Id, catalog, null, defenseLibrary,
			out SimulationWorld? defenseWorldValue, out reason) && defenseWorldValue is not null,
			"防守关必须经正式包目录与Core场景工厂创建运行世界：" + reason);
		SimulationWorld defenseSourceWorld = defenseWorldValue!;
		SavedGameState defenseInitialState = defenseSourceWorld.ExportState();
		SavedGameState defensePreDeploymentSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(defenseInitialState))
			?? throw new InvalidOperationException("作者化防守部署前存档无法往返序列化。");
		SimulationWorld partialStepReference = new(20261026, catalog);
		Assert(partialStepReference.ImportState(defensePreDeploymentSave, out reason)
			&& partialStepReference.StartFreeBattle(out reason),
			"定步余量回归必须从正式防守关部署前存档恢复并开始战斗：" + reason);
		partialStepReference.Update(0.025);
		SavedGameState partialStepSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(partialStepReference.ExportState()))
			?? throw new InvalidOperationException("部分固定步防守存档无法往返序列化。");
		Assert(Math.Abs(partialStepSave.ElapsedSimulationSeconds) < 1e-12
			&& Math.Abs(partialStepSave.SimulationTimeRemainderSeconds - 0.025) < 1e-12,
			"小于一个Core固定步的增量必须保留为存档中的时间余量，而不能提前推进模拟。");
		SimulationWorld partialStepResumed = new(20261026, catalog);
		Assert(partialStepResumed.ImportState(partialStepSave, out reason)
			&& Math.Abs(partialStepResumed.ElapsedSimulationSeconds) < 1e-12
			&& Math.Abs(partialStepResumed.SimulationTimeRemainderSeconds - 0.025) < 1e-12,
			"运行存档必须原样保留不足一个固定步的仿真余量：" + reason);
		partialStepReference.Update(0.025);
		partialStepResumed.Update(0.025);
		SavedGameState partialStepReferenceContinued = partialStepReference.ExportState();
		SavedGameState partialStepResumedContinued = partialStepResumed.ExportState();
		Assert(Math.Abs(partialStepReferenceContinued.ElapsedSimulationSeconds - 0.05) < 1e-12
			&& Math.Abs(partialStepResumedContinued.ElapsedSimulationSeconds - 0.05) < 1e-12
			&& partialStepReferenceContinued.SimulationTimeRemainderSeconds == partialStepResumedContinued.SimulationTimeRemainderSeconds
			&& string.Equals(System.Text.Json.JsonSerializer.Serialize(partialStepReferenceContinued),
				System.Text.Json.JsonSerializer.Serialize(partialStepResumedContinued), StringComparison.Ordinal),
			"存读档前后补齐同一0.025秒增量时，固定步状态必须与不中断的权威世界逐字段一致。");
		SimulationWorld pausedRemainderSource = new(20261026, catalog);
		Assert(pausedRemainderSource.ImportState(defensePreDeploymentSave, out reason)
			&& pausedRemainderSource.StartFreeBattle(out reason),
			"暂停余量回归必须从相同防守关初态开始战斗：" + reason);
		pausedRemainderSource.Update(0.025);
		pausedRemainderSource.IsPaused = true;
		SavedGameState pausedRemainderSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(pausedRemainderSource.ExportState()))
			?? throw new InvalidOperationException("暂停中的固定步余量存档无法往返序列化。");
		SimulationWorld pausedRemainderResumed = new(20261026, catalog);
		Assert(pausedRemainderResumed.ImportState(pausedRemainderSave, out reason)
			&& pausedRemainderResumed.BattleStarted && pausedRemainderResumed.IsPaused
			&& Math.Abs(pausedRemainderResumed.ElapsedSimulationSeconds) < 1e-12
			&& Math.Abs(pausedRemainderResumed.SimulationTimeRemainderSeconds - 0.025) < 1e-12,
			"暂停态存档必须同时恢复未满固定步的0.025秒余量：" + reason);
		pausedRemainderResumed.Update(0.5);
		Assert(pausedRemainderResumed.IsPaused && Math.Abs(pausedRemainderResumed.ElapsedSimulationSeconds) < 1e-12
			&& Math.Abs(pausedRemainderResumed.SimulationTimeRemainderSeconds - 0.025) < 1e-12,
			"暂停态长帧不能消耗、覆盖或额外累积已存的固定步余量：" + reason);
		SimulationWorld pausedRemainderReference = new(20261026, catalog);
		Assert(pausedRemainderReference.ImportState(defensePreDeploymentSave, out reason)
			&& pausedRemainderReference.StartFreeBattle(out reason),
			"暂停余量参考世界必须从相同防守关初态开始战斗：" + reason);
		pausedRemainderReference.Update(0.025);
		pausedRemainderReference.IsPaused = true;
		pausedRemainderReference.Update(0.5);
		pausedRemainderReference.IsPaused = false;
		pausedRemainderReference.Update(0.025);
		pausedRemainderResumed.IsPaused = false;
		pausedRemainderResumed.Update(0.025);
		SavedGameState pausedRemainderReferenceContinued = pausedRemainderReference.ExportState();
		SavedGameState pausedRemainderResumedContinued = pausedRemainderResumed.ExportState();
		Assert(Math.Abs(pausedRemainderReferenceContinued.ElapsedSimulationSeconds - 0.05) < 1e-12
			&& Math.Abs(pausedRemainderResumedContinued.ElapsedSimulationSeconds - 0.05) < 1e-12
			&& pausedRemainderReferenceContinued.SimulationTimeRemainderSeconds
				== pausedRemainderResumedContinued.SimulationTimeRemainderSeconds
			&& string.Equals(System.Text.Json.JsonSerializer.Serialize(pausedRemainderReferenceContinued),
				System.Text.Json.JsonSerializer.Serialize(pausedRemainderResumedContinued), StringComparison.Ordinal),
			"暂停期间保留的固定步余量在恢复续跑后必须与未存档的等价暂停路径逐字段一致。");
		SimulationWorld defenseWorld = new(20261026, catalog);
		Assert(defenseWorld.ImportState(defensePreDeploymentSave, out reason)
			&& defenseWorld.PlayerFaction == Faction.Defender && !defenseWorld.BattleStarted && defenseWorld.IsPaused
			&& defenseWorld.ActiveBudgetRules?.ScenarioPackageContentSha256 == defensePackageIdentity.ContentSha256
			&& defenseWorld.Units.Any(unit => unit.Faction == Faction.Defender && unit.Definition.Kind == UnitKind.Headquarters)
			&& defenseWorld.Units.Any(unit => unit.Faction == Faction.Attacker && unit.Definition.Id == "su34")
			&& defenseWorld.GetBudgetLedgerSnapshot().Any(entry => entry.RequestId == "starter-hostile-aircraft")
			&& defenseWorld.TryGetBudgetBalance(Faction.Defender, out long defenderPreDeploymentBalance, out reason)
			&& defenderPreDeploymentBalance == 500_000_000
			&& defenseWorld.TryGetBudgetBalance(Faction.Attacker, out long attackerPreDeploymentBalance, out reason)
			&& attackerPreDeploymentBalance == 300_000_000,
			"防守关部署前存档恢复必须保留玩家阵营、双边初始资产、AI资产账本、关卡身份与双方预算：" + reason);
		Assert(defenseWorld.StartFreeBattle(out reason),
			"恢复后的正式防守职责场景必须通过正常开战命令：" + reason);
		int defenseHostileUnitId = defenseWorld.Units.Single(unit => unit.Faction == Faction.Attacker
			&& unit.Definition.Id == "su34").Id;
		defenseWorld.Update(0.05);
		SavedGameState defenseActiveSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(defenseWorld.ExportState()))
			?? throw new InvalidOperationException("作者化防守战斗中存档无法往返序列化。");
		SimulationWorld defenseActiveResumed = new(20261026, catalog);
		Assert(defenseActiveResumed.ImportState(defenseActiveSave, out reason),
			"防守战斗中存档必须能由Core恢复：" + reason);
		SavedGameState defenseActiveResumedState = defenseActiveResumed.ExportState();
		Assert(defenseActiveResumed.BattleStarted && !defenseActiveResumed.IsPaused
			&& Math.Abs(defenseActiveResumed.ElapsedSimulationSeconds - 0.05) < 1e-9
			&& defenseActiveResumed.PlayerFaction == Faction.Defender
			&& defenseActiveResumed.ActiveBudgetRules?.ScenarioPackageContentSha256 == defensePackageIdentity.ContentSha256
			&& defenseActiveResumedState.Units.Single(unit => unit.Id == defenseHostileUnitId).IsAlive
			&& defenseActiveResumedState.Units.Single(unit => unit.Id == defenseHostileUnitId)
				.MissionTask?.TaskId == "starter.attacker.approach"
			&& defenseActiveResumed.GetBudgetLedgerSnapshot().Any(entry => entry.RequestId == "starter-hostile-aircraft")
			&& defenseActiveResumed.TryGetBudgetBalance(Faction.Defender, out long resumedDefenderBalance, out reason)
			&& resumedDefenderBalance == 500_000_000
			&& defenseActiveResumed.TryGetBudgetBalance(Faction.Attacker, out long resumedAttackerBalance, out reason)
			&& resumedAttackerBalance == 300_000_000,
			"防守战斗中存档必须恢复计时、玩家阵营、敌方AI任务/实体、作者包身份与双方预算：" + reason);
		defenseActiveResumed.IsPaused = true;
		SavedGameState defensePausedActiveSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(defenseActiveResumed.ExportState()))
			?? throw new InvalidOperationException("作者化防守暂停战斗存档无法往返序列化。");
		SimulationWorld defensePausedResumed = new(20261026, catalog);
		Assert(defensePausedResumed.ImportState(defensePausedActiveSave, out reason)
			&& defensePausedResumed.BattleStarted && defensePausedResumed.IsPaused
			&& Math.Abs(defensePausedResumed.ElapsedSimulationSeconds - 0.05) < 1e-9
			&& defensePausedResumed.ActiveBudgetRules?.ScenarioPackageContentSha256 == defensePackageIdentity.ContentSha256,
			"暂停中的预算战斗存档必须保留开战态、暂停态、时钟与精确关卡包身份：" + reason);
		defensePausedResumed.Update(0.5);
		Assert(defensePausedResumed.IsPaused && defensePausedResumed.Outcome is null
			&& Math.Abs(defensePausedResumed.ElapsedSimulationSeconds - 0.05) < 1e-9,
			"暂停态恢复后即使收到较长帧增量也不得推进仿真时钟或触发计时目标：" + reason);
		defensePausedResumed.IsPaused = false;
		defensePausedResumed.Update(0.05);
		Assert(defensePausedResumed.Outcome == "预算作战胜利：防守方完成关卡目标。" && defensePausedResumed.IsPaused,
			"恢复运行并继续达到目标时刻后必须由Core结算防守胜利并暂停：" + (defensePausedResumed.Outcome ?? "无结算结果"));
		SavedGameState defenseOutcomeSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(defensePausedResumed.ExportState()))
			?? throw new InvalidOperationException("作者化防守胜利存档无法往返序列化。");
		SimulationWorld defenseResumed = new(20261026, catalog);
		Assert(defenseResumed.ImportState(defenseOutcomeSave, out reason)
			&& defenseResumed.Outcome == defensePausedResumed.Outcome && defenseResumed.IsPaused
			&& defenseResumed.ActiveBudgetRules?.ScenarioPackageContentSha256 == defensePackageIdentity.ContentSha256,
			"防守胜利结算及精确关卡包身份必须通过现有运行存档恢复：" + reason);
		Assert(BudgetMatchScenarioFactory.TryRestart(defenseResumed, catalog,
			out SimulationWorld? defenseRetryValue, out reason, null, defenseLibrary)
			&& defenseRetryValue is not null,
			"防守关重试必须解析存档引用的同版本作者包：" + reason);
		SimulationWorld defenseRetry = defenseRetryValue!;
		Assert(!ReferenceEquals(defenseRetry, defenseResumed) && !defenseRetry.BattleStarted
			&& defenseRetry.IsPaused && defenseRetry.Outcome is null && defenseRetry.ElapsedSimulationSeconds == 0.0
			&& defenseRetry.Units.Select(unit => (unit.Id, unit.Definition.Id, unit.Faction, unit.X, unit.Y))
				.SequenceEqual(defenseInitialState.Units.OrderBy(unit => unit.Id)
					.Select(unit => (unit.Id, unit.DefinitionId, unit.Faction, unit.X, unit.Y)))
			&& defenseRetry.Projectiles.Count == 0
			&& defenseRetry.ActiveBudgetRules?.ScenarioPackageContentSha256 == defensePackageIdentity.ContentSha256,
			"防守关胜利后重试必须回到同包初始单位、位置、暂停状态且清除战斗残留：" + reason);
		Assert(defenseRetry.StartFreeBattle(out reason), "防守关干净重试后的第二局必须允许重新开战：" + reason);
		Unit retryHeadquarters = defenseRetry.Units.Single(unit => unit.Definition.Kind == UnitKind.Headquarters
			&& unit.Faction == Faction.Defender);
		retryHeadquarters.IsAlive = false;
		defenseRetry.Update(0.05);
		Assert(defenseRetry.Outcome == "预算作战胜利：进攻方完成关卡目标。" && defenseRetry.IsPaused,
			"防守目标被摧毁时必须结算对方胜利，让失败原因对应到实际目标状态：" + (defenseRetry.Outcome ?? "无结算结果"));

		string attackRoot = Path.Combine(root, "r764-authored-attack");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(attackRoot,
			"scenario.r764-authored-attack", "R764 作者化进攻闭环", BudgetMatchScenarioFactory.StarterAttackScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? attackDraft, out reason)
			&& attackDraft is not null,
			"进攻职责回归必须从正式进攻预设创建独立作者关卡：" + reason);
		BudgetScenarioAuthoringSession attackSession = attackDraft!;
		BudgetScenarioObjectiveSet[] attackObjectives =
		[
			new BudgetScenarioObjectiveSet
			{
				VictoryFaction = Faction.Attacker,
				Conditions =
				[
					new BudgetScenarioObjective
					{
						Id = "r764.attacker.destroy-hq",
						Kind = BudgetScenarioObjectiveKind.DestroyAsset,
						AssetRequestId = "attack-starter-headquarters"
					}
				]
			},
			new BudgetScenarioObjectiveSet
			{
				VictoryFaction = Faction.Defender,
				Conditions =
				[
					new BudgetScenarioObjective
					{
						Id = "r764.defender.hold-hq",
						Kind = BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime,
						AssetRequestId = "attack-starter-headquarters",
						RequiredSimulationSeconds = 0.1
					}
				]
			}
		];
		BudgetScenarioPackageIdentity? attackIdentity = null;
		Assert(attackSession.TryReplaceMissionObjectiveSets(attackObjectives, out reason)
			&& attackSession.TryPublishNewVersion("1.0.0", out attackIdentity, out reason)
			&& attackIdentity is not null,
			"进攻关必须经独立作者规则校验并发布不可变版本：" + reason);
		BudgetScenarioPackageIdentity attackPackageIdentity = attackIdentity
			?? throw new InvalidOperationException("作者化进攻关发布成功但未返回版本身份。");
		Assert(BudgetScenarioLibrary.TryOpen(attackRoot, catalog, null,
			out BudgetScenarioLibrary? attackLibrary, out reason) && attackLibrary is not null,
			"正式游戏侧必须能够重新加载作者发布的进攻关：" + reason);
		Assert(BudgetMatchScenarioFactory.TryCreateScenario(attackPackageIdentity.Id, catalog, null, attackLibrary,
			out SimulationWorld? attackWorldValue, out reason) && attackWorldValue is not null,
			"进攻关必须经正式包目录与Core场景工厂创建运行世界：" + reason);
		SimulationWorld sourceAttackWorld = attackWorldValue!;
		SavedGameState attackInitialState = sourceAttackWorld.ExportState();
		SavedGameState preDeploymentSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(attackInitialState))
			?? throw new InvalidOperationException("作者化进攻部署前存档无法序列化。");
		SimulationWorld attackWorld = new(20261026, catalog);
		Assert(attackWorld.ImportState(preDeploymentSave, out reason)
			&& attackWorld.ActiveBudgetRules?.ScenarioPackageContentSha256 == attackPackageIdentity.ContentSha256
			&& attackWorld.PlayerFaction == Faction.Attacker && !attackWorld.BattleStarted && attackWorld.IsPaused
			&& !attackWorld.Units.Any(unit => unit.IsAlive && unit.Faction == Faction.Attacker)
			&& attackWorld.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Purchase) == 1
			&& attackWorld.GetBudgetLedgerSnapshot().Any(entry => entry.RequestId == "attack-starter-ai-defense-purchase")
			&& attackWorld.TryGetBudgetBalance(Faction.Attacker, out long preDeploymentBalance, out reason)
			&& preDeploymentBalance == 500_000_000,
			"进攻关部署阶段存档恢复必须保留玩家阵营、无玩家单位的初始状态、AI编组采购和双方预算：" + reason);
		string missingAttackerReason = string.Empty;
		Assert(attackWorld.PlayerFaction == Faction.Attacker
			&& !attackWorld.Units.Any(unit => unit.IsAlive && unit.Faction == Faction.Attacker)
			&& !attackWorld.StartFreeBattle(out missingAttackerReason)
			&& missingAttackerReason.Contains("双方至少各有一个有效单位", StringComparison.Ordinal)
			&& !attackWorld.BattleStarted && attackWorld.IsPaused,
			"进攻关未部署玩家单位时必须拒绝开战、给出准确原因并保持部署状态：" + missingAttackerReason);
		Unit? deployedAttacker = null;
		Assert(attackWorld.TryGetBudgetPurchaseQuote("f16c", Faction.Attacker, 60.0, 105.0, null,
			out BudgetPurchaseQuote? attackerQuote, out reason) && attackerQuote is not null
			&& attackWorld.TryCommitBudgetPurchase("r764-attacker-deployment", attackerQuote!,
				out deployedAttacker, out _, out reason) && deployedAttacker is not null,
			"进攻方必须能在正式部署阶段以Core预算报价和账本交易购买飞机：" + reason);
		long attackBudgetBeforeSortie = attackWorld.TryGetBudgetBalance(Faction.Attacker,
			out long beforeSortieBalance, out reason) ? beforeSortieBalance
			: throw new InvalidOperationException("作者化进攻关无法读取采购后余额：" + reason);
		Assert(attackWorld.StartFreeBattle(out reason), "完成部署后必须通过正常开战命令进入进攻任务：" + reason);
		attackWorld.Update(0.05);
		SavedGameState activeAttackSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(attackWorld.ExportState()))
			?? throw new InvalidOperationException("作者化进攻战斗中存档无法往返序列化。");
		SimulationWorld activeAttackResumed = new(20261026, catalog);
		Assert(activeAttackResumed.ImportState(activeAttackSave, out reason)
			&& activeAttackResumed.BattleStarted && !activeAttackResumed.IsPaused
			&& Math.Abs(activeAttackResumed.ElapsedSimulationSeconds - 0.05) < 1e-9
			&& activeAttackResumed.PlayerFaction == Faction.Attacker
			&& activeAttackResumed.ActiveBudgetRules?.ScenarioPackageContentSha256 == attackPackageIdentity.ContentSha256
			&& activeAttackResumed.GetUnit(deployedAttacker!.Id) is Unit resumedAttacker
				&& resumedAttacker.IsAlive && resumedAttacker.Definition.Id == "f16c"
			&& activeAttackResumed.GetBudgetLedgerSnapshot().Any(entry => entry.RequestId == "r764-attacker-deployment"
				&& entry.Kind == BudgetLedgerEntryKind.Purchase)
			&& activeAttackResumed.TryGetBudgetBalance(Faction.Attacker, out long activeAttackBalance, out reason)
			&& activeAttackBalance == attackBudgetBeforeSortie,
			"进攻战斗中存档必须恢复计时/暂停态、玩家阵营、部署飞机、采购账本与相同预算：" + reason);
		Unit attackHeadquarters = activeAttackResumed.GetBudgetLedgerSnapshot()
			.Single(entry => entry.RequestId == "attack-starter-headquarters").Units
			.Select(snapshot => activeAttackResumed.GetUnit(snapshot.UnitId)).Single(unit => unit is not null)!;
		attackHeadquarters.IsAlive = false;
		activeAttackResumed.Update(0.05);
		Assert(activeAttackResumed.Outcome == "预算作战胜利：进攻方完成关卡目标。" && activeAttackResumed.IsPaused,
			"进攻方按作者目标摧毁HQ资产后必须由Core结算胜利：" + (activeAttackResumed.Outcome ?? "无结算结果"));
		SavedGameState attackOutcomeSave = System.Text.Json.JsonSerializer.Deserialize<SavedGameState>(
			System.Text.Json.JsonSerializer.Serialize(activeAttackResumed.ExportState()))
			?? throw new InvalidOperationException("作者化进攻胜利存档无法往返序列化。");
		SimulationWorld terminalAttackResumed = new(20261026, catalog);
		Assert(terminalAttackResumed.ImportState(attackOutcomeSave, out reason)
			&& terminalAttackResumed.Outcome == activeAttackResumed.Outcome && terminalAttackResumed.IsPaused
			&& terminalAttackResumed.ActiveBudgetRules?.ScenarioPackageContentSha256 == attackPackageIdentity.ContentSha256,
			"进攻胜利、采购账本及精确作者包身份必须通过现有运行存档恢复：" + reason);
		Assert(BudgetMatchScenarioFactory.TryRestart(terminalAttackResumed, catalog,
			out SimulationWorld? attackRetryValue, out reason, null, attackLibrary)
			&& attackRetryValue is not null,
			"进攻关重试必须按精确版本/内容身份恢复作者包：" + reason);
		SimulationWorld attackRetry = attackRetryValue!;
		Assert(!ReferenceEquals(attackRetry, terminalAttackResumed) && !attackRetry.BattleStarted
			&& attackRetry.IsPaused && attackRetry.Outcome is null && attackRetry.ElapsedSimulationSeconds == 0.0
			&& attackRetry.Units.Select(unit => (unit.Id, unit.Definition.Id, unit.Faction, unit.X, unit.Y))
				.SequenceEqual(attackInitialState.Units.OrderBy(unit => unit.Id)
					.Select(unit => (unit.Id, unit.DefinitionId, unit.Faction, unit.X, unit.Y)))
			&& attackRetry.Projectiles.Count == 0
			&& attackRetry.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Purchase) == 1
			&& attackRetry.GetBudgetLedgerSnapshot().Any(entry => entry.RequestId == "attack-starter-ai-defense-purchase")
			&& !attackRetry.GetBudgetLedgerSnapshot().Any(entry => entry.RequestId == "r764-attacker-deployment")
			&& attackRetry.TryGetBudgetBalance(Faction.Attacker, out long retryAttackerBalance, out reason)
			&& retryAttackerBalance == 500_000_000
			&& attackBudgetBeforeSortie < retryAttackerBalance
			&& attackRetry.ActiveBudgetRules?.ScenarioPackageContentSha256 == attackPackageIdentity.ContentSha256,
			"进攻关重试必须保留AI预置采购、返还玩家部署支出并清除玩家单位与旧战斗引用：" + reason);
		string retryMissingAttackerReason = string.Empty;
		Assert(!attackRetry.StartFreeBattle(out retryMissingAttackerReason)
			&& retryMissingAttackerReason.Contains("双方至少各有一个有效单位", StringComparison.Ordinal)
			&& attackRetry.Units.Count == attackInitialState.Units.Count,
			"重试恢复后必须清除上一局进攻单位，仍需重新部署且失败原因保持准确：" + retryMissingAttackerReason);
		Unit? failedSortie = null;
		Assert(attackRetry.TryGetBudgetPurchaseQuote("f16c", Faction.Attacker, 60.0, 105.0, null,
			out BudgetPurchaseQuote? failedSortieQuote, out reason) && failedSortieQuote is not null
			&& attackRetry.TryCommitBudgetPurchase("r764-attacker-failed-sortie", failedSortieQuote!,
				out failedSortie, out _, out reason) && failedSortie is not null
			&& attackRetry.StartFreeBattle(out reason),
			"进攻失败回归必须通过同一预算部署事务再开始新一轮任务：" + reason);
		failedSortie!.IsAlive = false;
		attackRetry.Update(0.1);
		Assert(attackRetry.Outcome == "预算作战胜利：防守方完成关卡目标。" && attackRetry.IsPaused,
			"进攻单位失效且HQ仍安全时必须结算明确的防守方胜利原因：" + (attackRetry.Outcome ?? "无结算结果"));

		Console.WriteLine("BUDGET-AUTHORED-ROLE-LIFECYCLE: authored-defense predeployment-save, partial-fixed-step-remainder-save/load-equivalence, paused-partial-step-remainder-save-equivalence, active-save, paused-save/frozen-time/resume, defender-win/save/retry/attacker-win and authored-attack predeployment-save, deployment-rejection, active-save, attacker-win/save/retry/defender-win=PASS");
	}

	private static BudgetScenarioInitialAiTask CopyTask(BudgetScenarioInitialAiTask source,
		string? assetRequestId = null, double? waypointXKm = null,
		double? secondaryWaypointXKm = null, double? secondaryWaypointYKm = null,
		double? patrolRadiusKm = null) => new()
	{
		Id = source.Id,
		UnitAssetRequestId = assetRequestId ?? source.UnitAssetRequestId,
		Kind = source.Kind,
		WaypointXKm = waypointXKm ?? source.WaypointXKm,
		WaypointYKm = source.WaypointYKm,
		SecondaryWaypointXKm = secondaryWaypointXKm ?? source.SecondaryWaypointXKm,
		SecondaryWaypointYKm = secondaryWaypointYKm ?? source.SecondaryWaypointYKm,
		PatrolRadiusKm = patrolRadiusKm ?? source.PatrolRadiusKm
	};

	private static BudgetScenarioReinforcementEvent CopyReinforcement(BudgetScenarioReinforcementEvent source,
		double? triggerAtSimulationSeconds = null, string? airportRequestId = null,
		int? maximumOccurrences = null, double? repeatIntervalSeconds = null,
		string? targetObjectiveId = null, UnitMissionTaskKind? missionTaskKind = null,
		double? missionTaskWaypointXKm = null,
		double? missionTaskSecondaryWaypointXKm = null, double? missionTaskSecondaryWaypointYKm = null,
		double? missionTaskPatrolRadiusKm = null) => new()
	{
		Id = source.Id,
		TriggerKind = source.TriggerKind,
		TriggerAtSimulationSeconds = triggerAtSimulationSeconds ?? source.TriggerAtSimulationSeconds,
		TriggerAssetRequestId = source.TriggerAssetRequestId,
		TriggerMissionTaskId = source.TriggerMissionTaskId,
		TriggerEventId = source.TriggerEventId,
		Faction = source.Faction,
		MaximumOccurrences = maximumOccurrences ?? source.MaximumOccurrences,
		RepeatIntervalSeconds = repeatIntervalSeconds ?? source.RepeatIntervalSeconds,
		CancelIfAssetDestroyedRequestId = source.CancelIfAssetDestroyedRequestId,
		ContinueAfterFailure = source.ContinueAfterFailure,
		Actions = source.Actions.Select((action, index) => new BudgetScenarioEventAction
		{
			Kind = action.Kind,
			EntryAirportAssetRequestId = index == 0 ? airportRequestId ?? action.EntryAirportAssetRequestId : action.EntryAirportAssetRequestId,
			AircraftDefinitionId = action.AircraftDefinitionId,
			TargetAssetRequestId = action.TargetAssetRequestId,
			TargetObjectiveId = index == 0 ? targetObjectiveId ?? action.TargetObjectiveId : action.TargetObjectiveId,
			MissionTaskId = action.MissionTaskId,
			MissionTaskKind = index == 0 ? missionTaskKind ?? action.MissionTaskKind : action.MissionTaskKind,
			MissionTaskWaypointXKm = index == 0 ? missionTaskWaypointXKm ?? action.MissionTaskWaypointXKm : action.MissionTaskWaypointXKm,
			MissionTaskWaypointYKm = action.MissionTaskWaypointYKm,
			MissionTaskSecondaryWaypointXKm = index == 0 ? missionTaskSecondaryWaypointXKm ?? action.MissionTaskSecondaryWaypointXKm : action.MissionTaskSecondaryWaypointXKm,
			MissionTaskSecondaryWaypointYKm = index == 0 ? missionTaskSecondaryWaypointYKm ?? action.MissionTaskSecondaryWaypointYKm : action.MissionTaskSecondaryWaypointYKm,
			MissionTaskPatrolRadiusKm = index == 0 ? missionTaskPatrolRadiusKm ?? action.MissionTaskPatrolRadiusKm : action.MissionTaskPatrolRadiusKm,
			MissionTaskRouteWaypoints = action.MissionTaskRouteWaypoints?.ToList(),
			BudgetIncomeFaction = action.BudgetIncomeFaction,
			BudgetIncomeAmountUsd = action.BudgetIncomeAmountUsd
		}).ToList()
	};

	private static BudgetScenarioObjectiveSet CopyObjectiveSet(BudgetScenarioObjectiveSet source) => new()
	{
		VictoryFaction = source.VictoryFaction,
		CompletionMode = source.CompletionMode,
		Conditions = source.Conditions.Select(objective => new BudgetScenarioObjective
		{
			Id = objective.Id,
			Kind = objective.Kind,
			AssetRequestId = objective.AssetRequestId,
			TargetFaction = objective.TargetFaction,
			RequiredSimulationSeconds = objective.RequiredSimulationSeconds
		}).ToList()
	};

	private static void MeasureLargeScenarioAuthoringLifecycle(SimulationContentCatalog catalog, string root)
	{
		const int addedAircraftCount = 128;
		string scenarioRoot = Path.Combine(root, "r861-large-authoring");
		Stopwatch openTimer = Stopwatch.StartNew();
		long openAllocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot,
			"scenario.r861-large-authoring", "R861 大型作者场景性能回归",
			BudgetMatchScenarioFactory.StarterDefenseScenarioId, catalog, null,
			out BudgetScenarioAuthoringSession? createdDraft, out string reason) && createdDraft is not null,
			"The large authoring performance scenario must begin with a production-validated defense template: " + reason);
		BudgetScenarioAuthoringSession draft = createdDraft!;
		openTimer.Stop();
		Console.WriteLine($"BUDGET-SCENARIO-LARGE-DRAFT-OPEN elapsedMs={openTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - openAllocatedBefore) / 1048576.0:0.00} initialAssets={draft.GetInitialAssets().Count}");

		UnitDefinition aircraft = catalog.GetUnit("f16c");
		List<BudgetScenarioInitialAsset> candidateAssets = draft.GetInitialAssets().ToList();
		for (int index = 0; index < addedAircraftCount; index++)
		{
			candidateAssets.Add(new BudgetScenarioInitialAsset
			{
				RequestId = $"r861-scale-aircraft-{index:D3}",
				Kind = BudgetScenarioAssetKind.ScenarioGrant,
				DefinitionId = aircraft.Id,
				Faction = Faction.Defender,
				XKm = 18.0 + index % 16 * 8.5,
				YKm = 8.0 + index / 16 * 27.0,
				InitialLoadout = aircraft.DefaultLoadout.ToList(),
				InitialAutoControlEnabled = false
			});
		}
		int expectedAssetCount = candidateAssets.Count;
		Stopwatch bulkValidationTimer = Stopwatch.StartNew();
		long bulkValidationAllocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Assert(draft.TryReplaceInitialAssets(candidateAssets, out reason),
			"The larger real-catalog scenario must pass the same Core authoring validation as a user document: " + reason);
		bulkValidationTimer.Stop();
		Console.WriteLine($"BUDGET-SCENARIO-LARGE-BULK-VALIDATION elapsedMs={bulkValidationTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - bulkValidationAllocatedBefore) / 1048576.0:0.00} assets={draft.GetInitialAssets().Count} addedAircraft={addedAircraftCount}");

		Stopwatch undoRedoTimer = Stopwatch.StartNew();
		long undoRedoAllocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Assert(draft.TryUndo(out reason) && draft.GetInitialAssets().Count == expectedAssetCount - addedAircraftCount
			&& draft.TryRedo(out reason) && draft.GetInitialAssets().Count == expectedAssetCount,
			"Large author-document undo/redo must restore the exact validated asset set: " + reason);
		undoRedoTimer.Stop();
		Console.WriteLine($"BUDGET-SCENARIO-LARGE-UNDO-REDO elapsedMs={undoRedoTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - undoRedoAllocatedBefore) / 1048576.0:0.00} assets={draft.GetInitialAssets().Count}");

		const int recoveryHistoryEdits = 32;
		for (int edit = 0; edit < recoveryHistoryEdits; edit++)
		{
			int refundPercent = 99 - edit;
			Assert(draft.TryReplaceScenarioRules(draft.ScenarioBriefing, draft.PlayerObjective,
				draft.PlayerFaction, draft.DefenderInitialBudgetUsd, draft.AttackerInitialBudgetUsd,
				draft.GetAllowedUnitDefinitionIds(), draft.GetDeploymentZones(), refundPercent, out reason),
				$"Large recovery-history transaction {edit + 1}/{recoveryHistoryEdits} must remain Core-valid: {reason}");
		}
		Assert(BudgetScenarioAuthoringForm.RequiresRecoverySaveProgress(draft),
			"A recovery document whose retained history exceeds 1 MiB must use the production background progress path.");

		Stopwatch recoveryTimer = Stopwatch.StartNew();
		long recoveryAllocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Assert(draft.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? recoverySnapshot,
			out reason) && recoverySnapshot is not null
			&& recoverySnapshot.Template.InitialAssets.Count == expectedAssetCount
			&& recoverySnapshot.UndoSnapshots.Count == recoveryHistoryEdits,
			"A large author document must produce an exact recovery snapshot: " + reason);
		recoveryTimer.Stop();
		Console.WriteLine($"BUDGET-SCENARIO-LARGE-RECOVERY-SNAPSHOT elapsedMs={recoveryTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - recoveryAllocatedBefore) / 1048576.0:0.00} assets={recoverySnapshot!.Template.InitialAssets.Count} undoEntries={recoverySnapshot.UndoSnapshots.Count}");

		string recoveryRoot = Path.Combine(root, "r866-large-recovery-write");
		var recoveryStore = new BudgetScenarioDraftRecoveryStore(recoveryRoot);
		Stopwatch recoveryWriteTimer = Stopwatch.StartNew();
		long recoveryWriteAllocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		var recoveryStageAllocations = new Dictionary<BudgetScenarioDraftSaveStage, long>();
		BudgetScenarioDraftSaveStage? observedRecoveryStage = null;
		long recoveryStageStartedBytes = GC.GetAllocatedBytesForCurrentThread();
		var recoveryProgress = new InlineProgress<BudgetScenarioDraftSaveProgress>(item =>
		{
			long allocatedNow = GC.GetAllocatedBytesForCurrentThread();
			if (observedRecoveryStage is BudgetScenarioDraftSaveStage previousStage
				&& previousStage != item.Stage)
				recoveryStageAllocations[previousStage] = recoveryStageAllocations.GetValueOrDefault(previousStage)
					+ allocatedNow - recoveryStageStartedBytes;
			if (observedRecoveryStage != item.Stage)
			{
				observedRecoveryStage = item.Stage;
				recoveryStageStartedBytes = allocatedNow;
			}
		});
		Assert(recoveryStore.TrySave(draft, recoveryProgress, CancellationToken.None, out reason),
			"A 132-asset author document with the maximum retained undo history must fit its production recovery-store envelope: " + reason);
		recoveryWriteTimer.Stop();
		if (observedRecoveryStage is BudgetScenarioDraftSaveStage finalRecoveryStage)
			recoveryStageAllocations[finalRecoveryStage] = recoveryStageAllocations.GetValueOrDefault(finalRecoveryStage)
				+ GC.GetAllocatedBytesForCurrentThread() - recoveryStageStartedBytes;
		double recoveryWriteAllocatedMiB = (GC.GetTotalAllocatedBytes(precise: true)
			- recoveryWriteAllocatedBefore) / 1048576.0;
		FileInfo recoveryFile = new(Directory.GetFiles(recoveryRoot, "*.sasdraft", SearchOption.TopDirectoryOnly).Single());
		Assert(recoveryFile.Length is > 0 and <= BudgetScenarioDraftRecoveryStore.MaximumDraftFileBytes,
			"The measured large recovery file must stay within the store's real safety cap.");
		Assert(recoveryStore.TryLoad(recoverySnapshot.DraftId, scenarioRoot, catalog, null,
			out BudgetScenarioAuthoringSession? restoredRecovery, out reason)
			&& restoredRecovery is not null && restoredRecovery.CanUndo
			&& restoredRecovery.GetInitialAssets().Count == expectedAssetCount,
			"The measured large recovery file must round-trip through the production store with author history and all assets intact: " + reason);
		Assert(restoredRecovery!.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? restoredSnapshot,
			out reason) && restoredSnapshot is not null
			&& restoredSnapshot.UndoSnapshots.Count == recoveryHistoryEdits,
			"The recovered large draft must retain its complete bounded Undo history: " + reason);
		Console.WriteLine($"BUDGET-SCENARIO-LARGE-RECOVERY-WRITE elapsedMs={recoveryWriteTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={recoveryWriteAllocatedMiB:0.00} fileMiB={recoveryFile.Length / 1048576.0:0.00} assets={expectedAssetCount} undoEntries={restoredSnapshot!.UndoSnapshots.Count}");
		Console.WriteLine("BUDGET-SCENARIO-LARGE-RECOVERY-STAGE-ALLOCATIONS " + string.Join(" ", recoveryStageAllocations
			.OrderBy(item => item.Key).Select(item => $"{item.Key}={item.Value / 1048576.0:0.00}MiB")));

		BudgetScenarioAuthoringSession cancellationSession = restoredRecovery
			?? throw new InvalidOperationException("The measured recovery document must be restored before cancellation testing.");
		byte[] committedRecoveryBytes = File.ReadAllBytes(recoveryFile.FullName);
		string committedRecoverySha = cancellationSession.RecoveryFileSha256
			?? throw new InvalidOperationException("The production recovery load must retain the committed content identity.");
		using (System.Text.Json.JsonDocument currentEnvelope = System.Text.Json.JsonDocument.Parse(committedRecoveryBytes))
		{
			System.Text.Json.JsonElement current = currentEnvelope.RootElement;
			byte[] legacyPayloadBytes = current.GetProperty("PayloadBase64").GetBytesFromBase64();
			var legacyEnvelope = new
			{
				SchemaVersion = 1,
				DraftId = current.GetProperty("DraftId").GetString(),
				ScenarioId = current.GetProperty("ScenarioId").GetString(),
				ScenarioName = current.GetProperty("ScenarioName").GetString(),
				SourceVersion = current.GetProperty("SourceVersion").GetString(),
				IsNewPackage = current.GetProperty("IsNewPackage").GetBoolean(),
				SavedAtUtc = current.GetProperty("SavedAtUtc").GetDateTime(),
				PayloadSha256 = current.GetProperty("PayloadSha256").GetString(),
				PayloadJson = System.Text.Encoding.UTF8.GetString(legacyPayloadBytes)
			};
			string legacyRecoveryRoot = Path.Combine(root, "r866-legacy-recovery-envelope");
			Directory.CreateDirectory(legacyRecoveryRoot);
			string legacyDraftPath = Path.Combine(legacyRecoveryRoot, recoveryFile.Name);
			File.WriteAllBytes(legacyDraftPath, System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(legacyEnvelope));
			var legacyStore = new BudgetScenarioDraftRecoveryStore(legacyRecoveryRoot);
			Assert(legacyStore.TryLoad(cancellationSession.RecoveryDraftId, scenarioRoot, catalog, null,
				out BudgetScenarioAuthoringSession? legacyRestored, out reason)
				&& legacyRestored is not null && legacyRestored.GetInitialAssets().Count == expectedAssetCount
				&& legacyRestored.CanUndo
				&& legacyRestored.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? legacySnapshot, out reason)
				&& legacySnapshot is not null && legacySnapshot.UndoSnapshots.Count == recoveryHistoryEdits,
				"Envelope v2 must preserve read compatibility with existing v1 recovery drafts and full edit history: " + reason);
		}
		Assert(cancellationSession.TryReplaceScenarioRules(cancellationSession.ScenarioBriefing + "（取消写入回归）",
			cancellationSession.PlayerObjective, cancellationSession.PlayerFaction,
			cancellationSession.DefenderInitialBudgetUsd, cancellationSession.AttackerInitialBudgetUsd,
			cancellationSession.GetAllowedUnitDefinitionIds(), cancellationSession.GetDeploymentZones(),
			cancellationSession.PreparationPurchaseRefundPercent, out reason),
			"The cancellation fixture must make a valid document change without mutating the previously committed recovery bytes: " + reason);
		using (var cancellation = new CancellationTokenSource())
		{
			var cancelAtStagingWrite = new InlineProgress<BudgetScenarioDraftSaveProgress>(item =>
			{
				if (item.Stage == BudgetScenarioDraftSaveStage.WritingStagingFile && item.CompletedBytes > 0)
					cancellation.Cancel();
			});
			Assert(!recoveryStore.TrySave(cancellationSession, cancelAtStagingWrite, cancellation.Token, out reason)
				&& reason.Contains("取消", StringComparison.Ordinal)
				&& File.ReadAllBytes(recoveryFile.FullName).SequenceEqual(committedRecoveryBytes)
				&& cancellationSession.RecoveryFileSha256 == committedRecoverySha
				&& Directory.GetFiles(recoveryRoot, ".scenario-draft-*.sasdraft", SearchOption.TopDirectoryOnly).Length == 0,
				"Cancelling during chunked staging must preserve the previous recovery revision and remove only the operation's temporary file: " + reason);
		}

		Stopwatch publishTimer = Stopwatch.StartNew();
		long publishAllocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Assert(draft.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? identity, out reason)
			&& identity is not null,
			"The larger author document must pass the production package validation and immutable publication path: " + reason);
		publishTimer.Stop();
		Console.WriteLine($"BUDGET-SCENARIO-LARGE-PUBLISH-REOPEN elapsedMs={publishTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - publishAllocatedBefore) / 1048576.0:0.00} bytes={new FileInfo(Path.Combine(scenarioRoot, identity!.Id + "-" + identity.Version + BudgetScenarioLibrary.PackageExtension)).Length}");

		Stopwatch reopenTimer = Stopwatch.StartNew();
		long reopenAllocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Assert(BudgetScenarioAuthoringSession.TryOpen(scenarioRoot, identity!.Id, identity.Version,
			catalog, null, out BudgetScenarioAuthoringSession? reopened, out reason)
			&& reopened is not null && reopened.GetInitialAssets().Count == expectedAssetCount,
			"The published large package must reopen through the production Core library with every authored asset: " + reason);
		reopenTimer.Stop();
		Console.WriteLine($"BUDGET-SCENARIO-LARGE-PACKAGE-OPEN elapsedMs={reopenTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - reopenAllocatedBefore) / 1048576.0:0.00} assets={reopened!.GetInitialAssets().Count}");
		MeasureIsolatedCoreTestRunLifecycle(reopened!);
		MeasureIsolatedTestRunLifecycle(reopened!, "published-large-document");
		MeasureIsolatedTestRunLifecycle(reopened!, "published-large-document-repeat");
		MeasureIsolatedTestRunLifecycle(reopened!, "published-large-document-repeat-3");
		MeasureScenarioDocumentSwitching(catalog, scenarioRoot, identity!, expectedAssetCount);
	}

	private static void MeasureScenarioDocumentSwitching(SimulationContentCatalog catalog,
		string scenarioRoot, BudgetScenarioPackageIdentity largeIdentity, int largeAssetCount)
	{
		const string smallScenarioId = "scenario.r861-switch-small";
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot, smallScenarioId,
			"R861 文档切换小场景", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			catalog, null, out BudgetScenarioAuthoringSession? smallDraft, out string reason)
			&& smallDraft is not null,
			"The document-switch scenario must be created through the production Core starter path: " + reason);
		Assert(smallDraft!.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? smallIdentity,
			out reason) && smallIdentity is not null,
			"The document-switch package must pass the immutable production package path: " + reason);
		int smallAssetCount = smallDraft.GetInitialAssets().Count;

		string mapRoot = Path.Combine(scenarioRoot, "r861-empty-user-maps");
		Directory.CreateDirectory(mapRoot);
		var recoveryStore = new BudgetScenarioDraftRecoveryStore(Path.Combine(scenarioRoot, "r861-switch-recovery"));
		Console.WriteLine("BUDGET-SCENARIO-MULTIDOCUMENT phase=hidden-form-construction");
		using BudgetScenarioAuthoringForm form = new(catalog, recoveryStore);
		Assert(!form.HasUnsavedDocumentForSelfTest,
			"Constructing a blank authoring form must not mark an unopened document dirty or trigger a discard prompt.");
		Stopwatch libraryOpenTimer = Stopwatch.StartNew();
		long libraryOpenAllocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Console.WriteLine("BUDGET-SCENARIO-MULTIDOCUMENT phase=library-open-begin");
		Assert(form.InitializeDocumentLibraryForSelfTest(scenarioRoot, mapRoot, out reason),
			"The hidden production author form must open its document library before switching: " + reason);
		libraryOpenTimer.Stop();
		Console.WriteLine($"BUDGET-SCENARIO-MULTIDOCUMENT phase=library-open-complete elapsedMs={libraryOpenTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - libraryOpenAllocatedBefore) / 1048576.0:0.00}");

		const int repeatCount = 10;
		double[] elapsedMilliseconds = new double[repeatCount];
		long[] allocatedBytes = new long[repeatCount];
		List<WeakReference<BudgetScenarioAuthoringSession>> oldSessions = new(repeatCount);
		long liveBytesBefore = GC.GetTotalMemory(forceFullCollection: true);
		for (int index = 0; index < repeatCount; index++)
			oldSessions.Add(SwitchToAlternateScenarioDocument(form, largeIdentity, largeAssetCount,
				smallIdentity!, smallAssetCount, out elapsedMilliseconds[index], out allocatedBytes[index]));

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		long liveBytesAfter = GC.GetTotalMemory(forceFullCollection: false);
		bool priorSessionsReleased = oldSessions.All(reference => !reference.TryGetTarget(out _));
		Assert(priorSessionsReleased,
			"Switching published scenario documents must not retain the previous Core authoring session or validation graph.");
		Array.Sort(elapsedMilliseconds);
		Array.Sort(allocatedBytes);
		double medianElapsedMs = (elapsedMilliseconds[(repeatCount / 2) - 1]
			+ elapsedMilliseconds[repeatCount / 2]) / 2.0;
		double medianAllocatedMiB = (allocatedBytes[(repeatCount / 2) - 1]
			+ allocatedBytes[repeatCount / 2]) / (2.0 * 1024.0 * 1024.0);
		double retainedDeltaMiB = (liveBytesAfter - liveBytesBefore) / (1024.0 * 1024.0);
		Console.WriteLine($"BUDGET-SCENARIO-MULTIDOCUMENT-SWITCH repeats={repeatCount} elapsedMedianMs={medianElapsedMs:0.0} elapsedMaxMs={elapsedMilliseconds[^1]:0.0} allocatedMedianMiB={medianAllocatedMiB:0.00} allocatedMaxMiB={allocatedBytes[^1] / 1048576.0:0.00} retainedDeltaMiB={retainedDeltaMiB:0.00} priorSessionsCollected={priorSessionsReleased} smallAssets={smallAssetCount} largeAssets={largeAssetCount} ui=hidden");
		VerifyDirtyScenarioDocumentTransitions(form, recoveryStore,
			Path.Combine(scenarioRoot, "r861-switch-recovery"), scenarioRoot, catalog,
			smallIdentity!, largeIdentity);
	}

	private static void VerifyDirtyScenarioDocumentTransitions(BudgetScenarioAuthoringForm form,
		BudgetScenarioDraftRecoveryStore recoveryStore, string recoveryRoot, string scenarioRoot,
		SimulationContentCatalog catalog, BudgetScenarioPackageIdentity smallIdentity,
		BudgetScenarioPackageIdentity largeIdentity)
	{
		string smallPackagePath = Path.Combine(scenarioRoot,
			smallIdentity.Id + "-" + smallIdentity.Version + BudgetScenarioLibrary.PackageExtension);
		string largePackagePath = Path.Combine(scenarioRoot,
			largeIdentity.Id + "-" + largeIdentity.Version + BudgetScenarioLibrary.PackageExtension);
		string smallPackageHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
			File.ReadAllBytes(smallPackagePath)));
		string largePackageHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
			File.ReadAllBytes(largePackagePath)));
		string smallSelection = smallIdentity.Id + "@" + smallIdentity.Version;
		string largeSelection = largeIdentity.Id + "@" + largeIdentity.Version;
		Assert(form.SelectScenarioPackageForSelfTest(smallIdentity.Id, smallIdentity.Version, out string reason),
			"Dirty-switch coverage must start from the production small published document: " + reason);
		Assert(recoveryStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> initialDrafts, out _)
			&& initialDrafts.Count == 0,
			"The isolated multi-document recovery store must start empty.");

		BudgetScenarioAuthoringSession cancelSession = form.CurrentSessionForSelfTest!;
		int cancelBaselineRefund = cancelSession.PreparationPurchaseRefundPercent;
		int cancelEditRefund = cancelBaselineRefund == 47 ? 46 : 47;
		Assert(TryApplyRefund(cancelSession, cancelEditRefund, out reason) && cancelSession.IsDirty,
			"The Cancel branch must begin with a real Core-accepted dirty document: " + reason);
		Assert(form.RequestScenarioPackageSwitchForSelfTest(largeIdentity.Id, largeIdentity.Version,
			BudgetScenarioDraftExitChoice.Cancel, out bool cancelSwitched, out reason)
			&& !cancelSwitched && ReferenceEquals(form.CurrentSessionForSelfTest, cancelSession)
			&& form.HasUnsavedDocumentForSelfTest && form.SelectedScenarioPackageForSelfTest == smallSelection
			&& recoveryStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> afterCancel, out _)
			&& afterCancel.Count == 0,
			"Cancel must keep the exact dirty document selected, retain its edits, and create no recovery file: " + reason);
		Console.WriteLine("BUDGET-SCENARIO-MULTIDOCUMENT dirty-exit=cancel activeDocument=preserved edits=preserved recoveryWrites=0 PASS");

		Assert(form.RequestScenarioPackageSwitchForSelfTest(largeIdentity.Id, largeIdentity.Version,
			BudgetScenarioDraftExitChoice.SaveRecoveryAndContinue, out bool saveSwitched, out reason)
			&& saveSwitched && form.CurrentSessionForSelfTest?.ScenarioId == largeIdentity.Id
			&& form.SelectedScenarioPackageForSelfTest == largeSelection
			&& !form.HasUnsavedDocumentForSelfTest
			&& recoveryStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> afterSave, out _)
			&& afterSave.Count == 1 && afterSave[0].DraftId == cancelSession.RecoveryDraftId
			&& recoveryStore.TryLoad(afterSave[0].DraftId, scenarioRoot, catalog, null,
				out BudgetScenarioAuthoringSession? restoredSaved, out reason)
			&& restoredSaved is not null && restoredSaved.PreparationPurchaseRefundPercent == cancelEditRefund
			&& restoredSaved.CanUndo && restoredSaved.TryUndo(out reason)
			&& restoredSaved.PreparationPurchaseRefundPercent == cancelBaselineRefund
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(smallPackagePath)))
				== smallPackageHash
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(largePackagePath)))
				== largePackageHash,
			"Save-and-switch must preserve exact recovery history, open the selected Core package, and leave both immutable package files unchanged: " + reason);
		string savedRecoveryId = cancelSession.RecoveryDraftId;
		Console.WriteLine("BUDGET-SCENARIO-MULTIDOCUMENT dirty-exit=save-recovery switched=true history=restored packages=immutable PASS");

		Assert(form.SelectScenarioPackageForSelfTest(smallIdentity.Id, smallIdentity.Version, out reason),
			"The Discard branch must reopen a clean published scenario: " + reason);
		BudgetScenarioAuthoringSession discardSession = form.CurrentSessionForSelfTest!;
		int discardBaselineRefund = discardSession.PreparationPurchaseRefundPercent;
		int savedDiscardRefund = discardBaselineRefund == 45 ? 44 : 45;
		Assert(TryApplyRefund(discardSession, savedDiscardRefund, out reason)
			&& form.SaveRecoveryDraftForSelfTest()
			&& recoveryStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> beforeDiscard, out _)
			&& beforeDiscard.Count == 2,
			"Discard coverage must start with a real existing recovery checkpoint: " + reason);
		string discardedRecoveryId = discardSession.RecoveryDraftId;
		int laterDiscardRefund = savedDiscardRefund == 69 ? 68 : 69;
		Assert(TryApplyRefund(discardSession, laterDiscardRefund, out reason)
			&& form.RequestScenarioPackageSwitchForSelfTest(largeIdentity.Id, largeIdentity.Version,
				BudgetScenarioDraftExitChoice.DiscardAndContinue, out bool discardSwitched, out reason)
			&& discardSwitched && form.CurrentSessionForSelfTest?.ScenarioId == largeIdentity.Id
			&& form.SelectedScenarioPackageForSelfTest == largeSelection
			&& !form.HasUnsavedDocumentForSelfTest
			&& recoveryStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> afterDiscard, out _)
			&& afterDiscard.Count == 1 && afterDiscard[0].DraftId == savedRecoveryId
			&& !afterDiscard.Any(draft => draft.DraftId == discardedRecoveryId)
			&& recoveryStore.TryLoad(savedRecoveryId, scenarioRoot, catalog, null,
				out BudgetScenarioAuthoringSession? stillRecoverable, out reason)
			&& stillRecoverable is not null
			&& stillRecoverable.PreparationPurchaseRefundPercent == cancelEditRefund
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(smallPackagePath)))
				== smallPackageHash
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(largePackagePath)))
				== largePackageHash,
			"Discard-and-switch must remove only the active recovery revision and preserve unrelated recovery and published package bytes: " + reason);
		Console.WriteLine("BUDGET-SCENARIO-MULTIDOCUMENT dirty-exit=discard switched=true activeRecovery=removed unrelatedRecovery=preserved packages=immutable PASS");

		Assert(form.SelectScenarioPackageForSelfTest(smallIdentity.Id, smallIdentity.Version, out reason),
			"Stale-save rejection coverage must begin from a clean published document: " + reason);
		BudgetScenarioAuthoringSession staleSaveSession = form.CurrentSessionForSelfTest!;
		int firstStaleEdit = staleSaveSession.PreparationPurchaseRefundPercent == 66 ? 65 : 66;
		int secondStaleEdit = firstStaleEdit == 38 ? 39 : 38;
		Assert(TryApplyRefund(staleSaveSession, firstStaleEdit, out reason)
			&& form.SaveRecoveryDraftForSelfTest()
			&& TryApplyRefund(staleSaveSession, secondStaleEdit, out reason),
			"Stale-save rejection must have an existing recovery file and a newer unsaved Core revision: " + reason);
		string staleRecoveryPath = Path.Combine(recoveryRoot, "scenario-draft-" + staleSaveSession.RecoveryDraftId + ".sasdraft");
		File.AppendAllText(staleRecoveryPath, "changed-outside-author-session");
		byte[] externallyChangedRecovery = File.ReadAllBytes(staleRecoveryPath);
		Assert(form.RequestScenarioPackageSwitchForSelfTest(largeIdentity.Id, largeIdentity.Version,
			BudgetScenarioDraftExitChoice.SaveRecoveryAndContinue, out bool staleSaveSwitched, out reason)
			&& !staleSaveSwitched && ReferenceEquals(form.CurrentSessionForSelfTest, staleSaveSession)
			&& staleSaveSession.IsDirty && form.HasUnsavedDocumentForSelfTest
			&& form.SelectedScenarioPackageForSelfTest == smallSelection
			&& File.ReadAllBytes(staleRecoveryPath).SequenceEqual(externallyChangedRecovery)
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(smallPackagePath)))
				== smallPackageHash
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(largePackagePath)))
				== largePackageHash,
			"A stale recovery save must refuse the switch and preserve both the current in-memory document and external recovery bytes: " + reason);
		Console.WriteLine("BUDGET-SCENARIO-MULTIDOCUMENT dirty-exit=stale-save refused=true activeDocument=preserved recoveryBytes=preserved PASS");
		VerifySaveAsCopyWorkflow(form, recoveryStore, scenarioRoot, catalog,
			smallIdentity, smallPackagePath, smallPackageHash, largePackagePath, largePackageHash);
	}

	private static void VerifySaveAsCopyWorkflow(BudgetScenarioAuthoringForm form,
		BudgetScenarioDraftRecoveryStore recoveryStore, string scenarioRoot, SimulationContentCatalog catalog,
		BudgetScenarioPackageIdentity sourceIdentity, string sourcePackagePath, string sourcePackageHash,
		string otherPackagePath, string otherPackageHash)
	{
		const string newScenarioId = "scenario.r863-save-as-copy";
		const string newScenarioName = "R863 独立另存副本";
		BudgetScenarioAuthoringSession source = form.CurrentSessionForSelfTest
			?? throw new InvalidOperationException("Save As coverage requires the current dirty source document.");
		Assert(source.IsDirty && source.ScenarioId == sourceIdentity.Id,
			"Save As must begin from a dirty author session whose immutable source package is still identifiable.");
		Assert(source.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? sourceBefore,
			out string reason) && sourceBefore is not null,
			"Save As must capture the source author document before cloning: " + reason);
		BudgetScenarioAuthoringRecoveryState sourceBeforeState = sourceBefore!;
		string serializedSourceBefore = System.Text.Json.JsonSerializer.Serialize(sourceBeforeState);
		string serializedSourceTemplate = System.Text.Json.JsonSerializer.Serialize(sourceBeforeState.Template);
		int sourceRefundBefore = source.PreparationPurchaseRefundPercent;

		Assert(form.SaveAsCopyForSelfTest(newScenarioId, newScenarioName, out reason),
			"The production author form must create a Save As copy through the Core-validated session path: " + reason);
		BudgetScenarioAuthoringSession copy = form.CurrentSessionForSelfTest
			?? throw new InvalidOperationException("Save As did not install the new author document.");
		Assert(!ReferenceEquals(copy, source) && copy.IsNewPackage && copy.IsDirty
			&& copy.ScenarioId == newScenarioId && copy.ScenarioName == newScenarioName
			&& copy.Version == "1.0.0" && copy.RecoveryDraftId != source.RecoveryDraftId
			&& form.SelectedScenarioPackageForSelfTest is null
			&& form.HasUnsavedDocumentForSelfTest,
			"Save As must switch to a distinct unpublished document with a fresh recovery identity, not keep the old package selected.");
		Assert(copy.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? copyBefore,
			out reason) && copyBefore is not null
			&& copyBefore.IsNewPackage && copyBefore.SourcePackageIdentity is null
			&& copyBefore.PublishedTemplateSnapshot is null
			&& copyBefore.UndoSnapshots.Count == 0 && copyBefore.RedoSnapshots.Count == 0,
			"The copied document must have no mixed source identity, published baseline, or source undo history: " + reason);
		BudgetScenarioAuthoringRecoveryState copyBeforeState = copyBefore!;

		BudgetScenarioTemplate expectedCopiedTemplate = sourceBeforeState.Template;
		expectedCopiedTemplate.Rules.ScenarioId = newScenarioId;
		expectedCopiedTemplate.Rules.ScenarioName = newScenarioName;
		expectedCopiedTemplate.Rules.ScenarioPackageVersion = string.Empty;
		expectedCopiedTemplate.Rules.ScenarioPackageContentSha256 = string.Empty;
		Assert(System.Text.Json.JsonSerializer.Serialize(expectedCopiedTemplate)
			== System.Text.Json.JsonSerializer.Serialize(copyBeforeState.Template)
			&& copyBeforeState.Manifest.Id == newScenarioId
			&& copyBeforeState.Manifest.Name == newScenarioName
			&& copyBeforeState.Manifest.Version == "1.0.0"
			&& System.Text.Json.JsonSerializer.Serialize(sourceBeforeState.Manifest.Dependencies)
				== System.Text.Json.JsonSerializer.Serialize(copyBeforeState.Manifest.Dependencies),
			"Save As must deep-copy the full Core template and preserve exact dependency identities while changing only the new document identity.");
		Assert(source.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? sourceAfter,
			out reason) && sourceAfter is not null
			&& System.Text.Json.JsonSerializer.Serialize(sourceAfter) == serializedSourceBefore
			&& System.Text.Json.JsonSerializer.Serialize(sourceAfter.Template) == serializedSourceTemplate,
			"Creating a Save As copy must not mutate the original dirty author session, baseline, history, or recovery identity: " + reason);

		BudgetScenarioAuthoringSession activeCopy = copy;
		Assert(!form.SaveAsCopyForSelfTest(sourceIdentity.Id, "ID 冲突副本", out reason)
			&& ReferenceEquals(form.CurrentSessionForSelfTest, activeCopy)
			&& activeCopy.ScenarioId == newScenarioId
			&& File.Exists(sourcePackagePath)
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(sourcePackagePath)))
				== sourcePackageHash,
			"An existing scenario ID must reject Save As atomically and preserve the current copy and original package bytes.");
		Console.WriteLine("BUDGET-SCENARIO-SAVE-AS collision=REJECT copy=ISOLATED source=IMMUTABLE dependencies=PRESERVED PASS");

		int copiedRefund = sourceRefundBefore == 97 ? 98 : 97;
		Assert(TryApplyRefund(copy, copiedRefund, out reason)
			&& copy.PreparationPurchaseRefundPercent == copiedRefund
			&& source.PreparationPurchaseRefundPercent == sourceRefundBefore,
			"A Save As copy must accept independent Core edits without changing its source: " + reason);
		Assert(copy.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? editedCopyState,
			out reason) && editedCopyState is not null,
			"An edited Save As copy must produce a Core-validated recovery snapshot: " + reason);
		BudgetScenarioAuthoringRecoveryState editedCopy = editedCopyState!;
		Assert(form.SaveRecoveryDraftForSelfTest(),
			"The copied author document must save through the production recovery store: " + form.StatusTextForSelfTest);
		string copyDraftId = copy.RecoveryDraftId;
		Assert(recoveryStore.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> recoveredDrafts,
			out IReadOnlyList<string> recoveryWarnings)
			&& recoveredDrafts.Any(draft => draft.DraftId == copyDraftId && draft.ScenarioId == newScenarioId),
			"The saved recovery store must list the new independent Save As draft: " + string.Join("; ", recoveryWarnings));
		Assert(recoveryStore.TryLoad(copyDraftId, scenarioRoot, catalog, null,
			out BudgetScenarioAuthoringSession? restored, out reason) && restored is not null,
			"The saved Save As recovery document must reload through the production recovery store: " + reason);
		BudgetScenarioAuthoringSession restoredSession = restored!;
		Assert(restoredSession.IsNewPackage && restoredSession.ScenarioId == newScenarioId
			&& restoredSession.RecoveryDraftId == copyDraftId
			&& restoredSession.PreparationPurchaseRefundPercent == copiedRefund
			&& restoredSession.CanUndo
			&& restoredSession.TryUndo(out reason) && restoredSession.PreparationPurchaseRefundPercent == sourceRefundBefore
			&& restoredSession.TryRedo(out reason) && restoredSession.PreparationPurchaseRefundPercent == copiedRefund,
			"A Save As recovery draft must restore as a new document, preserve its identity/content/history, and remain independent of the source: " + reason);
		Assert(restoredSession.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? restoredBeforePublish,
			out reason) && restoredBeforePublish is not null
			&& System.Text.Json.JsonSerializer.Serialize(editedCopy.Template)
				== System.Text.Json.JsonSerializer.Serialize(restoredBeforePublish!.Template)
			&& restoredBeforePublish.SourcePackageIdentity is null
			&& System.Text.Json.JsonSerializer.Serialize(editedCopy.Manifest.Dependencies)
				== System.Text.Json.JsonSerializer.Serialize(restoredBeforePublish.Manifest.Dependencies),
			"Recovery must restore every copied Core document field and exact source dependency identity before publication: " + reason);

		Assert(restoredSession.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? publishedIdentity,
			out reason) && publishedIdentity is not null && publishedIdentity.Id == newScenarioId
			&& publishedIdentity.Version == "1.0.0",
			"A recovered Save As draft must publish as its own first immutable package version: " + reason);
		BudgetScenarioPackageIdentity published = publishedIdentity!;
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, null,
			out BudgetScenarioLibrary? library, out reason) && library is not null
			&& library.TryResolve(published, out BudgetScenarioPackageEntry? publishedEntry)
			&& publishedEntry is not null
			&& BudgetScenarioAuthoringSession.TryOpen(scenarioRoot, newScenarioId, "1.0.0", catalog, null,
				out BudgetScenarioAuthoringSession? reopened, out reason)
			&& reopened is not null && reopened.ScenarioName == newScenarioName
			&& reopened.PreparationPurchaseRefundPercent == copiedRefund
			&& reopened.GetInitialAssets().Count == source.GetInitialAssets().Count
			&& System.Text.Json.JsonSerializer.Serialize(reopened.GetInitialAiTasks())
				== System.Text.Json.JsonSerializer.Serialize(source.GetInitialAiTasks())
			&& System.Text.Json.JsonSerializer.Serialize(reopened.GetReinforcementEvents())
				== System.Text.Json.JsonSerializer.Serialize(source.GetReinforcementEvents())
			&& System.Text.Json.JsonSerializer.Serialize(reopened.GetMissionObjectiveSets())
				== System.Text.Json.JsonSerializer.Serialize(source.GetMissionObjectiveSets())
			&& reopened.TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? reopenedState, out reason)
			&& reopenedState is not null
			&& System.Text.Json.JsonSerializer.Serialize(editedCopy.Template)
				== System.Text.Json.JsonSerializer.Serialize(reopenedState!.Template)
			&& System.Text.Json.JsonSerializer.Serialize(editedCopy.Manifest.Dependencies)
				== System.Text.Json.JsonSerializer.Serialize(reopenedState.Manifest.Dependencies),
			"The published Save As package must reopen through the production Core library with complete authored content and the source's exact dependencies: " + reason);
		string newPackagePath = Path.Combine(scenarioRoot,
			newScenarioId + "-1.0.0" + BudgetScenarioLibrary.PackageExtension);
		Assert(File.Exists(newPackagePath)
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(sourcePackagePath)))
				== sourcePackageHash
			&& Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(otherPackagePath)))
				== otherPackageHash,
			"Save As publication must create only the new ID package and leave both existing immutable package byte streams unchanged.");
		Console.WriteLine($"BUDGET-SCENARIO-SAVE-AS recovery=RESTORED publish=REOPENED id={newScenarioId} version=1.0.0 sourceBytes=UNCHANGED PASS");
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	private static WeakReference<BudgetScenarioAuthoringSession> SwitchToAlternateScenarioDocument(
		BudgetScenarioAuthoringForm form, BudgetScenarioPackageIdentity largeIdentity, int largeAssetCount,
		BudgetScenarioPackageIdentity smallIdentity, int smallAssetCount,
		out double elapsedMilliseconds, out long allocatedBytes)
	{
		BudgetScenarioAuthoringSession current = form.CurrentSessionForSelfTest
			?? throw new InvalidOperationException("The author form lost its active document before switching.");
		bool switchToLarge = !string.Equals(current.ScenarioId, largeIdentity.Id, StringComparison.Ordinal);
		string targetId = switchToLarge ? largeIdentity.Id : smallIdentity.Id;
		string targetVersion = switchToLarge ? largeIdentity.Version : smallIdentity.Version;
		int targetAssetCount = switchToLarge ? largeAssetCount : smallAssetCount;
		return SwitchScenarioDocument(form, targetId, targetVersion, targetAssetCount,
			out elapsedMilliseconds, out allocatedBytes);
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	private static WeakReference<BudgetScenarioAuthoringSession> SwitchScenarioDocument(
		BudgetScenarioAuthoringForm form, string scenarioId, string version, int expectedAssetCount,
		out double elapsedMilliseconds, out long allocatedBytes)
	{
		BudgetScenarioAuthoringSession previous = form.CurrentSessionForSelfTest
			?? throw new InvalidOperationException("The author form has no active scenario document to leave.");
		long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Stopwatch timer = Stopwatch.StartNew();
		Console.WriteLine($"BUDGET-SCENARIO-MULTIDOCUMENT switch-begin target={scenarioId} {version}");
		if (!form.SelectScenarioPackageForSelfTest(scenarioId, version, out string reason))
			throw new InvalidOperationException("The hidden production author form could not switch scenario documents: " + reason);
		BudgetScenarioAuthoringSession current = form.CurrentSessionForSelfTest
			?? throw new InvalidOperationException("The author form lost the newly selected scenario document.");
		timer.Stop();
		elapsedMilliseconds = timer.Elapsed.TotalMilliseconds;
		allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
		Assert(current.ScenarioId == scenarioId && current.Version == version
			&& current.GetInitialAssets().Count == expectedAssetCount
			&& form.InitialAssetGridRowCountForSelfTest == expectedAssetCount
			&& form.ValidationReportForSelfTest?.CanPublish == true,
			"Scenario document switching must bind the exact Core document, asset rows and fresh Core validation together.");
		Console.WriteLine($"BUDGET-SCENARIO-MULTIDOCUMENT switch-complete target={scenarioId} elapsedMs={elapsedMilliseconds:0.0} allocatedMiB={allocatedBytes / 1048576.0:0.00}");
		return new WeakReference<BudgetScenarioAuthoringSession>(previous);
	}

	private static void MeasureIsolatedCoreTestRunLifecycle(BudgetScenarioAuthoringSession authoringSession)
	{
		const int repeatCount = 10;
		double[] elapsedMilliseconds = new double[repeatCount];
		long[] allocatedBytes = new long[repeatCount];
		List<WeakReference<SimulationWorld>> worldReferences = new(repeatCount);
		long liveBytesBefore = GC.GetTotalMemory(forceFullCollection: true);
		for (int index = 0; index < repeatCount; index++)
			worldReferences.Add(MeasureIsolatedCoreTestRunCycle(authoringSession,
				out elapsedMilliseconds[index], out allocatedBytes[index]));
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		long liveBytesAfter = GC.GetTotalMemory(forceFullCollection: false);
		bool worldsReleased = worldReferences.All(reference => !reference.TryGetTarget(out _));
		Assert(worldsReleased, "Core-only repeated test runs must release every old SimulationWorld graph.");
		Array.Sort(elapsedMilliseconds);
		Array.Sort(allocatedBytes);
		double medianElapsedMs = (elapsedMilliseconds[(repeatCount / 2) - 1]
			+ elapsedMilliseconds[repeatCount / 2]) / 2.0;
		double medianAllocatedMiB = (allocatedBytes[(repeatCount / 2) - 1]
			+ allocatedBytes[repeatCount / 2]) / (2.0 * 1024.0 * 1024.0);
		double retainedDeltaMiB = (liveBytesAfter - liveBytesBefore) / (1024.0 * 1024.0);
		Console.WriteLine($"BUDGET-SCENARIO-CORE-ONLY-LIFECYCLE repeats={repeatCount} elapsedMedianMs={medianElapsedMs:0.0} elapsedMaxMs={elapsedMilliseconds[^1]:0.0} allocatedMedianMiB={medianAllocatedMiB:0.00} allocatedMaxMiB={allocatedBytes[^1] / 1048576.0:0.00} retainedDeltaMiB={retainedDeltaMiB:0.00} worldsCollected={worldsReleased}");
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	private static WeakReference<SimulationWorld> MeasureIsolatedCoreTestRunCycle(
		BudgetScenarioAuthoringSession authoringSession, out double elapsedMilliseconds, out long allocatedBytes)
	{
		long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Stopwatch timer = Stopwatch.StartNew();
		if (!BudgetScenarioTestRunSession.TryCreate(authoringSession,
			out BudgetScenarioTestRunSession? testRun, out string reason) || testRun is null
			|| !testRun.Start(out reason))
			throw new InvalidOperationException("Core-only repeated test-run creation/start failed: " + reason);
		SimulationWorld world = testRun.World;
		testRun.AdvanceOneFixedStep();
		testRun.End();
		timer.Stop();
		elapsedMilliseconds = timer.Elapsed.TotalMilliseconds;
		allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
		Assert(testRun.IsEnded && world.IsPaused
			&& world.ElapsedSimulationSeconds == SimulationWorld.FixedSimulationStepSeconds,
			"Core-only test-run must execute one fixed step and end paused.");
		return new WeakReference<SimulationWorld>(world);
	}

	private static void MeasureIsolatedTestRunLifecycle(BudgetScenarioAuthoringSession authoringSession,
		string sampleName)
	{
		const int repeatCount = 10;
		double[] elapsedMilliseconds = new double[repeatCount];
		long[] allocatedBytes = new long[repeatCount];
		List<WeakReference<SimulationWorld>> worldReferences = new(repeatCount);
		List<WeakReference<BudgetScenarioTestRunForm>> viewReferences = new(repeatCount);
		long liveBytesBefore = GC.GetTotalMemory(forceFullCollection: true);

		for (int index = 0; index < repeatCount; index++)
		{
			(WeakReference<SimulationWorld> worldReference,
				WeakReference<BudgetScenarioTestRunForm> viewReference) = MeasureIsolatedTestRunCycle(
					authoringSession, out elapsedMilliseconds[index], out allocatedBytes[index]);
			worldReferences.Add(worldReference);
			viewReferences.Add(viewReference);
		}

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		long liveBytesAfter = GC.GetTotalMemory(forceFullCollection: false);
		bool worldsReleased = worldReferences.All(reference => !reference.TryGetTarget(out _));
		bool viewsReleased = viewReferences.All(reference => !reference.TryGetTarget(out _));
		Assert(worldsReleased && viewsReleased,
			"Ten ended test runs must release their SimulationWorld and view object graphs instead of retaining stale runtime references.");
		Array.Sort(elapsedMilliseconds);
		Array.Sort(allocatedBytes);
		double medianElapsedMs = (elapsedMilliseconds[(repeatCount / 2) - 1]
			+ elapsedMilliseconds[repeatCount / 2]) / 2.0;
		double medianAllocatedMiB = (allocatedBytes[(repeatCount / 2) - 1]
			+ allocatedBytes[repeatCount / 2]) / (2.0 * 1024.0 * 1024.0);
		double retainedDeltaMiB = (liveBytesAfter - liveBytesBefore) / (1024.0 * 1024.0);
		Console.WriteLine($"BUDGET-SCENARIO-TEST-RUN-LIFECYCLE sample={sampleName} repeats={repeatCount} elapsedMedianMs={medianElapsedMs:0.0} elapsedMaxMs={elapsedMilliseconds[^1]:0.0} allocatedMedianMiB={medianAllocatedMiB:0.00} allocatedMaxMiB={allocatedBytes[^1] / 1048576.0:0.00} retainedDeltaMiB={retainedDeltaMiB:0.00} worldsCollected={worldsReleased} viewsCollected={viewsReleased} ui=hidden");
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	private static (WeakReference<SimulationWorld> World, WeakReference<BudgetScenarioTestRunForm> View) MeasureIsolatedTestRunCycle(
		BudgetScenarioAuthoringSession authoringSession, out double elapsedMilliseconds, out long allocatedBytes)
	{
		long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		Stopwatch timer = Stopwatch.StartNew();
		if (!BudgetScenarioTestRunSession.TryCreate(authoringSession,
			out BudgetScenarioTestRunSession? testRun, out string reason) || testRun is null)
			throw new InvalidOperationException("Repeated test-run creation failed: " + reason);

		SimulationWorld world = testRun.World;
		BudgetScenarioTestRunForm view = new(testRun);
		try
		{
			AssertTestRunGridSnapshot(view, world);
			Assert(testRun.Start(out reason), "Repeated test-run start failed: " + reason);
			testRun.AdvanceOneFixedStep();
			view.RefreshRuntimeViewForSelfTest();
			AssertTestRunGridSnapshot(view, world);
			Assert(testRun.World.ElapsedSimulationSeconds == SimulationWorld.FixedSimulationStepSeconds,
				"Repeated test-run view sampling must follow one real Core fixed step.");
		}
		finally
		{
			view.Dispose();
		}

		timer.Stop();
		elapsedMilliseconds = timer.Elapsed.TotalMilliseconds;
		allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
		Assert(testRun.IsEnded && world.IsPaused,
			"Disposing the hidden test-run view must end its timer and pause the isolated world.");
		return (new WeakReference<SimulationWorld>(world), new WeakReference<BudgetScenarioTestRunForm>(view));
	}

	private static string SerializeStateForScenarioParity(SavedGameState state)
	{
		string serialized = System.Text.Json.JsonSerializer.Serialize(state);
		string matchInstanceId = state.BudgetMatch?.MatchInstanceId ?? string.Empty;
		return string.IsNullOrEmpty(matchInstanceId)
			? serialized
			: serialized.Replace(matchInstanceId, "<match-instance>", StringComparison.Ordinal);
	}

	private static void AssertTestRunGridSnapshot(BudgetScenarioTestRunForm view, SimulationWorld world)
	{
		(int units, int objectives, int events, int ledger) = view.GetSnapshotRowCountsForSelfTest();
		BudgetMatchRules rules = world.ActiveBudgetRules
			?? throw new InvalidOperationException("Test-run grid assertions require the real active budget rules.");
		Unit firstUnit = world.Units.OrderBy(candidate => candidate.Id).First();
		Assert(view.UsesVirtualGridsForSelfTest
			&& units == world.Units.Count
			&& objectives == world.GetBudgetScenarioObjectiveProgressSnapshot().Count
			&& events == Math.Max(1, rules.ReinforcementEvents.Count)
			&& ledger == world.GetBudgetLedgerSnapshot().Count,
			"Virtual test-run grids must expose row counts from the current Core world snapshots.");
		Assert(view.GetUnitSnapshotCellForSelfTest(0, 0) == firstUnit.Id.ToString(CultureInfo.InvariantCulture)
			&& view.GetUnitSnapshotCellForSelfTest(0, 1) == firstUnit.Definition.Name,
			"Virtual unit-grid cells must project the current sorted Core unit identity and definition.");
	}

	private static void Assert(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}

	private static void AssertScenarioMapProjection()
	{
		const double widthKm = 300.0;
		const double heightKm = 150.0;
		RectangleF mapBounds = ScenarioMapProjection.GetMapBounds(new Size(1200, 600), widthKm, heightKm);
		Assert(!mapBounds.IsEmpty && mapBounds.Width > 0F && mapBounds.Height > 0F,
			"The scenario asset canvas must fit a valid map inside the available client area.");

		foreach ((double XKm, double YKm) expected in new[]
			{ (0.0, 0.0), (150.0, 75.0), (300.0, 150.0), (13.125, 142.875) })
		{
			Assert(ScenarioMapProjection.TryMapToClient(expected.XKm, expected.YKm,
				widthKm, heightKm, mapBounds, out PointF screen)
				&& ScenarioMapProjection.TryClientToMap(screen, mapBounds, widthKm, heightKm,
					out double actualXKm, out double actualYKm)
				&& Math.Abs(actualXKm - expected.XKm) < 0.01
				&& Math.Abs(actualYKm - expected.YKm) < 0.01,
				"Scenario map projection must round-trip corners, center, and fractional km positions.");
		}

		Assert(!ScenarioMapProjection.TryClientToMap(new PointF(mapBounds.Left - 1F, mapBounds.Top),
			mapBounds, widthKm, heightKm, out _, out _)
			&& ScenarioMapProjection.GetMapBounds(new Size(40, 30), widthKm, heightKm).IsEmpty,
			"Clicks beyond the map boundary and undersized canvas geometry must be rejected.");
	}

	private static void AssertScenarioMapTaskEditing()
	{
		BudgetScenarioObjectiveAssetOption[] targetOptions =
		[
			new("asset.blue-radar", Faction.Defender, "雷达"),
			new("asset.red-hq", Faction.Attacker, "指挥部")
		];
		Assert(ScenarioMapTaskEditing.FindObjectiveTargetOption(targetOptions.Reverse(), "asset.blue-radar")
			== targetOptions[0]
			&& ScenarioMapTaskEditing.FindObjectiveTargetOption(targetOptions, "list-index-0") is null,
			"Map-authored objective targets must resolve by stable asset request ID, never by current list position.");
		Assert(ScenarioMapTaskEditing.TryCreateTaskPreview("event.route", "asset.reinforcement-aircraft",
			UnitMissionTaskKind.FollowWaypointRoute, 0.0, 0.0, 0.0, 0.0, 0.0,
			[new UnitMissionWaypoint(42.0, 28.0), new UnitMissionWaypoint(61.5, 36.25)],
			out BudgetScenarioInitialAiTask? eventRoutePreview, out string eventRouteReason)
			&& eventRoutePreview is not null && eventRoutePreview.Id == "event.route"
			&& eventRoutePreview.UnitAssetRequestId == "asset.reinforcement-aircraft"
			&& eventRoutePreview.WaypointXKm == 42.0 && eventRoutePreview.WaypointYKm == 28.0
			&& ScenarioMapTaskEditing.TryMoveWaypoint(eventRoutePreview, 2, 65.25, 39.5,
				out BudgetScenarioInitialAiTask? editedEventRoute, out _)
			&& editedEventRoute is not null
			&& editedEventRoute.UnitAssetRequestId == "asset.reinforcement-aircraft"
			&& editedEventRoute.RouteWaypoints[1] == new UnitMissionWaypoint(65.25, 39.5)
			&& eventRoutePreview.RouteWaypoints[1] == new UnitMissionWaypoint(61.5, 36.25),
			"Map previews for event AI actions must retain stable actor/task identity and edit only a copied route draft: "
				+ eventRouteReason);

		BudgetScenarioInitialAiTask route = new()
		{
			Id = "map.edit.route",
			UnitAssetRequestId = "asset.aircraft",
			Kind = UnitMissionTaskKind.FollowWaypointRoute,
			WaypointXKm = 10.0,
			WaypointYKm = 10.0,
			RouteWaypoints = [new UnitMissionWaypoint(10.0, 10.0), new UnitMissionWaypoint(20.0, 20.0),
				new UnitMissionWaypoint(30.0, 30.0)]
		};
		Assert(ScenarioMapTaskEditing.TryMoveWaypoint(route, 2, 24.5, 18.25,
			out BudgetScenarioInitialAiTask? editedRoute, out string routeReason)
			&& editedRoute is not null && editedRoute.Id == route.Id
			&& editedRoute.UnitAssetRequestId == route.UnitAssetRequestId
			&& editedRoute.RouteWaypoints[1] == new UnitMissionWaypoint(24.5, 18.25)
			&& editedRoute.WaypointXKm == route.WaypointXKm
			&& route.RouteWaypoints[1] == new UnitMissionWaypoint(20.0, 20.0),
			"Map-editing a route waypoint must preserve stable task/asset identity and leave the source draft unchanged: " + routeReason);
		Assert(!ScenarioMapTaskEditing.TryMoveWaypoint(route, 4, 1.0, 1.0,
			out BudgetScenarioInitialAiTask? invalidRoute, out _)
			&& invalidRoute is null && route.RouteWaypoints.Count == 3,
			"A stale map waypoint index must be rejected without partially editing the route.");

		BudgetScenarioInitialAiTask patrol = new()
		{
			Id = "map.edit.patrol",
			UnitAssetRequestId = "asset.patrol",
			Kind = UnitMissionTaskKind.PatrolBetweenWaypoints,
			WaypointXKm = 5.0,
			WaypointYKm = 6.0,
			SecondaryWaypointXKm = 15.0,
			SecondaryWaypointYKm = 16.0
		};
		Assert(ScenarioMapTaskEditing.TryMoveWaypoint(patrol, 2, 19.0, 21.0,
			out BudgetScenarioInitialAiTask? editedPatrol, out string patrolReason)
			&& editedPatrol is not null && editedPatrol.SecondaryWaypointXKm == 19.0
			&& editedPatrol.SecondaryWaypointYKm == 21.0
			&& editedPatrol.WaypointXKm == patrol.WaypointXKm,
			"Map-editing the second patrol point must not alter the first point: " + patrolReason);
	}

	private sealed class InlineProgress<T> : IProgress<T>
	{
		private readonly Action<T> _report;

		public InlineProgress(Action<T> report) =>
			_report = report ?? throw new ArgumentNullException(nameof(report));

		public void Report(T value) => _report(value);
	}
}
