using System.Drawing;
using System.Drawing.Imaging;
using System.IO.Compression;
using System.Net.Http;

const int SrtmSamples = 3601;
const int LocalOutputSamples = 256;
const int TheaterOutputSamples = 512;
const int HighDefinitionTheaterOutputSamples = 1024;
var outputDirectory = args.Length > 0 ? args[0] : throw new ArgumentException("Missing output directory.");
Directory.CreateDirectory(outputDirectory);
var imageOutputDirectory = args.Length > 1 ? args[1] : throw new ArgumentException("Missing terrain-map image output directory.");
Directory.CreateDirectory(imageOutputDirectory);
var cacheDirectory = Path.Combine(Path.GetTempPath(), "StrategicAirDefenseSandboxTerrainSource");
Directory.CreateDirectory(cacheDirectory);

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
var hgtTiles = new Dictionary<string, short[]>();
foreach (var tile in hgtProfiles.SelectMany(profile => profile.Tiles).Distinct(StringComparer.OrdinalIgnoreCase))
{
    var fileName = tile + ".hgt.gz";
    var localFile = Path.Combine(cacheDirectory, fileName);
    if (!File.Exists(localFile) || new FileInfo(localFile).Length == 0)
    {
        var latitude = tile[..3];
        var url = $"https://s3.amazonaws.com/elevation-tiles-prod/skadi/{latitude}/{fileName}";
        Console.WriteLine("Downloading " + url);
        await DownloadAsync(client, url, localFile);
    }
    hgtTiles[tile] = await ReadHgtAsync(localFile);
}

foreach (var profile in hgtProfiles)
{
    var elevations = new short[LocalOutputSamples * LocalOutputSamples];
    for (var targetY = 0; targetY < LocalOutputSamples; targetY++)
    {
        // HGT 和纹理均以北端为第一行；战略图的 y=0 是地图底部，因此离线 DEM 要倒置。
        var sourceY = (int)Math.Round((1d - targetY / (double)(LocalOutputSamples - 1)) * (SrtmSamples - 1));
        for (var targetX = 0; targetX < LocalOutputSamples; targetX++)
        {
            var sourceX = (int)Math.Round(targetX / (double)(LocalOutputSamples - 1) * (profile.Tiles.Count * SrtmSamples - 1));
            var tileIndex = Math.Min(profile.Tiles.Count - 1, sourceX / SrtmSamples);
            elevations[targetY * LocalOutputSamples + targetX] = hgtTiles[profile.Tiles[tileIndex]][sourceY * SrtmSamples + sourceX % SrtmSamples];
        }
    }
    WriteDem(Path.Combine(outputDirectory, profile.Id + ".dem"), LocalOutputSamples, LocalOutputSamples, profile.Tiles.Count, elevations);
}

foreach (var profile in localTopographicProfiles)
{
    await WriteGeographicTopographicMapAsync(client, cacheDirectory, imageOutputDirectory, profile);
}

var requestedTerrariumTiles = theaterProfiles
    .SelectMany(profile => Enumerable.Range(profile.Y, profile.HeightTiles)
        .SelectMany(y => Enumerable.Range(profile.X, profile.WidthTiles)
            .Select(x => new TerrariumTileId(profile.Zoom, x, y))))
    .Distinct()
    .ToArray();
Console.WriteLine("Preparing " + requestedTerrariumTiles.Length + " elevation tiles with eight download workers.");
await Parallel.ForEachAsync(
    requestedTerrariumTiles,
    new ParallelOptions { MaxDegreeOfParallelism = 8 },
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

foreach (var profile in theaterProfiles)
{
    var elevations = new short[profile.OutputSamples * profile.OutputSamples];
    var sourceWidth = profile.WidthTiles * 256;
    var sourceHeight = profile.HeightTiles * 256;
    for (var targetY = 0; targetY < profile.OutputSamples; targetY++)
    {
        // Terrarium PNG 的第一行同样是北端；写入前翻转为战略图的南端起点。
        var sourceY = (int)Math.Round((1d - targetY / (double)(profile.OutputSamples - 1)) * (sourceHeight - 1));
        var tileY = profile.Y + sourceY / 256;
        var pixelY = sourceY % 256;
        for (var targetX = 0; targetX < profile.OutputSamples; targetX++)
        {
            var sourceX = (int)Math.Round(targetX / (double)(profile.OutputSamples - 1) * (sourceWidth - 1));
            var tileX = profile.X + sourceX / 256;
            var pixelX = sourceX % 256;
            elevations[targetY * profile.OutputSamples + targetX] = terrariumTiles[$"{profile.Zoom}_{tileX}_{tileY}"][pixelY * 256 + pixelX];
        }
    }
    WriteDem(Path.Combine(outputDirectory, profile.Id + ".dem"), profile.OutputSamples, profile.OutputSamples, profile.WidthTiles, elevations);

    if (profile.TopographicZoom <= profile.Zoom)
    {
        Console.WriteLine("Wrote DEM-only tactical terrain for " + profile.Id);
        continue;
    }

    var topographicScale = 1 << (profile.TopographicZoom - profile.Zoom);
    var topographicWidthTiles = profile.WidthTiles * topographicScale;
    var topographicHeightTiles = profile.HeightTiles * topographicScale;
    using var stitched = new Bitmap(topographicWidthTiles * 256, topographicHeightTiles * 256, PixelFormat.Format24bppRgb);
    using var graphics = Graphics.FromImage(stitched);
    graphics.Clear(Color.White);
    for (var tileY = 0; tileY < topographicHeightTiles; tileY++)
    for (var tileX = 0; tileX < topographicWidthTiles; tileX++)
    {
        var x = profile.X * topographicScale + tileX;
        var y = profile.Y * topographicScale + tileY;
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

static void WriteDem(string path, int width, int height, int sourceTileWidth, short[] elevations)
{
    using var output = File.Create(path);
    using var writer = new BinaryWriter(output);
    writer.Write(new byte[] { (byte)'S', (byte)'A', (byte)'S', (byte)'D', (byte)'E', (byte)'M', (byte)'1', 0 });
    writer.Write(width);
    writer.Write(height);
    writer.Write(sourceTileWidth);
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
        var elevation = pixel.R * 256d + pixel.G + pixel.B / 256d - 32768d;
        result[y * 256 + x] = (short)Math.Clamp(Math.Round(elevation), short.MinValue + 1, short.MaxValue);
    }
    return result;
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
sealed record TerrariumTileId(int Zoom, int X, int Y);
sealed record GeographicTopographicProfile(string Id, double SouthLatitude, double NorthLatitude, double WestLongitude, double EastLongitude, int Zoom);
