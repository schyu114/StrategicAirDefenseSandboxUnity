using System.Security.Cryptography;
using System.Globalization;
using System.Text;
using System.Text.Json;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed record PriceProfileFormDraft(
	string DefinitionId,
	bool IsUnit,
	string Price,
	string Evidence,
	string ReferenceLow,
	string ReferenceHigh,
	string ReferenceYear,
	string ReferenceQuantity,
	string Currency,
	string SourceUrl,
	string AccessDate,
	string ReferenceBasis,
	string Methodology,
	string CostType,
	string Inclusions);

internal sealed record PriceProfileDraftRecoveryDocument(
	int SchemaVersion,
	string PackageId,
	string PackageContentSha256,
	string RootFingerprint,
	DateTime UpdatedAtUtc,
	PriceProfileFormDraft[] Profiles);

/// <summary>
/// Stores unpublished price-editor form state separately from installed content packages.
/// Recovery is bound to the exact package root, package ID, and package content identity.
/// </summary>
internal sealed class PriceProfileDraftRecoveryStore
{
	private const int SupportedSchemaVersion = 1;
	private const int MaximumDraftProfiles = 512;
	private const int MaximumVersionsPerPackage = 8;
	private const long MaximumDocumentBytes = 1 * 1024 * 1024;
	private const long MaximumPackageRecoveryBytes = 8 * MaximumDocumentBytes;
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		WriteIndented = false
	};
	private readonly string _rootDirectory;

	public PriceProfileDraftRecoveryStore(string rootDirectory)
	{
		if (string.IsNullOrWhiteSpace(rootDirectory))
			throw new ArgumentException("价格草稿恢复目录不能为空。", nameof(rootDirectory));
		_rootDirectory = Path.GetFullPath(rootDirectory);
	}

	public bool TryLoad(string packageRoot, string packageId, string packageContentSha256,
		out IReadOnlyList<PriceProfileFormDraft> drafts, out bool found, out string reason)
	{
		drafts = Array.Empty<PriceProfileFormDraft>();
		found = false;
		if (!TryGetIdentity(packageRoot, packageId, packageContentSha256,
			out string prefix, out string rootFingerprint, out reason))
			return false;
		if (!TryEnsureDirectory(out reason))
			return false;
		string path = GetPath(prefix, packageContentSha256);
		if (!File.Exists(path))
		{
			try
			{
				bool olderVersionExists = Directory.EnumerateFiles(_rootDirectory, prefix + "-*.json",
					SearchOption.TopDirectoryOnly).Any();
				reason = olderVersionExists
					? "检测到同一数据包但内容版本不同的恢复草稿；为避免覆盖外部改动，未自动应用。原草稿仍保留。"
					: string.Empty;
				return true;
			}
			catch (Exception exception) when (IsStorageException(exception))
			{
				reason = "检查价格恢复草稿版本失败：" + exception.Message;
				return false;
			}
		}

		if (!TryReadMatchingDocument(path, packageId, packageContentSha256, rootFingerprint,
			out PriceProfileDraftRecoveryDocument? document, out reason))
			return false;
		drafts = document!.Profiles;
		found = drafts.Count > 0;
		reason = string.Empty;
		return true;
	}

	public bool TrySave(string packageRoot, string packageId, string packageContentSha256,
		IReadOnlyCollection<PriceProfileFormDraft> drafts, out string reason)
	{
		if (drafts is null)
		{
			reason = "价格恢复草稿集合为空引用。";
			return false;
		}
		if (!TryGetIdentity(packageRoot, packageId, packageContentSha256,
			out string prefix, out string rootFingerprint, out reason))
			return false;
		if (!TryEnsureDirectory(out reason))
			return false;

		string destination = GetPath(prefix, packageContentSha256);
		if (drafts.Count == 0)
			return TryRemoveMatchingDocument(destination, packageId, packageContentSha256, rootFingerprint, out reason);
		if (drafts.Count > MaximumDraftProfiles || drafts.Any(draft => !IsValidDraft(draft))
			|| drafts.Select(draft => GetDraftKey(draft)).Distinct(StringComparer.OrdinalIgnoreCase).Count() != drafts.Count)
		{
			reason = "草稿条目无效、重复或超过 512 条；现有恢复文件保持不变。";
			return false;
		}

		try
		{
			FileInfo[] currentFiles = new DirectoryInfo(_rootDirectory).GetFiles(prefix + "-*.json",
				SearchOption.TopDirectoryOnly);
			bool destinationAlreadyCounted = currentFiles.Any(file =>
				string.Equals(file.FullName, destination, StringComparison.OrdinalIgnoreCase));
			if (currentFiles.Length >= MaximumVersionsPerPackage && !destinationAlreadyCounted)
			{
				reason = $"该数据包的恢复版本已达安全上限 {MaximumVersionsPerPackage}；未自动删除旧草稿。";
				return false;
			}
			long currentBytes = 0;
			foreach (FileInfo currentFile in currentFiles)
			{
				if ((currentFile.Attributes & FileAttributes.ReparsePoint) != 0)
				{
					reason = $"恢复目录中的 {currentFile.Name} 是重解析点；未继续写入。";
					return false;
				}
				if (!string.Equals(currentFile.FullName, destination, StringComparison.OrdinalIgnoreCase))
					currentBytes = checked(currentBytes + currentFile.Length);
			}
			if (destinationAlreadyCounted
				&& !TryReadMatchingDocument(destination, packageId, packageContentSha256, rootFingerprint,
					out _, out reason))
				return false;
			if (currentBytes >= MaximumPackageRecoveryBytes)
			{
				reason = "该数据包的恢复草稿总量已达 8 MiB；未自动删除旧版本。";
				return false;
			}

			PriceProfileDraftRecoveryDocument document = new(SupportedSchemaVersion, packageId,
				packageContentSha256, rootFingerprint, DateTime.UtcNow, drafts.ToArray());
			byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(document, JsonOptions);
			if (bytes.Length <= 0 || bytes.LongLength > MaximumDocumentBytes
				|| currentBytes + bytes.LongLength > MaximumPackageRecoveryBytes)
			{
				reason = "价格恢复草稿超过每份 1 MiB 或每包 8 MiB 安全上限；旧恢复点保持不变。";
				return false;
			}

			string temporary = Path.Combine(_rootDirectory, ".pending-price-draft-" + Guid.NewGuid().ToString("N") + ".json");
			try
			{
				using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
					bufferSize: 64 * 1024, FileOptions.WriteThrough))
				{
					stream.Write(bytes);
					stream.Flush(flushToDisk: true);
				}
				if (File.Exists(destination))
				{
					if (IsReparsePoint(destination))
					{
						reason = "现有价格恢复草稿是重解析点；未覆盖。";
						return false;
					}
					File.Replace(temporary, destination, destinationBackupFileName: null, ignoreMetadataErrors: true);
				}
				else
					File.Move(temporary, destination);
				reason = string.Empty;
				return true;
			}
			finally
			{
				if (File.Exists(temporary) && !IsReparsePoint(temporary))
					File.Delete(temporary);
			}
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "保存价格恢复草稿失败；之前的恢复点保持不变：" + exception.Message;
			return false;
		}
	}

	public bool TryRemove(string packageRoot, string packageId, string packageContentSha256, out string reason)
	{
		if (!TryGetIdentity(packageRoot, packageId, packageContentSha256,
			out string prefix, out string rootFingerprint, out reason))
			return false;
		if (!TryEnsureDirectory(out reason))
			return false;
		return TryRemoveMatchingDocument(GetPath(prefix, packageContentSha256), packageId,
			packageContentSha256, rootFingerprint, out reason);
	}

	private bool TryRemoveMatchingDocument(string path, string packageId, string packageContentSha256,
		string rootFingerprint, out string reason)
	{
		if (!File.Exists(path))
		{
			reason = string.Empty;
			return true;
		}
		if (!TryReadMatchingDocument(path, packageId, packageContentSha256, rootFingerprint,
			out _, out reason))
			return false;
		return TryRemovePath(path, out reason);
	}

	private static bool TryReadMatchingDocument(string path, string packageId, string packageContentSha256,
		string rootFingerprint, out PriceProfileDraftRecoveryDocument? document, out string reason)
	{
		document = null;
		try
		{
			if (IsReparsePoint(path))
			{
				reason = "价格恢复草稿是重解析点；为保护外部目标，未读取或删除。";
				return false;
			}
			FileInfo file = new(path);
			if (file.Length is <= 0 or > MaximumDocumentBytes)
			{
				reason = "价格恢复草稿为空或超过 1 MiB 安全上限；文件保留。";
				return false;
			}
			document = JsonSerializer.Deserialize<PriceProfileDraftRecoveryDocument>(File.ReadAllBytes(path), JsonOptions);
			if (!ValidateDocument(document, packageId, packageContentSha256, rootFingerprint, out reason))
			{
				document = null;
				return false;
			}
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "价格恢复草稿校验失败；文件保留：" + exception.Message;
			return false;
		}
	}

	private bool TryRemovePath(string path, out string reason)
	{
		try
		{
			if (File.Exists(path))
			{
				if (IsReparsePoint(path))
				{
					reason = "价格恢复草稿是重解析点；为保护外部目标，未删除。";
					return false;
				}
				File.Delete(path);
			}
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "清除已保存价格的恢复草稿失败：" + exception.Message;
			return false;
		}
	}

	private bool TryEnsureDirectory(out string reason)
	{
		try
		{
			string parent = Path.GetDirectoryName(_rootDirectory)
				?? throw new IOException("恢复目录缺少父目录。");
			Directory.CreateDirectory(parent);
			if (IsReparsePoint(parent))
			{
				reason = "价格恢复目录的父目录是重解析点；为保护外部目标，未继续。";
				return false;
			}
			Directory.CreateDirectory(_rootDirectory);
			if (IsReparsePoint(_rootDirectory))
			{
				reason = "价格恢复目录是重解析点；为保护外部目标，未继续。";
				return false;
			}
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "准备价格恢复目录失败：" + exception.Message;
			return false;
		}
	}

	private static bool TryGetIdentity(string packageRoot, string packageId, string packageContentSha256,
		out string prefix, out string rootFingerprint, out string reason)
	{
		prefix = string.Empty;
		rootFingerprint = string.Empty;
		if (string.IsNullOrWhiteSpace(packageRoot) || string.IsNullOrWhiteSpace(packageId)
			|| packageContentSha256.Length != 64 || !packageContentSha256.All(Uri.IsHexDigit))
		{
			reason = "价格恢复草稿的模组根目录、包 ID 或内容身份无效。";
			return false;
		}
		try
		{
			string normalizedRoot = Path.GetFullPath(packageRoot).TrimEnd(Path.DirectorySeparatorChar,
				Path.AltDirectorySeparatorChar).ToUpperInvariant();
			rootFingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedRoot)));
			string packageFingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(packageId.ToUpperInvariant())));
			prefix = rootFingerprint[..16] + "-" + packageFingerprint[..16];
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
		{
			reason = "价格恢复草稿身份计算失败：" + exception.Message;
			return false;
		}
	}

	private string GetPath(string prefix, string packageContentSha256) =>
		Path.Combine(_rootDirectory, prefix + "-" + packageContentSha256.ToUpperInvariant() + ".json");

	private static bool ValidateDocument(PriceProfileDraftRecoveryDocument? document, string packageId,
		string packageContentSha256, string rootFingerprint, out string reason)
	{
		if (document is null || document.SchemaVersion != SupportedSchemaVersion
			|| !string.Equals(document.PackageId, packageId, StringComparison.OrdinalIgnoreCase)
			|| !string.Equals(document.PackageContentSha256, packageContentSha256, StringComparison.OrdinalIgnoreCase)
			|| !string.Equals(document.RootFingerprint, rootFingerprint, StringComparison.OrdinalIgnoreCase)
			|| document.Profiles is null || document.Profiles.Length is 0 or > MaximumDraftProfiles
			|| document.Profiles.Any(draft => !IsValidDraft(draft))
			|| document.Profiles.Select(GetDraftKey).Distinct(StringComparer.OrdinalIgnoreCase).Count() != document.Profiles.Length)
		{
			reason = "价格恢复草稿结构、内容身份或条目校验失败；文件保留，未应用。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static bool IsValidDraft(PriceProfileFormDraft? draft)
	{
		if (draft is null || string.IsNullOrWhiteSpace(draft.DefinitionId) || draft.DefinitionId.Length > 256
			|| draft.Price is null || draft.Evidence is null || draft.ReferenceLow is null || draft.ReferenceHigh is null
			|| draft.ReferenceYear is null || draft.ReferenceQuantity is null || draft.Currency is null
			|| draft.SourceUrl is null || draft.AccessDate is null || draft.ReferenceBasis is null
			|| draft.Methodology is null || draft.CostType is null || draft.Inclusions is null
			|| new[] { draft.Price, draft.Evidence, draft.ReferenceLow, draft.ReferenceHigh, draft.ReferenceYear,
				draft.ReferenceQuantity, draft.Currency, draft.SourceUrl, draft.AccessDate, draft.ReferenceBasis,
				draft.Methodology, draft.CostType, draft.Inclusions }.Any(value => value.Length > 8192))
			return false;

		if (draft.Evidence.Length > 0
			&& (!Enum.TryParse(draft.Evidence, ignoreCase: false, out CostEvidenceKind evidence)
				|| !Enum.IsDefined(evidence)))
			return false;

		return IsIntegralInRange(draft.Price, 1, 9_000_000_000_000_000_000M)
			&& IsIntegralInRange(draft.ReferenceLow, 0, 9_000_000_000_000_000_000M)
			&& IsIntegralInRange(draft.ReferenceHigh, 0, 9_000_000_000_000_000_000M)
			&& IsIntegralInRange(draft.ReferenceYear, 0, 2100)
			&& IsIntegralInRange(draft.ReferenceQuantity, 0, 1_000_000_000);
	}

	private static bool IsIntegralInRange(string value, decimal minimum, decimal maximum) =>
		decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed)
		&& parsed >= minimum && parsed <= maximum && decimal.Truncate(parsed) == parsed;

	private static string GetDraftKey(PriceProfileFormDraft draft) =>
		(draft.IsUnit ? "U:" : "W:") + draft.DefinitionId;

	private static bool IsReparsePoint(string path) =>
		(File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;

	private static bool IsStorageException(Exception exception) => exception is IOException
		or UnauthorizedAccessException or ArgumentException or NotSupportedException or JsonException;
}
