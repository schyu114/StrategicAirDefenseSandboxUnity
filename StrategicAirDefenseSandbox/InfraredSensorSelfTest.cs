namespace StrategicAirDefenseSandbox;

public static class InfraredSensorSelfTest
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    public static int Run()
    {
        try
        {
            VerifyEsmIrstFusion();
            foreach (int count in new[] { 100, 150 }) ValidateLargeWorld(count);
            Console.WriteLine("IRST SELF-TEST PASSED");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void VerifyEsmIrstFusion()
    {
        var world = new SimulationWorld(seed: 202611071) { Mode = GameMode.FreeBattle };
        Unit receiver = world.Deploy(world.Catalog.GetUnit("su35s"), Faction.Defender, 400, 400, out string receiverReason)
            ?? throw new InvalidOperationException("Deploy Su-35S ESM/IRST receiver: " + receiverReason);
        Unit emitter = world.Deploy(world.Catalog.GetUnit("f15c"), Faction.Attacker, 410, 400, out string emitterReason)
            ?? throw new InvalidOperationException("Deploy F-15C emitter: " + emitterReason);
        receiver.AutoControl = false;
        emitter.AutoControl = false;
        receiver.AltitudeKm = emitter.AltitudeKm = 10;
        receiver.HeadingDegrees = emitter.HeadingDegrees = 0;
        Require(world.SetRadarEmission(emitter, true, out string reason), reason);
        Require(world.SetSensorSelectionPolicy(receiver, SensorSelectionPolicy.PassiveIrst, out reason), reason);
        world.RefreshSensorTracksNow();

        RadarContact fused = world.GetRadarContacts(receiver).Single(contact => contact.UnitId == emitter.Id);
        Require(fused.IsInfraredSearchTrack
            && fused.Sources.HasFlag(TacticalTrackSource.Irst)
            && fused.Sources.HasFlag(TacticalTrackSource.Esm)
            && fused.IsPassiveEsm
            && fused.EsmObservation.IsAvailable
            && fused.EsmObservation.ReceiverUnitId == receiver.Id
            && fused.EsmObservation.HasBearing
            && fused.SensorBand == fused.EsmObservation.Band
            && fused.Detail >= fused.EsmObservation.Detail
            && !fused.HasPrecisePosition && !fused.HasPreciseRange,
            "合并IRST与ESM后必须保留同一接收机的被动观测，同时不得泄漏精确位置或距离。");
    }

    private static void ValidateLargeWorld(int count)
    {
        var world = EngineSelfTest.CreateMultiAssociationTestEnvironment(count, dense: true);
        // Keep the production command/power/logistics networks intact and replace four unlinked aircraft.
        foreach (var filler in world.Units.Where(unit => unit.IsAirUnit).Take(4).ToArray()) world.Units.Remove(filler);
        Unit Add(string id, Faction faction, double x, double y)
        {
            Unit unit = world.Deploy(world.Catalog.GetUnit(id), faction, x, y, out string reason)
                ?? throw new InvalidOperationException("Deploy " + id + ": " + reason);
            unit.AutoControl = false;
            return unit;
        }
        Unit first = Add("su35s", Faction.Defender, 400, 400);
        Unit second = Add("f35a", Faction.Defender, 400, 402);
        Unit target = Add("f15c", Faction.Attacker, 410, 400);
        Unit jammer = Add("krasukha4", Faction.Attacker, 401, 400);
        // This scenario isolates the ground jammer's recovery lifecycle. The catalog's
        // default F-15C loadout includes an active ALQ-131(V), which is a separate,
        // legitimate radar jammer and would prevent the receiver from seeing a clear interval.
        foreach (MountedWeapon mounted in target.Loadout.Where(item =>
            item.Definition.Role == WeaponRole.ElectronicWarfarePod))
            mounted.RemainingCount = 0;
        foreach (var unit in world.Units) unit.AutoControl = false;
        first.AltitudeKm = second.AltitudeKm = target.AltitudeKm = 10;
        first.HeadingDegrees = second.HeadingDegrees = target.HeadingDegrees = 0;
        Require(world.Units.Count == count, "Exact large-scene unit count");
        Dictionary<int, int?> commandRoots = world.Units.ToDictionary(unit => unit.Id, unit => unit.CommandRootUnitId);
        Require(world.SetRadarEmission(target, false, out var reason), reason);
        Require(world.SetSensorSelectionPolicy(first, SensorSelectionPolicy.PassiveIrst, out reason), reason);
        Require(world.SetSensorSelectionPolicy(second, SensorSelectionPolicy.PassiveIrst, out reason), reason);
        world.RefreshSensorTracksNow();
        RadarContact A() => world.GetInfraredSearchTrackContacts(first).Single(contact => contact.UnitId == target.Id);
        RadarContact B() => world.GetInfraredSearchTrackContacts(second).Single(contact => contact.UnitId == target.Id);
        var a = A(); var b = B();
        Require(a.IsInfraredSearchTrack && a.Sources == TacticalTrackSource.Irst && !a.HasPrecisePosition
            && !a.HasPreciseRange && double.IsNaN(a.X) && double.IsNaN(a.RangeKm), "IRST must not invent range/position");
        Require(Math.Abs(a.BearingDegrees - b.BearingDegrees) > 1, "Independent receivers must retain their own bearing");
        Require(world.GetRadarContacts(first).Any(contact => contact.UnitId == target.Id && contact.IsInfraredSearchTrack),
            "Production console must expose the receiver-local IRST contact");
        Require(!world.TryAcquireRadarLock(first, target, out _), "IRST bearing must not authorize a radar lock");
        Require(!world.SetSensorSelectionPolicy(target, SensorSelectionPolicy.PassiveIrst, out _), "Unequipped aircraft must not gain IRST");
        double oldBearing = a.BearingDegrees;
        target.Y += 2;
        Require(A().BearingDegrees == oldBearing, "Contact reads must not sample live target truth");
        world.RefreshSensorTracksNow();
        Require(Math.Abs(A().BearingDegrees - oldBearing) > 1, "A completed scan must refresh IRST bearing");
        // An unrelated receiver or stronger primary must not erase this receiver's IRST sample.
        first.InfraredSearchTrackEnabled = false;
        world.RefreshSensorTracksNow();
        Require(world.GetInfraredSearchTrackContacts(first).Count == 0 && B().IsInfraredSearchTrack,
            "Disabling one receiver must not erase another receiver's observation");
        first.InfraredSearchTrackEnabled = true;
        Require(world.SetSensorSelectionPolicy(first, SensorSelectionPolicy.Adaptive, out reason), reason);
        Require(world.SetRadarEmission(first, true, out reason), reason);
        Require(world.SetSensorSelectionPolicy(first, SensorSelectionPolicy.Adaptive, out reason), reason);
        world.RefreshSensorTracksNow();
        var initialEsm = world.GetRadarContacts(jammer).FirstOrDefault(contact => contact.UnitId == first.Id).EsmObservation;
        Require(initialEsm.IsAvailable, "ESM fixture must first observe the radiating radar");
        world.Update(1.1);
        Require(!first.RadarEmissionEnabled && first.AdaptiveIrstSuppressedRadar && first.IsPassiveSensorOnly
            && first.LastMeasuredRadarInterference >= .18, "Severe hostile jamming must select passive IRST");
        world.RefreshSensorTracksNow();
        Require(world.GetInfraredSearchTrackContacts(first).Any(contact => contact.UnitId == target.Id),
            "IRST must continue receiving while the radar is suppressed");
        var quietEsm = world.GetRadarContacts(jammer).FirstOrDefault(contact => contact.UnitId == first.Id).EsmObservation;
        Require(!quietEsm.IsAvailable || quietEsm.AgeSeconds >= .9,
            "A silent radar must not refresh enemy ESM observations");
        var saved = world.ExportState();
        var restored = new SimulationWorld();
        Require(restored.ImportState(saved, out reason), "Sensor save round-trip: " + reason);
        Unit restoredFirst = restored.GetUnit(first.Id)!;
        Require(restoredFirst.SensorSelectionPolicy == SensorSelectionPolicy.Adaptive && !restoredFirst.RadarEmissionEnabled
            && restoredFirst.AdaptiveIrstSuppressedRadar, "Save must preserve adaptive silence");
        saved.Version = SavedGameState.InfraredSearchTrackPolicyVersion - 1;
        var migrated = new SimulationWorld();
        Require(migrated.ImportState(saved, out reason), "Legacy sensor migration: " + reason);
        Require(migrated.GetUnit(first.Id)!.SensorSelectionPolicy == SensorSelectionPolicy.Manual
            && !migrated.GetUnit(first.Id)!.RadarEmissionEnabled, "Legacy explicit radar-off must remain manual-off");
        // The emission-state gate must remove active jamming/self-protection as well as radar emissions.
        Require(first.IsPassiveSensorOnly, "Passive sensor state must own RF suppression");
        var invalid = world.ExportState();
        invalid.Units.Single(unit => unit.Id == first.Id).SensorPolicyLastChangeSeconds = double.NaN;
        int priorCount = restored.Units.Count;
        Require(!restored.ImportState(invalid, out _) && restored.Units.Count == priorCount,
            "Invalid policy state must be rejected before mutating the world");
        // The simulation keeps entity lifecycle separate from the numeric HP field;
        // mirror the authoritative destroyed state so the jammer is removed from
        // receiver-side interference calculations just as it is in combat.
        jammer.HitPoints = 0;
        jammer.IsAlive = false;
        world.Update(4);
        Require(!first.RadarEmissionEnabled, "Radar must not reopen before minimum quiet hold");
        world.Update(8);
        Require(first.RadarEmissionEnabled && !first.AdaptiveIrstSuppressedRadar,
            $"Radar must recover after sustained clear interference (jammerAlive={jammer.IsAlive}, interference={first.LastMeasuredRadarInterference:0.###}, clearSince={first.SensorPolicyClearSinceSeconds:0.###}, changedAt={first.SensorPolicyLastChangeSeconds:0.###}, elapsed={world.ElapsedSimulationSeconds:0.###}).");
        Require(world.SetRadarEmission(first, false, out reason), reason);
        world.Update(2);
        Require(!first.RadarEmissionEnabled && first.SensorSelectionPolicy == SensorSelectionPolicy.Manual,
            "Automatic switching must respect manual override");
        string[] changedCommandRoots = world.Units
            .Where(unit => !commandRoots.TryGetValue(unit.Id, out int? previousRootId)
                || previousRootId != unit.CommandRootUnitId)
            .Select(unit =>
            {
                string previous = commandRoots.TryGetValue(unit.Id, out int? previousRootId)
                    ? previousRootId?.ToString() ?? "none"
                    : "new";
                return $"{unit.Id}:{previous}->{unit.CommandRootUnitId?.ToString() ?? "none"}";
            })
            .ToArray();
        Require(changedCommandRoots.Length == 0,
            $"Sensor policy must preserve command associations (changed={string.Join(",", changedCommandRoots)})");
        Require(!world.LastSensorScanUsedParallel, "Large-scene sensor tests must remain single-core");
        foreach (string id in new[] { "su27", "su30sm", "su35s", "mig29", "mig31bm", "f14d", "typhoon", "rafale_c", "f35a", "su57e", "j10c", "j20" })
            Require(world.Catalog.GetUnit(id).EffectiveInfraredSearchTrack is { IsValid: true }, "IRST capability missing: " + id);
        var geometryState = world.ExportState();
        var sensorState = geometryState.Units.Single(unit => unit.Id == first.Id);
        var targetState = geometryState.Units.Single(unit => unit.Id == target.Id);
        sensorState.HeadingDegrees = sensorState.PhysicsPitchDegrees = sensorState.PhysicsRollDegrees = 0;
        sensorState.AltitudeKm = targetState.AltitudeKm = 10;
        targetState.InfraredSignatureScale = 1;
        targetState.X = sensorState.X - 15;
        targetState.Y = sensorState.Y;
        var geometry = new SimulationWorld();
        Require(geometry.ImportState(geometryState, out reason), reason);
        geometry.RefreshSensorTracksNow();
        Require(!geometry.GetInfraredSearchTrackContacts(geometry.GetUnit(first.Id)!).Any(contact => contact.UnitId == target.Id),
            "IRST must respect the aft FOV boundary");
        targetState.X = sensorState.X + 200;
        Require(geometry.ImportState(geometryState, out reason), reason);
        geometry.RefreshSensorTracksNow();
        Require(!geometry.GetInfraredSearchTrackContacts(geometry.GetUnit(first.Id)!).Any(contact => contact.UnitId == target.Id),
            "IRST must respect physical range");
        targetState.X = sensorState.X + 45;
        Require(geometry.ImportState(geometryState, out reason), reason);
        geometry.RefreshSensorTracksNow();
        Require(geometry.GetInfraredSearchTrackContacts(geometry.GetUnit(first.Id)!).Any(contact => contact.UnitId == target.Id),
            "Clear-air weather fixture must begin with a real IRST measurement");
        Require(geometry.AddWeatherZone(WeatherType.Fog, sensorState.X + 22, sensorState.Y, 90, 1, out reason), reason);
        var fogState = geometry.ExportState();
        Require(geometry.ImportState(fogState, out reason), reason);
        geometry.RefreshSensorTracksNow();
        Require(!geometry.GetInfraredSearchTrackContacts(geometry.GetUnit(first.Id)!).Any(contact => contact.UnitId == target.Id),
            "Dense fog must attenuate the infrared envelope");
        Console.WriteLine($"IRST {count} units: independent-observations/no-truth-leak/radar-lock-gate/adaptive-silence/hysteresis/manual/save-migration/FOV/range/weather=PASS");
    }
}
