	using System.Globalization;
using System.Text;

namespace StrategicAirDefenseSandbox;

public sealed partial class SimulationWorld
{
	private const string BudgetAttackerObjectiveVictory = "预算作战胜利：进攻方完成关卡目标。";
	private const string BudgetDefenderObjectiveVictory = "预算作战胜利：防守方完成关卡目标。";
	private const string BudgetObjectiveDraw = "预算作战和局：双方在同一仿真步达成关卡目标。";
	private const int BudgetDestroyedUnitTombstoneSaveVersion = 89;

	private sealed class BudgetRuntimeState
	{
		public required BudgetMatchRules Rules { get; init; }
		public required string MatchInstanceId { get; init; }
		public bool RestoredLegacyPriceLedger { get; init; }
		public List<BudgetLedgerEntry> Ledger { get; } = new();
		public Dictionary<string, BudgetLedgerEntry> PendingAircraftOrders { get; } = new(StringComparer.Ordinal);
		public Dictionary<Faction, BudgetTechnologyFactionRuntimeState> TechnologyFactions { get; } = new();
		public Dictionary<string, BudgetLedgerEntry> ScenarioGrantsByRequestId { get; } = new(StringComparer.Ordinal);
		public Dictionary<string, BudgetScenarioReinforcementEvent> ScenarioEventsById { get; } = new(StringComparer.Ordinal);
		public Dictionary<string, List<BudgetScenarioEventResolution>> ReinforcementEventResolutionsByEventId { get; } = new(StringComparer.Ordinal);
		public HashSet<int> AccountedUnitIds { get; } = new();
		public HashSet<int> DestroyedUnitIds { get; } = new();
		public Dictionary<int, BudgetAssetRuntimeOrigin> AssetOriginsByUnitId { get; } = new();
	}

	private sealed record BudgetAssetRuntimeOrigin(string RequestId, Faction Faction,
		BudgetLedgerEntryKind AcquisitionKind, BudgetPurchasedUnitSnapshot Unit);

	private sealed record AirDefenseBatteryDeploymentItem(UnitDefinition Definition, double XKm, double YKm);
	internal const int MaximumScenarioReinforcementAttemptsPerStep = 32;

	internal void RecordDestroyedBudgetUnitIdsBeforeCleanup()
	{
		if (_budgetMatchState is null || _budgetMatchState.AccountedUnitIds.Count == 0)
			return;
		foreach (Unit unit in Units)
		{
			if (!unit.IsAlive && _budgetMatchState.AccountedUnitIds.Contains(unit.Id))
				_budgetMatchState.DestroyedUnitIds.Add(unit.Id);
		}
	}

	private BudgetRuntimeState? _budgetMatchState;
	private Guid _budgetWorldSessionId = Guid.NewGuid();
	private bool _budgetPurchaseCommitInProgress;
	private bool _budgetRemovalInProgress;

	private static BudgetRuntimeState CreateBudgetRuntimeState(BudgetMatchRules rules,
		bool restoredLegacyPriceLedger = false, string? matchInstanceId = null)
	{
		BudgetRuntimeState state = new()
		{
			Rules = rules,
			MatchInstanceId = matchInstanceId ?? Guid.NewGuid().ToString("N"),
			RestoredLegacyPriceLedger = restoredLegacyPriceLedger
		};
		foreach (BudgetScenarioReinforcementEvent authoredEvent in rules.ReinforcementEvents)
			state.ScenarioEventsById.Add(authoredEvent.Id, authoredEvent);
		if (rules.TechnologyTree is not null)
		{
			foreach (BudgetFactionTechnologySetup faction in rules.TechnologyTree.Factions)
			{
				BudgetTechnologyFactionRuntimeState technologyState = new();
				technologyState.CompletedNodeIds.UnionWith(faction.InitiallyCompletedNodeIds);
				state.TechnologyFactions.Add(faction.Faction, technologyState);
			}
		}
		return state;
	}

	private static bool IndexBudgetAssetEntry(BudgetRuntimeState state, BudgetLedgerEntry entry)
	{
		if (entry.Kind is not (BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.ScenarioGrant
			or BudgetLedgerEntryKind.AircraftOrderFulfillment))
			return true;
		foreach (BudgetPurchasedUnitSnapshot unit in entry.Units)
		{
			if (unit.UnitId <= 0 || unit.FrozenAssetValueUsd <= 0
				|| !state.AssetOriginsByUnitId.TryAdd(unit.UnitId,
					new BudgetAssetRuntimeOrigin(
						entry.Kind == BudgetLedgerEntryKind.AircraftOrderFulfillment ? entry.RelatedRequestId : entry.RequestId,
						entry.Faction, entry.Kind, unit)))
				return false;
		}
		return true;
	}

	public bool HasBudgetMatch => Mode == GameMode.FreeBattle && _budgetMatchState != null;

	public BudgetMatchRules? ActiveBudgetRules => _budgetMatchState == null
		? null
		: CloneRules(_budgetMatchState.Rules);

	public IReadOnlyList<BudgetLedgerEntry> GetBudgetLedgerSnapshot() => _budgetMatchState == null
		? Array.Empty<BudgetLedgerEntry>()
		: Array.AsReadOnly(_budgetMatchState.Ledger.Select(CloneLedgerEntry).ToArray());

	/// <summary>Returns authored objective state using the Core evaluator that also determines mission victory.</summary>
	public IReadOnlyList<BudgetScenarioObjectiveProgress> GetBudgetScenarioObjectiveProgressSnapshot()
	{
		if (_budgetMatchState is null)
			return Array.Empty<BudgetScenarioObjectiveProgress>();

		BudgetScenarioObjectiveProgress[] progress = _budgetMatchState.Rules.MissionObjectiveSets
			.SelectMany(set => set.Conditions.Select(objective => new BudgetScenarioObjectiveProgress(
				set.VictoryFaction, objective.Id, objective.Kind,
				IsBudgetObjectiveComplete(set.VictoryFaction, objective))))
			.ToArray();
		return Array.AsReadOnly(progress);
	}

	/// <summary>
	/// Returns mission HUD data for the command faction only. Objective completion and earned
	/// rewards are projected from the same Core rules and ledger that control the match.
	/// </summary>
	public BudgetPlayerMissionHudSnapshot? GetBudgetPlayerMissionHudSnapshot()
	{
		BudgetRuntimeState? state = _budgetMatchState;
		if (state is null)
			return null;

		Faction playerFaction = PlayerFaction;
		BudgetPlayerMissionObjectiveSetSnapshot[] objectiveSets = state.Rules.MissionObjectiveSets
			.Where(set => set.VictoryFaction == playerFaction)
			.Select(set => new BudgetPlayerMissionObjectiveSetSnapshot(
				set.CompletionMode,
				IsBudgetObjectiveSetComplete(set),
				Array.AsReadOnly(set.Conditions.Select(objective =>
				{
					(int remainingAssetCount, int totalAssetCount) = objective.Kind is BudgetScenarioObjectiveKind.DestroyAsset
						or BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime
						? GetBudgetObjectiveAssetCounts(objective.AssetRequestId) : (0, 0);
					long earnedTargetReward = state.Ledger
						.Where(entry => entry.Kind == BudgetLedgerEntryKind.StrategicTargetReward
							&& entry.Faction == playerFaction
							&& string.Equals(entry.RewardRuleId, objective.Id, StringComparison.Ordinal))
						.Sum(entry => entry.AmountUsd);
					double remainingSeconds = objective.Kind == BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime
						? Math.Max(0.0, objective.RequiredSimulationSeconds - ElapsedSimulationSeconds)
						: 0.0;
					return new BudgetPlayerMissionObjectiveSnapshot(
						objective.Id,
						objective.Kind,
						DescribeBudgetPlayerObjective(objective, playerFaction),
						objective.RequiredForVictory,
						IsBudgetObjectiveComplete(playerFaction, objective),
						objective.Kind == BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime
							&& totalAssetCount > 0 && remainingAssetCount < totalAssetCount,
						remainingAssetCount,
						totalAssetCount,
						objective.RequiredSimulationSeconds,
						remainingSeconds,
						objective.TargetRewardUsd,
						earnedTargetReward);
				}).ToArray())))
			.ToArray();
		long totalEarnedRewards = state.Ledger
			.Where(entry => entry.Faction == playerFaction
				&& entry.Kind is BudgetLedgerEntryKind.UnitKillReward or BudgetLedgerEntryKind.StrategicTargetReward)
			.Sum(entry => entry.AmountUsd);

		return new BudgetPlayerMissionHudSnapshot(
			playerFaction,
			state.Rules.ScenarioName,
			state.Rules.ScenarioBriefing,
			state.Rules.PlayerObjective,
			totalEarnedRewards,
			Array.AsReadOnly(objectiveSets));
	}

	private string DescribeBudgetPlayerObjective(BudgetScenarioObjective objective, Faction playerFaction)
	{
		switch (objective.Kind)
		{
			case BudgetScenarioObjectiveKind.DestroyAsset:
				return "摧毁 " + DescribeBudgetObjectiveGrant(objective.AssetRequestId);
			case BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime:
				return "保护 " + DescribeBudgetObjectiveGrant(objective.AssetRequestId);
			case BudgetScenarioObjectiveKind.EliminateFaction:
				Faction targetFaction = objective.TargetFaction ?? (playerFaction == Faction.Defender
					? Faction.Attacker : Faction.Defender);
				return $"消灭{FactionLabel(targetFaction)}全部单位、在途武器与待发弹道任务";
			case BudgetScenarioObjectiveKind.EventTriggered:
				return "完成任务事件：" + objective.Id;
			default:
				return "完成任务条件";
		}
	}

	private string DescribeBudgetObjectiveGrant(string requestId)
	{
		if (_budgetMatchState is null
			|| !_budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(requestId, out BudgetLedgerEntry? grant)
			|| grant.Units.Count == 0)
			return "战略目标";

		string[] labels = grant.Units
			.GroupBy(unit => unit.DefinitionId, StringComparer.OrdinalIgnoreCase)
			.OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
			.Select(group =>
			{
				string name = Catalog.TryGetUnit(group.Key, out UnitDefinition definition)
					? definition.Name : "战略资产";
				return group.Count() > 1 ? $"{name} ×{group.Count()}" : name;
			})
			.ToArray();
		return string.Join("、", labels);
	}

	private (int RemainingAssetCount, int TotalAssetCount) GetBudgetObjectiveAssetCounts(string requestId)
	{
		if (_budgetMatchState is null
			|| !_budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(requestId, out BudgetLedgerEntry? grant))
			return (0, 0);

		int remaining = 0;
		foreach (BudgetPurchasedUnitSnapshot grantedUnit in grant.Units)
		{
			Unit? unit = GetUnit(grantedUnit.UnitId);
			if (unit?.IsAlive == true)
				remaining++;
		}
		return (remaining, grant.Units.Count);
	}

	/// <summary>Returns detached event results so editor/test-run presentation cannot mutate Core match state.</summary>
	public IReadOnlyList<BudgetScenarioEventResolution> GetBudgetScenarioEventResolutionSnapshot() =>
		_budgetMatchState is null
			? Array.Empty<BudgetScenarioEventResolution>()
			: Array.AsReadOnly(_budgetMatchState.ReinforcementEventResolutionsByEventId.Values
				.SelectMany(resolutions => resolutions)
				.OrderBy(resolution => resolution.EventId, StringComparer.Ordinal)
				.ThenBy(resolution => resolution.OccurrenceIndex)
				.Select(CloneReinforcementEventResolution)
				.ToArray());

	internal bool TryAssignScenarioInitialAiTask(Unit unit, BudgetScenarioInitialAiTask authoredTask, out string reason)
		=> TryAssignScenarioInitialAiTask(unit, authoredTask, 0, out reason);

	internal bool TryAssignScenarioInitialAiTask(Unit unit, BudgetScenarioInitialAiTask authoredTask,
		int initialPatrolLegIndex, out string reason)
		=> TryAssignScenarioInitialAiTask(unit, authoredTask, initialPatrolLegIndex,
			AreaPatrolPattern.CardinalDiamond, out reason);

	internal bool TryAssignScenarioInitialAiTask(Unit unit, BudgetScenarioInitialAiTask authoredTask,
		int initialPatrolLegIndex, AreaPatrolPattern areaPatrolPattern, out string reason)
		=> TryAssignScenarioInitialAiTask(unit, authoredTask, initialPatrolLegIndex,
			areaPatrolPattern, 0, 1, out reason);

	internal bool TryAssignScenarioInitialAiTask(Unit unit, BudgetScenarioInitialAiTask authoredTask,
		int initialPatrolLegIndex, AreaPatrolPattern areaPatrolPattern,
		int patrolLaneIndex, int patrolLaneCount, out string reason)
		=> TryAssignScenarioAiTask(unit, authoredTask, false, initialPatrolLegIndex,
			areaPatrolPattern, patrolLaneIndex, patrolLaneCount, out reason);

	internal bool TryAssignScenarioEventAiTask(Unit unit, BudgetScenarioInitialAiTask authoredTask, out string reason)
		=> TryAssignScenarioAiTask(unit, authoredTask, true, 0,
			AreaPatrolPattern.CardinalDiamond, 0, 1, out reason);

	private bool TryAssignScenarioAiTask(Unit unit, BudgetScenarioInitialAiTask authoredTask,
		bool allowReplacingActiveTask, int initialPatrolLegIndex,
		AreaPatrolPattern areaPatrolPattern, int patrolLaneIndex, int patrolLaneCount,
		out string reason)
	{
		UnitMissionTaskState? activeTaskBeforeAssignment = unit?.MissionTask is UnitMissionTaskState currentTask
			&& currentTask.Status == UnitMissionTaskStatus.Active ? currentTask : null;
		if (!HasBudgetMatch || _budgetMatchState == null || unit == null || authoredTask == null
			|| !Units.Contains(unit) || !unit.IsAlive || unit.Faction == _budgetMatchState.Rules.PlayerFaction
			|| !unit.AutoControl || unit.DirectFlightControl
			|| (unit.HasActiveMissionTask && !allowReplacingActiveTask)
			|| unit.HasManualMoveDestination || unit.LogisticsTransferTask?.IsActive == true
			|| IsUnitInActiveGroundConvoy(unit.Id))
		{
			reason = allowReplacingActiveTask
				? "场景 AI 任务必须绑定仍在场、由 Core 自动控制且未被玩家机动或后勤任务占用的敌方独立单位。"
				: "初始 AI 任务必须绑定仍在场、由 Core 自动控制且尚无活动任务的敌方独立单位。";
			return false;
		}
		bool isPatrol = authoredTask.Kind == UnitMissionTaskKind.PatrolBetweenWaypoints;
		bool isAreaPatrol = authoredTask.Kind == UnitMissionTaskKind.PatrolWithinArea;
		bool isRoute = authoredTask.Kind == UnitMissionTaskKind.FollowWaypointRoute;
		bool hasValidPrimaryWaypoint = double.IsFinite(authoredTask.WaypointXKm)
			&& double.IsFinite(authoredTask.WaypointYKm)
			&& authoredTask.WaypointXKm >= 0.0 && authoredTask.WaypointXKm <= MapWidthKm
			&& authoredTask.WaypointYKm >= 0.0 && authoredTask.WaypointYKm <= MapHeightKm;
		bool hasValidSecondaryWaypoint = isPatrol
			? hasValidPrimaryWaypoint
				&& double.IsFinite(authoredTask.SecondaryWaypointXKm) && double.IsFinite(authoredTask.SecondaryWaypointYKm)
				&& authoredTask.SecondaryWaypointXKm >= 0.0 && authoredTask.SecondaryWaypointXKm <= MapWidthKm
				&& authoredTask.SecondaryWaypointYKm >= 0.0 && authoredTask.SecondaryWaypointYKm <= MapHeightKm
				&& MeasureSurfaceDistanceKm(authoredTask.WaypointXKm, authoredTask.WaypointYKm,
					authoredTask.SecondaryWaypointXKm, authoredTask.SecondaryWaypointYKm) > 0.5
				&& (!unit.IsNavalUnit || IsNavigableWater(authoredTask.SecondaryWaypointXKm, authoredTask.SecondaryWaypointYKm))
				&& (!unit.IsGroundUnit || IsNavigableLand(authoredTask.SecondaryWaypointXKm, authoredTask.SecondaryWaypointYKm))
			: authoredTask.Kind == UnitMissionTaskKind.MoveToWaypoint
				&& authoredTask.SecondaryWaypointXKm == 0.0 && authoredTask.SecondaryWaypointYKm == 0.0;
		bool hasValidAreaPatrol = isAreaPatrol
			&& double.IsFinite(authoredTask.PatrolRadiusKm) && authoredTask.PatrolRadiusKm > 0.5
			&& authoredTask.SecondaryWaypointXKm == 0.0 && authoredTask.SecondaryWaypointYKm == 0.0
			&& authoredTask.WaypointXKm - authoredTask.PatrolRadiusKm >= 0.0
			&& authoredTask.WaypointXKm + authoredTask.PatrolRadiusKm <= MapWidthKm
			&& authoredTask.WaypointYKm - authoredTask.PatrolRadiusKm >= 0.0
			&& authoredTask.WaypointYKm + authoredTask.PatrolRadiusKm <= MapHeightKm;
		bool hasValidRoute = isRoute
			&& authoredTask.SecondaryWaypointXKm == 0.0 && authoredTask.SecondaryWaypointYKm == 0.0
			&& authoredTask.PatrolRadiusKm == 0.0
			&& UnitMissionTaskRoute.IsValid(authoredTask.RouteWaypoints, MapWidthKm, MapHeightKm)
			&& authoredTask.RouteWaypoints.All(waypoint =>
				(!unit.IsNavalUnit || IsNavigableWater(waypoint.XKm, waypoint.YKm))
				&& (!unit.IsGroundUnit || IsNavigableLand(waypoint.XKm, waypoint.YKm)))
			&& authoredTask.WaypointXKm == authoredTask.RouteWaypoints[0].XKm
			&& authoredTask.WaypointYKm == authoredTask.RouteWaypoints[0].YKm;
		bool hasValidTaskShape = authoredTask.Kind switch
		{
			UnitMissionTaskKind.MoveToWaypoint => hasValidSecondaryWaypoint && authoredTask.PatrolRadiusKm == 0.0,
			UnitMissionTaskKind.PatrolBetweenWaypoints => hasValidSecondaryWaypoint && authoredTask.PatrolRadiusKm == 0.0,
			UnitMissionTaskKind.PatrolWithinArea => hasValidAreaPatrol,
			UnitMissionTaskKind.FollowWaypointRoute => hasValidRoute,
			_ => false
		};
		if (!hasValidPrimaryWaypoint || !hasValidTaskShape
			|| !Enum.IsDefined(typeof(AreaPatrolPattern), areaPatrolPattern)
			|| (isAreaPatrol && (initialPatrolLegIndex < 0
				|| initialPatrolLegIndex >= UnitMissionTaskState.GetPatrolWaypointCount(
					areaPatrolPattern, patrolLaneIndex, patrolLaneCount)))
			|| (!isAreaPatrol && (initialPatrolLegIndex != 0
				|| areaPatrolPattern != AreaPatrolPattern.CardinalDiamond
				|| patrolLaneIndex != 0 || patrolLaneCount != 1))
			|| !BudgetMatchScenarioFactory.IsValidScenarioId(authoredTask.Id)
			|| unit.MaxSpeedKph <= 0.05
			|| (isAreaPatrol && !unit.IsAirUnit)
			|| (unit.IsAirUnit && (unit.AirMission != AirMissionState.Combat
				|| unit.AircraftPhysics.GroundState != AircraftGroundState.Airborne))
			|| (unit.IsNavalUnit && !IsNavigableWater(authoredTask.WaypointXKm, authoredTask.WaypointYKm))
			|| (unit.IsGroundUnit && !IsNavigableLand(authoredTask.WaypointXKm, authoredTask.WaypointYKm)))
		{
			reason = "初始 AI 航路任务的类型、坐标、平台状态或目标地形无效。";
			return false;
		}
		unit.MissionTask = new UnitMissionTaskState(authoredTask.Id, authoredTask.Kind,
			UnitMissionTaskStatus.Active, authoredTask.WaypointXKm, authoredTask.WaypointYKm,
			authoredTask.SecondaryWaypointXKm, authoredTask.SecondaryWaypointYKm,
			authoredTask.PatrolRadiusKm, PatrolLegIndex: isAreaPatrol ? initialPatrolLegIndex : 0,
			RouteWaypoints: isRoute
				? Array.AsReadOnly(authoredTask.RouteWaypoints.ToArray()) : null,
			AreaPatrolPattern: areaPatrolPattern,
			PatrolLaneIndex: patrolLaneIndex,
			PatrolLaneCount: patrolLaneCount);
		Log(activeTaskBeforeAssignment is not null && allowReplacingActiveTask
			? $"AI 任务切换：{unit.Label} 从 {activeTaskBeforeAssignment.TaskId} 改派到 {authoredTask.Id}。"
			: isAreaPatrol
				? $"AI 区域巡逻任务已分配：{unit.Label} 在 {authoredTask.PatrolRadiusKm:0.####} km 半径按 {unit.MissionTask!.GetActiveWaypointCount()} 点航路循环。"
				: isRoute
					? $"AI 顺序航路任务已分配：{unit.Label} 共 {authoredTask.RouteWaypoints.Count} 个航点。"
				: isPatrol
					? $"AI 巡逻任务已分配：{unit.Label} 在两个已验证航点间循环。"
					: $"AI 任务已分配：{unit.Label} 执行航路点 {authoredTask.Id}。");
		reason = string.Empty;
		return true;
	}

	internal void UpdateBudgetScenarioReinforcementEvents()
	{
		if (!HasBudgetMatch || _budgetMatchState is null || !BattleStarted)
			return;

		int attemptsThisStep = 0;
		foreach (BudgetScenarioReinforcementEvent authoredEvent in _budgetMatchState.Rules.ReinforcementEvents)
		{
			IReadOnlyList<BudgetScenarioEventResolution> resolutions = GetScenarioEventResolutions(authoredEvent.Id);
			if (IsScenarioReinforcementEventTerminal(authoredEvent, resolutions))
				continue;

			int nextOccurrence = resolutions.Count + 1;
			if (!string.IsNullOrWhiteSpace(authoredEvent.CancelIfAssetDestroyedRequestId)
				&& IsScenarioGrantDestroyed(authoredEvent.CancelIfAssetDestroyedRequestId))
			{
				RecordScenarioEventResolution(authoredEvent, nextOccurrence,
					BudgetScenarioEventResolutionStatus.Cancelled,
					$"取消条件满足：初始资产 {authoredEvent.CancelIfAssetDestroyedRequestId} 已被摧毁。" );
				Log($"关卡增援事件 {authoredEvent.Id} 的第 {nextOccurrence} 次执行已取消：指定初始资产被摧毁。" );
				continue;
			}
			if (TryGetFailedScenarioEventPrerequisite(authoredEvent, resolutions, out string prerequisiteFailure))
			{
				RecordScenarioEventResolution(authoredEvent, resolutions.Count + 1,
					BudgetScenarioEventResolutionStatus.PrerequisiteFailed, prerequisiteFailure);
				Log($"关卡事件 {authoredEvent.Id} 未执行：{prerequisiteFailure}");
				continue;
			}

			if (attemptsThisStep + authoredEvent.Actions.Count > MaximumScenarioReinforcementAttemptsPerStep
				|| !TryGetScenarioEventDueTime(authoredEvent, resolutions, out double dueAtSimulationSeconds)
				|| dueAtSimulationSeconds > ElapsedSimulationSeconds + 1e-9)
				continue;

			List<BudgetScenarioEventActionResult> actionResults = new(authoredEvent.Actions.Count);
			Unit? aircraft = null;
			List<string> actionMessages = new(authoredEvent.Actions.Count);
			for (int actionIndex = 0; actionIndex < authoredEvent.Actions.Count; actionIndex++)
			{
				attemptsThisStep++;
				BudgetScenarioReinforcementEvent actionView = SimulationWorld.CreateEventActionView(authoredEvent,
					authoredEvent.Actions[actionIndex]);
				bool actionCompleted = TryExecuteBudgetScenarioEventAction(actionView, nextOccurrence,
					actionIndex, authoredEvent.Actions.Count, out Unit? producedAircraft, out string actionResult);
				if (producedAircraft is not null)
					aircraft = producedAircraft;
				actionResults.Add(new BudgetScenarioEventActionResult
				{
					ActionIndex = actionIndex,
					Status = actionCompleted ? BudgetScenarioEventActionResultStatus.Completed
						: BudgetScenarioEventActionResultStatus.Failed,
					Result = actionResult
				});
				actionMessages.Add(actionResult);
				if (!actionCompleted)
					break;
			}
			bool completed = actionResults.Count == authoredEvent.Actions.Count
				&& actionResults.All(item => item.Status == BudgetScenarioEventActionResultStatus.Completed);
			string result = string.Join("；", actionMessages);
			var resolution = new BudgetScenarioEventResolution
			{
				EventId = authoredEvent.Id,
				OccurrenceIndex = nextOccurrence,
				Status = completed ? BudgetScenarioEventResolutionStatus.Completed : BudgetScenarioEventResolutionStatus.Failed,
				ResolvedAtSimulationSeconds = ElapsedSimulationSeconds,
				Result = result,
				ActionResults = actionResults
			};
			AddScenarioEventResolution(resolution);
			if (completed && aircraft is not null)
				Log($"关卡增援事件 {authoredEvent.Id} 第 {nextOccurrence}/{authoredEvent.MaximumOccurrences} 次：{aircraft.Label} 已从授权机场起飞滑跑，预算已记账。" );
			else if (completed)
				Log($"关卡事件 {authoredEvent.Id} 第 {nextOccurrence}/{authoredEvent.MaximumOccurrences} 次已完成：{result}" );
			else
				Log($"关卡事件 {authoredEvent.Id} 第 {nextOccurrence}/{authoredEvent.MaximumOccurrences} 次未执行：{result}" );
		}
	}

	private bool TryExecuteBudgetScenarioEventAction(BudgetScenarioReinforcementEvent authoredEvent,
		int occurrenceIndex, int actionIndex, int actionCount, out Unit? aircraft, out string result)
	{
		aircraft = null;
		switch (authoredEvent.ActionKind)
		{
			case BudgetScenarioEventActionKind.AircraftReinforcement:
			{
				bool reinforced = TryExecuteBudgetScenarioReinforcement(authoredEvent, occurrenceIndex,
					actionIndex, actionCount, out aircraft, out result);
				if (reinforced)
					result = $"机场增援已执行：{aircraft?.Label ?? authoredEvent.AircraftDefinitionId}。";
				return reinforced;
			}
			case BudgetScenarioEventActionKind.GrantBudgetIncome:
				if (!TryApplyScenarioBudgetIncome(authoredEvent.Id, occurrenceIndex, actionIndex,
					authoredEvent.BudgetIncomeFaction, authoredEvent.BudgetIncomeAmountUsd, out result))
					return false;
				result = $"关卡收入已入账：{FactionLabel(authoredEvent.BudgetIncomeFaction)} +{FormatBudgetUsd(authoredEvent.BudgetIncomeAmountUsd)}。";
				return true;
			case BudgetScenarioEventActionKind.AssignAiMoveToWaypoint:
				if (_budgetMatchState is null
					|| !_budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(authoredEvent.TargetAssetRequestId,
						out BudgetLedgerEntry? targetGrant)
					|| targetGrant.Units.Count != 1
					|| GetUnit(targetGrant.Units[0].UnitId) is not Unit target
					|| target.Faction != authoredEvent.Faction)
				{
					result = "指定的敌方初始单位不存在或不属于事件阵营。";
					return false;
				}
				var task = new BudgetScenarioInitialAiTask
				{
					Id = authoredEvent.MissionTaskId,
					UnitAssetRequestId = authoredEvent.TargetAssetRequestId,
					Kind = authoredEvent.MissionTaskKind,
					WaypointXKm = authoredEvent.MissionTaskWaypointXKm,
					WaypointYKm = authoredEvent.MissionTaskWaypointYKm,
					SecondaryWaypointXKm = authoredEvent.MissionTaskSecondaryWaypointXKm ?? 0.0,
					SecondaryWaypointYKm = authoredEvent.MissionTaskSecondaryWaypointYKm ?? 0.0,
					PatrolRadiusKm = authoredEvent.MissionTaskPatrolRadiusKm,
					RouteWaypoints = authoredEvent.MissionTaskRouteWaypoints?.ToList() ?? new List<UnitMissionWaypoint>()
				};
				string? replacedTaskId = target.MissionTask is { Status: UnitMissionTaskStatus.Active } previousTask
					? previousTask.TaskId : null;
				if (!TryAssignScenarioEventAiTask(target, task, out result))
					return false;
				string assignedTaskDescription = authoredEvent.MissionTaskKind switch
				{
					UnitMissionTaskKind.PatrolBetweenWaypoints =>
						$"AI 初始单位 {authoredEvent.TargetAssetRequestId} 已接收双点巡逻任务 {authoredEvent.MissionTaskId}",
					UnitMissionTaskKind.PatrolWithinArea =>
						$"AI 初始单位 {authoredEvent.TargetAssetRequestId} 已接收区域巡逻任务 {authoredEvent.MissionTaskId}",
					UnitMissionTaskKind.FollowWaypointRoute =>
						$"AI 初始单位 {authoredEvent.TargetAssetRequestId} 已接收 {authoredEvent.MissionTaskRouteWaypoints?.Count ?? 0} 点顺序航路任务 {authoredEvent.MissionTaskId}",
					_ => $"AI 初始单位 {authoredEvent.TargetAssetRequestId} 已接收航点任务 {authoredEvent.MissionTaskId}"
				};
				result = replacedTaskId is null
					? assignedTaskDescription + "。"
					: $"AI 初始单位 {authoredEvent.TargetAssetRequestId} 从任务 {replacedTaskId} 切换为新任务 {authoredEvent.MissionTaskId}。";
				return true;
			case BudgetScenarioEventActionKind.CompleteMissionObjective:
				BudgetScenarioObjective? objective = _budgetMatchState?.Rules.MissionObjectiveSets
					.Where(set => set.VictoryFaction == authoredEvent.Faction)
					.SelectMany(set => set.Conditions)
					.FirstOrDefault(candidate => candidate.Id == authoredEvent.TargetObjectiveId);
				if (objective?.Kind != BudgetScenarioObjectiveKind.EventTriggered)
				{
					result = "指定目标不存在、不是事件触发目标，或不属于事件阵营。";
					return false;
				}
				result = $"关卡目标 {objective!.Id} 已由场景事件完成。";
				return true;
			default:
				result = "关卡事件引用了未注册的 Core 动作执行器。";
				return false;
		}
	}

	private bool TryExecuteBudgetScenarioReinforcement(BudgetScenarioReinforcementEvent authoredEvent, int occurrenceIndex,
		int actionIndex, int actionCount, out Unit? aircraft, out string reason)
	{
		aircraft = null;
		if (_budgetMatchState is null
			|| !_budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(authoredEvent.EntryAirportAssetRequestId,
				out BudgetLedgerEntry? airportGrant)
			|| airportGrant.Units.Count != 1
			|| GetUnit(airportGrant.Units[0].UnitId) is not Unit airport
			|| !airport.IsAlive || airport.Faction != authoredEvent.Faction
			|| airport.Definition.Kind != UnitKind.Airport)
		{
			reason = "指定的己方初始机场不存在、已失效或不再可用；没有扣款。";
			return false;
		}
		if (!Catalog.TryGetUnit(authoredEvent.AircraftDefinitionId, out UnitDefinition aircraftDefinition)
			|| aircraftDefinition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
		{
			reason = "增援定义不再是受支持的固定翼飞机或直升机；没有扣款。";
			return false;
		}
		TerrainSample runway = GetTerrainAt(airport.X, airport.Y);
		if (!runway.IsKnown)
		{
			reason = "授权机场跑道地形未知，无法安全生成起飞状态；没有扣款。";
			return false;
		}
		if (!TryGetBudgetPurchaseQuoteCore(aircraftDefinition.Id, authoredEvent.Faction,
			airport.X, airport.Y, null, allowScenarioReinforcement: true,
			out BudgetPurchaseQuote? quote, out reason) || quote is null)
			return false;

		string requestId = GetScenarioReinforcementActionPurchaseRequestId(authoredEvent.Id,
			occurrenceIndex, actionIndex, actionCount);
		return TryCommitBudgetPurchaseCore(requestId, quote, airport, commandRoot: null, out aircraft, out _, out reason)
			&& aircraft is not null;
	}

	private bool TryApplyScenarioBudgetIncome(string eventId, int occurrenceIndex, int actionIndex,
		Faction beneficiaryFaction, long amountUsd, out string reason)
	{
		if (_budgetMatchState is null || !BudgetMatchScenarioFactory.IsValidScenarioId(eventId)
			|| occurrenceIndex < 1 || actionIndex < 0
			|| !Enum.IsDefined(typeof(Faction), beneficiaryFaction)
			|| amountUsd <= 0 || amountUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd)
		{
			reason = "关卡收入交易参数无效，余额未改变。";
			return false;
		}

		string requestId = GetScenarioBudgetIncomeRequestId(eventId, occurrenceIndex, actionIndex);
		string relatedRequestId = GetScenarioBudgetIncomeRelatedRequestId(eventId, occurrenceIndex, actionIndex);
		string requestFingerprint = GetScenarioBudgetIncomeFingerprint(
			eventId, occurrenceIndex, actionIndex, beneficiaryFaction, amountUsd);
		BudgetLedgerEntry? existing = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			string.Equals(entry.RequestId, requestId, StringComparison.Ordinal));
		if (existing is not null)
		{
			bool exactReplay = existing.Kind == BudgetLedgerEntryKind.Income
				&& existing.Faction == beneficiaryFaction
				&& existing.AmountUsd == amountUsd
				&& existing.AssetValueUsd == 0
				&& existing.Lines.Count == 0 && existing.Units.Count == 0
				&& string.Equals(existing.RelatedRequestId, relatedRequestId, StringComparison.Ordinal)
				&& string.Equals(existing.RequestFingerprint, requestFingerprint, StringComparison.Ordinal);
			reason = exactReplay ? string.Empty : "关卡收入交易身份已被不同业务数据占用，余额未改变。";
			return exactReplay;
		}

		if (!TryGetBudgetBalance(beneficiaryFaction, out long balanceUsd, out reason))
			return false;
		if (balanceUsd < 0 || balanceUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd - amountUsd)
		{
			reason = "该阵营预算余额将超过关卡上限，拒绝本次收入且不改变余额。";
			return false;
		}

		BudgetLedgerEntry income = CreateBudgetLedgerEntry(requestId, BudgetLedgerEntryKind.Income,
			beneficiaryFaction, amountUsd, assetValueUsd: 0, Array.Empty<BudgetCostLine>(),
			Array.Empty<BudgetPurchasedUnitSnapshot>(), requestFingerprint);
		income.RelatedRequestId = relatedRequestId;
		_budgetMatchState.Ledger.Add(income);
		reason = string.Empty;
		return true;
	}

	internal static string GetScenarioBudgetIncomeRequestId(string eventId, int occurrenceIndex, int actionIndex)
	{
		string eventHash = UnitCostCatalog.ComputeSha256Hex(Encoding.UTF8.GetBytes(eventId));
		return "scenario-income." + eventHash + ".occ-"
			+ occurrenceIndex.ToString("D2", CultureInfo.InvariantCulture) + ".action-"
			+ (actionIndex + 1).ToString("D2", CultureInfo.InvariantCulture);
	}

	internal static string GetScenarioBudgetIncomeRelatedRequestId(string eventId, int occurrenceIndex, int actionIndex) =>
		"event:" + eventId + ":" + occurrenceIndex.ToString(CultureInfo.InvariantCulture)
		+ ":" + (actionIndex + 1).ToString(CultureInfo.InvariantCulture);

	internal static string GetScenarioBudgetIncomeFingerprint(string eventId, int occurrenceIndex, int actionIndex,
		Faction faction, long amountUsd)
	{
		string payload = string.Join("\n", eventId,
			occurrenceIndex.ToString(CultureInfo.InvariantCulture),
			actionIndex.ToString(CultureInfo.InvariantCulture), faction.ToString(),
			amountUsd.ToString(CultureInfo.InvariantCulture));
		return "scenario-income|" + UnitCostCatalog.ComputeSha256Hex(Encoding.UTF8.GetBytes(payload));
	}

	internal static string GetScenarioReinforcementPurchaseRequestId(string eventId, int occurrenceIndex) =>
		occurrenceIndex == 1
			? "scenario-reinforcement." + eventId
			: "scenario-reinforcement." + eventId + ".occ-" + occurrenceIndex.ToString("D2", CultureInfo.InvariantCulture);

	internal static string GetScenarioReinforcementActionPurchaseRequestId(string eventId, int occurrenceIndex,
		int actionIndex, int actionCount)
	{
		string occurrenceRequestId = GetScenarioReinforcementPurchaseRequestId(eventId, occurrenceIndex);
		return actionCount == 1 ? occurrenceRequestId
			: occurrenceRequestId + ".action-" + (actionIndex + 1).ToString("D2", CultureInfo.InvariantCulture);
	}

	private static string GetScenarioEventResolutionKey(string eventId, int occurrenceIndex) =>
		eventId + "\n" + occurrenceIndex.ToString(CultureInfo.InvariantCulture);

	private static string CreateBudgetPurchaseRefundRequestId(string purchaseRequestId) =>
		"refund:" + UnitCostCatalog.ComputeSha256Hex(Encoding.UTF8.GetBytes(purchaseRequestId));

	private IReadOnlyList<BudgetScenarioEventResolution> GetScenarioEventResolutions(string eventId) =>
		_budgetMatchState is not null
			&& _budgetMatchState.ReinforcementEventResolutionsByEventId.TryGetValue(eventId,
				out List<BudgetScenarioEventResolution>? resolutions)
			? resolutions
			: Array.Empty<BudgetScenarioEventResolution>();

	private void AddScenarioEventResolution(BudgetScenarioEventResolution resolution)
	{
		if (_budgetMatchState is null)
			throw new InvalidOperationException("Budget event state is not initialized.");
		if (!_budgetMatchState.ReinforcementEventResolutionsByEventId.TryGetValue(resolution.EventId,
			out List<BudgetScenarioEventResolution>? resolutions))
		{
			resolutions = new List<BudgetScenarioEventResolution>();
			_budgetMatchState.ReinforcementEventResolutionsByEventId.Add(resolution.EventId, resolutions);
		}
		if (resolution.OccurrenceIndex != resolutions.Count + 1)
			throw new InvalidOperationException("Budget event occurrences must resolve in contiguous order.");
		resolutions.Add(CloneReinforcementEventResolution(resolution));
	}

	private bool IsScenarioGrantDestroyed(string requestId)
	{
		if (_budgetMatchState is null
			|| !_budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(requestId, out BudgetLedgerEntry? grant)
			|| grant.Units.Count == 0)
			return false;

		foreach (BudgetPurchasedUnitSnapshot grantedUnit in grant.Units)
		{
			Unit? unit = GetUnit(grantedUnit.UnitId);
			if (unit is not null && unit.IsAlive)
				return false;
		}
		return true;
	}

	private bool TryGetScenarioEventDueTime(BudgetScenarioReinforcementEvent authoredEvent,
		IReadOnlyList<BudgetScenarioEventResolution> resolutions, out double dueAtSimulationSeconds)
	{
		if (resolutions.Count == 0)
		{
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.SimulationTime)
			{
				dueAtSimulationSeconds = authoredEvent.TriggerAtSimulationSeconds;
				return true;
			}
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
				&& IsScenarioGrantDestroyed(authoredEvent.TriggerAssetRequestId))
			{
				dueAtSimulationSeconds = ElapsedSimulationSeconds;
				return true;
			}
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted
				&& IsScenarioMissionTaskCompleted(authoredEvent.TriggerAssetRequestId,
					authoredEvent.TriggerMissionTaskId))
			{
				dueAtSimulationSeconds = ElapsedSimulationSeconds;
				return true;
			}
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted
				&& TryGetCompletedScenarioEventTriggerTime(authoredEvent.TriggerEventId,
					out double triggerEventCompletedAtSimulationSeconds))
			{
				dueAtSimulationSeconds = triggerEventCompletedAtSimulationSeconds;
				return true;
			}
			dueAtSimulationSeconds = double.PositiveInfinity;
			return false;
		}

		dueAtSimulationSeconds = resolutions[^1].ResolvedAtSimulationSeconds + authoredEvent.RepeatIntervalSeconds;
		return true;
	}

	private bool IsScenarioMissionTaskCompleted(string unitAssetRequestId, string missionTaskId)
	{
		if (_budgetMatchState is null
			|| !_budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(unitAssetRequestId,
				out BudgetLedgerEntry? grant)
			|| grant.Units.Count != 1
			|| GetUnit(grant.Units[0].UnitId)?.MissionTask is not UnitMissionTaskState task)
			return false;

		return task.Status == UnitMissionTaskStatus.Completed
			&& string.Equals(task.TaskId, missionTaskId, StringComparison.Ordinal);
	}

	private bool TryGetCompletedScenarioEventTriggerTime(string triggerEventId,
		out double completedAtSimulationSeconds)
	{
		completedAtSimulationSeconds = double.PositiveInfinity;
		if (_budgetMatchState is null
			|| !_budgetMatchState.ScenarioEventsById.ContainsKey(triggerEventId))
			return false;

		IReadOnlyList<BudgetScenarioEventResolution> resolutions = GetScenarioEventResolutions(triggerEventId);
		foreach (BudgetScenarioEventResolution resolution in resolutions)
		{
			if (resolution.Status != BudgetScenarioEventResolutionStatus.Completed
				|| resolution.ResolvedAtSimulationSeconds >= ElapsedSimulationSeconds - 1e-9)
				continue;
			completedAtSimulationSeconds = resolution.ResolvedAtSimulationSeconds;
			return true;
		}
		return false;
	}

	private bool TryGetFailedScenarioEventPrerequisite(BudgetScenarioReinforcementEvent authoredEvent,
		IReadOnlyList<BudgetScenarioEventResolution> resolutions, out string reason)
	{
		reason = string.Empty;
		if (resolutions.Count != 0
			|| authoredEvent.TriggerKind != BudgetScenarioReinforcementTriggerKind.EventCompleted
			|| _budgetMatchState is null
			|| !_budgetMatchState.ScenarioEventsById.TryGetValue(authoredEvent.TriggerEventId,
				out BudgetScenarioReinforcementEvent? triggerEvent))
			return false;

		IReadOnlyList<BudgetScenarioEventResolution> triggerResolutions =
			GetScenarioEventResolutions(triggerEvent.Id);
		if (triggerResolutions.Any(resolution => resolution.Status == BudgetScenarioEventResolutionStatus.Completed)
			|| !IsScenarioReinforcementEventTerminal(triggerEvent, triggerResolutions)
			|| triggerResolutions[^1].ResolvedAtSimulationSeconds >= ElapsedSimulationSeconds - 1e-9)
			return false;

		reason = $"前置事件 {triggerEvent.Id} 已终止且没有成功结果。";
		return true;
	}

	private static bool IsScenarioReinforcementEventTerminal(BudgetScenarioReinforcementEvent authoredEvent,
		IReadOnlyList<BudgetScenarioEventResolution> resolutions)
	{
		if (resolutions.Count == 0)
			return false;
		BudgetScenarioEventResolution latest = resolutions[^1];
		return latest.Status is BudgetScenarioEventResolutionStatus.Cancelled
			or BudgetScenarioEventResolutionStatus.PrerequisiteFailed
			|| resolutions.Count >= authoredEvent.MaximumOccurrences
			|| (latest.Status == BudgetScenarioEventResolutionStatus.Failed && !authoredEvent.ContinueAfterFailure);
	}

	private void RecordScenarioEventResolution(BudgetScenarioReinforcementEvent authoredEvent, int occurrenceIndex,
		BudgetScenarioEventResolutionStatus status, string result) =>
		AddScenarioEventResolution(new BudgetScenarioEventResolution
		{
			EventId = authoredEvent.Id,
			OccurrenceIndex = occurrenceIndex,
			Status = status,
			ResolvedAtSimulationSeconds = ElapsedSimulationSeconds,
			Result = result
		});

	public bool TryGetBudgetBalance(Faction faction, out long balanceUsd, out string reason)
	{
		balanceUsd = 0;
		if (!HasBudgetMatch || _budgetMatchState == null)
		{
			reason = "当前战局没有启用预算规则。";
			return false;
		}
		if (!Enum.IsDefined(typeof(Faction), faction))
		{
			reason = "预算阵营无效。";
			return false;
		}
		try
		{
			balanceUsd = ComputeBalance(_budgetMatchState.Rules, _budgetMatchState.Ledger, faction);
			reason = string.Empty;
			return true;
		}
		catch (OverflowException)
		{
			reason = "预算账本超出安全金额范围。";
			return false;
		}
	}

	public bool TryGetBudgetLoadoutCostPreview(
		string definitionId,
		IEnumerable<LoadoutEntry>? initialLoadout,
		out IReadOnlyList<BudgetCostLine> lines,
		out long totalUsd,
		out string reason)
	{
		lines = Array.Empty<BudgetCostLine>();
		totalUsd = 0;
		if (!HasBudgetMatch || _budgetMatchState == null)
		{
			reason = "当前战局没有启用预算挂载报价。";
			return false;
		}
		if (BattleStarted)
		{
			reason = "交战开始后不能修改已购买单位的挂载报价。";
			return false;
		}
		if (string.IsNullOrWhiteSpace(definitionId) || !Catalog.TryGetUnit(definitionId, out UnitDefinition definition)
			|| !_budgetMatchState.Rules.AllowedUnitDefinitionIds.Contains(definition.Id, StringComparer.OrdinalIgnoreCase))
		{
			reason = "该单位不在当前预算关卡的允许采购目录中。";
			return false;
		}

		LoadoutEntry[] loadout;
		try
		{
			loadout = (initialLoadout ?? definition.DefaultLoadout ?? Array.Empty<LoadoutEntry>()).ToArray();
		}
		catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
		{
			reason = "无法读取请求的初始挂载：" + exception.Message;
			return false;
		}

		if (!IsTechnologyLoadoutUnlocked(PlayerFaction, definition.Id, loadout, out reason))
			return false;
		Unit probe = new() { Id = -1, Definition = definition, Faction = PlayerFaction };
		if (!TrySetLoadout(probe, loadout, out reason))
			return false;
		return Catalog.UnitCosts.TryBuildUnitLines(definition, loadout, out lines, out totalUsd, out reason);
	}

	public bool TryBeginBudgetMatch(BudgetMatchRules rules, out string reason)
		=> TryBeginBudgetMatch(rules, requireEveryEventObjectiveToHaveAction: true, out reason);

	internal bool TryBeginBudgetMatch(BudgetMatchRules rules,
		bool requireEveryEventObjectiveToHaveAction, out string reason)
	{
		if (rules == null)
		{
			reason = "预算关卡规则为空。";
			return false;
		}
		if (Mode != GameMode.FreeBattle || BattleStarted || _budgetMatchState != null || Units.Count != 0 || Projectiles.Count != 0
			|| QueuedBallisticLaunches.Count != 0 || AirportLaunchOrders.Count != 0)
		{
			reason = "预算规则只能在空白、未开战的自由对抗世界初始化。";
			return false;
		}
		if (!TryValidateBudgetRules(rules, Catalog, MapWidthKm, MapHeightKm,
			requireEveryEventObjectiveToHaveAction, out BudgetMatchRules normalized, out reason))
			return false;

		PlayerFaction = normalized.PlayerFaction;
		_budgetMatchState = CreateBudgetRuntimeState(normalized);
		_budgetWorldSessionId = Guid.NewGuid();
		BattleStarted = false;
		Outcome = null;
		IsPaused = true;
		Log($"预算作战已初始化：{normalized.ScenarioName}；账本使用美元等值游戏积分，各公开/代理价格的来源年份与通胀口径以成本档案为准。初始资产按关卡授予记账。" );
		reason = string.Empty;
		return true;
	}

	public bool TryGetBudgetPurchaseQuote(
		string definitionId,
		Faction faction,
		double xKm,
		double yKm,
		IEnumerable<LoadoutEntry>? initialLoadout,
		out BudgetPurchaseQuote? quote,
		out string reason) => TryGetBudgetPurchaseQuoteCore(definitionId, faction, xKm, yKm,
			initialLoadout, allowScenarioReinforcement: false, out quote, out reason);

	internal bool TryGetBudgetScenarioSetupPurchaseQuote(string definitionId, Faction faction,
		double xKm, double yKm, IEnumerable<LoadoutEntry>? initialLoadout,
		out BudgetPurchaseQuote? quote, out string reason)
		=> TryGetBudgetPurchaseQuoteCore(definitionId, faction, xKm, yKm, initialLoadout,
			allowScenarioReinforcement: false, out quote, out reason,
			allowTechnologyScenarioSetupPurchase: true);

	private bool TryGetBudgetPurchaseQuoteCore(
		string definitionId,
		Faction faction,
		double xKm,
		double yKm,
		IEnumerable<LoadoutEntry>? initialLoadout,
		bool allowScenarioReinforcement,
		out BudgetPurchaseQuote? quote,
		out string reason,
		int? airportUnitId = null,
		bool allowTechnologyAircraftOrder = false,
		bool allowTechnologyAiPurchase = false,
		bool allowTechnologyScenarioSetupPurchase = false)
	{
		quote = null;
		reason = string.Empty;
		if (!HasBudgetMatch || _budgetMatchState == null)
		{
			reason = "当前战局没有启用预算购买。";
			return false;
		}
		if (!string.IsNullOrEmpty(Outcome))
		{
			reason = "战局已结束，不能提交新采购。";
			return false;
		}
		if (allowTechnologyAiPurchase && !IsBudgetTechnologyAiFaction(faction))
		{
			reason = "对手AI采购只能由启用标准AI策略的非玩家阵营在科技树战斗中提交。";
			return false;
		}
		bool allowTechnologyBattlePurchase = HasTechnologyTreeMatch && BattleStarted && !allowScenarioReinforcement;
		if (BattleStarted && !allowScenarioReinforcement && !allowTechnologyBattlePurchase)
		{
			reason = "交战开始后本关未开放战中增援购买。";
			return false;
		}
		if (allowTechnologyScenarioSetupPurchase && HasTechnologyTreeMatch && BattleStarted)
		{
			reason = "科技树初始资产采购授权只允许在未开战的场景构建阶段使用。";
			return false;
		}
		bool allowTechnologyScenarioSetup = allowTechnologyScenarioSetupPurchase
			&& HasTechnologyTreeMatch && !BattleStarted;
		if (HasTechnologyTreeMatch && faction != _budgetMatchState.Rules.PlayerFaction
			&& !allowTechnologyAiPurchase && !allowScenarioReinforcement && !allowTechnologyScenarioSetup)
		{
			reason = "科技树公开购买入口只接受本局所选玩家阵营。";
			return false;
		}
		if (allowTechnologyAircraftOrder && (!HasTechnologyTreeMatch || !BattleStarted
			|| allowScenarioReinforcement || !airportUnitId.HasValue
			|| (faction != _budgetMatchState.Rules.PlayerFaction && !allowTechnologyAiPurchase)))
		{
			reason = "机场航空订单仅能由开战后的科技树玩家阵营或获准标准AI提交。";
			return false;
		}
		if (string.IsNullOrWhiteSpace(definitionId) || !Catalog.TryGetUnit(definitionId, out UnitDefinition definition))
		{
			reason = "单位型号不存在于当前资料目录。";
			return false;
		}
		if (HasTechnologyTreeMatch
			&& definition.Kind is (UnitKind.Aircraft or UnitKind.Helicopter)
			&& !allowTechnologyAircraftOrder)
		{
			reason = "科技树模式中的航空单位必须通过己方机场订单进入战场。";
			return false;
		}
		if (allowTechnologyAircraftOrder)
		{
			Unit? airport = airportUnitId.HasValue ? GetUnit(airportUnitId.Value) : null;
			if (definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)
				|| airport is null || !IsValidAircraftProductionAirport(airport, faction, out reason)
				|| Math.Abs(xKm - airport.X) > 1e-9 || Math.Abs(yKm - airport.Y) > 1e-9)
			{
				if (string.IsNullOrEmpty(reason))
					reason = "航空生产订单必须绑定当前有效的己方机场和航空单位型号。";
				return false;
			}
			if (GetAirportAircraftOccupancy(airport.Id) >= _budgetMatchState.Rules.TechnologyTree!.AirportParkingCapacity)
			{
				reason = "机场停机容量已满；容量包含待生产订单、停放飞机及起降中的飞机。";
				return false;
			}
		}
		if (!_budgetMatchState.Rules.AllowedUnitDefinitionIds.Contains(definition.Id, StringComparer.OrdinalIgnoreCase))
		{
			reason = "该关卡的允许购买目录不包含此单位。";
			return false;
		}
		if (!Enum.IsDefined(typeof(Faction), faction)
			|| !_budgetMatchState.Rules.DeploymentZones.Any(zone => zone.Faction == faction
				&& xKm >= zone.MinimumXKm && xKm <= zone.MaximumXKm
				&& yKm >= zone.MinimumYKm && yKm <= zone.MaximumYKm))
		{
			reason = "该阵营在此坐标没有合法部署区。";
			return false;
		}
		if (!double.IsFinite(xKm) || !double.IsFinite(yKm) || xKm < 0.0 || yKm < 0.0
			|| xKm > MapWidthKm || yKm > MapHeightKm)
		{
			reason = "预算部署坐标必须位于当前地图边界内。";
			return false;
		}

		LoadoutEntry[] loadout;
		try
		{
			loadout = (initialLoadout ?? definition.DefaultLoadout ?? Array.Empty<LoadoutEntry>()).ToArray();
		}
		catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
		{
			reason = "无法读取请求的初始挂载：" + exception.Message;
			return false;
		}
		if (!IsTechnologyLoadoutUnlocked(faction, definition.Id, loadout, out reason))
			return false;
		Unit probe = new() { Id = -1, Definition = definition, Faction = faction };
		_budgetPurchaseCommitInProgress = true;
		bool canDeploy;
		try
		{
			canDeploy = CanDeploy(definition, faction, allowScenarioReinforcement, out reason,
				allowTechnologyBattlePurchase);
		}
		finally
		{
			_budgetPurchaseCommitInProgress = false;
		}
		if (!canDeploy)
			return false;
		if (!TrySetLoadout(probe, loadout, out reason))
			return false;
		if (!IsWithinLegalTerrain(definition, xKm, yKm, out reason))
			return false;
		if (!Catalog.UnitCosts.TryBuildUnitLines(definition, loadout,
			out IReadOnlyList<BudgetCostLine> lines, out long totalUsd, out reason))
			return false;

		LoadoutEntry[] normalizedLoadout = loadout
			.Where(entry => entry.Count > 0)
			.GroupBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase)
			.Select(group => new LoadoutEntry(group.Key, group.Aggregate(0, (count, entry) => checked(count + entry.Count))))
			.OrderBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase)
			.ToArray();
		string requestFingerprint = allowTechnologyAircraftOrder
			? ComputeAirportAircraftOrderFingerprint(_budgetMatchState.Rules, definition.Id, faction,
				airportUnitId!.Value, normalizedLoadout, Catalog.UnitCosts.PolicyVersion,
				Catalog.UnitCosts.Fingerprint)
			: ComputePurchaseRequestFingerprint(definition.Id, faction, xKm, yKm, normalizedLoadout);
		quote = new BudgetPurchaseQuote(
			_budgetWorldSessionId,
			requestFingerprint,
			definition.Id,
			faction,
			xKm,
			yKm,
			Array.AsReadOnly(normalizedLoadout),
			lines,
			totalUsd,
			Catalog.UnitCosts.PolicyVersion,
			Catalog.UnitCosts.Fingerprint,
			airportUnitId: allowTechnologyAircraftOrder ? airportUnitId : null);
		reason = string.Empty;
		return true;
	}

	/// <summary>Prices an aircraft at a friendly airport and reserves one real parking slot.</summary>
	public bool TryGetBudgetAircraftOrderQuote(string definitionId, Faction faction, int airportUnitId,
		IEnumerable<LoadoutEntry>? initialLoadout, out BudgetPurchaseQuote? quote, out string reason)
		=> TryGetBudgetAircraftOrderQuoteCore(definitionId, faction, airportUnitId,
			initialLoadout, allowTechnologyAiPurchase: false, out quote, out reason);

	internal bool TryGetBudgetTechnologyAiAircraftOrderQuote(string definitionId, Faction faction,
		int airportUnitId, IEnumerable<LoadoutEntry>? initialLoadout,
		out BudgetPurchaseQuote? quote, out string reason)
		=> TryGetBudgetAircraftOrderQuoteCore(definitionId, faction, airportUnitId,
			initialLoadout, allowTechnologyAiPurchase: true, out quote, out reason);

	private bool TryGetBudgetAircraftOrderQuoteCore(string definitionId, Faction faction, int airportUnitId,
		IEnumerable<LoadoutEntry>? initialLoadout, bool allowTechnologyAiPurchase,
		out BudgetPurchaseQuote? quote, out string reason)
	{
		quote = null;
		reason = string.Empty;
		if (!HasTechnologyTreeMatch || _budgetMatchState is null || !BattleStarted || !string.IsNullOrEmpty(Outcome))
		{
			reason = "机场生产订单仅在进行中的科技树战斗内开放。";
			return false;
		}
		bool aiOrder = allowTechnologyAiPurchase && IsBudgetTechnologyAiFaction(faction);
		if (allowTechnologyAiPurchase && !aiOrder)
		{
			reason = "机场航空AI订单只能由启用标准策略的非玩家阵营提交。";
			return false;
		}
		if (faction != _budgetMatchState.Rules.PlayerFaction && !aiOrder)
		{
			reason = "机场航空订单入口只接受本局所选玩家阵营。";
			return false;
		}
		Unit? airport = GetUnit(airportUnitId);
		if (airport is null || !IsValidAircraftProductionAirport(airport, faction, out reason))
			return false;
		return TryGetBudgetPurchaseQuoteCore(definitionId, faction, airport.X, airport.Y,
			initialLoadout, allowScenarioReinforcement: false, out quote, out reason,
			airportUnitId, allowTechnologyAircraftOrder: true,
			allowTechnologyAiPurchase: aiOrder);
	}

	/// <summary>Validates and prices an unlocked aircraft loadout without reserving an airport slot.</summary>
	public bool TryGetBudgetAircraftOrderLoadoutCostPreview(string definitionId, Faction faction,
		IEnumerable<LoadoutEntry>? initialLoadout, out IReadOnlyList<BudgetCostLine> lines,
		out long totalUsd, out string reason)
	{
		lines = Array.Empty<BudgetCostLine>();
		totalUsd = 0;
		if (!HasTechnologyTreeMatch || _budgetMatchState is null || !BattleStarted
			|| !string.IsNullOrEmpty(Outcome))
		{
			reason = "航空挂载报价只在进行中的科技树战斗内开放。";
			return false;
		}
		if (faction != _budgetMatchState.Rules.PlayerFaction)
		{
			reason = "航空挂载报价只接受本局所选玩家阵营。";
			return false;
		}
		if (string.IsNullOrWhiteSpace(definitionId) || !Catalog.TryGetUnit(definitionId, out UnitDefinition definition)
			|| definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)
			|| !_budgetMatchState.Rules.AllowedUnitDefinitionIds.Contains(definition.Id, StringComparer.OrdinalIgnoreCase))
		{
			reason = "机型不属于当前关卡允许的固定翼/直升机航空目录。";
			return false;
		}

		LoadoutEntry[] loadout;
		try
		{
			loadout = (initialLoadout ?? definition.DefaultLoadout ?? Array.Empty<LoadoutEntry>()).ToArray();
		}
		catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
		{
			reason = "无法读取请求的初始挂载：" + exception.Message;
			return false;
		}
		if (!IsTechnologyLoadoutUnlocked(faction, definition.Id, loadout, out reason))
			return false;
		Unit probe = new() { Id = -1, Definition = definition, Faction = faction };
		if (!TrySetLoadout(probe, loadout, out reason))
			return false;
		return Catalog.UnitCosts.TryBuildUnitLines(definition, loadout, out lines, out totalUsd, out reason);
	}

	/// <summary>Accepts and debits a production order without creating an airborne/coordinate-spawned unit.</summary>
	public bool TryCommitBudgetAircraftOrder(string requestId, BudgetPurchaseQuote quote,
		out bool alreadyCommitted, out string reason)
		=> TryCommitBudgetAircraftOrderCore(requestId, quote, allowTechnologyAiPurchase: false,
			out alreadyCommitted, out reason);

	internal bool TryCommitBudgetTechnologyAiAircraftOrder(string requestId, BudgetPurchaseQuote quote,
		out bool alreadyCommitted, out string reason)
		=> TryCommitBudgetAircraftOrderCore(requestId, quote, allowTechnologyAiPurchase: true,
			out alreadyCommitted, out reason);

	private bool TryCommitBudgetAircraftOrderCore(string requestId, BudgetPurchaseQuote quote,
		bool allowTechnologyAiPurchase, out bool alreadyCommitted, out string reason)
	{
		alreadyCommitted = false;
		reason = string.Empty;
		if (!HasTechnologyTreeMatch || _budgetMatchState is null || !BattleStarted || !string.IsNullOrEmpty(Outcome))
		{
			reason = "机场生产订单仅在进行中的科技树战斗内开放。";
			return false;
		}
		if (!IsValidRequestId(requestId) || quote is null || !quote.IsAirportAircraftOrder
			|| quote.IsAirDefenseBattery)
		{
			reason = "机场航空订单请求身份或报价无效。";
			return false;
		}
		bool aiOrder = allowTechnologyAiPurchase && IsBudgetTechnologyAiFaction(quote.Faction);
		if (allowTechnologyAiPurchase && !aiOrder)
		{
			reason = "机场航空AI订单只能由启用标准策略的非玩家阵营提交。";
			return false;
		}
		if (quote.Faction != _budgetMatchState.Rules.PlayerFaction && !aiOrder)
		{
			reason = "机场航空订单入口只接受本局所选玩家阵营。";
			return false;
		}
		BudgetLedgerEntry? priorRequest = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			string.Equals(entry.RequestId, requestId, StringComparison.Ordinal));
		if (priorRequest is not null)
		{
			if (priorRequest.Kind != BudgetLedgerEntryKind.AircraftOrder
				|| !string.Equals(priorRequest.RequestFingerprint, quote.RequestFingerprint, StringComparison.Ordinal))
			{
				reason = "同一预算请求编号已绑定到其他交易或不同的航空订单。";
				return false;
			}
			if (_budgetMatchState.Ledger.Any(entry => entry.Kind == BudgetLedgerEntryKind.AircraftOrderRefund
				&& string.Equals(entry.RelatedRequestId, requestId, StringComparison.Ordinal)))
			{
				reason = "该航空订单已经退款，不能通过重放重新排产。";
				return false;
			}
			alreadyCommitted = true;
			reason = string.Empty;
			return true;
		}
		if (quote.WorldSessionId != _budgetWorldSessionId
			|| quote.PricePolicyVersion != Catalog.UnitCosts.PolicyVersion
			|| !string.Equals(quote.PriceCatalogFingerprint, Catalog.UnitCosts.Fingerprint, StringComparison.Ordinal))
		{
			reason = "报价已过期、不属于当前世界或不属于本局玩家阵营，请重新报价。";
			return false;
		}
		if (!quote.AirportUnitId.HasValue || GetUnit(quote.AirportUnitId.Value) is not Unit airport
			|| !IsValidAircraftProductionAirport(airport, quote.Faction, out reason))
			return false;
		if (Math.Abs(quote.XKm - airport.X) > 1e-9 || Math.Abs(quote.YKm - airport.Y) > 1e-9)
		{
			reason = "报价中的机场位置已变化，请重新报价。";
			return false;
		}
		if (!TryGetBudgetPurchaseQuoteCore(quote.DefinitionId, quote.Faction, airport.X, airport.Y,
			quote.InitialLoadout, allowScenarioReinforcement: false,
			out BudgetPurchaseQuote? currentQuote, out reason, quote.AirportUnitId,
			allowTechnologyAircraftOrder: true,
			allowTechnologyAiPurchase: aiOrder) || currentQuote is null)
			return false;
		if (!string.Equals(currentQuote.RequestFingerprint, quote.RequestFingerprint, StringComparison.Ordinal)
			|| currentQuote.TotalUsd != quote.TotalUsd
			|| !CostLinesEqual(currentQuote.Lines, quote.Lines))
		{
			reason = "机场、机型、挂载、容量或价格已变化，请重新获取航空订单报价。";
			return false;
		}
		if (!TryGetBudgetBalance(quote.Faction, out long balance, out reason))
			return false;
		if (balance < currentQuote.TotalUsd)
		{
			reason = $"预算不足：需要 {FormatBudgetUsd(currentQuote.TotalUsd)}，可用 {FormatBudgetUsd(balance)}。";
			return false;
		}
		double readyAt = ElapsedSimulationSeconds + _budgetMatchState.Rules.TechnologyTree!.AircraftProductionSeconds;
		if (!double.IsFinite(readyAt))
		{
			reason = "航空生产完成时刻超出仿真时间有效范围。";
			return false;
		}
		BudgetLedgerEntry order = CreateBudgetLedgerEntry(requestId, BudgetLedgerEntryKind.AircraftOrder,
			currentQuote.Faction, currentQuote.TotalUsd, assetValueUsd: 0, currentQuote.Lines,
			Array.Empty<BudgetPurchasedUnitSnapshot>(), currentQuote.RequestFingerprint);
		order.AircraftOrderAirportUnitId = airport.Id;
		order.AircraftOrderDefinitionId = currentQuote.DefinitionId;
		order.AircraftOrderLoadout = currentQuote.InitialLoadout
			.Select(entry => new LoadoutEntry(entry.WeaponId, entry.Count)).ToList();
		order.AircraftOrderReadyAtSimulationSeconds = readyAt;
		_budgetMatchState.Ledger.Add(order);
		_budgetMatchState.PendingAircraftOrders.Add(order.RequestId, order);
		Log($"机场生产订单已受理：{airport.Label} 生产 {Catalog.GetUnit(order.AircraftOrderDefinitionId).Name}；预计 {readyAt:0.##} 秒仿真时间后停放，扣款 {FormatBudgetUsd(order.AmountUsd)}。" );
		reason = string.Empty;
		return true;
	}

	/// <summary>Cancels an unfulfilled order with one full, idempotent refund.</summary>
	public bool TryCancelBudgetAircraftOrder(string orderRequestId, out bool alreadyCancelled, out string reason)
	{
		alreadyCancelled = false;
		reason = string.Empty;
		if (!HasTechnologyTreeMatch || _budgetMatchState is null || !IsValidRequestId(orderRequestId))
		{
			reason = "科技树战局或机场生产订单编号无效。";
			return false;
		}
		if (!_budgetMatchState.PendingAircraftOrders.TryGetValue(orderRequestId, out BudgetLedgerEntry? order))
		{
			alreadyCancelled = _budgetMatchState.Ledger.Any(entry => entry.Kind == BudgetLedgerEntryKind.AircraftOrderRefund
				&& string.Equals(entry.RelatedRequestId, orderRequestId, StringComparison.Ordinal));
			reason = alreadyCancelled ? string.Empty : "订单不存在、已完成生产或已不再处于可取消状态。";
			return alreadyCancelled;
		}
		AppendAircraftOrderRefund(order);
		alreadyCancelled = false;
		Log($"机场生产订单已取消并全额退款：{order.RequestId}，返还 {FormatBudgetUsd(order.AmountUsd)}。" );
		reason = string.Empty;
		return true;
	}

	public IReadOnlyList<BudgetAircraftOrderSnapshot> GetBudgetAircraftOrderSnapshots()
	{
		if (_budgetMatchState is null)
			return Array.Empty<BudgetAircraftOrderSnapshot>();
		Dictionary<string, BudgetLedgerEntry> resolutions = _budgetMatchState.Ledger
			.Where(entry => entry.Kind is BudgetLedgerEntryKind.AircraftOrderFulfillment
				or BudgetLedgerEntryKind.AircraftOrderRefund)
			.ToDictionary(entry => entry.RelatedRequestId, StringComparer.Ordinal);
		return Array.AsReadOnly(_budgetMatchState.Ledger
			.Where(entry => entry.Kind == BudgetLedgerEntryKind.AircraftOrder)
			.OrderBy(entry => entry.SimulationSeconds).ThenBy(entry => entry.RequestId, StringComparer.Ordinal)
			.Select(order =>
			{
				resolutions.TryGetValue(order.RequestId, out BudgetLedgerEntry? resolution);
				bool fulfilled = resolution?.Kind == BudgetLedgerEntryKind.AircraftOrderFulfillment;
				return new BudgetAircraftOrderSnapshot(order.RequestId, order.AircraftOrderAirportUnitId!.Value,
					order.AircraftOrderDefinitionId, order.Faction,
					Array.AsReadOnly(order.AircraftOrderLoadout.ToArray()), order.AmountUsd,
					order.SimulationSeconds, order.AircraftOrderReadyAtSimulationSeconds,
					fulfilled ? BudgetAircraftOrderStatus.Fulfilled
						: resolution is not null ? BudgetAircraftOrderStatus.Refunded : BudgetAircraftOrderStatus.Pending,
					fulfilled ? resolution?.Units.SingleOrDefault()?.UnitId : null);
			}).ToArray());
	}

	/// <summary>Returns Core-validated airports and their reserved/physically occupied production slots.</summary>
	public IReadOnlyList<BudgetAircraftProductionAirportSnapshot> GetBudgetAircraftProductionAirportSnapshots(Faction faction)
	{
		if (!HasTechnologyTreeMatch || _budgetMatchState is null
			|| !_budgetMatchState.TechnologyFactions.ContainsKey(faction))
			return Array.Empty<BudgetAircraftProductionAirportSnapshot>();

		BudgetTechnologyTreeRules technology = _budgetMatchState.Rules.TechnologyTree!;
		return Array.AsReadOnly(Units
			.Where(unit => unit.Definition.Kind == UnitKind.Airport && unit.Faction == faction)
			.OrderBy(unit => unit.Id)
			.Select(airport =>
			{
				bool available = IsValidAircraftProductionAirport(airport, faction, out string unavailableReason);
				return new BudgetAircraftProductionAirportSnapshot(airport.Id, airport.Label,
					available, unavailableReason, GetAirportAircraftOccupancy(airport.Id),
					technology.AirportParkingCapacity, technology.AircraftProductionSeconds);
			})
			.ToArray());
	}

	internal void UpdateBudgetAircraftProductionOrders()
	{
		if (_budgetMatchState is null || !HasTechnologyTreeMatch || !BattleStarted || IsPaused
			|| !string.IsNullOrEmpty(Outcome) || _budgetMatchState.PendingAircraftOrders.Count == 0)
			return;

		int parkingCapacity = _budgetMatchState.Rules.TechnologyTree!.AirportParkingCapacity;
		foreach (BudgetLedgerEntry order in _budgetMatchState.PendingAircraftOrders.Values.ToArray())
		{
			Unit? airport = order.AircraftOrderAirportUnitId.HasValue
				? GetUnit(order.AircraftOrderAirportUnitId.Value) : null;
			string airportReason = airport is null ? "关联机场实体已不存在。" : string.Empty;
			if (airport is null || !IsValidAircraftProductionAirport(airport, order.Faction, out airportReason))
			{
				AppendAircraftOrderRefund(order);
				Log($"机场生产订单因机场不可用而取消并全额退款：{order.RequestId}；{airportReason}" );
				continue;
			}
			if (ElapsedSimulationSeconds + 1e-9 < order.AircraftOrderReadyAtSimulationSeconds
				|| GetAirportAircraftOccupancy(airport.Id) > parkingCapacity)
				continue;
			if (!Catalog.TryGetUnit(order.AircraftOrderDefinitionId, out UnitDefinition definition)
				|| definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
				throw new InvalidOperationException($"已验证的航空生产订单 {order.RequestId} 引用了无效型号。" );

			Unit aircraft = CreateUnitInstance(definition, order.Faction, airport.X, airport.Y, airport.Id);
			InitializePowerSourceInventory(aircraft);
			if (!TrySetLoadout(aircraft, order.AircraftOrderLoadout, out string loadoutReason))
			{
				Log($"机场生产订单 {order.RequestId} 暂未完成：挂载状态无法验证；{loadoutReason}" );
				continue;
			}
			bool dispatchAiAircraft = IsBudgetTechnologyAiFaction(order.Faction);
			AircraftGroundState initialGroundState = dispatchAiAircraft
				? AircraftGroundState.TakeoffRoll
				: AircraftGroundState.Parked;
			if (!TryInitializeAirportGroundState(aircraft, airport, initialGroundState, out string parkingReason))
			{
				Log($"机场生产订单 {order.RequestId} 暂未完成：跑道状态无法验证；{parkingReason}" );
				continue;
			}
			aircraft.AircraftProductionOrderRequestId = order.RequestId;
			Units.Add(aircraft);
			BudgetLedgerEntry fulfillment = CreateAircraftOrderResolutionEntry(order,
				BudgetLedgerEntryKind.AircraftOrderFulfillment, aircraft);
			_budgetMatchState.Ledger.Add(fulfillment);
			if (!IndexBudgetAssetEntry(_budgetMatchState, fulfillment))
				throw new InvalidOperationException("航空订单履约资产无法建立唯一冻结价值索引。" );
			_budgetMatchState.PendingAircraftOrders.Remove(order.RequestId);
			_budgetMatchState.AccountedUnitIds.Add(aircraft.Id);
			RefreshSensorTracks(Units.Count <= 24);
			Log(dispatchAiAircraft
				? $"AI机场出动：{airport.Label} 完成生产并启动 {aircraft.Label} 的固定步起飞流程。"
				: $"机场生产完成：{airport.Label} 已将 {aircraft.Label} 停放至机场停机位，可按现有起飞流程出动。" );
		}
	}

	private bool IsValidAircraftProductionAirport(Unit airport, Faction faction, out string reason)
	{
		if (!airport.IsAlive || airport.Definition.Kind != UnitKind.Airport || airport.Faction != faction)
		{
			reason = "航空生产要求仍存活且属于下单阵营的机场。";
			return false;
		}
		TerrainSample terrain = GetTerrainAt(airport.X, airport.Y);
		if (!terrain.IsKnown || !IsNavigableLand(airport.X, airport.Y))
		{
			reason = "航空生产机场必须具有已知且可用的陆上跑道地形。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private int GetAirportAircraftOccupancy(int airportUnitId)
	{
		if (_budgetMatchState is null)
			return 0;
		int pending = _budgetMatchState.PendingAircraftOrders.Values.Count(order =>
			order.AircraftOrderAirportUnitId == airportUnitId);
		int physicallyPresent = Units.Count(unit => unit.IsAlive && unit.IsAirUnit
			&& unit.AircraftPhysics.GroundAirportId == airportUnitId
			&& (unit.AircraftPhysics.GroundState is AircraftGroundState.Parked
				or AircraftGroundState.LandingRoll or AircraftGroundState.TakeoffRoll));
		return checked(pending + physicallyPresent);
	}

	private void AppendAircraftOrderRefund(BudgetLedgerEntry order)
	{
		if (_budgetMatchState is null || !_budgetMatchState.PendingAircraftOrders.ContainsKey(order.RequestId))
			return;
		_budgetMatchState.Ledger.Add(CreateAircraftOrderResolutionEntry(order,
			BudgetLedgerEntryKind.AircraftOrderRefund, aircraft: null));
		_budgetMatchState.PendingAircraftOrders.Remove(order.RequestId);
	}

	private BudgetLedgerEntry CreateAircraftOrderResolutionEntry(BudgetLedgerEntry order,
		BudgetLedgerEntryKind kind, Unit? aircraft)
	{
		bool refund = kind == BudgetLedgerEntryKind.AircraftOrderRefund;
		if (!refund && kind != BudgetLedgerEntryKind.AircraftOrderFulfillment)
			throw new ArgumentOutOfRangeException(nameof(kind));
		return new BudgetLedgerEntry
		{
			RequestId = CreateAircraftOrderResolutionRequestId(order.RequestId, kind),
			RelatedRequestId = order.RequestId,
			Kind = kind,
			Faction = order.Faction,
			AmountUsd = refund ? order.AmountUsd : 0,
			AssetValueUsd = 0,
			PricePolicyVersion = order.PricePolicyVersion,
			PriceCatalogFingerprint = order.PriceCatalogFingerprint,
			RequestFingerprint = (refund ? "aircraft-order-refund|" : "aircraft-order-fulfilled|")
				+ order.RequestFingerprint,
			SimulationSeconds = ElapsedSimulationSeconds,
			Lines = new List<BudgetCostLine>(),
			Units = aircraft is null ? new List<BudgetPurchasedUnitSnapshot>()
				: new List<BudgetPurchasedUnitSnapshot> { CreatePurchasedUnitSnapshot(aircraft, order.AmountUsd) },
			AircraftOrderAirportUnitId = order.AircraftOrderAirportUnitId,
			AircraftOrderDefinitionId = order.AircraftOrderDefinitionId,
			AircraftOrderLoadout = order.AircraftOrderLoadout
				.Select(loadout => new LoadoutEntry(loadout.WeaponId, loadout.Count)).ToList(),
			AircraftOrderReadyAtSimulationSeconds = order.AircraftOrderReadyAtSimulationSeconds
		};
	}

	public bool TryGetBudgetBatteryPurchaseQuote(
		string batteryTemplateId,
		Faction faction,
		double centerXKm,
		double centerYKm,
		out BudgetPurchaseQuote? quote,
		out string reason)
		=> TryGetBudgetBatteryPurchaseQuoteCore(batteryTemplateId, faction, centerXKm, centerYKm,
			allowTechnologyScenarioSetupPurchase: false, out quote, out reason);

	internal bool TryGetBudgetScenarioSetupBatteryPurchaseQuote(string batteryTemplateId,
		Faction faction, double centerXKm, double centerYKm,
		out BudgetPurchaseQuote? quote, out string reason)
		=> TryGetBudgetBatteryPurchaseQuoteCore(batteryTemplateId, faction, centerXKm, centerYKm,
			allowTechnologyScenarioSetupPurchase: true, out quote, out reason);

	private bool TryGetBudgetBatteryPurchaseQuoteCore(
		string batteryTemplateId,
		Faction faction,
		double centerXKm,
		double centerYKm,
		bool allowTechnologyScenarioSetupPurchase,
		out BudgetPurchaseQuote? quote,
		out string reason)
	{
		quote = null;
		if (!HasBudgetMatch || _budgetMatchState == null)
		{
			reason = "当前战局没有启用预算购买。";
			return false;
		}
		bool technologyBattleReinforcement = HasTechnologyTreeMatch && BattleStarted;
		if (!string.IsNullOrEmpty(Outcome))
		{
			reason = "战局已结束，不能提交新采购。";
			return false;
		}
		if (allowTechnologyScenarioSetupPurchase && HasTechnologyTreeMatch && BattleStarted)
		{
			reason = "科技树初始资产采购授权只允许在未开战的场景构建阶段使用。";
			return false;
		}
		if (BattleStarted && !technologyBattleReinforcement)
		{
			reason = "交战开始后本关未开放战中增援购买。";
			return false;
		}
		if (HasTechnologyTreeMatch && faction != _budgetMatchState.Rules.PlayerFaction
			&& !allowTechnologyScenarioSetupPurchase)
		{
			reason = "科技树公开购买入口只接受本局所选玩家阵营。";
			return false;
		}
		if (string.IsNullOrWhiteSpace(batteryTemplateId))
		{
			reason = "防空编组模板编号无效。";
			return false;
		}
		AirDefenseBatteryTemplate? template = Catalog.AirDefenseBatteryTemplates.FirstOrDefault(candidate =>
			string.Equals(candidate.Id, batteryTemplateId, StringComparison.OrdinalIgnoreCase));
		if (template == null)
		{
			reason = "防空编组模板不存在于当前资料目录。";
			return false;
		}
		if (!IsValidBudgetDeploymentPoint(faction, centerXKm, centerYKm, out reason))
			return false;

		List<AirDefenseBatteryDeploymentItem> deploymentPlan;
		_budgetPurchaseCommitInProgress = true;
		try
		{
			if (!TryBuildAirDefenseBatteryDeploymentPlan(template, faction, centerXKm, centerYKm,
				technologyBattleReinforcement, out deploymentPlan, out reason))
				return false;
		}
		finally
		{
			_budgetPurchaseCommitInProgress = false;
		}
		if (!Catalog.UnitCosts.TryBuildBatteryLines(template, Catalog,
			out IReadOnlyList<BudgetCostLine> lines, out long totalUsd, out reason))
			return false;

		string requestFingerprint = ComputeBatteryPurchaseRequestFingerprint(template.Id, faction, centerXKm, centerYKm);
		quote = new BudgetPurchaseQuote(
			_budgetWorldSessionId,
			requestFingerprint,
			string.Empty,
			faction,
			centerXKm,
			centerYKm,
			Array.Empty<LoadoutEntry>(),
			lines,
			totalUsd,
			Catalog.UnitCosts.PolicyVersion,
			Catalog.UnitCosts.Fingerprint,
			template.Id,
			deploymentPlan.Count);
		reason = string.Empty;
		return true;
	}

	public bool TryCommitBudgetPurchase(
		string requestId,
		BudgetPurchaseQuote quote,
		out Unit? purchasedUnit,
		out bool alreadyCommitted,
		out string reason) => TryCommitBudgetPurchaseCore(requestId, quote, reinforcementAirport: null,
			commandRoot: null, out purchasedUnit, out alreadyCommitted, out reason);

	public bool TryCommitBudgetPurchase(
		string requestId,
		BudgetPurchaseQuote quote,
		Unit? commandRoot,
		out Unit? purchasedUnit,
		out bool alreadyCommitted,
		out string reason) => TryCommitBudgetPurchaseCore(requestId, quote, reinforcementAirport: null,
			commandRoot, out purchasedUnit, out alreadyCommitted, out reason);

	internal bool TryCommitBudgetScenarioSetupPurchase(string requestId, BudgetPurchaseQuote quote,
		Unit? commandRoot, out Unit? purchasedUnit, out bool alreadyCommitted, out string reason)
		=> TryCommitBudgetPurchaseCore(requestId, quote, reinforcementAirport: null,
			commandRoot, out purchasedUnit, out alreadyCommitted, out reason,
			allowTechnologyScenarioSetupPurchase: true);

	private bool TryCommitBudgetPurchaseCore(
		string requestId,
		BudgetPurchaseQuote quote,
		Unit? reinforcementAirport,
		Unit? commandRoot,
		out Unit? purchasedUnit,
		out bool alreadyCommitted,
		out string reason,
		bool allowTechnologyAiPurchase = false,
		bool allowTechnologyScenarioSetupPurchase = false)
	{
		purchasedUnit = null;
		alreadyCommitted = false;
		if (!HasBudgetMatch || _budgetMatchState == null)
		{
			reason = "当前战局没有启用预算购买。";
			return false;
		}
		if (!IsValidRequestId(requestId) || quote == null || quote.IsAirDefenseBattery
			|| quote.IsAirportAircraftOrder)
		{
			reason = "购买请求身份或单单位报价无效。";
			return false;
		}
		if (allowTechnologyAiPurchase && !IsBudgetTechnologyAiFaction(quote.Faction))
		{
			reason = "对手AI采购只能由启用标准AI策略的非玩家阵营在科技树战斗中提交。";
			return false;
		}
		if (allowTechnologyScenarioSetupPurchase && HasTechnologyTreeMatch && BattleStarted)
		{
			reason = "科技树初始资产采购授权只允许在未开战的场景构建阶段使用。";
			return false;
		}
		bool allowTechnologyScenarioSetup = allowTechnologyScenarioSetupPurchase
			&& HasTechnologyTreeMatch && !BattleStarted;
		if (HasTechnologyTreeMatch && quote.Faction != _budgetMatchState.Rules.PlayerFaction
			&& !allowTechnologyAiPurchase && reinforcementAirport is null && !allowTechnologyScenarioSetup)
		{
			reason = "科技树公开购买入口只接受本局所选玩家阵营。";
			return false;
		}

		BudgetLedgerEntry? existing = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			entry.Kind == BudgetLedgerEntryKind.Purchase
			&& string.Equals(entry.RequestId, requestId, StringComparison.Ordinal));
		if (existing != null)
		{
			if (!string.Equals(existing.RequestFingerprint, quote.RequestFingerprint, StringComparison.Ordinal))
			{
				reason = "同一购买请求编号已绑定到不同的内容，拒绝重放。";
				return false;
			}
			if (_budgetMatchState.Ledger.Any(entry => entry.Kind == BudgetLedgerEntryKind.Refund
				&& string.Equals(entry.RelatedRequestId, requestId, StringComparison.Ordinal)))
			{
				reason = "该购买请求已经撤销退款，不能重放生成单位。";
				return false;
			}
			purchasedUnit = existing.Units.Select(snapshot => GetUnit(snapshot.UnitId))
				.FirstOrDefault(unit => unit != null);
			if (purchasedUnit == null)
			{
				reason = "该购买已提交，但原单位已失效；请求保持幂等，不会重复生成。";
				return false;
			}
			if (purchasedUnit.CommandRootUnitId != commandRoot?.Id)
			{
				purchasedUnit = null;
				reason = "同一购买请求编号已绑定不同的指挥根选择，拒绝按另一个关联重放。";
				return false;
			}
			alreadyCommitted = true;
			reason = string.Empty;
			return true;
		}

		bool allowScenarioReinforcement = reinforcementAirport is not null;
		bool allowTechnologyBattlePurchase = HasTechnologyTreeMatch && BattleStarted && !allowScenarioReinforcement;
		if ((BattleStarted && !allowScenarioReinforcement && !allowTechnologyBattlePurchase)
			|| quote.WorldSessionId != _budgetWorldSessionId
			|| quote.PricePolicyVersion != Catalog.UnitCosts.PolicyVersion
			|| !string.Equals(quote.PriceCatalogFingerprint, Catalog.UnitCosts.Fingerprint, StringComparison.Ordinal))
		{
			reason = "报价已過期或不属于当前预算战局，请重新报价。";
			return false;
		}
		if (!TryGetBudgetPurchaseQuoteCore(quote.DefinitionId, quote.Faction, quote.XKm, quote.YKm,
			quote.InitialLoadout, allowScenarioReinforcement, out BudgetPurchaseQuote? currentQuote, out reason,
			allowTechnologyAiPurchase: allowTechnologyAiPurchase,
			allowTechnologyScenarioSetupPurchase: allowTechnologyScenarioSetupPurchase)
			|| currentQuote == null)
			return false;
		if (!string.Equals(currentQuote.RequestFingerprint, quote.RequestFingerprint, StringComparison.Ordinal)
			|| currentQuote.TotalUsd != quote.TotalUsd
			|| !string.Equals(currentQuote.PriceCatalogFingerprint, quote.PriceCatalogFingerprint, StringComparison.Ordinal))
		{
			reason = "报价对应的单位、挂载、价格或内容版本已变化，请重新报价。";
			return false;
		}
		if (!TryGetBudgetBalance(quote.Faction, out long balance, out reason))
			return false;
		if (balance < currentQuote.TotalUsd)
		{
			reason = $"预算不足：需要 {FormatBudgetUsd(currentQuote.TotalUsd)}，可用 {FormatBudgetUsd(balance)}。";
			return false;
		}

		_budgetPurchaseCommitInProgress = true;
		Unit? unit;
		try
		{
			unit = DeployCore(Catalog.GetUnit(currentQuote.DefinitionId), currentQuote.Faction,
				currentQuote.XKm, currentQuote.YKm, currentQuote.InitialLoadout, allowScenarioReinforcement,
				reinforcementAirport, commandRoot, out reason,
				allowTechnologyBattlePurchase: allowTechnologyBattlePurchase);
		}
		finally
		{
			_budgetPurchaseCommitInProgress = false;
		}
		if (unit == null)
			return false;

		BudgetLedgerEntry entry = CreateBudgetLedgerEntry(
			requestId,
			BudgetLedgerEntryKind.Purchase,
			currentQuote.Faction,
			currentQuote.TotalUsd,
			currentQuote.TotalUsd,
			currentQuote.Lines,
			[CreatePurchasedUnitSnapshot(unit, currentQuote.TotalUsd)],
			currentQuote.RequestFingerprint);
		_budgetMatchState.Ledger.Add(entry);
		if (!IndexBudgetAssetEntry(_budgetMatchState, entry))
			throw new InvalidOperationException("预算采购资产无法建立唯一冻结价值索引。" );
		_budgetMatchState.AccountedUnitIds.Add(unit.Id);
		purchasedUnit = unit;
		reason = string.Empty;
		return true;
	}

	public bool TryCommitBudgetBatteryPurchase(
		string requestId,
		BudgetPurchaseQuote quote,
		out IReadOnlyList<Unit> purchasedUnits,
		out bool alreadyCommitted,
		out string reason)
		=> TryCommitBudgetBatteryPurchaseCore(requestId, quote,
			allowTechnologyScenarioSetupPurchase: false, out purchasedUnits, out alreadyCommitted, out reason);

	internal bool TryCommitBudgetScenarioSetupBatteryPurchase(string requestId, BudgetPurchaseQuote quote,
		out IReadOnlyList<Unit> purchasedUnits, out bool alreadyCommitted, out string reason)
		=> TryCommitBudgetBatteryPurchaseCore(requestId, quote,
			allowTechnologyScenarioSetupPurchase: true, out purchasedUnits, out alreadyCommitted, out reason);

	private bool TryCommitBudgetBatteryPurchaseCore(
		string requestId,
		BudgetPurchaseQuote quote,
		bool allowTechnologyScenarioSetupPurchase,
		out IReadOnlyList<Unit> purchasedUnits,
		out bool alreadyCommitted,
		out string reason)
	{
		purchasedUnits = Array.Empty<Unit>();
		alreadyCommitted = false;
		if (!HasBudgetMatch || _budgetMatchState == null)
		{
			reason = "当前战局没有启用预算购买。";
			return false;
		}
		if (!IsValidRequestId(requestId) || quote == null || !quote.IsAirDefenseBattery
			|| quote.BatteryUnitCount <= 0)
		{
			reason = "购买请求身份或防空编组报价无效。";
			return false;
		}
		if (allowTechnologyScenarioSetupPurchase && HasTechnologyTreeMatch && BattleStarted)
		{
			reason = "科技树初始资产采购授权只允许在未开战的场景构建阶段使用。";
			return false;
		}
		if (HasTechnologyTreeMatch && quote.Faction != _budgetMatchState.Rules.PlayerFaction
			&& !allowTechnologyScenarioSetupPurchase)
		{
			reason = "科技树公开购买入口只接受本局所选玩家阵营。";
			return false;
		}

		BudgetLedgerEntry? existing = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			entry.Kind == BudgetLedgerEntryKind.Purchase
			&& string.Equals(entry.RequestId, requestId, StringComparison.Ordinal));
		if (existing != null)
		{
			if (!string.Equals(existing.RequestFingerprint, quote.RequestFingerprint, StringComparison.Ordinal))
			{
				reason = "同一购买请求编号已绑定到不同的内容，拒绝重放。";
				return false;
			}
			if (_budgetMatchState.Ledger.Any(entry => entry.Kind == BudgetLedgerEntryKind.Refund
				&& string.Equals(entry.RelatedRequestId, requestId, StringComparison.Ordinal)))
			{
				reason = "该购买请求已经撤销退款，不能重放生成单位。";
				return false;
			}
			Unit[] resolved = existing.Units.Select(snapshot => GetUnit(snapshot.UnitId)).Where(unit => unit != null).Cast<Unit>().ToArray();
			if (resolved.Length != existing.Units.Count || resolved.Length != quote.BatteryUnitCount)
			{
				reason = "该防空编组购买已提交，但部分组件已失效；请求保持幂等，不会重复生成。";
				return false;
			}
			purchasedUnits = Array.AsReadOnly(resolved);
			alreadyCommitted = true;
			reason = string.Empty;
			return true;
		}

		bool technologyBattleReinforcement = HasTechnologyTreeMatch && BattleStarted;
		if (!string.IsNullOrEmpty(Outcome)
			|| (BattleStarted && !technologyBattleReinforcement)
			|| quote.WorldSessionId != _budgetWorldSessionId
			|| quote.PricePolicyVersion != Catalog.UnitCosts.PolicyVersion
			|| !string.Equals(quote.PriceCatalogFingerprint, Catalog.UnitCosts.Fingerprint, StringComparison.Ordinal))
		{
			reason = "报价已过期或不属于当前预算战局，请重新报价。";
			return false;
		}
		if (!TryGetBudgetBatteryPurchaseQuoteCore(quote.BatteryTemplateId!, quote.Faction, quote.XKm,
			quote.YKm, allowTechnologyScenarioSetupPurchase, out BudgetPurchaseQuote? currentQuote, out reason)
			|| currentQuote == null)
			return false;
		if (!string.Equals(currentQuote.RequestFingerprint, quote.RequestFingerprint, StringComparison.Ordinal)
			|| currentQuote.TotalUsd != quote.TotalUsd
			|| currentQuote.BatteryUnitCount != quote.BatteryUnitCount
			|| !CostLinesEqual(currentQuote.Lines, quote.Lines)
			|| !string.Equals(currentQuote.PriceCatalogFingerprint, quote.PriceCatalogFingerprint, StringComparison.Ordinal))
		{
			reason = "报价对应的防空编组、组件、价格或内容版本已变化，请重新报价。";
			return false;
		}
		if (!TryGetBudgetBalance(quote.Faction, out long balance, out reason))
			return false;
		if (balance < currentQuote.TotalUsd)
		{
			reason = $"预算不足：需要 {FormatBudgetUsd(currentQuote.TotalUsd)}，可用 {FormatBudgetUsd(balance)}。";
			return false;
		}
		AirDefenseBatteryTemplate template = Catalog.AirDefenseBatteryTemplates.Single(candidate =>
			string.Equals(candidate.Id, currentQuote.BatteryTemplateId, StringComparison.OrdinalIgnoreCase));
		_budgetPurchaseCommitInProgress = true;
		IReadOnlyList<Unit> deployed;
		try
		{
			deployed = DeployAirDefenseBattery(template, currentQuote.Faction,
				currentQuote.XKm, currentQuote.YKm, technologyBattleReinforcement, out reason);
		}
		finally
		{
			_budgetPurchaseCommitInProgress = false;
		}
		if (deployed.Count != currentQuote.BatteryUnitCount)
		{
			if (deployed.Count > 0)
			{
				_budgetRemovalInProgress = true;
				try
				{
					foreach (Unit unit in deployed)
						RemoveUnit(unit, out _);
				}
				finally
				{
					_budgetRemovalInProgress = false;
				}
			}
			if (string.IsNullOrWhiteSpace(reason))
				reason = "防空编组生成数量与已报价数量不一致；本次交易未提交。";
			return false;
		}

		BudgetLedgerEntry purchaseEntry = CreateBudgetLedgerEntry(
			requestId,
			BudgetLedgerEntryKind.Purchase,
			currentQuote.Faction,
			currentQuote.TotalUsd,
			currentQuote.TotalUsd,
			currentQuote.Lines,
			deployed.Select(unit => CreatePurchasedUnitSnapshot(unit)).ToArray(),
			currentQuote.RequestFingerprint);
		_budgetMatchState.Ledger.Add(purchaseEntry);
		if (!IndexBudgetAssetEntry(_budgetMatchState, purchaseEntry))
			throw new InvalidOperationException("防空编组资产无法建立唯一冻结价值索引。" );
		foreach (BudgetPurchasedUnitSnapshot snapshot in purchaseEntry.Units)
			_budgetMatchState.AccountedUnitIds.Add(snapshot.UnitId);
		purchasedUnits = Array.AsReadOnly(deployed.ToArray());
		reason = string.Empty;
		return true;
	}

	internal bool TryApplyScenarioInitialAirState(Unit? unit,
		BudgetScenarioInitialAirState? initialState, out string reason)
		=> TryApplyScenarioInitialAirState(unit, initialState, null, out reason);

	internal bool TryApplyScenarioInitialLogisticsState(string requestId, Unit? location,
		double? storageCapacityKg, IReadOnlyList<LogisticsInventoryStack>? inventory, out string reason)
	{
		if (!HasBudgetMatch || _budgetMatchState is null || BattleStarted || ElapsedSimulationSeconds > 1e-9
			|| !IsValidRequestId(requestId) || !_budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(requestId,
				out BudgetLedgerEntry? grant) || grant is null
			|| location is null || !location.IsAlive || !location.IsGroundUnit
			|| IsCommandRootDefinition(location.Definition) || !ReferenceEquals(GetUnit(location.Id), location)
			|| grant.Faction != location.Faction || grant.Units.All(snapshot => snapshot.UnitId != location.Id))
		{
			reason = "初始后勤状态只能在预算关初始创建阶段赋予对应的单个场景授予地面仓储资产。";
			return false;
		}
		if (inventory is null || inventory.Count > 256
			|| (storageCapacityKg.HasValue && (!double.IsFinite(storageCapacityKg.Value)
				|| storageCapacityKg.Value <= 0.0 || storageCapacityKg.Value > 1_000_000_000.0)))
		{
			reason = "初始后勤状态包含无效库存清单或超出上限的有限仓储容量。";
			return false;
		}
		double resultingCapacityKg = storageCapacityKg ?? location.LogisticsStorageCapacityKg;
		if (!double.IsFinite(resultingCapacityKg) || resultingCapacityKg < 0.0
			|| resultingCapacityKg > 1_000_000_000.0
			|| (inventory.Count > 0 && resultingCapacityKg <= 0.0))
		{
			reason = "初始后勤库存必须具有有限正容量，且仓储容量必须是有效的非负数值。";
			return false;
		}

		var materialIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var candidate = location.LogisticsInventory
			.Select(stack => new LogisticsInventoryStack(stack.MaterialId, stack.Count)).ToList();
		double totalMassKg = GetLogisticsInventoryMassKg(location);
		if (!double.IsFinite(totalMassKg) || totalMassKg < 0.0
			|| totalMassKg > resultingCapacityKg + 1e-6)
		{
			reason = "场景资产内建库存无效或已超过仓储容量，不能再追加场景库存。";
			return false;
		}
		foreach (LogisticsInventoryStack? stack in inventory)
		{
			if (stack is null || string.IsNullOrWhiteSpace(stack.MaterialId)
				|| stack.MaterialId.Length > 128 || stack.Count is < 1 or > 1_000_000
				|| !materialIds.Add(stack.MaterialId)
				|| !TryGetLogisticsMaterial(stack.MaterialId, out LogisticsMaterialDefinition material)
				|| !LogisticsMaterialCompatibility.CanReceive(location.Definition, material,
					location.Loadout.Select(mounted => mounted.Definition.Id)))
			{
				reason = "初始后勤库存包含重复、无效、未知或与接收仓储不兼容的物资。";
				return false;
			}
			int existingCount = GetLogisticsStackCount(candidate, material.Id);
			long combinedCount = (long)existingCount + stack.Count;
			if (combinedCount > 1_000_000)
			{
				reason = "初始后勤库存与单位内建库存合并后超过单物资数量上限。";
				return false;
			}
			SetLogisticsStackCount(candidate, material.Id, (int)combinedCount);
			totalMassKg += material.MassKgPerUnit * stack.Count;
			if (!double.IsFinite(totalMassKg)
				|| totalMassKg > resultingCapacityKg + 1e-6)
			{
				reason = "初始后勤库存质量超过该场景仓储节点的有限容量。";
				return false;
			}
		}

		location.LogisticsStorageCapacityKg = resultingCapacityKg;
		location.MutableLogisticsInventory.Clear();
		location.MutableLogisticsInventory.AddRange(candidate);
		reason = string.Empty;
		return true;
	}

	internal bool TryApplyScenarioInitialAirState(Unit? unit,
		BudgetScenarioInitialAirState? initialState, double? initialHeadingDegrees, out string reason)
	{
		if (!HasBudgetMatch || BattleStarted || ElapsedSimulationSeconds > 1e-9
			|| unit is null || !unit.IsAlive || !unit.IsAirUnit
			|| !ReferenceEquals(GetUnit(unit.Id), unit)
			|| (initialState is null && !initialHeadingDegrees.HasValue))
		{
			reason = "初始飞行状态只能在预算关初始世界创建阶段应用到本世界的有效飞机/直升机。";
			return false;
		}
		if (initialHeadingDegrees.HasValue && initialState?.HeadingDegrees.HasValue == true)
		{
			reason = "同一初始航向不能同时存入单位状态和旧版飞行状态字段。";
			return false;
		}

		double? effectiveHeadingDegrees = initialHeadingDegrees ?? initialState?.HeadingDegrees;
		double? altitudeOverrideKm = initialState?.AltitudeKm;
		double? speedOverrideKph = initialState?.TrueAirspeedKph;
		double? fuelOverrideKg = initialState?.FuelMassKg;
		bool hasAnyState = effectiveHeadingDegrees.HasValue || altitudeOverrideKm.HasValue
			|| speedOverrideKph.HasValue || fuelOverrideKg.HasValue;
		if (!hasAnyState
			|| (effectiveHeadingDegrees is double headingValue
				&& (!double.IsFinite(headingValue) || headingValue < 0.0 || headingValue >= 360.0))
			|| (altitudeOverrideKm is double altitudeValue
				&& (!double.IsFinite(altitudeValue) || altitudeValue < 0.0
					|| altitudeValue > IsaSimulationCeilingMeters / 1000.0))
			|| (speedOverrideKph is double speedValue
				&& (!double.IsFinite(speedValue) || speedValue < 0.0))
			|| (fuelOverrideKg is double fuelValue
				&& (!double.IsFinite(fuelValue) || fuelValue < 0.0)))
		{
			reason = "初始飞行状态包含空值对象、非有限值或超出Core模型范围的数据。";
			return false;
		}

		double targetAltitudeKm = altitudeOverrideKm ?? unit.AltitudeKm;
		if (!double.IsFinite(targetAltitudeKm) || targetAltitudeKm < 0.0
			|| targetAltitudeKm > IsaSimulationCeilingMeters / 1000.0)
		{
			reason = "飞机初始高度必须位于当前大气/飞行动力学模型范围内。";
			return false;
		}
		if (altitudeOverrideKm.HasValue)
		{
			TerrainSample terrain = GetTerrainAt(unit.X, unit.Y);
			if (!terrain.IsKnown
				|| targetAltitudeKm < terrain.ElevationKm + EstimatedAircraftGroundReferenceHeightKm)
			{
				reason = "显式初始高度必须有已知地形参考且高于地表接触高度。";
				return false;
			}
		}

		if (speedOverrideKph is double initialSpeedKph
			&& initialSpeedKph > GetMaximumTrueAirspeedKph(unit.Definition, targetAltitudeKm) + 1e-6)
		{
			reason = "飞机初始真空速超过该高度下Core型号速度包线。";
			return false;
		}
		AircraftConfig aircraftConfig = GetAircraftConfig(unit.Definition);
		if (fuelOverrideKg is double fuelMassKg
			&& fuelMassKg > GetFuelMassAllowedByMaximumTakeoffMassKg(unit, aircraftConfig) + 1e-6)
		{
			reason = "初始燃油超过当前挂载下允许的燃油/最大起飞质量预算。";
			return false;
		}

		if (effectiveHeadingDegrees is double headingDegrees)
			unit.HeadingDegrees = headingDegrees;
		if (altitudeOverrideKm is double altitudeKm)
			unit.AltitudeKm = altitudeKm;
		InitializeAircraftPhysics(unit, speedOverrideKph, fuelOverrideKg);
		unit.RadarLastScanSimulationSeconds = -1.0;
		unit.RadarLastScanHeadingDegrees = double.NaN;
		InvalidateSensorTracks();
		reason = string.Empty;
		return true;
	}

	internal bool TryApplyScenarioInitialHeading(Unit? unit, double headingDegrees, out string reason)
	{
		if (!HasBudgetMatch || BattleStarted || ElapsedSimulationSeconds > 1e-9
			|| unit is null || !unit.IsAlive || unit.IsAirUnit
			|| !ReferenceEquals(GetUnit(unit.Id), unit) || unit.DirectFlightControl
			|| !double.IsFinite(headingDegrees) || headingDegrees < 0.0 || headingDegrees >= 360.0)
		{
			reason = "初始航向只能在预算关初始世界应用到本世界的有效非航空单位，并且必须位于0至360度范围内。";
			return false;
		}

		unit.HeadingDegrees = headingDegrees;
		unit.RadarLastScanSimulationSeconds = -1.0;
		unit.RadarLastScanHeadingDegrees = double.NaN;
		InvalidateSensorTracks();
		reason = string.Empty;
		return true;
	}

	internal bool TryApplyScenarioInitialHealthFraction(Unit? unit, double healthFraction, out string reason)
	{
		if (!HasBudgetMatch || BattleStarted || ElapsedSimulationSeconds > 1e-9
			|| unit is null || !unit.IsAlive || !ReferenceEquals(GetUnit(unit.Id), unit)
			|| !double.IsFinite(healthFraction) || healthFraction <= 0.0 || healthFraction > 1.0
			|| !double.IsFinite(unit.MaxHitPoints) || unit.MaxHitPoints <= 0.0
			|| !double.IsFinite(unit.HitPoints) || Math.Abs(unit.HitPoints - unit.MaxHitPoints) > 1e-9)
		{
			reason = "初始完整度只能在预算关初始世界应用到本世界中尚未受损的有效单位，并且必须大于0且不超过100%。";
			return false;
		}

		double initialHitPoints = unit.MaxHitPoints * healthFraction;
		if (!double.IsFinite(initialHitPoints) || initialHitPoints <= 0.0 || initialHitPoints > unit.MaxHitPoints)
		{
			reason = "初始完整度换算出的生命值超出当前 Core 单位定义范围。";
			return false;
		}

		unit.HitPoints = initialHitPoints;
		reason = string.Empty;
		return true;
	}

	internal bool TryApplyScenarioInitialSensorState(Unit? unit,
		BudgetScenarioInitialSensorState? initialState, out string reason)
	{
		if (!HasBudgetMatch || BattleStarted || ElapsedSimulationSeconds > 1e-9
			|| unit is null || !unit.IsAlive || !ReferenceEquals(GetUnit(unit.Id), unit)
			|| initialState is null
			|| (!initialState.RadarEmissionEnabled.HasValue && !initialState.EsmEnabled.HasValue))
		{
			reason = "初始传感器状态只能在预算关初始世界创建阶段应用到本世界的有效单位。";
			return false;
		}
		if (initialState.RadarEmissionEnabled.HasValue
			&& !unit.Definition.HasControllableRadarEmissionCapabilityFor(unit.DetectionKm))
		{
			reason = "初始雷达发射状态仅适用于具有可控主动雷达的单位。";
			return false;
		}
		if (initialState.EsmEnabled.HasValue
			&& !unit.Definition.HasEsmReceiverCapabilityFor(unit.HasRwr, unit.DetectionKm))
		{
			reason = "初始 ESM 接收状态仅适用于具有 Core ESM/RWR 接收能力的单位。";
			return false;
		}

		if (initialState.RadarEmissionEnabled is bool radarEmissionEnabled
			&& !SetRadarEmission(unit, radarEmissionEnabled, out reason))
			return false;
		if (initialState.EsmEnabled is bool esmEnabled)
			unit.EsmEnabled = esmEnabled;
		InvalidateSensorTracks();
		reason = string.Empty;
		return true;
	}

	internal bool TryApplyScenarioInitialControlState(Unit? unit, bool? autoControlEnabled, out string reason)
	{
		if (!HasBudgetMatch || _budgetMatchState == null || BattleStarted || ElapsedSimulationSeconds > 1e-9
			|| unit is null || !unit.IsAlive || !ReferenceEquals(GetUnit(unit.Id), unit)
			|| unit.DirectFlightControl)
		{
			reason = "初始控制状态只能在预算关初始世界创建阶段应用到本世界尚未直接飞控的有效单位。";
			return false;
		}
		if (!autoControlEnabled.HasValue)
		{
			reason = string.Empty;
			return true;
		}
		if (!autoControlEnabled.Value && unit.Faction != _budgetMatchState.Rules.PlayerFaction)
		{
			reason = "玩家手动指挥初态只能用于玩家阵营；敌方单位必须保持 Core 自动控制。";
			return false;
		}

		SetAutomatic(unit, autoControlEnabled.Value);
		if (unit.AutoControl != autoControlEnabled.Value || unit.DirectFlightControl)
		{
			reason = "Core 未能应用请求的初始控制权状态。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	public bool TryAddScenarioGrant(
		string requestId,
		string definitionId,
		Faction faction,
		double xKm,
		double yKm,
		IEnumerable<LoadoutEntry>? initialLoadout,
		out Unit? grantedUnit,
		out string reason,
		long? frozenGrantValueUsd = null)
		=> TryAddScenarioGrantCore(requestId, definitionId, faction, xKm, yKm, initialLoadout,
			false, out grantedUnit, out reason, frozenGrantValueUsd);

	internal bool TryAddBudgetScenarioSetupGrant(
		string requestId,
		string definitionId,
		Faction faction,
		double xKm,
		double yKm,
		IEnumerable<LoadoutEntry>? initialLoadout,
		out Unit? grantedUnit,
		out string reason,
		long? frozenGrantValueUsd = null)
		=> TryAddScenarioGrantCore(requestId, definitionId, faction, xKm, yKm, initialLoadout,
			true, out grantedUnit, out reason, frozenGrantValueUsd);

	private bool TryAddScenarioGrantCore(
		string requestId,
		string definitionId,
		Faction faction,
		double xKm,
		double yKm,
		IEnumerable<LoadoutEntry>? initialLoadout,
		bool allowTrustedScenarioSetup,
		out Unit? grantedUnit,
		out string reason,
		long? frozenGrantValueUsd)
	{
		grantedUnit = null;
		if (!HasBudgetMatch || _budgetMatchState == null || !IsValidRequestId(requestId)
			|| (frozenGrantValueUsd.HasValue && frozenGrantValueUsd.Value is <= 0 or > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd))
		{
			reason = "关卡资产授予请求无效。";
			return false;
		}
		if (!allowTrustedScenarioSetup && HasTechnologyTreeMatch)
		{
			reason = "科技树关卡初始资产只允许可信场景构建入口授予。";
			return false;
		}
		if (allowTrustedScenarioSetup && BattleStarted)
		{
			reason = "受信任场景资产构建入口只允许在开战前使用。";
			return false;
		}
		BudgetPurchaseQuote? quote;
		bool quoteCreated = allowTrustedScenarioSetup
			? TryGetBudgetScenarioSetupPurchaseQuote(definitionId, faction, xKm, yKm,
				initialLoadout, out quote, out reason)
			: TryGetBudgetPurchaseQuote(definitionId, faction, xKm, yKm,
				initialLoadout, out quote, out reason);
		if (!quoteCreated || quote == null)
			return false;
		string grantFingerprint = $"grant|{requestId}|{quote.RequestFingerprint}";
		BudgetLedgerEntry? existing = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			entry.Kind == BudgetLedgerEntryKind.ScenarioGrant
			&& string.Equals(entry.RequestId, requestId, StringComparison.Ordinal));
		if (existing != null)
		{
			if (!string.Equals(existing.RequestFingerprint, grantFingerprint, StringComparison.Ordinal))
			{
				reason = "同一关卡授予请求编号已绑定到不同的资产内容。";
				return false;
			}
			grantedUnit = existing.Units.Select(snapshot => GetUnit(snapshot.UnitId)).FirstOrDefault(unit => unit != null);
			if (grantedUnit == null)
			{
				reason = "该关卡资产已授予但之后失效；不会重复生成。";
				return false;
			}
			reason = string.Empty;
			return true;
		}

		_budgetPurchaseCommitInProgress = true;
		Unit? unit;
		try
		{
			unit = Deploy(Catalog.GetUnit(quote.DefinitionId), faction, xKm, yKm,
				quote.InitialLoadout, out reason);
		}
		finally
		{
			_budgetPurchaseCommitInProgress = false;
		}
		if (unit == null)
			return false;
		BudgetLedgerEntry grantEntry = CreateBudgetLedgerEntry(
			requestId,
			BudgetLedgerEntryKind.ScenarioGrant,
			faction,
			0,
			quote.TotalUsd,
			quote.Lines,
			[CreatePurchasedUnitSnapshot(unit, frozenGrantValueUsd ?? quote.TotalUsd)],
			grantFingerprint);
		_budgetMatchState.Ledger.Add(grantEntry);
		if (!IndexBudgetAssetEntry(_budgetMatchState, grantEntry))
			throw new InvalidOperationException("关卡授予资产无法建立唯一冻结价值索引。" );
		_budgetMatchState.ScenarioGrantsByRequestId.Add(requestId, grantEntry);
		_budgetMatchState.AccountedUnitIds.Add(unit.Id);
		grantedUnit = unit;
		reason = string.Empty;
		return true;
	}

	public bool TryCancelBudgetPurchase(string purchaseRequestId, out string reason)
	{
		if (!HasBudgetMatch || _budgetMatchState == null || !IsValidRequestId(purchaseRequestId))
		{
			reason = "没有可撤销的预算购买。";
			return false;
		}
		BudgetLedgerEntry? purchase = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			entry.Kind == BudgetLedgerEntryKind.Purchase
			&& string.Equals(entry.RequestId, purchaseRequestId, StringComparison.Ordinal));
		if (purchase == null)
		{
			reason = "找不到该购买记录；关卡授予或敌方单位不能退款。";
			return false;
		}
		if (_budgetMatchState.Ledger.Any(entry => entry.Kind == BudgetLedgerEntryKind.Refund
			&& string.Equals(entry.RelatedRequestId, purchaseRequestId, StringComparison.Ordinal)))
		{
			reason = string.Empty;
			return true;
		}
		if (BattleStarted || ElapsedSimulationSeconds > 1e-9)
		{
			reason = "交战或推进过仿真时间后不能撤销购买。";
			return false;
		}
		int refundPercent = _budgetMatchState.Rules.PreparationPurchaseRefundPercent;
		if (refundPercent == 0)
		{
			reason = "本关未开放战前购买退款；战局和购买资产均未改变。";
			return false;
		}
		long refundAmountUsd = CalculatePreparationRefundAmountUsd(purchase.AmountUsd, refundPercent);
		if (refundAmountUsd <= 0)
		{
			reason = "按本关比例取整后的退款不足1美元；未取消购买，战局和账本均未改变。";
			return false;
		}
		if (!TryValidatePurchaseUnitsForRefund(purchase, out Unit[] units, out reason))
			return false;

		_budgetRemovalInProgress = true;
		try
		{
			foreach (Unit unit in units)
			{
				if (!RemoveUnit(unit, out reason))
					return false;
			}
		}
		finally
		{
			_budgetRemovalInProgress = false;
		}
		foreach (BudgetPurchasedUnitSnapshot snapshot in purchase.Units)
		{
			_budgetMatchState.AssetOriginsByUnitId.Remove(snapshot.UnitId);
			_budgetMatchState.AccountedUnitIds.Remove(snapshot.UnitId);
		}

		_budgetMatchState.Ledger.Add(new BudgetLedgerEntry
		{
			RequestId = CreateBudgetPurchaseRefundRequestId(purchaseRequestId),
			RelatedRequestId = purchaseRequestId,
			Kind = BudgetLedgerEntryKind.Refund,
			Faction = purchase.Faction,
			AmountUsd = refundAmountUsd,
			AssetValueUsd = 0,
			PricePolicyVersion = purchase.PricePolicyVersion,
			PriceCatalogFingerprint = purchase.PriceCatalogFingerprint,
			RequestFingerprint = "refund|" + purchase.RequestFingerprint,
			SimulationSeconds = ElapsedSimulationSeconds
		});
		Log($"预算购买已撤销：按 {refundPercent}% 战前规则退回 {FormatBudgetUsd(refundAmountUsd)} 至 {FactionLabel(purchase.Faction)} 账户；购买资产已整体移除。" );
		reason = string.Empty;
		return true;
	}

	internal SavedBudgetMatchState? ExportBudgetMatchState()
	{
		if (_budgetMatchState == null)
			return null;
		return new SavedBudgetMatchState
		{
			MatchInstanceId = _budgetMatchState.MatchInstanceId,
			Rules = CloneRules(_budgetMatchState.Rules),
			Ledger = _budgetMatchState.Ledger.Select(CloneLedgerEntry).ToList(),
			ReinforcementEventResolutions = _budgetMatchState.ReinforcementEventResolutionsByEventId.Values
				.SelectMany(resolutions => resolutions)
				.OrderBy(resolution => resolution.EventId, StringComparer.Ordinal)
				.ThenBy(resolution => resolution.OccurrenceIndex)
				.Select(CloneReinforcementEventResolution).ToList(),
			DestroyedUnitIds = _budgetMatchState.DestroyedUnitIds.OrderBy(unitId => unitId).ToList(),
			TechnologyFactions = _budgetMatchState.TechnologyFactions
				.OrderBy(pair => pair.Key)
				.Select(pair => new SavedBudgetTechnologyFactionState
				{
					Faction = pair.Key,
					CompletedNodeIds = pair.Value.CompletedNodeIds.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToList(),
					ActiveNodeId = pair.Value.ActiveNodeId,
					ActiveRequestId = pair.Value.ActiveRequestId,
					ProgressSeconds = pair.Value.ProgressSeconds
				}).ToList()
		};
	}

	private bool TryPrepareBudgetMatchState(SavedGameState state, List<SavedUnitState> savedUnits,
		out BudgetRuntimeState? prepared, out string reason)
	{
		prepared = null;
		SavedBudgetMatchState? saved = state.BudgetMatch;
		if (saved == null)
		{
			reason = string.Empty;
			return true;
		}
		if (state.Version < 85 || state.Mode != GameMode.FreeBattle || saved.Rules == null || saved.Ledger == null)
		{
			reason = "存档中的预算事务与模式/版本不匹配。";
			return false;
		}
		if (state.Version < SavedGameState.BudgetDestructionRewardVersion
			&& saved.Ledger.Any(entry => entry is not null
				&& entry.Kind is BudgetLedgerEntryKind.UnitKillReward or BudgetLedgerEntryKind.StrategicTargetReward))
		{
			reason = "旧版预算存档不能包含尚未支持的击毁收益交易。";
			return false;
		}
		if (state.Version >= SavedGameState.BudgetDestructionRewardVersion
			&& !IsValidBudgetMatchInstanceId(saved.MatchInstanceId))
		{
			reason = "新版预算存档缺少有效且稳定的战局实例身份。";
			return false;
		}
		if (state.Version < SavedGameState.TechnologyTreeResearchVersion
			&& (saved.Rules.TechnologyTree is not null
				|| saved.Ledger.Any(entry => entry is not null && entry.Kind == BudgetLedgerEntryKind.Research)))
		{
			reason = "旧版预算存档不能包含尚未支持的科技树研发规则或交易。";
			return false;
		}
		if (state.Version < SavedGameState.TechnologyResearchCancellationVersion
			&& saved.Ledger.Any(entry => entry is not null
				&& entry.Kind == BudgetLedgerEntryKind.ResearchCancellation))
		{
			reason = "旧版预算存档不能包含尚未支持的研发取消交易。";
			return false;
		}
		if (state.Version < SavedGameState.AircraftProductionOrderVersion
			&& saved.Ledger.Any(entry => entry is not null
				&& entry.Kind is BudgetLedgerEntryKind.AircraftOrder
					or BudgetLedgerEntryKind.AircraftOrderFulfillment
					or BudgetLedgerEntryKind.AircraftOrderRefund))
		{
			reason = "旧版预算存档不能包含尚未支持的机场航空生产订单交易。";
			return false;
		}
		if (state.Version < SavedGameState.ScenarioBudgetIncomeVersion
			&& (saved.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.Actions?.Any(action => action is not null
					&& action.Kind == BudgetScenarioEventActionKind.GrantBudgetIncome) == true) == true
			|| saved.Ledger.Any(entry => entry is not null && entry.Kind == BudgetLedgerEntryKind.Income)))
		{
			reason = "旧版预算存档不能包含尚未支持的关卡预算收入动作或交易。";
			return false;
		}
		if (state.Version < SavedGameState.ScenarioPreparationRefundRuleVersion
			&& saved.Rules.PreparationPurchaseRefundPercent != 100)
		{
			reason = "旧版预算存档不能声明尚未支持的战前购买退款规则。";
			return false;
		}
		if (state.Version < SavedGameState.BudgetScenarioPatrolTaskEventVersion
			&& saved.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.ActionKind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
				&& authoredEvent.MissionTaskKind == UnitMissionTaskKind.PatrolBetweenWaypoints) == true)
		{
			reason = "旧版预算存档不能包含尚未支持的事件巡逻动作。";
			return false;
		}
		if (state.Version < SavedGameState.MissionTaskRouteVersion
			&& saved.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.ActionKind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
				&& authoredEvent.MissionTaskKind == UnitMissionTaskKind.FollowWaypointRoute) == true)
		{
			reason = "旧版预算存档不能包含尚未支持的 AI 航路队列事件。";
			return false;
		}
		if (state.Version < SavedGameState.MissionTaskCompletedEventTriggerVersion
			&& saved.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted) == true)
		{
			reason = "旧版预算存档不能包含尚未支持的任务完成触发事件。";
			return false;
		}
		if (state.Version < SavedGameState.EventCompletedEventTriggerVersion
			&& saved.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted) == true)
		{
			reason = "旧版预算存档不能包含尚未支持的前置事件完成触发条件。";
			return false;
		}
		if (!TryValidateBudgetRules(saved.Rules, Catalog, state.MapWidthKm, state.MapHeightKm,
			requireEveryEventObjectiveToHaveAction: true,
			out BudgetMatchRules normalized, out reason))
			return false;
		if (state.Version >= SavedGameState.OrderedEventActionsVersion
			&& saved.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is null
				|| !authoredEvent.HasExplicitActionList) == true)
		{
			reason = "新版存档的场景事件必须保存明确的有序动作列表。";
			return false;
		}
		if (normalized.PlayerFaction != state.PlayerFaction)
		{
			reason = "预算关卡指挥阵营与存档世界不一致。";
			return false;
		}
		if (saved.Ledger.Count > 100_000)
		{
			reason = "预算账本条目数量超出安全上限。";
			return false;
		}
		saved.ReinforcementEventResolutions ??= new List<BudgetScenarioEventResolution>();
		saved.DestroyedUnitIds ??= new List<int>();
		if (state.Version < SavedGameState.OrderedEventActionsVersion
			&& normalized.ReinforcementEvents.Any(authoredEvent => authoredEvent.Actions.Count != 1))
		{
			reason = "旧版存档不能包含多动作场景事件。";
			return false;
		}
		if (state.Version < SavedGameState.OrderedEventActionsVersion)
		{
			foreach (BudgetScenarioEventResolution resolution in saved.ReinforcementEventResolutions)
			{
				if (resolution is null)
					continue;
				resolution.ActionResults ??= new List<BudgetScenarioEventActionResult>();
				if (resolution.ActionResults.Count == 0
					&& resolution.Status is BudgetScenarioEventResolutionStatus.Completed
						or BudgetScenarioEventResolutionStatus.Failed)
					resolution.ActionResults.Add(new BudgetScenarioEventActionResult
					{
						ActionIndex = 0,
						Status = resolution.Status == BudgetScenarioEventResolutionStatus.Completed
							? BudgetScenarioEventActionResultStatus.Completed
							: BudgetScenarioEventActionResultStatus.Failed,
						Result = resolution.Result
					});
			}
		}
		int maximumEventResolutionCount = normalized.ReinforcementEvents.Sum(authoredEvent => authoredEvent.MaximumOccurrences);
		if (saved.ReinforcementEventResolutions.Count > maximumEventResolutionCount
			|| saved.DestroyedUnitIds.Count > 100_000
			|| saved.DestroyedUnitIds.Any(unitId => unitId <= 0)
			|| saved.DestroyedUnitIds.Distinct().Count() != saved.DestroyedUnitIds.Count
			|| (!state.BattleStarted && saved.ReinforcementEventResolutions.Count > 0))
		{
			reason = "存档的增援事件结果或已毁损单位记录超出安全边界，或事件在开战前已执行。";
			return false;
		}

		BudgetRuntimeState candidate = CreateBudgetRuntimeState(normalized,
			saved.Rules.PricePolicyVersion != Catalog.UnitCosts.PolicyVersion
				|| saved.Ledger.Any(entry => entry == null || entry.PricePolicyVersion != Catalog.UnitCosts.PolicyVersion),
			state.Version >= SavedGameState.BudgetDestructionRewardVersion
				? saved.MatchInstanceId : Guid.NewGuid().ToString("N"));
		candidate.DestroyedUnitIds.UnionWith(saved.DestroyedUnitIds);
		HashSet<string> requestIds = new(StringComparer.Ordinal);
		Dictionary<string, BudgetLedgerEntry> purchases = new(StringComparer.Ordinal);
		Dictionary<string, BudgetLedgerEntry> incomeTransactions = new(StringComparer.Ordinal);
		Dictionary<string, BudgetLedgerEntry> researchTransactions = new(StringComparer.Ordinal);
		Dictionary<string, BudgetLedgerEntry> researchCancellations = new(StringComparer.Ordinal);
		Dictionary<string, BudgetLedgerEntry> aircraftOrders = new(StringComparer.Ordinal);
		Dictionary<string, BudgetLedgerEntry> aircraftOrderResolutions = new(StringComparer.Ordinal);
		HashSet<string> refundedPurchaseIds = new(StringComparer.Ordinal);
		foreach (BudgetLedgerEntry entry in saved.Ledger)
		{
			if (entry == null || !IsValidRequestId(entry.RequestId) || !requestIds.Add(entry.RequestId)
				|| !Enum.IsDefined(typeof(BudgetLedgerEntryKind), entry.Kind)
				|| !Enum.IsDefined(typeof(Faction), entry.Faction)
				|| entry.AmountUsd < 0 || entry.AssetValueUsd < 0
				|| !Catalog.UnitCosts.IsCompatibleFingerprint(entry.PricePolicyVersion, entry.PriceCatalogFingerprint)
				|| !double.IsFinite(entry.SimulationSeconds) || entry.SimulationSeconds < 0
				|| entry.SimulationSeconds > state.ElapsedSimulationSeconds + 1e-6)
			{
				reason = "存档预算账本包含无效身份、金额、价格版本或时间。";
				return false;
			}
			entry.Lines ??= new List<BudgetCostLine>();
			entry.Units ??= new List<BudgetPurchasedUnitSnapshot>();
			entry.AircraftOrderLoadout ??= new List<LoadoutEntry>();
			if (entry.Lines.Count > 1024 || entry.Units.Count > 192)
			{
				reason = "存档预算交易明细超出安全上限。";
				return false;
			}
			if (entry.Kind == BudgetLedgerEntryKind.Refund)
			{
				if (entry.AmountUsd <= 0 || entry.AssetValueUsd != 0 || entry.Lines.Count != 0 || entry.Units.Count != 0
					|| string.IsNullOrWhiteSpace(entry.RelatedRequestId)
					|| !refundedPurchaseIds.Add(entry.RelatedRequestId))
				{
					reason = "存档预算退款记录无效或重复。";
					return false;
				}
				candidate.Ledger.Add(CloneLedgerEntry(entry));
				continue;
			}
			if (entry.Kind == BudgetLedgerEntryKind.Income)
			{
				if (entry.AmountUsd <= 0 || entry.AmountUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd
					|| entry.AssetValueUsd != 0 || entry.Lines.Count != 0 || entry.Units.Count != 0
					|| string.IsNullOrWhiteSpace(entry.RelatedRequestId)
					|| string.IsNullOrWhiteSpace(entry.RequestFingerprint))
				{
					reason = "存档关卡收入记录金额、关联身份或资产明细无效。";
					return false;
				}
				BudgetLedgerEntry restoredIncome = CloneLedgerEntry(entry);
				candidate.Ledger.Add(restoredIncome);
				incomeTransactions.Add(restoredIncome.RequestId, restoredIncome);
				continue;
			}
			if (entry.Kind == BudgetLedgerEntryKind.Research)
			{
				if (normalized.TechnologyTree is null || entry.AmountUsd <= 0 || entry.AssetValueUsd != 0
					|| entry.Lines.Count != 0 || entry.Units.Count != 0
					|| string.IsNullOrWhiteSpace(entry.RelatedRequestId)
					|| string.IsNullOrWhiteSpace(entry.RequestFingerprint) || !state.BattleStarted)
				{
					reason = "存档研发交易必须属于已开战的科技树战局，且不能包含资产报价明细。";
					return false;
				}
				BudgetLedgerEntry restoredResearch = CloneLedgerEntry(entry);
				candidate.Ledger.Add(restoredResearch);
				researchTransactions.Add(restoredResearch.RequestId, restoredResearch);
				continue;
			}
			if (entry.Kind == BudgetLedgerEntryKind.ResearchCancellation)
			{
				if (normalized.TechnologyTree is null || entry.AmountUsd != 0 || entry.AssetValueUsd != 0
					|| entry.Lines.Count != 0 || entry.Units.Count != 0
					|| string.IsNullOrWhiteSpace(entry.RelatedRequestId)
					|| string.IsNullOrWhiteSpace(entry.RequestFingerprint) || !state.BattleStarted)
				{
					reason = "存档研发取消必须属于已开战的科技树战局且不能改变资金或资产。";
					return false;
				}
				BudgetLedgerEntry restoredCancellation = CloneLedgerEntry(entry);
				candidate.Ledger.Add(restoredCancellation);
				researchCancellations.Add(restoredCancellation.RequestId, restoredCancellation);
				continue;
			}
			if (entry.Kind == BudgetLedgerEntryKind.AircraftOrder)
			{
				if (normalized.TechnologyTree is null || !state.BattleStarted
					|| (entry.Faction != normalized.PlayerFaction
						&& !IsBudgetTechnologyAiAircraftOrder(normalized, candidate.MatchInstanceId, entry))
					|| entry.AmountUsd <= 0 || entry.AssetValueUsd != 0
					|| entry.Lines.Count == 0 || entry.Units.Count != 0
					|| !TrySumCostLines(entry.Lines, out long orderLineTotal) || orderLineTotal != entry.AmountUsd
					|| !string.IsNullOrWhiteSpace(entry.RelatedRequestId)
					|| string.IsNullOrWhiteSpace(entry.RequestFingerprint)
					|| !entry.AircraftOrderAirportUnitId.HasValue || entry.AircraftOrderAirportUnitId.Value <= 0
					|| string.IsNullOrWhiteSpace(entry.AircraftOrderDefinitionId)
					|| !Catalog.TryGetUnit(entry.AircraftOrderDefinitionId, out UnitDefinition orderDefinition)
					|| orderDefinition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)
					|| !normalized.AllowedUnitDefinitionIds.Contains(orderDefinition.Id, StringComparer.OrdinalIgnoreCase)
					|| entry.AircraftOrderLoadout is null || entry.AircraftOrderLoadout.Count > 64
					|| entry.AircraftOrderLoadout.Any(loadout => loadout.Count <= 0
						|| !Catalog.TryGetWeapon(loadout.WeaponId, out _))
					|| entry.AircraftOrderLoadout.Select(loadout => loadout.WeaponId)
						.Distinct(StringComparer.OrdinalIgnoreCase).Count() != entry.AircraftOrderLoadout.Count
					|| !double.IsFinite(entry.AircraftOrderReadyAtSimulationSeconds)
					|| entry.AircraftOrderReadyAtSimulationSeconds <= entry.SimulationSeconds
					|| !string.Equals(entry.RequestFingerprint,
						ComputeAirportAircraftOrderFingerprint(normalized, orderDefinition.Id, entry.Faction,
							entry.AircraftOrderAirportUnitId.Value, entry.AircraftOrderLoadout,
							entry.PricePolicyVersion, entry.PriceCatalogFingerprint), StringComparison.Ordinal))
				{
					reason = "存档机场航空订单缺少有效的玩家阵营、机型、机场、挂载、价格明细或生产时刻。";
					return false;
				}
			Unit loadoutProbe = new() { Id = -1, Definition = orderDefinition, Faction = entry.Faction };
			if (!TrySetLoadout(loadoutProbe, entry.AircraftOrderLoadout, out string loadoutValidationReason))
			{
				reason = "存档机场航空订单的挂载与机型不兼容：" + loadoutValidationReason;
				return false;
			}
			if (!Catalog.UnitCosts.TryBuildUnitLines(orderDefinition, entry.AircraftOrderLoadout,
				out IReadOnlyList<BudgetCostLine> expectedLines, out long expectedTotal, out string orderCostReason)
				|| entry.PricePolicyVersion == Catalog.UnitCosts.PolicyVersion
					&& string.Equals(entry.PriceCatalogFingerprint, Catalog.UnitCosts.Fingerprint, StringComparison.Ordinal)
					&& (expectedTotal != entry.AmountUsd || !CostLinesEqual(expectedLines, entry.Lines)))
			{
				reason = "存档机场航空订单的机型挂载或同版本价格明细无法复核：" + orderCostReason;
				return false;
			}
			BudgetLedgerEntry restoredOrder = CloneLedgerEntry(entry);
			candidate.Ledger.Add(restoredOrder);
			aircraftOrders.Add(restoredOrder.RequestId, restoredOrder);
			candidate.PendingAircraftOrders.Add(restoredOrder.RequestId, restoredOrder);
			continue;
			}
			if (entry.Kind is BudgetLedgerEntryKind.AircraftOrderFulfillment or BudgetLedgerEntryKind.AircraftOrderRefund)
			{
				if (string.IsNullOrWhiteSpace(entry.RelatedRequestId)
					|| !aircraftOrders.TryGetValue(entry.RelatedRequestId, out BudgetLedgerEntry? order)
					|| !aircraftOrderResolutions.TryAdd(order.RequestId, entry)
					|| entry.Faction != order.Faction || entry.AssetValueUsd != 0
					|| entry.Lines.Count != 0 || string.IsNullOrWhiteSpace(entry.RequestFingerprint)
					|| entry.AircraftOrderAirportUnitId != order.AircraftOrderAirportUnitId
					|| !string.Equals(entry.AircraftOrderDefinitionId, order.AircraftOrderDefinitionId, StringComparison.OrdinalIgnoreCase)
					|| !entry.AircraftOrderLoadout.SequenceEqual(order.AircraftOrderLoadout)
					|| entry.AircraftOrderReadyAtSimulationSeconds != order.AircraftOrderReadyAtSimulationSeconds
					|| entry.PricePolicyVersion != order.PricePolicyVersion
					|| !string.Equals(entry.PriceCatalogFingerprint, order.PriceCatalogFingerprint, StringComparison.Ordinal))
				{
					reason = "机场航空订单结算事件与原订单身份、机场、机型或价格指纹不匹配。";
					return false;
				}
				bool fulfilled = entry.Kind == BudgetLedgerEntryKind.AircraftOrderFulfillment;
				if (fulfilled && state.Version < SavedGameState.BudgetDestructionRewardVersion
					&& entry.Units.Count == 1 && entry.Units[0].FrozenAssetValueUsd == 0)
					entry.Units[0].FrozenAssetValueUsd = order.AmountUsd;
				if (entry.AmountUsd != (fulfilled ? 0 : order.AmountUsd)
					|| entry.Units.Count != (fulfilled ? 1 : 0)
					|| entry.Units.Any(unit => unit is null)
					|| !string.Equals(entry.RequestId,
						CreateAircraftOrderResolutionRequestId(order.RequestId, entry.Kind), StringComparison.Ordinal)
					|| !string.Equals(entry.RequestFingerprint,
						(fulfilled ? "aircraft-order-fulfilled|" : "aircraft-order-refund|")
							+ order.RequestFingerprint, StringComparison.Ordinal)
					|| (fulfilled && (entry.SimulationSeconds + 1e-9 < order.AircraftOrderReadyAtSimulationSeconds
						|| entry.Units[0].UnitId <= 0
						|| entry.Units[0].FrozenAssetValueUsd != order.AmountUsd
						|| !string.Equals(entry.Units[0].DefinitionId, order.AircraftOrderDefinitionId, StringComparison.OrdinalIgnoreCase)
						|| !SavedLoadoutMatches(entry.Units[0].InitialLoadout, order.AircraftOrderLoadout)))
					|| (!fulfilled && entry.Units.Count != 0))
				{
					reason = "机场航空订单完成/退款金额、时间、单位快照或幂等身份无效。";
					return false;
				}
				BudgetLedgerEntry restoredResolution = CloneLedgerEntry(entry);
				candidate.Ledger.Add(restoredResolution);
				candidate.PendingAircraftOrders.Remove(order.RequestId);
				if (fulfilled)
					candidate.AccountedUnitIds.Add(entry.Units[0].UnitId);
				continue;
			}
			if (entry.Kind is BudgetLedgerEntryKind.UnitKillReward or BudgetLedgerEntryKind.StrategicTargetReward)
			{
				candidate.Ledger.Add(CloneLedgerEntry(entry));
				continue;
			}
			if (entry.Kind is not (BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.ScenarioGrant))
			{
				reason = "存档预算账本包含不支持的交易类别。";
				return false;
			}
			if (entry.AmountUsd != (entry.Kind == BudgetLedgerEntryKind.Purchase ? entry.AssetValueUsd : 0)
				|| entry.AssetValueUsd <= 0 || entry.Lines.Count == 0 || entry.Units.Count == 0
				|| !TrySumCostLines(entry.Lines, out long lineTotal)
				|| lineTotal != entry.AssetValueUsd)
			{
				reason = "存档预算购买/授予的明细合计不守恒。";
				return false;
			}
			if (!TryRestoreFrozenAssetValues(entry, state.Version, out reason))
				return false;
			foreach (BudgetPurchasedUnitSnapshot unit in entry.Units)
			{
				if (unit == null || unit.UnitId <= 0 || string.IsNullOrWhiteSpace(unit.DefinitionId)
					|| !Catalog.TryGetUnit(unit.DefinitionId, out UnitDefinition definition)
					|| !string.Equals(definition.Id, unit.DefinitionId, StringComparison.OrdinalIgnoreCase)
					|| unit.InitialLoadout == null || unit.FrozenAssetValueUsd <= 0
					|| unit.InitialLoadout.Any(loadout => loadout.Count <= 0 || !Catalog.TryGetWeapon(loadout.WeaponId, out _)))
				{
					reason = "存档预算资产引用了无效单位或挂载。";
					return false;
				}
			}
			if (entry.Kind == BudgetLedgerEntryKind.Purchase && string.IsNullOrWhiteSpace(entry.RequestFingerprint))
			{
				reason = "存档购买记录缺少幂等请求指纹。";
				return false;
			}
			purchases.Add(entry.RequestId, entry);
			BudgetLedgerEntry restoredEntry = CloneLedgerEntry(entry);
			candidate.Ledger.Add(restoredEntry);
			foreach (BudgetPurchasedUnitSnapshot snapshot in restoredEntry.Units)
				candidate.AccountedUnitIds.Add(snapshot.UnitId);
			if (restoredEntry.Kind == BudgetLedgerEntryKind.ScenarioGrant)
				candidate.ScenarioGrantsByRequestId.Add(restoredEntry.RequestId, restoredEntry);
		}
		Dictionary<string, int> ledgerPosition = candidate.Ledger
			.Select((entry, index) => (entry.RequestId, index))
			.ToDictionary(pair => pair.RequestId, pair => pair.index, StringComparer.Ordinal);
		Dictionary<string, BudgetLedgerEntry> cancellationsByResearchRequest = new(StringComparer.Ordinal);
		foreach (BudgetLedgerEntry cancellation in researchCancellations.Values)
		{
			if (!researchTransactions.TryGetValue(cancellation.RelatedRequestId, out BudgetLedgerEntry? research)
				|| research.Faction != cancellation.Faction
				|| ledgerPosition[cancellation.RequestId] <= ledgerPosition[research.RequestId]
				|| FindTechnologyNode(normalized.TechnologyTree!, research.RelatedRequestId) is not BudgetTechnologyNode node
				|| !string.Equals(cancellation.RequestFingerprint,
					CreateTechnologyResearchCancellationFingerprint(normalized, cancellation.Faction,
						research.RequestId, node.Id), StringComparison.Ordinal)
				|| !cancellationsByResearchRequest.TryAdd(research.RequestId, cancellation))
			{
				reason = "存档研发取消与原研发交易、阵营、节点、顺序或幂等指纹不匹配。";
				return false;
			}
		}
		foreach (BudgetLedgerEntry entry in candidate.Ledger.Where(entry => entry.Kind == BudgetLedgerEntryKind.Refund))
		{
			if (!purchases.TryGetValue(entry.RelatedRequestId, out BudgetLedgerEntry? purchase)
				|| purchase.Kind != BudgetLedgerEntryKind.Purchase
				|| entry.AmountUsd != CalculatePreparationRefundAmountUsd(purchase.AmountUsd,
					normalized.PreparationPurchaseRefundPercent)
				|| entry.AmountUsd <= 0
				|| !string.Equals(entry.RequestId, CreateBudgetPurchaseRefundRequestId(purchase.RequestId), StringComparison.Ordinal)
				|| !string.Equals(entry.RelatedRequestId, purchase.RequestId, StringComparison.Ordinal)
				|| entry.Faction != purchase.Faction
				|| entry.PricePolicyVersion != purchase.PricePolicyVersion
				|| !string.Equals(entry.PriceCatalogFingerprint, purchase.PriceCatalogFingerprint, StringComparison.Ordinal)
				|| !string.Equals(entry.RequestFingerprint, "refund|" + purchase.RequestFingerprint, StringComparison.Ordinal)
				|| entry.SimulationSeconds > 1e-9)
			{
				reason = "存档退款与原购买、关卡退款比例、稳定身份、价格指纹或准备阶段时间不一致。";
				return false;
			}
		}
		Dictionary<string, SortedDictionary<int, BudgetScenarioEventResolution>> eventResolutionsById =
			new(StringComparer.Ordinal);
		HashSet<string> declaredEventPurchaseRequestIds = new(StringComparer.Ordinal);
		HashSet<string> declaredEventIncomeRequestIds = new(StringComparer.Ordinal);
		foreach (BudgetScenarioReinforcementEvent authoredEvent in normalized.ReinforcementEvents)
		{
			for (int actionIndex = 0; actionIndex < authoredEvent.Actions.Count; actionIndex++)
			{
				BudgetScenarioEventAction action = authoredEvent.Actions[actionIndex];
				if (action.Kind == BudgetScenarioEventActionKind.AircraftReinforcement
					&& (!candidate.ScenarioGrantsByRequestId.TryGetValue(action.EntryAirportAssetRequestId,
						out BudgetLedgerEntry? airportGrant)
						|| airportGrant.Faction != authoredEvent.Faction || airportGrant.Units.Count != 1
						|| !Catalog.TryGetUnit(airportGrant.Units[0].DefinitionId, out UnitDefinition airportDefinition)
						|| airportDefinition.Kind != UnitKind.Airport))
				{
					reason = $"存档事件 {authoredEvent.Id} 的动作 {actionIndex + 1} 没有可验证的同阵营初始机场授予资产。";
					return false;
				}
				if (action.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
					&& (!candidate.ScenarioGrantsByRequestId.TryGetValue(action.TargetAssetRequestId,
						out BudgetLedgerEntry? targetGrant)
						|| targetGrant.Faction != authoredEvent.Faction || targetGrant.Units.Count != 1
						|| !Catalog.TryGetUnit(targetGrant.Units[0].DefinitionId, out UnitDefinition targetDefinition)
						|| targetDefinition.MaxSpeedKph <= 0.05
						|| (action.MissionTaskKind == UnitMissionTaskKind.PatrolWithinArea
							&& targetDefinition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))))
				{
					reason = $"存档 AI 任务事件 {authoredEvent.Id} 的动作 {actionIndex + 1} 没有可验证的同阵营可机动初始单位。";
					return false;
				}
				if (action.Kind == BudgetScenarioEventActionKind.AircraftReinforcement)
					for (int occurrenceIndex = 1; occurrenceIndex <= authoredEvent.MaximumOccurrences; occurrenceIndex++)
					{
						string requestId = GetScenarioReinforcementActionPurchaseRequestId(authoredEvent.Id,
							occurrenceIndex, actionIndex, authoredEvent.Actions.Count);
						if (!declaredEventPurchaseRequestIds.Add(requestId))
						{
							reason = "存档的增援事件生成了重复购买请求身份。";
							return false;
						}
					}
				if (action.Kind == BudgetScenarioEventActionKind.GrantBudgetIncome)
					for (int occurrenceIndex = 1; occurrenceIndex <= authoredEvent.MaximumOccurrences; occurrenceIndex++)
					{
						string requestId = GetScenarioBudgetIncomeRequestId(authoredEvent.Id,
							occurrenceIndex, actionIndex);
						if (!declaredEventIncomeRequestIds.Add(requestId))
						{
							reason = "存档的收入事件生成了重复交易请求身份。";
							return false;
						}
					}
			}
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
				&& !candidate.ScenarioGrantsByRequestId.ContainsKey(authoredEvent.TriggerAssetRequestId))
			{
				reason = $"存档增援事件 {authoredEvent.Id} 的触发目标没有初始授予账本记录。";
				return false;
			}
			if (!string.IsNullOrWhiteSpace(authoredEvent.CancelIfAssetDestroyedRequestId)
				&& !candidate.ScenarioGrantsByRequestId.ContainsKey(authoredEvent.CancelIfAssetDestroyedRequestId))
			{
				reason = $"存档增援事件 {authoredEvent.Id} 的取消目标没有初始授予账本记录。";
				return false;
			}
		}

		foreach (BudgetScenarioEventResolution resolution in saved.ReinforcementEventResolutions)
		{
			BudgetScenarioReinforcementEvent? authoredEvent = normalized.ReinforcementEvents
				.SingleOrDefault(item => string.Equals(item.Id, resolution?.EventId, StringComparison.Ordinal));
			if (resolution is null || authoredEvent is null
				|| resolution.OccurrenceIndex < 1 || resolution.OccurrenceIndex > authoredEvent.MaximumOccurrences
				|| !Enum.IsDefined(typeof(BudgetScenarioEventResolutionStatus), resolution.Status)
				|| !double.IsFinite(resolution.ResolvedAtSimulationSeconds)
				|| resolution.ResolvedAtSimulationSeconds > state.ElapsedSimulationSeconds + 1e-6
				|| (resolution.Result?.Length ?? 0) > 8192
				|| resolution.ResolvedAtSimulationSeconds < 0.0
				|| (resolution.Status != BudgetScenarioEventResolutionStatus.Completed
					&& string.IsNullOrWhiteSpace(resolution.Result))
				|| (resolution.Status == BudgetScenarioEventResolutionStatus.Cancelled
					&& string.IsNullOrWhiteSpace(authoredEvent.CancelIfAssetDestroyedRequestId))
				|| (resolution.Status == BudgetScenarioEventResolutionStatus.PrerequisiteFailed
					&& authoredEvent.TriggerKind != BudgetScenarioReinforcementTriggerKind.EventCompleted))
			{
				reason = "存档增援事件结果包含未知事件、重复身份、无效状态或仿真时间。";
				return false;
			}
			if (!BudgetMatchScenarioFactory.AreResolutionActionResultsValid(authoredEvent, resolution))
			{
				reason = $"存档事件 {authoredEvent.Id} 的动作结果与事件状态不一致：eventStatus={resolution.Status}; actionCount={authoredEvent.Actions.Count}; results=[{string.Join(",", resolution.ActionResults?.Select(item => $"{item.ActionIndex}:{item.Status}:{item.Result.Length}") ?? Array.Empty<string>())}].";
				return false;
			}
			if (!eventResolutionsById.TryGetValue(authoredEvent.Id,
				out SortedDictionary<int, BudgetScenarioEventResolution>? eventResolutions))
			{
				eventResolutions = new SortedDictionary<int, BudgetScenarioEventResolution>();
				eventResolutionsById.Add(authoredEvent.Id, eventResolutions);
			}
			if (!eventResolutions.TryAdd(resolution.OccurrenceIndex, resolution))
			{
				reason = "存档增援事件出现重复的 occurrence 身份。";
				return false;
			}
		}

		foreach (BudgetScenarioReinforcementEvent authoredEvent in normalized.ReinforcementEvents)
		{
			eventResolutionsById.TryGetValue(authoredEvent.Id,
				out SortedDictionary<int, BudgetScenarioEventResolution>? eventResolutions);
			int resolutionCount = eventResolutions?.Count ?? 0;
			for (int occurrenceIndex = 1; occurrenceIndex <= resolutionCount; occurrenceIndex++)
			{
				if (eventResolutions is null || !eventResolutions.TryGetValue(occurrenceIndex,
					out BudgetScenarioEventResolution? resolution))
				{
					reason = $"存档增援事件 {authoredEvent.Id} 的 occurrence 序号不连续。";
					return false;
				}
				BudgetScenarioEventResolution? previous = occurrenceIndex > 1
					? eventResolutions[occurrenceIndex - 1]
					: null;
				if (previous is not null && (previous.Status is BudgetScenarioEventResolutionStatus.Cancelled
					or BudgetScenarioEventResolutionStatus.PrerequisiteFailed
					|| (previous.Status == BudgetScenarioEventResolutionStatus.Failed && !authoredEvent.ContinueAfterFailure)))
				{
					reason = $"存档增援事件 {authoredEvent.Id} 在终止/取消后仍包含后续执行。";
					return false;
				}
				double earliestResolutionTime = previous is not null
					? previous.ResolvedAtSimulationSeconds
						+ (resolution.Status == BudgetScenarioEventResolutionStatus.Cancelled
							? 0.0 : authoredEvent.RepeatIntervalSeconds)
					: authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.SimulationTime
						&& resolution.Status != BudgetScenarioEventResolutionStatus.Cancelled
						? authoredEvent.TriggerAtSimulationSeconds
						: 0.0;
				if (resolution.ResolvedAtSimulationSeconds < earliestResolutionTime - 1e-9)
				{
					reason = $"存档增援事件 {authoredEvent.Id} 的执行时间早于触发/重复间隔。";
					return false;
				}

				for (int actionIndex = 0; actionIndex < authoredEvent.Actions.Count; actionIndex++)
				{
					BudgetScenarioEventAction action = authoredEvent.Actions[actionIndex];
					bool actionCompleted = resolution.ActionResults.Count > actionIndex
						&& resolution.ActionResults[actionIndex].Status == BudgetScenarioEventActionResultStatus.Completed;
					if (action.Kind == BudgetScenarioEventActionKind.AircraftReinforcement)
					{
						string purchaseRequestId = GetScenarioReinforcementActionPurchaseRequestId(authoredEvent.Id,
							occurrenceIndex, actionIndex, authoredEvent.Actions.Count);
						BudgetLedgerEntry? reinforcementPurchase = purchases.GetValueOrDefault(purchaseRequestId);
						if (actionCompleted
							? reinforcementPurchase is null || reinforcementPurchase.Faction != authoredEvent.Faction
								|| reinforcementPurchase.Units.Count != 1
								|| !string.Equals(reinforcementPurchase.Units[0].DefinitionId,
									action.AircraftDefinitionId, StringComparison.OrdinalIgnoreCase)
							: reinforcementPurchase is not null)
						{
							reason = "存档增援事件结果与对应动作的已提交购买账本不一致。";
							return false;
						}
					}
				else if (action.Kind == BudgetScenarioEventActionKind.GrantBudgetIncome)
				{
					string incomeRequestId = GetScenarioBudgetIncomeRequestId(authoredEvent.Id,
						occurrenceIndex, actionIndex);
					incomeTransactions.TryGetValue(incomeRequestId, out BudgetLedgerEntry? income);
					bool validIncome = income is not null
						&& income.Faction == action.BudgetIncomeFaction
						&& income.AmountUsd == action.BudgetIncomeAmountUsd
						&& income.AssetValueUsd == 0 && income.Lines.Count == 0 && income.Units.Count == 0
						&& string.Equals(income.RelatedRequestId,
							GetScenarioBudgetIncomeRelatedRequestId(authoredEvent.Id, occurrenceIndex, actionIndex),
							StringComparison.Ordinal)
						&& string.Equals(income.RequestFingerprint,
							GetScenarioBudgetIncomeFingerprint(authoredEvent.Id, occurrenceIndex, actionIndex,
								action.BudgetIncomeFaction, action.BudgetIncomeAmountUsd), StringComparison.Ordinal)
						&& Math.Abs(income.SimulationSeconds - resolution.ResolvedAtSimulationSeconds) <= 1e-6;
					if (actionCompleted ? !validIncome : income is not null)
					{
						reason = "存档收入事件结果与对应的幂等收入账本不一致。";
						return false;
					}
					}
				}
				if (!candidate.ReinforcementEventResolutionsByEventId.TryGetValue(authoredEvent.Id,
					out List<BudgetScenarioEventResolution>? candidateResolutions))
				{
					candidateResolutions = new List<BudgetScenarioEventResolution>();
					candidate.ReinforcementEventResolutionsByEventId.Add(authoredEvent.Id, candidateResolutions);
				}
				candidateResolutions.Add(CloneReinforcementEventResolution(resolution));
			}
			for (int occurrenceIndex = 1; occurrenceIndex <= authoredEvent.MaximumOccurrences; occurrenceIndex++)
				for (int actionIndex = 0; actionIndex < authoredEvent.Actions.Count; actionIndex++)
				{
					BudgetScenarioEventAction action = authoredEvent.Actions[actionIndex];
					bool hasCompletedResolution = eventResolutions is not null
						&& eventResolutions.TryGetValue(occurrenceIndex, out BudgetScenarioEventResolution? resolution)
						&& resolution is not null && resolution.ActionResults is not null
						&& resolution.ActionResults.Count > actionIndex
						&& resolution.ActionResults[actionIndex].Status == BudgetScenarioEventActionResultStatus.Completed;
					if (action.Kind == BudgetScenarioEventActionKind.AircraftReinforcement)
					{
						string purchaseRequestId = GetScenarioReinforcementActionPurchaseRequestId(authoredEvent.Id,
							occurrenceIndex, actionIndex, authoredEvent.Actions.Count);
						bool hasPurchase = purchases.ContainsKey(purchaseRequestId);
						if (hasPurchase != hasCompletedResolution)
						{
							reason = $"存档事件 {authoredEvent.Id} 第 {occurrenceIndex} 次的动作 {actionIndex + 1} 购买与执行结果必须成对存在。";
							return false;
						}
					}
					else if (action.Kind == BudgetScenarioEventActionKind.GrantBudgetIncome)
					{
						string incomeRequestId = GetScenarioBudgetIncomeRequestId(authoredEvent.Id,
							occurrenceIndex, actionIndex);
						bool hasIncome = incomeTransactions.ContainsKey(incomeRequestId);
						if (hasIncome != hasCompletedResolution)
						{
							reason = $"存档事件 {authoredEvent.Id} 第 {occurrenceIndex} 次的动作 {actionIndex + 1} 收入与执行结果必须成对存在。";
							return false;
						}
					}
				}
		}
		foreach (BudgetScenarioReinforcementEvent authoredEvent in normalized.ReinforcementEvents
			.Where(item => item.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted))
		{
			if (!eventResolutionsById.TryGetValue(authoredEvent.Id,
				out SortedDictionary<int, BudgetScenarioEventResolution>? eventResolutions)
				|| eventResolutions.Count == 0
				|| eventResolutions[1].Status == BudgetScenarioEventResolutionStatus.Cancelled)
				continue;

			if (!candidate.ScenarioEventsById.TryGetValue(authoredEvent.TriggerEventId,
				out BudgetScenarioReinforcementEvent? triggerEvent)
				|| !eventResolutionsById.TryGetValue(triggerEvent.Id,
					out SortedDictionary<int, BudgetScenarioEventResolution>? triggerResolutions)
				|| triggerResolutions.Count == 0)
			{
				reason = $"存档事件 {authoredEvent.Id} 已执行，但没有可验证的前置事件结果。";
				return false;
			}

			BudgetScenarioEventResolution firstResolution = eventResolutions[1];
			BudgetScenarioEventResolution? successfulTrigger = triggerResolutions.Values
				.FirstOrDefault(resolution => resolution.Status == BudgetScenarioEventResolutionStatus.Completed);
			if (firstResolution.Status == BudgetScenarioEventResolutionStatus.PrerequisiteFailed)
			{
				if (successfulTrigger is not null
					|| !IsScenarioReinforcementEventTerminal(triggerEvent, triggerResolutions.Values.ToArray())
					|| triggerResolutions.Values.Last().ResolvedAtSimulationSeconds
						>= firstResolution.ResolvedAtSimulationSeconds - 1e-9)
				{
					reason = $"存档事件 {authoredEvent.Id} 声称前置事件失敗，但该依赖尚未终止或已有成功结果。";
					return false;
				}
			}
			else if (successfulTrigger is null
				|| firstResolution.ResolvedAtSimulationSeconds
					<= successfulTrigger.ResolvedAtSimulationSeconds + 1e-9)
			{
				reason = $"存档事件 {authoredEvent.Id} 的执行时间不晚于其前置事件成功时间。";
				return false;
			}
		}
		if (candidate.Ledger.Any(entry => entry.RequestId.StartsWith("scenario-reinforcement.", StringComparison.Ordinal)
			&& !declaredEventPurchaseRequestIds.Contains(entry.RequestId)))
		{
			reason = "存档账本包含无法对应到当前版本关卡事件的增援交易。";
			return false;
		}
		if (candidate.Ledger.Any(entry => entry.Kind == BudgetLedgerEntryKind.Income
			&& !declaredEventIncomeRequestIds.Contains(entry.RequestId)))
		{
			reason = "存档账本包含无法对应到当前版本关卡事件的收入交易。";
			return false;
		}
		if (!BudgetMatchScenarioFactory.TryValidateMissionObjectiveAssetReferences(normalized.MissionObjectiveSets,
			candidate.Ledger, out reason))
			return false;
		Dictionary<int, SavedUnitState> savedUnitsById = new();
		foreach (SavedUnitState savedUnit in savedUnits)
		{
			if (savedUnit == null || savedUnit.Id <= 0 || !savedUnitsById.TryAdd(savedUnit.Id, savedUnit))
			{
				reason = "预算存档包含重复或无效的单位编号。";
				return false;
			}
		}
		foreach (SavedUnitState savedUnit in savedUnitsById.Values)
		{
			if (string.IsNullOrWhiteSpace(savedUnit.AircraftProductionOrderRequestId))
				continue;
			if (!aircraftOrders.TryGetValue(savedUnit.AircraftProductionOrderRequestId,
				out BudgetLedgerEntry? linkedOrder)
				|| !aircraftOrderResolutions.TryGetValue(linkedOrder.RequestId,
					out BudgetLedgerEntry? linkedResolution)
				|| linkedResolution.Kind != BudgetLedgerEntryKind.AircraftOrderFulfillment
				|| linkedResolution.Units.Count != 1 || linkedResolution.Units[0].UnitId != savedUnit.Id)
			{
				reason = "存档飞机引用了不存在、未完成或不匹配的机场生产订单。";
				return false;
			}
		}
		foreach ((string orderId, BudgetLedgerEntry resolution) in aircraftOrderResolutions)
		{
			bool hasLinkedLiveEntity = savedUnitsById.TryGetValue(resolution.Units.SingleOrDefault()?.UnitId ?? 0,
				out SavedUnitState? savedAircraft);
			if (resolution.Kind == BudgetLedgerEntryKind.AircraftOrderFulfillment
				&& hasLinkedLiveEntity
				&& !string.Equals(savedAircraft!.AircraftProductionOrderRequestId, orderId, StringComparison.Ordinal))
			{
				reason = "已完成机场订单的飞机实体缺少一致的生产订单关联。";
				return false;
			}
			if (resolution.Kind == BudgetLedgerEntryKind.AircraftOrderRefund
				&& savedUnitsById.Values.Any(unit => string.Equals(unit.AircraftProductionOrderRequestId,
					orderId, StringComparison.Ordinal)))
			{
				reason = "已退款机场订单不能仍关联到飞机实体。";
				return false;
			}
		}
		if (state.Version < BudgetDestroyedUnitTombstoneSaveVersion)
		{
			// Legacy budget saves removed destroyed entities without retaining their IDs.
			// Only the pre-v89 schema may infer those tombstones from non-refunded ledger entries.
			foreach (BudgetLedgerEntry entry in candidate.Ledger.Where(entry => entry.Kind != BudgetLedgerEntryKind.Refund
				&& (entry.Kind != BudgetLedgerEntryKind.Purchase || !refundedPurchaseIds.Contains(entry.RequestId))))
			{
				foreach (BudgetPurchasedUnitSnapshot snapshot in entry.Units)
				{
					if (!savedUnitsById.ContainsKey(snapshot.UnitId))
						candidate.DestroyedUnitIds.Add(snapshot.UnitId);
				}
			}
		}
		HashSet<int> accountedUnitIds = new();
		foreach (BudgetLedgerEntry entry in candidate.Ledger.Where(entry => entry.Kind != BudgetLedgerEntryKind.Refund
			&& (entry.Kind != BudgetLedgerEntryKind.Purchase || !refundedPurchaseIds.Contains(entry.RequestId))))
		{
			foreach (BudgetPurchasedUnitSnapshot snapshot in entry.Units)
			{
				bool hasSavedUnit = savedUnitsById.TryGetValue(snapshot.UnitId, out SavedUnitState? savedUnit);
				if (!accountedUnitIds.Add(snapshot.UnitId)
					|| (!hasSavedUnit && !candidate.DestroyedUnitIds.Contains(snapshot.UnitId))
					|| (hasSavedUnit && (!string.Equals(savedUnit!.DefinitionId, snapshot.DefinitionId, StringComparison.OrdinalIgnoreCase)
						|| savedUnit.Faction != entry.Faction
						|| !SavedLoadoutEquals(savedUnit, snapshot.InitialLoadout))))
				{
					reason = "预算存档账本与当前保存的单位/挂载状态不一致。";
					return false;
				}
			}
		}
		if (candidate.DestroyedUnitIds.Any(unitId => !accountedUnitIds.Contains(unitId)
			|| (savedUnitsById.TryGetValue(unitId, out SavedUnitState? savedUnit) && savedUnit.IsAlive)))
		{
			reason = "存档的已毁损单位记录与预算账本或实体存活状态不一致。";
			return false;
		}
		foreach (BudgetScenarioReinforcementEvent authoredEvent in normalized.ReinforcementEvents)
		{
			if (!eventResolutionsById.TryGetValue(authoredEvent.Id,
				out SortedDictionary<int, BudgetScenarioEventResolution>? eventResolutions)
				|| eventResolutions.Count == 0)
				continue;
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
				&& !IsSavedScenarioGrantDestroyed(authoredEvent.TriggerAssetRequestId,
					candidate.ScenarioGrantsByRequestId, savedUnitsById))
			{
				reason = $"存档增援事件 {authoredEvent.Id} 已触发，但对应初始资产仍存活。";
				return false;
			}
			if (eventResolutions.Values.Any(resolution => resolution.Status == BudgetScenarioEventResolutionStatus.Cancelled)
				&& !IsSavedScenarioGrantDestroyed(authoredEvent.CancelIfAssetDestroyedRequestId,
					candidate.ScenarioGrantsByRequestId, savedUnitsById))
			{
				reason = $"存档增援事件 {authoredEvent.Id} 已取消，但取消条件资产仍存活。";
				return false;
			}
		}
		foreach (BudgetLedgerEntry assetEntry in candidate.Ledger)
		{
			if (assetEntry.Kind == BudgetLedgerEntryKind.Purchase
				&& refundedPurchaseIds.Contains(assetEntry.RequestId))
				continue;
			if (!IndexBudgetAssetEntry(candidate, assetEntry))
			{
				reason = "存档预算资产的单位身份重复，无法建立唯一冻结价值/来源索引。";
				return false;
			}
		}
		if (!TryValidateBudgetRewardLedger(state, candidate, out reason))
			return false;
		if (!TryRestoreBudgetTechnologyState(state, saved, candidate, out reason))
			return false;
		foreach (Faction faction in Enum.GetValues(typeof(Faction)).Cast<Faction>())
		{
			try
			{
				if (ComputeBalance(normalized, candidate.Ledger, faction) < 0)
				{
					reason = "存档预算账本导致账户余额为负。";
					return false;
				}
			}
			catch (OverflowException)
			{
				reason = "存档预算账本金额溢出。";
				return false;
			}
		}
		prepared = candidate;
		reason = string.Empty;
		return true;
	}

	private static bool IsSavedScenarioGrantDestroyed(string requestId,
		IReadOnlyDictionary<string, BudgetLedgerEntry> scenarioGrantsByRequestId,
		IReadOnlyDictionary<int, SavedUnitState> savedUnitsById)
	{
		if (string.IsNullOrWhiteSpace(requestId)
			|| !scenarioGrantsByRequestId.TryGetValue(requestId, out BudgetLedgerEntry? grant)
			|| grant.Units.Count == 0)
			return false;
		return grant.Units.All(unit => !savedUnitsById.TryGetValue(unit.UnitId, out SavedUnitState? savedUnit)
			|| !savedUnit.IsAlive);
	}

	private bool TryValidatePurchaseUnitsForRefund(BudgetLedgerEntry purchase, out Unit[] units, out string reason)
	{
		units = Array.Empty<Unit>();
		List<Unit> resolved = new(purchase.Units.Count);
		foreach (BudgetPurchasedUnitSnapshot snapshot in purchase.Units)
		{
			Unit? unit = GetUnit(snapshot.UnitId);
			if (unit == null || !unit.IsAlive
				|| !string.Equals(unit.Definition.Id, snapshot.DefinitionId, StringComparison.OrdinalIgnoreCase)
				|| unit.HitPoints < unit.MaxHitPoints - 1e-9
				|| Projectiles.Any(projectile => projectile.SourceUnitId == unit.Id)
				|| !LoadoutEquals(unit, snapshot.InitialLoadout))
			{
				reason = "购买资产已受损、已使用或不存在，不能退款。";
				return false;
			}
			resolved.Add(unit);
		}
		units = resolved.ToArray();
		reason = string.Empty;
		return units.Length > 0;
	}

	private bool IsWithinLegalTerrain(UnitDefinition definition, double xKm, double yKm, out string reason)
	{
		if (IsNavalDefinition(definition) && !IsNavigableWater(xKm, yKm))
		{
			reason = "舰艇和潜艇只能部署在可通行水域。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private bool IsValidBudgetDeploymentPoint(Faction faction, double xKm, double yKm, out string reason)
	{
		if (!Enum.IsDefined(typeof(Faction), faction))
		{
		reason = "预算部署阵营无效。";
			return false;
		}
		if (!double.IsFinite(xKm) || !double.IsFinite(yKm) || xKm < 0.0 || yKm < 0.0
			|| xKm > MapWidthKm || yKm > MapHeightKm)
		{
			reason = "预算部署坐标必须位于当前地图边界内。";
			return false;
		}
		if (_budgetMatchState == null || !_budgetMatchState.Rules.DeploymentZones.Any(zone => zone.Faction == faction
			&& xKm >= zone.MinimumXKm && xKm <= zone.MaximumXKm
			&& yKm >= zone.MinimumYKm && yKm <= zone.MaximumYKm))
		{
			reason = "该阵营在此坐标没有合法部署区。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private bool TryBuildAirDefenseBatteryDeploymentPlan(
		AirDefenseBatteryTemplate template,
		Faction faction,
		double centerXKm,
		double centerYKm,
		bool allowTechnologyBattlePurchase,
		out List<AirDefenseBatteryDeploymentItem> plan,
		out string reason)
	{
		plan = new List<AirDefenseBatteryDeploymentItem>();
		if (template == null || string.IsNullOrWhiteSpace(template.Id) || template.Components == null
			|| template.Components.Count == 0 || !double.IsFinite(centerXKm) || !double.IsFinite(centerYKm))
		{
			reason = "防空编组模板或部署坐标无效。";
			return false;
		}
		if (HasBudgetMatch && !IsValidBudgetDeploymentPoint(faction, centerXKm, centerYKm, out reason))
			return false;

		int totalCount = 0;
		List<(AirDefenseBatteryComponent Component, UnitDefinition Definition)> components = new(template.Components.Count);
		foreach (AirDefenseBatteryComponent component in template.Components)
		{
			if (component == null || component.Count <= 0 || component.Count > 64
				|| !double.IsFinite(component.DeploymentRadiusKm) || component.DeploymentRadiusKm < 0.0
				|| !Catalog.TryGetUnit(component.UnitDefinitionId, out UnitDefinition definition))
			{
				reason = "防空编组包含无效组件、部署范围或数量。";
				return false;
			}
			if (definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter)
			{
				reason = "防空编组不能在地图坐标生成航空单位；航空增援必须通过机场订单进入战场。";
				return false;
			}
			if (!CanDeploy(definition, faction, allowScenarioReinforcement: false, out reason,
				allowTechnologyBattlePurchase))
				return false;
			if (!IsTechnologyLoadoutUnlocked(faction, definition.Id,
				definition.DefaultLoadout ?? Array.Empty<LoadoutEntry>(), out reason))
				return false;
			if (IsNavalDefinition(definition))
			{
				reason = "防空编组不能包含舰艇或潜艇。";
				return false;
			}
			if (HasBudgetMatch && (_budgetMatchState == null
				|| !_budgetMatchState.Rules.AllowedUnitDefinitionIds.Contains(definition.Id, StringComparer.OrdinalIgnoreCase)))
			{
				reason = $"关卡不允许购买防空编组组件：{definition.Name}。";
				return false;
			}
			try
			{
				totalCount = checked(totalCount + component.Count);
			}
			catch (OverflowException)
			{
				reason = "防空编组规模超出安全部署范围。";
				return false;
			}
			components.Add((component, definition));
		}
		if (totalCount <= 0 || totalCount > 192)
		{
			reason = "防空编组规模超出安全部署范围。";
			return false;
		}

		int ordinal = 0;
		foreach ((AirDefenseBatteryComponent component, UnitDefinition definition) in components)
		{
			for (int slot = 0; slot < component.Count; slot++)
			{
				double angle = Math.PI * 2.0 * ordinal / totalCount;
				double radius = Math.Max(1.5, component.DeploymentRadiusKm) + (slot % 3) * 1.4;
				double xKm = centerXKm + Math.Cos(angle) * radius;
				double yKm = centerYKm + Math.Sin(angle) * radius;
				if (!double.IsFinite(xKm) || !double.IsFinite(yKm) || xKm < 0.0 || yKm < 0.0
					|| xKm > MapWidthKm || yKm > MapHeightKm)
				{
					reason = "防空编组展开后有组件超出地图边界。";
					plan.Clear();
					return false;
				}
				if (HasBudgetMatch && !IsValidBudgetDeploymentPoint(faction, xKm, yKm, out reason))
				{
					reason = "防空编组展开后有组件超出本阵营合法部署区。";
					plan.Clear();
					return false;
				}
			if (!IsWithinLegalTerrain(definition, xKm, yKm, out reason))
				{
					plan.Clear();
					return false;
				}
				plan.Add(new AirDefenseBatteryDeploymentItem(definition, xKm, yKm));
				ordinal++;
			}
		}
		reason = string.Empty;
		return true;
	}

	private bool TryValidateBudgetRules(BudgetMatchRules rules, SimulationContentCatalog catalog,
		double mapWidthKm, double mapHeightKm, bool requireEveryEventObjectiveToHaveAction,
		out BudgetMatchRules normalized, out string reason)
	{
		normalized = new BudgetMatchRules();
		if (string.IsNullOrWhiteSpace(rules.ScenarioId) || rules.ScenarioId.Length > 128
			|| string.IsNullOrWhiteSpace(rules.ScenarioName) || rules.ScenarioName.Length > 256
			|| (rules.ScenarioBriefing?.Length ?? 0) > 1000 || (rules.PlayerObjective?.Length ?? 0) > 1000
			|| rules.ScenarioVersion <= 0 || !Enum.IsDefined(typeof(Faction), rules.PlayerFaction)
			|| (string.IsNullOrEmpty(rules.ScenarioPackageVersion) != string.IsNullOrEmpty(rules.ScenarioPackageContentSha256))
			|| (!string.IsNullOrEmpty(rules.ScenarioPackageVersion)
				&& (!BudgetScenarioLibrary.IsValidVersion(rules.ScenarioPackageVersion)
					|| !BudgetScenarioLibrary.IsSha256(rules.ScenarioPackageContentSha256)))
			)
		{
			reason = "预算关卡身份或包身份字段无效。";
			return false;
		}
		if (rules.DefenderInitialBudgetUsd < 0 || rules.AttackerInitialBudgetUsd < 0
			|| rules.DefenderInitialBudgetUsd > 1_000_000_000_000L || rules.AttackerInitialBudgetUsd > 1_000_000_000_000L)
		{
			reason = "预算关卡初始预算必须在0至1万亿美元范围内。";
			return false;
		}
		if (rules.PreparationPurchaseRefundPercent < 0 || rules.PreparationPurchaseRefundPercent > 100)
		{
			reason = "预算关卡战前购买退款比例必须在0至100之间。";
			return false;
		}
		if (!catalog.UnitCosts.IsCompatibleFingerprint(rules.PricePolicyVersion, rules.PriceCatalogFingerprint))
		{
			reason = $"预算关卡价格目录指纹不兼容（policy={rules.PricePolicyVersion}）。";
			return false;
		}
		if (!Enum.IsDefined(typeof(BudgetScenarioDifficulty), rules.RecommendedDifficulty))
		{
			reason = "预算关卡作者推荐难度值无效。";
			return false;
		}
		string[] allowed = (rules.AllowedUnitDefinitionIds ?? new List<string>())
			.Where(id => !string.IsNullOrWhiteSpace(id))
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
			.ToArray();
		if (allowed.Length == 0 || allowed.Any(id => !catalog.TryGetUnit(id, out _)))
		{
			reason = "预算关卡必须引用当前目录中的一个或多个可购买单位。";
			return false;
		}
		if (!TryNormalizeBudgetTechnologyTree(rules.TechnologyTree, catalog, allowed,
			out BudgetTechnologyTreeRules? technologyTree, out reason))
			return false;
		BudgetDeploymentZone[] zones = (rules.DeploymentZones ?? new List<BudgetDeploymentZone>())
			.Where(zone => zone != null)
			.Select(CloneZone)
			.ToArray();
		if (!Enum.GetValues(typeof(Faction)).Cast<Faction>().All(faction => zones.Any(zone => zone.Faction == faction))
			|| zones.Any(zone => !Enum.IsDefined(typeof(Faction), zone.Faction)
				|| !double.IsFinite(zone.MinimumXKm) || !double.IsFinite(zone.MaximumXKm)
				|| !double.IsFinite(zone.MinimumYKm) || !double.IsFinite(zone.MaximumYKm)
				|| zone.MinimumXKm < 0 || zone.MinimumYKm < 0
				|| zone.MinimumXKm > zone.MaximumXKm || zone.MinimumYKm > zone.MaximumYKm
				|| zone.MaximumXKm > mapWidthKm || zone.MaximumYKm > mapHeightKm))
		{
			reason = "预算关卡必须为双方提供位于地图边界内的合法部署区。";
			return false;
		}
		if (!BudgetMatchScenarioFactory.TryNormalizeMissionObjectiveSets(rules.MissionObjectiveSets,
			out List<BudgetScenarioObjectiveSet> objectives, out reason))
			return false;
		if (rules.TechnologyTree is null
			&& objectives.SelectMany(set => set.Conditions).Any(objective => objective.TargetRewardUsd > 0))
		{
			reason = "一次性战略目标资金奖励仅支持启用科技树的实时预算战局。";
			return false;
		}
		if (!BudgetMatchScenarioFactory.TryNormalizeReinforcementEvents(rules.ReinforcementEvents,
			catalog, allowed, rules.PlayerFaction, mapWidthKm, mapHeightKm,
			out List<BudgetScenarioReinforcementEvent> reinforcementEvents, out reason))
			return false;
		if (!BudgetMatchScenarioFactory.TryValidateMissionObjectiveEventReferences(
			objectives, reinforcementEvents, rules.PlayerFaction,
			requireEveryEventObjectiveToHaveAction, out reason))
			return false;
		normalized = new BudgetMatchRules
		{
			ScenarioId = rules.ScenarioId.Trim(),
			ScenarioName = rules.ScenarioName.Trim(),
			ScenarioBriefing = rules.ScenarioBriefing?.Trim() ?? string.Empty,
			PlayerObjective = rules.PlayerObjective?.Trim() ?? string.Empty,
			ScenarioVersion = rules.ScenarioVersion,
			ScenarioPackageVersion = rules.ScenarioPackageVersion ?? string.Empty,
			ScenarioPackageContentSha256 = rules.ScenarioPackageContentSha256 ?? string.Empty,
			PlayerFaction = rules.PlayerFaction,
			RecommendedDifficulty = rules.RecommendedDifficulty,
			DefenderInitialBudgetUsd = rules.DefenderInitialBudgetUsd,
			AttackerInitialBudgetUsd = rules.AttackerInitialBudgetUsd,
			PreparationPurchaseRefundPercent = rules.PreparationPurchaseRefundPercent,
			PricePolicyVersion = catalog.UnitCosts.PolicyVersion,
			PriceCatalogFingerprint = catalog.UnitCosts.Fingerprint,
			AllowedUnitDefinitionIds = allowed.ToList(),
			DeploymentZones = zones.ToList(),
			MissionObjectiveSets = objectives,
			ReinforcementEvents = reinforcementEvents,
			TechnologyTree = technologyTree
		};
		reason = string.Empty;
		return true;
	}

	private BudgetLedgerEntry CreateBudgetLedgerEntry(string requestId, BudgetLedgerEntryKind kind,
		Faction faction, long amountUsd, long assetValueUsd, IReadOnlyList<BudgetCostLine> lines,
		IReadOnlyList<BudgetPurchasedUnitSnapshot> units, string requestFingerprint) => new()
	{
		RequestId = requestId,
		Kind = kind,
		Faction = faction,
		AmountUsd = amountUsd,
		AssetValueUsd = assetValueUsd,
		PricePolicyVersion = Catalog.UnitCosts.PolicyVersion,
		PriceCatalogFingerprint = Catalog.UnitCosts.Fingerprint,
		RequestFingerprint = requestFingerprint,
		SimulationSeconds = ElapsedSimulationSeconds,
		Lines = lines.Select(CloneLine).ToList(),
		Units = units.Select(ClonePurchasedUnit).ToList()
	};

	private BudgetPurchasedUnitSnapshot CreatePurchasedUnitSnapshot(Unit unit, long? frozenAssetValueUsd = null)
	{
		List<LoadoutEntry> loadout = unit.Loadout.Where(mounted => mounted.InitialCount > 0)
			.Select(mounted => new LoadoutEntry(mounted.Definition.Id, mounted.InitialCount))
			.OrderBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase)
			.ToList();
		long frozenValue;
		if (frozenAssetValueUsd is long authoredValue)
		{
			if (authoredValue <= 0 || authoredValue > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd)
				throw new InvalidOperationException("单位实例的作者冻结价值超出安全范围。" );
			frozenValue = authoredValue;
		}
		else if (!Catalog.UnitCosts.TryBuildUnitLines(unit.Definition, loadout,
			out _, out frozenValue, out string costReason) || frozenValue <= 0)
		{
			throw new InvalidOperationException("单位实例缺少有效的冻结采购/授予价值：" + costReason);
		}
		return new BudgetPurchasedUnitSnapshot
		{
			UnitId = unit.Id,
			DefinitionId = unit.Definition.Id,
			InitialLoadout = loadout,
			FrozenAssetValueUsd = frozenValue
		};
	}

	private static bool LoadoutEquals(Unit unit, IReadOnlyList<LoadoutEntry> expected)
	{
		var actual = unit.Loadout.Where(mounted => mounted.InitialCount > 0)
			.ToDictionary(mounted => mounted.Definition.Id, mounted => mounted.RemainingCount, StringComparer.OrdinalIgnoreCase);
		foreach (LoadoutEntry entry in expected)
		{
			if (!actual.TryGetValue(entry.WeaponId, out int count) || count != entry.Count)
				return false;
		}
		return actual.Count == expected.Count;
	}

	private static bool SavedLoadoutEquals(SavedUnitState savedUnit, IReadOnlyList<LoadoutEntry> expected)
	{
		Dictionary<string, int> actual = (savedUnit.Loadout ?? new List<SavedMountedWeaponState>())
			.Where(mounted => mounted.InitialCount > 0)
			.GroupBy(mounted => mounted.WeaponId, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(group => group.Key, group => group.Sum(mounted => mounted.InitialCount), StringComparer.OrdinalIgnoreCase);
		if (actual.Count != expected.Count)
			return false;
		return expected.All(entry => actual.TryGetValue(entry.WeaponId, out int count) && count == entry.Count);
	}

	private static bool SavedLoadoutMatches(IReadOnlyList<LoadoutEntry>? actual,
		IReadOnlyList<LoadoutEntry> expected)
	{
		if (actual is null || actual.Count != expected.Count
			|| actual.Any(entry => entry.Count <= 0 || string.IsNullOrWhiteSpace(entry.WeaponId))
			|| actual.Select(entry => entry.WeaponId).Distinct(StringComparer.OrdinalIgnoreCase).Count() != actual.Count)
			return false;
		return expected.All(entry => actual.Any(saved => saved.Count == entry.Count
			&& string.Equals(saved.WeaponId, entry.WeaponId, StringComparison.OrdinalIgnoreCase)));
	}

	private static bool IsValidBudgetMatchInstanceId(string? value) =>
		value is { Length: 32 } && Guid.TryParseExact(value, "N", out Guid parsed)
			&& string.Equals(value, parsed.ToString("N"), StringComparison.Ordinal);

	private bool TryValidateBudgetRewardLedger(SavedGameState state, BudgetRuntimeState candidate,
		out string reason)
	{
		BudgetLedgerEntry[] rewards = candidate.Ledger.Where(entry =>
			entry.Kind is BudgetLedgerEntryKind.UnitKillReward or BudgetLedgerEntryKind.StrategicTargetReward).ToArray();
		if (rewards.Length == 0)
		{
			reason = string.Empty;
			return true;
		}
		if (!state.BattleStarted || candidate.Rules.TechnologyTree is not BudgetTechnologyTreeRules technology)
		{
			reason = "击毁收益只能存在于已开战的科技树预算战局。";
			return false;
		}

		HashSet<int> ordinaryVictims = new();
		HashSet<int> strategicTargetVictims = new();
		foreach (BudgetLedgerEntry entry in rewards)
		{
			bool ordinary = entry.Kind == BudgetLedgerEntryKind.UnitKillReward;
			if (entry.AmountUsd <= 0 || entry.AmountUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd
				|| entry.AssetValueUsd != 0 || entry.Lines.Count != 0 || entry.Units.Count != 0
				|| entry.RewardVictimUnitId <= 0 || entry.RewardSourceUnitId <= 0
				|| entry.RewardVictimUnitId == entry.RewardSourceUnitId || entry.RewardSourceProjectileId <= 0
				|| string.IsNullOrWhiteSpace(entry.RewardWeaponDefinitionId)
				|| string.IsNullOrWhiteSpace(entry.RewardRuleId)
				|| !Catalog.TryGetWeapon(entry.RewardWeaponDefinitionId, out _)
				|| !candidate.DestroyedUnitIds.Contains(entry.RewardVictimUnitId)
				|| !candidate.AssetOriginsByUnitId.TryGetValue(entry.RewardVictimUnitId, out BudgetAssetRuntimeOrigin? victim)
				|| !candidate.AssetOriginsByUnitId.TryGetValue(entry.RewardSourceUnitId, out BudgetAssetRuntimeOrigin? source)
				|| victim.Faction == entry.Faction || source.Faction != entry.Faction
				|| !string.Equals(entry.RelatedRequestId, victim.RequestId, StringComparison.Ordinal)
				|| !string.Equals(entry.RewardVictimInstanceId,
					GetBudgetUnitInstanceId(candidate.MatchInstanceId, entry.RewardVictimUnitId), StringComparison.Ordinal)
				|| !string.Equals(entry.RewardSourceInstanceId,
					GetBudgetUnitInstanceId(candidate.MatchInstanceId, entry.RewardSourceUnitId), StringComparison.Ordinal)
				|| !string.Equals(entry.RequestId,
					CreateBudgetRewardRequestId(candidate.MatchInstanceId, entry.Kind, entry.RewardVictimUnitId), StringComparison.Ordinal)
				|| !string.Equals(entry.RequestFingerprint, CreateBudgetRewardFingerprint(entry), StringComparison.Ordinal)
				|| !(ordinary ? ordinaryVictims : strategicTargetVictims).Add(entry.RewardVictimUnitId))
			{
				reason = "存档击毁收益的实例身份、敌我归属、来源、金额或幂等指纹无效。";
				return false;
			}

			BudgetScenarioObjective? target = candidate.Rules.MissionObjectiveSets
				.SelectMany(set => set.Conditions)
				.SingleOrDefault(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
					&& string.Equals(objective.AssetRequestId, victim.RequestId, StringComparison.Ordinal)
					&& objective.TargetRewardUsd > 0);
			if (ordinary)
			{
				long expected = CalculateUnitKillReward(victim.Unit.FrozenAssetValueUsd, technology.UnitKillRewardPercent);
				if (expected <= 0 || entry.RewardBasisUsd != victim.Unit.FrozenAssetValueUsd
					|| entry.RewardRatePercent != technology.UnitKillRewardPercent
					|| entry.RewardStrategicValueUsd != 0 || entry.RewardRuleId != "unit-kill-value-v1"
					|| entry.AmountUsd != expected
				|| (target is not null && !target.StackWithUnitKillReward))
				{
					reason = "普通击毁奖励没有按受害单位被冻结的实例价值/阵营规则结算，或误与战略奖励重复叠加。";
					return false;
				}
			}
			else if (target is null || entry.RewardRuleId != target.Id
				|| entry.RewardRatePercent != 0 || entry.RewardBasisUsd != target.StrategicValueUsd
				|| entry.RewardStrategicValueUsd != target.StrategicValueUsd
				|| entry.AmountUsd != target.TargetRewardUsd)
			{
				reason = "战略目标奖励没有绑定到唯一作者目标及其固定价值/一次性金额。";
				return false;
			}
		}

		foreach (BudgetLedgerEntry reward in rewards)
		{
			BudgetScenarioObjective? target = candidate.Rules.MissionObjectiveSets
				.SelectMany(set => set.Conditions)
				.SingleOrDefault(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
					&& string.Equals(objective.AssetRequestId,
						candidate.AssetOriginsByUnitId[reward.RewardVictimUnitId].RequestId, StringComparison.Ordinal)
					&& objective.TargetRewardUsd > 0);
			if (target is null || !target.StackWithUnitKillReward
				|| technology.UnitKillRewardPercent <= 0
				|| CalculateUnitKillReward(candidate.AssetOriginsByUnitId[reward.RewardVictimUnitId]
					.Unit.FrozenAssetValueUsd, technology.UnitKillRewardPercent) <= 0)
				continue;
			BudgetLedgerEntryKind counterpartKind = reward.Kind == BudgetLedgerEntryKind.StrategicTargetReward
				? BudgetLedgerEntryKind.UnitKillReward : BudgetLedgerEntryKind.StrategicTargetReward;
			BudgetLedgerEntry? counterpart = rewards.SingleOrDefault(candidateEntry =>
				candidateEntry.Kind == counterpartKind
				&& candidateEntry.RewardVictimUnitId == reward.RewardVictimUnitId);
			if (counterpart is null || counterpart.RewardSourceUnitId != reward.RewardSourceUnitId
				|| counterpart.RewardSourceProjectileId != reward.RewardSourceProjectileId
				|| !string.Equals(counterpart.RewardWeaponDefinitionId, reward.RewardWeaponDefinitionId, StringComparison.Ordinal))
			{
				reason = "显式叠加的战略目标奖励与普通击毁奖励没有来自同一致命伤害事件。";
				return false;
			}
		}
		reason = string.Empty;
		return true;
	}

	private static bool TryRestoreFrozenAssetValues(BudgetLedgerEntry entry, int saveVersion, out string reason)
	{
		if (entry.Units.Any(unit => unit is null || unit.InitialLoadout is null
			|| unit.InitialLoadout.Any(loadout => loadout is null || loadout.Count <= 0
				|| string.IsNullOrWhiteSpace(loadout.WeaponId))))
		{
			reason = "存档预算资产的单位挂载清单无效，无法恢复实例冻结价值。";
			return false;
		}
		if (saveVersion >= SavedGameState.BudgetDestructionRewardVersion
			&& entry.Units.All(unit => unit.FrozenAssetValueUsd > 0))
		{
			if (entry.Units.Any(unit => unit.FrozenAssetValueUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd)
				|| (entry.Kind == BudgetLedgerEntryKind.Purchase
					&& entry.Units.Sum(unit => unit.FrozenAssetValueUsd) != entry.AssetValueUsd))
			{
				reason = "存档单位实例冻结价值与预算交易金额不一致。";
				return false;
			}
			reason = string.Empty;
			return true;
		}
		if (saveVersion >= SavedGameState.BudgetDestructionRewardVersion)
		{
			reason = "新版预算存档中的资产缺少已冻结的单位价值。";
			return false;
		}

		Dictionary<string, (long RemainingQuantity, long UnitPriceUsd)> lines = new(StringComparer.OrdinalIgnoreCase);
		foreach (BudgetCostLine line in entry.Lines)
		{
			string key = ((int)line.Kind).ToString(CultureInfo.InvariantCulture) + ":" + line.ItemId;
			if (lines.TryGetValue(key, out var existing))
			{
				if (existing.UnitPriceUsd != line.UnitPriceUsd)
				{
					reason = "旧版预算价格明细含同一资产多种冻结单价，不能无损迁移实例价值。";
					return false;
				}
				lines[key] = (checked(existing.RemainingQuantity + line.Quantity), existing.UnitPriceUsd);
			}
			else
				lines.Add(key, (line.Quantity, line.UnitPriceUsd));
		}

		bool TryConsume(BudgetCostLineKind kind, string itemId, int quantity, out long amount)
		{
			amount = 0;
			string key = ((int)kind).ToString(CultureInfo.InvariantCulture) + ":" + itemId;
			if (quantity <= 0 || !lines.TryGetValue(key, out var line) || line.RemainingQuantity < quantity)
				return false;
			amount = checked((long)quantity * line.UnitPriceUsd);
			lines[key] = (line.RemainingQuantity - quantity, line.UnitPriceUsd);
			return true;
		}

		long derivedTotal = 0;
		try
		{
			foreach (BudgetPurchasedUnitSnapshot unit in entry.Units)
			{
				long unitValue = 0;
				if (!TryConsume(BudgetCostLineKind.Platform, unit.DefinitionId, 1, out long platformValue))
				{
					reason = "旧版预算价格明细无法唯一匹配单位平台价值。";
					return false;
				}
				unitValue = checked(unitValue + platformValue);
				foreach (LoadoutEntry loadout in unit.InitialLoadout)
				{
					if (!TryConsume(BudgetCostLineKind.Weapon, loadout.WeaponId, loadout.Count, out long weaponValue))
					{
						reason = "旧版预算价格明细无法唯一匹配单位初始挂载价值。";
						return false;
					}
					unitValue = checked(unitValue + weaponValue);
				}
				if (unitValue <= 0 || unitValue > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd)
				{
					reason = "旧版预算价格明细还原出的单位价值超出安全范围。";
					return false;
				}
				unit.FrozenAssetValueUsd = unitValue;
				derivedTotal = checked(derivedTotal + unitValue);
			}
		}
		catch (OverflowException)
		{
			reason = "旧版预算价格明细还原单位价值时发生金额溢出。";
			return false;
		}
		if (lines.Values.Any(line => line.RemainingQuantity != 0) || derivedTotal != entry.AssetValueUsd)
		{
			reason = "旧版预算实例冻结价值不能与原始历史价格行守恒匹配。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static long CalculatePreparationRefundAmountUsd(long purchaseAmountUsd, int refundPercent) =>
		checked(purchaseAmountUsd * refundPercent) / 100;

	private static long ComputeBalance(BudgetMatchRules rules, IReadOnlyList<BudgetLedgerEntry> ledger, Faction faction)
	{
		long balance = faction == Faction.Defender ? rules.DefenderInitialBudgetUsd : rules.AttackerInitialBudgetUsd;
		foreach (BudgetLedgerEntry entry in ledger)
		{
			if (entry.Faction != faction)
				continue;
			balance = entry.Kind switch
			{
				BudgetLedgerEntryKind.Purchase => checked(balance - entry.AmountUsd),
				BudgetLedgerEntryKind.AircraftOrder => checked(balance - entry.AmountUsd),
				BudgetLedgerEntryKind.Research => checked(balance - entry.AmountUsd),
				BudgetLedgerEntryKind.ResearchCancellation => balance,
				BudgetLedgerEntryKind.Refund => checked(balance + entry.AmountUsd),
				BudgetLedgerEntryKind.AircraftOrderRefund => checked(balance + entry.AmountUsd),
				BudgetLedgerEntryKind.Income => checked(balance + entry.AmountUsd),
				BudgetLedgerEntryKind.UnitKillReward or BudgetLedgerEntryKind.StrategicTargetReward
					=> checked(balance + entry.AmountUsd),
				BudgetLedgerEntryKind.ScenarioGrant or BudgetLedgerEntryKind.AircraftOrderFulfillment => balance,
				_ => throw new InvalidOperationException("Unknown budget ledger operation.")
			};
		}
		return balance;
	}

	private static bool TrySumCostLines(IReadOnlyList<BudgetCostLine> lines, out long total)
	{
		total = 0;
		try
		{
			foreach (BudgetCostLine line in lines)
			{
				if (line == null || !Enum.IsDefined(typeof(BudgetCostLineKind), line.Kind)
					|| string.IsNullOrWhiteSpace(line.ItemId) || line.Quantity <= 0 || line.UnitPriceUsd <= 0
					|| line.LineTotalUsd != checked((long)line.Quantity * line.UnitPriceUsd))
					return false;
				total = checked(total + line.LineTotalUsd);
			}
			return total > 0;
		}
		catch (OverflowException)
		{
			return false;
		}
	}

	private static string ComputePurchaseRequestFingerprint(string definitionId, Faction faction, double xKm,
		double yKm, IReadOnlyList<LoadoutEntry> loadout)
	{
		StringBuilder canonical = new();
		canonical.Append(definitionId.ToLowerInvariant()).Append('\n')
			.Append((int)faction).Append('\n')
			.Append(xKm.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append('\n')
			.Append(yKm.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
		foreach (LoadoutEntry entry in loadout.OrderBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase))
			canonical.Append('\n').Append(entry.WeaponId.ToLowerInvariant()).Append('=').Append(entry.Count);
		return UnitCostCatalog.ComputeSha256Hex(Encoding.UTF8.GetBytes(canonical.ToString()));
	}

	private static string ComputeAirportAircraftOrderFingerprint(BudgetMatchRules rules, string definitionId,
		Faction faction, int airportUnitId,
		IReadOnlyList<LoadoutEntry> loadout, int pricePolicyVersion, string priceCatalogFingerprint)
	{
		BudgetTechnologyTreeRules technology = rules.TechnologyTree
			?? throw new InvalidOperationException("机场航空订单需要科技树战局规则。" );
		StringBuilder canonical = new();
		canonical.Append("budget-aircraft-order\n").Append(rules.ScenarioId).Append('\n')
			.Append(rules.ScenarioVersion.ToString(CultureInfo.InvariantCulture)).Append('\n')
			.Append(((int)faction).ToString(CultureInfo.InvariantCulture)).Append('\n')
			.Append(airportUnitId.ToString(CultureInfo.InvariantCulture)).Append('\n')
			.Append(definitionId.ToLowerInvariant()).Append('\n')
			.Append(technology.AircraftProductionSeconds.ToString("R", CultureInfo.InvariantCulture)).Append('\n')
			.Append(technology.AirportParkingCapacity.ToString(CultureInfo.InvariantCulture)).Append('\n')
			.Append(pricePolicyVersion.ToString(CultureInfo.InvariantCulture)).Append('\n')
			.Append(priceCatalogFingerprint);
		foreach (LoadoutEntry entry in loadout.OrderBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase))
			canonical.Append('\n').Append(entry.WeaponId.ToLowerInvariant()).Append('=').Append(entry.Count);
		return UnitCostCatalog.ComputeSha256Hex(Encoding.UTF8.GetBytes(canonical.ToString()));
	}

	private static string CreateAircraftOrderResolutionRequestId(string orderRequestId,
		BudgetLedgerEntryKind resolutionKind)
	{
		string type = resolutionKind switch
		{
			BudgetLedgerEntryKind.AircraftOrderFulfillment => "fulfilled",
			BudgetLedgerEntryKind.AircraftOrderRefund => "refund",
			_ => throw new ArgumentOutOfRangeException(nameof(resolutionKind))
		};
		string digest = UnitCostCatalog.ComputeSha256Hex(Encoding.UTF8.GetBytes(orderRequestId));
		return "aircraft-order." + type + "." + digest[..32];
	}

	private static string ComputeBatteryPurchaseRequestFingerprint(string templateId, Faction faction, double xKm, double yKm)
	{
		string canonical = "air-defense-battery\n"
			+ templateId.ToLowerInvariant() + "\n"
			+ ((int)faction).ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n"
			+ xKm.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "\n"
			+ yKm.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
		return UnitCostCatalog.ComputeSha256Hex(Encoding.UTF8.GetBytes(canonical));
	}

	private static bool CostLinesEqual(IReadOnlyList<BudgetCostLine> left, IReadOnlyList<BudgetCostLine> right)
	{
		if (left.Count != right.Count)
			return false;
		for (int index = 0; index < left.Count; index++)
		{
			BudgetCostLine first = left[index];
			BudgetCostLine second = right[index];
			if (first.Kind != second.Kind
				|| !string.Equals(first.ItemId, second.ItemId, StringComparison.OrdinalIgnoreCase)
				|| first.Quantity != second.Quantity
				|| first.UnitPriceUsd != second.UnitPriceUsd
				|| first.LineTotalUsd != second.LineTotalUsd)
				return false;
		}
		return true;
	}

	private static bool IsValidRequestId(string requestId) =>
		!string.IsNullOrWhiteSpace(requestId) && requestId.Length <= 128
		&& !requestId.Any(char.IsControl);

	private static bool IsBudgetTechnologyAiAircraftOrder(BudgetMatchRules rules,
		string matchInstanceId, BudgetLedgerEntry entry)
	{
		if (rules.TechnologyTree?.OpponentAiPolicy != BudgetTechnologyAiPolicy.Standard
			|| entry.Faction == rules.PlayerFaction
			|| entry.Faction != (rules.PlayerFaction == Faction.Defender ? Faction.Attacker : Faction.Defender))
			return false;

		string requestPrefix = "ai-air-" + matchInstanceId + "-"
			+ ((int)entry.Faction).ToString(CultureInfo.InvariantCulture) + "-";
		return entry.RequestId.StartsWith(requestPrefix, StringComparison.Ordinal)
			&& int.TryParse(entry.RequestId.AsSpan(requestPrefix.Length), NumberStyles.None,
				CultureInfo.InvariantCulture, out int sequence)
			&& sequence > 0;
	}

	private static BudgetMatchRules CloneRules(BudgetMatchRules rules) => new()
	{
		ScenarioId = rules.ScenarioId,
		ScenarioName = rules.ScenarioName,
		ScenarioBriefing = rules.ScenarioBriefing,
		PlayerObjective = rules.PlayerObjective,
		ScenarioVersion = rules.ScenarioVersion,
		ScenarioPackageVersion = rules.ScenarioPackageVersion,
		ScenarioPackageContentSha256 = rules.ScenarioPackageContentSha256,
		PlayerFaction = rules.PlayerFaction,
		RecommendedDifficulty = rules.RecommendedDifficulty,
		DefenderInitialBudgetUsd = rules.DefenderInitialBudgetUsd,
		AttackerInitialBudgetUsd = rules.AttackerInitialBudgetUsd,
		PreparationPurchaseRefundPercent = rules.PreparationPurchaseRefundPercent,
		PricePolicyVersion = rules.PricePolicyVersion,
		PriceCatalogFingerprint = rules.PriceCatalogFingerprint,
		AllowedUnitDefinitionIds = (rules.AllowedUnitDefinitionIds ?? new()).ToList(),
		DeploymentZones = (rules.DeploymentZones ?? new()).Select(CloneZone).ToList(),
		MissionObjectiveSets = (rules.MissionObjectiveSets ?? new()).Select(CloneObjectiveSet).ToList(),
		ReinforcementEvents = (rules.ReinforcementEvents ?? new()).Select(CloneReinforcementEvent).ToList(),
		TechnologyTree = CloneTechnologyTreeRules(rules.TechnologyTree)
	};

	private static BudgetScenarioReinforcementEvent CloneReinforcementEvent(BudgetScenarioReinforcementEvent authoredEvent) => new()
	{
		Id = authoredEvent.Id,
		TriggerKind = authoredEvent.TriggerKind,
		TriggerAtSimulationSeconds = authoredEvent.TriggerAtSimulationSeconds,
		TriggerAssetRequestId = authoredEvent.TriggerAssetRequestId,
		TriggerMissionTaskId = authoredEvent.TriggerMissionTaskId,
		TriggerEventId = authoredEvent.TriggerEventId,
		Faction = authoredEvent.Faction,
		MaximumOccurrences = authoredEvent.MaximumOccurrences,
		RepeatIntervalSeconds = authoredEvent.RepeatIntervalSeconds,
		CancelIfAssetDestroyedRequestId = authoredEvent.CancelIfAssetDestroyedRequestId,
		ContinueAfterFailure = authoredEvent.ContinueAfterFailure,
		Actions = authoredEvent.Actions.Select(CloneEventAction).ToList()
	};

	private static BudgetScenarioEventAction CloneEventAction(BudgetScenarioEventAction action) => new()
	{
		Kind = action.Kind,
		EntryAirportAssetRequestId = action.EntryAirportAssetRequestId,
		AircraftDefinitionId = action.AircraftDefinitionId,
		TargetAssetRequestId = action.TargetAssetRequestId,
		TargetObjectiveId = action.TargetObjectiveId,
		MissionTaskId = action.MissionTaskId,
		MissionTaskKind = action.MissionTaskKind,
		MissionTaskWaypointXKm = action.MissionTaskWaypointXKm,
		MissionTaskWaypointYKm = action.MissionTaskWaypointYKm,
		MissionTaskSecondaryWaypointXKm = action.MissionTaskSecondaryWaypointXKm,
		MissionTaskSecondaryWaypointYKm = action.MissionTaskSecondaryWaypointYKm,
		MissionTaskPatrolRadiusKm = action.MissionTaskPatrolRadiusKm,
		MissionTaskRouteWaypoints = action.MissionTaskRouteWaypoints?.ToList(),
		BudgetIncomeFaction = action.BudgetIncomeFaction,
		BudgetIncomeAmountUsd = action.BudgetIncomeAmountUsd
	};

	internal static BudgetScenarioReinforcementEvent CreateEventActionView(
		BudgetScenarioReinforcementEvent authoredEvent, BudgetScenarioEventAction action) => new()
	{
		Id = authoredEvent.Id,
		ActionKind = action.Kind,
		TriggerKind = authoredEvent.TriggerKind,
		TriggerAtSimulationSeconds = authoredEvent.TriggerAtSimulationSeconds,
		TriggerAssetRequestId = authoredEvent.TriggerAssetRequestId,
		TriggerMissionTaskId = authoredEvent.TriggerMissionTaskId,
		TriggerEventId = authoredEvent.TriggerEventId,
		Faction = authoredEvent.Faction,
		EntryAirportAssetRequestId = action.EntryAirportAssetRequestId,
		AircraftDefinitionId = action.AircraftDefinitionId,
		TargetAssetRequestId = action.TargetAssetRequestId,
		TargetObjectiveId = action.TargetObjectiveId,
		MissionTaskId = action.MissionTaskId,
		MissionTaskKind = action.MissionTaskKind,
		MissionTaskWaypointXKm = action.MissionTaskWaypointXKm,
		MissionTaskWaypointYKm = action.MissionTaskWaypointYKm,
		MissionTaskSecondaryWaypointXKm = action.MissionTaskSecondaryWaypointXKm,
		MissionTaskSecondaryWaypointYKm = action.MissionTaskSecondaryWaypointYKm,
		MissionTaskPatrolRadiusKm = action.MissionTaskPatrolRadiusKm,
		MissionTaskRouteWaypoints = action.MissionTaskRouteWaypoints?.ToList(),
		BudgetIncomeFaction = action.BudgetIncomeFaction,
		BudgetIncomeAmountUsd = action.BudgetIncomeAmountUsd,
		MaximumOccurrences = authoredEvent.MaximumOccurrences,
		RepeatIntervalSeconds = authoredEvent.RepeatIntervalSeconds,
		CancelIfAssetDestroyedRequestId = authoredEvent.CancelIfAssetDestroyedRequestId,
		ContinueAfterFailure = authoredEvent.ContinueAfterFailure
	};

	private static BudgetScenarioEventResolution CloneReinforcementEventResolution(
		BudgetScenarioEventResolution resolution) => new()
	{
		EventId = resolution.EventId,
		OccurrenceIndex = resolution.OccurrenceIndex,
		Status = resolution.Status,
		ResolvedAtSimulationSeconds = resolution.ResolvedAtSimulationSeconds,
		Result = resolution.Result,
		ActionResults = (resolution.ActionResults ?? new List<BudgetScenarioEventActionResult>())
			.Select(result => new BudgetScenarioEventActionResult
			{
				ActionIndex = result.ActionIndex,
				Status = result.Status,
				Result = result.Result
			}).ToList()
	};

	internal static BudgetScenarioObjectiveSet CloneObjectiveSet(BudgetScenarioObjectiveSet objectiveSet) => new()
	{
		VictoryFaction = objectiveSet.VictoryFaction,
		CompletionMode = objectiveSet.CompletionMode,
		Conditions = (objectiveSet.Conditions ?? new()).Select(CloneObjective).ToList()
	};

	private static BudgetScenarioObjective CloneObjective(BudgetScenarioObjective objective) => new()
	{
		Id = objective.Id,
		Kind = objective.Kind,
		AssetRequestId = objective.AssetRequestId,
		TargetFaction = objective.TargetFaction,
		RequiredSimulationSeconds = objective.RequiredSimulationSeconds,
		StrategicValueUsd = objective.StrategicValueUsd,
		TargetRewardUsd = objective.TargetRewardUsd,
		StackWithUnitKillReward = objective.StackWithUnitKillReward,
		RequiredForVictory = objective.RequiredForVictory,
		VictoryWeight = objective.VictoryWeight
	};

	private static BudgetDeploymentZone CloneZone(BudgetDeploymentZone zone) => new()
	{
		Faction = zone.Faction,
		MinimumXKm = zone.MinimumXKm,
		MaximumXKm = zone.MaximumXKm,
		MinimumYKm = zone.MinimumYKm,
		MaximumYKm = zone.MaximumYKm
	};

	private static BudgetLedgerEntry CloneLedgerEntry(BudgetLedgerEntry entry) => new()
	{
		RequestId = entry.RequestId,
		RelatedRequestId = entry.RelatedRequestId,
		Kind = entry.Kind,
		Faction = entry.Faction,
		AmountUsd = entry.AmountUsd,
		AssetValueUsd = entry.AssetValueUsd,
		PricePolicyVersion = entry.PricePolicyVersion,
		PriceCatalogFingerprint = entry.PriceCatalogFingerprint,
		RequestFingerprint = entry.RequestFingerprint,
		SimulationSeconds = entry.SimulationSeconds,
		Lines = (entry.Lines ?? new()).Select(CloneLine).ToList(),
		Units = (entry.Units ?? new()).Select(ClonePurchasedUnit).ToList(),
		AircraftOrderAirportUnitId = entry.AircraftOrderAirportUnitId,
		AircraftOrderDefinitionId = entry.AircraftOrderDefinitionId,
		AircraftOrderLoadout = (entry.AircraftOrderLoadout ?? new())
			.Select(loadout => new LoadoutEntry(loadout.WeaponId, loadout.Count)).ToList(),
		AircraftOrderReadyAtSimulationSeconds = entry.AircraftOrderReadyAtSimulationSeconds,
		RewardVictimInstanceId = entry.RewardVictimInstanceId,
		RewardVictimUnitId = entry.RewardVictimUnitId,
		RewardSourceInstanceId = entry.RewardSourceInstanceId,
		RewardSourceUnitId = entry.RewardSourceUnitId,
		RewardSourceProjectileId = entry.RewardSourceProjectileId,
		RewardWeaponDefinitionId = entry.RewardWeaponDefinitionId,
		RewardRuleId = entry.RewardRuleId,
		RewardBasisUsd = entry.RewardBasisUsd,
		RewardRatePercent = entry.RewardRatePercent,
		RewardStrategicValueUsd = entry.RewardStrategicValueUsd
	};

	private static BudgetCostLine CloneLine(BudgetCostLine line) => new()
	{
		Kind = line.Kind,
		ItemId = line.ItemId,
		Quantity = line.Quantity,
		UnitPriceUsd = line.UnitPriceUsd,
		LineTotalUsd = line.LineTotalUsd
	};

	private static BudgetPurchasedUnitSnapshot ClonePurchasedUnit(BudgetPurchasedUnitSnapshot unit) => new()
	{
		UnitId = unit.UnitId,
		DefinitionId = unit.DefinitionId,
		InitialLoadout = (unit.InitialLoadout ?? new()).Select(entry => new LoadoutEntry(entry.WeaponId, entry.Count)).ToList(),
		FrozenAssetValueUsd = unit.FrozenAssetValueUsd
	};

	public static string FormatBudgetUsd(long amountUsd)
	{
		if (amountUsd < 0)
			throw new ArgumentOutOfRangeException(nameof(amountUsd));
		return "$" + amountUsd.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
	}

	internal bool TryValidateActiveBudgetMissionObjectives(out string reason)
	{
		if (_budgetMatchState is null)
		{
			reason = "当前战局没有可验证的预算任务规则。";
			return false;
		}
		return BudgetMatchScenarioFactory.TryValidateMissionObjectiveAssetReferences(
			_budgetMatchState.Rules.MissionObjectiveSets, _budgetMatchState.Ledger, out reason);
	}

	internal static bool IsValidSavedBattleOutcome(string? outcome, SavedBudgetMatchState? budgetMatch)
	{
		if (string.IsNullOrEmpty(outcome)
			|| outcome == "进攻方胜利：防守方大本营已被摧毁。"
			|| outcome == "防守方胜利：全部进攻方单位与在途攻击武器均已失效。")
			return true;
		bool hasAuthoredObjectives = budgetMatch?.Rules?.MissionObjectiveSets is { Count: > 0 };
		return hasAuthoredObjectives
			&& (outcome == BudgetAttackerObjectiveVictory
				|| outcome == BudgetDefenderObjectiveVictory
				|| outcome == BudgetObjectiveDraw);
	}

	internal void RecordBudgetUnitDestructionReward(Projectile projectile, Unit victim)
	{
		BudgetRuntimeState? state = _budgetMatchState;
		if (state is null || state.Rules.TechnologyTree is not BudgetTechnologyTreeRules technology
			|| !BattleStarted || !string.IsNullOrEmpty(Outcome)
			|| !string.Equals(projectile.TerminalReason, "proximity_hit", StringComparison.Ordinal)
			|| victim.IsAlive || !double.IsFinite(victim.HitPoints) || victim.HitPoints > 0.0
			|| projectile.SourceUnitId <= 0 || projectile.SourceUnitId == victim.Id
			|| projectile.Id <= 0 || victim.Id <= 0
			|| !Enum.IsDefined(typeof(Faction), projectile.Faction)
			|| !state.AssetOriginsByUnitId.TryGetValue(victim.Id, out BudgetAssetRuntimeOrigin? victimOrigin)
			|| !state.AssetOriginsByUnitId.TryGetValue(projectile.SourceUnitId, out BudgetAssetRuntimeOrigin? sourceOrigin)
			|| victimOrigin.Faction != victim.Faction || sourceOrigin.Faction != projectile.Faction
			|| sourceOrigin.Faction == victimOrigin.Faction
			|| !Catalog.TryGetWeapon(projectile.Weapon.Id, out _))
			return;

		if (!state.DestroyedUnitIds.Add(victim.Id))
			return;

		BudgetScenarioObjective? strategicTarget = state.Rules.MissionObjectiveSets
			.SelectMany(set => set.Conditions)
			.SingleOrDefault(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
				&& string.Equals(objective.AssetRequestId, victimOrigin.RequestId, StringComparison.Ordinal)
				&& objective.TargetRewardUsd > 0);
		if (strategicTarget is not null)
			AppendBudgetReward(BudgetLedgerEntryKind.StrategicTargetReward, strategicTarget.TargetRewardUsd,
				strategicTarget.Id, strategicTarget.StrategicValueUsd, 0, sourceOrigin, victimOrigin, projectile, victim);

		if (strategicTarget is null || strategicTarget.StackWithUnitKillReward)
		{
			long ordinaryReward = CalculateUnitKillReward(victimOrigin.Unit.FrozenAssetValueUsd,
				technology.UnitKillRewardPercent);
			if (ordinaryReward > 0)
				AppendBudgetReward(BudgetLedgerEntryKind.UnitKillReward, ordinaryReward,
					"unit-kill-value-v1", victimOrigin.Unit.FrozenAssetValueUsd,
					technology.UnitKillRewardPercent, sourceOrigin, victimOrigin, projectile, victim);
		}
	}

	private void AppendBudgetReward(BudgetLedgerEntryKind kind, long amountUsd, string ruleId,
		long basisUsd, int ratePercent, BudgetAssetRuntimeOrigin sourceOrigin,
		BudgetAssetRuntimeOrigin victimOrigin, Projectile projectile, Unit victim)
	{
		if (_budgetMatchState is not BudgetRuntimeState state || amountUsd <= 0)
			return;
		BudgetLedgerEntry entry = new()
		{
			RequestId = CreateBudgetRewardRequestId(state.MatchInstanceId, kind, victim.Id),
			RelatedRequestId = victimOrigin.RequestId,
			Kind = kind,
			Faction = sourceOrigin.Faction,
			AmountUsd = amountUsd,
			AssetValueUsd = 0,
			PricePolicyVersion = Catalog.UnitCosts.PolicyVersion,
			PriceCatalogFingerprint = Catalog.UnitCosts.Fingerprint,
			SimulationSeconds = ElapsedSimulationSeconds,
			RewardVictimInstanceId = GetBudgetUnitInstanceId(state.MatchInstanceId, victim.Id),
			RewardVictimUnitId = victim.Id,
			RewardSourceInstanceId = GetBudgetUnitInstanceId(state.MatchInstanceId, projectile.SourceUnitId),
			RewardSourceUnitId = projectile.SourceUnitId,
			RewardSourceProjectileId = projectile.Id,
			RewardWeaponDefinitionId = projectile.Weapon.Id,
			RewardRuleId = ruleId,
			RewardBasisUsd = basisUsd,
			RewardRatePercent = ratePercent,
			RewardStrategicValueUsd = kind == BudgetLedgerEntryKind.StrategicTargetReward ? basisUsd : 0
		};
		entry.RequestFingerprint = CreateBudgetRewardFingerprint(entry);
		BudgetLedgerEntry? prior = state.Ledger.FirstOrDefault(existing =>
			string.Equals(existing.RequestId, entry.RequestId, StringComparison.Ordinal));
		if (prior is not null)
		{
			if (!BudgetRewardEntriesEqual(prior, entry))
				throw new InvalidOperationException("同一战局单位终止事件尝试使用不同归因或奖励重复结算。" );
			return;
		}
		state.Ledger.Add(entry);
		Log($"击毁奖励：{FactionLabel(entry.Faction)}因摧毁 {GetPlayerAuthorizedUnitLabel(victim)} 获得 {FormatBudgetUsd(amountUsd)}（{ruleId}）。");
	}

	private static long CalculateUnitKillReward(long frozenAssetValueUsd, int rewardPercent)
	{
		if (frozenAssetValueUsd <= 0 || rewardPercent <= 0)
			return 0;
		decimal reward = decimal.Truncate((decimal)frozenAssetValueUsd * rewardPercent / 100m);
		return checked((long)Math.Max(1m, reward));
	}

	private static string GetBudgetUnitInstanceId(string matchInstanceId, int unitId) =>
		$"{matchInstanceId}:U:{unitId.ToString(CultureInfo.InvariantCulture)}";

	private static string CreateBudgetRewardRequestId(string matchInstanceId,
		BudgetLedgerEntryKind kind, int victimUnitId)
	{
		string identity = $"{matchInstanceId}|{(int)kind}|{victimUnitId.ToString(CultureInfo.InvariantCulture)}";
		return "reward-" + (kind == BudgetLedgerEntryKind.StrategicTargetReward ? "target-" : "kill-")
			+ UnitCostCatalog.ComputeSha256Hex(Encoding.UTF8.GetBytes(identity)).Substring(0, 32).ToLowerInvariant();
	}

	private static string CreateBudgetRewardFingerprint(BudgetLedgerEntry entry) => string.Join("|",
		"budget-reward-v1", ((int)entry.Kind).ToString(CultureInfo.InvariantCulture), entry.Faction.ToString(),
		entry.SimulationSeconds.ToString("R", CultureInfo.InvariantCulture),
		entry.RelatedRequestId, entry.RewardVictimInstanceId, entry.RewardVictimUnitId.ToString(CultureInfo.InvariantCulture),
		entry.RewardSourceInstanceId, entry.RewardSourceUnitId.ToString(CultureInfo.InvariantCulture),
		entry.RewardSourceProjectileId.ToString(CultureInfo.InvariantCulture), entry.RewardWeaponDefinitionId,
		entry.RewardRuleId, entry.RewardBasisUsd.ToString(CultureInfo.InvariantCulture),
		entry.RewardRatePercent.ToString(CultureInfo.InvariantCulture),
		entry.RewardStrategicValueUsd.ToString(CultureInfo.InvariantCulture),
		entry.AmountUsd.ToString(CultureInfo.InvariantCulture));

	private static bool BudgetRewardEntriesEqual(BudgetLedgerEntry left, BudgetLedgerEntry right) =>
		left.RequestId == right.RequestId && left.RelatedRequestId == right.RelatedRequestId
		&& left.Kind == right.Kind && left.Faction == right.Faction && left.AmountUsd == right.AmountUsd
		&& left.RequestFingerprint == right.RequestFingerprint
		&& left.RewardVictimInstanceId == right.RewardVictimInstanceId
		&& left.RewardSourceInstanceId == right.RewardSourceInstanceId
		&& left.RewardSourceUnitId == right.RewardSourceUnitId
		&& left.RewardSourceProjectileId == right.RewardSourceProjectileId;

	internal bool TryEvaluateBudgetMissionVictory()
	{
		if (!HasBudgetMatch || _budgetMatchState is null
			|| _budgetMatchState.Rules.MissionObjectiveSets.Count == 0)
			return false;

		bool defenderVictory = false;
		bool attackerVictory = false;
		foreach (BudgetScenarioObjectiveSet set in _budgetMatchState.Rules.MissionObjectiveSets)
		{
			if (!IsBudgetObjectiveSetComplete(set))
				continue;
			if (set.VictoryFaction == Faction.Defender)
				defenderVictory = true;
			else
				attackerVictory = true;
		}

		if (defenderVictory && attackerVictory)
			Outcome = BudgetObjectiveDraw;
		else if (attackerVictory)
			Outcome = BudgetAttackerObjectiveVictory;
		else if (defenderVictory)
			Outcome = BudgetDefenderObjectiveVictory;

		if (!string.IsNullOrEmpty(Outcome))
		{
			IsPaused = true;
			Log(Outcome);
		}
		return true;
	}

	private bool IsBudgetObjectiveSetComplete(BudgetScenarioObjectiveSet set)
	{
		BudgetScenarioObjective[] required = set.Conditions.Where(objective => objective.RequiredForVictory).ToArray();
		if (required.Any(objective => !IsBudgetObjectiveComplete(set.VictoryFaction, objective)))
			return false;
		BudgetScenarioObjective[] optional = set.Conditions.Where(objective => !objective.RequiredForVictory).ToArray();
		if (optional.Length == 0)
			return required.Length > 0;
		return set.CompletionMode == BudgetScenarioObjectiveCompletionMode.All
			? optional.All(objective => IsBudgetObjectiveComplete(set.VictoryFaction, objective))
			: optional.Any(objective => IsBudgetObjectiveComplete(set.VictoryFaction, objective));
	}

	private bool IsBudgetObjectiveComplete(Faction victoryFaction, BudgetScenarioObjective objective)
	{
		switch (objective.Kind)
		{
			case BudgetScenarioObjectiveKind.DestroyAsset:
				if (!_budgetMatchState!.ScenarioGrantsByRequestId.TryGetValue(objective.AssetRequestId,
					out BudgetLedgerEntry? targetGrant))
					return false;
				foreach (BudgetPurchasedUnitSnapshot target in targetGrant.Units)
				{
					Unit? unit = GetUnit(target.UnitId);
					if (unit is not null && unit.IsAlive)
						return false;
				}
				return targetGrant.Units.Count > 0;
			case BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime:
				if (ElapsedSimulationSeconds + 1e-9 < objective.RequiredSimulationSeconds
					|| !_budgetMatchState!.ScenarioGrantsByRequestId.TryGetValue(objective.AssetRequestId,
						out BudgetLedgerEntry? protectedGrant))
					return false;
				foreach (BudgetPurchasedUnitSnapshot protectedUnit in protectedGrant.Units)
				{
					Unit? unit = GetUnit(protectedUnit.UnitId);
					if (unit is null || !unit.IsAlive)
						return false;
				}
				return protectedGrant.Units.Count > 0;
			case BudgetScenarioObjectiveKind.EliminateFaction:
				Faction targetFaction = objective.TargetFaction ?? (victoryFaction == Faction.Defender
					? Faction.Attacker : Faction.Defender);
				if (_budgetMatchState!.Rules.ReinforcementEvents.Any(authoredEvent =>
					authoredEvent.Faction == targetFaction
					&& !IsScenarioReinforcementEventTerminal(authoredEvent,
						GetScenarioEventResolutions(authoredEvent.Id))))
					return false;
				foreach (Unit unit in Units)
					if (unit.IsAlive && unit.Faction == targetFaction)
						return false;
				foreach (Projectile projectile in Projectiles)
					if (projectile.IsAlive && projectile.Faction == targetFaction)
						return false;
				foreach (BallisticLaunchOrder order in QueuedBallisticLaunches)
					if (order.Faction == targetFaction)
						return false;
				return true;
			case BudgetScenarioObjectiveKind.EventTriggered:
				return _budgetMatchState!.Rules.ReinforcementEvents.Any(authoredEvent =>
					authoredEvent.Actions.Any(action => action.Kind == BudgetScenarioEventActionKind.CompleteMissionObjective
						&& string.Equals(action.TargetObjectiveId, objective.Id, StringComparison.Ordinal))
					&& GetScenarioEventResolutions(authoredEvent.Id).Any(resolution =>
						resolution.Status == BudgetScenarioEventResolutionStatus.Completed));
			default:
				return false;
		}
	}

	private static string FactionLabel(Faction faction) => faction == Faction.Defender ? "蓝方" : "红方";
}

/// <summary>Creates the small authored PvE scenario exposed in the Unity new-game menu.</summary>
public static class BudgetMatchScenarioFactory
{
	public const int MaximumScenarioReinforcementEventCount = 256;
	public const int MaximumScenarioReinforcementOccurrences = 8;
	public const int MaximumScenarioReinforcementTotalOccurrences = 512;
	public const int MaximumScenarioActionsPerEvent = 8;
	public const long MaximumScenarioBudgetUsd = 1_000_000_000_000L;
	public const double MinimumScenarioReinforcementRepeatIntervalSeconds = 1.0;
	public const double MaximumScenarioReinforcementRepeatIntervalSeconds = 86_400.0;
	public const double MaximumScenarioReinforcementTriggerSeconds = 604_800.0;

	public const string StarterDefenseScenarioId = "budget-defense-starter";
	public const string StarterAttackScenarioId = "budget-attack-starter";

	public static bool TryCreateScenario(string? scenarioId, SimulationContentCatalog? catalog,
		out SimulationWorld? world, out string reason)
		=> TryCreateScenario(scenarioId, catalog, mapLibrary: null, scenarioLibrary: null, out world, out reason);

	public static bool TryCreateScenario(string? scenarioId, SimulationContentCatalog? catalog,
		TerrainMapLibrary? mapLibrary, BudgetScenarioLibrary? scenarioLibrary,
		out SimulationWorld? world, out string reason)
	{
		world = null;
		if (catalog == null)
		{
			reason = "预算关卡内容目录为空。";
			return false;
		}

		if (scenarioLibrary is not null && scenarioLibrary.TryGetLatest(scenarioId, out BudgetScenarioPackageEntry? entry)
			&& entry is not null)
			return TryCreateFromTemplate(CreatePackageBoundTemplate(entry), catalog, mapLibrary, out world, out reason);

		if (string.Equals(scenarioId, StarterDefenseScenarioId, StringComparison.Ordinal))
			return TryCreateStarterDefense(catalog, out world, out reason);
		if (string.Equals(scenarioId, StarterAttackScenarioId, StringComparison.Ordinal))
		{
			BudgetScenarioTemplate? attackTemplate = CreateStarterAttackTemplate(catalog, out reason);
			return attackTemplate is not null
				&& TryCreateFromTemplate(attackTemplate, catalog, mapLibrary: null, out world, out reason);
		}

		reason = string.IsNullOrWhiteSpace(scenarioId)
			? "预算关卡缺少稳定场景编号，无法重建初始状态。"
			: $"未找到可重建的预算关卡：{scenarioId}";
		return false;
	}

	/// <summary>Creates a technology-tree package for the chosen player faction without changing its immutable source identity.</summary>
	public static bool TryCreateTechnologyScenarioForFaction(string? scenarioId, Faction playerFaction,
		SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		BudgetScenarioLibrary? scenarioLibrary, out SimulationWorld? world, out string reason)
	{
		world = null;
		if (!Enum.IsDefined(typeof(Faction), playerFaction))
		{
			reason = "玩家阵营选择无效。";
			return false;
		}
		if (catalog is null || scenarioLibrary is null
			|| !scenarioLibrary.TryGetLatest(scenarioId, out BudgetScenarioPackageEntry? entry)
			|| entry is null)
		{
			reason = "找不到所选的版本化科技树对战内容包。";
			return false;
		}
		if (!entry.HasTechnologyTree)
		{
			reason = "所选预算关没有科技树规则，不能使用科技树对战阵营选择入口。";
			return false;
		}

		BudgetScenarioTemplate template = CreatePackageBoundTemplate(entry);
		template.Rules.PlayerFaction = playerFaction;
		return TryCreateFromTemplate(template, catalog, mapLibrary, out world, out reason);
	}

	public static bool TryRestart(SimulationWorld? currentWorld, SimulationContentCatalog? catalog,
		out SimulationWorld? world, out string reason,
		TerrainMapLibrary? mapLibrary = null, BudgetScenarioLibrary? scenarioLibrary = null)
	{
		world = null;
		if (currentWorld == null || !currentWorld.HasBudgetMatch)
		{
		reason = "当前战局不是预算关卡，不能执行关卡重试。";
			return false;
		}
		if (string.IsNullOrWhiteSpace(currentWorld.Outcome))
		{
		reason = "当前预算关卡尚未结束，不能重置本局进度。";
			return false;
		}

		BudgetMatchRules? activeRules = currentWorld.ActiveBudgetRules;
		if (activeRules == null)
		{
			reason = "当前预算关卡缺少权威运行规则，无法安全重试。";
			return false;
		}
		if (!string.IsNullOrEmpty(activeRules.ScenarioPackageVersion)
			|| !string.IsNullOrEmpty(activeRules.ScenarioPackageContentSha256))
		{
			if (scenarioLibrary is null || !scenarioLibrary.TryResolve(
				new BudgetScenarioPackageIdentity(activeRules.ScenarioId, activeRules.ScenarioPackageVersion,
					activeRules.ScenarioPackageContentSha256), out BudgetScenarioPackageEntry? entry)
				|| entry is null)
			{
				reason = "当前预算关引用的场景包版本或内容指纹已缺失/改变；拒绝用不同内容替换战局。";
				return false;
			}
			BudgetScenarioTemplate retryTemplate = CreatePackageBoundTemplate(entry);
			if (retryTemplate.Rules.TechnologyTree is not null)
				retryTemplate.Rules.PlayerFaction = activeRules.PlayerFaction;
			return TryCreateFromTemplate(retryTemplate, catalog, mapLibrary, out world, out reason);
		}

		return TryCreateScenario(activeRules.ScenarioId, catalog, mapLibrary, scenarioLibrary, out world, out reason);
	}

	private static BudgetScenarioTemplate CreatePackageBoundTemplate(BudgetScenarioPackageEntry entry)
	{
		BudgetScenarioTemplate template = entry.CreateTemplateCopy();
		template.Rules.ScenarioPackageVersion = entry.Identity.Version;
		template.Rules.ScenarioPackageContentSha256 = entry.Identity.ContentSha256;
		return template;
	}

	public static bool TryCreateStarterDefense(SimulationContentCatalog catalog, out SimulationWorld? world, out string reason)
	{
		world = null;
		if (catalog is null)
		{
			reason = "预算关卡内容目录为空。";
			return false;
		}
		return TryCreateFromTemplate(CreateStarterDefenseTemplate(catalog), catalog, null, out world, out reason);
	}

	public static bool TryCreateStarterAttack(SimulationContentCatalog catalog, out SimulationWorld? world, out string reason)
	{
		world = null;
		if (catalog is null)
		{
			reason = "预算关卡内容目录为空。";
			return false;
		}
		BudgetScenarioTemplate? template = CreateStarterAttackTemplate(catalog, out reason);
		return template is not null && TryCreateFromTemplate(template, catalog, null, out world, out reason);
	}

	/// <summary>Returns a fresh copy of a built-in budget scenario template for the standalone authoring tool.</summary>
	public static bool TryCreateStarterTemplateCopy(string? scenarioId, SimulationContentCatalog? catalog,
		out BudgetScenarioTemplate? template, out string reason)
	{
		template = null;
		if (catalog is null)
		{
			reason = "预算关卡内容目录为空。";
			return false;
		}
		if (string.Equals(scenarioId, StarterDefenseScenarioId, StringComparison.Ordinal))
		{
			template = CreateStarterDefenseTemplate(catalog);
			reason = string.Empty;
			return true;
		}
		if (string.Equals(scenarioId, StarterAttackScenarioId, StringComparison.Ordinal))
		{
			template = CreateStarterAttackTemplate(catalog, out reason);
			return template is not null;
		}
		reason = "只允许从当前内置攻/守预设创建新关卡副本。";
		return false;
	}

	public static bool TryCreateFromTemplate(BudgetScenarioTemplate? template,
		SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		out SimulationWorld? world, out string reason)
		=> TryCreateFromTemplate(template, catalog, mapLibrary,
			requireEveryEventObjectiveToHaveAction: true, out world, out reason);

	/// <summary>Validates an editor draft, allowing event objectives to be staged before their registered actions are added.</summary>
	public static bool TryValidateDraftForAuthoring(BudgetScenarioTemplate? template,
		SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		out string reason)
		=> TryCreateFromTemplate(template, catalog, mapLibrary,
			requireEveryEventObjectiveToHaveAction: false, out _, out reason);

	/// <summary>
	/// Reports publication blockers and draft-safe incompleteness through the production Core factory.
	/// A structurally valid draft may be saved with event-triggered objectives that have not yet been
	/// connected to registered actions; the same omissions remain warnings and block publication.
	/// </summary>
	public static BudgetScenarioValidationReport ValidateForAuthoring(BudgetScenarioTemplate? template,
		SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary)
	{
		List<BudgetScenarioValidationIssue> issues = new();
		if (TryCreateFromTemplate(template, catalog, mapLibrary,
			requireEveryEventObjectiveToHaveAction: true, out _, out _, out _))
			return new BudgetScenarioValidationReport(canSaveDraft: true, canPublish: true, issues);

		bool canSaveDraft = TryCreateFromTemplate(template, catalog, mapLibrary,
			requireEveryEventObjectiveToHaveAction: false, out _, out string draftReason,
			out BudgetScenarioValidationIssue? draftIssue);
		if (!canSaveDraft)
		{
			issues.Add(draftIssue ?? CreateValidationIssue("scenario.draft.invalid",
				BudgetScenarioValidationSeverity.Error, draftReason,
				BudgetScenarioValidationTargetKind.Scenario, template?.Rules?.ScenarioId,
				"scenario"));
			return new BudgetScenarioValidationReport(canSaveDraft: false, canPublish: false, issues);
		}

		IReadOnlyList<BudgetScenarioValidationIssue> incompleteObjectives = FindUnboundEventObjectiveWarnings(template!);
		if (incompleteObjectives.Count > 0)
			issues.AddRange(incompleteObjectives);
		else
		{
			TryCreateFromTemplate(template, catalog, mapLibrary,
				requireEveryEventObjectiveToHaveAction: true, out _, out string publishReason,
				out BudgetScenarioValidationIssue? publishIssue);
			issues.Add(publishIssue ?? CreateValidationIssue("scenario.publish.blocked",
				BudgetScenarioValidationSeverity.Error, publishReason,
				BudgetScenarioValidationTargetKind.Scenario, template?.Rules?.ScenarioId,
				"scenario"));
		}
		return new BudgetScenarioValidationReport(canSaveDraft: true, canPublish: false, issues);
	}

	private static IReadOnlyList<BudgetScenarioValidationIssue> FindUnboundEventObjectiveWarnings(
		BudgetScenarioTemplate template)
	{
		HashSet<string> completedObjectiveIds = new((template.Rules?.ReinforcementEvents
			?? new List<BudgetScenarioReinforcementEvent>())
			.Where(authoredEvent => authoredEvent is not null)
			.SelectMany(authoredEvent => authoredEvent.Actions ?? new List<BudgetScenarioEventAction>())
			.Where(action => action is not null
				&& action.Kind == BudgetScenarioEventActionKind.CompleteMissionObjective)
			.Select(action => action.TargetObjectiveId), StringComparer.Ordinal);
		List<BudgetScenarioValidationIssue> issues = new();
		foreach (BudgetScenarioObjective objective in (template.Rules?.MissionObjectiveSets
			?? new List<BudgetScenarioObjectiveSet>()).Where(set => set is not null)
			.SelectMany(set => set.Conditions ?? new List<BudgetScenarioObjective>())
			.Where(objective => objective is not null
				&& objective.Kind == BudgetScenarioObjectiveKind.EventTriggered
				&& !completedObjectiveIds.Contains(objective.Id)))
			issues.Add(CreateValidationIssue("objective.event-action.missing",
				BudgetScenarioValidationSeverity.Warning,
				$"事件目标 {objective.Id} 尚未绑定同阵营的已注册完成动作；草稿可保存，但发布会被阻止。",
				BudgetScenarioValidationTargetKind.MissionObjective, objective.Id,
				"rules.missionObjectiveSets.conditions.eventAction"));
		return Array.AsReadOnly(issues.ToArray());
	}

	private static BudgetScenarioValidationIssue CreateValidationIssue(string code,
		BudgetScenarioValidationSeverity severity, string message,
		BudgetScenarioValidationTargetKind targetKind, string? targetId, string fieldPath,
		double? xKm = null, double? yKm = null) => new(code, severity, message,
			targetKind, targetId, fieldPath, xKm, yKm);

	/// <summary>
	/// Builds the live editor preview from the same cost catalog, logistics material catalog, and
	/// scenario factory that will create the published match. Grant assets are valued for planning,
	/// while InitialPurchaseCostUsd is kept separate from their non-budgeted grant value.
	/// </summary>
	public static BudgetScenarioPlacementPreview BuildInitialAssetPlacementPreview(
		BudgetScenarioTemplate? template, SimulationContentCatalog? catalog,
		TerrainMapLibrary? mapLibrary = null)
	{
		List<string> issues = new();
		List<string> relationships = new();
		Dictionary<string, (UnitDefinition Definition, int Count)> composition = new(StringComparer.OrdinalIgnoreCase);
		Dictionary<(string MaterialId, string Purpose), (string Name, string UnitLabel, long Quantity, double MassKg)> needs = new();
		Dictionary<(BudgetCostLineKind Kind, string ItemId, long UnitPriceUsd), long> costQuantities = new();
		Dictionary<(BudgetCostLineKind Kind, string ItemId, long UnitPriceUsd), long> costTotals = new();
		long estimatedValue = 0;
		long purchaseCost = 0;
		int unitCount = 0;

		if (template is null || catalog is null)
		{
			issues.Add("预算关卡模板或内容目录为空。");
			return new BudgetScenarioPlacementPreview(0, 0, 0, 0, 0, 0,
				Array.Empty<BudgetScenarioCompositionLine>(), relationships, Array.Empty<BudgetCostLine>(),
				Array.Empty<BudgetScenarioLogisticsNeed>(), issues);
		}

		void AddCostLines(IEnumerable<BudgetCostLine> lines, bool purchased)
		{
			foreach (BudgetCostLine line in lines)
			{
				var key = (line.Kind, line.ItemId, line.UnitPriceUsd);
				costQuantities[key] = checked(costQuantities.GetValueOrDefault(key) + line.Quantity);
				costTotals[key] = checked(costTotals.GetValueOrDefault(key) + line.LineTotalUsd);
				estimatedValue = checked(estimatedValue + line.LineTotalUsd);
				if (purchased)
					purchaseCost = checked(purchaseCost + line.LineTotalUsd);
			}
		}

		void AddLogisticsNeed(string weaponId, long quantity, string purpose)
		{
			if (quantity <= 0 || !catalog.TryGetWeapon(weaponId, out WeaponDefinition weapon))
				return;
			string materialId = SimulationWorld.GetLogisticsMaterialId(weapon.Id);
			bool hasMaterial = catalog.TryGetLogisticsMaterial(materialId, out LogisticsMaterialDefinition material);
			string name = hasMaterial ? material.Name : weapon.Name;
			string unitLabel = hasMaterial ? material.CountUnitLabel
				: weapon.Role == WeaponRole.Gun ? "发" : "枚";
			double perUnitMassKg = hasMaterial ? material.MassKgPerUnit : double.NaN;
			var key = (materialId, purpose);
			needs.TryGetValue(key, out var current);
			needs[key] = (name, unitLabel, checked(current.Quantity + quantity),
				current.MassKg + (double.IsFinite(perUnitMassKg) ? perUnitMassKg * quantity : double.NaN));
		}

		void AddUnitDefinition(UnitDefinition definition, int count, IEnumerable<LoadoutEntry> loadout)
		{
			var existing = composition.GetValueOrDefault(definition.Id);
			composition[definition.Id] = (definition, checked(existing.Count + count));
			unitCount = checked(unitCount + count);
			foreach (LoadoutEntry entry in loadout)
				AddLogisticsNeed(entry.WeaponId, checked((long)entry.Count * count), "初始挂载弹药补给兼容需求");
			if (definition.PowerGenerationKw > 0.0 && definition.PowerInitialFuelKg > 0.0
				&& !string.IsNullOrWhiteSpace(definition.PowerFuelMaterialId)
				&& catalog.TryGetLogisticsMaterial(definition.PowerFuelMaterialId, out LogisticsMaterialDefinition fuel))
			{
				long fuelCount = checked((long)Math.Floor(definition.PowerInitialFuelKg
					/ fuel.MassKgPerUnit + 1e-8) * count);
				var fuelKey = (fuel.Id, "电源初始燃料库存");
				needs.TryGetValue(fuelKey, out var currentFuel);
				needs[fuelKey] = (fuel.Name, fuel.CountUnitLabel,
					checked(currentFuel.Quantity + fuelCount),
					currentFuel.MassKg + fuelCount * fuel.MassKgPerUnit);
			}
		}

		try
		{
			foreach (BudgetScenarioInitialAsset asset in template.InitialAssets ?? new List<BudgetScenarioInitialAsset>())
			{
				if (asset.Kind == BudgetScenarioAssetKind.PurchasedBattery)
				{
					AirDefenseBatteryTemplate? battery = catalog.AirDefenseBatteryTemplates.FirstOrDefault(candidate =>
						string.Equals(candidate.Id, asset.BatteryTemplateId, StringComparison.OrdinalIgnoreCase));
					if (battery is null)
					{
						issues.Add($"资产 {asset.RequestId} 的防空编组模板不存在，无法展开预览。");
						continue;
					}
					if (!catalog.UnitCosts.TryBuildBatteryLines(battery, catalog,
						out IReadOnlyList<BudgetCostLine> batteryLines, out _, out string batteryReason))
						issues.Add($"资产 {asset.RequestId} 无法报价：{batteryReason}");
					else
						AddCostLines(batteryLines, asset.Kind != BudgetScenarioAssetKind.ScenarioGrant);
					foreach (AirDefenseBatteryComponent component in battery.Components)
						if (catalog.TryGetUnit(component.UnitDefinitionId, out UnitDefinition componentDefinition))
							AddUnitDefinition(componentDefinition, component.Count,
								componentDefinition.DefaultLoadout ?? Array.Empty<LoadoutEntry>());
					if (!string.IsNullOrWhiteSpace(asset.PowerSourceAssetRequestId))
						relationships.Add($"直接供电：{asset.PowerSourceAssetRequestId} → {asset.RequestId} 内全部外接负载");
					continue;
				}

				if (!catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition))
				{
					issues.Add($"资产 {asset.RequestId} 的单位定义不存在，无法展开预览。");
					continue;
				}
			IReadOnlyList<LoadoutEntry> loadout = asset.InitialLoadout ?? new List<LoadoutEntry>();
			if (!catalog.UnitCosts.TryBuildUnitLines(definition, loadout,
				out IReadOnlyList<BudgetCostLine> unitLines, out _, out string unitReason))
				issues.Add($"资产 {asset.RequestId} 无法报价：{unitReason}");
			else
				AddCostLines(unitLines, asset.Kind != BudgetScenarioAssetKind.ScenarioGrant);
			AddUnitDefinition(definition, 1, loadout);
			if (!string.IsNullOrWhiteSpace(asset.CommandRootAssetRequestId))
				relationships.Add($"指挥关联：{asset.RequestId} → {asset.CommandRootAssetRequestId}");
			if (!string.IsNullOrWhiteSpace(asset.PowerSourceAssetRequestId))
				relationships.Add($"直接供电：{asset.PowerSourceAssetRequestId} → {asset.RequestId}");
			else if (definition.PowerDemandKw > 0.0)
				relationships.Add($"缺少直接电源：{asset.RequestId}（{definition.PowerDemandKw:0.###} kW）");
			if (definition.AirDefenseRole == AirDefenseComponentRole.Launcher
				&& string.IsNullOrWhiteSpace(asset.CommandRootAssetRequestId))
				relationships.Add($"缺少指挥/搜索火控关联：{asset.RequestId}（独立发射架不能单独交战）");
			else if (definition.AirDefenseRole is AirDefenseComponentRole.IntegratedFireUnit
				or AirDefenseComponentRole.AutonomousFireUnit)
				relationships.Add($"独立火控例外：{asset.RequestId}（{definition.AirDefenseRole}）无需外部指挥根");
			if (asset.CommandRootAssetRequestId is null && asset.PowerSourceAssetRequestId is null
				&& definition.PowerDemandKw <= 0.0 && definition.AirDefenseRole != AirDefenseComponentRole.Launcher)
				continue;
		}
		}
		catch (OverflowException)
		{
			issues.Add("部署组成、成本或物流需求超出可安全累计的范围。");
		}

		if (!TryCreateFromTemplate(template, catalog, mapLibrary,
			requireEveryEventObjectiveToHaveAction: false, out SimulationWorld? previewWorld, out string validationReason))
			issues.Add(validationReason);
		else if (previewWorld is not null)
		{
			foreach (Unit root in previewWorld.Units.Where(unit => unit.IsAlive
				&& unit.Definition.AirDefenseRole == AirDefenseComponentRole.CommandPost))
			{
				Unit[] members = previewWorld.GetCommandGroupMembers(root).ToArray();
				if (members.Length > 1)
					relationships.Add($"阵地组：{root.Definition.Id} 根，成员 {string.Join("、", members.Where(member => member.Id != root.Id).Select(member => member.Definition.Id))}");
			}
			foreach (Unit consumer in previewWorld.Units.Where(unit => unit.PowerSourceUnitId.HasValue))
				if (previewWorld.GetUnit(consumer.PowerSourceUnitId!.Value) is Unit source)
					relationships.Add($"已验证供电边：{source.Definition.Id} → {consumer.Definition.Id}");
		}

		BudgetCostLine[] summarizedCosts = costQuantities.OrderBy(pair => pair.Key.Kind)
			.ThenBy(pair => pair.Key.ItemId, StringComparer.OrdinalIgnoreCase)
			.Select(pair => new BudgetCostLine
			{
				Kind = pair.Key.Kind,
				ItemId = pair.Key.ItemId,
				Quantity = checked((int)Math.Min(int.MaxValue, pair.Value)),
				UnitPriceUsd = pair.Key.UnitPriceUsd,
				LineTotalUsd = costTotals[pair.Key]
			}).ToArray();
		BudgetScenarioCompositionLine[] summarizedComposition = composition.Values
			.OrderBy(value => value.Definition.Name, StringComparer.Ordinal)
			.Select(value => new BudgetScenarioCompositionLine(value.Definition.Id,
				value.Definition.Name, value.Count)).ToArray();
		BudgetScenarioLogisticsNeed[] summarizedNeeds = needs
			.OrderBy(pair => pair.Key.Purpose, StringComparer.Ordinal)
			.ThenBy(pair => pair.Value.Name, StringComparer.Ordinal)
			.Select(pair => new BudgetScenarioLogisticsNeed(pair.Key.MaterialId, pair.Value.Name,
				pair.Value.Quantity, pair.Value.UnitLabel,
				double.IsFinite(pair.Value.MassKg) ? pair.Value.MassKg : double.NaN, pair.Key.Purpose)).ToArray();
		return new BudgetScenarioPlacementPreview(template.InitialAssets?.Count ?? 0, unitCount,
			estimatedValue, purchaseCost, previewWorld?.Units.Count(unit => unit.IsAlive
				&& unit.Definition.AirDefenseRole == AirDefenseComponentRole.CommandPost
				&& previewWorld.GetCommandGroupMembers(unit).Count > 1) ?? 0,
			previewWorld?.Units.Count(unit => unit.PowerSourceUnitId.HasValue) ?? 0,
			summarizedComposition, relationships.Distinct(StringComparer.Ordinal).ToArray(),
			summarizedCosts, summarizedNeeds, issues.Distinct(StringComparer.Ordinal).ToArray());
	}

	private static bool TryCreateFromTemplate(BudgetScenarioTemplate? template,
		SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		bool requireEveryEventObjectiveToHaveAction,
		out SimulationWorld? world, out string reason)
		=> TryCreateFromTemplate(template, catalog, mapLibrary, requireEveryEventObjectiveToHaveAction,
			out world, out reason, out _);

	private static bool TryCreateFromTemplate(BudgetScenarioTemplate? template,
		SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		bool requireEveryEventObjectiveToHaveAction,
		out SimulationWorld? world, out string reason, out BudgetScenarioValidationIssue? issue)
	{
		world = null;
		issue = null;
		if (template is null || catalog is null)
		{
			reason = "预算关卡模板或内容目录为空。";
			issue = CreateValidationIssue("scenario.context.missing", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.Scenario, template?.Rules?.ScenarioId, "scenario");
			return false;
		}
		if (!TryValidateTemplateShape(template, catalog,
			requireEveryEventObjectiveToHaveAction, out reason, out issue))
			return false;

		BattlefieldPreset? preset = null;
		TerrainMapLibraryEntry? mapEntry = null;
		if (template.TerrainMapIdentity is not null)
		{
			if (mapLibrary is null || !mapLibrary.TryResolve(template.TerrainMapIdentity, out mapEntry)
				|| mapEntry is null)
			{
				reason = "预算关卡引用的地图缺失、版本不匹配或内容指纹已改变。";
				issue = CreateValidationIssue("map.identity.unresolved", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.Map, template.TerrainMapIdentity.Id,
					"terrainMapIdentity");
				return false;
			}
			preset = mapEntry.BattlefieldPreset;
			if (!string.IsNullOrWhiteSpace(template.BattlefieldPresetId)
				&& !string.Equals(template.BattlefieldPresetId, preset.Id, StringComparison.Ordinal))
			{
				reason = "预算关卡的地图预设 ID 与固定地图包身份不一致。";
				issue = CreateValidationIssue("map.preset.identity-mismatch", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.Map, template.TerrainMapIdentity.Id,
					"battlefieldPresetId");
				return false;
			}
		}
		else if (!string.IsNullOrWhiteSpace(template.BattlefieldPresetId))
		{
			preset = catalog.BattlefieldPresets.FirstOrDefault(candidate =>
				string.Equals(candidate.Id, template.BattlefieldPresetId, StringComparison.Ordinal));
			if (preset is null)
			{
				reason = "预算关卡引用的内置地图预设不存在。";
				issue = CreateValidationIssue("map.preset.missing", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.Map, template.BattlefieldPresetId,
					"battlefieldPresetId");
				return false;
			}
		}

		double widthKm = preset?.WidthKm ?? template.MapWidthKm;
		double heightKm = preset?.HeightKm ?? template.MapHeightKm;
		if (!double.IsFinite(widthKm) || !double.IsFinite(heightKm)
			|| widthKm < SimulationWorld.MinimumMapWidthKm || widthKm > SimulationWorld.MaximumMapWidthKm
			|| heightKm < SimulationWorld.MinimumMapHeightKm || heightKm > SimulationWorld.MaximumMapHeightKm
			|| (preset is not null && ((template.MapWidthKm > 0.0 && Math.Abs(template.MapWidthKm - widthKm) > 1e-9)
				|| (template.MapHeightKm > 0.0 && Math.Abs(template.MapHeightKm - heightKm) > 1e-9))))
		{
			reason = "预算关卡地图尺寸无效或与引用地图不一致。";
			issue = CreateValidationIssue("map.bounds.invalid", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.Map,
				template.TerrainMapIdentity?.Id ?? template.BattlefieldPresetId,
				"mapWidthKm/mapHeightKm");
			return false;
		}
		if (!TryValidateInitialAiTaskCoordinates(template.InitialAiTasks, widthKm, heightKm,
			out reason, out BudgetScenarioInitialAiTask? invalidTask))
		{
			issue = CreateValidationIssue("ai-task.coordinates.out-of-bounds", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.InitialAiTask, invalidTask?.Id,
				"waypoints", invalidTask?.WaypointXKm, invalidTask?.WaypointYKm);
			return false;
		}

		SimulationWorld candidateWorld = new(template.WorldSeed, catalog)
		{
			Mode = GameMode.FreeBattle,
			IsPaused = true
		};
		candidateWorld.SetBattlefieldSize(widthKm, heightKm);
		if (preset is not null && !(mapEntry is null
			? candidateWorld.ApplyBattlefieldPreset(preset, out reason)
			: candidateWorld.ApplyBattlefieldPreset(preset, mapEntry, out reason)))
		{
			issue = CreateValidationIssue("map.apply.failed", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.Map,
				template.TerrainMapIdentity?.Id ?? preset.Id, "terrain");
			return false;
		}
		if (!candidateWorld.TryBeginBudgetMatch(template.Rules,
			requireEveryEventObjectiveToHaveAction, out reason))
		{
			issue = CreateValidationIssue("rules.budget-or-price.invalid", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.Rules, template.Rules.ScenarioId,
				"initialBudgetUsd/pricePolicyVersion/priceCatalogFingerprint");
			return false;
		}

		Dictionary<string, int> createdInitialUnitIds = new(StringComparer.Ordinal);
		Dictionary<string, IReadOnlyList<Unit>> createdInitialAssets = new(StringComparer.Ordinal);
		foreach (BudgetScenarioInitialAsset asset in template.InitialAssets)
		{
			Unit? createdUnit = null;
			 switch (asset.Kind)
			{
			case BudgetScenarioAssetKind.ScenarioGrant:
				if (!candidateWorld.TryAddBudgetScenarioSetupGrant(asset.RequestId, asset.DefinitionId, asset.Faction,
					asset.XKm, asset.YKm, asset.InitialLoadout, out createdUnit, out reason,
					asset.FrozenGrantValueUsd)
						|| createdUnit == null)
					{
						issue = CreateValidationIssue("asset.deployment.invalid", BudgetScenarioValidationSeverity.Error,
							reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
							"definitionId/faction/position/initialLoadout", asset.XKm, asset.YKm);
						return false;
					}
					createdInitialUnitIds.Add(asset.RequestId, createdUnit.Id);
					createdInitialAssets.Add(asset.RequestId, Array.AsReadOnly(new[] { createdUnit }));
					break;
				case BudgetScenarioAssetKind.PurchasedUnit:
					if (!candidateWorld.TryGetBudgetScenarioSetupPurchaseQuote(asset.DefinitionId, asset.Faction,
						asset.XKm, asset.YKm, asset.InitialLoadout, out BudgetPurchaseQuote? unitQuote, out reason)
						|| unitQuote is null)
					{
						issue = CreateValidationIssue("asset.purchase-quote.invalid", BudgetScenarioValidationSeverity.Error,
							reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
							"definitionId/faction/position/initialLoadout", asset.XKm, asset.YKm);
						return false;
					}
					if (!candidateWorld.TryCommitBudgetScenarioSetupPurchase(asset.RequestId, unitQuote,
						null, out createdUnit, out _, out reason) || createdUnit is null)
					{
						issue = CreateValidationIssue("asset.purchase-commit.invalid", BudgetScenarioValidationSeverity.Error,
							reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
							"initialPurchaseCostUsd", asset.XKm, asset.YKm);
						return false;
					}
					createdInitialUnitIds.Add(asset.RequestId, createdUnit.Id);
					createdInitialAssets.Add(asset.RequestId, Array.AsReadOnly(new[] { createdUnit }));
					break;
				case BudgetScenarioAssetKind.PurchasedBattery:
					if (!candidateWorld.TryGetBudgetScenarioSetupBatteryPurchaseQuote(asset.BatteryTemplateId,
						asset.Faction, asset.XKm, asset.YKm, out BudgetPurchaseQuote? batteryQuote, out reason)
						|| batteryQuote is null
						|| !candidateWorld.TryCommitBudgetScenarioSetupBatteryPurchase(asset.RequestId, batteryQuote,
							out IReadOnlyList<Unit> batteryUnits, out _, out reason))
					{
						issue = CreateValidationIssue("asset.battery-purchase.invalid", BudgetScenarioValidationSeverity.Error,
							reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
							"batteryTemplateId/faction/position/initialPurchaseCostUsd", asset.XKm, asset.YKm);
						return false;
					}
					createdInitialAssets.Add(asset.RequestId, batteryUnits);
					break;
				default:
					reason = "预算关卡包含尚不支持的初始资产类型。";
					issue = CreateValidationIssue("asset.kind.unsupported", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
						"kind", asset.XKm, asset.YKm);
					return false;
			}
			if (asset.InitialAirState is not null
				|| (asset.InitialHeadingDegrees.HasValue && createdUnit?.IsAirUnit == true))
			{
				if (createdUnit is null
					|| !candidateWorld.TryApplyScenarioInitialAirState(createdUnit, asset.InitialAirState,
						asset.InitialHeadingDegrees, out reason))
				{
					issue = CreateValidationIssue("asset.air-state.invalid", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
						"initialAirState", asset.XKm, asset.YKm);
					return false;
				}
			}
			else if (asset.InitialHeadingDegrees is double initialHeadingDegrees
				&& !candidateWorld.TryApplyScenarioInitialHeading(createdUnit, initialHeadingDegrees, out reason))
			{
				issue = CreateValidationIssue("asset.heading.invalid", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialHeadingDegrees", asset.XKm, asset.YKm);
				return false;
			}
			if (asset.InitialHealthFraction is double healthFraction
				&& (createdUnit is null
					|| !candidateWorld.TryApplyScenarioInitialHealthFraction(createdUnit, healthFraction, out reason)))
			{
				issue = CreateValidationIssue("asset.health.invalid", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialHealthFraction", asset.XKm, asset.YKm);
				return false;
			}
			if (asset.InitialSensorState is not null
				&& (createdUnit is null
					|| !candidateWorld.TryApplyScenarioInitialSensorState(createdUnit, asset.InitialSensorState, out reason)))
			{
				issue = CreateValidationIssue("asset.sensor-state.invalid", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialSensorState", asset.XKm, asset.YKm);
				return false;
			}
			if (asset.InitialAutoControlEnabled.HasValue
				&& (createdUnit is null
					|| !candidateWorld.TryApplyScenarioInitialControlState(createdUnit,
						asset.InitialAutoControlEnabled, out reason)))
			{
				issue = CreateValidationIssue("asset.control-state.invalid", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialAutoControlEnabled", asset.XKm, asset.YKm);
				return false;
			}
			if (asset.InitialLogisticsStorageCapacityKg.HasValue || asset.InitialLogisticsInventory.Count > 0)
			{
				bool applied = false;
				reason = string.Empty;
				if (asset.Kind == BudgetScenarioAssetKind.ScenarioGrant && createdUnit is not null)
					applied = candidateWorld.TryApplyScenarioInitialLogisticsState(asset.RequestId, createdUnit,
						asset.InitialLogisticsStorageCapacityKg, asset.InitialLogisticsInventory, out reason);
				else
					reason = "初始后勤状态只能配置在单单位场景授予资产上。";
				if (!applied)
				{
					issue = CreateValidationIssue("asset.initial-logistics-state.invalid", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
						"initialLogisticsStorageCapacityKg/initialLogisticsInventory", asset.XKm, asset.YKm);
					return false;
				}
			}
		}
		// Resolve authored relations only after every independent asset has a fresh identity in this
		// candidate world. No relationship is inferred from position, template proximity, or an older
		// runtime world; battery-internal command links are already created by Core's battery factory.
		foreach (BudgetScenarioInitialAsset asset in template.InitialAssets)
		{
			if (!string.IsNullOrWhiteSpace(asset.CommandRootAssetRequestId))
			{
				if (asset.Kind == BudgetScenarioAssetKind.PurchasedBattery
					|| !createdInitialAssets.TryGetValue(asset.RequestId, out IReadOnlyList<Unit>? memberUnits)
					|| memberUnits.Count != 1
					|| !createdInitialAssets.TryGetValue(asset.CommandRootAssetRequestId, out IReadOnlyList<Unit>? rootUnits)
					|| rootUnits.Count != 1)
				{
					reason = $"初始资产 {asset.RequestId} 的指挥根引用必须指向同一关卡内的单单位资产；防空编组不能再嵌套关联。";
					issue = CreateValidationIssue("asset.command-root.invalid", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
						"commandRootAssetRequestId", asset.XKm, asset.YKm);
					return false;
				}
				if (!candidateWorld.TrySetInitialScenarioCommandRootAssociation(memberUnits[0], rootUnits[0], out reason))
				{
					reason = $"初始资产 {asset.RequestId} 的指挥根关系无效：{reason}";
					issue = CreateValidationIssue("asset.command-root.invalid", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
						"commandRootAssetRequestId", asset.XKm, asset.YKm);
					return false;
				}
			}

			if (string.IsNullOrWhiteSpace(asset.PowerSourceAssetRequestId))
				continue;
			if (!createdInitialAssets.TryGetValue(asset.PowerSourceAssetRequestId, out IReadOnlyList<Unit>? sourceUnits)
				|| sourceUnits.Count != 1)
			{
				reason = $"初始资产 {asset.RequestId} 的直接电源引用必须指向同一关卡内的单单位电源资产。";
				issue = CreateValidationIssue("asset.power-source.invalid", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"powerSourceAssetRequestId", asset.XKm, asset.YKm);
				return false;
			}
			if (!createdInitialAssets.TryGetValue(asset.RequestId, out IReadOnlyList<Unit>? poweredAssetUnits))
			{
				reason = $"初始资产 {asset.RequestId} 的直接供电目标没有生成实体。";
				issue = CreateValidationIssue("asset.power-target.invalid", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"powerSourceAssetRequestId", asset.XKm, asset.YKm);
				return false;
			}
			Unit[] consumers = poweredAssetUnits.Where(unit => unit.Definition.PowerDemandKw > 0.0).ToArray();
			if (consumers.Length == 0)
			{
				reason = $"初始资产 {asset.RequestId} 没有声明外接电力负载，不能建立直接供电关系。";
				issue = CreateValidationIssue("asset.power-target.has-no-load", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"powerSourceAssetRequestId", asset.XKm, asset.YKm);
				return false;
			}
			foreach (Unit consumer in consumers)
			{
				if (!candidateWorld.TryConnectPowerSource(sourceUnits[0], consumer, out reason))
				{
					reason = $"初始资产 {asset.RequestId} 的直接供电关系无效：{reason}";
					issue = CreateValidationIssue("asset.power-link.invalid", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
						"powerSourceAssetRequestId", asset.XKm, asset.YKm);
					return false;
				}
			}
		}

		foreach (Unit unit in candidateWorld.Units)
		{
			if (unit.Definition.PowerDemandKw > 0.0 && !unit.PowerSourceUnitId.HasValue)
			{
				BudgetScenarioInitialAsset owner = template.InitialAssets.First(asset =>
					createdInitialAssets.TryGetValue(asset.RequestId, out IReadOnlyList<Unit>? units)
					&& units.Any(created => created.Id == unit.Id));
				reason = $"初始资产 {owner.RequestId} 的 {unit.Definition.Name} 缺少必要直接电源；请明确选择同阵营、容量及距离有效的电源，独立供电平台不受此项限制。";
				issue = CreateValidationIssue("asset.power-source.required", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, owner.RequestId,
					"powerSourceAssetRequestId", owner.XKm, owner.YKm);
				return false;
			}
			if (unit.Definition.AirDefenseRole == AirDefenseComponentRole.Launcher
				&& !candidateWorld.GetAirDefenseBatteryStatus(unit).CanEngage)
			{
				BudgetScenarioInitialAsset owner = template.InitialAssets.First(asset =>
					createdInitialAssets.TryGetValue(asset.RequestId, out IReadOnlyList<Unit>? units)
					&& units.Any(created => created.Id == unit.Id));
				reason = $"初始资产 {owner.RequestId} 的 {unit.Definition.Name} 缺少必要的同系统指挥根/搜索与火控雷达关系；请加入有效阵地组。具备集成或自主火控能力的独立平台按其Core角色保留例外。";
				issue = CreateValidationIssue("asset.command-root.required", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, owner.RequestId,
					"commandRootAssetRequestId", owner.XKm, owner.YKm);
				return false;
			}
		}

		foreach (BudgetScenarioInitialAiTask authoredTask in template.InitialAiTasks)
		{
			if (!createdInitialUnitIds.TryGetValue(authoredTask.UnitAssetRequestId, out int assignedUnitId)
				|| candidateWorld.GetUnit(assignedUnitId) is not Unit assignedUnit
				|| !candidateWorld.TryAssignScenarioInitialAiTask(assignedUnit, authoredTask, out reason))
			{
				issue = CreateValidationIssue("ai-task.assignment.invalid", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAiTask, authoredTask.Id,
					"unitAssetRequestId/waypoints", authoredTask.WaypointXKm, authoredTask.WaypointYKm);
				return false;
			}
		}
		if (!candidateWorld.TryValidateActiveBudgetMissionObjectives(out reason))
		{
			issue = CreateValidationIssue("objective.runtime-validation.failed", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.Rules, template.Rules.ScenarioId,
				"missionObjectiveSets");
			return false;
		}

		world = candidateWorld;
		reason = string.Empty;
		return true;
	}

	private static BudgetScenarioTemplate CreateStarterDefenseTemplate(SimulationContentCatalog catalog) => new()
	{
		WorldSeed = 7919,
		MapWidthKm = 300.0,
		MapHeightKm = 210.0,
		Rules = new BudgetMatchRules
		{
			ScenarioId = StarterDefenseScenarioId,
			ScenarioName = "边境预警 · 初始防御",
			ScenarioBriefing = "FPS-117 已发现红方 Su-34 编队接近；利用有限资金部署防空力量。",
			PlayerObjective = "保住蓝方大本营，并消灭所有进攻单位及其仍在飞行的攻击武器。",
			ScenarioVersion = 1,
			PlayerFaction = Faction.Defender,
			DefenderInitialBudgetUsd = 500_000_000,
			AttackerInitialBudgetUsd = 300_000_000,
			PricePolicyVersion = catalog.UnitCosts.PolicyVersion,
			PriceCatalogFingerprint = catalog.UnitCosts.Fingerprint,
			AllowedUnitDefinitionIds = catalog.GetDeployableUnits().Select(definition => definition.Id).ToList(),
			DeploymentZones =
			[
				new() { Faction = Faction.Defender, MinimumXKm = 0.0, MaximumXKm = 180.0, MinimumYKm = 0.0, MaximumYKm = 210.0 },
				new() { Faction = Faction.Attacker, MinimumXKm = 180.0, MaximumXKm = 300.0, MinimumYKm = 0.0, MaximumYKm = 210.0 }
			]
		},
		InitialAiTasks =
		[
			new BudgetScenarioInitialAiTask
			{
				Id = "starter.attacker.approach",
				UnitAssetRequestId = "starter-hostile-aircraft",
				Kind = UnitMissionTaskKind.MoveToWaypoint,
				WaypointXKm = 220.0,
				WaypointYKm = 105.0
			}
		],
		InitialAssets =
		[
			new() { RequestId = "starter-headquarters", Kind = BudgetScenarioAssetKind.ScenarioGrant, DefinitionId = "hq", Faction = Faction.Defender, XKm = 40.0, YKm = 105.0 },
			new() { RequestId = "starter-warning-radar", Kind = BudgetScenarioAssetKind.ScenarioGrant, DefinitionId = "fps117", Faction = Faction.Defender, XKm = 80.0, YKm = 105.0 },
			new() { RequestId = "starter-hostile-aircraft", Kind = BudgetScenarioAssetKind.ScenarioGrant, DefinitionId = "su34", Faction = Faction.Attacker, XKm = 280.0, YKm = 105.0 },
			new() { RequestId = "starter-attacker-airport", Kind = BudgetScenarioAssetKind.ScenarioGrant, DefinitionId = "airport", Faction = Faction.Attacker, XKm = 260.0, YKm = 175.0 }
		]
	};

	private static BudgetScenarioTemplate? CreateStarterAttackTemplate(SimulationContentCatalog catalog, out string reason)
	{
		reason = string.Empty;
		AirDefenseBatteryTemplate? defenseBattery = catalog.AirDefenseBatteryTemplates.FirstOrDefault(template =>
			string.Equals(template.Id, "s300pmu2_component_fire_unit", StringComparison.OrdinalIgnoreCase));
		if (defenseBattery is null
			|| !catalog.UnitCosts.TryBuildBatteryLines(defenseBattery, catalog,
				out _, out long defenderInitialBudgetUsd, out reason))
		{
			if (string.IsNullOrWhiteSpace(reason))
				reason = "进攻训练关缺少可用的 AI 初始防空编组。";
			return null;
		}
		reason = string.Empty;
		return new BudgetScenarioTemplate
		{
			WorldSeed = 7920,
			MapWidthKm = 300.0,
			MapHeightKm = 210.0,
			Rules = new BudgetMatchRules
			{
				ScenarioId = StarterAttackScenarioId,
				ScenarioName = "突防训练 · 初始进攻",
				ScenarioBriefing = "红方从西侧进入交战区；蓝方大本营由 AI 操作的 S-300PMU2 火力单元防守。",
				PlayerObjective = "摧毁蓝方大本营；若红方单位及其在途攻击武器全部失效则任务失败。",
				ScenarioVersion = 1,
				PlayerFaction = Faction.Attacker,
				DefenderInitialBudgetUsd = defenderInitialBudgetUsd,
				AttackerInitialBudgetUsd = 500_000_000,
				PricePolicyVersion = catalog.UnitCosts.PolicyVersion,
				PriceCatalogFingerprint = catalog.UnitCosts.Fingerprint,
				AllowedUnitDefinitionIds = catalog.GetDeployableUnits().Select(definition => definition.Id).ToList(),
				DeploymentZones =
				[
					new() { Faction = Faction.Attacker, MinimumXKm = 0.0, MaximumXKm = 120.0, MinimumYKm = 0.0, MaximumYKm = 210.0 },
					new() { Faction = Faction.Defender, MinimumXKm = 180.0, MaximumXKm = 300.0, MinimumYKm = 0.0, MaximumYKm = 210.0 }
				]
			},
			InitialAssets =
			[
				new() { RequestId = "attack-starter-headquarters", Kind = BudgetScenarioAssetKind.ScenarioGrant, DefinitionId = "hq", Faction = Faction.Defender, XKm = 270.0, YKm = 105.0 },
				new() { RequestId = "attack-starter-ai-airport", Kind = BudgetScenarioAssetKind.ScenarioGrant, DefinitionId = "airport", Faction = Faction.Defender, XKm = 285.0, YKm = 175.0 },
				new() { RequestId = "attack-starter-ai-defense-purchase", Kind = BudgetScenarioAssetKind.PurchasedBattery, BatteryTemplateId = defenseBattery.Id, Faction = Faction.Defender, XKm = 210.0, YKm = 105.0 }
			]
		};
	}

	internal static bool TryNormalizeMissionObjectiveSets(IReadOnlyList<BudgetScenarioObjectiveSet>? source,
		out List<BudgetScenarioObjectiveSet> normalized, out string reason)
	{
		normalized = new List<BudgetScenarioObjectiveSet>();
		if (source is null)
		{
			reason = "预算关卡目标集合为空引用。";
			return false;
		}
		if (source.Count == 0)
		{
			reason = string.Empty;
			return true;
		}
		if (source.Count != 2)
		{
			reason = "启用作者化胜负目标时，必须分别定义进攻方和防守方目标。";
			return false;
		}

		var factions = new HashSet<Faction>();
		var objectiveIds = new HashSet<string>(StringComparer.Ordinal);
		var rewardedAssetRequestIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (BudgetScenarioObjectiveSet? set in source)
		{
			if (set is null || !Enum.IsDefined(typeof(Faction), set.VictoryFaction)
				|| !factions.Add(set.VictoryFaction)
				|| !Enum.IsDefined(typeof(BudgetScenarioObjectiveCompletionMode), set.CompletionMode)
				|| set.Conditions is null || set.Conditions.Count is < 1 or > 32)
			{
				reason = "每个阵营只能有一个有效目标组，且至少包含一个目标条件。";
				return false;
			}

			foreach (BudgetScenarioObjective? objective in set.Conditions)
			{
				if (objective is null || !IsValidScenarioId(objective.Id)
					|| !objectiveIds.Add(objective.Id)
					|| !Enum.IsDefined(typeof(BudgetScenarioObjectiveKind), objective.Kind)
					|| !double.IsFinite(objective.RequiredSimulationSeconds)
					|| objective.RequiredSimulationSeconds < 0.0
					|| objective.RequiredSimulationSeconds > 86_400.0
					|| !double.IsFinite(objective.VictoryWeight)
					|| objective.VictoryWeight <= 0.0 || objective.VictoryWeight > 1000.0
					|| objective.StrategicValueUsd < 0
					|| objective.StrategicValueUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd
					|| objective.TargetRewardUsd < 0
					|| objective.TargetRewardUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd
					|| (objective.StackWithUnitKillReward && objective.TargetRewardUsd <= 0)
					|| (objective.TargetRewardUsd > 0 && objective.StrategicValueUsd <= 0)
					|| (objective.Kind != BudgetScenarioObjectiveKind.DestroyAsset
						&& (objective.StrategicValueUsd != 0 || objective.TargetRewardUsd != 0
							|| objective.StackWithUnitKillReward)))
				{
					reason = "关卡目标条件身份、类型或仿真时间无效/重复。";
					return false;
				}

				bool hasAssetReference = !string.IsNullOrWhiteSpace(objective.AssetRequestId);
				switch (objective.Kind)
				{
					case BudgetScenarioObjectiveKind.DestroyAsset:
						if (!hasAssetReference || !IsValidScenarioRequestId(objective.AssetRequestId)
							|| objective.TargetFaction.HasValue || objective.RequiredSimulationSeconds != 0.0)
						{
							reason = $"摧毁目标 {objective.Id} 必须引用稳定初始资产 ID，且不能携带其他条件参数。";
							return false;
						}
						if (objective.TargetRewardUsd > 0
							&& !rewardedAssetRequestIds.Add(objective.AssetRequestId))
						{
							reason = $"战略资产 {objective.AssetRequestId} 不能通过多个目标规则重复定义一次性奖励。";
							return false;
						}
						break;
					case BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime:
						if (!hasAssetReference || !IsValidScenarioRequestId(objective.AssetRequestId)
							|| objective.TargetFaction.HasValue || objective.RequiredSimulationSeconds <= 0.0)
						{
							reason = $"坚守目标 {objective.Id} 必须引用稳定初始资产 ID 和正仿真时长。";
							return false;
						}
						break;
					case BudgetScenarioObjectiveKind.EliminateFaction:
						if (hasAssetReference || !objective.TargetFaction.HasValue
							|| !Enum.IsDefined(typeof(Faction), objective.TargetFaction.Value)
							|| objective.TargetFaction.Value == set.VictoryFaction
							|| objective.RequiredSimulationSeconds != 0.0)
						{
							reason = $"歼灭目标 {objective.Id} 必须指定敌对阵营，不能同时引用资产或时间。";
							return false;
						}
						break;
					case BudgetScenarioObjectiveKind.EventTriggered:
						if (hasAssetReference || objective.TargetFaction.HasValue
							|| objective.RequiredSimulationSeconds != 0.0)
						{
							reason = $"事件目标 {objective.Id} 不能携带资产、阵营或时间参数。";
							return false;
						}
						break;
				}
			}
			normalized.Add(SimulationWorld.CloneObjectiveSet(set));
		}

		if (!factions.Contains(Faction.Attacker) || !factions.Contains(Faction.Defender))
		{
			reason = "作者化关卡必须分别定义进攻方和防守方的胜利条件。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	internal static bool TryValidateMissionObjectiveAssetReferences(
		IReadOnlyList<BudgetScenarioObjectiveSet>? objectiveSets,
		IReadOnlyList<BudgetScenarioInitialAsset>? initialAssets, out string reason)
	{
		if (!TryNormalizeMissionObjectiveSets(objectiveSets,
			out List<BudgetScenarioObjectiveSet> normalized, out reason))
			return false;
		if (normalized.Count == 0)
		{
			reason = string.Empty;
			return true;
		}
		if (initialAssets is null)
		{
			reason = "关卡目标无法绑定初始资产清单。";
			return false;
		}

		var assetsByRequestId = new Dictionary<string, BudgetScenarioInitialAsset>(StringComparer.Ordinal);
		foreach (BudgetScenarioInitialAsset? asset in initialAssets)
		{
			if (asset is null || string.IsNullOrWhiteSpace(asset.RequestId)
				|| !assetsByRequestId.TryAdd(asset.RequestId, asset))
			{
				reason = "关卡初始资产 ID 无效或重复，无法校验任务目标引用。";
				return false;
			}
		}

		foreach (BudgetScenarioObjectiveSet set in normalized)
		{
			foreach (BudgetScenarioObjective objective in set.Conditions)
			{
				if (objective.Kind is BudgetScenarioObjectiveKind.EliminateFaction
					or BudgetScenarioObjectiveKind.EventTriggered)
					continue;
				if (!assetsByRequestId.TryGetValue(objective.AssetRequestId, out BudgetScenarioInitialAsset? asset)
					|| asset.Kind != BudgetScenarioAssetKind.ScenarioGrant)
				{
					reason = $"关卡目标 {objective.Id} 必须引用一个稳定且由作者授予的初始资产。";
					return false;
				}
				bool correctSide = objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
					? asset.Faction != set.VictoryFaction
					: asset.Faction == set.VictoryFaction;
				if (!correctSide)
				{
					reason = $"关卡目标 {objective.Id} 引用资产所属阵营与目标类型不匹配。";
					return false;
				}
			}
		}
		reason = string.Empty;
		return true;
	}

	internal static bool TryValidateMissionObjectiveAssetReferences(
		IReadOnlyList<BudgetScenarioObjectiveSet>? objectiveSets,
		IReadOnlyList<BudgetLedgerEntry>? ledger, out string reason)
	{
		if (!TryNormalizeMissionObjectiveSets(objectiveSets,
			out List<BudgetScenarioObjectiveSet> normalized, out reason))
			return false;
		if (normalized.Count == 0)
		{
			reason = string.Empty;
			return true;
		}
		if (ledger is null)
		{
			reason = "预算存档缺少可验证的目标资产账本。";
			return false;
		}

		var grantsByRequestId = new Dictionary<string, BudgetLedgerEntry>(StringComparer.Ordinal);
		foreach (BudgetLedgerEntry entry in ledger)
		{
			if (entry.Kind == BudgetLedgerEntryKind.ScenarioGrant
				&& !grantsByRequestId.TryAdd(entry.RequestId, entry))
			{
				reason = "预算存档中的关卡授予请求编号重复。";
				return false;
			}
		}

		foreach (BudgetScenarioObjectiveSet set in normalized)
		{
			foreach (BudgetScenarioObjective objective in set.Conditions)
			{
				if (objective.Kind is BudgetScenarioObjectiveKind.EliminateFaction
					or BudgetScenarioObjectiveKind.EventTriggered)
					continue;
				if (!grantsByRequestId.TryGetValue(objective.AssetRequestId, out BudgetLedgerEntry? grant)
					|| grant.Units.Count == 0)
				{
					reason = $"存档目标 {objective.Id} 未绑定到有效的初始授予资产。";
					return false;
				}
				bool correctSide = objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
					? grant.Faction != set.VictoryFaction
					: grant.Faction == set.VictoryFaction;
				if (!correctSide)
				{
					reason = $"存档目标 {objective.Id} 的初始资产阵营与目标类型不匹配。";
					return false;
				}
			}
		}
		reason = string.Empty;
		return true;
	}

	/// <summary>Validates editable scenario data without constructing simulation entities or advancing runtime state.</summary>
	public static bool TryValidateTemplateAuthoringData(BudgetScenarioTemplate? template,
		SimulationContentCatalog? catalog, out string reason)
	{
		if (template is null || catalog is null)
		{
			reason = "预算关卡模板或内容目录为空。";
			return false;
		}
		return TryValidateTemplateShape(template, catalog,
			requireEveryEventObjectiveToHaveAction: false, out reason);
	}

	private static bool TryValidateTemplateShape(BudgetScenarioTemplate template,
		SimulationContentCatalog catalog, bool requireEveryEventObjectiveToHaveAction, out string reason)
		=> TryValidateTemplateShape(template, catalog, requireEveryEventObjectiveToHaveAction,
			out reason, out _);

	private static bool TryValidateTemplateShape(BudgetScenarioTemplate template,
		SimulationContentCatalog catalog, bool requireEveryEventObjectiveToHaveAction, out string reason,
		out BudgetScenarioValidationIssue? issue)
	{
		issue = null;
		BudgetMatchRules? rules = template.Rules;
		if (template.SchemaVersion != BudgetScenarioTemplate.CurrentSchemaVersion
			|| rules is null || !IsValidScenarioId(rules.ScenarioId)
			|| template.InitialAssets is null || template.InitialAssets.Count == 0
			|| template.InitialAssets.Count > 4096
			|| template.InitialAssets.Any(asset => asset is null
				|| !IsValidScenarioRequestId(asset.RequestId)
				|| !Enum.IsDefined(typeof(BudgetScenarioAssetKind), asset.Kind)
				|| !Enum.IsDefined(typeof(Faction), asset.Faction)
				|| !double.IsFinite(asset.XKm) || !double.IsFinite(asset.YKm)
				|| asset.InitialLoadout is null
				|| (asset.FrozenGrantValueUsd.HasValue
					&& (asset.Kind != BudgetScenarioAssetKind.ScenarioGrant
						|| asset.FrozenGrantValueUsd.Value <= 0
						|| asset.FrozenGrantValueUsd.Value > MaximumScenarioBudgetUsd))
				|| (asset.InitialLogisticsStorageCapacityKg.HasValue
					&& (!double.IsFinite(asset.InitialLogisticsStorageCapacityKg.Value)
						|| asset.InitialLogisticsStorageCapacityKg.Value <= 0.0
						|| asset.InitialLogisticsStorageCapacityKg.Value > 1_000_000_000.0))
				|| (asset.InitialHealthFraction.HasValue
					&& (!double.IsFinite(asset.InitialHealthFraction.Value)
						|| asset.InitialHealthFraction.Value <= 0.0 || asset.InitialHealthFraction.Value > 1.0))
				|| !IsValidInitialAirStateShape(asset.InitialAirState)
				|| !IsValidInitialLogisticsInventoryShape(asset.InitialLogisticsInventory)
				|| !IsValidInitialSensorStateShape(asset.InitialSensorState))
			|| template.InitialAssets.Select(asset => asset.RequestId)
				.Distinct(StringComparer.Ordinal).Count() != template.InitialAssets.Count)
		{
			reason = "预算关卡模板版本、稳定 ID、初始资产或请求编号无效。";
			issue = CreateValidationIssue("scenario.template.invalid", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.Scenario, rules?.ScenarioId, "template.initialAssets");
			return false;
		}
		foreach (BudgetScenarioInitialAsset asset in template.InitialAssets)
		{
			if (template.SchemaVersion < BudgetScenarioTemplate.InitialLogisticsInventorySchemaVersion
				&& (asset.InitialLogisticsInventory.Count > 0 || asset.InitialLogisticsStorageCapacityKg.HasValue))
			{
				reason = $"旧版预算关模板不能声明初始后勤库存：{asset.RequestId}。";
				issue = CreateValidationIssue("asset.initial-logistics-inventory.schema.unsupported",
					BudgetScenarioValidationSeverity.Error, reason, BudgetScenarioValidationTargetKind.InitialAsset,
					asset.RequestId, "initialLogisticsInventory", asset.XKm, asset.YKm);
				return false;
			}
			if (asset.InitialHeadingDegrees is double initialHeadingDegrees
				&& (!double.IsFinite(initialHeadingDegrees) || initialHeadingDegrees < 0.0 || initialHeadingDegrees >= 360.0))
			{
				reason = $"初始单位 {asset.RequestId} 的航向必须是0至360度范围内的有限数值。";
				issue = CreateValidationIssue("asset.heading.invalid", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialHeadingDegrees", asset.XKm, asset.YKm);
				return false;
			}
			if (template.SchemaVersion < BudgetScenarioTemplate.InitialHeadingSchemaVersion
				&& asset.InitialHeadingDegrees.HasValue)
			{
				reason = "旧版预算关模板不能声明尚未支持的通用初始航向字段。";
				issue = CreateValidationIssue("asset.heading.schema.unsupported", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialHeadingDegrees", asset.XKm, asset.YKm);
				return false;
			}
			if (template.SchemaVersion >= BudgetScenarioTemplate.InitialHeadingSchemaVersion
				&& asset.InitialAirState?.HeadingDegrees.HasValue == true)
			{
				reason = $"初始单位 {asset.RequestId} 的航向必须使用统一初态字段。";
				issue = CreateValidationIssue("asset.air-state.heading.duplicate", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialAirState.headingDegrees", asset.XKm, asset.YKm);
				return false;
			}
			bool hasBattery = !string.IsNullOrWhiteSpace(asset.BatteryTemplateId);
			bool hasUnit = !string.IsNullOrWhiteSpace(asset.DefinitionId);
			if (asset.Kind == BudgetScenarioAssetKind.PurchasedBattery)
			{
				if (!hasBattery || hasUnit || asset.InitialLoadout.Count != 0 || asset.InitialHealthFraction.HasValue
					|| asset.InitialLogisticsStorageCapacityKg.HasValue || asset.InitialLogisticsInventory.Count != 0
					|| asset.InitialSensorState is not null || asset.InitialAutoControlEnabled.HasValue
					|| asset.InitialHeadingDegrees.HasValue
					|| !catalog.AirDefenseBatteryTemplates.Any(battery => string.Equals(
						battery.Id, asset.BatteryTemplateId, StringComparison.OrdinalIgnoreCase)))
				{
					reason = $"初始编组 {asset.RequestId} 引用的防空套装无效。";
					issue = CreateValidationIssue("asset.battery.invalid", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
						"batteryTemplateId", asset.XKm, asset.YKm);
					return false;
				}
			}
			else if (!hasUnit || hasBattery || !catalog.TryGetUnit(asset.DefinitionId, out _))
			{
				reason = $"初始单位 {asset.RequestId} 引用的单位定义无效。";
				issue = CreateValidationIssue("asset.definition.missing", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"definitionId", asset.XKm, asset.YKm);
				return false;
			}
			else if (asset.InitialAutoControlEnabled == false && asset.Faction != rules.PlayerFaction)
			{
				reason = $"初始单位 {asset.RequestId} 只能在玩家阵营使用手动指挥模式。";
				issue = CreateValidationIssue("asset.manual-control.faction", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialAutoControlEnabled", asset.XKm, asset.YKm);
				return false;
			}
			else if (asset.InitialAirState is not null
				&& (!catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition airDefinition)
					|| airDefinition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)))
			{
				reason = $"初始飞行状态只能用于飞机或直升机：{asset.RequestId}。";
				issue = CreateValidationIssue("asset.air-state.platform", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialAirState", asset.XKm, asset.YKm);
				return false;
			}
			if (asset.InitialSensorState is BudgetScenarioInitialSensorState sensorState
				&& (!catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition sensorDefinition)
					|| (sensorState.RadarEmissionEnabled.HasValue
						&& !sensorDefinition.HasControllableRadarEmissionCapability)
					|| (sensorState.EsmEnabled.HasValue && !sensorDefinition.HasEsmReceiverCapability)))
			{
				reason = $"初始雷达/ESM状态与单位能力不匹配：{asset.RequestId}。";
				issue = CreateValidationIssue("asset.sensor-state.capability", BudgetScenarioValidationSeverity.Error,
					reason, BudgetScenarioValidationTargetKind.InitialAsset, asset.RequestId,
					"initialSensorState", asset.XKm, asset.YKm);
				return false;
			}
			if ((asset.InitialLogisticsStorageCapacityKg.HasValue || asset.InitialLogisticsInventory.Count > 0)
				&& asset.Kind != BudgetScenarioAssetKind.ScenarioGrant)
			{
				reason = $"初始后勤容量/库存属于场景授予资产，不能作为未计价的采购赠品：{asset.RequestId}。";
				issue = CreateValidationIssue("asset.initial-logistics-inventory.grant-only",
					BudgetScenarioValidationSeverity.Error, reason, BudgetScenarioValidationTargetKind.InitialAsset,
					asset.RequestId, "initialLogisticsInventory", asset.XKm, asset.YKm);
				return false;
			}
		}
		if (!TryValidateMissionObjectiveAssetReferences(rules.MissionObjectiveSets,
			template.InitialAssets, out reason))
		{
			issue = CreateValidationIssue("objective.asset-reference.invalid", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.Rules, rules.ScenarioId,
				"missionObjectiveSets.conditions.assetRequestId");
			return false;
		}
		if (!TryValidateInitialAiTaskReferences(template.InitialAiTasks, template.InitialAssets,
			rules, catalog, out reason))
		{
			issue = CreateValidationIssue("ai-task.reference.invalid", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.InitialAiTask,
				template.InitialAiTasks?.FirstOrDefault()?.Id, "initialAiTasks");
			return false;
		}
		if (!TryNormalizeReinforcementEvents(rules.ReinforcementEvents, catalog,
			rules.AllowedUnitDefinitionIds, rules.PlayerFaction, template.MapWidthKm, template.MapHeightKm,
			out List<BudgetScenarioReinforcementEvent> normalizedEvents, out reason))
		{
			issue = CreateValidationIssue("event.definition.invalid", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.ReinforcementEvent,
				rules.ReinforcementEvents?.FirstOrDefault()?.Id, "reinforcementEvents");
			return false;
		}
		if (!TryValidateReinforcementActionReferences(rules.ReinforcementEvents,
			template.InitialAssets, template.InitialAiTasks, rules.PlayerFaction,
			template.MapWidthKm, template.MapHeightKm,
			catalog, out reason, out string? invalidEventId))
		{
			issue = CreateValidationIssue("event.action-reference.invalid", BudgetScenarioValidationSeverity.Error,
				reason, BudgetScenarioValidationTargetKind.ReinforcementEvent,
				invalidEventId, "reinforcementEvents.actions");
			return false;
		}
		if (!TryValidateMissionObjectiveEventReferences(rules.MissionObjectiveSets,
			normalizedEvents, rules.PlayerFaction, requireEveryEventObjectiveToHaveAction,
			out reason, out string? invalidObjectiveEventId))
		{
			BudgetScenarioValidationIssue? unboundObjective = FindUnboundEventObjectiveWarnings(template).FirstOrDefault();
			issue = unboundObjective is not null
				? unboundObjective with
				{
					Code = "objective.event-action.required",
					Severity = BudgetScenarioValidationSeverity.Error,
					Message = reason
				}
				: invalidObjectiveEventId is not null
					? CreateValidationIssue("event.objective-reference.invalid", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.ReinforcementEvent,
						invalidObjectiveEventId, "reinforcementEvents.actions.targetObjectiveId")
					: CreateValidationIssue("objective.event-reference.invalid", BudgetScenarioValidationSeverity.Error,
						reason, BudgetScenarioValidationTargetKind.MissionObjective, null,
						"missionObjectiveSets.eventActions");
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static bool IsValidInitialAirStateShape(BudgetScenarioInitialAirState? state)
	{
		if (state is null)
			return true;
		bool hasAnyValue = state.HeadingDegrees.HasValue || state.AltitudeKm.HasValue
			|| state.TrueAirspeedKph.HasValue || state.FuelMassKg.HasValue;
		return hasAnyValue
			&& (!state.HeadingDegrees.HasValue || (double.IsFinite(state.HeadingDegrees.Value)
				&& state.HeadingDegrees.Value >= 0.0 && state.HeadingDegrees.Value < 360.0))
			&& (!state.AltitudeKm.HasValue || (double.IsFinite(state.AltitudeKm.Value)
				&& state.AltitudeKm.Value >= 0.0))
			&& (!state.TrueAirspeedKph.HasValue || (double.IsFinite(state.TrueAirspeedKph.Value)
				&& state.TrueAirspeedKph.Value >= 0.0))
			&& (!state.FuelMassKg.HasValue || (double.IsFinite(state.FuelMassKg.Value)
				&& state.FuelMassKg.Value >= 0.0));
	}

	private static bool IsValidInitialLogisticsInventoryShape(IReadOnlyList<LogisticsInventoryStack>? inventory)
	{
		if (inventory is null || inventory.Count > 256)
			return false;
		var materialIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		return inventory.All(stack => stack is not null
			&& !string.IsNullOrWhiteSpace(stack.MaterialId)
			&& stack.MaterialId.Length <= 128
			&& stack.Count is >= 1 and <= 1_000_000
			&& materialIds.Add(stack.MaterialId));
	}

	private static bool IsValidInitialSensorStateShape(BudgetScenarioInitialSensorState? state) =>
		state is null || state.RadarEmissionEnabled.HasValue || state.EsmEnabled.HasValue;

	internal static bool TryNormalizeReinforcementEvents(
		IReadOnlyList<BudgetScenarioReinforcementEvent>? source,
		SimulationContentCatalog catalog,
		IReadOnlyList<string>? allowedUnitDefinitionIds,
		Faction playerFaction,
		double mapWidthKm,
		double mapHeightKm,
		out List<BudgetScenarioReinforcementEvent> normalized,
		out string reason)
	{
		normalized = new List<BudgetScenarioReinforcementEvent>();
		BudgetScenarioReinforcementEvent[] events = (source ?? Array.Empty<BudgetScenarioReinforcementEvent>())
			.ToArray();
		if (events.Length > MaximumScenarioReinforcementEventCount
			|| events.Any(authoredEvent => authoredEvent is null
				|| !IsValidScenarioId(authoredEvent.Id)
				|| !double.IsFinite(authoredEvent.TriggerAtSimulationSeconds)
				|| authoredEvent.TriggerAtSimulationSeconds < 0.0
				|| authoredEvent.TriggerAtSimulationSeconds > MaximumScenarioReinforcementTriggerSeconds
				|| !Enum.IsDefined(typeof(BudgetScenarioReinforcementTriggerKind), authoredEvent.TriggerKind)
				|| (authoredEvent.TriggerKind switch
				{
					BudgetScenarioReinforcementTriggerKind.SimulationTime =>
						!string.IsNullOrWhiteSpace(authoredEvent.TriggerAssetRequestId)
						|| !string.IsNullOrWhiteSpace(authoredEvent.TriggerMissionTaskId)
						|| !string.IsNullOrWhiteSpace(authoredEvent.TriggerEventId),
					BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed =>
						authoredEvent.TriggerAtSimulationSeconds != 0.0
						|| !IsValidScenarioRequestId(authoredEvent.TriggerAssetRequestId)
						|| !string.IsNullOrWhiteSpace(authoredEvent.TriggerMissionTaskId)
						|| !string.IsNullOrWhiteSpace(authoredEvent.TriggerEventId),
					BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted =>
						authoredEvent.TriggerAtSimulationSeconds != 0.0
						|| !IsValidScenarioRequestId(authoredEvent.TriggerAssetRequestId)
						|| !IsValidScenarioId(authoredEvent.TriggerMissionTaskId)
						|| !string.IsNullOrWhiteSpace(authoredEvent.TriggerEventId),
					BudgetScenarioReinforcementTriggerKind.EventCompleted =>
						authoredEvent.TriggerAtSimulationSeconds != 0.0
						|| !string.IsNullOrWhiteSpace(authoredEvent.TriggerAssetRequestId)
						|| !string.IsNullOrWhiteSpace(authoredEvent.TriggerMissionTaskId)
						|| !IsValidScenarioId(authoredEvent.TriggerEventId),
					_ => true
				})
				|| authoredEvent.MaximumOccurrences < 1
				|| authoredEvent.MaximumOccurrences > MaximumScenarioReinforcementOccurrences
				|| (authoredEvent.MaximumOccurrences == 1
					? authoredEvent.RepeatIntervalSeconds != 0.0
					: !double.IsFinite(authoredEvent.RepeatIntervalSeconds)
						|| authoredEvent.RepeatIntervalSeconds < MinimumScenarioReinforcementRepeatIntervalSeconds
						|| authoredEvent.RepeatIntervalSeconds > MaximumScenarioReinforcementRepeatIntervalSeconds)
				|| (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.SimulationTime
					&& authoredEvent.TriggerAtSimulationSeconds
						+ authoredEvent.RepeatIntervalSeconds * (authoredEvent.MaximumOccurrences - 1)
						> MaximumScenarioReinforcementTriggerSeconds + 1e-9)
				|| (!string.IsNullOrWhiteSpace(authoredEvent.CancelIfAssetDestroyedRequestId)
					&& (!IsValidScenarioRequestId(authoredEvent.CancelIfAssetDestroyedRequestId)
						|| (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
							&& string.Equals(authoredEvent.CancelIfAssetDestroyedRequestId,
								authoredEvent.TriggerAssetRequestId, StringComparison.Ordinal))))
				|| !Enum.IsDefined(typeof(Faction), authoredEvent.Faction)
				|| authoredEvent.Faction == playerFaction
				|| !AreEventActionsValid(authoredEvent, mapWidthKm, mapHeightKm))
			|| events.Select(authoredEvent => authoredEvent.Id).Distinct(StringComparer.Ordinal).Count() != events.Length)
		{
			reason = "场景事件必须使用已注册动作、稳定资产引用、有限次数与合法间隔，且只能作用于非玩家方单位。";
			return false;
		}
		Dictionary<string, BudgetScenarioReinforcementEvent> eventsById = events.ToDictionary(
			authoredEvent => authoredEvent.Id, StringComparer.Ordinal);
		List<(string ProducerEventId, string ConsumerEventId)> eventDependencies = new();
		foreach (BudgetScenarioReinforcementEvent authoredEvent in events)
		{
			if (authoredEvent.TriggerKind != BudgetScenarioReinforcementTriggerKind.EventCompleted)
				continue;
			if (!eventsById.TryGetValue(authoredEvent.TriggerEventId,
				out BudgetScenarioReinforcementEvent? triggerEvent)
				|| string.Equals(triggerEvent.Id, authoredEvent.Id, StringComparison.Ordinal)
				|| triggerEvent.Faction != authoredEvent.Faction)
			{
				reason = $"事件 {authoredEvent.Id} 必须引用另一个同阵营的已注册事件作为成功前置。";
				return false;
			}
			eventDependencies.Add((triggerEvent.Id, authoredEvent.Id));
		}
		if (!AreScenarioEventDependenciesAcyclic(events, eventDependencies))
		{
			reason = "场景事件完成触发存在循环依赖，无法保证事件推进。";
			return false;
		}
		if (events.Sum(authoredEvent => authoredEvent.MaximumOccurrences) > MaximumScenarioReinforcementTotalOccurrences)
		{
			reason = $"关卡增援事件的最大执行次数合计不能超过 {MaximumScenarioReinforcementTotalOccurrences}。";
			return false;
		}

		HashSet<string> allowed = new((allowedUnitDefinitionIds ?? Array.Empty<string>())
			.Where(id => !string.IsNullOrWhiteSpace(id)), StringComparer.OrdinalIgnoreCase);
		HashSet<string> purchaseRequestIds = new(StringComparer.Ordinal);
		foreach (BudgetScenarioReinforcementEvent authoredEvent in events)
		{
			for (int actionIndex = 0; actionIndex < authoredEvent.Actions.Count; actionIndex++)
			{
				BudgetScenarioReinforcementEvent actionView = SimulationWorld.CreateEventActionView(authoredEvent,
					authoredEvent.Actions[actionIndex]);
				if (actionView.ActionKind == BudgetScenarioEventActionKind.AircraftReinforcement
					&& (!catalog.TryGetUnit(actionView.AircraftDefinitionId, out UnitDefinition definition)
						|| definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)
						|| !allowed.Contains(definition.Id)
						|| !catalog.UnitCosts.TryBuildUnitLines(definition, definition.DefaultLoadout,
							out _, out _, out _)))
				{
					reason = $"增援事件 {authoredEvent.Id} 的第 {actionIndex + 1} 个动作必须引用允许采购且具有有效价格的固定翼飞机或直升机。";
					return false;
				}
				if (actionView.ActionKind != BudgetScenarioEventActionKind.AircraftReinforcement)
					continue;
				for (int occurrenceIndex = 1; occurrenceIndex <= authoredEvent.MaximumOccurrences; occurrenceIndex++)
				{
					string requestId = SimulationWorld.GetScenarioReinforcementActionPurchaseRequestId(authoredEvent.Id,
						occurrenceIndex, actionIndex, authoredEvent.Actions.Count);
					if (!IsValidScenarioRequestId(requestId) || !purchaseRequestIds.Add(requestId))
					{
						reason = $"增援事件 {authoredEvent.Id} 的第 {actionIndex + 1} 个动作在第 {occurrenceIndex} 次生成的交易身份无效或重复。";
						return false;
					}
				}
			}
			normalized.Add(CloneReinforcementEvent(authoredEvent));
		}
		normalized = normalized.OrderBy(authoredEvent => authoredEvent.Id, StringComparer.Ordinal).ToList();
		reason = string.Empty;
		return true;
	}

	private static bool IsValidEventActionPayload(BudgetScenarioReinforcementEvent authoredEvent) =>
		authoredEvent.ActionKind switch
		{
			BudgetScenarioEventActionKind.AircraftReinforcement =>
				IsValidScenarioRequestId(authoredEvent.EntryAirportAssetRequestId)
				&& !string.IsNullOrWhiteSpace(authoredEvent.AircraftDefinitionId)
				&& string.IsNullOrWhiteSpace(authoredEvent.TargetAssetRequestId)
				&& string.IsNullOrWhiteSpace(authoredEvent.TargetObjectiveId)
				&& string.IsNullOrWhiteSpace(authoredEvent.MissionTaskId)
				&& authoredEvent.MissionTaskKind == UnitMissionTaskKind.MoveToWaypoint
				&& authoredEvent.MissionTaskWaypointXKm == 0.0
				&& authoredEvent.MissionTaskWaypointYKm == 0.0
				&& authoredEvent.MissionTaskSecondaryWaypointXKm.GetValueOrDefault() == 0.0
				&& authoredEvent.MissionTaskSecondaryWaypointYKm.GetValueOrDefault() == 0.0
				&& authoredEvent.MissionTaskPatrolRadiusKm == 0.0
				&& IsEmptyMissionTaskRoute(authoredEvent.MissionTaskRouteWaypoints),
			BudgetScenarioEventActionKind.AssignAiMoveToWaypoint =>
				authoredEvent.MaximumOccurrences == 1
				&& string.IsNullOrWhiteSpace(authoredEvent.EntryAirportAssetRequestId)
				&& string.IsNullOrWhiteSpace(authoredEvent.AircraftDefinitionId)
				&& IsValidScenarioRequestId(authoredEvent.TargetAssetRequestId)
				&& string.IsNullOrWhiteSpace(authoredEvent.TargetObjectiveId)
				&& IsValidScenarioId(authoredEvent.MissionTaskId)
				&& double.IsFinite(authoredEvent.MissionTaskWaypointXKm)
				&& double.IsFinite(authoredEvent.MissionTaskWaypointYKm)
				&& authoredEvent.MissionTaskWaypointXKm >= 0.0
				&& authoredEvent.MissionTaskWaypointYKm >= 0.0
				&& (authoredEvent.MissionTaskKind switch
				{
					UnitMissionTaskKind.MoveToWaypoint => authoredEvent.MissionTaskSecondaryWaypointXKm.GetValueOrDefault() == 0.0
						&& authoredEvent.MissionTaskSecondaryWaypointYKm.GetValueOrDefault() == 0.0
						&& authoredEvent.MissionTaskPatrolRadiusKm == 0.0
						&& IsEmptyMissionTaskRoute(authoredEvent.MissionTaskRouteWaypoints),
					UnitMissionTaskKind.PatrolBetweenWaypoints => authoredEvent.MissionTaskSecondaryWaypointXKm.HasValue
						&& authoredEvent.MissionTaskSecondaryWaypointYKm.HasValue
						&& authoredEvent.MissionTaskPatrolRadiusKm == 0.0
						&& double.IsFinite(authoredEvent.MissionTaskSecondaryWaypointXKm.Value)
						&& double.IsFinite(authoredEvent.MissionTaskSecondaryWaypointYKm.Value)
						&& authoredEvent.MissionTaskSecondaryWaypointXKm.Value >= 0.0
						&& authoredEvent.MissionTaskSecondaryWaypointYKm.Value >= 0.0
						&& SimulationWorld.Distance(authoredEvent.MissionTaskWaypointXKm, authoredEvent.MissionTaskWaypointYKm,
							authoredEvent.MissionTaskSecondaryWaypointXKm.Value,
							authoredEvent.MissionTaskSecondaryWaypointYKm.Value) > 0.5
						&& IsEmptyMissionTaskRoute(authoredEvent.MissionTaskRouteWaypoints),
					UnitMissionTaskKind.PatrolWithinArea =>
						authoredEvent.MissionTaskSecondaryWaypointXKm.GetValueOrDefault() == 0.0
						&& authoredEvent.MissionTaskSecondaryWaypointYKm.GetValueOrDefault() == 0.0
						&& double.IsFinite(authoredEvent.MissionTaskPatrolRadiusKm)
						&& authoredEvent.MissionTaskPatrolRadiusKm > 0.5
						&& IsEmptyMissionTaskRoute(authoredEvent.MissionTaskRouteWaypoints),
					UnitMissionTaskKind.FollowWaypointRoute =>
						authoredEvent.MissionTaskSecondaryWaypointXKm.GetValueOrDefault() == 0.0
						&& authoredEvent.MissionTaskSecondaryWaypointYKm.GetValueOrDefault() == 0.0
						&& authoredEvent.MissionTaskPatrolRadiusKm == 0.0
						&& authoredEvent.MissionTaskRouteWaypoints is { Count: >= UnitMissionTaskRoute.MinimumWaypointCount } routeWaypoints
						&& UnitMissionTaskRoute.HasValidShape(routeWaypoints)
						&& authoredEvent.MissionTaskWaypointXKm == routeWaypoints[0].XKm
						&& authoredEvent.MissionTaskWaypointYKm == routeWaypoints[0].YKm,
					_ => false
				}),
			BudgetScenarioEventActionKind.CompleteMissionObjective =>
				authoredEvent.MaximumOccurrences == 1
				&& string.IsNullOrWhiteSpace(authoredEvent.EntryAirportAssetRequestId)
				&& string.IsNullOrWhiteSpace(authoredEvent.AircraftDefinitionId)
				&& string.IsNullOrWhiteSpace(authoredEvent.TargetAssetRequestId)
				&& IsValidScenarioId(authoredEvent.TargetObjectiveId)
				&& string.IsNullOrWhiteSpace(authoredEvent.MissionTaskId)
				&& authoredEvent.MissionTaskKind == UnitMissionTaskKind.MoveToWaypoint
				&& authoredEvent.MissionTaskWaypointXKm == 0.0
				&& authoredEvent.MissionTaskWaypointYKm == 0.0
				&& authoredEvent.MissionTaskSecondaryWaypointXKm.GetValueOrDefault() == 0.0
				&& authoredEvent.MissionTaskSecondaryWaypointYKm.GetValueOrDefault() == 0.0
				&& authoredEvent.MissionTaskPatrolRadiusKm == 0.0
				&& IsEmptyMissionTaskRoute(authoredEvent.MissionTaskRouteWaypoints),
			BudgetScenarioEventActionKind.GrantBudgetIncome =>
				authoredEvent.BudgetIncomeAmountUsd is > 0 and <= MaximumScenarioBudgetUsd
				&& Enum.IsDefined(typeof(Faction), authoredEvent.BudgetIncomeFaction)
				&& string.IsNullOrWhiteSpace(authoredEvent.EntryAirportAssetRequestId)
				&& string.IsNullOrWhiteSpace(authoredEvent.AircraftDefinitionId)
				&& string.IsNullOrWhiteSpace(authoredEvent.TargetAssetRequestId)
				&& string.IsNullOrWhiteSpace(authoredEvent.TargetObjectiveId)
				&& string.IsNullOrWhiteSpace(authoredEvent.MissionTaskId)
				&& authoredEvent.MissionTaskKind == UnitMissionTaskKind.MoveToWaypoint
				&& authoredEvent.MissionTaskWaypointXKm == 0.0
				&& authoredEvent.MissionTaskWaypointYKm == 0.0
				&& authoredEvent.MissionTaskSecondaryWaypointXKm.GetValueOrDefault() == 0.0
				&& authoredEvent.MissionTaskSecondaryWaypointYKm.GetValueOrDefault() == 0.0
				&& authoredEvent.MissionTaskPatrolRadiusKm == 0.0
				&& IsEmptyMissionTaskRoute(authoredEvent.MissionTaskRouteWaypoints),
			_ => false
		};

	private static bool AreEventActionsValid(BudgetScenarioReinforcementEvent authoredEvent,
		double mapWidthKm, double mapHeightKm)
	{
		if (authoredEvent.Actions is null || authoredEvent.Actions.Count < 1
			|| authoredEvent.Actions.Count > MaximumScenarioActionsPerEvent)
			return false;

		foreach (BudgetScenarioEventAction action in authoredEvent.Actions)
		{
			if (action is null || !Enum.IsDefined(typeof(BudgetScenarioEventActionKind), action.Kind))
				return false;
			BudgetScenarioReinforcementEvent actionView = SimulationWorld.CreateEventActionView(authoredEvent, action);
			if (!IsValidEventActionPayload(actionView))
				return false;
			if (action.Kind != BudgetScenarioEventActionKind.AssignAiMoveToWaypoint)
				continue;
			if (action.MissionTaskWaypointXKm > mapWidthKm || action.MissionTaskWaypointYKm > mapHeightKm
				|| (action.MissionTaskKind == UnitMissionTaskKind.PatrolBetweenWaypoints
					&& (action.MissionTaskSecondaryWaypointXKm.GetValueOrDefault() > mapWidthKm
						|| action.MissionTaskSecondaryWaypointYKm.GetValueOrDefault() > mapHeightKm))
				|| (action.MissionTaskKind == UnitMissionTaskKind.PatrolWithinArea
					&& (action.MissionTaskWaypointXKm - action.MissionTaskPatrolRadiusKm < 0.0
						|| action.MissionTaskWaypointXKm + action.MissionTaskPatrolRadiusKm > mapWidthKm
						|| action.MissionTaskWaypointYKm - action.MissionTaskPatrolRadiusKm < 0.0
						|| action.MissionTaskWaypointYKm + action.MissionTaskPatrolRadiusKm > mapHeightKm))
				|| (action.MissionTaskKind == UnitMissionTaskKind.FollowWaypointRoute
					&& !UnitMissionTaskRoute.IsValid(action.MissionTaskRouteWaypoints, mapWidthKm, mapHeightKm)))
				return false;
		}
		return true;
	}

	internal static bool AreResolutionActionResultsValid(BudgetScenarioReinforcementEvent authoredEvent,
		BudgetScenarioEventResolution resolution)
	{
		if (resolution.ActionResults is null)
			return false;
		if (resolution.Status is BudgetScenarioEventResolutionStatus.Cancelled
			or BudgetScenarioEventResolutionStatus.PrerequisiteFailed)
			return resolution.ActionResults.Count == 0;
		if (resolution.ActionResults.Count < 1 || resolution.ActionResults.Count > authoredEvent.Actions.Count)
			return false;
		for (int i = 0; i < resolution.ActionResults.Count; i++)
		{
			BudgetScenarioEventActionResult? result = resolution.ActionResults[i];
			if (result is null || result.ActionIndex != i
				|| !Enum.IsDefined(typeof(BudgetScenarioEventActionResultStatus), result.Status)
				|| string.IsNullOrWhiteSpace(result.Result) || result.Result.Length > 512
				|| (i < resolution.ActionResults.Count - 1
					&& result.Status != BudgetScenarioEventActionResultStatus.Completed))
				return false;
		}
		if (resolution.Status == BudgetScenarioEventResolutionStatus.Completed)
			return resolution.ActionResults.Count == authoredEvent.Actions.Count
				&& resolution.ActionResults.All(item => item.Status == BudgetScenarioEventActionResultStatus.Completed);
		return resolution.Status == BudgetScenarioEventResolutionStatus.Failed
			&& resolution.ActionResults[^1].Status == BudgetScenarioEventActionResultStatus.Failed;
	}

	internal static bool TryValidateMissionObjectiveEventReferences(
		IReadOnlyList<BudgetScenarioObjectiveSet>? objectiveSets,
		IReadOnlyList<BudgetScenarioReinforcementEvent>? events,
		Faction playerFaction,
		bool requireEveryEventObjectiveToHaveAction,
		out string reason)
		=> TryValidateMissionObjectiveEventReferences(objectiveSets, events, playerFaction,
			requireEveryEventObjectiveToHaveAction, out reason, out _);

	private static bool TryValidateMissionObjectiveEventReferences(
		IReadOnlyList<BudgetScenarioObjectiveSet>? objectiveSets,
		IReadOnlyList<BudgetScenarioReinforcementEvent>? events,
		Faction playerFaction,
		bool requireEveryEventObjectiveToHaveAction,
		out string reason,
		out string? invalidEventId)
	{
		invalidEventId = null;
		if (!TryNormalizeMissionObjectiveSets(objectiveSets,
			out List<BudgetScenarioObjectiveSet> normalizedObjectives, out reason))
			return false;

		var objectivesById = normalizedObjectives
			.SelectMany(set => set.Conditions.Select(objective =>
				(objective.Id, set.VictoryFaction, objective.Kind)))
			.ToDictionary(item => item.Id, item => (item.VictoryFaction, item.Kind), StringComparer.Ordinal);
		var completedObjectiveIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (BudgetScenarioReinforcementEvent authoredEvent in events ?? Array.Empty<BudgetScenarioReinforcementEvent>())
		{
			invalidEventId = authoredEvent.Id;
			foreach (BudgetScenarioEventAction action in authoredEvent.Actions.Where(item =>
				item.Kind == BudgetScenarioEventActionKind.CompleteMissionObjective))
			{
				if (authoredEvent.Faction == playerFaction
					|| !objectivesById.TryGetValue(action.TargetObjectiveId, out var objective)
					|| objective.Kind != BudgetScenarioObjectiveKind.EventTriggered
					|| objective.VictoryFaction != authoredEvent.Faction
					|| !completedObjectiveIds.Add(action.TargetObjectiveId))
				{
					reason = $"目标完成事件 {authoredEvent.Id} 必须引用同阵营、由事件驱动且未被其他事件占用的目标。";
					return false;
				}
			}
		}
		if (requireEveryEventObjectiveToHaveAction
			&& objectivesById.Any(item => item.Value.Kind == BudgetScenarioObjectiveKind.EventTriggered
				&& !completedObjectiveIds.Contains(item.Key)))
		{
			invalidEventId = null;
			reason = "每个事件触发目标都必须绑定一个同阵营的已注册完成事件。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static bool TryValidateReinforcementActionReferences(
		IReadOnlyList<BudgetScenarioReinforcementEvent>? events,
		IReadOnlyList<BudgetScenarioInitialAsset> initialAssets,
		IReadOnlyList<BudgetScenarioInitialAiTask>? initialAiTasks,
		Faction playerFaction,
		double mapWidthKm,
		double mapHeightKm,
		SimulationContentCatalog catalog,
		out string reason,
		out string? invalidEventId)
	{
		invalidEventId = null;
		Dictionary<string, BudgetScenarioInitialAsset> assetsById = initialAssets.ToDictionary(
			asset => asset.RequestId, StringComparer.Ordinal);
		HashSet<string> initialRequestIds = new(assetsById.Keys, StringComparer.Ordinal);
		HashSet<string> taskIds = new((initialAiTasks ?? Array.Empty<BudgetScenarioInitialAiTask>())
			.Select(task => task.Id), StringComparer.Ordinal);
		var taskOwners = new Dictionary<string, (string AssetRequestId, UnitMissionTaskKind Kind,
			Faction Faction, string? ProducerEventId)>(StringComparer.Ordinal);
		foreach (BudgetScenarioInitialAiTask task in initialAiTasks ?? Array.Empty<BudgetScenarioInitialAiTask>())
		{
			if (!assetsById.TryGetValue(task.UnitAssetRequestId, out BudgetScenarioInitialAsset? asset)
				|| asset.Kind != BudgetScenarioAssetKind.ScenarioGrant
				|| !taskOwners.TryAdd(task.Id, (asset.RequestId, task.Kind, asset.Faction, null)))
			{
				reason = $"初始 AI 任务 {task.Id} 必须绑定唯一的初始授予单位。";
				return false;
			}
		}

		BudgetScenarioReinforcementEvent[] eventArray = (events ?? Array.Empty<BudgetScenarioReinforcementEvent>()).ToArray();
		Dictionary<string, BudgetScenarioReinforcementEvent> eventsById = eventArray.ToDictionary(
		authoredEvent => authoredEvent.Id, StringComparer.Ordinal);
		foreach (BudgetScenarioReinforcementEvent authoredEvent in eventArray)
		{
			invalidEventId = authoredEvent.Id;
			foreach (BudgetScenarioEventAction action in authoredEvent.Actions.Where(item =>
				item.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint))
			{
				if (!assetsById.TryGetValue(action.TargetAssetRequestId,
					out BudgetScenarioInitialAsset? targetAsset)
					|| targetAsset.Kind != BudgetScenarioAssetKind.ScenarioGrant
					|| targetAsset.Faction != authoredEvent.Faction
					|| !catalog.TryGetUnit(targetAsset.DefinitionId, out UnitDefinition targetDefinition)
					|| targetDefinition.MaxSpeedKph <= 0.05
					|| (action.MissionTaskKind == UnitMissionTaskKind.PatrolWithinArea
						&& targetDefinition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
					|| !taskIds.Add(action.MissionTaskId)
					|| !taskOwners.TryAdd(action.MissionTaskId,
						(targetAsset.RequestId, action.MissionTaskKind, targetAsset.Faction, authoredEvent.Id)))
				{
					reason = $"AI 任务事件 {authoredEvent.Id} 必须引用同阵营的可机动授予单位，并使用唯一任务 ID。";
					return false;
				}
			}
		}

		List<(string ProducerEventId, string ConsumerEventId)> eventDependencies = new();
		foreach (BudgetScenarioReinforcementEvent authoredEvent in eventArray)
		{
			invalidEventId = authoredEvent.Id;
			if (authoredEvent.Faction == playerFaction)
			{
				reason = $"关卡事件 {authoredEvent.Id} 不能作用于玩家阵营。";
				return false;
			}
			for (int actionIndex = 0; actionIndex < authoredEvent.Actions.Count; actionIndex++)
			{
				BudgetScenarioEventAction action = authoredEvent.Actions[actionIndex];
				if (action.Kind == BudgetScenarioEventActionKind.AircraftReinforcement
					&& (!assetsById.TryGetValue(action.EntryAirportAssetRequestId,
						out BudgetScenarioInitialAsset? airportAsset)
						|| airportAsset.Kind != BudgetScenarioAssetKind.ScenarioGrant
						|| airportAsset.Faction != authoredEvent.Faction
						|| !catalog.TryGetUnit(airportAsset.DefinitionId, out UnitDefinition airportDefinition)
						|| airportDefinition.Kind != UnitKind.Airport))
				{
					reason = $"增援事件 {authoredEvent.Id} 的第 {actionIndex + 1} 个动作必须引用同阵营、明确授予的初始机场。";
					return false;
				}
				if (action.Kind != BudgetScenarioEventActionKind.AircraftReinforcement)
					continue;
				for (int occurrenceIndex = 1; occurrenceIndex <= authoredEvent.MaximumOccurrences; occurrenceIndex++)
				{
					string purchaseRequestId = SimulationWorld.GetScenarioReinforcementActionPurchaseRequestId(
						authoredEvent.Id, occurrenceIndex, actionIndex, authoredEvent.Actions.Count);
					if (!initialRequestIds.Add(purchaseRequestId))
					{
						reason = $"增援事件 {authoredEvent.Id} 的第 {actionIndex + 1} 个动作生成的交易身份与初始资产请求冲突。";
						return false;
					}
				}
			}
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed
				&& (!assetsById.TryGetValue(authoredEvent.TriggerAssetRequestId, out BudgetScenarioInitialAsset? triggerAsset)
					|| triggerAsset.Kind != BudgetScenarioAssetKind.ScenarioGrant))
			{
				reason = $"增援事件 {authoredEvent.Id} 的触发目标必须是具有稳定 ID 的初始授予资产。";
				return false;
			}
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted)
			{
				if (!taskOwners.TryGetValue(authoredEvent.TriggerMissionTaskId,
					out var taskOwner)
					|| taskOwner.Kind is not (UnitMissionTaskKind.MoveToWaypoint
						or UnitMissionTaskKind.FollowWaypointRoute)
					|| !string.Equals(taskOwner.AssetRequestId, authoredEvent.TriggerAssetRequestId,
						StringComparison.Ordinal)
					|| taskOwner.Faction != authoredEvent.Faction)
				{
					reason = $"事件 {authoredEvent.Id} 必须引用同阵营、同一初始授予单位上可完成的单航点或有序航路任务。";
					return false;
				}
				if (taskOwner.ProducerEventId is string producerEventId)
					eventDependencies.Add((producerEventId, authoredEvent.Id));
			}
			if (authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted)
			{
				if (!eventsById.TryGetValue(authoredEvent.TriggerEventId,
					out BudgetScenarioReinforcementEvent? triggerEvent)
					|| triggerEvent.Faction != authoredEvent.Faction)
				{
					reason = $"事件 {authoredEvent.Id} 的成功前置必须是同阵营的已注册事件。";
					return false;
				}
				eventDependencies.Add((triggerEvent.Id, authoredEvent.Id));
			}
			if (!string.IsNullOrWhiteSpace(authoredEvent.CancelIfAssetDestroyedRequestId)
				&& (!assetsById.TryGetValue(authoredEvent.CancelIfAssetDestroyedRequestId,
					out BudgetScenarioInitialAsset? cancelAsset)
					|| cancelAsset.Kind != BudgetScenarioAssetKind.ScenarioGrant))
			{
				reason = $"增援事件 {authoredEvent.Id} 的取消条件必须引用具有稳定 ID 的初始授予资产。";
				return false;
			}
		}
		if (!AreScenarioEventDependenciesAcyclic(eventArray, eventDependencies))
		{
			invalidEventId = null;
			reason = "AI 任务完成与事件完成触发的组合依赖存在循环，无法保证事件能够推进。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static bool AreScenarioEventDependenciesAcyclic(
		IReadOnlyList<BudgetScenarioReinforcementEvent> events,
		IReadOnlyList<(string ProducerEventId, string ConsumerEventId)> dependencies)
	{
		Dictionary<string, int> indegree = events.ToDictionary(authoredEvent => authoredEvent.Id,
			_ => 0, StringComparer.Ordinal);
		Dictionary<string, List<string>> outgoing = events.ToDictionary(authoredEvent => authoredEvent.Id,
			_ => new List<string>(), StringComparer.Ordinal);
		foreach ((string producerEventId, string consumerEventId) in dependencies)
		{
			if (!outgoing.TryGetValue(producerEventId, out List<string>? consumers)
				|| !indegree.ContainsKey(consumerEventId))
				return false;
			consumers.Add(consumerEventId);
			indegree[consumerEventId]++;
		}

		Queue<string> ready = new(indegree.Where(item => item.Value == 0).Select(item => item.Key));
		int visited = 0;
		while (ready.Count > 0)
		{
			string eventId = ready.Dequeue();
			visited++;
			foreach (string consumerEventId in outgoing[eventId])
				if (--indegree[consumerEventId] == 0)
					ready.Enqueue(consumerEventId);
		}
		return visited == events.Count;
	}

	private static bool TryValidateInitialAiTaskReferences(
		IReadOnlyList<BudgetScenarioInitialAiTask>? tasks,
		IReadOnlyList<BudgetScenarioInitialAsset> assets,
		BudgetMatchRules rules,
		SimulationContentCatalog catalog,
		out string reason)
	{
		if (tasks is null || tasks.Count > 1024
			|| tasks.Any(task => task is null || !IsValidScenarioId(task.Id)
				|| !IsValidScenarioRequestId(task.UnitAssetRequestId)
				|| !Enum.IsDefined(typeof(UnitMissionTaskKind), task.Kind)
				|| !double.IsFinite(task.WaypointXKm) || !double.IsFinite(task.WaypointYKm)
				|| !IsValidInitialAiTaskPayload(task))
			|| tasks.Select(task => task.Id).Distinct(StringComparer.Ordinal).Count() != tasks.Count
			|| tasks.Select(task => task.UnitAssetRequestId).Distinct(StringComparer.Ordinal).Count() != tasks.Count)
		{
			reason = "预算关卡初始 AI 任务缺少稳定身份、数量超限或包含重复/无效字段。";
			return false;
		}
		Dictionary<string, BudgetScenarioInitialAsset> assetsByRequestId = assets.ToDictionary(
			asset => asset.RequestId, StringComparer.Ordinal);
		foreach (BudgetScenarioInitialAiTask task in tasks)
		{
			if (!assetsByRequestId.TryGetValue(task.UnitAssetRequestId, out BudgetScenarioInitialAsset? asset)
				|| asset.Kind == BudgetScenarioAssetKind.PurchasedBattery
				|| asset.Faction == rules.PlayerFaction
				|| asset.InitialAutoControlEnabled == false
				|| !catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
				|| definition.MaxSpeedKph <= 0.05
				|| (task.Kind == UnitMissionTaskKind.PatrolWithinArea
					&& definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)))
			{
				reason = $"初始 AI 任务 {task.Id} 未绑定到可机动的敌方单单位初始资产。";
				return false;
			}
		}
		reason = string.Empty;
		return true;
	}

	private static bool TryValidateInitialAiTaskCoordinates(
		IReadOnlyList<BudgetScenarioInitialAiTask>? tasks,
		double mapWidthKm,
		double mapHeightKm,
		out string reason,
		out BudgetScenarioInitialAiTask? invalidTask)
	{
		invalidTask = tasks?.FirstOrDefault(task => task.WaypointXKm < 0.0
			|| task.WaypointXKm > mapWidthKm || task.WaypointYKm < 0.0 || task.WaypointYKm > mapHeightKm
			|| (task.Kind == UnitMissionTaskKind.PatrolBetweenWaypoints
				&& (task.SecondaryWaypointXKm < 0.0 || task.SecondaryWaypointXKm > mapWidthKm
					|| task.SecondaryWaypointYKm < 0.0 || task.SecondaryWaypointYKm > mapHeightKm))
			|| (task.Kind == UnitMissionTaskKind.PatrolWithinArea
				&& (task.WaypointXKm - task.PatrolRadiusKm < 0.0
					|| task.WaypointXKm + task.PatrolRadiusKm > mapWidthKm
					|| task.WaypointYKm - task.PatrolRadiusKm < 0.0
					|| task.WaypointYKm + task.PatrolRadiusKm > mapHeightKm))
			|| (task.Kind == UnitMissionTaskKind.FollowWaypointRoute
				&& !UnitMissionTaskRoute.IsValid(task.RouteWaypoints, mapWidthKm, mapHeightKm)));
		if (tasks is null || invalidTask is not null)
		{
			reason = "预算关卡初始 AI 航点或巡逻航点超出已解析地图边界。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static bool IsValidInitialAiTaskPayload(BudgetScenarioInitialAiTask task) => task.Kind switch
	{
		UnitMissionTaskKind.MoveToWaypoint => task.SecondaryWaypointXKm == 0.0
			&& task.SecondaryWaypointYKm == 0.0 && task.PatrolRadiusKm == 0.0
			&& IsEmptyMissionTaskRoute(task.RouteWaypoints),
		UnitMissionTaskKind.PatrolBetweenWaypoints => double.IsFinite(task.SecondaryWaypointXKm)
			&& double.IsFinite(task.SecondaryWaypointYKm)
			&& task.PatrolRadiusKm == 0.0
			&& IsEmptyMissionTaskRoute(task.RouteWaypoints)
			&& SimulationWorld.Distance(task.WaypointXKm, task.WaypointYKm,
				task.SecondaryWaypointXKm, task.SecondaryWaypointYKm) > 0.5,
		UnitMissionTaskKind.PatrolWithinArea => double.IsFinite(task.PatrolRadiusKm)
			&& task.PatrolRadiusKm > 0.5
			&& task.SecondaryWaypointXKm == 0.0 && task.SecondaryWaypointYKm == 0.0
			&& IsEmptyMissionTaskRoute(task.RouteWaypoints),
		UnitMissionTaskKind.FollowWaypointRoute => task.SecondaryWaypointXKm == 0.0
			&& task.SecondaryWaypointYKm == 0.0 && task.PatrolRadiusKm == 0.0
			&& UnitMissionTaskRoute.HasValidShape(task.RouteWaypoints)
			&& task.WaypointXKm == task.RouteWaypoints[0].XKm
			&& task.WaypointYKm == task.RouteWaypoints[0].YKm,
		_ => false
	};

	private static bool IsEmptyMissionTaskRoute(List<UnitMissionWaypoint>? waypoints) =>
		waypoints is null || waypoints.Count == 0;

	private static BudgetScenarioReinforcementEvent CloneReinforcementEvent(
		BudgetScenarioReinforcementEvent authoredEvent) => new()
	{
		Id = authoredEvent.Id,
		TriggerKind = authoredEvent.TriggerKind,
		TriggerAtSimulationSeconds = authoredEvent.TriggerAtSimulationSeconds,
		TriggerAssetRequestId = authoredEvent.TriggerAssetRequestId,
		TriggerMissionTaskId = authoredEvent.TriggerMissionTaskId,
		TriggerEventId = authoredEvent.TriggerEventId,
		Faction = authoredEvent.Faction,
		MaximumOccurrences = authoredEvent.MaximumOccurrences,
		RepeatIntervalSeconds = authoredEvent.RepeatIntervalSeconds,
		CancelIfAssetDestroyedRequestId = authoredEvent.CancelIfAssetDestroyedRequestId,
		ContinueAfterFailure = authoredEvent.ContinueAfterFailure,
		Actions = authoredEvent.Actions.Select(action => new BudgetScenarioEventAction
		{
			Kind = action.Kind,
			EntryAirportAssetRequestId = action.EntryAirportAssetRequestId,
			AircraftDefinitionId = action.AircraftDefinitionId,
			TargetAssetRequestId = action.TargetAssetRequestId,
			TargetObjectiveId = action.TargetObjectiveId,
			MissionTaskId = action.MissionTaskId,
			MissionTaskKind = action.MissionTaskKind,
			MissionTaskWaypointXKm = action.MissionTaskWaypointXKm,
			MissionTaskWaypointYKm = action.MissionTaskWaypointYKm,
			MissionTaskSecondaryWaypointXKm = action.MissionTaskSecondaryWaypointXKm,
			MissionTaskSecondaryWaypointYKm = action.MissionTaskSecondaryWaypointYKm,
			MissionTaskPatrolRadiusKm = action.MissionTaskPatrolRadiusKm,
			MissionTaskRouteWaypoints = action.MissionTaskRouteWaypoints?.ToList(),
			BudgetIncomeFaction = action.BudgetIncomeFaction,
			BudgetIncomeAmountUsd = action.BudgetIncomeAmountUsd
		}).ToList()
	};

	internal static bool IsValidScenarioId(string? value)
	{
		if (string.IsNullOrWhiteSpace(value) || value.Length > 96
			|| !(value[0] is >= 'a' and <= 'z' or >= '0' and <= '9')
			|| value.Contains("..", StringComparison.Ordinal))
			return false;
		return value.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '-' or '_');
	}

	private static bool IsValidScenarioRequestId(string value) =>
		!string.IsNullOrWhiteSpace(value) && value.Length <= 128 && !value.Any(char.IsControl);
}
