using System.IO;
using System.Reflection;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// 内置、离线的低分辨率 DEM。原始高程来自公开的 SRTM 或 Terrarium 高程瓦片，经下采样后随
/// 本地 EXE 发布；它不是在线地图瓦片，也不会在运行时向第三方服务发送战局或位置。
/// </summary>
public sealed class TerrainProfile
{
    private static readonly TerrainSample InvalidCoordinateSample = new(
        TerrainSurface.Unknown, 0, 0, 0, TerrainSampleStatus.InvalidCoordinate);
    private static readonly TerrainSample OutsideCoverageSample = new(
        TerrainSurface.Unknown, 0, 0, 0, TerrainSampleStatus.OutsideCoverage);
    private static readonly TerrainSample NoDataSample = new(
        TerrainSurface.Unknown, 0, 0, 0, TerrainSampleStatus.NoData);
    private readonly short[] _elevationsMeters;

    internal TerrainProfile(
        string id,
        string name,
        string attribution,
        int width,
        int height,
        short[] elevationsMeters,
        TerrainMapFrame? mapFrame = null,
        TerrainSourceProjection sourceProjection = TerrainSourceProjection.Unknown,
        TerrainGeographicBounds? sourceBounds = null)
    {
        Id = id;
        Name = name;
        Attribution = attribution;
        Width = width;
        Height = height;
        _elevationsMeters = elevationsMeters;
        MapFrame = mapFrame;
        SourceProjection = sourceProjection;
        SourceBounds = sourceBounds;
    }

    public string Id { get; }
    public string Name { get; }
    public string Attribution { get; }
    public int Width { get; }
    public int Height { get; }
    public TerrainMapFrame? MapFrame { get; }
    public TerrainSourceProjection SourceProjection { get; }
    public TerrainGeographicBounds? SourceBounds { get; }

    /// <summary>Returns an isolated copy for authoring/export; simulation sampling keeps the cached grid private.</summary>
    public short[] CopyElevationGridMeters() => (short[])_elevationsMeters.Clone();

    public TerrainGeographicCoordinate MapKilometersToGeographic(double xKm, double yKm)
    {
        if (MapFrame is not { } frame)
            throw new InvalidOperationException($"Terrain profile '{Id}' has no georeferenced map frame.");
        return frame.MapKilometersToGeographic(xKm, yKm);
    }

    public TerrainSample SampleNormalized(double normalizedX, double normalizedY)
    {
        if (!double.IsFinite(normalizedX) || !double.IsFinite(normalizedY))
            return InvalidCoordinateSample;
        if (normalizedX < 0.0 || normalizedX > 1.0 || normalizedY < 0.0 || normalizedY > 1.0)
            return OutsideCoverageSample;

        var x = normalizedX * (Width - 1);
        var y = normalizedY * (Height - 1);
        var x0 = (int)Math.Floor(x);
        var y0 = (int)Math.Floor(y);
        var x1 = Math.Min(Width - 1, x0 + 1);
        var y1 = Math.Min(Height - 1, y0 + 1);
        var fx = x - x0;
        var fy = y - y0;
        short topLeft = _elevationsMeters[y0 * Width + x0];
        short topRight = _elevationsMeters[y0 * Width + x1];
        short bottomLeft = _elevationsMeters[y1 * Width + x0];
        short bottomRight = _elevationsMeters[y1 * Width + x1];

        // Terrain sampling is shared by map rendering, radar rays and flight
        // clearance checks. Keep the normal (all-valid) path identical to the
        // original bilinear interpolation and avoid the NoData weight/divide work
        // for the overwhelming majority of samples.
        if (!TerrainElevationData.IsNoDataElevation(topLeft)
            && !TerrainElevationData.IsNoDataElevation(topRight)
            && !TerrainElevationData.IsNoDataElevation(bottomLeft)
            && !TerrainElevationData.IsNoDataElevation(bottomRight))
        {
            var top = Lerp(topLeft, topRight, fx);
            var bottom = Lerp(bottomLeft, bottomRight, fx);
            return CreateTerrainSample(Lerp(top, bottom, fy));
        }

        // SRTM's exact -32768 void marker (and the older Terrarium decode's
        // -32767 marker) are not elevations. Do not use a broad negative-height
        // threshold here: Terrarium legitimately represents bathymetry down to
        // -11,000m. Normalize only the four bilinear support weights that exist.
        if (!TerrainElevationData.TryInterpolateBilinear(
                topLeft, topRight, bottomLeft, bottomRight, fx, fy, out double weightedElevationMeters))
            return NoDataSample;
        return CreateTerrainSample(weightedElevationMeters);
    }

    private static TerrainSample CreateTerrainSample(double elevationMeters)
    {
        var water = elevationMeters <= 0 ? 1d : 0d;
        var elevationKm = Math.Max(0, elevationMeters) / 1000d;
        var surface = water >= .5 ? TerrainSurface.Water : elevationKm >= .05 ? TerrainSurface.Highland : TerrainSurface.Plain;
        return new TerrainSample(surface, elevationKm, 0, water);
    }

    private static double Lerp(double from, double to, double amount) => from + (to - from) * amount;

}

/// <summary>
/// Shared elevation encoding and void semantics for offline DEM construction and
/// runtime sampling. SRTM HGT reserves -32768; -32767 is retained as a legacy
/// Terrarium decode sentinel from earlier builder versions.
/// </summary>
public static class TerrainElevationData
{
    public const short NoDataValueMeters = short.MinValue;
    public const short LegacyNoDataValueMeters = short.MinValue + 1;
    public const double TerrariumMinimumElevationMeters = -11000.0;
    public const double TerrariumMaximumElevationMeters = 8900.0;

    public static bool IsNoDataElevation(short elevationMeters) =>
        elevationMeters == NoDataValueMeters || elevationMeters == LegacyNoDataValueMeters;

    /// <summary>Terrarium height is encoded in RGB. Its alpha channel is not a no-data mask.</summary>
    public static short DecodeTerrariumRgb(byte red, byte green, byte blue)
    {
        double elevationMeters = red * 256.0 + green + blue / 256.0 - 32768.0;
        if (elevationMeters < TerrariumMinimumElevationMeters
            || elevationMeters > TerrariumMaximumElevationMeters)
            return NoDataValueMeters;
        return (short)Math.Round(elevationMeters);
    }

    /// <summary>
    /// Bilinear interpolation that ignores only the explicit void sentinels and
    /// renormalizes the remaining corner weights. Returns false when all support
    /// is void or has zero interpolation weight.
    /// </summary>
    public static bool TryInterpolateBilinear(
        short topLeft,
        short topRight,
        short bottomLeft,
        short bottomRight,
        double fractionX,
        double fractionY,
        out double elevationMeters)
    {
        elevationMeters = 0.0;
        if (!double.IsFinite(fractionX) || !double.IsFinite(fractionY)
            || fractionX < 0.0 || fractionX > 1.0
            || fractionY < 0.0 || fractionY > 1.0)
            return false;

        double validWeight = 0.0;
        double weightedElevation = 0.0;
        Accumulate(topLeft, (1.0 - fractionX) * (1.0 - fractionY), ref validWeight, ref weightedElevation);
        Accumulate(topRight, fractionX * (1.0 - fractionY), ref validWeight, ref weightedElevation);
        Accumulate(bottomLeft, (1.0 - fractionX) * fractionY, ref validWeight, ref weightedElevation);
        Accumulate(bottomRight, fractionX * fractionY, ref validWeight, ref weightedElevation);
        if (validWeight <= 0.0)
            return false;

        elevationMeters = weightedElevation / validWeight;
        return double.IsFinite(elevationMeters);
    }

    private static void Accumulate(short value, double weight, ref double validWeight, ref double weightedElevation)
    {
        if (IsNoDataElevation(value) || weight <= 0.0)
            return;
        validWeight += weight;
        weightedElevation += value * weight;
    }
}

public static class TerrainProfiles
{
    private sealed record ProfileMetadata(string Name, string Attribution);

    private static readonly IReadOnlyDictionary<string, ProfileMetadata> Metadata = new Dictionary<string, ProfileMetadata>(StringComparer.OrdinalIgnoreCase)
    {
        ["seoul_gyeonggi"] = new("首尔—京畿湾", "NASA SRTM 1 arc-second 数据（AWS elevation-tiles-prod/skadi 镜像；按地图公里框架重采样）"),
        ["korean_east_coast"] = new("朝鲜半岛中部东岸", "NASA SRTM 1 arc-second 数据（AWS elevation-tiles-prod/skadi 镜像；按地图公里框架重采样）"),
        ["taiwan_strait"] = new("台湾海峡北段", "NASA SRTM 1 arc-second 数据（AWS elevation-tiles-prod/skadi 镜像；按地图公里框架重采样）"),
        ["korea_japan_theater"] = new("朝鲜半岛—日本海", "AWS elevation-tiles-prod Terrarium（Web Mercator 源瓦片；按地图公里框架离线重采样）"),
        ["taiwan_south_china_theater"] = new("华南—台湾海峡", "AWS elevation-tiles-prod Terrarium（Web Mercator 源瓦片；按地图公里框架离线重采样）"),
        ["east_asia_west_pacific"] = new("东亚—西太平洋", "AWS elevation-tiles-prod Terrarium（Web Mercator 源瓦片；按地图公里框架离线重采样）"),
        ["russia_ukraine_theater"] = new("俄乌—黑海北部", "AWS elevation-tiles-prod Terrarium（Web Mercator z8 源瓦片；按地图公里框架离线重采样，非 EarthExplorer 原始文件）"),
        ["caucasus_mountains"] = new("高加索山脉", "AWS elevation-tiles-prod Terrarium（Web Mercator z8 源瓦片；按地图公里框架离线重采样，非 EarthExplorer 原始文件）"),
        ["english_channel"] = new("英吉利海峡", "AWS elevation-tiles-prod Terrarium（Web Mercator z8 源瓦片；按地图公里框架离线重采样，非 EarthExplorer 原始文件）")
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
        if (signature != "SASDEM1\0" && signature != "SASDEM2\0")
            return false;
        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        _ = reader.ReadInt32(); // 源瓦片横向覆盖数，仅用于文件自描述。
        if (width < 2 || height < 2 || width > 4096 || height > 4096)
            return false;

        TerrainMapFrame? mapFrame = null;
        var sourceProjection = TerrainSourceProjection.Unknown;
        TerrainGeographicBounds? sourceBounds = null;
        if (signature == "SASDEM2\0")
        {
            var frameWidthKm = reader.ReadDouble();
            var frameHeightKm = reader.ReadDouble();
            var centerLatitudeDegrees = reader.ReadDouble();
            var centerLongitudeDegrees = reader.ReadDouble();
            sourceProjection = (TerrainSourceProjection)reader.ReadByte();
            var bounds = new TerrainGeographicBounds(
                reader.ReadDouble(),
                reader.ReadDouble(),
                reader.ReadDouble(),
                reader.ReadDouble());
            if (!Enum.IsDefined(typeof(TerrainSourceProjection), sourceProjection)
                || sourceProjection == TerrainSourceProjection.Unknown
                || !bounds.IsValid)
                return false;
            try
            {
                mapFrame = new TerrainMapFrame(
                    frameWidthKm,
                    frameHeightKm,
                    centerLatitudeDegrees,
                    centerLongitudeDegrees);
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
            sourceBounds = bounds;
        }

        var elevations = new short[width * height];
        for (var index = 0; index < elevations.Length; index++)
            elevations[index] = reader.ReadInt16();
        profile = new TerrainProfile(
            id,
            metadata.Name,
            metadata.Attribution,
            width,
            height,
            elevations,
            mapFrame,
            sourceProjection,
            sourceBounds);
        Loaded[id] = profile;
        return true;
    }
}

public enum TerrainSourceProjection : byte
{
    Unknown = 0,
    GeographicLatitudeLongitude = 1,
    WebMercator = 2
}

public readonly record struct TerrainGeographicCoordinate(double LatitudeDegrees, double LongitudeDegrees);

public readonly record struct TerrainGeographicBounds(
    double SouthLatitudeDegrees,
    double NorthLatitudeDegrees,
    double WestLongitudeDegrees,
    double EastLongitudeDegrees)
{
    public bool IsValid =>
        double.IsFinite(SouthLatitudeDegrees)
        && double.IsFinite(NorthLatitudeDegrees)
        && double.IsFinite(WestLongitudeDegrees)
        && double.IsFinite(EastLongitudeDegrees)
        && SouthLatitudeDegrees >= -90.0
        && NorthLatitudeDegrees <= 90.0
        && SouthLatitudeDegrees < NorthLatitudeDegrees
        && WestLongitudeDegrees >= -180.0
        && EastLongitudeDegrees <= 180.0
        && WestLongitudeDegrees < EastLongitudeDegrees;
}

/// <summary>
/// North-up equidistant-cylindrical local map frame. X/Y stay the simulation's
/// existing kilometer coordinates; this transform maps them to geographic
/// coordinates at the preset center latitude without stretching the DEM grid.
/// </summary>
public sealed record TerrainMapFrame
{
    // This radius belongs to the legacy equidistant-cylindrical map projection,
    // not to the physical Earth model used by range and ECEF calculations.
    public const double MeanEarthRadiusKm = 6371.0084;
    public const double Wgs84SemiMajorAxisKm = 6378.137;
    public const double Wgs84Flattening = 1.0 / 298.257223563;
    private const double Wgs84SemiMinorAxisKm = Wgs84SemiMajorAxisKm * (1.0 - Wgs84Flattening);
    private const double Wgs84EccentricitySquared = Wgs84Flattening * (2.0 - Wgs84Flattening);
    private const double Wgs84SecondEccentricitySquared = (Wgs84SemiMajorAxisKm * Wgs84SemiMajorAxisKm
        - Wgs84SemiMinorAxisKm * Wgs84SemiMinorAxisKm) / (Wgs84SemiMinorAxisKm * Wgs84SemiMinorAxisKm);
    private readonly double _geographicProjectionCenterLatitudeRadians;
    private readonly double _geographicProjectionCenterLongitudeRadians;
    private readonly double _geographicProjectionEastKmPerLongitudeRadian;

    public TerrainMapFrame(double widthKm, double heightKm, double centerLatitudeDegrees, double centerLongitudeDegrees)
    {
        if (!double.IsFinite(widthKm) || widthKm <= 0.0
            || !double.IsFinite(heightKm) || heightKm <= 0.0
            || !double.IsFinite(centerLatitudeDegrees) || centerLatitudeDegrees is < -85.0 or > 85.0
            || !double.IsFinite(centerLongitudeDegrees) || centerLongitudeDegrees is < -180.0 or > 180.0)
            throw new ArgumentOutOfRangeException(nameof(widthKm), "Terrain map frame must contain finite positive dimensions and a supported geographic center.");

        WidthKm = widthKm;
        HeightKm = heightKm;
        CenterLatitudeDegrees = centerLatitudeDegrees;
        CenterLongitudeDegrees = centerLongitudeDegrees;

        _geographicProjectionCenterLatitudeRadians = DegreesToRadians(centerLatitudeDegrees);
        _geographicProjectionCenterLongitudeRadians = DegreesToRadians(centerLongitudeDegrees);
        _geographicProjectionEastKmPerLongitudeRadian =
            MeanEarthRadiusKm * Math.Cos(_geographicProjectionCenterLatitudeRadians);
        double centerLatitudeRadians = centerLatitudeDegrees * Math.PI / 180.0;
        double latitudeReachRadians = heightKm / (2.0 * MeanEarthRadiusKm);
        double southLatitudeRadians = Math.Max(-Math.PI * 0.5 + 1e-9, centerLatitudeRadians - latitudeReachRadians);
        double northLatitudeRadians = Math.Min(Math.PI * 0.5 - 1e-9, centerLatitudeRadians + latitudeReachRadians);
        MinimumEastKilometersPerMapKilometer = Math.Min(
            EastGroundKilometersPerMapKilometer(southLatitudeRadians, centerLatitudeRadians),
            EastGroundKilometersPerMapKilometer(northLatitudeRadians, centerLatitudeRadians));
    }

    public double WidthKm { get; }
    public double HeightKm { get; }
    public double CenterLatitudeDegrees { get; }
    public double CenterLongitudeDegrees { get; }
    public double MinimumEastKilometersPerMapKilometer { get; }

    private readonly record struct EcefVector(double XKm, double YKm, double ZKm)
    {
        public static EcefVector operator +(EcefVector left, EcefVector right)
            => new(left.XKm + right.XKm, left.YKm + right.YKm, left.ZKm + right.ZKm);

        public static EcefVector operator -(EcefVector left, EcefVector right)
            => new(left.XKm - right.XKm, left.YKm - right.YKm, left.ZKm - right.ZKm);

        public static EcefVector operator *(EcefVector value, double scale)
            => new(value.XKm * scale, value.YKm * scale, value.ZKm * scale);

        public double Dot(EcefVector other)
            => XKm * other.XKm + YKm * other.YKm + ZKm * other.ZKm;

        public double LengthSquared()
            => Dot(this);
    }

    private readonly record struct GeodesicPathState(
        EcefVector Position, EcefVector VelocityPerFraction, EcefVector AccelerationPerFractionSquared);

    private readonly record struct GeodesicSurfacePath(
        EcefVector StartUnit, EcefVector TangentUnit,
        double StartRadiusKm, double RadiusDeltaKm, double AngleRadians)
    {
        public GeodesicPathState Evaluate(double fraction)
        {
            double angle = AngleRadians * fraction;
            double sine = Math.Sin(angle);
            double cosine = Math.Cos(angle);
            EcefVector unit = StartUnit * cosine + TangentUnit * sine;
            EcefVector unitDerivative = StartUnit * (-AngleRadians * sine)
                + TangentUnit * (AngleRadians * cosine);
            double radius = StartRadiusKm + RadiusDeltaKm * fraction;
            EcefVector position = unit * radius;
            EcefVector velocity = unit * RadiusDeltaKm + unitDerivative * radius;
            EcefVector acceleration = unitDerivative * (2.0 * RadiusDeltaKm)
                - unit * (radius * AngleRadians * AngleRadians);
            return new GeodesicPathState(position, velocity, acceleration);
        }
    }

    internal readonly struct DirectGeodesicParameters
    {
        private readonly double _startLatitudeRadians;
        private readonly double _startLongitudeRadians;
        private readonly double _semiMinorAxisKm;
        private readonly double _flattening;
        private readonly double _sinAlphaOne;
        private readonly double _cosAlphaOne;
        private readonly double _sinReducedLatitude;
        private readonly double _cosReducedLatitude;
        private readonly double _sigmaOne;
        private readonly double _sinAlpha;
        private readonly double _cosSquaredAlpha;
        private readonly double _coefficientA;
        private readonly double _coefficientB;
        private readonly double _coefficientC;

        private DirectGeodesicParameters(
            TerrainGeographicCoordinate start, double initialAzimuthRadians,
            double semiMajorAxisKm, double semiMinorAxisKm, double flattening)
        {
            _startLatitudeRadians = DegreesToRadians(start.LatitudeDegrees);
            _startLongitudeRadians = DegreesToRadians(start.LongitudeDegrees);
            _semiMinorAxisKm = semiMinorAxisKm;
            _flattening = flattening;
            _sinAlphaOne = Math.Sin(initialAzimuthRadians);
            _cosAlphaOne = Math.Cos(initialAzimuthRadians);
            double reducedLatitude = Math.Atan((1.0 - flattening) * Math.Tan(_startLatitudeRadians));
            _sinReducedLatitude = Math.Sin(reducedLatitude);
            _cosReducedLatitude = Math.Cos(reducedLatitude);
            _sigmaOne = Math.Atan2(Math.Tan(reducedLatitude), _cosAlphaOne);
            _sinAlpha = _cosReducedLatitude * _sinAlphaOne;
            _cosSquaredAlpha = Math.Max(0.0, 1.0 - _sinAlpha * _sinAlpha);
            double uSquared = _cosSquaredAlpha * (semiMajorAxisKm * semiMajorAxisKm
                - semiMinorAxisKm * semiMinorAxisKm) / (semiMinorAxisKm * semiMinorAxisKm);
            _coefficientA = 1.0 + uSquared / 16384.0
                * (4096.0 + uSquared * (-768.0 + uSquared * (320.0 - 175.0 * uSquared)));
            _coefficientB = uSquared / 1024.0
                * (256.0 + uSquared * (-128.0 + uSquared * (74.0 - 47.0 * uSquared)));
            _coefficientC = flattening / 16.0 * _cosSquaredAlpha
                * (4.0 + flattening * (4.0 - 3.0 * _cosSquaredAlpha));
        }

        public static bool TryCreate(
            TerrainGeographicCoordinate start, double initialAzimuthRadians,
            double semiMajorAxisKm, double semiMinorAxisKm, double flattening,
            out DirectGeodesicParameters parameters)
        {
            parameters = default;
            if (!double.IsFinite(initialAzimuthRadians)
                || !double.IsFinite(start.LatitudeDegrees) || !double.IsFinite(start.LongitudeDegrees)
                || !double.IsFinite(semiMajorAxisKm) || !double.IsFinite(semiMinorAxisKm)
                || !double.IsFinite(flattening) || semiMajorAxisKm <= 0.0 || semiMinorAxisKm <= 0.0)
            {
                return false;
            }

            parameters = new DirectGeodesicParameters(
                start, initialAzimuthRadians, semiMajorAxisKm, semiMinorAxisKm, flattening);
            return true;
        }

        public bool TryCompute(double distanceKm,
            out double destinationLatitudeRadians, out double destinationLongitudeRadians)
        {
            destinationLatitudeRadians = double.NaN;
            destinationLongitudeRadians = double.NaN;
            if (!double.IsFinite(distanceKm) || distanceKm < 0.0
                || !double.IsFinite(_startLatitudeRadians) || !double.IsFinite(_startLongitudeRadians)
                || !double.IsFinite(_semiMinorAxisKm) || _semiMinorAxisKm <= 0.0
                || !double.IsFinite(_coefficientA) || _coefficientA <= 0.0)
            {
                return false;
            }
            if (distanceKm == 0.0)
            {
                destinationLatitudeRadians = _startLatitudeRadians;
                destinationLongitudeRadians = _startLongitudeRadians;
                return true;
            }

            double distanceOverMinorAxis = distanceKm / (_semiMinorAxisKm * _coefficientA);
            double sigma = distanceOverMinorAxis;
            bool converged = false;
            for (int iteration = 0; iteration < 200; iteration++)
            {
                double twoSigmaMidpoint = 2.0 * _sigmaOne + sigma;
                double sinSigma = Math.Sin(sigma);
                double cosSigma = Math.Cos(sigma);
                double cosTwoSigmaMidpoint = Math.Cos(twoSigmaMidpoint);
                double deltaSigma = _coefficientB * sinSigma * (cosTwoSigmaMidpoint
                    + _coefficientB / 4.0 * (cosSigma * (-1.0 + 2.0 * cosTwoSigmaMidpoint * cosTwoSigmaMidpoint)
                        - _coefficientB / 6.0 * cosTwoSigmaMidpoint * (-3.0 + 4.0 * sinSigma * sinSigma)
                            * (-3.0 + 4.0 * cosTwoSigmaMidpoint * cosTwoSigmaMidpoint)));
                double nextSigma = distanceOverMinorAxis + deltaSigma;
                if (!double.IsFinite(nextSigma))
                {
                    return false;
                }
                if (Math.Abs(nextSigma - sigma) <= 1e-13)
                {
                    sigma = nextSigma;
                    converged = true;
                    break;
                }
                sigma = nextSigma;
            }
            if (!converged)
            {
                return false;
            }

            double sinFinalSigma = Math.Sin(sigma);
            double cosFinalSigma = Math.Cos(sigma);
            double cosTwoSigmaMidpointFinal = Math.Cos(2.0 * _sigmaOne + sigma);
            double temporary = _sinReducedLatitude * sinFinalSigma
                - _cosReducedLatitude * cosFinalSigma * _cosAlphaOne;
            destinationLatitudeRadians = Math.Atan2(
                _sinReducedLatitude * cosFinalSigma + _cosReducedLatitude * sinFinalSigma * _cosAlphaOne,
                (1.0 - _flattening) * Math.Sqrt(_sinAlpha * _sinAlpha + temporary * temporary));
            double lambda = Math.Atan2(sinFinalSigma * _sinAlphaOne,
                _cosReducedLatitude * cosFinalSigma - _sinReducedLatitude * sinFinalSigma * _cosAlphaOne);
            double longitudeCorrection = (1.0 - _coefficientC) * _flattening * _sinAlpha
                * (sigma + _coefficientC * sinFinalSigma * (cosTwoSigmaMidpointFinal + _coefficientC * cosFinalSigma
                    * (-1.0 + 2.0 * cosTwoSigmaMidpointFinal * cosTwoSigmaMidpointFinal)));
            destinationLongitudeRadians = _startLongitudeRadians + lambda - longitudeCorrection;
            return double.IsFinite(destinationLatitudeRadians) && double.IsFinite(destinationLongitudeRadians);
        }
    }

    public readonly struct PreparedSurfacePath
    {
        private readonly TerrainMapFrame? _frame;
        private readonly double _startXKm;
        private readonly double _startYKm;
        private readonly double _endXKm;
        private readonly double _endYKm;
        private readonly double _eastDisplacementPerFractionKm;
        private readonly double _northDisplacementPerFractionKm;
        private readonly double _directDistancePerFractionKm;
        private readonly DirectGeodesicParameters _directGeodesic;
        private readonly bool _hasDirectGeodesic;

        internal PreparedSurfacePath(
            TerrainMapFrame frame, double startXKm, double startYKm,
            double endXKm, double endYKm, double surfaceDistanceKm,
            double eastDisplacementPerFractionKm, double northDisplacementPerFractionKm,
            double directDistancePerFractionKm, DirectGeodesicParameters directGeodesic,
            bool hasDirectGeodesic)
        {
            _frame = frame;
            _startXKm = startXKm;
            _startYKm = startYKm;
            _endXKm = endXKm;
            _endYKm = endYKm;
            SurfaceDistanceKm = surfaceDistanceKm;
            _eastDisplacementPerFractionKm = eastDisplacementPerFractionKm;
            _northDisplacementPerFractionKm = northDisplacementPerFractionKm;
            _directDistancePerFractionKm = directDistancePerFractionKm;
            _directGeodesic = directGeodesic;
            _hasDirectGeodesic = hasDirectGeodesic;
        }

        public double SurfaceDistanceKm { get; }

        /// <summary>Returns the WGS-84 east/north displacement already solved for this prepared path.</summary>
        public readonly (double EastKm, double NorthKm) RelativeVectorKm =>
            (_eastDisplacementPerFractionKm, _northDisplacementPerFractionKm);

        public readonly (double XKm, double YKm) Interpolate(double fraction)
        {
            if (!double.IsFinite(fraction))
            {
                return (double.NaN, double.NaN);
            }
            if (fraction <= 0.0)
            {
                return (_startXKm, _startYKm);
            }
            if (fraction >= 1.0)
            {
                return (_endXKm, _endYKm);
            }

            double eastDisplacementKm = _eastDisplacementPerFractionKm * fraction;
            double northDisplacementKm = _northDisplacementPerFractionKm * fraction;
            if (_frame is null)
            {
                return (double.NaN, double.NaN);
            }
            if (_hasDirectGeodesic
                && _directGeodesic.TryCompute(_directDistancePerFractionKm * fraction,
                    out double latitudeRadians, out double longitudeRadians))
            {
                return _frame.GeographicRadiansToMapKilometers(latitudeRadians, longitudeRadians);
            }

            return _frame.OffsetByLocalDisplacement(
                _startXKm, _startYKm, eastDisplacementKm, northDisplacementKm);
        }
    }

    public TerrainGeographicCoordinate MapKilometersToGeographic(double xKm, double yKm)
    {
        if (!double.IsFinite(xKm) || !double.IsFinite(yKm))
            throw new ArgumentOutOfRangeException(nameof(xKm), "Map coordinates must be finite.");

        var latitudeRadians = CenterLatitudeDegrees * Math.PI / 180.0;
        var latitude = CenterLatitudeDegrees + ((yKm - HeightKm / 2.0) / MeanEarthRadiusKm) * (180.0 / Math.PI);
        var longitude = CenterLongitudeDegrees
            + ((xKm - WidthKm / 2.0) / (MeanEarthRadiusKm * Math.Cos(latitudeRadians))) * (180.0 / Math.PI);
        longitude = ((longitude + 180.0) % 360.0 + 360.0) % 360.0 - 180.0;
        return new TerrainGeographicCoordinate(latitude, longitude);
    }

    public double SurfaceDistanceKm(double startXKm, double startYKm, double endXKm, double endYKm)
    {
        if (!double.IsFinite(startXKm) || !double.IsFinite(startYKm)
            || !double.IsFinite(endXKm) || !double.IsFinite(endYKm))
            return double.NaN;

        TerrainGeographicCoordinate start = MapKilometersToGeographic(startXKm, startYKm);
        TerrainGeographicCoordinate end = MapKilometersToGeographic(endXKm, endYKm);
        return TryInverseGeodesic(start, end, Wgs84SemiMajorAxisKm, Wgs84SemiMinorAxisKm,
            Wgs84Flattening, out double distanceKm, out _)
            ? distanceKm
            : SphericalSurfaceDistanceKm(start, end);
    }

    /// <summary>Returns one WGS-84 inverse solution for both ground range and initial game heading.</summary>
    public (double DistanceKm, double HeadingDegrees) SurfaceRangeAndHeading(
        double startXKm, double startYKm, double endXKm, double endYKm)
    {
        if (!double.IsFinite(startXKm) || !double.IsFinite(startYKm)
            || !double.IsFinite(endXKm) || !double.IsFinite(endYKm))
            return (double.NaN, double.NaN);

        TerrainGeographicCoordinate start = MapKilometersToGeographic(startXKm, startYKm);
        TerrainGeographicCoordinate end = MapKilometersToGeographic(endXKm, endYKm);
        if (!TryInverseGeodesic(start, end, Wgs84SemiMajorAxisKm, Wgs84SemiMinorAxisKm,
                Wgs84Flattening, out double distanceKm, out double initialAzimuthRadians))
        {
            return (SphericalSurfaceDistanceKm(start, end),
                SphericalInitialGameHeadingDegrees(start, end));
        }
        if (distanceKm <= 1e-15)
            return (0.0, 0.0);

        return (distanceKm, NormalizeDegrees(90.0 - initialAzimuthRadians * (180.0 / Math.PI)));
    }

    public (double EastKm, double NorthKm) RelativeSurfaceVectorKm(
        double startXKm, double startYKm, double endXKm, double endYKm)
    {
        (double distanceKm, double headingDegrees) = SurfaceRangeAndHeading(
            startXKm, startYKm, endXKm, endYKm);
        if (!double.IsFinite(distanceKm))
            return (double.NaN, double.NaN);
        if (distanceKm <= 1e-15)
            return (0.0, 0.0);

        double headingRadians = DegreesToRadians(headingDegrees);
        return (distanceKm * Math.Cos(headingRadians), distanceKm * Math.Sin(headingRadians));
    }

    /// <summary>Returns the target's straight-line displacement in the source's local east/north/up frame.</summary>
    public (double EastKm, double NorthKm, double UpKm) RelativeSlantVectorKm(
        double startXKm, double startYKm, double startAltitudeKm,
        double endXKm, double endYKm, double endAltitudeKm)
    {
        var startEcef = MapPositionToEarthCenteredEarthFixed(startXKm, startYKm, startAltitudeKm);
        var endEcef = MapPositionToEarthCenteredEarthFixed(endXKm, endYKm, endAltitudeKm);
        if (!double.IsFinite(startEcef.XKm) || !double.IsFinite(startEcef.YKm) || !double.IsFinite(startEcef.ZKm)
            || !double.IsFinite(endEcef.XKm) || !double.IsFinite(endEcef.YKm) || !double.IsFinite(endEcef.ZKm))
            return (double.NaN, double.NaN, double.NaN);

        double deltaX = endEcef.XKm - startEcef.XKm;
        double deltaY = endEcef.YKm - startEcef.YKm;
        double deltaZ = endEcef.ZKm - startEcef.ZKm;
        TerrainGeographicCoordinate start = MapKilometersToGeographic(startXKm, startYKm);
        double latitudeRadians = DegreesToRadians(start.LatitudeDegrees);
        double longitudeRadians = DegreesToRadians(start.LongitudeDegrees);
        double east = -Math.Sin(longitudeRadians) * deltaX + Math.Cos(longitudeRadians) * deltaY;
        double north = -Math.Sin(latitudeRadians) * Math.Cos(longitudeRadians) * deltaX
            - Math.Sin(latitudeRadians) * Math.Sin(longitudeRadians) * deltaY
            + Math.Cos(latitudeRadians) * deltaZ;
        double up = Math.Cos(latitudeRadians) * Math.Cos(longitudeRadians) * deltaX
            + Math.Cos(latitudeRadians) * Math.Sin(longitudeRadians) * deltaY
            + Math.Sin(latitudeRadians) * deltaZ;
        return (east, north, up);
    }

    /// <summary>
    /// Re-expresses a local ENU velocity at one map position in the local ENU
    /// basis at another position. Components at distant tangent frames cannot
    /// be compared directly; ECEF is the shared intermediate basis.
    /// </summary>
    public (double EastKmPerSecond, double NorthKmPerSecond, double UpKmPerSecond)
        TransformLocalVelocityToPositionFrameKmPerSecond(
            double sourceXKm, double sourceYKm,
            double eastVelocityKmPerSecond, double northVelocityKmPerSecond, double upVelocityKmPerSecond,
            double targetXKm, double targetYKm)
    {
        if (!double.IsFinite(sourceXKm) || !double.IsFinite(sourceYKm)
            || !double.IsFinite(targetXKm) || !double.IsFinite(targetYKm)
            || !double.IsFinite(eastVelocityKmPerSecond)
            || !double.IsFinite(northVelocityKmPerSecond)
            || !double.IsFinite(upVelocityKmPerSecond))
        {
            return (double.NaN, double.NaN, double.NaN);
        }

        TerrainGeographicCoordinate source = MapKilometersToGeographic(sourceXKm, sourceYKm);
        TerrainGeographicCoordinate target = MapKilometersToGeographic(targetXKm, targetYKm);
        var velocityEcef = LocalVelocityToEarthCenteredEarthFixed(
            source, eastVelocityKmPerSecond, northVelocityKmPerSecond, upVelocityKmPerSecond);
        return EarthCenteredEarthFixedVelocityToLocal(target,
            velocityEcef.XKmPerSecond, velocityEcef.YKmPerSecond, velocityEcef.ZKmPerSecond);
    }

    public (double XKm, double YKm, double ZKm) MapPositionToEarthCenteredEarthFixed(
        double xKm, double yKm, double altitudeKm)
    {
        if (!double.IsFinite(xKm) || !double.IsFinite(yKm) || !double.IsFinite(altitudeKm)
            || Wgs84SemiMinorAxisKm + altitudeKm <= 0.0)
        {
            return (double.NaN, double.NaN, double.NaN);
        }

        return ToEarthCenteredEarthFixed(MapKilometersToGeographic(xKm, yKm), altitudeKm);
    }

    public (double XKm, double YKm, double AltitudeKm) EarthCenteredEarthFixedToMapPosition(
        double xKm, double yKm, double zKm)
    {
        if (!double.IsFinite(xKm) || !double.IsFinite(yKm) || !double.IsFinite(zKm))
            return (double.NaN, double.NaN, double.NaN);

        double horizontalRadiusKm = Math.Sqrt(xKm * xKm + yKm * yKm);
        double radiusKm = Math.Sqrt(horizontalRadiusKm * horizontalRadiusKm + zKm * zKm);
        if (!double.IsFinite(radiusKm) || radiusKm <= 0.0)
            return (double.NaN, double.NaN, double.NaN);
        double longitudeRadians = Math.Atan2(yKm, xKm);
        double theta = Math.Atan2(zKm * Wgs84SemiMajorAxisKm,
            horizontalRadiusKm * Wgs84SemiMinorAxisKm);
        double sinTheta = Math.Sin(theta);
        double cosTheta = Math.Cos(theta);
        double latitudeRadians = Math.Atan2(
            zKm + Wgs84SecondEccentricitySquared * Wgs84SemiMinorAxisKm * sinTheta * sinTheta * sinTheta,
            horizontalRadiusKm - Wgs84EccentricitySquared * Wgs84SemiMajorAxisKm * cosTheta * cosTheta * cosTheta);
        double sinLatitude = Math.Sin(latitudeRadians);
        double primeVerticalRadiusKm = Wgs84SemiMajorAxisKm
            / Math.Sqrt(1.0 - Wgs84EccentricitySquared * sinLatitude * sinLatitude);
        double altitudeKm = Math.Abs(Math.Cos(latitudeRadians)) > 1e-12
            ? horizontalRadiusKm / Math.Cos(latitudeRadians) - primeVerticalRadiusKm
            : Math.Abs(zKm) - Wgs84SemiMinorAxisKm;
        double centerLatitudeRadians = DegreesToRadians(CenterLatitudeDegrees);
        double centerLongitudeRadians = DegreesToRadians(CenterLongitudeDegrees);
        double longitudeFromCenterRadians = NormalizeSignedRadians(longitudeRadians - centerLongitudeRadians);
        return (WidthKm * 0.5 + MeanEarthRadiusKm * Math.Cos(centerLatitudeRadians) * longitudeFromCenterRadians,
            HeightKm * 0.5 + MeanEarthRadiusKm * (latitudeRadians - centerLatitudeRadians),
            altitudeKm);
    }

    public double SlantDistanceKm(
        double startXKm, double startYKm, double startAltitudeKm,
        double endXKm, double endYKm, double endAltitudeKm)
    {
        if (!double.IsFinite(startXKm) || !double.IsFinite(startYKm) || !double.IsFinite(startAltitudeKm)
            || !double.IsFinite(endXKm) || !double.IsFinite(endYKm) || !double.IsFinite(endAltitudeKm)
            || Wgs84SemiMinorAxisKm + startAltitudeKm <= 0.0
            || Wgs84SemiMinorAxisKm + endAltitudeKm <= 0.0)
        {
            return double.NaN;
        }

        TerrainGeographicCoordinate start = MapKilometersToGeographic(startXKm, startYKm);
        TerrainGeographicCoordinate end = MapKilometersToGeographic(endXKm, endYKm);
        double startLatitudeRadians = DegreesToRadians(start.LatitudeDegrees);
        double endLatitudeRadians = DegreesToRadians(end.LatitudeDegrees);
        double longitudeDifferenceRadians = NormalizeSignedRadians(
            DegreesToRadians(end.LongitudeDegrees - start.LongitudeDegrees));
        double sinStartLatitude = Math.Sin(startLatitudeRadians);
        double sinEndLatitude = Math.Sin(endLatitudeRadians);
        double cosStartLatitude = Math.Cos(startLatitudeRadians);
        double cosEndLatitude = Math.Cos(endLatitudeRadians);
        double startPrimeVerticalRadiusKm = Wgs84SemiMajorAxisKm
            / Math.Sqrt(1.0 - Wgs84EccentricitySquared * sinStartLatitude * sinStartLatitude);
        double endPrimeVerticalRadiusKm = Wgs84SemiMajorAxisKm
            / Math.Sqrt(1.0 - Wgs84EccentricitySquared * sinEndLatitude * sinEndLatitude);
        double startHorizontalRadiusKm = (startPrimeVerticalRadiusKm + startAltitudeKm) * cosStartLatitude;
        double endHorizontalRadiusKm = (endPrimeVerticalRadiusKm + endAltitudeKm) * cosEndLatitude;

        // The usual compact chord identity assumes both geodetic latitudes are
        // on the same side of neither pole. Preserve the exact ECEF definition
        // for map frames that extend beyond a pole instead of amplifying a
        // negative horizontal-radius product.
        if (startHorizontalRadiusKm < 0.0 || endHorizontalRadiusKm < 0.0)
        {
            var startEcef = ToEarthCenteredEarthFixed(start, startAltitudeKm);
            var endEcef = ToEarthCenteredEarthFixed(end, endAltitudeKm);
            return EuclideanDistance(startEcef.XKm, startEcef.YKm, startEcef.ZKm,
                endEcef.XKm, endEcef.YKm, endEcef.ZKm);
        }

        double startVerticalKm = (startPrimeVerticalRadiusKm * (1.0 - Wgs84EccentricitySquared)
            + startAltitudeKm) * sinStartLatitude;
        double endVerticalKm = (endPrimeVerticalRadiusKm * (1.0 - Wgs84EccentricitySquared)
            + endAltitudeKm) * sinEndLatitude;
        double halfLongitudeSine = Math.Sin(longitudeDifferenceRadians * 0.5);
        double horizontalOffsetKm = 2.0 * Math.Sqrt(startHorizontalRadiusKm * endHorizontalRadiusKm)
            * halfLongitudeSine;
        double verticalOffsetKm = endVerticalKm - startVerticalKm;
        double radialOffsetKm = endHorizontalRadiusKm - startHorizontalRadiusKm;
        return Math.Sqrt(horizontalOffsetKm * horizontalOffsetKm
            + verticalOffsetKm * verticalOffsetKm
            + radialOffsetKm * radialOffsetKm);
    }

    /// <summary>Measures the shortest straight-line ECEF distance from a point to a 3D segment.</summary>
    public double SlantDistanceToSegmentKm(
        double pointXKm, double pointYKm, double pointAltitudeKm,
        double startXKm, double startYKm, double startAltitudeKm,
        double endXKm, double endYKm, double endAltitudeKm)
    {
        var point = MapPositionToEarthCenteredEarthFixed(pointXKm, pointYKm, pointAltitudeKm);
        var start = MapPositionToEarthCenteredEarthFixed(startXKm, startYKm, startAltitudeKm);
        var end = MapPositionToEarthCenteredEarthFixed(endXKm, endYKm, endAltitudeKm);
        if (!IsFinite(point) || !IsFinite(start) || !IsFinite(end))
            return double.NaN;

        double deltaX = end.XKm - start.XKm;
        double deltaY = end.YKm - start.YKm;
        double deltaZ = end.ZKm - start.ZKm;
        double segmentLengthSquared = deltaX * deltaX + deltaY * deltaY + deltaZ * deltaZ;
        if (segmentLengthSquared <= 1e-12)
        {
            double pointDeltaX = point.XKm - start.XKm;
            double pointDeltaY = point.YKm - start.YKm;
            double pointDeltaZ = point.ZKm - start.ZKm;
            return Math.Sqrt(pointDeltaX * pointDeltaX + pointDeltaY * pointDeltaY + pointDeltaZ * pointDeltaZ);
        }

        double projection = Math.Clamp(((point.XKm - start.XKm) * deltaX
            + (point.YKm - start.YKm) * deltaY
            + (point.ZKm - start.ZKm) * deltaZ) / segmentLengthSquared, 0.0, 1.0);
        double nearestDeltaX = point.XKm - (start.XKm + deltaX * projection);
        double nearestDeltaY = point.YKm - (start.YKm + deltaY * projection);
        double nearestDeltaZ = point.ZKm - (start.ZKm + deltaZ * projection);
        return Math.Sqrt(nearestDeltaX * nearestDeltaX
            + nearestDeltaY * nearestDeltaY
            + nearestDeltaZ * nearestDeltaZ);

        static bool IsFinite((double XKm, double YKm, double ZKm) point)
        {
            return double.IsFinite(point.XKm) && double.IsFinite(point.YKm) && double.IsFinite(point.ZKm);
        }
    }

    /// <summary>
    /// Finds the first time fraction at which the fixed-step geodesic path enters
    /// a 3D radius around a stationary point.
    /// </summary>
    public double FirstPointEntryFraction(
        double startXKm, double startYKm, double startAltitudeKm,
        double endXKm, double endYKm, double endAltitudeKm,
        double targetXKm, double targetYKm, double targetAltitudeKm,
        double radiusKm)
    {
        if (!double.IsFinite(radiusKm)
            || !TryCreateGeodesicSurfacePath(startXKm, startYKm, startAltitudeKm,
                endXKm, endYKm, endAltitudeKm, out GeodesicSurfacePath path)
            || !TryCreateGeodesicSurfacePath(targetXKm, targetYKm, targetAltitudeKm,
                targetXKm, targetYKm, targetAltitudeKm, out GeodesicSurfacePath targetPath))
            return double.NaN;

        double radius = Math.Max(0.0, radiusKm);
        EcefVector target = targetPath.Evaluate(0.0).Position;
        double radiusSquared = radius * radius;
        if ((path.Evaluate(0.0).Position - target).LengthSquared() <= radiusSquared)
            return 0.0;

        double closestFraction = FindClosestApproachFraction(path, targetPath);
        if (!double.IsFinite(closestFraction) || closestFraction <= 0.0)
            return double.NaN;

        double closestDistanceSquared = (path.Evaluate(closestFraction).Position - target).LengthSquared();
        if (!double.IsFinite(closestDistanceSquared) || closestDistanceSquared > radiusSquared)
            return double.NaN;

        double lowerFraction = 0.0;
        double upperFraction = closestFraction;
        for (int iteration = 0; iteration < 56; iteration++)
        {
            double fraction = (lowerFraction + upperFraction) * 0.5;
            double separationSquared = (path.Evaluate(fraction).Position - target).LengthSquared();
            if (separationSquared <= radiusSquared)
                upperFraction = fraction;
            else
                lowerFraction = fraction;
        }
        return upperFraction;
    }

    /// <summary>Finds closest slant range over two fixed-step geodesic paths.</summary>
    public double ClosestApproachFractionOnSurfacePaths(
        double firstStartXKm, double firstStartYKm, double firstStartAltitudeKm,
        double firstEndXKm, double firstEndYKm, double firstEndAltitudeKm,
        double secondStartXKm, double secondStartYKm, double secondStartAltitudeKm,
        double secondEndXKm, double secondEndYKm, double secondEndAltitudeKm)
    {
        if (!TryCreateGeodesicSurfacePath(firstStartXKm, firstStartYKm, firstStartAltitudeKm,
                firstEndXKm, firstEndYKm, firstEndAltitudeKm, out GeodesicSurfacePath firstPath)
            || !TryCreateGeodesicSurfacePath(secondStartXKm, secondStartYKm, secondStartAltitudeKm,
                secondEndXKm, secondEndYKm, secondEndAltitudeKm, out GeodesicSurfacePath secondPath))
        {
            return double.NaN;
        }

        return FindClosestApproachFraction(firstPath, secondPath);
    }

    private static double FindClosestApproachFraction(
        GeodesicSurfacePath firstPath, GeodesicSurfacePath secondPath)
    {
        (EcefVector Position, EcefVector Velocity, EcefVector Acceleration) RelativeState(double fraction)
        {
            GeodesicPathState first = firstPath.Evaluate(fraction);
            GeodesicPathState second = secondPath.Evaluate(fraction);
            return (first.Position - second.Position,
                first.VelocityPerFraction - second.VelocityPerFraction,
                first.AccelerationPerFractionSquared - second.AccelerationPerFractionSquared);
        }

        double Derivative(double fraction)
        {
            (EcefVector position, EcefVector velocity, _) = RelativeState(fraction);
            return position.Dot(velocity);
        }

        double lowerDerivative = Derivative(0.0);
        double upperDerivative = Derivative(1.0);
        if (!double.IsFinite(lowerDerivative) || !double.IsFinite(upperDerivative))
            return double.NaN;
        if (lowerDerivative >= 0.0)
            return 0.0;
        if (upperDerivative <= 0.0)
            return 1.0;

        double lowerFraction = 0.0;
        double upperFraction = 1.0;
        double fraction = Math.Clamp(-lowerDerivative / (upperDerivative - lowerDerivative), 0.0, 1.0);
        for (int iteration = 0; iteration < 32; iteration++)
        {
            (EcefVector position, EcefVector velocity, EcefVector acceleration) = RelativeState(fraction);
            double derivative = position.Dot(velocity);
            if (!double.IsFinite(derivative))
                return double.NaN;
            if (derivative == 0.0)
                return fraction;
            if (derivative < 0.0)
                lowerFraction = fraction;
            else
                upperFraction = fraction;

            double curvature = velocity.Dot(velocity) + position.Dot(acceleration);
            double candidate = curvature > 0.0 && double.IsFinite(curvature)
                ? fraction - derivative / curvature
                : double.NaN;
            if (!double.IsFinite(candidate) || candidate <= lowerFraction || candidate >= upperFraction)
                candidate = (lowerFraction + upperFraction) * 0.5;
            if (Math.Abs(candidate - fraction) <= 1E-13)
                return Math.Clamp(candidate, lowerFraction, upperFraction);
            fraction = candidate;
        }

        return (lowerFraction + upperFraction) * 0.5;
    }

    private bool TryCreateGeodesicSurfacePath(
        double startXKm, double startYKm, double startAltitudeKm,
        double endXKm, double endYKm, double endAltitudeKm,
        out GeodesicSurfacePath path)
    {
        path = default;
        if (!double.IsFinite(startXKm) || !double.IsFinite(startYKm) || !double.IsFinite(startAltitudeKm)
            || !double.IsFinite(endXKm) || !double.IsFinite(endYKm) || !double.IsFinite(endAltitudeKm))
        {
            return false;
        }

        var start = MapPositionToEarthCenteredEarthFixed(startXKm, startYKm, startAltitudeKm);
        var end = MapPositionToEarthCenteredEarthFixed(endXKm, endYKm, endAltitudeKm);
        if (!double.IsFinite(start.XKm) || !double.IsFinite(start.YKm) || !double.IsFinite(start.ZKm)
            || !double.IsFinite(end.XKm) || !double.IsFinite(end.YKm) || !double.IsFinite(end.ZKm))
            return false;

        var startVector = new EcefVector(start.XKm, start.YKm, start.ZKm);
        var endVector = new EcefVector(end.XKm, end.YKm, end.ZKm);
        double startRadiusKm = Math.Sqrt(startVector.LengthSquared());
        double endRadiusKm = Math.Sqrt(endVector.LengthSquared());
        if (!double.IsFinite(startRadiusKm) || !double.IsFinite(endRadiusKm)
            || startRadiusKm <= 0.0 || endRadiusKm <= 0.0)
        {
            return false;
        }

        EcefVector startUnit = startVector * (1.0 / startRadiusKm);
        EcefVector endUnit = endVector * (1.0 / endRadiusKm);
        double cosine = Math.Clamp(startUnit.Dot(endUnit), -1.0, 1.0);
        EcefVector cross = new(
            startUnit.YKm * endUnit.ZKm - startUnit.ZKm * endUnit.YKm,
            startUnit.ZKm * endUnit.XKm - startUnit.XKm * endUnit.ZKm,
            startUnit.XKm * endUnit.YKm - startUnit.YKm * endUnit.XKm);
        double sine = Math.Sqrt(cross.LengthSquared());
        double angle = Math.Atan2(sine, cosine);
        if (!double.IsFinite(angle) || angle >= Math.PI - 1E-8)
            return false;

        EcefVector tangentUnit = sine > 1E-14
            ? (endUnit - startUnit * cosine) * (1.0 / sine)
            : default;
        double tangentLength = Math.Sqrt(tangentUnit.LengthSquared());
        if (tangentLength > 0.0 && double.IsFinite(tangentLength))
            tangentUnit = tangentUnit * (1.0 / tangentLength);
        else
        {
            tangentUnit = default;
            angle = 0.0;
        }

        path = new GeodesicSurfacePath(startUnit, tangentUnit,
            startRadiusKm, endRadiusKm - startRadiusKm, angle);
        return true;
    }

    private static bool IsFinite(EcefVector vector)
    {
        return double.IsFinite(vector.XKm) && double.IsFinite(vector.YKm) && double.IsFinite(vector.ZKm);

    }

    public double ClosingRateKmPerSecond(
        double startXKm, double startYKm, double startAltitudeKm,
        double startEastVelocityKmPerSecond, double startNorthVelocityKmPerSecond, double startUpVelocityKmPerSecond,
        double endXKm, double endYKm, double endAltitudeKm,
        double endEastVelocityKmPerSecond, double endNorthVelocityKmPerSecond, double endUpVelocityKmPerSecond)
    {
        if (!double.IsFinite(startEastVelocityKmPerSecond) || !double.IsFinite(startNorthVelocityKmPerSecond)
            || !double.IsFinite(startUpVelocityKmPerSecond) || !double.IsFinite(endEastVelocityKmPerSecond)
            || !double.IsFinite(endNorthVelocityKmPerSecond) || !double.IsFinite(endUpVelocityKmPerSecond))
        {
            return double.NaN;
        }

        var lineOfSight = RelativeSlantVectorKm(
            startXKm, startYKm, startAltitudeKm, endXKm, endYKm, endAltitudeKm);
        double rangeKm = Math.Sqrt(lineOfSight.EastKm * lineOfSight.EastKm
            + lineOfSight.NorthKm * lineOfSight.NorthKm
            + lineOfSight.UpKm * lineOfSight.UpKm);
        if (!double.IsFinite(rangeKm))
            return double.NaN;
        if (rangeKm <= 1e-9)
            return 0.0;

        TerrainGeographicCoordinate start = MapKilometersToGeographic(startXKm, startYKm);
        TerrainGeographicCoordinate end = MapKilometersToGeographic(endXKm, endYKm);
        var startVelocityEcef = LocalVelocityToEarthCenteredEarthFixed(
            start, startEastVelocityKmPerSecond, startNorthVelocityKmPerSecond, startUpVelocityKmPerSecond);
        var endVelocityEcef = LocalVelocityToEarthCenteredEarthFixed(
            end, endEastVelocityKmPerSecond, endNorthVelocityKmPerSecond, endUpVelocityKmPerSecond);
        double deltaVelocityX = endVelocityEcef.XKmPerSecond - startVelocityEcef.XKmPerSecond;
        double deltaVelocityY = endVelocityEcef.YKmPerSecond - startVelocityEcef.YKmPerSecond;
        double deltaVelocityZ = endVelocityEcef.ZKmPerSecond - startVelocityEcef.ZKmPerSecond;
        var relativeVelocityAtStart = EarthCenteredEarthFixedVelocityToLocal(
            start, deltaVelocityX, deltaVelocityY, deltaVelocityZ);
        return -(lineOfSight.EastKm * relativeVelocityAtStart.EastKmPerSecond
            + lineOfSight.NorthKm * relativeVelocityAtStart.NorthKmPerSecond
            + lineOfSight.UpKm * relativeVelocityAtStart.UpKmPerSecond) / rangeKm;
    }

    /// <summary>
    /// Returns the strategic-map heading (0 degrees east, 90 degrees north) to
    /// another map point, derived from the great-circle initial bearing.
    /// </summary>
    public double InitialGameHeadingDegrees(double startXKm, double startYKm, double endXKm, double endYKm)
    {
        if (!double.IsFinite(startXKm) || !double.IsFinite(startYKm)
            || !double.IsFinite(endXKm) || !double.IsFinite(endYKm))
            return double.NaN;

        TerrainGeographicCoordinate start = MapKilometersToGeographic(startXKm, startYKm);
        TerrainGeographicCoordinate end = MapKilometersToGeographic(endXKm, endYKm);
        if (!TryInverseInitialAzimuth(start, end, Wgs84Flattening, out double initialAzimuthRadians))
        {
            return SphericalInitialGameHeadingDegrees(start, end);
        }

        return NormalizeDegrees(90.0 - initialAzimuthRadians * (180.0 / Math.PI));
    }

    /// <summary>
    /// Advances map coordinates by a local east/north displacement. The
    /// returned position uses the active WGS-84 ellipsoid at the requested altitude,
    /// then maps the destination back through the terrain frame's projection.
    /// </summary>
    public (double XKm, double YKm) OffsetByLocalDisplacement(
        double xKm, double yKm, double eastDisplacementKm, double northDisplacementKm, double altitudeKm = 0.0)
    {
        if (!double.IsFinite(xKm) || !double.IsFinite(yKm)
            || !double.IsFinite(eastDisplacementKm) || !double.IsFinite(northDisplacementKm)
            || !double.IsFinite(altitudeKm) || Wgs84SemiMinorAxisKm + altitudeKm <= 0.0)
            return (double.NaN, double.NaN);

        double distanceKm = Math.Sqrt(eastDisplacementKm * eastDisplacementKm
            + northDisplacementKm * northDisplacementKm);
        if (distanceKm <= 1e-15)
            return (xKm, yKm);

        TerrainGeographicCoordinate start = MapKilometersToGeographic(xKm, yKm);
        double startLatitudeRadians = DegreesToRadians(start.LatitudeDegrees);
        double startLongitudeRadians = DegreesToRadians(start.LongitudeDegrees);
        double courseFromNorthRadians = Math.Atan2(eastDisplacementKm, northDisplacementKm);
        double majorAxisKm = Wgs84SemiMajorAxisKm + altitudeKm;
        double minorAxisKm = Wgs84SemiMinorAxisKm + altitudeKm;
        double destinationLatitudeRadians;
        double destinationLongitudeRadians;
        if (!TryDirectGeodesic(start, distanceKm, courseFromNorthRadians,
                majorAxisKm, minorAxisKm, (majorAxisKm - minorAxisKm) / majorAxisKm,
                out destinationLatitudeRadians, out destinationLongitudeRadians))
        {
            double angularDistanceRadians = distanceKm / (MeanEarthRadiusKm + altitudeKm);
            destinationLatitudeRadians = Math.Asin(Math.Clamp(
                Math.Sin(startLatitudeRadians) * Math.Cos(angularDistanceRadians)
                    + Math.Cos(startLatitudeRadians) * Math.Sin(angularDistanceRadians)
                        * Math.Cos(courseFromNorthRadians),
                -1.0, 1.0));
            destinationLongitudeRadians = startLongitudeRadians + Math.Atan2(
                Math.Sin(courseFromNorthRadians) * Math.Sin(angularDistanceRadians) * Math.Cos(startLatitudeRadians),
                Math.Cos(angularDistanceRadians) - Math.Sin(startLatitudeRadians) * Math.Sin(destinationLatitudeRadians));
        }

        return GeographicRadiansToMapKilometers(destinationLatitudeRadians, destinationLongitudeRadians);
    }

    public (double XKm, double YKm) InterpolateSurfacePosition(
        double startXKm, double startYKm, double endXKm, double endYKm, double fraction)
    {
        if (!double.IsFinite(fraction))
            return (double.NaN, double.NaN);
        if (fraction <= 0.0)
            return (startXKm, startYKm);
        if (fraction >= 1.0)
            return (endXKm, endYKm);

        (double distanceKm, double headingDegrees) = SurfaceRangeAndHeading(
            startXKm, startYKm, endXKm, endYKm);
		return InterpolateSurfacePositionByRangeAndHeading(
			startXKm, startYKm, endXKm, endYKm, distanceKm, headingDegrees, fraction);
	}

	/// <summary>
	/// Interpolates along a previously solved WGS-84 surface route. Callers that
	/// sample many fractions on one segment can solve range/heading once and reuse
	/// that route without changing the per-fraction direct-geodesic calculation.
	/// </summary>
	public (double XKm, double YKm) InterpolateSurfacePositionByRangeAndHeading(
		double startXKm, double startYKm, double endXKm, double endYKm,
		double distanceKm, double headingDegrees, double fraction)
	{
		if (!double.IsFinite(fraction))
			return (double.NaN, double.NaN);
		if (fraction <= 0.0)
			return (startXKm, startYKm);
		if (fraction >= 1.0)
			return (endXKm, endYKm);
		if (!double.IsFinite(distanceKm) || distanceKm < 0.0 || !double.IsFinite(headingDegrees))
			return (double.NaN, double.NaN);

        double headingRadians = DegreesToRadians(headingDegrees);
        return OffsetByLocalDisplacement(startXKm, startYKm,
            distanceKm * Math.Cos(headingRadians) * fraction,
            distanceKm * Math.Sin(headingRadians) * fraction);
    }

    public PreparedSurfacePath PrepareSurfaceInterpolationPath(
        double startXKm, double startYKm, double endXKm, double endYKm)
    {
        (double surfaceDistanceKm, double headingDegrees) = SurfaceRangeAndHeading(
            startXKm, startYKm, endXKm, endYKm);
        double headingRadians = DegreesToRadians(headingDegrees);
        double eastDisplacementPerFractionKm = surfaceDistanceKm * Math.Cos(headingRadians);
        double northDisplacementPerFractionKm = surfaceDistanceKm * Math.Sin(headingRadians);
        double directDistancePerFractionKm = Math.Sqrt(
            eastDisplacementPerFractionKm * eastDisplacementPerFractionKm
            + northDisplacementPerFractionKm * northDisplacementPerFractionKm);
        double initialAzimuthRadians = Math.Atan2(
            eastDisplacementPerFractionKm, northDisplacementPerFractionKm);
        TerrainGeographicCoordinate start = MapKilometersToGeographic(startXKm, startYKm);
        bool hasDirectGeodesic = DirectGeodesicParameters.TryCreate(
            start, initialAzimuthRadians, Wgs84SemiMajorAxisKm, Wgs84SemiMinorAxisKm,
            Wgs84Flattening, out DirectGeodesicParameters directGeodesic);
        return new PreparedSurfacePath(this, startXKm, startYKm, endXKm, endYKm,
            surfaceDistanceKm, eastDisplacementPerFractionKm, northDisplacementPerFractionKm,
            directDistancePerFractionKm, directGeodesic, hasDirectGeodesic);
    }

    private (double XKm, double YKm) GeographicRadiansToMapKilometers(
        double latitudeRadians, double longitudeRadians)
    {
        double longitudeFromCenterRadians = NormalizeSignedRadians(
            longitudeRadians - _geographicProjectionCenterLongitudeRadians);
        return (WidthKm * 0.5
                + _geographicProjectionEastKmPerLongitudeRadian * longitudeFromCenterRadians,
            HeightKm * 0.5
                + MeanEarthRadiusKm * (latitudeRadians - _geographicProjectionCenterLatitudeRadians));
    }

    public double ConservativeMapSearchRadiusKm(double centerYKm, double maximumSlantRangeKm)
    {
        if (!double.IsFinite(centerYKm) || !double.IsFinite(maximumSlantRangeKm) || maximumSlantRangeKm < 0.0)
            return double.NaN;
        if (maximumSlantRangeKm == 0.0)
            return 0.0;

        // The authoritative 3D distance is an ECEF chord. Its ground arc can be
        // longer than the chord, so convert the range to an angular/map bound
        // before querying cells. The 12 km radial allowance covers supported
        // bathymetry and keeps the broadphase conservative for submerged units.
        const double SupportedBelowSeaLevelKm = 12.0;
        double minimumEarthRadiusKm = Wgs84SemiMinorAxisKm - SupportedBelowSeaLevelKm;
        double maximumChordForHalfCircumferenceKm = 2.0 * minimumEarthRadiusKm;
        if (maximumSlantRangeKm >= maximumChordForHalfCircumferenceKm)
            return Math.Max(WidthKm, HeightKm);

        double maximumAngularReachRadians = 2.0 * Math.Asin(maximumSlantRangeKm / maximumChordForHalfCircumferenceKm);
        double surfaceMapRadiusKm = Wgs84SemiMajorAxisKm * maximumAngularReachRadians;
        double queryLatitudeRadians = DegreesToRadians(MapKilometersToGeographic(WidthKm * 0.5, centerYKm).LatitudeDegrees);
        double latitudeReachRadians = maximumAngularReachRadians;
        double southLatitudeRadians = Math.Max(-Math.PI * 0.5 + 1e-9, queryLatitudeRadians - latitudeReachRadians);
        double northLatitudeRadians = Math.Min(Math.PI * 0.5 - 1e-9, queryLatitudeRadians + latitudeReachRadians);
        double centerLatitudeRadians = DegreesToRadians(CenterLatitudeDegrees);
        double minimumEastScale = Math.Min(
            EastGroundKilometersPerMapKilometer(southLatitudeRadians, centerLatitudeRadians),
            EastGroundKilometersPerMapKilometer(northLatitudeRadians, centerLatitudeRadians));
        double minimumNorthScale = Math.Min(
            NorthGroundKilometersPerMapKilometer(southLatitudeRadians),
            NorthGroundKilometersPerMapKilometer(northLatitudeRadians));
        if (southLatitudeRadians <= 0.0 && northLatitudeRadians >= 0.0)
            minimumNorthScale = Math.Min(minimumNorthScale, NorthGroundKilometersPerMapKilometer(0.0));
        double minimumMapScale = Math.Min(minimumEastScale, minimumNorthScale);
        if (!(Math.Cos(centerLatitudeRadians) > 0.0) || !(minimumMapScale > 0.0))
            return Math.Max(WidthKm, HeightKm);

        double projectedRadiusKm = surfaceMapRadiusKm / minimumMapScale * (1.0 + 1e-8);
        return Math.Min(projectedRadiusKm, Math.Max(WidthKm, HeightKm));
    }

    private static (double XKm, double YKm, double ZKm) ToEarthCenteredEarthFixed(
        TerrainGeographicCoordinate coordinate, double altitudeKm)
    {
        double latitudeRadians = DegreesToRadians(coordinate.LatitudeDegrees);
        double longitudeRadians = DegreesToRadians(coordinate.LongitudeDegrees);
        double primeVerticalRadiusKm = Wgs84SemiMajorAxisKm
            / Math.Sqrt(1.0 - Wgs84EccentricitySquared
                * Math.Sin(latitudeRadians) * Math.Sin(latitudeRadians));
        double horizontalRadiusKm = (primeVerticalRadiusKm + altitudeKm) * Math.Cos(latitudeRadians);
        return (horizontalRadiusKm * Math.Cos(longitudeRadians),
            horizontalRadiusKm * Math.Sin(longitudeRadians),
            (primeVerticalRadiusKm * (1.0 - Wgs84EccentricitySquared) + altitudeKm)
                * Math.Sin(latitudeRadians));
    }

    private static double EastGroundKilometersPerMapKilometer(double latitudeRadians, double centerLatitudeRadians)
    {
        double primeVerticalRadiusKm = Wgs84SemiMajorAxisKm
            / Math.Sqrt(1.0 - Wgs84EccentricitySquared * Math.Sin(latitudeRadians) * Math.Sin(latitudeRadians));
        return primeVerticalRadiusKm * Math.Cos(latitudeRadians)
            / (MeanEarthRadiusKm * Math.Cos(centerLatitudeRadians));
    }

    private static double NorthGroundKilometersPerMapKilometer(double latitudeRadians)
    {
        double denominator = 1.0 - Wgs84EccentricitySquared
            * Math.Sin(latitudeRadians) * Math.Sin(latitudeRadians);
        double meridionalRadiusKm = Wgs84SemiMajorAxisKm * (1.0 - Wgs84EccentricitySquared)
            / Math.Pow(denominator, 1.5);
        return meridionalRadiusKm / MeanEarthRadiusKm;
    }

    private static double SphericalSurfaceDistanceKm(
        TerrainGeographicCoordinate start, TerrainGeographicCoordinate end)
    {
        double startLatitudeRadians = DegreesToRadians(start.LatitudeDegrees);
        double endLatitudeRadians = DegreesToRadians(end.LatitudeDegrees);
        double latitudeDeltaRadians = endLatitudeRadians - startLatitudeRadians;
        double longitudeDeltaRadians = NormalizeSignedRadians(
            DegreesToRadians(end.LongitudeDegrees - start.LongitudeDegrees));
        double latitudeSine = Math.Sin(latitudeDeltaRadians * 0.5);
        double longitudeSine = Math.Sin(longitudeDeltaRadians * 0.5);
        double haversine = latitudeSine * latitudeSine
            + Math.Cos(startLatitudeRadians) * Math.Cos(endLatitudeRadians)
                * longitudeSine * longitudeSine;
        return MeanEarthRadiusKm * 2.0
            * Math.Asin(Math.Sqrt(Math.Clamp(haversine, 0.0, 1.0)));
    }

    private static double EuclideanDistance(
        double startXKm, double startYKm, double startZKm,
        double endXKm, double endYKm, double endZKm)
    {
        double x = endXKm - startXKm;
        double y = endYKm - startYKm;
        double z = endZKm - startZKm;
        return Math.Sqrt(x * x + y * y + z * z);
    }

    private static double SphericalInitialGameHeadingDegrees(
        TerrainGeographicCoordinate start, TerrainGeographicCoordinate end)
    {
        double startLatitudeRadians = DegreesToRadians(start.LatitudeDegrees);
        double endLatitudeRadians = DegreesToRadians(end.LatitudeDegrees);
        double longitudeDeltaRadians = NormalizeSignedRadians(
            DegreesToRadians(end.LongitudeDegrees - start.LongitudeDegrees));
        double eastComponent = Math.Sin(longitudeDeltaRadians) * Math.Cos(endLatitudeRadians);
        double northComponent = Math.Cos(startLatitudeRadians) * Math.Sin(endLatitudeRadians)
            - Math.Sin(startLatitudeRadians) * Math.Cos(endLatitudeRadians) * Math.Cos(longitudeDeltaRadians);
        if (Math.Abs(eastComponent) + Math.Abs(northComponent) <= 1e-15)
            return 0.0;
        return NormalizeDegrees(90.0
            - Math.Atan2(eastComponent, northComponent) * (180.0 / Math.PI));
    }

    private static bool TryInverseGeodesic(
        TerrainGeographicCoordinate start, TerrainGeographicCoordinate end,
        double semiMajorAxisKm, double semiMinorAxisKm, double flattening,
        out double distanceKm, out double initialAzimuthRadians)
    {
        distanceKm = double.NaN;
        initialAzimuthRadians = double.NaN;
        if (!double.IsFinite(start.LatitudeDegrees) || !double.IsFinite(start.LongitudeDegrees)
            || !double.IsFinite(end.LatitudeDegrees) || !double.IsFinite(end.LongitudeDegrees))
            return false;

        double startLatitudeRadians = DegreesToRadians(start.LatitudeDegrees);
        double endLatitudeRadians = DegreesToRadians(end.LatitudeDegrees);
        double longitudeDifferenceRadians = NormalizeSignedRadians(
            DegreesToRadians(end.LongitudeDegrees - start.LongitudeDegrees));
        if (Math.Abs(startLatitudeRadians - endLatitudeRadians) <= 1e-16
            && Math.Abs(longitudeDifferenceRadians) <= 1e-16)
        {
            distanceKm = 0.0;
            initialAzimuthRadians = 0.0;
            return true;
        }

        double reducedStartLatitude = Math.Atan((1.0 - flattening) * Math.Tan(startLatitudeRadians));
        double reducedEndLatitude = Math.Atan((1.0 - flattening) * Math.Tan(endLatitudeRadians));
        double sinReducedStart = Math.Sin(reducedStartLatitude);
        double cosReducedStart = Math.Cos(reducedStartLatitude);
        double sinReducedEnd = Math.Sin(reducedEndLatitude);
        double cosReducedEnd = Math.Cos(reducedEndLatitude);
        double lambda = longitudeDifferenceRadians;
        double sinSigma = 0.0;
        double cosSigma = 0.0;
        double sigma = 0.0;
        double sinAlpha = 0.0;
        double cosSquaredAlpha = 0.0;
        double cosDoubleSigmaMidpoint = 0.0;
        bool converged = false;
        for (int iteration = 0; iteration < 200; iteration++)
        {
            double sinLambda = Math.Sin(lambda);
            double cosLambda = Math.Cos(lambda);
            double eastTerm = cosReducedEnd * sinLambda;
            double northTerm = cosReducedStart * sinReducedEnd
                - sinReducedStart * cosReducedEnd * cosLambda;
            sinSigma = Math.Sqrt(eastTerm * eastTerm + northTerm * northTerm);
            cosSigma = sinReducedStart * sinReducedEnd
                + cosReducedStart * cosReducedEnd * cosLambda;
            if (sinSigma <= 1e-16)
            {
                if (cosSigma > 0.0)
                {
                    distanceKm = 0.0;
                    initialAzimuthRadians = 0.0;
                    return true;
                }
                return false;
            }

            sigma = Math.Atan2(sinSigma, cosSigma);
            sinAlpha = cosReducedStart * cosReducedEnd * sinLambda / sinSigma;
            cosSquaredAlpha = Math.Max(0.0, 1.0 - sinAlpha * sinAlpha);
            cosDoubleSigmaMidpoint = cosSquaredAlpha > 1e-15
                ? cosSigma - 2.0 * sinReducedStart * sinReducedEnd / cosSquaredAlpha
                : 0.0;
            double c = flattening / 16.0 * cosSquaredAlpha
                * (4.0 + flattening * (4.0 - 3.0 * cosSquaredAlpha));
            double nextLambda = longitudeDifferenceRadians + (1.0 - c) * flattening * sinAlpha
                * (sigma + c * sinSigma * (cosDoubleSigmaMidpoint + c * cosSigma
                    * (-1.0 + 2.0 * cosDoubleSigmaMidpoint * cosDoubleSigmaMidpoint)));
            if (!double.IsFinite(nextLambda))
                return false;
            if (Math.Abs(nextLambda - lambda) <= 1e-13)
            {
                lambda = nextLambda;
                converged = true;
                break;
            }
            lambda = nextLambda;
        }

        if (!converged)
            return false;

        double uSquared = cosSquaredAlpha * (semiMajorAxisKm * semiMajorAxisKm
            - semiMinorAxisKm * semiMinorAxisKm) / (semiMinorAxisKm * semiMinorAxisKm);
        double coefficientA = 1.0 + uSquared / 16384.0
            * (4096.0 + uSquared * (-768.0 + uSquared * (320.0 - 175.0 * uSquared)));
        double coefficientB = uSquared / 1024.0
            * (256.0 + uSquared * (-128.0 + uSquared * (74.0 - 47.0 * uSquared)));
        double cosDoubleSigmaMidpointSquared = cosDoubleSigmaMidpoint * cosDoubleSigmaMidpoint;
        double deltaSigma = coefficientB * sinSigma * (cosDoubleSigmaMidpoint
            + coefficientB / 4.0 * (cosSigma * (-1.0 + 2.0 * cosDoubleSigmaMidpointSquared)
                - coefficientB / 6.0 * cosDoubleSigmaMidpoint
                    * (-3.0 + 4.0 * sinSigma * sinSigma)
                    * (-3.0 + 4.0 * cosDoubleSigmaMidpointSquared)));
        distanceKm = semiMinorAxisKm * coefficientA * (sigma - deltaSigma);
        initialAzimuthRadians = Math.Atan2(
            cosReducedEnd * Math.Sin(lambda),
            cosReducedStart * sinReducedEnd - sinReducedStart * cosReducedEnd * Math.Cos(lambda));
        return double.IsFinite(distanceKm) && double.IsFinite(initialAzimuthRadians);
    }

    private static bool TryInverseInitialAzimuth(
        TerrainGeographicCoordinate start, TerrainGeographicCoordinate end,
        double flattening, out double initialAzimuthRadians)
    {
        initialAzimuthRadians = double.NaN;
        if (!double.IsFinite(start.LatitudeDegrees) || !double.IsFinite(start.LongitudeDegrees)
            || !double.IsFinite(end.LatitudeDegrees) || !double.IsFinite(end.LongitudeDegrees))
            return false;

        double startLatitudeRadians = DegreesToRadians(start.LatitudeDegrees);
        double endLatitudeRadians = DegreesToRadians(end.LatitudeDegrees);
        double longitudeDifferenceRadians = NormalizeSignedRadians(
            DegreesToRadians(end.LongitudeDegrees - start.LongitudeDegrees));
        if (Math.Abs(startLatitudeRadians - endLatitudeRadians) <= 1e-16
            && Math.Abs(longitudeDifferenceRadians) <= 1e-16)
        {
            initialAzimuthRadians = 0.0;
            return true;
        }

        double reducedStartLatitude = Math.Atan((1.0 - flattening) * Math.Tan(startLatitudeRadians));
        double reducedEndLatitude = Math.Atan((1.0 - flattening) * Math.Tan(endLatitudeRadians));
        double sinReducedStart = Math.Sin(reducedStartLatitude);
        double cosReducedStart = Math.Cos(reducedStartLatitude);
        double sinReducedEnd = Math.Sin(reducedEndLatitude);
        double cosReducedEnd = Math.Cos(reducedEndLatitude);
        double lambda = longitudeDifferenceRadians;
        bool converged = false;
        for (int iteration = 0; iteration < 200; iteration++)
        {
            double sinLambda = Math.Sin(lambda);
            double cosLambda = Math.Cos(lambda);
            double eastTerm = cosReducedEnd * sinLambda;
            double northTerm = cosReducedStart * sinReducedEnd
                - sinReducedStart * cosReducedEnd * cosLambda;
            double sinSigma = Math.Sqrt(eastTerm * eastTerm + northTerm * northTerm);
            double cosSigma = sinReducedStart * sinReducedEnd
                + cosReducedStart * cosReducedEnd * cosLambda;
            if (sinSigma <= 1e-16)
            {
                if (cosSigma > 0.0)
                {
                    initialAzimuthRadians = 0.0;
                    return true;
                }
                return false;
            }

            double sigma = Math.Atan2(sinSigma, cosSigma);
            double sinAlpha = cosReducedStart * cosReducedEnd * sinLambda / sinSigma;
            double cosSquaredAlpha = Math.Max(0.0, 1.0 - sinAlpha * sinAlpha);
            double cosDoubleSigmaMidpoint = cosSquaredAlpha > 1e-15
                ? cosSigma - 2.0 * sinReducedStart * sinReducedEnd / cosSquaredAlpha
                : 0.0;
            double c = flattening / 16.0 * cosSquaredAlpha
                * (4.0 + flattening * (4.0 - 3.0 * cosSquaredAlpha));
            double nextLambda = longitudeDifferenceRadians + (1.0 - c) * flattening * sinAlpha
                * (sigma + c * sinSigma * (cosDoubleSigmaMidpoint + c * cosSigma
                    * (-1.0 + 2.0 * cosDoubleSigmaMidpoint * cosDoubleSigmaMidpoint)));
            if (!double.IsFinite(nextLambda))
                return false;
            if (Math.Abs(nextLambda - lambda) <= 1e-13)
            {
                lambda = nextLambda;
                converged = true;
                break;
            }
            lambda = nextLambda;
        }

        if (!converged)
            return false;

        initialAzimuthRadians = Math.Atan2(
            cosReducedEnd * Math.Sin(lambda),
            cosReducedStart * sinReducedEnd
                - sinReducedStart * cosReducedEnd * Math.Cos(lambda));
        return double.IsFinite(initialAzimuthRadians);
    }

    private static bool TryDirectGeodesic(
        TerrainGeographicCoordinate start, double distanceKm, double initialAzimuthRadians,
        double semiMajorAxisKm, double semiMinorAxisKm, double flattening,
        out double destinationLatitudeRadians, out double destinationLongitudeRadians)
    {
        destinationLatitudeRadians = double.NaN;
        destinationLongitudeRadians = double.NaN;
        if (!double.IsFinite(distanceKm) || distanceKm < 0.0
            || !DirectGeodesicParameters.TryCreate(start, initialAzimuthRadians,
                semiMajorAxisKm, semiMinorAxisKm, flattening,
                out DirectGeodesicParameters parameters))
        {
            return false;
        }
        return parameters.TryCompute(distanceKm,
            out destinationLatitudeRadians, out destinationLongitudeRadians);
    }

    private static (double XKmPerSecond, double YKmPerSecond, double ZKmPerSecond) LocalVelocityToEarthCenteredEarthFixed(
        TerrainGeographicCoordinate coordinate,
        double eastVelocityKmPerSecond, double northVelocityKmPerSecond, double upVelocityKmPerSecond)
    {
        double latitudeRadians = DegreesToRadians(coordinate.LatitudeDegrees);
        double longitudeRadians = DegreesToRadians(coordinate.LongitudeDegrees);
        double eastX = -Math.Sin(longitudeRadians);
        double eastY = Math.Cos(longitudeRadians);
        double northX = -Math.Sin(latitudeRadians) * Math.Cos(longitudeRadians);
        double northY = -Math.Sin(latitudeRadians) * Math.Sin(longitudeRadians);
        double northZ = Math.Cos(latitudeRadians);
        double upX = Math.Cos(latitudeRadians) * Math.Cos(longitudeRadians);
        double upY = Math.Cos(latitudeRadians) * Math.Sin(longitudeRadians);
        double upZ = Math.Sin(latitudeRadians);
        return (eastVelocityKmPerSecond * eastX + northVelocityKmPerSecond * northX + upVelocityKmPerSecond * upX,
            eastVelocityKmPerSecond * eastY + northVelocityKmPerSecond * northY + upVelocityKmPerSecond * upY,
            northVelocityKmPerSecond * northZ + upVelocityKmPerSecond * upZ);
    }

    private static (double EastKmPerSecond, double NorthKmPerSecond, double UpKmPerSecond)
        EarthCenteredEarthFixedVelocityToLocal(
            TerrainGeographicCoordinate coordinate,
            double xKmPerSecond, double yKmPerSecond, double zKmPerSecond)
    {
        double latitudeRadians = DegreesToRadians(coordinate.LatitudeDegrees);
        double longitudeRadians = DegreesToRadians(coordinate.LongitudeDegrees);
        double east = -Math.Sin(longitudeRadians) * xKmPerSecond
            + Math.Cos(longitudeRadians) * yKmPerSecond;
        double north = -Math.Sin(latitudeRadians) * Math.Cos(longitudeRadians) * xKmPerSecond
            - Math.Sin(latitudeRadians) * Math.Sin(longitudeRadians) * yKmPerSecond
            + Math.Cos(latitudeRadians) * zKmPerSecond;
        double up = Math.Cos(latitudeRadians) * Math.Cos(longitudeRadians) * xKmPerSecond
            + Math.Cos(latitudeRadians) * Math.Sin(longitudeRadians) * yKmPerSecond
            + Math.Sin(latitudeRadians) * zKmPerSecond;
        return (east, north, up);
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);

    private static double NormalizeSignedRadians(double radians)
    {
        double normalized = (radians + Math.PI) % (2.0 * Math.PI);
        if (normalized < 0.0)
            normalized += 2.0 * Math.PI;
        return normalized - Math.PI;
    }

    private static double NormalizeDegrees(double degrees)
    {
        double normalized = degrees % 360.0;
        return normalized < 0.0 ? normalized + 360.0 : normalized;
    }
}
