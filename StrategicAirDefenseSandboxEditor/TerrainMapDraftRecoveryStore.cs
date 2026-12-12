using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed record RecoveredTerrainDraft(TerrainMapDocument Document, DateTime LastWriteTimeUtc);

/// <summary>
/// Stores only editor recovery snapshots. User map packages and authored source files are never
/// replaced; each snapshot is validated by the Core package reader and atomically renamed into
/// this dedicated, bounded recovery directory.
/// </summary>
internal sealed class TerrainMapDraftRecoveryStore
{
	public const int MaximumDraftCount = 16;
	public const long MaximumTotalBytes = 80L * 1024 * 1024;
	private const string PendingFilePrefix = ".terrain-draft-";
	private readonly string _rootDirectory;

	public TerrainMapDraftRecoveryStore(string rootDirectory)
	{
		if (string.IsNullOrWhiteSpace(rootDirectory))
			throw new ArgumentException("草稿恢复目录不能为空。", nameof(rootDirectory));
		_rootDirectory = Path.GetFullPath(rootDirectory);
	}

	public bool TryList(out IReadOnlyList<RecoveredTerrainDraft> drafts,
		out IReadOnlyList<string> warnings)
	{
		var found = new List<RecoveredTerrainDraft>();
		var skipped = new List<string>();
		if (!TryEnsureDirectory(out string reason))
		{
			drafts = Array.Empty<RecoveredTerrainDraft>();
			warnings = [reason];
			return false;
		}

		try
		{
			FileInfo[] files = new DirectoryInfo(_rootDirectory).GetFiles("*" + TerrainMapPackageStore.PackageExtension,
				SearchOption.TopDirectoryOnly);
			FileInfo[] finalFiles = files
				.Where(file => !file.Name.StartsWith(PendingFilePrefix, StringComparison.Ordinal))
				.ToArray();
			if (finalFiles.Length > MaximumDraftCount)
			{
				drafts = Array.Empty<RecoveredTerrainDraft>();
				warnings = [$"恢复目录含 {finalFiles.Length} 个地图包，超过安全上限 {MaximumDraftCount}；未自动删除任何内容。"];
				return false;
			}
			long totalBytes = 0;
			foreach (FileInfo file in files.OrderByDescending(candidate => candidate.LastWriteTimeUtc))
			{
				if ((file.Attributes & FileAttributes.ReparsePoint) != 0)
				{
					skipped.Add($"跳过重解析点 {file.Name}。" );
					continue;
				}
				if (file.Length is <= 0 or > TerrainMapPackageStore.MaximumPackageBytes)
				{
					skipped.Add($"跳过超出包大小范围的文件 {file.Name}。" );
					continue;
				}
				totalBytes = checked(totalBytes + file.Length);
				if (totalBytes > MaximumTotalBytes)
				{
					drafts = Array.Empty<RecoveredTerrainDraft>();
					warnings = [$"恢复包总大小超过 {MaximumTotalBytes / (1024 * 1024)} MiB；未删除任何草稿。"];
					return false;
				}
				if (file.Name.StartsWith(PendingFilePrefix, StringComparison.Ordinal))
				{
					skipped.Add($"发现未完成的临时恢复包 {file.Name}；未自动删除。");
					continue;
				}
				if (!TerrainMapPackageStore.TryLoad(file.FullName,
					out TerrainMapPackage? package, out string loadReason) || package is null)
				{
					skipped.Add($"{file.Name}：{loadReason}");
					continue;
				}
				if (!string.Equals(file.Name,
					package.Document.Id + TerrainMapPackageStore.PackageExtension, StringComparison.Ordinal))
				{
					skipped.Add($"{file.Name} 与包内稳定 ID 不匹配。" );
					continue;
				}
				found.Add(new RecoveredTerrainDraft(package.Document, file.LastWriteTimeUtc));
			}
			drafts = found.AsReadOnly();
			warnings = skipped.AsReadOnly();
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			drafts = Array.Empty<RecoveredTerrainDraft>();
			warnings = [$"读取草稿恢复目录失败：{exception.Message}"];
			return false;
		}
	}

	public bool TrySave(TerrainMapDocument document, out string reason) =>
		TrySave(document, progress: null, CancellationToken.None, out reason);

	public bool TrySave(TerrainMapDocument document, IProgress<TerrainMapPackageSaveProgress>? progress,
		CancellationToken cancellationToken, out string reason)
	{
		if (document is null)
		{
			reason = "恢复草稿为空。";
			return false;
		}
		if (!TryEnsureDirectory(out reason))
			return false;

		string destination = GetDraftPath(document.Id);
		string temporary = Path.Combine(_rootDirectory,
			PendingFilePrefix + Guid.NewGuid().ToString("N") + TerrainMapPackageStore.PackageExtension);
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			FileInfo[] currentFiles = new DirectoryInfo(_rootDirectory).GetFiles("*",
				SearchOption.TopDirectoryOnly);
			if (currentFiles.Length > MaximumDraftCount * 2)
			{
				reason = "恢复目录中存在过多未识别文件；未覆盖任何地图或草稿。";
				return false;
			}
			FileInfo[] packageFiles = currentFiles
				.Where(file => string.Equals(file.Extension, TerrainMapPackageStore.PackageExtension,
					StringComparison.OrdinalIgnoreCase))
				.ToArray();
			int finalDraftCount = packageFiles.Count(file =>
				!file.Name.StartsWith(PendingFilePrefix, StringComparison.Ordinal));
			if (finalDraftCount > MaximumDraftCount)
			{
				reason = $"恢复草稿数量超过 {MaximumDraftCount} 个；先保存或手动移除旧草稿。";
				return false;
			}
			long existingBytes = 0;
			foreach (FileInfo file in packageFiles)
			{
				if ((file.Attributes & FileAttributes.ReparsePoint) != 0)
				{
					reason = $"恢复目录中的 {file.Name} 是重解析点；为保护文件未继续写入。";
					return false;
				}
				if (string.Equals(file.FullName, destination, StringComparison.OrdinalIgnoreCase))
				{
					progress?.Report(new TerrainMapPackageSaveProgress(
						TerrainMapPackageSaveStage.VerifyingExistingDraft, 0, 0));
					bool previousLoaded = TerrainMapPackageStore.TryLoad(file.FullName, cancellationToken,
						out TerrainMapPackage? previousPackage, out string previousReason);
					if (cancellationToken.IsCancellationRequested)
						throw new OperationCanceledException(cancellationToken);
					if (!previousLoaded
						|| previousPackage is null
						|| !string.Equals(previousPackage.Document.Id, document.Id, StringComparison.Ordinal))
					{
						reason = "同名恢复草稿无法通过身份校验；未覆盖现有文件。" + previousReason;
						return false;
					}
					cancellationToken.ThrowIfCancellationRequested();
					continue;
				}
				existingBytes = checked(existingBytes + file.Length);
			}
			if (packageFiles.All(file => !string.Equals(file.FullName, destination, StringComparison.OrdinalIgnoreCase))
				&& finalDraftCount >= MaximumDraftCount)
			{
				reason = $"恢复草稿数量已达 {MaximumDraftCount} 个；未自动删除旧草稿。";
				return false;
			}
			if (existingBytes >= MaximumTotalBytes)
			{
				reason = $"恢复草稿总量已达 {MaximumTotalBytes / (1024 * 1024)} MiB；未自动删除旧草稿。";
				return false;
			}
			if (!TerrainMapPackageStore.TrySaveNew(temporary, document, progress, cancellationToken,
				out _, out reason))
				return false;
			long stagedBytes = new FileInfo(temporary).Length;
			if (stagedBytes > TerrainMapPackageStore.MaximumPackageBytes
				|| existingBytes + stagedBytes > MaximumTotalBytes)
			{
				reason = "恢复草稿超过包大小或总容量上限；现有恢复点保持不变。";
				return false;
			}
			progress?.Report(new TerrainMapPackageSaveProgress(TerrainMapPackageSaveStage.ReadyToCommit, 0, 0));
			cancellationToken.ThrowIfCancellationRequested();
			if (File.Exists(destination))
				File.Replace(temporary, destination, destinationBackupFileName: null, ignoreMetadataErrors: true);
			else
				File.Move(temporary, destination);
			reason = string.Empty;
			return true;
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			reason = "地图自动恢复草稿保存已取消；已有恢复点保持不变。";
			return false;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "保存恢复草稿失败；现有草稿保持不变：" + exception.Message;
			return false;
		}
		finally
		{
			try
			{
				if (File.Exists(temporary) && (File.GetAttributes(temporary) & FileAttributes.ReparsePoint) == 0)
					File.Delete(temporary);
			}
			catch (Exception exception) when (IsStorageException(exception))
			{
				// A leftover uniquely-named pending file is ignored by recovery and never replaces a final draft.
			}
		}
	}

	public bool TryRemove(string draftId, out string reason)
	{
		if (!IsSafeDraftId(draftId))
		{
			reason = "恢复草稿身份无效。";
			return false;
		}
		if (!TryEnsureDirectory(out reason))
			return false;
		string path = GetDraftPath(draftId);
		try
		{
			if (!File.Exists(path))
			{
				reason = string.Empty;
				return true;
			}
			if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
			{
				reason = "恢复草稿是重解析点；为保护外部目标而未删除。";
				return false;
			}
			if (!TerrainMapPackageStore.TryLoad(path, out TerrainMapPackage? package, out reason)
				|| package is null || !string.Equals(package.Document.Id, draftId, StringComparison.Ordinal))
			{
				reason = "恢复草稿身份校验失败；文件保留。" + reason;
				return false;
			}
			File.Delete(path);
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "移除已保存恢复草稿失败：" + exception.Message;
			return false;
		}
	}

	private bool TryEnsureDirectory(out string reason)
	{
		try
		{
			Directory.CreateDirectory(_rootDirectory);
			for (DirectoryInfo? current = new(_rootDirectory); current is not null; current = current.Parent)
			{
				if ((current.Attributes & FileAttributes.ReparsePoint) != 0)
				{
					reason = "草稿恢复路径不能经过重解析点；恢复目录未使用。";
					return false;
				}
			}
			FileAttributes attributes = File.GetAttributes(_rootDirectory);
			if ((attributes & FileAttributes.Directory) == 0)
			{
				reason = "草稿恢复路径必须是普通目录。";
				return false;
			}
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "无法创建或验证草稿恢复目录：" + exception.Message;
			return false;
		}
	}

	private string GetDraftPath(string id) => Path.Combine(_rootDirectory,
		id + TerrainMapPackageStore.PackageExtension);

	private static bool IsSafeDraftId(string value)
	{
		if (string.IsNullOrEmpty(value) || value.Length > 96 || !value.StartsWith("map.", StringComparison.Ordinal))
			return false;
		string[] segments = value.Split('.');
		if (segments.Length < 3 || segments[0] != "map")
			return false;
		for (int index = 1; index < segments.Length; index++)
		{
			string segment = segments[index];
			if (segment.Length is < 1 or > 48 || segment[0] is '-' or '_' || segment[^1] is '-' or '_')
				return false;
			foreach (char character in segment)
				if (!(character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_'))
					return false;
		}
		return true;
	}

	private static bool IsStorageException(Exception exception) => exception is IOException
		or UnauthorizedAccessException or ArgumentException or InvalidDataException
		or NotSupportedException or System.Security.SecurityException or OverflowException;
}
