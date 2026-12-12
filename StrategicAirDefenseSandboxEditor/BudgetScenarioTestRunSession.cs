using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

/// <summary>
/// Owns one disposable editor test run. All simulation, combat, objectives, events, and accounting
/// remain in SimulationWorld; this class only controls the isolated world's lifecycle.
/// </summary>
internal sealed class BudgetScenarioTestRunSession
{
	private bool _ended;

	public SimulationWorld World { get; }
	public Faction PlayerFaction { get; }
	public bool IsEnded => _ended;

	private BudgetScenarioTestRunSession(SimulationWorld world)
	{
		World = world;
		PlayerFaction = world.PlayerFaction;
		World.IsPaused = true;
	}

	public static bool TryCreate(BudgetScenarioAuthoringSession authoringSession,
		out BudgetScenarioTestRunSession? testRun, out string reason)
	{
		testRun = null;
		if (authoringSession is null)
		{
			reason = "没有打开可试运行的关卡草稿。";
			return false;
		}
		if (!authoringSession.TryCreateIsolatedTestWorld(out SimulationWorld? world, out reason)
			|| world is null)
			return false;

		testRun = new BudgetScenarioTestRunSession(world);
		reason = string.Empty;
		return true;
	}

	public bool Start(out string reason)
	{
		if (_ended)
		{
			reason = "该试运行已结束；请创建新的隔离运行实例。";
			return false;
		}
		return World.StartFreeBattle(out reason);
	}

	public bool SetPaused(bool paused)
	{
		if (_ended || !World.BattleStarted || !string.IsNullOrEmpty(World.Outcome))
			return false;
		World.IsPaused = paused;
		return true;
	}

	public void AdvanceOneFixedStep()
	{
		if (_ended || !World.BattleStarted || World.IsPaused || !string.IsNullOrEmpty(World.Outcome))
			return;
		World.Update(SimulationWorld.FixedSimulationStepSeconds);
	}

	public void End()
	{
		if (_ended)
			return;
		World.IsPaused = true;
		_ended = true;
	}
}
