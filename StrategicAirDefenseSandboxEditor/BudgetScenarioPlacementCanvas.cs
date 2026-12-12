using System.Drawing;
using System.Drawing.Drawing2D;
using StrategicAirDefenseSandbox;
using System.Windows.Forms;

namespace StrategicAirDefenseSandboxEditor;

internal static class ScenarioMapProjection
{
	private const float LeftMargin = 48F;
	private const float TopMargin = 25F;
	private const float RightMargin = 14F;
	private const float BottomMargin = 34F;

	public static RectangleF GetMapBounds(Size clientSize, double mapWidthKm, double mapHeightKm)
	{
		if (clientSize.Width <= 0 || clientSize.Height <= 0
			|| !double.IsFinite(mapWidthKm) || mapWidthKm <= 0.0
			|| !double.IsFinite(mapHeightKm) || mapHeightKm <= 0.0)
			return RectangleF.Empty;

		float availableWidth = clientSize.Width - LeftMargin - RightMargin;
		float availableHeight = clientSize.Height - TopMargin - BottomMargin;
		if (availableWidth <= 0F || availableHeight <= 0F)
			return RectangleF.Empty;

		double scale = Math.Min(availableWidth / mapWidthKm, availableHeight / mapHeightKm);
		float width = (float)(mapWidthKm * scale);
		float height = (float)(mapHeightKm * scale);
		return new RectangleF(
			LeftMargin + (availableWidth - width) * 0.5F,
			TopMargin + (availableHeight - height) * 0.5F,
			width,
			height);
	}

	public static bool TryMapToClient(double xKm, double yKm, double mapWidthKm, double mapHeightKm,
		RectangleF mapBounds, out PointF point)
	{
		point = PointF.Empty;
		if (!IsValidMap(mapWidthKm, mapHeightKm) || mapBounds.Width <= 0F || mapBounds.Height <= 0F
			|| !double.IsFinite(xKm) || !double.IsFinite(yKm)
			|| xKm < 0.0 || xKm > mapWidthKm || yKm < 0.0 || yKm > mapHeightKm)
			return false;

		point = new PointF(
			mapBounds.Left + (float)(xKm / mapWidthKm * mapBounds.Width),
			mapBounds.Top + (float)(yKm / mapHeightKm * mapBounds.Height));
		return true;
	}

	public static bool TryClientToMap(PointF point, RectangleF mapBounds, double mapWidthKm,
		double mapHeightKm, out double xKm, out double yKm)
	{
		xKm = 0.0;
		yKm = 0.0;
		if (!IsValidMap(mapWidthKm, mapHeightKm) || mapBounds.Width <= 0F || mapBounds.Height <= 0F
			|| !float.IsFinite(point.X) || !float.IsFinite(point.Y)
			|| point.X < mapBounds.Left || point.X > mapBounds.Right
			|| point.Y < mapBounds.Top || point.Y > mapBounds.Bottom)
			return false;

		xKm = Math.Clamp((point.X - mapBounds.Left) / mapBounds.Width * mapWidthKm, 0.0, mapWidthKm);
		yKm = Math.Clamp((point.Y - mapBounds.Top) / mapBounds.Height * mapHeightKm, 0.0, mapHeightKm);
		return double.IsFinite(xKm) && double.IsFinite(yKm);
	}

	private static bool IsValidMap(double widthKm, double heightKm) =>
		double.IsFinite(widthKm) && widthKm > 0.0 && double.IsFinite(heightKm) && heightKm > 0.0;
}

/// <summary>
/// A projection-only view over the current Core-owned scenario draft. The control keeps no
/// editable asset model; clicks are returned to the form and committed by its normal Core path.
/// </summary>
internal sealed class BudgetScenarioPlacementCanvas : Control
{
	private const float MarkerHitRadius = 17F;
	private readonly SimulationContentCatalog _catalog;
	private readonly ToolTip _toolTip = new() { AutomaticDelay = 350, ReshowDelay = 100 };
	private IReadOnlyList<BudgetScenarioInitialAsset> _assets = Array.Empty<BudgetScenarioInitialAsset>();
	private BudgetScenarioInitialAiTask? _selectedTask;
	private double _mapWidthKm;
	private double _mapHeightKm;
	private string? _selectedRequestId;
	private string? _hoveredRequestId;
	private (double XKm, double YKm)? _draftPosition;
	private int _selectedTaskWaypointIndex = 1;
	private bool _editTaskWaypoint;
	private bool _editEventTaskWaypoint;
	private bool _selectObjectiveTargetOnMap;
	private string? _objectiveTargetRequestId;

	public BudgetScenarioPlacementCanvas(SimulationContentCatalog catalog)
	{
		_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
		Dock = DockStyle.Fill;
		MinimumSize = new Size(180, 140);
		BackColor = Color.White;
		ForeColor = Color.FromArgb(45, 52, 60);
		DoubleBuffered = true;
		ResizeRedraw = true;
		AccessibleName = "关卡初始资产地图";
		AccessibleDescription = "显示当前 Core 关卡草稿中的初始资产、所选初始或事件 AI 航路和胜负目标引用。可选择资产、编辑 AI 航点或为资产类目标选择引用。";
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
	}

	public event Action<string>? AssetSelected;
	public event Action<double, double>? PositionPicked;

	public int AssetCount => _assets.Count;
	public double MapWidthKm => _mapWidthKm;
	public double MapHeightKm => _mapHeightKm;
	public string? SelectedRequestId => _selectedRequestId;

	public void SetScene(double mapWidthKm, double mapHeightKm,
		IReadOnlyList<BudgetScenarioInitialAsset> assets, string? selectedRequestId,
		double? draftXKm, double? draftYKm, BudgetScenarioInitialAiTask? selectedTask,
		int selectedTaskWaypointIndex, bool editTaskWaypoint, string? objectiveTargetRequestId,
		bool selectObjectiveTargetOnMap, bool editEventTaskWaypoint = false)
	{
		ArgumentNullException.ThrowIfNull(assets);
		if (!double.IsFinite(mapWidthKm) || mapWidthKm <= 0.0
			|| !double.IsFinite(mapHeightKm) || mapHeightKm <= 0.0)
		{
			_mapWidthKm = 0.0;
			_mapHeightKm = 0.0;
			_assets = Array.Empty<BudgetScenarioInitialAsset>();
			_selectedTask = null;
			_selectedRequestId = null;
			_draftPosition = null;
			_selectedTaskWaypointIndex = 1;
			_editTaskWaypoint = false;
			_editEventTaskWaypoint = false;
			_selectObjectiveTargetOnMap = false;
			_objectiveTargetRequestId = null;
			Invalidate();
			return;
		}

		_mapWidthKm = mapWidthKm;
		_mapHeightKm = mapHeightKm;
		_assets = Array.AsReadOnly(assets.ToArray());
		_selectedTask = selectedTask;
		_selectedTaskWaypointIndex = Math.Clamp(selectedTaskWaypointIndex, 1,
			Math.Max(1, ScenarioMapTaskEditing.GetWaypointCount(selectedTask)));
		_editTaskWaypoint = editTaskWaypoint && selectedTask is not null;
		_editEventTaskWaypoint = editEventTaskWaypoint && _editTaskWaypoint;
		_selectObjectiveTargetOnMap = selectObjectiveTargetOnMap;
		_objectiveTargetRequestId = objectiveTargetRequestId;
		if (_hoveredRequestId is not null && !_assets.Any(asset =>
			string.Equals(asset.RequestId, _hoveredRequestId, StringComparison.Ordinal)))
		{
			_hoveredRequestId = null;
			_toolTip.SetToolTip(this, string.Empty);
		}
		_selectedRequestId = selectedRequestId;
		_draftPosition = draftXKm is double x && draftYKm is double y
			&& double.IsFinite(x) && double.IsFinite(y)
			&& x >= 0.0 && x <= mapWidthKm && y >= 0.0 && y <= mapHeightKm
			? (x, y) : null;
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.Clear(Color.FromArgb(249, 250, 252));

		RectangleF mapBounds = ScenarioMapProjection.GetMapBounds(ClientSize, _mapWidthKm, _mapHeightKm);
		if (mapBounds.IsEmpty)
		{
			DrawCenteredText(graphics, "打开或新建关卡后显示地图", ClientRectangle, Font, ForeColor);
			return;
		}

		DrawMapGrid(graphics, mapBounds);
		DrawSelectedTask(graphics, mapBounds);
		foreach (BudgetScenarioInitialAsset asset in _assets)
			DrawAsset(graphics, mapBounds, asset);
		DrawDraftPosition(graphics, mapBounds);
		DrawMapFooter(graphics, mapBounds);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button != MouseButtons.Left)
			return;

		PointF point = e.Location;
		BudgetScenarioInitialAsset? hit = FindAsset(point);
		if (hit is not null)
		{
			AssetSelected?.Invoke(hit.RequestId);
			return;
		}

		if (ScenarioMapProjection.TryClientToMap(point,
			ScenarioMapProjection.GetMapBounds(ClientSize, _mapWidthKm, _mapHeightKm),
			_mapWidthKm, _mapHeightKm, out double xKm, out double yKm))
			PositionPicked?.Invoke(xKm, yKm);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		BudgetScenarioInitialAsset? hit = FindAsset(e.Location);
		string? requestId = hit?.RequestId;
		if (string.Equals(requestId, _hoveredRequestId, StringComparison.Ordinal))
			return;

		_hoveredRequestId = requestId;
		if (hit is null)
		{
			_toolTip.SetToolTip(this, string.Empty);
			Cursor = ScenarioMapProjection.TryClientToMap(e.Location,
				ScenarioMapProjection.GetMapBounds(ClientSize, _mapWidthKm, _mapHeightKm),
				_mapWidthKm, _mapHeightKm, out _, out _)
				? Cursors.Cross : Cursors.Default;
			Invalidate();
			return;
		}

		Cursor = Cursors.Hand;
		_toolTip.SetToolTip(this, FormatAssetTooltip(hit));
		Invalidate();
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		_hoveredRequestId = null;
		_toolTip.SetToolTip(this, string.Empty);
		Cursor = Cursors.Default;
		Invalidate();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
			_toolTip.Dispose();
		base.Dispose(disposing);
	}

	private void DrawMapGrid(Graphics graphics, RectangleF bounds)
	{
		using var mapFill = new SolidBrush(Color.White);
		using var gridPen = new Pen(Color.FromArgb(224, 229, 235), 1F);
		using var borderPen = new Pen(Color.FromArgb(94, 108, 123), 1.4F);
		using var labelBrush = new SolidBrush(Color.FromArgb(82, 92, 104));
		using var gridFont = new Font(Font.FontFamily, Math.Max(7F, Font.Size - 1F), FontStyle.Regular);
		graphics.FillRectangle(mapFill, bounds);

		double stepX = NiceGridStep(_mapWidthKm);
		double stepY = NiceGridStep(_mapHeightKm);
		for (double xKm = stepX; xKm < _mapWidthKm; xKm += stepX)
		{
			if (!ScenarioMapProjection.TryMapToClient(xKm, 0.0, _mapWidthKm, _mapHeightKm, bounds, out PointF top)
				|| !ScenarioMapProjection.TryMapToClient(xKm, _mapHeightKm, _mapWidthKm, _mapHeightKm, bounds, out PointF bottom))
				continue;
			graphics.DrawLine(gridPen, top, bottom);
			graphics.DrawString(xKm.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
				gridFont, labelBrush, top.X - 17F, bounds.Top - 18F);
		}
		for (double yKm = stepY; yKm < _mapHeightKm; yKm += stepY)
		{
			if (!ScenarioMapProjection.TryMapToClient(0.0, yKm, _mapWidthKm, _mapHeightKm, bounds, out PointF left)
				|| !ScenarioMapProjection.TryMapToClient(_mapWidthKm, yKm, _mapWidthKm, _mapHeightKm, bounds, out PointF right))
				continue;
			graphics.DrawLine(gridPen, left, right);
			graphics.DrawString(yKm.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
				gridFont, labelBrush, 2F, left.Y - 8F);
		}

		graphics.DrawRectangle(borderPen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
	}

	private void DrawAsset(Graphics graphics, RectangleF mapBounds, BudgetScenarioInitialAsset asset)
	{
		if (!ScenarioMapProjection.TryMapToClient(asset.XKm, asset.YKm, _mapWidthKm, _mapHeightKm,
			mapBounds, out PointF point))
			return;

		NatoSymbolInfo symbol = ResolveSymbol(asset);
		Color color = asset.Faction == Faction.Defender
			? Color.FromArgb(60, 126, 190) : Color.FromArgb(194, 72, 66);
		bool selected = string.Equals(asset.RequestId, _selectedRequestId, StringComparison.Ordinal);
		bool hovered = string.Equals(asset.RequestId, _hoveredRequestId, StringComparison.Ordinal);
		bool objectiveTarget = string.Equals(asset.RequestId, _objectiveTargetRequestId, StringComparison.Ordinal);
		using var fill = new SolidBrush(Color.FromArgb(232, color));
		using var outline = new Pen(selected ? Color.FromArgb(29, 73, 121) : Color.FromArgb(40, 48, 58), selected ? 2.2F : 1.2F);
		using var glyphBrush = new SolidBrush(Color.FromArgb(25, 32, 40));
		using var glyphFont = new Font(Font.FontFamily, 6.7F, FontStyle.Bold, GraphicsUnit.Point);

		if (selected)
		{
			using var selection = new Pen(Color.FromArgb(33, 107, 184), 1.5F) { DashStyle = DashStyle.Dot };
			graphics.DrawEllipse(selection, point.X - 19F, point.Y - 19F, 38F, 38F);
		}
		if (objectiveTarget)
		{
			using var targetRing = new Pen(Color.FromArgb(57, 133, 88), 2F) { DashStyle = DashStyle.Dash };
			graphics.DrawEllipse(targetRing, point.X - 23F, point.Y - 23F, 46F, 46F);
		}

		DrawFrame(graphics, point, symbol.Frame, asset.Faction, fill, outline);
		string glyph = asset.Kind == BudgetScenarioAssetKind.PurchasedBattery
			? "BAT" : GetGraphicAbbreviation(symbol.Graphic);
		SizeF glyphSize = graphics.MeasureString(glyph, glyphFont);
		graphics.DrawString(glyph, glyphFont, glyphBrush,
			point.X - glyphSize.Width * 0.5F, point.Y - glyphSize.Height * 0.5F);
		if (selected || hovered || objectiveTarget)
		{
			using var labelBrush = new SolidBrush(Color.FromArgb(30, 38, 46));
			using var labelBack = new SolidBrush(Color.FromArgb(238, 255, 255, 255));
			using var labelFont = new Font(Font.FontFamily, 7.5F, FontStyle.Regular, GraphicsUnit.Point);
			using var labelFormat = new StringFormat
			{
				Trimming = StringTrimming.EllipsisCharacter,
				FormatFlags = StringFormatFlags.NoWrap,
				LineAlignment = StringAlignment.Center
			};
			SizeF labelSize = graphics.MeasureString(asset.RequestId, labelFont);
			RectangleF labelBounds = new(point.X + 17F, point.Y - labelSize.Height * 0.5F - 2F,
				Math.Min(labelSize.Width + 6F, 190F), labelSize.Height + 4F);
			graphics.FillRectangle(labelBack, labelBounds);
			graphics.DrawString(asset.RequestId, labelFont, labelBrush, labelBounds, labelFormat);
		}
	}

	private void DrawDraftPosition(Graphics graphics, RectangleF mapBounds)
	{
		if (_draftPosition is not { } draft
			|| !ScenarioMapProjection.TryMapToClient(draft.XKm, draft.YKm, _mapWidthKm, _mapHeightKm,
				mapBounds, out PointF point))
			return;

		BudgetScenarioInitialAsset? selected = _assets.FirstOrDefault(asset =>
			string.Equals(asset.RequestId, _selectedRequestId, StringComparison.Ordinal));
		if (selected is not null && Math.Abs(selected.XKm - draft.XKm) < 1e-9
			&& Math.Abs(selected.YKm - draft.YKm) < 1e-9)
			return;

		using var previewPen = new Pen(Color.FromArgb(212, 138, 37), 2F) { DashStyle = DashStyle.Dash };
		using var previewBrush = new SolidBrush(Color.FromArgb(38, 219, 155, 42));
		graphics.FillEllipse(previewBrush, point.X - 12F, point.Y - 12F, 24F, 24F);
		graphics.DrawEllipse(previewPen, point.X - 12F, point.Y - 12F, 24F, 24F);
		graphics.DrawLine(previewPen, point.X - 7F, point.Y, point.X + 7F, point.Y);
		graphics.DrawLine(previewPen, point.X, point.Y - 7F, point.X, point.Y + 7F);
	}

	private void DrawSelectedTask(Graphics graphics, RectangleF mapBounds)
	{
		if (_selectedTask is null)
			return;
		IReadOnlyList<UnitMissionWaypoint> waypoints = ScenarioMapTaskEditing.GetWaypoints(_selectedTask);
		if (waypoints.Count == 0)
			return;

		List<PointF> projected = new(waypoints.Count);
		foreach (UnitMissionWaypoint waypoint in waypoints)
		{
			if (!ScenarioMapProjection.TryMapToClient(waypoint.XKm, waypoint.YKm,
				_mapWidthKm, _mapHeightKm, mapBounds, out PointF point))
				return;
			projected.Add(point);
		}

		BudgetScenarioInitialAsset? actor = _assets.FirstOrDefault(asset =>
			string.Equals(asset.RequestId, _selectedTask.UnitAssetRequestId, StringComparison.Ordinal));
		if (actor is not null && ScenarioMapProjection.TryMapToClient(actor.XKm, actor.YKm,
			_mapWidthKm, _mapHeightKm, mapBounds, out PointF actorPoint))
		{
			using var leg = new Pen(Color.FromArgb(118, 76, 104, 148), 1.5F) { DashStyle = DashStyle.Dash };
			graphics.DrawLine(leg, actorPoint, projected[0]);
		}

		if (projected.Count > 1)
		{
			using var routePen = new Pen(Color.FromArgb(76, 104, 148), 2F);
			graphics.DrawLines(routePen, projected.ToArray());
		}
		using var waypointFont = new Font(Font.FontFamily, 7F, FontStyle.Bold, GraphicsUnit.Point);
		using var waypointBrush = new SolidBrush(Color.FromArgb(47, 66, 96));
		for (int index = 0; index < projected.Count; index++)
		{
			PointF point = projected[index];
			bool selected = index + 1 == _selectedTaskWaypointIndex;
			using var marker = new Pen(selected && _editTaskWaypoint
				? Color.FromArgb(194, 106, 28) : Color.FromArgb(76, 104, 148), selected ? 2.6F : 1.4F);
			using var markerFill = new SolidBrush(selected && _editTaskWaypoint
				? Color.FromArgb(255, 244, 225) : Color.White);
			float radius = selected ? 9F : 7F;
			graphics.FillEllipse(markerFill, point.X - radius, point.Y - radius, radius * 2F, radius * 2F);
			graphics.DrawEllipse(marker, point.X - radius, point.Y - radius, radius * 2F, radius * 2F);
			string number = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
			SizeF size = graphics.MeasureString(number, waypointFont);
			graphics.DrawString(number, waypointFont, waypointBrush,
				point.X - size.Width * 0.5F, point.Y - size.Height * 0.5F);
		}
	}

	private void DrawMapFooter(Graphics graphics, RectangleF mapBounds)
	{
		string commitHint = _selectObjectiveTargetOnMap
			? "目标引用填入后用“应用目标”提交"
			: _editEventTaskWaypoint
			? "回“场景事件”应用动作"
			: _editTaskWaypoint
			? $"单击地图填入 AI 航点 {_selectedTaskWaypointIndex}；回“初始 AI 航路”应用任务"
			: _selectedRequestId is null ? "新资产用“添加 / 更新”入稿" : "既有资产用“应用地图坐标”提交";
		string mapAction = _selectObjectiveTargetOnMap
			? "单击合法资产标记填入所选胜负目标"
			: _editEventTaskWaypoint
			? $"单击空白地图填入事件 AI 航点 {_selectedTaskWaypointIndex}"
			: _editTaskWaypoint ? "单击航点标记选择资产；单击空白地图编辑航点" : "单击标记选择 · 单击空白填入资产坐标";
		string text = $"0,0 km 位于左上 · {_mapWidthKm:0.##} × {_mapHeightKm:0.##} km · {mapAction} · {commitHint}；不绘制地形";
		using var brush = new SolidBrush(Color.FromArgb(76, 86, 97));
		using var font = new Font(Font.FontFamily, Math.Max(7F, Font.Size - 1F), FontStyle.Regular);
		graphics.DrawString(text, font, brush, 4F, Math.Min(ClientSize.Height - font.Height - 2F, mapBounds.Bottom + 5F));
	}

	private BudgetScenarioInitialAsset? FindAsset(PointF point)
	{
		RectangleF mapBounds = ScenarioMapProjection.GetMapBounds(ClientSize, _mapWidthKm, _mapHeightKm);
		BudgetScenarioInitialAsset? nearest = null;
		float nearestSquared = MarkerHitRadius * MarkerHitRadius;
		foreach (BudgetScenarioInitialAsset asset in _assets)
		{
			if (!ScenarioMapProjection.TryMapToClient(asset.XKm, asset.YKm, _mapWidthKm,
				_mapHeightKm, mapBounds, out PointF candidate))
				continue;
			float dx = candidate.X - point.X;
			float dy = candidate.Y - point.Y;
			float distanceSquared = dx * dx + dy * dy;
			if (distanceSquared <= nearestSquared)
			{
				nearestSquared = distanceSquared;
				nearest = asset;
			}
		}
		return nearest;
	}

	private NatoSymbolInfo ResolveSymbol(BudgetScenarioInitialAsset asset)
	{
		if (asset.Kind == BudgetScenarioAssetKind.ScenarioGrant
			&& _catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition))
			return NatoSymbology.ForDefinition(definition, asset.Faction);

		return new NatoSymbolInfo("", "防空火力编组", NatoFrameKind.LandEquipment,
			NatoGraphicKind.AirDefenseMissileLauncher,
			asset.Faction == Faction.Defender ? "友军" : "敌军");
	}

	private string FormatAssetTooltip(BudgetScenarioInitialAsset asset)
	{
		NatoSymbolInfo symbol = ResolveSymbol(asset);
		string definitionId = asset.Kind == BudgetScenarioAssetKind.PurchasedBattery
			? asset.BatteryTemplateId : asset.DefinitionId;
		string symbolIdentity = string.IsNullOrWhiteSpace(symbol.Sidc)
			? "防空编组（模板）" : "SIDC " + symbol.Sidc;
		return $"{asset.RequestId}\n{symbol.EntityLabel} · {definitionId}\n"
			+ $"X {asset.XKm:0.####} km  /  Y {asset.YKm:0.####} km\n{symbolIdentity}";
	}

	private static void DrawFrame(Graphics graphics, PointF point, NatoFrameKind frameKind,
		Faction faction, Brush fill, Pen outline)
	{
		bool hostile = faction == Faction.Attacker;
		switch (frameKind)
		{
			case NatoFrameKind.LandUnit:
				if (hostile)
					DrawDiamond(graphics, point, 13F, 16F, fill, outline);
				else
			{
					RectangleF rectangle = new(point.X - 15F, point.Y - 10F, 30F, 20F);
					graphics.FillRectangle(fill, rectangle);
					graphics.DrawRectangle(outline, rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
				}
				break;
			case NatoFrameKind.Air:
				if (hostile)
				{
					PointF[] air = [new(point.X, point.Y - 15F), new(point.X + 15F, point.Y + 12F),
						new(point.X - 15F, point.Y + 12F)];
					graphics.FillPolygon(fill, air);
					graphics.DrawPolygon(outline, air);
				}
				else
				{
					RectangleF arcBounds = new(point.X - 15F, point.Y - 13F, 30F, 48F);
					using var fillPath = new GraphicsPath();
					fillPath.AddArc(arcBounds, 180F, 180F);
					fillPath.AddLine(point.X + 15F, point.Y + 10F, point.X - 15F, point.Y + 10F);
					fillPath.CloseFigure();
					graphics.FillPath(fill, fillPath);
					graphics.DrawArc(outline, arcBounds, 180F, 180F);
				}
				break;
			default:
				if (hostile)
					DrawDiamond(graphics, point, 13F, 16F, fill, outline);
				else
				{
					RectangleF circle = new(point.X - 13F, point.Y - 13F, 26F, 26F);
					graphics.FillEllipse(fill, circle);
					graphics.DrawEllipse(outline, circle);
				}
				break;
		}
	}

	private static void DrawDiamond(Graphics graphics, PointF point, float halfWidth, float halfHeight,
		Brush fill, Pen outline)
	{
		PointF[] diamond =
		[
			new(point.X, point.Y - halfHeight), new(point.X + halfWidth, point.Y),
			new(point.X, point.Y + halfHeight), new(point.X - halfWidth, point.Y)
		];
		graphics.FillPolygon(fill, diamond);
		graphics.DrawPolygon(outline, diamond);
	}

	private static string GetGraphicAbbreviation(NatoGraphicKind graphic) => graphic switch
	{
		NatoGraphicKind.CommandAndControl => "C2",
		NatoGraphicKind.AirDefenseMissileLauncher => "AD",
		NatoGraphicKind.AirDefenseGun => "AA",
		NatoGraphicKind.Radar => "R",
		NatoGraphicKind.ElectronicWarfare => "EW",
		NatoGraphicKind.Logistics => "L",
		NatoGraphicKind.SurfaceToSurfaceMissileLauncher => "SS",
		NatoGraphicKind.Airport => "AP",
		NatoGraphicKind.FixedWingAttack => "A",
		NatoGraphicKind.FixedWingFighter => "F",
		NatoGraphicKind.FixedWingFighterBomber => "FB",
		NatoGraphicKind.FixedWingBomber => "B",
		NatoGraphicKind.FixedWingAew => "AEW",
		NatoGraphicKind.FixedWingElectronicWarfare => "EW",
		NatoGraphicKind.RotaryWing => "H",
		NatoGraphicKind.Destroyer => "DD",
		NatoGraphicKind.Cruiser => "CG",
		NatoGraphicKind.AircraftCarrier => "CV",
		NatoGraphicKind.Submarine => "SS",
		NatoGraphicKind.AirMissile => "M",
		NatoGraphicKind.BallisticMissile => "BM",
		_ => "?"
	};

	private static double NiceGridStep(double dimensionKm)
	{
		double rawStep = dimensionKm / 8.0;
		double magnitude = Math.Pow(10.0, Math.Floor(Math.Log10(rawStep)));
		double normalized = rawStep / magnitude;
		return (normalized <= 1.0 ? 1.0 : normalized <= 2.0 ? 2.0 : normalized <= 5.0 ? 5.0 : 10.0)
			* magnitude;
	}

	private static void DrawCenteredText(Graphics graphics, string text, Rectangle bounds, Font font, Color color)
	{
		using var brush = new SolidBrush(color);
		using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
		graphics.DrawString(text, font, brush, bounds, format);
	}
}
