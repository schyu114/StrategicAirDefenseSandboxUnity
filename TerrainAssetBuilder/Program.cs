using System.Drawing;
using System.Drawing.Imaging;
using System.IO.Compression;
using System.Net.Http;
using StrategicAirDefenseSandbox;

const int SrtmSamples = 3601;
const int LocalOutputSamples = 256;
const int TheaterOutputSamples = 512;
const int HighDefinitionTheaterOutputSamples = 1024;
if (args.Length == 1 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
{
    RunTerrainSamplingSelfTests();
    return;
}

var outputDirectory = args.Length > 0 ? args[0] : throw new ArgumentException("Missing output directory.");
Directory.CreateDirectory(outputDirectory);
var imageOutputDirectory = args.Length > 1 ? args[1] : throw new ArgumentException("Missing terrain-map image output directory.");
Directory.CreateDirectory(imageOutputDirectory);
var cacheDirectory = args.Length > 2 ? args[2] : Path.Combine(Path.GetTempPath(), "StrategicAirDefenseSandboxTerrainSource");
Directory.CreateDirectory(cacheDirectory);
var demOnly = args.Any(argument => string.Equals(argument, "--dem-only", StringComparison.OrdinalIgnoreCase));

var hgtProfiles = new[]
{
    new HgtProfile("seoul_gyeonggi", new[] { "N37E126" }),
    new HgtProfile("korean_east_coast", new[] { "N37E126", "N37E127" }),
    new HgtProfile("taiwan_strait", new[] { "N24E119", "N24E120", "N24E121" })
};
var theaterProfiles = new[]
{
    // Web Mercator z7: 约 14.1° × 9.0°，覆盖朝鲜半岛、日本海和邻近陆海域。
    new TerrariumProfile("korea_japan_theater", 7, 106, 48, 5, 4, TheaterOutputSamples, 8),
    // Web Mercator z7: 约 11.25° × 6.5°，覆盖华南、台湾海峡与台湾北部。
    new TerrariumProfile("taiwan_south_china_theater", 7, 104, 53, 4, 3, TheaterOutputSamples, 8),
    // z6 的大范围底图；用于跨数千公里部署远程预警、反导和洲际弹道导弹。
    new TerrariumProfile("east_asia_west_pacific", 6, 51, 23, 6, 5, TheaterOutputSamples, 7),
    // 新增战区只使用 DEM。战略图会从 DEM 直接绘制可缩放的战术等高线，不再下载
    // OpenTopoMap 这类导航式底图图片；高分辨率高程留给雷达/命中/飞行高度计算。
    new TerrariumProfile("russia_ukraine_theater", 8, 145, 82, 13, 12, HighDefinitionTheaterOutputSamples, 0),
    new TerrariumProfile("caucasus_mountains", 8, 154, 91, 11, 7, HighDefinitionTheaterOutputSamples, 0),
    new TerrariumProfile("english_channel", 8, 123, 84, 9, 5, HighDefinitionTheaterOutputSamples, 0)
};
var resolvedTheaterProfiles = theaterProfiles
    .Select(profile =>
    {
        var frame = CreateTerrariumMapFrame(profile);
        var mapCoverage = GetMapGeographicBounds(frame);
        var tileRectangle = GetTerrariumTileRectangle(mapCoverage, profile.Zoom);
        return new ResolvedTerrariumProfile(profile, frame, tileRectangle, TerrariumTileRectangleBounds(tileRectangle));
    })
    .ToArray();
var localTopographicProfiles = new[]
{
    // 小/中型预设也直接显示实地底图，避免默认演示战场回退到低分辨率的程序化纹理。
    new GeographicTopographicProfile("seoul_gyeonggi", 37, 38, 126, 127, 11),
    new GeographicTopographicProfile("korean_east_coast", 37, 38, 126, 128, 11),
    new GeographicTopographicProfile("taiwan_strait", 24, 25, 119, 122, 11)
};

using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
// 离线构建阶段一次性拉取公开瓦片；EXE 运行时不会联网，也不会向底图服务泄露战局位置。
client.DefaultRequestHeaders.UserAgent.ParseAdd("StrategicAirDefenseSandbox/1.0 (offline terrain preset builder)");
foreach (var profile in hgtProfiles)
{
    var frame = CreateHgtMapFrame(profile);
    var mapCoverage = GetMapGeographicBounds(frame);
    var sourceTiles = GetHgtTileRectangle(mapCoverage);
    var sourceBounds = HgtTileRectangleBounds(sourceTiles);
    var elevations = new short[LocalOutputSamples * LocalOutputSamples];
    var sourceTilesForLatitude = new Dictionary<int, short[]>();
    var activeLatitudeTile = int.MinValue;

    for (var targetY = 0; targetY < LocalOutputSamples; targetY++)
    {
        var mapYKm = targetY / (double)(LocalOutputSamples - 1) * frame.HeightKm;
        var rowCoordinate = frame.MapKilometersToGeographic(frame.WidthKm / 2.0, mapYKm);
        var latitudeTile = (int)Math.Floor(rowCoordinate.LatitudeDegrees);
        if (latitudeTile != activeLatitudeTile)
        {
            sourceTilesForLatitude.Clear();
            activeLatitudeTile = latitudeTile;
            for (var longitudeTile = sourceTiles.WestTile; longitudeTile <= sourceTiles.EastTile; longitudeTile++)
            {
                var tile = FormatHgtTile(latitudeTile, longitudeTile);
                var fileName = tile + ".hgt.gz";
                var localFile = Path.Combine(cacheDirectory, fileName);
                if (!File.Exists(localFile) || new FileInfo(localFile).Length == 0)
                {
                    var url = $"https://s3.amazonaws.com/elevation-tiles-prod/skadi/{tile[..3]}/{fileName}";
                    Console.WriteLine("Downloading " + url);
                    await DownloadAsync(client, url, localFile);
                }
                sourceTilesForLatitude[longitudeTile] = await ReadHgtAsync(localFile);
            }
        }

        for (var targetX = 0; targetX < LocalOutputSamples; targetX++)
        {
            var mapXKm = targetX / (double)(LocalOutputSamples - 1) * frame.WidthKm;
            var coordinate = frame.MapKilometersToGeographic(mapXKm, mapYKm);
            var longitudeTile = (int)Math.Floor(coordinate.LongitudeDegrees);
            if (!sourceTilesForLatitude.TryGetValue(longitudeTile, out var sourceTile))
                throw new InvalidDataException($"HGT tile coverage missed {coordinate} for {profile.Id}.");
            elevations[targetY * LocalOutputSamples + targetX] = SampleHgt(sourceTile, latitudeTile, longitudeTile, coordinate);
        }
    }
    WriteDem(
        Path.Combine(outputDirectory, profile.Id + ".dem"),
        LocalOutputSamples,
        LocalOutputSamples,
        sourceTiles.EastTile - sourceTiles.WestTile + 1,
        elevations,
        frame,
        TerrainSourceProjection.GeographicLatitudeLongitude,
        sourceBounds);
    Console.WriteLine($"Reprojected {profile.Id} HGT source to {frame.WidthKm:R}x{frame.HeightKm:R} km map frame centered at {frame.CenterLatitudeDegrees:R},{frame.CenterLongitudeDegrees:R}.");
}

if (!demOnly)
{
    foreach (var profile in localTopographicProfiles)
    {
        await WriteGeographicTopographicMapAsync(client, cacheDirectory, imageOutputDirectory, profile);
    }
}

var requestedTerrariumTiles = resolvedTheaterProfiles
    .SelectMany(resolved => Enumerable.Range(resolved.TileRectangle.NorthTile, resolved.TileRectangle.SouthTile - resolved.TileRectangle.NorthTile + 1)
        .SelectMany(y => Enumerable.Range(resolved.TileRectangle.WestTile, resolved.TileRectangle.EastTile - resolved.TileRectangle.WestTile + 1)
            .Select(x => new TerrariumTileId(resolved.Profile.Zoom, x, y))))
    .Distinct()
    .ToArray();
Console.WriteLine("Preparing " + requestedTerrariumTiles.Length + " elevation tiles with two download workers.");
await Parallel.ForEachAsync(
    requestedTerrariumTiles,
    new ParallelOptions { MaxDegreeOfParallelism = 2 },
    async (tile, cancellationToken) =>
    {
        var localFile = Path.Combine(cacheDirectory, $"{tile.Zoom}_{tile.X}_{tile.Y}.png");
        if (IsUsableTerrariumTile(localFile))
            return;
        var url = $"https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{tile.Zoom}/{tile.X}/{tile.Y}.png";
        Console.WriteLine("Downloading " + url);
        await DownloadAsync(client, url, localFile, cancellationToken);
    });

var terrariumTiles = new Dictionary<string, short[]>(StringComparer.Ordinal);
foreach (var tile in requestedTerrariumTiles)
{
    var key = $"{tile.Zoom}_{tile.X}_{tile.Y}";
    terrariumTiles[key] = ReadTerrarium(Path.Combine(cacheDirectory, key + ".png"));
}

foreach (var resolved in resolvedTheaterProfiles)
{
    var profile = resolved.Profile;
    var frame = resolved.Frame;
    var elevations = new short[profile.OutputSamples * profile.OutputSamples];
    for (var targetY = 0; targetY < profile.OutputSamples; targetY++)
    {
        var mapYKm = targetY / (double)(profile.OutputSamples - 1) * frame.HeightKm;
        for (var targetX = 0; targetX < profile.OutputSamples; targetX++)
        {
            var mapXKm = targetX / (double)(profile.OutputSamples - 1) * frame.WidthKm;
            var coordinate = frame.MapKilometersToGeographic(mapXKm, mapYKm);
            elevations[targetY * profile.OutputSamples + targetX] = SampleTerrarium(profile.Zoom, coordinate, terrariumTiles);
        }
    }
    WriteDem(
        Path.Combine(outputDirectory, profile.Id + ".dem"),
        profile.OutputSamples,
        profile.OutputSamples,
        resolved.TileRectangle.EastTile - resolved.TileRectangle.WestTile + 1,
        elevations,
        frame,
        TerrainSourceProjection.WebMercator,
        resolved.SourceBounds);
    Console.WriteLine($"Reprojected {profile.Id} Terrarium source to {frame.WidthKm:R}x{frame.HeightKm:R} km map frame centered at {frame.CenterLatitudeDegrees:R},{frame.CenterLongitudeDegrees:R}.");

    if (demOnly || profile.TopographicZoom <= profile.Zoom)
    {
        Console.WriteLine("Wrote DEM-only tactical terrain for " + profile.Id);
        continue;
    }

    var topographicScale = 1 << (profile.TopographicZoom - profile.Zoom);
    var topographicWidthTiles = (resolved.TileRectangle.EastTile - resolved.TileRectangle.WestTile + 1) * topographicScale;
    var topographicHeightTiles = (resolved.TileRectangle.SouthTile - resolved.TileRectangle.NorthTile + 1) * topographicScale;
    using var stitched = new Bitmap(topographicWidthTiles * 256, topographicHeightTiles * 256, PixelFormat.Format24bppRgb);
    using var graphics = Graphics.FromImage(stitched);
    graphics.Clear(Color.White);
    for (var tileY = 0; tileY < topographicHeightTiles; tileY++)
    for (var tileX = 0; tileX < topographicWidthTiles; tileX++)
    {
        var x = resolved.TileRectangle.WestTile * topographicScale + tileX;
        var y = resolved.TileRectangle.NorthTile * topographicScale + tileY;
        var mapFile = Path.Combine(cacheDirectory, $"opentopo_{profile.TopographicZoom}_{x}_{y}.png");
        if (!File.Exists(mapFile) || new FileInfo(mapFile).Length == 0)
        {
            var mapUrl = $"https://tile.opentopomap.org/{profile.TopographicZoom}/{x}/{y}.png";
            Console.WriteLine("Downloading " + mapUrl);
            await DownloadAsync(client, mapUrl, mapFile);
        }
        using var tile = new Bitmap(mapFile);
        graphics.DrawImageUnscaled(tile, tileX * 256, tileY * 256);
    }
    stitched.Save(Path.Combine(imageOutputDirectory, profile.Id + ".png"), ImageFormat.Png);
    Console.WriteLine("Wrote terrain map image for " + profile.Id);
}

return;

static async Task DownloadAsync(HttpClient client, string url, string destination, CancellationToken cancellationToken = default)
{
    var temporary = destination + ".download";
    if (File.Exists(temporary))
        File.Delete(temporary);
    await using (var input = await client.GetStreamAsync(url, cancellationToken))
    await using (var output = File.Create(temporary))
        await input.CopyToAsync(output, cancellationToken);
    File.Move(temporary, destination, overwrite: true);
}

static bool IsUsableTerrariumTile(string path)
{
    if (!File.Exists(path) || new FileInfo(path).Length < 512)
        return false;
    try
    {
        using var bitmap = new Bitmap(path);
        return bitmap.Width == 256 && bitmap.Height == 256;
    }
    catch (ArgumentException)
    {
        return false;
    }
}

static TerrainMapFrame CreateHgtMapFrame(HgtProfile profile)
{
    var geographicBounds = HgtProfileTileBounds(profile);
    return CreateMapFrame(profile.Id,
        (geographicBounds.SouthLatitudeDegrees + geographicBounds.NorthLatitudeDegrees) / 2.0,
        (geographicBounds.WestLongitudeDegrees + geographicBounds.EastLongitudeDegrees) / 2.0);
}

static TerrainMapFrame CreateTerrariumMapFrame(TerrariumProfile profile)
{
    var tileCount = 1 << profile.Zoom;
    var centerTileX = profile.X + profile.WidthTiles / 2.0;
    var centerTileY = profile.Y + profile.HeightTiles / 2.0;
    var centerLongitude = centerTileX / tileCount * 360.0 - 180.0;
    var centerLatitude = TileYToLatitude(centerTileY, tileCount);
    return CreateMapFrame(profile.Id, centerLatitude, centerLongitude);
}

static TerrainMapFrame CreateMapFrame(string profileId, double centerLatitude, double centerLongitude)
{
    var preset = DataCatalog.BattlefieldPresets.Single(candidate =>
        string.Equals(candidate.TerrainProfileId, profileId, StringComparison.OrdinalIgnoreCase));
    return new TerrainMapFrame(preset.WidthKm, preset.HeightKm, centerLatitude, centerLongitude);
}

static TerrainGeographicBounds GetMapGeographicBounds(TerrainMapFrame frame)
{
    var southwest = frame.MapKilometersToGeographic(0.0, 0.0);
    var northeast = frame.MapKilometersToGeographic(frame.WidthKm, frame.HeightKm);
    return new TerrainGeographicBounds(
        southwest.LatitudeDegrees,
        northeast.LatitudeDegrees,
        southwest.LongitudeDegrees,
        northeast.LongitudeDegrees);
}

static TerrainGeographicBounds HgtProfileTileBounds(HgtProfile profile)
{
    var parsed = profile.Tiles.Select(ParseHgtTile).ToArray();
    var west = parsed.Min(tile => tile.Longitude);
    var east = parsed.Max(tile => tile.Longitude) + 1.0;
    var south = parsed.Min(tile => tile.Latitude);
    var north = parsed.Max(tile => tile.Latitude) + 1.0;
    return new TerrainGeographicBounds(south, north, west, east);
}

static (int Latitude, int Longitude) ParseHgtTile(string tile)
{
    if (tile.Length != 7
        || (tile[0] != 'N' && tile[0] != 'S')
        || (tile[3] != 'E' && tile[3] != 'W'))
        throw new InvalidDataException("Unexpected HGT tile identifier: " + tile);
    var latitude = int.Parse(tile.AsSpan(1, 2), System.Globalization.CultureInfo.InvariantCulture);
    var longitude = int.Parse(tile.AsSpan(4, 3), System.Globalization.CultureInfo.InvariantCulture);
    return (tile[0] == 'S' ? -latitude : latitude, tile[3] == 'W' ? -longitude : longitude);
}

static HgtTileRectangle GetHgtTileRectangle(TerrainGeographicBounds bounds)
{
    if (!bounds.IsValid)
        throw new InvalidDataException("Invalid HGT map bounds: " + bounds);
    return new HgtTileRectangle(
        (int)Math.Floor(bounds.WestLongitudeDegrees),
        (int)Math.Floor(bounds.EastLongitudeDegrees),
        (int)Math.Floor(bounds.SouthLatitudeDegrees),
        (int)Math.Floor(bounds.NorthLatitudeDegrees));
}

static TerrainGeographicBounds HgtTileRectangleBounds(HgtTileRectangle rectangle) =>
    new(rectangle.SouthTile, rectangle.NorthTile + 1.0, rectangle.WestTile, rectangle.EastTile + 1.0);

static string FormatHgtTile(int latitudeTile, int longitudeTile)
{
    var latitudeHemisphere = latitudeTile < 0 ? 'S' : 'N';
    var longitudeHemisphere = longitudeTile < 0 ? 'W' : 'E';
    return $"{latitudeHemisphere}{Math.Abs(latitudeTile):D2}{longitudeHemisphere}{Math.Abs(longitudeTile):D3}";
}

static short SampleHgt(short[] elevations, int latitudeTile, int longitudeTile, TerrainGeographicCoordinate coordinate)
{
    var x = Math.Clamp((coordinate.LongitudeDegrees - longitudeTile) * (SrtmSamples - 1), 0.0, SrtmSamples - 1.0);
    var y = Math.Clamp((latitudeTile + 1.0 - coordinate.LatitudeDegrees) * (SrtmSamples - 1), 0.0, SrtmSamples - 1.0);
    var x0 = (int)Math.Floor(x);
    var y0 = (int)Math.Floor(y);
    var x1 = Math.Min(SrtmSamples - 1, x0 + 1);
    var y1 = Math.Min(SrtmSamples - 1, y0 + 1);
    var fx = x - x0;
    var fy = y - y0;
    if (!TerrainElevationData.TryInterpolateBilinear(
            elevations[y0 * SrtmSamples + x0],
            elevations[y0 * SrtmSamples + x1],
            elevations[y1 * SrtmSamples + x0],
            elevations[y1 * SrtmSamples + x1],
            fx,
            fy,
            out double elevationMeters))
        return TerrainElevationData.NoDataValueMeters;
    return (short)Math.Clamp(Math.Round(elevationMeters), short.MinValue + 2.0, short.MaxValue);
}

static TerrariumTileRectangle GetTerrariumTileRectangle(TerrainGeographicBounds bounds, int zoom)
{
    if (!bounds.IsValid)
        throw new InvalidDataException("Invalid Terrarium map bounds: " + bounds);
    var tileCount = 1 << zoom;
    var worldPixelWidth = 256.0 * tileCount;
    var leftSample = LongitudeToPixelX(bounds.WestLongitudeDegrees, worldPixelWidth) - 0.5;
    var rightSample = LongitudeToPixelX(bounds.EastLongitudeDegrees, worldPixelWidth) - 0.5;
    var topSample = LatitudeToPixelY(bounds.NorthLatitudeDegrees, worldPixelWidth) - 0.5;
    var bottomSample = LatitudeToPixelY(bounds.SouthLatitudeDegrees, worldPixelWidth) - 0.5;
    var westTile = Math.Max(0, FloorDiv((int)Math.Floor(leftSample), 256));
    var eastTile = Math.Min(tileCount - 1, FloorDiv((int)Math.Floor(rightSample) + 1, 256));
    var northTile = Math.Max(0, FloorDiv((int)Math.Floor(topSample), 256));
    var southTile = Math.Min(tileCount - 1, FloorDiv((int)Math.Floor(bottomSample) + 1, 256));
    return new TerrariumTileRectangle(zoom, westTile, eastTile, northTile, southTile);
}

static TerrainGeographicBounds TerrariumTileRectangleBounds(TerrariumTileRectangle rectangle)
{
    var tileCount = 1 << rectangle.Zoom;
    var west = rectangle.WestTile / (double)tileCount * 360.0 - 180.0;
    var east = (rectangle.EastTile + 1.0) / tileCount * 360.0 - 180.0;
    var north = TileYToLatitude(rectangle.NorthTile, tileCount);
    var south = TileYToLatitude(rectangle.SouthTile + 1.0, tileCount);
    return new TerrainGeographicBounds(south, north, west, east);
}

static double TileYToLatitude(double tileY, int tileCount) =>
    Math.Atan(Math.Sinh(Math.PI * (1.0 - 2.0 * tileY / tileCount))) * 180.0 / Math.PI;

static int FloorDiv(int value, int divisor)
{
    var quotient = value / divisor;
    var remainder = value % divisor;
    return remainder < 0 ? quotient - 1 : quotient;
}

static short SampleTerrarium(int zoom, TerrainGeographicCoordinate coordinate, IReadOnlyDictionary<string, short[]> tiles)
{
    var worldPixelWidth = 256.0 * (1 << zoom);
    var pixelX = LongitudeToPixelX(coordinate.LongitudeDegrees, worldPixelWidth) - 0.5;
    var pixelY = LatitudeToPixelY(coordinate.LatitudeDegrees, worldPixelWidth) - 0.5;
    var x0 = (int)Math.Floor(pixelX);
    var y0 = (int)Math.Floor(pixelY);
    var fx = pixelX - x0;
    var fy = pixelY - y0;
    if (!TerrainElevationData.TryInterpolateBilinear(
            SampleTerrariumPixel(zoom, x0, y0, tiles),
            SampleTerrariumPixel(zoom, x0 + 1, y0, tiles),
            SampleTerrariumPixel(zoom, x0, y0 + 1, tiles),
            SampleTerrariumPixel(zoom, x0 + 1, y0 + 1, tiles),
            fx,
            fy,
            out double elevationMeters))
        return TerrainElevationData.NoDataValueMeters;
    return (short)Math.Clamp(Math.Round(elevationMeters), short.MinValue + 2.0, short.MaxValue);
}

static short SampleTerrariumPixel(int zoom, int pixelX, int pixelY, IReadOnlyDictionary<string, short[]> tiles)
{
    var tileX = FloorDiv(pixelX, 256);
    var tileY = FloorDiv(pixelY, 256);
    var tileCount = 1 << zoom;
    if ((uint)tileX >= (uint)tileCount || (uint)tileY >= (uint)tileCount)
        throw new InvalidDataException($"Terrarium source coordinate lies outside the tile matrix: z={zoom}, pixel=({pixelX},{pixelY}).");
    var key = $"{zoom}_{tileX}_{tileY}";
    if (!tiles.TryGetValue(key, out var elevations))
        throw new InvalidDataException($"Terrarium tile coverage missed {key}.");
    var localX = pixelX - tileX * 256;
    var localY = pixelY - tileY * 256;
    return elevations[localY * 256 + localX];
}

static void WriteDem(
    string path,
    int width,
    int height,
    int sourceTileWidth,
    short[] elevations,
    TerrainMapFrame frame,
    TerrainSourceProjection sourceProjection,
    TerrainGeographicBounds sourceBounds)
{
    using var output = File.Create(path);
    using var writer = new BinaryWriter(output);
    writer.Write(new byte[] { (byte)'S', (byte)'A', (byte)'S', (byte)'D', (byte)'E', (byte)'M', (byte)'2', 0 });
    writer.Write(width);
    writer.Write(height);
    writer.Write(sourceTileWidth);
    writer.Write(frame.WidthKm);
    writer.Write(frame.HeightKm);
    writer.Write(frame.CenterLatitudeDegrees);
    writer.Write(frame.CenterLongitudeDegrees);
    writer.Write((byte)sourceProjection);
    writer.Write(sourceBounds.SouthLatitudeDegrees);
    writer.Write(sourceBounds.NorthLatitudeDegrees);
    writer.Write(sourceBounds.WestLongitudeDegrees);
    writer.Write(sourceBounds.EastLongitudeDegrees);
    foreach (var elevation in elevations)
        writer.Write(elevation);
    Console.WriteLine("Wrote " + path);
}

static async Task<short[]> ReadHgtAsync(string path)
{
    var result = new short[SrtmSamples * SrtmSamples];
    var bytes = new byte[result.Length * 2];
    await using var file = File.OpenRead(path);
    await using var gzip = new GZipStream(file, CompressionMode.Decompress);
    await gzip.ReadExactlyAsync(bytes);
    for (var index = 0; index < result.Length; index++)
        result[index] = (short)((bytes[index * 2] << 8) | bytes[index * 2 + 1]);
    return result;
}

static short[] ReadTerrarium(string path)
{
    using var bitmap = new Bitmap(path);
    if (bitmap.Width != 256 || bitmap.Height != 256)
        throw new InvalidDataException("Unexpected Terrarium tile dimensions.");
    var result = new short[256 * 256];
    for (var y = 0; y < 256; y++)
    for (var x = 0; x < 256; x++)
    {
        var pixel = bitmap.GetPixel(x, y);
        // Terrarium stores elevation in RGB. Alpha is a separate format feature
        // for Tilezen's Normal tiles and must not be interpreted as Terrarium void.
        result[y * 256 + x] = TerrainElevationData.DecodeTerrariumRgb(pixel.R, pixel.G, pixel.B);
    }
    return result;
}

static void RunTerrainSamplingSelfTests()
{
    const int zoom = 1;
    var tiles = new Dictionary<string, short[]>(StringComparer.Ordinal)
    {
        ["1_0_0"] = new short[256 * 256],
        ["1_1_0"] = new short[256 * 256],
        ["1_0_1"] = new short[256 * 256],
        ["1_1_1"] = new short[256 * 256]
    };
    var seamCoordinate = new TerrainGeographicCoordinate(0.0, 0.0);

    SetTerrariumPixel(tiles, zoom, 255, 255, 100);
    SetTerrariumPixel(tiles, zoom, 256, 255, 200);
    SetTerrariumPixel(tiles, zoom, 255, 256, 100);
    SetTerrariumPixel(tiles, zoom, 256, 256, 200);
    short seamElevation = SampleTerrarium(zoom, seamCoordinate, tiles);
    if (seamElevation != 150)
        throw new InvalidOperationException($"Terrarium samples must interpolate continuously across a four-tile seam; expected=150m, actual={seamElevation}m.");

    foreach (int pixelY in new[] { 255, 256 })
    foreach (int pixelX in new[] { 255, 256 })
        SetTerrariumPixel(tiles, zoom, pixelX, pixelY, 100);
    SetTerrariumPixel(tiles, zoom, 256, 256, short.MinValue + 1);
    short oneVoidElevation = SampleTerrarium(zoom, seamCoordinate, tiles);
    if (oneVoidElevation != 100)
        throw new InvalidOperationException($"One Terrarium void corner must not contaminate valid neighboring elevations; expected=100m, actual={oneVoidElevation}m.");

    foreach (int pixelY in new[] { 255, 256 })
    foreach (int pixelX in new[] { 255, 256 })
        SetTerrariumPixel(tiles, zoom, pixelX, pixelY, short.MinValue);
    short allVoidElevation = SampleTerrarium(zoom, seamCoordinate, tiles);
    if (allVoidElevation != short.MinValue)
        throw new InvalidOperationException($"A fully void Terrarium sample must retain the canonical NoData sentinel; expected={short.MinValue}, actual={allVoidElevation}.");

    foreach (int pixelY in new[] { 255, 256 })
    foreach (int pixelX in new[] { 255, 256 })
        SetTerrariumPixel(tiles, zoom, pixelX, pixelY, -11000);
    short deepWaterElevation = SampleTerrarium(zoom, seamCoordinate, tiles);
    if (deepWaterElevation != -11000)
        throw new InvalidOperationException($"Terrarium's documented deep-water range must remain a known elevation; expected=-11000m, actual={deepWaterElevation}m.");
    if (TerrainElevationData.DecodeTerrariumRgb(85, 8, 0) != -11000
        || !TerrainElevationData.IsNoDataElevation(TerrainElevationData.DecodeTerrariumRgb(0, 0, 0)))
        throw new InvalidOperationException("Terrarium RGB decoding must preserve the documented -11,000m range and map out-of-range black void pixels to the canonical sentinel.");

    var hgt = new short[SrtmSamples * SrtmSamples];
    Array.Fill(hgt, (short)100);
    const int hgtX0 = 1800;
    const int hgtY0 = 1800;
    hgt[(hgtY0 + 1) * SrtmSamples + hgtX0 + 1] = short.MinValue;
    var hgtCoordinate = new TerrainGeographicCoordinate(
        1.0 - 1800.5 / (SrtmSamples - 1),
        1800.5 / (SrtmSamples - 1));
    short hgtVoidElevation = SampleHgt(hgt, 0, 0, hgtCoordinate);
    if (hgtVoidElevation != 100)
        throw new InvalidOperationException($"SRTM HGT void corners must be excluded and valid neighbors renormalized; expected=100m, actual={hgtVoidElevation}m.");

    Console.WriteLine("TERRAIN-BUILDER-RESAMPLE-SELF-TEST PASSED: four-tile seam, Terrarium void normalization, all-void retention, deep-water validity, and HGT void normalization.");
}

static void SetTerrariumPixel(Dictionary<string, short[]> tiles, int zoom, int pixelX, int pixelY, short elevationMeters)
{
    var tileX = FloorDiv(pixelX, 256);
    var tileY = FloorDiv(pixelY, 256);
    var key = $"{zoom}_{tileX}_{tileY}";
    var localX = pixelX - tileX * 256;
    var localY = pixelY - tileY * 256;
    tiles[key][localY * 256 + localX] = elevationMeters;
}

static async Task WriteGeographicTopographicMapAsync(HttpClient client, string cacheDirectory, string imageOutputDirectory, GeographicTopographicProfile profile)
{
    var scale = 256d * (1 << profile.Zoom);
    var left = LongitudeToPixelX(profile.WestLongitude, scale);
    var right = LongitudeToPixelX(profile.EastLongitude, scale);
    var top = LatitudeToPixelY(profile.NorthLatitude, scale);
    var bottom = LatitudeToPixelY(profile.SouthLatitude, scale);
    var firstTileX = (int)Math.Floor(left / 256d);
    var lastTileX = (int)Math.Ceiling(right / 256d) - 1;
    var firstTileY = (int)Math.Floor(top / 256d);
    var lastTileY = (int)Math.Ceiling(bottom / 256d) - 1;
    var tilesWide = lastTileX - firstTileX + 1;
    var tilesHigh = lastTileY - firstTileY + 1;
    using var stitched = new Bitmap(tilesWide * 256, tilesHigh * 256, PixelFormat.Format24bppRgb);
    using var graphics = Graphics.FromImage(stitched);
    graphics.Clear(Color.White);
    for (var y = firstTileY; y <= lastTileY; y++)
    for (var x = firstTileX; x <= lastTileX; x++)
    {
        var tileFile = Path.Combine(cacheDirectory, $"opentopo_{profile.Zoom}_{x}_{y}.png");
        if (!File.Exists(tileFile) || new FileInfo(tileFile).Length == 0)
        {
            var mapUrl = $"https://tile.opentopomap.org/{profile.Zoom}/{x}/{y}.png";
            Console.WriteLine("Downloading " + mapUrl);
            await DownloadAsync(client, mapUrl, tileFile);
        }
        using var tile = new Bitmap(tileFile);
        graphics.DrawImageUnscaled(tile, (x - firstTileX) * 256, (y - firstTileY) * 256);
    }

    var outputWidth = Math.Max(1, (int)Math.Round(right - left));
    var outputHeight = Math.Max(1, (int)Math.Round(bottom - top));
    using var cropped = new Bitmap(outputWidth, outputHeight, PixelFormat.Format24bppRgb);
    using var cropGraphics = Graphics.FromImage(cropped);
    cropGraphics.DrawImage(
        stitched,
        new Rectangle(0, 0, outputWidth, outputHeight),
        (float)(left - firstTileX * 256d),
        (float)(top - firstTileY * 256d),
        (float)(right - left),
        (float)(bottom - top),
        GraphicsUnit.Pixel);
    cropped.Save(Path.Combine(imageOutputDirectory, profile.Id + ".png"), ImageFormat.Png);
    Console.WriteLine("Wrote terrain map image for " + profile.Id);
}

static double LongitudeToPixelX(double longitude, double scale) => (longitude + 180d) / 360d * scale;

static double LatitudeToPixelY(double latitude, double scale)
{
    var radians = Math.Clamp(latitude, -85.05112878, 85.05112878) * Math.PI / 180d;
    return (1d - Math.Log(Math.Tan(radians) + 1d / Math.Cos(radians)) / Math.PI) * .5d * scale;
}

sealed record HgtProfile(string Id, IReadOnlyList<string> Tiles);
sealed record TerrariumProfile(string Id, int Zoom, int X, int Y, int WidthTiles, int HeightTiles, int OutputSamples, int TopographicZoom);
sealed record HgtTileRectangle(int WestTile, int EastTile, int SouthTile, int NorthTile);
sealed record TerrariumTileRectangle(int Zoom, int WestTile, int EastTile, int NorthTile, int SouthTile);
sealed record ResolvedTerrariumProfile(TerrariumProfile Profile, TerrainMapFrame Frame, TerrariumTileRectangle TileRectangle, TerrainGeographicBounds SourceBounds);
sealed record TerrariumTileId(int Zoom, int X, int Y);
sealed record GeographicTopographicProfile(string Id, double SouthLatitude, double NorthLatitude, double WestLongitude, double EastLongitude, int Zoom);
