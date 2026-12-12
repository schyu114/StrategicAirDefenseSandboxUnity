using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed class BudgetScenarioAuthoringRecoveryState
{
	public const int CurrentSchemaVersion = 1;

	public int SchemaVersion { get; set; } = CurrentSchemaVersion;
	public string DraftId { get; set; } = string.Empty;
	public bool IsNewPackage { get; set; }
	public BudgetScenarioPackageManifest Manifest { get; set; } = new();
	public BudgetScenarioTemplate Template { get; set; } = new();
	public BudgetScenarioPackageIdentity? SourcePackageIdentity { get; set; }
	public string? PublishedTemplateSnapshot { get; set; }
	public List<string> UndoSnapshots { get; set; } = new();
	public List<string> RedoSnapshots { get; set; } = new();
	public int DocumentRevision { get; set; }
}

internal sealed record RecoveredBudgetScenarioDraft(string DraftId, string ScenarioId,
	string ScenarioName, string SourceVersion, bool IsNewPackage, DateTime LastWriteTimeUtc,
	string FileSha256)
{
	public override string ToString() =>
		$"{ScenarioName} ({ScenarioId}) · {(IsNewPackage ? "新建草稿" : "基于 " + SourceVersion)} · {LastWriteTimeUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}";
}

internal enum BudgetScenarioDraftSaveStage
{
	Snapshotting,
	SerializingPayload,
	HashingPayload,
	SerializingEnvelope,
	VerifyingExistingDraft,
	HashingRecoveryFile,
	WritingStagingFile,
	Committing
}

internal sealed record BudgetScenarioDraftSaveProgress(
	BudgetScenarioDraftSaveStage Stage,
	long CompletedBytes,
	long TotalBytes);

/// <summary>
/// Keeps bounded, editor-only recovery snapshots away from immutable .sasmission packages.
/// Every write is staged and atomically replaced; source package bytes are never modified.
/// </summary>
internal sealed class BudgetScenarioDraftRecoveryStore
{
	public const int MaximumDraftCount = 16;
	public const long MaximumDraftFileBytes = 40L * 1024 * 1024;
	public const long MaximumTotalBytes = 80L * 1024 * 1024;
	private const int CurrentEnvelopeSchemaVersion = 2;
	private const string DraftExtension = ".sasdraft";
	private const string PendingFilePrefix = ".scenario-draft-";
	private const int MaximumDirectoryEntries = MaximumDraftCount * 2;
	private static readonly JsonSerializerOptions SerializerOptions = new() { MaxDepth = 64 };
	private readonly string _rootDirectory;
	private readonly string _storeMutexName;

	private sealed class RecoveryStoreLock : IDisposable
	{
		private readonly Mutex _mutex;

		public RecoveryStoreLock(Mutex mutex) => _mutex = mutex;

		public void Dispose()
		{
			_mutex.ReleaseMutex();
			_mutex.Dispose();
		}
	}

	private sealed class RecoveryEnvelope
	{
		public int SchemaVersion { get; set; } = CurrentEnvelopeSchemaVersion;
		public string DraftId { get; set; } = string.Empty;
		public string ScenarioId { get; set; } = string.Empty;
		public string ScenarioName { get; set; } = string.Empty;
		public string SourceVersion { get; set; } = string.Empty;
		public bool IsNewPackage { get; set; }
		public DateTime SavedAtUtc { get; set; }
		public string PayloadSha256 { get; set; } = string.Empty;
	}

	public BudgetScenarioDraftRecoveryStore(string rootDirectory)
	{
		if (string.IsNullOrWhiteSpace(rootDirectory))
			throw new ArgumentException("关卡恢复草稿目录不能为空。", nameof(rootDirectory));
		_rootDirectory = Path.GetFullPath(rootDirectory);
		_storeMutexName = "Local\\SASScenarioDraft-" + ComputeSha256(
			Encoding.UTF8.GetBytes(_rootDirectory.ToUpperInvariant()));
	}

	public bool TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> drafts,
		out IReadOnlyList<string> warnings)
	{
		var found = new List<RecoveredBudgetScenarioDraft>();
		var skipped = new List<string>();
		if (!TryEnsureDirectory(out string reason))
		{
			drafts = Array.Empty<RecoveredBudgetScenarioDraft>();
			warnings = [reason];
			return false;
		}

		try
		{
			FileInfo[] files = new DirectoryInfo(_rootDirectory).GetFiles("*", SearchOption.TopDirectoryOnly);
			if (files.Length > MaximumDirectoryEntries)
			{
				drafts = Array.Empty<RecoveredBudgetScenarioDraft>();
				warnings = [$"恢复目录含 {files.Length} 个文件，超过安全检查上限 {MaximumDirectoryEntries}；未改动任何内容。"];
				return false;
			}

			FileInfo[] recoveryFiles = files.Where(file => string.Equals(file.Extension,
				DraftExtension, StringComparison.OrdinalIgnoreCase)).ToArray();
			FileInfo[] finalFiles = recoveryFiles.Where(file =>
				!file.Name.StartsWith(PendingFilePrefix, StringComparison.Ordinal)).ToArray();
			if (finalFiles.Length > MaximumDraftCount)
			{
				drafts = Array.Empty<RecoveredBudgetScenarioDraft>();
				warnings = [$"恢复目录含 {finalFiles.Length} 份关卡草稿，超过上限 {MaximumDraftCount}；未自动删除任何内容。"];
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
					drafts = Array.Empty<RecoveredBudgetScenarioDraft>();
					warnings = [$"恢复草稿总量超过 {MaximumTotalBytes / (1024 * 1024)} MiB；未删除任何文件。"];
					return false;
				}
				if (file.Name.StartsWith(PendingFilePrefix, StringComparison.Ordinal))
				{
					skipped.Add($"发现未完成的临时恢复文件 {file.Name}；未自动删除。");
					continue;
				}
				if (!TryReadRecoveryFile(file.FullName, out BudgetScenarioAuthoringRecoveryState? snapshot,
					out string fileSha256, out string loadReason) || snapshot is null)
				{
					skipped.Add($"{file.Name}：{loadReason}");
					continue;
				}
				if (!string.Equals(file.Name, GetDraftFileName(snapshot.DraftId), StringComparison.OrdinalIgnoreCase))
				{
					skipped.Add($"{file.Name} 与草稿稳定ID不匹配。");
					continue;
				}
				found.Add(new RecoveredBudgetScenarioDraft(snapshot.DraftId, snapshot.Manifest.Id,
					snapshot.Template.Rules.ScenarioName,
					snapshot.SourcePackageIdentity?.Version ?? string.Empty,
					snapshot.IsNewPackage, file.LastWriteTimeUtc, fileSha256));
			}
			drafts = found.AsReadOnly();
			warnings = skipped.AsReadOnly();
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			drafts = Array.Empty<RecoveredBudgetScenarioDraft>();
			warnings = [$"读取关卡恢复目录失败：{exception.Message}"];
			return false;
		}
	}

	public bool TrySave(BudgetScenarioAuthoringSession session, out string reason) =>
		TrySave(session, progress: null, cancellationToken: CancellationToken.None, out reason);

	public bool TrySave(BudgetScenarioAuthoringSession session,
		IProgress<BudgetScenarioDraftSaveProgress>? progress, CancellationToken cancellationToken,
		out string reason)
	{
		if (cancellationToken.IsCancellationRequested)
		{
			reason = "关卡自动恢复草稿保存已取消；已有恢复点保持不变。";
			return false;
		}
		if (session is null)
		{
			reason = "没有打开可保存的关卡草稿。";
			return false;
		}
		progress?.Report(new BudgetScenarioDraftSaveProgress(BudgetScenarioDraftSaveStage.Snapshotting, 0, 0));
		if (!session.TryCreateRecoverySnapshot(
			out BudgetScenarioAuthoringRecoveryState? snapshot, out reason) || snapshot is null)
			return false;
		if (cancellationToken.IsCancellationRequested)
		{
			reason = "关卡自动恢复草稿保存已取消；已有恢复点保持不变。";
			return false;
		}
		if (!TryEnsureDirectory(out reason))
			return false;

		byte[] payloadBytes;
		byte[] bytes;
		string destination = GetDraftPath(snapshot.DraftId);
		string temporary = Path.Combine(_rootDirectory,
			PendingFilePrefix + Guid.NewGuid().ToString("N") + DraftExtension);
		try
		{
			using RecoveryStoreLock storeLock = AcquireStoreLock(cancellationToken);
			cancellationToken.ThrowIfCancellationRequested();
			progress?.Report(new BudgetScenarioDraftSaveProgress(BudgetScenarioDraftSaveStage.SerializingPayload, 0, 0));
			payloadBytes = JsonSerializer.SerializeToUtf8Bytes(snapshot, SerializerOptions);
			cancellationToken.ThrowIfCancellationRequested();
			string payloadSha256 = ComputeSha256(payloadBytes, cancellationToken, progress,
				BudgetScenarioDraftSaveStage.HashingPayload);
			progress?.Report(new BudgetScenarioDraftSaveProgress(
				BudgetScenarioDraftSaveStage.SerializingEnvelope, 0, 0));
			int base64Length = checked((payloadBytes.Length / 3 + (payloadBytes.Length % 3 == 0 ? 0 : 1)) * 4);
			var envelopeBuffer = new System.Buffers.ArrayBufferWriter<byte>(checked(base64Length + 512));
			using (var writer = new Utf8JsonWriter(envelopeBuffer, new JsonWriterOptions { MaxDepth = 64 }))
			{
				writer.WriteStartObject();
				writer.WriteNumber(nameof(RecoveryEnvelope.SchemaVersion), CurrentEnvelopeSchemaVersion);
				writer.WriteString(nameof(RecoveryEnvelope.DraftId), snapshot.DraftId);
				writer.WriteString(nameof(RecoveryEnvelope.ScenarioId), snapshot.Manifest.Id);
				writer.WriteString(nameof(RecoveryEnvelope.ScenarioName), snapshot.Template.Rules.ScenarioName);
				writer.WriteString(nameof(RecoveryEnvelope.SourceVersion), snapshot.SourcePackageIdentity?.Version ?? string.Empty);
				writer.WriteBoolean(nameof(RecoveryEnvelope.IsNewPackage), snapshot.IsNewPackage);
				writer.WriteString(nameof(RecoveryEnvelope.SavedAtUtc), DateTime.UtcNow);
				writer.WriteString(nameof(RecoveryEnvelope.PayloadSha256), payloadSha256);
				writer.WriteBase64String("PayloadBase64", payloadBytes);
				writer.WriteEndObject();
				writer.Flush();
			}
			bytes = envelopeBuffer.WrittenSpan.ToArray();
			cancellationToken.ThrowIfCancellationRequested();
			if (bytes.Length <= 0 || (long)bytes.Length > MaximumDraftFileBytes)
			{
				reason = $"关卡自动恢复文件超过 {MaximumDraftFileBytes / (1024 * 1024)} MiB 单文件上限；已有恢复点保持不变。";
				return false;
			}

			FileInfo[] currentFiles = new DirectoryInfo(_rootDirectory).GetFiles("*", SearchOption.TopDirectoryOnly);
			if (currentFiles.Length > MaximumDirectoryEntries)
			{
				reason = "恢复目录含过多未识别文件；没有覆盖或删除任何内容。";
				return false;
			}
			FileInfo[] recoveryFiles = currentFiles.Where(file => string.Equals(file.Extension,
				DraftExtension, StringComparison.OrdinalIgnoreCase)).ToArray();
			int finalDraftCount = recoveryFiles.Count(file =>
				!file.Name.StartsWith(PendingFilePrefix, StringComparison.Ordinal));
			bool destinationExists = false;
			long existingBytes = 0;
			foreach (FileInfo file in recoveryFiles)
			{
				cancellationToken.ThrowIfCancellationRequested();
				if ((file.Attributes & FileAttributes.ReparsePoint) != 0)
				{
					reason = $"恢复目录中的 {file.Name} 是重解析点；为保护外部目标而未写入。";
					return false;
				}
				if (string.Equals(file.FullName, destination, StringComparison.OrdinalIgnoreCase))
				{
					destinationExists = true;
					progress?.Report(new BudgetScenarioDraftSaveProgress(
						BudgetScenarioDraftSaveStage.VerifyingExistingDraft, 0, 0));
					bool previousRead = TryReadRecoveryFile(file.FullName, progress, cancellationToken,
						out BudgetScenarioAuthoringRecoveryState? previous,
						out string existingFileSha256, out string existingReason);
					if (cancellationToken.IsCancellationRequested)
						throw new OperationCanceledException(cancellationToken);
					if (!previousRead
						|| previous is null
						|| !string.Equals(previous.DraftId, snapshot.DraftId, StringComparison.Ordinal)
						|| !string.Equals(session.RecoveryFileSha256, existingFileSha256, StringComparison.Ordinal))
					{
						reason = "该恢复草稿已改变或不是当前会话版本；为避免覆盖更新内容，未保存。" + existingReason;
						return false;
					}
					continue;
				}
				existingBytes = checked(existingBytes + file.Length);
			}

			if (destinationExists != (session.RecoveryFileSha256 is not null))
			{
				reason = destinationExists
					? "恢复草稿身份已被占用；为避免覆盖其他文档，未保存。"
					: "此会话的恢复文件已被移除；为尊重该更改，自动保存未重建它。";
				return false;
			}
			if (!destinationExists && finalDraftCount >= MaximumDraftCount)
			{
				reason = $"恢复草稿已达 {MaximumDraftCount} 份上限；请先手动移除旧草稿。未自动删除任何内容。";
				return false;
			}
			if (existingBytes + bytes.Length > MaximumTotalBytes)
			{
				reason = $"恢复草稿总量将超过 {MaximumTotalBytes / (1024 * 1024)} MiB；现有恢复点保持不变。";
				return false;
			}

			string recoveryFileSha256 = ComputeSha256(bytes, cancellationToken, progress,
				BudgetScenarioDraftSaveStage.HashingRecoveryFile);
			cancellationToken.ThrowIfCancellationRequested();

			using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				const int chunkBytes = 64 * 1024;
				progress?.Report(new BudgetScenarioDraftSaveProgress(
					BudgetScenarioDraftSaveStage.WritingStagingFile, 0, bytes.Length));
				for (int offset = 0; offset < bytes.Length; offset += chunkBytes)
				{
					cancellationToken.ThrowIfCancellationRequested();
					int count = Math.Min(chunkBytes, bytes.Length - offset);
					stream.Write(bytes, offset, count);
					if (offset + count == bytes.Length || (offset + count) % (512 * 1024) == 0)
						progress?.Report(new BudgetScenarioDraftSaveProgress(
							BudgetScenarioDraftSaveStage.WritingStagingFile, offset + count, bytes.Length));
				}
				stream.Flush(flushToDisk: true);
			}
			progress?.Report(new BudgetScenarioDraftSaveProgress(BudgetScenarioDraftSaveStage.Committing, 0, 0));
			cancellationToken.ThrowIfCancellationRequested();
			if (destinationExists)
				File.Replace(temporary, destination, destinationBackupFileName: null, ignoreMetadataErrors: true);
			else
				File.Move(temporary, destination);
			session.MarkRecoverySaved(recoveryFileSha256);
			reason = string.Empty;
			return true;
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			reason = "关卡自动恢复草稿保存已取消；已有恢复点保持不变。";
			return false;
		}
		catch (Exception exception) when (IsStorageException(exception) || exception is JsonException)
		{
			reason = "保存关卡自动恢复草稿失败；已有恢复点保持不变：" + exception.Message;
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
				// The unique pending file is ignored by recovery and never replaces a final draft.
			}
		}
	}

	public bool TryLoad(string draftId, string? scenarioRoot, SimulationContentCatalog? catalog,
		TerrainMapLibrary? mapLibrary, out BudgetScenarioAuthoringSession? session, out string reason)
	{
		session = null;
		if (!IsSafeDraftId(draftId))
		{
			reason = "恢复草稿ID无效。";
			return false;
		}
		if (!TryEnsureDirectory(out reason))
			return false;
		string path = GetDraftPath(draftId);
		if (!File.Exists(path))
		{
			reason = "所选恢复草稿已不存在。";
			return false;
		}
		try
		{
			if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
			{
				reason = "恢复草稿是重解析点；为保护外部目标而拒绝读取。";
				return false;
			}
			if (!TryReadRecoveryFile(path, out BudgetScenarioAuthoringRecoveryState? snapshot,
				out string fileSha256, out reason) || snapshot is null)
				return false;
			if (!string.Equals(snapshot.DraftId, draftId, StringComparison.Ordinal))
			{
				reason = "恢复草稿文件名与内部身份不匹配。";
				return false;
			}
			return BudgetScenarioAuthoringSession.TryRestoreRecoverySnapshot(snapshot, scenarioRoot,
				catalog, mapLibrary, fileSha256, out session, out reason);
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "读取关卡恢复草稿失败：" + exception.Message;
			return false;
		}
	}

	public bool TryRemove(string draftId, string? expectedFileSha256, out string reason)
	{
		if (!IsSafeDraftId(draftId))
		{
			reason = "恢复草稿ID无效。";
			return false;
		}
		if (!TryEnsureDirectory(out reason))
			return false;
		string path = GetDraftPath(draftId);
		try
		{
			using RecoveryStoreLock storeLock = AcquireStoreLock();
			if (!File.Exists(path))
			{
				reason = string.Empty;
				return true;
			}
			if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
			{
				reason = "恢复草稿是重解析点；为保护外部目标而拒绝删除。";
				return false;
			}
			if (!TryReadRecoveryFile(path, out BudgetScenarioAuthoringRecoveryState? snapshot,
				out string existingSha256, out reason) || snapshot is null
				|| !string.Equals(snapshot.DraftId, draftId, StringComparison.Ordinal))
			{
				reason = "恢复草稿身份校验失败；文件保留。" + reason;
				return false;
			}
			if (!string.Equals(existingSha256, expectedFileSha256, StringComparison.Ordinal))
			{
				reason = "恢复草稿已被其他会话更新；为保护较新版本，未删除。";
				return false;
			}
			File.Delete(path);
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "移除关卡恢复草稿失败；文件保留：" + exception.Message;
			return false;
		}
	}

	private static bool TryReadPayloadBytes(byte[] envelopeBytes, int schemaVersion,
		out byte[]? payloadBytes, out string reason)
	{
		payloadBytes = null;
		string propertyName = schemaVersion == 1 ? "PayloadJson" : "PayloadBase64";
		var reader = new Utf8JsonReader(envelopeBytes, new JsonReaderOptions { MaxDepth = 64 });
		while (reader.Read())
		{
			if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 1
				|| !reader.ValueTextEquals(propertyName))
				continue;
			if (!reader.Read() || reader.TokenType != JsonTokenType.String)
				break;
			try
			{
				payloadBytes = schemaVersion == 1
					? Encoding.UTF8.GetBytes(reader.GetString() ?? string.Empty)
					: reader.GetBytesFromBase64();
			}
			catch (FormatException)
			{
				reason = "恢复草稿的Base64内容无效。";
				return false;
			}
			if (payloadBytes.Length == 0)
			{
				payloadBytes = null;
				reason = "恢复草稿内容为空。";
				return false;
			}
			reason = string.Empty;
			return true;
		}
		reason = schemaVersion == 1
			? "旧版恢复草稿缺少PayloadJson。"
			: "恢复草稿缺少PayloadBase64。";
		return false;
	}

	private bool TryReadRecoveryFile(string path, out BudgetScenarioAuthoringRecoveryState? snapshot,
		out string fileSha256, out string reason) =>
		TryReadRecoveryFile(path, progress: null, CancellationToken.None, out snapshot, out fileSha256, out reason);

	private bool TryReadRecoveryFile(string path, IProgress<BudgetScenarioDraftSaveProgress>? progress,
		CancellationToken cancellationToken, out BudgetScenarioAuthoringRecoveryState? snapshot,
		out string fileSha256, out string reason)
	{
		snapshot = null;
		fileSha256 = string.Empty;
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			FileInfo info = new(path);
			if (info.Length is <= 0 or > MaximumDraftFileBytes)
			{
				reason = "恢复草稿大小超过限制。";
				return false;
			}
			byte[] bytes = ReadRecoveryFileBytes(path, checked((int)info.Length), progress, cancellationToken);
			cancellationToken.ThrowIfCancellationRequested();
			RecoveryEnvelope? envelope = JsonSerializer.Deserialize<RecoveryEnvelope>(bytes, SerializerOptions);
			cancellationToken.ThrowIfCancellationRequested();
			if (envelope is null || envelope.SchemaVersion is not (1 or CurrentEnvelopeSchemaVersion)
				|| !IsSafeDraftId(envelope.DraftId)
				|| envelope.SavedAtUtc == default)
			{
				reason = "恢复草稿信封结构或版本无效。";
				return false;
			}
			if (!TryReadPayloadBytes(bytes, envelope.SchemaVersion, out byte[]? payloadBytes, out reason)
				|| payloadBytes is null)
				return false;
			string payloadSha256 = ComputeSha256(payloadBytes, cancellationToken, progress,
				BudgetScenarioDraftSaveStage.HashingPayload);
			if (!string.Equals(payloadSha256, envelope.PayloadSha256, StringComparison.OrdinalIgnoreCase))
			{
				reason = "恢复草稿内容指纹不匹配。";
				return false;
			}
			snapshot = JsonSerializer.Deserialize<BudgetScenarioAuthoringRecoveryState>(payloadBytes, SerializerOptions);
			cancellationToken.ThrowIfCancellationRequested();
			if (snapshot is null || snapshot.SchemaVersion != BudgetScenarioAuthoringRecoveryState.CurrentSchemaVersion
				|| !string.Equals(snapshot.DraftId, envelope.DraftId, StringComparison.Ordinal)
				|| !string.Equals(snapshot.Manifest?.Id, envelope.ScenarioId, StringComparison.Ordinal)
				|| !string.Equals(snapshot.Template?.Rules?.ScenarioId, envelope.ScenarioId, StringComparison.Ordinal)
				|| !string.Equals(snapshot.Template?.Rules?.ScenarioName, envelope.ScenarioName, StringComparison.Ordinal)
				|| snapshot.IsNewPackage != envelope.IsNewPackage
				|| !string.Equals(snapshot.SourcePackageIdentity?.Version ?? string.Empty,
					envelope.SourceVersion, StringComparison.Ordinal))
			{
				reason = "恢复草稿信封与场景文档身份不一致。";
				snapshot = null;
				return false;
			}
			fileSha256 = ComputeSha256(bytes, cancellationToken, progress,
				BudgetScenarioDraftSaveStage.HashingRecoveryFile);
			reason = string.Empty;
			return true;
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			reason = "读取恢复草稿已取消。";
			snapshot = null;
			fileSha256 = string.Empty;
			return false;
		}
		catch (Exception exception) when (IsStorageException(exception) || exception is JsonException)
		{
			reason = "无法读取恢复草稿：" + exception.Message;
			snapshot = null;
			fileSha256 = string.Empty;
			return false;
		}
	}

	private static byte[] ReadRecoveryFileBytes(string path, int expectedBytes,
		IProgress<BudgetScenarioDraftSaveProgress>? progress, CancellationToken cancellationToken)
	{
		var bytes = new byte[expectedBytes];
		const int chunkBytes = 64 * 1024;
		progress?.Report(new BudgetScenarioDraftSaveProgress(
			BudgetScenarioDraftSaveStage.VerifyingExistingDraft, 0, expectedBytes));
		using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		int offset = 0;
		while (offset < bytes.Length)
		{
			cancellationToken.ThrowIfCancellationRequested();
			int requested = Math.Min(chunkBytes, bytes.Length - offset);
			int read = stream.Read(bytes, offset, requested);
			if (read == 0)
				throw new IOException("恢复草稿在校验读取期间意外结束。");
			offset += read;
			if (offset == bytes.Length || offset % (512 * 1024) == 0)
				progress?.Report(new BudgetScenarioDraftSaveProgress(
					BudgetScenarioDraftSaveStage.VerifyingExistingDraft, offset, expectedBytes));
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (stream.ReadByte() != -1)
			throw new IOException("恢复草稿在校验读取期间超过声明大小。");
		return bytes;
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
					reason = "关卡恢复路径不能经过重解析点；恢复目录未使用。";
					return false;
				}
			}
			if ((File.GetAttributes(_rootDirectory) & FileAttributes.Directory) == 0)
			{
				reason = "关卡恢复路径必须是普通目录。";
				return false;
			}
			reason = string.Empty;
			return true;
		}
		catch (Exception exception) when (IsStorageException(exception))
		{
			reason = "无法创建或验证关卡恢复目录：" + exception.Message;
			return false;
		}
	}

	private RecoveryStoreLock AcquireStoreLock(CancellationToken cancellationToken = default)
	{
		var mutex = new Mutex(false, _storeMutexName);
		try
		{
			try
			{
				DateTime waitStartedUtc = DateTime.UtcNow;
				while (!mutex.WaitOne(TimeSpan.FromMilliseconds(100)))
				{
					cancellationToken.ThrowIfCancellationRequested();
					if (DateTime.UtcNow - waitStartedUtc >= TimeSpan.FromSeconds(10))
						throw new IOException("关卡恢复目录正由另一个编辑器实例写入；本次操作未改动现有草稿。");
				}
			}
			catch (AbandonedMutexException)
			{
				// The previous editor exited while holding the process-wide revision lock.
				// The mutex is now owned by this caller; file integrity checks still run below.
			}
			return new RecoveryStoreLock(mutex);
		}
		catch
		{
			mutex.Dispose();
			throw;
		}
	}

	private string GetDraftPath(string draftId) => Path.Combine(_rootDirectory, GetDraftFileName(draftId));

	private static string GetDraftFileName(string draftId) => "scenario-draft-" + draftId + DraftExtension;

	private static bool IsSafeDraftId(string? value) =>
		!string.IsNullOrWhiteSpace(value) && Guid.TryParseExact(value, "N", out _);

	private static string ComputeSha256(byte[] bytes) =>
		Convert.ToHexString(SHA256.HashData(bytes));

	private static string ComputeSha256(byte[] bytes, CancellationToken cancellationToken,
		IProgress<BudgetScenarioDraftSaveProgress>? progress, BudgetScenarioDraftSaveStage stage)
	{
		using var sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		const int chunkBytes = 64 * 1024;
		const int reportEveryBytes = 512 * 1024;
		long lastReportedBytes = 0;
		progress?.Report(new BudgetScenarioDraftSaveProgress(stage, 0, bytes.Length));
		for (int offset = 0; offset < bytes.Length; offset += chunkBytes)
		{
			cancellationToken.ThrowIfCancellationRequested();
			int count = Math.Min(chunkBytes, bytes.Length - offset);
			sha256.AppendData(bytes, offset, count);
			int completed = offset + count;
			if (completed == bytes.Length || completed - lastReportedBytes >= reportEveryBytes)
			{
				progress?.Report(new BudgetScenarioDraftSaveProgress(stage, completed, bytes.Length));
				lastReportedBytes = completed;
			}
		}
		cancellationToken.ThrowIfCancellationRequested();
		return Convert.ToHexString(sha256.GetHashAndReset());
	}

	private static bool IsStorageException(Exception exception) => exception is IOException
		or UnauthorizedAccessException or ArgumentException or InvalidDataException or NotSupportedException
		or System.Security.SecurityException or OverflowException;
}

internal sealed class BudgetScenarioDraftRecoveryDialog : Form
{
	private readonly BudgetScenarioDraftRecoveryStore _store;
	private readonly string? _protectedDraftId;
	private readonly ListBox _drafts = new() { Dock = DockStyle.Fill };
	private readonly Label _status = new() { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
	private readonly Button _restore = new() { Text = "恢复所选草稿", AutoSize = true, Enabled = false };
	private readonly Button _remove = new() { Text = "手动移除草稿…", AutoSize = true, Enabled = false };

	public RecoveredBudgetScenarioDraft? SelectedDraft { get; private set; }
	internal IReadOnlyList<RecoveredBudgetScenarioDraft> DraftsForSelfTest =>
		_drafts.Items.OfType<RecoveredBudgetScenarioDraft>().ToArray();

	public BudgetScenarioDraftRecoveryDialog(BudgetScenarioDraftRecoveryStore store, string? protectedDraftId = null)
	{
		_store = store;
		_protectedDraftId = protectedDraftId;
		Text = "关卡自动恢复草稿";
		StartPosition = FormStartPosition.CenterParent;
		MinimumSize = new Size(720, 380);
		Size = new Size(840, 500);
		var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(10) };
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.Controls.Add(new Label
		{
			Text = "恢复只载入到独立作者草稿，不会覆盖已发布关卡包或运行中的战局。当前打开的草稿不能从此列表移除；切换/关闭时会单独确认。",
			AutoSize = true,
			Dock = DockStyle.Fill,
			Padding = new Padding(2, 2, 2, 8)
		}, 0, 0);
		root.Controls.Add(_drafts, 0, 1);
		var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
		actions.Controls.Add(_restore);
		actions.Controls.Add(_remove);
		var cancel = new Button { Text = "取消", AutoSize = true, DialogResult = DialogResult.Cancel };
		actions.Controls.Add(cancel);
		root.Controls.Add(actions, 0, 2);
		Controls.Add(root);
		Controls.Add(_status);
		AcceptButton = _restore;
		CancelButton = cancel;
		_drafts.SelectedIndexChanged += (_, _) =>
		{
			_restore.Enabled = _drafts.SelectedItem is RecoveredBudgetScenarioDraft;
			_remove.Enabled = _drafts.SelectedItem is RecoveredBudgetScenarioDraft selected
				&& !string.Equals(selected.DraftId, _protectedDraftId, StringComparison.Ordinal);
		};
		_restore.Click += (_, _) =>
		{
			SelectedDraft = _drafts.SelectedItem as RecoveredBudgetScenarioDraft;
			if (SelectedDraft is not null)
				DialogResult = DialogResult.OK;
		};
		_remove.Click += (_, _) => RemoveSelectedDraft();
		ReloadDrafts();
	}

	private void ReloadDrafts()
	{
		_drafts.Items.Clear();
		if (!_store.TryList(out IReadOnlyList<RecoveredBudgetScenarioDraft> drafts,
			out IReadOnlyList<string> warnings))
		{
			_status.Text = string.Join(" ", warnings);
			return;
		}
		foreach (RecoveredBudgetScenarioDraft draft in drafts)
			_drafts.Items.Add(draft);
		_status.Text = drafts.Count == 0 ? "没有可恢复的关卡草稿。" : $"找到 {drafts.Count} 份草稿。";
		if (warnings.Count > 0)
			_status.Text += " " + string.Join(" ", warnings);
	}

	private void RemoveSelectedDraft()
	{
		if (_drafts.SelectedItem is not RecoveredBudgetScenarioDraft draft
			|| string.Equals(draft.DraftId, _protectedDraftId, StringComparison.Ordinal)
			|| MessageBox.Show(this, $"手动移除恢复草稿“{draft.ScenarioName}”（{draft.ScenarioId}）？正式关卡包不会受影响。",
				"确认移除恢复草稿", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button2) != DialogResult.Yes)
			return;
		if (!_store.TryRemove(draft.DraftId, draft.FileSha256, out string reason))
		{
			_status.Text = "恢复草稿仍保留：" + reason;
			return;
		}
		ReloadDrafts();
	}
}
