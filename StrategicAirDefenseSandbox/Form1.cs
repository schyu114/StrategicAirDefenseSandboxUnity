using System.Text.Json;

namespace StrategicAirDefenseSandbox;

public partial class Form1 : Form
{
    private readonly SimulationWorld _world = new();
    private readonly MapCanvas _map;
    private readonly Panel _mapViewport = new();
    private readonly ComboBox _modePicker = new();
    private readonly ComboBox _playerFactionPicker = new();
    private readonly ComboBox _factionPicker = new();
    private readonly ComboBox _categoryPicker = new();
    private readonly ListBox _catalog = new();
    private readonly RichTextBox _details = new();
    private readonly ListBox _events = new();
    private readonly NumericUpDown _timeWarp = new();
    private readonly NumericUpDown _zoomPercent = new();
    private readonly ToolStripButton _startPause = new();
    private readonly ToolStripButton _autoManual = new();
    private readonly ToolStripButton _editParameters = new();
    private readonly ToolStripButton _editLoadout = new();
    private readonly ToolStripButton _deleteSelected = new();
    private readonly ToolStripButton _cloneSelected = new();
    private readonly ToolStripButton _radarControl = new();
    private readonly ToolStripButton _releaseCountermeasures = new();
    private readonly ToolStripStatusLabel _status = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 33 };
    private static readonly JsonSerializerOptions SaveJsonOptions = new() { WriteIndented = true };
    private Unit? _selectedUnit;
    private List<Unit> _selectedUnits = new();
    private readonly Dictionary<int, List<Unit>> _controlGroups = new();
    private bool _isAutoWaveDefenseActive;
    private SavedGameState? _quickSaveState;
    private record DeployRecord(UnitDefinition Definition, Faction Faction, double X, double Y, Unit Unit);
    private readonly Stack<List<DeployRecord>> _deployUndoStack = new();
    private readonly Stack<List<DeployRecord>> _deployRedoStack = new();
    private bool _awaitingTarget;
    private bool _suppressUiEvents;
    private int _ticks;

    public Form1() : this(startSimulationTimer: true)
    {
    }

    public Form1(bool startSimulationTimer)
    {
        Text = "战略防空沙盒";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1180, 720);
        ClientSize = new Size(1510, 900);
        BackColor = SystemColors.Control;
        ForeColor = SystemColors.ControlText;
        Font = new Font("Segoe UI", 9);
        KeyPreview = true;
        KeyDown += HandleMapKeyboard;

        _map = new MapCanvas { World = _world };
        _map.WorldMouseDown += HandleMapClick;
        _map.MultiSelectionChanged += units => HandleMultiSelectionChanged(units.ToList());
        _map.ZoomRequested += ChangeZoom;
        var tip = new ToolTip();
        tip.SetToolTip(_map, "左键空白处：部署目录中选中的单位。左键单位：选中。右键敌方单位：对选中单位下达手动攻击命令。\n黄色虚线 = 最大武器射程；绿色点线 = 探测范围；紫色点划线 = 电子战覆盖。\n点击地图后可使用 WASD 移动视角。");

        BuildUi();
        _world.LogAdded += AddLog;
        _timer.Tick += (_, _) => TickSimulation();
        if (startSimulationTimer)
        {
            _timer.Start();
        }
        RefreshCatalog();
        RefreshEverything();
        Shown += (_, _) => UpdateMapViewport();
        AddLog("欢迎。左侧选择单位，点击地图部署；右键敌方单位可下达手动攻击命令。" );
    }

    private void BuildUi()
    {
        var menu = BuildMenu();
        MainMenuStrip = menu;

        _startPause.Text = "运行";
        _startPause.Click += (_, _) => StartOrPause();
        _deleteSelected.Text = "删除选中";
        _deleteSelected.Click += (_, _) => DeleteSelection();
        _cloneSelected.Text = "复制选中";
        _cloneSelected.Click += (_, _) => CloneSelection();
        _autoManual.Text = "自动/手动";
        _autoManual.Click += (_, _) => ToggleAutoManual();
        _editParameters.Text = "编辑参数";
        _editParameters.Click += (_, _) => EditParameters();
        _editLoadout.Text = "编辑挂载";
        _editLoadout.Click += (_, _) => EditLoadout();
        _radarControl.Text = "雷达控制";
        _radarControl.Click += (_, _) => OpenRadarControl();
        _releaseCountermeasures.Text = "释放干扰弹";
        _releaseCountermeasures.Click += (_, _) => ReleaseCountermeasures();

        var toolbar = new ToolStrip
        {
            Dock = DockStyle.Top,
            GripStyle = ToolStripGripStyle.Visible,
            RenderMode = ToolStripRenderMode.System,
            ImageScalingSize = new Size(20, 20)
        };
        toolbar.Items.AddRange(
        [
            ConfigureToolButton(_startPause),
            new ToolStripSeparator(),
            ToolButton("载入演示", (_, _) => LoadDemonstration()),
            ToolButton("清空", (_, _) => ClearWorld()),
            ToolButton("战场大小", (_, _) => EditBattlefieldSize()),
            new ToolStripSeparator(),
            ConfigureToolButton(_deleteSelected),
            ConfigureToolButton(_cloneSelected),
            ConfigureToolButton(_autoManual),
            ConfigureToolButton(_editParameters),
            ConfigureToolButton(_editLoadout),
            ConfigureToolButton(_radarControl),
            ConfigureToolButton(_releaseCountermeasures),
            ToolButton("指定目标", (_, _) => ToggleTargetAssignment()),
            new ToolStripSeparator(),
            ToolButton("保存", (_, _) => SaveState()),
            ToolButton("加载", (_, _) => LoadState()),
            new ToolStripSeparator(),
            new ToolStripLabel("时间 ×")
        ]);

        _timeWarp.Minimum = 1;
        _timeWarp.Maximum = 120;
        _timeWarp.Value = 40;
        _timeWarp.Increment = 5;
        _timeWarp.Width = 58;
        toolbar.Items.Add(new ToolStripControlHost(_timeWarp));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(new ToolStripLabel("缩放 %"));
        _zoomPercent.Minimum = 100;
        _zoomPercent.Maximum = 400;
        _zoomPercent.Value = 100;
        _zoomPercent.Increment = 25;
        _zoomPercent.Width = 58;
        _zoomPercent.ValueChanged += (_, _) => SetMapZoom();
        toolbar.Items.Add(new ToolStripControlHost(_zoomPercent));

        var outerSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            BorderStyle = BorderStyle.Fixed3D
        };
        var mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            FixedPanel = FixedPanel.Panel2,
            BorderStyle = BorderStyle.Fixed3D
        };
        outerSplit.Panel1.Controls.Add(BuildCatalogPanel());
        outerSplit.Panel2.Controls.Add(mainSplit);
        mainSplit.Panel1.Controls.Add(BuildMapPanel());
        mainSplit.Panel2.Controls.Add(BuildInspectorPanel());
        try { outerSplit.Panel1MinSize = 250; } catch { }
        try { outerSplit.SplitterDistance = 300; } catch { }
        try { mainSplit.Panel2MinSize = 200; } catch { }
        try { mainSplit.SplitterDistance = Math.Max(100, mainSplit.Width - 310); } catch { }

        var statusStrip = new StatusStrip
        {
            RenderMode = ToolStripRenderMode.System
        };
        _status.Text = "准备就绪";
        statusStrip.Items.Add(_status);

        Controls.Add(outerSplit);
        Controls.Add(toolbar);
        Controls.Add(menu);
        Controls.Add(statusStrip);
    }

    private MenuStrip BuildMenu()
    {
        var menu = new MenuStrip { RenderMode = ToolStripRenderMode.System };
        var file = new ToolStripMenuItem("文件");
        file.DropDownItems.Add("保存状态…", null, (_, _) => SaveState());
        file.DropDownItems.Add("加载状态…", null, (_, _) => LoadState());
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("清空战场", null, (_, _) => ClearWorld());
        var help = new ToolStripMenuItem("帮助");
        help.DropDownItems.Add("使用说明", null, (_, _) => ShowHelp());
        menu.Items.Add(file);
        menu.Items.Add(help);
        return menu;
    }

    private static ToolStripButton ConfigureToolButton(ToolStripButton button)
    {
        button.DisplayStyle = ToolStripItemDisplayStyle.Text;
        button.AutoSize = true;
        return button;
    }

    private static ToolStripButton ToolButton(string text, EventHandler handler)
    {
        var button = new ToolStripButton(text) { DisplayStyle = ToolStripItemDisplayStyle.Text };
        button.Click += handler;
        return button;
    }

    private Control BuildCatalogPanel()
    {
        var panel = Panel("部署目录");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(9),
            RowCount = 10,
            BackColor = Color.FromArgb(22, 32, 47)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));

        _modePicker.DropDownStyle = ComboBoxStyle.DropDownList;
        _modePicker.Items.AddRange(["沙盒模式", "自由对抗"]);
        _modePicker.SelectedIndex = 0;
        _modePicker.SelectedIndexChanged += (_, _) => ChangeMode();
        _playerFactionPicker.DropDownStyle = ComboBoxStyle.DropDownList;
        _playerFactionPicker.Items.AddRange(["蓝方：防守方", "红方：进攻方"]);
        _playerFactionPicker.SelectedIndex = 0;
        _playerFactionPicker.SelectedIndexChanged += (_, _) => ChangePlayerFaction();
        _factionPicker.DropDownStyle = ComboBoxStyle.DropDownList;
        _factionPicker.Items.AddRange(["蓝方：防守方", "红方：进攻方"]);
        _factionPicker.SelectedIndex = 0;
        _factionPicker.SelectedIndexChanged += (_, _) => RefreshDetails();
        _categoryPicker.DropDownStyle = ComboBoxStyle.DropDownList;
        _categoryPicker.Items.Add("全部类型");
        foreach (var kind in Enum.GetValues<UnitKind>().Select(DataCatalog.DisplayKind).Distinct())
        {
            _categoryPicker.Items.Add(kind);
        }
        _categoryPicker.SelectedIndex = 0;
        _categoryPicker.SelectedIndexChanged += (_, _) => RefreshCatalog();

        ConfigureCombo(_modePicker);
        ConfigureCombo(_playerFactionPicker);
        ConfigureCombo(_factionPicker);
        ConfigureCombo(_categoryPicker);
        _catalog.Dock = DockStyle.Fill;
        _catalog.BackColor = Color.FromArgb(13, 22, 35);
        _catalog.ForeColor = Color.FromArgb(231, 240, 248);
        _catalog.BorderStyle = BorderStyle.FixedSingle;
        _catalog.IntegralHeight = false;
        _catalog.SelectedIndexChanged += (_, _) => RefreshDetails();

        var instruction = new Label
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(2, 9, 2, 0),
            Text = "部署：选中目录条目后左键地图空白处。\n自由对抗开战前选择“指挥阵营”；开战后地图仅显示己方与已探测目标。\n无种类/数量上限；仅红方大本营被规则禁止。",
            ForeColor = Color.FromArgb(175, 201, 225),
            AutoSize = false
        };

        layout.Controls.Add(SectionLabel("模式"), 0, 0);
        layout.Controls.Add(_modePicker, 0, 1);
        layout.Controls.Add(SectionLabel("指挥阵营（开战前选择）"), 0, 2);
        layout.Controls.Add(_playerFactionPicker, 0, 3);
        layout.Controls.Add(SectionLabel("部署阵营"), 0, 4);
        layout.Controls.Add(_factionPicker, 0, 5);
        layout.Controls.Add(SectionLabel("单位类型"), 0, 6);
        layout.Controls.Add(_categoryPicker, 0, 7);
        layout.Controls.Add(_catalog, 0, 8);
        layout.Controls.Add(instruction, 0, 9);
        panel.Controls.Add(layout);
        return panel;
    }

    private Control BuildMapPanel()
    {
        var panel = Panel("战略地图 · APP-6D / MIL-STD-2525D 符号与导弹轨迹");
        var controls = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 35,
            Padding = new Padding(7, 4, 7, 3),
            BackColor = Color.FromArgb(19, 29, 43),
            WrapContents = false,
            AutoScroll = true
        };
        controls.Controls.Add(new Label { Text = "APP-6D 子集：陆军单位矩形/菱形、陆上装备圆形/菱形、空中开口框；SIDC 仅在悬停/详情显示；点击地图后 WASD 移动视角", AutoSize = true, ForeColor = Color.FromArgb(184, 210, 232), Margin = new Padding(2, 6, 12, 0) });
        controls.Controls.Add(ActionButton("−", (_, _) => ChangeZoom(-25)));
        controls.Controls.Add(ActionButton("+", (_, _) => ChangeZoom(25)));
        controls.Controls.Add(ActionButton("适配地图", (_, _) => { _zoomPercent.Value = 100; UpdateMapViewport(); }));

        _mapViewport.Dock = DockStyle.Fill;
        _mapViewport.AutoScroll = true;
        _mapViewport.BackColor = Color.FromArgb(8, 15, 25);
        _mapViewport.Controls.Add(_map);
        _mapViewport.Resize += (_, _) => UpdateMapViewport();
        panel.Controls.Add(_mapViewport);
        panel.Controls.Add(controls);
        return panel;
    }

    private Control BuildInspectorPanel()
    {
        var panel = Panel("单位详情与战场事件");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(9),
            RowCount = 4,
            BackColor = Color.FromArgb(22, 32, 47)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 46));

        _details.Dock = DockStyle.Fill;
        _details.ReadOnly = true;
        _details.BorderStyle = BorderStyle.FixedSingle;
        _details.BackColor = Color.FromArgb(13, 22, 35);
        _details.ForeColor = Color.FromArgb(225, 236, 246);
        _details.Font = new Font("Microsoft YaHei UI", 9);
        _details.DetectUrls = true;
        _details.LinkClicked += (_, eventArgs) => Clipboard.SetText(eventArgs.LinkText ?? string.Empty);

        _events.Dock = DockStyle.Fill;
        _events.BackColor = Color.FromArgb(13, 22, 35);
        _events.ForeColor = Color.FromArgb(202, 221, 238);
        _events.BorderStyle = BorderStyle.FixedSingle;
        _events.IntegralHeight = false;
        _events.HorizontalScrollbar = true;

        layout.Controls.Add(new Label { Text = "选中单位 / 部署资料", ForeColor = Color.FromArgb(179, 214, 247), Dock = DockStyle.Fill }, 0, 0);
        layout.Controls.Add(_details, 0, 1);
        layout.Controls.Add(new Label { Text = "战场事件（最新在上）", ForeColor = Color.FromArgb(179, 214, 247), Dock = DockStyle.Fill }, 0, 2);
        layout.Controls.Add(_events, 0, 3);
        panel.Controls.Add(layout);
        return panel;
    }

    private static Panel Panel(string title)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(4),
            Padding = new Padding(1),
            BackColor = Color.FromArgb(66, 95, 126)
        };
        var header = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 30,
            Padding = new Padding(10, 6, 0, 0),
            BackColor = Color.FromArgb(32, 47, 66),
            ForeColor = Color.FromArgb(229, 240, 249),
            Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold)
        };
        panel.Controls.Add(header);
        return panel;
    }

    private static Label SectionLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        ForeColor = Color.FromArgb(178, 211, 241),
        Padding = new Padding(0, 6, 0, 0)
    };

    private static void ConfigureCombo(ComboBox combo)
    {
        combo.Dock = DockStyle.Fill;
        combo.BackColor = Color.FromArgb(42, 54, 72);
        combo.ForeColor = Color.White;
        combo.FlatStyle = FlatStyle.Flat;
    }

    private static Button ActionButton(string text, EventHandler click)
    {
        var button = new Button { Text = text };
        button.Click += click;
        return ActionButton(button);
    }

    private static Button ActionButton(Button button, Color? color = null)
    {
        button.AutoSize = true;
        button.Height = 30;
        button.Padding = new Padding(8, 2, 8, 2);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Color.FromArgb(86, 113, 145);
        button.BackColor = color ?? Color.FromArgb(47, 66, 90);
        button.ForeColor = Color.White;
        button.Margin = new Padding(2, 0, 2, 0);
        return button;
    }

    private void ChangeZoom(int deltaPercent)
    {
        _zoomPercent.Value = Math.Clamp(_zoomPercent.Value + deltaPercent, _zoomPercent.Minimum, _zoomPercent.Maximum);
    }

    private void SetMapZoom()
    {
        _map.SetZoom((float)_zoomPercent.Value / 100f);
        UpdateMapViewport();
    }

    private void UpdateMapViewport()
    {
        if (_mapViewport.ClientSize.Width <= 1 || _mapViewport.ClientSize.Height <= 1)
        {
            return;
        }

        _map.SetViewportSize(_mapViewport.ClientSize);
    }

    private void HandleMapKeyboard(object? sender, KeyEventArgs eventArgs)
    {
        if (sender != null && !_map.Focused)
        {
            return;
        }

        if (eventArgs.KeyCode == Keys.Space)
        {
            StartOrPause();
            eventArgs.SuppressKeyPress = true;
            eventArgs.Handled = true;
            return;
        }

        // Ctrl + 数字键：创建编组
        if (eventArgs.Control && eventArgs.KeyCode >= Keys.D1 && eventArgs.KeyCode <= Keys.D9)
        {
            int group = eventArgs.KeyCode - Keys.D0;
            _controlGroups[group] = new List<Unit>(_selectedUnits);
            _status.Text = $"已创建编组 {group}（{_selectedUnits.Count} 个单位）";
            eventArgs.Handled = true;
            return;
        }

        // Alt + 数字键：激活编组
        if (eventArgs.Alt && eventArgs.KeyCode >= Keys.D1 && eventArgs.KeyCode <= Keys.D9)
        {
            int group = eventArgs.KeyCode - Keys.D0;
            if (_controlGroups.TryGetValue(group, out var groupUnits))
            {
                HandleMultiSelectionChanged(groupUnits.Where(u => u.IsAlive).ToList());
                _status.Text = $"已激活编组 {group}（{_selectedUnits.Count} 个单位）";
            }
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.Control && eventArgs.KeyCode == Keys.A)
        {
            var faction = _world.Mode == GameMode.FreeBattle ? _world.PlayerFaction : Faction.Defender;
            var allUnits = _world.Units.Where(u => u.Faction == faction && u.IsAlive).ToList();
            HandleMultiSelectionChanged(allUnits);
            _status.Text = $"全选：{allUnits.Count} 个友方单位";
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.Control && eventArgs.KeyCode == Keys.Z)
        {
            // 撤销部署
            if (_deployUndoStack.Count > 0)
            {
                var records = _deployUndoStack.Pop();
                foreach (var rec in records)
                {
                    _world.RemoveUnit(rec.Unit, out _);
                }
                _deployRedoStack.Push(records);
                _selectedUnit = null;
                _selectedUnits.Clear();
                _map.SetSelectedUnits(Array.Empty<Unit>());
                _status.Text = $"已撤销 {records.Count} 个单位部署";
                RefreshEverything();
            }
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.Control && eventArgs.KeyCode == Keys.Y)
        {
            // 重做部署
            if (_deployRedoStack.Count > 0)
            {
                var records = _deployRedoStack.Pop();
                var newRecords = new List<DeployRecord>();
                foreach (var rec in records)
                {
                    var u = _world.Deploy(rec.Definition, rec.Faction, rec.X, rec.Y, out _);
                    if (u != null)
                    {
                        newRecords.Add(rec with { Unit = u });
                    }
                }
                _deployUndoStack.Push(newRecords);
                _status.Text = $"已重做 {newRecords.Count} 个单位部署";
                RefreshEverything();
            }
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.Alt && eventArgs.KeyCode == Keys.T)
        {
            _map.ShowTerrainShadows = !_map.ShowTerrainShadows;
            _status.Text = $"地形遮蔽阴影：{(_map.ShowTerrainShadows ? "开启" : "关闭")}";
            _map.Invalidate();
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.KeyCode == Keys.M)
        {
            _map.ShowMinimap = !_map.ShowMinimap;
            _status.Text = $"鹰眼小地图：{(_map.ShowMinimap ? "开启" : "关闭")}";
            _map.Invalidate();
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.KeyCode == Keys.R)
        {
            _map.RangeRingMode = _map.RangeRingMode switch
            {
                RangeRingDisplayMode.SelectedOnly => RangeRingDisplayMode.AllFriendly,
                RangeRingDisplayMode.AllFriendly => RangeRingDisplayMode.None,
                _ => RangeRingDisplayMode.SelectedOnly
            };
            _status.Text = $"探测/杀伤射程环：{_map.RangeRingMode}";
            _map.Invalidate();
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.KeyCode == Keys.E)
        {
            _map.ShowPowerConnectionsLayer = !_map.ShowPowerConnectionsLayer;
            _status.Text = $"电网供电拓扑连线：{(_map.ShowPowerConnectionsLayer ? "开启" : "关闭")}";
            _map.Invalidate();
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.KeyCode == Keys.K)
        {
            _map.ShowScorecard = !_map.ShowScorecard;
            _status.Text = $"防空复盘战报看板：{(_map.ShowScorecard ? "开启" : "关闭")}";
            _map.Invalidate();
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.KeyCode == Keys.B)
        {
            var selected = _map.SelectedUnits.Count > 0 ? _map.SelectedUnits : _selectedUnits;
            var sams = selected.Where(u => u.Definition.Kind is UnitKind.ShortRangeSam or UnitKind.MediumRangeSam or UnitKind.LongRangeSam).ToList();
            if (sams.Count >= 2)
            {
                double centerX = sams.Average(u => u.X);
                double centerY = sams.Average(u => u.Y);
                for (int i = 0; i < sams.Count; i++)
                {
                    double angle = (2 * Math.PI / sams.Count) * i;
                    sams[i].X = centerX + 6.0 * Math.Cos(angle);
                    sams[i].Y = centerY + 6.0 * Math.Sin(angle);
                }
                _status.Text = $"已对 {sams.Count} 具发射架执行战术阵地扇形展开（间距展开至 6km+）";
                _map.Invalidate();
            }
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.KeyCode == Keys.F5)
        {
            _quickSaveState = _world.ExportState();
            _status.Text = "已快速保存当前战局快照 (F5)";
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.KeyCode == Keys.F9)
        {
            if (_quickSaveState != null)
            {
                _world.ImportState(_quickSaveState, out _);
                _status.Text = "已快速载入战局快照 (F9)";
                RefreshEverything();
            }
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.KeyCode == Keys.D1) { _timeWarp.Value = 1; eventArgs.Handled = true; return; }
        if (eventArgs.KeyCode == Keys.D2) { _timeWarp.Value = 2; eventArgs.Handled = true; return; }
        if (eventArgs.KeyCode == Keys.D3) { _timeWarp.Value = 5; eventArgs.Handled = true; return; }
        if (eventArgs.KeyCode == Keys.D4) { _timeWarp.Value = 10; eventArgs.Handled = true; return; }
        if (eventArgs.KeyCode == Keys.D5) { _timeWarp.Value = 40; eventArgs.Handled = true; return; }
        if (eventArgs.KeyCode == Keys.Escape)
        {
            _selectedUnit = null;
            _selectedUnits.Clear();
            _map.SetSelectedUnits(Array.Empty<Unit>());
            _awaitingTarget = false;
            RefreshDetails();
            _map.Invalidate();
            eventArgs.Handled = true;
            return;
        }

        var offset = eventArgs.KeyCode switch
        {
            Keys.W => new Point(0, -90),
            Keys.S => new Point(0, 90),
            Keys.A => new Point(-90, 0),
            Keys.D => new Point(90, 0),
            _ => Point.Empty
        };
        if (offset == Point.Empty)
        {
            return;
        }

        var maximumX = Math.Max(0, _mapViewport.HorizontalScroll.Maximum - _mapViewport.HorizontalScroll.LargeChange + 1);
        var maximumY = Math.Max(0, _mapViewport.VerticalScroll.Maximum - _mapViewport.VerticalScroll.LargeChange + 1);
        var nextX = Math.Clamp(_mapViewport.HorizontalScroll.Value + offset.X, 0, maximumX);
        var nextY = Math.Clamp(_mapViewport.VerticalScroll.Value + offset.Y, 0, maximumY);
        _mapViewport.AutoScrollPosition = new Point(nextX, nextY);
        eventArgs.SuppressKeyPress = true;
        eventArgs.Handled = true;
    }

    private void EditBattlefieldSize()
    {
        if (_world.Mode == GameMode.FreeBattle && _world.BattleStarted)
        {
            _status.Text = "自由对抗开战后不能改变战场尺寸。";
            return;
        }

        using var editor = new BattlefieldSizeDialog(_world);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            _world.SetBattlefieldSize(editor.WidthKm, editor.HeightKm);
            _mapViewport.AutoScrollPosition = Point.Empty;
            UpdateMapViewport();
            _status.Text = $"战场尺寸已调整为 {_world.MapWidthKm:0} × {_world.MapHeightKm:0} km。";
            RefreshEverything();
        }
    }

    private void SaveState()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "保存当前战场状态",
            Filter = "战略防空沙盒存档 (*.sadsave)|*.sadsave|JSON 文件 (*.json)|*.json",
            DefaultExt = "sadsave",
            AddExtension = true,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            FileName = $"战略防空沙盒-{DateTime.Now:yyyyMMdd-HHmmss}.sadsave"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(_world.ExportState(), SaveJsonOptions));
            _status.Text = $"已保存状态：{Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception exception)
        {
            _status.Text = $"保存失败：{exception.Message}";
        }
    }

    private void LoadState()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "加载战场状态",
            Filter = "战略防空沙盒存档 (*.sadsave;*.json)|*.sadsave;*.json|所有文件 (*.*)|*.*",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var state = JsonSerializer.Deserialize<SavedGameState>(File.ReadAllText(dialog.FileName), SaveJsonOptions);
            if (state is null)
            {
                _status.Text = "加载失败：存档为空。";
                return;
            }

            if (!_world.ImportState(state, out var reason))
            {
                _status.Text = $"加载失败：{reason}";
                return;
            }

            _suppressUiEvents = true;
            _modePicker.SelectedIndex = _world.Mode == GameMode.Sandbox ? 0 : 1;
            _playerFactionPicker.SelectedIndex = _world.PlayerFaction == Faction.Defender ? 0 : 1;
            _suppressUiEvents = false;
            _selectedUnit = null;
            _awaitingTarget = false;
            _mapViewport.AutoScrollPosition = Point.Empty;
            UpdateMapViewport();
            _status.Text = $"已加载状态：{Path.GetFileName(dialog.FileName)}";
            RefreshEverything();
        }
        catch (Exception exception)
        {
            _status.Text = $"加载失败：{exception.Message}";
        }
    }

    private void TickSimulation()
    {
        _world.Update((double)_timeWarp.Value / 30.0);
        _map.Invalidate();
        if (++_ticks % 8 == 0)
        {
            RefreshLiveUi();
        }
    }

    private void HandleMultiSelectionChanged(List<Unit> units)
    {
        _selectedUnits = units ?? new List<Unit>();
        _map.SetSelectedUnits(_selectedUnits);
        if (_selectedUnits.Count > 0)
        {
            _selectedUnit = _selectedUnits[0];
        }
    }

    private void HandleMapClick(MouseButtons button, PointF point)
    {
        var hit = _map.HitTest(point);
        if (button == MouseButtons.Right && hit is null && (_selectedUnits.Count > 0 || _selectedUnit != null))
        {
            var unitsToMove = _selectedUnits.Count > 0 ? _selectedUnits : [_selectedUnit!];
            foreach (var u in unitsToMove)
            {
                u.ManualMoveDestinationX = point.X;
                u.ManualMoveDestinationY = point.Y;
            }
            _status.Text = $"已向 {unitsToMove.Count} 个单位下达机动指令至 ({point.X:0.0}, {point.Y:0.0})";
            RefreshEverything();
            return;
        }

        if ((button == MouseButtons.Right || _awaitingTarget) && hit is not null && _selectedUnit is not null)
        {
            if (_world.UsesFogOfWar && _selectedUnit.Faction != _world.PlayerFaction)
            {
                _awaitingTarget = false;
                _status.Text = "对抗开始后只能向指挥阵营所属单位下达命令。";
                return;
            }

            _awaitingTarget = false;
            if (_world.SetManualTarget(_selectedUnit, hit, out var targetReason))
            {
                _status.Text = $"已指定目标：{_selectedUnit.Definition.Name} → {hit.Definition.Name}";
            }
            else
            {
                _status.Text = targetReason;
            }
            RefreshEverything();
            return;
        }

        if (button == MouseButtons.Left && hit is not null)
        {
            if (_world.UsesFogOfWar && hit.Faction != _world.PlayerFaction)
            {
                _status.Text = $"已探测敌方航迹：{hit.Definition.Name}。请选择己方单位后右键下达攻击命令。";
                return;
            }

            _selectedUnit = hit;
            _status.Text = $"选中：{hit.Label}";
            RefreshEverything();
            return;
        }

        if (button == MouseButtons.Left && _awaitingTarget)
        {
            _awaitingTarget = false;
            _status.Text = "未选择敌方目标，已取消指定攻击。";
            return;
        }

        if (button != MouseButtons.Left)
        {
            return;
        }

        if (_catalog.SelectedItem is not CatalogRow catalogRow)
        {
            _status.Text = "请先从左侧目录选择要部署的单位。";
            return;
        }

        var faction = _factionPicker.SelectedIndex == 0 ? Faction.Defender : Faction.Attacker;
        var unit = _world.Deploy(catalogRow.Definition, faction, point.X, point.Y, out var reason);
        if (unit is null)
        {
            _status.Text = reason;
            return;
        }

        _deployUndoStack.Push([new DeployRecord(catalogRow.Definition, faction, point.X, point.Y, unit)]);
        _deployRedoStack.Clear();

        _selectedUnit = unit;
        _status.Text = $"已部署：{unit.Label}";
        RefreshEverything();
    }

    private void HandleUnitDoubleClicked(Unit unit)
    {
        if (unit == null) return;
        var sameUnits = _world.Units.Where(u => u.Faction == unit.Faction && u.Definition.Id == unit.Definition.Id && u.IsAlive).ToList();
        HandleMultiSelectionChanged(sameUnits);
    }

    private void TriggerAirStrikeWave(string waveType)
    {
        if (waveType == "cruise_saturation")
        {
            var hq = _world.Units.FirstOrDefault(u => u.Faction == Faction.Defender && u.Definition.Kind == UnitKind.Headquarters);
            double targetX = hq?.X ?? 100;
            double targetY = hq?.Y ?? 300;
            var missileDef = _world.Catalog.Weapons.FirstOrDefault(m => m.Role is WeaponRole.AirToGround or WeaponRole.AntiShip)
                ?? _world.Catalog.Weapons.First();
            var dummyTarget = hq ?? _world.Units.FirstOrDefault(u => u.Faction == Faction.Defender);
            if (dummyTarget != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    _world.LaunchDirectProjectile(missileDef, Faction.Attacker, _world.MapWidthKm - 20, targetY - 60 + i * 40, dummyTarget, 0, out _);
                }
            }
            return;
        }

        int count = waveType switch
        {
            "standard" => 2,
            "medium" => 4,
            "heavy" => 8,
            _ => 2
        };
        var planeDef = _world.Catalog.Units.FirstOrDefault(u => u.Kind == UnitKind.Aircraft && u.CompatibleWeaponIds.Count > 0)
            ?? _world.Catalog.Units.First(u => u.Kind == UnitKind.Aircraft);
        for (int i = 0; i < count; i++)
        {
            var plane = _world.Deploy(planeDef, Faction.Attacker, _world.MapWidthKm - 50, 100 + i * 50, out _);
            if (plane != null)
            {
                plane.ManualMoveDestinationX = 50;
                plane.ManualMoveDestinationY = 100 + i * 50;
            }
        }
    }

    private void ToggleAutoWaveDefense()
    {
        _isAutoWaveDefenseActive = !_isAutoWaveDefenseActive;
    }

    private IReadOnlyList<Unit> HandleBatteryDeployment(AirDefenseBatteryTemplate template, Faction faction, PointF center)
    {
        var units = _world.DeployAirDefenseBattery(template, faction, center.X, center.Y, out _);
        if (units != null && units.Count > 0)
        {
            var records = units.Select(u => new DeployRecord(u.Definition, u.Faction, u.X, u.Y, u)).ToList();
            _deployUndoStack.Push(records);
            _deployRedoStack.Clear();
        }
        return units ?? Array.Empty<Unit>();
    }

    private void ChangeMode()
    {
        if (_suppressUiEvents)
        {
            return;
        }

        var desired = _modePicker.SelectedIndex == 0 ? GameMode.Sandbox : GameMode.FreeBattle;
        if (_world.BattleStarted && desired != _world.Mode)
        {
            _status.Text = "对抗进行中，不能切换模式；请清空战场后切换。";
            _modePicker.SelectedIndex = _world.Mode == GameMode.Sandbox ? 0 : 1;
            return;
        }

        _world.Mode = desired;
        _world.IsPaused = true;
        _status.Text = desired == GameMode.Sandbox
            ? "已切换为沙盒：可随时部署、删除、复制和编辑参数。"
            : "已切换为自由对抗：开战后仅允许手动指令/自动控制。";
        RefreshEverything();
    }

    private void ChangePlayerFaction()
    {
        if (_suppressUiEvents)
        {
            return;
        }

        if (_world.Mode == GameMode.FreeBattle && _world.BattleStarted)
        {
            _suppressUiEvents = true;
            _playerFactionPicker.SelectedIndex = _world.PlayerFaction == Faction.Defender ? 0 : 1;
            _suppressUiEvents = false;
            _status.Text = "自由对抗已开始，指挥阵营已锁定。";
            return;
        }

        _world.PlayerFaction = _playerFactionPicker.SelectedIndex == 0 ? Faction.Defender : Faction.Attacker;
        _status.Text = $"已选择{(_world.PlayerFaction == Faction.Defender ? "蓝方防守" : "红方进攻")}作为指挥阵营。";
        RefreshEverything();
    }

    private void StartOrPause()
    {
        if (_world.Mode == GameMode.FreeBattle && !_world.BattleStarted)
        {
            if (!_world.StartFreeBattle(out var reason))
            {
                _status.Text = reason;
            }
        }
        else if (!string.IsNullOrEmpty(_world.Outcome))
        {
            _status.Text = "本局已结束；可清空战场或载入演示重新开始。";
        }
        else
        {
            _world.IsPaused = !_world.IsPaused;
            _status.Text = _world.IsPaused ? "模拟已暂停。" : "模拟运行中。";
        }
        RefreshEverything();
    }

    private void ClearWorld()
    {
        _world.Clear();
        _selectedUnit = null;
        _awaitingTarget = false;
        RefreshEverything();
    }

    private void DeleteSelection()
    {
        if (_selectedUnit is null)
        {
            _status.Text = "没有选中单位。";
            return;
        }

        if (!_world.RemoveUnit(_selectedUnit, out var reason))
        {
            _status.Text = reason;
            return;
        }

        _selectedUnit = null;
        RefreshEverything();
    }

    private void CloneSelection()
    {
        if (_selectedUnit is null)
        {
            _status.Text = "没有选中单位。";
            return;
        }

        var source = _selectedUnit;
        var clone = _world.Deploy(source.Definition, source.Faction, Math.Min(_world.MapWidthKm, source.X + 18), Math.Min(_world.MapHeightKm, source.Y + 18), out var reason);
        if (clone is null)
        {
            _status.Text = reason;
            return;
        }

        clone.MaxHitPoints = source.MaxHitPoints;
        clone.HitPoints = source.MaxHitPoints;
        clone.MaxSpeedKph = source.MaxSpeedKph;
        clone.DetectionKm = source.DetectionKm;
        clone.SignatureScale = source.SignatureScale;
        clone.HasRwr = source.HasRwr;
        clone.HasEcm = source.HasEcm;
        clone.RwrDetectionKm = source.RwrDetectionKm;
        clone.RwrDetectableBands = source.RwrDetectableBands.ToArray();
        clone.RwrBearingResolution = source.RwrBearingResolution;
        clone.RwrCoverageDegrees = source.RwrCoverageDegrees;
        clone.RwrEmitterRecognition = source.RwrEmitterRecognition;
        clone.AutoControl = source.AutoControl;
        clone.AccuracyMultiplier = source.AccuracyMultiplier;
        clone.DamageMultiplier = source.DamageMultiplier;
        clone.AltitudeKm = source.AltitudeKm;
        clone.AutoEngagementChannels = source.AutoEngagementChannels;
        clone.AutoMissilesPerTarget = source.AutoMissilesPerTarget;
        clone.RadarTrackChannels = source.RadarTrackChannels;
        clone.InitialCountermeasureCount = source.InitialCountermeasureCount;
        clone.CountermeasureCount = source.InitialCountermeasureCount;
        clone.ElectronicWarfareRadiusKm = source.ElectronicWarfareRadiusKm;
        clone.ElectronicWarfareEffect = source.ElectronicWarfareEffect;
        _world.SetLoadout(clone, source.Loadout.Select(mounted => new LoadoutEntry(mounted.Definition.Id, mounted.InitialCount)));
        _selectedUnit = clone;
        _status.Text = $"已复制：{clone.Label}";
        RefreshEverything();
    }

    private void ToggleAutoManual()
    {
        if (_selectedUnit is null)
        {
            _status.Text = "没有选中单位。";
            return;
        }

        _world.SetAutomatic(_selectedUnit, !_selectedUnit.AutoControl);
        RefreshEverything();
    }

    private void ToggleTargetAssignment()
    {
        if (_selectedUnit is null)
        {
            _status.Text = "请先选中发射/攻击单位。";
            return;
        }

        _awaitingTarget = !_awaitingTarget;
        _status.Text = _awaitingTarget
            ? "指定攻击已开启：左键或右键点击一个敌方单位。"
            : "已取消指定攻击。";
    }

    private void EditParameters()
    {
        if (_selectedUnit is null)
        {
            _status.Text = "没有选中单位。";
            return;
        }

        if (_world.Mode == GameMode.FreeBattle && _world.BattleStarted)
        {
            _status.Text = "自由对抗开战后不能改写单位参数。";
            return;
        }

        using var editor = new ParameterEditorDialog(_selectedUnit);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            _status.Text = $"已更新 {_selectedUnit.Label} 的沙盒参数。";
        }
        RefreshEverything();
    }

    private void EditLoadout()
    {
        if (_selectedUnit is null)
        {
            _status.Text = "没有选中单位。";
            return;
        }
        if (!_selectedUnit.IsAirUnit)
        {
            _status.Text = "飞机挂载编辑仅适用于固定翼飞机和直升机。";
            return;
        }
        if (_world.Mode == GameMode.FreeBattle && _world.BattleStarted)
        {
            _status.Text = "自由对抗开战后不能调整挂载。";
            return;
        }

        using var editor = new LoadoutEditorDialog(_selectedUnit, _world.Mode == GameMode.Sandbox);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            if (_world.TrySetLoadout(_selectedUnit, editor.Result, out var reason))
            {
                _status.Text = $"已更新 {_selectedUnit.Label} 的挂载。";
            }
            else
            {
                _status.Text = reason;
            }
        }
        RefreshEverything();
    }

    private void OpenRadarControl()
    {
        if (_selectedUnit is null)
        {
            _status.Text = "请先选中一个地面防空系统。";
            return;
        }

        if (_world.UsesFogOfWar && _selectedUnit.Faction != _world.PlayerFaction)
        {
            _status.Text = "对抗开始后只能控制指挥阵营所属的防空系统。";
            return;
        }

        if (!_world.CanUseRadarConsole(_selectedUnit))
        {
            _status.Text = "雷达屏控制只适用于带地空武器的地面防空系统。";
            return;
        }

        using var console = new RadarControlDialog(_world, _selectedUnit);
        console.ShowDialog(this);
        RefreshEverything();
    }

    private void ReleaseCountermeasures()
    {
        if (_selectedUnit is null)
        {
            _status.Text = "请先选中飞机或直升机。";
            return;
        }

        if (_world.UsesFogOfWar && _selectedUnit.Faction != _world.PlayerFaction)
        {
            _status.Text = "对抗开始后只能控制指挥阵营所属的飞机。";
            return;
        }

        if (_world.ReleaseCountermeasures(_selectedUnit, out var reason))
        {
            _status.Text = $"{_selectedUnit.Label} 已释放干扰弹。";
        }
        else
        {
            _status.Text = reason;
        }
        RefreshEverything();
    }

    private void LoadDemonstration()
    {
        _world.Clear();
        _world.SetBattlefieldSize(SimulationWorld.DefaultMapWidthKm, SimulationWorld.DefaultMapHeightKm);
        _world.Mode = GameMode.FreeBattle;
        _world.PlayerFaction = Faction.Defender;
        _suppressUiEvents = true;
        _modePicker.SelectedIndex = 1;
        _playerFactionPicker.SelectedIndex = 0;
        _suppressUiEvents = false;

        DeployDemo("hq", Faction.Defender, 155, 360);
        DeployDemo("fps132", Faction.Defender, 235, 205);
        DeployDemo("patriot_pac3", Faction.Defender, 265, 330);
        DeployDemo("aegis_ashore", Faction.Defender, 95, 305);
        DeployDemo("arrow3_battery", Faction.Defender, 92, 425);
        DeployDemo("nasams", Faction.Defender, 170, 245);
        DeployDemo("s400", Faction.Defender, 135, 485);
        DeployDemo("tunguska", Faction.Defender, 210, 410);
        DeployDemo("koral_ew", Faction.Defender, 300, 405);
        DeployDemo("f15c", Faction.Defender, 335, 250);
        DeployDemo("typhoon", Faction.Defender, 330, 480);

        DeployDemo("df21_tel", Faction.Attacker, 850, 390);
        DeployDemo("su34", Faction.Attacker, 780, 300);
        DeployDemo("su30sm", Faction.Attacker, 800, 470);
        DeployDemo("f16c", Faction.Attacker, 890, 230);
        DeployDemo("ka52", Faction.Attacker, 720, 510);
        DeployDemo("krasukha4", Faction.Attacker, 760, 555);

        _world.IsPaused = true;
        _selectedUnit = _world.Units.FirstOrDefault(unit => unit.Definition.Id == "patriot_pac3");
        _status.Text = "演示部署已就绪：开战前选择指挥阵营；可选中 Patriot 后打开“雷达屏控制”。";
        RefreshEverything();
    }

    private void DeployDemo(string id, Faction faction, double x, double y)
    {
        _world.Deploy(DataCatalog.GetUnit(id), faction, x, y, out _);
    }

    private void RefreshCatalog()
    {
        var selectedId = (_catalog.SelectedItem as CatalogRow)?.Definition.Id;
        var category = _categoryPicker.SelectedItem?.ToString() ?? "全部类型";
        var definitions = GetCatalogDefinitions(category);
        _catalog.BeginUpdate();
        _catalog.Items.Clear();
        foreach (var definition in definitions)
        {
            _catalog.Items.Add(new CatalogRow(definition));
        }
        _catalog.EndUpdate();
        _catalog.SelectedItem = _catalog.Items.Cast<CatalogRow>().FirstOrDefault(row => row.Definition.Id == selectedId) ?? (_catalog.Items.Count > 0 ? _catalog.Items[0] : null);
    }

    private void RefreshEverything()
    {
        if (_selectedUnit is not null && (!_selectedUnit.IsAlive || !_world.Units.Contains(_selectedUnit) || (_world.UsesFogOfWar && _selectedUnit.Faction != _world.PlayerFaction)))
        {
            _selectedUnit = null;
        }
        _map.SelectedUnit = _selectedUnit;
        RefreshDetails();
        RefreshLiveUi();
        _map.Invalidate();
    }

    private void RefreshLiveUi()
    {
        _map.SelectedUnit = _selectedUnit;
        _startPause.Text = _world.Mode == GameMode.FreeBattle && !_world.BattleStarted
            ? "开始对抗"
            : _world.IsPaused ? "运行" : "暂停";
        _deleteSelected.Enabled = _selectedUnit is not null && !(_world.Mode == GameMode.FreeBattle && _world.BattleStarted);
        _cloneSelected.Enabled = _selectedUnit is not null && !(_world.Mode == GameMode.FreeBattle && _world.BattleStarted);
        _editParameters.Enabled = _selectedUnit is not null && !(_world.Mode == GameMode.FreeBattle && _world.BattleStarted);
        _editLoadout.Enabled = _selectedUnit?.IsAirUnit == true && !(_world.Mode == GameMode.FreeBattle && _world.BattleStarted);
        _autoManual.Enabled = _selectedUnit is not null;
        _playerFactionPicker.Enabled = !(_world.Mode == GameMode.FreeBattle && _world.BattleStarted);
        _radarControl.Enabled = _selectedUnit is not null && _world.CanUseRadarConsole(_selectedUnit) && (!_world.UsesFogOfWar || _selectedUnit.Faction == _world.PlayerFaction);
        _releaseCountermeasures.Enabled = _selectedUnit?.IsAirUnit == true && (!_world.UsesFogOfWar || _selectedUnit.Faction == _world.PlayerFaction);
        if (!string.IsNullOrEmpty(_world.Outcome))
        {
            _status.Text = _world.Outcome;
        }
    }

    private void RefreshDetails()
    {
        if (_selectedUnit is not null)
        {
            var unit = _selectedUnit;
            var manualTarget = unit.ManualTargetId is int targetId ? _world.GetUnit(targetId)?.Label ?? "目标丢失" : "无";
            var weapons = unit.Loadout.Count == 0 ? "无" : string.Join("\n", unit.Loadout.Select(mounted => $"  • {mounted}"));
            var radarTracking = unit.RadarTrackChannels > 0 ? $"  |  雷达并行跟踪：{unit.RadarTrackChannels}" : string.Empty;
            var resupply = GroundResupplyText(unit);
            var effectiveSpeed = unit.MaxSpeedKph * unit.EvasionSpeedMultiplier;
            var countermeasures = unit.IsAirUnit
                ? $"干扰弹：{unit.CountermeasureCount}/{unit.InitialCountermeasureCount}  |  规避状态：{(unit.IsEvading ? "规避中，速度降低" : "正常")}"
                : string.Empty;
            var electronicWarfare = unit.ElectronicWarfareRadiusKm > 0
                ? $"电子战覆盖：{unit.ElectronicWarfareRadiusKm:0} km  |  探测/制导压制：{unit.ElectronicWarfareEffect:P0}"
                : string.Empty;
            var symbol = NatoSymbology.ForUnit(unit);
            _details.Text = $"{unit.Label}\n" +
                            $"阵营：{(unit.Faction == Faction.Defender ? "蓝方 / 防守" : "红方 / 进攻")}\n" +
                            $"类型：{DataCatalog.DisplayKind(unit.Definition.Kind)}\n" +
                            $"军事符号：{symbol.EntityLabel}  |  {NatoSymbology.AffiliationText(unit.Faction)}\n" +
                            $"SIDC：{symbol.Sidc}  （{NatoSymbology.StandardName}）\n" +
                            $"国家/年代：{unit.Definition.Country} · {unit.Definition.ServicePeriod}\n" +
                            $"坐标：{unit.X:0} km, {unit.Y:0} km  |  高度：{unit.AltitudeKm:0.0} km  |  航向：{unit.HeadingDegrees:0}°\n" +
                            $"耐久：{unit.HitPoints:0}/{unit.MaxHitPoints:0}\n" +
                            $"最大速度：{unit.MaxSpeedKph:0} km/h  |  当前速度：{effectiveSpeed:0} km/h  |  探测：{unit.DetectionKm:0} km\n" +
                            $"特征系数：{unit.SignatureScale:0.0}  |  RWR：{YesNo(unit.HasRwr)}（{SimulationWorld.DescribeRwrProfile(unit)}）  |  ECM：{YesNo(unit.HasEcm)}\n" +
                            $"控制：{(unit.AutoControl ? "自动" : "手动")}  |  手动目标：{manualTarget}\n" +
                            $"自动并行交战：{unit.AutoEngagementChannels} 个目标  |  每目标上限：{unit.AutoMissilesPerTarget} 枚{radarTracking}\n" +
                            $"命中率修正：×{unit.AccuracyMultiplier:0.00}  |  伤害修正：×{unit.DamageMultiplier:0.00}\n\n" +
                            $"{countermeasures}\n{electronicWarfare}\n\n" +
                            $"{resupply}\n\n" +
                            $"当前弹药：\n{weapons}\n\n" +
                            $"说明：{unit.Definition.Notes}\n\n公开资料：\n{unit.Definition.PublicSourceUrl}";
            return;
        }

        if (_catalog.SelectedItem is CatalogRow row)
        {
            var definition = row.Definition;
            var symbol = NatoSymbology.ForDefinition(definition);
            var defaultCountermeasures = definition.DefaultCountermeasureCount > 0
                ? definition.DefaultCountermeasureCount
                : definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter ? 24 : 0;
            var loadout = definition.DefaultLoadout.Count == 0
                ? "无武器 / 传感器或目标单位"
                : string.Join("；", definition.DefaultLoadout.Select(entry => DataCatalog.TryGetWeapon(entry.WeaponId, out var weapon) ? $"{weapon.Name} × {entry.Count}" : entry.WeaponId));
            _details.Text = $"准备部署：{definition.Name}\n" +
                            $"类型：{DataCatalog.DisplayKind(definition.Kind)}\n" +
                            $"军事符号：{symbol.EntityLabel}  |  蓝方部署模板\n" +
                            $"SIDC：{symbol.Sidc}  （{NatoSymbology.StandardName}）\n" +
                            $"国家/年代：{definition.Country} · {definition.ServicePeriod}\n" +
                            $"公开基础速度：{definition.MaxSpeedKph:0} km/h  |  探测：{definition.DetectionKm:0} km  |  默认高度：{definition.DefaultAltitudeKm:0.0} km\n" +
                            $"RWR：{YesNo(definition.HasRwr)}  |  ECM：{YesNo(definition.HasEcm)}\n" +
                            (defaultCountermeasures > 0 ? $"默认干扰弹：{defaultCountermeasures} 枚（游戏初始值）\n" : string.Empty) +
                            (definition.ElectronicWarfareRadiusKm > 0 ? $"电子战覆盖：{definition.ElectronicWarfareRadiusKm:0} km  |  探测/制导压制：{definition.ElectronicWarfareEffect:P0}\n" : string.Empty) +
                            $"自动并行交战：{definition.AutoEngagementChannels} 个目标  |  每目标上限：{definition.AutoMissilesPerTarget} 枚" +
                            (definition.RadarTrackChannels > 0 ? $"  |  雷达并行跟踪：{definition.RadarTrackChannels}" : string.Empty) + "\n" +
                            $"默认挂载：{loadout}\n\n{definition.Notes}\n\n{DataCatalog.CatalogNotice}\n\n公开资料：\n{definition.PublicSourceUrl}";
            return;
        }

        _details.Text = "从左侧选择一个单位，或在地图上选中已部署单位。";
    }

    private static string YesNo(bool value) => value ? "有" : "无";

    private string GroundResupplyText(Unit unit)
    {
        if (!unit.IsGroundUnit || unit.Loadout.Count == 0)
        {
            return "";
        }

        if (!unit.EmptySinceSimulationSeconds.HasValue)
        {
            return "地面补给：全部弹药耗尽后，10 分钟模拟时间自动补满。";
        }

        var remainingMinutes = Math.Max(0, SimulationWorld.GroundResupplyDurationSeconds / 60 - (_world.ElapsedSimulationSeconds - unit.EmptySinceSimulationSeconds.Value) / 60);
        return $"地面补给：弹药耗尽，预计 {remainingMinutes:0.0} 分钟模拟时间后补满。";
    }

    private void AddLog(string message)
    {
        if (InvokeRequired)
        {
            BeginInvoke((Action)(() => AddLog(message)));
            return;
        }

        _events.BeginUpdate();
        _events.Items.Insert(0, message);
        while (_events.Items.Count > 160)
        {
            _events.Items.RemoveAt(_events.Items.Count - 1);
        }
        _events.EndUpdate();
    }

    private void ShowHelp()
    {
        MessageBox.Show(this,
            "玩法\n\n" +
            "• 沙盒：无限部署、删除、复制，编辑单位参数和飞机/直升机挂载，可随时运行或暂停。\n" +
            "• 自由对抗：部署阶段没有单位类型或数量限制；开战前选择蓝方或红方指挥阵营。红方没有大本营；开始后不能再部署或改参数，地图只显示己方与已探测敌方航迹。摧毁蓝方大本营为红方胜利，消灭全部红方单位为蓝方胜利。\n" +
            "• 手动：选中单位后右键敌方单位，或按“指定攻击目标”再点敌方单位。手动目标优先于自动逻辑。\n" +
            "• 自动：单位按己方传感器网络、武器射程、目标优先级和剩余弹药自动攻击；按“并行交战通道”分配目标，每个目标自动齐射最多 1–2 枚。手动目标不受此自动分配限制。\n" +
            "• 补给：所有地面单位在全部弹药耗尽后的 10 分钟模拟时间自动补满；右栏会显示倒计时。\n\n" +
            "• 控制：选中地面防空系统可打开“雷达屏控制”，对已发现航迹锁定或发射；飞机/直升机显示干扰弹数量，可手动释放。点击战略地图后用 WASD 移动视角。\n\n" +
            "军事符号\n\n" +
            "地图采用 APP-6D / MIL-STD-2525D 的受限 20 位 SIDC 子集：大本营、远/中/近程防空、自行防空炮、雷达、电子战、地对地导弹发射装置、固定翼和旋翼机均映射到已定义的实体/类型/子类型。陆军单位、陆上装备和空中实体使用各自的标准框架几何；蓝方固定表示友军，红方固定表示敌军。型号名称与 SIDC 只在悬停或右侧详情中显示。未实现完整标准中的全部兵种、修饰符、国别扩展和认证流程。\n\n" +
            "命中模型\n\n" +
            "可见导弹轨迹按导弹公开速度参数推进；命中率综合导弹基础制导、相对航向/进入角、目标速度与体积系数、RWR、电子干扰、电子战覆盖、干扰弹、规避状态、发射/目标高度差、低空雷达遮蔽和高空可见性，以及玩家在沙盒中设定的修正值。飞行器遭导弹威胁时会降速规避；防空系统可用具备反导属性的拦截弹攻击来袭弹道导弹。\n\n" +
            "存档\n\n" +
            "工具栏“保存状态…”和“加载状态…”使用本地 .sadsave/JSON 文件，保存战场动态状态和在途导弹，不上传任何数据。\n\n" +
            "资料边界\n\n" + DataCatalog.CatalogNotice + "\n\n“台风 / EF-2000”是同一机型条目，避免重复。各条目右侧均显示其公开资料链接；链接点击后会复制到剪贴板。",
            "战略防空沙盒 · 使用说明", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public void ToggleRadarEmission()
    {
        var radar = _map.SelectedUnit ?? _selectedUnit ?? _world.Units.FirstOrDefault(u => u.Definition.Kind == UnitKind.Radar);
        if (radar != null)
        {
            radar.RadarEmissionEnabled = !radar.RadarEmissionEnabled;
        }
    }

    public void DesignateFocusFireTarget()
    {
        var target = _map.HoveredUnit;
        if (target != null)
        {
            foreach (var unit in _map.SelectedUnits)
            {
                unit.ManualTargetId = target.Id;
            }
        }
    }

    public void CycleDefenseSector()
    {
        var unit = _map.SelectedUnit ?? _selectedUnit;
        if (unit != null)
        {
            unit.DefenseSectorCenterBearingDegrees = 0.0;
        }
    }

    public void ToggleRadarDutyCycling()
    {
        var radars = _map.SelectedUnits.Where(u => u.Definition.Kind == UnitKind.Radar).ToList();
        for (int i = 0; i < radars.Count; i++)
        {
            radars[i].RadarEmissionEnabled = (i % 2 == 0);
        }
    }

    public void DispatchBatteryAutoResupply()
    {
        var target = _map.SelectedUnit ?? _selectedUnit;
        if (target == null) return;
        var truck = _world.Units.FirstOrDefault(u => u.Faction == target.Faction && (u.Definition.Kind == UnitKind.LogisticsVehicle || u.Definition.Kind == UnitKind.CommandVehicle));
        if (truck != null)
        {
            truck.ManualMoveDestinationX = target.X;
            truck.ManualMoveDestinationY = target.Y;
        }
    }

    public static string[] GetCatalogCategories()
    {
        return Enum.GetValues<UnitKind>()
            .Select(DataCatalog.DisplayKind)
            .Distinct()
            .ToArray();
    }

    public static UnitDefinition[] GetCatalogDefinitions(string category)
    {
        return DataCatalog.GetDeployableUnits()
            .Where(definition => category == "全部类型" || DataCatalog.DisplayKind(definition.Kind) == category)
            .OrderBy(definition => DataCatalog.DisplayKind(definition.Kind))
            .ThenBy(definition => definition.Country)
            .ThenBy(definition => definition.Name)
            .ToArray();
    }

    public static string FormatCatalogRowText(UnitDefinition definition)
    {
        return $"{definition.Name} · {DataCatalog.DisplayKind(definition.Kind)} · {definition.Country} ({definition.ServicePeriod})";
    }

    private sealed record CatalogRow(UnitDefinition Definition)
    {
        public override string ToString() => Form1.FormatCatalogRowText(Definition);
    }
}
