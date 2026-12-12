using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

/// <summary>Pure projection/edit adapter for map-authored task waypoints; the session/Core still owns validation and commit.</summary>
internal static class ScenarioMapTaskEditing
{
	public static bool TryCreateTaskPreview(string? taskId, string? unitAssetRequestId,
		UnitMissionTaskKind kind, double waypointXKm, double waypointYKm,
		double secondaryWaypointXKm, double secondaryWaypointYKm, double patrolRadiusKm,
		IReadOnlyList<UnitMissionWaypoint>? routeWaypoints,
		out BudgetScenarioInitialAiTask? preview, out string reason)
	{
		preview = null;
		if (string.IsNullOrWhiteSpace(unitAssetRequestId))
		{
			reason = "先选择有效 AI 单位。";
			return false;
		}
		if (kind is not (UnitMissionTaskKind.MoveToWaypoint or UnitMissionTaskKind.PatrolBetweenWaypoints
			or UnitMissionTaskKind.PatrolWithinArea or UnitMissionTaskKind.FollowWaypointRoute))
		{
			reason = "当前任务类型不支持地图航点编辑。";
			return false;
		}

		List<UnitMissionWaypoint> route = routeWaypoints?.ToList() ?? new List<UnitMissionWaypoint>();
		if (kind == UnitMissionTaskKind.FollowWaypointRoute
			&& !UnitMissionTaskRoute.HasValidShape(route))
		{
			reason = "有序航路点无效；先修正坐标、点数或相邻间距。";
			return false;
		}
		if (kind != UnitMissionTaskKind.FollowWaypointRoute
			&& (!double.IsFinite(waypointXKm) || !double.IsFinite(waypointYKm)))
		{
			reason = "地图航点坐标无效。";
			return false;
		}
		if (kind == UnitMissionTaskKind.PatrolBetweenWaypoints
			&& (!double.IsFinite(secondaryWaypointXKm) || !double.IsFinite(secondaryWaypointYKm)))
		{
			reason = "第二巡逻航点坐标无效。";
			return false;
		}
		if (kind == UnitMissionTaskKind.PatrolWithinArea && !double.IsFinite(patrolRadiusKm))
		{
			reason = "区域巡逻半径无效。";
			return false;
		}

		preview = new BudgetScenarioInitialAiTask
		{
			Id = taskId?.Trim() ?? string.Empty,
			UnitAssetRequestId = unitAssetRequestId,
			Kind = kind,
			WaypointXKm = kind == UnitMissionTaskKind.FollowWaypointRoute ? route[0].XKm : waypointXKm,
			WaypointYKm = kind == UnitMissionTaskKind.FollowWaypointRoute ? route[0].YKm : waypointYKm,
			SecondaryWaypointXKm = secondaryWaypointXKm,
			SecondaryWaypointYKm = secondaryWaypointYKm,
			PatrolRadiusKm = patrolRadiusKm,
			RouteWaypoints = route
		};
		reason = string.Empty;
		return true;
	}

	public static BudgetScenarioObjectiveAssetOption? FindObjectiveTargetOption(
		IEnumerable<BudgetScenarioObjectiveAssetOption>? options, string? requestId)
	{
		if (options is null || string.IsNullOrWhiteSpace(requestId)) return null;
		return options.FirstOrDefault(option =>
			string.Equals(option.RequestId, requestId, StringComparison.Ordinal));
	}

	public static int GetWaypointCount(BudgetScenarioInitialAiTask? task)
	{
		if (task is null) return 0;
		return task.Kind switch
		{
			UnitMissionTaskKind.MoveToWaypoint or UnitMissionTaskKind.PatrolWithinArea => 1,
			UnitMissionTaskKind.PatrolBetweenWaypoints => 2,
			UnitMissionTaskKind.FollowWaypointRoute => task.RouteWaypoints?.Count ?? 0,
			_ => 0
		};
	}

	public static IReadOnlyList<UnitMissionWaypoint> GetWaypoints(BudgetScenarioInitialAiTask? task)
	{
		if (task is null) return Array.Empty<UnitMissionWaypoint>();
		return task.Kind switch
		{
			UnitMissionTaskKind.MoveToWaypoint or UnitMissionTaskKind.PatrolWithinArea =>
				[new UnitMissionWaypoint(task.WaypointXKm, task.WaypointYKm)],
			UnitMissionTaskKind.PatrolBetweenWaypoints =>
				[new UnitMissionWaypoint(task.WaypointXKm, task.WaypointYKm),
				 new UnitMissionWaypoint(task.SecondaryWaypointXKm, task.SecondaryWaypointYKm)],
			UnitMissionTaskKind.FollowWaypointRoute => task.RouteWaypoints?.ToArray()
				?? Array.Empty<UnitMissionWaypoint>(),
			_ => Array.Empty<UnitMissionWaypoint>()
		};
	}

	public static bool TryMoveWaypoint(BudgetScenarioInitialAiTask? task, int oneBasedIndex,
		double xKm, double yKm, out BudgetScenarioInitialAiTask? updated, out string reason)
	{
		updated = null;
		if (task is null || !double.IsFinite(xKm) || !double.IsFinite(yKm))
		{
			reason = "地图航点或坐标无效。";
			return false;
		}
		int count = GetWaypointCount(task);
		if (oneBasedIndex < 1 || oneBasedIndex > count)
		{
			reason = "所选地图航点序号已不存在；任务草稿未改变。";
			return false;
		}

		updated = Clone(task);
		switch (task.Kind)
		{
			case UnitMissionTaskKind.MoveToWaypoint:
			case UnitMissionTaskKind.PatrolWithinArea:
				updated.WaypointXKm = xKm;
				updated.WaypointYKm = yKm;
				break;
			case UnitMissionTaskKind.PatrolBetweenWaypoints:
				if (oneBasedIndex == 1)
				{
					updated.WaypointXKm = xKm;
					updated.WaypointYKm = yKm;
				}
				else
				{
					updated.SecondaryWaypointXKm = xKm;
					updated.SecondaryWaypointYKm = yKm;
				}
				break;
			case UnitMissionTaskKind.FollowWaypointRoute:
				updated.RouteWaypoints[oneBasedIndex - 1] = new UnitMissionWaypoint(xKm, yKm);
				updated.WaypointXKm = updated.RouteWaypoints[0].XKm;
				updated.WaypointYKm = updated.RouteWaypoints[0].YKm;
				break;
			default:
				updated = null;
				reason = "当前任务类型不支持地图航点编辑。";
				return false;
		}
		reason = string.Empty;
		return true;
	}

	private static BudgetScenarioInitialAiTask Clone(BudgetScenarioInitialAiTask task) => new()
	{
		Id = task.Id,
		UnitAssetRequestId = task.UnitAssetRequestId,
		Kind = task.Kind,
		WaypointXKm = task.WaypointXKm,
		WaypointYKm = task.WaypointYKm,
		SecondaryWaypointXKm = task.SecondaryWaypointXKm,
		SecondaryWaypointYKm = task.SecondaryWaypointYKm,
		PatrolRadiusKm = task.PatrolRadiusKm,
		RouteWaypoints = task.RouteWaypoints?.ToList() ?? new List<UnitMissionWaypoint>()
	};
}
