using System.Globalization;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed class BudgetScenarioTestRunForm : Form
{
	private readonly BudgetScenarioTestRunSession _testRun;
	private readonly BudgetMatchRules _rules;
	private readonly System.Windows.Forms.Timer _simulationTimer = new() { Interval = 50 };
	private readonly Button _start = new() { Text = "开始模拟", AutoSize = true };
	private readonly Button _pauseResume = new() { Text = "暂停", AutoSize = true, Enabled = false };
	private readonly Button _end = new() { Text = "结束并返回", AutoSize = true };
	private readonly Label _summary = new() { AutoSize = true, Dock = DockStyle.Fill };
	private readonly Label _status = new() { AutoSize = true, Dock = DockStyle.Fill };
	private readonly SnapshotGrid _units = CreateGrid(
		("id", "ID", 8), ("name", "单位", 22), ("faction", "阵营", 12),
		("alive", "状态", 10), ("position", "位置 / 高度", 24), ("heading", "航向", 10));
	private readonly SnapshotGrid _objectives = CreateGrid(
		("faction", "胜利阵营", 16), ("id", "目标 ID", 34), ("kind", "条件", 28), ("status", "Core 状态", 16));
	private readonly SnapshotGrid _events = CreateGrid(
		("id", "增援事件", 22), ("trigger", "触发条件", 26), ("occurrence", "次数", 10),
		("status", "状态", 14), ("result", "Core 结果", 28));
	private readonly SnapshotGrid _ledger = CreateGrid(
		("time", "模拟时间", 12), ("faction", "阵营", 12), ("kind", "交易", 14),
		("request", "请求 ID", 28), ("amount", "金额", 18), ("units", "单位数", 10));
	private int _ticks;
	private bool _closing;

	public BudgetScenarioTestRunForm(BudgetScenarioTestRunSession testRun)
	{
		_testRun = testRun ?? throw new ArgumentNullException(nameof(testRun));
		_rules = _testRun.World.ActiveBudgetRules
			?? throw new ArgumentException("试运行世界缺少 Core 预算规则。", nameof(testRun));
		Text = "关卡隔离试运行 — " + _rules.ScenarioName;
		StartPosition = FormStartPosition.CenterParent;
		MinimumSize = new Size(960, 600);
		Size = new Size(1180, 760);
		Font = new Font("Segoe UI", 9F);
		BuildLayout();
		WireEvents();
		RefreshRuntimeView();
	}

	private void BuildLayout()
	{
		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			Padding = new Padding(12),
			ColumnCount = 1,
			RowCount = 3
		};
		root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		Controls.Add(root);

		var controls = new FlowLayoutPanel
		{
			AutoSize = true,
			Dock = DockStyle.Fill,
			WrapContents = true,
			Margin = new Padding(0, 0, 0, 8)
		};
		controls.Controls.Add(_start);
		controls.Controls.Add(_pauseResume);
		controls.Controls.Add(_end);
		controls.Controls.Add(new Label
		{
			AutoSize = true,
			Padding = new Padding(10, 7, 0, 0),
			Text = "运行使用正式 SimulationWorld 固定步；结束后丢弃本次世界并返回草稿。"
		});
		root.Controls.Add(controls, 0, 0);

		var header = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			AutoSize = true,
			ColumnCount = 1,
			RowCount = 2,
			Margin = new Padding(0, 0, 0, 8)
		};
		header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		header.Controls.Add(_summary, 0, 0);
		header.Controls.Add(_status, 0, 1);
		root.Controls.Add(header, 0, 1);

		var tabs = new TabControl { Dock = DockStyle.Fill };
		tabs.TabPages.Add(CreateTab("单位 / 目标态势", _units));
		tabs.TabPages.Add(CreateTab("任务目标", _objectives));
		tabs.TabPages.Add(CreateTab("增援波次", _events));
		tabs.TabPages.Add(CreateTab("资金账本", _ledger));
		root.Controls.Add(tabs, 0, 2);
	}

	private void WireEvents()
	{
		_start.Click += (_, _) => StartSimulation();
		_pauseResume.Click += (_, _) => TogglePause();
		_end.Click += (_, _) => EndAndReturn();
		_simulationTimer.Tick += (_, _) => AdvanceSimulation();
		FormClosed += (_, _) => FinishRun();
	}

	private static TabPage CreateTab(string title, Control content)
	{
		var page = new TabPage(title);
		page.Controls.Add(content);
		return page;
	}

	private static SnapshotGrid CreateGrid(params (string Name, string Header, float FillWeight)[] columns)
	{
		var grid = new SnapshotGrid
		{
			Dock = DockStyle.Fill,
			VirtualMode = true,
			ReadOnly = true,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToResizeRows = false,
			RowHeadersVisible = false,
			MultiSelect = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
			ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText
		};
		foreach ((string name, string header, float fillWeight) in columns)
			grid.Columns.Add(new DataGridViewTextBoxColumn
			{
				Name = name,
				HeaderText = header,
				FillWeight = fillWeight,
				SortMode = DataGridViewColumnSortMode.NotSortable
			});
		return grid;
	}

	private sealed class SnapshotGrid : DataGridView
	{
		private IReadOnlyList<string[]> _snapshot = Array.Empty<string[]>();

		public SnapshotGrid()
		{
			CellValueNeeded += (_, e) =>
			{
				if ((uint)e.RowIndex < (uint)_snapshot.Count
					&& (uint)e.ColumnIndex < (uint)_snapshot[e.RowIndex].Length)
					e.Value = _snapshot[e.RowIndex][e.ColumnIndex];
			};
		}

		public void SetSnapshot(IReadOnlyList<string[]> snapshot)
		{
			_snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
			if (RowCount != snapshot.Count)
				RowCount = snapshot.Count;
			Invalidate();
		}

		public string? GetSnapshotCell(int rowIndex, int columnIndex) =>
			(uint)rowIndex < (uint)_snapshot.Count
			&& (uint)columnIndex < (uint)_snapshot[rowIndex].Length
				? _snapshot[rowIndex][columnIndex]
				: null;
	}

	private void StartSimulation()
	{
		if (!_testRun.Start(out string reason))
		{
			_status.Text = "无法开始：" + reason;
			return;
		}
		_simulationTimer.Start();
		RefreshRuntimeView();
	}

	private void TogglePause()
	{
		if (!_testRun.SetPaused(!_testRun.World.IsPaused))
			return;
		RefreshRuntimeView();
	}

	private void AdvanceSimulation()
	{
		_testRun.AdvanceOneFixedStep();
		_ticks++;
		if (_ticks % 5 == 0 || !string.IsNullOrEmpty(_testRun.World.Outcome))
			RefreshRuntimeView();
	}

	private void RefreshRuntimeView()
	{
		SimulationWorld world = _testRun.World;
		string phase = !string.IsNullOrEmpty(world.Outcome)
			? "已结束：" + world.Outcome
			: !world.BattleStarted ? "部署 / 待开战"
			: world.IsPaused ? "已暂停"
			: "模拟进行中";
		_summary.Text = $"{_rules.ScenarioName}　|　测试角色：{FactionLabel(_testRun.PlayerFaction)}　|　固定步：{SimulationWorld.FixedSimulationStepSeconds:0.00}s";
		_status.Text = $"状态：{phase}　|　模拟时间：{world.ElapsedSimulationSeconds.ToString("0.00", CultureInfo.InvariantCulture)} s";
		_start.Enabled = !world.BattleStarted && !_testRun.IsEnded;
		_pauseResume.Enabled = world.BattleStarted && string.IsNullOrEmpty(world.Outcome) && !_testRun.IsEnded;
		_pauseResume.Text = world.IsPaused ? "继续" : "暂停";

		RefreshUnits(world);
		RefreshObjectives(world);
		RefreshEvents(world);
		RefreshLedger(world);
		if (!string.IsNullOrEmpty(world.Outcome))
			_simulationTimer.Stop();
	}

	internal void RefreshRuntimeViewForSelfTest() => RefreshRuntimeView();

	internal (int Units, int Objectives, int Events, int Ledger) GetSnapshotRowCountsForSelfTest() =>
		(_units.RowCount, _objectives.RowCount, _events.RowCount, _ledger.RowCount);

	internal bool UsesVirtualGridsForSelfTest =>
		_units.VirtualMode && _objectives.VirtualMode && _events.VirtualMode && _ledger.VirtualMode;

	internal string? GetUnitSnapshotCellForSelfTest(int rowIndex, int columnIndex) =>
		_units.GetSnapshotCell(rowIndex, columnIndex);

	private void RefreshUnits(SimulationWorld world)
	{
		_units.SetSnapshot(world.Units.OrderBy(candidate => candidate.Id)
			.Select(unit => new[]
			{
					unit.Id.ToString(CultureInfo.InvariantCulture),
					unit.Definition.Name,
					FactionLabel(unit.Faction),
					unit.IsAlive ? "存活" : "已毁伤",
					$"{unit.X.ToString("0.###", CultureInfo.InvariantCulture)}, {unit.Y.ToString("0.###", CultureInfo.InvariantCulture)} km / {unit.AltitudeKm.ToString("0.###", CultureInfo.InvariantCulture)} km",
					unit.HeadingDegrees.ToString("0.#°", CultureInfo.InvariantCulture)
			}).ToArray());
	}

	private void RefreshObjectives(SimulationWorld world)
	{
		_objectives.SetSnapshot(world.GetBudgetScenarioObjectiveProgressSnapshot()
			.Select(objective => new[]
			{
				FactionLabel(objective.VictoryFaction), objective.ObjectiveId,
				ObjectiveLabel(objective.Kind), objective.IsComplete ? "完成" : "未完成"
			}).ToArray());
	}

	private void RefreshEvents(SimulationWorld world)
	{
		IReadOnlyList<BudgetScenarioEventResolution> resolutions = world.GetBudgetScenarioEventResolutionSnapshot();
		if (_rules.ReinforcementEvents.Count == 0)
		{
			_events.SetSnapshot(new[]
			{
				new[] { "（无增援事件）", string.Empty, string.Empty, string.Empty, string.Empty }
			});
		}
		else
		{
			_events.SetSnapshot(_rules.ReinforcementEvents.Select(authoredEvent =>
			{
				BudgetScenarioEventResolution? latest = resolutions.LastOrDefault(item => item.EventId == authoredEvent.Id);
				return new[]
				{
					authoredEvent.Id, DescribeTrigger(authoredEvent),
					latest?.OccurrenceIndex.ToString(CultureInfo.InvariantCulture) ?? "—",
					latest is null ? "等待触发" : EventStatusLabel(latest.Status),
					latest?.Result ?? string.Empty
				};
			}).ToArray());
		}
	}

	private void RefreshLedger(SimulationWorld world)
	{
		_ledger.SetSnapshot(world.GetBudgetLedgerSnapshot().Select(entry => new[]
			{
					entry.SimulationSeconds.ToString("0.00", CultureInfo.InvariantCulture) + " s",
					FactionLabel(entry.Faction), LedgerKindLabel(entry.Kind), entry.RequestId,
					entry.AmountUsd.ToString("$#,##0;-$#,##0", CultureInfo.InvariantCulture),
					entry.Units.Count.ToString(CultureInfo.InvariantCulture)
			}).ToArray());
	}

	private static string DescribeTrigger(BudgetScenarioReinforcementEvent authoredEvent) =>
		authoredEvent.TriggerKind switch
		{
			BudgetScenarioReinforcementTriggerKind.SimulationTime =>
				$"模拟时间 ≥ {authoredEvent.TriggerAtSimulationSeconds.ToString("0.##", CultureInfo.InvariantCulture)} s",
			BudgetScenarioReinforcementTriggerKind.InitialAssetDestroyed =>
				$"初始资产被摧毁：{authoredEvent.TriggerAssetRequestId}",
			BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted =>
				$"任务完成：{authoredEvent.TriggerMissionTaskId}",
			BudgetScenarioReinforcementTriggerKind.EventCompleted =>
				$"事件完成：{authoredEvent.TriggerEventId}",
			_ => authoredEvent.TriggerKind.ToString()
		};

	private static string FactionLabel(Faction faction) =>
		faction == Faction.Defender ? "蓝方 / 防守" : "红方 / 进攻";

	private static string ObjectiveLabel(BudgetScenarioObjectiveKind kind) => kind switch
	{
		BudgetScenarioObjectiveKind.DestroyAsset => "摧毁指定资产",
		BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime => "保护至指定时间",
		BudgetScenarioObjectiveKind.EliminateFaction => "消灭指定阵营",
		BudgetScenarioObjectiveKind.EventTriggered => "事件触发",
		_ => kind.ToString()
	};

	private static string EventStatusLabel(BudgetScenarioEventResolutionStatus status) => status switch
	{
		BudgetScenarioEventResolutionStatus.Completed => "完成",
		BudgetScenarioEventResolutionStatus.Failed => "失败",
		BudgetScenarioEventResolutionStatus.Cancelled => "已取消",
		BudgetScenarioEventResolutionStatus.PrerequisiteFailed => "前置条件失败",
		_ => status.ToString()
	};

	private static string LedgerKindLabel(BudgetLedgerEntryKind kind) => kind switch
	{
		BudgetLedgerEntryKind.Purchase => "采购",
		BudgetLedgerEntryKind.Refund => "退款",
		BudgetLedgerEntryKind.ScenarioGrant => "场景授予",
		BudgetLedgerEntryKind.Income => "资金收入",
		_ => kind.ToString()
	};

	private void EndAndReturn()
	{
		FinishRun();
		Close();
	}

	private void FinishRun()
	{
		if (_closing)
			return;
		_closing = true;
		_simulationTimer.Stop();
		_testRun.End();
		_simulationTimer.Dispose();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
			FinishRun();
		base.Dispose(disposing);
	}
}
