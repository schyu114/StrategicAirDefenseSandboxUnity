using System.IO;
using System.Reflection;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// 内置、离线的低分辨率 DEM。原始高程来自公开的 SRTM 或 Terrarium 高程瓦片，经下采样后随
/// 本地 EXE 发布；它不是在线地图瓦片，也不会在运行时向第三方服务发送战局或位置。
/// </summary>
public sealed class TerrainProfile
{
    private readonly short[] _elevationsMeters;

    internal TerrainProfile(string id, string name, string attribution, int width, int height, short[] elevationsMeters)
    {
        Id = id;
        Name = name;
        Attribution = attribution;
        Width = width;
        Height = height;
        _elevationsMeters = elevationsMeters;
    }

    public string Id { get; }
    public string Name { get; }
    public string Attribution { get; }
    public int Width { get; }
    public int Height { get; }

    public TerrainSample SampleNormalized(double normalizedX, double normalizedY)
    {
        var x = Math.Clamp(normalizedX, 0, 1) * (Width - 1);
        var y = Math.Clamp(normalizedY, 0, 1) * (Height - 1);
        var x0 = (int)Math.Floor(x);
        var y0 = (int)Math.Floor(y);
        var x1 = Math.Min(Width - 1, x0 + 1);
        var y1 = Math.Min(Height - 1, y0 + 1);
        var fx = x - x0;
        var fy = y - y0;
        var top = Lerp(_elevationsMeters[y0 * Width + x0], _elevationsMeters[y0 * Width + x1], fx);
        var bottom = Lerp(_elevationsMeters[y1 * Width + x0], _elevationsMeters[y1 * Width + x1], fx);
        var elevationMeters = Lerp(top, bottom, fy);
        // SRTM 的 NoData 值为 -32768；在低分辨率海岸像元中把它当作水面而不是虚构深坑。
        if (elevationMeters < -10000)
            elevationMeters = -1;
        var water = elevationMeters <= 0 ? 1d : 0d;
        var elevationKm = Math.Max(0, elevationMeters) / 1000d;
        var surface = water >= .5 ? TerrainSurface.Water : elevationKm >= .05 ? TerrainSurface.Highland : TerrainSurface.Plain;
        return new TerrainSample(surface, elevationKm, 0, water);
    }

    private static double Lerp(double from, double to, double amount) => from + (to - from) * amount;
}

public static class TerrainProfiles
{
    private sealed record ProfileMetadata(string Name, string Attribution);

    private static readonly IReadOnlyDictionary<string, ProfileMetadata> Metadata = new Dictionary<string, ProfileMetadata>(StringComparer.OrdinalIgnoreCase)
    {
        ["seoul_gyeonggi"] = new("首尔—京畿湾", "NASA SRTM 1 arc-second DEM（公开高程数据；源瓦片 N37E126）"),
        ["korean_east_coast"] = new("朝鲜半岛中部东岸", "NASA SRTM 1 arc-second DEM（公开高程数据；源瓦片 N37E126、N37E127）"),
        ["taiwan_strait"] = new("台湾海峡北段", "NASA SRTM 1 arc-second DEM（公开高程数据；源瓦片 N24E119、N24E120、N24E121）"),
        ["korea_japan_theater"] = new("朝鲜半岛—日本海", "AWS elevation-tiles-prod Terrarium（公开数字高程瓦片；离线下采样）"),
        ["taiwan_south_china_theater"] = new("华南—台湾海峡", "AWS elevation-tiles-prod Terrarium（公开数字高程瓦片；离线下采样）"),
        ["east_asia_west_pacific"] = new("东亚—西太平洋", "AWS elevation-tiles-prod Terrarium（公开数字高程瓦片；离线下采样）"),
        ["russia_ukraine_theater"] = new("俄乌—黑海北部", "公开数字高程瓦片（离线 1024×1024 DEM；可由 USGS EarthExplorer 的 SRTM 1 arc-second 产品复核/替换）"),
        ["caucasus_mountains"] = new("高加索山脉", "公开数字高程瓦片（离线 1024×1024 DEM；可由 USGS EarthExplorer 的 SRTM 1 arc-second 产品复核/替换）"),
        ["english_channel"] = new("英吉利海峡", "公开数字高程瓦片（离线 1024×1024 DEM；可由 USGS EarthExplorer 的 SRTM 1 arc-second 产品复核/替换）")
    };

    private static readonly Dictionary<string, TerrainProfile> Loaded = new(StringComparer.OrdinalIgnoreCase);

    public static bool TryGet(string? id, out TerrainProfile? profile)
    {
        profile = null;
        if (string.IsNullOrWhiteSpace(id) || !Metadata.TryGetValue(id, out var metadata))
            return false;
        if (Loaded.TryGetValue(id, out var cached))
        {
            profile = cached;
            return true;
        }

        var resourceName = "StrategicAirDefenseSandbox.Terrain." + id + ".dem";
        using var stream = typeof(TerrainProfiles).Assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
            return false;
        using var reader = new BinaryReader(stream);
        var signature = new string(reader.ReadChars(8));
        if (signature != "SASDEM1\0")
            return false;
        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        _ = reader.ReadInt32(); // 源 HGT 横向瓦片数，仅用于文件自描述。
        if (width < 2 || height < 2 || width > 4096 || height > 4096)
            return false;
        var elevations = new short[width * height];
        for (var index = 0; index < elevations.Length; index++)
            elevations[index] = reader.ReadInt16();
        profile = new TerrainProfile(
            id,
            metadata.Name,
            metadata.Attribution,
            width,
            height,
            elevations);
        Loaded[id] = profile;
        return true;
    }
}
