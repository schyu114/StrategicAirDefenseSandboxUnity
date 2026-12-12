namespace StrategicAirDefenseSandbox;

public enum SensorSelectionPolicy { Manual, Adaptive, PassiveIrst }

/// <summary>Capability is documented; default envelopes/FOV/revisit are explicitly game estimates.</summary>
public sealed record InfraredSearchTrackProfile(string Name, double MaximumRangeKm = 40,
    double AzimuthDegrees = 120, double ElevationDegrees = 60, double RevisitSeconds = 1,
    string SourceUrl = "", string DataStatus = "Estimated game envelope, FOV and revisit; not published operational performance")
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 120 && SourceUrl != null && SourceUrl.Length <= 2048
        && DataStatus != null && DataStatus.Length <= 2048
        && double.IsFinite(MaximumRangeKm) && MaximumRangeKm > 0 && MaximumRangeKm <= 500
        && double.IsFinite(AzimuthDegrees) && AzimuthDegrees > 0 && AzimuthDegrees <= 360
        && double.IsFinite(ElevationDegrees) && ElevationDegrees > 0 && ElevationDegrees <= 180
        && double.IsFinite(RevisitSeconds) && RevisitSeconds >= .1 && RevisitSeconds <= 60;
}

public static class InfraredSensorCatalog
{
    // These are sensor-equipped variants, not an assumption that every fighter has IRST.
    // Optional targeting/IRST pods are not silently fitted to an unequipped aircraft.
    private static readonly IReadOnlyDictionary<string, InfraredSearchTrackProfile> BuiltIn =
        new Dictionary<string, InfraredSearchTrackProfile>(StringComparer.OrdinalIgnoreCase)
        {
            ["su27"] = new("OLS-27", SourceUrl: "https://www.cia.gov/readingroom/docs/DOC_0000261288.pdf"),
            ["su30sm"] = new("OLS", SourceUrl: "https://uacrussia.ru/en/aircraft/lineup/lineup/su-30sme/",
                DataStatus: "Su-30 family optical-system capability only; SM envelope, FOV and revisit estimated, SME specifications not substituted"),
            ["su35s"] = new("OLS-35", MaximumRangeKm: 80, SourceUrl: "https://uacrussia.ru/en/aircraft/lineup/military/su-35/",
                DataStatus: "Published up-to-80-km envelope with unspecified conditions; FOV, revisit and thermal-signature/weather response estimated"),
            ["mig29"] = new("OEPS-29", SourceUrl: "https://www.nationalmuseum.af.mil/Visit/Museum-Exhibits/Fact-Sheets/Display/Article/197174/mikoyan-gurevich-mig-29a/"),
            ["mig31bm"] = new("IRST", SourceUrl: "https://www.cia.gov/readingroom/docs/DOC_0000261288.pdf",
                DataStatus: "MiG-31 family IR search capability; BM-specific sensor performance is not confirmed; envelope, FOV and revisit estimated"),
            ["f14d"] = new("AN/AAS-42", SourceUrl: "https://www.globalsecurity.org/military/library/policy/navy/ntsp/f-14-a_2002.pdf"),
            ["typhoon"] = new("PIRATE", SourceUrl: "https://electronics.leonardo.com/documents/16277707/18431558/Pirate_IRST_Infrared_Search_and_Track_LQ_mm07797_.pdf"),
            ["rafale_c"] = new("FSO/OSF", SourceUrl: "https://www.dassault-aviation.com/en/defense/rafale/detect-and-pursue/"),
            ["f35a"] = new("EOTS", SourceUrl: "https://www.lockheedmartin.com/en-us/products/f-35-lightning-ii-eots.html"),
            ["su57e"] = new("101KS-V", SourceUrl: "https://war-sanctions.gur.gov.ua/en/page-su-57"),
            ["j10c"] = new("IRST", SourceUrl: "https://www.81.mil.cn/ChinaMilitary/rdxw_208665/16437688.html"),
            ["j20"] = new("红外光电搜索", SourceUrl: "https://www.nids.mod.go.jp/english/publication/commentary/pdf/commentary395e.pdf",
                DataStatus: "Publicly observed electro-optical hardware; IRST operating envelope, FOV and revisit estimated, not confirmed classified performance")
        };

    public static InfraredSearchTrackProfile? ForDefinition(UnitDefinition definition) =>
        definition.InfraredSearchTrack ?? (BuiltIn.TryGetValue(definition.Id, out var profile) ? profile : null);
}

public sealed partial class SimulationWorld
{
    private sealed partial class UnitTrack
    {
        private Dictionary<int, IrstObservation>? _irstObservations;
        public readonly record struct IrstObservation(Unit Sensor, double BearingDegrees, double SignalStrength, double SeenSimulationSeconds);
        public void RecordIrstObservation(Unit sensor, double bearing, SensorDetection detection, double time)
        {
            if (!detection.Detected || !detection.IsInfraredSearchTrack || !double.IsFinite(bearing)
                || !double.IsFinite(detection.Quality) || !double.IsFinite(time)) return;
            _irstObservations ??= new Dictionary<int, IrstObservation>();
            _irstObservations[sensor.Id] = new IrstObservation(sensor, NormalizeBearing(bearing), Math.Clamp(detection.Quality, 0, 1), time);
            if (Detection.IsInfraredSearchTrack && Detection.Sensor?.Id == sensor.Id)
            {
                Detection = detection;
                SeenSimulationSeconds = time;
            }
        }
        public bool PruneIrstObservations(double now)
        {
            if (_irstObservations == null) return false;
            List<int>? stale = null;
            foreach (var pair in _irstObservations)
                if (!CanUseIrst(pair.Value.Sensor) || now < pair.Value.SeenSimulationSeconds
                    || now - pair.Value.SeenSimulationSeconds > IrstRetentionSeconds(pair.Value.Sensor))
                    (stale ??= new List<int>()).Add(pair.Key);
            if (stale != null) foreach (int key in stale) _irstObservations.Remove(key);
            return _irstObservations.Count > 0;
        }
        public bool TryGetIrstObservation(int sensorId, out IrstObservation observation)
        {
            if (_irstObservations != null && _irstObservations.TryGetValue(sensorId, out observation)) return true;
            observation = default;
            return false;
        }
    }

    private static bool CanUseIrst(Unit sensor) => sensor.IsAlive && sensor.InfraredSearchTrackEnabled
        && sensor.Definition.EffectiveInfraredSearchTrack is { IsValid: true };

    private static double IrstRetentionSeconds(Unit sensor) => Math.Max(3,
        (sensor.Definition.EffectiveInfraredSearchTrack?.RevisitSeconds ?? 1) * 3);

    private bool TryGetFreshIrstObservation(Unit sensor, Unit target, out UnitTrack.IrstObservation observation)
    {
        observation = default;
        return CanUseIrst(sensor) && target.IsAlive && target.Faction != sensor.Faction
            && _unitTracks.TryGetValue((sensor.Faction, target.Id), out UnitTrack? track)
            && track != null && track.TryGetIrstObservation(sensor.Id, out observation)
            && ElapsedSimulationSeconds >= observation.SeenSimulationSeconds
            && ElapsedSimulationSeconds - observation.SeenSimulationSeconds <= IrstRetentionSeconds(sensor);
    }

    public IReadOnlyList<RadarContact> GetInfraredSearchTrackContacts(Unit sensor)
    {
        if (sensor == null || !CanUseIrst(sensor) || !ReferenceEquals(GetUnit(sensor.Id), sensor)) return Array.Empty<RadarContact>();
        var contacts = new List<RadarContact>();
        foreach (Unit target in Units)
        {
            if (!TryGetFreshIrstObservation(sensor, target, out UnitTrack.IrstObservation observation)) continue;
            contacts.Add(new RadarContact(target.TacticalEntityId, "红外目标 #" + target.Id, null,
                double.NaN, double.NaN, double.NaN, double.NaN, observation.BearingDegrees,
                target.Id, null, false, RadarContactDetail.Track, "空中红外目标", RadarBand.None, false, false,
                Math.Max(0, ElapsedSimulationSeconds - observation.SeenSimulationSeconds))
            {
                Sources = TacticalTrackSource.Irst, IsInfraredSearchTrack = true, SignalStrength = observation.SignalStrength
            });
        }
        return contacts.AsReadOnly();
    }

    private void MergeOwnIrstContacts(Unit sensor, List<RadarContact> contacts)
    {
        foreach (RadarContact infrared in GetInfraredSearchTrackContacts(sensor))
        {
            int index = contacts.FindIndex(contact => contact.UnitId == infrared.UnitId);
            if (index < 0) contacts.Add(infrared);
            else if (!contacts[index].HasPrecisePosition)
            {
                RadarContact previous = contacts[index];
                RadarContactDetail previousDetail = previous.EsmObservation.IsAvailable
                    && previous.EsmObservation.Detail > previous.Detail
                    ? previous.EsmObservation.Detail
                    : previous.Detail;
                bool preserveIdentification = previousDetail > infrared.Detail;
                contacts[index] = infrared with
                {
                    Label = preserveIdentification ? previous.Label : infrared.Label,
                    Detail = preserveIdentification ? previousDetail : infrared.Detail,
                    Classification = preserveIdentification ? previous.Classification : infrared.Classification,
                    SensorBand = previous.EsmObservation.IsAvailable ? previous.EsmObservation.Band : previous.SensorBand,
                    IsNetworkTrack = previous.IsNetworkTrack || infrared.IsNetworkTrack,
                    IsPassiveRwr = previous.IsPassiveRwr || infrared.IsPassiveRwr,
                    IsPassiveEsm = previous.IsPassiveEsm || infrared.IsPassiveEsm,
                    EstimatedDisplayDistanceKm = previous.EstimatedDisplayDistanceKm,
                    EstimatedDisplayBearingDegrees = previous.EstimatedDisplayBearingDegrees,
                    ProjectedMapCourseX = previous.ProjectedMapCourseX,
                    ProjectedMapCourseY = previous.ProjectedMapCourseY,
                    DirectlyKnownProjectileGuidancePhase = previous.DirectlyKnownProjectileGuidancePhase,
                    EsmObservation = previous.EsmObservation,
                    Sources = infrared.Sources | previous.Sources
                };
            }
        }
    }

    private SensorDetection EvaluateInfraredSearchTrackDetection(Unit sensor, Unit target)
    {
        if (!CanUseIrst(sensor) || !target.IsAlive || !target.IsAirUnit || target.Faction == sensor.Faction
            || !HasValidWorldPosition(sensor) || !HasValidWorldPosition(target)
            || !double.IsFinite(GetEngagementAltitudeKm(sensor)) || !double.IsFinite(GetEngagementAltitudeKm(target)))
            return SensorDetection.None;
        InfraredSearchTrackProfile profile = sensor.Definition.EffectiveInfraredSearchTrack!;
        double distance = MeasureDistance3DKm(sensor.X, sensor.Y, GetEngagementAltitudeKm(sensor),
            target.X, target.Y, GetEngagementAltitudeKm(target));
        double signal = Math.Clamp(Math.Sqrt(Math.Max(0, target.InfraredSignatureScale)), 0, 1.6);
        double maximumRange = profile.MaximumRangeKm * signal;
        if (distance > maximumRange || maximumRange <= 0) return SensorDetection.None;
        double bearing = MeasureInitialGameHeadingDegrees(sensor.X, sensor.Y, target.X, target.Y);
        double groundRange = MeasureSurfaceDistanceKm(sensor.X, sensor.Y, target.X, target.Y);
        double elevation = Math.Atan2(GetEngagementAltitudeKm(target) - GetEngagementAltitudeKm(sensor), Math.Max(1e-9, groundRange));
        double azimuth = (bearing - sensor.HeadingDegrees) * Math.PI / 180;
        double pitch = (sensor.IsAirUnit ? sensor.AircraftPhysics.PitchDegrees : 0) * Math.PI / 180;
        double roll = (sensor.IsAirUnit ? sensor.AircraftPhysics.RollDegrees : 0) * Math.PI / 180;
        // Transform the local horizontal LOS into the aircraft body frame before FOV clipping.
        double forward = Math.Cos(pitch) * Math.Cos(elevation) * Math.Cos(azimuth) + Math.Sin(pitch) * Math.Sin(elevation);
        double right = Math.Cos(elevation) * Math.Sin(azimuth);
        double up = -Math.Sin(pitch) * Math.Cos(elevation) * Math.Cos(azimuth) + Math.Cos(pitch) * Math.Sin(elevation);
        double bodyRight = right * Math.Cos(roll) + up * Math.Sin(roll);
        double bodyUp = up * Math.Cos(roll) - right * Math.Sin(roll);
        double bodyAzimuth = Math.Atan2(bodyRight, forward) * 180 / Math.PI;
        double bodyElevation = Math.Atan2(bodyUp, Math.Sqrt(forward * forward + bodyRight * bodyRight)) * 180 / Math.PI;
        if (Math.Abs(bodyAzimuth) > profile.AzimuthDegrees * .5 || Math.Abs(bodyElevation) > profile.ElevationDegrees * .5)
            return SensorDetection.None;
        if (TerrainBlocksLineOfSight(sensor, target.X, target.Y, GetEngagementAltitudeKm(target), true, 2.3))
            return SensorDetection.None;
        double weather = WeatherPassiveElectroOpticalFactor(GetWeatherExposureAlongLine(sensor.X, sensor.Y, target.X, target.Y));
        maximumRange *= Math.Clamp(weather, 0, 1);
        maximumRange = Math.Min(maximumRange, PassiveElectroOpticalHorizonKm(sensor, target.X, target.Y, GetEngagementAltitudeKm(target), true, 2.3));
        if (distance > maximumRange || maximumRange <= 0) return SensorDetection.None;
        double quality = Math.Clamp((1 - distance / Math.Max(1e-9, maximumRange)) * .7 + .2, .05, .9);
        return new SensorDetection(true, RadarContactDetail.Track, quality, RadarBand.None, sensor,
            IsPassiveRwr: false, IsInfraredSearchTrack: true);
    }

    /// <summary>Receiver-side interference from actual hostile radiating EW equipment, not hidden target quality.</summary>
    private double MeasureHostileRadarInterference(Unit receiver)
    {
        double strongest = 0;
        foreach (Unit emitter in Units)
        {
            if (!emitter.IsAlive || !HasValidWorldPosition(emitter) || emitter.Faction == receiver.Faction
                || (EffectiveElectronicWarfareFunctions(emitter)
                    & (ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.RadarDeceptionJamming)) == 0) continue;
            double radius = EffectiveRadarJammingRadiusKm(emitter);
            double effect = EffectiveRadarJammingEffect(emitter);
            if (radius <= 0 || effect <= 0) continue;
            double distance = MeasureDistance3DKm(receiver.X, receiver.Y, GetEngagementAltitudeKm(receiver),
                emitter.X, emitter.Y, GetEngagementAltitudeKm(emitter));
            if (distance > radius || TerrainBlocksLineOfSight(receiver, emitter.X, emitter.Y,
                GetEngagementAltitudeKm(emitter), emitter.IsAirUnit, 2.3)) continue;
            strongest = 1 - (1 - strongest) * (1 - Math.Clamp(effect, 0, .55) * SmoothZoneInfluence(distance / SafeSimulationDistance(radius)));
        }
        return strongest;
    }

    private double _lastAdaptiveSensorPolicyCheckSeconds = -1;
    private void UpdateAdaptiveSensorPolicies()
    {
        if (ElapsedSimulationSeconds >= _lastAdaptiveSensorPolicyCheckSeconds
            && ElapsedSimulationSeconds - _lastAdaptiveSensorPolicyCheckSeconds < 1) return;
        _lastAdaptiveSensorPolicyCheckSeconds = ElapsedSimulationSeconds;
        foreach (Unit unit in Units)
        {
            if (!CanUseIrst(unit) || !HasValidWorldPosition(unit) || unit.SensorSelectionPolicy != SensorSelectionPolicy.Adaptive
                || !unit.Definition.HasControllableRadarEmissionCapabilityFor(unit.DetectionKm)
                || ElapsedSimulationSeconds - unit.SensorPolicyLastCheckSeconds < 1) continue;
            unit.SensorPolicyLastCheckSeconds = ElapsedSimulationSeconds;
            double interference = MeasureHostileRadarInterference(unit);
            unit.LastMeasuredRadarInterference = interference;
            if (interference >= .18)
            {
                unit.SensorPolicyClearSinceSeconds = -1;
                if (unit.RadarEmissionEnabled && ElapsedSimulationSeconds - unit.SensorPolicyLastChangeSeconds >= 2)
                {
                    unit.AdaptiveIrstSuppressedRadar = true;
                    if (SetRadarEmissionCore(unit, false, out _))
                    {
                        unit.SensorPolicyLastChangeSeconds = ElapsedSimulationSeconds;
                    }
                    else unit.AdaptiveIrstSuppressedRadar = false;
                }
            }
            else if (interference <= .08 && unit.AdaptiveIrstSuppressedRadar)
            {
                if (unit.SensorPolicyClearSinceSeconds < 0) unit.SensorPolicyClearSinceSeconds = ElapsedSimulationSeconds;
                if (ElapsedSimulationSeconds - unit.SensorPolicyClearSinceSeconds >= 3
                    && ElapsedSimulationSeconds - unit.SensorPolicyLastChangeSeconds >= 10
                    && SetRadarEmissionCore(unit, true, out _))
                {
                    unit.AdaptiveIrstSuppressedRadar = false;
                    unit.SensorPolicyLastChangeSeconds = ElapsedSimulationSeconds;
                }
            }
            else unit.SensorPolicyClearSinceSeconds = -1;
        }
    }

    public bool SetSensorSelectionPolicy(Unit unit, SensorSelectionPolicy policy, out string reason)
    {
        if (unit == null || !unit.IsAlive || !ReferenceEquals(GetUnit(unit.Id), unit)
            || unit.Definition.EffectiveInfraredSearchTrack is not { IsValid: true }
            || !Enum.IsDefined(typeof(SensorSelectionPolicy), policy))
        {
            reason = "单位或IRST策略无效。";
            return false;
        }
        if (HasBudgetMatch && unit.Faction != PlayerFaction)
        {
            reason = "只能控制己方单位。";
            return false;
        }
        bool radar = unit.Definition.HasControllableRadarEmissionCapabilityFor(unit.DetectionKm);
        if (!radar && policy == SensorSelectionPolicy.Manual)
        {
            reason = "该单位没有主动雷达。";
            return false;
        }
        unit.SensorSelectionPolicy = policy;
        unit.AdaptiveIrstSuppressedRadar = false;
        unit.InfraredSearchTrackEnabled = true;
        unit.SensorPolicyLastCheckSeconds = -1;
        unit.SensorPolicyLastChangeSeconds = ElapsedSimulationSeconds - 10;
        unit.SensorPolicyClearSinceSeconds = -1;
        if (policy == SensorSelectionPolicy.PassiveIrst)
        {
            if (radar) return SetRadarEmissionCore(unit, false, out reason);
            unit.RadarEmissionEnabled = false;
        }
        if (radar && policy == SensorSelectionPolicy.Manual) return SetRadarEmissionCore(unit, true, out reason);
        if (radar && !unit.RadarEmissionEnabled) unit.AdaptiveIrstSuppressedRadar = true;
        InvalidateSensorTracks();
        reason = string.Empty;
        return true;
    }
}
