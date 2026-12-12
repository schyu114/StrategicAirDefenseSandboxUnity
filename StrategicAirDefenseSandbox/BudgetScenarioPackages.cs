using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StrategicAirDefenseSandbox;

public sealed class BudgetScenarioPackageManifest
{
	public const int LegacyAllEnabledSchemaVersion = 1;
	/// <summary>Current schema binds exact scenario-reachable definitions and effective prices.</summary>
	public const int CurrentSchemaVersion = 2;
	public const int ScenarioPriceScopeSchemaVersion = CurrentSchemaVersion;

	// Keep direct legacy document construction byte-compatible; the editor explicitly authors schema 2.
	public int SchemaVersion { get; set; } = LegacyAllEnabledSchemaVersion;
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Version { get; set; } = "1.0.0";
	public int RequiredScenarioSchemaVersion { get; set; } = BudgetScenarioTemplate.CurrentSchemaVersion;
	public List<BudgetScenarioPackageDependency> Dependencies { get; set; } = new();
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public int ScenarioPricePolicyVersion { get; set; }
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public string? ScenarioPriceFingerprint { get; set; }
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public string? ScenarioDefinitionFingerprint { get; set; }
}

public sealed class BudgetScenarioPackageDependency
{
	public string Id { get; set; } = string.Empty;
	public string Version { get; set; } = string.Empty;
	public string ContentSha256 { get; set; } = string.Empty;
}

public sealed record BudgetScenarioPackageIdentity(string Id, string Version, string ContentSha256);

public sealed class BudgetScenarioPackageDocument
{
	public int SchemaVersion { get; set; } = BudgetScenarioPackageManifest.LegacyAllEnabledSchemaVersion;
	public BudgetScenarioPackageManifest Manifest { get; set; } = new();
	public BudgetScenarioTemplate Scenario { get; set; } = new();
}

/// <summary>An immutable validated package snapshot. Callers receive a fresh template copy.</summary>
public sealed class BudgetScenarioPackageEntry
{
	private readonly byte[] _templateSnapshot;
	private readonly byte[] _manifestSnapshot;

	public BudgetScenarioPackageIdentity Identity { get; }
	public string Name { get; }
	public string ScenarioBriefing { get; }
	public string PlayerObjective { get; }
	public Faction PlayerFaction { get; }
	public bool HasTechnologyTree { get; }
	public BudgetScenarioDifficulty RecommendedDifficulty { get; }

	internal BudgetScenarioPackageEntry(BudgetScenarioPackageIdentity identity, string name,
		BudgetScenarioPackageManifest manifest, BudgetScenarioTemplate template)
	{
		Identity = identity;
		Name = name;
		ScenarioBriefing = template.Rules.ScenarioBriefing;
		PlayerObjective = template.Rules.PlayerObjective;
		PlayerFaction = template.Rules.PlayerFaction;
		HasTechnologyTree = template.Rules.TechnologyTree is not null;
		RecommendedDifficulty = template.Rules.RecommendedDifficulty;
		_manifestSnapshot = JsonSerializer.SerializeToUtf8Bytes(manifest, BudgetScenarioPackageJson.Options);
		_templateSnapshot = JsonSerializer.SerializeToUtf8Bytes(template, BudgetScenarioPackageJson.Options);
	}

	public BudgetScenarioPackageManifest CreateManifestCopy() =>
		JsonSerializer.Deserialize<BudgetScenarioPackageManifest>(_manifestSnapshot, BudgetScenarioPackageJson.Options)
		?? throw new InvalidDataException("已验证的预算关包清单快照无法复制。");

	public BudgetScenarioTemplate CreateTemplateCopy() =>
		JsonSerializer.Deserialize<BudgetScenarioTemplate>(_templateSnapshot, BudgetScenarioPackageJson.Options)
		?? throw new InvalidDataException("已验证的预算关模板快照无法复制。");
}

/// <summary>
/// Loads bounded, data-only scenario packages. A bad package is isolated as a diagnostic and is
/// never allowed to mutate or replace an active simulation world.
/// </summary>
public sealed class BudgetScenarioLibrary
{
	public const string PackageExtension = ".sasmission";
	public const int MaximumPackageBytes = 2 * 1024 * 1024;
	public const int MaximumPackages = 256;
	public const int MaximumDependencies = 64;

	private static readonly UTF8Encoding StrictUtf8 = new(false, true);
	private readonly IReadOnlyDictionary<string, BudgetScenarioPackageEntry> _latestById;
	private readonly IReadOnlyDictionary<string, BudgetScenarioPackageEntry> _byIdentity;

	public string DirectoryPath { get; }
	public IReadOnlyList<BudgetScenarioPackageEntry> Entries { get; }
	public IReadOnlyList<BudgetScenarioPackageEntry> LatestEntries { get; }
	public IReadOnlyList<string> LoadWarnings { get; }

	private BudgetScenarioLibrary(string directoryPath, IEnumerable<BudgetScenarioPackageEntry> entries,
		IEnumerable<string> warnings)
	{
		DirectoryPath = directoryPath;
		BudgetScenarioPackageEntry[] ordered = entries
			.OrderBy(entry => entry.Identity.Id, StringComparer.Ordinal)
			.ThenBy(entry => entry.Identity.Version, StringComparer.Ordinal)
			.ToArray();
		Entries = Array.AsReadOnly(ordered);
		LoadWarnings = Array.AsReadOnly(warnings.ToArray());
		BudgetScenarioPackageEntry[] latest = ordered.GroupBy(entry => entry.Identity.Id, StringComparer.Ordinal)
			.Select(group => group.OrderByDescending(entry => entry.Identity.Version, ScenarioVersionComparer.Instance).First())
			.OrderBy(entry => entry.Identity.Id, StringComparer.Ordinal).ToArray();
		LatestEntries = Array.AsReadOnly(latest);
		_latestById = new ReadOnlyDictionary<string, BudgetScenarioPackageEntry>(latest
			.ToDictionary(entry => entry.Identity.Id, StringComparer.Ordinal));
		_byIdentity = new ReadOnlyDictionary<string, BudgetScenarioPackageEntry>(ordered.ToDictionary(
			entry => IdentityKey(entry.Identity), StringComparer.Ordinal));
	}

	public bool TryGetLatest(string? scenarioId, out BudgetScenarioPackageEntry? entry)
	{
		if (!string.IsNullOrWhiteSpace(scenarioId) && _latestById.TryGetValue(scenarioId, out BudgetScenarioPackageEntry? found))
		{
			entry = found;
			return true;
		}
		entry = null;
		return false;
	}

	public bool TryResolve(BudgetScenarioPackageIdentity? expectedIdentity, out BudgetScenarioPackageEntry? entry)
	{
		if (expectedIdentity is not null && _byIdentity.TryGetValue(IdentityKey(expectedIdentity), out BudgetScenarioPackageEntry? found)
			&& string.Equals(found.Identity.Id, expectedIdentity.Id, StringComparison.Ordinal)
			&& string.Equals(found.Identity.Version, expectedIdentity.Version, StringComparison.Ordinal)
			&& string.Equals(found.Identity.ContentSha256, expectedIdentity.ContentSha256, StringComparison.Ordinal))
		{
			entry = found;
			return true;
		}
		entry = null;
		return false;
	}

	public static bool TryOpen(string? directoryPath, SimulationContentCatalog? catalog,
		TerrainMapLibrary? mapLibrary, out BudgetScenarioLibrary? library, out string reason)
	{
		library = null;
		if (string.IsNullOrWhiteSpace(directoryPath) || catalog is null)
		{
			reason = "预算关包目录或内容目录为空。";
			return false;
		}

		try
		{
			string root = Path.GetFullPath(directoryPath);
			if (File.Exists(root))
				throw new InvalidDataException("预算关包路径必须是目录，而不是普通文件。");
			if (!Directory.Exists(root))
			{
				library = new BudgetScenarioLibrary(root, Array.Empty<BudgetScenarioPackageEntry>(), Array.Empty<string>());
				reason = string.Empty;
				return true;
			}
			if (IsReparsePoint(root))
				throw new InvalidDataException("预算关包目录不能是符号链接或重解析点。");

			string[] packageFiles = Directory.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly)
				.Where(path => string.Equals(Path.GetExtension(path), PackageExtension, StringComparison.OrdinalIgnoreCase))
				.OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
				.ToArray();
			if (packageFiles.Length > MaximumPackages)
				throw new InvalidDataException($"预算关包数量超过上限 {MaximumPackages}。");

			var warnings = new List<string>();
			var candidates = new List<BudgetScenarioPackageEntry>();
			foreach (string packagePath in packageFiles)
			{
				try
				{
					if (IsReparsePoint(packagePath))
						throw new InvalidDataException("场景包不能是符号链接或重解析点。");
					byte[] bytes = ReadBoundedPackage(packagePath);
					BudgetScenarioPackageDocument document = DeserializeDocument(bytes);
					if (!TryValidateDocument(document, catalog, mapLibrary, out BudgetScenarioTemplate? validatedTemplate,
						out string validationReason))
						throw new InvalidDataException(validationReason);
					string expectedFileName = BuildFileName(document.Manifest.Id, document.Manifest.Version);
					if (!string.Equals(Path.GetFileName(packagePath), expectedFileName, StringComparison.OrdinalIgnoreCase))
						throw new InvalidDataException($"文件名必须与包身份一致：{expectedFileName}。");
					string contentSha256 = ComputeSha256(bytes);
					validatedTemplate!.Rules.ScenarioPackageVersion = document.Manifest.Version;
					validatedTemplate.Rules.ScenarioPackageContentSha256 = contentSha256;
					candidates.Add(new BudgetScenarioPackageEntry(
						new BudgetScenarioPackageIdentity(document.Manifest.Id, document.Manifest.Version, contentSha256),
						document.Manifest.Name, document.Manifest, validatedTemplate));
				}
				catch (Exception exception)
				{
					warnings.Add($"{Path.GetFileName(packagePath)}：{exception.Message}");
				}
			}

			var duplicateIdentities = candidates.GroupBy(entry =>
				entry.Identity.Id + "\n" + entry.Identity.Version, StringComparer.Ordinal)
				.Where(group => group.Count() > 1).ToArray();
			var duplicateKeys = new HashSet<string>(duplicateIdentities.Select(group => group.Key), StringComparer.Ordinal);
			foreach (IGrouping<string, BudgetScenarioPackageEntry> duplicate in duplicateIdentities)
				warnings.Add($"{duplicate.Key.Replace('\n', ' ')}：同一版本存在多个内容包，已全部隔离。");
			BudgetScenarioPackageEntry[] accepted = candidates.Where(entry =>
				!duplicateKeys.Contains(entry.Identity.Id + "\n" + entry.Identity.Version)).ToArray();
			library = new BudgetScenarioLibrary(root, accepted, warnings);
			reason = string.Empty;
			return true;
		}
		catch (Exception exception)
		{
			reason = "打开预算关包目录失败：" + exception.Message;
			return false;
		}
	}

	/// <summary>
	/// Opens immutable shipped and user-authored package roots as one validated menu catalog. A
	/// conflicting ID/version from different roots is quarantined instead of letting root order
	/// silently override either author's package.
	/// </summary>
	public static bool TryOpenFromDirectories(IReadOnlyList<string?>? directoryPaths,
		SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		out BudgetScenarioLibrary? library, out string reason)
	{
		library = null;
		if (directoryPaths is null || directoryPaths.Count == 0 || directoryPaths.Count > 4 || catalog is null)
		{
			reason = "预算关包来源目录集合无效或内容目录为空。";
			return false;
		}

		var roots = new List<string>(directoryPaths.Count);
		var warnings = new List<string>();
		foreach (string? directoryPath in directoryPaths)
		{
			if (string.IsNullOrWhiteSpace(directoryPath))
			{
				warnings.Add("忽略空的预算关卡包来源目录。");
				continue;
			}
			try
			{
				string fullPath = Path.GetFullPath(directoryPath);
				if (!roots.Contains(fullPath, StringComparer.OrdinalIgnoreCase))
					roots.Add(fullPath);
			}
			catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
			{
				warnings.Add($"预算关卡包来源路径无效：{exception.Message}");
			}
		}
		if (roots.Count == 0)
		{
			reason = "没有有效的预算关卡包来源目录。";
			return false;
		}

		var candidates = new List<BudgetScenarioPackageEntry>();
		foreach (string root in roots)
		{
			if (!TryOpen(root, catalog, mapLibrary, out BudgetScenarioLibrary? source, out string sourceReason)
				|| source is null)
			{
				warnings.Add($"来源 {root} 未能打开：{sourceReason}");
				continue;
			}
			candidates.AddRange(source.Entries);
			warnings.AddRange(source.LoadWarnings.Select(warning => $"来源 {root}：{warning}"));
			if (candidates.Count > MaximumPackages * 4)
			{
				reason = $"合并后的预算关卡包数超过上限 {MaximumPackages * 4}。";
				return false;
			}
		}

		IGrouping<string, BudgetScenarioPackageEntry>[] byIdAndVersion = candidates
			.GroupBy(entry => entry.Identity.Id + "\n" + entry.Identity.Version, StringComparer.Ordinal)
			.ToArray();
		var conflictingKeys = new HashSet<string>(byIdAndVersion
			.Where(group => group.Select(entry => entry.Identity.ContentSha256)
				.Distinct(StringComparer.Ordinal).Skip(1).Any())
			.Select(group => group.Key), StringComparer.Ordinal);
		foreach (IGrouping<string, BudgetScenarioPackageEntry> conflict in byIdAndVersion
			.Where(group => conflictingKeys.Contains(group.Key)))
			warnings.Add($"{conflict.Key.Replace('\n', ' ')}：多个来源含有不同内容，所有冲突版本均已隔离。");

		BudgetScenarioPackageEntry[] accepted = byIdAndVersion
			.Where(group => !conflictingKeys.Contains(group.Key))
			.Select(group => group.First())
			.ToArray();
		library = new BudgetScenarioLibrary(roots[^1], accepted, warnings);
		reason = string.Empty;
		return true;
	}

	/// <summary>Creates a new immutable versioned package. Existing versions are never overwritten.</summary>
	public static bool TrySaveNew(string? directoryPath, BudgetScenarioPackageManifest? manifest,
		BudgetScenarioTemplate? template, SimulationContentCatalog? catalog, TerrainMapLibrary? mapLibrary,
		out BudgetScenarioPackageIdentity? identity, out string reason)
	{
		identity = null;
		if (string.IsNullOrWhiteSpace(directoryPath) || catalog is null || manifest is null || template is null)
		{
			reason = "预算关包保存参数不完整。";
			return false;
		}

		string? root = null;
		string? temporaryPath = null;
		try
		{
			var document = new BudgetScenarioPackageDocument
			{
				SchemaVersion = manifest.SchemaVersion,
				Manifest = manifest,
				Scenario = template
			};
			byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(document, BudgetScenarioPackageJson.Options);
			if (bytes.Length == 0 || bytes.Length > MaximumPackageBytes)
				throw new InvalidDataException($"序列化后的预算关包必须在 1–{MaximumPackageBytes} 字节范围内。");
			BudgetScenarioPackageDocument snapshot = DeserializeDocument(bytes);
			if (!TryValidateDocument(snapshot, catalog, mapLibrary, out _, out reason))
				return false;
			root = Path.GetFullPath(directoryPath);
			Directory.CreateDirectory(root);
			if (IsReparsePoint(root))
				throw new InvalidDataException("预算关包目录不能是符号链接或重解析点。");
			string destinationPath = Path.Combine(root, BuildFileName(manifest.Id, manifest.Version));
			if (File.Exists(destinationPath) || Directory.Exists(destinationPath))
				throw new IOException("同一 ID 与版本的预算关包已存在；请递增版本，不覆盖旧内容。");
			temporaryPath = Path.Combine(root, ".scenario-write-" + Guid.NewGuid().ToString("N") + ".tmp");
			using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				stream.Write(bytes, 0, bytes.Length);
				stream.Flush();
			}
			File.Move(temporaryPath, destinationPath);
			temporaryPath = null;
			identity = new BudgetScenarioPackageIdentity(manifest.Id, manifest.Version, ComputeSha256(bytes));
			reason = string.Empty;
			return true;
		}
		catch (Exception exception)
		{
			reason = "创建新预算关包失败：" + exception.Message;
			return false;
		}
		finally
		{
			if (temporaryPath is not null)
			{
				try
				{
					if (root is not null && Path.GetDirectoryName(temporaryPath) == root && File.Exists(temporaryPath)
						&& !IsReparsePoint(temporaryPath))
						File.Delete(temporaryPath);
				}
				catch
				{
					// The failed temporary write is recoverable and is not a scenario package.
				}
			}
		}
	}

	public static bool IsValidScenarioId(string? value) => BudgetMatchScenarioFactory.IsValidScenarioId(value);

	internal static bool IsValidVersion(string? value)
	{
		if (string.IsNullOrWhiteSpace(value) || value.Length > 32)
			return false;
		string[] parts = value.Split('.');
		return parts.Length == 3 && parts.All(part => part.Length > 0
			&& part.All(character => character is >= '0' and <= '9')
			&& int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out _));
	}

	internal static bool IsSha256(string? value) => value is { Length: 64 }
		&& value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F');

	/// <summary>
	/// Rebuilds derived schema-2 metadata at the Core publication boundary. Dependencies and the
	/// scoped price identity are computed from the scenario's reachable economy, never trusted from
	/// an editor-side list or copied from every currently enabled package.
	/// </summary>
	public static bool TryPrepareNewPackageManifest(BudgetScenarioPackageManifest? manifest,
		BudgetScenarioTemplate? template, SimulationContentCatalog? catalog,
		out BudgetScenarioPackageManifest? preparedManifest, out string reason)
	{
		preparedManifest = null;
		if (manifest is null || template is null || catalog is null || manifest.Dependencies is null)
		{
			reason = "预算关包发布缺少清单、模板或内容目录。";
			return false;
		}

		BudgetScenarioPackageManifest prepared;
		try
		{
			prepared = JsonSerializer.Deserialize<BudgetScenarioPackageManifest>(
				JsonSerializer.SerializeToUtf8Bytes(manifest, BudgetScenarioPackageJson.Options),
				BudgetScenarioPackageJson.Options)
				?? throw new InvalidDataException("预算关包清单无法复制。");
		}
		catch (Exception exception) when (exception is JsonException or InvalidDataException)
		{
			reason = "预算关包清单无法准备发布：" + exception.Message;
			return false;
		}

		if (prepared.SchemaVersion == BudgetScenarioPackageManifest.LegacyAllEnabledSchemaVersion)
		{
			preparedManifest = prepared;
			reason = string.Empty;
			return true;
		}
		if (prepared.SchemaVersion != BudgetScenarioPackageManifest.ScenarioPriceScopeSchemaVersion)
		{
			reason = $"不支持预算关包 schema：{prepared.SchemaVersion}。";
			return false;
		}

		if (!TryCollectScenarioPriceDefinitionIds(template, catalog,
			out HashSet<string> unitDefinitionIds, out HashSet<string> weaponDefinitionIds, out reason)
			|| !catalog.UnitCosts.TryComputeScenarioPriceFingerprint(unitDefinitionIds, weaponDefinitionIds,
				out string priceFingerprint, out reason)
			|| !catalog.TryComputeScenarioDefinitionFingerprint(unitDefinitionIds, weaponDefinitionIds,
				template.Rules.AllowedUnitDefinitionIds,
				out string definitionFingerprint, out reason)
			|| !TryCollectReferencedPackageDependencyClosure(template, catalog, includeAllEnabled: false,
				out HashSet<string> dependencyIds, out reason))
			return false;

		var installedById = catalog.EnabledMods.ToDictionary(package => package.Id,
			StringComparer.OrdinalIgnoreCase);
		if (dependencyIds.Count > MaximumDependencies
			|| dependencyIds.Any(dependencyId => !installedById.ContainsKey(dependencyId)))
		{
			reason = $"场景实际需要的模组依赖超过上限 {MaximumDependencies} 或缺少已加载包。";
			return false;
		}

		prepared.Dependencies = dependencyIds
			.OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
			.ThenBy(id => id, StringComparer.Ordinal)
			.Select(id => installedById[id])
			.Select(package => new BudgetScenarioPackageDependency
			{
				Id = package.Id,
				Version = package.Version,
				ContentSha256 = package.ContentSha256
			})
			.ToList();
		prepared.ScenarioPricePolicyVersion = catalog.UnitCosts.PolicyVersion;
		prepared.ScenarioPriceFingerprint = priceFingerprint;
		prepared.ScenarioDefinitionFingerprint = definitionFingerprint;
		preparedManifest = prepared;
		reason = string.Empty;
		return true;
	}

	internal static bool TryValidateDocument(BudgetScenarioPackageDocument? document,
		SimulationContentCatalog catalog, TerrainMapLibrary? mapLibrary,
		out BudgetScenarioTemplate? validatedTemplate, out string reason)
	{
		validatedTemplate = null;
		if (document is null
			|| document.SchemaVersion is not (BudgetScenarioPackageManifest.LegacyAllEnabledSchemaVersion
				or BudgetScenarioPackageManifest.CurrentSchemaVersion)
			|| document.Manifest is null || document.Scenario is null)
		{
			reason = "预算关包 schema 或根对象无效。";
			return false;
		}
		BudgetScenarioPackageManifest manifest = document.Manifest;
		if (manifest.SchemaVersion != document.SchemaVersion
			|| manifest.SchemaVersion is not (BudgetScenarioPackageManifest.LegacyAllEnabledSchemaVersion
				or BudgetScenarioPackageManifest.CurrentSchemaVersion)
			|| manifest.RequiredScenarioSchemaVersion < 1
			|| manifest.RequiredScenarioSchemaVersion > BudgetScenarioTemplate.CurrentSchemaVersion
			|| document.Scenario.SchemaVersion != manifest.RequiredScenarioSchemaVersion
			|| !BudgetMatchScenarioFactory.IsValidScenarioId(manifest.Id)
			|| !string.Equals(manifest.Id, manifest.Id.ToLowerInvariant(), StringComparison.Ordinal)
			|| string.Equals(manifest.Id, BudgetMatchScenarioFactory.StarterDefenseScenarioId, StringComparison.Ordinal)
			|| string.Equals(manifest.Id, BudgetMatchScenarioFactory.StarterAttackScenarioId, StringComparison.Ordinal)
			|| string.IsNullOrWhiteSpace(manifest.Name) || manifest.Name.Length > 128 || manifest.Name.Any(char.IsControl)
			|| !IsValidVersion(manifest.Version) || manifest.Dependencies is null
			|| manifest.Dependencies.Count > MaximumDependencies
			|| manifest.Dependencies.Any(dependency => dependency is null
				|| !ModPackageLoader.IsValidPackageId(dependency.Id)
				|| !string.Equals(dependency.Id, dependency.Id.ToLowerInvariant(), StringComparison.Ordinal)
				|| !IsValidVersion(dependency.Version) || !IsSha256(dependency.ContentSha256))
			|| manifest.Dependencies.Select(dependency => dependency.Id).Distinct(StringComparer.Ordinal).Count() != manifest.Dependencies.Count
			|| (manifest.SchemaVersion == BudgetScenarioPackageManifest.ScenarioPriceScopeSchemaVersion
				&& (manifest.ScenarioPricePolicyVersion <= 0 || !IsSha256(manifest.ScenarioPriceFingerprint)
					|| !IsSha256(manifest.ScenarioDefinitionFingerprint))))
		{
			reason = "预算关包清单字段、版本、依赖或稳定 ID 无效。";
			return false;
		}

		if (document.Scenario.Rules is null)
		{
			reason = "预算关包缺少模板规则。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.OrderedEventActionsSchemaVersion
			&& document.Scenario.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.Actions.Count != 1) == true)
		{
			reason = "旧版预算关包不能声明有序多动作事件。";
			return false;
		}
		if (document.Scenario.SchemaVersion >= BudgetScenarioTemplate.OrderedEventActionsSchemaVersion
			&& document.Scenario.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& !authoredEvent.HasExplicitActionList) == true)
		{
			reason = "新版预算关包必须包含明确的有序动作列表。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.BudgetIncomeEventActionSchemaVersion
			&& document.Scenario.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.Actions?.Any(action => action is not null
					&& action.Kind == BudgetScenarioEventActionKind.GrantBudgetIncome) == true) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的预算收入事件动作。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.PreparationPurchaseRefundSchemaVersion
			&& document.Scenario.Rules.PreparationPurchaseRefundPercent != 100)
		{
			reason = "旧版预算关包不能声明尚未支持的战前购买退款规则。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.RecommendedDifficultySchemaVersion
			&& document.Scenario.Rules.RecommendedDifficulty != BudgetScenarioDifficulty.Standard)
		{
			reason = "旧版预算关包不能声明尚未支持的作者推荐难度字段。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.PatrolEventEndpointsSchemaVersion
			&& document.Scenario.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.Actions.Any(action => action.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
					&& action.MissionTaskKind == UnitMissionTaskKind.PatrolBetweenWaypoints)) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的双点巡逻事件。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.PatrolAreaTaskSchemaVersion
			&& (document.Scenario.InitialAiTasks?.Any(task => task is not null
				&& task.Kind == UnitMissionTaskKind.PatrolWithinArea) == true
				|| document.Scenario.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
					&& authoredEvent.Actions.Any(action => action.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
						&& action.MissionTaskKind == UnitMissionTaskKind.PatrolWithinArea)) == true))
		{
			reason = "旧版预算关包不能声明尚未支持的区域巡逻任务。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.WaypointRouteTaskSchemaVersion
			&& (document.Scenario.InitialAiTasks?.Any(task => task is not null
				&& (task.Kind == UnitMissionTaskKind.FollowWaypointRoute
					|| task.RouteWaypoints is { Count: > 0 })) == true
				|| document.Scenario.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
					&& authoredEvent.Actions.Any(action => action.Kind == BudgetScenarioEventActionKind.AssignAiMoveToWaypoint
						&& (action.MissionTaskKind == UnitMissionTaskKind.FollowWaypointRoute
							|| action.MissionTaskRouteWaypoints is { Count: > 0 }))) == true))
		{
			reason = "旧版预算关包不能声明尚未支持的顺序航路任务。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.MissionTaskCompletedEventTriggerSchemaVersion
			&& document.Scenario.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.MissionTaskCompleted) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的 AI 任务完成触发事件。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.EventCompletedTriggerSchemaVersion
			&& document.Scenario.Rules.ReinforcementEvents?.Any(authoredEvent => authoredEvent is not null
				&& authoredEvent.TriggerKind == BudgetScenarioReinforcementTriggerKind.EventCompleted) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的前置事件完成触发条件。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.InitialLogisticsInventorySchemaVersion
			&& document.Scenario.InitialAssets?.Any(asset => asset is not null
				&& (asset.InitialLogisticsInventory?.Count > 0 || asset.InitialLogisticsStorageCapacityKg.HasValue)) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的有限初始后勤库存。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.InitialAirStateSchemaVersion
			&& document.Scenario.InitialAssets?.Any(asset => asset?.InitialAirState is not null) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的初始飞行状态。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.InitialHealthFractionSchemaVersion
			&& document.Scenario.InitialAssets?.Any(asset => asset?.InitialHealthFraction is not null) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的初始完整度。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.InitialSensorStateSchemaVersion
			&& document.Scenario.InitialAssets?.Any(asset => asset?.InitialSensorState is not null) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的初始雷达/ESM开关状态。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.InitialAutoControlSchemaVersion
			&& document.Scenario.InitialAssets?.Any(asset => asset?.InitialAutoControlEnabled.HasValue == true) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的初始自动/手动控制状态。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.InitialHeadingSchemaVersion
			&& document.Scenario.InitialAssets?.Any(asset => asset?.InitialHeadingDegrees.HasValue == true) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的通用初始航向字段。";
			return false;
		}
		if (document.Scenario.SchemaVersion >= BudgetScenarioTemplate.InitialHeadingSchemaVersion
			&& document.Scenario.InitialAssets?.Any(asset => asset?.InitialAirState?.HeadingDegrees.HasValue == true) == true)
		{
			reason = "新版预算关包必须使用单位统一初态字段声明初始航向。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.InitialAssetRelationshipsSchemaVersion
			&& document.Scenario.InitialAssets?.Any(asset => asset is not null
				&& (!string.IsNullOrWhiteSpace(asset.CommandRootAssetRequestId)
					|| !string.IsNullOrWhiteSpace(asset.PowerSourceAssetRequestId))) == true)
		{
			reason = "旧版预算关包不能声明尚未支持的稳定指挥根/直接供电关系。";
			return false;
		}
		if (document.Scenario.SchemaVersion < BudgetScenarioTemplate.StrategicTargetRewardSchemaVersion
			&& (document.Scenario.InitialAssets?.Any(asset => asset?.FrozenGrantValueUsd.HasValue == true) == true
				|| document.Scenario.Rules.MissionObjectiveSets?.SelectMany(set => set?.Conditions ?? new())
					.Any(objective => objective is not null && (objective.StrategicValueUsd != 0
						|| objective.TargetRewardUsd != 0 || objective.StackWithUnitKillReward
						|| objective.RequiredForVictory)) == true
				|| document.Scenario.Rules.TechnologyTree is BudgetTechnologyTreeRules technologyRules
					&& (technologyRules.SchemaVersion > 1 || technologyRules.UnitKillRewardPercent != 30)))
		{
			reason = "旧版预算关包不能声明尚未支持的实例冻结价值或战略目标奖励规则。";
			return false;
		}
		BudgetScenarioTemplate template = CloneTemplate(document.Scenario);
		// Schemas 1/2 predate registered action fields; schema 3 predates target-objective events;
		// schema 4 predates two-point initial AI patrols; schema 5 predates patrol event endpoints;
		// schema 6 predates area-patrol AI tasks; schema 7 predates ordered waypoint routes;
		// schema 9 adds task-completion triggers, schema 10 adds event-completion triggers,
		// schema 11 stores condition actions as ordered lists, schema 12 adds optional
		// initial-air-state overrides to aircraft/helicopter assets, schema 13 adds optional
		// initial health-fraction overrides to individual unit assets, schema 14 adds
		// capability-validated radar-emission/ESM initial switch positions, schema 15 adds
		// an optional per-unit Core AutoControl override (manual control is player-faction only),
		// schema 16 moves heading to one per-unit field shared by all unit kinds, and schema 17 adds
		// explicit stable-request references for command roots and direct power sources,
			// schema 18 adds bounded, ledger-backed scenario income actions, schema 20 adds an
			// author-recommended challenge rating without changing simulation behavior, schema 21 adds
			// finite initial logistics storage/inventory, and schema 22 adds frozen grant values plus
			// explicit strategic-value, reward, victory-weight, and required-target metadata.
		// Missing fields retain their legacy defaults and old package bytes remain unchanged.
		if (template.SchemaVersion < BudgetScenarioTemplate.InitialHeadingSchemaVersion)
		{
			foreach (BudgetScenarioInitialAsset asset in template.InitialAssets)
			{
				if (asset.InitialAirState is not BudgetScenarioInitialAirState legacyAirState
					|| legacyAirState.HeadingDegrees is not double legacyHeadingDegrees)
					continue;

				asset.InitialHeadingDegrees = legacyHeadingDegrees;
				legacyAirState.HeadingDegrees = null;
				if (!legacyAirState.AltitudeKm.HasValue
					&& !legacyAirState.TrueAirspeedKph.HasValue
					&& !legacyAirState.FuelMassKg.HasValue)
					asset.InitialAirState = null;
			}
		}
		if (template.SchemaVersion < BudgetScenarioTemplate.RecommendedDifficultySchemaVersion)
			template.Rules.RecommendedDifficulty = BudgetScenarioDifficulty.Standard;
		template.SchemaVersion = BudgetScenarioTemplate.CurrentSchemaVersion;
		if (!string.Equals(template.Rules.ScenarioId, manifest.Id, StringComparison.Ordinal)
			|| !string.IsNullOrEmpty(template.Rules.ScenarioPackageVersion)
			|| !string.IsNullOrEmpty(template.Rules.ScenarioPackageContentSha256))
		{
			reason = "预算关包 ID 必须与模板场景 ID 一致，且源包身份字段由加载器计算。";
			return false;
		}

		var declaredDependencies = new Dictionary<string, BudgetScenarioPackageDependency>(StringComparer.Ordinal);
		foreach (BudgetScenarioPackageDependency dependency in manifest.Dependencies)
		{
			ModPackageIdentity? installed = catalog.EnabledMods.FirstOrDefault(package =>
				string.Equals(package.Id, dependency.Id, StringComparison.Ordinal));
			if (installed is null || !string.Equals(installed.Version, dependency.Version, StringComparison.Ordinal)
				|| !string.Equals(installed.ContentSha256, dependency.ContentSha256, StringComparison.OrdinalIgnoreCase))
			{
				reason = $"预算关包缺少精确匹配的内容依赖：{dependency.Id} {dependency.Version}。";
				return false;
			}
			declaredDependencies.Add(dependency.Id, dependency);
		}

		bool usesScenarioPriceScope = manifest.SchemaVersion
			== BudgetScenarioPackageManifest.ScenarioPriceScopeSchemaVersion;
		if (!TryCollectReferencedPackageDependencyClosure(template, catalog,
			includeAllEnabled: !usesScenarioPriceScope,
			out HashSet<string> referencedPackageIds, out reason))
			return false;
		string? missingPackageId = referencedPackageIds
			.Where(packageId => !declaredDependencies.ContainsKey(packageId))
			.OrderBy(packageId => packageId, StringComparer.Ordinal)
			.FirstOrDefault();
		if (missingPackageId is not null)
		{
			reason = $"预算关包缺少必要的模组依赖闭包项：{missingPackageId}。";
			return false;
		}
		if (usesScenarioPriceScope)
		{
			string? unnecessaryPackageId = declaredDependencies.Keys
				.Where(packageId => !referencedPackageIds.Contains(packageId))
				.OrderBy(packageId => packageId, StringComparer.Ordinal)
				.FirstOrDefault();
			if (unnecessaryPackageId is not null)
			{
				reason = $"schema 2 关包不能声明场景未使用的模组依赖：{unnecessaryPackageId}。";
				return false;
			}

			if (!TryCollectScenarioPriceDefinitionIds(template, catalog,
				out HashSet<string> scenarioUnitIds, out HashSet<string> scenarioWeaponIds, out reason))
				return false;
			if (manifest.ScenarioPricePolicyVersion != catalog.UnitCosts.PolicyVersion
				|| !catalog.UnitCosts.TryComputeScenarioPriceFingerprint(scenarioUnitIds, scenarioWeaponIds,
					out string actualScenarioPriceFingerprint, out reason)
				|| !string.Equals(manifest.ScenarioPriceFingerprint, actualScenarioPriceFingerprint,
					StringComparison.OrdinalIgnoreCase))
			{
				if (string.IsNullOrWhiteSpace(reason))
					reason = "预算关包的场景价格身份与当前可交易定义不兼容。";
				return false;
			}
			if (!catalog.TryComputeScenarioDefinitionFingerprint(scenarioUnitIds, scenarioWeaponIds,
				template.Rules.AllowedUnitDefinitionIds,
				out string actualScenarioDefinitionFingerprint, out reason)
				|| !string.Equals(manifest.ScenarioDefinitionFingerprint, actualScenarioDefinitionFingerprint,
					StringComparison.OrdinalIgnoreCase))
			{
				if (string.IsNullOrWhiteSpace(reason))
					reason = "预算关包引用的场景单位/武器定义或可购买编组与当前目录不兼容。";
				return false;
			}
			// Runtime transactions and saves remain bound to the existing complete catalog identity.
			// Only package portability uses the verified, scenario-reachable definition and price identities.
			template.Rules.PricePolicyVersion = catalog.UnitCosts.PolicyVersion;
			template.Rules.PriceCatalogFingerprint = catalog.UnitCosts.Fingerprint;
		}

		if (!BudgetMatchScenarioFactory.TryCreateFromTemplate(template, catalog, mapLibrary,
			out _, out reason))
			return false;
		validatedTemplate = template;
		reason = string.Empty;
		return true;
	}

	private static bool TryCollectScenarioPriceDefinitionIds(BudgetScenarioTemplate template,
		SimulationContentCatalog catalog, out HashSet<string> unitDefinitionIds,
		out HashSet<string> weaponDefinitionIds, out string reason)
	{
		var collectedUnitDefinitionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var collectedWeaponDefinitionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		unitDefinitionIds = collectedUnitDefinitionIds;
		weaponDefinitionIds = collectedWeaponDefinitionIds;
		if (template.Rules is null)
		{
			reason = "预算关包缺少场景规则，无法计算场景价格身份。";
			return false;
		}
		void AddUnit(string? id)
		{
			if (!string.IsNullOrWhiteSpace(id))
				collectedUnitDefinitionIds.Add(id);
		}
		void AddWeapon(string? id)
		{
			if (!string.IsNullOrWhiteSpace(id))
				collectedWeaponDefinitionIds.Add(id);
		}

		foreach (string id in template.Rules.AllowedUnitDefinitionIds ?? new List<string>())
			AddUnit(id);
		foreach (BudgetScenarioInitialAsset asset in template.InitialAssets ?? new List<BudgetScenarioInitialAsset>())
		{
			if (asset is null)
				continue;
			AddUnit(asset.DefinitionId);
			foreach (LoadoutEntry loadout in asset.InitialLoadout ?? new List<LoadoutEntry>())
				AddWeapon(loadout?.WeaponId);
			if (!string.IsNullOrWhiteSpace(asset.BatteryTemplateId))
			{
				AirDefenseBatteryTemplate? battery = catalog.AirDefenseBatteryTemplates.FirstOrDefault(candidate =>
					string.Equals(candidate.Id, asset.BatteryTemplateId, StringComparison.OrdinalIgnoreCase));
				if (battery is null)
				{
					reason = $"预算关包引用了不存在的防空编组模板：{asset.BatteryTemplateId}。";
					return false;
				}
				foreach (AirDefenseBatteryComponent component in battery.Components ?? Array.Empty<AirDefenseBatteryComponent>())
					AddUnit(component?.UnitDefinitionId);
			}
		}
		BudgetTechnologyTreeRules? technology = template.Rules.TechnologyTree;
		if (technology is not null)
		{
			foreach (BudgetTechnologyNode node in technology.Nodes ?? new List<BudgetTechnologyNode>())
			{
				foreach (string id in node?.UnlockUnitDefinitionIds ?? new List<string>())
					AddUnit(id);
				foreach (string id in node?.UnlockWeaponDefinitionIds ?? new List<string>())
					AddWeapon(id);
			}
			foreach (BudgetFactionTechnologySetup faction in technology.Factions ?? new List<BudgetFactionTechnologySetup>())
			{
				foreach (string id in faction?.InitiallyUnlockedUnitDefinitionIds ?? new List<string>())
					AddUnit(id);
				foreach (string id in faction?.InitiallyUnlockedWeaponDefinitionIds ?? new List<string>())
					AddWeapon(id);
			}
		}
		foreach (BudgetScenarioReinforcementEvent authoredEvent in template.Rules.ReinforcementEvents
			?? new List<BudgetScenarioReinforcementEvent>())
			foreach (BudgetScenarioEventAction action in authoredEvent?.Actions ?? new List<BudgetScenarioEventAction>())
				AddUnit(action?.AircraftDefinitionId);

		// Allowed platforms can be bought with any compatible weapon loadout, including weapons
		// unlocked during the match. Their whole reachable loadout price surface is therefore part
		// of the package identity, not only the starter/default loadout.
		foreach (string unitId in collectedUnitDefinitionIds.ToArray())
		{
			if (!catalog.TryGetUnit(unitId, out UnitDefinition definition))
			{
				reason = $"预算关包引用的单位不存在于当前目录：{unitId}。";
				return false;
			}
			foreach (string weaponId in definition.CompatibleWeaponIds ?? Array.Empty<string>())
				AddWeapon(weaponId);
			foreach (LoadoutEntry loadout in definition.DefaultLoadout ?? Array.Empty<LoadoutEntry>())
				AddWeapon(loadout?.WeaponId);
		}
		foreach (string weaponId in collectedWeaponDefinitionIds)
		{
			if (!catalog.TryGetWeapon(weaponId, out _))
			{
				reason = $"预算关包引用的武器不存在于当前目录：{weaponId}。";
				return false;
			}
		}

		reason = string.Empty;
		return true;
	}

	private static bool TryCollectReferencedPackageDependencyClosure(BudgetScenarioTemplate template,
		SimulationContentCatalog catalog, bool includeAllEnabled, out HashSet<string> referencedPackageIds,
		out string reason)
	{
		var installedById = catalog.EnabledMods.ToDictionary(package => package.Id, StringComparer.OrdinalIgnoreCase);
		var resolvedPackageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		referencedPackageIds = resolvedPackageIds;

		void AddContentReference(string? contentId)
		{
			if (string.IsNullOrWhiteSpace(contentId))
				return;
			int separator = contentId.IndexOf(':');
			if (separator > 0 && installedById.TryGetValue(contentId.Substring(0, separator), out ModPackageIdentity? package))
				resolvedPackageIds.Add(package.Id);
		}
		if (includeAllEnabled)
		{
			// Schema 1 used the whole enabled catalog to derive PriceCatalogFingerprint. Keep its
			// original all-enabled closure without imposing any new reference rules on legacy packages.
			foreach (ModPackageIdentity package in catalog.EnabledMods)
				resolvedPackageIds.Add(package.Id);
		}
		else
		{
			if (!TryCollectScenarioPriceDefinitionIds(template, catalog,
				out HashSet<string> unitDefinitionIds, out HashSet<string> weaponDefinitionIds, out reason))
				return false;
			foreach (string unitId in unitDefinitionIds)
			{
				AddContentReference(unitId);
				if (catalog.TryGetUnitPriceOverrideOwner(unitId, out string priceOwnerId))
					resolvedPackageIds.Add(priceOwnerId);
			}
			foreach (string weaponId in weaponDefinitionIds)
			{
				AddContentReference(weaponId);
				if (catalog.TryGetWeaponPriceOverrideOwner(weaponId, out string priceOwnerId))
					resolvedPackageIds.Add(priceOwnerId);
			}
			foreach (BudgetScenarioInitialAsset asset in template.InitialAssets ?? new List<BudgetScenarioInitialAsset>())
				foreach (LogisticsInventoryStack stack in asset?.InitialLogisticsInventory ?? new List<LogisticsInventoryStack>())
					AddContentReference(stack?.MaterialId);
		}

		var packagesToVisit = new Queue<string>(resolvedPackageIds);
		while (packagesToVisit.Count > 0)
		{
			string packageId = packagesToVisit.Dequeue();
			if (!catalog.TryGetEnabledModDependencies(packageId, out IReadOnlyList<ModDependency> dependencies))
			{
				reason = $"当前目录缺少模组 {packageId} 的依赖清单，无法验证关卡包依赖闭包。";
				return false;
			}
			foreach (ModDependency dependency in dependencies)
			{
				if (dependency is null || !installedById.TryGetValue(dependency.Id, out ModPackageIdentity? installed))
				{
					reason = $"当前模组目录缺少 {packageId} 声明的依赖 {dependency?.Id ?? "<null>"}，无法验证关卡包。";
					return false;
				}
				if (!string.Equals(installed.Version, dependency.Version, StringComparison.Ordinal))
				{
					reason = $"当前模组目录中 {packageId} 要求 {dependency.Id} {dependency.Version}，实际为 {installed.Version}。";
					return false;
				}
				if (resolvedPackageIds.Add(installed.Id))
					packagesToVisit.Enqueue(installed.Id);
			}
		}

		reason = string.Empty;
		return true;
	}

	private static BudgetScenarioTemplate CloneTemplate(BudgetScenarioTemplate template)
	{
		byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(template, BudgetScenarioPackageJson.Options);
		return JsonSerializer.Deserialize<BudgetScenarioTemplate>(bytes, BudgetScenarioPackageJson.Options)
			?? throw new InvalidDataException("预算关模板无法复制。");
	}

	private static BudgetScenarioPackageDocument DeserializeDocument(byte[] bytes)
	{
		BudgetScenarioPackageDocument? document = JsonSerializer.Deserialize<BudgetScenarioPackageDocument>(
			StrictUtf8.GetString(bytes), BudgetScenarioPackageJson.Options);
		return document ?? throw new InvalidDataException("预算关包 JSON 根节点为空。");
	}

	private static byte[] ReadBoundedPackage(string path)
	{
		var info = new FileInfo(path);
		long expectedLength = info.Length;
		if (expectedLength <= 0 || expectedLength > MaximumPackageBytes)
			throw new InvalidDataException($"预算关包必须在 1–{MaximumPackageBytes} 字节范围内。");
		byte[] bytes = File.ReadAllBytes(path);
		if (bytes.LongLength != expectedLength || bytes.Length > MaximumPackageBytes)
			throw new InvalidDataException("预算关包在读取期间发生变化或超过大小限制。");
		_ = StrictUtf8.GetString(bytes);
		return bytes;
	}

	private static string BuildFileName(string id, string version) => id + "-" + version + PackageExtension;
	private static string IdentityKey(BudgetScenarioPackageIdentity identity) =>
		identity.Id + "\n" + identity.Version + "\n" + identity.ContentSha256;

	private static string ComputeSha256(byte[] bytes)
	{
		using SHA256 sha256 = SHA256.Create();
		return string.Concat(sha256.ComputeHash(bytes).Select(value => value.ToString("X2", CultureInfo.InvariantCulture)));
	}

	private static bool IsReparsePoint(string path)
	{
		try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
		catch (FileNotFoundException) { return false; }
	}

	private sealed class ScenarioVersionComparer : IComparer<string>
	{
		public static ScenarioVersionComparer Instance { get; } = new();

		public int Compare(string? left, string? right)
		{
			if (ReferenceEquals(left, right)) return 0;
			if (left is null) return -1;
			if (right is null) return 1;
			int[] leftParts = left.Split('.').Select(part => int.Parse(part, CultureInfo.InvariantCulture)).ToArray();
			int[] rightParts = right.Split('.').Select(part => int.Parse(part, CultureInfo.InvariantCulture)).ToArray();
			for (int index = 0; index < 3; index++)
			{
				int comparison = leftParts[index].CompareTo(rightParts[index]);
				if (comparison != 0) return comparison;
			}
			return 0;
		}
	}
}

internal static class BudgetScenarioPackageJson
{
	public static readonly JsonSerializerOptions Options = new()
	{
		PropertyNameCaseInsensitive = true,
		MaxDepth = 48,
		WriteIndented = true,
		Converters =
		{
			new JsonStringEnumConverter(allowIntegerValues: false),
			new BudgetScenarioReinforcementEventJsonConverter()
		}
	};
}

/// <summary>
/// Reads legacy projected fields and the schema-11 canonical action list without making JSON
/// property order observable. When both forms are present, Actions is authoritative.
/// </summary>
internal sealed class BudgetScenarioReinforcementEventJsonConverter
	: JsonConverter<BudgetScenarioReinforcementEvent>
{
	public override BudgetScenarioReinforcementEvent Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		BudgetScenarioReinforcementEventJsonData data =
			JsonSerializer.Deserialize<BudgetScenarioReinforcementEventJsonData>(ref reader, options)
			?? throw new JsonException("预算场景事件 JSON 不能为空。");
		var authoredEvent = new BudgetScenarioReinforcementEvent
		{
			Id = data.Id ?? string.Empty,
			TriggerKind = data.TriggerKind,
			TriggerAtSimulationSeconds = data.TriggerAtSimulationSeconds,
			TriggerAssetRequestId = data.TriggerAssetRequestId ?? string.Empty,
			TriggerMissionTaskId = data.TriggerMissionTaskId ?? string.Empty,
			TriggerEventId = data.TriggerEventId ?? string.Empty,
			Faction = data.Faction,
			MaximumOccurrences = data.MaximumOccurrences,
			RepeatIntervalSeconds = data.RepeatIntervalSeconds,
			CancelIfAssetDestroyedRequestId = data.CancelIfAssetDestroyedRequestId ?? string.Empty,
			ContinueAfterFailure = data.ContinueAfterFailure
		};
		if (data.HasActions)
		{
			authoredEvent.Actions = data.Actions ?? new List<BudgetScenarioEventAction>();
		}
		else
		{
			authoredEvent.ActionKind = data.ActionKind;
			authoredEvent.EntryAirportAssetRequestId = data.EntryAirportAssetRequestId ?? string.Empty;
			authoredEvent.AircraftDefinitionId = data.AircraftDefinitionId ?? string.Empty;
			authoredEvent.TargetAssetRequestId = data.TargetAssetRequestId ?? string.Empty;
			authoredEvent.TargetObjectiveId = data.TargetObjectiveId ?? string.Empty;
			authoredEvent.MissionTaskId = data.MissionTaskId ?? string.Empty;
			authoredEvent.MissionTaskKind = data.MissionTaskKind;
			authoredEvent.MissionTaskWaypointXKm = data.MissionTaskWaypointXKm;
			authoredEvent.MissionTaskWaypointYKm = data.MissionTaskWaypointYKm;
			authoredEvent.MissionTaskSecondaryWaypointXKm = data.MissionTaskSecondaryWaypointXKm;
			authoredEvent.MissionTaskSecondaryWaypointYKm = data.MissionTaskSecondaryWaypointYKm;
			authoredEvent.MissionTaskPatrolRadiusKm = data.MissionTaskPatrolRadiusKm;
			authoredEvent.MissionTaskRouteWaypoints = data.MissionTaskRouteWaypoints;
		}
		return authoredEvent;
	}

	public override void Write(
		Utf8JsonWriter writer,
		BudgetScenarioReinforcementEvent value,
		JsonSerializerOptions options)
	{
		var data = new BudgetScenarioReinforcementEventJsonData
		{
			Id = value.Id,
			ActionKind = value.ActionKind,
			TriggerKind = value.TriggerKind,
			TriggerAtSimulationSeconds = value.TriggerAtSimulationSeconds,
			TriggerAssetRequestId = value.TriggerAssetRequestId,
			TriggerMissionTaskId = value.TriggerMissionTaskId,
			TriggerEventId = value.TriggerEventId,
			Faction = value.Faction,
			EntryAirportAssetRequestId = value.EntryAirportAssetRequestId,
			AircraftDefinitionId = value.AircraftDefinitionId,
			TargetAssetRequestId = value.TargetAssetRequestId,
			TargetObjectiveId = value.TargetObjectiveId,
			MissionTaskId = value.MissionTaskId,
			MissionTaskKind = value.MissionTaskKind,
			MissionTaskWaypointXKm = value.MissionTaskWaypointXKm,
			MissionTaskWaypointYKm = value.MissionTaskWaypointYKm,
			MissionTaskSecondaryWaypointXKm = value.MissionTaskSecondaryWaypointXKm,
			MissionTaskSecondaryWaypointYKm = value.MissionTaskSecondaryWaypointYKm,
			MissionTaskPatrolRadiusKm = value.MissionTaskPatrolRadiusKm,
			MissionTaskRouteWaypoints = value.MissionTaskRouteWaypoints,
			MaximumOccurrences = value.MaximumOccurrences,
			RepeatIntervalSeconds = value.RepeatIntervalSeconds,
			CancelIfAssetDestroyedRequestId = value.CancelIfAssetDestroyedRequestId,
			ContinueAfterFailure = value.ContinueAfterFailure,
			Actions = value.Actions
		};
		JsonSerializer.Serialize(writer, data, options);
	}

	private sealed class BudgetScenarioReinforcementEventJsonData
	{
		private List<BudgetScenarioEventAction>? _actions;

		public BudgetScenarioReinforcementEventJsonData() { }

		public string? Id { get; set; }
		public BudgetScenarioEventActionKind ActionKind { get; set; }
		public BudgetScenarioReinforcementTriggerKind TriggerKind { get; set; }
		public double TriggerAtSimulationSeconds { get; set; }
		public string? TriggerAssetRequestId { get; set; }
		public string? TriggerMissionTaskId { get; set; }
		public string? TriggerEventId { get; set; }
		public Faction Faction { get; set; }
		public string? EntryAirportAssetRequestId { get; set; }
		public string? AircraftDefinitionId { get; set; }
		public string? TargetAssetRequestId { get; set; }
		public string? TargetObjectiveId { get; set; }
		public string? MissionTaskId { get; set; }
		public UnitMissionTaskKind MissionTaskKind { get; set; }
		public double MissionTaskWaypointXKm { get; set; }
		public double MissionTaskWaypointYKm { get; set; }
		public double? MissionTaskSecondaryWaypointXKm { get; set; }
		public double? MissionTaskSecondaryWaypointYKm { get; set; }
		public double MissionTaskPatrolRadiusKm { get; set; }
		public List<UnitMissionWaypoint>? MissionTaskRouteWaypoints { get; set; }
		public int MaximumOccurrences { get; set; } = 1;
		public double RepeatIntervalSeconds { get; set; }
		public string? CancelIfAssetDestroyedRequestId { get; set; }
		public bool ContinueAfterFailure { get; set; }
		public List<BudgetScenarioEventAction>? Actions
		{
			get => _actions;
			set
			{
				_actions = value;
				HasActions = true;
			}
		}
		[JsonIgnore]
		public bool HasActions { get; private set; }
	}
}
