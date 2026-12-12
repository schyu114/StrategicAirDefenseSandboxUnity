using Godot;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// Circular plan-position indicator for the radar-control console. It is deliberately a display
/// of the simulation's existing tracks: the rotating beam is smoothed for readable local UI,
/// while track creation and loss remain governed by <see cref="SimulationWorld"/>.
/// </summary>
public sealed partial class RadarPpiDisplay : Control
{
    private static readonly Color Background = new(.006f, .035f, .025f, .98f);
    private static readonly Color Grid = new(.12f, .72f, .42f, .42f);
    private static readonly Color Sweep = new(.35f, 1.0f, .54f, .92f);
    private static readonly Color UnknownContact = new(.75f, 1.0f, .42f, 1.0f);
    private static readonly Color Selection = new(1.0f, .78f, .20f, 1.0f);

    private RadarScanPresentation? _scan;
    private IReadOnlyList<RadarContact> _contacts = [];
    private string? _selectedKey;
    private string? _lockedKey;
    private int? _controllerId;
    private bool _controllerIsAir;
    private double _controllerHeadingDegrees;
    private double _sweepEpochSeconds;
    private double _sweepStartBearingDegrees;
    private double _displayRangeKm;

    public event Action<string>? ContactSelected;

    public bool HasPresentation => _scan is not null && _controllerId is not null;
    public int ContactCount => _contacts.Count;
    public double DisplayRangeKm => _displayRangeKm;
    public string? SelectedContactKey => _selectedKey;
    public string? LockedContactKey => _lockedKey;

    // 只供同程序集的无界面 UI 回归使用：确认飞机控制台把世界方位转换到
    // ownship body frame，而不是旋转整个 PPI 容器。返回值是屏幕 PPI 方位。
    internal double DisplayBearingForSelfTest(double worldBearingDegrees)
        => ToPpiBearing(DisplayCoreBearing(worldBearingDegrees));

    public RadarPpiDisplay()
    {
        MouseFilter = Control.MouseFilterEnum.Stop;
        ClipContents = true;
        TooltipText = "圆形 PPI 雷达屏：距离环和旋转波束为可读化显示；单击光点可选择对应航迹。";
    }

    public void Present(Unit controller, RadarScanPresentation scan, IReadOnlyList<RadarContact> contacts, string? selectedKey)
    {
        var nextHeading = NormalizeBearing(controller.HeadingDegrees);
        var controllerChanged = _controllerId != controller.Id
            || _controllerIsAir != controller.IsAirUnit
            || Math.Abs(SignedBearing(nextHeading - _controllerHeadingDegrees)) > .01;
        _controllerId = controller.Id;
        _controllerIsAir = controller.IsAirUnit;
        _controllerHeadingDegrees = nextHeading;
        _scan = scan;
        _contacts = contacts.ToArray();
        _selectedKey = selectedKey is not null && _contacts.Any(contact => contact.Key == selectedKey) ? selectedKey : null;
        _lockedKey = null;
        if (controller.RadarLockStage == RadarLockStage.Locked && controller.RadarLockTargetId is int lockedTargetId)
        {
            foreach (var contact in _contacts)
            {
                if (contact.UnitId == lockedTargetId)
                {
                    _lockedKey = contact.Key;
                    break;
                }
            }
        }
        _displayRangeKm = ResolveDisplayRange(scan.DisplayRangeKm, _contacts);

        if (controllerChanged)
        {
            _sweepEpochSeconds = NowSeconds();
            _sweepStartBearingDegrees = ToPpiBearing(DisplayCoreBearing(scan.BeamBearingDegrees));
        }

        QueueRedraw();
    }

    public void SelectContact(string? key)
    {
        _selectedKey = key is not null && _contacts.Any(contact => contact.Key == key) ? key : null;
        QueueRedraw();
    }

    public void ClearPresentation()
    {
        _scan = null;
        _contacts = [];
        _selectedKey = null;
        _lockedKey = null;
        _controllerId = null;
        _controllerIsAir = false;
        _controllerHeadingDegrees = 0;
        _displayRangeKm = 0;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (Visible && HasPresentation)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var center = Size * .5f;
        var radius = Math.Max(26, Math.Min(Size.X, Size.Y) * .5f - 16);
        DrawRect(new Rect2(Vector2.Zero, Size), Background);
        DrawCircle(center, radius, new Color(.015f, .11f, .065f, .98f));
        DrawArc(center, radius, 0, Mathf.Tau, 96, Grid, 1.5f, true);

        DrawRangeRings(center, radius);
        DrawBearingTicks(center, radius);
        if (_scan is null)
        {
            return;
        }

        var sweepBearing = CurrentSweepBearingDegrees();
        DrawSweep(center, radius, sweepBearing);
        foreach (var contact in _contacts)
        {
            DrawContact(center, radius, sweepBearing, contact);
        }

        DrawCircle(center, 3, Sweep);
        DrawArc(center, 6, 0, Mathf.Tau, 18, Sweep, 1.2f, true);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton mouse || !mouse.Pressed || mouse.ButtonIndex != MouseButton.Left || _scan is null || _contacts.Count == 0)
        {
            return;
        }

        var center = Size * .5f;
        var radius = Math.Max(26, Math.Min(Size.X, Size.Y) * .5f - 16);
        RadarContact? closest = null;
        var closestDistance = 13f;
        foreach (var contact in _contacts)
        {
            var distance = mouse.Position.DistanceTo(ContactPosition(center, radius, contact));
            if (distance < closestDistance)
            {
                closest = contact;
                closestDistance = distance;
            }
        }

        if (closest is null)
        {
            return;
        }

        _selectedKey = closest.Value.Key;
        ContactSelected?.Invoke(closest.Value.Key);
        AcceptEvent();
        QueueRedraw();
    }

    private void DrawRangeRings(Vector2 center, float radius)
    {
        for (var ring = 1; ring <= 4; ring++)
        {
            var ringRadius = radius * ring / 4f;
            DrawArc(center, ringRadius, 0, Mathf.Tau, 80, new Color(Grid.R, Grid.G, Grid.B, ring == 4 ? .58f : .28f), 1, true);
            if (_displayRangeKm > 0)
            {
                var label = $"{_displayRangeKm * ring / 4:0}";
                DrawString(ThemeDB.FallbackFont, center + new Vector2(5, -ringRadius + 12), label, HorizontalAlignment.Left, -1, 10, new Color(.48f, .92f, .62f, .78f));
            }
        }
    }

    private void DrawBearingTicks(Vector2 center, float radius)
    {
        for (var bearing = 0; bearing < 360; bearing += 30)
        {
            var direction = DirectionForPpiBearing(bearing);
            var tickLength = bearing % 90 == 0 ? 12f : 6f;
            DrawLine(center + direction * (radius - tickLength), center + direction * radius, new Color(Grid.R, Grid.G, Grid.B, bearing % 90 == 0 ? .9f : .48f), bearing % 90 == 0 ? 1.5f : 1);
        }

        var topLabel = _controllerIsAir ? "F" : "N";
        var rightLabel = _controllerIsAir ? "R" : "E";
        var bottomLabel = _controllerIsAir ? "B" : "S";
        var leftLabel = _controllerIsAir ? "L" : "W";
        DrawString(ThemeDB.FallbackFont, center + new Vector2(0, -radius - 2), topLabel, HorizontalAlignment.Center, 18, 12, Sweep);
        DrawString(ThemeDB.FallbackFont, center + new Vector2(radius + 3, 5), rightLabel, HorizontalAlignment.Left, 18, 12, Sweep);
        DrawString(ThemeDB.FallbackFont, center + new Vector2(0, radius + 13), bottomLabel, HorizontalAlignment.Center, 18, 12, Sweep);
        DrawString(ThemeDB.FallbackFont, center + new Vector2(-radius - 18, 5), leftLabel, HorizontalAlignment.Left, 18, 12, Sweep);
    }

    private void DrawSweep(Vector2 center, float radius, double sweepBearing)
    {
        var beamWidth = Math.Clamp(_scan?.BeamWidthDegrees ?? 12, 6, 42);
        for (var segment = 12; segment >= 0; segment--)
        {
            var fraction = segment / 12.0;
            var tailBearing = sweepBearing - beamWidth * fraction;
            var alpha = (float)(.05 + (1 - fraction) * .42);
            DrawLine(center, center + DirectionForPpiBearing(tailBearing) * radius, new Color(Sweep.R, Sweep.G, Sweep.B, alpha), segment == 0 ? 2.2f : 1.1f, true);
        }
    }

    private void DrawContact(Vector2 center, float radius, double sweepBearing, RadarContact contact)
    {
        var point = ContactPosition(center, radius, contact);
		var contactBearing = ToPpiBearing(DisplayCoreBearing(contact.DisplayBearingDegrees));
        var sinceSweep = NormalizeBearing(sweepBearing - contactBearing);
        var phosphor = .16 + .84 * Math.Pow(1 - sinceSweep / 360.0, 1.65);
        var inBeam = Math.Abs(SignedBearing(sweepBearing - contactBearing)) <= Math.Max(3, (_scan?.BeamWidthDegrees ?? 12) / 2);
        var ageFade = 1 - .35 * Math.Clamp(contact.AgeSeconds / Math.Max(1, (_scan?.RotationPeriodSeconds ?? 3) * 8), 0, 1);
        var alpha = (float)Math.Clamp((inBeam ? 1.0 : phosphor) * ageFade, .16, 1.0);
        var color = ContactColor(contact);
        color = new Color(color.R, color.G, color.B, alpha);

        // Selection only marks a contact.  A genuine radar lock is a separate state:
        // draw the center-to-contact line only while the controller still reports the
        // same locked entity.  Present() recomputes _lockedKey every refresh, so a
        // broken/lost lock removes the line immediately instead of leaving stale UI.
        if (contact.Key == _lockedKey)
        {
            DrawLine(center, point, new Color(1.0f, .25f, .18f, .92f), 1.8f, true);
        }

        if (contact.IsBallistic)
        {
            var size = 4.5f;
            DrawLine(point + new Vector2(0, -size), point + new Vector2(size, 0), color, 1.5f, true);
            DrawLine(point + new Vector2(size, 0), point + new Vector2(0, size), color, 1.5f, true);
            DrawLine(point + new Vector2(0, size), point + new Vector2(-size, 0), color, 1.5f, true);
            DrawLine(point + new Vector2(-size, 0), point + new Vector2(0, -size), color, 1.5f, true);
        }
        else
        {
            DrawLine(point + new Vector2(-4, 0), point + new Vector2(4, 0), color, 1.5f, true);
            DrawLine(point + new Vector2(0, -4), point + new Vector2(0, 4), color, 1.5f, true);
        }

        if (!contact.IsIdentified)
        {
            DrawArc(point, 5.5f, 0, Mathf.Tau, 18, color, 1, true);
        }
        if (contact.Key == _selectedKey)
        {
            DrawArc(point, 9, 0, Mathf.Tau, 24, Selection, 1.8f, true);
        }
    }

    private Vector2 ContactPosition(Vector2 center, float radius, RadarContact contact)
    {
        // RWR/ESM-only contacts have bearing but deliberately no range/position.  Put
        // those cues on the outer bearing ring instead of treating the unknown value as
        // 0 km and drawing them at ownship.  Radar/DataLink contacts retain true scale.
		var scale = contact.IsPassiveSensorContact || !contact.HasPrecisePosition
			? .92f
			: (float)Math.Clamp(contact.DisplayDistanceKm / Math.Max(1, _displayRangeKm), 0, .96);
		return center + DirectionForPpiBearing(ToPpiBearing(DisplayCoreBearing(contact.DisplayBearingDegrees))) * radius * scale;
    }

    private double CurrentSweepBearingDegrees()
    {
        if (_scan is null)
        {
            return 0;
        }

        // The strategic simulation may run at ×30/×60. Keep the display sweep readable in wall-clock
        // time while using each radar's same public rotation period as its starting cadence.
        var displayPeriod = Math.Clamp(_scan.RotationPeriodSeconds, 1.5, 8.0);
        return NormalizeBearing(_sweepStartBearingDegrees + (NowSeconds() - _sweepEpochSeconds) * 360 / displayPeriod);
    }

    private static double ResolveDisplayRange(double nominalRangeKm, IReadOnlyList<RadarContact> contacts)
    {
		var farthestTrack = contacts
			.Where(contact => contact.HasPreciseRange && double.IsFinite(contact.DisplayDistanceKm))
			.Select(contact => contact.DisplayDistanceKm)
            .DefaultIfEmpty(0)
            .Max();
        var range = Math.Max(10, Math.Max(nominalRangeKm, farthestTrack));
        var step = range <= 100 ? 25 : range <= 400 ? 50 : 100;
        return Math.Ceiling(range / step) * step;
    }

    private static Color ContactColor(RadarContact contact)
    {
        if (contact.IsBallistic)
        {
            return new Color(1.0f, .56f, .22f, 1);
        }
        return contact.Faction switch
        {
            Faction.Defender => new Color(.32f, .86f, 1.0f, 1),
            Faction.Attacker => new Color(1.0f, .35f, .32f, 1),
            _ => UnknownContact
        };
    }

    private static Vector2 DirectionForPpiBearing(double bearingDegrees)
    {
        var radians = Mathf.DegToRad((float)bearingDegrees - 90);
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private double DisplayCoreBearing(double worldBearingDegrees)
        => _controllerIsAir
            ? NormalizeBearing(worldBearingDegrees - _controllerHeadingDegrees)
            : NormalizeBearing(worldBearingDegrees);

    private static double ToPpiBearing(double simulationBearingDegrees) => NormalizeBearing(simulationBearingDegrees + 90);
    private static double NowSeconds() => Time.GetTicksMsec() / 1000.0;
    private static double NormalizeBearing(double degrees) => (degrees % 360 + 360) % 360;

    private static double SignedBearing(double degrees)
    {
        var normalized = NormalizeBearing(degrees);
        return normalized > 180 ? normalized - 360 : normalized;
    }
}
