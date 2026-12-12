using System.Globalization;
using System.Text;

namespace StrategicAirDefenseSandbox;

internal sealed class BudgetTechnologyFactionRuntimeState
{
	public HashSet<string> CompletedNodeIds { get; } = new(StringComparer.OrdinalIgnoreCase);
	public string? ActiveNodeId { get; set; }
	public string? ActiveRequestId { get; set; }
	public double ProgressSeconds { get; set; }
}

public sealed partial class SimulationWorld
{
	private static readonly (double XKm, double YKm)[] BudgetTechnologyAiGroundDeploymentOffsetsKm =
	[
		(12.0, 0.0), (0.0, 12.0), (-12.0, 0.0), (0.0, -12.0),
		(8.0, 8.0), (-8.0, 8.0), (-8.0, -8.0), (8.0, -8.0),
		(18.0, 0.0), (0.0, 18.0), (-18.0, 0.0), (0.0, -18.0)
	];

	public bool HasTechnologyTreeMatch => HasBudgetMatch && _budgetMatchState?.Rules.TechnologyTree is not null;

	public IReadOnlyList<BudgetTechnologyNode> GetBudgetTechnologyTreeSnapshot() =>
		_budgetMatchState?.Rules.TechnologyTree is not BudgetTechnologyTreeRules technologyTree
			? Array.Empty<BudgetTechnologyNode>()
			: Array.AsReadOnly(technologyTree.Nodes.Select(CloneTechnologyNode).ToArray());

	public BudgetTechnologyFactionSnapshot? GetBudgetTechnologyFactionSnapshot(Faction faction)
	{
		if (!HasTechnologyTreeMatch || _budgetMatchState is null
			|| !_budgetMatchState.TechnologyFactions.TryGetValue(faction, out BudgetTechnologyFactionRuntimeState? state))
			return null;
		BudgetTechnologyNode? activeNode = state.ActiveNodeId is null ? null
			: _budgetMatchState.Rules.TechnologyTree!.Nodes.First(node =>
				string.Equals(node.Id, state.ActiveNodeId, StringComparison.OrdinalIgnoreCase));
		return new BudgetTechnologyFactionSnapshot(faction,
			Array.AsReadOnly(state.CompletedNodeIds.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray()),
			state.ActiveNodeId, state.ActiveRequestId, state.ProgressSeconds,
			activeNode?.ResearchDurationSeconds ?? 0.0);
	}

	/// <summary>Returns an immutable presentation projection; Core remains authoritative for eligibility and commands.</summary>
	public IReadOnlyList<BudgetTechnologyResearchNodeSnapshot> GetBudgetTechnologyResearchNodeSnapshots(Faction faction)
	{
		if (!HasTechnologyTreeMatch || _budgetMatchState is null
			|| !_budgetMatchState.TechnologyFactions.TryGetValue(faction, out BudgetTechnologyFactionRuntimeState? state))
			return Array.Empty<BudgetTechnologyResearchNodeSnapshot>();

		BudgetTechnologyTreeRules rules = _budgetMatchState.Rules.TechnologyTree!;
		var snapshots = new List<BudgetTechnologyResearchNodeSnapshot>(rules.Nodes.Count);
		foreach (BudgetTechnologyNode node in rules.Nodes)
		{
			bool completed = state.CompletedNodeIds.Contains(node.Id);
			bool researching = string.Equals(state.ActiveNodeId, node.Id, StringComparison.OrdinalIgnoreCase);
			string reason = string.Empty;
			bool available = !completed && !researching
				&& TryGetBudgetTechnologyNodeStartBlockReason(faction, node, state, out reason);
			string? blockingReason = null;
			bool canStart = available && BattleStarted && string.IsNullOrEmpty(Outcome)
				&& faction == _budgetMatchState.Rules.PlayerFaction;

			if (completed)
				blockingReason = null;
			else if (researching)
				blockingReason = null;
			else if (!available)
				blockingReason = reason;
			else if (!BattleStarted)
				blockingReason = "研发命令只允许在进行中的科技树战斗中提交。";
			else if (!string.IsNullOrEmpty(Outcome))
				blockingReason = "战局已经结束，不能开始新的研发。";
			else if (faction != _budgetMatchState.Rules.PlayerFaction)
				blockingReason = "公开研发入口只允许操作本局所选玩家阵营。";

			BudgetTechnologyResearchNodeStatus status = completed
				? BudgetTechnologyResearchNodeStatus.Completed
				: researching ? BudgetTechnologyResearchNodeStatus.Researching
				: available ? BudgetTechnologyResearchNodeStatus.Available
				: BudgetTechnologyResearchNodeStatus.Locked;
			snapshots.Add(new BudgetTechnologyResearchNodeSnapshot(CloneTechnologyNode(node),
				status, canStart, blockingReason));
		}
		return snapshots.AsReadOnly();
	}

	/// <summary>Returns only currently unlocked, scenario-allowed fixed-wing and rotary-wing aircraft definitions.</summary>
	public IReadOnlyList<string> GetBudgetTechnologyUnlockedAircraftDefinitionIds(Faction faction)
	{
		if (!HasTechnologyTreeMatch || _budgetMatchState is null
			|| !_budgetMatchState.TechnologyFactions.TryGetValue(faction, out BudgetTechnologyFactionRuntimeState? state))
			return Array.Empty<string>();

		BudgetTechnologyTreeRules rules = _budgetMatchState.Rules.TechnologyTree!;
		BudgetFactionTechnologySetup factionRules = rules.Factions.Single(item => item.Faction == faction);
		HashSet<string> completedNodeIds = new(state.CompletedNodeIds, StringComparer.OrdinalIgnoreCase);
		completedNodeIds.UnionWith(factionRules.InitiallyCompletedNodeIds);
		return Array.AsReadOnly(_budgetMatchState.Rules.AllowedUnitDefinitionIds
			.Where(id => Catalog.TryGetUnit(id, out UnitDefinition definition)
				&& (definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter)
				&& IsTechnologyUnitUnlocked(factionRules, completedNodeIds, rules, definition.Id))
			.OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
			.ToArray());
	}

	/// <summary>Accepts research for the selected player faction; opponent AI requests use a separate private Core path.</summary>
	public bool TryStartBudgetResearch(string requestId, Faction faction, string nodeId,
		out bool alreadyStarted, out string reason)
		=> TryStartBudgetResearchCore(requestId, faction, nodeId, allowTechnologyAiResearch: false,
			out alreadyStarted, out reason);

	private bool TryStartBudgetResearchCore(string requestId, Faction faction, string nodeId,
		bool allowTechnologyAiResearch, out bool alreadyStarted, out string reason)
	{
		alreadyStarted = false;
		if (!HasTechnologyTreeMatch || _budgetMatchState is null)
		{
			reason = "当前预算关卡未启用科技树研发规则。";
			return false;
		}
		if (!BattleStarted || !string.IsNullOrEmpty(Outcome))
		{
			reason = "研发命令只允许在进行中的科技树战斗中提交。";
			return false;
		}
		if (!IsValidRequestId(requestId) || !Enum.IsDefined(typeof(Faction), faction)
			|| string.IsNullOrWhiteSpace(nodeId))
		{
			reason = "研发请求编号、阵营或节点编号无效。";
			return false;
		}
		if (faction != _budgetMatchState.Rules.PlayerFaction
			&& !(allowTechnologyAiResearch && IsBudgetTechnologyAiFaction(faction)))
		{
			reason = "战中公开研发入口只接受本局所选玩家阵营。";
			return false;
		}
		BudgetTechnologyNode? node = FindTechnologyNode(_budgetMatchState.Rules.TechnologyTree!, nodeId);
		if (node is null || !_budgetMatchState.TechnologyFactions.TryGetValue(faction,
			out BudgetTechnologyFactionRuntimeState? state))
		{
			reason = "当前关卡找不到该阵营或科技节点。";
			return false;
		}
		string fingerprint = CreateTechnologyResearchFingerprint(_budgetMatchState.Rules, faction, node);
		BudgetLedgerEntry? replay = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			string.Equals(entry.RequestId, requestId, StringComparison.Ordinal));
		if (replay is not null)
		{
			bool exactReplay = replay.Kind == BudgetLedgerEntryKind.Research
				&& replay.Faction == faction && replay.AmountUsd == node.ResearchCostUsd
				&& replay.AssetValueUsd == 0 && replay.Lines.Count == 0 && replay.Units.Count == 0
				&& string.Equals(replay.RelatedRequestId, node.Id, StringComparison.OrdinalIgnoreCase)
				&& string.Equals(replay.RequestFingerprint, fingerprint, StringComparison.Ordinal);
			if (exactReplay)
			{
				if (IsBudgetResearchCancelled(replay.RequestId))
				{
					reason = "该研发请求已取消；重启必须使用新请求编号并重新支付完整研发费。";
					return false;
				}
				alreadyStarted = true;
				reason = string.Empty;
				return true;
			}
			reason = "该研发请求编号已被不同的预算交易使用。";
			return false;
		}
		if (!TryGetBudgetTechnologyNodeStartBlockReason(faction, node, state, out reason))
			return false;

		BudgetLedgerEntry transaction = CreateBudgetLedgerEntry(requestId, BudgetLedgerEntryKind.Research,
			faction, node.ResearchCostUsd, assetValueUsd: 0,
			Array.Empty<BudgetCostLine>(), Array.Empty<BudgetPurchasedUnitSnapshot>(), fingerprint);
		transaction.RelatedRequestId = node.Id;
		_budgetMatchState.Ledger.Add(transaction);
		state.ActiveNodeId = node.Id;
		state.ActiveRequestId = requestId;
		state.ProgressSeconds = 0.0;
		Log($"{FactionLabel(faction)}开始研发 {node.Name}：已从统一预算扣除 {FormatBudgetUsd(node.ResearchCostUsd)}；预计 {node.ResearchDurationSeconds:0.##} 秒仿真时间。" );
		reason = string.Empty;
		return true;
	}

	/// <summary>Ends the selected player faction's active research without refund; a later attempt pays in full under a new request ID.</summary>
	public bool TryCancelBudgetResearch(string cancellationRequestId, Faction faction,
		string researchRequestId, out bool alreadyCancelled, out string reason)
	{
		alreadyCancelled = false;
		if (!HasTechnologyTreeMatch || _budgetMatchState is null)
		{
			reason = "当前预算关卡未启用科技树研发规则。";
			return false;
		}
		if (!BattleStarted || !string.IsNullOrEmpty(Outcome))
		{
			reason = "只能在进行中的科技树战斗里取消研发。";
			return false;
		}
		if (!IsValidRequestId(cancellationRequestId) || !IsValidRequestId(researchRequestId)
			|| !Enum.IsDefined(typeof(Faction), faction))
		{
			reason = "研发取消编号或阵营无效。";
			return false;
		}
		if (faction != _budgetMatchState.Rules.PlayerFaction)
		{
			reason = "战中公开取消研发入口只接受本局所选玩家阵营。";
			return false;
		}
		BudgetLedgerEntry? research = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			entry.Kind == BudgetLedgerEntryKind.Research
			&& string.Equals(entry.RequestId, researchRequestId, StringComparison.Ordinal));
		if (research is null || research.Faction != faction
			|| FindTechnologyNode(_budgetMatchState.Rules.TechnologyTree!, research.RelatedRequestId) is not BudgetTechnologyNode node)
		{
			reason = "找不到该阵营对应的研发请求。";
			return false;
		}
		string fingerprint = CreateTechnologyResearchCancellationFingerprint(_budgetMatchState.Rules,
			faction, researchRequestId, node.Id);
		BudgetLedgerEntry? replay = _budgetMatchState.Ledger.FirstOrDefault(entry =>
			string.Equals(entry.RequestId, cancellationRequestId, StringComparison.Ordinal));
		if (replay is not null)
		{
			bool exactReplay = replay.Kind == BudgetLedgerEntryKind.ResearchCancellation
				&& replay.Faction == faction && replay.AmountUsd == 0 && replay.AssetValueUsd == 0
				&& replay.Lines.Count == 0 && replay.Units.Count == 0
				&& string.Equals(replay.RelatedRequestId, researchRequestId, StringComparison.Ordinal)
				&& string.Equals(replay.RequestFingerprint, fingerprint, StringComparison.Ordinal);
			if (exactReplay)
			{
				alreadyCancelled = true;
				reason = string.Empty;
				return true;
			}
			reason = "该请求编号已被不同的预算交易使用。";
			return false;
		}
		if (_budgetMatchState.Ledger.Any(entry => entry.Kind == BudgetLedgerEntryKind.ResearchCancellation
			&& string.Equals(entry.RelatedRequestId, researchRequestId, StringComparison.Ordinal)))
		{
			reason = "该研发尝试已经取消；不得对同一尝试重复结算。";
			return false;
		}
		if (!_budgetMatchState.TechnologyFactions.TryGetValue(faction,
			out BudgetTechnologyFactionRuntimeState? state)
			|| !string.Equals(state.ActiveRequestId, researchRequestId, StringComparison.Ordinal)
			|| !string.Equals(state.ActiveNodeId, node.Id, StringComparison.OrdinalIgnoreCase))
		{
			reason = "该研发尝试不是此阵营当前唯一的活动任务。";
			return false;
		}

		BudgetLedgerEntry cancellation = CreateBudgetLedgerEntry(cancellationRequestId,
			BudgetLedgerEntryKind.ResearchCancellation, faction, amountUsd: 0, assetValueUsd: 0,
			Array.Empty<BudgetCostLine>(), Array.Empty<BudgetPurchasedUnitSnapshot>(), fingerprint);
		cancellation.RelatedRequestId = researchRequestId;
		_budgetMatchState.Ledger.Add(cancellation);
		state.ActiveNodeId = null;
		state.ActiveRequestId = null;
		state.ProgressSeconds = 0.0;
		Log($"{FactionLabel(faction)}取消研发 {node.Name}：已投入资金不退回；若重启须重新支付完整费用。" );
		reason = string.Empty;
		return true;
	}

	internal void UpdateBudgetTechnologyResearch(double deltaSeconds)
	{
		if (!HasTechnologyTreeMatch || _budgetMatchState is null || !BattleStarted
			|| IsPaused || !string.IsNullOrEmpty(Outcome) || !double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0)
			return;

		foreach ((Faction faction, BudgetTechnologyFactionRuntimeState state) in _budgetMatchState.TechnologyFactions)
		{
			if (state.ActiveNodeId is null)
				continue;
			BudgetTechnologyNode node = _budgetMatchState.Rules.TechnologyTree!.Nodes.First(candidate =>
				string.Equals(candidate.Id, state.ActiveNodeId, StringComparison.OrdinalIgnoreCase));
			double nextProgress = state.ProgressSeconds + deltaSeconds;
			if (!double.IsFinite(nextProgress))
				throw new InvalidOperationException("Core 研发进度超出有限时间范围。" );
			state.ProgressSeconds = Math.Min(node.ResearchDurationSeconds, nextProgress);
			if (state.ProgressSeconds + 1e-9 < node.ResearchDurationSeconds)
				continue;

			state.CompletedNodeIds.Add(node.Id);
			state.ActiveNodeId = null;
			state.ActiveRequestId = null;
			state.ProgressSeconds = 0.0;
			Log($"{FactionLabel(faction)}完成研发 {node.Name}；已解锁 {node.UnlockUnitDefinitionIds.Count} 个平台、{node.UnlockWeaponDefinitionIds.Count} 种武器。" );
		}
	}

	/// <summary>Assigns one Core-owned patrol after an eligible opponent aircraft completes takeoff.</summary>
	internal void AssignBudgetTechnologyAiAirMissionAfterTakeoff(Unit aircraft)
	{
		if (_budgetMatchState is null || aircraft is null
			|| !IsBudgetTechnologyAiFaction(aircraft.Faction)
			|| !aircraft.IsAlive || !aircraft.AutoControl || aircraft.DirectFlightControl
			|| aircraft.AirMission != AirMissionState.Combat
			|| aircraft.AircraftPhysics.GroundState != AircraftGroundState.Airborne
			|| aircraft.MissionTask is not null || aircraft.ManualTargetId.HasValue
			|| aircraft.HasManualMoveDestination
			|| !HasBudgetTechnologyAiAirCombatStores(aircraft))
			return;

		bool hasUnfinishedOffensiveObjective = GetBudgetScenarioObjectiveProgressSnapshot()
			.Any(objective => objective.VictoryFaction == aircraft.Faction
				&& objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
				&& !objective.IsComplete);
		Faction patrolFaction = hasUnfinishedOffensiveObjective
			&& HasBudgetTechnologyAiStrikeStores(aircraft)
			? GetOpponentFaction(aircraft.Faction)
			: aircraft.Faction;
		if (!TryGetBudgetTechnologyAiAirPatrolArea(aircraft, patrolFaction,
			out double centerXKm, out double centerYKm, out double patrolRadiusKm,
			out int initialPatrolLegIndex, out AreaPatrolPattern patrolPattern))
		{
			Log($"AI航空任务未分配：{aircraft.Label} 找不到本局公开部署区定义的有效巡逻区域；保留既有自动传感器搜索。" );
			return;
		}

		BudgetScenarioInitialAiTask authoredTask = new()
		{
			Id = "ai-air-mission-" + ((int)aircraft.Faction).ToString(CultureInfo.InvariantCulture)
				+ "-" + aircraft.Id.ToString(CultureInfo.InvariantCulture),
			Kind = UnitMissionTaskKind.PatrolWithinArea,
			WaypointXKm = centerXKm,
			WaypointYKm = centerYKm,
			PatrolRadiusKm = patrolRadiusKm
		};
		string reason;
		bool assigned = patrolPattern == AreaPatrolPattern.ForwardLawnmowerSweep
			&& patrolFaction != aircraft.Faction && HasBudgetTechnologyAiStrikeStores(aircraft)
			? TryAssignBudgetTechnologyAiStrikeSearchLane(aircraft, authoredTask,
				centerXKm, centerYKm, patrolRadiusKm, out reason)
			: TryAssignScenarioInitialAiTask(aircraft, authoredTask, initialPatrolLegIndex,
				patrolPattern, out reason);
		if (!assigned)
			Log($"AI航空任务未分配：{aircraft.Label} 的区域巡逻请求被Core拒绝：{reason}" );
	}

	private bool TryAssignBudgetTechnologyAiStrikeSearchLane(Unit newAircraft,
		BudgetScenarioInitialAiTask authoredTask, double centerXKm, double centerYKm,
		double patrolRadiusKm, out string reason)
	{
		string missionPrefix = "ai-air-mission-"
			+ ((int)newAircraft.Faction).ToString(CultureInfo.InvariantCulture) + "-";
		Unit[] squadron = Units.Where(unit => unit.Id != newAircraft.Id && unit.IsAlive
			&& unit.Faction == newAircraft.Faction && unit.IsAirUnit
			&& unit.MissionTask is { Status: UnitMissionTaskStatus.Active,
				Kind: UnitMissionTaskKind.PatrolWithinArea,
				AreaPatrolPattern: AreaPatrolPattern.ForwardLawnmowerSweep } task
			&& task.TaskId.StartsWith(missionPrefix, StringComparison.Ordinal)
			&& Math.Abs(task.WaypointXKm - centerXKm) <= 1e-6
			&& Math.Abs(task.WaypointYKm - centerYKm) <= 1e-6
			&& Math.Abs(task.PatrolRadiusKm - patrolRadiusKm) <= 1e-6)
			.Append(newAircraft)
			.OrderBy(unit => unit.Id)
			.ToArray();
		int laneCount = Math.Min(UnitMissionTaskState.ForwardLawnmowerSearchRowCount,
			squadron.Length);
		int newAircraftIndex = Array.FindIndex(squadron, unit => unit.Id == newAircraft.Id);
		if (laneCount < 1 || newAircraftIndex < 0)
		{
			reason = "Core 无法为新出动的攻击机建立公开部署区搜索编组。";
			return false;
		}

		int newLaneIndex = newAircraftIndex % laneCount;
		int newLegIndex = FindNearestBudgetTechnologyAiLawnmowerLeg(newAircraft,
			centerXKm, centerYKm, patrolRadiusKm, newLaneIndex, laneCount,
			preferCenterRowStart: true);
		if (!TryAssignScenarioInitialAiTask(newAircraft, authoredTask, newLegIndex,
			AreaPatrolPattern.ForwardLawnmowerSweep, newLaneIndex, laneCount, out reason))
			return false;

		for (int aircraftIndex = 0; aircraftIndex < squadron.Length; aircraftIndex++)
		{
			Unit aircraft = squadron[aircraftIndex];
			if (aircraft.Id == newAircraft.Id || aircraft.MissionTask is not UnitMissionTaskState currentTask)
				continue;

			int laneIndex = aircraftIndex % laneCount;
			UnitMissionTaskState laneTask = currentTask with
			{
				PatrolLaneIndex = laneIndex,
				PatrolLaneCount = laneCount,
				PatrolLegIndex = 0
			};
			int nearestLegIndex = FindNearestBudgetTechnologyAiLawnmowerLeg(aircraft,
				laneTask.WaypointXKm, laneTask.WaypointYKm, laneTask.PatrolRadiusKm,
				laneIndex, laneCount);
			bool laneChanged = currentTask.PatrolLaneIndex != laneIndex
				|| currentTask.PatrolLaneCount != laneCount;
			laneTask = laneTask with { PatrolLegIndex = nearestLegIndex };
			aircraft.MissionTask = laneTask;
			if (laneChanged)
			{
				Log($"AI航空搜索分区重排：{aircraft.Label} 转入第 {laneIndex + 1}/{laneCount} 条并行搜索航线，"
					+ $"当前循环 {laneTask.GetActiveWaypointCount()} 个真实航点。" );
			}
		}

		reason = string.Empty;
		return true;
	}

	private int FindNearestBudgetTechnologyAiLawnmowerLeg(Unit aircraft,
		double centerXKm, double centerYKm, double patrolRadiusKm,
		int patrolLaneIndex, int patrolLaneCount, bool preferCenterRowStart = false)
	{
		UnitMissionTaskState candidate = new(string.Empty,
			UnitMissionTaskKind.PatrolWithinArea, UnitMissionTaskStatus.Active,
			centerXKm, centerYKm, PatrolRadiusKm: patrolRadiusKm,
			AreaPatrolPattern: AreaPatrolPattern.ForwardLawnmowerSweep,
			PatrolLaneIndex: patrolLaneIndex, PatrolLaneCount: patrolLaneCount);
		int waypointCount = candidate.GetActiveWaypointCount();
		int firstLegIndex = 0;
		int finalLegIndex = waypointCount;
		if (preferCenterRowStart)
		{
			int centerRowOrdinal = UnitMissionTaskState.GetForwardLawnmowerRowOrdinalNearestToCenter(
				patrolLaneIndex, patrolLaneCount);
			firstLegIndex = centerRowOrdinal * 2;
			finalLegIndex = firstLegIndex + 2;
		}
		int nearestLegIndex = firstLegIndex;
		double nearestDistanceKm = double.PositiveInfinity;
		for (int legIndex = firstLegIndex; legIndex < finalLegIndex; legIndex++)
		{
			(double waypointXKm, double waypointYKm) = (candidate with
				{ PatrolLegIndex = legIndex }).GetActiveWaypoint();
			double distanceKm = MeasureSurfaceDistanceKm(aircraft.X, aircraft.Y,
				waypointXKm, waypointYKm);
			if (double.IsFinite(distanceKm) && distanceKm < nearestDistanceKm)
			{
				nearestDistanceKm = distanceKm;
				nearestLegIndex = legIndex;
			}
		}
		return nearestLegIndex;
	}

	private bool TryGetBudgetTechnologyAiAirPatrolArea(Unit aircraft, Faction patrolFaction,
		out double centerXKm, out double centerYKm, out double patrolRadiusKm,
		out int initialPatrolLegIndex, out AreaPatrolPattern patrolPattern)
	{
		centerXKm = 0.0;
		centerYKm = 0.0;
		patrolRadiusKm = 0.0;
		initialPatrolLegIndex = 0;
		patrolPattern = patrolFaction != aircraft.Faction && HasBudgetTechnologyAiStrikeStores(aircraft)
			? AreaPatrolPattern.ForwardLawnmowerSweep
			: AreaPatrolPattern.RadialSectorSweep;
		if (_budgetMatchState is null || !Enum.IsDefined(typeof(Faction), patrolFaction))
			return false;

		BudgetDeploymentZone? selectedZone = null;
		double selectedDistanceKm = double.PositiveInfinity;
		foreach (BudgetDeploymentZone zone in _budgetMatchState.Rules.DeploymentZones)
		{
			if (zone.Faction != patrolFaction
				|| !double.IsFinite(zone.MinimumXKm) || !double.IsFinite(zone.MaximumXKm)
				|| !double.IsFinite(zone.MinimumYKm) || !double.IsFinite(zone.MaximumYKm)
				|| zone.MinimumXKm < 0.0 || zone.MinimumYKm < 0.0
				|| zone.MaximumXKm > MapWidthKm || zone.MaximumYKm > MapHeightKm
				|| zone.MaximumXKm <= zone.MinimumXKm || zone.MaximumYKm <= zone.MinimumYKm)
				continue;

			double nearestXKm = Math.Clamp(aircraft.X, zone.MinimumXKm, zone.MaximumXKm);
			double nearestYKm = Math.Clamp(aircraft.Y, zone.MinimumYKm, zone.MaximumYKm);
			double distanceKm = MeasureSurfaceDistanceKm(aircraft.X, aircraft.Y, nearestXKm, nearestYKm);
			if (!double.IsFinite(distanceKm))
				continue;
			if (selectedZone is null || distanceKm < selectedDistanceKm
				|| (distanceKm == selectedDistanceKm && zone.MinimumXKm < selectedZone.MinimumXKm)
				|| (distanceKm == selectedDistanceKm && zone.MinimumXKm == selectedZone.MinimumXKm
					&& zone.MinimumYKm < selectedZone.MinimumYKm))
			{
				selectedZone = zone;
				selectedDistanceKm = distanceKm;
			}
		}
		if (selectedZone is null)
			return false;

		centerXKm = (selectedZone.MinimumXKm + selectedZone.MaximumXKm) * 0.5;
		centerYKm = (selectedZone.MinimumYKm + selectedZone.MaximumYKm) * 0.5;
		double shorterZoneDimensionKm = Math.Min(
			selectedZone.MaximumXKm - selectedZone.MinimumXKm,
			selectedZone.MaximumYKm - selectedZone.MinimumYKm);
		// Search a circle contained in the published deployment zone. Offensive
		// aircraft fly parallel forward-looking lanes rather than widely spaced radial
		// spokes, so a silent ground asset cannot sit between two sensor passes. The
		// AI receives no objective coordinates: it can prosecute only after this
		// aircraft has produced a fresh local sensor track.
		patrolRadiusKm = Math.Min(shorterZoneDimensionKm * 0.30,
			Math.Min(Math.Min(centerXKm, MapWidthKm - centerXKm),
				Math.Min(centerYKm, MapHeightKm - centerYKm)));
		if (!double.IsFinite(centerXKm) || !double.IsFinite(centerYKm)
			|| !double.IsFinite(patrolRadiusKm) || patrolRadiusKm <= 0.5)
			return false;

		double nearestWaypointDistanceKm = double.PositiveInfinity;
		for (int legIndex = 0; legIndex < UnitMissionTaskState.GetPatrolWaypointCount(patrolPattern); legIndex++)
		{
			(double waypointXKm, double waypointYKm) = new UnitMissionTaskState(
				string.Empty, UnitMissionTaskKind.PatrolWithinArea, UnitMissionTaskStatus.Active,
				centerXKm, centerYKm, PatrolRadiusKm: patrolRadiusKm,
				PatrolLegIndex: legIndex, AreaPatrolPattern: patrolPattern).GetActiveWaypoint();
			double distanceKm = MeasureSurfaceDistanceKm(aircraft.X, aircraft.Y, waypointXKm, waypointYKm);
			if (double.IsFinite(distanceKm) && distanceKm < nearestWaypointDistanceKm)
			{
				nearestWaypointDistanceKm = distanceKm;
				initialPatrolLegIndex = legIndex;
			}
		}
		return double.IsFinite(nearestWaypointDistanceKm);
	}

	private static bool HasBudgetTechnologyAiAirCombatStores(Unit aircraft) => aircraft.Loadout.Any(mounted =>
		mounted.RemainingCount > 0 && mounted.Definition.Role is (WeaponRole.AirToAir
			or WeaponRole.AirToGround or WeaponRole.AntiRadiation or WeaponRole.AntiShip
			or WeaponRole.Ballistic or WeaponRole.Gun));

	private static bool HasBudgetTechnologyAiStrikeStores(Unit aircraft) => aircraft.Loadout.Any(mounted =>
		mounted.RemainingCount > 0 && mounted.Definition.Role is (WeaponRole.AirToGround
			or WeaponRole.AntiRadiation or WeaponRole.AntiShip or WeaponRole.Ballistic));

	/// <summary>
	/// Plans research and purchases only for the non-player faction. Threat observations are collected
	/// from that faction's own sensor contacts and accepted orders use the same Core transactions as the player.
	/// </summary>
	internal void UpdateBudgetTechnologyAiResearch()
	{
		if (!HasTechnologyTreeMatch || _budgetMatchState is null || !BattleStarted || IsPaused
			|| !string.IsNullOrEmpty(Outcome))
			return;

		BudgetTechnologyTreeRules rules = _budgetMatchState.Rules.TechnologyTree!;
		if (rules.OpponentAiPolicy != BudgetTechnologyAiPolicy.Standard
			|| !_budgetMatchState.TechnologyFactions.TryGetValue(GetOpponentFaction(PlayerFaction),
				out BudgetTechnologyFactionRuntimeState? state))
			return;

		Faction faction = GetOpponentFaction(PlayerFaction);
		if (state.ActiveNodeId is null && rules.AiProcurementBudgetFraction > 0.0)
			UpdateBudgetTechnologyAiGroundProcurement(faction, rules, state);
		if (state.ActiveNodeId is not null)
			return;

		if (!TryGetBudgetBalance(faction, out long balanceUsd, out _))
			return;

		long initialBudgetUsd = faction == Faction.Defender
			? _budgetMatchState.Rules.DefenderInitialBudgetUsd
			: _budgetMatchState.Rules.AttackerInitialBudgetUsd;
		decimal earnedBudgetUsd = _budgetMatchState.Ledger
			.Where(entry => entry.Faction == faction && entry.AmountUsd > 0
				&& (entry.Kind is BudgetLedgerEntryKind.Income
					or BudgetLedgerEntryKind.UnitKillReward
					or BudgetLedgerEntryKind.StrategicTargetReward))
			.Sum(entry => (decimal)entry.AmountUsd);
		long researchBudgetCapUsd;
		try
		{
			researchBudgetCapUsd = decimal.ToInt64(decimal.Floor(
				((decimal)initialBudgetUsd + earnedBudgetUsd) * (decimal)rules.AiResearchBudgetFraction));
		}
		catch (OverflowException)
		{
			return;
		}
		long researchSpentUsd;
		try
		{
			researchSpentUsd = checked(_budgetMatchState.Ledger
				.Where(entry => entry.Faction == faction && entry.Kind == BudgetLedgerEntryKind.Research)
				.Aggregate(0L, (sum, entry) => checked(sum + entry.AmountUsd)));
		}
		catch (OverflowException)
		{
			return;
		}
		long remainingResearchBudgetUsd = Math.Min(balanceUsd,
			Math.Max(0L, researchBudgetCapUsd - researchSpentUsd));
		if (remainingResearchBudgetUsd <= 0)
		{
			UpdateBudgetTechnologyAiAircraftProcurement(faction, rules, state);
			return;
		}

		BudgetTechnologyNode[] eligibleNodes = rules.Nodes
			.Where(node => !state.CompletedNodeIds.Contains(node.Id)
				&& node.ResearchCostUsd <= remainingResearchBudgetUsd
				&& node.PrerequisiteNodeIds.All(state.CompletedNodeIds.Contains))
			.ToArray();
		if (eligibleNodes.Length == 0)
		{
			UpdateBudgetTechnologyAiAircraftProcurement(faction, rules, state);
			return;
		}

		Unit[] friendlyUnits = Units.Where(unit => unit.IsAlive && unit.Faction == faction).ToArray();
		BudgetTechnologyAiThreatAssessment threats = AssessBudgetTechnologyAiThreats(faction);
		int friendlyAirDefenseCount = friendlyUnits.Count(unit =>
			unit.Definition.AirDefenseRole != AirDefenseComponentRole.None);
		int friendlyRadarCount = friendlyUnits.Count(unit =>
			unit.Definition.EffectiveRadarFunctions != RadarFunction.None);
		int friendlyStrikeAircraftCount = friendlyUnits.Count(IsBudgetTechnologyAiStrikeAircraft);
		bool hasAvailableAirport = GetBudgetAircraftProductionAirportSnapshots(faction)
			.Any(airport => airport.IsAvailable);
		int defendedStrategicAssetCount = CountBudgetTechnologyAiDefendedObjectives(faction);
		bool hasRemainingOffensiveObjective = GetBudgetScenarioObjectiveProgressSnapshot()
			.Any(objective => objective.VictoryFaction == faction && !objective.IsComplete);

		BudgetTechnologyNode? selected = eligibleNodes
			.Select(node => (Node: node, Score: ScoreBudgetTechnologyAiResearchNode(node, friendlyUnits,
				friendlyAirDefenseCount, friendlyRadarCount, friendlyStrikeAircraftCount,
				hasAvailableAirport, defendedStrategicAssetCount, hasRemainingOffensiveObjective,
				rules.AiProcurementBudgetFraction > 0.0, threats)))
			.OrderByDescending(candidate => candidate.Score)
			.ThenBy(candidate => candidate.Node.ResearchCostUsd)
			.ThenBy(candidate => candidate.Node.ResearchDurationSeconds)
			.ThenBy(candidate => candidate.Node.Id, StringComparer.OrdinalIgnoreCase)
			.Select(candidate => candidate.Node)
			.FirstOrDefault();
		if (selected is null)
		{
			UpdateBudgetTechnologyAiAircraftProcurement(faction, rules, state);
			return;
		}

		string requestPrefix = "ai-tech-" + _budgetMatchState.MatchInstanceId + "-" + ((int)faction).ToString(CultureInfo.InvariantCulture) + "-";
		int requestSequence = _budgetMatchState.Ledger.Count(entry => entry.Faction == faction
			&& entry.Kind == BudgetLedgerEntryKind.Research
			&& entry.RequestId.StartsWith(requestPrefix, StringComparison.Ordinal)) + 1;
		string requestId = requestPrefix + requestSequence.ToString(CultureInfo.InvariantCulture);
		if (TryStartBudgetResearchCore(requestId, faction, selected.Id, allowTechnologyAiResearch: true,
			out _, out _))
			Log($"AI 预算计划：依据本方已识别威胁、兵力与任务目标，启动 {selected.Name} 研发；研发额度上限为初始/已获资金的 {rules.AiResearchBudgetFraction:P0}。" );
	}

	private BudgetTechnologyAiThreatAssessment AssessBudgetTechnologyAiThreats(Faction faction)
	{
		Faction hostileFaction = GetOpponentFaction(faction);
		HashSet<string> observed = new(StringComparer.Ordinal);
		int knownHostileAirUnits = 0;
		int knownHostileBallisticTracks = 0;
		int knownHostileOtherUnits = 0;
		foreach (Unit sensor in Units.Where(unit => unit.IsAlive && unit.Faction == faction
			&& (unit.Definition.EffectiveRadarFunctions != RadarFunction.None
				|| unit.HasRwr || CanUseEsmReceiver(unit))))
		{
			foreach (RadarContact contact in GetRadarContacts(sensor))
			{
				if (contact.Faction != hostileFaction || contact.AgeSeconds > 30.0)
					continue;
				string contactKey = contact.UnitId.HasValue
					? "U:" + contact.UnitId.Value.ToString(CultureInfo.InvariantCulture)
					: contact.ProjectileId.HasValue
						? "P:" + contact.ProjectileId.Value.ToString(CultureInfo.InvariantCulture)
						: contact.Key;
				if (!observed.Add(contactKey))
					continue;
				if (contact.IsBallistic)
				{
					knownHostileBallisticTracks++;
					continue;
				}
				if (contact.UnitId.HasValue && contact.Detail == RadarContactDetail.Identified
					&& GetUnit(contact.UnitId.Value) is Unit identified && identified.IsAirUnit)
					knownHostileAirUnits++;
				else if (contact.UnitId.HasValue)
					knownHostileOtherUnits++;
			}
		}
		return new BudgetTechnologyAiThreatAssessment(knownHostileAirUnits,
			knownHostileBallisticTracks, knownHostileOtherUnits);
	}

	private int CountBudgetTechnologyAiDefendedObjectives(Faction faction)
	{
		if (_budgetMatchState is null)
			return 0;
		Faction hostileFaction = GetOpponentFaction(faction);
		return _budgetMatchState.Rules.MissionObjectiveSets
			.Where(set => set.VictoryFaction == hostileFaction)
			.SelectMany(set => set.Conditions)
			.Where(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset)
			.Select(objective => objective.AssetRequestId)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.Count(requestId => _budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(requestId,
				out BudgetLedgerEntry? grant) && grant.Units.Any(snapshot => GetUnit(snapshot.UnitId)?.IsAlive == true));
	}

	private double ScoreBudgetTechnologyAiResearchNode(BudgetTechnologyNode node,
		IReadOnlyList<Unit> friendlyUnits, int friendlyAirDefenseCount, int friendlyRadarCount,
		int friendlyStrikeAircraftCount, bool hasAvailableAirport, int defendedStrategicAssetCount,
		bool hasRemainingOffensiveObjective, bool isProcurementEnabled,
		BudgetTechnologyAiThreatAssessment threats)
	{
		UnitDefinition[] unlockedUnits = node.UnlockUnitDefinitionIds
			.Select(id => Catalog.TryGetUnit(id, out UnitDefinition definition) ? definition : null)
			.Where(definition => definition is not null)
			.Cast<UnitDefinition>()
			.ToArray();
		bool addsAirDefense = unlockedUnits.Any(definition =>
			definition.AirDefenseRole != AirDefenseComponentRole.None);
		bool addsRadar = unlockedUnits.Any(definition =>
			definition.Kind == UnitKind.Radar || definition.EffectiveRadarFunctions != RadarFunction.None);
		bool addsStrikeAircraft = unlockedUnits.Any(HasBudgetTechnologyAiStrikeCapability)
			|| node.UnlockWeaponDefinitionIds.Any(id => Catalog.TryGetWeapon(id, out WeaponDefinition weapon)
				&& weapon.Role is (WeaponRole.AirToGround or WeaponRole.AntiRadiation
					or WeaponRole.AntiShip or WeaponRole.Ballistic)
				&& friendlyUnits.Any(unit => unit.IsAirUnit
					&& unit.Definition.CompatibleWeaponIds.Contains(id, StringComparer.OrdinalIgnoreCase)));
		bool addsBallisticDefense = node.UnlockWeaponDefinitionIds.Any(id =>
			Catalog.TryGetWeapon(id, out WeaponDefinition weapon) && weapon.InterceptsBallistic)
			|| unlockedUnits.Any(definition => definition.DefaultLoadout.Any(entry =>
				Catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon) && weapon.InterceptsBallistic));
		bool addsLogistics = unlockedUnits.Any(definition => definition.Kind == UnitKind.LogisticsVehicle
			|| definition.AirDefenseRole == AirDefenseComponentRole.Logistics);

		double score = Math.Min(8, unlockedUnits.Length) * 2.0;
		if (threats.KnownHostileBallisticTracks > 0)
		{
			if (addsBallisticDefense) score += 1000.0 + Math.Min(100, threats.KnownHostileBallisticTracks) * 10.0;
			else if (addsAirDefense || addsRadar) score += 120.0;
		}
		if (threats.KnownHostileAirUnits > 0 && addsAirDefense)
			score += 500.0 + Math.Min(100, threats.KnownHostileAirUnits) * 5.0;
		if (threats.KnownHostileOtherUnits > 0 && addsRadar)
			score += 80.0;
		if (addsAirDefense && friendlyAirDefenseCount < Math.Max(2, defendedStrategicAssetCount))
			score += isProcurementEnabled ? 200.0 : 100.0;
		if (addsRadar && friendlyRadarCount == 0)
			score += 80.0;
		if (addsStrikeAircraft && hasAvailableAirport && friendlyStrikeAircraftCount < 2)
			score += 90.0;
		if (addsStrikeAircraft && hasRemainingOffensiveObjective)
			score += 35.0;
		if (addsStrikeAircraft && hasAvailableAirport && hasRemainingOffensiveObjective
			&& friendlyStrikeAircraftCount == 0)
		{
			// Do not spend the entire bounded research allocation on defensive depth
			// while the faction has no aircraft that can observe and prosecute any
			// remaining ground objective. The ordinary strike bonuses are deliberately
			// smaller so they do not displace urgent threat-response research later.
			score += 160.0;
		}
		if (addsLogistics && friendlyUnits.Count(unit => unit.IsGroundUnit) >= 3
			&& friendlyUnits.All(unit => unit.Definition.AirDefenseRole != AirDefenseComponentRole.Logistics))
			score += 25.0;
		return score;
	}

	private bool UpdateBudgetTechnologyAiAircraftProcurement(Faction faction,
		BudgetTechnologyTreeRules rules, BudgetTechnologyFactionRuntimeState state)
	{
		if (_budgetMatchState is null
			|| !IsBudgetTechnologyAiFaction(faction)
			|| !TryGetBudgetTechnologyAiProcurementAllowance(faction, rules, out long availableBudgetUsd)
			|| availableBudgetUsd <= 0)
			return false;

		int remainingOffensiveObjectives = GetBudgetScenarioObjectiveProgressSnapshot()
			.Count(objective => objective.VictoryFaction == faction
				&& objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset && !objective.IsComplete);
		if (remainingOffensiveObjectives == 0)
			return false;

		// Matching one aircraft to each target leaves no reserve in a multi-objective
		// campaign: the AI must rotate aircraft through refuel/rearm/repair without
		// stalling its remaining objectives. Keep one additional strike-capable airframe
		// for those campaigns; a single-objective mission retains its one-aircraft target.
		// Real procurement allowance, airport capacity, catalog quotes, and the Core
		// ledger transaction remain the constraints.
		int desiredStrikeAircraft = remainingOffensiveObjectives > 1
			? checked(remainingOffensiveObjectives + 1)
			: remainingOffensiveObjectives;
		HashSet<int> strikeCapacityAircraftIds = Units
			.Where(unit => unit.Faction == faction
				&& IsBudgetTechnologyAiStrikeAircraft(unit)
				&& unit.Loadout.Any(mounted => mounted.RemainingCount > 0
					&& IsBudgetTechnologyAiStrikeWeapon(mounted.Definition.Role)))
			.Select(unit => unit.Id)
			.ToHashSet();
		foreach (Projectile projectile in Projectiles)
		{
			if (projectile.IsAlive && projectile.Faction == faction && projectile.SourceUnitId > 0
				&& IsBudgetTechnologyAiStrikeWeapon(projectile.Weapon.Role))
				strikeCapacityAircraftIds.Add(projectile.SourceUnitId);
		}
		int existingStrikeAircraft = strikeCapacityAircraftIds.Count;
		BudgetAircraftOrderSnapshot[] pendingStrikeOrders = GetBudgetAircraftOrderSnapshots()
			.Where(order => order.Faction == faction && order.Status == BudgetAircraftOrderStatus.Pending
				&& IsBudgetTechnologyAiStrikeLoadout(order.InitialLoadout))
			.ToArray();
		if (existingStrikeAircraft + pendingStrikeOrders.Length >= desiredStrikeAircraft)
			return false;

		BudgetAircraftProductionAirportSnapshot[] airports = GetBudgetAircraftProductionAirportSnapshots(faction)
			.Where(airport => airport.IsAvailable && airport.OccupiedParkingSlots < airport.ParkingCapacity)
			.OrderBy(airport => airport.OccupiedParkingSlots)
			.ThenBy(airport => airport.AirportUnitId)
			.ToArray();
		if (airports.Length == 0)
			return false;

		List<BudgetPurchaseQuote> quotes = new();
		foreach (string definitionId in GetBudgetTechnologyUnlockedAircraftDefinitionIds(faction))
		{
			if (!Catalog.TryGetUnit(definitionId, out UnitDefinition definition)
				|| !HasBudgetTechnologyAiGroundTargetSensor(definition)
				|| !HasBudgetTechnologyAiStrikeCapability(definition)
				|| !TryBuildBudgetTechnologyAiStrikeLoadout(faction, rules, state, definition,
					out LoadoutEntry[] loadout, out long estimatedCostUsd)
				|| estimatedCostUsd > availableBudgetUsd)
				continue;

			foreach (BudgetAircraftProductionAirportSnapshot airport in airports)
			{
				if (!TryGetBudgetTechnologyAiAircraftOrderQuote(definition.Id, faction,
					airport.AirportUnitId, loadout, out BudgetPurchaseQuote? quote, out _)
					|| quote is null || quote.TotalUsd > availableBudgetUsd)
					continue;
				quotes.Add(quote);
				break;
			}
		}

		if (quotes.Count == 0)
			return false;

		string requestPrefix = "ai-air-" + _budgetMatchState.MatchInstanceId + "-"
			+ ((int)faction).ToString(CultureInfo.InvariantCulture) + "-";
		int requestSequence = _budgetMatchState.Ledger.Count(entry => entry.Faction == faction
			&& entry.Kind == BudgetLedgerEntryKind.AircraftOrder
			&& entry.RequestId.StartsWith(requestPrefix, StringComparison.Ordinal)) + 1;
		string requestId = requestPrefix + requestSequence.ToString(CultureInfo.InvariantCulture);
		foreach (BudgetPurchaseQuote quote in quotes
			.OrderBy(candidate => candidate.TotalUsd)
			.ThenBy(candidate => candidate.DefinitionId, StringComparer.OrdinalIgnoreCase)
			.ThenBy(candidate => candidate.AirportUnitId))
		{
			if (!TryCommitBudgetTechnologyAiAircraftOrder(requestId, quote,
				out bool alreadyCommitted, out string reason))
				continue;

			Log($"AI机场采购：按本方已解锁打击机型、公开任务目标和机场容量，提交 {Catalog.GetUnit(quote.DefinitionId).Name} 生产订单；"
				+ $"花费 {FormatBudgetUsd(quote.TotalUsd)}，预计 {rules.AircraftProductionSeconds:0.##} 秒后完成。"
				+ (alreadyCommitted ? "（既有请求已受理）" : string.Empty));
			return true;
		}
		return false;
	}

	private bool TryBuildBudgetTechnologyAiStrikeLoadout(Faction faction,
		BudgetTechnologyTreeRules rules, BudgetTechnologyFactionRuntimeState state,
		UnitDefinition definition, out LoadoutEntry[] selectedLoadout, out long selectedCostUsd)
	{
		selectedLoadout = Array.Empty<LoadoutEntry>();
		selectedCostUsd = 0;
		BudgetFactionTechnologySetup factionRules = rules.Factions.Single(item => item.Faction == faction);
		int bestStrikeStores = -1;
		int bestAirToAirStores = -1;
        long bestCostUsd = long.MaxValue;
		foreach (LoadoutPreset preset in Catalog.GetLoadoutPresets(definition))
		{
			LoadoutEntry[] unlockedLoadout = preset.Entries
				.Where(entry => entry.Count > 0
					&& Catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
					&& IsTechnologyWeaponUnlocked(factionRules, state.CompletedNodeIds, rules, weapon.Id))
				.Select(entry => new LoadoutEntry(entry.WeaponId, entry.Count))
				.ToArray();
			int strikeStores = unlockedLoadout
				.Where(entry => Catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
					&& weapon.Role is WeaponRole.AirToGround or WeaponRole.AntiRadiation
						or WeaponRole.AntiShip or WeaponRole.Ballistic)
				.Sum(entry => entry.Count);
			if (strikeStores <= 0)
				continue;

			Unit loadoutProbe = new() { Id = -1, Definition = definition, Faction = faction };
			if (!TrySetLoadout(loadoutProbe, unlockedLoadout, out _)
				|| !Catalog.UnitCosts.TryBuildUnitLines(definition, unlockedLoadout,
					out _, out long costUsd, out _))
				continue;
			int airToAirStores = unlockedLoadout
				.Where(entry => Catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
					&& weapon.Role == WeaponRole.AirToAir)
				.Sum(entry => entry.Count);
			if (strikeStores > bestStrikeStores
				|| (strikeStores == bestStrikeStores && airToAirStores > bestAirToAirStores)
				|| (strikeStores == bestStrikeStores && airToAirStores == bestAirToAirStores
					&& costUsd < bestCostUsd))
			{
				selectedLoadout = unlockedLoadout;
				selectedCostUsd = costUsd;
				bestStrikeStores = strikeStores;
				bestAirToAirStores = airToAirStores;
				bestCostUsd = costUsd;
			}
		}
		return bestStrikeStores > 0;
	}

	private bool IsBudgetTechnologyAiStrikeLoadout(IReadOnlyList<LoadoutEntry> loadout) =>
		loadout.Any(entry => Catalog.TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon)
			&& IsBudgetTechnologyAiStrikeWeapon(weapon.Role));

	private static bool IsBudgetTechnologyAiStrikeWeapon(WeaponRole role) =>
		role is WeaponRole.AirToGround or WeaponRole.AntiRadiation
			or WeaponRole.AntiShip or WeaponRole.Ballistic;

	private void UpdateBudgetTechnologyAiGroundProcurement(Faction faction,
		BudgetTechnologyTreeRules rules, BudgetTechnologyFactionRuntimeState state)
	{
		if (_budgetMatchState is null
			|| !IsBudgetTechnologyAiFaction(faction)
			|| !TryGetBudgetTechnologyAiProcurementAllowance(faction, rules, out long availableBudgetUsd)
			|| availableBudgetUsd <= 0)
			return;

		Unit[] friendlyFireUnits = Units.Where(unit => unit.IsAlive && unit.Faction == faction
			&& IsBudgetTechnologyAiGroundFireUnit(unit.Definition)).ToArray();
		int targetFireUnitCount = Math.Max(2, CountBudgetTechnologyAiDefendedObjectives(faction));
		if (friendlyFireUnits.Length >= targetFireUnitCount)
			return;

		Unit? protectedAsset = FindBudgetTechnologyAiLeastCoveredObjective(faction, friendlyFireUnits);
		if (protectedAsset is null)
			return;

		List<BudgetPurchaseQuote> quotes = new();
		string[] candidateDefinitionIds = rules.Nodes
			.Where(node => state.CompletedNodeIds.Contains(node.Id))
			.SelectMany(node => node.UnlockUnitDefinitionIds)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
			.ToArray();
		foreach (string definitionId in candidateDefinitionIds)
		{
			if (!Catalog.TryGetUnit(definitionId, out UnitDefinition definition)
				|| !IsBudgetTechnologyAiGroundFireUnit(definition)
				|| !Catalog.UnitCosts.TryBuildUnitLines(definition, definition.DefaultLoadout,
					out _, out long estimatedCostUsd, out _)
				|| estimatedCostUsd > availableBudgetUsd)
				continue;

			foreach ((double offsetXKm, double offsetYKm) in BudgetTechnologyAiGroundDeploymentOffsetsKm)
			{
				double xKm = protectedAsset.X + offsetXKm;
				double yKm = protectedAsset.Y + offsetYKm;
				if (Units.Any(unit => unit.IsAlive
					&& SquareDistanceKm(unit.X, unit.Y, xKm, yKm) < 16.0))
					continue;

				if (!TryGetBudgetPurchaseQuoteCore(definition.Id, faction, xKm, yKm,
					null, allowScenarioReinforcement: false, out BudgetPurchaseQuote? quote, out _,
					allowTechnologyAiPurchase: true) || quote is null)
					continue;
				if (quote.TotalUsd <= availableBudgetUsd)
					quotes.Add(quote);
				break;
			}
		}

		if (quotes.Count == 0)
			return;

		string requestPrefix = "ai-ground-" + _budgetMatchState.MatchInstanceId + "-"
			+ ((int)faction).ToString(CultureInfo.InvariantCulture) + "-";
		int requestSequence = _budgetMatchState.Ledger.Count(entry => entry.Faction == faction
			&& entry.Kind == BudgetLedgerEntryKind.Purchase
			&& entry.RequestId.StartsWith(requestPrefix, StringComparison.Ordinal)) + 1;
		string requestId = requestPrefix + requestSequence.ToString(CultureInfo.InvariantCulture);
		foreach (BudgetPurchaseQuote quote in quotes
			.OrderBy(candidate => candidate.TotalUsd)
			.ThenBy(candidate => candidate.DefinitionId, StringComparer.OrdinalIgnoreCase))
		{
			if (!TryCommitBudgetPurchaseCore(requestId, quote, reinforcementAirport: null,
				commandRoot: null, out Unit? purchasedUnit, out _, out string reason,
				allowTechnologyAiPurchase: true) || purchasedUnit is null)
				continue;

			Log($"AI 预算部署：依据本方守备目标和已完成研发，在 {protectedAsset.Definition.Name} 附近付费采购 {purchasedUnit.Definition.Name}；花费 {FormatBudgetUsd(quote.TotalUsd)}。" );
			return;
		}
	}

	private bool TryGetBudgetTechnologyAiProcurementAllowance(Faction faction,
		BudgetTechnologyTreeRules rules, out long availableBudgetUsd)
	{
		availableBudgetUsd = 0;
		if (_budgetMatchState is null || !TryGetBudgetBalance(faction, out long balanceUsd, out _))
			return false;

		long initialBudgetUsd = faction == Faction.Defender
			? _budgetMatchState.Rules.DefenderInitialBudgetUsd
			: _budgetMatchState.Rules.AttackerInitialBudgetUsd;
		try
		{
			decimal earnedBudgetUsd = _budgetMatchState.Ledger
			.Where(entry => entry.Faction == faction && entry.AmountUsd > 0
					&& (entry.Kind is BudgetLedgerEntryKind.Income
						or BudgetLedgerEntryKind.UnitKillReward
						or BudgetLedgerEntryKind.StrategicTargetReward))
				.Sum(entry => (decimal)entry.AmountUsd);
			decimal fundingBaseUsd = initialBudgetUsd + earnedBudgetUsd;
			long researchBudgetCapUsd = decimal.ToInt64(decimal.Floor(
				fundingBaseUsd * (decimal)rules.AiResearchBudgetFraction));
			long procurementBudgetCapUsd = decimal.ToInt64(decimal.Floor(
				fundingBaseUsd * (decimal)rules.AiProcurementBudgetFraction));
			long researchSpentUsd = 0;
			long procurementSpentUsd = 0;
			foreach (BudgetLedgerEntry entry in _budgetMatchState.Ledger.Where(entry => entry.Faction == faction))
			{
				if (entry.Kind == BudgetLedgerEntryKind.Research)
					researchSpentUsd = checked(researchSpentUsd + entry.AmountUsd);
				else if (entry.Kind is BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.AircraftOrder)
					procurementSpentUsd = checked(procurementSpentUsd + entry.AmountUsd);
				else if (entry.Kind is BudgetLedgerEntryKind.Refund or BudgetLedgerEntryKind.AircraftOrderRefund)
					procurementSpentUsd = checked(procurementSpentUsd - entry.AmountUsd);
			}

			long remainingResearchAllocationUsd = Math.Max(0L, researchBudgetCapUsd - researchSpentUsd);
			long researchReserveUsd = Math.Min(Math.Max(0L, balanceUsd), remainingResearchAllocationUsd);
			long cashAfterResearchReserveUsd = Math.Max(0L, balanceUsd - researchReserveUsd);
			long remainingProcurementAllocationUsd = Math.Max(0L, procurementBudgetCapUsd - Math.Max(0L, procurementSpentUsd));
			availableBudgetUsd = Math.Min(cashAfterResearchReserveUsd, remainingProcurementAllocationUsd);
			return true;
		}
		catch (OverflowException)
		{
			return false;
		}
	}

	private Unit? FindBudgetTechnologyAiLeastCoveredObjective(Faction faction,
		IReadOnlyList<Unit> friendlyFireUnits)
	{
		if (_budgetMatchState is null)
			return null;

		const double coverageRadiusKm = 25.0;
		return _budgetMatchState.Rules.MissionObjectiveSets
			.Where(set => set.VictoryFaction == GetOpponentFaction(faction))
			.SelectMany(set => set.Conditions)
			.Where(objective => objective.Kind == BudgetScenarioObjectiveKind.DestroyAsset
				&& objective.RequiredForVictory
				&& _budgetMatchState.ScenarioGrantsByRequestId.TryGetValue(objective.AssetRequestId,
					out BudgetLedgerEntry? grant)
				&& grant is not null
				&& grant.Faction == faction)
			.Select(objective =>
			{
				BudgetLedgerEntry grant = _budgetMatchState.ScenarioGrantsByRequestId[objective.AssetRequestId];
				Unit? asset = grant.Units.Select(snapshot => GetUnit(snapshot.UnitId))
					.FirstOrDefault(unit => unit is not null && unit.IsAlive && unit.Faction == faction);
				int coverage = asset is null ? int.MaxValue : friendlyFireUnits.Count(unit =>
					SquareDistanceKm(unit.X, unit.Y, asset.X, asset.Y) <= coverageRadiusKm * coverageRadiusKm);
				return (Objective: objective, Asset: asset, Coverage: coverage,
					Importance: objective.StrategicValueUsd * objective.VictoryWeight);
			})
			.Where(candidate => candidate.Asset is not null)
			.OrderBy(candidate => candidate.Coverage)
			.ThenByDescending(candidate => candidate.Importance)
			.ThenBy(candidate => candidate.Objective.Id, StringComparer.OrdinalIgnoreCase)
			.Select(candidate => candidate.Asset)
			.FirstOrDefault();
	}

	private static bool IsBudgetTechnologyAiGroundFireUnit(UnitDefinition definition) =>
		definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter)
		&& (definition.AirDefenseRole is AirDefenseComponentRole.IntegratedFireUnit
			or AirDefenseComponentRole.AutonomousFireUnit);

	private static double SquareDistanceKm(double firstXKm, double firstYKm, double secondXKm, double secondYKm)
	{
		double dxKm = firstXKm - secondXKm;
		double dyKm = firstYKm - secondYKm;
		return dxKm * dxKm + dyKm * dyKm;
	}

	private static bool IsBudgetTechnologyAiStrikeAircraft(Unit unit) =>
		unit.IsAlive && unit.IsAirUnit && HasBudgetTechnologyAiGroundTargetSensor(unit.Definition)
		&& unit.Loadout.Any(mounted =>
			mounted.Definition.Role is (WeaponRole.AirToGround or WeaponRole.AntiRadiation
				or WeaponRole.AntiShip or WeaponRole.Ballistic));

	private bool HasBudgetTechnologyAiStrikeCapability(UnitDefinition definition) =>
		definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter
		&& HasBudgetTechnologyAiGroundTargetSensor(definition)
		&& definition.CompatibleWeaponIds.Any(id => Catalog.TryGetWeapon(id, out WeaponDefinition weapon)
			&& weapon.Role is (WeaponRole.AirToGround or WeaponRole.AntiRadiation
				or WeaponRole.AntiShip or WeaponRole.Ballistic));

	private static bool HasBudgetTechnologyAiGroundTargetSensor(UnitDefinition definition) =>
		definition.DetectionKm > 0.0
		&& (definition.SensorModality == SensorModality.PassiveElectroOptical
			|| (definition.SensorModality == SensorModality.ActiveRadar
				&& definition.EffectiveRadarFunctions.HasFlag(RadarFunction.GroundSearch)));

	private static Faction GetOpponentFaction(Faction faction) => faction == Faction.Defender
		? Faction.Attacker : Faction.Defender;

	private bool IsBudgetTechnologyAiFaction(Faction faction) =>
		HasTechnologyTreeMatch && _budgetMatchState is not null && BattleStarted
		&& !IsPaused && string.IsNullOrEmpty(Outcome)
		&& Enum.IsDefined(typeof(Faction), faction)
		&& faction == GetOpponentFaction(_budgetMatchState.Rules.PlayerFaction)
		&& _budgetMatchState.Rules.TechnologyTree!.OpponentAiPolicy == BudgetTechnologyAiPolicy.Standard;

	private readonly record struct BudgetTechnologyAiThreatAssessment(int KnownHostileAirUnits,
		int KnownHostileBallisticTracks, int KnownHostileOtherUnits);

	private bool IsTechnologyLoadoutUnlocked(Faction faction, string unitDefinitionId,
		IReadOnlyList<LoadoutEntry> loadout, out string reason)
	{
		if (!HasTechnologyTreeMatch || _budgetMatchState is null)
		{
			reason = string.Empty;
			return true;
		}
		if (!_budgetMatchState.TechnologyFactions.TryGetValue(faction,
			out BudgetTechnologyFactionRuntimeState? state))
		{
			reason = "科技树没有为该阵营建立独立研发状态。";
			return false;
		}
		BudgetFactionTechnologySetup factionRules = _budgetMatchState.Rules.TechnologyTree!.Factions.Single(item => item.Faction == faction);
		if (!IsTechnologyUnitUnlocked(factionRules, state.CompletedNodeIds,
			_budgetMatchState.Rules.TechnologyTree, unitDefinitionId))
		{
			reason = "该平台尚未由本阵营的初始科技或已完成研发解锁。";
			return false;
		}
		foreach (LoadoutEntry entry in loadout)
		{
			if (!IsTechnologyWeaponUnlocked(factionRules, state.CompletedNodeIds,
				_budgetMatchState.Rules.TechnologyTree, entry.WeaponId))
			{
				reason = $"武器 {entry.WeaponId} 尚未由本阵营的初始科技或已完成研发解锁。";
				return false;
			}
		}
		reason = string.Empty;
		return true;
	}

	private bool TryRestoreBudgetTechnologyState(SavedGameState save, SavedBudgetMatchState saved,
		BudgetRuntimeState candidate, out string reason)
	{
		BudgetTechnologyTreeRules? rules = candidate.Rules.TechnologyTree;
		BudgetLedgerEntry[] researchTransactions = candidate.Ledger
			.Where(entry => entry.Kind == BudgetLedgerEntryKind.Research).ToArray();
		BudgetLedgerEntry[] researchCancellationTransactions = candidate.Ledger
			.Where(entry => entry.Kind == BudgetLedgerEntryKind.ResearchCancellation).ToArray();
		if (rules is null)
		{
			if ((saved.TechnologyFactions?.Count ?? 0) != 0 || researchTransactions.Length != 0
				|| researchCancellationTransactions.Length != 0)
			{
				reason = "未启用科技树的预算存档不能包含阵营研发状态或研发扣款。";
				return false;
			}
			reason = string.Empty;
			return true;
		}
		if (save.Version < SavedGameState.TechnologyTreeResearchVersion
			|| saved.TechnologyFactions is null || saved.TechnologyFactions.Count != Enum.GetValues(typeof(Faction)).Length
			|| !save.BattleStarted)
		{
			reason = "科技树战局存档版本、阵营研究状态或开战阶段不匹配。";
			return false;
		}
		candidate.TechnologyFactions.Clear();
		HashSet<Faction> seenFactions = new();
		foreach (SavedBudgetTechnologyFactionState savedFaction in saved.TechnologyFactions)
		{
			if (savedFaction is null || !Enum.IsDefined(typeof(Faction), savedFaction.Faction)
				|| !seenFactions.Add(savedFaction.Faction) || savedFaction.CompletedNodeIds is null
				|| savedFaction.CompletedNodeIds.Any(string.IsNullOrWhiteSpace)
				|| savedFaction.CompletedNodeIds.Distinct(StringComparer.OrdinalIgnoreCase).Count()
					!= savedFaction.CompletedNodeIds.Count
				|| !double.IsFinite(savedFaction.ProgressSeconds) || savedFaction.ProgressSeconds < 0.0)
			{
				reason = "存档中的科技阵营状态包含重复阵营、重复节点或无效研发进度。";
				return false;
			}
			BudgetFactionTechnologySetup setup = rules.Factions.Single(item => item.Faction == savedFaction.Faction);
			BudgetTechnologyFactionRuntimeState restored = new();
			restored.CompletedNodeIds.UnionWith(savedFaction.CompletedNodeIds);
			if (!setup.InitiallyCompletedNodeIds.All(restored.CompletedNodeIds.Contains)
				|| restored.CompletedNodeIds.Any(id => FindTechnologyNode(rules, id) is null
					|| !FindTechnologyNode(rules, id)!.PrerequisiteNodeIds.All(restored.CompletedNodeIds.Contains)))
			{
				reason = "存档科技完成集合包含悬空节点，或没有保留初始科技及完整前置链。";
				return false;
			}
			if (savedFaction.ActiveNodeId is null)
			{
				if (savedFaction.ActiveRequestId is not null || savedFaction.ProgressSeconds > 1e-9)
				{
					reason = "无活动研发的阵营不能保存请求编号或非零研发进度。";
					return false;
				}
			}
			else
			{
				BudgetTechnologyNode? activeNode = FindTechnologyNode(rules, savedFaction.ActiveNodeId);
				if (activeNode is null || restored.CompletedNodeIds.Contains(activeNode.Id)
					|| !IsValidRequestId(savedFaction.ActiveRequestId ?? string.Empty)
					|| savedFaction.ProgressSeconds >= activeNode.ResearchDurationSeconds
					|| !activeNode.PrerequisiteNodeIds.All(restored.CompletedNodeIds.Contains))
				{
					reason = "存档中的活动研发节点、槽位、前置或进度范围无效。";
					return false;
				}
				restored.ActiveNodeId = activeNode.Id;
				restored.ActiveRequestId = savedFaction.ActiveRequestId;
				restored.ProgressSeconds = savedFaction.ProgressSeconds;
			}
			candidate.TechnologyFactions.Add(savedFaction.Faction, restored);
		}
		if (candidate.TechnologyFactions.Count != Enum.GetValues(typeof(Faction)).Length)
		{
			reason = "存档没有为每个阵营分别保存科技状态。";
			return false;
		}

		Dictionary<string, BudgetLedgerEntry> researchByRequestId = new(StringComparer.Ordinal);
		Dictionary<string, BudgetLedgerEntry> cancellationsByResearchRequestId = new(StringComparer.Ordinal);
		Dictionary<string, List<BudgetLedgerEntry>> attemptsByFactionNode = new(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, int> ledgerPosition = candidate.Ledger
			.Select((entry, index) => (entry.RequestId, index))
			.ToDictionary(pair => pair.RequestId, pair => pair.index, StringComparer.Ordinal);
		foreach (BudgetLedgerEntry transaction in researchTransactions)
		{
			BudgetTechnologyNode? node = FindTechnologyNode(rules, transaction.RelatedRequestId);
			if (node is null || transaction.AmountUsd != node.ResearchCostUsd || transaction.AssetValueUsd != 0
				|| transaction.Lines.Count != 0 || transaction.Units.Count != 0
				|| !string.Equals(transaction.RequestFingerprint,
					CreateTechnologyResearchFingerprint(candidate.Rules, transaction.Faction, node), StringComparison.Ordinal)
				|| !candidate.TechnologyFactions.ContainsKey(transaction.Faction)
				|| !researchByRequestId.TryAdd(transaction.RequestId, transaction))
			{
				reason = "存档研发交易的节点、金额、阵营、指纹或唯一请求身份无效。";
				return false;
			}
			string nodeKey = TechnologyFactionNodeKey(transaction.Faction, node.Id);
			if (!attemptsByFactionNode.TryGetValue(nodeKey, out List<BudgetLedgerEntry>? attempts))
				attemptsByFactionNode.Add(nodeKey, attempts = new List<BudgetLedgerEntry>());
			attempts.Add(transaction);
		}
		foreach (BudgetLedgerEntry cancellation in researchCancellationTransactions)
		{
			if (save.Version < SavedGameState.TechnologyResearchCancellationVersion
				|| !researchByRequestId.TryGetValue(cancellation.RelatedRequestId, out BudgetLedgerEntry? research)
				|| research.Faction != cancellation.Faction
				|| ledgerPosition[cancellation.RequestId] <= ledgerPosition[research.RequestId]
				|| cancellation.SimulationSeconds + 1e-6 < research.SimulationSeconds
				|| FindTechnologyNode(rules, research.RelatedRequestId) is not BudgetTechnologyNode node
				|| !string.Equals(cancellation.RequestFingerprint,
					CreateTechnologyResearchCancellationFingerprint(candidate.Rules, cancellation.Faction,
						research.RequestId, node.Id), StringComparison.Ordinal)
				|| !cancellationsByResearchRequestId.TryAdd(research.RequestId, cancellation))
			{
				reason = "存档研发取消与原研发交易、阵营、节点、时间顺序或幂等指纹不匹配。";
				return false;
			}
		}

		Dictionary<string, BudgetLedgerEntry> successfulResearchByFactionNode = new(StringComparer.OrdinalIgnoreCase);
		foreach ((string nodeKey, List<BudgetLedgerEntry> attempts) in attemptsByFactionNode)
		{
			for (int index = 1; index < attempts.Count; index++)
			{
				BudgetLedgerEntry priorAttempt = attempts[index - 1];
				if (!cancellationsByResearchRequestId.TryGetValue(priorAttempt.RequestId,
					out BudgetLedgerEntry? cancellation)
					|| ledgerPosition[cancellation.RequestId] >= ledgerPosition[attempts[index].RequestId]
					|| cancellation.SimulationSeconds > attempts[index].SimulationSeconds + 1e-6)
				{
					reason = "重新研发只能发生在上一尝试已取消且重新支付之后。";
					return false;
				}
			}
			BudgetLedgerEntry latestAttempt = attempts[^1];
			if (!cancellationsByResearchRequestId.ContainsKey(latestAttempt.RequestId))
				successfulResearchByFactionNode.Add(nodeKey, latestAttempt);
		}

		foreach ((Faction faction, BudgetTechnologyFactionRuntimeState factionState) in candidate.TechnologyFactions)
		{
			BudgetFactionTechnologySetup setup = rules.Factions.Single(item => item.Faction == faction);
			foreach (string nodeId in factionState.CompletedNodeIds.Except(setup.InitiallyCompletedNodeIds,
				StringComparer.OrdinalIgnoreCase))
			{
				if (!successfulResearchByFactionNode.TryGetValue(TechnologyFactionNodeKey(faction, nodeId),
					out BudgetLedgerEntry? transaction)
					|| transaction.SimulationSeconds + FindTechnologyNode(rules, nodeId)!.ResearchDurationSeconds
						> save.ElapsedSimulationSeconds + 1e-6)
				{
					reason = "已完成科技没有与仿真时间相符的唯一研发扣款记录。";
					return false;
				}
				if (!HaveTechnologyPrerequisitesCompletedBy(rules, nodeId, faction, transaction.SimulationSeconds,
					successfulResearchByFactionNode, setup))
				{
					reason = "研发交易发生时，其前置科技尚未完成。";
					return false;
				}
			}
			if (factionState.ActiveNodeId is not null)
			{
				BudgetTechnologyNode activeNode = FindTechnologyNode(rules, factionState.ActiveNodeId)!;
				if (!successfulResearchByFactionNode.TryGetValue(TechnologyFactionNodeKey(faction, activeNode.Id),
					out BudgetLedgerEntry? transaction)
					|| !string.Equals(transaction.RequestId, factionState.ActiveRequestId, StringComparison.Ordinal)
					|| factionState.ProgressSeconds > save.ElapsedSimulationSeconds - transaction.SimulationSeconds + 1e-6
					|| !HaveTechnologyPrerequisitesCompletedBy(rules, activeNode.Id, faction, transaction.SimulationSeconds,
						successfulResearchByFactionNode, setup))
				{
					reason = "活动研发与扣款身份、已过仿真时间或前置完成时间不一致。";
					return false;
				}
			}
		}
		foreach (BudgetLedgerEntry transaction in researchTransactions)
		{
			if (cancellationsByResearchRequestId.ContainsKey(transaction.RequestId))
				continue;
			if (!candidate.TechnologyFactions.TryGetValue(transaction.Faction,
				out BudgetTechnologyFactionRuntimeState? factionState)
				|| (!factionState.CompletedNodeIds.Contains(transaction.RelatedRequestId)
					&& (!string.Equals(factionState.ActiveNodeId, transaction.RelatedRequestId,
						StringComparison.OrdinalIgnoreCase)
						|| !string.Equals(factionState.ActiveRequestId, transaction.RequestId, StringComparison.Ordinal)))
				|| !successfulResearchByFactionNode.TryGetValue(TechnologyFactionNodeKey(transaction.Faction,
					transaction.RelatedRequestId), out BudgetLedgerEntry? selectedAttempt)
				|| !string.Equals(selectedAttempt.RequestId, transaction.RequestId, StringComparison.Ordinal))
			{
				reason = "存档中存在未完成、未活动且未退款的科技研发交易。";
				return false;
			}
		}

		foreach (BudgetLedgerEntry assetTransaction in candidate.Ledger.Where(entry =>
			entry.Kind is BudgetLedgerEntryKind.Purchase or BudgetLedgerEntryKind.ScenarioGrant))
		{
			foreach (BudgetPurchasedUnitSnapshot asset in assetTransaction.Units)
			{
				if (!IsTechnologyUnitUnlockedAt(rules, assetTransaction.Faction, asset.DefinitionId,
					assetTransaction.SimulationSeconds, successfulResearchByFactionNode)
					|| asset.InitialLoadout.Any(loadout => !IsTechnologyWeaponUnlockedAt(rules,
						assetTransaction.Faction, loadout.WeaponId, assetTransaction.SimulationSeconds,
						successfulResearchByFactionNode)))
				{
					reason = "存档的初始资产或付费装备在其授予/购买时尚未解锁。";
					return false;
				}
			}
		}
		foreach (BudgetLedgerEntry aircraftOrder in candidate.Ledger.Where(entry =>
			entry.Kind == BudgetLedgerEntryKind.AircraftOrder))
		{
			if (!IsTechnologyUnitUnlockedAt(rules, aircraftOrder.Faction,
				aircraftOrder.AircraftOrderDefinitionId, aircraftOrder.SimulationSeconds,
				successfulResearchByFactionNode)
				|| aircraftOrder.AircraftOrderLoadout.Any(loadout => !IsTechnologyWeaponUnlockedAt(rules,
					aircraftOrder.Faction, loadout.WeaponId, aircraftOrder.SimulationSeconds,
					successfulResearchByFactionNode)))
			{
				reason = "存档航空生产订单的机型或挂载在下单时尚未由该阵营解锁。";
				return false;
			}
		}
		reason = string.Empty;
		return true;
	}

	private bool TryNormalizeBudgetTechnologyTree(BudgetTechnologyTreeRules? source,
		SimulationContentCatalog catalog, IReadOnlyCollection<string> allowedUnits,
		out BudgetTechnologyTreeRules? normalized, out string reason)
	{
		normalized = null;
		if (source is null)
		{
			reason = string.Empty;
			return true;
		}
		if (source.SchemaVersion is < 1 or > BudgetTechnologyTreeRules.SupportedSchemaVersion
			|| (source.SchemaVersion < BudgetTechnologyTreeRules.SupportedSchemaVersion
				&& source.UnitKillRewardPercent != 30)
			|| !Enum.IsDefined(typeof(BudgetTechnologyAiPolicy), source.OpponentAiPolicy)
			|| !double.IsFinite(source.AiResearchBudgetFraction)
			|| source.AiResearchBudgetFraction is < 0.0 or > 0.75
			|| !double.IsFinite(source.AiProcurementBudgetFraction)
			|| source.AiProcurementBudgetFraction is < 0.0 or > 0.75
			|| source.UnitKillRewardPercent is < 0 or > 100
			|| source.Nodes is null || source.Nodes.Count == 0 || source.Nodes.Count > 512
			|| !double.IsFinite(source.AircraftProductionSeconds)
			|| source.AircraftProductionSeconds < 1.0 || source.AircraftProductionSeconds > 86400.0
			|| source.AirportParkingCapacity < 1 || source.AirportParkingCapacity > 192
			|| source.Factions is null || source.Factions.Count != Enum.GetValues(typeof(Faction)).Length
			|| source.Factions.Any(faction => faction is null))
		{
			reason = "科技树规则版本、节点数量或阵营初始化数量无效。";
			return false;
		}
		if ((decimal)source.AiResearchBudgetFraction + (decimal)source.AiProcurementBudgetFraction > 0.90m)
		{
			reason = "AI研发与采购上限合计不得超过初始及已获资金的90%，至少保留10%可用余额。";
			return false;
		}
		List<BudgetTechnologyNode> nodes = new(source.Nodes.Count);
		HashSet<string> nodeIds = new(StringComparer.OrdinalIgnoreCase);
		HashSet<string> unlockedUnits = new(StringComparer.OrdinalIgnoreCase);
		HashSet<string> unlockedWeapons = new(StringComparer.OrdinalIgnoreCase);
		foreach (BudgetTechnologyNode? node in source.Nodes)
		{
			if (node is null)
			{
				reason = "科技树节点不能包含空条目。";
				return false;
			}
			string id = node.Id?.Trim() ?? string.Empty;
			if (!BudgetMatchScenarioFactory.IsValidScenarioId(id)
				|| !nodeIds.Add(id) || !IsTechnologyLabelValid(node.Name, 128)
				|| !IsTechnologyLabelValid(node.Description, 1000) || !IsTechnologyLabelValid(node.BranchId, 64)
				|| !IsTechnologyLabelValid(node.EraLabel, 64)
				|| node.ResearchCostUsd <= 0 || node.ResearchCostUsd > BudgetMatchScenarioFactory.MaximumScenarioBudgetUsd
				|| !double.IsFinite(node.ResearchDurationSeconds) || node.ResearchDurationSeconds <= 0.0
				|| node.ResearchDurationSeconds > 86400.0
				|| !TryNormalizeTechnologyIds(node.PrerequisiteNodeIds, allowEmpty: true, out List<string> prerequisites)
				|| !TryNormalizeTechnologyIds(node.UnlockUnitDefinitionIds, allowEmpty: true, out List<string> unitIds)
				|| !TryNormalizeTechnologyIds(node.UnlockWeaponDefinitionIds, allowEmpty: true, out List<string> weaponIds)
				|| (unitIds.Count == 0 && weaponIds.Count == 0)
				|| unitIds.Any(id => !allowedUnits.Contains(id, StringComparer.OrdinalIgnoreCase)
					|| !catalog.TryGetUnit(id, out _))
				|| weaponIds.Any(id => !catalog.TryGetWeapon(id, out _))
				|| unitIds.Any(id => !unlockedUnits.Add(id))
				|| weaponIds.Any(id => !unlockedWeapons.Add(id)))
			{
				reason = "科技节点包含重复/无效编号、非有限研发参数或目录外/重复解锁内容。";
				return false;
			}
			nodes.Add(new BudgetTechnologyNode
			{
				Id = id, Name = node.Name.Trim(), Description = node.Description.Trim(),
				BranchId = node.BranchId.Trim(), EraLabel = node.EraLabel.Trim(),
				ResearchCostUsd = node.ResearchCostUsd, ResearchDurationSeconds = node.ResearchDurationSeconds,
				PrerequisiteNodeIds = prerequisites, UnlockUnitDefinitionIds = unitIds,
				UnlockWeaponDefinitionIds = weaponIds
			});
		}
		if (unlockedUnits.Any(id => source.Factions.SelectMany(item => item.InitiallyUnlockedUnitDefinitionIds ?? new())
			.Contains(id, StringComparer.OrdinalIgnoreCase))
			|| unlockedWeapons.Any(id => source.Factions.SelectMany(item => item.InitiallyUnlockedWeaponDefinitionIds ?? new())
				.Contains(id, StringComparer.OrdinalIgnoreCase)))
		{
			reason = "相同装备不能同时由初始池和后续研发重复授权。";
			return false;
		}
		if (nodes.Any(node => node.PrerequisiteNodeIds.Any(id => !nodeIds.Contains(id)
			|| string.Equals(id, node.Id, StringComparison.OrdinalIgnoreCase))))
		{
			reason = "科技树包含自依赖或悬空前置节点。";
			return false;
		}
		Dictionary<string, BudgetTechnologyNode> nodesById = nodes.ToDictionary(node => node.Id,
			StringComparer.OrdinalIgnoreCase);
		HashSet<string> visiting = new(StringComparer.OrdinalIgnoreCase);
		HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);
		bool HasCycle(string id)
		{
			if (visited.Contains(id)) return false;
			if (!visiting.Add(id)) return true;
			foreach (string prerequisiteId in nodesById[id].PrerequisiteNodeIds)
				if (HasCycle(prerequisiteId)) return true;
			visiting.Remove(id);
			visited.Add(id);
			return false;
		}
		if (nodes.Any(node => HasCycle(node.Id)))
		{
			reason = "科技树前置关系存在循环。";
			return false;
		}

		List<BudgetFactionTechnologySetup> factionRules = new(source.Factions.Count);
		HashSet<Faction> factions = new();
		foreach (BudgetFactionTechnologySetup? faction in source.Factions)
		{
			if (faction is null || !Enum.IsDefined(typeof(Faction), faction.Faction) || !factions.Add(faction.Faction)
				|| !TryNormalizeTechnologyIds(faction.InitiallyCompletedNodeIds, allowEmpty: true, out List<string> completed)
				|| !TryNormalizeTechnologyIds(faction.InitiallyUnlockedUnitDefinitionIds, allowEmpty: true, out List<string> initialUnits)
				|| !TryNormalizeTechnologyIds(faction.InitiallyUnlockedWeaponDefinitionIds, allowEmpty: true, out List<string> initialWeapons)
				|| initialUnits.Any(id => !allowedUnits.Contains(id, StringComparer.OrdinalIgnoreCase)
					|| !catalog.TryGetUnit(id, out _))
				|| initialWeapons.Any(id => !catalog.TryGetWeapon(id, out _))
				|| completed.Any(id => !nodesById.ContainsKey(id)
					|| !nodesById[id].PrerequisiteNodeIds.All(completed.Contains)))
			{
				reason = "科技树阵营初始节点、装备解锁集合或阵营身份无效。";
				return false;
			}
			factionRules.Add(new BudgetFactionTechnologySetup
			{
				Faction = faction.Faction, InitiallyCompletedNodeIds = completed,
				InitiallyUnlockedUnitDefinitionIds = initialUnits,
				InitiallyUnlockedWeaponDefinitionIds = initialWeapons
			});
		}
		if (factions.Count != Enum.GetValues(typeof(Faction)).Length)
		{
			reason = "科技树必须为每个阵营分别建立初始科技状态。";
			return false;
		}
		HashSet<string> mappedUnits = new(unlockedUnits, StringComparer.OrdinalIgnoreCase);
		foreach (BudgetFactionTechnologySetup faction in factionRules)
			mappedUnits.UnionWith(faction.InitiallyUnlockedUnitDefinitionIds);
		if (allowedUnits.Any(id => !mappedUnits.Contains(id)))
		{
			reason = "科技树允许目录中的每个单位型号都必须对应初始授权或至少一个研发节点。";
			return false;
		}
		normalized = new BudgetTechnologyTreeRules
		{
			SchemaVersion = source.SchemaVersion,
			OpponentAiPolicy = source.OpponentAiPolicy,
			AiResearchBudgetFraction = source.AiResearchBudgetFraction,
			AiProcurementBudgetFraction = source.AiProcurementBudgetFraction,
			AircraftProductionSeconds = source.AircraftProductionSeconds,
			AirportParkingCapacity = source.AirportParkingCapacity,
			UnitKillRewardPercent = source.UnitKillRewardPercent,
			Nodes = nodes, Factions = factionRules
		};
		reason = string.Empty;
		return true;
	}

	private static bool TryNormalizeTechnologyIds(List<string>? source, bool allowEmpty, out List<string> normalized)
	{
		normalized = new List<string>();
		if (source is null || source.Count > 2048 || (!allowEmpty && source.Count == 0)
			|| source.Any(id => string.IsNullOrWhiteSpace(id) || id.Length > 128))
			return false;
		normalized = source.Select(id => id.Trim()).ToList();
		return normalized.Distinct(StringComparer.OrdinalIgnoreCase).Count() == normalized.Count;
	}

	private static bool IsTechnologyLabelValid(string? value, int maxLength) =>
		!string.IsNullOrWhiteSpace(value) && value.Length <= maxLength && !value.Any(char.IsControl);

	private static BudgetTechnologyTreeRules? CloneTechnologyTreeRules(BudgetTechnologyTreeRules? rules) =>
		rules is null ? null : new BudgetTechnologyTreeRules
		{
			SchemaVersion = rules.SchemaVersion,
			OpponentAiPolicy = rules.OpponentAiPolicy,
			AiResearchBudgetFraction = rules.AiResearchBudgetFraction,
			AiProcurementBudgetFraction = rules.AiProcurementBudgetFraction,
			AircraftProductionSeconds = rules.AircraftProductionSeconds,
			AirportParkingCapacity = rules.AirportParkingCapacity,
			UnitKillRewardPercent = rules.UnitKillRewardPercent,
			Nodes = rules.Nodes.Select(CloneTechnologyNode).ToList(),
			Factions = rules.Factions.Select(faction => new BudgetFactionTechnologySetup
			{
				Faction = faction.Faction,
				InitiallyCompletedNodeIds = faction.InitiallyCompletedNodeIds.ToList(),
				InitiallyUnlockedUnitDefinitionIds = faction.InitiallyUnlockedUnitDefinitionIds.ToList(),
				InitiallyUnlockedWeaponDefinitionIds = faction.InitiallyUnlockedWeaponDefinitionIds.ToList()
			}).ToList()
		};

	private static BudgetTechnologyNode CloneTechnologyNode(BudgetTechnologyNode node) => new()
	{
		Id = node.Id, Name = node.Name, Description = node.Description, BranchId = node.BranchId,
		EraLabel = node.EraLabel, ResearchCostUsd = node.ResearchCostUsd,
		ResearchDurationSeconds = node.ResearchDurationSeconds,
		PrerequisiteNodeIds = node.PrerequisiteNodeIds.ToList(),
		UnlockUnitDefinitionIds = node.UnlockUnitDefinitionIds.ToList(),
		UnlockWeaponDefinitionIds = node.UnlockWeaponDefinitionIds.ToList()
	};

	private static BudgetTechnologyNode? FindTechnologyNode(BudgetTechnologyTreeRules rules, string? id) =>
		string.IsNullOrWhiteSpace(id) ? null : rules.Nodes.FirstOrDefault(node =>
			string.Equals(node.Id, id, StringComparison.OrdinalIgnoreCase));

	private bool TryGetBudgetTechnologyNodeStartBlockReason(Faction faction, BudgetTechnologyNode node,
		BudgetTechnologyFactionRuntimeState state, out string reason)
	{
		if (_budgetMatchState is null)
		{
			reason = "当前预算关卡未启用科技树研发规则。";
			return false;
		}
		if (state.CompletedNodeIds.Contains(node.Id))
		{
			reason = "该科技节点已经完成，不能重复研发。";
			return false;
		}
		if (state.ActiveNodeId is not null)
		{
			reason = "该阵营的研发槽已被占用；首版不接受重复或并行研发。";
			return false;
		}
		if (_budgetMatchState.Ledger.Any(entry => entry.Kind == BudgetLedgerEntryKind.Research
			&& entry.Faction == faction
			&& string.Equals(entry.RelatedRequestId, node.Id, StringComparison.OrdinalIgnoreCase)
			&& !IsBudgetResearchCancelled(entry.RequestId)))
		{
			reason = "该科技节点已有未取消的研发交易，不能重复扣款。";
			return false;
		}
		if (!node.PrerequisiteNodeIds.All(state.CompletedNodeIds.Contains))
		{
			reason = "该科技节点的前置条件尚未全部完成。";
			return false;
		}
		if (!TryGetBudgetBalance(faction, out long balanceUsd, out reason))
			return false;
		if (balanceUsd < node.ResearchCostUsd)
		{
			reason = $"研发资金不足：需要 {FormatBudgetUsd(node.ResearchCostUsd)}，可用 {FormatBudgetUsd(balanceUsd)}。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static bool IsTechnologyUnitUnlocked(BudgetFactionTechnologySetup factionRules,
		ISet<string> completedNodeIds, BudgetTechnologyTreeRules rules, string definitionId) =>
		factionRules.InitiallyUnlockedUnitDefinitionIds.Contains(definitionId, StringComparer.OrdinalIgnoreCase)
		|| rules.Nodes.Any(node => completedNodeIds.Contains(node.Id)
			&& node.UnlockUnitDefinitionIds.Contains(definitionId, StringComparer.OrdinalIgnoreCase));

	private static bool IsTechnologyWeaponUnlocked(BudgetFactionTechnologySetup factionRules,
		ISet<string> completedNodeIds, BudgetTechnologyTreeRules rules, string weaponId) =>
		factionRules.InitiallyUnlockedWeaponDefinitionIds.Contains(weaponId, StringComparer.OrdinalIgnoreCase)
		|| rules.Nodes.Any(node => completedNodeIds.Contains(node.Id)
			&& node.UnlockWeaponDefinitionIds.Contains(weaponId, StringComparer.OrdinalIgnoreCase));

	private static string CreateTechnologyResearchFingerprint(BudgetMatchRules matchRules,
		Faction faction, BudgetTechnologyNode node) =>
		"technology-research|" + matchRules.ScenarioId + "|" + matchRules.ScenarioVersion.ToString(CultureInfo.InvariantCulture)
		+ "|" + ((int)faction).ToString(CultureInfo.InvariantCulture) + "|" + node.Id
		+ "|" + node.ResearchCostUsd.ToString(CultureInfo.InvariantCulture)
		+ "|" + node.ResearchDurationSeconds.ToString("R", CultureInfo.InvariantCulture);

	private static string CreateTechnologyResearchCancellationFingerprint(BudgetMatchRules matchRules,
		Faction faction, string researchRequestId, string nodeId) =>
		"technology-research-cancel|" + matchRules.ScenarioId + "|" + matchRules.ScenarioVersion.ToString(CultureInfo.InvariantCulture)
		+ "|" + ((int)faction).ToString(CultureInfo.InvariantCulture) + "|" + researchRequestId + "|" + nodeId;

	private bool IsBudgetResearchCancelled(string researchRequestId) => _budgetMatchState?.Ledger.Any(entry =>
		entry.Kind == BudgetLedgerEntryKind.ResearchCancellation
		&& string.Equals(entry.RelatedRequestId, researchRequestId, StringComparison.Ordinal)) == true;

	private static string TechnologyFactionNodeKey(Faction faction, string nodeId) =>
		((int)faction).ToString(CultureInfo.InvariantCulture) + "|" + nodeId;

	private static bool HaveTechnologyPrerequisitesCompletedBy(BudgetTechnologyTreeRules rules,
		string nodeId, Faction faction, double startTime,
		IReadOnlyDictionary<string, BudgetLedgerEntry> researchTransactions,
		BudgetFactionTechnologySetup factionSetup)
	{
		BudgetTechnologyNode node = FindTechnologyNode(rules, nodeId)!;
		foreach (string prerequisiteId in node.PrerequisiteNodeIds)
		{
			if (factionSetup.InitiallyCompletedNodeIds.Contains(prerequisiteId, StringComparer.OrdinalIgnoreCase))
				continue;
			if (!researchTransactions.TryGetValue(TechnologyFactionNodeKey(faction, prerequisiteId),
				out BudgetLedgerEntry? transaction)
				|| transaction.SimulationSeconds + FindTechnologyNode(rules, prerequisiteId)!.ResearchDurationSeconds
					> startTime + 1e-6)
				return false;
		}
		return true;
	}

	private static bool IsTechnologyUnitUnlockedAt(BudgetTechnologyTreeRules rules, Faction faction,
		string unitId, double atSeconds, IReadOnlyDictionary<string, BudgetLedgerEntry> researchTransactions)
	{
		BudgetFactionTechnologySetup setup = rules.Factions.Single(item => item.Faction == faction);
		if (setup.InitiallyUnlockedUnitDefinitionIds.Contains(unitId, StringComparer.OrdinalIgnoreCase))
			return true;
		return rules.Nodes.Any(node => node.UnlockUnitDefinitionIds.Contains(unitId, StringComparer.OrdinalIgnoreCase)
			&& (setup.InitiallyCompletedNodeIds.Contains(node.Id, StringComparer.OrdinalIgnoreCase)
				|| researchTransactions.TryGetValue(TechnologyFactionNodeKey(faction, node.Id),
					out BudgetLedgerEntry? transaction)
					&& transaction.SimulationSeconds + node.ResearchDurationSeconds <= atSeconds + 1e-6));
	}

	private static bool IsTechnologyWeaponUnlockedAt(BudgetTechnologyTreeRules rules, Faction faction,
		string weaponId, double atSeconds, IReadOnlyDictionary<string, BudgetLedgerEntry> researchTransactions)
	{
		BudgetFactionTechnologySetup setup = rules.Factions.Single(item => item.Faction == faction);
		if (setup.InitiallyUnlockedWeaponDefinitionIds.Contains(weaponId, StringComparer.OrdinalIgnoreCase))
			return true;
		return rules.Nodes.Any(node => node.UnlockWeaponDefinitionIds.Contains(weaponId, StringComparer.OrdinalIgnoreCase)
			&& (setup.InitiallyCompletedNodeIds.Contains(node.Id, StringComparer.OrdinalIgnoreCase)
				|| researchTransactions.TryGetValue(TechnologyFactionNodeKey(faction, node.Id),
					out BudgetLedgerEntry? transaction)
					&& transaction.SimulationSeconds + node.ResearchDurationSeconds <= atSeconds + 1e-6));
	}
}
