using System.Security.Cryptography;
using System.Security;
using System.Text;
using System.Text.Json;

namespace StrategicAirDefenseSandboxEditor;

internal sealed record RecoveredUnitDefinitionDraft(
	string DraftId,
	string TemplateId,
	string LocalId,
	DateTime SavedAtUtc,
	string FileSha256)
{
	public override string ToString() =>
		$"{(string.IsNullOrWhiteSpace(LocalId) ? "未命名" : LocalId)} · 模板 {TemplateId} · {SavedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}";
}

internal sealed class UnitDefinitionAuthoringRecoveryPayload
{
	public int SchemaVersion { get; set; } = 1;
	public UnitDefinitionAuthoringFormState Current { get; set; } = new();
	public LoadoutPresetAuthoringDraftState? PendingLoadoutPreset { get; set; }
	public List<UnitDefinitionAuthoringFormState> Undo { get; set; } = new();
	public List<UnitDefinitionAuthoringFormState> Redo { get; set; } = new();
}

internal sealed class UnitDefinitionAuthoringFormState
{
	public string TemplateId { get; set; } = string.Empty;
	public List<UnitDefinitionAuthoringControlState> Controls { get; set; } = new();
	public List<UnitDefinitionAuthoringGridState> Grids { get; set; } = new();
	public List<UnitDefinitionAuthoringPresetState> Presets { get; set; } = new();
}

internal sealed class UnitDefinitionAuthoringControlState
{
	public string Name { get; set; } = string.Empty;
	public string Kind { get; set; } = string.Empty;
	public string? Text { get; set; }
	public decimal? Number { get; set; }
	public bool? Checked { get; set; }
	public string? Selected { get; set; }
	public List<string> CheckedItems { get; set; } = new();
}

internal sealed class UnitDefinitionAuthoringGridState
{
	public string Name { get; set; } = string.Empty;
	public List<string> Columns { get; set; } = new();
	public List<UnitDefinitionAuthoringGridRowState> Rows { get; set; } = new();
}

internal sealed class UnitDefinitionAuthoringGridRowState
{
	public string? Tag { get; set; }
	public List<UnitDefinitionAuthoringCellState> Cells { get; set; } = new();
}

internal sealed class UnitDefinitionAuthoringCellState
{
	public string Kind { get; set; } = string.Empty;
	public string? Value { get; set; }
}

internal sealed class UnitDefinitionAuthoringPresetState
{
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Description { get; set; } = string.Empty;
	public List<UnitDefinitionAuthoringPresetEntryState> Entries { get; set; } = new();
}

internal sealed class UnitDefinitionAuthoringPresetEntryState
{
	public string WeaponId { get; set; } = string.Empty;
	public int Count { get; set; }
}

/// <summary>
/// Stores unpublished unit-authoring documents outside immutable content packages.
/// A recovery point is usable only for the exact package root, id, and source bytes.
/// </summary>
internal sealed class UnitDefinitionDraftRecoveryStore
{
	public const int CurrentSchemaVersion = 1;
	public const int MaximumDraftCount = 12;
	public const long MaximumDraftFileBytes = 8L * 1024 * 1024;
	public const long MaximumTotalBytes = 32L * 1024 * 1024;
	private const string DraftExtension = ".sasunitdraft";
	private const int MaximumDirectoryEntries = MaximumDraftCount * 2 + 4;
	private static readonly JsonSerializerOptions SerializerOptions = new()
	{
		MaxDepth = 48,
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		WriteIndented = false
	};
	private readonly string _rootDirectory;
	private readonly string _mutexName;

	private sealed class RecoveryEnvelope
	{
		public int SchemaVersion { get; set; } = CurrentSchemaVersion;
		public string DraftId { get; set; } = string.Empty;
		public string PackageRoot { get; set; } = string.Empty;
		public string PackageId { get; set; } = string.Empty;
		public string PackageContentSha256 { get; set; } = string.Empty;
		public string TemplateId { get; set; } = string.Empty;
		public string LocalId { get; set; } = string.Empty;
		public DateTime SavedAtUtc { get; set; }
		public string PayloadSha256 { get; set; } = string.Empty;
		public string PayloadJson { get; set; } = string.Empty;
	}

	private sealed class StoreLock : IDisposable
	{
		private readonly Mutex _mutex;
		public StoreLock(Mutex mutex) => _mutex = mutex;
		public void Dispose()
		{
			_mutex.ReleaseMutex();
			_mutex.Dispose();
		}
	}

	public UnitDefinitionDraftRecoveryStore(string rootDirectory)
	{
		if (string.IsNullOrWhiteSpace(rootDirectory))
			throw new ArgumentException("单位草稿恢复目录不能为空。", nameof(rootDirectory));
		_rootDirectory = Path.GetFullPath(rootDirectory);
		_mutexName = "Local\\SASUnitDraft-" + ComputeSha256(Encoding.UTF8.GetBytes(_rootDirectory.ToUpperInvariant()));
	}

	public bool TryListMatching(string packageRoot, string packageId, string packageContentSha256,
		out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts, out IReadOnlyList<string> warnings)
	{
		var found = new List<RecoveredUnitDefinitionDraft>();
		var skipped = new List<string>();
		if (!TryNormalizeIdentity(packageRoot, packageId, packageContentSha256,
			out string normalizedPackageRoot, out string reason))
		{
			drafts = Array.Empty<RecoveredUnitDefinitionDraft>();
			warnings = [reason];
			return false;
		}

		try
		{
			using StoreLock storeLock = AcquireLock();
			if (!TryEnsureDirectory(out reason))
			{
				drafts = Array.Empty<RecoveredUnitDefinitionDraft>();
				warnings = [reason];
				return false;
			}

			FileInfo[] files = new DirectoryInfo(_rootDirectory).GetFiles("*", SearchOption.TopDirectoryOnly);
			if (files.Length > MaximumDirectoryEntries)
			{
				drafts = Array.Empty<RecoveredUnitDefinitionDraft>();
				warnings = [$"恢复目录含 {files.Length} 个文件，超过安全检查上限 {MaximumDirectoryEntries}；未修改任何内容。"];
				return false;
			}

			FileInfo[] recoveryFiles = files.Where(file => string.Equals(file.Extension,
				DraftExtension, StringComparison.OrdinalIgnoreCase)).ToArray();
			if (recoveryFiles.Length > MaximumDraftCount)
			{
				drafts = Array.Empty<RecoveredUnitDefinitionDraft>();
				warnings = [$"恢复目录含 {recoveryFiles.Length} 份单位草稿，超过上限 {MaximumDraftCount}；未删除任何文件。"];
				return false;
			}

			long totalBytes = 0;
			foreach (FileInfo file in recoveryFiles.OrderByDescending(candidate => candidate.LastWriteTimeUtc))
			{
				if ((file.Attributes & FileAttributes.ReparsePoint) != 0)
				{
					skipped.Add($"跳过重解析点 {file.Name}。");
					continue;
				}
				if (file.Length is <= 0 or > MaximumDraftFileBytes)
				{
					skipped.Add($"跳过超出单份大小上限的文件 {file.Name}。");
					continue;
				}
				totalBytes = checked(totalBytes + file.Length);
				if (totalBytes > MaximumTotalBytes)
				{
					drafts = Array.Empty<RecoveredUnitDefinitionDraft>();
					warnings = [$"恢复草稿总量超过 {MaximumTotalBytes / (1024 * 1024)} MiB；未删除任何文件。"];
					return false;
				}
				if (!TryReadEnvelope(file.FullName, out RecoveryEnvelope? envelope,
					out string fileSha256, out string loadReason) || envelope is null)
				{
					skipped.Add($"{file.Name}：{loadReason}");
					continue;
				}
				if (!string.Equals(file.Name, GetDraftFileName(envelope.DraftId), StringComparison.OrdinalIgnoreCase))
				{
					skipped.Add($"{file.Name} 与恢复草稿稳定 ID 不匹配。");
					continue;
				}
				if (!IdentityMatches(envelope, normalizedPackageRoot, packageId, packageContentSha256))
				{
					if (string.Equals(envelope.PackageId, packageId, StringComparison.OrdinalIgnoreCase)
						&& string.Equals(NormalizeRoot(envelope.PackageRoot), normalizedPackageRoot,
							StringComparison.OrdinalIgnoreCase))
						skipped.Add($"{file.Name} 对应相同包的旧内容版本，已保留且不会自动套用。");
					continue;
				}
				found.Add(new RecoveredUnitDefinitionDraft(envelope.DraftId, envelope.TemplateId,
					envelope.LocalId, envelope.SavedAtUtc, fileSha256));
			}

			drafts = found.AsReadOnly();
			warnings = skipped.AsReadOnly();
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			drafts = Array.Empty<RecoveredUnitDefinitionDraft>();
			warnings = [$"无法检查单位恢复草稿；未删除任何文件：{exception.Message}"];
			return false;
		}
	}

	public bool TryLoad(string packageRoot, string packageId, string packageContentSha256,
		RecoveredUnitDefinitionDraft draft, out string payloadJson, out string reason)
	{
		payloadJson = string.Empty;
		if (draft is null || !IsValidDraftId(draft.DraftId))
		{
			reason = "单位恢复草稿或内容包身份无效。";
			return false;
		}
		if (!TryNormalizeIdentity(packageRoot, packageId, packageContentSha256,
			out string normalizedPackageRoot, out reason))
			return false;

		try
		{
			using StoreLock storeLock = AcquireLock();
			if (!TryEnsureDirectory(out reason))
				return false;
			string path = Path.Combine(_rootDirectory, GetDraftFileName(draft.DraftId));
			if (!File.Exists(path))
			{
				reason = "所选单位恢复草稿已不存在。";
				return false;
			}
			if (!TryReadEnvelope(path, out RecoveryEnvelope? envelope, out string fileSha256, out reason)
				|| envelope is null)
				return false;
			if (!IdentityMatches(envelope, normalizedPackageRoot, packageId, packageContentSha256)
				|| !string.Equals(envelope.DraftId, draft.DraftId, StringComparison.Ordinal)
				|| !string.Equals(fileSha256, draft.FileSha256, StringComparison.OrdinalIgnoreCase))
			{
				reason = "恢复草稿的包身份或文件指纹已变化；为避免应用陈旧数据，未载入。";
				return false;
			}
			payloadJson = envelope.PayloadJson;
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "读取单位恢复草稿失败：" + exception.Message;
			return false;
		}
	}

	public bool TrySave(string packageRoot, string packageId, string packageContentSha256,
		string draftId, string templateId, string localId, string payloadJson, out string reason)
	{
		if (!IsValidDraftId(draftId) || string.IsNullOrWhiteSpace(templateId) || templateId.Length > 128
			|| localId.Length > 64 || payloadJson.Length == 0
			|| !TryNormalizeIdentity(packageRoot, packageId, packageContentSha256,
				out string normalizedPackageRoot, out reason))
		{
			reason = "单位草稿或内容包身份无效。";
			return false;
		}

		byte[] payloadBytes = Encoding.UTF8.GetBytes(payloadJson);
		if (payloadBytes.Length > MaximumDraftFileBytes / 2)
		{
			reason = "单位草稿超过恢复数据容量上限；已有恢复点保持不变。";
			return false;
		}
		try
		{
			using JsonDocument parsedPayload = JsonDocument.Parse(payloadJson, new JsonDocumentOptions { MaxDepth = 48 });
			using StoreLock storeLock = AcquireLock();
			if (!TryEnsureDirectory(out reason))
				return false;
			string path = Path.Combine(_rootDirectory, GetDraftFileName(draftId));
			if (File.Exists(path))
			{
				if (!TryReadEnvelope(path, out RecoveryEnvelope? existing, out _, out string existingReason)
					|| existing is null
					|| !IdentityMatches(existing, normalizedPackageRoot, packageId, packageContentSha256)
					|| !string.Equals(existing.DraftId, draftId, StringComparison.Ordinal))
				{
					reason = "现有恢复文件损坏或身份不匹配；为保护数据未覆盖：" + existingReason;
					return false;
				}
			}
			var envelope = new RecoveryEnvelope
			{
				DraftId = draftId,
				PackageRoot = normalizedPackageRoot,
				PackageId = packageId,
				PackageContentSha256 = packageContentSha256.ToUpperInvariant(),
				TemplateId = templateId,
				LocalId = localId,
				SavedAtUtc = DateTime.UtcNow,
				PayloadSha256 = ComputeSha256(payloadBytes),
				PayloadJson = payloadJson
			};
			byte[] envelopeBytes = JsonSerializer.SerializeToUtf8Bytes(envelope, SerializerOptions);
			if (envelopeBytes.Length > MaximumDraftFileBytes)
			{
				reason = "单位草稿及撤销历史超过单份恢复容量上限；已有恢复点保持不变。";
				return false;
			}
			FileInfo[] recoveryFiles = new DirectoryInfo(_rootDirectory).GetFiles("*" + DraftExtension,
				SearchOption.TopDirectoryOnly);
			if (recoveryFiles.Length > MaximumDraftCount
				|| (!File.Exists(path) && recoveryFiles.Length >= MaximumDraftCount))
			{
				reason = $"单位恢复草稿已达 {MaximumDraftCount} 份安全上限；未覆盖或删除旧草稿。";
				return false;
			}
			long existingBytes = 0;
			foreach (FileInfo file in recoveryFiles)
			{
				if (string.Equals(file.FullName, path, StringComparison.OrdinalIgnoreCase))
					continue;
				if ((file.Attributes & FileAttributes.ReparsePoint) != 0
					|| file.Length is <= 0 or > MaximumDraftFileBytes)
				{
					reason = "恢复目录含有不可安全计量的旧文件；已有恢复点保持不变。";
					return false;
				}
				if (file.Length > MaximumTotalBytes - existingBytes)
				{
					reason = $"恢复草稿总量已超过 {MaximumTotalBytes / (1024 * 1024)} MiB 安全上限；已有恢复点保持不变。";
					return false;
				}
				existingBytes += file.Length;
			}
			if (existingBytes > MaximumTotalBytes - envelopeBytes.LongLength)
			{
				reason = $"恢复草稿总量会超过 {MaximumTotalBytes / (1024 * 1024)} MiB；已有恢复点保持不变。";
				return false;
			}
			string stagingPath = Path.Combine(_rootDirectory, ".unit-draft-" + Guid.NewGuid().ToString("N") + ".tmp");
			try
			{
				using (var stream = new FileStream(stagingPath, FileMode.CreateNew, FileAccess.Write,
					FileShare.None, 64 * 1024, FileOptions.WriteThrough))
				{
					stream.Write(envelopeBytes);
					stream.Flush(flushToDisk: true);
				}
				if (File.Exists(path))
					File.Replace(stagingPath, path, destinationBackupFileName: null);
				else
					File.Move(stagingPath, path);
			}
			finally
			{
				if (File.Exists(stagingPath))
					File.Delete(stagingPath);
			}
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception) || exception is JsonException)
		{
			reason = "保存单位恢复草稿失败；已有恢复点保持不变：" + exception.Message;
			return false;
		}
	}

	public bool TryRemove(string packageRoot, string packageId, string packageContentSha256,
		string draftId, out string reason)
	{
		if (!IsValidDraftId(draftId) || !TryNormalizeIdentity(packageRoot, packageId,
			packageContentSha256, out string normalizedPackageRoot, out reason))
		{
			reason = "单位恢复草稿身份无效；文件保留。";
			return false;
		}

		try
		{
			using StoreLock storeLock = AcquireLock();
			if (!TryEnsureDirectory(out reason))
				return false;
			string path = Path.Combine(_rootDirectory, GetDraftFileName(draftId));
			if (!File.Exists(path))
			{
				reason = string.Empty;
				return true;
			}
			if (!TryReadEnvelope(path, out RecoveryEnvelope? envelope, out _, out reason)
				|| envelope is null
				|| !IdentityMatches(envelope, normalizedPackageRoot, packageId, packageContentSha256)
				|| !string.Equals(envelope.DraftId, draftId, StringComparison.Ordinal))
			{
				reason = "恢复文件损坏或身份不匹配；为保护数据未删除。" + reason;
				return false;
			}
			File.Delete(path);
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "删除单位恢复草稿失败；文件可能仍存在：" + exception.Message;
			return false;
		}
	}

	private bool TryReadEnvelope(string path, out RecoveryEnvelope? envelope,
		out string fileSha256, out string reason)
	{
		envelope = null;
		fileSha256 = string.Empty;
		if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
		{
			reason = "恢复文件是重解析点；文件保留。";
			return false;
		}
		FileInfo info = new(path);
		if (info.Length is <= 0 or > MaximumDraftFileBytes)
		{
			reason = "恢复文件为空或超过单文件容量上限；文件保留。";
			return false;
		}
		byte[] bytes = File.ReadAllBytes(path);
		fileSha256 = ComputeSha256(bytes);
		envelope = JsonSerializer.Deserialize<RecoveryEnvelope>(bytes, SerializerOptions);
		if (envelope is null || envelope.SchemaVersion != CurrentSchemaVersion
			|| !IsValidDraftId(envelope.DraftId)
			|| string.IsNullOrWhiteSpace(envelope.PackageRoot)
			|| string.IsNullOrWhiteSpace(envelope.PackageId)
			|| !IsSha256(envelope.PackageContentSha256)
			|| string.IsNullOrWhiteSpace(envelope.TemplateId)
			|| envelope.PayloadJson.Length == 0)
		{
			envelope = null;
			reason = "恢复文件结构或版本无效；文件保留。";
			return false;
		}
		byte[] payloadBytes = Encoding.UTF8.GetBytes(envelope.PayloadJson);
		if (!string.Equals(ComputeSha256(payloadBytes), envelope.PayloadSha256, StringComparison.OrdinalIgnoreCase))
		{
			envelope = null;
			reason = "恢复文件载荷指纹校验失败；文件保留。";
			return false;
		}
		using JsonDocument parsedPayload = JsonDocument.Parse(envelope.PayloadJson, new JsonDocumentOptions { MaxDepth = 48 });
		reason = string.Empty;
		return true;
	}

	private bool TryEnsureDirectory(out string reason)
	{
		try
		{
			RejectReparsePath(_rootDirectory);
			Directory.CreateDirectory(_rootDirectory);
			RejectReparsePath(_rootDirectory);
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "单位恢复目录不可用：" + exception.Message;
			return false;
		}
	}

	private StoreLock AcquireLock()
	{
		var mutex = new Mutex(false, _mutexName);
		try
		{
			try
			{
				if (!mutex.WaitOne(TimeSpan.FromSeconds(5)))
					throw new IOException("另一个作者窗口仍在写入单位恢复草稿。");
			}
			catch (AbandonedMutexException)
			{
				// The previous writer stopped unexpectedly; validation still guards every file.
			}
			return new StoreLock(mutex);
		}
		catch
		{
			mutex.Dispose();
			throw;
		}
	}

	private static bool TryNormalizeIdentity(string packageRoot, string packageId, string packageContentSha256,
		out string normalizedPackageRoot, out string reason)
	{
		normalizedPackageRoot = string.Empty;
		try
		{
			if (string.IsNullOrWhiteSpace(packageRoot) || string.IsNullOrWhiteSpace(packageId)
				|| packageId.Length > 128 || packageId.IndexOfAny([Path.DirectorySeparatorChar,
					Path.AltDirectorySeparatorChar, ':']) >= 0 || !IsSha256(packageContentSha256))
			{
				reason = "内容包根目录、稳定 ID 或 SHA-256 无效。";
				return false;
			}
			normalizedPackageRoot = NormalizeRoot(packageRoot);
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
		{
			reason = "内容包根目录无效：" + exception.Message;
			return false;
		}
	}

	private static bool IdentityMatches(RecoveryEnvelope envelope, string packageRoot,
		string packageId, string packageContentSha256) =>
		string.Equals(NormalizeRoot(envelope.PackageRoot), packageRoot, StringComparison.OrdinalIgnoreCase)
		&& string.Equals(envelope.PackageId, packageId, StringComparison.OrdinalIgnoreCase)
		&& string.Equals(envelope.PackageContentSha256, packageContentSha256, StringComparison.OrdinalIgnoreCase);

	private static string NormalizeRoot(string root) => Path.GetFullPath(root)
		.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

	private static string GetDraftFileName(string draftId) => draftId + DraftExtension;

	private static bool IsValidDraftId(string draftId) => Guid.TryParseExact(draftId, "N", out _);

	private static bool IsSha256(string value) => value.Length == 64 && value.All(Uri.IsHexDigit);

	private static string ComputeSha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

	private static bool IsStorageException(Exception exception) => exception is IOException or
		UnauthorizedAccessException or ArgumentException or NotSupportedException or SecurityException or
		JsonException or OverflowException;

	private static void RejectReparsePath(string path)
	{
		string full = Path.GetFullPath(path);
		string root = Path.GetPathRoot(full) ?? throw new IOException("路径缺少卷根目录。");
		string current = root;
		if (Directory.Exists(current) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
			throw new IOException("恢复目录路径经过重解析点；为保护外部目标，未使用该目录。");
		foreach (string segment in full[root.Length..].Split([Path.DirectorySeparatorChar,
			Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
		{
			current = Path.Combine(current, segment);
			if ((Directory.Exists(current) || File.Exists(current))
				&& (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
				throw new IOException("恢复目录路径经过重解析点；为保护外部目标，未使用该目录。");
		}
	}
}
