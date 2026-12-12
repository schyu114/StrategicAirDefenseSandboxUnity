using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed record PriceDefinitionChoice(string Id, string Name, long Price, CostEvidenceKind Evidence);

internal sealed record UnitDefinitionDraft(string TemplateId, string LocalId, UnitDefinition EditedDefinition,
	string AirDefenseSystemLocalId = "", string AuthorNotes = "", string PublicSourceUrl = "",
	IReadOnlyList<LoadoutPreset>? AuthoredLoadoutPresets = null);

internal sealed class PriceProfileEditorSession
{
	private static readonly JsonSerializerOptions PricingJsonOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		WriteIndented = true,
		Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
	};
	private static readonly JsonSerializerOptions DefinitionJsonOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		WriteIndented = true,
		Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
	};

	private readonly string _backupRoot;
	private SimulationContentCatalog _catalog;
	private LoadedModPackage _package;
	private ModPackageIdentity[] _loadedPackageIdentities;

	private PriceProfileEditorSession(string packageRoot, string packageId, string backupRoot,
		SimulationContentCatalog catalog, LoadedModPackage package, IEnumerable<ModPackageIdentity> loadedPackageIdentities)
	{
		PackageRoot = packageRoot;
		PackageId = packageId;
		_backupRoot = backupRoot;
		_catalog = catalog;
		_package = package;
		_loadedPackageIdentities = loadedPackageIdentities.ToArray();
	}

	public string PackageRoot { get; }
	public string PackageId { get; }
	public string PackageName => _package.Manifest.Name;
	public string PackageContentSha256 => _package.Identity.ContentSha256;
	public SimulationContentCatalog Catalog => _catalog;

	public static IReadOnlyList<ModInventoryEntry> ScanPackages(string packageRoot)
		=> ModPackageLoader.ScanInstalled(packageRoot);

	public static bool TryOpen(string packageRoot, string packageId, out PriceProfileEditorSession? session,
		out string reason, string? backupRoot = null)
	{
		session = null;
		if (string.IsNullOrWhiteSpace(packageRoot) || string.IsNullOrWhiteSpace(packageId))
		{
			reason = "请选择模组根目录和一个价格档案所属模组。";
			return false;
		}

		string root;
		try { root = Path.GetFullPath(packageRoot); }
		catch (Exception exception)
		{
			reason = "模组根目录路径无效：" + exception.Message;
			return false;
		}

		ModCatalogLoadResult load = ModPackageLoader.Load(root, [packageId]);
		if (!load.Succeeded || load.Catalog is null)
		{
			reason = string.Join(Environment.NewLine, load.Diagnostics.Select(diagnostic => diagnostic.Message));
			return false;
		}
		LoadedModPackage? package = load.Packages.FirstOrDefault(candidate =>
			string.Equals(candidate.Manifest.Id, packageId, StringComparison.OrdinalIgnoreCase));
		if (package is null)
		{
			reason = "所选模组未进入通过校验的依赖集合。";
			return false;
		}

		string resolvedBackupRoot = backupRoot is null
			? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				"StrategicAirDefenseSandbox", "PriceProfileBackups")
			: Path.GetFullPath(backupRoot);
		session = new PriceProfileEditorSession(root, package.Manifest.Id, resolvedBackupRoot, load.Catalog, package,
			load.Packages.Select(candidate => candidate.Identity));
		reason = string.Empty;
		return true;
	}

	public static bool TryCreateDataPackage(string packageRoot, string packageId, string packageName,
		out PriceProfileEditorSession? session, out string reason, string? backupRoot = null)
	{
		session = null;
		if (string.IsNullOrWhiteSpace(packageRoot) || string.IsNullOrWhiteSpace(packageId)
			|| string.IsNullOrWhiteSpace(packageName) || packageName.Length > 128)
		{
			reason = "根目录、模组 ID 和名称不能为空；名称最多 128 个字符。";
			return false;
		}

		string root;
		try { root = Path.GetFullPath(packageRoot); }
		catch (Exception exception)
		{
			reason = "模组根目录路径无效：" + exception.Message;
			return false;
		}

		if (Path.IsPathRooted(packageId) || packageId is "." or ".."
			|| packageId.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar, ':']) >= 0)
		{
			reason = "模组 ID 必须是单一目录名称，不能包含路径分隔符或驱动器前缀。";
			return false;
		}
		string packageDirectory = Path.GetFullPath(Path.Combine(root, packageId));
		string rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
			+ Path.DirectorySeparatorChar;
		if (!packageDirectory.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
		{
			reason = "新模组目录必须是所选模组根目录的直接子目录。";
			return false;
		}
		if (Directory.Exists(packageDirectory) || File.Exists(packageDirectory))
		{
			reason = "同名模组目录或文件已存在；为保护现有数据，未覆盖。";
			return false;
		}

		bool createdDirectory = false;
		try
		{
			Directory.CreateDirectory(root);
			RejectReparsePoint(root, "模组根目录");
			Directory.CreateDirectory(packageDirectory);
			createdDirectory = true;
			RejectReparsePoint(packageDirectory, "新模组目录");
			ModManifest manifest = new()
			{
				SchemaVersion = ModPackageLoader.SupportedManifestSchema,
				Id = packageId,
				Name = packageName.Trim(),
				Version = "1.0.0",
				RequiredCatalogSchema = ModPackageLoader.SupportedCatalogSchema,
				Dependencies = new List<ModDependency>()
			};
			File.WriteAllText(Path.Combine(packageDirectory, "manifest.json"),
				JsonSerializer.Serialize(manifest, PricingJsonOptions), new UTF8Encoding(false));
			File.WriteAllText(Path.Combine(packageDirectory, "prices.json"),
				JsonSerializer.Serialize(new EconomyPricingFile
				{
					SchemaVersion = EconomyPricingFile.SupportedSchemaVersion,
					Units = Array.Empty<UnitCostProfile>(),
					Weapons = Array.Empty<WeaponCostProfile>()
				}, PricingJsonOptions), new UTF8Encoding(false));
			if (!TryOpen(root, packageId, out session, out reason, backupRoot))
				throw new InvalidDataException("新价格模组未通过 Core 加载器校验：" + reason);
			return true;
		}
		catch (Exception exception)
		{
			if (createdDirectory && Directory.Exists(packageDirectory)
				&& !File.GetAttributes(packageDirectory).HasFlag(FileAttributes.ReparsePoint)
				&& string.Equals(Path.GetDirectoryName(Path.GetFullPath(packageDirectory)), root, StringComparison.OrdinalIgnoreCase))
				Directory.Delete(packageDirectory, recursive: true);
			session = null;
			reason = exception.Message;
			return false;
		}
	}

	public IReadOnlyList<PriceDefinitionChoice> GetUnits() => _catalog.Units
		.Select(unit => _catalog.UnitCosts.TryGetUnit(unit.Id, out UnitCostProfile profile)
			? new PriceDefinitionChoice(unit.Id, unit.Name, profile.PlatformPriceUsd, profile.Evidence)
			: throw new InvalidOperationException($"单位 {unit.Id} 缺少 Core 成本档案。"))
		.OrderBy(choice => choice.Name, StringComparer.Ordinal)
		.ThenBy(choice => choice.Id, StringComparer.OrdinalIgnoreCase)
		.ToArray();

	public IReadOnlyList<PriceDefinitionChoice> GetWeapons() => _catalog.Weapons
		.Select(weapon => _catalog.UnitCosts.TryGetWeapon(weapon.Id, out WeaponCostProfile profile)
			? new PriceDefinitionChoice(weapon.Id, weapon.Name, profile.UnitPriceUsd, profile.Evidence)
			: throw new InvalidOperationException($"武器 {weapon.Id} 缺少 Core 成本档案。"))
		.OrderBy(choice => choice.Name, StringComparer.Ordinal)
		.ThenBy(choice => choice.Id, StringComparer.OrdinalIgnoreCase)
		.ToArray();

	public IReadOnlyList<UnitDefinition> GetUnitTemplates() => _catalog.Units
		.Where(unit => unit.Kind != UnitKind.MrbmLauncher)
		.OrderBy(unit => unit.Name, StringComparer.Ordinal)
		.ThenBy(unit => unit.Id, StringComparer.OrdinalIgnoreCase)
		.ToArray();

	public IReadOnlyList<WeaponDefinition> GetAuthorableWeapons() => _catalog.Weapons
		.Where(weapon => IsWeaponReferenceAvailableToPackage(weapon.Id))
		.OrderBy(weapon => weapon.Role)
		.ThenBy(weapon => weapon.Name, StringComparer.Ordinal)
		.ThenBy(weapon => weapon.Id, StringComparer.OrdinalIgnoreCase)
		.ToArray();

	public long EstimateUnitTypePlatformPrice(UnitDefinitionDraft draft)
	{
		UnitDefinition unit = BuildDraftDefinition(draft, templateIdForEstimate: true);
		return UnitCostCatalog.CreateEstimatedUnitProfile(unit).PlatformPriceUsd;
	}

	public bool TryBuildUnitTypeQuote(UnitDefinitionDraft draft, out IReadOnlyList<BudgetCostLine> lines,
		out long totalUsd, out string reason)
	{
		lines = Array.Empty<BudgetCostLine>();
		totalUsd = 0;
		try
		{
			UnitDefinition unit = BuildDraftDefinition(draft, templateIdForEstimate: true);
			long platformPrice = UnitCostCatalog.CreateEstimatedUnitProfile(unit).PlatformPriceUsd;
			return _catalog.UnitCosts.TryBuildUnitLinesWithPlatformPrice(unit, unit.DefaultLoadout,
				platformPrice, out lines, out totalUsd, out reason);
		}
		catch (Exception exception)
		{
			reason = exception.Message;
			return false;
		}
	}

	public bool TryCreateUnitType(UnitDefinitionDraft draft, out string definitionId, out long estimatedPlatformPrice,
		out long defaultDeploymentPrice, out string reason)
	{
		definitionId = string.Empty;
		estimatedPlatformPrice = 0;
		defaultDeploymentPrice = 0;
		if (draft is null || !_catalog.TryGetUnit(draft.TemplateId, out UnitDefinition template))
		{
			reason = "所选单位模板不在当前 Core 内容目录中。";
			return false;
		}
		if (!IsValidLocalId(draft.LocalId) || draft.EditedDefinition is null
			|| string.IsNullOrWhiteSpace(draft.EditedDefinition.Name) || draft.EditedDefinition.Name.Length > 128
			|| string.IsNullOrWhiteSpace(draft.EditedDefinition.Country) || draft.EditedDefinition.Country.Length > 64
			|| string.IsNullOrWhiteSpace(draft.EditedDefinition.ServicePeriod) || draft.EditedDefinition.ServicePeriod.Length > 64
			|| draft.EditedDefinition.Kind != template.Kind)
		{
			reason = "本地 ID 必须是 1–48 位小写字母/数字/连字符/下划线；名称、国家、服役信息和模板类别必须有效。";
			return false;
		}
		if (_package.Units.Count >= 512 || _package.UnitPriceOverrides.Count >= 512)
		{
			reason = "该模组已达到 Core 对单个定义/价格文件的 512 条上限。";
			return false;
		}

		definitionId = $"{PackageId}:{draft.LocalId}";
		if (_catalog.TryGetUnit(definitionId, out _))
		{
			definitionId = string.Empty;
			reason = "该稳定 ID 已存在；为保护已有定义，本次创建未覆盖。";
			return false;
		}

		UnitDefinition unit;
		UnitCostProfile generatedPrice;
		long expectedDefaultDeploymentPrice;
		byte[] unitsBytes;
		byte[] pricesBytes;
		try
		{
			unit = BuildDerivedUnit(template, draft, definitionId);
			generatedPrice = UnitCostCatalog.CreateEstimatedUnitProfile(unit);
			if (!_catalog.UnitCosts.TryBuildUnitLinesWithPlatformPrice(unit, unit.DefaultLoadout,
				generatedPrice.PlatformPriceUsd, out _, out expectedDefaultDeploymentPrice, out reason))
			{
				definitionId = string.Empty;
				return false;
			}
			unitsBytes = JsonSerializer.SerializeToUtf8Bytes(
				_package.Units.Append(unit).OrderBy(candidate => candidate.Id, StringComparer.OrdinalIgnoreCase).ToArray(),
				DefinitionJsonOptions);
			UnitCostProfile[] unitPrices = Replace(_package.UnitPriceOverrides, generatedPrice, item => item.DefinitionId);
			pricesBytes = JsonSerializer.SerializeToUtf8Bytes(new EconomyPricingFile
			{
				SchemaVersion = EconomyPricingFile.SupportedSchemaVersion,
				Units = unitPrices,
				Weapons = _package.WeaponPriceOverrides.ToArray()
			}, PricingJsonOptions);
		}
		catch (Exception exception)
		{
			definitionId = string.Empty;
			reason = "无法生成单位草稿或成本档案：" + exception.Message;
			return false;
		}

		if (unitsBytes.Length > ModPackageLoader.MaximumDefinitionFileBytes
			|| pricesBytes.Length > ModPackageLoader.MaximumDefinitionFileBytes)
		{
			definitionId = string.Empty;
			reason = "单位或价格文件超过 Core 的 4 MiB 安全上限。";
			return false;
		}
		if (!TrySaveAuthoringFiles(unitsBytes, pricesBytes, definitionId, generatedPrice.PlatformPriceUsd,
			expectedDefaultDeploymentPrice, out reason))
		{
			definitionId = string.Empty;
			return false;
		}
		estimatedPlatformPrice = generatedPrice.PlatformPriceUsd;
		defaultDeploymentPrice = expectedDefaultDeploymentPrice;
		return true;
	}

	public bool TryGetUnitPrice(string definitionId, out UnitCostProfile profile)
		=> _catalog.UnitCosts.TryGetUnit(definitionId, out profile!);

	public bool TryGetWeaponPrice(string definitionId, out WeaponCostProfile profile)
		=> _catalog.UnitCosts.TryGetWeapon(definitionId, out profile!);

	public bool TrySave(UnitCostProfile profile, out string reason)
	{
		if (profile is null || !_catalog.TryGetUnit(profile.DefinitionId, out _))
		{
			reason = "所选单位 ID 不在当前经过验证的内容目录中。";
			return false;
		}
		UnitCostProfile[] unitPrices = Replace(_package.UnitPriceOverrides, profile, item => item.DefinitionId);
		return TrySaveDocument(new EconomyPricingFile
		{
			SchemaVersion = EconomyPricingFile.SupportedSchemaVersion,
			Units = unitPrices,
			Weapons = _package.WeaponPriceOverrides.ToArray()
		}, out reason);
	}

	public bool TrySave(WeaponCostProfile profile, out string reason)
	{
		if (profile is null || !_catalog.TryGetWeapon(profile.DefinitionId, out _))
		{
			reason = "所选武器 ID 不在当前经过验证的内容目录中。";
			return false;
		}
		WeaponCostProfile[] weaponPrices = Replace(_package.WeaponPriceOverrides, profile, item => item.DefinitionId);
		return TrySaveDocument(new EconomyPricingFile
		{
			SchemaVersion = EconomyPricingFile.SupportedSchemaVersion,
			Units = _package.UnitPriceOverrides.ToArray(),
			Weapons = weaponPrices
		}, out reason);
	}

	private bool TrySaveDocument(EconomyPricingFile document, out string reason)
	{
		if (!TryReload(out ModCatalogLoadResult? latestLoad, out reason))
			return false;
		LoadedModPackage latestPackage = latestLoad!.Packages.Single(package =>
			string.Equals(package.Manifest.Id, PackageId, StringComparison.OrdinalIgnoreCase));
		if (!string.Equals(latestPackage.Identity.ContentSha256, _package.Identity.ContentSha256, StringComparison.Ordinal)
			|| !string.Equals(latestLoad.Catalog!.ContentFingerprint, _catalog.ContentFingerprint, StringComparison.Ordinal))
		{
			reason = "模组或依赖内容在编辑期间已被外部修改；请重新加载后再保存，未覆盖外部版本。";
			return false;
		}

		string packageDirectory = Path.Combine(PackageRoot, PackageId);
		string pricePath = Path.Combine(packageDirectory, "prices.json");
		string stagePath = Path.Combine(packageDirectory, ".prices-stage-" + Guid.NewGuid().ToString("N") + ".json");
		string backupPath = Path.Combine(_backupRoot,
			$"{PackageId}-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.prices.json");
		bool hadOriginal = File.Exists(pricePath);
		bool backupCreated = false;
		bool installedByEditor = false;
		try
		{
			RejectReparsePoint(packageDirectory, "模组目录");
			if (hadOriginal)
			{
				RejectReparsePoint(pricePath, "prices.json");
				Directory.CreateDirectory(_backupRoot);
				File.Copy(pricePath, backupPath, overwrite: false);
				backupCreated = true;
			}
			if (!TryReload(out ModCatalogLoadResult? beforeReplaceLoad, out string concurrentLoadError)
				|| !string.Equals(beforeReplaceLoad!.Packages.Single(package =>
					string.Equals(package.Manifest.Id, PackageId, StringComparison.OrdinalIgnoreCase)).Identity.ContentSha256,
					_package.Identity.ContentSha256, StringComparison.Ordinal)
				|| !string.Equals(beforeReplaceLoad.Catalog!.ContentFingerprint, _catalog.ContentFingerprint, StringComparison.Ordinal))
				throw new IOException("模组在写入前再次发生外部修改，未覆盖文件。 " + concurrentLoadError);
			File.WriteAllText(stagePath, JsonSerializer.Serialize(document, PricingJsonOptions), new UTF8Encoding(false));
			if (hadOriginal)
				File.Replace(stagePath, pricePath, destinationBackupFileName: null);
			else
				File.Move(stagePath, pricePath);
			installedByEditor = true;

			if (!TryReload(out ModCatalogLoadResult? validatedLoad, out string validationError))
				throw new InvalidDataException("价格档案未通过正式 Core 加载器校验：" + validationError);
			LoadedModPackage validatedPackage = validatedLoad!.Packages.Single(package =>
				string.Equals(package.Manifest.Id, PackageId, StringComparison.OrdinalIgnoreCase));
			_catalog = validatedLoad.Catalog!;
			_package = validatedPackage;
			_loadedPackageIdentities = validatedLoad.Packages.Select(package => package.Identity).ToArray();
			reason = string.Empty;
			return true;
		}
		catch (Exception exception)
		{
			string rollbackError = string.Empty;
			string? rollbackStage = null;
			try
			{
				if (hadOriginal && backupCreated)
				{
					rollbackStage = Path.Combine(packageDirectory, ".prices-rollback-" + Guid.NewGuid().ToString("N") + ".json");
					File.Copy(backupPath, rollbackStage, overwrite: false);
					if (File.Exists(pricePath))
						File.Replace(rollbackStage, pricePath, destinationBackupFileName: null);
					else
						File.Move(rollbackStage, pricePath);
				}
				else if (!hadOriginal && installedByEditor && File.Exists(pricePath))
				{
					File.Delete(pricePath);
				}
			}
			catch (Exception rollbackException)
			{
				rollbackError = $"回滚失败，原档案备份保存在 {backupPath}；回滚错误：{rollbackException.Message}";
			}
			finally
			{
				if (rollbackStage is not null && File.Exists(rollbackStage))
					File.Delete(rollbackStage);
			}
			reason = rollbackError.Length == 0 ? exception.Message : exception.Message + Environment.NewLine + rollbackError;
			return false;
		}
		finally
		{
			if (File.Exists(stagePath))
				File.Delete(stagePath);
		}
	}

	private bool TrySaveAuthoringFiles(byte[] unitsBytes, byte[] pricesBytes, string definitionId,
		long expectedEstimatedPrice, long expectedDefaultDeploymentPrice, out string reason)
	{
		string packageDirectory = Path.Combine(PackageRoot, PackageId);
		string[] fileNames = ["units.json", "prices.json"];
		byte[][] contents = [unitsBytes, pricesBytes];
		List<StagedPackageFile> stagedFiles = new();
		try
		{
			RejectReparsePoint(packageDirectory, "模组目录");
			for (int index = 0; index < fileNames.Length; index++)
			{
				string path = Path.Combine(packageDirectory, fileNames[index]);
				if (Directory.Exists(path))
					throw new IOException($"{fileNames[index]} 被同名目录占用，未修改。" );
				bool hadOriginal = File.Exists(path);
				if (hadOriginal)
					RejectReparsePoint(path, fileNames[index]);
				string backupPath = Path.Combine(_backupRoot,
					$"{PackageId}-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.{fileNames[index]}");
				string stagePath = Path.Combine(packageDirectory,
					$".{fileNames[index]}.stage-{Guid.NewGuid():N}");
				stagedFiles.Add(new StagedPackageFile(path, stagePath, backupPath, hadOriginal, contents[index]));
			}

			if (!HasCapturedPackageIdentitiesOnDisk(out string concurrentLoadError))
				throw new IOException("模组或依赖内容在写入前发生外部修改，未覆盖文件。 " + concurrentLoadError);

			foreach (StagedPackageFile file in stagedFiles)
			{
				if (file.HadOriginal)
				{
					Directory.CreateDirectory(_backupRoot);
					RejectReparsePoint(_backupRoot, "作者工具备份目录");
					File.Copy(file.Path, file.BackupPath, overwrite: false);
					file.BackupCreated = true;
				}
				File.WriteAllBytes(file.StagePath, file.Contents);
			}

			foreach (StagedPackageFile file in stagedFiles)
			{
				if (file.HadOriginal)
					File.Replace(file.StagePath, file.Path, destinationBackupFileName: null);
				else
					File.Move(file.StagePath, file.Path);
				file.Installed = true;
			}

			if (!TryReload(out ModCatalogLoadResult? validatedLoad, out string validationError))
				throw new InvalidDataException("新单位或显式估算价未通过正式 Core 加载器校验：" + validationError);
			LoadedModPackage validatedPackage = validatedLoad!.Packages.Single(package =>
				string.Equals(package.Manifest.Id, PackageId, StringComparison.OrdinalIgnoreCase));
			if (!validatedPackage.Units.Any(unit => string.Equals(unit.Id, definitionId, StringComparison.OrdinalIgnoreCase))
				|| !validatedLoad.Catalog!.UnitCosts.TryGetUnit(definitionId, out UnitCostProfile validatedPrice)
				|| validatedPrice.Evidence != CostEvidenceKind.Estimated
				|| validatedPrice.PlatformPriceUsd != expectedEstimatedPrice)
				throw new InvalidDataException("Core 重载后的单位或显式 Estimated 价格与提交内容不一致。");
			UnitDefinition validatedUnit = validatedPackage.Units.Single(unit =>
				string.Equals(unit.Id, definitionId, StringComparison.OrdinalIgnoreCase));
			if (!ValidateDefaultUnitDeployment(validatedUnit, validatedLoad.Catalog, out string deploymentError))
				throw new InvalidDataException("Core 重载成功，但默认挂载未通过正式单位部署校验：" + deploymentError);
			if (!validatedLoad.Catalog.UnitCosts.TryBuildUnitLines(validatedUnit, validatedUnit.DefaultLoadout,
				out _, out long validatedDeploymentPrice, out string quoteError)
				|| validatedDeploymentPrice != expectedDefaultDeploymentPrice)
				throw new InvalidDataException("Core 重载后的默认挂载报价与提交前预览不一致："
					+ (quoteError.Length == 0 ? "价格目录金额变化。" : quoteError));

			_catalog = validatedLoad.Catalog!;
			_package = validatedPackage;
			_loadedPackageIdentities = validatedLoad.Packages.Select(package => package.Identity).ToArray();
			reason = string.Empty;
			return true;
		}
		catch (Exception exception)
		{
			List<string> rollbackErrors = new();
			foreach (StagedPackageFile file in stagedFiles.AsEnumerable().Reverse())
			{
				if (!file.Installed)
					continue;
				try
				{
					if (file.HadOriginal && file.BackupCreated)
					{
						file.RollbackStagePath = Path.Combine(packageDirectory,
							$".{Path.GetFileName(file.Path)}.rollback-{Guid.NewGuid():N}");
						File.Copy(file.BackupPath, file.RollbackStagePath, overwrite: false);
						if (File.Exists(file.Path))
							File.Replace(file.RollbackStagePath, file.Path, destinationBackupFileName: null);
						else
							File.Move(file.RollbackStagePath, file.Path);
					}
					else if (!file.HadOriginal && File.Exists(file.Path))
					{
						File.Delete(file.Path);
					}
				}
				catch (Exception rollbackException)
				{
					rollbackErrors.Add($"{Path.GetFileName(file.Path)} 回滚失败（备份：{file.BackupPath}）：{rollbackException.Message}");
				}
			}
			reason = rollbackErrors.Count == 0
				? exception.Message
				: exception.Message + Environment.NewLine + string.Join(Environment.NewLine, rollbackErrors);
			return false;
		}
		finally
		{
			foreach (StagedPackageFile file in stagedFiles)
			{
				if (File.Exists(file.StagePath))
					File.Delete(file.StagePath);
				if (file.RollbackStagePath is not null && File.Exists(file.RollbackStagePath))
					File.Delete(file.RollbackStagePath);
			}
		}
	}

	private bool IsCurrentPackage(ModCatalogLoadResult load, LoadedModPackage package) =>
		HasCapturedPackageIdentity(load)
		&& string.Equals(package.Identity.ContentSha256, _package.Identity.ContentSha256, StringComparison.Ordinal)
		&& string.Equals(load.Catalog!.ContentFingerprint, _catalog.ContentFingerprint, StringComparison.Ordinal);

	private bool HasCapturedPackageIdentity(ModCatalogLoadResult load) =>
		load.Succeeded && load.Catalog is not null
		&& string.Equals(load.Catalog.ContentFingerprint, _catalog.ContentFingerprint, StringComparison.Ordinal)
		&& load.Packages.Any(package => string.Equals(package.Manifest.Id, PackageId, StringComparison.OrdinalIgnoreCase)
			&& string.Equals(package.Identity.ContentSha256, _package.Identity.ContentSha256, StringComparison.Ordinal));

	private bool HasCapturedPackageIdentitiesOnDisk(out string reason)
	{
		foreach (ModPackageIdentity identity in _loadedPackageIdentities)
		{
			string packageDirectory = Path.Combine(PackageRoot, identity.Id);
			if (!ModPackageLoader.TryGetPackageContentSha256(packageDirectory, out string currentHash, out reason))
				return false;
			if (!string.Equals(currentHash, identity.ContentSha256, StringComparison.Ordinal))
			{
				reason = $"模组 {identity.Id} 的内容身份已变化。";
				return false;
			}
		}
		reason = string.Empty;
		return true;
	}

	private UnitDefinition BuildDraftDefinition(UnitDefinitionDraft draft, bool templateIdForEstimate)
	{
		if (draft is null || draft.EditedDefinition is null
			|| !_catalog.TryGetUnit(draft.TemplateId, out UnitDefinition template))
			throw new InvalidOperationException("所选单位模板不在当前 Core 内容目录中。");
		string id = templateIdForEstimate ? template.Id : $"{PackageId}:{draft.LocalId}";
		return BuildDerivedUnit(template, draft, id);
	}

	private UnitDefinition BuildDerivedUnit(UnitDefinition template, UnitDefinitionDraft draft, string definitionId)
	{
		UnitDefinition edited = draft.EditedDefinition;
		string authorNotes = draft.AuthorNotes?.Trim() ?? string.Empty;
		string derivedNotes = $"自定义派生定义，模板：{template.Id}。未修改字段沿用模板模型；自定义飞行参数使用 Estimated 标记，不代表本型公开校准。";
		if (authorNotes.Length > 0)
			derivedNotes += Environment.NewLine + "作者补充说明：" + authorNotes;
		bool hasAirDefenseSystem = template.AirDefenseRole != AirDefenseComponentRole.None
			&& !string.IsNullOrWhiteSpace(template.AirDefenseSystemId);
		string airDefenseSystemLocalId = draft.AirDefenseSystemLocalId?.Trim() ?? string.Empty;
		if (!string.IsNullOrEmpty(airDefenseSystemLocalId) && !hasAirDefenseSystem)
			throw new InvalidOperationException("只有带有防空角色和系统 ID 的 Core 模板可以加入自定义防空编组。");
		if (!string.IsNullOrEmpty(airDefenseSystemLocalId) && !IsValidLocalId(airDefenseSystemLocalId))
			throw new InvalidOperationException("防空编组本地 ID 必须是 1–48 位小写字母/数字/连字符/下划线，并以字母或数字开头。");
		string? airDefenseSystemId = !hasAirDefenseSystem
			? null
			: string.IsNullOrEmpty(airDefenseSystemLocalId)
				? definitionId + ":system"
				: $"{PackageId}:{airDefenseSystemLocalId}";
		AircraftConfig? aircraftConfig = edited.AircraftConfig;
		IReadOnlyList<AircraftSpeedEnvelopePoint> authoredEnvelope = aircraftConfig?.PublicSpeedEnvelope
			?? Array.Empty<AircraftSpeedEnvelopePoint>();
		IReadOnlyList<AircraftSpeedEnvelopePoint> templateEnvelope = template.AircraftConfig?.PublicSpeedEnvelope
			?? Array.Empty<AircraftSpeedEnvelopePoint>();
		bool speedEnvelopeWasEdited = aircraftConfig is not null && !authoredEnvelope.SequenceEqual(templateEnvelope);
		if (aircraftConfig is not null
			&& (speedEnvelopeWasEdited
				|| edited.MaxSpeedKph != template.MaxSpeedKph
				|| aircraftConfig.WingAreaM2 != template.AircraftConfig?.WingAreaM2
				|| aircraftConfig.ReferenceMassKg != template.AircraftConfig?.ReferenceMassKg
				|| aircraftConfig.FuelMassKg != template.AircraftConfig?.FuelMassKg
				|| aircraftConfig.MilitaryThrustNewton != template.AircraftConfig?.MilitaryThrustNewton
				|| aircraftConfig.AfterburnerThrustMultiplier != template.AircraftConfig?.AfterburnerThrustMultiplier
				|| aircraftConfig.AfterburnerFuelMultiplier != template.AircraftConfig?.AfterburnerFuelMultiplier
				|| aircraftConfig.MaximumShaftPowerWatts != template.AircraftConfig?.MaximumShaftPowerWatts
				|| aircraftConfig.PropellerEfficiencyEstimate != template.AircraftConfig?.PropellerEfficiencyEstimate
				|| aircraftConfig.MinimumPowerSpeedMetersPerSecond != template.AircraftConfig?.MinimumPowerSpeedMetersPerSecond
				|| aircraftConfig.PropulsionKind != template.AircraftConfig?.PropulsionKind
				|| aircraftConfig.MaximumTakeoffMassKg != template.AircraftConfig?.MaximumTakeoffMassKg
				|| aircraftConfig.TakeoffThrustNewton != template.AircraftConfig?.TakeoffThrustNewton
				|| aircraftConfig.MilitaryThrustRatingCondition != template.AircraftConfig?.MilitaryThrustRatingCondition
				|| aircraftConfig.SupersonicDragIncrementEstimate != template.AircraftConfig?.SupersonicDragIncrementEstimate
				|| aircraftConfig.PositiveGLimit != template.AircraftConfig?.PositiveGLimit
				|| aircraftConfig.NegativeGLimit != template.AircraftConfig?.NegativeGLimit
				|| aircraftConfig.StallAngleOfAttackDegrees != template.AircraftConfig?.StallAngleOfAttackDegrees
				|| aircraftConfig.MaximumAngleOfAttackDegrees != template.AircraftConfig?.MaximumAngleOfAttackDegrees
				|| aircraftConfig.LiftSlopePerDegree != template.AircraftConfig?.LiftSlopePerDegree
				|| aircraftConfig.TrimLiftCoefficient != template.AircraftConfig?.TrimLiftCoefficient
				|| aircraftConfig.MaximumLiftCoefficient != template.AircraftConfig?.MaximumLiftCoefficient
				|| aircraftConfig.ZeroLiftDragCoefficient != template.AircraftConfig?.ZeroLiftDragCoefficient
				|| aircraftConfig.InducedDragFactor != template.AircraftConfig?.InducedDragFactor
				|| aircraftConfig.MaximumPitchRateDegreesPerSecond != template.AircraftConfig?.MaximumPitchRateDegreesPerSecond
				|| aircraftConfig.MaximumRollRateDegreesPerSecond != template.AircraftConfig?.MaximumRollRateDegreesPerSecond
				|| aircraftConfig.ControlResponseSeconds != template.AircraftConfig?.ControlResponseSeconds
				|| aircraftConfig.MaximumYawRateDegreesPerSecond != template.AircraftConfig?.MaximumYawRateDegreesPerSecond
				|| aircraftConfig.RotorDiskAreaM2 != template.AircraftConfig?.RotorDiskAreaM2
				|| aircraftConfig.MaximumRotorShaftPowerWatts != template.AircraftConfig?.MaximumRotorShaftPowerWatts
				|| aircraftConfig.RotorUsefulPowerFractionEstimate != template.AircraftConfig?.RotorUsefulPowerFractionEstimate
				|| !AreEngineFuelFlowProfilesEqual(aircraftConfig.EngineFuelFlowProfile,
					template.AircraftConfig?.EngineFuelFlowProfile)
				|| !AreEngineMaximumThrustProfilesEqual(aircraftConfig.EngineMaximumAfterburningThrustProfile,
					template.AircraftConfig?.EngineMaximumAfterburningThrustProfile)))
		{
			aircraftConfig = aircraftConfig with
			{
				DataStatus = "Estimated",
				ReferenceSourceUrl = string.Empty,
				ReferenceConditions = speedEnvelopeWasEdited
					? "由作者基于 Core 模板派生；包线数据点单独保留其来源与飞行条件，其余飞行参数未整体公开校准。"
					: "由作者基于 Core 模板派生并修改飞行性能字段；未独立公开校准。",
				PublicSpeedEnvelope = speedEnvelopeWasEdited
					? Array.AsReadOnly(authoredEnvelope.ToArray())
					: Array.Empty<AircraftSpeedEnvelopePoint>()
			};
		}

		return edited with
		{
			Id = definitionId,
			InfraredSearchTrack = edited.EffectiveInfraredSearchTrack,
			Name = edited.Name.Trim(),
			Country = edited.Country.Trim(),
			ServicePeriod = edited.ServicePeriod.Trim(),
			DefaultLoadout = Array.AsReadOnly((edited.DefaultLoadout ?? Array.Empty<LoadoutEntry>()).ToArray()),
			CompatibleWeaponIds = Array.AsReadOnly((edited.CompatibleWeaponIds ?? Array.Empty<string>()).ToArray()),
			RwrDetectableBands = edited.RwrDetectableBands is null
				? null
				: Array.AsReadOnly(edited.RwrDetectableBands.ToArray()),
			LoadoutPresets = template.Kind is UnitKind.Aircraft or UnitKind.Helicopter
				? Array.AsReadOnly((draft.AuthoredLoadoutPresets ?? Array.Empty<LoadoutPreset>())
					.Select(preset => preset with { Entries = Array.AsReadOnly(preset.Entries.ToArray()) })
					.ToArray())
				: Array.Empty<LoadoutPreset>(),
			AircraftConfig = aircraftConfig,
			AirDefenseRole = template.AirDefenseRole,
			AirDefenseSystemId = airDefenseSystemId,
			AirDefenseCoordinationRangeKm = hasAirDefenseSystem
				? edited.AirDefenseCoordinationRangeKm
				: template.AirDefenseCoordinationRangeKm,
			Notes = derivedNotes,
			PublicSourceUrl = draft.PublicSourceUrl?.Trim() ?? string.Empty
		};
	}

	private bool IsWeaponReferenceAvailableToPackage(string weaponId)
	{
		int separator = weaponId.IndexOf(':');
		if (separator < 0)
			return true;
		string ownerPackageId = weaponId[..separator];
		return string.Equals(ownerPackageId, PackageId, StringComparison.OrdinalIgnoreCase)
			|| _package.Manifest.Dependencies.Any(dependency =>
				string.Equals(dependency.Id, ownerPackageId, StringComparison.OrdinalIgnoreCase));
	}

	private static bool AreEngineMaximumThrustProfilesEqual(
		AircraftEngineMaximumAfterburningThrustProfile? left,
		AircraftEngineMaximumAfterburningThrustProfile? right)
	{
		if (ReferenceEquals(left, right))
			return true;
		if (left is null || right is null
			|| left.EngineVariant != right.EngineVariant
			|| left.SourceUrl != right.SourceUrl
			|| left.SourceConditions != right.SourceConditions
			|| left.DataReadMethod != right.DataReadMethod
			|| left.EngineCount != right.EngineCount)
			return false;

		IReadOnlyList<AircraftEngineMaximumThrustCurve> leftCurves = left.MaximumAfterburningThrust.Curves;
		IReadOnlyList<AircraftEngineMaximumThrustCurve> rightCurves = right.MaximumAfterburningThrust.Curves;
		if (leftCurves.Count != rightCurves.Count)
			return false;
		for (int curveIndex = 0; curveIndex < leftCurves.Count; curveIndex++)
		{
			AircraftEngineMaximumThrustCurve leftCurve = leftCurves[curveIndex];
			AircraftEngineMaximumThrustCurve rightCurve = rightCurves[curveIndex];
			if (leftCurve.AltitudeKm != rightCurve.AltitudeKm
				|| !leftCurve.Points.SequenceEqual(rightCurve.Points))
				return false;
		}
		return true;
	}

	private static bool AreEngineFuelFlowProfilesEqual(
		AircraftEngineFuelFlowProfile? left,
		AircraftEngineFuelFlowProfile? right)
	{
		if (ReferenceEquals(left, right))
			return true;
		if (left is null || right is null
			|| left.EngineVariant != right.EngineVariant
			|| left.SourceUrl != right.SourceUrl
			|| left.SourceConditions != right.SourceConditions
			|| left.DataReadMethod != right.DataReadMethod
			|| left.GraphReadResolutionPoundsPerHour != right.GraphReadResolutionPoundsPerHour
			|| left.EngineCount != right.EngineCount)
			return false;
		return AreFuelFlowMapsEqual(left.Military, right.Military)
			&& AreFuelFlowMapsEqual(left.MaximumAfterburner, right.MaximumAfterburner);
	}

	private static bool AreFuelFlowMapsEqual(AircraftFuelFlowMap left, AircraftFuelFlowMap right)
	{
		if (left.Curves.Count != right.Curves.Count)
			return false;
		for (int curveIndex = 0; curveIndex < left.Curves.Count; curveIndex++)
		{
			AircraftFuelFlowCurve leftCurve = left.Curves[curveIndex];
			AircraftFuelFlowCurve rightCurve = right.Curves[curveIndex];
			if (leftCurve.AltitudeKm != rightCurve.AltitudeKm
				|| leftCurve.FirstMach != rightCurve.FirstMach
				|| leftCurve.MachStep != rightCurve.MachStep
				|| !leftCurve.PoundsPerHourSamples.SequenceEqual(rightCurve.PoundsPerHourSamples))
				return false;
		}
		return true;
	}

	private static bool ValidateDefaultUnitDeployment(UnitDefinition definition, SimulationContentCatalog catalog,
		out string reason)
	{
		if (definition.Kind == UnitKind.MrbmLauncher)
		{
			reason = "弹道导弹按目标直接发射，不作为可部署单位类型创建。";
			return false;
		}

		SimulationWorld world = new(seed: 190735, catalog: catalog);
		world.SetBattlefieldSize(200.0, 200.0);
		if (definition.Kind is UnitKind.Destroyer or UnitKind.Cruiser or UnitKind.AircraftCarrier or UnitKind.Submarine)
		{
			BattlefieldPreset waterValidationPreset = new(
				"authoring-validation-water",
				"Authoring validation water",
				200.0,
				200.0,
				"Temporary Core deployment check only; never saved into the authoring package.",
				[new TerrainTemplate("validation water", TerrainSurface.Water, 0.5, 0.5, 1.0, 0.0, 0.0)],
				Array.Empty<WeatherTemplate>());
			if (!world.ApplyBattlefieldPreset(waterValidationPreset, out reason))
				return false;
		}

		return world.Deploy(definition, Faction.Defender, 100.0, 100.0, definition.DefaultLoadout, out reason) is not null;
	}

	private static bool IsValidLocalId(string localId) =>
		!string.IsNullOrWhiteSpace(localId)
		&& localId.Length <= 48
		&& IsAsciiLetterOrDigit(localId[0])
		&& localId.All(character => IsAsciiLetterOrDigit(character) || character is '-' or '_');

	private static bool IsAsciiLetterOrDigit(char character) =>
		character is >= 'a' and <= 'z' or >= '0' and <= '9';

	private bool TryReload(out ModCatalogLoadResult? load, out string reason)
	{
		load = ModPackageLoader.Load(PackageRoot, [PackageId]);
		if (!load.Succeeded || load.Catalog is null)
		{
			reason = string.Join(Environment.NewLine, load.Diagnostics.Select(diagnostic => diagnostic.Message));
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static T[] Replace<T>(IEnumerable<T> current, T replacement, Func<T, string> getId)
	{
		List<T> entries = current.Where(entry => !string.Equals(getId(entry), getId(replacement), StringComparison.OrdinalIgnoreCase)).ToList();
		entries.Add(replacement);
		return entries.OrderBy(getId, StringComparer.OrdinalIgnoreCase).ToArray();
	}

	private static void RejectReparsePoint(string path, string description)
	{
		if ((File.Exists(path) || Directory.Exists(path))
			&& (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
			throw new IOException($"{description} 不能是符号链接或重解析点。");
	}

	private sealed class StagedPackageFile(string path, string stagePath, string backupPath, bool hadOriginal, byte[] contents)
	{
		public string Path { get; } = path;
		public string StagePath { get; } = stagePath;
		public string BackupPath { get; } = backupPath;
		public bool HadOriginal { get; } = hadOriginal;
		public byte[] Contents { get; } = contents;
		public bool BackupCreated { get; set; }
		public bool Installed { get; set; }
		public string? RollbackStagePath { get; set; }
	}
}
