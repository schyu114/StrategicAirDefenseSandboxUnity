using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json.Serialization;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// One altitude slice read from an engine fuel-flow chart. Values are per-engine lb/hour;
/// the chart domain is explicit so callers never silently extrapolate beyond it.
/// </summary>
public sealed class AircraftFuelFlowCurve
{
    private readonly ReadOnlyCollection<double> _poundsPerHourSamples;

    public double AltitudeKm { get; }
    public double FirstMach { get; }
    public double MachStep { get; }
    public IReadOnlyList<double> PoundsPerHourSamples => _poundsPerHourSamples;
    public double LastMach => FirstMach + MachStep * (_poundsPerHourSamples.Count - 1);

    public AircraftFuelFlowCurve(double altitudeKm, double firstMach, double machStep, IEnumerable<double> poundsPerHourSamples)
        : this(altitudeKm, firstMach, machStep, poundsPerHourSamples?.ToArray()
            ?? throw new ArgumentNullException(nameof(poundsPerHourSamples)))
    {
    }

    [JsonConstructor]
    public AircraftFuelFlowCurve(double altitudeKm, double firstMach, double machStep,
        IReadOnlyList<double> poundsPerHourSamples)
    {
        if (poundsPerHourSamples is null)
            throw new ArgumentNullException(nameof(poundsPerHourSamples));
        double[] samples = poundsPerHourSamples.ToArray();
        if (!double.IsFinite(altitudeKm) || altitudeKm < 0.0
            || !double.IsFinite(firstMach) || firstMach < 0.0
            || !double.IsFinite(machStep) || machStep <= 0.0
            || samples.Length < 2
            || samples.Any(value => !double.IsFinite(value) || value <= 0.0))
        {
            throw new ArgumentOutOfRangeException(nameof(poundsPerHourSamples),
                "Fuel-flow chart curves require finite non-negative coordinates and at least two positive flow samples.");
        }

        AltitudeKm = altitudeKm;
        FirstMach = firstMach;
        MachStep = machStep;
        _poundsPerHourSamples = Array.AsReadOnly(samples);
    }

    public bool TryGetPoundsPerHour(double mach, out double poundsPerHour)
    {
        poundsPerHour = 0.0;
        if (!double.IsFinite(mach) || mach < FirstMach - 1e-9 || mach > LastMach + 1e-9)
            return false;

        double samplePosition = Math.Clamp((mach - FirstMach) / MachStep, 0.0, _poundsPerHourSamples.Count - 1.0);
        int lowerIndex = (int)Math.Floor(samplePosition);
        if (lowerIndex >= _poundsPerHourSamples.Count - 1)
        {
            poundsPerHour = _poundsPerHourSamples[^1];
            return true;
        }

        double fraction = samplePosition - lowerIndex;
        poundsPerHour = _poundsPerHourSamples[lowerIndex]
            + (_poundsPerHourSamples[lowerIndex + 1] - _poundsPerHourSamples[lowerIndex]) * fraction;
        return double.IsFinite(poundsPerHour) && poundsPerHour > 0.0;
    }
}

/// <summary>A piecewise-linear altitude/Mach map which rejects missing coverage instead of extrapolating.</summary>
public sealed class AircraftFuelFlowMap
{
    private readonly ReadOnlyCollection<AircraftFuelFlowCurve> _curves;

    public IReadOnlyList<AircraftFuelFlowCurve> Curves => _curves;

    public AircraftFuelFlowMap(IEnumerable<AircraftFuelFlowCurve> curves)
        : this(curves?.ToArray() ?? throw new ArgumentNullException(nameof(curves)))
    {
    }

    [JsonConstructor]
    public AircraftFuelFlowMap(IReadOnlyList<AircraftFuelFlowCurve> curves)
    {
        if (curves is null)
            throw new ArgumentNullException(nameof(curves));
        AircraftFuelFlowCurve[] items = curves.ToArray();
        if (items.Length < 2 || items.Any(curve => curve is null))
            throw new ArgumentException("A fuel-flow map requires at least two altitude curves.", nameof(curves));
        for (int index = 1; index < items.Length; index++)
        {
            if (items[index].AltitudeKm <= items[index - 1].AltitudeKm)
                throw new ArgumentException("Fuel-flow altitude curves must be strictly increasing.", nameof(curves));
        }

        _curves = Array.AsReadOnly(items);
    }

    public bool TryGetPoundsPerHour(double altitudeKm, double mach, out double poundsPerHour)
    {
        poundsPerHour = 0.0;
        if (!double.IsFinite(altitudeKm) || !double.IsFinite(mach)
            || altitudeKm < _curves[0].AltitudeKm - 1e-9
            || altitudeKm > _curves[^1].AltitudeKm + 1e-9)
        {
            return false;
        }

        for (int index = 0; index < _curves.Count; index++)
        {
            AircraftFuelFlowCurve curve = _curves[index];
            if (Math.Abs(altitudeKm - curve.AltitudeKm) <= 1e-9)
                return curve.TryGetPoundsPerHour(mach, out poundsPerHour);
        }

        int upperIndex = 1;
        while (upperIndex < _curves.Count && _curves[upperIndex].AltitudeKm < altitudeKm)
            upperIndex++;
        if (upperIndex >= _curves.Count)
            return false;

        AircraftFuelFlowCurve lower = _curves[upperIndex - 1];
        AircraftFuelFlowCurve upper = _curves[upperIndex];
        if (!lower.TryGetPoundsPerHour(mach, out double lowerFlow)
            || !upper.TryGetPoundsPerHour(mach, out double upperFlow))
        {
            return false;
        }

        double altitudeFraction = (altitudeKm - lower.AltitudeKm) / (upper.AltitudeKm - lower.AltitudeKm);
        poundsPerHour = lowerFlow + (upperFlow - lowerFlow) * altitudeFraction;
        return double.IsFinite(poundsPerHour) && poundsPerHour > 0.0;
    }

    /// <summary>
    /// Projects an out-of-coverage request to the nearest point on a supported altitude curve
    /// or interpolated shared-Mach strip. The returned normalized distance is measured in local
    /// altitude/Mach sample cells; the lookup itself never extrapolates beyond source coverage.
    /// </summary>
    public bool TryGetNearestSupportedPoundsPerHour(double altitudeKm, double mach,
        out double poundsPerHour, out double normalizedCoverageDistance)
    {
        poundsPerHour = 0.0;
        normalizedCoverageDistance = double.PositiveInfinity;
        if (!double.IsFinite(altitudeKm) || !double.IsFinite(mach) || _curves.Count < 2)
            return false;

        double bestDistance = double.PositiveInfinity;
        double bestFlow = 0.0;

        double GetAltitudeGridStep(int curveIndex)
        {
            double stepKm = double.PositiveInfinity;
            if (curveIndex > 0)
                stepKm = Math.Min(stepKm, _curves[curveIndex].AltitudeKm - _curves[curveIndex - 1].AltitudeKm);
            if (curveIndex + 1 < _curves.Count)
                stepKm = Math.Min(stepKm, _curves[curveIndex + 1].AltitudeKm - _curves[curveIndex].AltitudeKm);
            return stepKm;
        }

        void Consider(double candidateAltitudeKm, double candidateMach, double altitudeGridStepKm, double machGridStep)
        {
            if (!double.IsFinite(altitudeGridStepKm) || altitudeGridStepKm <= 0.0
                || !double.IsFinite(machGridStep) || machGridStep <= 0.0
                || !TryGetPoundsPerHour(candidateAltitudeKm, candidateMach, out double candidateFlow))
            {
                return;
            }

            double altitudeCells = Math.Abs(altitudeKm - candidateAltitudeKm) / altitudeGridStepKm;
            double machCells = Math.Abs(mach - candidateMach) / machGridStep;
            double distance = Math.Max(altitudeCells, machCells);
            if (double.IsFinite(distance) && distance < bestDistance)
            {
                bestDistance = distance;
                bestFlow = candidateFlow;
            }
        }

        for (int index = 0; index < _curves.Count; index++)
        {
            AircraftFuelFlowCurve curve = _curves[index];
            double curveMach = Math.Clamp(mach, curve.FirstMach, curve.LastMach);
            Consider(curve.AltitudeKm, curveMach, GetAltitudeGridStep(index), curve.MachStep);

            if (index + 1 >= _curves.Count)
                continue;

            AircraftFuelFlowCurve lower = curve;
            AircraftFuelFlowCurve upper = _curves[index + 1];
            double sharedMinimumMach = Math.Max(lower.FirstMach, upper.FirstMach);
            double sharedMaximumMach = Math.Min(lower.LastMach, upper.LastMach);
            if (sharedMinimumMach > sharedMaximumMach)
                continue;

            double projectedAltitudeKm = Math.Clamp(altitudeKm, lower.AltitudeKm, upper.AltitudeKm);
            double projectedMach = Math.Clamp(mach, sharedMinimumMach, sharedMaximumMach);
            Consider(projectedAltitudeKm, projectedMach, upper.AltitudeKm - lower.AltitudeKm,
                Math.Min(lower.MachStep, upper.MachStep));
        }

        if (!double.IsFinite(bestDistance) || !double.IsFinite(bestFlow) || bestFlow <= 0.0)
            return false;

        poundsPerHour = bestFlow;
        normalizedCoverageDistance = bestDistance;
        return true;
    }
}

/// <summary>
/// Source-specific full-rating engine map. Only published chart points inside the declared
/// altitude/Mach domain are returned; partial-throttle values are not inferred from those
/// endpoints and must use the simulation's explicitly labeled fallback.
/// </summary>
public sealed class AircraftEngineFuelFlowProfile
{
    private const double PoundsToKilograms = 0.45359237;

    public string EngineVariant { get; }
    public string SourceUrl { get; }
    public string SourceConditions { get; }
    public string DataReadMethod { get; }
    public double GraphReadResolutionPoundsPerHour { get; }
    public int EngineCount { get; }
    public AircraftFuelFlowMap Military { get; }
    public AircraftFuelFlowMap MaximumAfterburner { get; }

    public AircraftEngineFuelFlowProfile(string engineVariant, string sourceUrl, string sourceConditions,
        string dataReadMethod, double graphReadResolutionPoundsPerHour, int engineCount,
        AircraftFuelFlowMap military, AircraftFuelFlowMap maximumAfterburner)
    {
        if (string.IsNullOrWhiteSpace(engineVariant) || string.IsNullOrWhiteSpace(sourceUrl)
            || string.IsNullOrWhiteSpace(sourceConditions) || string.IsNullOrWhiteSpace(dataReadMethod))
        {
            throw new ArgumentException("A source-backed fuel-flow profile requires a named variant, source, conditions, and read method.");
        }

        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out Uri? sourceUri)
            || (sourceUri.Scheme != Uri.UriSchemeHttp && sourceUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("A source-backed fuel-flow profile requires an absolute HTTP(S) source URL.", nameof(sourceUrl));
        }

        if (!double.IsFinite(graphReadResolutionPoundsPerHour) || graphReadResolutionPoundsPerHour <= 0.0)
            throw new ArgumentOutOfRangeException(nameof(graphReadResolutionPoundsPerHour));

        if (engineCount is < 1 or > 8)
            throw new ArgumentOutOfRangeException(nameof(engineCount));

        EngineVariant = engineVariant;
        SourceUrl = sourceUrl;
        SourceConditions = sourceConditions;
        DataReadMethod = dataReadMethod;
        GraphReadResolutionPoundsPerHour = graphReadResolutionPoundsPerHour;
        EngineCount = engineCount;
        Military = military ?? throw new ArgumentNullException(nameof(military));
        MaximumAfterburner = maximumAfterburner ?? throw new ArgumentNullException(nameof(maximumAfterburner));
    }

    public bool TryGetFuelFlowKgPerSecond(double altitudeKm, double mach, double throttle,
        bool afterburner, out double kilogramsPerSecond)
    {
        kilogramsPerSecond = 0.0;
        if (!double.IsFinite(throttle) || throttle < 0.999 || throttle > 1.0)
            return false;

        return TryGetChartReferenceFuelFlowKgPerSecond(altitudeKm, mach, afterburner,
            out kilogramsPerSecond);
    }

    /// <summary>
    /// Reads the source chart's full MIL or MAX AB value at a covered altitude/Mach point.
    /// Callers simulating partial throttle must treat this as a reference and explicitly blend
    /// it with an estimated partial-throttle model; this is not partial-throttle source data.
    /// </summary>
    public bool TryGetChartReferenceFuelFlowKgPerSecond(double altitudeKm, double mach,
        bool afterburner, out double kilogramsPerSecond)
    {
        kilogramsPerSecond = 0.0;
        AircraftFuelFlowMap map = afterburner ? MaximumAfterburner : Military;
        if (!map.TryGetPoundsPerHour(altitudeKm, mach, out double poundsPerHour))
            return false;

        kilogramsPerSecond = poundsPerHour * PoundsToKilograms * EngineCount / 3600.0;
        return double.IsFinite(kilogramsPerSecond) && kilogramsPerSecond > 0.0;
    }

    /// <summary>
    /// Reads the nearest in-domain chart edge for an out-of-domain request. Consumers may use
    /// this value only as an explicitly estimated handoff to a fallback; it is not extrapolated
    /// source data.
    /// </summary>
    public bool TryGetChartCoverageEdgeReferenceFuelFlowKgPerSecond(double altitudeKm, double mach,
        bool afterburner, out double kilogramsPerSecond, out double normalizedCoverageDistance)
    {
        kilogramsPerSecond = 0.0;
        normalizedCoverageDistance = double.PositiveInfinity;
        AircraftFuelFlowMap map = afterburner ? MaximumAfterburner : Military;
        if (!map.TryGetNearestSupportedPoundsPerHour(altitudeKm, mach,
                out double poundsPerHour, out normalizedCoverageDistance))
        {
            return false;
        }

        kilogramsPerSecond = poundsPerHour * PoundsToKilograms * EngineCount / 3600.0;
        return double.IsFinite(kilogramsPerSecond) && kilogramsPerSecond > 0.0;
    }
}

/// <summary>One source point in an engine maximum-thrust curve; thrust is per engine in lbf.</summary>
public readonly record struct AircraftEngineMaximumThrustPoint(double Mach, double ThrustPoundsForce);

/// <summary>One altitude slice of a source-backed engine maximum-thrust map.</summary>
public sealed class AircraftEngineMaximumThrustCurve
{
    private readonly ReadOnlyCollection<AircraftEngineMaximumThrustPoint> _points;

    public double AltitudeKm { get; }
    public IReadOnlyList<AircraftEngineMaximumThrustPoint> Points => _points;
    public double FirstMach => _points[0].Mach;
    public double LastMach => _points[^1].Mach;

    public AircraftEngineMaximumThrustCurve(double altitudeKm,
        IEnumerable<AircraftEngineMaximumThrustPoint> points)
        : this(altitudeKm, points?.ToArray() ?? throw new ArgumentNullException(nameof(points)))
    {
    }

    [JsonConstructor]
    public AircraftEngineMaximumThrustCurve(double altitudeKm,
        IReadOnlyList<AircraftEngineMaximumThrustPoint> points)
    {
        if (points is null)
            throw new ArgumentNullException(nameof(points));

        AircraftEngineMaximumThrustPoint[] samples = points.ToArray();
        if (!double.IsFinite(altitudeKm) || altitudeKm < 0.0 || samples.Length < 2)
            throw new ArgumentOutOfRangeException(nameof(points),
                "Thrust curves require a finite non-negative altitude and at least two Mach/thrust points.");

        for (int index = 0; index < samples.Length; index++)
        {
            AircraftEngineMaximumThrustPoint point = samples[index];
            if (!double.IsFinite(point.Mach) || point.Mach < 0.0
                || !double.IsFinite(point.ThrustPoundsForce) || point.ThrustPoundsForce <= 0.0
                || (index > 0 && samples[index - 1].Mach >= point.Mach))
            {
                throw new ArgumentOutOfRangeException(nameof(points), point,
                    "Thrust-curve Mach points must be finite, non-negative, strictly increasing, and have positive finite thrust.");
            }
        }

        AltitudeKm = altitudeKm;
        _points = Array.AsReadOnly(samples);
    }

    public bool TryGetThrustPoundsForce(double mach, out double thrustPoundsForce)
    {
        thrustPoundsForce = 0.0;
        if (!double.IsFinite(mach) || mach < FirstMach - 1e-9 || mach > LastMach + 1e-9)
            return false;

        double boundedMach = Math.Clamp(mach, FirstMach, LastMach);
        for (int index = 0; index < _points.Count; index++)
        {
            AircraftEngineMaximumThrustPoint lower = _points[index];
            if (Math.Abs(boundedMach - lower.Mach) <= 1e-9)
            {
                thrustPoundsForce = lower.ThrustPoundsForce;
                return true;
            }

            if (index + 1 >= _points.Count)
                break;

            AircraftEngineMaximumThrustPoint upper = _points[index + 1];
            if (boundedMach < upper.Mach)
            {
                double fraction = (boundedMach - lower.Mach) / (upper.Mach - lower.Mach);
                thrustPoundsForce = lower.ThrustPoundsForce
                    + (upper.ThrustPoundsForce - lower.ThrustPoundsForce) * fraction;
                return double.IsFinite(thrustPoundsForce) && thrustPoundsForce > 0.0;
            }
        }

        return false;
    }
}

/// <summary>
/// A piecewise-linear altitude/Mach engine-thrust surface. Adjacent altitude slices share their
/// lower-Mach coverage; a higher-Mach extension on the upper slice is interpolated only inside the
/// triangle bounded by the shared edge and the source's upper-slice samples. Unsupported points
/// remain unknown to source-only lookups; the map never silently extrapolates.
/// </summary>
public sealed class AircraftEngineMaximumThrustMap
{
    private readonly ReadOnlyCollection<AircraftEngineMaximumThrustCurve> _curves;

    public IReadOnlyList<AircraftEngineMaximumThrustCurve> Curves => _curves;
    public double FirstAltitudeKm => _curves[0].AltitudeKm;
    public double LastAltitudeKm => _curves[^1].AltitudeKm;
    public double FirstMach { get; }
    public double LastMach { get; }

    public AircraftEngineMaximumThrustMap(IEnumerable<AircraftEngineMaximumThrustCurve> curves)
        : this(curves?.ToArray() ?? throw new ArgumentNullException(nameof(curves)))
    {
    }

    [JsonConstructor]
    public AircraftEngineMaximumThrustMap(IReadOnlyList<AircraftEngineMaximumThrustCurve> curves)
    {
        if (curves is null)
            throw new ArgumentNullException(nameof(curves));

        AircraftEngineMaximumThrustCurve[] slices = curves.ToArray();
        if (slices.Length < 2 || slices.Any(curve => curve is null))
            throw new ArgumentException("An engine thrust map requires at least two altitude curves.", nameof(curves));

        FirstMach = slices[0].FirstMach;
        LastMach = slices[0].LastMach;
        for (int curveIndex = 1; curveIndex < slices.Length; curveIndex++)
        {
            AircraftEngineMaximumThrustCurve previous = slices[curveIndex - 1];
            AircraftEngineMaximumThrustCurve current = slices[curveIndex];
            if (current.AltitudeKm <= previous.AltitudeKm)
                throw new ArgumentException("Engine thrust-map altitudes must be strictly increasing.", nameof(curves));
            if (Math.Abs(current.FirstMach - previous.FirstMach) > 1e-9
                || current.LastMach < previous.LastMach - 1e-9)
            {
                throw new ArgumentException(
                    "Adjacent thrust-map slices must share their first Mach and may only extend coverage at higher Mach.",
                    nameof(curves));
            }

            bool upperContainsPreviousEndpoint = current.Points.Any(point =>
                Math.Abs(point.Mach - previous.LastMach) <= 1e-9);
            if (!upperContainsPreviousEndpoint)
                throw new ArgumentException(
                    "An upper thrust-map slice must contain the previous slice's final Mach as the shared interpolation boundary.",
                    nameof(curves));

            LastMach = current.LastMach;
        }

        _curves = Array.AsReadOnly(slices);
    }

    /// <summary>
    /// Returns the source-supported Mach interval at one altitude. Between slices, the maximum
    /// Mach follows the sloped boundary of the extension triangle; this preserves continuity.
    /// </summary>
    public bool TryGetSupportedMachRange(double altitudeKm, out double firstMach, out double lastMach)
    {
        firstMach = 0.0;
        lastMach = 0.0;
        if (!double.IsFinite(altitudeKm)
            || altitudeKm < FirstAltitudeKm - 1e-9 || altitudeKm > LastAltitudeKm + 1e-9)
        {
            return false;
        }

        double boundedAltitudeKm = Math.Clamp(altitudeKm, FirstAltitudeKm, LastAltitudeKm);
        for (int index = 0; index < _curves.Count; index++)
        {
            AircraftEngineMaximumThrustCurve curve = _curves[index];
            if (Math.Abs(boundedAltitudeKm - curve.AltitudeKm) <= 1e-9)
            {
                firstMach = curve.FirstMach;
                lastMach = curve.LastMach;
                return true;
            }
        }

        int upperIndex = 1;
        while (upperIndex < _curves.Count && _curves[upperIndex].AltitudeKm < boundedAltitudeKm)
            upperIndex++;
        if (upperIndex >= _curves.Count)
            return false;

        AircraftEngineMaximumThrustCurve lower = _curves[upperIndex - 1];
        AircraftEngineMaximumThrustCurve upper = _curves[upperIndex];
        double altitudeFraction = (boundedAltitudeKm - lower.AltitudeKm)
            / (upper.AltitudeKm - lower.AltitudeKm);
        firstMach = lower.FirstMach;
        lastMach = lower.LastMach + (upper.LastMach - lower.LastMach) * altitudeFraction;
        return double.IsFinite(lastMach) && lastMach >= firstMach;
    }

    public bool TryGetThrustPoundsForce(double altitudeKm, double mach, out double thrustPoundsForce)
    {
        thrustPoundsForce = 0.0;
        if (!double.IsFinite(altitudeKm) || !double.IsFinite(mach)
            || altitudeKm < FirstAltitudeKm - 1e-9 || altitudeKm > LastAltitudeKm + 1e-9
            || !TryGetSupportedMachRange(altitudeKm, out double supportedFirstMach, out double supportedLastMach)
            || mach < supportedFirstMach - 1e-9 || mach > supportedLastMach + 1e-9)
        {
            return false;
        }

        double boundedAltitudeKm = Math.Clamp(altitudeKm, FirstAltitudeKm, LastAltitudeKm);
        double boundedMach = Math.Clamp(mach, supportedFirstMach, supportedLastMach);
        for (int index = 0; index < _curves.Count; index++)
        {
            AircraftEngineMaximumThrustCurve curve = _curves[index];
            if (Math.Abs(boundedAltitudeKm - curve.AltitudeKm) <= 1e-9)
                return curve.TryGetThrustPoundsForce(boundedMach, out thrustPoundsForce);
        }

        int upperIndex = 1;
        while (upperIndex < _curves.Count && _curves[upperIndex].AltitudeKm < boundedAltitudeKm)
            upperIndex++;
        if (upperIndex >= _curves.Count)
            return false;

        AircraftEngineMaximumThrustCurve lower = _curves[upperIndex - 1];
        AircraftEngineMaximumThrustCurve upper = _curves[upperIndex];
        if (boundedMach <= lower.LastMach + 1e-9)
        {
            if (!lower.TryGetThrustPoundsForce(boundedMach, out double lowerThrust)
                || !upper.TryGetThrustPoundsForce(boundedMach, out double upperThrust))
            {
                return false;
            }

            double altitudeFraction = (boundedAltitudeKm - lower.AltitudeKm)
                / (upper.AltitudeKm - lower.AltitudeKm);
            thrustPoundsForce = lowerThrust + (upperThrust - lowerThrust) * altitudeFraction;
            return double.IsFinite(thrustPoundsForce) && thrustPoundsForce > 0.0;
        }

        if (!lower.TryGetThrustPoundsForce(lower.LastMach, out double lowerBoundaryThrust))
            return false;

        AircraftEngineMaximumThrustPoint previousUpperPoint = default;
        bool foundSharedBoundary = false;
        for (int pointIndex = 0; pointIndex < upper.Points.Count; pointIndex++)
        {
            AircraftEngineMaximumThrustPoint upperPoint = upper.Points[pointIndex];
            if (!foundSharedBoundary)
            {
                if (Math.Abs(upperPoint.Mach - lower.LastMach) <= 1e-9)
                {
                    previousUpperPoint = upperPoint;
                    foundSharedBoundary = true;
                }
                continue;
            }

            if (boundedMach > upperPoint.Mach + 1e-9)
            {
                previousUpperPoint = upperPoint;
                continue;
            }

            return TryInterpolateThrustTriangle(
                lower.AltitudeKm, lower.LastMach, lowerBoundaryThrust,
                upper.AltitudeKm, previousUpperPoint.Mach, previousUpperPoint.ThrustPoundsForce,
                upper.AltitudeKm, upperPoint.Mach, upperPoint.ThrustPoundsForce,
                boundedAltitudeKm, boundedMach, out thrustPoundsForce);
        }

        return false;
    }

    private static bool TryInterpolateThrustTriangle(
        double altitudeA, double machA, double thrustA,
        double altitudeB, double machB, double thrustB,
        double altitudeC, double machC, double thrustC,
        double altitude, double mach, out double thrust)
    {
        thrust = 0.0;
        double denominator = (machB - machC) * (altitudeA - altitudeC)
            + (altitudeC - altitudeB) * (machA - machC);
        if (Math.Abs(denominator) <= 1e-12)
            return false;

        double weightA = ((machB - machC) * (altitude - altitudeC)
            + (altitudeC - altitudeB) * (mach - machC)) / denominator;
        double weightB = ((machC - machA) * (altitude - altitudeC)
            + (altitudeA - altitudeC) * (mach - machC)) / denominator;
        double weightC = 1.0 - weightA - weightB;
        if (weightA < -1e-9 || weightB < -1e-9 || weightC < -1e-9
            || weightA > 1.0 + 1e-9 || weightB > 1.0 + 1e-9 || weightC > 1.0 + 1e-9)
        {
            return false;
        }

        weightA = Math.Clamp(weightA, 0.0, 1.0);
        weightB = Math.Clamp(weightB, 0.0, 1.0);
        weightC = Math.Clamp(weightC, 0.0, 1.0);
        double weightSum = weightA + weightB + weightC;
        if (weightSum <= 0.0)
            return false;

        thrust = (weightA * thrustA + weightB * thrustB + weightC * thrustC) / weightSum;
        return double.IsFinite(thrust) && thrust > 0.0;
    }
}

/// <summary>
/// Source-conditioned maximum engine-thrust profile used for the afterburner command. The GAO
/// F414 table calls these values "maximum thrust" without naming an operating setting; mapping
/// that maximum setting to afterburner is an explicit simulation inference, not source wording.
/// Values are per-engine lbf; installed conversion and endpoint holds are explicit at the call site.
/// </summary>
public sealed class AircraftEngineMaximumAfterburningThrustProfile
{
    private const double PoundsForceToNewtons = 4.4482216152605;

    public string EngineVariant { get; }
    public string SourceUrl { get; }
    public string SourceConditions { get; }
    public string DataReadMethod { get; }
    public int EngineCount { get; }
    public AircraftEngineMaximumThrustMap MaximumAfterburningThrust { get; }

    public AircraftEngineMaximumAfterburningThrustProfile(string engineVariant, string sourceUrl,
        string sourceConditions, string dataReadMethod, int engineCount,
        AircraftEngineMaximumThrustMap maximumAfterburningThrust)
    {
        if (string.IsNullOrWhiteSpace(engineVariant) || string.IsNullOrWhiteSpace(sourceUrl)
            || string.IsNullOrWhiteSpace(sourceConditions) || string.IsNullOrWhiteSpace(dataReadMethod))
        {
            throw new ArgumentException("A source-backed engine thrust profile requires a variant, source, conditions, and read method.");
        }
        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out Uri? sourceUri)
            || (sourceUri.Scheme != Uri.UriSchemeHttp && sourceUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("A source-backed engine thrust profile requires an absolute HTTP(S) source URL.", nameof(sourceUrl));
        }
        if (engineCount is < 1 or > 8)
            throw new ArgumentOutOfRangeException(nameof(engineCount));

        EngineVariant = engineVariant;
        SourceUrl = sourceUrl;
        SourceConditions = sourceConditions;
        DataReadMethod = dataReadMethod;
        EngineCount = engineCount;
        MaximumAfterburningThrust = maximumAfterburningThrust
            ?? throw new ArgumentNullException(nameof(maximumAfterburningThrust));
    }

    /// <summary>Reads only source-covered points; this method never extrapolates.</summary>
    public bool TryGetSourceInstalledMaximumAfterburningThrustNewton(double altitudeKm, double mach,
        out double thrustNewton)
    {
        thrustNewton = 0.0;
        if (!MaximumAfterburningThrust.TryGetThrustPoundsForce(altitudeKm, mach,
                out double perEnginePoundsForce))
        {
            return false;
        }

        thrustNewton = perEnginePoundsForce * EngineCount * PoundsForceToNewtons;
        return double.IsFinite(thrustNewton) && thrustNewton > 0.0;
    }

    /// <summary>
    /// Estimates outside source coverage by holding the nearest table edge. The returned flag is
    /// false there; callers must not describe those endpoint-held values as published performance.
    /// </summary>
    public bool TryEstimateInstalledMaximumAfterburningThrustNewton(double altitudeKm, double mach,
        out double thrustNewton, out bool sourceCovered)
    {
        thrustNewton = 0.0;
        sourceCovered = false;
        if (!double.IsFinite(altitudeKm) || !double.IsFinite(mach))
            return false;

        sourceCovered = MaximumAfterburningThrust.TryGetThrustPoundsForce(altitudeKm, mach,
            out double perEnginePoundsForce);
        if (!sourceCovered)
        {
            double boundedAltitudeKm = Math.Clamp(altitudeKm,
                MaximumAfterburningThrust.FirstAltitudeKm, MaximumAfterburningThrust.LastAltitudeKm);
            if (!MaximumAfterburningThrust.TryGetSupportedMachRange(boundedAltitudeKm,
                    out double supportedFirstMach, out double supportedLastMach))
            {
                return false;
            }

            double boundedMach = Math.Clamp(mach, supportedFirstMach, supportedLastMach);
            if (!MaximumAfterburningThrust.TryGetThrustPoundsForce(boundedAltitudeKm, boundedMach,
                    out perEnginePoundsForce))
            {
                return false;
            }
        }

        thrustNewton = perEnginePoundsForce * EngineCount * PoundsForceToNewtons;
        return double.IsFinite(thrustNewton) && thrustNewton > 0.0;
    }
}

/// <summary>Numeric F414-GE-400 maximum-thrust values transcribed from the GAO/NAVAIR table.</summary>
public static class AircraftEngineThrustCatalog
{
    public const string F414Ge400SourceUrl = "https://www.gao.gov/assets/nsiad-96-98.pdf";

    /// <summary>
    /// Per-engine lbf at the published Mach samples. Table III.1 says "maximum thrust" but does
    /// not explicitly identify afterburner state. Sea-level values are identified as DoD data;
    /// 5,000/20,000/40,000-ft altitude curves are attributed to NAVAIR.
    /// </summary>
    public static AircraftEngineMaximumAfterburningThrustProfile F414Ge400MaximumAfterburning { get; } = new(
        "F414-GE-400",
        F414Ge400SourceUrl,
        "GAO/NSIAD-96-98, Appendix III, Table III.1: maximum engine thrust per engine (the table does not explicitly name afterburner state); sea-level standard-day values are attributed to DoD, and the 5,000-, 20,000-, and 40,000-ft values to NAVAIR. The simulation maps this maximum setting to its afterburner command as an inference. Values are engine thrust, not installed-aircraft thrust or a military-power curve.",
        "Transcribed all Table III.1 lbf/engine samples, including Mach 1.4 at 20,000/40,000 ft and Mach 1.6 at 40,000 ft. Interpolation is linear over shared altitude/Mach coverage and triangular over the sloped high-Mach extension; unsupported regions are never extrapolated. The installed aircraft uses two engines. Explicit edge holds beyond source coverage are simulation estimates, not source values.",
        2,
        new AircraftEngineMaximumThrustMap(new[]
        {
            new AircraftEngineMaximumThrustCurve(0.0, new[]
            {
                new AircraftEngineMaximumThrustPoint(0.8, 22_299.0),
                new AircraftEngineMaximumThrustPoint(0.9, 23_249.0),
                new AircraftEngineMaximumThrustPoint(1.0, 23_158.0),
                new AircraftEngineMaximumThrustPoint(1.2, 19_226.0)
            }),
            new AircraftEngineMaximumThrustCurve(5_000.0 * 0.0003048, new[]
            {
                new AircraftEngineMaximumThrustPoint(0.8, 20_112.0),
                new AircraftEngineMaximumThrustPoint(0.9, 20_622.0),
                new AircraftEngineMaximumThrustPoint(1.0, 21_208.0),
                new AircraftEngineMaximumThrustPoint(1.2, 20_576.0)
            }),
            new AircraftEngineMaximumThrustCurve(20_000.0 * 0.0003048, new[]
            {
                new AircraftEngineMaximumThrustPoint(0.8, 13_475.0),
                new AircraftEngineMaximumThrustPoint(0.9, 14_402.0),
                new AircraftEngineMaximumThrustPoint(1.0, 15_339.0),
                new AircraftEngineMaximumThrustPoint(1.2, 16_756.0),
                new AircraftEngineMaximumThrustPoint(1.4, 17_426.0)
            }),
            new AircraftEngineMaximumThrustCurve(40_000.0 * 0.0003048, new[]
            {
                new AircraftEngineMaximumThrustPoint(0.8, 5_681.0),
                new AircraftEngineMaximumThrustPoint(0.9, 6_301.0),
                new AircraftEngineMaximumThrustPoint(1.0, 6_983.0),
                new AircraftEngineMaximumThrustPoint(1.2, 8_481.0),
                new AircraftEngineMaximumThrustPoint(1.4, 10_048.0),
                new AircraftEngineMaximumThrustPoint(1.6, 10_920.0)
            })
        }));
}
