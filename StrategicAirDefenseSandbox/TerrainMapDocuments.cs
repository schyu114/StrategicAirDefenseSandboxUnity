using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// Immutable authoring/persistence model shared by the independent editor and runtime.
/// Elevation samples are signed, little-endian metres in row-major order from the southwest
/// corner (x east, y north); simulation consumers receive a TerrainProfile view over the
/// same validated grid rather than a second terrain store.
/// </summary>
public sealed class TerrainMapDocument
{
    public const int CurrentSchemaVersion = 1;
    public const int MaximumGridDimension = 4096;
    public const int MaximumGridSamples = 16_777_216;
    public const int MaximumTerrainFeatures = 128;
    public const int MaximumWeatherFeatures = 64;

    private readonly short[] _elevationMeters;
    private readonly IReadOnlyList<TerrainTemplate> _terrainFeatures;
    private readonly IReadOnlyList<WeatherTemplate> _weatherFeatures;

    public TerrainMapDocument(
        string id,
        string version,
        string name,
        string description,
        string attribution,
        double mapWidthKm,
        double mapHeightKm,
        int gridWidth,
        int gridHeight,
        IEnumerable<short> elevationMeters,
        TerrainMapFrame? mapFrame = null,
        TerrainSourceProjection sourceProjection = TerrainSourceProjection.Unknown,
        TerrainGeographicBounds? sourceBounds = null,
        IEnumerable<TerrainTemplate>? terrainFeatures = null,
        IEnumerable<WeatherTemplate>? weatherFeatures = null)
        : this(id, version, name, description, attribution, mapWidthKm, mapHeightKm, gridWidth, gridHeight,
            elevationMeters, mapFrame, sourceProjection, sourceBounds, terrainFeatures, weatherFeatures, takeOwnership: false)
    {
    }

    private TerrainMapDocument(
        string id,
        string version,
        string name,
        string description,
        string attribution,
        double mapWidthKm,
        double mapHeightKm,
        int gridWidth,
        int gridHeight,
        IEnumerable<short>? elevationMeters,
        TerrainMapFrame? mapFrame,
        TerrainSourceProjection sourceProjection,
        TerrainGeographicBounds? sourceBounds,
        IEnumerable<TerrainTemplate>? terrainFeatures,
        IEnumerable<WeatherTemplate>? weatherFeatures,
        bool takeOwnership,
        CancellationToken validationCancellationToken = default,
        Action<long, long>? elevationProgress = null)
    {
        Id = id ?? string.Empty;
        Version = version ?? string.Empty;
        Name = name ?? string.Empty;
        Description = description ?? string.Empty;
        Attribution = attribution ?? string.Empty;
        MapWidthKm = mapWidthKm;
        MapHeightKm = mapHeightKm;
        GridWidth = gridWidth;
        GridHeight = gridHeight;
        _elevationMeters = takeOwnership && elevationMeters is short[] ownedGrid
            ? ownedGrid
            : elevationMeters?.ToArray() ?? Array.Empty<short>();
        MapFrame = mapFrame;
        SourceProjection = sourceProjection;
        SourceBounds = sourceBounds;
        TerrainTemplate[] terrain = terrainFeatures?.ToArray() ?? Array.Empty<TerrainTemplate>();
        WeatherTemplate[] weather = weatherFeatures?.ToArray() ?? Array.Empty<WeatherTemplate>();
        _terrainFeatures = Array.AsReadOnly(terrain);
        _weatherFeatures = Array.AsReadOnly(weather);

        if (!TryValidate(out string reason, validationCancellationToken, elevationProgress))
            throw new ArgumentException(reason, nameof(elevationMeters));
    }

    public string Id { get; }
    public string Version { get; }
    public string Name { get; }
    public string Description { get; }
    public string Attribution { get; }
    public double MapWidthKm { get; }
    public double MapHeightKm { get; }
    public int GridWidth { get; }
    public int GridHeight { get; }
    public TerrainMapFrame? MapFrame { get; }
    public TerrainSourceProjection SourceProjection { get; }
    public TerrainGeographicBounds? SourceBounds { get; }
    public IReadOnlyList<TerrainTemplate> TerrainFeatures => _terrainFeatures;
    public IReadOnlyList<WeatherTemplate> WeatherFeatures => _weatherFeatures;

    public short GetElevationMeters(int x, int y)
    {
        if ((uint)x >= (uint)GridWidth || (uint)y >= (uint)GridHeight)
            throw new ArgumentOutOfRangeException(nameof(x), "Height-grid coordinates are outside the map.");
        return _elevationMeters[y * GridWidth + x];
    }

    /// <summary>Returns an isolated copy for external exporters; callers cannot mutate this document.</summary>
    public short[] CopyElevationGridMeters() => (short[])_elevationMeters.Clone();

    internal ReadOnlySpan<short> ElevationGrid => _elevationMeters;

    internal static TerrainMapDocument FromOwnedGrid(string id, string version, string name, string description,
        string attribution, double mapWidthKm, double mapHeightKm, int gridWidth, int gridHeight,
        short[] elevationMeters, TerrainMapFrame? mapFrame, TerrainSourceProjection sourceProjection,
        TerrainGeographicBounds? sourceBounds, IEnumerable<TerrainTemplate>? terrainFeatures,
        IEnumerable<WeatherTemplate>? weatherFeatures, CancellationToken validationCancellationToken = default,
        Action<long, long>? elevationProgress = null) => new(
            id, version, name, description, attribution, mapWidthKm, mapHeightKm, gridWidth, gridHeight,
            elevationMeters, mapFrame, sourceProjection, sourceBounds, terrainFeatures, weatherFeatures,
            takeOwnership: true, validationCancellationToken: validationCancellationToken,
            elevationProgress: elevationProgress);

    public static bool TryCreateValidated(string id, string version, string name, string description,
        string attribution, double mapWidthKm, double mapHeightKm, int gridWidth, int gridHeight,
        IEnumerable<short> elevationMeters, TerrainMapFrame? mapFrame,
        TerrainSourceProjection sourceProjection, TerrainGeographicBounds? sourceBounds,
        IEnumerable<TerrainTemplate>? terrainFeatures, IEnumerable<WeatherTemplate>? weatherFeatures,
        CancellationToken cancellationToken, Action<long, long>? snapshotProgress,
        Action<long, long>? elevationProgress,
        out TerrainMapDocument? document, out string reason)
    {
        document = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            long sampleCount = (long)gridWidth * gridHeight;
            if (gridWidth is < 2 or > MaximumGridDimension || gridHeight is < 2 or > MaximumGridDimension
                || sampleCount > MaximumGridSamples || sampleCount > int.MaxValue)
            {
                reason = "高程网格尺寸无效或超过安全上限。";
                return false;
            }
            if (!TryCopyElevationGrid(elevationMeters, (int)sampleCount, cancellationToken,
                snapshotProgress, out short[] ownedGrid, out reason))
                return false;
            document = new TerrainMapDocument(id, version, name, description, attribution,
                mapWidthKm, mapHeightKm, gridWidth, gridHeight, ownedGrid, mapFrame,
                sourceProjection, sourceBounds, terrainFeatures, weatherFeatures, takeOwnership: true,
                validationCancellationToken: cancellationToken, elevationProgress: elevationProgress);
            reason = string.Empty;
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            document = null;
            reason = "地图文档创建已取消。";
            return false;
        }
        catch (ArgumentException exception)
        {
            document = null;
            reason = "地图文档未通过 Core 校验：" + exception.Message;
            return false;
        }
    }

    private static bool TryCopyElevationGrid(IEnumerable<short> elevationMeters, int expectedSamples,
        CancellationToken cancellationToken, Action<long, long>? progress,
        out short[] ownedGrid, out string reason)
    {
        ownedGrid = Array.Empty<short>();
        if (elevationMeters is null)
        {
            reason = "高程网格为空。";
            return false;
        }
        if (elevationMeters is short[] arraySource && arraySource.Length != expectedSamples)
        {
            reason = "高程网格尺寸与样本数量不匹配。";
            return false;
        }

        var copy = new short[expectedSamples];
        const int samplesPerChunk = 32_768;
        const int samplesPerReport = 262_144;
        long totalBytes = (long)expectedSamples * sizeof(short);
        progress?.Invoke(0, totalBytes);

        if (elevationMeters is short[] source)
        {
            for (int start = 0; start < expectedSamples; start += samplesPerChunk)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(samplesPerChunk, expectedSamples - start);
                Array.Copy(source, start, copy, start, count);
                int completed = start + count;
                if (completed == expectedSamples || completed % samplesPerReport == 0)
                    progress?.Invoke((long)completed * sizeof(short), totalBytes);
            }
        }
        else
        {
            using IEnumerator<short> enumerator = elevationMeters.GetEnumerator();
            for (int index = 0; index < expectedSamples; index++)
            {
                if (index % samplesPerChunk == 0)
                    cancellationToken.ThrowIfCancellationRequested();
                if (!enumerator.MoveNext())
                {
                    reason = "高程网格尺寸与样本数量不匹配。";
                    return false;
                }
                copy[index] = enumerator.Current;
                int completed = index + 1;
                if (completed == expectedSamples || completed % samplesPerReport == 0)
                    progress?.Invoke((long)completed * sizeof(short), totalBytes);
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (enumerator.MoveNext())
            {
                reason = "高程网格尺寸与样本数量不匹配。";
                return false;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        ownedGrid = copy;
        reason = string.Empty;
        return true;
    }

    public TerrainProfile CreateTerrainProfile() => new(
        Id, Name, Attribution, GridWidth, GridHeight, _elevationMeters,
        MapFrame, SourceProjection, SourceBounds);

    public BattlefieldPreset CreateBattlefieldPreset() => new(
        Id, Name, MapWidthKm, MapHeightKm, Description,
        _terrainFeatures, _weatherFeatures, Id);

    public bool TryValidate(out string reason) => TryValidate(out reason, CancellationToken.None, null);

    internal bool TryValidate(out string reason, CancellationToken cancellationToken,
        Action<long, long>? elevationProgress)
    {
        if (!TerrainMapDocumentRules.IsValidStableId(Id))
            return Fail("地图 ID 必须为稳定、小写的 map.<命名空间>.<标识> 形式。", out reason);
        if (!TerrainMapDocumentRules.IsSemanticVersion(Version))
            return Fail("地图版本必须是完整的语义版本号，例如 1.0.0。", out reason);
        if (!TerrainMapDocumentRules.IsBoundedText(Name, 128, allowEmpty: false)
            || !TerrainMapDocumentRules.IsBoundedText(Description, 4096, allowEmpty: true)
            || !TerrainMapDocumentRules.IsBoundedText(Attribution, 2048, allowEmpty: false))
            return Fail("地图名称、说明或数据来源字段无效或超出长度限制。", out reason);
        if (!double.IsFinite(MapWidthKm) || MapWidthKm <= 0.0 || MapWidthKm > SimulationWorld.MaximumMapWidthKm
            || !double.IsFinite(MapHeightKm) || MapHeightKm <= 0.0 || MapHeightKm > SimulationWorld.MaximumMapHeightKm)
            return Fail("地图宽高必须为正数，且不得超过现有仿真战场边界。", out reason);
        if (GridWidth is < 2 or > MaximumGridDimension || GridHeight is < 2 or > MaximumGridDimension
            || (long)GridWidth * GridHeight > MaximumGridSamples
            || _elevationMeters.Length != (long)GridWidth * GridHeight)
            return Fail("高程网格尺寸无效或超过安全上限。", out reason);
        if (MapFrame is not null
            && (Math.Abs(MapFrame.WidthKm - MapWidthKm) > 1e-9
                || Math.Abs(MapFrame.HeightKm - MapHeightKm) > 1e-9))
            return Fail("地图地理坐标框架尺寸必须与战场尺寸一致。", out reason);
        if (!Enum.IsDefined(typeof(TerrainSourceProjection), SourceProjection))
            return Fail("地图源投影类型无效。", out reason);
        if (MapFrame is null)
        {
            if (SourceProjection != TerrainSourceProjection.Unknown || SourceBounds is not null)
                return Fail("未地理配准的地图不得声明源投影或地理范围。", out reason);
        }
        else if (SourceProjection == TerrainSourceProjection.Unknown || SourceBounds is not { IsValid: true })
        {
            return Fail("地理配准地图必须提供有效的源投影和地理范围。", out reason);
        }

        bool hasElevation = false;
        long totalElevationBytes = (long)_elevationMeters.Length * sizeof(short);
        for (int index = 0; index < _elevationMeters.Length; index++)
        {
            if ((index & 0x7fff) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if ((index & 0x3ffff) == 0)
                    elevationProgress?.Invoke((long)index * sizeof(short), totalElevationBytes);
            }
            short elevation = _elevationMeters[index];
            if (TerrainElevationData.IsNoDataElevation(elevation))
                continue;
            if (elevation < TerrainElevationData.TerrariumMinimumElevationMeters
                || elevation > TerrainElevationData.TerrariumMaximumElevationMeters)
                return Fail("高程样本超出项目支持的有效高程范围。", out reason);
            hasElevation = true;
        }
        cancellationToken.ThrowIfCancellationRequested();
        elevationProgress?.Invoke(totalElevationBytes, totalElevationBytes);
        if (!hasElevation)
            return Fail("高程网格不能全部为 NoData。", out reason);

        if (_terrainFeatures.Count > MaximumTerrainFeatures || _weatherFeatures.Count > MaximumWeatherFeatures)
            return Fail("地形或天气区域数量超过安全上限。", out reason);
        foreach (TerrainTemplate? feature in _terrainFeatures)
        {
            if (feature is null
                || !TerrainMapDocumentRules.IsBoundedText(feature.Label, 128, allowEmpty: false)
                || !Enum.IsDefined(typeof(TerrainSurface), feature.Surface)
                || feature.Surface == TerrainSurface.Unknown
                || !TerrainMapDocumentRules.IsUnitRatio(feature.XRatio)
                || !TerrainMapDocumentRules.IsUnitRatio(feature.YRatio)
                || !double.IsFinite(feature.RadiusRatio) || feature.RadiusRatio is < 0.01 or > 1.0
                || !double.IsFinite(feature.ElevationKm) || feature.ElevationKm is < 0.0 or > 3.5
                || !TerrainMapDocumentRules.IsUnitRatio(feature.ForestDensity))
                return Fail("地形覆盖区域包含无效字段。", out reason);
        }
        foreach (WeatherTemplate? feature in _weatherFeatures)
        {
            if (feature is null
                || !TerrainMapDocumentRules.IsBoundedText(feature.Label, 128, allowEmpty: false)
                || !Enum.IsDefined(typeof(WeatherType), feature.Type)
                || !TerrainMapDocumentRules.IsUnitRatio(feature.XRatio)
                || !TerrainMapDocumentRules.IsUnitRatio(feature.YRatio)
                || !double.IsFinite(feature.RadiusRatio) || feature.RadiusRatio is < 0.01 or > 1.0
                || !double.IsFinite(feature.Intensity) || feature.Intensity is < 0.1 or > 1.0)
                return Fail("局部天气区域包含无效字段。", out reason);
        }

        reason = string.Empty;
        return true;
    }

    private static bool Fail(string message, out string reason)
    {
        reason = message;
        return false;
    }
}

/// <summary>Creates portable map documents from the exact built-in preset and DEM data already used by simulation.</summary>
public static class TerrainMapDocumentFactory
{
    public static bool TryCreateFromBuiltIn(BattlefieldPreset preset, TerrainProfile? profile,
        out TerrainMapDocument? document, out string reason)
    {
        document = null;
        if (preset is null
            || (!string.IsNullOrWhiteSpace(preset.TerrainProfileId)
                && (profile is null || !string.Equals(preset.TerrainProfileId, profile.Id, StringComparison.OrdinalIgnoreCase)))
            || (string.IsNullOrWhiteSpace(preset.TerrainProfileId) && profile is not null))
        {
            reason = "所选战场预设与高程数据身份不匹配。";
            return false;
        }

        try
        {
            short[] elevations = profile?.CopyElevationGridMeters() ?? new short[4];
            int width = profile?.Width ?? 2;
            int height = profile?.Height ?? 2;
            document = TerrainMapDocument.FromOwnedGrid(
                "map.builtin." + preset.Id.ToLowerInvariant(), "1.0.0", preset.Name, preset.Notes,
                profile?.Attribution ?? "内置平坦地形；无独立高程栅格。",
                preset.WidthKm, preset.HeightKm, width, height, elevations,
                profile?.MapFrame, profile?.SourceProjection ?? TerrainSourceProjection.Unknown,
                profile?.SourceBounds, preset.Terrain, preset.Weather);
            reason = string.Empty;
            return true;
        }
        catch (ArgumentException exception)
        {
            document = null;
            reason = "内置战场无法转换为地图文档：" + exception.Message;
            return false;
        }
    }
}

public sealed record TerrainMapPackageIdentity(string Id, string Version, string ContentSha256);

public sealed record TerrainMapPackage(TerrainMapDocument Document, TerrainMapPackageIdentity Identity);

public enum TerrainMapPackageSaveStage
{
    Preparing,
    CopyingPackage,
    ReadingManifest,
    ReadingElevations,
    DecodingElevations,
    Snapshotting,
    VerifyingExistingDraft,
    Validating,
    EncodingElevations,
    HashingElevations,
    HashingContent,
    WritingManifest,
    WritingElevations,
    FinalizingArchive,
    ReadyToCommit
}

public sealed record TerrainMapPackageSaveProgress(
    TerrainMapPackageSaveStage Stage,
    long CompletedBytes,
    long TotalBytes);

/// <summary>
/// Bounded, data-only .sasmap archive reader/writer. Import validates the entire package before
/// creating a canonical copy in the selected library; existing IDs are never overwritten.
/// </summary>
public static class TerrainMapPackageStore
{
    public const string PackageExtension = ".sasmap";
    public const int MaximumManifestBytes = 256 * 1024;
    public const int MaximumPackageBytes = 40 * 1024 * 1024;
    private const string ManifestEntryName = "manifest.json";
    private const string ElevationEntryName = "elevation.i16le";
    private const string ElevationEncoding = "int16-le-meters";
    private const string GridColumnOrder = "west-to-east";
    private const string GridRowOrder = "south-to-north";
    private const int MaximumElevationBytes = TerrainMapDocument.MaximumGridSamples * sizeof(short);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    /// <summary>Computes the exact canonical package identity without writing a file.</summary>
    public static bool TryCreateIdentity(TerrainMapDocument document,
        out TerrainMapPackageIdentity? identity, out string reason)
    {
        identity = null;
        try
        {
            if (document is null)
                throw new InvalidDataException("地图文档为空。");
            if (!document.TryValidate(out string validationReason))
                throw new InvalidDataException(validationReason);
            byte[] elevationBytes = EncodeElevations(document.ElevationGrid);
            byte[] manifestBytes = JsonSerializer.SerializeToUtf8Bytes(
                CreateManifest(document, ComputeSha256(elevationBytes)), JsonOptions);
            if (manifestBytes.Length > MaximumManifestBytes || elevationBytes.Length > MaximumElevationBytes)
                throw new InvalidDataException("地图内容超过安全上限。" );
            identity = new TerrainMapPackageIdentity(document.Id, document.Version,
                ComputeContentSha256(manifestBytes, elevationBytes));
            reason = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or InvalidDataException or ArgumentException or NotSupportedException or OverflowException
            or CryptographicException or System.Security.SecurityException)
        {
            identity = null;
            reason = "无法计算地图内容身份：" + exception.Message;
            return false;
        }
    }
    private sealed class Manifest
    {
        public int SchemaVersion { get; set; }
        public string? Id { get; set; }
        public string? Version { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Attribution { get; set; }
        public double MapWidthKm { get; set; }
        public double MapHeightKm { get; set; }
        public FrameManifest? Frame { get; set; }
        public TerrainSourceProjection SourceProjection { get; set; }
        public GeographicBoundsManifest? SourceBounds { get; set; }
        public GridManifest? HeightGrid { get; set; }
        public TerrainTemplate[]? TerrainFeatures { get; set; }
        public WeatherTemplate[]? WeatherFeatures { get; set; }
    }

    private sealed class FrameManifest
    {
        public double CenterLatitudeDegrees { get; set; }
        public double CenterLongitudeDegrees { get; set; }
    }

    private sealed class GridManifest
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public string? Encoding { get; set; }
        public string? Entry { get; set; }
        public string? Sha256 { get; set; }
        public string? ColumnOrder { get; set; }
        public string? RowOrder { get; set; }
        public int NoDataValueMeters { get; set; }
        public int LegacyNoDataValueMeters { get; set; }
    }

    private sealed class GeographicBoundsManifest
    {
        public double SouthLatitudeDegrees { get; set; }
        public double NorthLatitudeDegrees { get; set; }
        public double WestLongitudeDegrees { get; set; }
        public double EastLongitudeDegrees { get; set; }
    }

    public static bool TryLoad(string packagePath, out TerrainMapPackage? package, out string reason) =>
        TryLoad(packagePath, CancellationToken.None, out package, out reason);

    public static bool TryLoad(string packagePath, CancellationToken cancellationToken,
        out TerrainMapPackage? package, out string reason) =>
        TryLoad(packagePath, cancellationToken, progress: null, out package, out reason);

    public static bool TryLoad(string packagePath, CancellationToken cancellationToken,
        IProgress<TerrainMapPackageSaveProgress>? progress,
        out TerrainMapPackage? package, out string reason)
    {
        package = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(packagePath))
                throw new InvalidDataException("地图包路径为空。");
            string fullPath = Path.GetFullPath(packagePath);
            if (!File.Exists(fullPath) || HasReparsePointInPath(fullPath, includeLeaf: true))
                throw new InvalidDataException("地图包不存在，或路径包含符号链接/重解析点。");
            if (!string.Equals(Path.GetExtension(fullPath), PackageExtension, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"地图包扩展名必须为 {PackageExtension}。");
            var fileInfo = new FileInfo(fullPath);
            if (fileInfo.Length <= 0 || fileInfo.Length > MaximumPackageBytes)
                throw new InvalidDataException("地图包为空或超过压缩文件大小上限。");
            Report(progress, TerrainMapPackageSaveStage.Preparing, 0, fileInfo.Length);

            using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
            if (archive.Entries.Count != 2)
                throw new InvalidDataException("地图包只能包含 manifest.json 和 elevation.i16le 两个数据文件。");
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if ((entry.ExternalAttributes & 0xF000) == 0xA000)
                    throw new InvalidDataException("地图包不允许包含符号链接。");
                if (entry.FullName is not ManifestEntryName and not ElevationEntryName)
                    throw new InvalidDataException($"地图包包含不支持的条目：{entry.FullName}。");
            }
            ZipArchiveEntry manifestEntry = archive.GetEntry(ManifestEntryName)
                ?? throw new InvalidDataException("地图包缺少 manifest.json。");
            ZipArchiveEntry elevationEntry = archive.GetEntry(ElevationEntryName)
                ?? throw new InvalidDataException("地图包缺少 elevation.i16le。");
            byte[] manifestBytes = ReadBoundedEntry(manifestEntry, MaximumManifestBytes, cancellationToken,
                progress, TerrainMapPackageSaveStage.ReadingManifest);
            using JsonDocument manifestJson = JsonDocument.Parse(manifestBytes);
            ValidateManifestStructure(manifestJson.RootElement);
            Manifest manifest = JsonSerializer.Deserialize<Manifest>(manifestBytes, JsonOptions)
                ?? throw new InvalidDataException("地图清单根节点不能为 null。");
            if (manifest.SchemaVersion != TerrainMapDocument.CurrentSchemaVersion)
                throw new InvalidDataException($"不支持地图清单版本 {manifest.SchemaVersion}。");
            if (manifest.HeightGrid is null || manifest.HeightGrid.Encoding != ElevationEncoding
                || manifest.HeightGrid.Entry != ElevationEntryName
                || manifest.HeightGrid.ColumnOrder != GridColumnOrder || manifest.HeightGrid.RowOrder != GridRowOrder
                || manifest.HeightGrid.NoDataValueMeters != TerrainElevationData.NoDataValueMeters
                || manifest.HeightGrid.LegacyNoDataValueMeters != TerrainElevationData.LegacyNoDataValueMeters
                || manifest.TerrainFeatures is null || manifest.WeatherFeatures is null)
                throw new InvalidDataException("地图清单的高程编码、行列坐标方向或 NoData 约定无效。");
            long sampleCount = (long)manifest.HeightGrid.Width * manifest.HeightGrid.Height;
            long payloadLength = sampleCount * sizeof(short);
            if (manifest.HeightGrid.Width is < 2 or > TerrainMapDocument.MaximumGridDimension
                || manifest.HeightGrid.Height is < 2 or > TerrainMapDocument.MaximumGridDimension
                || sampleCount > TerrainMapDocument.MaximumGridSamples
                || payloadLength <= 0 || payloadLength > MaximumElevationBytes
                || elevationEntry.Length != payloadLength)
                throw new InvalidDataException("高程条目尺寸与清单不匹配或超过安全上限。");

            byte[] elevationBytes = ReadBoundedEntry(elevationEntry, MaximumElevationBytes, cancellationToken,
                progress, TerrainMapPackageSaveStage.ReadingElevations);
            string elevationSha256 = ComputeSha256(elevationBytes, cancellationToken, progress);
            if (!IsSha256(manifest.HeightGrid.Sha256)
                || !string.Equals(elevationSha256, manifest.HeightGrid.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("高程条目 SHA-256 与清单不匹配。");

            var elevations = new short[(int)sampleCount];
            const int samplesPerChunk = 32_768;
            const int samplesPerReport = 262_144;
            Report(progress, TerrainMapPackageSaveStage.DecodingElevations, 0, payloadLength);
            for (int start = 0; start < elevations.Length; start += samplesPerChunk)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int end = Math.Min(elevations.Length, start + samplesPerChunk);
                for (int index = start; index < end; index++)
                    elevations[index] = BinaryPrimitives.ReadInt16LittleEndian(
                        elevationBytes.AsSpan(index * sizeof(short), sizeof(short)));
                if (end == elevations.Length || end % samplesPerReport == 0)
                    Report(progress, TerrainMapPackageSaveStage.DecodingElevations,
                        (long)end * sizeof(short), payloadLength);
            }
            TerrainMapFrame? frame = manifest.Frame is null ? null : new TerrainMapFrame(
                manifest.MapWidthKm, manifest.MapHeightKm,
                manifest.Frame.CenterLatitudeDegrees, manifest.Frame.CenterLongitudeDegrees);
            TerrainGeographicBounds? bounds = manifest.SourceBounds is null ? null : new TerrainGeographicBounds(
                manifest.SourceBounds.SouthLatitudeDegrees, manifest.SourceBounds.NorthLatitudeDegrees,
                manifest.SourceBounds.WestLongitudeDegrees, manifest.SourceBounds.EastLongitudeDegrees);
            var document = TerrainMapDocument.FromOwnedGrid(
                manifest.Id ?? string.Empty, manifest.Version ?? string.Empty,
                manifest.Name ?? string.Empty, manifest.Description ?? string.Empty,
                manifest.Attribution ?? string.Empty, manifest.MapWidthKm, manifest.MapHeightKm,
                manifest.HeightGrid.Width, manifest.HeightGrid.Height, elevations,
                frame, manifest.SourceProjection, bounds, manifest.TerrainFeatures, manifest.WeatherFeatures,
                cancellationToken,
                (completed, total) => Report(progress, TerrainMapPackageSaveStage.Validating, completed, total));
            string contentSha256 = ComputeContentSha256(manifestBytes, elevationBytes, cancellationToken, progress);
            package = new TerrainMapPackage(document,
                new TerrainMapPackageIdentity(document.Id, document.Version, contentSha256));
            reason = string.Empty;
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            package = null;
            reason = "地图包读取已取消。";
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or InvalidDataException or JsonException or ArgumentException or NotSupportedException
            or OverflowException or FormatException or CryptographicException or System.Security.SecurityException)
        {
            package = null;
            reason = "地图包未通过安全校验：" + exception.Message;
            return false;
        }
    }

    /// <summary>Writes a new package atomically. Existing paths are deliberately never overwritten.</summary>
    public static bool TrySaveNew(string packagePath, TerrainMapDocument document,
        out TerrainMapPackageIdentity? identity, out string reason)
        => TrySaveNew(packagePath, document, progress: null, cancellationToken: CancellationToken.None,
            out identity, out reason);

    /// <summary>
    /// Writes a new map package to a unique same-directory staging file. Cancellation is honored
    /// through validation, encoding, hashing and archive writes; once the atomic rename begins,
    /// the operation completes as a save rather than reporting cancellation after publication.
    /// </summary>
    public static bool TrySaveNew(string packagePath, TerrainMapDocument document,
        IProgress<TerrainMapPackageSaveProgress>? progress, CancellationToken cancellationToken,
        out TerrainMapPackageIdentity? identity, out string reason)
    {
        identity = null;
        string? temporaryPath = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (document is null)
                throw new InvalidDataException("地图文档为空。");
            Report(progress, TerrainMapPackageSaveStage.Preparing, 0, 1);
            long elevationByteCount = (long)document.GridWidth * document.GridHeight * sizeof(short);
            Report(progress, TerrainMapPackageSaveStage.Validating, 0, elevationByteCount);
            if (!document.TryValidate(out string validationReason, cancellationToken,
                (completed, total) => Report(progress, TerrainMapPackageSaveStage.Validating, completed, total)))
                throw new InvalidDataException(validationReason);
            if (string.IsNullOrWhiteSpace(packagePath))
                throw new InvalidDataException("地图包目标路径为空。");
            string fullPath = Path.GetFullPath(packagePath);
            if (!string.Equals(Path.GetExtension(fullPath), PackageExtension, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"地图包扩展名必须为 {PackageExtension}。");
            string directory = Path.GetDirectoryName(fullPath)
                ?? throw new InvalidDataException("地图包目标目录无效。");
            if (!Directory.Exists(directory) || HasReparsePointInPath(directory, includeLeaf: true))
                throw new InvalidDataException("地图包目标目录必须已存在且不得包含重解析点。");
            if (File.Exists(fullPath) || Directory.Exists(fullPath) || HasReparsePointInPath(fullPath, includeLeaf: true))
                throw new IOException("目标已存在；为保护现有数据，未覆盖。");
            cancellationToken.ThrowIfCancellationRequested();
            byte[] elevationBytes = EncodeElevations(document.ElevationGrid, cancellationToken, progress);
            string elevationSha256 = ComputeSha256(elevationBytes, cancellationToken, progress);
            byte[] manifestBytes = JsonSerializer.SerializeToUtf8Bytes(CreateManifest(document, elevationSha256), JsonOptions);
            if (manifestBytes.Length > MaximumManifestBytes)
                throw new InvalidDataException("地图清单超过大小上限。");
            string contentSha256 = ComputeContentSha256(manifestBytes, elevationBytes, cancellationToken, progress);

            string tempName = "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp";
            temporaryPath = Path.Combine(directory, tempName);
            cancellationToken.ThrowIfCancellationRequested();
            using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
                64 * 1024, FileOptions.WriteThrough))
            {
                using (var archive = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
                {
                    WriteEntry(archive, ManifestEntryName, manifestBytes, cancellationToken, progress,
                        TerrainMapPackageSaveStage.WritingManifest);
                    WriteEntry(archive, ElevationEntryName, elevationBytes, cancellationToken, progress,
                        TerrainMapPackageSaveStage.WritingElevations);
                }
                Report(progress, TerrainMapPackageSaveStage.FinalizingArchive, 0, 0);
                cancellationToken.ThrowIfCancellationRequested();
                file.Flush(flushToDisk: true);
            }
            if (new FileInfo(temporaryPath).Length > MaximumPackageBytes)
                throw new InvalidDataException("生成的地图包超过大小上限。");
            Report(progress, TerrainMapPackageSaveStage.ReadyToCommit, 0, 0);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, fullPath);
            temporaryPath = null;
            identity = new TerrainMapPackageIdentity(document.Id, document.Version, contentSha256);
            reason = string.Empty;
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            reason = "地图包保存已取消；现有地图包保持不变。";
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or InvalidDataException or ArgumentException or NotSupportedException or OverflowException
            or CryptographicException or System.Security.SecurityException)
        {
            identity = null;
            reason = "地图包未保存：" + exception.Message;
            return false;
        }
        finally
        {
            if (temporaryPath is not null && File.Exists(temporaryPath)
                && !HasReparsePointInPath(temporaryPath, includeLeaf: true))
            {
                try { File.Delete(temporaryPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    /// <summary>Validates a package, then saves a canonical copy as &lt;stable-id&gt;.sasmap without replacing an existing map.</summary>
    public static bool TryImport(string sourcePackagePath, string libraryDirectory,
        out TerrainMapPackageIdentity? identity, out string reason)
        => TryImport(sourcePackagePath, libraryDirectory, progress: null, cancellationToken: CancellationToken.None,
            out identity, out reason);

    public static bool TryImport(string sourcePackagePath, string libraryDirectory,
        IProgress<TerrainMapPackageSaveProgress>? progress, CancellationToken cancellationToken,
        out TerrainMapPackageIdentity? identity, out string reason)
    {
        identity = null;
        if (!TryLoad(sourcePackagePath, cancellationToken, progress, out TerrainMapPackage? source, out reason)
            || source is null)
        {
            if (cancellationToken.IsCancellationRequested)
                reason = "地图导入已取消；地图库保持不变。";
            return false;
        }
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            string root = Path.GetFullPath(libraryDirectory);
            if (!Directory.Exists(root) || HasReparsePointInPath(root, includeLeaf: true))
                throw new InvalidDataException("目标地图库必须已存在且不得是重解析点。");
            string destination = Path.Combine(root, source.Document.Id + PackageExtension);
            if (!TrySaveNew(destination, source.Document, progress, cancellationToken, out identity, out reason))
            {
                if (cancellationToken.IsCancellationRequested)
                    reason = "地图导入已取消；地图库保持不变。";
                return false;
            }
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            identity = null;
            reason = "地图导入已取消；地图库保持不变。";
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            identity = null;
            reason = "地图导入失败：" + exception.Message;
            return false;
        }
    }

    private static Manifest CreateManifest(TerrainMapDocument document, string elevationSha256) => new()
    {
        SchemaVersion = TerrainMapDocument.CurrentSchemaVersion,
        Id = document.Id,
        Version = document.Version,
        Name = document.Name,
        Description = document.Description,
        Attribution = document.Attribution,
        MapWidthKm = document.MapWidthKm,
        MapHeightKm = document.MapHeightKm,
        Frame = document.MapFrame is null ? null : new FrameManifest
        {
            CenterLatitudeDegrees = document.MapFrame.CenterLatitudeDegrees,
            CenterLongitudeDegrees = document.MapFrame.CenterLongitudeDegrees
        },
        SourceProjection = document.SourceProjection,
        SourceBounds = document.SourceBounds is { } bounds ? new GeographicBoundsManifest
        {
            SouthLatitudeDegrees = bounds.SouthLatitudeDegrees,
            NorthLatitudeDegrees = bounds.NorthLatitudeDegrees,
            WestLongitudeDegrees = bounds.WestLongitudeDegrees,
            EastLongitudeDegrees = bounds.EastLongitudeDegrees
        } : null,
        HeightGrid = new GridManifest
        {
                    Width = document.GridWidth,
                    Height = document.GridHeight,
                    Encoding = ElevationEncoding,
                    Entry = ElevationEntryName,
                    Sha256 = elevationSha256,
                    ColumnOrder = GridColumnOrder,
                    RowOrder = GridRowOrder,
                    NoDataValueMeters = TerrainElevationData.NoDataValueMeters,
                    LegacyNoDataValueMeters = TerrainElevationData.LegacyNoDataValueMeters
        },
        TerrainFeatures = document.TerrainFeatures.ToArray(),
        WeatherFeatures = document.WeatherFeatures.ToArray()
    };

    private static void ValidateManifestStructure(JsonElement root)
    {
        ValidateObjectProperties(root, "manifest", "schemaVersion", "id", "version", "name", "description",
            "attribution", "mapWidthKm", "mapHeightKm", "frame", "sourceProjection", "sourceBounds",
            "heightGrid", "terrainFeatures", "weatherFeatures");
        foreach (JsonProperty property in root.EnumerateObject())
        {
            switch (property.Name.ToLowerInvariant())
            {
                case "frame" when property.Value.ValueKind != JsonValueKind.Null:
                    ValidateObjectProperties(property.Value, "frame", "centerLatitudeDegrees", "centerLongitudeDegrees");
                    break;
                case "sourcebounds" when property.Value.ValueKind != JsonValueKind.Null:
                    ValidateObjectProperties(property.Value, "sourceBounds", "southLatitudeDegrees", "northLatitudeDegrees",
                        "westLongitudeDegrees", "eastLongitudeDegrees");
                    break;
                case "heightgrid" when property.Value.ValueKind != JsonValueKind.Null:
                    ValidateObjectProperties(property.Value, "heightGrid", "width", "height", "encoding", "entry",
                        "sha256", "columnOrder", "rowOrder", "noDataValueMeters", "legacyNoDataValueMeters");
                    break;
                case "terrainfeatures":
                    ValidateArrayObjects(property.Value, "terrainFeatures", "label", "surface", "xRatio", "yRatio",
                        "radiusRatio", "elevationKm", "forestDensity");
                    break;
                case "weatherfeatures":
                    ValidateArrayObjects(property.Value, "weatherFeatures", "label", "type", "xRatio", "yRatio",
                        "radiusRatio", "intensity");
                    break;
            }
        }
    }

    private static void ValidateArrayObjects(JsonElement element, string context, params string[] allowedProperties)
    {
        if (element.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"地图清单 {context} 必须是数组。");
        foreach (JsonElement item in element.EnumerateArray())
            ValidateObjectProperties(item, context + " item", allowedProperties);
    }

    private static void ValidateObjectProperties(JsonElement element, string context, params string[] allowedProperties)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException($"地图清单 {context} 必须是对象。");
        var allowed = new HashSet<string>(allowedProperties, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
                throw new InvalidDataException($"地图清单 {context} 包含未知字段 {property.Name}。");
            if (!seen.Add(property.Name))
                throw new InvalidDataException($"地图清单 {context} 包含重复字段 {property.Name}。");
        }
    }

    private static void WriteEntry(ZipArchive archive, string name, byte[] bytes,
        CancellationToken cancellationToken, IProgress<TerrainMapPackageSaveProgress>? progress,
        TerrainMapPackageSaveStage stage)
    {
        ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Fastest);
        entry.LastWriteTime = new DateTimeOffset(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);
        using Stream output = entry.Open();
        const int chunkBytes = 64 * 1024;
        const int reportEveryBytes = 512 * 1024;
        Report(progress, stage, 0, bytes.Length);
        for (int offset = 0; offset < bytes.Length; offset += chunkBytes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int count = Math.Min(chunkBytes, bytes.Length - offset);
            output.Write(bytes, offset, count);
            if (offset + count == bytes.Length || ((offset + count) % reportEveryBytes) == 0)
                Report(progress, stage, offset + count, bytes.Length);
        }
    }

    private static byte[] EncodeElevations(ReadOnlySpan<short> elevations,
        CancellationToken cancellationToken, IProgress<TerrainMapPackageSaveProgress>? progress)
    {
        byte[] bytes = new byte[checked(elevations.Length * sizeof(short))];
        const int samplesPerChunk = 32_768;
        const int samplesPerReport = 262_144;
        long totalBytes = bytes.Length;
        Report(progress, TerrainMapPackageSaveStage.EncodingElevations, 0, totalBytes);
        for (int start = 0; start < elevations.Length; start += samplesPerChunk)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int end = Math.Min(elevations.Length, start + samplesPerChunk);
            for (int index = start; index < end; index++)
                BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(index * sizeof(short), sizeof(short)), elevations[index]);
            if (end == elevations.Length || end % samplesPerReport == 0)
                Report(progress, TerrainMapPackageSaveStage.EncodingElevations,
                    (long)end * sizeof(short), totalBytes);
        }
        return bytes;
    }

    private static string ComputeSha256(byte[] bytes, CancellationToken cancellationToken,
        IProgress<TerrainMapPackageSaveProgress>? progress)
    {
        using SHA256 sha256 = SHA256.Create();
        const int chunkBytes = 64 * 1024;
        const int reportEveryBytes = 512 * 1024;
        Report(progress, TerrainMapPackageSaveStage.HashingElevations, 0, bytes.Length);
        for (int offset = 0; offset < bytes.Length; offset += chunkBytes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int count = Math.Min(chunkBytes, bytes.Length - offset);
            _ = sha256.TransformBlock(bytes, offset, count, bytes, offset);
            if (offset + count == bytes.Length || ((offset + count) % reportEveryBytes) == 0)
                Report(progress, TerrainMapPackageSaveStage.HashingElevations, offset + count, bytes.Length);
        }
        _ = sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return ToHex(sha256.Hash ?? throw new CryptographicException("地图高程指纹计算失败。"));
    }

    private static string ComputeContentSha256(byte[] manifestBytes, byte[] elevationBytes,
        CancellationToken cancellationToken, IProgress<TerrainMapPackageSaveProgress>? progress)
    {
        using SHA256 sha256 = SHA256.Create();
        long totalBytes = (long)manifestBytes.Length + elevationBytes.Length;
        long completedBytes = 0;
        long lastReportedBytes = 0;
        const int chunkBytes = 64 * 1024;
        const int reportEveryBytes = 512 * 1024;
        Report(progress, TerrainMapPackageSaveStage.HashingContent, 0, totalBytes);
        foreach (byte[] bytes in new[] { manifestBytes, elevationBytes })
        {
            for (int offset = 0; offset < bytes.Length; offset += chunkBytes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(chunkBytes, bytes.Length - offset);
                _ = sha256.TransformBlock(bytes, offset, count, bytes, offset);
                completedBytes += count;
                if (completedBytes == totalBytes || completedBytes - lastReportedBytes >= reportEveryBytes)
                {
                    Report(progress, TerrainMapPackageSaveStage.HashingContent, completedBytes, totalBytes);
                    lastReportedBytes = completedBytes;
                }
            }
        }
        _ = sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return ToHex(sha256.Hash ?? throw new CryptographicException("地图内容指纹计算失败。"));
    }

    private static void Report(IProgress<TerrainMapPackageSaveProgress>? progress,
        TerrainMapPackageSaveStage stage, long completedBytes, long totalBytes) =>
        progress?.Report(new TerrainMapPackageSaveProgress(stage, completedBytes, totalBytes));

    private static byte[] ReadBoundedEntry(ZipArchiveEntry entry, int maximumBytes,
        CancellationToken cancellationToken, IProgress<TerrainMapPackageSaveProgress>? progress,
        TerrainMapPackageSaveStage stage)
    {
        if (entry.Length < 0 || entry.Length > maximumBytes)
            throw new InvalidDataException($"地图包条目 {entry.FullName} 超过大小上限。");
        byte[] bytes = new byte[checked((int)entry.Length)];
        using Stream input = entry.Open();
        int offset = 0;
        const int chunkBytes = 64 * 1024;
        const int reportEveryBytes = 512 * 1024;
        Report(progress, stage, 0, bytes.Length);
        while (offset < bytes.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int requested = Math.Min(chunkBytes, bytes.Length - offset);
            int read = input.Read(bytes, offset, requested);
            if (read == 0)
                throw new InvalidDataException($"地图包条目 {entry.FullName} 提前结束。");
            offset += read;
            if (offset == bytes.Length || offset % reportEveryBytes == 0)
                Report(progress, stage, offset, bytes.Length);
        }
        if (input.ReadByte() != -1)
            throw new InvalidDataException($"地图包条目 {entry.FullName} 实际大小超过声明值。");
        return bytes;
    }

    private static byte[] EncodeElevations(ReadOnlySpan<short> elevations)
    {
        byte[] bytes = new byte[checked(elevations.Length * sizeof(short))];
        for (int index = 0; index < elevations.Length; index++)
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(index * sizeof(short), sizeof(short)), elevations[index]);
        return bytes;
    }

    private static string ComputeSha256(byte[] bytes)
    {
        using SHA256 sha256 = SHA256.Create();
        return ToHex(sha256.ComputeHash(bytes));
    }

    private static string ComputeContentSha256(byte[] manifestBytes, byte[] elevationBytes)
    {
        using SHA256 sha256 = SHA256.Create();
        _ = sha256.TransformBlock(manifestBytes, 0, manifestBytes.Length, manifestBytes, 0);
        _ = sha256.TransformFinalBlock(elevationBytes, 0, elevationBytes.Length);
        return ToHex(sha256.Hash ?? throw new CryptographicException("地图内容指纹计算失败。"));
    }

    private static string ToHex(byte[] bytes)
    {
        const string alphabet = "0123456789ABCDEF";
        var characters = new char[bytes.Length * 2];
        for (int index = 0; index < bytes.Length; index++)
        {
            characters[index * 2] = alphabet[bytes[index] >> 4];
            characters[index * 2 + 1] = alphabet[bytes[index] & 0x0F];
        }
        return new string(characters);
    }

    private static bool IsSha256(string? value) => value is { Length: 64 }
        && value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F');

    internal static bool HasReparsePointInPath(string fullPath, bool includeLeaf)
    {
        string normalized = Path.GetFullPath(fullPath);
        string? root = Path.GetPathRoot(normalized);
        if (string.IsNullOrEmpty(root))
            return true;
        string[] segments = normalized[root.Length..].Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        string current = root;
        int segmentCount = includeLeaf ? segments.Length : Math.Max(0, segments.Length - 1);
        for (int index = 0; index < segmentCount; index++)
        {
            current = Path.Combine(current, segments[index]);
            if (!Directory.Exists(current) && !File.Exists(current))
                continue;
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                return true;
        }
        return false;
    }
}

/// <summary>A validated user map and the exact Core views consumed by simulation.</summary>
public sealed class TerrainMapLibraryEntry
{
    internal TerrainMapLibraryEntry(TerrainMapPackage package)
    {
        Package = package;
        TerrainProfile = package.Document.CreateTerrainProfile();
        BattlefieldPreset = package.Document.CreateBattlefieldPreset();
    }

    public TerrainMapPackage Package { get; }
    public TerrainProfile TerrainProfile { get; }
    public BattlefieldPreset BattlefieldPreset { get; }
}

/// <summary>
/// Core-owned, per-install user map library. It validates packages before adding them to the
/// in-memory catalog and publishes a new immutable entry list only after the atomic disk save.
/// </summary>
public sealed class TerrainMapLibrary
{
    public const int MaximumInstalledMaps = 512;

    private readonly object _stateSync = new();
    private readonly SemaphoreSlim _mutationGate = new(1, 1);
    private readonly Dictionary<string, TerrainMapLibraryEntry> _byId = new(StringComparer.Ordinal);
    private IReadOnlyList<TerrainMapLibraryEntry> _entries = Array.Empty<TerrainMapLibraryEntry>();
    private IReadOnlyList<string> _loadWarnings = Array.Empty<string>();

    private TerrainMapLibrary(string directoryPath) => DirectoryPath = directoryPath;

    public string DirectoryPath { get; }
    public IReadOnlyList<TerrainMapLibraryEntry> Entries
    {
        get { lock (_stateSync) return _entries; }
    }
    public IReadOnlyList<string> LoadWarnings
    {
        get { lock (_stateSync) return _loadWarnings; }
    }

    public static bool TryOpen(string directoryPath, out TerrainMapLibrary? library, out string reason)
    {
        library = null;
        try
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
                throw new InvalidDataException("地图库路径为空。" );
            string fullPath = Path.GetFullPath(directoryPath);
            if (TerrainMapPackageStore.HasReparsePointInPath(fullPath, includeLeaf: true))
                throw new InvalidDataException("地图库路径包含符号链接或重解析点。" );
            Directory.CreateDirectory(fullPath);
            if (!Directory.Exists(fullPath)
                || TerrainMapPackageStore.HasReparsePointInPath(fullPath, includeLeaf: true))
                throw new InvalidDataException("无法安全创建地图库目录。" );

            var candidate = new TerrainMapLibrary(fullPath);
            if (!candidate.TryReload(out reason))
                return false;
            library = candidate;
            reason = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            reason = "地图库无法打开：" + exception.Message;
            return false;
        }
    }

    /// <summary>Loads each top-level package independently; invalid packages stay out of the active catalog.</summary>
    public bool TryReload(out string reason)
    {
        _mutationGate.Wait();
        try
        {
            return TryReloadCore(out reason);
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    private bool TryReloadCore(out string reason)
    {
        try
        {
            if (!Directory.Exists(DirectoryPath)
                || TerrainMapPackageStore.HasReparsePointInPath(DirectoryPath, includeLeaf: true))
                throw new InvalidDataException("地图库目录不可用或包含重解析点。" );
            string[] paths = Directory.EnumerateFiles(DirectoryPath, "*" + TerrainMapPackageStore.PackageExtension,
                SearchOption.TopDirectoryOnly).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
            if (paths.Length > MaximumInstalledMaps)
                throw new InvalidDataException($"地图包数量超过上限 {MaximumInstalledMaps}。" );

            var candidate = new Dictionary<string, TerrainMapLibraryEntry>(StringComparer.Ordinal);
            var warnings = new List<string>();
            foreach (string path in paths)
            {
                if (TerrainMapPackageStore.HasReparsePointInPath(path, includeLeaf: true))
                {
                    warnings.Add(Path.GetFileName(path) + "：路径包含重解析点，已跳过。" );
                    continue;
                }
                if (!TerrainMapPackageStore.TryLoad(path, out TerrainMapPackage? package, out string loadReason)
                    || package is null)
                {
                    warnings.Add(Path.GetFileName(path) + "：" + loadReason);
                    continue;
                }
                if (!string.Equals(Path.GetFileName(path), package.Document.Id + TerrainMapPackageStore.PackageExtension,
                    StringComparison.Ordinal))
                {
                    warnings.Add(Path.GetFileName(path) + "：文件名与稳定地图 ID 不一致，已跳过。" );
                    continue;
                }
                if (!candidate.TryAdd(package.Document.Id, new TerrainMapLibraryEntry(package)))
                    warnings.Add(Path.GetFileName(path) + "：重复地图 ID，后续条目已跳过。" );
            }

            lock (_stateSync)
            {
                _byId.Clear();
                foreach ((string id, TerrainMapLibraryEntry entry) in candidate)
                    _byId.Add(id, entry);
                _entries = Array.AsReadOnly(candidate.Values
                    .OrderBy(entry => entry.Package.Document.Name, StringComparer.CurrentCulture)
                    .ThenBy(entry => entry.Package.Document.Id, StringComparer.Ordinal).ToArray());
                _loadWarnings = Array.AsReadOnly(warnings.ToArray());
            }
            reason = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            reason = "地图库未重新载入：" + exception.Message;
            return false;
        }
    }

    public bool TryImport(string sourcePackagePath, out TerrainMapLibraryEntry? entry, out string reason)
    {
        return TryImport(sourcePackagePath, progress: null, cancellationToken: CancellationToken.None,
            out entry, out reason);
    }

    public bool TryImport(string sourcePackagePath, IProgress<TerrainMapPackageSaveProgress>? progress,
        CancellationToken cancellationToken, out TerrainMapLibraryEntry? entry, out string reason)
    {
        entry = null;
        bool enteredMutationGate = false;
        try
        {
            _mutationGate.Wait(cancellationToken);
            enteredMutationGate = true;
            if (!TerrainMapPackageStore.TryLoad(sourcePackagePath, cancellationToken, progress,
                out TerrainMapPackage? source, out reason) || source is null)
            {
                if (cancellationToken.IsCancellationRequested)
                    reason = "地图导入已取消；地图库保持不变。";
                return false;
            }
            return TryImportPackageFile(sourcePackagePath, source, progress, cancellationToken, out entry, out reason);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            reason = "地图导入已取消；地图库保持不变。";
            return false;
        }
        finally
        {
            if (enteredMutationGate)
                _mutationGate.Release();
        }
    }

    private bool TryImportPackageFile(string sourcePackagePath, TerrainMapPackage source,
        IProgress<TerrainMapPackageSaveProgress>? progress, CancellationToken cancellationToken,
        out TerrainMapLibraryEntry? entry, out string reason)
    {
        entry = null;
        string? stagingPath = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_stateSync)
            {
                if (_byId.ContainsKey(source.Document.Id))
                {
                    reason = "此稳定地图 ID 已存在于地图库中；现有地图未被覆盖。";
                    return false;
                }
                if (_entries.Count >= MaximumInstalledMaps)
                {
                    reason = $"地图库已达到 {MaximumInstalledMaps} 个地图的安全上限。";
                    return false;
                }
            }

            string sourcePath = Path.GetFullPath(sourcePackagePath);
            if (!string.Equals(Path.GetExtension(sourcePath), TerrainMapPackageStore.PackageExtension,
                    StringComparison.OrdinalIgnoreCase)
                || !File.Exists(sourcePath)
                || TerrainMapPackageStore.HasReparsePointInPath(sourcePath, includeLeaf: true))
                throw new InvalidDataException("地图导入源必须是存在的普通 .sasmap 文件。" );

            var sourceInfo = new FileInfo(sourcePath);
            long expectedLength = sourceInfo.Length;
            if (expectedLength <= 0 || expectedLength > TerrainMapPackageStore.MaximumPackageBytes)
                throw new InvalidDataException("地图导入源为空或超过压缩文件大小上限。" );
            if (!Directory.Exists(DirectoryPath)
                || TerrainMapPackageStore.HasReparsePointInPath(DirectoryPath, includeLeaf: true))
                throw new InvalidDataException("地图库目录不可用或包含重解析点。" );

            stagingPath = Path.Combine(DirectoryPath,
                "." + source.Document.Id + "." + Guid.NewGuid().ToString("N") + ".tmp" + TerrainMapPackageStore.PackageExtension);
            progress?.Report(new TerrainMapPackageSaveProgress(
                TerrainMapPackageSaveStage.CopyingPackage, 0, expectedLength));
            long copiedBytes = 0;
            byte[] buffer = new byte[64 * 1024];
            using (var input = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read,
                       buffer.Length, FileOptions.SequentialScan))
            using (var output = new FileStream(stagingPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                       buffer.Length, FileOptions.SequentialScan))
            {
                if (input.Length != expectedLength)
                    throw new IOException("地图导入源在开始复制前发生变化。" );
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    copiedBytes += read;
                    if (copiedBytes > TerrainMapPackageStore.MaximumPackageBytes)
                        throw new InvalidDataException("地图导入源超过压缩文件大小上限。" );
                    output.Write(buffer, 0, read);
                    progress?.Report(new TerrainMapPackageSaveProgress(
                        TerrainMapPackageSaveStage.CopyingPackage, copiedBytes, expectedLength));
                }
                output.Flush(flushToDisk: true);
                if (copiedBytes != expectedLength || input.Length != expectedLength)
                    throw new IOException("地图导入源在复制期间发生变化或内容不完整。" );
            }

            if (!TerrainMapPackageStore.TryLoad(stagingPath, cancellationToken, progress,
                out TerrainMapPackage? stagedPackage, out string stagedReason) || stagedPackage is null)
                throw new InvalidDataException("复制到地图库的地图包未通过完整校验：" + stagedReason);
            if (stagedPackage.Identity != source.Identity
                || !string.Equals(stagedPackage.Document.Id, source.Document.Id, StringComparison.Ordinal)
                || !string.Equals(stagedPackage.Document.Version, source.Document.Version, StringComparison.Ordinal))
                throw new InvalidDataException("地图导入源在校验后发生变化；地图库未安装该包。" );

            string destination = Path.Combine(DirectoryPath,
                stagedPackage.Document.Id + TerrainMapPackageStore.PackageExtension);
            if (File.Exists(destination) || Directory.Exists(destination)
                || TerrainMapPackageStore.HasReparsePointInPath(destination, includeLeaf: true))
                throw new IOException("此稳定地图 ID 已存在于地图库磁盘目录中；现有地图未被覆盖。" );

            var installedEntry = new TerrainMapLibraryEntry(stagedPackage);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(stagingPath, destination);
            stagingPath = null;
            lock (_stateSync)
            {
                _byId.Add(stagedPackage.Document.Id, installedEntry);
                _entries = Array.AsReadOnly(_entries.Append(installedEntry)
                    .OrderBy(candidate => candidate.Package.Document.Name, StringComparer.CurrentCulture)
                    .ThenBy(candidate => candidate.Package.Document.Id, StringComparer.Ordinal).ToArray());
            }
            entry = installedEntry;
            reason = string.Empty;
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            reason = "地图导入已取消；地图库保持不变。";
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException or OverflowException or System.Security.SecurityException)
        {
            reason = "地图包未能原样安装到地图库：" + exception.Message;
            return false;
        }
        finally
        {
            if (stagingPath != null && File.Exists(stagingPath)
                && !TerrainMapPackageStore.HasReparsePointInPath(stagingPath, includeLeaf: true))
            {
                try { File.Delete(stagingPath); }
                catch { }
            }
        }
    }

    public bool TryImport(TerrainMapPackage source, IProgress<TerrainMapPackageSaveProgress>? progress,
        CancellationToken cancellationToken, out TerrainMapLibraryEntry? entry, out string reason)
    {
        entry = null;
        bool enteredMutationGate = false;
        try
        {
            _mutationGate.Wait(cancellationToken);
            enteredMutationGate = true;
            return TryImportLoadedPackage(source, progress, cancellationToken, out entry, out reason);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            reason = "地图导入已取消；地图库保持不变。";
            return false;
        }
        finally
        {
            if (enteredMutationGate)
                _mutationGate.Release();
        }
    }

    private bool TryImportLoadedPackage(TerrainMapPackage source,
        IProgress<TerrainMapPackageSaveProgress>? progress, CancellationToken cancellationToken,
        out TerrainMapLibraryEntry? entry, out string reason)
    {
        entry = null;
        if (source?.Document is null)
        {
            reason = "地图导入失败：经过校验的地图内容为空。";
            return false;
        }
        cancellationToken.ThrowIfCancellationRequested();
        lock (_stateSync)
        {
            if (_byId.ContainsKey(source.Document.Id))
            {
                reason = "此稳定地图 ID 已存在于地图库中；现有地图未被覆盖。";
                return false;
            }
            if (_entries.Count >= MaximumInstalledMaps)
            {
                reason = $"地图库已达到 {MaximumInstalledMaps} 个地图的安全上限。";
                return false;
            }
        }

        string destination = Path.Combine(DirectoryPath, source.Document.Id + TerrainMapPackageStore.PackageExtension);
        if (!TerrainMapPackageStore.TrySaveNew(destination, source.Document, progress, cancellationToken,
            out TerrainMapPackageIdentity? installedIdentity, out reason) || installedIdentity is null)
        {
            if (cancellationToken.IsCancellationRequested)
                reason = "地图导入已取消；地图库保持不变。";
            return false;
        }

        var canonicalPackage = new TerrainMapPackage(source.Document, installedIdentity);
        var installedEntry = new TerrainMapLibraryEntry(canonicalPackage);
        lock (_stateSync)
        {
            _byId.Add(installedIdentity.Id, installedEntry);
            _entries = Array.AsReadOnly(_entries.Append(installedEntry)
                .OrderBy(candidate => candidate.Package.Document.Name, StringComparer.CurrentCulture)
                .ThenBy(candidate => candidate.Package.Document.Id, StringComparer.Ordinal).ToArray());
        }
        entry = installedEntry;
        reason = string.Empty;
        return true;
    }

    public bool TryGet(string id, out TerrainMapLibraryEntry? entry)
    {
        lock (_stateSync)
        {
            if (!string.IsNullOrWhiteSpace(id) && _byId.TryGetValue(id, out TerrainMapLibraryEntry? found))
            {
                entry = found;
                return true;
            }
        }
        entry = null;
        return false;
    }

    public bool TryResolve(TerrainMapPackageIdentity expectedIdentity, out TerrainMapLibraryEntry? entry)
    {
        if (expectedIdentity is not null && TryGet(expectedIdentity.Id, out TerrainMapLibraryEntry? found)
            && found is not null && found.Package.Identity == expectedIdentity)
        {
            entry = found;
            return true;
        }
        entry = null;
        return false;
    }
}

internal static class TerrainMapDocumentRules
{
    public static bool IsValidStableId(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 96 || !value.StartsWith("map.", StringComparison.Ordinal))
            return false;
        string[] segments = value.Split('.');
        if (segments.Length < 3 || segments[0] != "map")
            return false;
        for (int segmentIndex = 1; segmentIndex < segments.Length; segmentIndex++)
        {
            string segment = segments[segmentIndex];
            if (segment.Length is < 1 or > 48 || segment[0] is '-' or '_' || segment[^1] is '-' or '_')
                return false;
            foreach (char character in segment)
            {
                if (!(character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_'))
                    return false;
            }
        }
        return true;
    }

    public static bool IsSemanticVersion(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 64)
            return false;
        int buildIndex = value.IndexOf('+');
        if (buildIndex >= 0 && (value.IndexOf('+', buildIndex + 1) >= 0
            || !IsIdentifierSequence(value[(buildIndex + 1)..], rejectLeadingZeroNumericIdentifiers: false)))
            return false;
        string withoutBuild = buildIndex < 0 ? value : value[..buildIndex];
        int prereleaseIndex = withoutBuild.IndexOf('-');
        string numeric = prereleaseIndex < 0 ? withoutBuild : withoutBuild[..prereleaseIndex];
        string[] parts = numeric.Split('.');
        if (parts.Length != 3 || parts.Any(part => part.Length == 0
            || (part.Length > 1 && part[0] == '0')
            || !part.All(character => character is >= '0' and <= '9')))
            return false;
        return prereleaseIndex < 0
            || IsIdentifierSequence(withoutBuild[(prereleaseIndex + 1)..], rejectLeadingZeroNumericIdentifiers: true);
    }

    private static bool IsIdentifierSequence(string value, bool rejectLeadingZeroNumericIdentifiers)
    {
        if (value.Length == 0)
            return false;
        foreach (string identifier in value.Split('.'))
        {
            if (identifier.Length == 0 || !identifier.All(character => character is >= 'a' and <= 'z'
                or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-'))
                return false;
            if (rejectLeadingZeroNumericIdentifiers && identifier.Length > 1
                && identifier[0] == '0' && identifier.All(character => character is >= '0' and <= '9'))
                return false;
        }
        return true;
    }

    public static bool IsBoundedText(string value, int maximumLength, bool allowEmpty)
    {
        if (value is null || value.Length > maximumLength || (!allowEmpty && string.IsNullOrWhiteSpace(value)))
            return false;
        return value.All(character => !char.IsControl(character) || character is '\r' or '\n' or '\t');
    }

    public static bool IsUnitRatio(double value) => double.IsFinite(value) && value is >= 0.0 and <= 1.0;
}
