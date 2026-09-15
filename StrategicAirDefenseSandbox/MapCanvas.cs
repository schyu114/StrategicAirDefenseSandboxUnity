using System.Drawing.Drawing2D;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// 战略地图画布。按 APP-6D / MIL-STD-2525D 的受限符号集绘制单位、航向与导弹航迹。
/// </summary>
public sealed class MapCanvas : Control
{
    // MIL-STD-2525D / APP-6D published frame artwork uses light blue for friendly
    // and light red for hostile identities. Keep those semantic colours stable
    // instead of treating the blue/red team palette as arbitrary decoration.
    private static readonly Color DefenderColor = Color.FromArgb(128, 224, 255);
    private static readonly Color AttackerColor = Color.FromArgb(255, 128, 128);
    private Size _viewportSize = new(900, 600);
    private float _fitScale = 1;
    private float _zoom = 1;

    public MapCanvas()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(11, 20, 33);
        Cursor = Cursors.Cross;
        TabStop = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public required SimulationWorld World { get; init; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Unit? SelectedUnit { get; set; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Unit? HoveredUnit { get; private set; }

    public float Zoom => _zoom;
    public event Action<MouseButtons, PointF>? WorldMouseDown;
    public event Action<Unit?>? HoveredUnitChanged;
    public event Action<int>? ZoomRequested;

    public void SetViewportSize(Size viewportSize)
    {
        _viewportSize = new Size(Math.Max(1, viewportSize.Width), Math.Max(1, viewportSize.Height));
        ResizeForView();
    }

    public void SetZoom(float zoom)
    {
        _zoom = Math.Clamp(zoom, 1f, 4f);
        ResizeForView();
    }

    public void FitToViewport() => SetZoom(1);

    public PointF ToWorld(Point point)
    {
        var origin = MapOrigin;
        return new PointF(
            (float)Math.Clamp((point.X - origin.X) / PixelsPerKm, 0, World.MapWidthKm),
            (float)Math.Clamp((point.Y - origin.Y) / PixelsPerKm, 0, World.MapHeightKm));
    }

    public Unit? HitTest(PointF worldPoint)
    {
        var radius = 16 / Math.Max(0.01, PixelsPerKm);
        return World.Units
            .Where(unit => unit.IsAlive && World.IsUnitVisibleToPlayer(unit))
            .OrderBy(unit => SimulationWorld.Distance(unit.X, unit.Y, worldPoint.X, worldPoint.Y))
            .FirstOrDefault(unit => SimulationWorld.Distance(unit.X, unit.Y, worldPoint.X, worldPoint.Y) <= radius);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (MapBounds.Contains(e.Location))
        {
            WorldMouseDown?.Invoke(e.Button, ToWorld(e.Location));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hover = MapBounds.Contains(e.Location) ? HitTest(ToWorld(e.Location)) : null;
        if (hover?.Id != HoveredUnit?.Id)
        {
            HoveredUnit = hover;
            HoveredUnitChanged?.Invoke(hover);
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (HoveredUnit is not null)
        {
            HoveredUnit = null;
            HoveredUnitChanged?.Invoke(null);
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ZoomRequested?.Invoke(e.Delta > 0 ? 25 : -25);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.Clear(BackColor);

        DrawTerrain(graphics);
        DrawGrid(graphics);
        DrawRangeRings(graphics);
        DrawProjectiles(graphics);
        DrawUnits(graphics);
        DrawLegend(graphics);
    }

    private float PixelsPerKm => Math.Max(0.01f, _fitScale * _zoom);
    private float MapPixelWidth => (float)(World.MapWidthKm * PixelsPerKm);
    private float MapPixelHeight => (float)(World.MapHeightKm * PixelsPerKm);
    private PointF MapOrigin => new((ClientSize.Width - MapPixelWidth) / 2, (ClientSize.Height - MapPixelHeight) / 2);
    private RectangleF MapBounds => new(MapOrigin.X, MapOrigin.Y, MapPixelWidth, MapPixelHeight);

    private void ResizeForView()
    {
        _fitScale = Math.Max(0.05f, Math.Min(
            _viewportSize.Width / (float)World.MapWidthKm,
            _viewportSize.Height / (float)World.MapHeightKm));
        var desired = new Size(
            Math.Max(_viewportSize.Width, (int)Math.Ceiling(World.MapWidthKm * _fitScale * _zoom)),
            Math.Max(_viewportSize.Height, (int)Math.Ceiling(World.MapHeightKm * _fitScale * _zoom)));
        Size = desired;
        Invalidate();
    }

    private PointF ToScreen(double x, double y)
    {
        var origin = MapOrigin;
        return new PointF(origin.X + (float)(x * PixelsPerKm), origin.Y + (float)(y * PixelsPerKm));
    }

    private void DrawTerrain(Graphics graphics)
    {
        var bounds = MapBounds;
        using var mapBrush = new SolidBrush(Color.FromArgb(12, 27, 42));
        using var defenderZone = new SolidBrush(Color.FromArgb(22, DefenderColor));
        using var attackerZone = new SolidBrush(Color.FromArgb(22, AttackerColor));
        using var outline = new Pen(Color.FromArgb(140, 175, 200, 218), 1);
        graphics.FillRectangle(mapBrush, bounds);
        graphics.FillRectangle(defenderZone, bounds.X, bounds.Y, bounds.Width / 2, bounds.Height);
        graphics.FillRectangle(attackerZone, bounds.X + bounds.Width / 2, bounds.Y, bounds.Width / 2, bounds.Height);
        graphics.DrawRectangle(outline, bounds.X, bounds.Y, bounds.Width, bounds.Height);
        using var centerLine = new Pen(Color.FromArgb(80, 190, 200, 210), 1) { DashStyle = DashStyle.Dash };
        graphics.DrawLine(centerLine, bounds.X + bounds.Width / 2, bounds.Y, bounds.X + bounds.Width / 2, bounds.Bottom);
    }

    private void DrawGrid(Graphics graphics)
    {
        var step = World.MapWidthKm <= 800 ? 50 : World.MapWidthKm <= 1800 ? 100 : 200;
        var bounds = MapBounds;
        using var gridPen = new Pen(Color.FromArgb(34, 178, 200, 220), 1);
        using var gridFont = new Font("Microsoft YaHei UI", 8);
        using var gridBrush = new SolidBrush(Color.FromArgb(115, 190, 214, 226));
        for (var km = 0d; km <= World.MapWidthKm; km += step)
        {
            var x = ToScreen(km, 0).X;
            graphics.DrawLine(gridPen, x, bounds.Y, x, bounds.Bottom);
            if (km < World.MapWidthKm)
            {
                graphics.DrawString($"{km:0} km", gridFont, gridBrush, x + 3, bounds.Y + 3);
            }
        }

        for (var km = 0d; km <= World.MapHeightKm; km += step)
        {
            var y = ToScreen(0, km).Y;
            graphics.DrawLine(gridPen, bounds.X, y, bounds.Right, y);
            if (km < World.MapHeightKm)
            {
                graphics.DrawString($"{km:0} km", gridFont, gridBrush, bounds.X + 3, y + 3);
            }
        }
    }

    private void DrawRangeRings(Graphics graphics)
    {
        if (SelectedUnit is not { IsAlive: true } selected)
        {
            return;
        }

        var center = ToScreen(selected.X, selected.Y);
        var sensorRadius = (float)(selected.DetectionKm * PixelsPerKm);
        if (sensorRadius > 2)
        {
            using var sensorPen = new Pen(Color.FromArgb(112, 102, 225, 186), 1.5f) { DashStyle = DashStyle.Dot };
            graphics.DrawEllipse(sensorPen, center.X - sensorRadius, center.Y - sensorRadius, sensorRadius * 2, sensorRadius * 2);
        }

        var weaponRange = selected.Loadout.Where(mounted => mounted.RemainingCount > 0).Select(mounted => mounted.Definition.RangeKm).DefaultIfEmpty(0).Max();
        var weaponRadius = (float)(weaponRange * PixelsPerKm);
        if (weaponRadius > 2)
        {
            using var weaponPen = new Pen(Color.FromArgb(150, 255, 215, 80), 1.8f) { DashStyle = DashStyle.Dash };
            graphics.DrawEllipse(weaponPen, center.X - weaponRadius, center.Y - weaponRadius, weaponRadius * 2, weaponRadius * 2);
        }

        var ewRadius = (float)(selected.ElectronicWarfareRadiusKm * PixelsPerKm);
        if (ewRadius > 2)
        {
            using var ewPen = new Pen(Color.FromArgb(155, 204, 117, 255), 1.6f) { DashStyle = DashStyle.DashDot };
            graphics.DrawEllipse(ewPen, center.X - ewRadius, center.Y - ewRadius, ewRadius * 2, ewRadius * 2);
        }
    }

    private void DrawProjectiles(Graphics graphics)
    {
        foreach (var projectile in World.Projectiles.Where(projectile => projectile.IsAlive && World.IsProjectileVisibleToPlayer(projectile)))
        {
            var color = projectile.Weapon.Role == WeaponRole.Ballistic
                ? Color.Gold
                : projectile.Faction == Faction.Defender ? DefenderColor : AttackerColor;
            using var pathPen = new Pen(Color.FromArgb(165, color), projectile.Weapon.Role == WeaponRole.Ballistic ? 2.2f : 1.5f);
            if (projectile.Weapon.Role == WeaponRole.Ballistic)
            {
                pathPen.DashStyle = DashStyle.Dash;
            }

            if (projectile.Trail.Count > 1)
            {
                var path = projectile.Trail.Select(point => ToScreen(point.X, point.Y)).ToArray();
                graphics.DrawLines(pathPen, path);
            }

            var point = ToScreen(projectile.X, projectile.Y);
            DrawProjectileMarker(graphics, projectile, point, color);
        }
    }

    private void DrawUnits(Graphics graphics)
    {
        foreach (var unit in World.Units.Where(unit => unit.IsAlive && World.IsUnitVisibleToPlayer(unit)))
        {
            var point = ToScreen(unit.X, unit.Y);
            var color = unit.Faction == Faction.Defender ? DefenderColor : AttackerColor;
            var isSelected = SelectedUnit?.Id == unit.Id;
            DrawNatoSymbol(graphics, unit, point, color, isSelected);
            DrawHealthBar(graphics, unit, point, color);

            // 地图名称仅在真正悬停到单位上时出现，选中不会强制显示名称。
            if (HoveredUnit?.Id == unit.Id)
            {
                DrawHoverName(graphics, unit, point, color);
            }
        }
    }

    private static void DrawHealthBar(Graphics graphics, Unit unit, PointF point, Color color)
    {
        const float width = 26;
        var ratio = (float)Math.Clamp(unit.HitPoints / Math.Max(1, unit.MaxHitPoints), 0, 1);
        using var empty = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
        using var full = new SolidBrush(Color.FromArgb(230, color));
        graphics.FillRectangle(empty, point.X - width / 2, point.Y + 15, width, 3);
        graphics.FillRectangle(full, point.X - width / 2, point.Y + 15, width * ratio, 3);
    }

    private static void DrawNatoSymbol(Graphics graphics, Unit unit, PointF point, Color color, bool isSelected)
    {
        var symbol = NatoSymbology.ForUnit(unit);
        using var fill = new SolidBrush(Color.FromArgb(218, color));
        using var frame = new Pen(isSelected ? Color.White : Color.Black, isSelected ? 2.4f : 1.65f);
        using var glyph = new SolidBrush(isSelected ? Color.White : Color.Black);
        using var glyphPen = new Pen(isSelected ? Color.White : Color.Black, isSelected ? 2.0f : 1.45f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        if (isSelected)
        {
            using var selection = new Pen(Color.FromArgb(220, Color.White), 1.2f) { DashStyle = DashStyle.Dot };
            graphics.DrawEllipse(selection, point.X - 21, point.Y - 18, 42, 36);
        }

        DrawNatoFrame(graphics, point, unit.Faction, symbol.Frame, fill, frame);
        DrawNatoFunctionGlyph(graphics, symbol.Graphic, point, glyph, glyphPen);
        if (unit.IsAirUnit)
        {
            DrawDirectionIndicator(graphics, point, unit.HeadingDegrees, glyphPen);
        }
    }

    /// <summary>
    /// 重现公开 2525D / APP-6D 组件的基本框架几何：陆军单位为矩形/菱形，
    /// 陆上装备为圆形/菱形，空中实体为弧形/屋顶形的无底边框。
    /// </summary>
    private static void DrawNatoFrame(Graphics graphics, PointF point, Faction faction, NatoFrameKind frameKind, Brush fill, Pen frame)
    {
        switch (frameKind)
        {
            case NatoFrameKind.LandUnit:
                if (faction == Faction.Defender)
                {
                    var rect = new RectangleF(point.X - 16, point.Y - 11, 32, 22);
                    graphics.FillRectangle(fill, rect);
                    graphics.DrawRectangle(frame, rect.X, rect.Y, rect.Width, rect.Height);
                }
                else
                {
                    DrawHostileDiamond(graphics, point, fill, frame);
                }
                break;
            case NatoFrameKind.LandEquipment:
                if (faction == Faction.Defender)
                {
                    var circle = new RectangleF(point.X - 14, point.Y - 14, 28, 28);
                    graphics.FillEllipse(fill, circle);
                    graphics.DrawEllipse(frame, circle);
                }
                else
                {
                    DrawHostileDiamond(graphics, point, fill, frame);
                }
                break;
            case NatoFrameKind.Air:
                DrawAirFrame(graphics, point, faction, fill, frame);
                break;
        }
    }

    private static void DrawHostileDiamond(Graphics graphics, PointF point, Brush fill, Pen frame)
    {
        var diamond = new[]
        {
            new PointF(point.X, point.Y - 15),
            new PointF(point.X + 18, point.Y),
            new PointF(point.X, point.Y + 15),
            new PointF(point.X - 18, point.Y)
        };
        graphics.FillPolygon(fill, diamond);
        graphics.DrawPolygon(frame, diamond);
    }

    private static void DrawAirFrame(Graphics graphics, PointF point, Faction faction, Brush fill, Pen frame)
    {
        if (faction == Faction.Defender)
        {
            // The friendly air frame is the published open-bottom arc. Filling the
            // closed helper path provides the reference light-blue interior without
            // adding a bottom border.
            var arcBounds = new RectangleF(point.X - 16, point.Y - 14, 32, 50);
            using var fillPath = new GraphicsPath();
            fillPath.AddArc(arcBounds, 180, 180);
            fillPath.AddLine(point.X + 16, point.Y + 11, point.X - 16, point.Y + 11);
            fillPath.CloseFigure();
            graphics.FillPath(fill, fillPath);
            graphics.DrawArc(frame, arcBounds, 180, 180);
            return;
        }

        // The hostile air frame is a roof/chevron with vertical sides and no lower line.
        var points = new[]
        {
            new PointF(point.X - 16, point.Y + 11),
            new PointF(point.X - 16, point.Y - 5),
            new PointF(point.X, point.Y - 15),
            new PointF(point.X + 16, point.Y - 5),
            new PointF(point.X + 16, point.Y + 11)
        };
        using var hostileFillPath = new GraphicsPath();
        hostileFillPath.AddLines(points);
        hostileFillPath.AddLine(points[^1], points[0]);
        hostileFillPath.CloseFigure();
        graphics.FillPath(fill, hostileFillPath);
        graphics.DrawLines(frame, points);
    }

    private static void DrawNatoFunctionGlyph(Graphics graphics, NatoGraphicKind graphic, PointF point, Brush glyph, Pen pen)
    {
        switch (graphic)
        {
            case NatoGraphicKind.CommandAndControl:
                DrawCenteredText(graphics, "C2", point, glyph, 8.4f, FontStyle.Bold);
                break;
            case NatoGraphicKind.AirDefenseMissileLauncher:
                DrawAirDefenseMissileLauncher(graphics, point, pen);
                break;
            case NatoGraphicKind.AirDefenseGun:
                DrawAirDefenseGun(graphics, point, pen);
                break;
            case NatoGraphicKind.Radar:
                DrawRadarGlyph(graphics, point, pen);
                break;
            case NatoGraphicKind.ElectronicWarfare:
                DrawElectronicWarfareGlyph(graphics, point, glyph, pen);
                break;
            case NatoGraphicKind.SurfaceToSurfaceMissileLauncher:
                DrawSurfaceToSurfaceLauncher(graphics, point, pen);
                break;
            case NatoGraphicKind.FixedWingAttack:
                DrawCenteredText(graphics, "A", point, glyph, 12f, FontStyle.Regular);
                break;
            case NatoGraphicKind.FixedWingFighter:
                DrawCenteredText(graphics, "F", point, glyph, 12f, FontStyle.Regular);
                break;
            case NatoGraphicKind.FixedWingFighterBomber:
                DrawCenteredText(graphics, "F/B", point, glyph, 8.2f, FontStyle.Regular);
                break;
            case NatoGraphicKind.RotaryWing:
                DrawRotaryWingGlyph(graphics, point, glyph, pen);
                break;
            case NatoGraphicKind.AirMissile:
            case NatoGraphicKind.BallisticMissile:
                DrawMissileGlyph(graphics, point, glyph, pen, graphic == NatoGraphicKind.BallisticMissile);
                break;
            default:
                DrawCenteredText(graphics, "?", point, glyph, 11f, FontStyle.Bold);
                break;
        }
    }

    private static void DrawAirDefenseMissileLauncher(Graphics graphics, PointF point, Pen pen)
    {
        graphics.DrawArc(pen, point.X - 6, point.Y - 11, 12, 8, 180, 180);
        graphics.DrawLine(pen, point.X - 6, point.Y - 7, point.X - 6, point.Y + 9);
        graphics.DrawLine(pen, point.X + 6, point.Y - 7, point.X + 6, point.Y + 9);
        graphics.DrawLine(pen, point.X, point.Y - 12, point.X, point.Y + 7);
        graphics.DrawLine(pen, point.X - 6, point.Y + 4, point.X + 6, point.Y + 4);
        graphics.DrawArc(pen, point.X - 6, point.Y + 5, 12, 7, 180, 180);
    }

    private static void DrawAirDefenseGun(Graphics graphics, PointF point, Pen pen)
    {
        graphics.DrawLine(pen, point.X, point.Y - 12, point.X, point.Y + 9);
        graphics.DrawLine(pen, point.X - 7, point.Y - 5, point.X + 7, point.Y - 5);
        graphics.DrawLine(pen, point.X - 7, point.Y + 1, point.X + 7, point.Y + 1);
        graphics.DrawLine(pen, point.X - 7, point.Y + 7, point.X + 7, point.Y + 7);
        graphics.DrawArc(pen, point.X - 7, point.Y + 6, 14, 8, 180, 180);
    }

    private static void DrawRadarGlyph(Graphics graphics, PointF point, Pen pen)
    {
        // Component geometry follows the public 2525D radar artwork: an open
        // acquisition arc coupled to the characteristic angular sweep line.
        graphics.DrawArc(pen, point.X - 12, point.Y - 9, 19, 18, 155, 110);
        graphics.DrawLines(pen,
        [
            new PointF(point.X - 9, point.Y - 1),
            new PointF(point.X + 1, point.Y - 5),
            new PointF(point.X + 1, point.Y + 2),
            new PointF(point.X + 10, point.Y - 3)
        ]);
    }

    private static void DrawElectronicWarfareGlyph(Graphics graphics, PointF point, Brush glyph, Pen pen)
    {
        DrawCenteredText(graphics, "EW", new PointF(point.X, point.Y + 3), glyph, 8.4f, FontStyle.Bold);
        graphics.DrawArc(pen, point.X - 12, point.Y - 12, 9, 7, 180, 180);
        graphics.DrawArc(pen, point.X - 5, point.Y - 14, 10, 9, 180, 180);
        graphics.DrawArc(pen, point.X + 3, point.Y - 12, 9, 7, 180, 180);
    }

    private static void DrawSurfaceToSurfaceLauncher(Graphics graphics, PointF point, Pen pen)
    {
        graphics.DrawArc(pen, point.X - 8, point.Y - 11, 16, 8, 180, 180);
        graphics.DrawLine(pen, point.X - 8, point.Y - 7, point.X - 8, point.Y + 9);
        graphics.DrawLine(pen, point.X + 8, point.Y - 7, point.X + 8, point.Y + 9);
        graphics.DrawLine(pen, point.X, point.Y - 12, point.X, point.Y + 9);
        graphics.DrawLine(pen, point.X - 8, point.Y, point.X + 8, point.Y);
        graphics.DrawLine(pen, point.X - 8, point.Y + 6, point.X + 8, point.Y + 6);
    }

    private static void DrawRotaryWingGlyph(Graphics graphics, PointF point, Brush glyph, Pen pen)
    {
        var left = new[]
        {
            new PointF(point.X - 11, point.Y - 5),
            new PointF(point.X - 1, point.Y),
            new PointF(point.X - 11, point.Y + 5)
        };
        var right = new[]
        {
            new PointF(point.X + 11, point.Y - 5),
            new PointF(point.X + 1, point.Y),
            new PointF(point.X + 11, point.Y + 5)
        };
        graphics.FillPolygon(glyph, left);
        graphics.FillPolygon(glyph, right);
        graphics.DrawPolygon(pen, left);
        graphics.DrawPolygon(pen, right);
    }

    private static void DrawMissileGlyph(Graphics graphics, PointF point, Brush glyph, Pen pen, bool ballistic)
    {
        var shaft = ballistic ? 12f : 10f;
        graphics.DrawLine(pen, point.X, point.Y + shaft / 2, point.X, point.Y - shaft / 2);
        var head = new[]
        {
            new PointF(point.X, point.Y - shaft / 2 - 3),
            new PointF(point.X - 3, point.Y - shaft / 2 + 2),
            new PointF(point.X + 3, point.Y - shaft / 2 + 2)
        };
        graphics.FillPolygon(glyph, head);
        graphics.DrawPolygon(pen, head);
        if (ballistic)
        {
            graphics.DrawArc(pen, point.X - 7, point.Y + 1, 14, 8, 190, 160);
        }
    }

    private static void DrawDirectionIndicator(Graphics graphics, PointF point, double headingDegrees, Pen pen)
    {
        var radians = (headingDegrees - 90) * Math.PI / 180;
        var tip = Offset(point, 20, radians);
        var tail = Offset(point, 15, radians);
        using var directionPen = new Pen(Color.FromArgb(180, pen.Color), 1.1f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.ArrowAnchor
        };
        graphics.DrawLine(directionPen, tail, tip);
    }

    private static void DrawCenteredText(Graphics graphics, string value, PointF point, Brush brush, float size, FontStyle style)
    {
        using var font = new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Pixel);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawString(value, font, brush, point, format);
    }

    private static void DrawProjectileMarker(Graphics graphics, Projectile projectile, PointF point, Color color)
    {
        var symbol = NatoSymbology.ForProjectile(projectile);
        using var markerBrush = new SolidBrush(symbol?.Graphic == NatoGraphicKind.BallisticMissile ? Color.Gold : color);
        using var markerPen = new Pen(Color.Black, 1.1f);
        if (symbol is null)
        {
            graphics.FillEllipse(markerBrush, point.X - 2.5f, point.Y - 2.5f, 5, 5);
            return;
        }

        var direction = projectile.Trail.Count >= 2
            ? Math.Atan2(projectile.Trail[^1].Y - projectile.Trail[^2].Y, projectile.Trail[^1].X - projectile.Trail[^2].X)
            : -Math.PI / 2;
        var nose = Offset(point, 5.5f, direction);
        var left = Offset(point, 3.7f, direction + Math.PI * .76);
        var right = Offset(point, 3.7f, direction - Math.PI * .76);
        graphics.FillPolygon(markerBrush, [nose, left, right]);
        graphics.DrawPolygon(markerPen, [nose, left, right]);
        if (symbol.Graphic == NatoGraphicKind.BallisticMissile)
        {
            graphics.DrawArc(markerPen, point.X - 6, point.Y - 2, 12, 8, 190, 160);
        }
    }

    private void DrawHoverName(Graphics graphics, Unit unit, PointF point, Color color)
    {
        using var font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold);
        using var back = new SolidBrush(Color.FromArgb(225, 4, 10, 18));
        using var border = new Pen(Color.FromArgb(205, color), 1);
        using var text = new SolidBrush(Color.White);
        var symbol = NatoSymbology.ForUnit(unit);
        var value = $"{unit.Definition.Name}\nSIDC {symbol.Sidc}";
        var size = graphics.MeasureString(value, font);
        var x = Math.Min(MapBounds.Right - size.Width - 10, point.X + 19);
        var y = Math.Max(MapBounds.Top + 3, point.Y - size.Height - 15);
        var rect = new RectangleF(x, y, size.Width + 8, size.Height + 5);
        graphics.FillRectangle(back, rect);
        graphics.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);
        graphics.DrawString(value, font, text, rect.X + 4, rect.Y + 2);
    }

    private void DrawLegend(Graphics graphics)
    {
        var bounds = MapBounds;
        using var font = new Font("Microsoft YaHei UI", 9);
        using var brush = new SolidBrush(Color.FromArgb(220, 218, 231, 239));
        var fog = World.UsesFogOfWar
            ? $"{(World.PlayerFaction == Faction.Defender ? "蓝方" : "红方")}视角 · 仅己方/已探测目标"
            : "全图态势";
        var line1 = $"{(World.Mode == GameMode.Sandbox ? "沙盒" : "自由对抗")} · {World.MapWidthKm:0} × {World.MapHeightKm:0} km · 缩放 {Zoom:P0} · {fog}";
        var line2 = World.Outcome ?? (World.IsPaused ? "已暂停 · 名称仅在悬停时显示 · 点击地图后 WASD 移动视角" : $"模拟时间 {World.ElapsedSimulationSeconds / 60:F1} 分 · {World.Projectiles.Count} 枚在途导弹 · WASD 移动视角");
        graphics.DrawString(line1, font, brush, bounds.X + 8, bounds.Bottom - 39);
        graphics.DrawString(line2, font, brush, bounds.X + 8, bounds.Bottom - 21);
    }

    private static GraphicsPath RoundedRectangle(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static PointF Offset(PointF origin, float distance, double radians)
        => new(origin.X + (float)(Math.Cos(radians) * distance), origin.Y + (float)(Math.Sin(radians) * distance));
}
