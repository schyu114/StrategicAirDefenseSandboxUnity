using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace StrategicAirDefenseSandbox;

public enum RangeRingDisplayMode
{
	SelectedOnly,
	AllFriendly,
	None
}

public enum CoverageHeatmapMode
{
	None,
	AirDefenseFireDensity,
	RadarCoverageDensity
}

public sealed record DirectPowerRelationPresentation(Unit SourceUnit, Unit ConsumerUnit, UnitPowerStatus PowerStatus, PointF SourceScreenPoint, PointF ConsumerScreenPoint, Color LineColor, DashStyle LineDashStyle);

public sealed record TacticalBlastMarker(double WorldX, double WorldY, string Label, Color MarkerColor, DateTime CreatedAt, double DurationSeconds = 4.0);

public sealed record KillfeedEntry(string Attacker, string Victim, string Action, Color Color, DateTime CreatedAt, double DurationSeconds = 4.5);

public sealed class MapCanvas : Control
{
	private Size _viewportSize = new Size(900, 600);

	private float _fitScale = 1f;

	private float _zoom = 1f;

	private const int RangeRingSegmentCount = 48;

	private readonly List<(double XKm, double YKm)> _rangeRingPathScratch = new List<(double, double)>(49);

	private readonly List<DirectPowerRelationPresentation> _powerRelationsScratch = new List<DirectPowerRelationPresentation>();

	private Bitmap? _backgroundCacheBitmap;

	private bool _isBackgroundCacheDirty = true;

	private readonly List<TacticalBlastMarker> _blastMarkers = new List<TacticalBlastMarker>();

	private readonly List<KillfeedEntry> _killfeed = new List<KillfeedEntry>();

	private readonly Stopwatch _fpsStopwatch = Stopwatch.StartNew();

	private readonly Stopwatch _renderWatch = new Stopwatch();

	private int _framesSinceFpsMeasure;

	private double _lastFpsMeasureTime;

	private string? _hudBannerMessage;

	private int _hudBannerRemainingTicks;

	private bool _isBatchDragging;

	private BatchDragMode _batchDragMode;

	private Point _batchDragStartLocation = Point.Empty;

	private PointF _batchDragStartWorld = PointF.Empty;

	private bool _isBoxSelecting;

	private Point _boxSelectStart = Point.Empty;

	private int _cachedDefenderCount;

	private int _cachedAttackerCount;

	private readonly List<RectangleF> _miniDefenderRects = new List<RectangleF>(512);

	private readonly List<RectangleF> _miniAttackerRects = new List<RectangleF>(512);

	private readonly List<RectangleF> _miniSelectedRects = new List<RectangleF>(64);

	private readonly List<RectangleF> _lodDefenderRects = new List<RectangleF>(512);

	private readonly List<RectangleF> _lodAttackerRects = new List<RectangleF>(512);

	private Bitmap? _minimapOffscreenBitmap;

	private int _minimapFrameSkipCounter;

	private bool _minimapDirty = true;

	private RectangleF[] _miniDefenderCacheArray = new RectangleF[256];

	private RectangleF[] _miniAttackerCacheArray = new RectangleF[256];

	private RectangleF[] _miniSelectedCacheArray = new RectangleF[64];

	private PointF[] _trailPointBuffer = new PointF[256];

	private readonly List<(Unit From, Unit To, bool IsActive)> _networkLinksCache = new List<(Unit, Unit, bool)>(128);

	private readonly List<(Unit GuardUnit, Unit? EngagingTarget, double GuardRadiusKm)> _pointDefenseGuardsCache = new List<(Unit, Unit, double)>(64);

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool MinimapOffscreenCacheEnabled { get; set; } = true;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool ShowNetworkTopology { get; set; } = true;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool ShowRwrOverlay { get; set; } = true;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool ShowTerrainShadows { get; set; } = true;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool ShowKillZoneHeatmap { get; set; } = true;

	public void ToggleKillZoneCoverageHeatmap() => ShowKillZoneHeatmap = !ShowKillZoneHeatmap;

	private readonly List<(double BearingDegrees, RadarBand Band, double ThreatLevel)> _reusableRwrList = new(16);

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public required SimulationWorld World { get; init; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Unit? SelectedUnit { get; set; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Unit? HoveredUnit { get; private set; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Projectile? HoveredProjectile { get; private set; }

	public float Zoom => _zoom;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public int TargetFps { get; set; } = 60;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public float CurrentFps { get; private set; } = 60f;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public double LastFrameRenderMs { get; private set; } = 1.0;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public UnitDefinition? PendingDeploymentDefinition { get; set; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public AirDefenseBatteryTemplate? PendingDeploymentBatteryTemplate { get; set; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool ShowPowerConnectionsLayer { get; set; } = true;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public RangeRingDisplayMode RangeRingMode { get; set; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Faction PendingDeploymentFaction { get; set; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Point? CurrentMouseLocation { get; private set; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public PointF? CurrentMouseWorldPoint { get; private set; }

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IReadOnlyList<Unit> SelectedUnits { get; set; } = Array.Empty<Unit>();

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool ShowMinimap { get; set; } = true;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public CoverageHeatmapMode HeatmapMode { get; set; }

	private float PixelsPerKm => Math.Max(0.01f, _fitScale * _zoom);

	private float MapPixelWidth => (float)(World.MapWidthKm * (double)PixelsPerKm);

	private float MapPixelHeight => (float)(World.MapHeightKm * (double)PixelsPerKm);

	private PointF MapOrigin => new PointF(((float)ClientSize.Width - MapPixelWidth) / 2f, ((float)ClientSize.Height - MapPixelHeight) / 2f);

	private RectangleF MapBounds => new RectangleF(MapOrigin.X, MapOrigin.Y, MapPixelWidth, MapPixelHeight);

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool HierarchicalChunkCullingEnabled { get; set; } = true;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool ShowScorecard { get; set; }

	public event Action<MouseButtons, PointF>? WorldMouseDown;

	public event Action<Unit?>? HoveredUnitChanged;

	public event Action<int>? ZoomRequested;

	public event Action<UnitDefinition, Faction, IReadOnlyList<PointF>>? BatchDeploymentCommitted;

	public event Action<AirDefenseBatteryTemplate, Faction, PointF>? BatteryDeploymentCommitted;

	public event Action<IReadOnlyList<Unit>>? MultiSelectionChanged;

	public event Action<Unit>? UnitDoubleClicked;

	public event Action<PointF>? MinimapNavigateRequested;

	public void MarkMinimapDirty()
	{
		_minimapDirty = true;
	}

	private static void EnsurePointArrayCapacity(ref PointF[] array, int requiredCount)
	{
		if (array.Length < requiredCount)
		{
			int newSize = Math.Max(requiredCount, array.Length * 2);
			Array.Resize(ref array, newSize);
		}
	}

	public MapCanvas()
	{
		DoubleBuffered = true;
		ResizeRedraw = true;
		BackColor = Color.FromArgb(11, 20, 33);
		Cursor = Cursors.Cross;
		TabStop = true;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	public void SetHoveredUnit(Unit? unit)
	{
		HoveredUnit = unit;
	}

	public void SetSelectedUnits(IEnumerable<Unit>? units)
	{
		IReadOnlyList<Unit> selectedUnits;
		if (units == null)
		{
			IReadOnlyList<Unit> readOnlyList = Array.Empty<Unit>();
			selectedUnits = readOnlyList;
		}
		else
		{
			IReadOnlyList<Unit> readOnlyList = units.ToList();
			selectedUnits = readOnlyList;
		}
		SelectedUnits = selectedUnits;
	}

	public void TriggerHudMessage(string message, int durationFrames = 45)
	{
		_hudBannerMessage = message;
		_hudBannerRemainingTicks = durationFrames;
		Invalidate();
	}

	public void AddBlastMarker(double worldX, double worldY, string label, Color color, double durationSeconds = 4.0)
	{
		lock (_blastMarkers)
		{
			_blastMarkers.Add(new TacticalBlastMarker(worldX, worldY, label, color, DateTime.UtcNow, durationSeconds));
			if (_blastMarkers.Count > 50)
			{
				_blastMarkers.RemoveAt(0);
			}
		}
		Invalidate();
	}

	public void AddKillfeedEntry(string attacker, string victim, string action, Color color, double durationSeconds = 4.5)
	{
		lock (_killfeed)
		{
			_killfeed.Add(new KillfeedEntry(attacker, victim, action, color, DateTime.UtcNow, durationSeconds));
			if (_killfeed.Count > 8)
			{
				_killfeed.RemoveAt(0);
			}
		}
		Invalidate();
	}

	public void ClearBlastMarkersAndKillfeed()
	{
		lock (_blastMarkers)
		{
			_blastMarkers.Clear();
		}
		lock (_killfeed)
		{
			_killfeed.Clear();
		}
		Invalidate();
	}

	public void InvalidateBackgroundCache()
	{
		_isBackgroundCacheDirty = true;
		Invalidate();
	}

	public void CancelBatchDrag()
	{
		if (_isBatchDragging)
		{
			_isBatchDragging = false;
			_batchDragMode = BatchDragMode.None;
			Capture = false;
			Invalidate();
		}
	}

	public void SetViewportSize(Size viewportSize)
	{
		_viewportSize = new Size(Math.Max(1, viewportSize.Width), Math.Max(1, viewportSize.Height));
		ResizeForView();
	}

	public void SetZoom(float zoom)
	{
		_zoom = Math.Clamp(zoom, 0.25f, 5f);
		ResizeForView();
	}

	public void FitToViewport()
	{
		SetZoom(1f);
	}

	public PointF ToWorld(Point point)
	{
		PointF mapOrigin = MapOrigin;
		return new PointF((float)Math.Clamp(((float)point.X - mapOrigin.X) / PixelsPerKm, 0.0, World.MapWidthKm), (float)Math.Clamp(((float)point.Y - mapOrigin.Y) / PixelsPerKm, 0.0, World.MapHeightKm));
	}

	public Unit? HitTest(PointF worldPoint)
	{
		double num = 16.0 / Math.Max(0.01, PixelsPerKm);
		double num2 = num * num;
		Unit result = null;
		double num3 = double.MaxValue;
		List<Unit> units = World.Units;
		for (int i = 0; i < units.Count; i++)
		{
			Unit unit = units[i];
			if (!unit.IsAlive)
			{
				continue;
			}
			RadarContact? playerUnitContact = World.GetPlayerUnitContact(unit);
			if (playerUnitContact.HasValue && playerUnitContact.GetValueOrDefault().HasPrecisePosition)
			{
				double num4 = playerUnitContact.Value.X - (double)worldPoint.X;
				double num5 = playerUnitContact.Value.Y - (double)worldPoint.Y;
				double num6 = num4 * num4 + num5 * num5;
				if (num6 <= num2 && num6 < num3)
				{
					num3 = num6;
					result = unit;
				}
			}
		}
		return result;
	}

	public Projectile? HitTestProjectile(PointF worldPoint)
	{
		double num = 14.0 / Math.Max(0.01, PixelsPerKm);
		double num2 = num * num;
		Projectile result = null;
		double num3 = double.MaxValue;
		List<Projectile> projectiles = World.Projectiles;
		for (int i = 0; i < projectiles.Count; i++)
		{
			Projectile projectile = projectiles[i];
			if (projectile.IsAlive)
			{
				double num4 = projectile.X - (double)worldPoint.X;
				double num5 = projectile.Y - (double)worldPoint.Y;
				double num6 = num4 * num4 + num5 * num5;
				if (num6 <= num2 && num6 < num3)
				{
					num3 = num6;
					result = projectile;
				}
			}
		}
		return result;
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		Focus();
		if (!MapBounds.Contains(e.Location))
		{
			return;
		}
		if (ShowMinimap && e.Button == MouseButtons.Left && PendingDeploymentDefinition == null)
		{
			RectangleF minimapScreenBounds = GetMinimapScreenBounds();
			if (minimapScreenBounds.Contains(e.Location))
			{
				float num = minimapScreenBounds.X + 8f;
				float num2 = minimapScreenBounds.Y + 20f;
				float num3 = minimapScreenBounds.Width - 16f;
				float num4 = minimapScreenBounds.Height - 26f;
				if (num3 > 1f && num4 > 1f)
				{
					float num5 = Math.Clamp(((float)e.Location.X - num) / num3, 0f, 1f);
					float num6 = Math.Clamp(((float)e.Location.Y - num2) / num4, 0f, 1f);
					double num7 = (double)num5 * World.MapWidthKm;
					double num8 = (double)num6 * World.MapHeightKm;
					MinimapNavigateRequested?.Invoke(new PointF((float)num7, (float)num8));
					TriggerHudMessage($"\ud83d\udccd 视口已定位至 ({num7:F0}, {num8:F0}) km", 30);
					return;
				}
			}
		}
		if (e.Button == MouseButtons.Left && PendingDeploymentBatteryTemplate != null)
		{
			PointF arg = ToWorld(e.Location);
			BatteryDeploymentCommitted?.Invoke(PendingDeploymentBatteryTemplate, PendingDeploymentFaction, arg);
			Invalidate();
		}
		else if (e.Button == MouseButtons.Left && PendingDeploymentDefinition != null && (Control.ModifierKeys.HasFlag(Keys.Shift) || Control.ModifierKeys.HasFlag(Keys.Control)))
		{
			_isBatchDragging = true;
			_batchDragMode = ((!Control.ModifierKeys.HasFlag(Keys.Control)) ? BatchDragMode.LinearArray : BatchDragMode.RectangleGrid);
			_batchDragStartLocation = e.Location;
			_batchDragStartWorld = ToWorld(e.Location);
			Capture = true;
		}
		else
		{
			if (e.Button == MouseButtons.Left && PendingDeploymentDefinition == null && PendingDeploymentBatteryTemplate == null)
			{
				_boxSelectStart = e.Location;
			}
			WorldMouseDown?.Invoke(e.Button, ToWorld(e.Location));
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		CurrentMouseLocation = e.Location;
		CurrentMouseWorldPoint = (MapBounds.Contains(e.Location) ? new PointF?(ToWorld(e.Location)) : ((PointF?)null));
		if (e.Button == MouseButtons.Left && PendingDeploymentDefinition == null && !_boxSelectStart.IsEmpty)
		{
			if (!_isBoxSelecting && (Math.Abs(e.Location.X - _boxSelectStart.X) > 8 || Math.Abs(e.Location.Y - _boxSelectStart.Y) > 8))
			{
				_isBoxSelecting = true;
				Capture = true;
			}
			if (_isBoxSelecting)
			{
				Invalidate();
				return;
			}
		}
		PointF? pointF = (MapBounds.Contains(e.Location) ? new PointF?(ToWorld(e.Location)) : ((PointF?)null));
		Unit unit = (pointF.HasValue ? HitTest(pointF.Value) : null);
		Projectile projectile = ((unit == null && pointF.HasValue) ? HitTestProjectile(pointF.Value) : null);
		if (unit?.Id != HoveredUnit?.Id || projectile?.Id != HoveredProjectile?.Id)
		{
			HoveredUnit = unit;
			HoveredProjectile = projectile;
			HoveredUnitChanged?.Invoke(unit);
			Invalidate();
		}
		else if (_isBatchDragging || PendingDeploymentDefinition != null || PendingDeploymentBatteryTemplate != null)
		{
			Invalidate();
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (_isBatchDragging && e.Button == MouseButtons.Left)
		{
			_isBatchDragging = false;
			Capture = false;
			if (PendingDeploymentDefinition != null)
			{
				PointF endKm = ToWorld(e.Location);
				IReadOnlyList<PointF> readOnlyList = ((_batchDragMode != BatchDragMode.RectangleGrid) ? BatchPlacementHelper.CalculateLinearPoints(_batchDragStartWorld, endKm) : BatchPlacementHelper.CalculateRectanglePoints(_batchDragStartWorld, endKm));
				if (readOnlyList.Count > 0)
				{
					BatchDeploymentCommitted?.Invoke(PendingDeploymentDefinition, PendingDeploymentFaction, readOnlyList);
				}
			}
			_batchDragMode = BatchDragMode.None;
			Invalidate();
		}
		else if (_isBoxSelecting && e.Button == MouseButtons.Left)
		{
			_isBoxSelecting = false;
			Capture = false;
			Point boxSelectStart = _boxSelectStart;
			Point location = e.Location;
			_boxSelectStart = Point.Empty;
			PointF pointF = ToWorld(boxSelectStart);
			PointF pointF2 = ToWorld(location);
			float minX = Math.Min(pointF.X, pointF2.X);
			float maxX = Math.Max(pointF.X, pointF2.X);
			float minY = Math.Min(pointF.Y, pointF2.Y);
			float maxY = Math.Max(pointF.Y, pointF2.Y);
			List<Unit> obj = (List<Unit>)(SelectedUnits = World.Units.Where((Unit u) => u.IsAlive && u.Faction == World.PlayerFaction && u.X >= (double)minX && u.X <= (double)maxX && u.Y >= (double)minY && u.Y <= (double)maxY).ToList());
			MultiSelectionChanged?.Invoke(obj);
			Invalidate();
		}
		else
		{
			_boxSelectStart = Point.Empty;
		}
	}

	protected override void OnMouseDoubleClick(MouseEventArgs e)
	{
		base.OnMouseDoubleClick(e);
		if (MapBounds.Contains(e.Location))
		{
			Unit unit = HitTest(ToWorld(e.Location));
			if (unit != null)
			{
				UnitDoubleClicked?.Invoke(unit);
			}
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		CurrentMouseLocation = null;
		CurrentMouseWorldPoint = null;
		if (HoveredUnit != null)
		{
			HoveredUnit = null;
			HoveredUnitChanged?.Invoke(null);
			Invalidate();
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		ZoomRequested?.Invoke((e.Delta > 0) ? 25 : (-25));
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		_renderWatch.Restart();
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
		graphics.Clear(BackColor);
		PointF pointF = ToWorld(new Point(0, 0));
		PointF pointF2 = ToWorld(new Point(ClientSize.Width, ClientSize.Height));
		double minXKm = (double)Math.Min(pointF.X, pointF2.X) - 30.0;
		double maxXKm = (double)Math.Max(pointF.X, pointF2.X) + 30.0;
		double minYKm = (double)Math.Min(pointF.Y, pointF2.Y) - 30.0;
		double maxYKm = (double)Math.Max(pointF.Y, pointF2.Y) + 30.0;
		DrawBackground(graphics);
		DrawCoverageHeatmap(graphics, minXKm, maxXKm, minYKm, maxYKm);
		DrawPowerConnections(graphics);
		DrawAirDefenseNetworkTopology(graphics);
		DrawRangeRings(graphics);
		DrawElectronicWarfareStrobes(graphics);
		DrawDualStationTriangulationStrobes(graphics);
		DrawEngagementBeams(graphics);
		DrawProjectiles(graphics, minXKm, maxXKm, minYKm, maxYKm);
		DrawUnits(graphics, minXKm, maxXKm, minYKm, maxYKm);
		DrawLauncherReadinessGauges(graphics, minXKm, maxXKm, minYKm, maxYKm);
		DrawBatteryAmmoMatrix(graphics);
		DrawFieldForwardArmingPoints(graphics);
		DrawAirDefenseInterlockingCorridors(graphics);
		DrawKillZoneCoverageHeatmap(graphics);
		DrawFireControlHandoverLinks(graphics);
		DrawPointDefenseGuardHalos(graphics);
		DrawCriticalBreachAndCpaWarnings(graphics);
		DrawBlastMarkers(graphics, minXKm, maxXKm, minYKm, maxYKm);
		DrawBoxSelection(graphics);
		DrawGhostPlacementPreview(graphics);
		DrawBatchDragPreview(graphics);
		DrawLegend(graphics);
		DrawMinimap(graphics, minXKm, maxXKm, minYKm, maxYKm);
		DrawKillfeed(graphics);
		DrawTacticalHoverCard(graphics);
		DrawScorecardOverlay(graphics);
		DrawHudAndFpsOverlay(graphics);
		_renderWatch.Stop();
		LastFrameRenderMs = _renderWatch.Elapsed.TotalMilliseconds;
		_framesSinceFpsMeasure++;
		double totalSeconds = _fpsStopwatch.Elapsed.TotalSeconds;
		if (totalSeconds - _lastFpsMeasureTime >= 0.45)
		{
			CurrentFps = (float)((double)_framesSinceFpsMeasure / (totalSeconds - _lastFpsMeasureTime));
			_framesSinceFpsMeasure = 0;
			_lastFpsMeasureTime = totalSeconds;
		}
	}

	public bool TryGetSelectedDirectPowerRelations(List<DirectPowerRelationPresentation> results)
	{
		if (results == null)
		{
			throw new ArgumentNullException("results");
		}
		results.Clear();
		if (World != null)
		{
			Unit selectedUnit = SelectedUnit;
			if (selectedUnit != null && selectedUnit.IsAlive)
			{
				if (World.GetUnit(selectedUnit.Id) != selectedUnit)
				{
					return false;
				}
				if (selectedUnit.Definition.PowerDemandKw > 0.0 && selectedUnit.PowerSourceUnitId.HasValue)
				{
					Unit unit = World.GetUnit(selectedUnit.PowerSourceUnitId.Value);
					if (unit != null && unit.IsAlive && unit.Faction == selectedUnit.Faction)
					{
						UnitPowerStatus powerStatus = World.GetPowerStatus(selectedUnit);
						ResolvePowerLineVisual(powerStatus, out var color, out var dashStyle);
						PointF sourceScreenPoint = ToScreen(unit.X, unit.Y);
						PointF consumerScreenPoint = ToScreen(selectedUnit.X, selectedUnit.Y);
						results.Add(new DirectPowerRelationPresentation(unit, selectedUnit, powerStatus, sourceScreenPoint, consumerScreenPoint, color, dashStyle));
					}
				}
				if (selectedUnit.Definition.PowerGenerationKw > 0.0)
				{
					foreach (Unit unit2 in World.Units)
					{
						if (unit2.IsAlive && unit2.PowerSourceUnitId == selectedUnit.Id && unit2.Faction == selectedUnit.Faction)
						{
							UnitPowerStatus powerStatus2 = World.GetPowerStatus(unit2);
							ResolvePowerLineVisual(powerStatus2, out var color2, out var dashStyle2);
							PointF sourceScreenPoint2 = ToScreen(selectedUnit.X, selectedUnit.Y);
							PointF consumerScreenPoint2 = ToScreen(unit2.X, unit2.Y);
							results.Add(new DirectPowerRelationPresentation(selectedUnit, unit2, powerStatus2, sourceScreenPoint2, consumerScreenPoint2, color2, dashStyle2));
						}
					}
				}
				return results.Count > 0;
			}
		}
		return false;
	}

	private static void ResolvePowerLineVisual(UnitPowerStatus status, out Color color, out DashStyle dashStyle)
	{
		if (status.Availability == UnitPowerAvailability.Powered && !status.IsBackupPower)
		{
			color = Color.FromArgb(200, 30, 200, 220);
			dashStyle = DashStyle.Solid;
		}
		else if (status.IsBackupPower)
		{
			color = Color.FromArgb(220, 255, 195, 40);
			dashStyle = DashStyle.Dash;
		}
		else
		{
			color = Color.FromArgb(220, 240, 70, 70);
			dashStyle = DashStyle.Dot;
		}
	}

	private void DrawPowerConnections(Graphics graphics)
	{
		if (!ShowPowerConnectionsLayer || !TryGetSelectedDirectPowerRelations(_powerRelationsScratch))
		{
			return;
		}
		GraphicsState gstate = graphics.Save();
		graphics.SetClip(MapBounds, CombineMode.Intersect);
		try
		{
			foreach (DirectPowerRelationPresentation item in _powerRelationsScratch)
			{
				using Pen pen = new Pen(item.LineColor, 2f)
				{
					DashStyle = item.LineDashStyle
				};
				graphics.DrawLine(pen, item.SourceScreenPoint, item.ConsumerScreenPoint);
				float num = (item.SourceScreenPoint.X + item.ConsumerScreenPoint.X) * 0.5f;
				float num2 = (item.SourceScreenPoint.Y + item.ConsumerScreenPoint.Y) * 0.5f;
				using SolidBrush brush = new SolidBrush(item.LineColor);
				graphics.FillEllipse(brush, num - 3.5f, num2 - 3.5f, 7f, 7f);
			}
		}
		finally
		{
			graphics.Restore(gstate);
		}
	}

	private void ResizeForView()
	{
		_fitScale = Math.Max(0.05f, Math.Min((float)_viewportSize.Width / (float)World.MapWidthKm, (float)_viewportSize.Height / (float)World.MapHeightKm));
		Size size = new Size(Math.Max(_viewportSize.Width, (int)Math.Ceiling(World.MapWidthKm * (double)_fitScale * (double)_zoom)), Math.Max(_viewportSize.Height, (int)Math.Ceiling(World.MapHeightKm * (double)_fitScale * (double)_zoom)));
		Size = size;
		_isBackgroundCacheDirty = true;
		Invalidate();
	}

	internal PointF ToScreen(double x, double y)
	{
		PointF mapOrigin = MapOrigin;
		return new PointF(mapOrigin.X + (float)(x * (double)PixelsPerKm), mapOrigin.Y + (float)(y * (double)PixelsPerKm));
	}

	internal PointF ToScreen(PointF point)
	{
		return ToScreen(point.X, point.Y);
	}

	private void DrawBackground(Graphics graphics)
	{
		int width = ClientSize.Width;
		int height = ClientSize.Height;
		if (width <= 1 || height <= 1)
		{
			DrawTerrainDirect(graphics);
			DrawGridDirect(graphics);
			return;
		}
		if (_backgroundCacheBitmap == null || _backgroundCacheBitmap.Width != width || _backgroundCacheBitmap.Height != height || _isBackgroundCacheDirty)
		{
			_backgroundCacheBitmap?.Dispose();
			_backgroundCacheBitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
			using (Graphics graphics2 = Graphics.FromImage(_backgroundCacheBitmap))
			{
				graphics2.SmoothingMode = SmoothingMode.AntiAlias;
				graphics2.PixelOffsetMode = PixelOffsetMode.HighQuality;
				graphics2.Clear(BackColor);
				DrawTerrainDirect(graphics2);
				DrawGridDirect(graphics2);
			}
			_isBackgroundCacheDirty = false;
		}
		graphics.DrawImageUnscaled(_backgroundCacheBitmap, 0, 0);
	}

	private void DrawTerrainDirect(Graphics graphics)
	{
		RectangleF mapBounds = MapBounds;
		SmoothingMode smoothingMode = graphics.SmoothingMode;
		graphics.SmoothingMode = SmoothingMode.None;
		graphics.FillRectangle(MapRenderPool.MapBackgroundBrush, mapBounds);
		graphics.FillRectangle(MapRenderPool.DefenderZoneBrush, mapBounds.X, mapBounds.Y, mapBounds.Width / 2f, mapBounds.Height);
		graphics.FillRectangle(MapRenderPool.AttackerZoneBrush, mapBounds.X + mapBounds.Width / 2f, mapBounds.Y, mapBounds.Width / 2f, mapBounds.Height);
		graphics.SmoothingMode = smoothingMode;
		graphics.DrawRectangle(MapRenderPool.OutlinePen, mapBounds.X, mapBounds.Y, mapBounds.Width, mapBounds.Height);
		graphics.DrawLine(MapRenderPool.CenterLinePen, mapBounds.X + mapBounds.Width / 2f, mapBounds.Y, mapBounds.X + mapBounds.Width / 2f, mapBounds.Bottom);
	}

	private void DrawGridDirect(Graphics graphics)
	{
		int num;
		if (World.MapWidthKm <= 800.0)
		{
			num = 50;
		}
		else
		{
			num = ((World.MapWidthKm <= 1800.0) ? 100 : 200);
		}
		RectangleF mapBounds = MapBounds;
		bool flag = PixelsPerKm * (float)num >= 28f;
		for (double num2 = 0.0; num2 <= World.MapWidthKm; num2 += (double)num)
		{
			float x = ToScreen(num2, 0.0).X;
			graphics.DrawLine(MapRenderPool.GridPen, x, mapBounds.Y, x, mapBounds.Bottom);
			if (flag && num2 < World.MapWidthKm)
			{
				graphics.DrawString(SimulationWorld.FormatMapCoordinateLabelKm(num2), MapRenderPool.GridFont, MapRenderPool.GridBrush, x + 3f, mapBounds.Y + 3f);
			}
		}
		for (double num3 = 0.0; num3 <= World.MapHeightKm; num3 += (double)num)
		{
			float y = ToScreen(0.0, num3).Y;
			graphics.DrawLine(MapRenderPool.GridPen, mapBounds.X, y, mapBounds.Right, y);
			if (flag && num3 < World.MapHeightKm)
			{
				graphics.DrawString(SimulationWorld.FormatMapCoordinateLabelKm(num3), MapRenderPool.GridFont, MapRenderPool.GridBrush, mapBounds.X + 3f, y + 3f);
			}
		}
	}

	private void DrawCoverageHeatmap(Graphics graphics, double minXKm, double maxXKm, double minYKm, double maxYKm)
	{
		if (HeatmapMode == CoverageHeatmapMode.None)
		{
			return;
		}
		bool flag = HeatmapMode == CoverageHeatmapMode.AirDefenseFireDensity;
		List<(double, double, double)> list = new List<(double, double, double)>();
		foreach (Unit unit in World.Units)
		{
			if (!unit.IsAlive || unit.Faction != World.PlayerFaction)
			{
				continue;
			}
			if (flag)
			{
				double num = 0.0;
				bool flag2;
				if (unit.Loadout.Count > 0)
				{
					for (int i = 0; i < unit.Loadout.Count; i++)
					{
						MountedWeapon mountedWeapon = unit.Loadout[i];
						flag2 = mountedWeapon.Definition != null;
						if (flag2)
						{
							WeaponRole role = mountedWeapon.Definition.Role;
							bool flag3 = ((role == WeaponRole.AirToAir || role == WeaponRole.SurfaceToAir || role == WeaponRole.Gun) ? true : false);
							flag2 = flag3;
						}
						if (flag2)
						{
							num = Math.Max(num, mountedWeapon.Definition.RangeKm);
						}
					}
				}
				flag2 = num > 5.0;
				if (flag2)
				{
					UnitKind kind = unit.Definition.Kind;
					bool flag3 = (uint)(kind - 1) <= 2u;
					flag2 = flag3;
				}
				if (flag2)
				{
					list.Add((unit.X, unit.Y, num));
				}
			}
			else
			{
				double detectionKm = unit.DetectionKm;
				if (detectionKm > 10.0)
				{
					list.Add((unit.X, unit.Y, detectionKm));
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		double num2 = (maxXKm - minXKm) / 36.0;
		double num3 = (maxYKm - minYKm) / 24.0;
		GraphicsState gstate = graphics.Save();
		graphics.SetClip(MapBounds, CombineMode.Intersect);
		try
		{
			for (int j = 0; j < 24; j++)
			{
				double num4 = minYKm + ((double)j + 0.5) * num3;
				for (int k = 0; k < 36; k++)
				{
					double num5 = minXKm + ((double)k + 0.5) * num2;
					int num6 = 0;
					for (int l = 0; l < list.Count; l++)
					{
						(double, double, double) tuple = list[l];
						if ((num5 - tuple.Item1) * (num5 - tuple.Item1) + (num4 - tuple.Item2) * (num4 - tuple.Item2) <= tuple.Item3 * tuple.Item3)
						{
							num6++;
						}
					}
					if (num6 > 0)
					{
						PointF pointF = ToScreen(minXKm + (double)k * num2, minYKm + (double)j * num3);
						PointF pointF2 = ToScreen(minXKm + (double)(k + 1) * num2, minYKm + (double)(j + 1) * num3);
						float width = Math.Abs(pointF2.X - pointF.X) + 0.5f;
						float height = Math.Abs(pointF2.Y - pointF.Y) + 0.5f;
						using SolidBrush brush = new SolidBrush(num6 switch
						{
							1 => Color.FromArgb(42, 60, 160, 240), 
							2 => Color.FromArgb(62, 50, 210, 120), 
							3 => Color.FromArgb(85, 245, 205, 45), 
							_ => Color.FromArgb(108, 255, 65, 65), 
						});
						graphics.FillRectangle(brush, Math.Min(pointF.X, pointF2.X), Math.Min(pointF.Y, pointF2.Y), width, height);
					}
				}
			}
			RectangleF mapBounds = MapBounds;
			string text = (flag ? "\ud83d\udd25 防空火力密度：1层(蓝) 2层(绿) 3层(黄) 4+层(红)" : "\ud83d\udce1 雷达探测重叠度：1层(蓝) 2层(绿) 3层(黄) 4+层(红)");
			SizeF sizeF = graphics.MeasureString(text, MapRenderPool.HudSmallFont);
			float num7 = mapBounds.Left + 12f;
			float num8 = mapBounds.Bottom - 65f;
			graphics.FillRectangle(MapRenderPool.HudBackdropBrush, num7 - 4f, num8 - 2f, sizeF.Width + 8f, sizeF.Height + 4f);
			graphics.DrawRectangle(MapRenderPool.OutlinePen, num7 - 4f, num8 - 2f, sizeF.Width + 8f, sizeF.Height + 4f);
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb(240, 255, 215, 120));
			graphics.DrawString(text, MapRenderPool.HudSmallFont, brush2, num7, num8);
		}
		finally
		{
			graphics.Restore(gstate);
		}
	}

	private void DrawRangeRings(Graphics graphics)
	{
		if (RangeRingMode == RangeRingDisplayMode.None)
		{
			return;
		}
		GraphicsState gstate = graphics.Save();
		graphics.SetClip(MapBounds, CombineMode.Intersect);
		try
		{
			if (RangeRingMode == RangeRingDisplayMode.SelectedOnly)
			{
				Unit selectedUnit = SelectedUnit;
				if (selectedUnit != null && selectedUnit.IsAlive)
				{
					DrawUnitRangeRings(graphics, selectedUnit);
				}
			}
			else
			{
				if (RangeRingMode != RangeRingDisplayMode.AllFriendly)
				{
					return;
				}
				List<Unit> units = World.Units;
				for (int i = 0; i < units.Count; i++)
				{
					Unit unit = units[i];
					if (unit.IsAlive && unit.Faction == World.PlayerFaction && (unit.DetectionKm > 0.0 || unit.Loadout.Count > 0))
					{
						DrawUnitRangeRings(graphics, unit);
					}
				}
			}
		}
		finally
		{
			graphics.Restore(gstate);
		}
	}

	private void DrawUnitRangeRings(Graphics graphics, Unit unit)
	{
		if (unit.DetectionKm * (double)PixelsPerKm > 2.0)
		{
			Pen pen = (unit.RadarEmissionEnabled ? MapRenderPool.SensorRingPen : MapRenderPool.EmconPen);
			DrawGeodesicRangeRing(graphics, unit.X, unit.Y, unit.DetectionKm, pen);
			if (!unit.RadarEmissionEnabled)
			{
				PointF pointF = ToScreen(unit.X, unit.Y - unit.DetectionKm);
				graphics.DrawString("⚡[EMCON 静默]", MapRenderPool.DeadZoneFont, Brushes.DimGray, pointF.X + 4f, pointF.Y - 6f);
			}
		}
		double num = (from mounted in unit.Loadout
			where mounted.RemainingCount > 0
			select mounted.Definition.RangeKm).DefaultIfEmpty(0.0).Max();
		if (num * (double)PixelsPerKm > 2.0)
		{
			DrawGeodesicRangeRing(graphics, unit.X, unit.Y, num, MapRenderPool.WeaponRingPen);
			if (num >= 30.0 && unit.Loadout.Any((MountedWeapon m) => m.Definition.Role == WeaponRole.SurfaceToAir))
			{
				double num2 = Math.Min(6.0, Math.Max(2.5, num * 0.035));
				if (num2 * (double)PixelsPerKm > 2.0)
				{
					DrawGeodesicRangeRing(graphics, unit.X, unit.Y, num2, MapRenderPool.DeadZonePen);
					PointF pointF2 = ToScreen(unit.X, unit.Y - num2);
					graphics.DrawString($"DEAD ZONE ({num2:F1}km)", MapRenderPool.DeadZoneFont, Brushes.Tomato, pointF2.X + 4f, pointF2.Y - 6f);
				}
			}
		}
		if (unit.ElectronicWarfareRadiusKm * (double)PixelsPerKm > 2.0)
		{
			DrawGeodesicRangeRing(graphics, unit.X, unit.Y, unit.ElectronicWarfareRadiusKm, MapRenderPool.EwRingPen);
		}
		if (unit.DefenseSectorCenterBearingDegrees.HasValue && unit.DefenseSectorHalfWidthDegrees.HasValue)
		{
			double num3 = Math.Max(unit.DetectionKm, num);
			if (num3 * (double)PixelsPerKm > 5.0)
			{
				PointF pointF3 = ToScreen(unit.X, unit.Y);
				float num4 = (float)(num3 * (double)PixelsPerKm);
				double value = unit.DefenseSectorCenterBearingDegrees.Value;
				double value2 = unit.DefenseSectorHalfWidthDegrees.Value;
				float startAngle = (float)(value - value2 - 90.0);
				float sweepAngle = (float)(value2 * 2.0);
				RectangleF rectangleF = new RectangleF(pointF3.X - num4, pointF3.Y - num4, num4 * 2f, num4 * 2f);
				graphics.FillPie(MapRenderPool.SectorConeBrush, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height, startAngle, sweepAngle);
				graphics.DrawPie(MapRenderPool.SectorBorderPen, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height, startAngle, sweepAngle);
				double num5 = value * Math.PI / 180.0;
				float num6 = pointF3.X + (float)((double)num4 * 0.75 * Math.Sin(num5));
				float num7 = pointF3.Y - (float)((double)num4 * 0.75 * Math.Cos(num5));
				string text = $"\ud83d\udee1\ufe0f 责任区: {value:0}° (±{value2:0}°)";
				SizeF sizeF = graphics.MeasureString(text, MapRenderPool.SectorLabelFont);
				graphics.FillRectangle(MapRenderPool.HoverCardBackdropBrush, num6, num7, sizeF.Width + 4f, sizeF.Height + 2f);
				graphics.DrawString(text, MapRenderPool.SectorLabelFont, Brushes.LightSkyBlue, num6 + 2f, num7 + 1f);

				// UX-38: 雷达主迎击天线法线指向中轴虚线
				graphics.DrawLine(MapRenderPool.RadarOrientationPen, pointF3.X, pointF3.Y,
					pointF3.X + (float)((double)num4 * Math.Sin(num5)),
					pointF3.Y - (float)((double)num4 * Math.Cos(num5)));

				// UX-44: 地形山脊起伏遮挡可视剖面与盲区阴影 (Terrain Masking Shadow)
				if (ShowTerrainShadows && unit.Definition.Kind == UnitKind.Radar)
				{
					float shadowAngle1 = startAngle - 15f;
					float shadowAngle2 = startAngle + sweepAngle;
					graphics.FillPie(MapRenderPool.TerrainShadowBrush, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height, shadowAngle1, 15f);
					graphics.FillPie(MapRenderPool.TerrainShadowBrush, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height, shadowAngle2, 15f);
				}
			}
		}
	}

	private void DrawGeodesicRangeRing(Graphics graphics, double centerXKm, double centerYKm, double rangeKm, Pen pen)
	{
		if (PopulateGeodesicRangeRingPoints(World, _rangeRingPathScratch, centerXKm, centerYKm, rangeKm, 48))
		{
			PointF pt = ToScreen(_rangeRingPathScratch[0].XKm, _rangeRingPathScratch[0].YKm);
			for (int i = 1; i < _rangeRingPathScratch.Count; i++)
			{
				(double, double) tuple = _rangeRingPathScratch[i];
				PointF pointF = ToScreen(tuple.Item1, tuple.Item2);
				graphics.DrawLine(pen, pt, pointF);
				pt = pointF;
			}
		}
	}

	internal static bool PopulateGeodesicRangeRingPoints(SimulationWorld world, List<(double XKm, double YKm)> points, double centerXKm, double centerYKm, double rangeKm, int segmentCount)
	{
		if (points == null)
		{
			return false;
		}
		points.Clear();
		if (world == null || segmentCount < 3 || !double.IsFinite(centerXKm) || !double.IsFinite(centerYKm) || !double.IsFinite(rangeKm) || rangeKm <= 0.0)
		{
			return false;
		}
		for (int i = 0; i <= segmentCount; i++)
		{
			double num = 360.0 * (double)i / (double)segmentCount * (Math.PI / 180.0);
			var (num2, num3) = world.MoveMapPositionByLocalDisplacement(centerXKm, centerYKm, rangeKm * Math.Cos(num), rangeKm * Math.Sin(num));
			if (!double.IsFinite(num2) || !double.IsFinite(num3))
			{
				points.Clear();
				return false;
			}
			points.Add((num2, num3));
		}
		return points.Count == segmentCount + 1;
	}

	private void DrawProjectiles(Graphics graphics, double minXKm, double maxXKm, double minYKm, double maxYKm)
	{
		List<Projectile> projectiles = World.Projectiles;
		for (int i = 0; i < projectiles.Count; i++)
		{
			Projectile projectile = projectiles[i];
			if (!projectile.IsAlive || !World.IsProjectileVisibleToPlayer(projectile))
			{
				continue;
			}
			RadarContact? playerProjectileContact = World.GetPlayerProjectileContact(projectile);
			if (!playerProjectileContact.HasValue || !playerProjectileContact.GetValueOrDefault().HasPrecisePosition)
			{
				continue;
			}
			RadarContact value = playerProjectileContact.Value;
			if (value.X < minXKm || value.X > maxXKm || value.Y < minYKm || value.Y > maxYKm)
			{
				List<PointF> trail = projectile.Trail;
				bool flag = false;
				for (int j = 0; j < trail.Count; j++)
				{
					PointF pointF = trail[j];
					if ((double)pointF.X >= minXKm && (double)pointF.X <= maxXKm && (double)pointF.Y >= minYKm && (double)pointF.Y <= maxYKm)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					continue;
				}
			}
			bool flag2 = projectile.Weapon.Role == WeaponRole.Ballistic;
			Pen pen;
			if (flag2)
			{
				pen = MapRenderPool.GoldDashPen;
			}
			else
			{
				pen = ((projectile.Faction == Faction.Defender) ? MapRenderPool.DefenderMissilePen : MapRenderPool.AttackerMissilePen);
			}
			List<PointF> trail2 = projectile.Trail;
			if (trail2.Count > 1)
			{
				EnsurePointArrayCapacity(ref _trailPointBuffer, trail2.Count);
				int num = 0;
				PointF pointF2 = PointF.Empty;
				for (int k = 0; k < trail2.Count; k++)
				{
					PointF pointF3 = ToScreen(trail2[k].X, trail2[k].Y);
					if (num > 0 && k < trail2.Count - 1)
					{
						float num2 = pointF3.X - pointF2.X;
						float num3 = pointF3.Y - pointF2.Y;
						if (num2 * num2 + num3 * num3 < 4f)
						{
							continue;
						}
					}
					_trailPointBuffer[num++] = pointF3;
					pointF2 = pointF3;
				}
				if (num > 1)
				{
					graphics.DrawLines(pen, _trailPointBuffer.AsSpan(0, num));
				}
			}
			PointF point = ToScreen(value.X, value.Y);
			DrawProjectileMarker(graphics, projectile, point, (projectile.Faction == Faction.Defender) ? MapRenderPool.DefenderColor : MapRenderPool.AttackerColor);
			if (projectile.TargetUnitId.HasValue)
			{
				Unit unit = World.GetUnit(projectile.TargetUnitId.Value);
				if (unit != null && unit.IsAlive)
				{
					double num4 = SimulationWorld.Distance(projectile.X, projectile.Y, unit.X, unit.Y);
					double num5 = Math.Max(0.5, projectile.CurrentSpeedKmPerSecond);
					double num6 = num4 / (num5 + 0.25);
					if (num6 > 0.1 && num6 < 120.0)
					{
						double num7 = ((unit.MaxSpeedKph > 0.0) ? (unit.MaxSpeedKph / 3600.0) : 0.25);
						double num8 = unit.HeadingDegrees * Math.PI / 180.0;
						double num9 = unit.X + num7 * num6 * Math.Sin(num8);
						double num10 = unit.Y - num7 * num6 * Math.Cos(num8);
						if (num9 >= minXKm && num9 <= maxXKm && num10 >= minYKm && num10 <= maxYKm)
						{
							PointF pointF4 = ToScreen(num9, num10);
							float num11 = 6f;
							PointF[] points = new PointF[4]
							{
								new PointF(pointF4.X, pointF4.Y - num11),
								new PointF(pointF4.X + num11, pointF4.Y),
								new PointF(pointF4.X, pointF4.Y + num11),
								new PointF(pointF4.X - num11, pointF4.Y)
							};
							graphics.DrawPolygon(MapRenderPool.PipDiamondPen, points);
							string text = $"PIP: T+{num6:F1}s";
							SizeF sizeF = graphics.MeasureString(text, MapRenderPool.PipFont);
							RectangleF rect = new RectangleF(pointF4.X + num11 + 3f, pointF4.Y - sizeF.Height * 0.5f, sizeF.Width + 4f, sizeF.Height);
							graphics.FillRectangle(MapRenderPool.PipBackBrush, rect);
							graphics.DrawRectangle(Pens.MediumSeaGreen, rect.X, rect.Y, rect.Width, rect.Height);
							graphics.DrawString(text, MapRenderPool.PipFont, Brushes.White, rect.X + 2f, rect.Y);

							// UX-39: 防空导弹交战进入角态势标牌 (Engagement Aspect: Head-On / Beam / Tail-Chase)
							EngagementAspect aspect = SimulationWorld.CalculateEngagementAspect(projectile, unit);
							string aspectText = aspect switch
							{
								EngagementAspect.HeadOn => "HEAD-ON [迎头]",
								EngagementAspect.Beam => "BEAM [侧切]",
								_ => "TAIL [追击]"
							};
							Brush aspectBrush = aspect switch
							{
								EngagementAspect.HeadOn => MapRenderPool.AspectHeadOnBrush,
								EngagementAspect.Beam => MapRenderPool.AspectBeamBrush,
								_ => MapRenderPool.AspectTailBrush
							};
							SizeF aSize = graphics.MeasureString(aspectText, MapRenderPool.AspectFont);
							float ax = point.X - aSize.Width * 0.5f;
							float ay = point.Y - 14f - aSize.Height;
							graphics.FillRectangle(MapRenderPool.HudBackdropBrush, ax - 2f, ay - 1f, aSize.Width + 4f, aSize.Height + 2f);
							graphics.DrawRectangle(MapRenderPool.OutlinePen, ax - 2f, ay - 1f, aSize.Width + 4f, aSize.Height + 2f);
							graphics.DrawString(aspectText, MapRenderPool.AspectFont, aspectBrush, ax, ay);

							// UX-42: 导弹预期单发杀伤概率标牌 (Single-Shot Kill Probability Pk)
							double pk = SimulationWorld.CalculateKillProbabilityPk(projectile, unit);
							int pkPercent = (int)Math.Round(pk * 100.0);
							string pkText = $"🎯 Pk: {pkPercent}%";
							Brush pkBrush = pk >= 0.80 ? MapRenderPool.PkHighBrush : (pk >= 0.50 ? MapRenderPool.PkMediumBrush : MapRenderPool.PkLowBrush);
							SizeF pkSize = graphics.MeasureString(pkText, MapRenderPool.PkFont);
							float pkx = point.X - pkSize.Width * 0.5f;
							float pky = ay - pkSize.Height - 3f;
							graphics.FillRectangle(MapRenderPool.HudBackdropBrush, pkx - 2f, pky - 1f, pkSize.Width + 4f, pkSize.Height + 2f);
							graphics.DrawRectangle(MapRenderPool.OutlinePen, pkx - 2f, pky - 1f, pkSize.Width + 4f, pkSize.Height + 2f);
							graphics.DrawString(pkText, MapRenderPool.PkFont, pkBrush, pkx, pky);
						}
					}
				}
			}
			if (flag2 && projectile.Faction != World.PlayerFaction)
			{
				Unit? obj = (projectile.TargetUnitId.HasValue ? World.GetUnit(projectile.TargetUnitId.Value) : null);
				double num12 = obj?.X ?? ((projectile.LastGuidedTargetX != 0.0) ? projectile.LastGuidedTargetX : (projectile.X + projectile.VelocityXKmPerSecond * 15.0));
				double num13 = obj?.Y ?? ((projectile.LastGuidedTargetY != 0.0) ? projectile.LastGuidedTargetY : (projectile.Y + projectile.VelocityYKmPerSecond * 15.0));
				double num14 = SimulationWorld.Distance(projectile.X, projectile.Y, num12, num13);
				double num15 = Math.Sqrt(num14 * num14 + projectile.AltitudeKm * projectile.AltitudeKm);
				double num16 = Math.Max(0.5, projectile.CurrentSpeedKmPerSecond);
				double num17 = num15 / num16;
				if (num17 > 0.05 && num17 <= 75.0 && num12 >= minXKm - 20.0 && num12 <= maxXKm + 20.0 && num13 >= minYKm - 20.0 && num13 <= maxYKm + 20.0)
				{
					PointF pointF5 = ToScreen(num12, num13);
					float num18 = Math.Clamp((float)(0.35 * (double)PixelsPerKm), 14f, 80f);
					graphics.FillEllipse(MapRenderPool.ImpactZoneBrush, pointF5.X - num18, pointF5.Y - num18, num18 * 2f, num18 * 2f);
					graphics.DrawEllipse(MapRenderPool.ImpactTargetPen, pointF5.X - num18, pointF5.Y - num18, num18 * 2f, num18 * 2f);
					graphics.DrawLine(MapRenderPool.ImpactTargetPen, pointF5.X - 10f, pointF5.Y, pointF5.X + 10f, pointF5.Y);
					graphics.DrawLine(MapRenderPool.ImpactTargetPen, pointF5.X, pointF5.Y - 10f, pointF5.X, pointF5.Y + 10f);
					bool isEmp = projectile.AltitudeKm >= 65.0;
					string text2 = isEmp ? $"⚡ EMP 跨大气层脉冲: T-{num17:F1}s [高空致盲]" : $"\ud83d\udca5 弹道扑击: T-{num17:F1}s [CEP 0.35km]";
					SizeF sizeF2 = graphics.MeasureString(text2, MapRenderPool.ImpactFont);
					RectangleF rect2 = new RectangleF(pointF5.X - sizeF2.Width * 0.5f, pointF5.Y + num18 + 4f, sizeF2.Width + 6f, sizeF2.Height + 2f);
					graphics.FillRectangle(isEmp ? MapRenderPool.EmpWarningBrush : MapRenderPool.ImpactBadgeBrush, rect2);
					graphics.DrawRectangle(isEmp ? MapRenderPool.EmpWarningPen : Pens.Red, rect2.X, rect2.Y, rect2.Width, rect2.Height);
					graphics.DrawString(text2, MapRenderPool.ImpactFont, Brushes.White, rect2.X + 3f, rect2.Y + 1f);
				}
			}
		}
	}

	private void DrawAirDefenseNetworkTopology(Graphics graphics)
	{
		if (!ShowNetworkTopology)
		{
			return;
		}
		double num = World.CalculateAirDefenseNetworkConnectivity(_networkLinksCache);
		if (_networkLinksCache.Count == 0)
		{
			return;
		}
		int num2 = 0;
		for (int i = 0; i < _networkLinksCache.Count; i++)
		{
			(Unit, Unit, bool) tuple = _networkLinksCache[i];
			if (tuple.Item1.IsAlive && tuple.Item2.IsAlive)
			{
				PointF pt = ToScreen(tuple.Item1.X, tuple.Item1.Y);
				PointF pt2 = ToScreen(tuple.Item2.X, tuple.Item2.Y);
				if (tuple.Item3)
				{
					num2++;
					graphics.DrawLine(MapRenderPool.DataLinkPen, pt, pt2);
				}
				else
				{
					graphics.DrawLine(MapRenderPool.DataLinkBreakPen, pt, pt2);
					PointF pointF = new PointF((pt.X + pt2.X) * 0.5f, (pt.Y + pt2.Y) * 0.5f);
					graphics.DrawString("⚡[LINK BREAK]", MapRenderPool.DataLinkFont, Brushes.OrangeRed, pointF.X - 25f, pointF.Y - 6f);
				}
			}
		}
		RectangleF mapBounds = MapBounds;
		float x = mapBounds.Left + 15f;
		float y = mapBounds.Top + 45f;
		string text = $"\ud83d\udce1 防空数据网: {num:P0} 连通 ({num2}/{_networkLinksCache.Count}链路) - {((num >= 0.85) ? "网格强健" : ((num >= 0.5) ? "局部降级" : "严重脱节"))}";
		SizeF sizeF = graphics.MeasureString(text, MapRenderPool.DataLinkFont);
		RectangleF rect = new RectangleF(x, y, sizeF.Width + 8f, sizeF.Height + 4f);
		graphics.FillRectangle(MapRenderPool.ImpactBadgeBrush, rect);
		graphics.DrawRectangle((num >= 0.85) ? Pens.DodgerBlue : Pens.OrangeRed, rect.X, rect.Y, rect.Width, rect.Height);
		Brush brush;
		if (num >= 0.85)
		{
			brush = Brushes.LightCyan;
		}
		else
		{
			brush = ((num >= 0.5) ? Brushes.Gold : Brushes.OrangeRed);
		}
		graphics.DrawString(text, MapRenderPool.DataLinkFont, brush, rect.X + 4f, rect.Y + 2f);
	}

	private void DrawPointDefenseGuardHalos(Graphics graphics)
	{
		World.GetActivePointDefenseGuards(_pointDefenseGuardsCache);
		if (_pointDefenseGuardsCache.Count == 0)
		{
			return;
		}
		double elapsedSimulationSeconds = World.ElapsedSimulationSeconds;
		for (int i = 0; i < _pointDefenseGuardsCache.Count; i++)
		{
			(Unit GuardUnit, Unit? EngagingTarget, double GuardRadiusKm) tuple = _pointDefenseGuardsCache[i];
			Unit item = tuple.GuardUnit;
			Unit item2 = tuple.EngagingTarget;
			double item3 = tuple.GuardRadiusKm;
			PointF pt = ToScreen(item.X, item.Y);
			float num = (float)(item3 * (double)PixelsPerKm);
			if (item2 != null)
			{
				float num2 = (float)(1.0 + 0.12 * Math.Sin(elapsedSimulationSeconds * 8.0));
				float num3 = num * num2;
				graphics.FillEllipse(MapRenderPool.PointDefensePulseBrush, pt.X - num3, pt.Y - num3, num3 * 2f, num3 * 2f);
				graphics.DrawEllipse(MapRenderPool.PointDefenseGuardPen, pt.X - num3, pt.Y - num3, num3 * 2f, num3 * 2f);
				PointF pt2 = ToScreen(item2.X, item2.Y);
				graphics.DrawLine(MapRenderPool.PointDefenseTargetPen, pt, pt2);
				double value = SimulationWorld.Distance(item.X, item.Y, item2.X, item2.Y);
				string text = $"\ud83d\udee1\ufe0f CIWS 接管: {item2.Label} [{value:F1}km]";
				SizeF sizeF = graphics.MeasureString(text, MapRenderPool.PointDefenseFont);
				float num4 = pt.X - sizeF.Width / 2f;
				float num5 = pt.Y - num3 - sizeF.Height - 4f;
				graphics.FillRectangle(MapRenderPool.PointDefenseBadgeBrush, num4 - 3f, num5 - 2f, sizeF.Width + 6f, sizeF.Height + 4f);
				graphics.DrawRectangle(MapRenderPool.OutlinePen, num4 - 3f, num5 - 2f, sizeF.Width + 6f, sizeF.Height + 4f);
				graphics.DrawString(text, MapRenderPool.PointDefenseFont, MapRenderPool.WhiteBrush, num4, num5);
			}
			else
			{
				graphics.DrawEllipse(MapRenderPool.PointDefenseGuardPen, pt.X - num, pt.Y - num, num * 2f, num * 2f);
			}
		}
	}

	private void DrawCriticalBreachAndCpaWarnings(Graphics graphics)
	{
		Unit? protectCenter = null;
		for (int i = 0; i < World.Units.Count; i++)
		{
			var u = World.Units[i];
			if (u.IsAlive && u.Faction == World.PlayerFaction)
			{
				if (u.Definition.Kind is UnitKind.Headquarters)
				{
					protectCenter = u;
					break;
				}
				if (protectCenter == null && (u.Definition.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.Radar))
				{
					protectCenter = u;
				}
			}
		}
		if (protectCenter == null) return;

		bool drawnRing = false;
		for (int i = 0; i < World.Units.Count; i++)
		{
			var target = World.Units[i];
			if (!target.IsAlive || target.Faction == World.PlayerFaction) continue;
			if (!target.IsAirUnit) continue;

			if (SimulationWorld.CalculateClosestPointOfApproach(target, protectCenter, out double cpaKm, out double timeToCpa))
			{
				if (timeToCpa > 0.0 && timeToCpa <= 45.0 && cpaKm <= 15.0)
				{
					if (!drawnRing)
					{
						PointF centerPt = ToScreen(protectCenter.X, protectCenter.Y);
						float ringRadiusPx = 15.0f * PixelsPerKm;
						graphics.DrawEllipse(MapRenderPool.CriticalBreachPen, centerPt.X - ringRadiusPx, centerPt.Y - ringRadiusPx, ringRadiusPx * 2f, ringRadiusPx * 2f);
						drawnRing = true;
					}

					PointF tgtPt = ToScreen(target.X, target.Y);
					string warnText = $"⚠️ 临界逼近: T-{timeToCpa:F0}s (CPA {cpaKm:F1}km)";
					SizeF wSize = graphics.MeasureString(warnText, MapRenderPool.AspectFont);
					float wx = tgtPt.X - wSize.Width * 0.5f;
					float wy = tgtPt.Y + 12f;
					graphics.FillRectangle(MapRenderPool.HudBackdropBrush, wx - 2f, wy - 1f, wSize.Width + 4f, wSize.Height + 2f);
					graphics.DrawRectangle(MapRenderPool.OutlinePen, wx - 2f, wy - 1f, wSize.Width + 4f, wSize.Height + 2f);
					graphics.DrawString(warnText, MapRenderPool.AspectFont, MapRenderPool.CpaWarningBrush, wx, wy);
				}
			}
		}
	}

	private void DrawUnits(Graphics graphics, double minXKm, double maxXKm, double minYKm, double maxYKm)
	{
		_cachedDefenderCount = 0;
		_cachedAttackerCount = 0;
		_miniDefenderRects.Clear();
		_miniAttackerRects.Clear();
		_miniSelectedRects.Clear();
		_lodDefenderRects.Clear();
		_lodAttackerRects.Clear();
		bool flag = _zoom < 0.75f;
		bool flag2 = SelectedUnits.Count > 0;
		int num = SelectedUnit?.Id ?? (-1);
		int num2 = HoveredUnit?.Id ?? (-1);
		double num3 = Math.Max(1.0, World.MapWidthKm);
		double num4 = Math.Max(1.0, World.MapHeightKm);
		RectangleF minimapScreenBounds = GetMinimapScreenBounds();
		float num5 = minimapScreenBounds.X + 8f;
		float num6 = minimapScreenBounds.Y + 20f;
		float num7 = minimapScreenBounds.Width - 16f;
		float num8 = minimapScreenBounds.Height - 26f;
		List<Unit> units = World.Units;
		for (int i = 0; i < units.Count; i++)
		{
			Unit unit = units[i];
			if (!unit.IsAlive)
			{
				continue;
			}
			bool flag3 = unit.Faction == Faction.Defender;
			if (flag3)
			{
				_cachedDefenderCount++;
			}
			else
			{
				_cachedAttackerCount++;
			}
			bool flag4 = num == unit.Id || (flag2 && IsUnitSelected(unit.Id));
			bool flag5 = flag4 || num2 == unit.Id;
			if (ShowMinimap)
			{
				float num9 = num5 + (float)(unit.X / num3 * (double)num7);
				float num10 = num6 + (float)(unit.Y / num4 * (double)num8);
				if (flag4)
				{
					_miniSelectedRects.Add(new RectangleF(num9 - 2f, num10 - 2f, 4f, 4f));
				}
				else if (flag3)
				{
					_miniDefenderRects.Add(new RectangleF(num9 - 1.5f, num10 - 1.5f, 3f, 3f));
				}
				else
				{
					_miniAttackerRects.Add(new RectangleF(num9 - 1.5f, num10 - 1.5f, 3f, 3f));
				}
			}
			if (!flag5 && (unit.X < minXKm || unit.X > maxXKm || unit.Y < minYKm || unit.Y > maxYKm))
			{
				continue;
			}
			if (flag && !flag5)
			{
				double x = unit.X;
				double y = unit.Y;
				if (World.UsesFogOfWar && !flag3)
				{
					RadarContact? playerUnitContact = World.GetPlayerUnitContact(unit);
					if (!playerUnitContact.HasValue)
					{
						continue;
					}
					RadarContact valueOrDefault = playerUnitContact.GetValueOrDefault();
					if (!valueOrDefault.HasPrecisePosition)
					{
						continue;
					}
					x = valueOrDefault.X;
					y = valueOrDefault.Y;
				}
				PointF pointF = ToScreen(x, y);
				RectangleF item = new RectangleF(pointF.X - 2.5f, pointF.Y - 2.5f, 5f, 5f);
				if (flag3)
				{
					_lodDefenderRects.Add(item);
				}
				else
				{
					_lodAttackerRects.Add(item);
				}
				continue;
			}
			RadarContact? playerUnitContact2 = World.GetPlayerUnitContact(unit);
			if (!playerUnitContact2.HasValue || !playerUnitContact2.GetValueOrDefault().HasPrecisePosition)
			{
				continue;
			}
			RadarContact value = playerUnitContact2.Value;
			PointF pointF2 = ToScreen(value.X, value.Y);
			Color color = (flag3 ? MapRenderPool.DefenderColor : MapRenderPool.AttackerColor);
			if (value.IsIdentified)
			{
				DrawNatoSymbol(graphics, unit, pointF2, color, flag4);
				DrawHealthBar(graphics, unit, pointF2, color);
			}
			else
			{
				DrawUnknownTrack(graphics, pointF2, unit.IsAirUnit, value.IsClassified, flag4);
			}
			if (flag4 && flag3)
			{
				string prefLabel = unit.AmmoPreference switch
				{
					AmmoPreference.HypersonicPriority => "🎯 弹种: 反高超优先",
					AmmoPreference.CruisePriority => "🎯 弹种: 反巡航优先",
					AmmoPreference.BallisticPriority => "🎯 弹种: 反弹道优先",
					_ => "🎯 弹种: 自动均衡"
				};
				Brush prefBrush = unit.AmmoPreference switch
				{
					AmmoPreference.HypersonicPriority => MapRenderPool.AmmoPrefHypersonicBrush,
					AmmoPreference.CruisePriority => MapRenderPool.AmmoPrefCruiseBrush,
					AmmoPreference.BallisticPriority => MapRenderPool.AmmoPrefBallisticBrush,
					_ => MapRenderPool.AmmoPrefAutoBrush
				};
				SizeF pSize = graphics.MeasureString(prefLabel, MapRenderPool.AmmoPrefFont);
				float px = pointF2.X - pSize.Width * 0.5f;
				float py = pointF2.Y - 32f - pSize.Height;
				graphics.FillRectangle(MapRenderPool.HudBackdropBrush, px - 2f, py - 1f, pSize.Width + 4f, pSize.Height + 2f);
				graphics.DrawRectangle(MapRenderPool.OutlinePen, px - 2f, py - 1f, pSize.Width + 4f, pSize.Height + 2f);
				graphics.DrawString(prefLabel, MapRenderPool.AmmoPrefFont, prefBrush, px, py);
			}

			// UX-43: 战机/预警机雷达告警接收机 (RWR) 相对方位玫瑰盘与威胁频标
			if (flag4 && unit.IsAirUnit && ShowRwrOverlay)
			{
				World.GetActiveRwrThreats(unit, _reusableRwrList);
				float rwrCx = pointF2.X + 38f;
				float rwrCy = pointF2.Y - 24f;
				float rwrRadius = 22f;

				// 绘制 RWR 玫瑰底盘与同心警戒环
				graphics.FillEllipse(MapRenderPool.RwrRoseBrush, rwrCx - rwrRadius, rwrCy - rwrRadius, rwrRadius * 2f, rwrRadius * 2f);
				graphics.DrawEllipse(MapRenderPool.RwrRosePen, rwrCx - rwrRadius, rwrCy - rwrRadius, rwrRadius * 2f, rwrRadius * 2f);
				graphics.DrawEllipse(MapRenderPool.RadarOrientationPen, rwrCx - rwrRadius * 0.5f, rwrCy - rwrRadius * 0.5f, rwrRadius, rwrRadius);
				graphics.DrawLine(MapRenderPool.RadarOrientationPen, rwrCx, rwrCy - rwrRadius, rwrCx, rwrCy + rwrRadius);
				graphics.DrawLine(MapRenderPool.RadarOrientationPen, rwrCx - rwrRadius, rwrCy, rwrCx + rwrRadius, rwrCy);

				string rwrHeader = $"RWR [{_reusableRwrList.Count}]";
				graphics.DrawString(rwrHeader, MapRenderPool.RwrFont, Brushes.Cyan, rwrCx - rwrRadius, rwrCy - rwrRadius - 12f);

				// 绘制各来袭辐射源频标与射线
				for (int trIdx = 0; trIdx < _reusableRwrList.Count; trIdx++)
				{
					var threat = _reusableRwrList[trIdx];
					// 相对当前机头航向的方位角：0 度为正机头（向上）
					double rad = (threat.BearingDegrees - 90.0) * Math.PI / 180.0;
					float threatDist = (float)(rwrRadius * (0.35 + 0.65 * Math.Clamp(threat.ThreatLevel, 0.0, 1.0)));
					float tx = rwrCx + (float)(Math.Cos(rad) * threatDist);
					float ty = rwrCy + (float)(Math.Sin(rad) * threatDist);

					graphics.DrawLine(MapRenderPool.RwrStrobePen, rwrCx, rwrCy, tx, ty);
					string bandChar = threat.Band switch
					{
						RadarBand.X => "X",
						RadarBand.S => "S",
						RadarBand.C => "C",
						RadarBand.L => "L",
						_ => "K"
					};
					graphics.DrawString(bandChar, MapRenderPool.RwrFont, threat.ThreatLevel >= 0.8 ? Brushes.Red : Brushes.Yellow, tx - 4f, ty - 5f);
				}
			}
			if (!flag3 && unit.IsAirUnit)
			{
				double num11 = double.MaxValue;
				List<Unit> units2 = World.Units;
				for (int j = 0; j < units2.Count; j++)
				{
					Unit unit2 = units2[j];
					if (unit2.IsAlive && unit2.Faction == World.PlayerFaction)
					{
						double num12 = SimulationWorld.Distance(unit.X, unit.Y, unit2.X, unit2.Y);
						if (num12 < num11)
						{
							num11 = num12;
						}
					}
				}
				string text;
				Brush brush;
				if (((unit.MaxSpeedKph > 0.0) ? (unit.MaxSpeedKph / 3600.0) : 0.25) >= 1.5 || num11 < 80.0)
				{
					text = "\ud83d\udd34 极危";
					brush = MapRenderPool.ThreatCriticalBrush;
				}
				else if (num11 < 160.0)
				{
					text = "\ud83d\udfe0 高危";
					brush = MapRenderPool.ThreatHighBrush;
				}
				else
				{
					text = "\ud83d\udfe1 中危";
					brush = MapRenderPool.ThreatMediumBrush;
				}
				SizeF sizeF = graphics.MeasureString(text, MapRenderPool.ThreatFont);
				RectangleF rect = new RectangleF(pointF2.X - sizeF.Width * 0.5f, pointF2.Y - 26f, sizeF.Width + 4f, sizeF.Height);
				graphics.FillRectangle(brush, rect);
				graphics.DrawRectangle(Pens.DimGray, rect.X, rect.Y, rect.Width, rect.Height);
				graphics.DrawString(text, MapRenderPool.ThreatFont, Brushes.White, rect.X + 2f, rect.Y);
			}
			if (unit.Faction != World.PlayerFaction && unit.IsAirUnit)
			{
				int targetRadarTrackingSourceCount = World.GetTargetRadarTrackingSourceCount(unit);
				if (targetRadarTrackingSourceCount > 0)
				{
					DrawTrackFusionConfidence(graphics, pointF2, targetRadarTrackingSourceCount);
				}
			}
			if (unit.IsOnPatrol && unit.PatrolPointAX.HasValue && unit.PatrolPointBX.HasValue)
			{
				PointF pt = ToScreen(unit.PatrolPointAX.Value, unit.PatrolPointAY.Value);
				PointF pt2 = ToScreen(unit.PatrolPointBX.Value, unit.PatrolPointBY.Value);
				graphics.DrawLine(MapRenderPool.GhostLinePen, pt, pt2);
				graphics.DrawRectangle(MapRenderPool.GhostLinePen, pt.X - 3f, pt.Y - 3f, 6f, 6f);
				graphics.DrawRectangle(MapRenderPool.GhostLinePen, pt2.X - 3f, pt2.Y - 3f, 6f, 6f);
				double value2 = SimulationWorld.Distance(unit.PatrolPointAX.Value, unit.PatrolPointAY.Value, unit.PatrolPointBX.Value, unit.PatrolPointBY.Value);
				double bx = (unit.PatrolHeadingToB ? unit.PatrolPointBX.Value : unit.PatrolPointAX.Value);
				double num13 = (unit.PatrolHeadingToB ? unit.PatrolPointBY.Value : unit.PatrolPointAY.Value);
				double num14 = SimulationWorld.Distance(unit.X, unit.Y, bx, num13);
				double num15 = ((unit.MaxSpeedKph > 0.0) ? (unit.MaxSpeedKph / 3600.0) : 0.25);
				double value3 = num14 / Math.Max(0.05, num15);
				double value4 = num15 / 0.34;
				string text2 = $"⇄ 巡航: {value2:F0}km | ETA: {value3:F0}s (M{value4:F1})";
				SizeF sizeF2 = graphics.MeasureString(text2, MapRenderPool.EtaFont);
				RectangleF rect2 = new RectangleF(pointF2.X + 8f, pointF2.Y - 16f, sizeF2.Width + 6f, sizeF2.Height + 2f);
				graphics.FillRectangle(MapRenderPool.EtaBackBrush, rect2);
				graphics.DrawRectangle(Pens.CornflowerBlue, rect2.X, rect2.Y, rect2.Width, rect2.Height);
				graphics.DrawString(text2, MapRenderPool.EtaFont, Brushes.LightCyan, rect2.X + 3f, rect2.Y + 1f);
			}
			if (num2 == unit.Id)
			{
				DrawHoverName(graphics, unit, value, pointF2, color);
			}
		}
		if (_lodDefenderRects.Count > 0 || _lodAttackerRects.Count > 0)
		{
			SmoothingMode smoothingMode = graphics.SmoothingMode;
			graphics.SmoothingMode = SmoothingMode.None;
			if (_lodDefenderRects.Count > 0)
			{
				graphics.FillRectangles(MapRenderPool.DefenderFillBrush, _lodDefenderRects.ToArray());
			}
			if (_lodAttackerRects.Count > 0)
			{
				graphics.FillRectangles(MapRenderPool.AttackerFillBrush, _lodAttackerRects.ToArray());
			}
			graphics.SmoothingMode = smoothingMode;
		}
	}

	private bool IsUnitSelected(int unitId)
	{
		IReadOnlyList<Unit> selectedUnits = SelectedUnits;
		for (int i = 0; i < selectedUnits.Count; i++)
		{
			if (selectedUnits[i].Id == unitId)
			{
				return true;
			}
		}
		return false;
	}

	private void DrawBoxSelection(Graphics graphics)
	{
		if (_isBoxSelecting && !_boxSelectStart.IsEmpty && CurrentMouseLocation.HasValue)
		{
			Point boxSelectStart = _boxSelectStart;
			Point value = CurrentMouseLocation.Value;
			int x = Math.Min(boxSelectStart.X, value.X);
			int y = Math.Min(boxSelectStart.Y, value.Y);
			int width = Math.Abs(value.X - boxSelectStart.X);
			int height = Math.Abs(value.Y - boxSelectStart.Y);
			Rectangle rect = new Rectangle(x, y, width, height);
			graphics.FillRectangle(MapRenderPool.SelectionBoxBrush, rect);
			graphics.DrawRectangle(MapRenderPool.SelectionBoxPen, rect);
		}
	}

	private void DrawGhostPlacementPreview(Graphics graphics)
	{
		if (!CurrentMouseWorldPoint.HasValue || _isBatchDragging)
		{
			return;
		}
		PointF worldPt = CurrentMouseWorldPoint.Value;
		PointF pt = ToScreen(worldPt.X, worldPt.Y);
		AirDefenseBatteryTemplate pendingDeploymentBatteryTemplate = PendingDeploymentBatteryTemplate;
		if ((object)pendingDeploymentBatteryTemplate != null)
		{
			GraphicsState gstate = graphics.Save();
			graphics.SetClip(MapBounds, CombineMode.Intersect);
			try
			{
				IReadOnlyList<AirDefenseBatteryComponent> components = pendingDeploymentBatteryTemplate.Components;
				for (int i = 0; i < components.Count; i++)
				{
					AirDefenseBatteryComponent airDefenseBatteryComponent = components[i];
					if (World.Catalog.TryGetUnit(airDefenseBatteryComponent.UnitDefinitionId, out UnitDefinition unit))
					{
						double num = (double)i * 2.0 * Math.PI / (double)Math.Max(1, components.Count);
						double num2 = ((airDefenseBatteryComponent.DeploymentRadiusKm > 0.0) ? Math.Min(12.0, airDefenseBatteryComponent.DeploymentRadiusKm * 0.4) : 6.0);
						double x = (double)worldPt.X + Math.Cos(num) * num2;
						double y = (double)worldPt.Y + Math.Sin(num) * num2;
						PointF pointF = ToScreen(x, y);
						graphics.FillRectangle(MapRenderPool.GhostFillBrush, pointF.X - 12f, pointF.Y - 8f, 24f, 16f);
						graphics.DrawRectangle(MapRenderPool.GhostLinePen, pointF.X - 12f, pointF.Y - 8f, 24f, 16f);
						graphics.DrawString(unit.Name, MapRenderPool.HudSmallFont, MapRenderPool.LegendBrush, pointF.X - 14f, pointF.Y + 9f);
					}
				}
				string s = $"\ud83c\udff0 防空营预设：{pendingDeploymentBatteryTemplate.Name} ({components.Count}类作战单元)";
				graphics.DrawString(s, MapRenderPool.HudSmallFont, MapRenderPool.GridBrush, pt.X - 30f, pt.Y - 24f);
				return;
			}
			finally
			{
				graphics.Restore(gstate);
			}
		}
		if ((object)PendingDeploymentDefinition == null)
		{
			return;
		}
		UnitDefinition pendingDeploymentDefinition = PendingDeploymentDefinition;
		GraphicsState gstate2 = graphics.Save();
		graphics.SetClip(MapBounds, CombineMode.Intersect);
		try
		{
			TerrainSample terrainAt = World.GetTerrainAt(worldPt.X, worldPt.Y);
			bool flag = terrainAt.IsKnown && terrainAt.WaterCoverage >= 0.45;
			UnitKind kind = pendingDeploymentDefinition.Kind;
			bool flag2 = (uint)(kind - 10) <= 3u;
			bool flag3 = flag2;
			bool flag4 = (flag3 & flag) || (!flag3 && !flag);
			if (pendingDeploymentDefinition.DetectionKm * (double)PixelsPerKm > 2.0)
			{
				DrawGeodesicRangeRing(graphics, worldPt.X, worldPt.Y, pendingDeploymentDefinition.DetectionKm, MapRenderPool.SensorRingPen);
			}
			double num3 = pendingDeploymentDefinition.DefaultLoadout.Select((LoadoutEntry e) => (!World.Catalog.TryGetWeapon(e.WeaponId, out WeaponDefinition weapon)) ? 0.0 : weapon.RangeKm).DefaultIfEmpty(0.0).Max();
			if (num3 * (double)PixelsPerKm > 2.0)
			{
				DrawGeodesicRangeRing(graphics, worldPt.X, worldPt.Y, num3, MapRenderPool.WeaponRingPen);
			}
			if (pendingDeploymentDefinition.PowerDemandKw > 0.0)
			{
				Unit unit2 = (from u in World.Units
					where u.IsAlive && u.Faction == PendingDeploymentFaction && u.Definition.PowerGenerationKw > 0.0
					orderby SimulationWorld.Distance(u.X, u.Y, worldPt.X, worldPt.Y)
					select u).FirstOrDefault();
				if (unit2 != null)
				{
					double num4 = SimulationWorld.Distance(unit2.X, unit2.Y, worldPt.X, worldPt.Y);
					PointF pt2 = ToScreen(unit2.X, unit2.Y);
					bool flag5 = num4 <= 25.0;
					graphics.DrawLine(flag5 ? MapRenderPool.GhostPowerOkPen : MapRenderPool.GhostPowerWarnPen, pt2, pt);
					string s2 = (flag5 ? $"⚡ 预接入电网 ({num4:F1}km)" : $"⚡ 距离电网过远 ({num4:F1}km > 25km)");
					using SolidBrush brush = new SolidBrush(flag5 ? Color.FromArgb(200, 40, 220, 240) : Color.FromArgb(220, 255, 80, 80));
					graphics.DrawString(s2, MapRenderPool.HudSmallFont, brush, pt.X + 16f, pt.Y + 12f);
				}
			}
			if (flag4)
			{
				graphics.FillRectangle(MapRenderPool.GhostFillBrush, pt.X - 16f, pt.Y - 11f, 32f, 22f);
				graphics.DrawRectangle(MapRenderPool.GhostLinePen, pt.X - 16f, pt.Y - 11f, 32f, 22f);
				graphics.DrawString(pendingDeploymentDefinition.Name, MapRenderPool.HudSmallFont, MapRenderPool.WhiteBrush, pt.X + 18f, pt.Y - 10f);
				return;
			}
			graphics.FillRectangle(MapRenderPool.GhostForbiddenBrush, pt.X - 16f, pt.Y - 11f, 32f, 22f);
			graphics.DrawRectangle(MapRenderPool.GhostForbiddenPen, pt.X - 16f, pt.Y - 11f, 32f, 22f);
			string s3 = (flag3 ? "❌ 舰艇仅可部署在水面" : "❌ 地面单位不可部署在水面");
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb(240, 255, 80, 80));
			graphics.DrawString(s3, MapRenderPool.HudSmallFont, brush2, pt.X + 18f, pt.Y - 10f);
		}
		finally
		{
			graphics.Restore(gstate2);
		}
	}

	private void DrawBatchDragPreview(Graphics graphics)
	{
		if (!_isBatchDragging || !CurrentMouseLocation.HasValue || (object)PendingDeploymentDefinition == null)
		{
			return;
		}
		PointF endKm = ToWorld(CurrentMouseLocation.Value);
		IReadOnlyList<PointF> readOnlyList = ((_batchDragMode == BatchDragMode.RectangleGrid) ? BatchPlacementHelper.CalculateRectanglePoints(_batchDragStartWorld, endKm) : BatchPlacementHelper.CalculateLinearPoints(_batchDragStartWorld, endKm));
		GraphicsState gstate = graphics.Save();
		graphics.SetClip(MapBounds, CombineMode.Intersect);
		try
		{
			PointF pt = ToScreen(_batchDragStartWorld.X, _batchDragStartWorld.Y);
			PointF pt2 = CurrentMouseLocation.Value;
			if (_batchDragMode == BatchDragMode.RectangleGrid)
			{
				float x = Math.Min(pt.X, pt2.X);
				float y = Math.Min(pt.Y, pt2.Y);
				float width = Math.Abs(pt2.X - pt.X);
				float height = Math.Abs(pt2.Y - pt.Y);
				graphics.DrawRectangle(MapRenderPool.GhostRectPen, x, y, width, height);
			}
			else
			{
				graphics.DrawLine(MapRenderPool.GhostLinePen, pt, pt2);
			}
			foreach (PointF item in readOnlyList)
			{
				PointF pointF = ToScreen(item.X, item.Y);
				graphics.FillEllipse(MapRenderPool.GhostPointBrush, pointF.X - 4f, pointF.Y - 4f, 8f, 8f);
				graphics.DrawRectangle(MapRenderPool.GhostLinePen, pointF.X - 12f, pointF.Y - 8f, 24f, 16f);
			}
			string value = ((_batchDragMode == BatchDragMode.RectangleGrid) ? "矩形网格防空群" : "线性等距排阵");
			string s = $"[批量部署] {value}: {readOnlyList.Count} 个单位 (松开部署)";
			graphics.DrawString(s, MapRenderPool.HudSmallFont, MapRenderPool.WhiteBrush, pt2.X + 12f, pt2.Y - 20f);
		}
		finally
		{
			graphics.Restore(gstate);
		}
	}

	private void DrawHudAndFpsOverlay(Graphics graphics)
	{
		RectangleF mapBounds = MapBounds;
		string text = $"FPS: {CurrentFps:F1} (目标: {TargetFps}) | 渲染: {LastFrameRenderMs:F1}ms";
		SizeF sizeF = graphics.MeasureString(text, MapRenderPool.FpsFont);
		float num = mapBounds.Right - sizeF.Width - 12f;
		float num2 = mapBounds.Top + 8f;
		graphics.FillRectangle(MapRenderPool.HudBackdropBrush, num - 4f, num2 - 2f, sizeF.Width + 8f, sizeF.Height + 4f);
		graphics.DrawRectangle(MapRenderPool.OutlinePen, num - 4f, num2 - 2f, sizeF.Width + 8f, sizeF.Height + 4f);
		using SolidBrush brush = new SolidBrush((CurrentFps >= 28f) ? Color.FromArgb(220, 100, 255, 160) : Color.FromArgb(240, 255, 90, 90));
		graphics.DrawString(text, MapRenderPool.FpsFont, brush, num, num2);
		int cachedDefenderCount = _cachedDefenderCount;
		int cachedAttackerCount = _cachedAttackerCount;
		string text2 = $"\ud83d\udee1\ufe0f 蓝方兵力: {cachedDefenderCount}  |  ⚔\ufe0f 红方威胁: {cachedAttackerCount}  |  \ud83c\udfaf 弹药在途: {World.Projectiles.Count}";
		SizeF sizeF2 = graphics.MeasureString(text2, MapRenderPool.HudSmallFont);
		float num3 = mapBounds.Left + 12f;
		float num4 = mapBounds.Top + 8f;
		graphics.FillRectangle(MapRenderPool.HudBackdropBrush, num3 - 4f, num4 - 2f, sizeF2.Width + 8f, sizeF2.Height + 4f);
		graphics.DrawRectangle(MapRenderPool.OutlinePen, num3 - 4f, num4 - 2f, sizeF2.Width + 8f, sizeF2.Height + 4f);
		graphics.DrawString(text2, MapRenderPool.HudSmallFont, MapRenderPool.WhiteBrush, num3, num4);
		string text3;
		Brush brush2;
		switch (World.CurrentRoe)
		{
		case RulesOfEngagement.WeaponsFree:
			text3 = "⚖\ufe0f [ROE: 武器自由 FREE]";
			brush2 = MapRenderPool.RoeFreeBrush;
			break;
		case RulesOfEngagement.WeaponsTight:
			text3 = "⚖\ufe0f [ROE: 武器受控 TIGHT]";
			brush2 = MapRenderPool.RoeTightBrush;
			break;
		case RulesOfEngagement.WeaponsHold:
			text3 = "⛔ [ROE: 停火挂起 HOLD]";
			brush2 = MapRenderPool.RoeHoldBrush;
			break;
		default:
			text3 = "⚖\ufe0f [ROE: 未知]";
			brush2 = MapRenderPool.WhiteBrush;
			break;
		}
		SizeF sizeF3 = graphics.MeasureString(text3, MapRenderPool.RoeFont);
		float num5 = num3 + sizeF2.Width + 16f;
		float num6 = num4;
		graphics.FillRectangle(MapRenderPool.HudBackdropBrush, num5 - 4f, num6 - 2f, sizeF3.Width + 8f, sizeF3.Height + 4f);
		graphics.DrawRectangle(MapRenderPool.OutlinePen, num5 - 4f, num6 - 2f, sizeF3.Width + 8f, sizeF3.Height + 4f);
		graphics.DrawString(text3, MapRenderPool.RoeFont, brush2, num5, num6 + 1f);
		if (_hudBannerRemainingTicks <= 0 || string.IsNullOrEmpty(_hudBannerMessage))
		{
			return;
		}
		_hudBannerRemainingTicks--;
		SizeF sizeF4 = graphics.MeasureString(_hudBannerMessage, MapRenderPool.HudLargeFont);
		float num7 = sizeF4.Width + 36f;
		float num8 = sizeF4.Height + 20f;
		float num9 = mapBounds.X + (mapBounds.Width - num7) / 2f;
		float num10 = mapBounds.Y + (mapBounds.Height - num8) / 2f;
		using GraphicsPath path = RoundedRectangle(new RectangleF(num9, num10, num7, num8), 8f);
		using SolidBrush brush3 = new SolidBrush(Color.FromArgb(215, 10, 16, 26));
		using Pen pen = new Pen(Color.FromArgb(200, 100, 200, 255), 1.8f);
		graphics.FillPath(brush3, path);
		graphics.DrawPath(pen, path);
		graphics.DrawString(_hudBannerMessage, MapRenderPool.HudLargeFont, MapRenderPool.WhiteBrush, num9 + 18f, num10 + 10f);
	}

	public RectangleF GetMinimapScreenBounds()
	{
		RectangleF mapBounds = MapBounds;
		return new RectangleF(mapBounds.Right - 175f - 10f, mapBounds.Bottom - 125f - 10f, 175f, 125f);
	}

	private void DrawMinimap(Graphics graphics, double minXKm, double maxXKm, double minYKm, double maxYKm)
	{
		if (!ShowMinimap)
		{
			return;
		}
		RectangleF mapBounds = MapBounds;
		if (mapBounds.Width < 280f || mapBounds.Height < 220f)
		{
			return;
		}
		RectangleF minimapScreenBounds = GetMinimapScreenBounds();
		int num = (int)Math.Max(10f, minimapScreenBounds.Width);
		int num2 = (int)Math.Max(10f, minimapScreenBounds.Height);
		float num3 = minimapScreenBounds.X + 8f;
		float num4 = minimapScreenBounds.Y + 20f;
		float num5 = minimapScreenBounds.Width - 16f;
		float num6 = minimapScreenBounds.Height - 26f;
		double num7 = Math.Max(1.0, World.MapWidthKm);
		double num8 = Math.Max(1.0, World.MapHeightKm);
		if (MinimapOffscreenCacheEnabled)
		{
			if (_minimapOffscreenBitmap == null || _minimapOffscreenBitmap.Width != num || _minimapOffscreenBitmap.Height != num2)
			{
				_minimapOffscreenBitmap?.Dispose();
				_minimapOffscreenBitmap = new Bitmap(num, num2, PixelFormat.Format32bppPArgb);
				_minimapDirty = true;
			}
			if (_minimapDirty || _minimapFrameSkipCounter++ % 3 == 0)
			{
				using (Graphics graphics2 = Graphics.FromImage(_minimapOffscreenBitmap))
				{
					graphics2.Clear(Color.Transparent);
					RectangleF rect = new RectangleF(0f, 0f, minimapScreenBounds.Width, minimapScreenBounds.Height);
					graphics2.FillRectangle(MapRenderPool.MinimapBackdropBrush, rect);
					graphics2.DrawRectangle(MapRenderPool.MinimapBorderPen, rect.X, rect.Y, rect.Width, rect.Height);
					graphics2.DrawString("\ud83d\uddfa\ufe0f 态势小地图 (M切换)", MapRenderPool.MinimapFont, MapRenderPool.GridBrush, 8f, 4f);
					float x = 8f;
					float y = 20f;
					graphics2.FillRectangle(MapRenderPool.HoverBackBrush, x, y, num5, num6);
					graphics2.DrawRectangle(MapRenderPool.GridPen, x, y, num5, num6);
					if (_miniDefenderRects.Count > 0 || _miniAttackerRects.Count > 0 || _miniSelectedRects.Count > 0)
					{
						SmoothingMode smoothingMode = graphics2.SmoothingMode;
						graphics2.SmoothingMode = SmoothingMode.None;
						if (_miniDefenderRects.Count > 0)
						{
							EnsureArrayCapacity(ref _miniDefenderCacheArray, _miniDefenderRects.Count);
							for (int i = 0; i < _miniDefenderRects.Count; i++)
							{
								RectangleF rectangleF = _miniDefenderRects[i];
								_miniDefenderCacheArray[i] = new RectangleF(rectangleF.X - minimapScreenBounds.X, rectangleF.Y - minimapScreenBounds.Y, rectangleF.Width, rectangleF.Height);
							}
							graphics2.FillRectangles(MapRenderPool.MinimapDefenderBrush, _miniDefenderCacheArray.AsSpan(0, _miniDefenderRects.Count));
						}
						if (_miniAttackerRects.Count > 0)
						{
							EnsureArrayCapacity(ref _miniAttackerCacheArray, _miniAttackerRects.Count);
							for (int j = 0; j < _miniAttackerRects.Count; j++)
							{
								RectangleF rectangleF2 = _miniAttackerRects[j];
								_miniAttackerCacheArray[j] = new RectangleF(rectangleF2.X - minimapScreenBounds.X, rectangleF2.Y - minimapScreenBounds.Y, rectangleF2.Width, rectangleF2.Height);
							}
							graphics2.FillRectangles(MapRenderPool.MinimapAttackerBrush, _miniAttackerCacheArray.AsSpan(0, _miniAttackerRects.Count));
						}
						if (_miniSelectedRects.Count > 0)
						{
							EnsureArrayCapacity(ref _miniSelectedCacheArray, _miniSelectedRects.Count);
							for (int k = 0; k < _miniSelectedRects.Count; k++)
							{
								RectangleF rectangleF3 = _miniSelectedRects[k];
								_miniSelectedCacheArray[k] = new RectangleF(rectangleF3.X - minimapScreenBounds.X, rectangleF3.Y - minimapScreenBounds.Y, rectangleF3.Width, rectangleF3.Height);
							}
							graphics2.FillRectangles(MapRenderPool.MinimapSelectedBrush, _miniSelectedCacheArray.AsSpan(0, _miniSelectedRects.Count));
						}
						graphics2.SmoothingMode = smoothingMode;
					}
				}
				_minimapDirty = false;
			}
			graphics.DrawImageUnscaled(_minimapOffscreenBitmap, (int)minimapScreenBounds.X, (int)minimapScreenBounds.Y);
		}
		else
		{
			graphics.FillRectangle(MapRenderPool.MinimapBackdropBrush, minimapScreenBounds);
			graphics.DrawRectangle(MapRenderPool.MinimapBorderPen, minimapScreenBounds.X, minimapScreenBounds.Y, minimapScreenBounds.Width, minimapScreenBounds.Height);
			graphics.DrawString("\ud83d\uddfa\ufe0f 态势小地图 (M切换)", MapRenderPool.MinimapFont, MapRenderPool.GridBrush, minimapScreenBounds.X + 8f, minimapScreenBounds.Y + 4f);
			graphics.FillRectangle(MapRenderPool.HoverBackBrush, num3, num4, num5, num6);
			graphics.DrawRectangle(MapRenderPool.GridPen, num3, num4, num5, num6);
			if (_miniDefenderRects.Count > 0 || _miniAttackerRects.Count > 0 || _miniSelectedRects.Count > 0)
			{
				SmoothingMode smoothingMode2 = graphics.SmoothingMode;
				graphics.SmoothingMode = SmoothingMode.None;
				if (_miniDefenderRects.Count > 0)
				{
					EnsureArrayCapacity(ref _miniDefenderCacheArray, _miniDefenderRects.Count);
					_miniDefenderRects.CopyTo(_miniDefenderCacheArray, 0);
					graphics.FillRectangles(MapRenderPool.MinimapDefenderBrush, _miniDefenderCacheArray.AsSpan(0, _miniDefenderRects.Count));
				}
				if (_miniAttackerRects.Count > 0)
				{
					EnsureArrayCapacity(ref _miniAttackerCacheArray, _miniAttackerRects.Count);
					_miniAttackerRects.CopyTo(_miniAttackerCacheArray, 0);
					graphics.FillRectangles(MapRenderPool.MinimapAttackerBrush, _miniAttackerCacheArray.AsSpan(0, _miniAttackerRects.Count));
				}
				if (_miniSelectedRects.Count > 0)
				{
					EnsureArrayCapacity(ref _miniSelectedCacheArray, _miniSelectedRects.Count);
					_miniSelectedRects.CopyTo(_miniSelectedCacheArray, 0);
					graphics.FillRectangles(MapRenderPool.MinimapSelectedBrush, _miniSelectedCacheArray.AsSpan(0, _miniSelectedRects.Count));
				}
				graphics.SmoothingMode = smoothingMode2;
			}
		}
		float num9 = num3 + (float)(Math.Clamp(minXKm + 30.0, 0.0, num7) / num7 * (double)num5);
		float num10 = num4 + (float)(Math.Clamp(minYKm + 30.0, 0.0, num8) / num8 * (double)num6);
		float num11 = num3 + (float)(Math.Clamp(maxXKm - 30.0, 0.0, num7) / num7 * (double)num5);
		float num12 = num4 + (float)(Math.Clamp(maxYKm - 30.0, 0.0, num8) / num8 * (double)num6);
		float width = Math.Max(4f, num11 - num9);
		float height = Math.Max(4f, num12 - num10);
		graphics.DrawRectangle(MapRenderPool.MinimapFrustumPen, num9, num10, width, height);
	}

	private static void EnsureArrayCapacity(ref RectangleF[] array, int requiredCount)
	{
		if (array.Length < requiredCount)
		{
			int newSize = Math.Max(requiredCount, array.Length * 2);
			Array.Resize(ref array, newSize);
		}
	}

	private static void DrawTrackFusionConfidence(Graphics graphics, PointF pt, int sources)
	{
		if (sources > 0)
		{
			// UX-45: 多雷达超分辨率误差协方差椭圆
			(float semiMajor, float semiMinor, _) = SimulationWorld.CalculateTrackCovarianceEllipse(sources, 50.0);
			float ew = Math.Clamp(semiMajor * 12f, 10f, 48f);
			float eh = Math.Clamp(semiMinor * 12f, 6f, 24f);
			graphics.DrawEllipse(MapRenderPool.ErrorEllipsePen, pt.X - ew * 0.5f, pt.Y - eh * 0.5f, ew, eh);

			switch (sources)
			{
			case 1:
			{
				graphics.DrawArc(MapRenderPool.TrackConfidenceLowPen, pt.X - 16f, pt.Y - 16f, 32f, 32f, 210f, 120f);
				string text3 = "1-TRK";
				SizeF sizeF3 = graphics.MeasureString(text3, MapRenderPool.TrackConfidenceFont);
				RectangleF rect3 = new RectangleF(pt.X - sizeF3.Width * 0.5f, pt.Y + 16f, sizeF3.Width + 4f, sizeF3.Height);
				graphics.FillRectangle(MapRenderPool.TrackConfidenceBadgeBrush, rect3);
				graphics.DrawString(text3, MapRenderPool.TrackConfidenceFont, Brushes.Yellow, rect3.X + 2f, rect3.Y);
				break;
			}
			case 2:
			{
				graphics.DrawArc(MapRenderPool.TrackConfidenceMedPen, pt.X - 16f, pt.Y - 16f, 32f, 32f, 200f, 140f);
				graphics.DrawArc(MapRenderPool.TrackConfidenceMedPen, pt.X - 20f, pt.Y - 20f, 40f, 40f, 200f, 140f);
				string text2 = "2-FUSED";
				SizeF sizeF2 = graphics.MeasureString(text2, MapRenderPool.TrackConfidenceFont);
				RectangleF rect2 = new RectangleF(pt.X - sizeF2.Width * 0.5f, pt.Y + 16f, sizeF2.Width + 4f, sizeF2.Height);
				graphics.FillRectangle(MapRenderPool.TrackConfidenceBadgeBrush, rect2);
				graphics.DrawString(text2, MapRenderPool.TrackConfidenceFont, Brushes.Cyan, rect2.X + 2f, rect2.Y);
				break;
			}
			default:
			{
				graphics.DrawArc(MapRenderPool.TrackConfidenceHighPen, pt.X - 16f, pt.Y - 16f, 32f, 32f, 190f, 160f);
				graphics.DrawArc(MapRenderPool.TrackConfidenceHighPen, pt.X - 20f, pt.Y - 20f, 40f, 40f, 190f, 160f);
				graphics.DrawArc(MapRenderPool.TrackConfidenceHighPen, pt.X - 24f, pt.Y - 24f, 48f, 48f, 190f, 160f);
				string text = $"GRID-{sources}FUSED";
				SizeF sizeF = graphics.MeasureString(text, MapRenderPool.TrackConfidenceFont);
				RectangleF rect = new RectangleF(pt.X - sizeF.Width * 0.5f, pt.Y + 16f, sizeF.Width + 4f, sizeF.Height);
				graphics.FillRectangle(MapRenderPool.TrackConfidenceBadgeBrush, rect);
				graphics.DrawString(text, MapRenderPool.TrackConfidenceFont, Brushes.Lime, rect.X + 2f, rect.Y);
				break;
			}
			}
		}
	}

	private static void DrawUnknownTrack(Graphics graphics, PointF point, bool airborne, bool classified, bool selected)
	{
		graphics.FillEllipse(MapRenderPool.UnknownFillBrush, point.X - 12f, point.Y - 12f, 24f, 24f);
		graphics.DrawEllipse(selected ? MapRenderPool.SelectedWhitePen : MapRenderPool.UnknownPen, point.X - 12f, point.Y - 12f, 24f, 24f);
		if (classified & airborne)
		{
			Pen pen = (selected ? MapRenderPool.SelectedWhitePen : MapRenderPool.UnknownPen);
			graphics.DrawLine(pen, point.X - 7f, point.Y + 2f, point.X + 7f, point.Y + 2f);
			graphics.DrawLine(pen, point.X - 2f, point.Y + 2f, point.X - 6f, point.Y - 5f);
			graphics.DrawLine(pen, point.X - 2f, point.Y + 2f, point.X - 6f, point.Y + 7f);
		}
		else if (classified)
		{
			graphics.DrawRectangle(selected ? MapRenderPool.SelectedWhitePen : MapRenderPool.UnknownPen, point.X - 6f, point.Y - 5f, 12f, 10f);
		}
		else
		{
			graphics.FillEllipse(MapRenderPool.UnknownDotBrush, point.X - 2f, point.Y - 2f, 4f, 4f);
		}
		if (selected)
		{
			graphics.DrawEllipse(MapRenderPool.SelectedWhitePen, point.X - 19f, point.Y - 19f, 38f, 38f);
		}
	}

	private static void DrawHealthBar(Graphics graphics, Unit unit, PointF point, Color color)
	{
		float num = (float)Math.Clamp(unit.HitPoints / Math.Max(1.0, unit.MaxHitPoints), 0.0, 1.0);
		graphics.FillRectangle(MapRenderPool.HealthEmptyBrush, point.X - 13f, point.Y + 15f, 26f, 3f);
		using SolidBrush brush = new SolidBrush(Color.FromArgb(230, color));
		graphics.FillRectangle(brush, point.X - 13f, point.Y + 15f, 26f * num, 3f);
	}

	private static void DrawNatoSymbol(Graphics graphics, Unit unit, PointF point, Color color, bool isSelected)
	{
		NatoSymbolInfo natoSymbolInfo = NatoSymbology.ForUnit(unit);
		SolidBrush fill = ((unit.Faction == Faction.Defender) ? MapRenderPool.DefenderFillBrush : MapRenderPool.AttackerFillBrush);
		Pen frame;
		if (isSelected)
		{
			frame = MapRenderPool.SelectedWhitePen;
		}
		else
		{
			frame = ((unit.Faction == Faction.Defender) ? MapRenderPool.DefenderPen : MapRenderPool.AttackerPen);
		}
		SolidBrush glyph = (isSelected ? MapRenderPool.WhiteBrush : MapRenderPool.BlackBrush);
		Pen pen = (isSelected ? MapRenderPool.WhitePen2 : MapRenderPool.BlackPen1_45);
		if (isSelected)
		{
			graphics.DrawEllipse(MapRenderPool.SelectionDotPen, point.X - 21f, point.Y - 18f, 42f, 36f);
		}
		DrawNatoFrame(graphics, point, unit.Faction, natoSymbolInfo.Frame, fill, frame);
		DrawNatoFunctionGlyph(graphics, natoSymbolInfo.Graphic, point, glyph, pen);
		if (unit.IsAirUnit)
		{
			DrawDirectionIndicator(graphics, point, unit.HeadingDegrees, pen);
		}
	}

	private static void DrawNatoFrame(Graphics graphics, PointF point, Faction faction, NatoFrameKind frameKind, Brush fill, Pen frame)
	{
		switch (frameKind)
		{
		case NatoFrameKind.LandUnit:
			if (faction == Faction.Defender)
			{
				RectangleF rect2 = new RectangleF(point.X - 16f, point.Y - 11f, 32f, 22f);
				graphics.FillRectangle(fill, rect2);
				graphics.DrawRectangle(frame, rect2.X, rect2.Y, rect2.Width, rect2.Height);
			}
			else
			{
				DrawHostileDiamond(graphics, point, fill, frame);
			}
			break;
		case NatoFrameKind.LandEquipment:
			if (faction == Faction.Defender)
			{
				RectangleF rect = new RectangleF(point.X - 14f, point.Y - 14f, 28f, 28f);
				graphics.FillEllipse(fill, rect);
				graphics.DrawEllipse(frame, rect);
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
		PointF[] points = new PointF[4]
		{
			new PointF(point.X, point.Y - 15f),
			new PointF(point.X + 18f, point.Y),
			new PointF(point.X, point.Y + 15f),
			new PointF(point.X - 18f, point.Y)
		};
		graphics.FillPolygon(fill, points);
		graphics.DrawPolygon(frame, points);
	}

	private static void DrawAirFrame(Graphics graphics, PointF point, Faction faction, Brush fill, Pen frame)
	{
		if (faction == Faction.Defender)
		{
			RectangleF rect = new RectangleF(point.X - 16f, point.Y - 14f, 32f, 50f);
			using GraphicsPath graphicsPath = new GraphicsPath();
			graphicsPath.AddArc(rect, 180f, 180f);
			graphicsPath.AddLine(point.X + 16f, point.Y + 11f, point.X - 16f, point.Y + 11f);
			graphicsPath.CloseFigure();
			graphics.FillPath(fill, graphicsPath);
			graphics.DrawArc(frame, rect, 180f, 180f);
			return;
		}
		PointF[] array = new PointF[5]
		{
			new PointF(point.X - 16f, point.Y + 11f),
			new PointF(point.X - 16f, point.Y - 5f),
			new PointF(point.X, point.Y - 15f),
			new PointF(point.X + 16f, point.Y - 5f),
			new PointF(point.X + 16f, point.Y + 11f)
		};
		using GraphicsPath graphicsPath2 = new GraphicsPath();
		graphicsPath2.AddLines(array);
		graphicsPath2.AddLine(array[^1], array[0]);
		graphicsPath2.CloseFigure();
		graphics.FillPath(fill, graphicsPath2);
		graphics.DrawLines(frame, array);
	}

	private static void DrawNatoFunctionGlyph(Graphics graphics, NatoGraphicKind graphic, PointF point, Brush glyph, Pen pen)
	{
		switch (graphic)
		{
		case NatoGraphicKind.CommandAndControl:
			DrawCenteredText(graphics, "C2", point, glyph, MapRenderPool.CenterText8);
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
			DrawCenteredText(graphics, "A", point, glyph, MapRenderPool.CenterText12);
			break;
		case NatoGraphicKind.FixedWingFighter:
			DrawCenteredText(graphics, "F", point, glyph, MapRenderPool.CenterText12);
			break;
		case NatoGraphicKind.FixedWingFighterBomber:
			DrawCenteredText(graphics, "F/B", point, glyph, MapRenderPool.CenterText8_2);
			break;
		case NatoGraphicKind.RotaryWing:
			DrawRotaryWingGlyph(graphics, point, glyph, pen);
			break;
		case NatoGraphicKind.AirMissile:
		case NatoGraphicKind.BallisticMissile:
			DrawMissileGlyph(graphics, point, glyph, pen, graphic == NatoGraphicKind.BallisticMissile);
			break;
		default:
			DrawCenteredText(graphics, "?", point, glyph, MapRenderPool.CenterText11);
			break;
		}
	}

	private static void DrawAirDefenseMissileLauncher(Graphics graphics, PointF point, Pen pen)
	{
		graphics.DrawArc(pen, point.X - 6f, point.Y - 11f, 12f, 8f, 180f, 180f);
		graphics.DrawLine(pen, point.X - 6f, point.Y - 7f, point.X - 6f, point.Y + 9f);
		graphics.DrawLine(pen, point.X + 6f, point.Y - 7f, point.X + 6f, point.Y + 9f);
		graphics.DrawLine(pen, point.X, point.Y - 12f, point.X, point.Y + 7f);
		graphics.DrawLine(pen, point.X - 6f, point.Y + 4f, point.X + 6f, point.Y + 4f);
		graphics.DrawArc(pen, point.X - 6f, point.Y + 5f, 12f, 7f, 180f, 180f);
	}

	private static void DrawAirDefenseGun(Graphics graphics, PointF point, Pen pen)
	{
		graphics.DrawLine(pen, point.X, point.Y - 12f, point.X, point.Y + 9f);
		graphics.DrawLine(pen, point.X - 7f, point.Y - 5f, point.X + 7f, point.Y - 5f);
		graphics.DrawLine(pen, point.X - 7f, point.Y + 1f, point.X + 7f, point.Y + 1f);
		graphics.DrawLine(pen, point.X - 7f, point.Y + 7f, point.X + 7f, point.Y + 7f);
		graphics.DrawArc(pen, point.X - 7f, point.Y + 6f, 14f, 8f, 180f, 180f);
	}

	private static void DrawRadarGlyph(Graphics graphics, PointF point, Pen pen)
	{
		graphics.DrawArc(pen, point.X - 12f, point.Y - 9f, 19f, 18f, 155f, 110f);
		InlineArray4<PointF> buffer = default;
		buffer[0] = new PointF(point.X - 9f, point.Y - 1f);
		buffer[1] = new PointF(point.X + 1f, point.Y - 5f);
		buffer[2] = new PointF(point.X + 1f, point.Y + 2f);
		buffer[3] = new PointF(point.X + 10f, point.Y - 3f);
		graphics.DrawLines(pen, buffer);
	}

	private static void DrawElectronicWarfareGlyph(Graphics graphics, PointF point, Brush glyph, Pen pen)
	{
		DrawCenteredText(graphics, "EW", new PointF(point.X, point.Y + 3f), glyph, MapRenderPool.CenterText8);
		graphics.DrawArc(pen, point.X - 12f, point.Y - 12f, 9f, 7f, 180f, 180f);
		graphics.DrawArc(pen, point.X - 5f, point.Y - 14f, 10f, 9f, 180f, 180f);
		graphics.DrawArc(pen, point.X + 3f, point.Y - 12f, 9f, 7f, 180f, 180f);
	}

	private static void DrawSurfaceToSurfaceLauncher(Graphics graphics, PointF point, Pen pen)
	{
		graphics.DrawArc(pen, point.X - 8f, point.Y - 11f, 16f, 8f, 180f, 180f);
		graphics.DrawLine(pen, point.X - 8f, point.Y - 7f, point.X - 8f, point.Y + 9f);
		graphics.DrawLine(pen, point.X + 8f, point.Y - 7f, point.X + 8f, point.Y + 9f);
		graphics.DrawLine(pen, point.X, point.Y - 12f, point.X, point.Y + 9f);
		graphics.DrawLine(pen, point.X - 8f, point.Y, point.X + 8f, point.Y);
		graphics.DrawLine(pen, point.X - 8f, point.Y + 6f, point.X + 8f, point.Y + 6f);
	}

	private static void DrawRotaryWingGlyph(Graphics graphics, PointF point, Brush glyph, Pen pen)
	{
		PointF[] points = new PointF[3]
		{
			new PointF(point.X - 11f, point.Y - 5f),
			new PointF(point.X - 1f, point.Y),
			new PointF(point.X - 11f, point.Y + 5f)
		};
		PointF[] points2 = new PointF[3]
		{
			new PointF(point.X + 11f, point.Y - 5f),
			new PointF(point.X + 1f, point.Y),
			new PointF(point.X + 11f, point.Y + 5f)
		};
		graphics.FillPolygon(glyph, points);
		graphics.FillPolygon(glyph, points2);
		graphics.DrawPolygon(pen, points);
		graphics.DrawPolygon(pen, points2);
	}

	private static void DrawMissileGlyph(Graphics graphics, PointF point, Brush glyph, Pen pen, bool ballistic)
	{
		float num = (ballistic ? 12f : 10f);
		graphics.DrawLine(pen, point.X, point.Y + num / 2f, point.X, point.Y - num / 2f);
		PointF[] points = new PointF[3]
		{
			new PointF(point.X, point.Y - num / 2f - 3f),
			new PointF(point.X - 3f, point.Y - num / 2f + 2f),
			new PointF(point.X + 3f, point.Y - num / 2f + 2f)
		};
		graphics.FillPolygon(glyph, points);
		graphics.DrawPolygon(pen, points);
		if (ballistic)
		{
			graphics.DrawArc(pen, point.X - 7f, point.Y + 1f, 14f, 8f, 190f, 160f);
		}
	}

	private static void DrawDirectionIndicator(Graphics graphics, PointF point, double headingDegrees, Pen pen)
	{
		double radians = (headingDegrees - 90.0) * Math.PI / 180.0;
		PointF pt = Offset(point, 20f, radians);
		PointF pt2 = Offset(point, 15f, radians);
		using Pen pen2 = new Pen(Color.FromArgb(180, pen.Color), 1.1f)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.ArrowAnchor
		};
		graphics.DrawLine(pen2, pt2, pt);
	}

	private static void DrawCenteredText(Graphics graphics, string value, PointF point, Brush brush, Font font)
	{
		graphics.DrawString(value, font, brush, point, MapRenderPool.CenterFormat);
	}

	private static void DrawProjectileMarker(Graphics graphics, Projectile projectile, PointF point, Color color)
	{
		NatoSymbolInfo natoSymbolInfo = NatoSymbology.ForProjectile(projectile);
		SolidBrush brush;
		if ((object)natoSymbolInfo != null && natoSymbolInfo.Graphic == NatoGraphicKind.BallisticMissile)
		{
			brush = MapRenderPool.GoldBrush;
		}
		else
		{
			brush = ((projectile.Faction == Faction.Defender) ? MapRenderPool.DefenderBrush : MapRenderPool.AttackerBrush);
		}
		if ((object)natoSymbolInfo == null)
		{
			graphics.FillEllipse(brush, point.X - 2.5f, point.Y - 2.5f, 5f, 5f);
			return;
		}
		double num;
		if (projectile.Trail.Count < 2)
		{
			num = -Math.PI / 2.0;
		}
		else
		{
			List<PointF> trail = projectile.Trail;
			float y = trail[trail.Count - 1].Y;
			List<PointF> trail2 = projectile.Trail;
			double y2 = y - trail2[trail2.Count - 2].Y;
			List<PointF> trail3 = projectile.Trail;
			float x = trail3[trail3.Count - 1].X;
			List<PointF> trail4 = projectile.Trail;
			num = Math.Atan2(y2, x - trail4[trail4.Count - 2].X);
		}
		double num2 = num;
		PointF pointF = Offset(point, 5.5f, num2);
		PointF pointF2 = Offset(point, 3.7f, num2 + Math.PI * 19.0 / 25.0);
		PointF pointF3 = Offset(point, 3.7f, num2 - Math.PI * 19.0 / 25.0);
		InlineArray3<PointF> buffer = default;
		buffer[0] = pointF;
		buffer[1] = pointF2;
		buffer[2] = pointF3;
		graphics.FillPolygon(brush, buffer);
		Pen blackPen1_ = MapRenderPool.BlackPen1_1;
		InlineArray3<PointF> buffer2 = default;
		buffer2[0] = pointF;
		buffer2[1] = pointF2;
		buffer2[2] = pointF3;
		graphics.DrawPolygon(blackPen1_, buffer2);
		if (natoSymbolInfo.Graphic == NatoGraphicKind.BallisticMissile)
		{
			graphics.DrawArc(MapRenderPool.BlackPen1_1, point.X - 6f, point.Y - 2f, 12f, 8f, 190f, 160f);
		}
	}

	private void DrawHoverName(Graphics graphics, Unit unit, RadarContact presentation, PointF point, Color color)
	{
		using Pen pen = new Pen(Color.FromArgb(205, color), 1f);
		NatoSymbolInfo natoSymbolInfo = NatoSymbology.ForUnit(unit);
		string text = (presentation.IsIdentified ? (unit.Definition.Name + "\nSIDC " + natoSymbolInfo.Sidc) : (presentation.Label + "\n" + (presentation.IsClassified ? presentation.Classification : "仅发现：型号/阵营未知")));
		SizeF sizeF = graphics.MeasureString(text, MapRenderPool.HoverFont);
		float x = Math.Min(MapBounds.Right - sizeF.Width - 10f, point.X + 19f);
		float y = Math.Max(MapBounds.Top + 3f, point.Y - sizeF.Height - 15f);
		RectangleF rect = new RectangleF(x, y, sizeF.Width + 8f, sizeF.Height + 5f);
		graphics.FillRectangle(MapRenderPool.HoverBackBrush, rect);
		graphics.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
		graphics.DrawString(text, MapRenderPool.HoverFont, MapRenderPool.WhiteBrush, rect.X + 4f, rect.Y + 2f);
	}

	private void DrawLegend(Graphics graphics)
	{
		RectangleF mapBounds = MapBounds;
		string value = (World.UsesFogOfWar ? (((World.PlayerFaction == Faction.Defender) ? "蓝方" : "红方") + "视角 · 仅己方/已探测目标") : "全图态势");
		string s = $"{((World.Mode == GameMode.Sandbox) ? "沙盒" : "自由对抗")} · {SimulationWorld.FormatMapExtentKm(World.MapWidthKm, World.MapHeightKm)} · 缩放 {Zoom:P0} · {value}";
		string s2 = World.Outcome ?? (World.IsPaused ? "已暂停 [空格键继续] · 点击地图 WASD/F/Home 镜头" : $"模拟运行中 [空格键暂停] · {World.ElapsedSimulationSeconds / 60.0:F1} 分 · {World.Projectiles.Count} 枚在途弹药 · 1~5倍速");
		graphics.DrawString(s, MapRenderPool.LegendFont, MapRenderPool.LegendBrush, mapBounds.X + 8f, mapBounds.Bottom - 39f);
		graphics.DrawString(s2, MapRenderPool.LegendFont, MapRenderPool.LegendBrush, mapBounds.X + 8f, mapBounds.Bottom - 21f);
	}

	private void DrawBlastMarkers(Graphics graphics, double minXKm, double maxXKm, double minYKm, double maxYKm)
	{
		if (_blastMarkers.Count == 0)
		{
			return;
		}
		DateTime utcNow = DateTime.UtcNow;
		lock (_blastMarkers)
		{
			for (int num = _blastMarkers.Count - 1; num >= 0; num--)
			{
				TacticalBlastMarker tacticalBlastMarker = _blastMarkers[num];
				double totalSeconds = (utcNow - tacticalBlastMarker.CreatedAt).TotalSeconds;
				if (totalSeconds >= tacticalBlastMarker.DurationSeconds)
				{
					_blastMarkers.RemoveAt(num);
				}
				else if (!(tacticalBlastMarker.WorldX < minXKm) && !(tacticalBlastMarker.WorldX > maxXKm) && !(tacticalBlastMarker.WorldY < minYKm) && !(tacticalBlastMarker.WorldY > maxYKm))
				{
					float num2 = (float)(totalSeconds / tacticalBlastMarker.DurationSeconds);
					float num3 = Math.Clamp(1f - num2, 0.05f, 1f);
					float num4 = 6f + num2 * 20f;
					PointF pointF = ToScreen(tacticalBlastMarker.WorldX, tacticalBlastMarker.WorldY);
					using Pen pen = new Pen(Color.FromArgb((int)(num3 * 220f), tacticalBlastMarker.MarkerColor), 1.6f);
					graphics.DrawEllipse(pen, pointF.X - num4, pointF.Y - num4, num4 * 2f, num4 * 2f);
					float num5 = Math.Max(2f, 5f * (1f - num2));
					using Pen pen2 = new Pen(Color.FromArgb((int)(num3 * 255f), Color.White), 1.2f);
					graphics.DrawLine(pen2, pointF.X - num5, pointF.Y, pointF.X + num5, pointF.Y);
					graphics.DrawLine(pen2, pointF.X, pointF.Y - num5, pointF.X, pointF.Y + num5);
					if (!string.IsNullOrEmpty(tacticalBlastMarker.Label))
					{
						using SolidBrush brush = new SolidBrush(Color.FromArgb((int)(num3 * 240f), Color.White));
						graphics.DrawString(tacticalBlastMarker.Label, MapRenderPool.BlastFont, brush, pointF.X + num4 + 4f, pointF.Y - 6f);
					}
				}
			}
		}
	}

	private void DrawKillfeed(Graphics graphics)
	{
		if (_killfeed.Count == 0)
		{
			return;
		}
		DateTime utcNow = DateTime.UtcNow;
		RectangleF mapBounds = MapBounds;
		float num = mapBounds.Top + 36f;
		float num2 = mapBounds.Right - 12f;
		lock (_killfeed)
		{
			for (int num3 = _killfeed.Count - 1; num3 >= 0; num3--)
			{
				KillfeedEntry killfeedEntry = _killfeed[num3];
				double totalSeconds = (utcNow - killfeedEntry.CreatedAt).TotalSeconds;
				if (totalSeconds >= killfeedEntry.DurationSeconds)
				{
					_killfeed.RemoveAt(num3);
				}
				else
				{
					float num4 = Math.Clamp(1f - (float)(totalSeconds / killfeedEntry.DurationSeconds), 0.08f, 1f);
					string text = $"{killfeedEntry.Attacker} {killfeedEntry.Action} {killfeedEntry.Victim}";
					SizeF sizeF = graphics.MeasureString(text, MapRenderPool.KillfeedFont);
					float num5 = sizeF.Width + 16f;
					float num6 = sizeF.Height + 6f;
					float num7 = num2 - num5;
					float num8 = num;
					using SolidBrush brush = new SolidBrush(Color.FromArgb((int)(num4 * 200f), 12, 18, 28));
					using Pen pen = new Pen(Color.FromArgb((int)(num4 * 180f), killfeedEntry.Color), 1f);
					using SolidBrush brush2 = new SolidBrush(Color.FromArgb((int)(num4 * 240f), 240, 245, 255));
					using GraphicsPath path = RoundedRectangle(new RectangleF(num7, num8, num5, num6), 4f);
					graphics.FillPath(brush, path);
					graphics.DrawPath(pen, path);
					graphics.DrawString(text, MapRenderPool.KillfeedFont, brush2, num7 + 8f, num8 + 3f);
					num += num6 + 5f;
				}
			}
		}
	}

	private void DrawEngagementBeams(Graphics graphics)
	{
		Unit selectedUnit = SelectedUnit;
		if (selectedUnit == null || !selectedUnit.IsAlive)
		{
			return;
		}
		int num = 0;
		List<Projectile> projectiles = World.Projectiles;
		PointF pt = ToScreen(selectedUnit.X, selectedUnit.Y);
		for (int i = 0; i < projectiles.Count; i++)
		{
			Projectile projectile = projectiles[i];
			if (!projectile.IsAlive || projectile.SourceUnitId != selectedUnit.Id)
			{
				continue;
			}
			num++;
			PointF pointF = ToScreen(projectile.X, projectile.Y);
			graphics.DrawLine(MapRenderPool.EngagementBeamPen, pt, pointF);
			if (!projectile.TargetUnitId.HasValue)
			{
				continue;
			}
			for (int j = 0; j < World.Units.Count; j++)
			{
				Unit unit = World.Units[j];
				if (unit.Id == projectile.TargetUnitId.Value && unit.IsAlive)
				{
					PointF pt2 = ToScreen(unit.X, unit.Y);
					graphics.DrawLine(MapRenderPool.EngagementLeadPen, pointF, pt2);
					graphics.DrawRectangle(MapRenderPool.TargetReticlePen, pt2.X - 5f, pt2.Y - 5f, 10f, 10f);
					break;
				}
			}
		}
		if (selectedUnit.AutoEngagementChannels > 0)
		{
			int num2 = Math.Clamp(selectedUnit.AutoEngagementChannels, 1, 8);
			int num3 = 7;
			int num4 = num2 * (num3 + 3) + 28;
			float num5 = pt.X - (float)num4 / 2f;
			float num6 = pt.Y - 26f;
			using GraphicsPath path = RoundedRectangle(new RectangleF(num5, num6, num4, 14f), 3f);
			graphics.FillPath(MapRenderPool.HoverCardBackdropBrush, path);
			graphics.DrawPath(MapRenderPool.OutlinePen, path);
			graphics.DrawString("CH:", MapRenderPool.MinimapFont, MapRenderPool.LegendBrush, num5 + 3f, num6 + 1f);
			float num7 = num5 + 24f;
			SolidBrush brush = ((num >= num2) ? MapRenderPool.ChannelFullBrush : MapRenderPool.ChannelNormalBrush);
			for (int k = 0; k < num2; k++)
			{
				if (k < num)
				{
					graphics.FillEllipse(brush, num7, num6 + 3.5f, 6f, 6f);
				}
				else
				{
					graphics.DrawEllipse(MapRenderPool.OutlinePen, num7, num6 + 3.5f, 6f, 6f);
				}
				num7 += (float)(num3 + 3);
			}
		}
		List<Unit> units = World.Units;
		for (int l = 0; l < units.Count; l++)
		{
			Unit unit2 = units[l];
			if (!unit2.IsAlive || unit2.Faction != World.PlayerFaction || !unit2.ManualTargetId.HasValue)
			{
				continue;
			}
			Unit unit3 = null;
			for (int m = 0; m < units.Count; m++)
			{
				if (units[m].Id == unit2.ManualTargetId.Value && units[m].IsAlive)
				{
					unit3 = units[m];
					break;
				}
			}
			if (unit3 != null)
			{
				PointF pt3 = ToScreen(unit2.X, unit2.Y);
				PointF pt4 = ToScreen(unit3.X, unit3.Y);
				graphics.DrawLine(MapRenderPool.FocusFirePen, pt3, pt4);
				string text = "\ud83c\udfaf 优先集火";
				SizeF sizeF = graphics.MeasureString(text, MapRenderPool.ThreatFont);
				RectangleF rect = new RectangleF(pt4.X - sizeF.Width * 0.5f, pt4.Y - 38f, sizeF.Width + 4f, sizeF.Height);
				graphics.FillRectangle(MapRenderPool.FocusFireBrush, rect);
				graphics.DrawRectangle(Pens.White, rect.X, rect.Y, rect.Width, rect.Height);
				graphics.DrawString(text, MapRenderPool.ThreatFont, Brushes.White, rect.X + 2f, rect.Y);
			}
		}
	}

	private void DrawTacticalHoverCard(Graphics graphics)
	{
		Unit hoveredUnit = HoveredUnit;
		Projectile hoveredProjectile = HoveredProjectile;
		if (hoveredUnit == null && hoveredProjectile == null)
		{
			return;
		}
		Point point = CurrentMouseLocation ?? new Point(100, 100);
		float num = point.X + 16;
		float num2 = point.Y + 14;
		bool num3 = (hoveredUnit != null && hoveredUnit.Loadout.Any((MountedWeapon m) => m.Definition.Role == WeaponRole.SurfaceToAir)) || (hoveredUnit != null && hoveredUnit.Faction != World.PlayerFaction && hoveredUnit.IsAirUnit);
		float num4 = 230f;
		float num5 = (num3 ? 92 : 76);
		RectangleF mapBounds = MapBounds;
		if (num + num4 > mapBounds.Right - 8f)
		{
			num = (float)point.X - num4 - 12f;
		}
		if (num2 + num5 > mapBounds.Bottom - 8f)
		{
			num2 = (float)point.Y - num5 - 12f;
		}
		using GraphicsPath path = RoundedRectangle(new RectangleF(num, num2, num4, num5), 5f);
		graphics.FillPath(MapRenderPool.HoverCardBackdropBrush, path);
		if (hoveredUnit != null)
		{
			bool flag = hoveredUnit.Faction == World.PlayerFaction;
			graphics.DrawPath(flag ? MapRenderPool.HoverCardBorderPen : MapRenderPool.HoverCardEnemyBorderPen, path);
			string s = (flag ? "[友方]" : "[敌方]") + " " + hoveredUnit.Definition.Name;
			using SolidBrush brush = new SolidBrush(flag ? MapRenderPool.DefenderColor : MapRenderPool.AttackerColor);
			graphics.DrawString(s, MapRenderPool.HoverCardTitleFont, brush, num + 8f, num2 + 6f);
			double value = hoveredUnit.AltitudeKm * 1000.0;
			double maxSpeedKph = hoveredUnit.MaxSpeedKph;
			string s2 = $"高度: {value:F0}m  |  航速: {maxSpeedKph:F0}km/h";
			graphics.DrawString(s2, MapRenderPool.HoverCardBodyFont, MapRenderPool.LegendBrush, num + 8f, num2 + 28f);
			string s3;
			if (hoveredUnit.IsOnPatrol)
			{
				s3 = "战术巡航: 航路点往返巡逻中";
			}
			else if (hoveredUnit.Loadout.Count > 0)
			{
				int num6 = 0;
				int num7 = 0;
				for (int num8 = 0; num8 < hoveredUnit.Loadout.Count; num8++)
				{
					num6 += hoveredUnit.Loadout[num8].RemainingCount;
					num7 += hoveredUnit.Loadout[num8].InitialCount;
				}
				s3 = $"弹药余量: {num6}/{num7}  |  通道: {hoveredUnit.AutoEngagementChannels}";
			}
			else
			{
				s3 = $"HP: {hoveredUnit.HitPoints:F0}/{hoveredUnit.MaxHitPoints:F0}  |  探测: {hoveredUnit.DetectionKm:F0}km";
			}
			graphics.DrawString(s3, MapRenderPool.HoverCardBodyFont, MapRenderPool.WhiteBrush, num + 8f, num2 + 48f);
			if (hoveredUnit.Loadout.Any((MountedWeapon m) => m.Definition.Role == WeaponRole.SurfaceToAir))
			{
				WeaponDefinition definition = hoveredUnit.Loadout.First((MountedWeapon m) => m.Definition.Role == WeaponRole.SurfaceToAir).Definition;
				double value2 = ((definition.MaximumEngagementAltitudeKm > 0.0) ? definition.MaximumEngagementAltitudeKm : Math.Min(35.0, definition.RangeKm * 0.35));
				double value3 = ((definition.RangeKm >= 30.0) ? 0.025 : 0.01);
				string s4 = $"\ud83d\udcd0 射高包络: {value3:F2}~{value2:F1}km AGL ({(definition.InterceptsBallistic ? "反导/防空" : "常规防空")})";
				graphics.DrawString(s4, MapRenderPool.HoverCardBodyFont, Brushes.Aqua, num + 8f, num2 + 68f);
			}
			else if (!flag && hoveredUnit.IsAirUnit)
			{
				int targetRadarTrackingSourceCount = World.GetTargetRadarTrackingSourceCount(hoveredUnit);
				string value4 = ((targetRadarTrackingSourceCount >= 3) ? "高置信度 (High)" : (targetRadarTrackingSourceCount switch
				{
					1 => "单站未融合 (Low)", 
					2 => "双站互验 (Med)", 
					_ => "盲区 (None)", 
				}));
				string s5 = $"\ud83d\udce1 航迹融合: {targetRadarTrackingSourceCount}站网格互联 ({value4})";
				Brush brush2;
				if (targetRadarTrackingSourceCount >= 3)
				{
					brush2 = Brushes.Lime;
				}
				else
				{
					brush2 = ((targetRadarTrackingSourceCount == 2) ? Brushes.Cyan : Brushes.Yellow);
				}
				graphics.DrawString(s5, MapRenderPool.HoverCardBodyFont, brush2, num + 8f, num2 + 68f);
			}
			return;
		}
		if (hoveredProjectile != null)
		{
			bool flag2 = hoveredProjectile.Faction == World.PlayerFaction;
			graphics.DrawPath(flag2 ? MapRenderPool.HoverCardBorderPen : MapRenderPool.HoverCardEnemyBorderPen, path);
			string value5 = (flag2 ? "[友方]" : "[敌方]");
			string s6 = $"{value5} \ud83d\ude80 {hoveredProjectile.Weapon.Name} #{hoveredProjectile.Id}";
			using SolidBrush brush3 = new SolidBrush(flag2 ? MapRenderPool.DefenderColor : MapRenderPool.AttackerColor);
			graphics.DrawString(s6, MapRenderPool.HoverCardTitleFont, brush3, num + 8f, num2 + 6f);
			double value6 = hoveredProjectile.AltitudeKm * 1000.0;
			double value7 = ((hoveredProjectile.CurrentSpeedKmPerSecond > 0.0) ? (hoveredProjectile.CurrentSpeedKmPerSecond / 0.34) : 2.5);
			string s7 = $"高度: {value6:F0}m  |  速度: {value7:F1} Mach";
			graphics.DrawString(s7, MapRenderPool.HoverCardBodyFont, MapRenderPool.LegendBrush, num + 8f, num2 + 28f);
			string s8;
			if (hoveredProjectile.TargetUnitId.HasValue)
			{
				s8 = $"锁定目标: 单位 #{hoveredProjectile.TargetUnitId.Value}";
			}
			else
			{
				s8 = (hoveredProjectile.TargetProjectileId.HasValue ? $"拦截弹体: 导弹 #{hoveredProjectile.TargetProjectileId.Value}" : "自主导引飞行");
			}
			graphics.DrawString(s8, MapRenderPool.HoverCardBodyFont, MapRenderPool.WhiteBrush, num + 8f, num2 + 48f);
			return;
		}
	}

	private void DrawLauncherReadinessGauges(Graphics graphics, double minXKm, double maxXKm, double minYKm, double maxYKm)
	{
		List<Unit> units = World.Units;
		for (int i = 0; i < units.Count; i++)
		{
			Unit unit = units[i];
			if (!unit.IsAlive || unit.Faction != World.PlayerFaction)
			{
				continue;
			}
			UnitKind kind = unit.Definition.Kind;
			bool flag = (((uint)(kind - 1) <= 2u || kind == UnitKind.Spaag || kind == UnitKind.MrbmLauncher) ? true : false);
			if (flag && !(unit.X < minXKm) && !(unit.X > maxXKm) && !(unit.Y < minYKm) && !(unit.Y > maxYKm))
			{
				PointF pointF = ToScreen(unit.X, unit.Y);
				if (unit.CooldownSeconds > 0.0)
				{
					float num = 13f;
					RectangleF rect = new RectangleF(pointF.X - num, pointF.Y - num, num * 2f, num * 2f);
					graphics.DrawEllipse(MapRenderPool.ReloadTrackPen, rect);
					float sweepAngle = Math.Clamp((float)(1.0 - unit.CooldownSeconds / 8.0) * 360f, 15f, 360f);
					graphics.DrawArc(MapRenderPool.ReloadSweepPen, rect, -90f, sweepAngle);
					string s = $"{unit.CooldownSeconds:F1}s";
					graphics.DrawString(s, MapRenderPool.ReloadFont, MapRenderPool.WhiteBrush, pointF.X + num + 2f, pointF.Y - 5f);
				}
				else if ((unit == SelectedUnit || SelectedUnits.Contains(unit)) && unit.Loadout.Any((MountedWeapon m) => m.RemainingCount > 0))
				{
					float num2 = 15f;
					graphics.DrawEllipse(rect: new RectangleF(pointF.X - num2, pointF.Y - num2, num2 * 2f, num2 * 2f), pen: MapRenderPool.LauncherReadyPen);
				}
			}
		}
	}

	private void DrawBatteryAmmoMatrix(Graphics graphics)
	{
		IReadOnlyList<Unit> readOnlyList2;
		if (SelectedUnits.Count <= 0)
		{
			IReadOnlyList<Unit> readOnlyList = ((SelectedUnit != null) ? new List<Unit> { SelectedUnit } : null);
			readOnlyList2 = readOnlyList;
		}
		else
		{
			readOnlyList2 = SelectedUnits;
		}
		IReadOnlyList<Unit> readOnlyList3 = readOnlyList2;
		if (readOnlyList3 == null || readOnlyList3.Count == 0)
		{
			return;
		}
		for (int i = 0; i < readOnlyList3.Count; i++)
		{
			Unit unit = readOnlyList3[i];
			if (!unit.IsAlive || unit.Faction != World.PlayerFaction)
			{
				continue;
			}
			UnitKind kind = unit.Definition.Kind;
			if (((uint)(kind - 1) > 2u && kind != UnitKind.Spaag && kind != UnitKind.MrbmLauncher) || 1 == 0)
			{
				continue;
			}
			int num = 0;
			int num2 = 0;
			for (int j = 0; j < unit.Loadout.Count; j++)
			{
				MountedWeapon mountedWeapon = unit.Loadout[j];
				num += mountedWeapon.InitialCount;
				num2 += mountedWeapon.RemainingCount;
			}
			if (num <= 0)
			{
				continue;
			}
			PointF pointF = ToScreen(unit.X, unit.Y);
			int num3 = Math.Min(num, 8);
			float num4 = 5f;
			float num5 = 7f;
			float num6 = 2f;
			float num7 = (float)num3 * num4 + (float)(num3 - 1) * num6 + 28f;
			float height = num5 + 4f;
			float num8 = pointF.X - num7 * 0.5f;
			float num9 = pointF.Y + 16f;
			RectangleF rect = new RectangleF(num8, num9, num7, height);
			graphics.FillRectangle(MapRenderPool.AmmoSlotBackBrush, rect);
			graphics.DrawRectangle(Pens.SlateGray, rect.X, rect.Y, rect.Width, rect.Height);
			bool flag = unit.GroundWeaponReloadTask?.IsActive ?? false;
			for (int k = 0; k < num3; k++)
			{
				float x = num8 + 2f + (float)k * (num4 + num6);
				float y = num9 + 2f;
				RectangleF rect2 = new RectangleF(x, y, num4, num5);
				if (k < num2)
				{
					graphics.FillRectangle(MapRenderPool.AmmoSlotReadyBrush, rect2);
				}
				else if (flag && k == num2)
				{
					graphics.FillRectangle(MapRenderPool.AmmoSlotReloadBrush, rect2);
				}
				else
				{
					graphics.DrawRectangle(MapRenderPool.AmmoSlotEmptyPen, rect2.X, rect2.Y, rect2.Width, rect2.Height);
				}
			}
			string s = ((num2 == 0) ? "0!" : $"{num2}/{num}");
			Brush brush;
			if (num2 != 0)
			{
				brush = (((double)num2 < (double)num * 0.3) ? Brushes.Gold : Brushes.LightGreen);
			}
			else
			{
				brush = Brushes.Tomato;
			}
			graphics.DrawString(s, MapRenderPool.AmmoSlotFont, brush, num8 + (float)num3 * (num4 + num6) + 3f, num9 + 1f);
		}
	}

	private void DrawElectronicWarfareStrobes(Graphics graphics)
	{
		List<Unit> units = World.Units;
		for (int i = 0; i < units.Count; i++)
		{
			Unit unit = units[i];
			if (!unit.IsAlive || unit.Faction == World.PlayerFaction || unit.Definition.Kind != UnitKind.Aircraft)
			{
				continue;
			}
			bool flag = unit.Definition.ElectronicWarfareFunctions.HasFlag(ElectronicWarfareFunction.RadarNoiseJamming);
			if (!flag)
			{
				for (int j = 0; j < unit.Loadout.Count; j++)
				{
					if (unit.Loadout[j].Definition.ElectronicWarfareFunctions.HasFlag(ElectronicWarfareFunction.RadarNoiseJamming))
					{
						flag = true;
						break;
					}
				}
			}
			if (!flag)
			{
				continue;
			}
			double num = ((unit.Definition.ElectronicWarfareRadiusKm > 0.0) ? unit.Definition.ElectronicWarfareRadiusKm : 180.0);
			PointF pt = ToScreen(unit.X, unit.Y);
			for (int k = 0; k < units.Count; k++)
			{
				Unit unit2 = units[k];
				if (unit2.IsAlive && unit2.Faction == World.PlayerFaction && unit2.Definition.HasControllableRadarEmissionCapabilityFor(unit2.DetectionKm) && unit2.RadarEmissionEnabled)
				{
					double num2 = SimulationWorld.Distance(unit.X, unit.Y, unit2.X, unit2.Y);
					if (!(num2 > num))
					{
						PointF pt2 = ToScreen(unit2.X, unit2.Y);
						graphics.DrawLine(MapRenderPool.EwStrobePen, pt2, pt);
						float num3 = (pt2.X + pt.X) * 0.5f;
						float num4 = (pt2.Y + pt.Y) * 0.5f;
						double num5 = (Math.Atan2(unit.X - unit2.X, 0.0 - (unit.Y - unit2.Y)) * 180.0 / Math.PI + 360.0) % 360.0;
						string text = $"⚡ EW 频标: {num5:0}° ({num2:0}km)";
						SizeF sizeF = graphics.MeasureString(text, MapRenderPool.EwFont);
						RectangleF rect = new RectangleF(num3 - sizeF.Width * 0.5f, num4 - sizeF.Height * 0.5f, sizeF.Width + 4f, sizeF.Height + 2f);
						graphics.FillRectangle(MapRenderPool.EwBadgeBrush, rect);
						graphics.DrawRectangle(Pens.Magenta, rect.X, rect.Y, rect.Width, rect.Height);
						graphics.DrawString(text, MapRenderPool.EwFont, Brushes.White, rect.X + 2f, rect.Y + 1f);
						float num6 = (float)Math.Min(num2 * (double)PixelsPerKm, 250.0);
						float num7 = (float)(num5 - 90.0);
						RectangleF rectangleF = new RectangleF(pt.X - num6, pt.Y - num6, num6 * 2f, num6 * 2f);
						graphics.FillPie(MapRenderPool.EwConeBrush, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height, num7 + 180f - 18f, 36f);
					}
				}
			}
		}
	}

	private void DrawFieldForwardArmingPoints(Graphics graphics)
	{
		List<Unit> units = World.Units;
		for (int i = 0; i < units.Count; i++)
		{
			Unit unit = units[i];
			if (unit.IsAlive && unit.Faction == World.PlayerFaction && unit.IsDeployedAsFarp)
			{
				PointF pointF = ToScreen(unit.X, unit.Y);
				float num = (float)(3.5 * (double)PixelsPerKm);
				if (num > 3f)
				{
					RectangleF rect = new RectangleF(pointF.X - num, pointF.Y - num, num * 2f, num * 2f);
					graphics.FillEllipse(MapRenderPool.FarpZoneBrush, rect);
					graphics.DrawEllipse(MapRenderPool.FarpRingPen, rect);
				}
				string text = "⛺ [FARP 野战补给站] 2x 快速装填";
				SizeF sizeF = graphics.MeasureString(text, MapRenderPool.FarpFont);
				RectangleF rect2 = new RectangleF(pointF.X - sizeF.Width * 0.5f, pointF.Y - 28f, sizeF.Width + 4f, sizeF.Height + 2f);
				graphics.FillRectangle(MapRenderPool.FarpBadgeBrush, rect2);
				graphics.DrawRectangle(Pens.LimeGreen, rect2.X, rect2.Y, rect2.Width, rect2.Height);
				graphics.DrawString(text, MapRenderPool.FarpFont, Brushes.White, rect2.X + 2f, rect2.Y + 1f);
			}
		}
	}

	private void DrawDualStationTriangulationStrobes(Graphics graphics)
	{
		List<Unit> units = World.Units;
		for (int i = 0; i < units.Count; i++)
		{
			Unit unit = units[i];
			if (!unit.IsAlive || unit.Faction == World.PlayerFaction)
			{
				continue;
			}
			bool flag = unit.Definition.ElectronicWarfareFunctions.HasFlag(ElectronicWarfareFunction.RadarNoiseJamming);
			if (!flag)
			{
				for (int j = 0; j < unit.Loadout.Count; j++)
				{
					if (unit.Loadout[j].Definition.ElectronicWarfareFunctions.HasFlag(ElectronicWarfareFunction.RadarNoiseJamming))
					{
						flag = true;
						break;
					}
				}
			}
			if (!flag)
			{
				continue;
			}
			double num = ((unit.Definition.ElectronicWarfareRadiusKm > 0.0) ? unit.Definition.ElectronicWarfareRadiusKm : 180.0);
			List<Unit> list = new List<Unit>();
			for (int k = 0; k < units.Count; k++)
			{
				Unit unit2 = units[k];
				if (unit2.IsAlive && unit2.Faction == World.PlayerFaction && unit2.Definition.HasControllableRadarEmissionCapabilityFor(unit2.DetectionKm) && unit2.RadarEmissionEnabled && SimulationWorld.Distance(unit.X, unit.Y, unit2.X, unit2.Y) <= num)
				{
					list.Add(unit2);
				}
			}
			if (list.Count < 2)
			{
				continue;
			}
			Unit unit3 = list[0];
			Unit unit4 = list[1];
			double num2 = Math.Atan2(unit.X - unit3.X, 0.0 - (unit.Y - unit3.Y)) * Math.PI / 180.0;
			double num3 = Math.Atan2(unit.X - unit4.X, 0.0 - (unit.Y - unit4.Y)) * Math.PI / 180.0;
			double num4 = Math.Sin(num2);
			double num5 = 0.0 - Math.Cos(num2);
			double num6 = Math.Sin(num3);
			double num7 = 0.0 - Math.Cos(num3);
			double num8 = num6 * num5 - num4 * num7;
			if (!(Math.Abs(num8) < 0.0001))
			{
				double num9 = ((0.0 - (unit4.X - unit3.X)) * num7 + (unit4.Y - unit3.Y) * num6) / num8;
				if (!(num9 <= 0.0))
				{
					double x = unit3.X + num9 * num4;
					double y = unit3.Y + num9 * num5;
					PointF pt = ToScreen(x, y);
					PointF pt2 = ToScreen(unit3.X, unit3.Y);
					PointF pt3 = ToScreen(unit4.X, unit4.Y);
					graphics.DrawLine(MapRenderPool.TriangulationLinePen, pt2, pt);
					graphics.DrawLine(MapRenderPool.TriangulationLinePen, pt3, pt);
					float num10 = 7f;
					PointF[] points = new PointF[4]
					{
						new PointF(pt.X, pt.Y - num10),
						new PointF(pt.X + num10, pt.Y),
						new PointF(pt.X, pt.Y + num10),
						new PointF(pt.X - num10, pt.Y)
					};
					graphics.DrawPolygon(MapRenderPool.TriangulationDiamondPen, points);
					string text = "\ud83d\udccd 双站交叉测向: [Est Target]";
					SizeF sizeF = graphics.MeasureString(text, MapRenderPool.TriangulationFont);
					RectangleF rect = new RectangleF(pt.X - sizeF.Width * 0.5f, pt.Y + 10f, sizeF.Width + 4f, sizeF.Height + 2f);
					graphics.FillRectangle(MapRenderPool.TriangulationBadgeBrush, rect);
					graphics.DrawRectangle(Pens.Gold, rect.X, rect.Y, rect.Width, rect.Height);
					graphics.DrawString(text, MapRenderPool.TriangulationFont, Brushes.White, rect.X + 2f, rect.Y + 1f);
				}
			}
		}
	}

	private void DrawAirDefenseInterlockingCorridors(Graphics graphics)
	{
		if (SelectedUnits.Count < 2)
		{
			return;
		}
		List<Unit> list = new List<Unit>();
		for (int i = 0; i < SelectedUnits.Count; i++)
		{
			Unit unit = SelectedUnits[i];
			if (unit.IsAlive && unit.Loadout.Any((MountedWeapon m) => m.Definition.Role == WeaponRole.SurfaceToAir))
			{
				list.Add(unit);
			}
		}
		if (list.Count < 2)
		{
			return;
		}
		for (int num = 0; num < list.Count; num++)
		{
			Unit unit2 = list[num];
			double num2 = (from m in unit2.Loadout
				where m.RemainingCount > 0
				select m.Definition.RangeKm).DefaultIfEmpty(20.0).Max();
			PointF pt = ToScreen(unit2.X, unit2.Y);
			for (int num3 = num + 1; num3 < list.Count; num3++)
			{
				Unit unit3 = list[num3];
				double num4 = (from m in unit3.Loadout
					where m.RemainingCount > 0
					select m.Definition.RangeKm).DefaultIfEmpty(20.0).Max();
				PointF pt2 = ToScreen(unit3.X, unit3.Y);
				double num5 = SimulationWorld.Distance(unit2.X, unit2.Y, unit3.X, unit3.Y);
				double num6 = num2 + num4;
				PointF pointF = new PointF((pt.X + pt2.X) * 0.5f, (pt.Y + pt2.Y) * 0.5f);
				if (num5 <= num6)
				{
					graphics.DrawLine(MapRenderPool.InterlockingPen, pt, pt2);
					string text = $"\ud83d\udee1\ufe0f 互锁: {num5:F1}km (交叠 {num6 - num5:F1}km)";
					SizeF sizeF = graphics.MeasureString(text, MapRenderPool.InterlockingFont);
					RectangleF rect = new RectangleF(pointF.X - sizeF.Width * 0.5f - 3f, pointF.Y - sizeF.Height * 0.5f - 2f, sizeF.Width + 6f, sizeF.Height + 4f);
					graphics.FillRectangle(MapRenderPool.InterlockingBackBrush, rect);
					graphics.DrawRectangle(Pens.MediumSeaGreen, rect.X, rect.Y, rect.Width, rect.Height);
					graphics.DrawString(text, MapRenderPool.InterlockingFont, Brushes.LightGreen, rect.X + 3f, rect.Y + 2f);
				}
				else if (num5 <= num6 * 1.5)
				{
					graphics.DrawLine(MapRenderPool.InterlockingGapPen, pt, pt2);
					string text2 = $"⚠\ufe0f 防线脱节: {num5:F1}km (缝隙 {num5 - num6:F1}km)";
					SizeF sizeF2 = graphics.MeasureString(text2, MapRenderPool.InterlockingFont);
					RectangleF rect2 = new RectangleF(pointF.X - sizeF2.Width * 0.5f - 3f, pointF.Y - sizeF2.Height * 0.5f - 2f, sizeF2.Width + 6f, sizeF2.Height + 4f);
					graphics.FillRectangle(MapRenderPool.InterlockingBackBrush, rect2);
					graphics.DrawRectangle(Pens.Goldenrod, rect2.X, rect2.Y, rect2.Width, rect2.Height);
					graphics.DrawString(text2, MapRenderPool.InterlockingFont, Brushes.Gold, rect2.X + 3f, rect2.Y + 2f);
				}
			}
		}
	}

	private void DrawScorecardOverlay(Graphics graphics)
	{
		if (!ShowScorecard && World.Outcome == null)
		{
			return;
		}
		AirDefenseCombatScorecard combatScorecard = World.CombatScorecard;
		RectangleF mapBounds = MapBounds;
		float num = 320f;
		float height = 180f;
		float num2 = mapBounds.Right - num - 24f;
		float num3 = mapBounds.Top + 60f;
		using GraphicsPath path = RoundedRectangle(new RectangleF(num2, num3, num, height), 8f);
		graphics.FillPath(MapRenderPool.ScorecardBackBrush, path);
		graphics.DrawPath(MapRenderPool.ScorecardBorderPen, path);
		string s = "\ud83c\udfc6 战役战果与防空效能复盘";
		graphics.DrawString(s, MapRenderPool.HoverCardTitleFont, Brushes.Aqua, num2 + 12f, num3 + 10f);
		string grade = combatScorecard.Grade;
		Brush brush = grade switch
		{
			"S" => Brushes.Gold, 
			"A" => Brushes.SpringGreen, 
			"B" => Brushes.CornflowerBlue, 
			"C" => Brushes.Orange, 
			_ => Brushes.IndianRed, 
		};
		graphics.DrawString("评级: " + grade, MapRenderPool.ScorecardTitleFont, brush, num2 + num - 85f, num3 + 8f);
		graphics.DrawLine(Pens.SteelBlue, num2 + 10f, num3 + 36f, num2 + num - 10f, num3 + 36f);
		string s2 = $"来袭空中威胁: {combatScorecard.TotalIncomingThreats} 批次";
		string s3 = $"成功拦截数量: {combatScorecard.InterceptedThreats} 枚  ({combatScorecard.InterceptionRate * 100.0:F1}%)";
		string s4 = $"消耗防空导弹: {combatScorecard.FriendlyMissilesExpended} 枚  (效费比: {combatScorecard.CostEfficiency:F2})";
		string s5 = $"友方阵地战损: {combatScorecard.FriendlyUnitsLost} 个单位";
		string s6 = "[按 K 键切换复盘面板显隐]";
		graphics.DrawString(s2, MapRenderPool.ScorecardBodyFont, Brushes.White, num2 + 12f, num3 + 46f);
		graphics.DrawString(s3, MapRenderPool.ScorecardBodyFont, Brushes.LightGreen, num2 + 12f, num3 + 70f);
		graphics.DrawString(s4, MapRenderPool.ScorecardBodyFont, Brushes.LightSkyBlue, num2 + 12f, num3 + 94f);
		graphics.DrawString(s5, MapRenderPool.ScorecardBodyFont, (combatScorecard.FriendlyUnitsLost > 0) ? Brushes.Tomato : Brushes.LightGray, num2 + 12f, num3 + 118f);
		graphics.DrawString(s6, MapRenderPool.ScorecardBodyFont, Brushes.DarkGray, num2 + 12f, num3 + 148f);
	}

	private static GraphicsPath RoundedRectangle(RectangleF rect, float radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		float num = radius * 2f;
		graphicsPath.AddArc(rect.X, rect.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(rect.Right - num, rect.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(rect.Right - num, rect.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(rect.X, rect.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	private static PointF Offset(PointF origin, float distance, double radians)
	{
		return new PointF(origin.X + (float)(Math.Cos(radians) * (double)distance), origin.Y + (float)(Math.Sin(radians) * (double)distance));
	}

	private void DrawKillZoneCoverageHeatmap(Graphics graphics)
	{
		if (!ShowKillZoneHeatmap || World == null) return;
		var playerUnits = World.Units;
		for (int i = 0; i < playerUnits.Count; i++)
		{
			var u = playerUnits[i];
			if (!u.IsAlive || u.Faction != World.PlayerFaction) continue;

			bool isSam = u.Definition.AirDefenseRole == AirDefenseComponentRole.Launcher
				|| u.Definition.AirDefenseRole == AirDefenseComponentRole.AutonomousFireUnit
				|| u.Definition.Kind is UnitKind.LongRangeSam or UnitKind.MediumRangeSam or UnitKind.ShortRangeSam or UnitKind.Spaag;

			if (isSam)
			{
				double maxRange = 0.0;
				for (int m = 0; m < u.Loadout.Count; m++)
				{
					var w = u.Loadout[m].Definition;
					if (w.Role is WeaponRole.SurfaceToAir or WeaponRole.Gun)
					{
						maxRange = Math.Max(maxRange, w.RangeKm);
					}
				}
				if (maxRange <= 0.0) maxRange = 40.0;

				PointF p = ToScreen(u.X, u.Y);
				float rPixels = (float)(maxRange * PixelsPerKm);
				if (rPixels > 5f)
				{
					graphics.FillEllipse(MapRenderPool.KillZoneMultiBrush, p.X - rPixels, p.Y - rPixels, rPixels * 2f, rPixels * 2f);
				}
			}
		}
	}

	private void DrawFireControlHandoverLinks(Graphics graphics)
	{
		if (World == null) return;
		Unit? selected = SelectedUnit;
		if (selected == null || !selected.IsAlive || selected.Faction != World.PlayerFaction) return;

		bool isLauncher = selected.Definition.AirDefenseRole == AirDefenseComponentRole.Launcher;
		if (isLauncher && selected.AirDefenseBatteryId.HasValue)
		{
			for (int i = 0; i < World.Units.Count; i++)
			{
				var u = World.Units[i];
				if (!u.IsAlive || u.Faction != selected.Faction || u.Id == selected.Id) continue;
				if (u.AirDefenseBatteryId == selected.AirDefenseBatteryId &&
					(u.Definition.AirDefenseRole == AirDefenseComponentRole.TrackingRadar ||
					 u.Definition.AirDefenseRole == AirDefenseComponentRole.MultifunctionRadar ||
					 u.Definition.Kind == UnitKind.Radar))
				{
					PointF pLauncher = ToScreen(selected.X, selected.Y);
					PointF pRadar = ToScreen(u.X, u.Y);
					graphics.DrawLine(MapRenderPool.FireControlHandoverPen, pLauncher, pRadar);

					string badge = $"🔗 火控雷达: {u.Label}";
					SizeF sz = graphics.MeasureString(badge, MapRenderPool.HoverFont);
					graphics.FillRectangle(MapRenderPool.HoverCardBackdropBrush, pLauncher.X - sz.Width / 2f, pLauncher.Y - 32f, sz.Width + 6f, sz.Height + 2f);
					graphics.DrawString(badge, MapRenderPool.HoverFont, Brushes.LightSkyBlue, pLauncher.X - sz.Width / 2f + 3f, pLauncher.Y - 31f);
					break;
				}
			}
		}
	}
}
