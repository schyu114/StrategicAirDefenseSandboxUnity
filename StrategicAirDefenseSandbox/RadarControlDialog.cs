using System.Drawing.Drawing2D;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// 单一地面防空系统的雷达屏控制台。只列出该系统/友方传感器网络已发现的航迹。
/// </summary>
public sealed class RadarControlDialog : Form
{
    private readonly SimulationWorld _world;
    private readonly Unit _controller;
    private readonly RadarScopeControl _scope = new();
    private readonly ListBox _tracks = new();
    private readonly Label _systemStatus = new();
    private readonly Label _actionStatus = new();
    private readonly Button _lockTarget = new();
    private readonly Button _fire = new();
    private readonly ComboBox _radarMode = new();
    private readonly Button _applyRadarMode = new();
    private readonly FlowLayoutPanel _commandPanel = new();
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 250 };
    private IReadOnlyList<RadarContact> _contacts = [];

    public RadarControlDialog(SimulationWorld world, Unit controller)
    {
        _world = world;
        _controller = controller;
        _scope.World = world;
        Text = $"雷达屏控制 · {controller.Label}";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(930, 620);
        MinimumSize = new Size(820, 540);
        BackColor = Color.FromArgb(8, 20, 18);
        ForeColor = Color.FromArgb(193, 255, 211);

        var heading = new Label
        {
            Dock = DockStyle.Top,
            Height = 55,
            Padding = new Padding(14, 8, 14, 0),
            ForeColor = Color.FromArgb(201, 255, 219),
            BackColor = Color.FromArgb(13, 39, 33),
            Text = "防空系统雷达屏：点击右侧已发现航迹或左侧圆形雷达点；可锁定、切换自动，或手动发射一枚。\n仅显示己方传感器网络确认的敌方单位与已探测的来袭弹道导弹。"
        };

        var split = new SplitContainer
        {
            // SplitContainer validates SplitterDistance against its current bounds
            // immediately. Give it the dialog's dock-fill bounds before applying
            // the 565 px left pane so construction also works before first layout.
            Size = new Size(ClientSize.Width, ClientSize.Height - heading.Height),
            Dock = DockStyle.Fill,
            SplitterDistance = 565,
            BackColor = BackColor,
            Panel1MinSize = 390,
            Panel2MinSize = 240
        };
        _scope.Dock = DockStyle.Fill;
        _scope.ContactSelected += SelectContact;
        split.Panel1.Controls.Add(_scope);

        var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10), BackColor = Color.FromArgb(12, 30, 27) };
        var trackLabel = new Label { Text = "已发现航迹", Dock = DockStyle.Top, Height = 24, ForeColor = Color.FromArgb(162, 235, 187) };
        _tracks.Dock = DockStyle.Fill;
        _tracks.BackColor = Color.FromArgb(4, 17, 15);
        _tracks.ForeColor = Color.FromArgb(203, 255, 220);
        _tracks.BorderStyle = BorderStyle.FixedSingle;
        _tracks.IntegralHeight = false;
        _tracks.SelectedIndexChanged += (_, _) => TrackSelectionChanged();

        _systemStatus.Dock = DockStyle.Bottom;
        _systemStatus.Height = controller.Definition.EffectiveInfraredSearchTrack != null ? 84 : 64;
        _systemStatus.Padding = new Padding(2, 8, 2, 0);
        _systemStatus.ForeColor = Color.FromArgb(167, 232, 190);

        _actionStatus.Dock = DockStyle.Bottom;
        _actionStatus.Height = 28;
        _actionStatus.ForeColor = Color.FromArgb(255, 220, 136);

        _commandPanel.Dock = DockStyle.Bottom;
        _commandPanel.Height = controller.Definition.EffectiveInfraredSearchTrack != null ? 146 : 112;
        _commandPanel.Padding = new Padding(0, 5, 0, 3);
        _commandPanel.FlowDirection = FlowDirection.LeftToRight;
        _commandPanel.BackColor = Color.FromArgb(12, 30, 27);
        _lockTarget.Text = "锁定手动目标";
        _lockTarget.Click += (_, _) => LockManualTarget();
        _fire.Text = "发射一枚";
        _fire.Click += (_, _) => FireAtSelectedContact();
        _radarMode.DropDownStyle = ComboBoxStyle.DropDownList;
        _radarMode.Width = 150;
        _radarMode.Items.AddRange(Enum.GetValues<RadarOperatingMode>().Select(mode => new RadarModeRow(mode)).ToArray());
        _applyRadarMode.Text = "应用扫描模式";
        _applyRadarMode.Click += (_, _) => ApplyRadarMode();
        var automatic = Button("自动交战", (_, _) =>
        {
            _world.SetAutomatic(_controller, true);
            _actionStatus.Text = "已切换为自动交战。";
            RefreshTracks();
        });
        var clear = Button("解除锁定", (_, _) =>
        {
            _controller.AutoControl = false;
            _controller.ManualTargetId = null;
            _actionStatus.Text = "已解除手动锁定，系统保持手动模式。";
            RefreshTracks();
        });
        _commandPanel.Controls.Add(_lockTarget);
        _commandPanel.Controls.Add(_fire);
        _commandPanel.Controls.Add(new Label { Text = "模式：", AutoSize = true, Padding = new Padding(4, 7, 0, 0), ForeColor = Color.FromArgb(193, 255, 211) });
        _commandPanel.Controls.Add(_radarMode);
        _commandPanel.Controls.Add(_applyRadarMode);
        _commandPanel.Controls.Add(automatic);
        _commandPanel.Controls.Add(clear);
        if (_controller.Definition.EffectiveInfraredSearchTrack != null)
            _commandPanel.Controls.Add(Button("传感器模式", (_, _) =>
            {
                var next = _controller.SensorSelectionPolicy == SensorSelectionPolicy.Adaptive
                    ? SensorSelectionPolicy.PassiveIrst : _controller.SensorSelectionPolicy == SensorSelectionPolicy.PassiveIrst
                    ? (_controller.Definition.HasControllableRadarEmissionCapabilityFor(_controller.DetectionKm) ? SensorSelectionPolicy.Manual : SensorSelectionPolicy.Adaptive) : SensorSelectionPolicy.Adaptive;
                _actionStatus.Text = _world.SetSensorSelectionPolicy(_controller, next, out var reason)
                    ? (_controller.IsPassiveSensorOnly ? "IRST · 雷达静默" : "IRST + 雷达") : reason;
                RefreshTracks();
            }));

        right.Controls.Add(_tracks);
        right.Controls.Add(trackLabel);
        right.Controls.Add(_systemStatus);
        right.Controls.Add(_actionStatus);
        right.Controls.Add(_commandPanel);
        split.Panel2.Controls.Add(right);

        Controls.Add(split);
        Controls.Add(heading);
        _refreshTimer.Tick += (_, _) => RefreshTracks();
        _refreshTimer.Start();
        FormClosed += (_, _) => _refreshTimer.Dispose();
        RefreshTracks();
    }

    private void RefreshTracks()
    {
        if (!_controller.IsAlive || !_world.Units.Contains(_controller))
        {
            DeactivateForUnavailableController();
            return;
        }

        var selectedKey = (_tracks.SelectedItem as ContactRow)?.Contact.Key ?? _scope.SelectedKey;
        _contacts = _world.GetRadarContacts(_controller);
        _tracks.BeginUpdate();
        _tracks.Items.Clear();
        foreach (var contact in _contacts)
        {
            _tracks.Items.Add(new ContactRow(contact));
        }
        _tracks.EndUpdate();
        var selected = _tracks.Items.Cast<ContactRow>().FirstOrDefault(row => row.Contact.Key == selectedKey);
        _tracks.SelectedItem = selected;
        _scope.Controller = _controller;
        _scope.Contacts = _contacts;
        _scope.SelectedKey = selected?.Contact.Key ?? selectedKey;

        var ammunition = _controller.Loadout.Count == 0
            ? "无武器"
            : string.Join("；", _controller.Loadout.Select(mounted => $"{mounted.Definition.Name} {mounted.RemainingCount}/{mounted.InitialCount}"));
        var currentMode = _radarMode.Items.Cast<RadarModeRow>().FirstOrDefault(row => row.Mode == _controller.RadarOperatingMode);
        _radarMode.SelectedItem = currentMode;
        _radarMode.Enabled = _controller.RadarEmissionEnabled && _controller.Definition.EffectiveRadarFunctions != RadarFunction.None;
        _applyRadarMode.Enabled = _radarMode.Enabled;
        _systemStatus.Text = $"{_controller.Label}\n控制：{(_controller.AutoControl ? "自动" : "手动")}  |  雷达：{SimulationWorld.DescribeRadarScanMechanism(_controller.Definition.RadarScanMechanism)} / {SimulationWorld.DescribeRadarOperatingMode(_controller.RadarOperatingMode)}  |  冷却：{_controller.CooldownSeconds:0.0} 秒  |  航迹：{_contacts.Count}\n弹药：{ammunition}";
        if (_controller.Definition.EffectiveInfraredSearchTrack != null)
            _systemStatus.Text = (_controller.IsPassiveSensorOnly ? "IRST · 雷达静默" : "传感器：" + (_controller.SensorSelectionPolicy == SensorSelectionPolicy.Adaptive ? "自动" : _controller.SensorSelectionPolicy == SensorSelectionPolicy.PassiveIrst ? "IRST" : "手动")) + "\n" + _systemStatus.Text;
        _lockTarget.Enabled = selected is not null && selected.Contact.UnitId.HasValue;
        _fire.Enabled = selected is not null && _controller.CooldownSeconds <= .05;
    }

    private void DeactivateForUnavailableController()
    {
        _refreshTimer.Stop();
        _contacts = Array.Empty<RadarContact>();
        _tracks.BeginUpdate();
        _tracks.Items.Clear();
        _tracks.EndUpdate();
        _scope.Controller = null;
        _scope.Contacts = _contacts;
        _scope.SelectedKey = null;
        _scope.Enabled = false;
        _tracks.Enabled = false;
        _radarMode.Enabled = false;
        _commandPanel.Enabled = false;
        _systemStatus.Text = "该防空系统已不可用。";
        _actionStatus.Text = "控制单位已被摧毁或移出战场；请关闭此窗口。";
        _scope.Invalidate();
    }

    private void SelectContact(string key)
    {
        var row = _tracks.Items.Cast<ContactRow>().FirstOrDefault(candidate => candidate.Contact.Key == key);
        if (row is not null)
        {
            _tracks.SelectedItem = row;
        }
    }

    private void TrackSelectionChanged()
    {
        _scope.SelectedKey = (_tracks.SelectedItem as ContactRow)?.Contact.Key;
        _scope.Invalidate();
    }

    private void LockManualTarget()
    {
        if (_tracks.SelectedItem is not ContactRow { Contact.UnitId: int targetId } row || _world.GetUnit(targetId) is not Unit target)
        {
            _actionStatus.Text = "请选择已发现的敌方单位航迹。";
            return;
        }

        _world.SetAutomatic(_controller, false);
        if (_world.SetManualTarget(_controller, target, out var reason))
        {
            _actionStatus.Text = $"已锁定：{row.Contact.Label}";
        }
        else
        {
            _actionStatus.Text = reason;
        }
        RefreshTracks();
    }

    private void FireAtSelectedContact()
    {
        if (_tracks.SelectedItem is not ContactRow row)
        {
            _actionStatus.Text = "请先选择雷达航迹。";
            return;
        }

        bool fired;
        string reason;
        if (row.Contact.UnitId is int unitId && _world.GetUnit(unitId) is Unit target)
        {
            fired = _world.CommandFire(_controller, target, out reason);
        }
        else if (row.Contact.ProjectileId is int projectileId && _world.Projectiles.FirstOrDefault(projectile => projectile.Id == projectileId && projectile.IsAlive) is Projectile incoming)
        {
            fired = _world.CommandIntercept(_controller, incoming, out reason);
        }
        else
        {
            fired = false;
            reason = "该航迹已丢失。";
        }

        _actionStatus.Text = fired ? $"已发射：{row.Contact.Label}" : reason;
        RefreshTracks();
    }

    private void ApplyRadarMode()
    {
        if (_radarMode.SelectedItem is not RadarModeRow row)
        {
            _actionStatus.Text = "请选择雷达工作模式。";
            return;
        }

        if (_world.SetRadarOperatingMode(_controller, row.Mode, out var reason))
        {
            _actionStatus.Text = $"已切换：{row}";
        }
        else
        {
            _actionStatus.Text = reason;
        }
        RefreshTracks();
    }

    private static Button Button(string text, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(8, 3, 8, 3),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 83, 67),
            ForeColor = Color.White,
            Margin = new Padding(2)
        };
        button.Click += click;
        return button;
    }

    private sealed record ContactRow(RadarContact Contact)
    {
        public override string ToString()
        {
            var type = Contact.IsInfraredSearchTrack ? "IRST" : Contact.IsBallistic ? "弹道" : "目标";
            var displayDistanceKm = Contact.DisplayDistanceKm;
            var distanceText = !Contact.HasPreciseRange || !double.IsFinite(displayDistanceKm) || displayDistanceKm <= SimulationWorld.MinimumSimulationDistanceKm
                ? "未知距离"
                : (Contact.IsDisplayDistancePredicted ? "≈" : string.Empty) + SimulationWorld.FormatDistance(displayDistanceKm);
            var altitudeText = Contact.HasPrecisePosition && double.IsFinite(Contact.AltitudeKm)
                ? SimulationWorld.FormatDistance(Contact.AltitudeKm)
                : "未知高度";
            return $"{type} · {Contact.Label}\n{distanceText} · 方位 {Contact.BearingDegrees:0.0}° · 高度 {altitudeText}";
        }
    }

    private sealed record RadarModeRow(RadarOperatingMode Mode)
    {
        public override string ToString() => SimulationWorld.DescribeRadarOperatingMode(Mode);
    }
}

public sealed class RadarScopeControl : Control
{
    private Unit? _controller;
    private SimulationWorld? _world;
    private IReadOnlyList<RadarContact> _contacts = [];
    private string? _selectedKey;

    public RadarScopeControl()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(3, 19, 15);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Unit? Controller
    {
        get => _controller;
        set { _controller = value; Invalidate(); }
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal SimulationWorld? World
    {
        get => _world;
        set { _world = value; Invalidate(); }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<RadarContact> Contacts
    {
        get => _contacts;
        set { _contacts = value; Invalidate(); }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? SelectedKey
    {
        get => _selectedKey;
        set { _selectedKey = value; Invalidate(); }
    }

    public event Action<string>? ContactSelected;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(BackColor);
        if (_controller is null)
        {
            return;
        }

        var radius = Math.Max(65f, Math.Min(ClientSize.Width, ClientSize.Height) / 2f - 40f);
        var center = new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f);
        var maximumRange = Math.Max(1, Math.Max(_controller.DetectionKm,
            _contacts.Where(contact => contact.HasPreciseRange && double.IsFinite(contact.DisplayDistanceKm))
                .Select(contact => contact.DisplayDistanceKm).DefaultIfEmpty(0).Max()));
        using var grid = new Pen(Color.FromArgb(92, 93, 235, 153), 1);
        using var brightGrid = new Pen(Color.FromArgb(145, 125, 255, 176), 1.3f);
        using var text = new SolidBrush(Color.FromArgb(178, 183, 255, 199));
        using var font = new Font("Consolas", 8.5f);
        for (var ring = 1; ring <= 4; ring++)
        {
            var ringRadius = radius * ring / 4f;
            graphics.DrawEllipse(grid, center.X - ringRadius, center.Y - ringRadius, ringRadius * 2, ringRadius * 2);
        }
        graphics.DrawLine(brightGrid, center.X - radius, center.Y, center.X + radius, center.Y);
        graphics.DrawLine(brightGrid, center.X, center.Y - radius, center.X, center.Y + radius);
        graphics.DrawString($"标尺 {maximumRange:0} km", font, text, 10, 10);
        graphics.DrawString("N", font, text, center.X - 4, center.Y - radius - 18);
        graphics.DrawString("E", font, text, center.X + radius + 7, center.Y - 5);
        graphics.DrawString("S", font, text, center.X - 4, center.Y + radius + 5);
        graphics.DrawString("W", font, text, center.X - radius - 17, center.Y - 5);

        // 锁定线只由核心锁定状态驱动；SelectedKey 仍只表示选择圈。
        // 这样目标丢失/锁定解除后不会留下 UI 自己维护的“幽灵锁线”。
        if (_controller.RadarLockStage == RadarLockStage.Locked
            && _controller.RadarLockTargetId is int lockedTargetId)
        {
            RadarContact? lockedContact = null;
            foreach (var contact in _contacts)
            {
                if (contact.UnitId == lockedTargetId)
                {
                    lockedContact = contact;
                    break;
                }
            }
            if (lockedContact.HasValue && lockedContact.Value.HasPrecisePosition)
            {
                var lockedPoint = ToScreen(lockedContact.Value, center, radius, maximumRange);
                using var lockPen = new Pen(Color.FromArgb(220, 255, 214, 72), 1.8f);
                graphics.DrawLine(lockPen, center, lockedPoint);
            }
        }

        foreach (var contact in _contacts)
        {
            var point = ToScreen(contact, center, radius, maximumRange);
            var color = contact.IsDataLinkTrack
                ? Color.FromArgb(96, 220, 255)
                : contact.IsBallistic ? Color.Gold : Color.FromArgb(255, 99, 113);
            using var brush = new SolidBrush(color);
            using var pen = new Pen(color, 1.4f);
            if (contact.IsDataLinkTrack)
            {
                // DataLink 是友方网络航迹，不是本机 Radar Contact；用三角符号
                // 保持与 Unity/Godot PPI 相同的来源区分。
                graphics.FillPolygon(brush, [new PointF(point.X, point.Y - 6), new PointF(point.X + 6, point.Y + 5), new PointF(point.X - 6, point.Y + 5)]);
            }
            else if (contact.IsBallistic)
            {
                graphics.FillPolygon(brush, [new PointF(point.X, point.Y - 5), new PointF(point.X + 5, point.Y), new PointF(point.X, point.Y + 5), new PointF(point.X - 5, point.Y)]);
            }
            else
            {
                graphics.FillEllipse(brush, point.X - 4, point.Y - 4, 8, 8);
            }
            if (contact.Key == _selectedKey)
            {
                using var selected = new Pen(Color.White, 1.5f);
                graphics.DrawEllipse(selected, point.X - 8, point.Y - 8, 16, 16);
            }
            var label = contact.IsDataLinkTrack
                ? $"D{contact.ProjectileId}"
                : contact.IsBallistic ? $"B{contact.ProjectileId}" : $"T{contact.UnitId}";
            graphics.DrawString(label, font, text, point.X + 6, point.Y + 3);
        }

        using var own = new SolidBrush(Color.FromArgb(154, 255, 184));
        graphics.FillEllipse(own, center.X - 5, center.Y - 5, 10, 10);
        graphics.DrawLine(brightGrid, center.X - 9, center.Y, center.X + 9, center.Y);
        graphics.DrawLine(brightGrid, center.X, center.Y - 9, center.X, center.Y + 9);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_controller is null)
        {
            return;
        }

        var radius = Math.Max(65f, Math.Min(ClientSize.Width, ClientSize.Height) / 2f - 40f);
        var center = new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f);
        var maximumRange = Math.Max(1, Math.Max(_controller.DetectionKm,
            _contacts.Where(contact => contact.HasPreciseRange && double.IsFinite(contact.DisplayDistanceKm))
                .Select(contact => contact.DisplayDistanceKm).DefaultIfEmpty(0).Max()));
        var nearest = _contacts
            .Select(contact => new { Contact = contact, Point = ToScreen(contact, center, radius, maximumRange) })
            .OrderBy(candidate => Math.Pow(candidate.Point.X - e.X, 2) + Math.Pow(candidate.Point.Y - e.Y, 2))
            .FirstOrDefault();
        if (nearest is not null && Math.Pow(nearest.Point.X - e.X, 2) + Math.Pow(nearest.Point.Y - e.Y, 2) <= 144)
        {
            SelectedKey = nearest.Contact.Key;
            ContactSelected?.Invoke(nearest.Contact.Key);
        }
    }

    private PointF ToScreen(RadarContact contact, PointF center, float radius, double maximumRange)
    {
        // Radar UI 本身不旋转。飞机控制台只把目标世界方位减去 ownship
        // heading 后投影到固定屏幕坐标；地面/舰载控制台保持北向参考。
        // 统一使用 bearing 而不是直接画世界 X/Y，避免飞机转弯时目标粘在
        // 世界坐标方位。NormalizeSigned 处理 0/360 wrap。
        var relativeBearing = NormalizeSignedBearing(
            contact.DisplayBearingDegrees - (_controller?.IsAirUnit == true ? _controller.HeadingDegrees : 0));
        var bearingRadians = (relativeBearing - 90) * Math.PI / 180d;
        if (contact.IsPassiveSensorContact || !contact.HasPrecisePosition)
        {
            // RWR/ESM and source-free local warning contacts supply at most a bearing.
            // Never use an unknown/NaN position as a 0 km coordinate; an outer-ring cue
            // communicates the warning without inventing a range measurement.
            var bearingRadius = radius * .92f;
            return new PointF(
                center.X + (float)Math.Cos(bearingRadians) * bearingRadius,
                center.Y + (float)Math.Sin(bearingRadians) * bearingRadius);
        }

        double displayRange;
        if (contact.HasPreciseRange && double.IsFinite(contact.DisplayDistanceKm))
        {
            displayRange = contact.DisplayDistanceKm;
        }
        else if (_world is not null && double.IsFinite(_controller!.AltitudeKm)
            && double.IsFinite(contact.AltitudeKm))
        {
            // Position is an authorized measurement, but range may not be. If the
            // range must be derived, use the same geodetic slant metric as the
            // simulation rather than treating projected map-km as ground-km.
            displayRange = _world.MeasureDistance3DKm(
                _controller.X, _controller.Y, _controller.AltitudeKm,
                contact.X, contact.Y, contact.AltitudeKm);
        }
        else
        {
            // Do not invent a range from map coordinates when the required world
            // metric or altitude sample is unavailable.
            var bearingRadius = radius * .92f;
            return new PointF(
                center.X + (float)Math.Cos(bearingRadians) * bearingRadius,
                center.Y + (float)Math.Sin(bearingRadians) * bearingRadius);
        }

        if (!double.IsFinite(displayRange) || displayRange < 0.0)
        {
            var bearingRadius = radius * .92f;
            return new PointF(
                center.X + (float)Math.Cos(bearingRadians) * bearingRadius,
                center.Y + (float)Math.Sin(bearingRadians) * bearingRadius);
        }
        var scale = (float)Math.Clamp(displayRange / Math.Max(1, maximumRange), 0, .96);
        return new PointF(
            center.X + (float)Math.Cos(bearingRadians) * radius * scale,
            center.Y + (float)Math.Sin(bearingRadians) * radius * scale);
    }

    private static double NormalizeSignedBearing(double degrees)
    {
        if (!double.IsFinite(degrees))
        {
            return 0;
        }

        var normalized = degrees % 360;
        return normalized > 180 ? normalized - 360
            : normalized <= -180 ? normalized + 360
            : normalized;
    }
}
