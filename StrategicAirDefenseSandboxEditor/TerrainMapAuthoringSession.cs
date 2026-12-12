using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal enum TerrainBrushMode
{
	Raise,
	Lower,
	Flatten,
	Smooth
}

internal readonly record struct TerrainBrushRequest(
	TerrainBrushMode Mode,
	double CenterXRatio,
	double CenterYRatio,
	double RadiusKm,
	int Strength);

/// <summary>
/// Non-destructive authoring transaction over the immutable Core map document. The editor owns
/// one working height grid; saved documents and all simulation views still come from Core.
/// </summary>
internal sealed class TerrainMapAuthoringSession
{
	private const long MaximumBrushCandidates = 4_000_000;
	private const long MaximumStrokeBytes = 32L * 1024 * 1024;
	private const long MaximumHistoryBytes = 64L * 1024 * 1024;
	private const int MinimumElevationMeters = (int)TerrainElevationData.TerrariumMinimumElevationMeters;
	private const int MaximumElevationMeters = (int)TerrainElevationData.TerrariumMaximumElevationMeters;

	private TerrainMapDocument _baseline;
	private readonly short[] _elevationMeters;
	private readonly List<TerrainTemplate> _terrainFeatures;
	private readonly List<WeatherTemplate> _weatherFeatures;
	private readonly System.Collections.ObjectModel.ReadOnlyCollection<TerrainTemplate> _terrainFeaturesView;
	private readonly System.Collections.ObjectModel.ReadOnlyCollection<WeatherTemplate> _weatherFeaturesView;
	private readonly List<TerrainEditCommand> _undo = [];
	private readonly List<TerrainEditCommand> _redo = [];
	private List<TerrainEditCommand>? _strokeCommands;
	private long _historyBytes;
	private long _strokeBytes;
	private long _differentSamples;
	private int? _strokeFlattenTargetMeters;
	private short _minimumElevation;
	private short _maximumElevation;
	private bool _elevationRangeDirty;

	private TerrainMapAuthoringSession(TerrainMapDocument document)
	{
		_baseline = document;
		_elevationMeters = document.CopyElevationGridMeters();
		_terrainFeatures = document.TerrainFeatures.ToList();
		_weatherFeatures = document.WeatherFeatures.ToList();
		_terrainFeaturesView = _terrainFeatures.AsReadOnly();
		_weatherFeaturesView = _weatherFeatures.AsReadOnly();
		RecalculateElevationRange();
	}

	public TerrainMapDocument SourceDocument => _baseline;
	public int GridWidth => _baseline.GridWidth;
	public int GridHeight => _baseline.GridHeight;
	public double MapWidthKm => _baseline.MapWidthKm;
	public double MapHeightKm => _baseline.MapHeightKm;
	public IReadOnlyList<TerrainTemplate> TerrainFeatures => _terrainFeaturesView;
	public IReadOnlyList<WeatherTemplate> WeatherFeatures => _weatherFeaturesView;
	public bool CanUndo => _undo.Count > 0 && _strokeCommands is null;
	public bool CanRedo => _redo.Count > 0 && _strokeCommands is null;
	public bool IsDirty => _differentSamples > 0
		|| !_baseline.TerrainFeatures.SequenceEqual(_terrainFeatures)
		|| !_baseline.WeatherFeatures.SequenceEqual(_weatherFeatures);

	public static bool TryCreate(TerrainMapDocument document,
		out TerrainMapAuthoringSession? session, out string reason)
	{
		session = null;
		if (document is null)
		{
			reason = "地图文档为空。";
			return false;
		}
		if (!document.TryValidate(out reason))
			return false;
		session = new TerrainMapAuthoringSession(document);
		reason = string.Empty;
		return true;
	}

	public static bool TryOpenPackage(string packagePath,
		out TerrainMapAuthoringSession? session, out string reason)
	{
		session = null;
		if (!TerrainMapPackageStore.TryLoad(packagePath, out TerrainMapPackage? package, out reason)
			|| package is null)
			return false;
		return TryCreate(package.Document, out session, out reason);
	}

	public short GetElevationMeters(int x, int y)
	{
		if ((uint)x >= (uint)GridWidth || (uint)y >= (uint)GridHeight)
			throw new ArgumentOutOfRangeException(nameof(x), "高程网格坐标超出地图边界。" );
		return _elevationMeters[y * GridWidth + x];
	}

	public short GetElevationAt(double xRatio, double yRatio)
	{
		if (!double.IsFinite(xRatio) || !double.IsFinite(yRatio)
			|| xRatio < 0.0 || xRatio > 1.0 || yRatio < 0.0 || yRatio > 1.0)
			throw new ArgumentOutOfRangeException(nameof(xRatio), "地图坐标比例必须处于 0 到 1。" );
		int x = (int)Math.Round(xRatio * (GridWidth - 1), MidpointRounding.AwayFromZero);
		int y = (int)Math.Round(yRatio * (GridHeight - 1), MidpointRounding.AwayFromZero);
		return _elevationMeters[y * GridWidth + x];
	}

	public (short MinimumMeters, short MaximumMeters) GetElevationRange()
	{
		if (_elevationRangeDirty)
			RecalculateElevationRange();
		return (_minimumElevation, _maximumElevation);
	}

	public bool BeginStroke(out string reason)
	{
		if (_strokeCommands is not null)
		{
			reason = "地形笔刷事务已经开始。";
			return false;
		}
		_strokeCommands = [];
		_strokeBytes = 0;
		_strokeFlattenTargetMeters = null;
		reason = string.Empty;
		return true;
	}

	public bool ApplyBrush(TerrainBrushRequest request, out string reason)
	{
		if (!TryValidateRequest(request, out reason))
			return false;

		double centerX = request.CenterXRatio * (GridWidth - 1.0);
		double centerY = request.CenterYRatio * (GridHeight - 1.0);
		double cellWidthKm = MapWidthKm / (GridWidth - 1.0);
		double cellHeightKm = MapHeightKm / (GridHeight - 1.0);
		double radiusSamplesX = request.RadiusKm / cellWidthKm;
		double radiusSamplesY = request.RadiusKm / cellHeightKm;
		int minimumX = (int)Math.Clamp(Math.Floor(centerX - radiusSamplesX), 0.0, GridWidth - 1.0);
		int maximumX = (int)Math.Clamp(Math.Ceiling(centerX + radiusSamplesX), 0.0, GridWidth - 1.0);
		int minimumY = (int)Math.Clamp(Math.Floor(centerY - radiusSamplesY), 0.0, GridHeight - 1.0);
		int maximumY = (int)Math.Clamp(Math.Ceiling(centerY + radiusSamplesY), 0.0, GridHeight - 1.0);
		long candidates = (long)(maximumX - minimumX + 1) * (maximumY - minimumY + 1);
		if (candidates <= 0 || candidates > MaximumBrushCandidates)
		{
			reason = $"该笔刷覆盖的候选高程样本超过安全上限 {MaximumBrushCandidates:N0}；未修改地图。";
			return false;
		}

		int flattenTarget = 0;
		if (request.Mode == TerrainBrushMode.Flatten)
		{
			if (_strokeCommands is not null && _strokeFlattenTargetMeters.HasValue)
			{
				flattenTarget = _strokeFlattenTargetMeters.Value;
			}
			else
			{
				int targetX = (int)Math.Round(centerX, MidpointRounding.AwayFromZero);
				int targetY = (int)Math.Round(centerY, MidpointRounding.AwayFromZero);
				short centerElevation = _elevationMeters[targetY * GridWidth + targetX];
				if (TerrainElevationData.IsNoDataElevation(centerElevation))
				{
					reason = string.Empty;
					return true;
				}
				flattenTarget = centerElevation;
				if (_strokeCommands is not null)
					_strokeFlattenTargetMeters = centerElevation;
			}
		}

		double radiusSquared = request.RadiusKm * request.RadiusKm;
		var runs = new List<TerrainDeltaRun>();
		long changedSamples = 0;
		for (int y = minimumY; y <= maximumY; y++)
		{
			double deltaYKm = (y - centerY) * cellHeightKm;
			double remainingXKmSquared = radiusSquared - deltaYKm * deltaYKm;
			if (remainingXKmSquared < 0.0)
				continue;
			double halfWidthSamples = Math.Sqrt(remainingXKmSquared) / cellWidthKm;
			int rowMinimumX = Math.Max(minimumX, (int)Math.Ceiling(centerX - halfWidthSamples));
			int rowMaximumX = Math.Min(maximumX, (int)Math.Floor(centerX + halfWidthSamples));
			if (rowMaximumX < rowMinimumX)
				continue;

			int rowLength = rowMaximumX - rowMinimumX + 1;
			short[] before = new short[rowLength];
			short[] after = new short[rowLength];
			int firstChanged = -1;
			int lastChanged = -1;
			for (int x = rowMinimumX; x <= rowMaximumX; x++)
			{
				int sampleIndex = y * GridWidth + x;
				short oldValue = _elevationMeters[sampleIndex];
				int rowOffset = x - rowMinimumX;
				before[rowOffset] = oldValue;
				after[rowOffset] = oldValue;
				if (TerrainElevationData.IsNoDataElevation(oldValue))
					continue;

				double deltaXKm = (x - centerX) * cellWidthKm;
				double normalizedDistance = Math.Sqrt(deltaXKm * deltaXKm + deltaYKm * deltaYKm) / request.RadiusKm;
				if (normalizedDistance > 1.0)
					continue;
				double falloff = 1.0 - normalizedDistance;
				falloff *= falloff;
				if (!TryComputeEditedElevation(request, sampleIndex, oldValue, flattenTarget, falloff,
					out short newValue))
					continue;
				if (newValue == oldValue)
					continue;
				after[rowOffset] = newValue;
				firstChanged = firstChanged < 0 ? rowOffset : Math.Min(firstChanged, rowOffset);
				lastChanged = rowOffset;
				changedSamples++;
			}

			if (firstChanged < 0)
				continue;
			int compactLength = lastChanged - firstChanged + 1;
			short[] compactBefore = before.AsSpan(firstChanged, compactLength).ToArray();
			short[] compactAfter = after.AsSpan(firstChanged, compactLength).ToArray();
			runs.Add(new TerrainDeltaRun(y * GridWidth + rowMinimumX + firstChanged,
				compactBefore, compactAfter));
		}

		if (runs.Count == 0)
		{
			reason = string.Empty;
			return true;
		}

		var command = new TerrainEditCommand(runs.ToArray());
		if (_strokeCommands is not null && _strokeBytes + command.EstimatedBytes > MaximumStrokeBytes)
		{
			CancelStroke();
			reason = $"连续笔刷超过 {MaximumStrokeBytes / (1024 * 1024)} MiB 撤销事务上限；本次笔刷已整体回滚。";
			return false;
		}
		if (_strokeCommands is null && command.EstimatedBytes > MaximumHistoryBytes)
		{
			reason = $"单次编辑超过 {MaximumHistoryBytes / (1024 * 1024)} MiB 撤销记录上限；未修改地图。";
			return false;
		}

		ApplyCommand(command, applyNewValues: true);
		if (_strokeCommands is not null)
		{
			_strokeCommands.Add(command);
			_strokeBytes += command.EstimatedBytes;
		}
		else
		{
			PushUndo(command);
		}
		reason = string.Empty;
		return true;
	}

	public bool EndStroke(out string reason)
	{
		if (_strokeCommands is null)
		{
			reason = "没有正在进行的笔刷事务。";
			return false;
		}
		List<TerrainEditCommand> commands = _strokeCommands;
		_strokeCommands = null;
		long commandBytes = _strokeBytes;
		_strokeBytes = 0;
		_strokeFlattenTargetMeters = null;
		if (commands.Count == 0)
		{
			reason = string.Empty;
			return false;
		}
		if (commandBytes > MaximumHistoryBytes)
		{
			for (int index = commands.Count - 1; index >= 0; index--)
				ApplyCommand(commands[index], applyNewValues: false);
			reason = "撤销历史容量不足；整个笔刷事务已回滚。";
			return false;
		}
		PushUndo(new TerrainEditCommand(commands.SelectMany(command => command.Runs).ToArray()));
		reason = string.Empty;
		return true;
	}

	public void CancelStroke()
	{
		if (_strokeCommands is null)
			return;
		for (int index = _strokeCommands.Count - 1; index >= 0; index--)
			ApplyCommand(_strokeCommands[index], applyNewValues: false);
		_strokeCommands = null;
		_strokeBytes = 0;
		_strokeFlattenTargetMeters = null;
	}

	public bool Undo(out string reason)
	{
		if (_strokeCommands is not null || _undo.Count == 0)
		{
			reason = _strokeCommands is not null ? "请先结束当前笔刷事务。" : "没有可撤销的编辑。";
			return false;
		}
		TerrainEditCommand command = _undo[^1];
		_undo.RemoveAt(_undo.Count - 1);
		ApplyCommand(command, applyNewValues: false);
		_redo.Add(command);
		reason = string.Empty;
		return true;
	}

	public bool Redo(out string reason)
	{
		if (_strokeCommands is not null || _redo.Count == 0)
		{
			reason = _strokeCommands is not null ? "请先结束当前笔刷事务。" : "没有可重做的编辑。";
			return false;
		}
		TerrainEditCommand command = _redo[^1];
		_redo.RemoveAt(_redo.Count - 1);
		ApplyCommand(command, applyNewValues: true);
		_undo.Add(command);
		reason = string.Empty;
		return true;
	}

	public bool TryAddTerrainFeature(TerrainTemplate feature, out string reason) =>
		TryCommitTerrainFeatures(_terrainFeatures.Append(feature), out reason);

	public bool TryUpdateTerrainFeature(int index, TerrainTemplate feature, out string reason)
	{
		if ((uint)index >= (uint)_terrainFeatures.Count)
		{
			reason = "所选地形覆盖已失效；请重新选择地图对象。";
			return false;
		}
		TerrainTemplate[] updated = _terrainFeatures.ToArray();
		updated[index] = feature;
		return TryCommitTerrainFeatures(updated, out reason);
	}

	public bool TryRemoveTerrainFeature(int index, out string reason)
	{
		if ((uint)index >= (uint)_terrainFeatures.Count)
		{
			reason = "所选地形覆盖已失效；请重新选择地图对象。";
			return false;
		}
		TerrainTemplate[] updated = _terrainFeatures.Where((_, candidateIndex) => candidateIndex != index).ToArray();
		return TryCommitTerrainFeatures(updated, out reason);
	}

	public bool TryAddWeatherFeature(WeatherTemplate feature, out string reason) =>
		TryCommitWeatherFeatures(_weatherFeatures.Append(feature), out reason);

	public bool TryUpdateWeatherFeature(int index, WeatherTemplate feature, out string reason)
	{
		if ((uint)index >= (uint)_weatherFeatures.Count)
		{
			reason = "所选天气区域已失效；请重新选择地图对象。";
			return false;
		}
		WeatherTemplate[] updated = _weatherFeatures.ToArray();
		updated[index] = feature;
		return TryCommitWeatherFeatures(updated, out reason);
	}

	public bool TryRemoveWeatherFeature(int index, out string reason)
	{
		if ((uint)index >= (uint)_weatherFeatures.Count)
		{
			reason = "所选天气区域已失效；请重新选择地图对象。";
			return false;
		}
		WeatherTemplate[] updated = _weatherFeatures.Where((_, candidateIndex) => candidateIndex != index).ToArray();
		return TryCommitWeatherFeatures(updated, out reason);
	}

	public bool TryCreateDocument(string id, string version, string name, string description,
		out TerrainMapDocument? document, out string reason) =>
		TryCreateDocument(id, version, name, description, CancellationToken.None, null,
			out document, out reason);

	public bool TryCreateDocument(string id, string version, string name, string description,
		CancellationToken cancellationToken, IProgress<TerrainMapPackageSaveProgress>? progress,
		out TerrainMapDocument? document, out string reason)
	{
		document = null;
		if (_strokeCommands is not null)
		{
			reason = "请先结束当前笔刷事务，再保存地图。";
			return false;
		}
		Action<long, long>? snapshotProgress = progress is null ? null :
			(completed, total) => progress.Report(new TerrainMapPackageSaveProgress(
				TerrainMapPackageSaveStage.Snapshotting, completed, total));
		Action<long, long>? validationProgress = progress is null ? null :
			(completed, total) => progress.Report(new TerrainMapPackageSaveProgress(
				TerrainMapPackageSaveStage.Validating, completed, total));
		return TerrainMapDocument.TryCreateValidated(id, version, name, description, _baseline.Attribution,
			MapWidthKm, MapHeightKm, GridWidth, GridHeight, _elevationMeters,
			_baseline.MapFrame, _baseline.SourceProjection, _baseline.SourceBounds,
			_terrainFeatures, _weatherFeatures, cancellationToken, snapshotProgress, validationProgress,
			out document, out reason);
	}

	public void MarkSaved(TerrainMapDocument savedDocument)
	{
		if (savedDocument is null || savedDocument.GridWidth != GridWidth || savedDocument.GridHeight != GridHeight)
			throw new ArgumentException("已保存地图必须与当前工作网格尺寸一致。", nameof(savedDocument));
		if (!savedDocument.TerrainFeatures.SequenceEqual(_terrainFeatures)
			|| !savedDocument.WeatherFeatures.SequenceEqual(_weatherFeatures))
			throw new ArgumentException("已保存地图的地形/天气对象必须与当前编辑内容一致。", nameof(savedDocument));
		for (int y = 0; y < GridHeight; y++)
		for (int x = 0; x < GridWidth; x++)
			if (savedDocument.GetElevationMeters(x, y) != _elevationMeters[y * GridWidth + x])
				throw new ArgumentException("已保存地图高程必须与当前工作网格完全一致。", nameof(savedDocument));
		_baseline = savedDocument;
		_differentSamples = 0;
	}

	private bool TryCommitTerrainFeatures(IEnumerable<TerrainTemplate> candidateFeatures, out string reason)
	{
		if (_strokeCommands is not null)
		{
			reason = "请先结束当前高程笔刷事务，再编辑地形覆盖。";
			return false;
		}
		TerrainTemplate[] after = candidateFeatures.ToArray();
		TerrainTemplate[] before = _terrainFeatures.ToArray();
		if (before.SequenceEqual(after))
		{
			reason = string.Empty;
			return true;
		}
		if (!TryValidateFeatureDocument(after, _weatherFeatures, out reason))
			return false;
		var command = new TerrainEditCommand(Array.Empty<TerrainDeltaRun>(), beforeTerrainFeatures: before,
			afterTerrainFeatures: after);
		if (command.EstimatedBytes > MaximumHistoryBytes)
		{
			reason = "地形覆盖变更超过撤销历史容量上限；未修改地图。";
			return false;
		}
		PushUndo(command);
		ApplyCommand(command, applyNewValues: true);
		reason = string.Empty;
		return true;
	}

	private bool TryCommitWeatherFeatures(IEnumerable<WeatherTemplate> candidateFeatures, out string reason)
	{
		if (_strokeCommands is not null)
		{
			reason = "请先结束当前高程笔刷事务，再编辑局部天气。";
			return false;
		}
		WeatherTemplate[] after = candidateFeatures.ToArray();
		WeatherTemplate[] before = _weatherFeatures.ToArray();
		if (before.SequenceEqual(after))
		{
			reason = string.Empty;
			return true;
		}
		if (!TryValidateFeatureDocument(_terrainFeatures, after, out reason))
			return false;
		var command = new TerrainEditCommand(Array.Empty<TerrainDeltaRun>(), beforeWeatherFeatures: before,
			afterWeatherFeatures: after);
		if (command.EstimatedBytes > MaximumHistoryBytes)
		{
			reason = "局部天气变更超过撤销历史容量上限；未修改地图。";
			return false;
		}
		PushUndo(command);
		ApplyCommand(command, applyNewValues: true);
		reason = string.Empty;
		return true;
	}

	private bool TryValidateFeatureDocument(IReadOnlyList<TerrainTemplate> terrainFeatures,
		IReadOnlyList<WeatherTemplate> weatherFeatures, out string reason)
	{
		try
		{
			var candidate = new TerrainMapDocument(_baseline.Id, _baseline.Version, _baseline.Name,
				_baseline.Description, _baseline.Attribution, MapWidthKm, MapHeightKm, GridWidth, GridHeight,
				_elevationMeters, _baseline.MapFrame, _baseline.SourceProjection, _baseline.SourceBounds,
				terrainFeatures, weatherFeatures);
			return candidate.TryValidate(out reason);
		}
		catch (ArgumentException exception)
		{
			reason = "地图对象未通过 Core 校验：" + exception.Message;
			return false;
		}
	}

	private bool TryValidateRequest(TerrainBrushRequest request, out string reason)
	{
		if (!Enum.IsDefined(request.Mode)
			|| !double.IsFinite(request.CenterXRatio) || request.CenterXRatio is < 0.0 or > 1.0
			|| !double.IsFinite(request.CenterYRatio) || request.CenterYRatio is < 0.0 or > 1.0
			|| !double.IsFinite(request.RadiusKm) || request.RadiusKm <= 0.0
			|| request.RadiusKm > Math.Sqrt(MapWidthKm * MapWidthKm + MapHeightKm * MapHeightKm))
		{
			reason = "笔刷坐标或半径无效，且必须完全位于有限地图尺寸定义内。";
			return false;
		}
		if (request.Mode is TerrainBrushMode.Raise or TerrainBrushMode.Lower)
		{
			if (request.Strength is < 1 or > 5000)
			{
				reason = "升高/降低强度必须为 1–5,000 米。";
				return false;
			}
		}
		else if (request.Strength is < 1 or > 100)
		{
			reason = "整平/平滑强度必须为 1–100%。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private bool TryComputeEditedElevation(TerrainBrushRequest request, int sampleIndex,
		short currentValue, int flattenTarget, double falloff, out short result)
	{
		double value = currentValue;
		switch (request.Mode)
		{
			case TerrainBrushMode.Raise:
				value += request.Strength * falloff;
				break;
			case TerrainBrushMode.Lower:
				value -= request.Strength * falloff;
				break;
			case TerrainBrushMode.Flatten:
				value += (flattenTarget - value) * (request.Strength / 100.0) * falloff;
				break;
			case TerrainBrushMode.Smooth:
				value += (GetNeighbourAverageMeters(sampleIndex) - value) * (request.Strength / 100.0) * falloff;
				break;
			default:
				result = currentValue;
				return false;
		}
		int bounded = Math.Clamp((int)Math.Round(value, MidpointRounding.AwayFromZero),
			MinimumElevationMeters, MaximumElevationMeters);
		result = (short)bounded;
		return true;
	}

	private double GetNeighbourAverageMeters(int sampleIndex)
	{
		int centerX = sampleIndex % GridWidth;
		int centerY = sampleIndex / GridWidth;
		int total = 0;
		int count = 0;
		for (int y = Math.Max(0, centerY - 1); y <= Math.Min(GridHeight - 1, centerY + 1); y++)
		{
			for (int x = Math.Max(0, centerX - 1); x <= Math.Min(GridWidth - 1, centerX + 1); x++)
			{
				short elevation = _elevationMeters[y * GridWidth + x];
				if (TerrainElevationData.IsNoDataElevation(elevation))
					continue;
				total += elevation;
				count++;
			}
		}
		return count == 0 ? _elevationMeters[sampleIndex] : (double)total / count;
	}

	private void ApplyCommand(TerrainEditCommand command, bool applyNewValues)
	{
		IEnumerable<TerrainDeltaRun> runs = applyNewValues
			? command.Runs
			: command.Runs.Reverse();
		foreach (TerrainDeltaRun run in runs)
		{
			short[] destination = applyNewValues ? run.After : run.Before;
			for (int offset = 0; offset < destination.Length; offset++)
			{
				int sampleIndex = run.StartIndex + offset;
				short oldValue = _elevationMeters[sampleIndex];
				short newValue = destination[offset];
				if (oldValue == newValue)
					continue;
				UpdateDirtySampleCount(sampleIndex, oldValue, newValue);
				UpdateElevationRange(oldValue, newValue);
				_elevationMeters[sampleIndex] = newValue;
			}
		}
		if (command.BeforeTerrainFeatures is not null && command.AfterTerrainFeatures is not null)
		{
			TerrainTemplate[] features = applyNewValues ? command.AfterTerrainFeatures : command.BeforeTerrainFeatures;
			_terrainFeatures.Clear();
			_terrainFeatures.AddRange(features);
		}
		if (command.BeforeWeatherFeatures is not null && command.AfterWeatherFeatures is not null)
		{
			WeatherTemplate[] features = applyNewValues ? command.AfterWeatherFeatures : command.BeforeWeatherFeatures;
			_weatherFeatures.Clear();
			_weatherFeatures.AddRange(features);
		}
	}

	private void PushUndo(TerrainEditCommand command)
	{
		foreach (TerrainEditCommand redoCommand in _redo)
			_historyBytes -= redoCommand.EstimatedBytes;
		_redo.Clear();
		_undo.Add(command);
		_historyBytes += command.EstimatedBytes;
		while (_historyBytes > MaximumHistoryBytes && _undo.Count > 1)
		{
			_historyBytes -= _undo[0].EstimatedBytes;
			_undo.RemoveAt(0);
		}
	}

	private void UpdateDirtySampleCount(int sampleIndex, short oldValue, short newValue)
	{
		int x = sampleIndex % GridWidth;
		int y = sampleIndex / GridWidth;
		short originalValue = _baseline.GetElevationMeters(x, y);
		if (oldValue == originalValue && newValue != originalValue)
			_differentSamples++;
		else if (oldValue != originalValue && newValue == originalValue)
			_differentSamples--;
	}

	private void UpdateElevationRange(short oldValue, short newValue)
	{
		if (TerrainElevationData.IsNoDataElevation(newValue))
			return;
		if (_elevationRangeDirty)
			return;
		if (newValue < _minimumElevation)
			_minimumElevation = newValue;
		else if (oldValue == _minimumElevation && newValue > oldValue)
			_elevationRangeDirty = true;
		if (newValue > _maximumElevation)
			_maximumElevation = newValue;
		else if (oldValue == _maximumElevation && newValue < oldValue)
			_elevationRangeDirty = true;
	}

	private void RecalculateElevationRange()
	{
		bool found = false;
		short minimum = short.MaxValue;
		short maximum = short.MinValue;
		foreach (short elevation in _elevationMeters)
		{
			if (TerrainElevationData.IsNoDataElevation(elevation))
				continue;
			minimum = Math.Min(minimum, elevation);
			maximum = Math.Max(maximum, elevation);
			found = true;
		}
		_minimumElevation = found ? minimum : (short)0;
		_maximumElevation = found ? maximum : (short)0;
		_elevationRangeDirty = false;
	}

	private sealed class TerrainEditCommand
	{
		public TerrainEditCommand(TerrainDeltaRun[] runs, TerrainTemplate[]? beforeTerrainFeatures = null,
			TerrainTemplate[]? afterTerrainFeatures = null, WeatherTemplate[]? beforeWeatherFeatures = null,
			WeatherTemplate[]? afterWeatherFeatures = null)
		{
			Runs = runs;
			BeforeTerrainFeatures = beforeTerrainFeatures;
			AfterTerrainFeatures = afterTerrainFeatures;
			BeforeWeatherFeatures = beforeWeatherFeatures;
			AfterWeatherFeatures = afterWeatherFeatures;
			EstimatedBytes = 32L + runs.Sum(run => run.EstimatedBytes)
				+ EstimateFeatureBytes(beforeTerrainFeatures) + EstimateFeatureBytes(afterTerrainFeatures)
				+ EstimateFeatureBytes(beforeWeatherFeatures) + EstimateFeatureBytes(afterWeatherFeatures);
		}

		public TerrainDeltaRun[] Runs { get; }
		public TerrainTemplate[]? BeforeTerrainFeatures { get; }
		public TerrainTemplate[]? AfterTerrainFeatures { get; }
		public WeatherTemplate[]? BeforeWeatherFeatures { get; }
		public WeatherTemplate[]? AfterWeatherFeatures { get; }
		public long EstimatedBytes { get; }

		private static long EstimateFeatureBytes<TFeature>(IReadOnlyList<TFeature>? features) where TFeature : class =>
			features is null ? 0L : 32L + features.Sum(feature => feature switch
			{
				TerrainTemplate terrain => 64L + terrain.Label.Length * sizeof(char),
				WeatherTemplate weather => 64L + weather.Label.Length * sizeof(char),
				_ => 64L
			});
	}

	private sealed record TerrainDeltaRun(int StartIndex, short[] Before, short[] After)
	{
		public long EstimatedBytes => 16L + (long)(Before.Length + After.Length) * sizeof(short);
	}
}
