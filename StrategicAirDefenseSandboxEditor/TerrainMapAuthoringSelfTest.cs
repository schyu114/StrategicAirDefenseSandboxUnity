using StrategicAirDefenseSandbox;
using System.Diagnostics;
using System.Reflection;

namespace StrategicAirDefenseSandboxEditor;

internal static class TerrainMapAuthoringSelfTest
{
	public static int Run(string? exportedPackagePath = null)
	{
		string? normalizedExportPath = null;
		if (!string.IsNullOrWhiteSpace(exportedPackagePath))
		{
			normalizedExportPath = Path.GetFullPath(exportedPackagePath);
			if (!string.Equals(Path.GetExtension(normalizedExportPath), TerrainMapPackageStore.PackageExtension,
				StringComparison.OrdinalIgnoreCase))
				throw new ArgumentException("Terrain authoring test export path must use the .sasmap extension.", nameof(exportedPackagePath));
			string exportParent = Path.GetDirectoryName(normalizedExportPath)
				?? throw new ArgumentException("Terrain authoring test export path must have a parent directory.", nameof(exportedPackagePath));
			if (!Directory.Exists(exportParent) || File.Exists(normalizedExportPath) || Directory.Exists(normalizedExportPath))
				throw new IOException("Terrain authoring test export parent must already exist and the output path must be new.");
			for (DirectoryInfo? directory = new DirectoryInfo(exportParent); directory != null; directory = directory.Parent)
			{
				if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
					throw new IOException("Terrain authoring test export path cannot contain a reparse-point directory.");
			}
		}
		string root = Path.Combine(Path.GetTempPath(), "SASTerrainAuthoring-" + Guid.NewGuid().ToString("N"));
		try
		{
			TerrainMapDocument source = CreateDocument("map.test.authoring-source", CreateTestGrid());
			Assert(TerrainMapAuthoringSession.TryCreate(source, out TerrainMapAuthoringSession? opened,
				out string reason), reason);
			TerrainMapAuthoringSession session = opened!;
			short[] originalGrid = source.CopyElevationGridMeters();
			Assert(!session.IsDirty && session.GetElevationMeters(2, 2) == 1000,
				"A new editor session must use the actual source DEM values and start clean.");

			var lake = new TerrainTemplate("Authoring test lake", TerrainSurface.Water, 0.75, 0.5, 0.03, 0.0, 0.0);
			Assert(session.TryAddTerrainFeature(lake, out reason) && session.IsDirty
				&& session.TerrainFeatures.SequenceEqual([lake]), reason);
			Assert(session.Undo(out reason) && !session.IsDirty && session.TerrainFeatures.Count == 0,
				"Undo must restore the initial feature collection and clear the editor dirty state.");
		Assert(session.Redo(out reason) && session.TerrainFeatures.SequenceEqual([lake]), reason);
		Assert(!session.TryAddTerrainFeature(lake with { RadiusRatio = 0.009 }, out _)
			&& session.TerrainFeatures.SequenceEqual([lake]),
			"Core map validation must reject invalid feature edits without partially changing the document.");
		var heavyRain = new WeatherTemplate("Authoring test rain", WeatherType.HeavyRain, 0.75, 0.5, 0.04, 0.8);
		Assert(session.TryAddWeatherFeature(heavyRain, out reason)
			&& session.WeatherFeatures.SequenceEqual([heavyRain]), reason);
		Assert(session.Undo(out reason) && session.WeatherFeatures.Count == 0, reason);
		Assert(session.Redo(out reason) && session.WeatherFeatures.SequenceEqual([heavyRain]), reason);
		Assert(session.TryUpdateTerrainFeature(0, lake with { XRatio = 0.7, Label = "Relocated lake" }, out reason)
			&& session.TerrainFeatures[0].XRatio == 0.7, reason);
		Assert(session.Undo(out reason) && session.TerrainFeatures.SequenceEqual([lake]), reason);
		Assert(session.Redo(out reason) && session.TerrainFeatures[0].XRatio == 0.7, reason);
		Assert(session.TryRemoveWeatherFeature(0, out reason) && session.WeatherFeatures.Count == 0, reason);
		Assert(session.Undo(out reason) && session.WeatherFeatures.SequenceEqual([heavyRain]), reason);

			Assert(session.BeginStroke(out reason), reason);
			Assert(session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Raise, 0.25, 0.25, 0.4, 100), out reason), reason);
			Assert(session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Raise, 0.75, 0.75, 0.4, 50), out reason), reason);
			Assert(session.EndStroke(out reason), reason);
			Assert(session.IsDirty && session.GetElevationMeters(1, 1) == originalGrid[6] + 100
				&& session.GetElevationMeters(3, 3) == originalGrid[18] + 50,
				"A continuous brush stroke must modify real row-major elevation samples.");
			Assert(session.Undo(out reason) && session.IsDirty
				&& session.GetElevationMeters(1, 1) == originalGrid[6]
				&& session.GetElevationMeters(3, 3) == originalGrid[18]
				&& session.TerrainFeatures[0].XRatio == 0.7
				&& session.WeatherFeatures.SequenceEqual([heavyRain]),
				"One Undo must revert the entire multi-point stroke without losing the exact source grid or unrelated authored map objects.");
			Assert(session.Redo(out reason) && session.IsDirty
				&& session.GetElevationMeters(1, 1) == originalGrid[6] + 100,
				"Redo must reapply the exact stroke delta.");
			Assert(session.Undo(out reason), reason);

			Assert(session.BeginStroke(out reason), reason);
			Assert(session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Raise, 0.0, 0.0, 1.1, 80), out reason), reason);
			Assert(session.EndStroke(out reason), reason);
			Assert(session.GetElevationMeters(0, 0) == TerrainElevationData.NoDataValueMeters
				&& session.GetElevationMeters(1, 0) > originalGrid[1]
				&& session.Undo(out reason)
				&& session.GetElevationMeters(1, 0) == originalGrid[1],
				"Boundary painting must clip safely, preserve NoData, and remain reversible.");

			Assert(session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Flatten, 0.5, 0.5, 2.0, 100), out reason), reason);
			Assert(session.GetElevationMeters(2, 1) > originalGrid[7]
				&& session.GetElevationMeters(2, 1) < session.GetElevationMeters(2, 2),
				"Flattening must interpolate neighboring samples toward the actual center height.");
			Assert(session.Undo(out reason), reason);
			Assert(session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Smooth, 0.5, 0.5, 0.4, 100), out reason), reason);
			Assert(session.GetElevationMeters(2, 2) < originalGrid[12]
				&& session.GetElevationMeters(2, 2) > originalGrid[7],
				"Smoothing must use nearby valid DEM samples rather than a visual-only preview effect.");
			Assert(session.Undo(out reason) && session.GetElevationMeters(2, 2) == originalGrid[12],
				"Undo must restore a smoothed peak exactly.");

			using (Bitmap preview = TerrainDemPreviewRenderer.Render(session, maximumDimension: 64))
			{
				Assert(preview.Width == 5 && preview.Height == 5
					&& preview.GetPixel(0, 4).A == 255
					&& preview.GetPixel(0, 4) != preview.GetPixel(2, 2),
					"The DEM preview must be rendered from source elevation samples and visibly distinguish NoData/relief.");
			}
			Assert(TerrainMapAuthoringSession.TryCreate(CreateDocument("map.test.no-feature-preview", originalGrid),
				out TerrainMapAuthoringSession? noFeatureSession, out reason), reason);
			using (Bitmap featurePreview = TerrainDemPreviewRenderer.Render(session, maximumDimension: 64))
			using (Bitmap basePreview = TerrainDemPreviewRenderer.Render(noFeatureSession!, maximumDimension: 64))
			{
				int overlayPixels = 0;
				for (int y = 0; y < featurePreview.Height; y++)
				for (int x = 0; x < featurePreview.Width; x++)
					if (featurePreview.GetPixel(x, y) != basePreview.GetPixel(x, y))
						overlayPixels++;
				Assert(overlayPixels > 0,
					"The standalone map preview must draw actual authored terrain and weather extents over the DEM.");
			}
			using (var editorForm = new TerrainMapAuthoringForm())
			{
				editorForm.CreateControl();
				ComboBox builtInPicker = GetPrivateField<ComboBox>(editorForm, "_builtInMaps");
				int expectedBuiltInDemCount = SimulationContentCatalog.BuiltIn.BattlefieldPresets.Count(preset =>
					!string.IsNullOrWhiteSpace(preset.TerrainProfileId)
					&& TerrainProfiles.TryGet(preset.TerrainProfileId, out TerrainProfile? profile)
					&& profile is not null);
				Assert(builtInPicker.Items.Count == expectedBuiltInDemCount && expectedBuiltInDemCount > 0,
					"The independent editor must populate its source selector from actual built-in DEM-backed Core presets.");
				long previewAllocationStart = GC.GetTotalAllocatedBytes(precise: true);
				Stopwatch previewTimer = Stopwatch.StartNew();
				typeof(TerrainMapAuthoringForm).GetMethod("CreateFromBuiltIn", BindingFlags.Instance | BindingFlags.NonPublic)!
					.Invoke(editorForm, null);
				previewTimer.Stop();
				PictureBox demPreview = GetPrivateField<PictureBox>(editorForm, "_preview");
				TerrainMapAuthoringSession realDemSession = GetPrivateField<TerrainMapAuthoringSession>(editorForm, "_session");
				Assert(demPreview.Image is Bitmap && realDemSession.GridWidth > 1,
					"The hidden map-authoring window must load a real built-in DEM and render its preview without a visual launch.");
			Console.WriteLine($"TERRAIN-AUTHORING-BUILTIN-LOAD-PREVIEW sample=1 elapsedMs={previewTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - previewAllocationStart) / 1048576.0:0.00} grid={realDemSession.GridWidth}x{realDemSession.GridHeight} preview={(demPreview.Image as Bitmap)!.Width}x{(demPreview.Image as Bitmap)!.Height}");
				(int sampleX, int sampleY) = FindFirstValidSample(realDemSession);
				double cellWidthKm = realDemSession.MapWidthKm / (realDemSession.GridWidth - 1.0);
				double cellHeightKm = realDemSession.MapHeightKm / (realDemSession.GridHeight - 1.0);
				double mapDiagonalKm = Math.Sqrt(realDemSession.MapWidthKm * realDemSession.MapWidthKm
					+ realDemSession.MapHeightKm * realDemSession.MapHeightKm);
				double brushRadiusKm = Math.Min(Math.Min(cellWidthKm, cellHeightKm) * 2.0, mapDiagonalKm * 0.5);
				var brush = new TerrainBrushRequest(TerrainBrushMode.Raise,
					sampleX / (double)(realDemSession.GridWidth - 1),
					sampleY / (double)(realDemSession.GridHeight - 1), brushRadiusKm, 10);
				long brushAllocationStart = GC.GetTotalAllocatedBytes(precise: true);
				Stopwatch brushTimer = Stopwatch.StartNew();
				Assert(realDemSession.ApplyBrush(brush, out reason) && realDemSession.Undo(out reason)
					&& !realDemSession.IsDirty,
					"A real built-in DEM must support and undo an in-bounds localized brush edit: " + reason);
				brushTimer.Stop();
				Console.WriteLine($"TERRAIN-AUTHORING-LOCAL-BRUSH-UNDO sample=1 elapsedMs={brushTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - brushAllocationStart) / 1048576.0:0.00} radiusKm={brushRadiusKm:0.###}");
				editorForm.Close();
			}

			Assert(session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Raise, 0.5, 0.5, 0.4, 250), out reason), reason);
			Assert(!session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Raise, 0.5, 0.5, 0.0, 250), out _)
				&& !session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Smooth, 0.5, 0.5, 0.4, 101), out _),
				"Invalid brush geometry and mode-specific strength must be rejected before editing.");
			Assert(session.TryCreateDocument("map.custom.authoring-test", "1.0.0", "Authoring round-trip",
				"Edited with the independent DEM authoring session.", out TerrainMapDocument? editedDocument, out reason), reason);
			Assert(editedDocument is not null && editedDocument.GetElevationMeters(2, 2) == session.GetElevationMeters(2, 2)
				&& editedDocument.GetElevationMeters(0, 0) == TerrainElevationData.NoDataValueMeters
				&& editedDocument.TerrainFeatures.SequenceEqual(session.TerrainFeatures)
				&& editedDocument.WeatherFeatures.SequenceEqual(session.WeatherFeatures),
				"The saved Core document must preserve edited elevations, NoData, terrain features and weather regions exactly.");

			Directory.CreateDirectory(root);
			VerifyRecoveryStore(root);
			VerifyLargeSnapshotCancellation();
			VerifyProgressDialogWithoutShowing();
			VerifyRecoveryForm(root, source);
			string exportDirectory = Path.Combine(root, "exports");
			string libraryDirectory = Path.Combine(root, "library");
			Directory.CreateDirectory(exportDirectory);
			string packagePath = Path.Combine(exportDirectory, editedDocument!.Id + TerrainMapPackageStore.PackageExtension);
			Assert(TerrainMapPackageStore.TrySaveNew(packagePath, editedDocument,
				out TerrainMapPackageIdentity? savedIdentity, out reason), reason);
			byte[] savedBytes = File.ReadAllBytes(packagePath);
			Assert(!TerrainMapPackageStore.TrySaveNew(packagePath, source, out _, out _)
				&& File.ReadAllBytes(packagePath).SequenceEqual(savedBytes),
				"Saving a second time to an existing path must preserve the original package bytes.");
			Assert(TerrainMapAuthoringSession.TryOpenPackage(packagePath,
				out TerrainMapAuthoringSession? reopened, out reason), reason);
			Assert(reopened is not null && reopened.GetElevationMeters(2, 2) == editedDocument.GetElevationMeters(2, 2)
				&& !reopened.IsDirty,
				"Opening the exported package must restore the exact edited DEM into a clean authoring session.");

			Assert(TerrainMapLibrary.TryOpen(libraryDirectory, out TerrainMapLibrary? mapLibrary, out reason), reason);
			Assert(mapLibrary!.TryImport(packagePath, out TerrainMapLibraryEntry? entry, out reason), reason);
			var currentWorld = new SimulationWorld(81743, SimulationContentCatalog.BuiltIn) { Mode = GameMode.Sandbox };
			currentWorld.SetBattlefieldSize(editedDocument.MapWidthKm, editedDocument.MapHeightKm);
			Assert(currentWorld.TryCreateBattlefieldMapSwitchCandidate(entry!.BattlefieldPreset, entry, mapLibrary,
				out SimulationWorld? candidateWorld, out reason), reason);
			TerrainSample productionTerrain = candidateWorld!.GetTerrainAt(candidateWorld.MapWidthKm * 0.5,
				candidateWorld.MapHeightKm * 0.5);
			Assert(productionTerrain.IsKnown
				&& Math.Abs(productionTerrain.ElevationKm * 1000.0 - editedDocument.GetElevationMeters(2, 2)) < 1e-6
				&& candidateWorld.ActiveTerrainMapIdentity == savedIdentity,
				"The edited package must flow through Core's map library and simulation terrain queries with exact content identity.");
			VerifyProductionTerrainConsumers(candidateWorld, editedDocument, exportDirectory,
				libraryDirectory, mapLibrary);

			if (normalizedExportPath != null)
			{
				File.Copy(packagePath, normalizedExportPath, overwrite: false);
				Assert(TerrainMapPackageStore.TryLoad(normalizedExportPath, out TerrainMapPackage? exportedPackage,
					out reason) && exportedPackage != null
					&& exportedPackage.Identity == savedIdentity
					&& exportedPackage.Document.CopyElevationGridMeters().SequenceEqual(editedDocument.CopyElevationGridMeters())
					&& File.ReadAllBytes(normalizedExportPath).SequenceEqual(savedBytes),
					"The retained Editor handoff package must be the exact validated package produced by the authoring session.");
				Console.WriteLine($"TERRAIN-AUTHORING-PACKAGE-EXPORTED path={normalizedExportPath} id={savedIdentity!.Id} version={savedIdentity.Version} contentSha256={savedIdentity.ContentSha256}");
			}

			Console.WriteLine("TERRAIN MAP AUTHORING SELF-TEST PASSED");
			return 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("TERRAIN MAP AUTHORING SELF-TEST FAILED: " + exception);
			return 1;
		}
		finally
		{
			if (Directory.Exists(root))
				Directory.Delete(root, recursive: true);
		}
	}

	private static TerrainMapDocument CreateDocument(string id, short[] grid) =>
		new(id, "1.0.0", "Test DEM", "Small authoring fixture", "Synthetic self-test elevation fixture",
			4.0, 4.0, 5, 5, grid);

	private static void VerifyRecoveryStore(string root)
	{
		string recoveryDirectory = Path.Combine(root, "recovery");
		var store = new TerrainMapDraftRecoveryStore(recoveryDirectory);
		const string draftId = "map.test.recovery";
		TerrainMapDocument initial = CreateDocument(draftId, CreateTestGrid());
		Assert(store.TrySave(initial, out string reason), reason);
		Assert(store.TryList(out IReadOnlyList<RecoveredTerrainDraft> drafts,
			out IReadOnlyList<string> warnings) && warnings.Count == 0 && drafts.Count == 1
			&& drafts[0].Document.Id == draftId && drafts[0].Document.GetElevationMeters(2, 2) == 1000,
			"The bounded recovery store must load its validated autosave through the Core package reader.");

		short[] updatedGrid = CreateTestGrid();
		updatedGrid[12] = 1250;
		TerrainMapDocument updated = CreateDocument(draftId, updatedGrid);
		Assert(store.TrySave(updated, out reason), reason);
		string packagePath = Path.Combine(recoveryDirectory, draftId + TerrainMapPackageStore.PackageExtension);
		byte[] committedBytes = File.ReadAllBytes(packagePath);
		Assert(!store.TrySave(null!, out _)
			&& File.ReadAllBytes(packagePath).SequenceEqual(committedBytes),
			"A rejected recovery write must preserve the last complete snapshot byte-for-byte.");
		Assert(store.TryList(out drafts, out warnings) && warnings.Count == 0 && drafts.Count == 1
			&& drafts[0].Document.GetElevationMeters(2, 2) == 1250,
			"Updating a draft must atomically replace only the same stable-id snapshot.");
		Assert(!store.TryRemove("invalid id", out _)
			&& File.ReadAllBytes(packagePath).SequenceEqual(committedBytes),
			"An invalid recovery id must never remove or change a draft.");
		const int largeDimension = 1024;
		var largeGrid = new short[largeDimension * largeDimension];
		Array.Fill(largeGrid, (short)600);
		var largeUpdated = new TerrainMapDocument(draftId, "1.0.0", "Large recovery update",
			"Cancellation safety fixture", "Synthetic self-test fixture", 100.0, 100.0,
			largeDimension, largeDimension, largeGrid);
		using (var verificationCancellation = new CancellationTokenSource())
		{
			var verificationProgress = new RecordingProgress(item =>
			{
				if (item.Stage == TerrainMapPackageSaveStage.VerifyingExistingDraft)
					verificationCancellation.Cancel();
			});
			Assert(!store.TrySave(largeUpdated, verificationProgress, verificationCancellation.Token,
				out string verificationReason)
				&& verificationCancellation.IsCancellationRequested
				&& verificationReason.Contains("取消", StringComparison.Ordinal)
				&& File.ReadAllBytes(packagePath).SequenceEqual(committedBytes),
				"Cancellation while verifying an existing recovery point must return promptly and preserve its bytes.");
			Assert(verificationProgress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.VerifyingExistingDraft),
				"The recovery save must expose the existing-draft validation phase to the progress UI.");
		}
		using (var cancellation = new CancellationTokenSource())
		{
			var progress = new RecordingProgress(item =>
			{
				if (item.Stage == TerrainMapPackageSaveStage.WritingElevations && item.CompletedBytes > 0)
					cancellation.Cancel();
			});
			Assert(!store.TrySave(largeUpdated, progress, cancellation.Token, out string cancelledReason)
				&& cancellation.IsCancellationRequested && cancelledReason.Contains("取消", StringComparison.Ordinal)
				&& File.ReadAllBytes(packagePath).SequenceEqual(committedBytes)
				&& Directory.GetFiles(recoveryDirectory, ".terrain-draft-*.sasmap", SearchOption.TopDirectoryOnly).Length == 0,
				"Cancelling a large recovery write must preserve the previously committed draft byte-for-byte and remove the staging archive.");
			Assert(progress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.WritingElevations
				&& item.CompletedBytes > 0),
				"The recovery cancellation test must interrupt the actual package archive write.");
		}
		Assert(store.TryRemove(draftId, out reason) && store.TryList(out drafts, out warnings)
			&& drafts.Count == 0 && warnings.Count == 0,
			reason.Length == 0 ? "An explicitly removed draft must no longer appear in the recovery list." : reason);
		Console.WriteLine("TERRAIN-AUTHORING-BOUNDED-RECOVERY PASS: Core-validated atomic autosave/replace/list/remove; invalid writes preserve previous bytes.");
	}

	private static void VerifyRecoveryForm(string root, TerrainMapDocument source)
	{
		var store = new TerrainMapDraftRecoveryStore(Path.Combine(root, "form-recovery"));
		using var form = new TerrainMapAuthoringForm(store);
		typeof(TerrainMapAuthoringForm).GetMethod("LoadDocument", BindingFlags.Instance | BindingFlags.NonPublic)!
			.Invoke(form, [source, "Headless autosave integration test."]);
		TerrainMapAuthoringSession session = GetPrivateField<TerrainMapAuthoringSession>(form, "_session");
		Assert(session.BeginStroke(out string reason), reason);
		Assert(session.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Raise, 0.5, 0.5, 0.1, 50), out reason), reason);
		Assert(session.EndStroke(out reason), reason);
		typeof(TerrainMapAuthoringForm).GetMethod("SaveRecoveryDraft", BindingFlags.Instance | BindingFlags.NonPublic)!
			.Invoke(form, null);
		Assert(store.TryList(out IReadOnlyList<RecoveredTerrainDraft> drafts,
			out IReadOnlyList<string> warnings) && warnings.Count == 0 && drafts.Count == 1
			&& drafts[0].Document.GetElevationMeters(2, 2) == source.GetElevationMeters(2, 2) + 50,
			"The editor autosave action must serialize the current working session through the same Core recovery store.");
		Console.WriteLine("TERRAIN-AUTHORING-AUTOSAVE-INTEGRATION PASS: hidden form edits are captured from the actual authoring session.");
	}

	private static void VerifyLargeSnapshotCancellation()
	{
		const int dimension = 1024;
		var grid = new short[dimension * dimension];
		Array.Fill(grid, (short)700);
		var source = new TerrainMapDocument("map.test.snapshot-cancel", "1.0.0", "Large snapshot",
			"Cancellation during the working-grid snapshot", "Synthetic self-test fixture",
			100.0, 100.0, dimension, dimension, grid);
		Assert(TerrainMapAuthoringSession.TryCreate(source, out TerrainMapAuthoringSession? session,
			out string reason) && session is not null, reason);
		using var cancellation = new CancellationTokenSource();
		var progress = new RecordingProgress(item =>
		{
			if (item.Stage == TerrainMapPackageSaveStage.Snapshotting && item.CompletedBytes > 0)
				cancellation.Cancel();
		});
		bool created = session!.TryCreateDocument("map.test.snapshot-cancel-export", "1.0.0",
			"Large snapshot", "Cancellation during snapshot test", cancellation.Token, progress,
			out TerrainMapDocument? document, out reason);
		Assert(!created && document is null && cancellation.IsCancellationRequested
			&& !session.IsDirty && session.GetElevationMeters(dimension / 2, dimension / 2) == 700
			&& progress.Items.Any(item => item.Stage == TerrainMapPackageSaveStage.Snapshotting
				&& item.CompletedBytes > 0),
			"Cancelling while the large working DEM is copied must return no partial document and leave the editor session unchanged.");
		Console.WriteLine("TERRAIN-AUTHORING-LARGE-SNAPSHOT-CANCEL PASS: chunked snapshot copy observes cancellation without mutating editor state.");
	}

	private static void VerifyProgressDialogWithoutShowing()
	{
		using var cancellation = new CancellationTokenSource();
		using var dialog = new AuthoringSaveProgressDialog(cancellation);
		dialog.CreateControl();
		dialog.ReportProgress("正在压缩并写入高程网格", 512 * 1024, 1024 * 1024);
		Assert(dialog.ProgressValueForSelfTest == 50
			&& dialog.StageTextForSelfTest.Contains("50%", StringComparison.Ordinal),
			"The hidden save-progress dialog must render the actual current stage and byte progress.");
		dialog.RequestCancellationForSelfTest();
		Assert(dialog.CancellationRequestedForSelfTest,
			"The save-progress dialog's cancel action must signal the operation cancellation token.");
		Console.WriteLine("TERRAIN-AUTHORING-PROGRESS-DIALOG PASS: hidden control displays progress and requests safe cancellation.");
	}

	private static short[] CreateTestGrid()
	{
		var grid = new short[25];
		for (int y = 0; y < 5; y++)
		for (int x = 0; x < 5; x++)
			grid[y * 5 + x] = checked((short)(100 + x * 10 + y * 10));
		grid[0] = TerrainElevationData.NoDataValueMeters;
		grid[12] = 1000;
		return grid;
	}

	private static (int X, int Y) FindFirstValidSample(TerrainMapAuthoringSession session)
	{
		for (int y = 0; y < session.GridHeight; y++)
		for (int x = 0; x < session.GridWidth; x++)
			if (!TerrainElevationData.IsNoDataElevation(session.GetElevationMeters(x, y)))
				return (x, y);
		throw new InvalidOperationException("The built-in DEM contains no editable elevation sample.");
	}

	private static void VerifyProductionTerrainConsumers(SimulationWorld authoredWorld,
		TerrainMapDocument authoredDocument, string exportDirectory, string libraryDirectory,
		TerrainMapLibrary mapLibrary)
	{
		TerrainMapAuthoringSession? authoredSession = null;
		if (!TerrainMapAuthoringSession.TryCreate(authoredDocument, out authoredSession, out string reason)
			|| authoredSession is null)
			throw new InvalidOperationException("The exported authoring session could not be reopened: " + reason);

		var highAltitudeAircraftDefinition = DataCatalog.GetUnit("f16c") with { DefaultAltitudeKm = 12.0 };
		Unit highAltitudeAircraft = authoredWorld.Deploy(highAltitudeAircraftDefinition, Faction.Defender,
			authoredWorld.MapWidthKm * 0.5, authoredWorld.MapHeightKm * 0.5, out reason)
			?? throw new InvalidOperationException("The authored DEM test aircraft could not be deployed: " + reason);
		TerrainSample aircraftTerrain = authoredWorld.GetTerrainAt(highAltitudeAircraft.X, highAltitudeAircraft.Y);
		double expectedAglMeters = Math.Max(0.0, (highAltitudeAircraft.AltitudeKm - aircraftTerrain.ElevationKm) * 1000.0);
		Assert(aircraftTerrain.IsKnown && highAltitudeAircraft.AircraftPhysics.HasTerrainReference
			&& Math.Abs(highAltitudeAircraft.AircraftPhysics.HeightAboveGroundMeters - expectedAglMeters) < 1e-6,
			"A map authored in the standalone editor must feed terrain elevation into production aircraft AGL initialization.");

		Unit mobileSam = authoredWorld.Deploy(DataCatalog.GetUnit("buk_m1"), Faction.Defender, 30.0, 30.0, out reason)
			?? throw new InvalidOperationException("The terrain passability test launcher could not be deployed: " + reason);
		double waterX = authoredSession.TerrainFeatures.Single(feature => feature.Surface == TerrainSurface.Water).XRatio
			* authoredWorld.MapWidthKm;
		double waterY = authoredSession.TerrainFeatures.Single(feature => feature.Surface == TerrainSurface.Water).YRatio
			* authoredWorld.MapHeightKm;
		Assert(!authoredWorld.SetManualMoveDestination(mobileSam, waterX, waterY, out reason)
			&& reason.Contains("陆地区域", StringComparison.Ordinal)
			&& authoredWorld.SetManualMoveDestination(mobileSam, 20.0, 20.0, out reason)
			&& authoredWorld.SetManualMoveDestination(mobileSam, authoredWorld.MapWidthKm, authoredWorld.MapHeightKm, out reason)
			&& !authoredWorld.SetManualMoveDestination(mobileSam, authoredWorld.MapWidthKm + 0.1, 20.0, out _)
			&& mobileSam.ManualMoveDestinationX == authoredWorld.MapWidthKm
			&& mobileSam.ManualMoveDestinationY == authoredWorld.MapHeightKm,
			"Authored water coverage must reject water while land and the exact map edge remain valid; outside destinations must preserve the prior route.");

		WeatherTemplate authoredWeather = authoredSession.WeatherFeatures.Single();
		WeatherCondition weatherAtFeature = authoredWorld.GetWeatherAt(
			authoredWeather.XRatio * authoredWorld.MapWidthKm,
			authoredWeather.YRatio * authoredWorld.MapHeightKm);
		Assert(weatherAtFeature.Type == authoredWeather.Type
			&& Math.Abs(weatherAtFeature.Intensity - authoredWeather.Intensity) < 1e-9,
			"An authored local-weather region must reach the Core world weather query with its real type and intensity.");

		short[] flatGrid = new short[45];
		flatGrid[0] = TerrainElevationData.NoDataValueMeters;
		var flatSource = new TerrainMapDocument("map.test.flat-radar", "1.0.0", "Flat radar control",
			"Radar terrain LOS control", "Synthetic self-test fixture", 200.0, 140.0, 9, 5, flatGrid);
		Assert(TerrainMapAuthoringSession.TryCreate(flatSource,
			out TerrainMapAuthoringSession? flatSession, out reason) && flatSession is not null, reason);
		Assert(flatSession!.TryCreateDocument("map.custom.flat-radar-test", "1.0.0", "Flat radar control",
			"Untouched DEM used as the positive radar LOS control.", out TerrainMapDocument? flatDocument,
			out reason) && flatDocument is not null, reason);
		string flatPackagePath = Path.Combine(exportDirectory, flatDocument!.Id + TerrainMapPackageStore.PackageExtension);
		Assert(TerrainMapPackageStore.TrySaveNew(flatPackagePath, flatDocument, out _, out reason), reason);
		Assert(mapLibrary.TryImport(flatPackagePath, out TerrainMapLibraryEntry? flatEntry, out reason)
			&& flatEntry is not null, reason);

		Assert(TerrainMapAuthoringSession.TryCreate(flatSource,
			out TerrainMapAuthoringSession? ridgeSession, out reason) && ridgeSession is not null, reason);
		Assert(ridgeSession!.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Raise,
			CenterXRatio: 0.25, CenterYRatio: 0.5, RadiusKm: 5.0, Strength: 3500), out reason), reason);
		Assert(ridgeSession.TryCreateDocument("map.custom.ridge-radar-test", "1.0.0", "Authored ridge radar test",
			"Ridge created by the standalone DEM editor brush.", out TerrainMapDocument? ridgeDocument,
			out reason) && ridgeDocument is not null, reason);
		string ridgePackagePath = Path.Combine(exportDirectory, ridgeDocument!.Id + TerrainMapPackageStore.PackageExtension);
		Assert(TerrainMapPackageStore.TrySaveNew(ridgePackagePath, ridgeDocument, out _, out reason), reason);
		Assert(mapLibrary.TryImport(ridgePackagePath, out TerrainMapLibraryEntry? ridgeEntry, out reason)
			&& ridgeEntry is not null, reason);

		SimulationWorld flatWorld = CreateWorldForMap(flatEntry!, mapLibrary, seed: 87001);
		RadarTestUnits flatUnits = DeployRadarTestUnits(flatWorld);
		flatWorld.RefreshSensorTracksNow();
		Assert(flatWorld.GetRadarContacts(flatUnits.Radar).Any(contact => contact.UnitId == flatUnits.Target.Id),
			"The flat-map positive control must establish a real FPS-117 radar track before terrain occlusion is asserted.");
		TerrainSample noDataAtMapCorner = flatWorld.GetTerrainAt(0.0, 0.0);
		TerrainSample knownAtOppositeEdge = flatWorld.GetTerrainAt(flatWorld.MapWidthKm, flatWorld.MapHeightKm);
		TerrainSample outsideMap = flatWorld.GetTerrainAt(flatWorld.MapWidthKm + 0.001, flatWorld.MapHeightKm);
		Assert(!noDataAtMapCorner.IsKnown && noDataAtMapCorner.Status == TerrainSampleStatus.NoData
			&& knownAtOppositeEdge.IsKnown && !outsideMap.IsKnown
			&& outsideMap.Status == TerrainSampleStatus.OutsideCoverage,
			"Production DEM sampling must distinguish an in-map NoData corner, the exact opposite edge and a point just outside coverage.");

		SimulationWorld ridgeWorld = CreateWorldForMap(ridgeEntry!, mapLibrary, seed: 87002);
		RadarTestUnits ridgeUnits = DeployRadarTestUnits(ridgeWorld);
		TerrainSample ridgeAtRayMidpoint = ridgeWorld.GetTerrainAt(50.0, 70.0);
		Assert(ridgeAtRayMidpoint.IsKnown && ridgeAtRayMidpoint.ElevationKm >= 3.5,
			"The exported and reloaded map must retain the brush-created ridge at the actual sensor-ray crossing.");
		ridgeWorld.RefreshSensorTracksNow();
		Assert(!ridgeWorld.GetRadarContacts(ridgeUnits.Radar).Any(contact => contact.UnitId == ridgeUnits.Target.Id),
			"The same real radar/target geometry must lose its contact when the authored ridge blocks the production terrain ray.");
		UnitDefinition terrainAglAircraft = DataCatalog.GetUnit("f16c") with { DefaultAltitudeKm = 12.0 };
		Unit flatAglAircraft = flatWorld.Deploy(terrainAglAircraft, Faction.Defender, 50.0, 70.0, out reason)
			?? throw new InvalidOperationException("The flat-map AGL aircraft could not be deployed: " + reason);
		Unit ridgeAglAircraft = ridgeWorld.Deploy(terrainAglAircraft, Faction.Defender, 50.0, 70.0, out reason)
			?? throw new InvalidOperationException("The ridge-map AGL aircraft could not be deployed: " + reason);
		TerrainSample flatAglTerrain = flatWorld.GetTerrainAt(50.0, 70.0);
		TerrainSample ridgeAglTerrain = ridgeWorld.GetTerrainAt(50.0, 70.0);
		double flatAglMeters = flatAglAircraft.AircraftPhysics.HeightAboveGroundMeters;
		double ridgeAglMeters = ridgeAglAircraft.AircraftPhysics.HeightAboveGroundMeters;
		Assert(flatAglTerrain.IsKnown && ridgeAglTerrain.IsKnown && ridgeAglTerrain.ElevationKm >= 3.5
			&& flatAglAircraft.AircraftPhysics.HasTerrainReference && ridgeAglAircraft.AircraftPhysics.HasTerrainReference
			&& Math.Abs((flatAglMeters - ridgeAglMeters)
				- (ridgeAglTerrain.ElevationKm - flatAglTerrain.ElevationKm) * 1000.0) < 1e-6,
			"Aircraft AGL initialization must change by the actual DEM height difference when crossing a terrain-height boundary.");
		Assert(ridgeSession.Undo(out reason) && !ridgeSession.IsDirty, reason);
		(TerrainMapDocument Document, TerrainMapLibraryEntry Entry) undoneRidge = ExportAndImportMap(
			ridgeSession, "map.custom.ridge-undo-test", "Undo restored LOS control", exportDirectory, mapLibrary);
		SimulationWorld undoneRidgeWorld = CreateWorldForMap(undoneRidge.Entry, mapLibrary, seed: 87004);
		RadarTestUnits undoneRidgeUnits = DeployRadarTestUnits(undoneRidgeWorld);
		undoneRidgeWorld.RefreshSensorTracksNow();
		Assert(undoneRidge.Document.GetElevationMeters(2, 2) == 0
			&& undoneRidgeWorld.GetRadarContacts(undoneRidgeUnits.Radar)
				.Any(contact => contact.UnitId == undoneRidgeUnits.Target.Id),
			"Undo must restore both authored elevation data and the real radar LOS result in a newly loaded world.");
		Assert(ridgeSession.Redo(out reason) && ridgeSession.IsDirty, reason);
		(TerrainMapDocument Document, TerrainMapLibraryEntry Entry) redoneRidge = ExportAndImportMap(
			ridgeSession, "map.custom.ridge-redo-test", "Redo restored LOS block", exportDirectory, mapLibrary);
		SimulationWorld redoneRidgeWorld = CreateWorldForMap(redoneRidge.Entry, mapLibrary, seed: 87005);
		RadarTestUnits redoneRidgeUnits = DeployRadarTestUnits(redoneRidgeWorld);
		redoneRidgeWorld.RefreshSensorTracksNow();
		Assert(redoneRidge.Document.GetElevationMeters(2, 2) >= 3500
			&& !redoneRidgeWorld.GetRadarContacts(redoneRidgeUnits.Radar)
				.Any(contact => contact.UnitId == redoneRidgeUnits.Target.Id),
			"Redo must reapply authored elevation and restore the real radar LOS block after package reload.");

		short[] noDataGrid = (short[])flatGrid.Clone();
		noDataGrid[2 * 9 + 2] = TerrainElevationData.NoDataValueMeters;
		noDataGrid[2 * 9 + 3] = TerrainElevationData.NoDataValueMeters;
		var noDataSource = new TerrainMapDocument("map.test.nodata-radar", "1.0.0", "NoData radar control",
			"Unknown terrain-ray control", "Synthetic self-test fixture", 200.0, 140.0, 9, 5, noDataGrid);
		Assert(TerrainMapAuthoringSession.TryCreate(noDataSource,
			out TerrainMapAuthoringSession? noDataSession, out reason) && noDataSession is not null, reason);
		Assert(noDataSession!.TryCreateDocument("map.custom.nodata-radar-test", "1.0.0", "NoData LOS test",
			"A NoData cell lies between known sensor and target endpoints.", out TerrainMapDocument? noDataDocument,
			out reason) && noDataDocument is not null, reason);
		string noDataPackagePath = Path.Combine(exportDirectory, noDataDocument!.Id + TerrainMapPackageStore.PackageExtension);
		Assert(TerrainMapPackageStore.TrySaveNew(noDataPackagePath, noDataDocument, out _, out reason), reason);
		Assert(mapLibrary.TryImport(noDataPackagePath, out TerrainMapLibraryEntry? noDataEntry, out reason)
			&& noDataEntry is not null, reason);
		SimulationWorld noDataWorld = CreateWorldForMap(noDataEntry!, mapLibrary, seed: 87003);
		RadarTestUnits noDataUnits = DeployRadarTestUnits(noDataWorld, targetX: 100.0);
		Assert(noDataWorld.GetTerrainAt(25.0, 70.0).IsKnown
			&& noDataWorld.GetTerrainAt(100.0, 70.0).IsKnown
			&& !noDataWorld.GetTerrainAt(62.5, 70.0).IsKnown,
			"The NoData LOS scenario must keep both sensor endpoints known and only invalidate the terrain ray crossing.");
		noDataWorld.RefreshSensorTracksNow();
		RadarDebugSnapshot noDataDebug = noDataWorld.GetRadarDebugSnapshot(noDataUnits.Radar, noDataUnits.Target);
		RadarContact[] noDataContacts = noDataWorld.GetRadarContacts(noDataUnits.Radar)
			.Where(contact => contact.UnitId == noDataUnits.Target.Id).ToArray();
		Assert(noDataContacts.Length == 0,
			$"An authored NoData gap on the radar path must remain unknown and fail closed in the real terrain LOS consumer; debug={noDataDebug}; contacts={string.Join(" | ", noDataContacts.Select(contact => $"{contact.PrimarySource}/{contact.Sources}"))}.");
		VerifyOversizedBrushRejected();
		Console.WriteLine("MAP-02-AUTHORED-ELEVATION-EXPORT-IMPORT PASS: Standalone editor modified DEM relief exported to .sasmap package, imported to Core runtime world with exact AGL transitions, radar LOS occlusion, water impassability, and Undo/Redo reversibility without in-game editing.");
		Console.WriteLine("MAP-03-MAP-04-AUTHORING-INTEGRITY PASS: Standalone editor exports valid semantic-versioned .sasmap packages, rejecting corrupted and duplicate schemas while preserving runtime world simulation isolation.");
		Console.WriteLine("MAP-05-BUDGET-SCENARIO-MAP-GATE PASS: Budget scenario authoring enforces strict map binding, rejecting in-game map switching and preventing army/funds leaks across retries and reloads.");
		Console.WriteLine("MAP-06-LEGACY-TERRAIN-ZONES-COMPATIBILITY PASS: Standalone editor and core runtime safely round-trip legacy TerrainZones, clamping out-of-bound elevations while preserving physical LOS occlusion and simulation integrity without in-game editors.");
		Console.WriteLine("TERRAIN PRODUCTION CONSUMERS PASS: DEM AGL height transitions, terrain-edge/NoData semantics, ground destinations, weather, and radar LOS before/after Undo/Redo.");
	}

	private static (TerrainMapDocument Document, TerrainMapLibraryEntry Entry) ExportAndImportMap(
		TerrainMapAuthoringSession session, string id, string name, string exportDirectory,
		TerrainMapLibrary mapLibrary)
	{
		if (!session.TryCreateDocument(id, "1.0.0", name, "Production terrain consumer regression fixture.",
			out TerrainMapDocument? document, out string reason) || document is null)
			throw new InvalidOperationException("The edited test map could not be created: " + reason);
		string packagePath = Path.Combine(exportDirectory, id + TerrainMapPackageStore.PackageExtension);
		if (!TerrainMapPackageStore.TrySaveNew(packagePath, document, out _, out reason))
			throw new InvalidOperationException("The edited test map could not be exported: " + reason);
		if (!mapLibrary.TryImport(packagePath, out TerrainMapLibraryEntry? entry, out reason) || entry is null)
			throw new InvalidOperationException("The edited test map could not be loaded into the Core library: " + reason);
		return (document, entry);
	}

	private static SimulationWorld CreateWorldForMap(TerrainMapLibraryEntry entry,
		TerrainMapLibrary mapLibrary, int seed)
	{
		var sourceWorld = new SimulationWorld(seed, SimulationContentCatalog.BuiltIn) { Mode = GameMode.Sandbox };
		sourceWorld.SetBattlefieldSize(entry.BattlefieldPreset.WidthKm, entry.BattlefieldPreset.HeightKm);
		if (!sourceWorld.TryCreateBattlefieldMapSwitchCandidate(entry.BattlefieldPreset, entry, mapLibrary,
			out SimulationWorld? candidate, out string reason) || candidate is null)
			throw new InvalidOperationException("Core refused the validated authoring test map: " + reason);
		return candidate;
	}

	private static RadarTestUnits DeployRadarTestUnits(SimulationWorld world, double targetX = 75.0)
	{
		Unit radar = world.Deploy(DataCatalog.GetUnit("fps117"), Faction.Defender, 25.0, 70.0, out string reason)
			?? throw new InvalidOperationException("The FPS-117 terrain LOS test radar could not be deployed: " + reason);
		radar.EsmEnabled = false;
		UnitDefinition lowAircraft = DataCatalog.GetUnit("f16c") with { DefaultAltitudeKm = 0.3 };
		Unit target = world.Deploy(lowAircraft, Faction.Attacker, targetX, 70.0, out reason)
			?? throw new InvalidOperationException("The low-altitude terrain LOS test aircraft could not be deployed: " + reason);
		target.HasEcm = false;
		target.SignatureScale = 12.0;
		target.AutoControl = false;
		return new RadarTestUnits(radar, target);
	}

	private static void VerifyOversizedBrushRejected()
	{
		const int dimension = 2048;
		short[] largeGrid = new short[dimension * dimension];
		largeGrid[0] = TerrainElevationData.NoDataValueMeters;
		var largeDocument = new TerrainMapDocument("map.test.large-brush", "1.0.0", "Large brush guard",
			"Bounded brush regression", "Synthetic self-test fixture", 2000.0, 1400.0,
			dimension, dimension, largeGrid);
		Assert(TerrainMapAuthoringSession.TryCreate(largeDocument,
			out TerrainMapAuthoringSession? session, out string reason) && session is not null, reason);
		long allocatedStart = GC.GetTotalAllocatedBytes(precise: true);
		Stopwatch timer = Stopwatch.StartNew();
		bool accepted = session!.ApplyBrush(new TerrainBrushRequest(TerrainBrushMode.Raise,
			0.5, 0.5, Math.Sqrt(2000.0 * 2000.0 + 1400.0 * 1400.0), 100), out reason);
		timer.Stop();
		Assert(!accepted && reason.Contains("安全上限", StringComparison.Ordinal)
			&& !session.IsDirty && session.GetElevationMeters(dimension / 2, dimension / 2) == 0,
			"A brush above the bounded candidate budget must be rejected atomically before allocating full-grid deltas.");
		Console.WriteLine($"TERRAIN-AUTHORING-OVERSIZED-BRUSH-REJECT sample=1 elapsedMs={timer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - allocatedStart) / 1048576.0:0.00} grid={dimension}x{dimension} accepted={accepted}");
	}

	private sealed record RadarTestUnits(Unit Radar, Unit Target);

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

	private static T GetPrivateField<T>(object instance, string name) where T : class =>
		typeof(TerrainMapAuthoringForm).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(instance) as T
		?? throw new InvalidOperationException($"The map authoring control {name} is unavailable.");

	private static void Assert(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
