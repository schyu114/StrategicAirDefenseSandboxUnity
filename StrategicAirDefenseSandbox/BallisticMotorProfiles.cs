namespace StrategicAirDefenseSandbox;

/// <summary>
/// Source-bounded motor inputs for ballistic weapons. Values remain explicitly
/// approximate where the cited public source is secondary or does not publish
/// the complete flight model.
/// </summary>
internal sealed record BallisticMotorStage(
    double TotalStageMassKg,
    double PropellantMassKg,
    double AverageThrustNewtons,
    double AverageSpecificImpulseSeconds,
    double BurnDurationSeconds)
{
    public double DryMassKg => TotalStageMassKg - PropellantMassKg;

    public double AverageMassFlowKgPerSecond => PropellantMassKg / BurnDurationSeconds;
}

internal sealed record BallisticMotorProfile(
    string WeaponId,
    double TotalLaunchMassKg,
    double? PublishedBurnoutSpeedKmPerSecond,
    double? PublishedCeilingKm,
    IReadOnlyList<BallisticMotorStage> Stages,
    string SourceUrl,
    string StageDataProvenance)
{
    public double ResidualPayloadAndVehicleMassKg => TotalLaunchMassKg - Stages.Sum(stage => stage.TotalStageMassKg);

    public double TotalBurnDurationSeconds => Stages.Sum(stage => stage.BurnDurationSeconds);

    /// <summary>
    /// Reference speed for normalized kinetic energy. Prefer a published burnout
    /// speed; otherwise derive the ideal vacuum delta-v from the source-bounded
    /// stage masses and Isp rather than treating a catalog gameplay estimate as data.
    /// </summary>
    public double EnergyReferenceSpeedKmPerSecond { get; } = ResolveEnergyReferenceSpeed(
        PublishedBurnoutSpeedKmPerSecond, TotalLaunchMassKg, Stages);

    private static double ResolveEnergyReferenceSpeed(
        double? publishedBurnoutSpeedKmPerSecond,
        double totalLaunchMassKg,
        IReadOnlyList<BallisticMotorStage> stages)
    {
        if (publishedBurnoutSpeedKmPerSecond is double publishedSpeed)
        {
            return publishedSpeed;
        }

        double stackMassKg = totalLaunchMassKg;
        double idealDeltaVMetersPerSecond = 0.0;
        foreach (BallisticMotorStage stage in stages)
        {
            double postBurnMassKg = stackMassKg - stage.PropellantMassKg;
            if (!(stackMassKg > postBurnMassKg) || !(postBurnMassKg > 0.0))
            {
                return 0.0;
            }

            idealDeltaVMetersPerSecond += stage.AverageSpecificImpulseSeconds
                * BallisticMotorProfiles.StandardGravityMetersPerSecond2
                * Math.Log(stackMassKg / postBurnMassKg);
            stackMassKg -= stage.TotalStageMassKg;
        }

        return idealDeltaVMetersPerSecond / 1000.0;
    }

    public bool IsValidStageState(int stageIndex, double elapsedInStageSeconds)
    {
        if (stageIndex < 0 || stageIndex > Stages.Count || !double.IsFinite(elapsedInStageSeconds) || elapsedInStageSeconds < 0.0)
        {
            return false;
        }

        if (stageIndex == Stages.Count)
        {
            return elapsedInStageSeconds == 0.0;
        }

        return elapsedInStageSeconds < Stages[stageIndex].BurnDurationSeconds;
    }

    public double ExpectedProjectileAgeSeconds(int stageIndex, double elapsedInStageSeconds)
    {
        double expected = elapsedInStageSeconds;
        for (int index = 0; index < stageIndex && index < Stages.Count; index++)
        {
            expected += Stages[index].BurnDurationSeconds;
        }

        return expected;
    }

    /// <summary>Current stack mass from source stage mass, consumed propellant, and unspent upper stages.</summary>
    public double GetCurrentMassKg(int stageIndex, double elapsedInStageSeconds)
    {
        if (stageIndex >= Stages.Count)
        {
            return ResidualPayloadAndVehicleMassKg;
        }

        double mass = ResidualPayloadAndVehicleMassKg;
        for (int index = stageIndex + 1; index < Stages.Count; index++)
        {
            mass += Stages[index].TotalStageMassKg;
        }

        BallisticMotorStage current = Stages[stageIndex];
        double consumedFraction = Math.Clamp(elapsedInStageSeconds / current.BurnDurationSeconds, 0.0, 1.0);
        double propellantRemaining = current.PropellantMassKg * (1.0 - consumedFraction);
        return mass + current.DryMassKg + propellantRemaining;
    }
}

internal static class BallisticMotorProfiles
{
    public const int CurrentModelVersion = 3;

    // The USAF lists 36,030 kg total mass, approximately 15,000 mph at burnout,
    // and a 700-mile ceiling. Stage masses, propellant, mean thrust, Isp and burn
    // durations below come from Fetter (1990), Table 2. Its footnote attributes
    // Minuteman III stages 1/2 to 1991 personal communications with Aerojet and
    // Thiokol; they are secondary estimates, not current USAF telemetry.
    private static readonly BallisticMotorProfile MinutemanIii = new(
        WeaponId: "minuteman3",
        TotalLaunchMassKg: 36030.0,
        PublishedBurnoutSpeedKmPerSecond: 15000.0 * 1.609344 / 3600.0,
        PublishedCeilingKm: 700.0 * 1.609344,
        Stages:
        [
            new BallisticMotorStage(23230.0, 20780.0, 899000.0, 267.0, 61.0),
            new BallisticMotorStage(7270.0, 6230.0, 266000.0, 284.0, 65.0),
            new BallisticMotorStage(3710.0, 3306.0, 152000.0, 285.0, 61.0)
        ],
        SourceUrl: "https://spp.umd.edu/sites/default/files/2019-08/1990-MissilePrimer_0.pdf",
        StageDataProvenance: "Fetter 1990 Table 2; Minuteman III stages 1/2 attributed to 1991 Aerojet/Thiokol personal communications");

    // Fetter (1990), Table 2, lists approximate Pershing II stage masses,
    // propellant masses, mean Isp/thrust, and burn times; footnote b attributes
    // those figures to Martin Marietta's 20 July 1983 study. CSIS independently
    // reports 7,400 kg launch weight and a two-stage solid motor. Neither source
    // supplies a matched burnout speed, ceiling, drag curve, or trajectory history.
    private static readonly BallisticMotorProfile PershingIi = new(
        WeaponId: "pershing2",
        TotalLaunchMassKg: 7400.0,
        PublishedBurnoutSpeedKmPerSecond: null,
        PublishedCeilingKm: null,
        Stages:
        [
            new BallisticMotorStage(4110.0, 3580.0, 172000.0, 276.0, 58.0),
            new BallisticMotorStage(2600.0, 2250.0, 134000.0, 279.0, 46.0)
        ],
        SourceUrl: "https://spp.umd.edu/sites/default/files/2019-08/1990-MissilePrimer_0.pdf",
        StageDataProvenance: "Approximate stages: Fetter 1990 Table 2, footnote b cites Martin Marietta, Short burn time ICBM characteristics and considerations (20 July 1983); launch mass and two-stage solid motor: CSIS Missile Threat Pershing 2 (https://missilethreat.csis.org/missile/mgm-31b-pershing-2/). Catalog 2.30 km/s is not a published burnout speed; no Pershing II ceiling, drag curve, or matched trajectory history is available here.");

    // Spherical point-mass constants for the reduced 2D ballistic path. Use GM
    // directly rather than recomputing it from rounded G and Earth-mass values.
    // JPL DE440 gives GM_Earth=398600.435507 km^3/s^2; JPL's planetary table
    // gives a volume-equivalent mean radius of 6371.0084 km.
    // https://ssd.jpl.nasa.gov/doc/Park.2021.AJ.DE440.pdf
    // https://ssd.jpl.nasa.gov/planets/phys_par.html
    public const double EarthRadiusKm = 6371.0084;
    public const double EarthGravitationalParameterKm3PerSecond2 = 398600.435507;
    public const double StandardGravityMetersPerSecond2 = 9.80665;

    // Estimated handoff point from loft-path guidance to direct coordinate
    // terminal guidance. A 0.90 handoff was too late in the production integrated
    // 770 km target-loss regression: the vehicle passed the target downrange while
    // still tens of kilometres above it, then could not recover within the 8 G
    // modelled turn limit. No matched public Minuteman/Pershing guidance history
    // is available, so 0.80 remains an explicit, uncalibrated estimate.
    public const double EstimatedTerminalGuidanceStartProgress = 0.80;

    public static bool TryGet(WeaponDefinition weapon, out BallisticMotorProfile profile)
    {
        if (weapon.Role == WeaponRole.Ballistic)
        {
            return TryGet(weapon.Id, out profile);
        }

        profile = null!;
        return false;
    }

    public static bool TryGet(string weaponId, out BallisticMotorProfile profile)
    {
        profile = weaponId switch
        {
            "minuteman3" => MinutemanIii,
            "pershing2" => PershingIi,
            _ => null!
        };
        return profile is not null;
    }

    public static int ResolveModelVersion(WeaponDefinition weapon) => TryGet(weapon, out _) ? CurrentModelVersion : 0;

    public static bool IsValidSavedState(
        string weaponId,
        int modelVersion,
        int stageIndex,
        double elapsedInStageSeconds,
        double projectileAgeSeconds)
    {
        if (modelVersion == 0)
        {
            return stageIndex == 0 && elapsedInStageSeconds == 0.0;
        }

        // Versions 1 and 2 used a non-latched terminal handoff. Version 3
        // persists the handoff so imported trajectories cannot revert to the
        // reference arc after progress shifts under integrated velocity.
        if ((modelVersion is not (1 or 2) && modelVersion != CurrentModelVersion)
            || !TryGet(weaponId, out BallisticMotorProfile profile)
            || !profile.IsValidStageState(stageIndex, elapsedInStageSeconds))
        {
            return false;
        }

        double expectedAge = profile.ExpectedProjectileAgeSeconds(stageIndex, elapsedInStageSeconds);
        // Projectile age and the motor sub-stage clock are advanced by the same
        // fixed simulation step. They may differ by accumulated floating-point
        // noise, but not by an entire simulation tick; accepting that skew can
        // make expiry/lifecycle time disagree with the persisted burn state.
        const double stageClockToleranceSeconds = 1E-8;
        if (stageIndex < profile.Stages.Count)
        {
            return Math.Abs(projectileAgeSeconds - expectedAge) <= stageClockToleranceSeconds;
        }

        return projectileAgeSeconds + stageClockToleranceSeconds >= expectedAge;
    }
}
