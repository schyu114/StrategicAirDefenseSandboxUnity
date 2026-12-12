using System.IO.Compression;
using System.Diagnostics;
using System.Text;

namespace StrategicAirDefenseSandbox;

internal static class TerrainMapDocumentSelfTest
{
    private static long GetTotalAllocatedBytesForSelfTest()
    {
#if NET6_0_OR_GREATER
        return GC.GetTotalAllocatedBytes(precise: true);
#else
        return GC.GetAllocatedBytesForCurrentThread();
#endif
    }

    public static void Run()
    {
        BattlefieldPreset preset = DataCatalog.BattlefieldPresets.Single(candidate =>
            string.Equals(candidate.TerrainProfileId, "russia_ukraine_theater", StringComparison.OrdinalIgnoreCase));
        Assert(TerrainProfiles.TryGet(preset.TerrainProfileId, out TerrainProfile? sourceProfile)
            && sourceProfile is not null, "The built-in georeferenced DEM must be available.");
        TerrainProfile referenceProfile = sourceProfile!;
        Assert(TerrainMapDocumentFactory.TryCreateFromBuiltIn(preset, referenceProfile,
            out TerrainMapDocument? sourceDocument, out string factoryReason), factoryReason);
        TerrainMapDocument document = sourceDocument!;
        Assert(document.Id == "map.builtin." + preset.Id && document.GridWidth == referenceProfile.Width
            && document.GridHeight == referenceProfile.Height && document.MapFrame is not null
            && document.TerrainFeatures.Count == preset.Terrain.Count
            && document.WeatherFeatures.Count == preset.Weather.Count,
            "The exported document must preserve stable map identity, exact DEM grid, georeference, terrain and weather.");

        TerrainProfile documentProfile = document.CreateTerrainProfile();
        foreach ((double X, double Y) point in new[] { (0.0, 0.0), (0.13, 0.27), (0.5, 0.5), (0.91, 0.42), (1.0, 1.0) })
        {
            Assert(documentProfile.SampleNormalized(point.X, point.Y) == referenceProfile.SampleNormalized(point.X, point.Y),
                "The shared runtime terrain view must return the same high-precision samples as the source profile.");
        }

        string temporaryRoot = Path.Combine(Path.GetTempPath(), "sas-map-document-self-test-" + Guid.NewGuid().ToString("N"));
        if (Directory.Exists(temporaryRoot) || File.Exists(temporaryRoot))
            throw new InvalidOperationException("The unique self-test path unexpectedly already exists.");
        bool createdTemporaryRoot = false;
        try
        {
            Directory.CreateDirectory(temporaryRoot);
            createdTemporaryRoot = true;
            string libraryDirectory = Path.Combine(temporaryRoot, "library");
            string importDirectory = Path.Combine(temporaryRoot, "imported");
            Directory.CreateDirectory(libraryDirectory);
            Directory.CreateDirectory(importDirectory);
            string packagePath = Path.Combine(libraryDirectory, document.Id + TerrainMapPackageStore.PackageExtension);

            var successfulSaveProgress = new RecordingProgress();
            Assert(TerrainMapPackageStore.TrySaveNew(packagePath, document, successfulSaveProgress,
                CancellationToken.None,
                out TerrainMapPackageIdentity? savedIdentity, out string saveReason), saveReason);
            Assert(successfulSaveProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.EncodingElevations)
                && successfulSaveProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.WritingElevations)
                && successfulSaveProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.ReadyToCommit),
                "Package writing must report real encoding, archive-write and commit-ready stages.");
            var lastProgressByStage = new Dictionary<TerrainMapPackageSaveStage, long>();
            foreach (TerrainMapPackageSaveProgress item in successfulSaveProgress.Items.Where(item => item.TotalBytes > 0))
            {
                Assert(!lastProgressByStage.TryGetValue(item.Stage, out long previous)
                    || item.CompletedBytes >= previous,
                    $"Progress for {item.Stage} must be continuous and non-decreasing.");
                lastProgressByStage[item.Stage] = item.CompletedBytes;
            }
            Assert(savedIdentity is not null && savedIdentity.Id == document.Id
                && savedIdentity.Version == document.Version && savedIdentity.ContentSha256.Length == 64,
                "A successful save must return a stable content identity.");
            Assert(TerrainMapPackageStore.TryCreateIdentity(document,
                out TerrainMapPackageIdentity? computedIdentity, out string identityReason)
                && computedIdentity == savedIdentity, identityReason);
            byte[] savedPackageBytes = File.ReadAllBytes(packagePath);

            Assert(TerrainMapPackageStore.TryLoad(packagePath, out TerrainMapPackage? loaded, out string loadReason), loadReason);
            Assert(loaded is not null && loaded.Identity == savedIdentity
                && loaded.Document.Id == document.Id && loaded.Document.Version == document.Version
                && loaded.Document.GridWidth == document.GridWidth && loaded.Document.GridHeight == document.GridHeight
                && loaded.Document.GetElevationMeters(0, 0) == document.GetElevationMeters(0, 0)
                && loaded.Document.GetElevationMeters(document.GridWidth - 1, document.GridHeight - 1)
                    == document.GetElevationMeters(document.GridWidth - 1, document.GridHeight - 1)
                && loaded.Document.TerrainFeatures.SequenceEqual(document.TerrainFeatures)
                && loaded.Document.WeatherFeatures.SequenceEqual(document.WeatherFeatures),
                "Package round-trip must preserve metadata, exact height samples and environment definitions.");
            using (var cancelledRead = new CancellationTokenSource())
            {
                cancelledRead.Cancel();
                Assert(!TerrainMapPackageStore.TryLoad(packagePath, cancelledRead.Token,
                    out TerrainMapPackage? cancelledPackage, out string cancelledReadReason)
                    && cancelledPackage is null && cancelledReadReason.Contains("取消", StringComparison.Ordinal),
                    "The package reader's cancellable path must not return a partial document after cancellation.");
            }

            string tamperedPath = Path.Combine(temporaryRoot, "tampered.sasmap");
            CreateTamperedArchive(packagePath, tamperedPath);
            Assert(!TerrainMapPackageStore.TryLoad(tamperedPath, out TerrainMapPackage? tampered, out _)
                && tampered is null,
                "A changed elevation payload must fail its manifest SHA-256 check.");

            Assert(!TerrainMapPackageStore.TrySaveNew(packagePath, document,
                out TerrainMapPackageIdentity? duplicateSaveIdentity, out _)
                && duplicateSaveIdentity is null
                && File.ReadAllBytes(packagePath).SequenceEqual(savedPackageBytes),
                "Saving to an existing path must refuse overwrite and leave original bytes untouched.");

            const int cancellationDimension = 1024;
            var cancellationGrid = new short[cancellationDimension * cancellationDimension];
            Array.Fill(cancellationGrid, (short)250);
            var cancellationDocument = new TerrainMapDocument("map.test.cancel-save", "1.0.0",
                "Cancelable large save", "Progress and cancellation fixture", "Synthetic self-test fixture",
                100.0, 100.0, cancellationDimension, cancellationDimension, cancellationGrid);
            string cancelledPackagePath = Path.Combine(libraryDirectory, "cancelled.sasmap");
            using (var cancellation = new CancellationTokenSource())
            {
                var cancellationProgress = new RecordingProgress(item =>
                {
                    if (item.Stage == TerrainMapPackageSaveStage.WritingElevations && item.CompletedBytes > 0)
                        cancellation.Cancel();
                });
                Assert(!TerrainMapPackageStore.TrySaveNew(cancelledPackagePath, cancellationDocument,
                    cancellationProgress, cancellation.Token, out TerrainMapPackageIdentity? cancelledIdentity,
                    out string cancellationReason)
                    && cancellation.IsCancellationRequested && cancelledIdentity is null
                    && cancellationReason.Contains("取消", StringComparison.Ordinal)
                    && !File.Exists(cancelledPackagePath)
                    && !Directory.EnumerateFiles(libraryDirectory, ".*.tmp", SearchOption.TopDirectoryOnly).Any(),
                    "Cancellation during a large archive write must remove only its staging file and publish no partial map package.");
                Assert(cancellationProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.WritingElevations
                    && item.CompletedBytes > 0),
                    "The cancellation test must stop during the real elevation archive write, not before work begins.");
            }

            Assert(TerrainMapPackageStore.TryImport(packagePath, importDirectory,
                out TerrainMapPackageIdentity? importedIdentity, out string importReason), importReason);
            string importedPath = Path.Combine(importDirectory, document.Id + TerrainMapPackageStore.PackageExtension);
            Assert(importedIdentity == savedIdentity && File.Exists(importedPath),
                "A validated import must be installed under its stable resource ID.");
            byte[] importedBytes = File.ReadAllBytes(importedPath);
            Assert(!TerrainMapPackageStore.TryImport(packagePath, importDirectory,
                out TerrainMapPackageIdentity? duplicateImportIdentity, out _)
                && duplicateImportIdentity is null
                && File.ReadAllBytes(importedPath).SequenceEqual(importedBytes),
                "Importing an existing stable ID must not replace the installed package.");

            string lateCollisionDirectory = Path.Combine(temporaryRoot, "late-collision-library");
            Directory.CreateDirectory(lateCollisionDirectory);
            Assert(TerrainMapLibrary.TryOpen(lateCollisionDirectory, out TerrainMapLibrary? lateCollisionLibrary,
                out string lateCollisionOpenReason), lateCollisionOpenReason);
            TerrainMapLibrary collisionLibrary = lateCollisionLibrary!;
            IReadOnlyList<TerrainMapLibraryEntry> entriesBeforeLateCollision = collisionLibrary.Entries;
            IReadOnlyList<string> warningsBeforeLateCollision = collisionLibrary.LoadWarnings;
            var lateCollisionDocument = new TerrainMapDocument(document.Id, "2.0.0",
                "Externally installed newer map", document.Description, document.Attribution,
                document.MapWidthKm, document.MapHeightKm, document.GridWidth, document.GridHeight,
                document.CopyElevationGridMeters(), document.MapFrame, document.SourceProjection,
                document.SourceBounds, document.TerrainFeatures, document.WeatherFeatures);
            string lateCollisionPath = Path.Combine(lateCollisionDirectory,
                document.Id + TerrainMapPackageStore.PackageExtension);
            Assert(TerrainMapPackageStore.TrySaveNew(lateCollisionPath, lateCollisionDocument,
                out TerrainMapPackageIdentity? lateCollisionIdentity, out string lateCollisionSaveReason),
                lateCollisionSaveReason);
            byte[] lateCollisionBytes = File.ReadAllBytes(lateCollisionPath);
            bool lateCollisionImportAccepted = collisionLibrary.TryImport(packagePath,
                out TerrainMapLibraryEntry? rejectedLateCollision, out string lateCollisionImportReason);
            Assert(lateCollisionIdentity?.Version == "2.0.0"
                && !lateCollisionImportAccepted
                && !string.IsNullOrWhiteSpace(lateCollisionImportReason)
                && rejectedLateCollision is null
                && ReferenceEquals(collisionLibrary.Entries, entriesBeforeLateCollision)
                && ReferenceEquals(collisionLibrary.LoadWarnings, warningsBeforeLateCollision)
                && File.ReadAllBytes(lateCollisionPath).SequenceEqual(lateCollisionBytes)
                && !Directory.EnumerateFiles(lateCollisionDirectory, ".*.tmp.sasmap", SearchOption.TopDirectoryOnly).Any(),
                $"A same-ID package installed after the library snapshot must block import without replacing bytes, publishing a partial entry, or leaving staged files: {lateCollisionImportReason}");
            File.Delete(lateCollisionPath);
            Assert(collisionLibrary.TryImport(packagePath, out TerrainMapLibraryEntry? recoveredCollisionImport,
                    out string recoveredCollisionReason)
                && recoveredCollisionImport?.Package.Identity == savedIdentity
                && collisionLibrary.Entries.Count == 1
                && collisionLibrary.LoadWarnings.Count == 0,
                $"A rejected filesystem race must leave the same library usable for a later valid import: {recoveredCollisionReason}");
            Console.WriteLine("MAP-IMPORT-LATE-FILESYSTEM-COLLISION: conflicting-v2-preserved=true; library-snapshot/diagnostics-unchanged=true; staged-file-cleanup=true; retry-after-removal=PASS");

            string managedLibraryPath = Path.Combine(temporaryRoot, "managed-library");
            Assert(TerrainMapLibrary.TryOpen(managedLibraryPath, out TerrainMapLibrary? mapLibrary,
                out string libraryReason), libraryReason);
            TerrainMapLibrary activeLibrary = mapLibrary!;
            string cancelledImportDirectory = Path.Combine(temporaryRoot, "cancelled-import-library");
            Assert(TerrainMapLibrary.TryOpen(cancelledImportDirectory,
                out TerrainMapLibrary? cancelledImportLibrary, out string cancelledImportOpenReason),
                cancelledImportOpenReason);
            TerrainMapLibrary cancellationLibrary = cancelledImportLibrary!;
            IReadOnlyList<TerrainMapLibraryEntry> entriesBeforeCancelledImport = cancellationLibrary.Entries;
            string cancelledImportDestination = Path.Combine(cancelledImportDirectory,
                document.Id + TerrainMapPackageStore.PackageExtension);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long cancelledImportHeapBefore = GC.GetTotalMemory(forceFullCollection: true);
            long cancelledImportPeakHeap = cancelledImportHeapBefore;
            long cancelledImportHeapAtReturn;
            var cancelledImportTimer = Stopwatch.StartNew();
            bool cancelledImportAccepted;
            TerrainMapLibraryEntry? cancelledImportEntry;
            string cancelledImportReason;
            using (var cancellation = new CancellationTokenSource())
            {
                var cancellationProgress = new RecordingProgress(item =>
                {
                    cancelledImportPeakHeap = Math.Max(cancelledImportPeakHeap, GC.GetTotalMemory(false));
                    if (item.Stage == TerrainMapPackageSaveStage.CopyingPackage && item.CompletedBytes > 0)
                        cancellation.Cancel();
                });
                cancelledImportAccepted = cancellationLibrary.TryImport(packagePath, cancellationProgress,
                    cancellation.Token, out cancelledImportEntry, out cancelledImportReason);
                cancelledImportTimer.Stop();
                cancelledImportHeapAtReturn = GC.GetTotalMemory(false);
                Assert(!cancelledImportAccepted && cancellation.IsCancellationRequested && cancelledImportEntry is null
                    && cancelledImportReason.Contains("取消", StringComparison.Ordinal)
                    && ReferenceEquals(cancellationLibrary.Entries, entriesBeforeCancelledImport)
                    && !File.Exists(cancelledImportDestination)
                    && !Directory.EnumerateFiles(cancelledImportDirectory, ".*.tmp.sasmap", SearchOption.TopDirectoryOnly).Any()
                    && File.ReadAllBytes(packagePath).SequenceEqual(savedPackageBytes),
                    "Cancelling a real library import during byte-preserving package installation must preserve the source, publish no catalog entry or destination package, and remove its staging file.");
                Assert(cancellationProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.ReadingManifest
                        && item.TotalBytes > 0)
                    && cancellationProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.ReadingElevations
                        && item.TotalBytes > 0)
                    && cancellationProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.DecodingElevations
                        && item.CompletedBytes == item.TotalBytes)
                    && cancellationProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.CopyingPackage
                        && item.CompletedBytes > 0),
                    "Import progress must report actual source-read, decode and package-copy work before cancellation.");
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long retryHeapBefore = GC.GetTotalMemory(forceFullCollection: true);
            long retryPeakHeap = retryHeapBefore;
            var retryTimer = Stopwatch.StartNew();
            var retryProgress = new RecordingProgress(_ =>
                retryPeakHeap = Math.Max(retryPeakHeap, GC.GetTotalMemory(false)));
            bool retryAccepted = cancellationLibrary.TryImport(packagePath, retryProgress,
                    CancellationToken.None, out TerrainMapLibraryEntry? retriedImport,
                    out string retriedImportReason);
            retryTimer.Stop();
            long retryHeapAfter = GC.GetTotalMemory(false);
            Assert(retryAccepted
                && retriedImport?.Package.Identity == savedIdentity
                && cancellationLibrary.Entries.Count == 1
                && File.ReadAllBytes(cancelledImportDestination).SequenceEqual(savedPackageBytes),
                $"The same library must accept a retry after a cancelled import: {retriedImportReason}");
            Console.WriteLine($"MAP-IMPORT-CANCEL-PROGRESS: source-read/decode/package-copy-progress=true; staged-file-cleanup=true; library-unchanged-on-cancel=true; retry=PASS; exact-package-bytes-preserved=true; grid={document.GridWidth}x{document.GridHeight}; cancelElapsedMs={cancelledImportTimer.ElapsedMilliseconds}; cancelSampledManagedHeapMaxDeltaBytes={Math.Max(0, cancelledImportPeakHeap - cancelledImportHeapBefore)}; cancelManagedHeapDeltaAtReturnBytes={cancelledImportHeapAtReturn - cancelledImportHeapBefore}; retryElapsedMs={retryTimer.ElapsedMilliseconds}; retrySampledManagedHeapMaxDeltaBytes={Math.Max(0, retryPeakHeap - retryHeapBefore)}; retryManagedHeapDeltaAtReturnBytes={retryHeapAfter - retryHeapBefore}; progressCallbackSampling=true; heapDeltasMayIncludeUncollectedGarbage=true; workers=1");

            Assert(activeLibrary.TryImport(packagePath, out TerrainMapLibraryEntry? importedEntry,
                out string managedImportReason), managedImportReason);
            Assert(importedEntry is not null && importedEntry.Package.Identity == savedIdentity
                && importedEntry.TerrainProfile.Id == document.Id
                && importedEntry.BattlefieldPreset.Id == document.Id
                && File.ReadAllBytes(Path.Combine(managedLibraryPath,
                    document.Id + TerrainMapPackageStore.PackageExtension)).SequenceEqual(savedPackageBytes),
                "The active library must register the canonical package identity and shared simulation views only after import.");
            Assert(!activeLibrary.TryImport(packagePath, out TerrainMapLibraryEntry? duplicateLibraryEntry, out _)
                && duplicateLibraryEntry is null && activeLibrary.Entries.Count == 1,
                "A duplicate stable ID must not create a second active map entry.");
            Assert(activeLibrary.TryResolve(savedIdentity!, out TerrainMapLibraryEntry? resolvedEntry)
                && ReferenceEquals(resolvedEntry, importedEntry),
                "Save resolution must bind the exact installed map content identity.");

            var nonCanonicalDocument = new TerrainMapDocument("map.test.rawmanifest", "1.0.0",
                "Raw manifest identity test", "A valid package with non-canonical JSON whitespace.",
                "Automated self-test", 200.0, 140.0, 2, 2, new short[] { 0, 25, 50, 75 });
            string canonicalPackagePath = Path.Combine(temporaryRoot, "raw-manifest-canonical.sasmap");
            Assert(TerrainMapPackageStore.TrySaveNew(canonicalPackagePath, nonCanonicalDocument,
                out TerrainMapPackageIdentity? canonicalIdentity, out string canonicalSaveReason), canonicalSaveReason);
            string nonCanonicalPackagePath = Path.Combine(temporaryRoot, "raw-manifest-noncanonical.sasmap");
            CreateNonCanonicalManifestPackage(canonicalPackagePath, nonCanonicalPackagePath);
            Assert(TerrainMapPackageStore.TryLoad(nonCanonicalPackagePath,
                out TerrainMapPackage? nonCanonicalPackage, out string nonCanonicalLoadReason), nonCanonicalLoadReason);
            TerrainMapPackage rawManifestPackage = nonCanonicalPackage!;
            TerrainMapPackageIdentity canonicalManifestIdentity = canonicalIdentity!;
            Assert(TerrainMapPackageStore.TryCreateIdentity(rawManifestPackage.Document,
                    out TerrainMapPackageIdentity? reserializedIdentity, out string reserializedReason), reserializedReason);
            Assert(canonicalManifestIdentity != rawManifestPackage.Identity
                && reserializedIdentity == canonicalManifestIdentity
                && reserializedIdentity != rawManifestPackage.Identity,
                "The non-canonical package fixture must remain valid while its byte identity differs from a reserialized document identity.");
            string nonCanonicalLibraryPath = Path.Combine(temporaryRoot, "noncanonical-library");
            Assert(TerrainMapLibrary.TryOpen(nonCanonicalLibraryPath, out TerrainMapLibrary? nonCanonicalLibrary,
                out string nonCanonicalLibraryReason), nonCanonicalLibraryReason);
            TerrainMapLibrary rawIdentityLibrary = nonCanonicalLibrary!;
            Assert(rawIdentityLibrary.TryImport(nonCanonicalPackagePath,
                out TerrainMapLibraryEntry? rawIdentityEntry, out string rawIdentityImportReason), rawIdentityImportReason);
            var rawIdentitySourceWorld = new SimulationWorld(7941, SimulationContentCatalog.BuiltIn)
            {
                Mode = GameMode.Sandbox
            };
            rawIdentitySourceWorld.SetBattlefieldSize(200.0, 140.0);
            Assert(rawIdentitySourceWorld.TryCreateBattlefieldMapSwitchCandidate(
                    rawIdentityEntry!.BattlefieldPreset, rawIdentityEntry, rawIdentityLibrary,
                    out SimulationWorld? rawIdentityCandidate, out string rawIdentitySwitchReason), rawIdentitySwitchReason);
            Assert(rawIdentityCandidate?.ActiveTerrainMapIdentity == rawManifestPackage.Identity
                && rawIdentitySourceWorld.ActiveTerrainMapIdentity is null,
                "Map switching must preserve the imported byte-exact identity instead of requiring a reserialized manifest hash.");
            Console.WriteLine("MAP-PACKAGE-RAW-IDENTITY-SWITCH=PASS; noncanonicalManifestAccepted=true; installedBytesPreserved=true; exactIdentityRetained=true; workers=1");

            var switchWorld = new SimulationWorld(7919, SimulationContentCatalog.BuiltIn)
            {
                Mode = GameMode.Sandbox
            };
            switchWorld.SetBattlefieldSize(1000.0, 700.0);
            var switchElapsedMilliseconds = new long[3];
            var switchHeapDeltaAtReturnBytes = new long[3];
            SimulationWorld? switchedWorld = null;
            for (int switchSample = 0; switchSample < switchElapsedMilliseconds.Length; switchSample++)
            {
                switchedWorld = null;
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                long switchHeapBefore = GC.GetTotalMemory(forceFullCollection: true);
                var switchTimer = Stopwatch.StartNew();
                bool switchAccepted = switchWorld.TryCreateBattlefieldMapSwitchCandidate(importedEntry!.BattlefieldPreset,
                    importedEntry, activeLibrary, out switchedWorld, out string switchReason);
                switchTimer.Stop();
                switchElapsedMilliseconds[switchSample] = switchTimer.ElapsedMilliseconds;
                switchHeapDeltaAtReturnBytes[switchSample] = GC.GetTotalMemory(false) - switchHeapBefore;
                Assert(switchAccepted, switchReason);
                Assert(switchedWorld is not null && switchedWorld.ActiveTerrainMapIdentity == savedIdentity
                    && switchedWorld.ActiveTerrainProfile?.Id == document.Id
                    && switchWorld.ActiveTerrainMapIdentity is null && switchWorld.ActiveTerrainProfile is null,
                    "Map switching must validate a candidate world and leave the current world untouched until commit.");
            }
            Console.WriteLine($"MAP-08-SWITCH-MEASURE: grid={document.GridWidth}x{document.GridHeight}; samples={string.Join(",", switchElapsedMilliseconds)}ms; managedHeapDeltaAtReturnBytes={string.Join(",", switchHeapDeltaAtReturnBytes)}; allocationsAreNotPeak=true; processPeakRecordedByHeadlessRunner=true; workers=1");

            var populatedSwitchWorld = new SimulationWorld(7931, SimulationContentCatalog.BuiltIn)
            {
                Mode = GameMode.Sandbox,
                IsPaused = false
            };
            populatedSwitchWorld.SetBattlefieldSize(document.MapWidthKm, document.MapHeightKm);
            AirDefenseBatteryTemplate nasamsTemplate = DataCatalog.AirDefenseBatteryTemplates
                .Single(candidate => string.Equals(candidate.Id, "nasams_component_fire_unit", StringComparison.Ordinal));
            IReadOnlyList<Unit> nasamsBattery = populatedSwitchWorld.DeployAirDefenseBattery(nasamsTemplate,
                Faction.Defender, 100.0, 350.0, out string populatedBatteryReason);
            Assert(nasamsBattery.Count > 0, populatedBatteryReason);
            Unit populatedLauncher = nasamsBattery.First(unit => string.Equals(unit.Definition.Id,
                "nasams_mml", StringComparison.Ordinal));
            Unit? deployedPopulatedTarget = populatedSwitchWorld.Deploy(DataCatalog.GetUnit("f16c"),
                Faction.Attacker, 135.0, 350.0, out string populatedTargetReason);
            if (deployedPopulatedTarget is null)
                throw new InvalidOperationException(populatedTargetReason);
            Unit populatedTarget = deployedPopulatedTarget;
            Unit populatedRadar = nasamsBattery.Single(unit => string.Equals(unit.Definition.Id,
                "nasams_mpq64f1", StringComparison.Ordinal));
            populatedSwitchWorld.RefreshSensorTracksNow();
            Assert(populatedSwitchWorld.GetRadarContacts(populatedRadar)
                    .Any(contact => contact.UnitId == populatedTarget.Id),
                "The populated map-switch fixture must acquire its target through the deployed NASAMS radar.");
            Assert(populatedSwitchWorld.SetManualTarget(populatedLauncher, populatedTarget,
                out string populatedSelectionReason), populatedSelectionReason);
            Assert(populatedSwitchWorld.TryAcquireRadarLock(populatedLauncher, populatedTarget,
                out string populatedLockReason), populatedLockReason);
            populatedSwitchWorld.Update(3.0);
            Assert(populatedSwitchWorld.CommandFire(populatedLauncher, populatedTarget,
                out string populatedFireReason), populatedFireReason);
            populatedSwitchWorld.Update(0.25);
            Assert(populatedSwitchWorld.Projectiles.Count > 0
                && populatedSwitchWorld.Projectiles.Any(projectile => projectile.IsAlive
                    && projectile.AgeSeconds > 0.0
                    && projectile.TargetUnitId == populatedTarget.Id),
                "The map-switch workload must contain a real, aging in-flight missile created by the production fire command.");

            string[] representativeUnitIds = { "f16c", "ah64d", "fps132", "nasams_mml" };
            for (int unitIndex = 0; unitIndex < 24; unitIndex++)
            {
                string unitId = representativeUnitIds[unitIndex % representativeUnitIds.Length];
                double unitX = 520.0 + (unitIndex % 8) * 18.0;
                double unitY = 720.0 + (unitIndex / 8) * 18.0;
                Assert(populatedSwitchWorld.Deploy(DataCatalog.GetUnit(unitId),
                        unitIndex % 2 == 0 ? Faction.Defender : Faction.Attacker,
                        unitX, unitY, out string workloadDeployReason) is not null,
                    workloadDeployReason);
            }

            using Process switchProcess = Process.GetCurrentProcess();
            const int populatedSwitchSamples = 3;
            var populatedSwitchElapsedMilliseconds = new long[populatedSwitchSamples];
            var populatedSwitchAllocatedBytes = new long[populatedSwitchSamples];
            var populatedSwitchManagedHeapDeltaAtReturnBytes = new long[populatedSwitchSamples];
            var populatedSwitchWorkingSetDeltaAtReturnBytes = new long[populatedSwitchSamples];
            var populatedSwitchPrivateBytesDeltaAtReturnBytes = new long[populatedSwitchSamples];
            for (int sample = 0; sample < populatedSwitchSamples; sample++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                long managedHeapBefore = GC.GetTotalMemory(forceFullCollection: true);
                long totalAllocatedBefore = GetTotalAllocatedBytesForSelfTest();
                switchProcess.Refresh();
                long workingSetBefore = switchProcess.WorkingSet64;
                long privateBytesBefore = switchProcess.PrivateMemorySize64;
                var populatedSwitchTimer = Stopwatch.StartNew();
                bool populatedSwitchAccepted = populatedSwitchWorld.TryCreateBattlefieldMapSwitchCandidate(
                    importedEntry!.BattlefieldPreset, importedEntry, activeLibrary,
                    out SimulationWorld? populatedCandidate, out string populatedSwitchReason);
                populatedSwitchTimer.Stop();
                switchProcess.Refresh();
                populatedSwitchElapsedMilliseconds[sample] = populatedSwitchTimer.ElapsedMilliseconds;
                populatedSwitchAllocatedBytes[sample] = GetTotalAllocatedBytesForSelfTest() - totalAllocatedBefore;
                populatedSwitchManagedHeapDeltaAtReturnBytes[sample] =
                    GC.GetTotalMemory(forceFullCollection: false) - managedHeapBefore;
                populatedSwitchWorkingSetDeltaAtReturnBytes[sample] =
                    switchProcess.WorkingSet64 - workingSetBefore;
                populatedSwitchPrivateBytesDeltaAtReturnBytes[sample] =
                    switchProcess.PrivateMemorySize64 - privateBytesBefore;
                if (!populatedSwitchAccepted || populatedCandidate is null)
                    throw new InvalidOperationException(populatedSwitchReason);
                SimulationWorld measuredCandidate = populatedCandidate;
                Assert(measuredCandidate.Units.Count == populatedSwitchWorld.Units.Count
                    && measuredCandidate.Projectiles.Count == populatedSwitchWorld.Projectiles.Count
                    && measuredCandidate.Projectiles.Any(projectile => projectile.IsAlive
                        && projectile.AgeSeconds > 0.0
                        && projectile.TargetUnitId == populatedTarget.Id)
                    && !measuredCandidate.Units.Any(unit => populatedSwitchWorld.Units.Contains(unit))
                    && !measuredCandidate.Projectiles.Any(projectile => populatedSwitchWorld.Projectiles.Contains(projectile)),
                    "A populated map candidate must preserve active entity counts/state while rebuilding independent unit/projectile instances.");
                foreach (Projectile originalProjectile in populatedSwitchWorld.Projectiles)
                {
                    Projectile? candidateProjectile = measuredCandidate.Projectiles
                        .SingleOrDefault(projectile => projectile.Id == originalProjectile.Id);
                    if (candidateProjectile is null)
                        throw new InvalidOperationException("A populated map candidate must retain every projectile identity.");
                    Assert(candidateProjectile.Weapon.Id == originalProjectile.Weapon.Id
                        && candidateProjectile.SourceUnitId == originalProjectile.SourceUnitId
                        && candidateProjectile.TargetUnitId == originalProjectile.TargetUnitId
                        && candidateProjectile.X == originalProjectile.X
                        && candidateProjectile.Y == originalProjectile.Y
                        && candidateProjectile.AltitudeKm == originalProjectile.AltitudeKm
                        && candidateProjectile.AgeSeconds == originalProjectile.AgeSeconds
                        && candidateProjectile.Progress == originalProjectile.Progress
                        && candidateProjectile.Trail.Select(point => (point.X, point.Y))
                            .SequenceEqual(originalProjectile.Trail.Select(point => (point.X, point.Y))),
                        "Candidate-world rebuilding must preserve active projectile kinematics, target identity and trail data exactly.");
                }
                populatedCandidate = null;
            }
            Console.WriteLine($"MAP-08-POPULATED-SWITCH-MEASURE: map={document.MapWidthKm:0.#}x{document.MapHeightKm:0.#}km; grid={document.GridWidth}x{document.GridHeight}; units={populatedSwitchWorld.Units.Count}; liveProjectiles={populatedSwitchWorld.Projectiles.Count(projectile => projectile.IsAlive)}; samplesMs={string.Join(",", populatedSwitchElapsedMilliseconds)}; allocatedBytes={string.Join(",", populatedSwitchAllocatedBytes)}; managedHeapDeltaAtReturnBytes={string.Join(",", populatedSwitchManagedHeapDeltaAtReturnBytes)}; workingSetDeltaAtReturnBytes={string.Join(",", populatedSwitchWorkingSetDeltaAtReturnBytes)}; privateBytesDeltaAtReturnBytes={string.Join(",", populatedSwitchPrivateBytesDeltaAtReturnBytes)}; endpointMemoryNotPeak=true; processPeakRecordedByHeadlessRunner=true; workers=1");

            SavedGameState switchedState = switchedWorld!.ExportState();
            Assert(switchedState.TerrainMapId == savedIdentity!.Id
                && switchedState.TerrainMapVersion == savedIdentity.Version
                && switchedState.TerrainMapContentSha256 == savedIdentity.ContentSha256,
                "Current saves must persist the selected map ID, version and full content identity.");
            var restoredWorld = new SimulationWorld(7919, SimulationContentCatalog.BuiltIn);
            Assert(restoredWorld.ImportState(switchedState, out string restoreReason, activeLibrary), restoreReason);
            Assert(restoredWorld.ActiveTerrainMapIdentity == savedIdentity
                && restoredWorld.ActiveTerrainProfile?.Id == document.Id,
                "Loading a user map save must resolve the exact installed map package.");

            SavedGameState wrongIdentityState = switchedState;
            wrongIdentityState.TerrainMapContentSha256 = new string('0', 64);
            var unchangedWorld = new SimulationWorld(7919, SimulationContentCatalog.BuiltIn)
            {
                Mode = GameMode.Sandbox
            };
            unchangedWorld.SetBattlefieldSize(500.0, 300.0);
            double previousWidth = unchangedWorld.MapWidthKm;
            Assert(!unchangedWorld.ImportState(wrongIdentityState, out _, activeLibrary)
                && unchangedWorld.MapWidthKm == previousWidth && unchangedWorld.Units.Count == 0,
                "A save referring to changed map bytes must be rejected before changing the destination world.");

            BattlefieldPreset smallPreset = SimulationContentCatalog.BuiltIn.BattlefieldPresets
                .Single(candidate => candidate.Id == "small_coast");
            Assert(TerrainProfiles.TryGet(smallPreset.TerrainProfileId, out TerrainProfile? smallProfile)
                && smallProfile is not null, "The small built-in map must be available for boundary rejection tests.");
            var populatedWorld = new SimulationWorld(7920, SimulationContentCatalog.BuiltIn)
            {
                Mode = GameMode.Sandbox
            };
            populatedWorld.SetBattlefieldSize(1000.0, 700.0);
            Assert(populatedWorld.Deploy(DataCatalog.GetUnit("hq"), Faction.Defender, 250.0, 150.0,
                out string deployReason) is not null, deployReason);
            Assert(!populatedWorld.TryCreateBattlefieldMapSwitchCandidate(smallPreset, null, null,
                out SimulationWorld? outOfBoundsCandidate, out string boundaryReason)
                && outOfBoundsCandidate is null && populatedWorld.Units[0].X == 250.0
                && populatedWorld.Units[0].Y == 150.0 && boundaryReason.Contains("边界", StringComparison.Ordinal),
                "A smaller map that would clamp deployed units must be rejected without moving them.");

            var flatPreset = new BattlefieldPreset("flat_identity_test", "Flat identity test", 200, 140,
                "Built-in flat identity test.", Array.Empty<TerrainTemplate>(), Array.Empty<WeatherTemplate>());
            Assert(TerrainMapDocumentFactory.TryCreateFromBuiltIn(flatPreset, null,
                out TerrainMapDocument? flatDocument, out string flatReason), flatReason);
            Assert(flatDocument is not null && flatDocument.GetElevationMeters(0, 0) == 0
                && flatDocument.GetElevationMeters(1, 1) == 0,
                "A flat built-in map must still receive a stable, saveable package representation.");

            VerifyMap02AuthoredElevationImportSwitchLosAgl(temporaryRoot, activeLibrary);
            VerifyMap03ImportFaultToleranceAndIntegrity(temporaryRoot, activeLibrary);
            VerifyMap04ImportNoDisruptionAndSwitchIsolation(temporaryRoot, activeLibrary);
            VerifyMap05BudgetScenarioMapSwitchRestartIsolation(activeLibrary);
            VerifyMap06LegacyTerrainZonesPreservedAndActive(activeLibrary);

            string hostilePath = Path.Combine(temporaryRoot, "hostile.sasmap");
            CreateHostileArchive(hostilePath);
            Assert(!TerrainMapPackageStore.TryLoad(hostilePath, out TerrainMapPackage? hostilePackage, out _)
                && hostilePackage is null,
                "Archives with path-like/unrecognized entries must be rejected before import.");

            Assert(!TerrainMapDocumentRules.IsValidStableId("map..outside")
                && !TerrainMapDocumentRules.IsValidStableId("map.CaseSensitive")
                && !TerrainMapDocumentRules.IsValidStableId("map.foo\\..\\outside"),
                "Stable map IDs must reject traversal and non-canonical forms.");
            Assert(TerrainMapDocumentRules.IsSemanticVersion("1.2.3-alpha.1+build.42")
                && !TerrainMapDocumentRules.IsSemanticVersion("01.2.3")
                && !TerrainMapDocumentRules.IsSemanticVersion("1.2.3-alpha..1"),
                "Map content versions must obey strict semantic-version identifiers.");
        }
        finally
        {
            if (createdTemporaryRoot && Directory.Exists(temporaryRoot)
                && (File.GetAttributes(temporaryRoot) & FileAttributes.ReparsePoint) == 0
                && Path.GetFileName(temporaryRoot).StartsWith("sas-map-document-self-test-", StringComparison.Ordinal))
                Directory.Delete(temporaryRoot, recursive: true);
        }
    }

    private static void VerifyMap02AuthoredElevationImportSwitchLosAgl(string root, TerrainMapLibrary library)
    {
        // 46D.5 MAP-02: 独立编辑器改起伏地形→导出→游戏导入/选择 | 游戏读取同一实际高度/区域数据，AGL/碰撞/遮挡可复现变化；无需在游戏内编辑一次才生效
        short[] flatGrid = new short[45];
        flatGrid[0] = TerrainElevationData.NoDataValueMeters;
        var flatDoc = new TerrainMapDocument("map.test.map02-flat", "1.0.0", "MAP-02 Flat Control",
            "Radar terrain LOS control", "Synthetic self-test fixture", 200.0, 140.0, 9, 5, flatGrid);
        string flatPackagePath = Path.Combine(root, flatDoc.Id + TerrainMapPackageStore.PackageExtension);
        Assert(TerrainMapPackageStore.TrySaveNew(flatPackagePath, flatDoc, out _, out string flatSaveReason), flatSaveReason);
        Assert(library.TryImport(flatPackagePath, out TerrainMapLibraryEntry? flatEntry, out string flatImportReason)
            && flatEntry is not null, flatImportReason);

        short[] ridgeGrid = new short[45];
        ridgeGrid[0] = TerrainElevationData.NoDataValueMeters;
        ridgeGrid[2 * 9 + 2] = 3500; // x=2, y=2 -> (50.0km, 70.0km) 中心山脊
        var lake = new TerrainTemplate("MAP-02 Authored Lake", TerrainSurface.Water, 0.75, 0.5, 0.03, 0.0, 0.0);
        var rain = new WeatherTemplate("MAP-02 Authored Rain", WeatherType.HeavyRain, 0.75, 0.5, 0.04, 0.8);
        var ridgeDoc = new TerrainMapDocument("map.test.map02-ridge", "1.0.0", "MAP-02 Authored Ridge",
            "Authored ridge and environment features exported from editor", "Synthetic self-test fixture",
            200.0, 140.0, 9, 5, ridgeGrid, null, TerrainSourceProjection.Unknown, null, new[] { lake }, new[] { rain });
        string ridgePackagePath = Path.Combine(root, ridgeDoc.Id + TerrainMapPackageStore.PackageExtension);
        Assert(TerrainMapPackageStore.TrySaveNew(ridgePackagePath, ridgeDoc, out _, out string ridgeSaveReason), ridgeSaveReason);
        Assert(library.TryImport(ridgePackagePath, out TerrainMapLibraryEntry? ridgeEntry, out string ridgeImportReason)
            && ridgeEntry is not null, ridgeImportReason);

        var baseWorld = new SimulationWorld(90021, SimulationContentCatalog.BuiltIn) { Mode = GameMode.Sandbox };
        baseWorld.SetBattlefieldSize(200.0, 140.0);

        Assert(baseWorld.TryCreateBattlefieldMapSwitchCandidate(flatEntry!.BattlefieldPreset, flatEntry, library,
            out SimulationWorld? flatWorld, out string flatSwitchReason) && flatWorld is not null, flatSwitchReason);
        Assert(baseWorld.TryCreateBattlefieldMapSwitchCandidate(ridgeEntry!.BattlefieldPreset, ridgeEntry, library,
            out SimulationWorld? ridgeWorld, out string ridgeSwitchReason) && ridgeWorld is not null, ridgeSwitchReason);

        // 验证读取同一实际高度与区域数据（无需游戏内二次编辑）
        TerrainSample flatTerrainSample = flatWorld.GetTerrainAt(50.0, 70.0);
        TerrainSample ridgeTerrainSample = ridgeWorld.GetTerrainAt(50.0, 70.0);
        Assert(flatTerrainSample.IsKnown && Math.Abs(flatTerrainSample.ElevationKm) < 1e-6,
            "平坦对照地图在 (50, 70) 处海拔必须为 0m。");
        Assert(ridgeTerrainSample.IsKnown && Math.Abs(ridgeTerrainSample.ElevationKm - 3.5) < 1e-6,
            "导入的起伏地图在 (50, 70) 处必须精确读取编辑器导出的 3500m 海拔，无需在游戏内二次编辑。");

        // 验证雷达视线（Radar LOS）遮挡可复现变化
        var flatUnits = DeployMap02RadarUnits(flatWorld);
        flatWorld.RefreshSensorTracksNow();
        Assert(flatWorld.GetRadarContacts(flatUnits.Radar).Any(c => c.UnitId == flatUnits.Target.Id),
            "平坦地形下，FPS-117 雷达必须通视并跟踪低空目标。");

        var ridgeUnits = DeployMap02RadarUnits(ridgeWorld);
        ridgeWorld.RefreshSensorTracksNow();
        Assert(!ridgeWorld.GetRadarContacts(ridgeUnits.Radar).Any(c => c.UnitId == ridgeUnits.Target.Id),
            "起伏地图下，3500m 山脊必须切断雷达射线并导致无法发现目标（LOS 遮挡可复现生效）。");

        // 验证飞机 AGL（离地高度）可复现变化
        UnitDefinition aglAircraftDef = DataCatalog.GetUnit("f16c") with { DefaultAltitudeKm = 12.0 };
        Unit flatAircraft = flatWorld.Deploy(aglAircraftDef, Faction.Defender, 50.0, 70.0, out string deployAgl1)
            ?? throw new InvalidOperationException("平坦地图 AGL 飞机部署失败: " + deployAgl1);
        Unit ridgeAircraft = ridgeWorld.Deploy(aglAircraftDef, Faction.Defender, 50.0, 70.0, out string deployAgl2)
            ?? throw new InvalidOperationException("起伏地图 AGL 飞机部署失败: " + deployAgl2);
        TerrainSample flatAglTerrain = flatWorld.GetTerrainAt(50.0, 70.0);
        TerrainSample ridgeAglTerrain = ridgeWorld.GetTerrainAt(50.0, 70.0);
        double flatAglMeters = flatAircraft.AircraftPhysics.HeightAboveGroundMeters;
        double ridgeAglMeters = ridgeAircraft.AircraftPhysics.HeightAboveGroundMeters;
        Assert(flatAglTerrain.IsKnown && ridgeAglTerrain.IsKnown && ridgeAglTerrain.ElevationKm >= 3.5
            && flatAircraft.AircraftPhysics.HasTerrainReference && ridgeAircraft.AircraftPhysics.HasTerrainReference
            && Math.Abs((flatAglMeters - ridgeAglMeters)
                - (ridgeAglTerrain.ElevationKm - flatAglTerrain.ElevationKm) * 1000.0) < 1e-6,
            "飞机 AGL 必须精确反映起伏地图带来的地形高度变化。");

        // 验证地面移动与水体阻挡（碰撞/可通过性可复现变化）
        Unit mobileSam = ridgeWorld.Deploy(DataCatalog.GetUnit("buk_m1"), Faction.Defender, 30.0, 30.0, out string deploySam)
            ?? throw new InvalidOperationException("地面机动防空部署失败: " + deploySam);
        double waterX = 0.75 * ridgeWorld.MapWidthKm;
        double waterY = 0.5 * ridgeWorld.MapHeightKm;
        Assert(!ridgeWorld.SetManualMoveDestination(mobileSam, waterX, waterY, out string waterReason)
            && waterReason.Contains("陆地区域", StringComparison.Ordinal),
            "地面单位移动到导入地图的水体区域必须被拒绝。");

        // 验证天气区域读取
        WeatherCondition weatherAtFeature = ridgeWorld.GetWeatherAt(waterX, waterY);
        Assert(weatherAtFeature.Type == WeatherType.HeavyRain && Math.Abs(weatherAtFeature.Intensity - 0.8) < 1e-9,
            "导入地图的天气区域必须精确复现导出的暴雨类型与强度。");

        Console.WriteLine("MAP-02-AUTHORED-ELEVATION-LOS-AGL-RUNTIME: pass=true; ridgeHeightMeters=3500; flatLosClear=true; ridgeLosBlocked=true; aglDifferenceMatchesDem=true; waterBlocked=true; weatherPreserved=true; inGameEditingRequired=false; workers=1");
    }

    private static void VerifyMap03ImportFaultToleranceAndIntegrity(string root, TerrainMapLibrary library)
    {
        // 46D.5 MAP-03: 导入坏包/缺依赖/不支持版本/重复ID，或模拟写入中断/空间不足 | 明确错误/版本选择，原地图库/当前战局不被部分清空，不覆盖内置或用户原稿
        int initialLibraryCount = library.Entries.Count;

        // 建立一个运行中的基线对局世界，用于验证坏包导入失败期间战局不受任何干扰
        var activeWorld = new SimulationWorld(90031, SimulationContentCatalog.BuiltIn) { Mode = GameMode.Sandbox };
        activeWorld.SetBattlefieldSize(200.0, 140.0);
        var battleUnits = DeployMap02RadarUnits(activeWorld);
        activeWorld.RefreshSensorTracksNow();
        int activeUnitCountBefore = activeWorld.Units.Count;
        Assert(activeUnitCountBefore >= 2, "战局世界必须包含至少2个已部署单位。");
        Assert(activeWorld.GetRadarContacts(battleUnits.Radar).Any(c => c.UnitId == battleUnits.Target.Id),
            "战局世界中雷达必须处于有效追踪状态。");

        // 1. 坏包A：非 zip 归档格式（纯垃圾文本文件）
        string corruptNonZipPath = Path.Combine(root, "map.test.corrupt-nonzip.sasmap");
        File.WriteAllText(corruptNonZipPath, "THIS_IS_NOT_A_VALID_ZIP_ARCHIVE_DATA");
        bool corruptNonZipResult = library.TryImport(corruptNonZipPath, out TerrainMapLibraryEntry? corruptEntry1, out string corruptReason1);
        Assert(!corruptNonZipResult && corruptEntry1 is null && !string.IsNullOrWhiteSpace(corruptReason1),
            "非 zip 归档必须被拒绝导入并给出明确原因: " + corruptReason1);

        // 2. 坏包B：缺少 manifest.json 的 zip 包
        string missingManifestPath = Path.Combine(root, "map.test.missing-manifest.sasmap");
        using (var stream = new FileStream(missingManifestPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: false))
        {
            WriteEntry(archive, "elevation.i16le", new byte[100]);
        }
        bool missingManifestResult = library.TryImport(missingManifestPath, out TerrainMapLibraryEntry? corruptEntry2, out string corruptReason2);
        Assert(!missingManifestResult && corruptEntry2 is null && (corruptReason2.Contains("manifest", StringComparison.OrdinalIgnoreCase) || corruptReason2.Contains("清单", StringComparison.Ordinal)),
            "缺少 manifest.json 的包必须被拒绝导入: " + corruptReason2);

        // 3. 坏包C：缺少 elevation.i16le 的 zip 包
        string missingElevationPath = Path.Combine(root, "map.test.missing-elevation.sasmap");
        using (var stream = new FileStream(missingElevationPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: false))
        {
            byte[] manifestJsonBytes = Encoding.UTF8.GetBytes("{\"id\":\"map.test.missing-elevation\",\"version\":\"1.0.0\",\"name\":\"Missing Elevation\",\"widthKm\":100,\"heightKm\":100,\"gridWidth\":10,\"gridHeight\":10}");
            WriteEntry(archive, "manifest.json", manifestJsonBytes);
        }
        bool missingElevationResult = library.TryImport(missingElevationPath, out TerrainMapLibraryEntry? corruptEntry3, out string corruptReason3);
        Assert(!missingElevationResult && corruptEntry3 is null && (corruptReason3.Contains("elevation", StringComparison.OrdinalIgnoreCase) || corruptReason3.Contains("高程", StringComparison.Ordinal) || corruptReason3.Contains("i16le", StringComparison.OrdinalIgnoreCase)),
            "缺少高程数据的包必须被拒绝导入: " + corruptReason3);

        // 4. 不支持版本 / 非法语义版本
        string invalidVersionPath = Path.Combine(root, "map.test.invalid-version.sasmap");
        using (var stream = new FileStream(invalidVersionPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: false))
        {
            byte[] manifestJsonBytes = Encoding.UTF8.GetBytes("{\"id\":\"map.test.invalid-version\",\"version\":\"01.0.0.notsemver\",\"name\":\"Bad Version\",\"widthKm\":100,\"heightKm\":100,\"gridWidth\":10,\"gridHeight\":10}");
            WriteEntry(archive, "manifest.json", manifestJsonBytes);
            WriteEntry(archive, "elevation.i16le", new byte[200]);
        }
        bool invalidVersionResult = library.TryImport(invalidVersionPath, out TerrainMapLibraryEntry? invalidVersionEntry, out string invalidVersionReason);
        Assert(!invalidVersionResult && invalidVersionEntry is null && !string.IsNullOrWhiteSpace(invalidVersionReason),
            "非法语义版本必须被拒绝导入: " + invalidVersionReason);

        // 5. 重复 ID 测试：库中已有 map.test.map02-flat，再次导入同 ID 的修改包必须被拒绝，原磁盘文件与原库条目绝不被覆盖
        string existingMapId = "map.test.map02-flat";
        string existingPackagePath = Path.Combine(library.DirectoryPath, existingMapId + TerrainMapPackageStore.PackageExtension);
        Assert(File.Exists(existingPackagePath), "已安装的平坦地图包文件必须存在于地图库。");
        byte[] originalExistingBytes = File.ReadAllBytes(existingPackagePath);

        short[] duplicateGrid = new short[45];
        var duplicateDoc = new TerrainMapDocument(existingMapId, "1.0.1", "Modified Duplicate Attempt",
            "Tampered description", "Synthetic fixture", 200.0, 140.0, 9, 5, duplicateGrid);
        string duplicateSourcePath = Path.Combine(root, "duplicate-attempt.sasmap");
        Assert(TerrainMapPackageStore.TrySaveNew(duplicateSourcePath, duplicateDoc, out _, out string duplicateSaveReason), duplicateSaveReason);
        bool duplicateImportResult = library.TryImport(duplicateSourcePath, out TerrainMapLibraryEntry? duplicateImportEntry, out string duplicateImportReason);
        Assert(!duplicateImportResult && duplicateImportEntry is null && duplicateImportReason.Contains("稳定地图 ID 已存在", StringComparison.Ordinal),
            "重复地图 ID 必须被拒绝且提示现有地图未被覆盖: " + duplicateImportReason);
        Assert(File.ReadAllBytes(existingPackagePath).SequenceEqual(originalExistingBytes),
            "被拒绝的重复 ID 导入绝不能篡改或覆盖磁盘中原有的地图包。");

        // 6. 模拟写入中断 / 取消，验证临时暂存文件被清理、地图库未被污染
        using (var cancellationSource = new CancellationTokenSource())
        {
            short[] cancelGrid = new short[100];
            var cancelDoc = new TerrainMapDocument("map.test.cancel-import-fault", "1.0.0", "Cancel Fault Test",
                "Fault injection", "Synthetic", 100.0, 100.0, 10, 10, cancelGrid);
            string cancelSourcePath = Path.Combine(root, cancelDoc.Id + TerrainMapPackageStore.PackageExtension);
            Assert(TerrainMapPackageStore.TrySaveNew(cancelSourcePath, cancelDoc, out _, out string cancelSaveReason), cancelSaveReason);

            var cancelProgress = new RecordingProgress(item =>
            {
                if (item.Stage == TerrainMapPackageSaveStage.CopyingPackage)
                    cancellationSource.Cancel();
            });
            bool cancelResult = library.TryImport(cancelSourcePath, cancelProgress, cancellationSource.Token,
                out TerrainMapLibraryEntry? cancelEntry, out string cancelReason);
            Assert(!cancelResult && cancelEntry is null && cancelReason.Contains("取消", StringComparison.Ordinal),
                "写入中断/取消导入必须返回取消原因: " + cancelReason);
            Assert(!Directory.EnumerateFiles(library.DirectoryPath, ".*.tmp.sasmap", SearchOption.TopDirectoryOnly).Any(),
                "写入中断或取消导入后，地图库目录中不得残留任何暂存临时文件。");
        }

        // 7. 检验地图库条目完整性与当前战局不受任何干扰
        Assert(library.Entries.Count == initialLibraryCount,
            "所有坏包、不支持版本、重复ID和写入中断导入后，地图库的有效条目数量必须完全守恒。");
        Assert(activeWorld.Units.Count == activeUnitCountBefore,
            "坏包和失败导入尝试绝不能擅自修改或清空当前正在进行的战局单位。");
        Assert(activeWorld.GetRadarContacts(battleUnits.Radar).Any(c => c.UnitId == battleUnits.Target.Id),
            "坏包和失败导入尝试绝不能干扰战局运行态雷达跟踪。");

        Console.WriteLine("MAP-03-FAULT-TOLERANCE-IMPORT-INTEGRITY: pass=true; badArchiveRejected=true; invalidVersionRejected=true; duplicateIdPreserved=true; writeFaultCleaned=true; libraryIntegrityVerified=true; activeWorldUntouched=true; workers=1");
    }

    private static void VerifyMap04ImportNoDisruptionAndSwitchIsolation(string root, TerrainMapLibrary library)
    {
        // 46D.5 MAP-04: 导入有效地图但不切换，再选择切换；另测新图加载失败 | 导入不擅自打断战斗；成功切换产生干净有效世界，失败保留原局，地图边界/投影/缓存一致
        var battleWorld = new SimulationWorld(90041, SimulationContentCatalog.BuiltIn) { Mode = GameMode.Sandbox };
        battleWorld.SetBattlefieldSize(200.0, 140.0);
        var initialUnits = DeployMap02RadarUnits(battleWorld);
        battleWorld.RefreshSensorTracksNow();
        var initialContacts = battleWorld.GetRadarContacts(initialUnits.Radar).ToArray();
        Assert(initialContacts.Length > 0 && initialContacts[0].UnitId == initialUnits.Target.Id,
            "初始战斗世界中雷达必须成功捕获并跟踪目标。");
        TerrainMapPackageIdentity? originalMapIdentity = battleWorld.ActiveTerrainMapIdentity;
        double originalMapWidth = battleWorld.MapWidthKm;
        double originalMapHeight = battleWorld.MapHeightKm;
        double originalRadarX = initialUnits.Radar.X;
        double originalRadarY = initialUnits.Radar.Y;
        double originalTargetX = initialUnits.Target.X;
        double originalTargetY = initialUnits.Target.Y;

        // 1. 独立制作并导出一个新的有效起伏地图包（含 4200m 独立山峰）
        short[] highMountainGrid = new short[45];
        highMountainGrid[0] = TerrainElevationData.NoDataValueMeters;
        highMountainGrid[2 * 9 + 2] = 4200; // x=2, y=2 -> 4200m 极高峰
        var mountainDoc = new TerrainMapDocument("map.test.map04-isolated-mountain", "1.0.0", "MAP-04 High Mountain",
            "High mountain switch candidate", "Synthetic MAP-04 fixture", 200.0, 140.0, 9, 5, highMountainGrid);
        string mountainPackagePath = Path.Combine(root, mountainDoc.Id + TerrainMapPackageStore.PackageExtension);
        Assert(TerrainMapPackageStore.TrySaveNew(mountainPackagePath, mountainDoc, out _, out string mountainSaveReason), mountainSaveReason);

        // 2. 导入有效地图但不切换（“导入不擅自打断战斗”）
        Assert(library.TryImport(mountainPackagePath, out TerrainMapLibraryEntry? mountainEntry, out string mountainImportReason)
            && mountainEntry is not null, mountainImportReason);

        // 断言：导入新地图绝对不能擅自重置、替换或打断当前战局！
        Assert(battleWorld.ActiveTerrainMapIdentity == originalMapIdentity,
            "导入有效地图后，当前战局的活动地图身份必须保持不变，绝不擅自切换。");
        Assert(battleWorld.MapWidthKm == originalMapWidth && battleWorld.MapHeightKm == originalMapHeight,
            "导入有效地图后，当前战局的地图尺寸必须保持不变。");
        Assert(battleWorld.Units.Count == 2,
            "导入有效地图后，当前战局的战斗单位数量必须保持不变。");
        Assert(battleWorld.Units[0].X == originalRadarX && battleWorld.Units[0].Y == originalRadarY
            && battleWorld.Units[1].X == originalTargetX && battleWorld.Units[1].Y == originalTargetY,
            "导入有效地图后，当前战局的单位坐标分毫不差。");
        battleWorld.RefreshSensorTracksNow();
        Assert(battleWorld.GetRadarContacts(initialUnits.Radar).Any(c => c.UnitId == initialUnits.Target.Id),
            "导入有效地图后，当前战局的传感器与雷达跟踪链路无损继续工作。");

        // 3. 另测新图加载/验证失败时，保留原局（“另测新图加载失败 | 失败保留原局”）
        // 3.1 切换到未注册/未授权内置预设必须被安全拒绝
        var uncatalogedPreset = new BattlefieldPreset("preset.test.uncataloged", "Uncataloged", 200.0, 140.0,
            "Uncataloged test", Array.Empty<TerrainTemplate>(), Array.Empty<WeatherTemplate>());
        bool uncatalogedSwitchFailed = !battleWorld.TryCreateBattlefieldMapSwitchCandidate(uncatalogedPreset, null, null,
            out SimulationWorld? uncatalogedCandidate, out string uncatalogedReason);
        Assert(uncatalogedSwitchFailed && uncatalogedCandidate is null && uncatalogedReason.Contains("活动内容目录", StringComparison.Ordinal),
            "未登记的内置预设必须被拒绝: " + uncatalogedReason);

        // 3.2 构造一个在当前 library 中无法解析的假库/跨库条目，切换必须被安全拒绝
        string otherLibDir = Path.Combine(root, "other-empty-library");
        Directory.CreateDirectory(otherLibDir);
        Assert(TerrainMapLibrary.TryOpen(otherLibDir, out TerrainMapLibrary? otherLib, out _), "创建空地图库应成功。");
        bool unverifiedSwitchFailed = !battleWorld.TryCreateBattlefieldMapSwitchCandidate(mountainEntry.BattlefieldPreset, mountainEntry, otherLib,
            out SimulationWorld? unverifiedCandidate, out string unverifiedReason);
        Assert(unverifiedSwitchFailed && unverifiedCandidate is null && unverifiedReason.Contains("地图库", StringComparison.Ordinal),
            "不属于指定已校验地图库的地图切换必须被安全拒绝: " + unverifiedReason);

        // 再次断言失败后原局分毫无损
        Assert(battleWorld.Units.Count == 2
            && battleWorld.Units[0].X == originalRadarX && battleWorld.Units[0].Y == originalRadarY
            && battleWorld.Units[1].X == originalTargetX && battleWorld.Units[1].Y == originalTargetY,
            "切换失败后，原战局世界的所有单位坐标与状态必须完好保留。");
        battleWorld.RefreshSensorTracksNow();
        Assert(battleWorld.GetRadarContacts(initialUnits.Radar).Any(c => c.UnitId == initialUnits.Target.Id),
            "切换失败后，原战局世界的雷达跟踪状态无损保留。");

        // 4. 用户主动选择切换到新有效地图（“成功切换产生干净有效世界，地图边界/投影/缓存一致”）
        Assert(battleWorld.TryCreateBattlefieldMapSwitchCandidate(mountainEntry.BattlefieldPreset, mountainEntry, library,
            out SimulationWorld? switchedWorld, out string switchSuccessReason) && switchedWorld is not null, switchSuccessReason);

        // 验证新世界干净且一致
        Assert(switchedWorld.ActiveTerrainMapIdentity == mountainEntry.Package.Identity,
            "切换成功后，新世界的活动地图身份必须精确等于新地图包。");
        Assert(switchedWorld.MapWidthKm == 200.0 && switchedWorld.MapHeightKm == 140.0,
            "新世界的地图边界必须与新地图完全一致。");
        TerrainSample switchedSample = switchedWorld.GetTerrainAt(50.0, 70.0);
        Assert(switchedSample.IsKnown && Math.Abs(switchedSample.ElevationKm - 4.2) < 1e-6,
            "新世界必须精确读取 4200m 高峰高程。");

        // 验证新世界雷达视线遮挡生效（4200m 山峰遮挡）
        switchedWorld.RefreshSensorTracksNow();
        Unit switchedRadar = switchedWorld.Units.First(u => u.Id == initialUnits.Radar.Id);
        Assert(!switchedWorld.GetRadarContacts(switchedRadar).Any(c => c.UnitId == initialUnits.Target.Id),
            "在新世界中，4200m 山峰必须切断雷达射线，雷达 LOS 遮挡完全符合新地图高程。");

        // 验证原世界不受新世界影响（世界间相互隔离）
        Assert(battleWorld.ActiveTerrainMapIdentity == originalMapIdentity,
            "原战局世界地图身份不受新世界影响。");
        TerrainSample originalSample = battleWorld.GetTerrainAt(50.0, 70.0);
        Assert(originalSample.IsKnown && Math.Abs(originalSample.ElevationKm) < 1e-6,
            "原战局世界的地形依然保持平坦，未受新世界高程污染。");

        Console.WriteLine("MAP-04-IMPORT-NO-DISRUPTION-AND-SWITCH-ISOLATION: pass=true; importPreservesActiveBattle=true; failedSwitchPreservesWorld=true; successfulSwitchClean=true; boundaryAndProjectionConsistent=true; workers=1");
    }

    private static void VerifyMap05BudgetScenarioMapSwitchRestartIsolation(TerrainMapLibrary activeLibrary)
    {
        // 1. 创建初始预算防御关卡
        Assert(BudgetMatchScenarioFactory.TryCreateStarterDefense(SimulationContentCatalog.BuiltIn,
            out SimulationWorld? starterScenarioValue, out string starterReason) && starterScenarioValue is not null, starterReason);
        SimulationWorld starterScenario = starterScenarioValue!;
        var originalStarterUnits = starterScenario.Units
            .Select(unit => (UnitId: unit.Id, DefinitionId: unit.Definition.Id, Faction: unit.Faction, X: unit.X, Y: unit.Y))
            .OrderBy(unit => unit.UnitId).ToArray();

        // 验证对局属性锁定
        Assert(starterScenario.HasBudgetMatch, "预算防御关卡必须具有 HasBudgetMatch 标记。");
        Assert(!starterScenario.CanEditEnvironment, "预算对局中必须严格锁定环境与地图编辑（CanEditEnvironment == false）。");

        // 2. 尝试在预算对局中请求切换地图（未购单位时）
        BattlefieldPreset smallPreset = SimulationContentCatalog.BuiltIn.BattlefieldPresets
            .Single(candidate => candidate.Id == "small_coast");
        bool switchCandidateAllowed = starterScenario.TryCreateBattlefieldMapSwitchCandidate(
            smallPreset, null, activeLibrary, out SimulationWorld? mapSwitchCandidate, out string mapSwitchReason);
        Assert(!switchCandidateAllowed && mapSwitchCandidate is null,
            "预算对局中请求切换地图必须被严格拒绝。");
        Assert(mapSwitchReason.Contains("不允许切换地图", StringComparison.Ordinal) || mapSwitchReason.Contains("当前战局不允许", StringComparison.Ordinal),
            "换图拒绝原因必须明确： " + mapSwitchReason);
        Assert(starterScenario.HasBudgetMatch && starterScenario.Units.Count == originalStarterUnits.Length,
            "被拒绝的换图请求绝不得破坏当前战局世界状态。");

        // 3. 购买新单位（部署 F-16C），扣减预算
        Assert(starterScenario.TryGetBudgetPurchaseQuote("f16c", Faction.Defender, 80.0, 105.0, null,
            out BudgetPurchaseQuote? purchaseQuote, out string quoteReason) && purchaseQuote != null, quoteReason);
        Assert(starterScenario.TryCommitBudgetPurchase("map05-spend-f16c", purchaseQuote!,
            out Unit? purchasedUnit, out _, out string commitReason) && purchasedUnit != null, commitReason);
        Assert(starterScenario.Units.Count == originalStarterUnits.Length + 1,
            "购买单位后世界单位数必须递增 1。");
        Assert(starterScenario.TryGetBudgetBalance(Faction.Defender, out long balanceAfterPurchase, out string balanceReason), balanceReason);
        Assert(balanceAfterPurchase < 500_000_000, "购买单位后防御方预算必须相应扣减。");

        // 4. 再次尝试在已购单位后请求换图（防范将已购部队“免费带军”转移至新图）
        bool switchAfterPurchaseAllowed = starterScenario.TryCreateBattlefieldMapSwitchCandidate(
            smallPreset, null, activeLibrary, out SimulationWorld? candidateAfterPurchase, out string switchAfterPurchaseReason);
        Assert(!switchAfterPurchaseAllowed && candidateAfterPurchase is null,
            "已购单位后请求切换地图必须被严格拒绝，绝不允许跨图免费带军。");
        Assert(starterScenario.Units.Contains(purchasedUnit) && starterScenario.Units.Count == originalStarterUnits.Length + 1,
            "原世界单位与已购资产完整保留在原局中。");

        // 5. 战局尚未结束时尝试重试（TryRestart）
        bool prematureRestartAllowed = BudgetMatchScenarioFactory.TryRestart(
            starterScenario, starterScenario.Catalog, out SimulationWorld? prematureWorld, out string prematureRestartReason);
        Assert(!prematureRestartAllowed && prematureWorld is null,
            "未结束的预算对局请求重试必须被拒绝。");
        Assert(prematureRestartReason.Contains("尚未结束", StringComparison.Ordinal),
            "未结束重试原因必须明确： " + prematureRestartReason);

        // 6. 正常开战并结算胜负
        Assert(starterScenario.StartFreeBattle(out string battleStartReason), battleStartReason);
        foreach (Unit attacker in starterScenario.Units.Where(u => u.Faction == Faction.Attacker).ToArray())
        {
            attacker.IsAlive = false;
        }
        starterScenario.Update(0.25);
        Assert(!string.IsNullOrWhiteSpace(starterScenario.Outcome),
            "所有进攻方被消灭后必须生成战斗结局（Outcome）。");

        // 7. 结算后合法重试（TryRestart）
        bool validRestartAllowed = BudgetMatchScenarioFactory.TryRestart(
            starterScenario, starterScenario.Catalog, out SimulationWorld? retriedWorldValue, out string restartReason);
        Assert(validRestartAllowed && retriedWorldValue is not null, restartReason);
        SimulationWorld retriedWorld = retriedWorldValue!;
        Assert(!ReferenceEquals(starterScenario, retriedWorld), "重试必须创建全新的独立世界。");
        Assert(retriedWorld.HasBudgetMatch, "新世界必须是有效的预算世界。");

        // 验证绝不免费带军（清除非预设单位，单位完全等同于初始模板）
        var retriedUnits = retriedWorld.Units
            .Select(unit => (UnitId: unit.Id, DefinitionId: unit.Definition.Id, Faction: unit.Faction, X: unit.X, Y: unit.Y))
            .OrderBy(unit => unit.UnitId).ToArray();
        Assert(retriedUnits.SequenceEqual(originalStarterUnits),
            "重试后的世界必须完全恢复关卡初始单位，上一局购买的 F-16C 不得残留（绝不免费带军）。");

        // 验证绝不刷钱（余额恢复为初始 500,000,000）
        Assert(retriedWorld.TryGetBudgetBalance(Faction.Defender, out long retriedBalance, out string retriedBalanceReason), retriedBalanceReason);
        Assert(retriedBalance == 500_000_000,
            $"重试后防御方资金必须精确重置为 500,000,000，当前为 {retriedBalance}（绝不刷钱）。");

        // 验证账本重置
        Assert(!retriedWorld.GetBudgetLedgerSnapshot().Any(entry => entry.Kind == BudgetLedgerEntryKind.Purchase),
            "重试后的世界账本不得残留上一局的购买交易记录。");

        // 验证目标未跳过且战局未结算
        Assert(string.IsNullOrWhiteSpace(retriedWorld.Outcome),
            "重试后的世界中所有关卡目标必须重置为未结算（绝不跳过目标或守军）。");
        Assert(retriedWorld.ActiveBudgetRules?.ScenarioId == BudgetMatchScenarioFactory.StarterDefenseScenarioId,
            "重试后的世界中关卡模板与规则必须完整保留。");

        // 8. 存档读写（Save & Load）严格保全目标、余额、已购资产与交易
        Assert(BudgetMatchScenarioFactory.TryCreateStarterDefense(SimulationContentCatalog.BuiltIn,
            out SimulationWorld? saveSourceValue, out string saveSourceReason) && saveSourceValue is not null, saveSourceReason);
        SimulationWorld saveSource = saveSourceValue!;
        Assert(saveSource.TryGetBudgetPurchaseQuote("f16c", Faction.Defender, 80.0, 105.0, null,
            out BudgetPurchaseQuote? saveQuote, out string saveQuoteReason) && saveQuote != null, saveQuoteReason);
        Assert(saveSource.TryCommitBudgetPurchase("map05-save-spend", saveQuote!,
            out Unit? savePurchasedUnit, out _, out string saveCommitReason) && savePurchasedUnit != null, saveCommitReason);
        Assert(saveSource.TryGetBudgetBalance(Faction.Defender, out long preSaveBalance, out string preSaveBalanceReason), preSaveBalanceReason);
        var preSaveLedger = saveSource.GetBudgetLedgerSnapshot().ToArray();

        // 导出存档并导入新世界
        SavedGameState savedBudgetState = saveSource.ExportState();
        var loadedWorld = new SimulationWorld(catalog: SimulationContentCatalog.BuiltIn);
        Assert(loadedWorld.ImportState(savedBudgetState, out string importReason, activeLibrary), importReason);

        // 验证读取旧局严格恢复模式规则、余额、已购资产、交易记录与单位坐标
        Assert(loadedWorld.HasBudgetMatch, "导入的旧局必须完整保留 HasBudgetMatch。");
        Assert(!loadedWorld.CanEditEnvironment, "导入的旧局必须保持锁定环境编辑。");
        Assert(loadedWorld.TryGetBudgetBalance(Faction.Defender, out long loadedBalance, out string loadedBalanceReason), loadedBalanceReason);
        Assert(loadedBalance == preSaveBalance, $"旧局导入后余额必须精确一致：预期 {preSaveBalance}，实际 {loadedBalance}");
        Assert(loadedWorld.Units.Any(u => u.Definition.Id == "f16c" && Math.Abs(u.X - 80.0) < 1e-3 && Math.Abs(u.Y - 105.0) < 1e-3),
            "旧局导入后已购资产必须精确复原。");
        var loadedLedger = loadedWorld.GetBudgetLedgerSnapshot().ToArray();
        Assert(loadedLedger.Length == preSaveLedger.Length, "账本交易记录数量必须一致。");
        Assert(loadedLedger.Any(entry => entry.RequestId == "map05-save-spend"), "已购资产交易条目必须精确恢复。");

        // 验证旧局导入后同样禁止随意换图
        Assert(!loadedWorld.TryCreateBattlefieldMapSwitchCandidate(smallPreset, null, activeLibrary,
            out SimulationWorld? loadedSwitchCandidate, out string loadedSwitchReason) && loadedSwitchCandidate is null,
            "旧局读取后依然受预算对局保护，严禁换图。");

        Console.WriteLine("MAP-05-BUDGET-MAP-SWITCH-RETRY-ISOLATION: pass=true; mapSwitchRejectedInBudget=true; prematureRetryRejected=true; restartRestoresInitialBudgetAndUnits=true; noFreeUnitsOrMoneyLeak=true; saveLoadConservesLedgerAndObjectives=true; workers=1");
    }

    private static void VerifyMap06LegacyTerrainZonesPreservedAndActive(TerrainMapLibrary activeLibrary)
    {
        // 1. 创建干净世界并准备基础对局
        var baseWorld = new SimulationWorld(catalog: SimulationContentCatalog.BuiltIn)
        {
            Mode = GameMode.Sandbox
        };
        baseWorld.SetBattlefieldSize(300.0, 200.0);

        // 2. 构造包含旧版 TerrainZones 的存档数据（水体、森林、高海拔山丘、以及超限边界高程）
        SavedGameState legacyState = baseWorld.ExportState();
        legacyState.TerrainZones = new List<SavedTerrainZoneState>
        {
            new()
            {
                Id = 1,
                Label = "旧版湖泊水体",
                Surface = TerrainSurface.Water,
                X = 50.0,
                Y = 100.0,
                RadiusKm = 20.0,
                ElevationKm = 0.0,
                ForestDensity = 0.0
            },
            new()
            {
                Id = 2,
                Label = "旧版密林",
                Surface = TerrainSurface.Forest,
                X = 120.0,
                Y = 100.0,
                RadiusKm = 20.0,
                ElevationKm = 0.1,
                ForestDensity = 0.85
            },
            new()
            {
                Id = 3,
                Label = "旧版遮挡山脉(超界高程测试)",
                Surface = TerrainSurface.Highland,
                X = 200.0,
                Y = 100.0,
                RadiusKm = 25.0,
                ElevationKm = 5.2, // 故意超过 3.5km 兼容边界
                ForestDensity = 0.0
            }
        };

        // 3. 部署雷达与低空飞机跨越山脉（验证真实雷达 LOS 遮挡模拟）
        // 在山脉左侧 (170, 100) 部署 FPS-117，在山脉右侧 (230, 100) 部署低空 F-16C (0.3km 高度)
        legacyState.Units = new List<SavedUnitState>
        {
            new()
            {
                Id = 101,
                DefinitionId = "fps117",
                Faction = Faction.Defender,
                X = 170.0,
                Y = 100.0,
                AltitudeKm = 0.0,
                HitPoints = 100.0,
                IsAlive = true,
                Loadout = new List<SavedMountedWeaponState>()
            },
            new()
            {
                Id = 102,
                DefinitionId = "f16c",
                Faction = Faction.Attacker,
                X = 230.0,
                Y = 100.0,
                AltitudeKm = 0.3,
                HitPoints = 100.0,
                IsAlive = true,
                SignatureScale = 12.0,
                Loadout = new List<SavedMountedWeaponState>()
            }
        };

        // 4. 导入旧版存档
        var importedWorld = new SimulationWorld(catalog: SimulationContentCatalog.BuiltIn);
        Assert(importedWorld.ImportState(legacyState, out string importReason, activeLibrary), importReason);

        // 5. 验证数据零丢失与边界安全约束
        Assert(importedWorld.TerrainZones.Count == 3, "旧版 TerrainZones 数量必须完全保留（数据零丢失）。");
        TerrainZone lakeZone = importedWorld.TerrainZones.Single(z => z.Id == 1);
        Assert(lakeZone.Surface == TerrainSurface.Water && lakeZone.Label == "旧版湖泊水体", "水体区域属性完整。");
        TerrainZone forestZone = importedWorld.TerrainZones.Single(z => z.Id == 2);
        Assert(forestZone.Surface == TerrainSurface.Forest && forestZone.ForestDensity >= 0.8, "森林区域属性完整。");
        TerrainZone mountainZone = importedWorld.TerrainZones.Single(z => z.Id == 3);
        Assert(Math.Abs(mountainZone.ElevationKm - 3.5) < 1e-4, "超限高程必须安全 clamp 在边界 3.5km，而不是删除数据绕过。");

        // 6. 验证真实物理与环境采样生效
        TerrainSample lakeSample = importedWorld.GetTerrainAt(50.0, 100.0);
        Assert(lakeSample.IsKnown && lakeSample.Surface == TerrainSurface.Water && lakeSample.WaterCoverage >= 0.45,
            "水体区域中心采样必须为水体且覆盖率大于 0.45。");
        TerrainSample forestSample = importedWorld.GetTerrainAt(120.0, 100.0);
        Assert(forestSample.IsKnown && forestSample.Surface == TerrainSurface.Forest && forestSample.ForestDensity >= 0.8,
            "森林区域中心采样必须为森林且密度大于 0.8。");
        TerrainSample mountainSample = importedWorld.GetTerrainAt(200.0, 100.0);
        Assert(mountainSample.IsKnown && Math.Abs(mountainSample.ElevationKm - 3.5) < 1e-4,
            "山脉区域中心高程必须精确为 3.5km。");

        // 7. 验证真实雷达 LOS 视线遮挡物理生效
        importedWorld.RefreshSensorTracksNow();
        Unit importedRadar = importedWorld.Units.Single(u => u.Id == 101);
        Assert(!importedWorld.GetRadarContacts(importedRadar).Any(c => c.UnitId == 102),
            "旧版高山 TerrainZone 必须真实阻挡雷达射线，使低空目标不被雷达捕获。");

        // 8. 验证旧版地形数据往返持久化（Save Round-trip）
        SavedGameState exportedLegacy = importedWorld.ExportState();
        Assert(exportedLegacy.TerrainZones.Count == 3, "再次导出存档时旧版 TerrainZones 依然完整保留。");
        Assert(exportedLegacy.TerrainZones.Any(z => z.Id == 1 && z.Surface == TerrainSurface.Water)
            && exportedLegacy.TerrainZones.Any(z => z.Id == 2 && z.Surface == TerrainSurface.Forest)
            && exportedLegacy.TerrainZones.Any(z => z.Id == 3 && Math.Abs(z.ElevationKm - 3.5) < 1e-4),
            "导出的存档中各区域属性完全守恒。");

        Console.WriteLine("MAP-06-LEGACY-TERRAIN-ZONES-SIMULATION-PRESERVED: pass=true; legacyZonesLoaded=true; simulationOcclusionActive=true; waterSurfaceVerified=true; noDataLost=true; boundaryClampedAndPreserved=true; workers=1");
    }

    private static (Unit Radar, Unit Target) DeployMap02RadarUnits(SimulationWorld world, double targetX = 75.0)
    {
        Unit radar = world.Deploy(DataCatalog.GetUnit("fps117"), Faction.Defender, 25.0, 70.0, out string reason)
            ?? throw new InvalidOperationException("FPS-117 部署失败: " + reason);
        radar.EsmEnabled = false;
        UnitDefinition lowAircraft = DataCatalog.GetUnit("f16c") with { DefaultAltitudeKm = 0.3 };
        Unit target = world.Deploy(lowAircraft, Faction.Attacker, targetX, 70.0, out reason)
            ?? throw new InvalidOperationException("低空目标部署失败: " + reason);
        target.HasEcm = false;
        target.SignatureScale = 12.0;
        target.AutoControl = false;
        return (radar, target);
    }

    private static void CreateHostileArchive(string path)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: false);
        ZipArchiveEntry manifest = archive.CreateEntry("manifest.json");
        using (Stream writer = manifest.Open())
        {
            byte[] content = Encoding.UTF8.GetBytes("{}");
            writer.Write(content, 0, content.Length);
        }
        ZipArchiveEntry traversal = archive.CreateEntry("../elevation.i16le");
        using Stream traversalWriter = traversal.Open();
        traversalWriter.WriteByte(0);
    }

    private static void CreateTamperedArchive(string sourcePath, string destinationPath)
    {
        byte[] manifestBytes;
        byte[] elevationBytes;
        using (var sourceStream = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var sourceArchive = new ZipArchive(sourceStream, ZipArchiveMode.Read, leaveOpen: false))
        {
            manifestBytes = ReadEntry(sourceArchive.GetEntry("manifest.json")!);
            elevationBytes = ReadEntry(sourceArchive.GetEntry("elevation.i16le")!);
        }
        elevationBytes[^1] ^= 1;
        using var destinationStream = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        using var destinationArchive = new ZipArchive(destinationStream, ZipArchiveMode.Create, leaveOpen: false);
        WriteEntry(destinationArchive, "manifest.json", manifestBytes);
        WriteEntry(destinationArchive, "elevation.i16le", elevationBytes);
    }

    private static void CreateNonCanonicalManifestPackage(string sourcePath, string destinationPath)
    {
        byte[] manifestBytes;
        byte[] elevationBytes;
        using (var sourceStream = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var sourceArchive = new ZipArchive(sourceStream, ZipArchiveMode.Read, leaveOpen: false))
        {
            manifestBytes = ReadEntry(sourceArchive.GetEntry("manifest.json")!);
            elevationBytes = ReadEntry(sourceArchive.GetEntry("elevation.i16le")!);
        }

        byte[] leadingWhitespace = Encoding.UTF8.GetBytes(" \r\n");
        byte[] nonCanonicalManifest = new byte[leadingWhitespace.Length + manifestBytes.Length];
        Buffer.BlockCopy(leadingWhitespace, 0, nonCanonicalManifest, 0, leadingWhitespace.Length);
        Buffer.BlockCopy(manifestBytes, 0, nonCanonicalManifest, leadingWhitespace.Length, manifestBytes.Length);
        using var destinationStream = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        using var destinationArchive = new ZipArchive(destinationStream, ZipArchiveMode.Create, leaveOpen: false);
        WriteEntry(destinationArchive, "manifest.json", nonCanonicalManifest);
        WriteEntry(destinationArchive, "elevation.i16le", elevationBytes);
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using Stream source = entry.Open();
        using var destination = new MemoryStream();
        source.CopyTo(destination);
        return destination.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string name, byte[] bytes)
    {
        using Stream destination = archive.CreateEntry(name).Open();
        destination.Write(bytes, 0, bytes.Length);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private sealed class RecordingProgress(Action<TerrainMapPackageSaveProgress>? onReport = null)
        : IProgress<TerrainMapPackageSaveProgress>
    {
        public List<TerrainMapPackageSaveProgress> Items { get; } = new();

        public void Report(TerrainMapPackageSaveProgress value)
        {
            Items.Add(value);
            onReport?.Invoke(value);
        }
    }
}
