using StrategicAirDefenseSandbox;
using System.Text;
using System.Text.Json;

namespace StrategicAirDefenseSandboxEditor;

internal sealed record BudgetScenarioAiActorOption(string RequestId, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioAirportOption(string RequestId, Faction Faction, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioAircraftOption(string DefinitionId, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioUnitOption(string DefinitionId, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioBatteryOption(string TemplateId, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioRelationOption(string? RequestId, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioObjectiveAssetOption(string RequestId, Faction Faction, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioEventAssetOption(string RequestId, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioTaskCompletionTriggerOption(
	string TaskId, string AssetRequestId, Faction Faction, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioEventCompletionTriggerOption(
	string EventId, Faction Faction, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioEventActionOption(BudgetScenarioEventActionKind Kind, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioEventAiActorOption(string RequestId, Faction Faction, string Label)
{
	public override string ToString() => Label;
}

internal sealed record BudgetScenarioEventObjectiveOption(string ObjectiveId, Faction VictoryFaction, string Label)
{
	public override string ToString() => Label;
}

/// <summary>
/// Owns an isolated draft of one versioned budget scenario. Source packages remain immutable;
/// publishing always creates a new Core-validated version in the selected scenario library.
/// </summary>
internal sealed class BudgetScenarioAuthoringSession
{
	private const int MaximumDocumentHistoryEntries = 32;
	private const int MaximumDocumentHistoryBytes = 8 * 1024 * 1024;
	private sealed record DocumentSnapshot(string Json, int Utf8Bytes);

	private readonly string _scenarioRoot;
	private readonly SimulationContentCatalog _catalog;
	private readonly TerrainMapLibrary? _mapLibrary;
	private readonly List<DocumentSnapshot> _undoHistory = new();
	private readonly List<DocumentSnapshot> _redoHistory = new();
	private BudgetScenarioPackageManifest _manifest;
	private BudgetScenarioTemplate _template;
	private string? _publishedTemplateSnapshot;
	private BudgetScenarioPackageIdentity? _sourcePackageIdentity;
	private string? _recoveryFileSha256;
	private int _undoHistoryBytes;
	private int _redoHistoryBytes;

	public string ScenarioId => _manifest.Id;
	public string ScenarioName => _template.Rules.ScenarioName;
	public string ScenarioBriefing => _template.Rules.ScenarioBriefing;
	public string PlayerObjective => _template.Rules.PlayerObjective;
	internal int EstimatedRecoveryHistoryBytes => _undoHistoryBytes + _redoHistoryBytes;
	public string Version => _manifest.Version;
	public Faction PlayerFaction => _template.Rules.PlayerFaction;
	public BudgetScenarioDifficulty RecommendedDifficulty => _template.Rules.RecommendedDifficulty;
	public long DefenderInitialBudgetUsd => _template.Rules.DefenderInitialBudgetUsd;
	public long AttackerInitialBudgetUsd => _template.Rules.AttackerInitialBudgetUsd;
	public int PreparationPurchaseRefundPercent => _template.Rules.PreparationPurchaseRefundPercent;
	public string BattlefieldSelectionKey => _template.TerrainMapIdentity is not null
		? "map:" + _template.TerrainMapIdentity.Id
		: string.IsNullOrWhiteSpace(_template.BattlefieldPresetId)
			? string.Empty : "builtin:" + _template.BattlefieldPresetId;
	public TerrainMapPackageIdentity? TerrainMapIdentity => _template.TerrainMapIdentity;
	public bool CanUndo => _undoHistory.Count > 0;
	public bool CanRedo => _redoHistory.Count > 0;
	public bool IsDirty { get; private set; }
	public string RecoveryDraftId { get; }
	public string? RecoveryFileSha256 => _recoveryFileSha256;
	public int DocumentRevision { get; private set; }
	public double MapWidthKm => _template.TerrainMapIdentity is null ? _template.MapWidthKm :
		(_mapLibrary?.TryResolve(_template.TerrainMapIdentity, out TerrainMapLibraryEntry? entry) == true
			&& entry is not null ? entry.BattlefieldPreset.WidthKm : _template.MapWidthKm);
	public double MapHeightKm => _template.TerrainMapIdentity is null ? _template.MapHeightKm :
		(_mapLibrary?.TryResolve(_template.TerrainMapIdentity, out TerrainMapLibraryEntry? entry) == true
			&& entry is not null ? entry.BattlefieldPreset.HeightKm : _template.MapHeightKm);
	public bool IsNewPackage { get; private set; }

	private BudgetScenarioAuthoringSession(string scenarioRoot, SimulationContentCatalog catalog,
		TerrainMapLibrary? mapLibrary, BudgetScenarioPackageManifest manifest,
		BudgetScenarioTemplate template, bool isNewPackage,
		BudgetScenarioPackageIdentity? sourcePackageIdentity = null, string? recoveryDraftId = null,
		string? publishedTemplateSnapshot = null, string? recoveryFileSha256 = null)
	{
		_scenarioRoot = scenarioRoot;
		_catalog = catalog;
		_mapLibrary = mapLibrary;
		_manifest = manifest;
		_template = template;
		IsNewPackage = isNewPackage;
		_sourcePackageIdentity = sourcePackageIdentity;
		RecoveryDraftId = recoveryDraftId ?? Guid.NewGuid().ToString("N");
		_publishedTemplateSnapshot = isNewPackage ? null
			: publishedTemplateSnapshot ?? SerializeTemplate(template);
		_recoveryFileSha256 = recoveryFileSha256;
		IsDirty = isNewPackage;
	}

	public static bool TryCreateFromStarter(string? scenarioRoot, string? scenarioId, string? scenarioName,
		string? starterScenarioId, SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		out BudgetScenarioAuthoringSession? session, out string reason)
	{
		session = null;
		if (string.IsNullOrWhiteSpace(scenarioRoot) || catalog is null
			|| string.IsNullOrWhiteSpace(scenarioId) || string.IsNullOrWhiteSpace(scenarioName))
		{
			reason = "关卡目录、稳定 ID、名称和 Core 内容目录均为必填项。";
			return false;
		}
		if (!BudgetMatchScenarioFactory.TryCreateStarterTemplateCopy(starterScenarioId, catalog,
			out BudgetScenarioTemplate? template, out reason) || template is null)
			return false;

		string root;
		try
		{
			root = Path.GetFullPath(scenarioRoot);
		}
		catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
		{
			reason = "关卡目录路径无效：" + exception.Message;
			return false;
		}

		template.Rules.ScenarioId = scenarioId.Trim();
		template.Rules.ScenarioName = scenarioName.Trim();
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		var manifest = new BudgetScenarioPackageManifest
		{
			SchemaVersion = BudgetScenarioPackageManifest.ScenarioPriceScopeSchemaVersion,
			Id = template.Rules.ScenarioId,
			Name = template.Rules.ScenarioName,
			Version = "1.0.0",
			RequiredScenarioSchemaVersion = BudgetScenarioTemplate.CurrentSchemaVersion,
			// Schema 2 dependencies are derived by Core from actual scenario references at publication.
			// An unpublished draft must not snapshot every currently enabled package as a second truth.
			Dependencies = new()
		};
		if (!BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, mapLibrary,
			out _, out reason))
			return false;
		session = new BudgetScenarioAuthoringSession(root, catalog, mapLibrary, manifest, template, isNewPackage: true);
		reason = string.Empty;
		return true;
	}

	public bool TryCreateSaveAsCopy(string? scenarioId, string? scenarioName,
		out BudgetScenarioAuthoringSession? session, out string reason)
	{
		session = null;
		string id = scenarioId?.Trim() ?? string.Empty;
		string name = scenarioName?.Trim() ?? string.Empty;
		if (!BudgetScenarioLibrary.IsValidScenarioId(id)
			|| !string.Equals(id, id.ToLowerInvariant(), StringComparison.Ordinal)
			|| string.Equals(id, BudgetMatchScenarioFactory.StarterDefenseScenarioId, StringComparison.Ordinal)
			|| string.Equals(id, BudgetMatchScenarioFactory.StarterAttackScenarioId, StringComparison.Ordinal))
		{
			reason = "另存为需要新的、有效的小写稳定 ID，且不能使用内置预设 ID。";
			return false;
		}
		if (string.IsNullOrWhiteSpace(name) || name.Length > 128 || name.Any(char.IsControl))
		{
			reason = "另存为名称不能为空、不能超过 128 个字符或包含控制字符。";
			return false;
		}
		if (!TryEnsureScenarioIdAvailable(_scenarioRoot, id, _catalog, _mapLibrary, out reason))
			return false;

		if (!TryDeserializeTemplate(SerializeTemplate(_template), out BudgetScenarioTemplate? templateCopy,
			out reason) || templateCopy is null)
			return false;
		templateCopy.Rules.ScenarioId = id;
		templateCopy.Rules.ScenarioName = name;
		templateCopy.Rules.ScenarioPackageVersion = string.Empty;
		templateCopy.Rules.ScenarioPackageContentSha256 = string.Empty;
		if (!BudgetMatchScenarioFactory.TryValidateDraftForAuthoring(templateCopy, _catalog, _mapLibrary, out reason))
			return false;

		BudgetScenarioPackageManifest? manifestCopy;
		try
		{
			manifestCopy = JsonSerializer.Deserialize<BudgetScenarioPackageManifest>(JsonSerializer.Serialize(_manifest));
		}
		catch (JsonException exception)
		{
			reason = "原关卡清单不能安全复制：" + exception.Message;
			return false;
		}
		if (manifestCopy is null)
		{
			reason = "原关卡清单为空，不能创建独立另存副本。";
			return false;
		}
		manifestCopy.Id = id;
		manifestCopy.Name = name;
		manifestCopy.Version = "1.0.0";
		manifestCopy.RequiredScenarioSchemaVersion = BudgetScenarioTemplate.CurrentSchemaVersion;
		session = new BudgetScenarioAuthoringSession(_scenarioRoot, _catalog, _mapLibrary,
			manifestCopy, templateCopy, isNewPackage: true);
		reason = string.Empty;
		return true;
	}

	public static bool TryOpen(string? scenarioRoot, string? scenarioId, string? version,
		SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		out BudgetScenarioAuthoringSession? session, out string reason)
	{
		session = null;
		if (string.IsNullOrWhiteSpace(scenarioRoot) || catalog is null
			|| string.IsNullOrWhiteSpace(scenarioId) || string.IsNullOrWhiteSpace(version))
		{
			reason = "必须选择一个有效的关卡包及 Core 内容目录。";
			return false;
		}
		if (!BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, mapLibrary,
			out BudgetScenarioLibrary? library, out reason) || library is null)
			return false;
		BudgetScenarioPackageEntry? entry = library.Entries.FirstOrDefault(candidate =>
			string.Equals(candidate.Identity.Id, scenarioId, StringComparison.Ordinal)
			&& string.Equals(candidate.Identity.Version, version, StringComparison.Ordinal));
		if (entry is null)
		{
			reason = "所选关卡包未通过 Core 校验或已从当前目录移除。";
			return false;
		}
		string root;
		try
		{
			root = Path.GetFullPath(scenarioRoot);
		}
		catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
		{
			reason = "关卡目录路径无效：" + exception.Message;
			return false;
		}
		session = new BudgetScenarioAuthoringSession(root, catalog, mapLibrary,
			entry.CreateManifestCopy(), CreateEditableTemplateCopy(entry), isNewPackage: false,
			entry.Identity);
		reason = string.Empty;
		return true;
	}

	public bool TryCreateRecoverySnapshot(out BudgetScenarioAuthoringRecoveryState? snapshot,
		out string reason)
	{
		snapshot = null;
		if (!BudgetMatchScenarioFactory.TryValidateDraftForAuthoring(_template, _catalog, _mapLibrary, out reason))
			return false;

		if (!TryDeserializeTemplate(SerializeTemplate(_template), out BudgetScenarioTemplate? templateCopy,
			out reason) || templateCopy is null)
			return false;
		BudgetScenarioPackageManifest? manifestCopy = JsonSerializer.Deserialize<BudgetScenarioPackageManifest>(
			JsonSerializer.Serialize(_manifest));
		if (manifestCopy is null)
		{
			reason = "关卡恢复清单无法生成独立副本。";
			return false;
		}

		snapshot = new BudgetScenarioAuthoringRecoveryState
		{
			DraftId = RecoveryDraftId,
			IsNewPackage = IsNewPackage,
			Manifest = manifestCopy,
			Template = templateCopy,
			SourcePackageIdentity = _sourcePackageIdentity,
			PublishedTemplateSnapshot = _publishedTemplateSnapshot,
			UndoSnapshots = _undoHistory.Select(item => item.Json).ToList(),
			RedoSnapshots = _redoHistory.Select(item => item.Json).ToList(),
			DocumentRevision = DocumentRevision
		};
		reason = string.Empty;
		return true;
	}

	public static bool TryRestoreRecoverySnapshot(BudgetScenarioAuthoringRecoveryState? snapshot,
		string? scenarioRoot, SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		string recoveryFileSha256, out BudgetScenarioAuthoringSession? session, out string reason)
	{
		session = null;
		reason = string.Empty;
		if (snapshot is null || snapshot.SchemaVersion != BudgetScenarioAuthoringRecoveryState.CurrentSchemaVersion
			|| catalog is null || string.IsNullOrWhiteSpace(scenarioRoot)
			|| !Guid.TryParseExact(snapshot.DraftId, "N", out _)
			|| snapshot.Manifest is null || snapshot.Template is null
			|| snapshot.DocumentRevision < 0
			|| snapshot.UndoSnapshots is null || snapshot.RedoSnapshots is null
			|| snapshot.UndoSnapshots.Count > MaximumDocumentHistoryEntries
			|| snapshot.RedoSnapshots.Count > MaximumDocumentHistoryEntries
			|| (snapshot.SourcePackageIdentity is null) != snapshot.IsNewPackage)
		{
			reason = "关卡恢复草稿结构、版本或稳定身份无效。";
			return false;
		}

		string root;
		try
		{
			root = Path.GetFullPath(scenarioRoot);
		}
		catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
		{
			reason = "关卡恢复目标目录无效：" + exception.Message;
			return false;
		}

		BudgetScenarioTemplate template = snapshot.Template;
		BudgetMatchRules? templateRules = template.Rules;
		if (templateRules is null
			|| !string.Equals(snapshot.Manifest.Id, templateRules.ScenarioId, StringComparison.Ordinal)
			|| !string.Equals(snapshot.Manifest.Name, templateRules.ScenarioName, StringComparison.Ordinal)
			|| !string.IsNullOrWhiteSpace(templateRules.ScenarioPackageVersion)
			|| !string.IsNullOrWhiteSpace(templateRules.ScenarioPackageContentSha256))
		{
			reason = "关卡恢复草稿与清单身份不一致或夹带了发布包指纹。";
			return false;
		}

		string? publishedBaseline = snapshot.PublishedTemplateSnapshot;
		if (snapshot.IsNewPackage)
		{
			if (publishedBaseline is not null)
			{
				reason = "新建关卡恢复草稿不应伪造已发布基线。";
				return false;
			}
		}
		else
		{
			BudgetScenarioPackageIdentity sourceIdentity = snapshot.SourcePackageIdentity!;
			if (!string.Equals(sourceIdentity.Id, snapshot.Manifest.Id, StringComparison.Ordinal)
				|| !string.Equals(sourceIdentity.Version, snapshot.Manifest.Version, StringComparison.Ordinal)
				|| publishedBaseline is null
				|| !BudgetScenarioLibrary.TryOpen(root, catalog, mapLibrary,
					out BudgetScenarioLibrary? library, out reason)
				|| library is null || !library.TryResolve(sourceIdentity, out BudgetScenarioPackageEntry? sourceEntry)
				|| sourceEntry is null)
			{
				if (string.IsNullOrWhiteSpace(reason))
					reason = "原始关卡版本或精确内容指纹已不存在；恢复草稿未覆盖当前目录。";
				return false;
			}
			if (!ManifestMatchesSource(snapshot.Manifest, sourceEntry.CreateManifestCopy()))
			{
				reason = "恢复草稿清单与精确源版本的清单不一致；原始关卡包保持不变。";
				return false;
			}
			string expectedBaseline = SerializeTemplate(CreateEditableTemplateCopy(sourceEntry));
			if (!string.Equals(publishedBaseline, expectedBaseline, StringComparison.Ordinal))
			{
				reason = "恢复草稿记录的已发布基线与原始不可变包不匹配；原稿保持不变。";
				return false;
			}
		}

		if (!BudgetMatchScenarioFactory.TryValidateDraftForAuthoring(template, catalog, mapLibrary, out reason))
			return false;
		if (!TryValidateRecoveryHistory(snapshot.UndoSnapshots, templateRules.ScenarioId,
			catalog, mapLibrary, out List<DocumentSnapshot>? undoHistory, out int undoBytes, out reason)
			|| undoHistory is null
			|| !TryValidateRecoveryHistory(snapshot.RedoSnapshots, templateRules.ScenarioId,
				catalog, mapLibrary, out List<DocumentSnapshot>? redoHistory, out int redoBytes, out reason)
			|| redoHistory is null)
			return false;

		BudgetScenarioPackageManifest restoredManifest;
		try
		{
			restoredManifest = JsonSerializer.Deserialize<BudgetScenarioPackageManifest>(
				JsonSerializer.Serialize(snapshot.Manifest))
				?? throw new JsonException("关卡清单为空。");
		}
		catch (JsonException exception)
		{
			reason = "关卡恢复清单无法读取：" + exception.Message;
			return false;
		}

		session = new BudgetScenarioAuthoringSession(root, catalog, mapLibrary, restoredManifest,
			template, snapshot.IsNewPackage, snapshot.SourcePackageIdentity, snapshot.DraftId,
			publishedBaseline, recoveryFileSha256)
		{
			DocumentRevision = snapshot.DocumentRevision
		};
		session._undoHistory.AddRange(undoHistory);
		session._redoHistory.AddRange(redoHistory);
		session._undoHistoryBytes = undoBytes;
		session._redoHistoryBytes = redoBytes;
		session.RefreshDirtyState(SerializeTemplate(template));
		reason = string.Empty;
		return true;
	}

	internal void MarkRecoverySaved(string contentSha256) => _recoveryFileSha256 = contentSha256;

	internal void ClearRecoveryRevision() => _recoveryFileSha256 = null;

	public IReadOnlyList<BudgetScenarioInitialAiTask> GetInitialAiTasks() => Array.AsReadOnly(
		_template.InitialAiTasks.Select(CloneTask).ToArray());

	public IReadOnlyList<BudgetScenarioReinforcementEvent> GetReinforcementEvents() => Array.AsReadOnly(
		(_template.Rules.ReinforcementEvents ?? new List<BudgetScenarioReinforcementEvent>())
			.Select(CloneReinforcementEvent).ToArray());

	public IReadOnlyList<BudgetScenarioInitialAsset> GetInitialAssets() => Array.AsReadOnly(
		_template.InitialAssets.Select(CloneInitialAsset).ToArray());

	public IReadOnlyList<TerrainMapLibraryEntry> GetUserTerrainMaps() => _mapLibrary?.Entries
		?? Array.Empty<TerrainMapLibraryEntry>();

	public bool TrySetBattlefieldSelection(string? selectionKey, out string reason)
	{
		string requested = selectionKey?.Trim() ?? string.Empty;
		if (string.Equals(requested, BattlefieldSelectionKey, StringComparison.Ordinal))
		{
			reason = string.Empty;
			return true;
		}
		string previousSnapshot = SerializeTemplate(_template);

		TerrainMapPackageIdentity? oldMapIdentity = _template.TerrainMapIdentity;
		string oldPresetId = _template.BattlefieldPresetId;
		double oldWidthKm = _template.MapWidthKm;
		double oldHeightKm = _template.MapHeightKm;
		double retainedWidthKm = MapWidthKm;
		double retainedHeightKm = MapHeightKm;
		if (requested.Length == 0)
		{
			_template.TerrainMapIdentity = null;
			_template.BattlefieldPresetId = string.Empty;
			_template.MapWidthKm = retainedWidthKm;
			_template.MapHeightKm = retainedHeightKm;
		}
		else if (requested.StartsWith("map:", StringComparison.Ordinal)
			&& _mapLibrary is not null
			&& _mapLibrary.TryGet(requested.Substring("map:".Length), out TerrainMapLibraryEntry? mapEntry)
			&& mapEntry is not null)
		{
			BattlefieldPreset preset = mapEntry.BattlefieldPreset;
			_template.TerrainMapIdentity = mapEntry.Package.Identity;
			_template.BattlefieldPresetId = preset.Id;
			_template.MapWidthKm = preset.WidthKm;
			_template.MapHeightKm = preset.HeightKm;
		}
		else if (requested.StartsWith("builtin:", StringComparison.Ordinal)
			&& _catalog.BattlefieldPresets.FirstOrDefault(candidate =>
				string.Equals(candidate.Id, requested.Substring("builtin:".Length), StringComparison.Ordinal)) is BattlefieldPreset preset)
		{
			_template.TerrainMapIdentity = null;
			_template.BattlefieldPresetId = preset.Id;
			_template.MapWidthKm = preset.WidthKm;
			_template.MapHeightKm = preset.HeightKm;
		}
		else
		{
			reason = "所选内置地图或具有精确内容身份的用户地图不存在。";
			return false;
		}

		if (!TryValidateDraftScenario(out reason))
		{
			_template.TerrainMapIdentity = oldMapIdentity;
			_template.BattlefieldPresetId = oldPresetId;
			_template.MapWidthKm = oldWidthKm;
			_template.MapHeightKm = oldHeightKm;
			return false;
		}
		return TryCommitDocumentEdit(previousSnapshot, out reason);
	}

	public BudgetScenarioPlacementPreview GetInitialAssetPlacementPreview() =>
		BudgetMatchScenarioFactory.BuildInitialAssetPlacementPreview(_template, _catalog, _mapLibrary);

	public BudgetScenarioValidationReport GetValidationReport() =>
		BudgetMatchScenarioFactory.ValidateForAuthoring(_template, _catalog, _mapLibrary);

	/// <summary>
	/// Creates a fresh Core runtime from a detached copy of the current authoring document. The editor
	/// document, its undo history, and its package files are never handed to the running world.
	/// </summary>
	internal bool TryCreateIsolatedTestWorld(out SimulationWorld? world, out string reason)
	{
		world = null;
		if (!TryDeserializeTemplate(SerializeTemplate(_template), out BudgetScenarioTemplate? snapshot,
			out reason) || snapshot is null)
			return false;
		if (!IsNewPackage && !IsDirty && _sourcePackageIdentity is BudgetScenarioPackageIdentity sourceIdentity)
		{
			snapshot.Rules.ScenarioPackageVersion = sourceIdentity.Version;
			snapshot.Rules.ScenarioPackageContentSha256 = sourceIdentity.ContentSha256;
		}

		if (!BudgetMatchScenarioFactory.TryCreateFromTemplate(snapshot, _catalog, _mapLibrary,
			out world, out reason) || world is null)
		{
			world = null;
			return false;
		}
		if (world.PlayerFaction != PlayerFaction)
		{
			world = null;
			reason = "Core 试运行阵营与作者文档的玩家阵营不一致。";
			return false;
		}

		world.IsPaused = true;
		return true;
	}

	public IReadOnlyList<BudgetScenarioRelationOption> GetCommandRootOptions(string memberDefinitionId,
		Faction faction, string? excludedAssetRequestId = null)
	{
		List<BudgetScenarioRelationOption> options = [new(null, "无（独立平台 / 暂不关联）")];
		if (!_catalog.TryGetUnit(memberDefinitionId, out UnitDefinition memberDefinition)
			|| !CanJoinCommandGroupDefinition(memberDefinition))
			return Array.AsReadOnly(options.ToArray());

		foreach (BudgetScenarioInitialAsset asset in _template.InitialAssets)
		{
			if (asset.Kind == BudgetScenarioAssetKind.PurchasedBattery
				|| asset.Faction != faction
				|| string.Equals(asset.RequestId, excludedAssetRequestId, StringComparison.Ordinal)
				|| !_catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition rootDefinition)
				|| rootDefinition.Kind != UnitKind.CommandVehicle
				|| rootDefinition.AirDefenseRole != AirDefenseComponentRole.CommandPost
				|| string.IsNullOrWhiteSpace(rootDefinition.AirDefenseSystemId)
				|| (memberDefinition.AirDefenseRole != AirDefenseComponentRole.None
					&& !string.Equals(memberDefinition.AirDefenseSystemId, rootDefinition.AirDefenseSystemId,
						StringComparison.OrdinalIgnoreCase)))
				continue;
			options.Add(new BudgetScenarioRelationOption(asset.RequestId,
				$"{asset.RequestId} — {rootDefinition.Name}"));
		}
		return Array.AsReadOnly(options.Skip(1).OrderBy(option => option.Label, StringComparer.Ordinal)
			.Prepend(options[0]).ToArray());
	}

	public IReadOnlyList<BudgetScenarioRelationOption> GetPowerSourceOptions(Faction faction,
		string? excludedAssetRequestId = null)
	{
		List<BudgetScenarioRelationOption> options = [new(null, "无（不需要外接电源 / 暂不连接）")];
		foreach (BudgetScenarioInitialAsset asset in _template.InitialAssets)
		{
			if (asset.Kind == BudgetScenarioAssetKind.PurchasedBattery
				|| asset.Faction != faction
				|| string.Equals(asset.RequestId, excludedAssetRequestId, StringComparison.Ordinal)
				|| !_catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
				|| definition.PowerGenerationKw <= 0.0)
				continue;
			options.Add(new BudgetScenarioRelationOption(asset.RequestId,
				$"{asset.RequestId} — {definition.Name}（{definition.PowerGenerationKw:0.###} kW）"));
		}
		return Array.AsReadOnly(options.Skip(1).OrderBy(option => option.Label, StringComparer.Ordinal)
			.Prepend(options[0]).ToArray());
	}

	/// <summary>
	/// Copies exactly the selected stable assets into this draft. Relations are remapped only when
	/// both endpoints are in that explicit selection; an external endpoint is cleared, never reused.
	/// Core preview and publication validation report any required relation that must be rebound.
	/// </summary>
	public bool TryCloneInitialAssetGroup(IEnumerable<string>? assetRequestIds, double offsetXKm,
		double offsetYKm, out IReadOnlyList<string> clonedRequestIds, out string reason)
	{
		clonedRequestIds = Array.Empty<string>();
		if (assetRequestIds is null || !double.IsFinite(offsetXKm) || !double.IsFinite(offsetYKm))
		{
			reason = "复制资产组需要有效的选择集合及有限坐标偏移。";
			return false;
		}
		string[] selectedIds = assetRequestIds.Where(id => !string.IsNullOrWhiteSpace(id))
			.Distinct(StringComparer.Ordinal).ToArray();
		if (selectedIds.Length == 0)
		{
			reason = "请至少选择一个初始资产，再复制为新阵地组。";
			return false;
		}
		Dictionary<string, BudgetScenarioInitialAsset> sourceById = _template.InitialAssets
			.ToDictionary(asset => asset.RequestId, StringComparer.Ordinal);
		if (selectedIds.Any(id => !sourceById.ContainsKey(id)))
		{
			reason = "所选资产已失效；请刷新列表后重新选择。";
			return false;
		}

		HashSet<string> selectedIdSet = new(selectedIds, StringComparer.Ordinal);
		BudgetScenarioInitialAsset[] sourceAssets = _template.InitialAssets
			.Where(asset => selectedIdSet.Contains(asset.RequestId)).ToArray();
		HashSet<string> allIds = new(sourceById.Keys, StringComparer.Ordinal);
		string groupPrefix;
		do { groupPrefix = "copy-" + Guid.NewGuid().ToString("N"); }
		while (allIds.Contains(groupPrefix + "-01"));
		Dictionary<string, string> idMap = sourceAssets.Select((asset, index) =>
			(SourceRequestId: asset.RequestId, NewRequestId: $"{groupPrefix}-{index + 1:D2}"))
			.ToDictionary(pair => pair.SourceRequestId, pair => pair.NewRequestId, StringComparer.Ordinal);
		List<BudgetScenarioInitialAsset> candidate = _template.InitialAssets.Select(CloneInitialAsset).ToList();
		List<BudgetScenarioInitialAsset> cloned = new(sourceAssets.Length);
		for (int index = 0; index < sourceAssets.Length; index++)
		{
			BudgetScenarioInitialAsset source = sourceAssets[index];
			BudgetScenarioInitialAsset copy = CloneInitialAsset(source);
			copy.RequestId = idMap[source.RequestId];
			copy.XKm += offsetXKm;
			copy.YKm += offsetYKm;
			copy.CommandRootAssetRequestId = source.CommandRootAssetRequestId is string rootRequestId
				&& idMap.TryGetValue(rootRequestId, out string? clonedRoot) ? clonedRoot : null;
			copy.PowerSourceAssetRequestId = source.PowerSourceAssetRequestId is string sourceRequestId
				&& idMap.TryGetValue(sourceRequestId, out string? clonedSource) ? clonedSource : null;
			candidate.Add(copy);
			cloned.Add(copy);
		}
		if (!TryReplaceInitialAssets(candidate, out reason))
			return false;
		clonedRequestIds = Array.AsReadOnly(cloned.Select(asset => asset.RequestId).ToArray());
		reason = string.Empty;
		return true;
	}

	public bool SupportsInitialAirState(string? definitionId) =>
		!string.IsNullOrWhiteSpace(definitionId)
		&& _catalog.TryGetUnit(definitionId, out UnitDefinition definition)
		&& definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter;

	public bool SupportsInitialRadarEmissionState(string? definitionId) =>
		!string.IsNullOrWhiteSpace(definitionId)
		&& _catalog.TryGetUnit(definitionId, out UnitDefinition definition)
		&& definition.HasControllableRadarEmissionCapability;

	public bool SupportsInitialEsmState(string? definitionId) =>
		!string.IsNullOrWhiteSpace(definitionId)
		&& _catalog.TryGetUnit(definitionId, out UnitDefinition definition)
		&& definition.HasEsmReceiverCapability;

	public IReadOnlyList<BudgetScenarioObjectiveSet> GetMissionObjectiveSets() => Array.AsReadOnly(
		(_template.Rules.MissionObjectiveSets ?? new List<BudgetScenarioObjectiveSet>())
			.Select(CloneObjectiveSet).ToArray());

	public BudgetTechnologyTreeRules? GetTechnologyTreeRulesSnapshot() =>
		CloneTechnologyTreeRules(_template.Rules.TechnologyTree);

	public IReadOnlyList<BudgetScenarioUnitOption> GetTechnologyUnitOptions()
	{
		HashSet<string> allowed = new(_template.Rules.AllowedUnitDefinitionIds ?? new List<string>(),
			StringComparer.OrdinalIgnoreCase);
		return Array.AsReadOnly(_catalog.Units
			.Where(definition => allowed.Contains(definition.Id))
			.OrderBy(definition => DataCatalog.DisplayKind(definition.Kind), StringComparer.Ordinal)
			.ThenBy(definition => definition.Name, StringComparer.Ordinal)
			.Select(definition => new BudgetScenarioUnitOption(definition.Id,
				$"{DataCatalog.DisplayKind(definition.Kind)} · {definition.Name} ({definition.Id})"))
			.ToArray());
	}

	public IReadOnlyList<WeaponDefinition> GetTechnologyWeaponOptions() => Array.AsReadOnly(
		_catalog.Weapons.OrderBy(weapon => weapon.Name, StringComparer.Ordinal)
			.ThenBy(weapon => weapon.Id, StringComparer.OrdinalIgnoreCase).ToArray());

	/// <summary>
	/// Applies one technology-tree document transaction. The authoring session remains the sole
	/// mutable document owner; Core validates stable node/unit/weapon references before history changes.
	/// </summary>
	public bool TryReplaceTechnologyTree(BudgetTechnologyTreeRules? technologyTree, out string reason)
	{
		string previousSnapshot = SerializeTemplate(_template);
		BudgetTechnologyTreeRules? previous = _template.Rules.TechnologyTree;
		_template.Rules.TechnologyTree = CloneTechnologyTreeRules(technologyTree);
		if (!TryValidateDraftScenario(out reason))
		{
			_template.Rules.TechnologyTree = previous;
			return false;
		}
		return TryCommitDocumentEdit(previousSnapshot, out reason);
	}

	public IReadOnlyList<BudgetDeploymentZone> GetDeploymentZones() => Array.AsReadOnly(
		(_template.Rules.DeploymentZones ?? new List<BudgetDeploymentZone>())
			.Select(CloneDeploymentZone).ToArray());

	public IReadOnlyList<string> GetAllowedUnitDefinitionIds() => Array.AsReadOnly(
		(_template.Rules.AllowedUnitDefinitionIds ?? new List<string>())
			.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray());

	public IReadOnlyList<BudgetScenarioUnitOption> GetUnitOptions(bool allowedForPurchaseOnly = false) =>
		Array.AsReadOnly(_catalog.Units
			.Where(definition => !allowedForPurchaseOnly
				|| (_template.Rules.AllowedUnitDefinitionIds.Contains(definition.Id, StringComparer.OrdinalIgnoreCase)
					&& _catalog.UnitCosts.TryBuildUnitLines(definition, definition.DefaultLoadout,
						out _, out _, out _)))
			.OrderBy(definition => DataCatalog.DisplayKind(definition.Kind), StringComparer.Ordinal)
			.ThenBy(definition => definition.Name, StringComparer.Ordinal)
			.Select(definition => new BudgetScenarioUnitOption(definition.Id,
				$"{DataCatalog.DisplayKind(definition.Kind)} · {definition.Name} ({definition.Id})"))
			.ToArray());

	public IReadOnlyList<BudgetScenarioBatteryOption> GetBatteryOptions() => Array.AsReadOnly(
		_catalog.AirDefenseBatteryTemplates.OrderBy(template => template.Name, StringComparer.Ordinal)
			.Select(template => new BudgetScenarioBatteryOption(template.Id,
				$"{template.Name} ({template.Id})"))
			.ToArray());

	public IReadOnlyList<BudgetScenarioObjectiveAssetOption> GetObjectiveAssetOptions(
		Faction victoryFaction, BudgetScenarioObjectiveKind kind) => Array.AsReadOnly(
		_template.InitialAssets
			.Where(asset => asset.Kind == BudgetScenarioAssetKind.ScenarioGrant
				&& (kind == BudgetScenarioObjectiveKind.DestroyAsset
					? asset.Faction != victoryFaction
					: kind == BudgetScenarioObjectiveKind.ProtectAssetUntilSimulationTime
						&& asset.Faction == victoryFaction))
			.Select(asset => new BudgetScenarioObjectiveAssetOption(asset.RequestId, asset.Faction,
				$"{asset.RequestId} — {asset.DefinitionId} · {asset.Faction}"))
			.OrderBy(option => option.RequestId, StringComparer.Ordinal)
			.ToArray());

	public IReadOnlyList<BudgetScenarioAiActorOption> GetAssignableAiActors() => Array.AsReadOnly(
		_template.InitialAssets
			.Where(asset => asset.Faction != _template.Rules.PlayerFaction
				&& asset.Kind != BudgetScenarioAssetKind.PurchasedBattery
				&& _catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
				&& definition.MaxSpeedKph > 0.05)
			.Select(asset => new BudgetScenarioAiActorOption(asset.RequestId,
				$"{asset.RequestId}  —  {asset.DefinitionId}"))
			.OrderBy(option => option.RequestId, StringComparer.Ordinal).ToArray());

	public IReadOnlyList<BudgetScenarioAirportOption> GetReinforcementAirports() => Array.AsReadOnly(
		_template.InitialAssets
			.Where(asset => asset.Faction != _template.Rules.PlayerFaction
				&& asset.Kind == BudgetScenarioAssetKind.ScenarioGrant
				&& _catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
				&& definition.Kind == UnitKind.Airport)
			.Select(asset => new BudgetScenarioAirportOption(asset.RequestId, asset.Faction,
				$"{asset.RequestId} — {asset.Faction}"))
			.OrderBy(option => option.RequestId, StringComparer.Ordinal).ToArray());

	public IReadOnlyList<BudgetScenarioAircraftOption> GetReinforcementAircraft() => Array.AsReadOnly(
		(_template.Rules.AllowedUnitDefinitionIds ?? new List<string>())
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.Select(id => _catalog.TryGetUnit(id, out UnitDefinition definition) ? definition : null)
			.Where(definition => definition is not null
				&& definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter
				&& _catalog.UnitCosts.TryBuildUnitLines(definition, definition.DefaultLoadout,
					out _, out _, out _))
			.Select(definition => new BudgetScenarioAircraftOption(definition!.Id,
				$"{definition.Id} — {definition.Name}"))
			.OrderBy(option => option.DefinitionId, StringComparer.OrdinalIgnoreCase).ToArray());

	public IReadOnlyList<BudgetScenarioEventAssetOption> GetReinforcementConditionAssets() => Array.AsReadOnly(
		_template.InitialAssets
			.Where(asset => asset.Kind == BudgetScenarioAssetKind.ScenarioGrant)
			.Select(asset => new BudgetScenarioEventAssetOption(asset.RequestId,
				$"{asset.RequestId} — {asset.DefinitionId} · {asset.Faction}"))
			.OrderBy(option => option.RequestId, StringComparer.Ordinal).ToArray());

	public IReadOnlyList<BudgetScenarioEventAiActorOption> GetWaypointEventActors() => Array.AsReadOnly(
		_template.InitialAssets
			.Where(asset => asset.Kind == BudgetScenarioAssetKind.ScenarioGrant
				&& asset.Faction != _template.Rules.PlayerFaction
				&& _catalog.TryGetUnit(asset.DefinitionId, out UnitDefinition definition)
				&& definition.MaxSpeedKph > 0.05)
			.Select(asset =>
			{
				BudgetScenarioInitialAiTask? currentTask = _template.InitialAiTasks
					.FirstOrDefault(task => task.UnitAssetRequestId == asset.RequestId);
				string taskContext = currentTask is null
					? string.Empty
					: $" · 已有任务 {currentTask.Id}，事件触发后改派";
				return new BudgetScenarioEventAiActorOption(asset.RequestId, asset.Faction,
					$"{asset.RequestId} — {asset.DefinitionId} · {asset.Faction}{taskContext}");
			})
			.OrderBy(option => option.RequestId, StringComparer.Ordinal).ToArray());

	public IReadOnlyList<BudgetScenarioTaskCompletionTriggerOption> GetTaskCompletionEventTriggers()
	{
		Dictionary<string, BudgetScenarioInitialAsset> assetsByRequestId = _template.InitialAssets
			.Where(asset => asset.Kind == BudgetScenarioAssetKind.ScenarioGrant)
			.ToDictionary(asset => asset.RequestId, StringComparer.Ordinal);
		List<BudgetScenarioTaskCompletionTriggerOption> options = new();
		foreach (BudgetScenarioInitialAiTask task in _template.InitialAiTasks)
		{
			if (task.Kind is not (UnitMissionTaskKind.MoveToWaypoint or UnitMissionTaskKind.FollowWaypointRoute)
				|| !assetsByRequestId.TryGetValue(task.UnitAssetRequestId, out BudgetScenarioInitialAsset? asset)
				|| asset.Faction == _template.Rules.PlayerFaction)
				continue;
			options.Add(new BudgetScenarioTaskCompletionTriggerOption(task.Id, asset.RequestId,
				asset.Faction, $"{task.Id} — {asset.RequestId} · {asset.Faction}"));
		}
		foreach (BudgetScenarioReinforcementEvent authoredEvent in _template.Rules.ReinforcementEvents)
		{
			foreach (BudgetScenarioEventAction action in authoredEvent.Actions.Where(item =>
				item.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
				&& item.MissionTaskKind is (UnitMissionTaskKind.MoveToWaypoint or UnitMissionTaskKind.FollowWaypointRoute)))
			{
				if (!assetsByRequestId.TryGetValue(action.TargetAssetRequestId,
					out BudgetScenarioInitialAsset? asset)
					|| asset.Faction == _template.Rules.PlayerFaction
					|| asset.Faction != authoredEvent.Faction)
					continue;
				options.Add(new BudgetScenarioTaskCompletionTriggerOption(action.MissionTaskId,
					action.TargetAssetRequestId, asset.Faction,
					$"{action.MissionTaskId} — {action.TargetAssetRequestId} · {asset.Faction}（事件 {authoredEvent.Id}）"));
			}
		}
		return Array.AsReadOnly(options.OrderBy(option => option.TaskId, StringComparer.Ordinal)
			.ThenBy(option => option.AssetRequestId, StringComparer.Ordinal).ToArray());
	}

	public IReadOnlyList<BudgetScenarioEventCompletionTriggerOption> GetEventCompletionTriggerOptions() =>
		Array.AsReadOnly(_template.Rules.ReinforcementEvents
			.Select(authoredEvent => new BudgetScenarioEventCompletionTriggerOption(authoredEvent.Id,
				authoredEvent.Faction, $"{authoredEvent.Id} · {authoredEvent.Faction}"))
			.OrderBy(option => option.EventId, StringComparer.Ordinal).ToArray());

	public IReadOnlyList<BudgetScenarioEventObjectiveOption> GetEventCompletionObjectives() => Array.AsReadOnly(
		(_template.Rules.MissionObjectiveSets ?? new List<BudgetScenarioObjectiveSet>())
			.Where(set => set.VictoryFaction != _template.Rules.PlayerFaction)
			.SelectMany(set => set.Conditions
				.Where(objective => objective.Kind == BudgetScenarioObjectiveKind.EventTriggered)
				.Select(objective => new BudgetScenarioEventObjectiveOption(objective.Id, set.VictoryFaction,
					$"{objective.Id} — {set.VictoryFaction}")))
			.OrderBy(option => option.ObjectiveId, StringComparer.Ordinal).ToArray());

	public bool TryReplaceInitialAiTasks(IEnumerable<BudgetScenarioInitialAiTask>? tasks, out string reason)
	{
		if (tasks is null)
		{
			reason = "AI 航路任务集合为空。";
			return false;
		}
		BudgetScenarioInitialAiTask[] candidate = tasks.Select(CloneTask).ToArray();
		string previousSnapshot = SerializeTemplate(_template);
		List<BudgetScenarioInitialAiTask> previous = _template.InitialAiTasks;
		_template.InitialAiTasks = candidate.ToList();
		if (!BudgetMatchScenarioFactory.TryValidateTemplateAuthoringData(_template, _catalog, out reason)
			|| candidate.Any(task => task.WaypointXKm < 0.0 || task.WaypointXKm > MapWidthKm
				|| task.WaypointYKm < 0.0 || task.WaypointYKm > MapHeightKm
				|| (task.Kind == UnitMissionTaskKind.PatrolBetweenWaypoints
					&& (task.SecondaryWaypointXKm < 0.0 || task.SecondaryWaypointXKm > MapWidthKm
						|| task.SecondaryWaypointYKm < 0.0 || task.SecondaryWaypointYKm > MapHeightKm))
				|| (task.Kind == UnitMissionTaskKind.PatrolWithinArea
					&& (task.WaypointXKm - task.PatrolRadiusKm < 0.0
						|| task.WaypointXKm + task.PatrolRadiusKm > MapWidthKm
						|| task.WaypointYKm - task.PatrolRadiusKm < 0.0
						|| task.WaypointYKm + task.PatrolRadiusKm > MapHeightKm))
				|| (task.Kind == UnitMissionTaskKind.FollowWaypointRoute
					&& !UnitMissionTaskRoute.IsValid(task.RouteWaypoints, MapWidthKm, MapHeightKm))))
		{
			if (string.IsNullOrWhiteSpace(reason))
				reason = "AI 航点超出当前关卡地图边界。";
			_template.InitialAiTasks = previous;
			return false;
		}
		return TryCommitDocumentEdit(previousSnapshot, out reason);
	}

	public bool TryReplaceReinforcementEvents(IEnumerable<BudgetScenarioReinforcementEvent>? events, out string reason)
	{
		if (events is null)
		{
			reason = "增援事件集合为空。";
			return false;
		}
		BudgetScenarioReinforcementEvent[] candidate = events.Select(CloneReinforcementEvent).ToArray();
		string previousSnapshot = SerializeTemplate(_template);
		List<BudgetScenarioReinforcementEvent> previous = _template.Rules.ReinforcementEvents;
		_template.Rules.ReinforcementEvents = candidate.ToList();
		if (!BudgetMatchScenarioFactory.TryValidateTemplateAuthoringData(_template, _catalog, out reason))
		{
			_template.Rules.ReinforcementEvents = previous;
			return false;
		}
		return TryCommitDocumentEdit(previousSnapshot, out reason);
	}

	public bool TryReplaceInitialAssets(IEnumerable<BudgetScenarioInitialAsset>? assets, out string reason)
	{
		if (assets is null)
		{
			reason = "初始资产集合为空。";
			return false;
		}

		BudgetScenarioInitialAsset[] candidate = assets.Select(CloneInitialAsset).ToArray();
		string previousSnapshot = SerializeTemplate(_template);
		List<BudgetScenarioInitialAsset> previous = _template.InitialAssets;
		_template.InitialAssets = candidate.ToList();
		if (candidate.Any(asset => asset.XKm < 0.0 || asset.XKm > MapWidthKm
			|| asset.YKm < 0.0 || asset.YKm > MapHeightKm))
		{
			_template.InitialAssets = previous;
			reason = "初始资产坐标超出当前地图边界。";
			return false;
		}
		if (!BudgetMatchScenarioFactory.TryValidateTemplateAuthoringData(_template, _catalog, out reason))
		{
			_template.InitialAssets = previous;
			return false;
		}
		return TryCommitDocumentEdit(previousSnapshot, out reason);
	}

	public bool TryReplaceMissionObjectiveSets(IEnumerable<BudgetScenarioObjectiveSet>? objectiveSets,
		out string reason)
	{
		if (objectiveSets is null)
		{
			reason = "关卡目标组集合为空。";
			return false;
		}

		BudgetScenarioObjectiveSet[] candidate = objectiveSets.Select(CloneObjectiveSet).ToArray();
		string previousSnapshot = SerializeTemplate(_template);
		List<BudgetScenarioObjectiveSet> previous = _template.Rules.MissionObjectiveSets;
		_template.Rules.MissionObjectiveSets = candidate.ToList();
		if (!TryValidateDraftScenario(out reason))
		{
			_template.Rules.MissionObjectiveSets = previous;
			return false;
		}
		return TryCommitDocumentEdit(previousSnapshot, out reason);
	}

	public bool TryReplaceScenarioRules(string? briefing, string? playerObjective,
		Faction playerFaction, long defenderInitialBudgetUsd, long attackerInitialBudgetUsd,
		IEnumerable<string>? allowedUnitDefinitionIds, IEnumerable<BudgetDeploymentZone>? deploymentZones,
		out string reason) => TryReplaceScenarioRules(briefing, playerObjective, playerFaction,
			defenderInitialBudgetUsd, attackerInitialBudgetUsd, allowedUnitDefinitionIds, deploymentZones,
			_template.Rules.PreparationPurchaseRefundPercent, _template.Rules.RecommendedDifficulty, out reason);

	public bool TryReplaceScenarioRules(string? briefing, string? playerObjective,
		Faction playerFaction, long defenderInitialBudgetUsd, long attackerInitialBudgetUsd,
		IEnumerable<string>? allowedUnitDefinitionIds, IEnumerable<BudgetDeploymentZone>? deploymentZones,
		int preparationPurchaseRefundPercent, out string reason)
		=> TryReplaceScenarioRules(briefing, playerObjective, playerFaction, defenderInitialBudgetUsd,
			attackerInitialBudgetUsd, allowedUnitDefinitionIds, deploymentZones,
			preparationPurchaseRefundPercent, _template.Rules.RecommendedDifficulty, out reason);

	public bool TryReplaceScenarioRules(string? briefing, string? playerObjective,
		Faction playerFaction, long defenderInitialBudgetUsd, long attackerInitialBudgetUsd,
		IEnumerable<string>? allowedUnitDefinitionIds, IEnumerable<BudgetDeploymentZone>? deploymentZones,
		int preparationPurchaseRefundPercent, BudgetScenarioDifficulty recommendedDifficulty, out string reason)
	{
		if (briefing is null || playerObjective is null || allowedUnitDefinitionIds is null || deploymentZones is null)
		{
			reason = "关卡说明、采购许可或部署区集合为空。";
			return false;
		}

		string previousSnapshot = SerializeTemplate(_template);
		BudgetMatchRules rules = _template.Rules;
		string oldBriefing = rules.ScenarioBriefing;
		string oldObjective = rules.PlayerObjective;
		Faction oldPlayerFaction = rules.PlayerFaction;
		BudgetScenarioDifficulty oldRecommendedDifficulty = rules.RecommendedDifficulty;
		long oldDefenderBudget = rules.DefenderInitialBudgetUsd;
		long oldAttackerBudget = rules.AttackerInitialBudgetUsd;
		int oldPreparationPurchaseRefundPercent = rules.PreparationPurchaseRefundPercent;
		List<string> oldAllowedUnits = rules.AllowedUnitDefinitionIds;
		List<BudgetDeploymentZone> oldZones = rules.DeploymentZones;

		rules.ScenarioBriefing = briefing.Trim();
		rules.PlayerObjective = playerObjective.Trim();
		rules.PlayerFaction = playerFaction;
		rules.RecommendedDifficulty = recommendedDifficulty;
		rules.DefenderInitialBudgetUsd = defenderInitialBudgetUsd;
		rules.AttackerInitialBudgetUsd = attackerInitialBudgetUsd;
		rules.PreparationPurchaseRefundPercent = preparationPurchaseRefundPercent;
		rules.AllowedUnitDefinitionIds = allowedUnitDefinitionIds
			.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		rules.DeploymentZones = deploymentZones.Select(CloneDeploymentZone).ToList();
		if (!TryValidateCompleteScenario(out reason))
		{
			rules.ScenarioBriefing = oldBriefing;
			rules.PlayerObjective = oldObjective;
			rules.PlayerFaction = oldPlayerFaction;
			rules.RecommendedDifficulty = oldRecommendedDifficulty;
			rules.DefenderInitialBudgetUsd = oldDefenderBudget;
			rules.AttackerInitialBudgetUsd = oldAttackerBudget;
			rules.PreparationPurchaseRefundPercent = oldPreparationPurchaseRefundPercent;
			rules.AllowedUnitDefinitionIds = oldAllowedUnits;
			rules.DeploymentZones = oldZones;
			return false;
		}
		return TryCommitDocumentEdit(previousSnapshot, out reason);
	}

	public bool TryUndo(out string reason)
	{
		if (_undoHistory.Count == 0)
		{
			reason = "当前关卡草稿没有可撤销的文档事务。";
			return false;
		}

		DocumentSnapshot previous = _undoHistory[^1];
		if (!TryDeserializeTemplate(previous.Json, out BudgetScenarioTemplate? candidate, out reason)
			|| candidate is null
			|| !BudgetMatchScenarioFactory.TryValidateDraftForAuthoring(candidate, _catalog, _mapLibrary, out reason))
			return false;

		string currentSnapshot = SerializeTemplate(_template);
		if (!TryPushHistory(_redoHistory, ref _redoHistoryBytes, currentSnapshot, out reason))
			return false;
		_undoHistory.RemoveAt(_undoHistory.Count - 1);
		_undoHistoryBytes -= previous.Utf8Bytes;
		_template = candidate;
		DocumentRevision++;
		RefreshDirtyState(previous.Json);
		reason = string.Empty;
		return true;
	}

	public bool TryRedo(out string reason)
	{
		if (_redoHistory.Count == 0)
		{
			reason = "当前关卡草稿没有可重做的文档事务。";
			return false;
		}

		DocumentSnapshot next = _redoHistory[^1];
		if (!TryDeserializeTemplate(next.Json, out BudgetScenarioTemplate? candidate, out reason)
			|| candidate is null
			|| !BudgetMatchScenarioFactory.TryValidateDraftForAuthoring(candidate, _catalog, _mapLibrary, out reason))
			return false;

		string currentSnapshot = SerializeTemplate(_template);
		if (!TryPushHistory(_undoHistory, ref _undoHistoryBytes, currentSnapshot, out reason))
			return false;
		_redoHistory.RemoveAt(_redoHistory.Count - 1);
		_redoHistoryBytes -= next.Utf8Bytes;
		_template = candidate;
		DocumentRevision++;
		RefreshDirtyState(next.Json);
		reason = string.Empty;
		return true;
	}

	public bool TryPublishNewVersion(string? version, out BudgetScenarioPackageIdentity? identity,
		out string reason)
	{
		identity = null;
		BudgetScenarioValidationReport validation = GetValidationReport();
		if (!validation.CanPublish)
		{
			reason = validation.Issues.FirstOrDefault(issue =>
				issue.Severity == BudgetScenarioValidationSeverity.Error)?.Message
				?? validation.Issues.FirstOrDefault()?.Message
				?? "Core 校验未允许正式发布。";
			return false;
		}
		if (!TryParseVersion(version, out Version parsedVersion))
		{
			reason = "版本必须是三段式数字版本，例如 1.0.0。";
			return false;
		}
		if (!IsNewPackage && (!TryParseVersion(_manifest.Version, out Version previousVersion)
			|| parsedVersion.CompareTo(previousVersion) <= 0))
		{
			reason = "发布版本必须高于已打开的不可变版本。";
			return false;
		}
		if (IsNewPackage && !TryEnsureScenarioIdAvailable(_scenarioRoot, _manifest.Id,
			_catalog, _mapLibrary, out reason))
			return false;

		var candidateManifest = new BudgetScenarioPackageManifest
		{
			SchemaVersion = _manifest.SchemaVersion,
			Id = _manifest.Id,
			Name = _template.Rules.ScenarioName,
			Version = version!.Trim(),
			RequiredScenarioSchemaVersion = BudgetScenarioTemplate.CurrentSchemaVersion,
			Dependencies = _manifest.Dependencies.Select(dependency => new BudgetScenarioPackageDependency
			{
				Id = dependency.Id,
				Version = dependency.Version,
				ContentSha256 = dependency.ContentSha256
			}).ToList(),
			ScenarioPricePolicyVersion = _manifest.ScenarioPricePolicyVersion,
			ScenarioPriceFingerprint = _manifest.ScenarioPriceFingerprint,
			ScenarioDefinitionFingerprint = _manifest.ScenarioDefinitionFingerprint
		};
		if (!BudgetScenarioLibrary.TryPrepareNewPackageManifest(candidateManifest, _template, _catalog,
			out BudgetScenarioPackageManifest? preparedManifest, out reason) || preparedManifest is null)
			return false;
		candidateManifest = preparedManifest;
		if (!BudgetScenarioLibrary.TrySaveNew(_scenarioRoot, candidateManifest, _template, _catalog,
			_mapLibrary, out identity, out reason) || identity is null)
			return false;

		if (!BudgetScenarioLibrary.TryOpen(_scenarioRoot, _catalog, _mapLibrary,
			out BudgetScenarioLibrary? publishedLibrary, out reason) || publishedLibrary is null
			|| !publishedLibrary.TryResolve(identity, out BudgetScenarioPackageEntry? publishedEntry)
			|| publishedEntry is null)
		{
			if (string.IsNullOrWhiteSpace(reason))
				reason = "关卡已写入但无法从正式关卡库重新加载确切内容身份；文件保持原样，请刷新目录后检查。";
			return false;
		}
		_manifest = publishedEntry.CreateManifestCopy();
		_template = CreateEditableTemplateCopy(publishedEntry);
		_sourcePackageIdentity = publishedEntry.Identity;
		IsNewPackage = false;
		ClearDocumentHistory();
		_publishedTemplateSnapshot = SerializeTemplate(_template);
		IsDirty = false;
		DocumentRevision++;
		reason = string.Empty;
		return true;
	}

	private bool TryCommitDocumentEdit(string previousSnapshot, out string reason)
	{
		string currentSnapshot = SerializeTemplate(_template);
		if (string.Equals(previousSnapshot, currentSnapshot, StringComparison.Ordinal))
		{
			RefreshDirtyState(currentSnapshot);
			reason = string.Empty;
			return true;
		}

		if (!TryPushHistory(_undoHistory, ref _undoHistoryBytes, previousSnapshot, out reason))
		{
			if (TryDeserializeTemplate(previousSnapshot, out BudgetScenarioTemplate? previous, out _)
				&& previous is not null)
				_template = previous;
			return false;
		}
		_redoHistory.Clear();
		_redoHistoryBytes = 0;
		DocumentRevision++;
		RefreshDirtyState(currentSnapshot);
		reason = string.Empty;
		return true;
	}

	private void RefreshDirtyState(string currentSnapshot) =>
		IsDirty = IsNewPackage || _publishedTemplateSnapshot is null
			|| !string.Equals(currentSnapshot, _publishedTemplateSnapshot, StringComparison.Ordinal);

	private void ClearDocumentHistory()
	{
		_undoHistory.Clear();
		_redoHistory.Clear();
		_undoHistoryBytes = 0;
		_redoHistoryBytes = 0;
	}

	private static bool TryPushHistory(List<DocumentSnapshot> history, ref int historyBytes,
		string json, out string reason)
	{
		int snapshotBytes = Encoding.UTF8.GetByteCount(json);
		if (snapshotBytes > MaximumDocumentHistoryBytes)
		{
			reason = "关卡文档快照超过 8 MiB 撤销事务限制；本次编辑或历史操作未应用。";
			return false;
		}

		while (history.Count >= MaximumDocumentHistoryEntries
			|| historyBytes + snapshotBytes > MaximumDocumentHistoryBytes)
		{
			historyBytes -= history[0].Utf8Bytes;
			history.RemoveAt(0);
		}
		history.Add(new DocumentSnapshot(json, snapshotBytes));
		historyBytes += snapshotBytes;
		reason = string.Empty;
		return true;
	}

	private static string SerializeTemplate(BudgetScenarioTemplate template) =>
		JsonSerializer.Serialize(template);

	private static bool TryDeserializeTemplate(string json, out BudgetScenarioTemplate? template,
		out string reason)
	{
		try
		{
			template = JsonSerializer.Deserialize<BudgetScenarioTemplate>(json);
			if (template is null)
			{
				reason = "关卡撤销历史快照为空。";
				return false;
			}
			reason = string.Empty;
			return true;
		}
		catch (JsonException exception)
		{
			template = null;
			reason = "关卡撤销历史快照无法读取：" + exception.Message;
			return false;
		}
		catch (NotSupportedException exception)
		{
			template = null;
			reason = "关卡撤销历史快照包含不支持的数据：" + exception.Message;
			return false;
		}
	}

	private static BudgetScenarioInitialAiTask CloneTask(BudgetScenarioInitialAiTask task) => new()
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

	private static BudgetScenarioInitialAsset CloneInitialAsset(BudgetScenarioInitialAsset asset) => new()
	{
		RequestId = asset.RequestId,
		Kind = asset.Kind,
		DefinitionId = asset.DefinitionId,
		BatteryTemplateId = asset.BatteryTemplateId,
		Faction = asset.Faction,
		XKm = asset.XKm,
		YKm = asset.YKm,
		CommandRootAssetRequestId = asset.CommandRootAssetRequestId,
		PowerSourceAssetRequestId = asset.PowerSourceAssetRequestId,
		InitialHeadingDegrees = asset.InitialHeadingDegrees,
		InitialLoadout = (asset.InitialLoadout ?? new List<LoadoutEntry>())
			.Select(entry => new LoadoutEntry(entry.WeaponId, entry.Count)).ToList(),
		InitialHealthFraction = asset.InitialHealthFraction,
		InitialAirState = asset.InitialAirState is BudgetScenarioInitialAirState airState
			? new BudgetScenarioInitialAirState
			{
				HeadingDegrees = airState.HeadingDegrees,
				AltitudeKm = airState.AltitudeKm,
				TrueAirspeedKph = airState.TrueAirspeedKph,
				FuelMassKg = airState.FuelMassKg
			}
			: null,
		InitialSensorState = asset.InitialSensorState is BudgetScenarioInitialSensorState sensorState
			? new BudgetScenarioInitialSensorState
			{
				RadarEmissionEnabled = sensorState.RadarEmissionEnabled,
				EsmEnabled = sensorState.EsmEnabled
			}
			: null,
		InitialAutoControlEnabled = asset.InitialAutoControlEnabled
	};

	private static BudgetScenarioObjectiveSet CloneObjectiveSet(BudgetScenarioObjectiveSet set) => new()
	{
		VictoryFaction = set.VictoryFaction,
		CompletionMode = set.CompletionMode,
		Conditions = (set.Conditions ?? new List<BudgetScenarioObjective>())
			.Select(objective => new BudgetScenarioObjective
			{
				Id = objective.Id,
				Kind = objective.Kind,
				AssetRequestId = objective.AssetRequestId,
				TargetFaction = objective.TargetFaction,
				RequiredSimulationSeconds = objective.RequiredSimulationSeconds
		}).ToList()
	};

	private static BudgetTechnologyTreeRules? CloneTechnologyTreeRules(BudgetTechnologyTreeRules? source)
	{
		if (source is null)
			return null;
		return new BudgetTechnologyTreeRules
		{
			SchemaVersion = source.SchemaVersion,
			OpponentAiPolicy = source.OpponentAiPolicy,
			AiResearchBudgetFraction = source.AiResearchBudgetFraction,
			AiProcurementBudgetFraction = source.AiProcurementBudgetFraction,
			AircraftProductionSeconds = source.AircraftProductionSeconds,
			AirportParkingCapacity = source.AirportParkingCapacity,
			UnitKillRewardPercent = source.UnitKillRewardPercent,
			Nodes = source.Nodes?.Select(node => node is null ? null! : new BudgetTechnologyNode
			{
				Id = node.Id,
				Name = node.Name,
				Description = node.Description,
				BranchId = node.BranchId,
				EraLabel = node.EraLabel,
				ResearchCostUsd = node.ResearchCostUsd,
				ResearchDurationSeconds = node.ResearchDurationSeconds,
				PrerequisiteNodeIds = node.PrerequisiteNodeIds?.ToList()!,
				UnlockUnitDefinitionIds = node.UnlockUnitDefinitionIds?.ToList()!,
				UnlockWeaponDefinitionIds = node.UnlockWeaponDefinitionIds?.ToList()!
			}).ToList()!,
			Factions = source.Factions?.Select(faction => faction is null ? null! : new BudgetFactionTechnologySetup
			{
				Faction = faction.Faction,
				InitiallyCompletedNodeIds = faction.InitiallyCompletedNodeIds?.ToList()!,
				InitiallyUnlockedUnitDefinitionIds = faction.InitiallyUnlockedUnitDefinitionIds?.ToList()!,
				InitiallyUnlockedWeaponDefinitionIds = faction.InitiallyUnlockedWeaponDefinitionIds?.ToList()!
			}).ToList()!
		};
	}

	private static BudgetDeploymentZone CloneDeploymentZone(BudgetDeploymentZone zone) => new()
	{
		Faction = zone.Faction,
		MinimumXKm = zone.MinimumXKm,
		MaximumXKm = zone.MaximumXKm,
		MinimumYKm = zone.MinimumYKm,
		MaximumYKm = zone.MaximumYKm
	};

	private bool TryValidateCompleteScenario(out string reason) =>
		BudgetMatchScenarioFactory.TryCreateFromTemplate(_template, _catalog, _mapLibrary, out _, out reason);

	private bool TryValidateDraftScenario(out string reason) =>
		BudgetMatchScenarioFactory.TryValidateDraftForAuthoring(_template, _catalog, _mapLibrary, out reason);

	private static bool TryValidateRecoveryHistory(IReadOnlyList<string>? snapshots, string scenarioId,
		SimulationContentCatalog catalog, TerrainMapLibrary? mapLibrary,
		out List<DocumentSnapshot>? history, out int historyBytes, out string reason)
	{
		history = null;
		historyBytes = 0;
		reason = string.Empty;
		if (snapshots is null || snapshots.Count > MaximumDocumentHistoryEntries)
		{
			reason = "关卡恢复历史条数超过限制。";
			return false;
		}

		var restored = new List<DocumentSnapshot>(snapshots.Count);
		foreach (string? json in snapshots)
		{
			if (string.IsNullOrEmpty(json))
			{
				reason = "关卡恢复历史中包含空快照。";
				return false;
			}
			int bytes;
			try
			{
				bytes = Encoding.UTF8.GetByteCount(json);
				historyBytes = checked(historyBytes + bytes);
			}
			catch (OverflowException)
			{
				reason = "关卡恢复历史大小溢出。";
				return false;
			}
			if (bytes > MaximumDocumentHistoryBytes || historyBytes > MaximumDocumentHistoryBytes
				|| !TryDeserializeTemplate(json, out BudgetScenarioTemplate? template, out reason)
				|| template is null || template.Rules is null
				|| !string.Equals(template.Rules.ScenarioId, scenarioId, StringComparison.Ordinal)
				|| !BudgetMatchScenarioFactory.TryValidateDraftForAuthoring(template, catalog, mapLibrary, out reason))
			{
				if (string.IsNullOrWhiteSpace(reason))
					reason = "关卡恢复历史快照无效或引用了其他关卡。";
				return false;
			}
			restored.Add(new DocumentSnapshot(json, bytes));
		}
		history = restored;
		reason = string.Empty;
		return true;
	}

	private static bool ManifestMatchesSource(BudgetScenarioPackageManifest candidate,
		BudgetScenarioPackageManifest source)
	{
		if (candidate.Dependencies is null || source.Dependencies is null
			|| candidate.SchemaVersion != source.SchemaVersion
			|| candidate.ScenarioPricePolicyVersion != source.ScenarioPricePolicyVersion
			|| !string.Equals(candidate.ScenarioPriceFingerprint, source.ScenarioPriceFingerprint,
				StringComparison.OrdinalIgnoreCase)
			|| !string.Equals(candidate.ScenarioDefinitionFingerprint, source.ScenarioDefinitionFingerprint,
				StringComparison.OrdinalIgnoreCase)
			|| !string.Equals(candidate.Id, source.Id, StringComparison.Ordinal)
			|| !string.Equals(candidate.Name, source.Name, StringComparison.Ordinal)
			|| !string.Equals(candidate.Version, source.Version, StringComparison.Ordinal)
			|| candidate.RequiredScenarioSchemaVersion != source.RequiredScenarioSchemaVersion
			|| candidate.Dependencies.Count != source.Dependencies.Count)
			return false;

		for (int index = 0; index < source.Dependencies.Count; index++)
		{
			BudgetScenarioPackageDependency candidateDependency = candidate.Dependencies[index];
			BudgetScenarioPackageDependency sourceDependency = source.Dependencies[index];
			if (!string.Equals(candidateDependency.Id, sourceDependency.Id, StringComparison.Ordinal)
				|| !string.Equals(candidateDependency.Version, sourceDependency.Version, StringComparison.Ordinal)
				|| !string.Equals(candidateDependency.ContentSha256, sourceDependency.ContentSha256,
					StringComparison.OrdinalIgnoreCase))
				return false;
		}
		return true;
	}

	private static bool CanJoinCommandGroupDefinition(UnitDefinition definition) =>
		SimulationWorld.CanJoinCommandGroup(definition);

	private static BudgetScenarioReinforcementEvent CloneReinforcementEvent(
		BudgetScenarioReinforcementEvent authoredEvent) => new()
	{
		Id = authoredEvent.Id,
		TriggerKind = authoredEvent.TriggerKind,
		TriggerAtSimulationSeconds = authoredEvent.TriggerAtSimulationSeconds,
		TriggerAssetRequestId = authoredEvent.TriggerAssetRequestId,
		TriggerMissionTaskId = authoredEvent.TriggerMissionTaskId,
		TriggerEventId = authoredEvent.TriggerEventId,
		Faction = authoredEvent.Faction,
		MaximumOccurrences = authoredEvent.MaximumOccurrences,
		RepeatIntervalSeconds = authoredEvent.RepeatIntervalSeconds,
		CancelIfAssetDestroyedRequestId = authoredEvent.CancelIfAssetDestroyedRequestId,
		ContinueAfterFailure = authoredEvent.ContinueAfterFailure,
		Actions = authoredEvent.Actions.Select(action => new BudgetScenarioEventAction
		{
			Kind = action.Kind,
			EntryAirportAssetRequestId = action.EntryAirportAssetRequestId,
			AircraftDefinitionId = action.AircraftDefinitionId,
			TargetAssetRequestId = action.TargetAssetRequestId,
			TargetObjectiveId = action.TargetObjectiveId,
			MissionTaskId = action.MissionTaskId,
			MissionTaskKind = action.MissionTaskKind,
			MissionTaskWaypointXKm = action.MissionTaskWaypointXKm,
			MissionTaskWaypointYKm = action.MissionTaskWaypointYKm,
			MissionTaskSecondaryWaypointXKm = action.MissionTaskSecondaryWaypointXKm,
			MissionTaskSecondaryWaypointYKm = action.MissionTaskSecondaryWaypointYKm,
			MissionTaskPatrolRadiusKm = action.MissionTaskPatrolRadiusKm,
			MissionTaskRouteWaypoints = action.MissionTaskRouteWaypoints?.ToList(),
			BudgetIncomeFaction = action.BudgetIncomeFaction,
			BudgetIncomeAmountUsd = action.BudgetIncomeAmountUsd
		}).ToList()
	};

	private static BudgetScenarioTemplate CreateEditableTemplateCopy(BudgetScenarioPackageEntry entry)
	{
		BudgetScenarioTemplate template = entry.CreateTemplateCopy();
		template.Rules.ScenarioPackageVersion = string.Empty;
		template.Rules.ScenarioPackageContentSha256 = string.Empty;
		return template;
	}

	private static bool TryParseVersion(string? value, out Version version)
	{
		version = new Version(0, 0, 0);
		if (string.IsNullOrWhiteSpace(value))
			return false;
		string[] parts = value.Trim().Split('.');
		if (parts.Length != 3 || parts.Any(part => part.Length == 0
			|| !part.All(character => character is >= '0' and <= '9'))
			|| !int.TryParse(parts[0], System.Globalization.NumberStyles.None,
				System.Globalization.CultureInfo.InvariantCulture, out int major)
			|| !int.TryParse(parts[1], System.Globalization.NumberStyles.None,
				System.Globalization.CultureInfo.InvariantCulture, out int minor)
			|| !int.TryParse(parts[2], System.Globalization.NumberStyles.None,
				System.Globalization.CultureInfo.InvariantCulture, out int patch))
			return false;
		version = new Version(major, minor, patch);
		return true;
	}

	private static bool TryEnsureScenarioIdAvailable(string scenarioRoot, string scenarioId,
		SimulationContentCatalog catalog, TerrainMapLibrary? mapLibrary, out string reason)
	{
		if (!BudgetScenarioLibrary.TryOpen(scenarioRoot, catalog, mapLibrary,
			out BudgetScenarioLibrary? library, out reason) || library is null)
			return false;
		if (library.Entries.Any(entry => string.Equals(entry.Identity.Id, scenarioId, StringComparison.Ordinal)))
		{
			reason = $"场景 ID「{scenarioId}」已存在于关卡库；另存为必须使用全新的 ID。";
			return false;
		}

		try
		{
			string root = Path.GetFullPath(scenarioRoot);
			if (Directory.Exists(root))
			{
				string filePrefix = scenarioId + "-";
				foreach (string path in Directory.EnumerateFileSystemEntries(root, "*", SearchOption.TopDirectoryOnly))
				{
					string fileName = Path.GetFileName(path);
					if (fileName.StartsWith(filePrefix, StringComparison.OrdinalIgnoreCase)
						&& string.Equals(Path.GetExtension(fileName), BudgetScenarioLibrary.PackageExtension,
							StringComparison.OrdinalIgnoreCase))
					{
						reason = $"场景 ID「{scenarioId}」已有包文件或同名目录；不会覆盖或复用该 ID。";
						return false;
					}
				}
			}
		}
		catch (Exception exception) when (exception is ArgumentException or IOException
			or UnauthorizedAccessException or NotSupportedException)
		{
			reason = "无法确认场景 ID 是否冲突，因此拒绝另存为：" + exception.Message;
			return false;
		}

		reason = string.Empty;
		return true;
	}
}
