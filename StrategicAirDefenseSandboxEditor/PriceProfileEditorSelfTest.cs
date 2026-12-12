using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal static class PriceProfileEditorSelfTest
{
	public static int Run()
	{
		PriceDefinitionChoice searchFixture = new("f35a", "F-35A Lightning II", 1, CostEvidenceKind.Estimated);
		Assert(PriceProfileEditorForm.MatchesDefinitionSearch(searchFixture, "lightning")
			&& PriceProfileEditorForm.MatchesDefinitionSearch(searchFixture, "F 35A")
			&& PriceProfileEditorForm.MatchesDefinitionSearch(searchFixture, ""),
			"Definition search must be case-insensitive, match IDs/names, and ignore spaces and punctuation.");
		Assert(!PriceProfileEditorForm.MatchesDefinitionSearch(searchFixture, "radar"),
			"Definition search must not expose an unrelated catalog entry.");
		string root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "SADPriceEditorTest_" + Guid.NewGuid().ToString("N")));
		string recoveryRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "SADPriceRecoveryTest_" + Guid.NewGuid().ToString("N")));
		string backupRoot = Path.Combine(root, "backups");
		try
		{
			Assert(PriceProfileEditorSession.TryCreateDataPackage(root, "r733editor", "R733 Price Editor Test",
				out PriceProfileEditorSession? session, out string reason, backupRoot),
				"Standalone editor must create and validate a data package: " + reason);
			Assert(session is not null && session.Catalog.Units.Count > 0 && session.Catalog.Weapons.Count > 0,
				"The editor must list real definitions from the shared Core catalog.");

			UnitCostProfile profile = new("f35a", 240_000_000, CostEvidenceKind.Estimated,
				null, null, null, string.Empty, string.Empty, "Scenario-only estimate for editor validation.",
				ReferenceCostType: "Estimated game-only platform value", ReferenceInclusions: "Platform only.");
			Assert(session!.TrySave(profile, out reason), "Editor must save through the Core package loader: " + reason);
			Assert(session.TryGetUnitPrice("f35a", out UnitCostProfile savedProfile)
				&& savedProfile.PlatformPriceUsd == profile.PlatformPriceUsd,
				"A saved editor profile must be read back from the same Core cost catalog.");
			Assert(Directory.EnumerateFiles(backupRoot, "*.prices.json").Any(),
				"Every overwritten prices.json must retain a recoverable pre-save backup outside the package folder.");

			PriceProfileDraftRecoveryStore recoveryStore = new(recoveryRoot);
			PriceProfileFormDraft pendingProfileDraft = new("f35a", true, "241250000", "Estimated",
				"0", "0", "0", "0", "", "", "", "", "Recovery-store regression draft.",
				"Estimated game-only platform value", "Platform only.");
			Assert(recoveryStore.TrySave(root, session.PackageId, session.PackageContentSha256,
				[pendingProfileDraft], out reason), "Unpublished price edits must atomically reach the separate recovery store: " + reason);
			Assert(recoveryStore.TryLoad(root, session.PackageId, session.PackageContentSha256,
				out IReadOnlyList<PriceProfileFormDraft> recoveredPriceDrafts, out bool recoveryFound, out reason)
				&& recoveryFound && recoveredPriceDrafts.SequenceEqual([pendingProfileDraft]),
				"Price recovery must round-trip every editor field for the exact package identity: " + reason);
			string recoveryFile = Directory.EnumerateFiles(recoveryRoot, "*.json").Single();
			byte[] validRecoveryBytes = File.ReadAllBytes(recoveryFile);
			Assert(!recoveryStore.TrySave(root, session.PackageId, session.PackageContentSha256,
				[pendingProfileDraft with { Price = "not-a-number" }], out _)
				&& File.ReadAllBytes(recoveryFile).SequenceEqual(validRecoveryBytes),
				"Invalid numeric recovery data must be rejected without replacing the last valid snapshot.");
			File.WriteAllText(recoveryFile, "corrupt recovery fixture");
			byte[] corruptRecoveryBytes = File.ReadAllBytes(recoveryFile);
			Assert(!recoveryStore.TrySave(root, session.PackageId, session.PackageContentSha256,
				[pendingProfileDraft with { Methodology = "Replacement attempt." }], out _)
				&& File.ReadAllBytes(recoveryFile).SequenceEqual(corruptRecoveryBytes),
				"A corrupt existing recovery point must be preserved instead of silently overwritten.");
			File.WriteAllBytes(recoveryFile, validRecoveryBytes);
			string unrelatedPackageVersion = new('0', 64);
			Assert(recoveryStore.TryLoad(root, session.PackageId, unrelatedPackageVersion,
				out IReadOnlyList<PriceProfileFormDraft> stalePriceDrafts, out bool staleDraftFound, out reason)
				&& !staleDraftFound && stalePriceDrafts.Count == 0 && reason.Contains("内容版本不同", StringComparison.Ordinal),
				"A recovery draft for a different content identity must never be applied automatically.");
			Assert(recoveryStore.TryLoad(root + "-different-root", session.PackageId, session.PackageContentSha256,
				out IReadOnlyList<PriceProfileFormDraft> otherRootDrafts, out bool otherRootDraftFound, out reason)
				&& !otherRootDraftFound && otherRootDrafts.Count == 0,
				"Recovery state for one package root must not bleed into another root with the same package ID.");
			Assert(recoveryStore.TryLoad(root, session.PackageId, session.PackageContentSha256,
				out recoveredPriceDrafts, out recoveryFound, out reason)
				&& recoveryFound && recoveredPriceDrafts.SequenceEqual([pendingProfileDraft]),
				"A stale-version check must leave the matching recoverable draft intact.");
			Assert(recoveryStore.TrySave(root, session.PackageId, session.PackageContentSha256,
				Array.Empty<PriceProfileFormDraft>(), out reason)
				&& recoveryStore.TryLoad(root, session.PackageId, session.PackageContentSha256,
					out recoveredPriceDrafts, out recoveryFound, out reason) && !recoveryFound,
				"Explicitly published edits must remove only their matching recovery snapshot: " + reason);
			string publishedPriceBytesBeforeFormDraft = File.ReadAllText(Path.Combine(root, "r733editor", "prices.json"));
			using (PriceProfileEditorForm priceEditor = new(recoveryStore))
			{
				priceEditor.CreateControl();
				GetPrivateFieldFrom<TextBox>(priceEditor, "_rootPath").Text = root;
				InvokePrivate(priceEditor, "RefreshPackageList");
				SelectPriceEditorDefinition(priceEditor, "f35a");
				TextBox definitionSearch = GetPrivateFieldFrom<TextBox>(priceEditor, "_definitionSearch");
				DataGridView unitsGrid = GetPrivateFieldFrom<DataGridView>(priceEditor, "_unitsGrid");
				int fullUnitCount = unitsGrid.Rows.Count;
				definitionSearch.Text = "F 35A";
				Assert(unitsGrid.Rows.Count == 1 && unitsGrid.Rows[0].Tag as string == "f35a"
					&& priceEditor.SelectedDefinitionIdForSelfTest == "f35a",
					"Typing a normalized catalog query must filter only the view and preserve the selected Core definition.");
				definitionSearch.Text = "no-such-definition";
				Assert(unitsGrid.Rows.Count == 0 && priceEditor.SelectedDefinitionIdForSelfTest == "f35a",
					"A query that hides the selected item must preserve the live edit target and show no false row.");
				definitionSearch.Clear();
				Assert(unitsGrid.Rows.Count == fullUnitCount
					&& unitsGrid.Rows.Cast<DataGridViewRow>().Any(row => row.Selected && row.Tag as string == "f35a"),
					"Clearing the query must restore the full directory and reselect the original target.");
				NumericUpDown priceControl = GetPrivateFieldFrom<NumericUpDown>(priceEditor, "_price");
				TextBox methodologyControl = GetPrivateFieldFrom<TextBox>(priceEditor, "_methodology");
				priceControl.Value = 241_250_000;
				methodologyControl.Text = "Unpublished price recovery integration draft.";
			InvokePrivate(priceEditor, "UndoCurrentProfileEdit");
			Assert(methodologyControl.Text == profile.Methodology,
				"Price-editor Undo must revert the latest form transaction without publishing it.");
			InvokePrivate(priceEditor, "UndoCurrentProfileEdit");
			Assert(priceControl.Value == profile.PlatformPriceUsd,
				"Price-editor Undo must restore the prior numeric cost snapshot.");
			InvokePrivate(priceEditor, "RedoCurrentProfileEdit");
			InvokePrivate(priceEditor, "RedoCurrentProfileEdit");
			Assert(priceControl.Value == 241_250_000
				&& methodologyControl.Text == "Unpublished price recovery integration draft.",
				"Price-editor Redo must restore the exact pending form state.");
			System.Windows.Forms.Timer autosaveTimer = GetPrivateFieldFrom<System.Windows.Forms.Timer>(priceEditor, "_draftRecoveryTimer");
			autosaveTimer.Interval = 25;
			bool autosaveObserved = false;
			Stopwatch autosaveWait = Stopwatch.StartNew();
			while (autosaveWait.Elapsed < TimeSpan.FromSeconds(2) && !autosaveObserved)
			{
				System.Windows.Forms.Application.DoEvents();
				if (recoveryStore.TryLoad(root, session.PackageId, session.PackageContentSha256,
					out IReadOnlyList<PriceProfileFormDraft> autosavedDrafts, out bool autosaveFound, out _)
					&& autosaveFound && autosavedDrafts.Single().Price == "241250000")
					autosaveObserved = true;
				if (!autosaveObserved)
					System.Threading.Thread.Sleep(5);
			}
			Assert(autosaveObserved,
				"Editing a real hidden price form must trigger its debounced WinForms autosave timer.");
			Assert((bool)(InvokePrivate(priceEditor, "PersistCurrentDraft", false) ?? false)
				&& File.ReadAllText(Path.Combine(root, "r733editor", "prices.json")) == publishedPriceBytesBeforeFormDraft,
				"Automatic recovery must persist unpublished changes without changing the installed package.");
			Assert(recoveryStore.TryLoad(root, session.PackageId, session.PackageContentSha256,
				out recoveredPriceDrafts, out recoveryFound, out reason) && recoveryFound
				&& recoveredPriceDrafts.Single().Price == "241250000",
				"The editor form must journal its actual unsaved controls in the matching recovery snapshot: " + reason);
		}
		using (PriceProfileEditorForm resumedPriceEditor = new(recoveryStore))
		{
			resumedPriceEditor.CreateControl();
			GetPrivateFieldFrom<TextBox>(resumedPriceEditor, "_rootPath").Text = root;
			InvokePrivate(resumedPriceEditor, "RefreshPackageList");
			SelectPriceEditorDefinition(resumedPriceEditor, "f35a");
			Assert(GetPrivateFieldFrom<NumericUpDown>(resumedPriceEditor, "_price").Value == 241_250_000
				&& GetPrivateFieldFrom<TextBox>(resumedPriceEditor, "_methodology").Text
					== "Unpublished price recovery integration draft."
				&& File.ReadAllText(Path.Combine(root, "r733editor", "prices.json")) == publishedPriceBytesBeforeFormDraft,
				"Reopening the hidden price form must recover its full draft while keeping published package bytes unchanged.");
			InvokePrivate(resumedPriceEditor, "SaveCurrentProfile");
			bool republishedPackageLoaded = PriceProfileEditorSession.TryOpen(root, "r733editor",
				out PriceProfileEditorSession? republishedSession, out reason, backupRoot);
			UnitCostProfile republishedProfile = default!;
			bool republishedProfileValid = republishedPackageLoaded
				&& republishedSession!.TryGetUnitPrice("f35a", out republishedProfile)
				&& republishedProfile.PlatformPriceUsd == 241_250_000
				&& republishedProfile.Methodology == "Unpublished price recovery integration draft.";
			Assert(republishedProfileValid,
				"The recovered form draft must publish through the normal Core package save path: " + reason);
			Assert(recoveryStore.TryLoad(root, "r733editor", republishedSession!.PackageContentSha256,
				out recoveredPriceDrafts, out recoveryFound, out reason) && !recoveryFound,
				"After publication, the matching recovery snapshot must be cleared.");
			profile = republishedProfile;
			session = republishedSession;
		}
			long packageLoadAllocationStart = GC.GetTotalAllocatedBytes(precise: true);
			Stopwatch packageLoadTimer = Stopwatch.StartNew();
			ModCatalogLoadResult packageLoadSample = ModPackageLoader.Load(root, ["r733editor"]);
			packageLoadTimer.Stop();
			Console.WriteLine($"UNIT-AUTHORING-CORE-LOAD sample=1 elapsedMs={packageLoadTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - packageLoadAllocationStart) / 1048576.0:0.00}");
			Assert(packageLoadSample.Succeeded
				&& ModPackageLoader.TryGetPackageContentSha256(Path.Combine(root, "r733editor"), out string packageHash, out _)
				&& packageHash == packageLoadSample.Packages.Single().Identity.ContentSha256,
				"The lightweight concurrency identity must exactly match the fully loaded Core package identity.");

			UnitDefinition provenanceTemplate = session.Catalog.Units.First(unit =>
				!string.IsNullOrWhiteSpace(unit.Notes) && !string.IsNullOrWhiteSpace(unit.PublicSourceUrl));
			UnitDefinitionDraft provenanceDraft;
			const string authoredUnitNotes = "作者备注回归：该自定义定义的参数只在逐项对应时引用资料；其余派生值仍为估算。";
			const string authoredUnitSource = "https://example.invalid/r784-unit-source";
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int templateIndex = FindTemplateIndex(templatePicker, provenanceTemplate.Id);
				Assert(templateIndex >= 0, "A source-backed Core unit template must be available for provenance authoring.");
				templatePicker.SelectedIndex = templateIndex;
				TextBox notesField = GetPrivateField<TextBox>(authoringDialog, "_authorNotes");
				TextBox sourceField = GetPrivateField<TextBox>(authoringDialog, "_publicSourceUrl");
				Assert(string.IsNullOrEmpty(notesField.Text) && string.IsNullOrEmpty(sourceField.Text),
					"Selecting a source-backed template must not inherit its Notes or PublicSourceUrl into a new definition.");
				notesField.Text = authoredUnitNotes;
				sourceField.Text = "  " + authoredUnitSource + "  ";
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "r784-unit-provenance";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "R784 Unit Provenance Audit";
				provenanceDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("The unit provenance authoring form returned no draft."));
			}
			Assert(provenanceDraft.AuthorNotes == authoredUnitNotes && provenanceDraft.PublicSourceUrl == authoredUnitSource,
				"The authoring draft must carry only the newly entered note and a normalized source URL.");
			Assert(session.TryCreateUnitType(provenanceDraft, out string provenanceUnitId, out _, out _, out reason),
				"The Core package writer must accept explicit unit provenance metadata: " + reason);
			ModCatalogLoadResult provenanceReload = ModPackageLoader.Load(root, ["r733editor"]);
			Assert(provenanceReload.Succeeded && provenanceReload.Catalog!.TryGetUnit(provenanceUnitId, out UnitDefinition reloadedProvenanceUnit)
				&& reloadedProvenanceUnit.PublicSourceUrl == authoredUnitSource
				&& reloadedProvenanceUnit.Notes.Contains("模板：" + provenanceTemplate.Id, StringComparison.Ordinal)
				&& reloadedProvenanceUnit.Notes.Contains("作者补充说明：" + authoredUnitNotes, StringComparison.Ordinal)
				&& !reloadedProvenanceUnit.Notes.Contains(provenanceTemplate.Notes, StringComparison.Ordinal),
				"Core package reload must preserve the authored source/note without copying source-template prose, while retaining the derived/Estimated disclaimer.");
			AssertRejectedDraft(session, provenanceDraft with
			{
				LocalId = "r784-invalid-unit-source",
				PublicSourceUrl = "javascript:alert(1)"
			}, "Core must reject a non-HTTP(S) unit source and leave the package unchanged.");
			Console.WriteLine($"UNIT-AUTHORING-PROVENANCE template={provenanceTemplate.Id} sourcePersisted=true authoredNotePersisted=true templateProseInherited=false");
			RunAuthoredLoadoutPresetRegression(session);

			UnitDefinition engineThrustTemplate = session.Catalog.Units.First(unit =>
				unit.AircraftConfig?.EngineMaximumAfterburningThrustProfile is not null);
			AircraftEngineMaximumAfterburningThrustProfile engineThrustProfile = engineThrustTemplate.AircraftConfig!
				.EngineMaximumAfterburningThrustProfile;
			UnitDefinitionDraft engineProfileRoundTripDraft = new(engineThrustTemplate.Id,
				"f414-profile-persistence-audit", engineThrustTemplate with
				{
					Name = "F414 Engine Profile Persistence Audit"
				});
			Assert(session.TryCreateUnitType(engineProfileRoundTripDraft, out string engineProfileRoundTripId,
				out _, out _, out reason),
				"Core package authoring must accept the existing source-backed engine thrust profile: " + reason);
			ModCatalogLoadResult engineProfileReload = ModPackageLoader.Load(root, ["r733editor"]);
			Assert(engineProfileReload.Succeeded
				&& engineProfileReload.Catalog!.TryGetUnit(engineProfileRoundTripId, out _),
				"The source-backed engine thrust profile must deserialize from the saved Core package: "
				+ string.Join("; ", engineProfileReload.Diagnostics.Select(diagnostic => diagnostic.Message)));
			AircraftEngineMaximumAfterburningThrustProfile reloadedEngineThrustProfile = engineProfileReload.Catalog!
				.GetUnit(engineProfileRoundTripId).AircraftConfig!.EngineMaximumAfterburningThrustProfile;
			Assert(reloadedEngineThrustProfile.EngineVariant == engineThrustProfile.EngineVariant
				&& reloadedEngineThrustProfile.SourceUrl == engineThrustProfile.SourceUrl
				&& reloadedEngineThrustProfile.SourceConditions == engineThrustProfile.SourceConditions
				&& reloadedEngineThrustProfile.DataReadMethod == engineThrustProfile.DataReadMethod
				&& reloadedEngineThrustProfile.EngineCount == engineThrustProfile.EngineCount
				&& reloadedEngineThrustProfile.MaximumAfterburningThrust.Curves
					.Select(curve => curve.AltitudeKm)
					.SequenceEqual(engineThrustProfile.MaximumAfterburningThrust.Curves.Select(curve => curve.AltitudeKm))
				&& reloadedEngineThrustProfile.MaximumAfterburningThrust.Curves
					.SelectMany(curve => curve.Points)
					.SequenceEqual(engineThrustProfile.MaximumAfterburningThrust.Curves.SelectMany(curve => curve.Points)),
				"The package roundtrip must retain engine-specific source metadata, altitude slices, and every Mach/thrust point.");
			Console.WriteLine($"UNIT-AUTHORING-ENGINE-THRUST-PROFILE-PERSISTENCE variant={reloadedEngineThrustProfile.EngineVariant} curves={reloadedEngineThrustProfile.MaximumAfterburningThrust.Curves.Count} points={reloadedEngineThrustProfile.MaximumAfterburningThrust.Curves.Sum(curve => curve.Points.Count)}");

			UnitDefinitionDraft authoredEngineThrustDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int engineTemplateIndex = FindTemplateIndex(templatePicker, engineThrustTemplate.Id);
				Assert(engineTemplateIndex >= 0, "The Core authoring selector must expose the F414-backed fixed-wing jet template.");
				templatePicker.SelectedIndex = engineTemplateIndex;
				DataGridView thrustGrid = GetPrivateField<DataGridView>(authoringDialog, "_engineThrustPoints");
				CheckBox thrustEnabled = GetPrivateField<CheckBox>(authoringDialog, "_engineThrustProfileEnabled");
				Assert(thrustEnabled.Enabled && thrustEnabled.Checked
					&& thrustGrid.Enabled
					&& thrustGrid.Rows.Count == engineThrustProfile.MaximumAfterburningThrust.Curves.Sum(curve => curve.Points.Count),
					"The hidden Core authoring form must expose and load every source-backed thrust point for a fixed-wing jet.");
				for (int rowIndex = 0; rowIndex < thrustGrid.Rows.Count; rowIndex++)
					thrustGrid.Rows[rowIndex].Cells["ThrustPoundsForce"].Value = Convert.ToDouble(
						thrustGrid.Rows[rowIndex].Cells["ThrustPoundsForce"].Value, System.Globalization.CultureInfo.InvariantCulture) + 1_000.0;
				GetPrivateField<TextBox>(authoringDialog, "_engineThrustVariant").Text = "R780 synthetic fixed-step test profile";
				GetPrivateField<TextBox>(authoringDialog, "_engineThrustSourceUrl").Text = "https://example.invalid/r780-engine-thrust-test";
				GetPrivateField<TextBox>(authoringDialog, "_engineThrustSourceConditions").Text = "Synthetic regression values only; not an engine performance claim.";
				GetPrivateField<TextBox>(authoringDialog, "_engineThrustDataReadMethod").Text = "Test-only +1000 lbf per point to verify package persistence and fixed-step consumption.";
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "f414-fixed-step-authoring-check";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "F414 Fixed-Step Authoring Check";
				authoredEngineThrustDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("The engine thrust authoring form returned no draft."));
			}
			Assert(session.TryCreateUnitType(authoredEngineThrustDraft, out string authoredEngineThrustId,
				out _, out _, out reason),
				"The existing Core engine thrust model must accept a complete author-edited profile through the unit editor: " + reason);
			ModCatalogLoadResult authoredEngineThrustReload = ModPackageLoader.Load(root, ["r733editor"]);
			UnitDefinition authoredEngineThrustUnit = engineThrustTemplate;
			Assert(authoredEngineThrustReload.Succeeded
				&& authoredEngineThrustReload.Catalog!.TryGetUnit(authoredEngineThrustId, out authoredEngineThrustUnit),
				"The authored engine-thrust profile must survive package reload: "
				+ string.Join("; ", authoredEngineThrustReload.Diagnostics.Select(diagnostic => diagnostic.Message)));
			AircraftEngineMaximumAfterburningThrustProfile authoredEngineThrustProfile = authoredEngineThrustUnit!
				.AircraftConfig!.EngineMaximumAfterburningThrustProfile;
			Assert(authoredEngineThrustProfile.EngineVariant == "R780 synthetic fixed-step test profile"
				&& authoredEngineThrustProfile.SourceUrl == "https://example.invalid/r780-engine-thrust-test"
				&& authoredEngineThrustProfile.EngineCount == engineThrustProfile.EngineCount
				&& authoredEngineThrustProfile.MaximumAfterburningThrust.Curves.Count == engineThrustProfile.MaximumAfterburningThrust.Curves.Count
				&& authoredEngineThrustProfile.MaximumAfterburningThrust.Curves.SelectMany(curve => curve.Points)
					.Zip(engineThrustProfile.MaximumAfterburningThrust.Curves.SelectMany(curve => curve.Points),
						(authored, source) => authored.Mach == source.Mach
							&& authored.ThrustPoundsForce == source.ThrustPoundsForce + 1_000.0)
					.All(matches => matches)
				&& authoredEngineThrustUnit.AircraftConfig.DataStatus == "Estimated"
				&& authoredEngineThrustUnit.AircraftConfig.ReferenceSourceUrl.Length == 0,
				"The unit authoring path must retain edited engine-source metadata and point precision while invalidating aggregate aircraft-source claims.");
			AssertAuthoredEngineMaximumThrustConsumed(authoredEngineThrustReload.Catalog!,
				engineThrustTemplate, authoredEngineThrustUnit);

			AircraftFuelFlowMap testMilitaryFuelFlow = new(new[]
			{
				new AircraftFuelFlowCurve(0.0, 0.0, 2.0, new[] { 8_000.0, 12_000.0 }),
				new AircraftFuelFlowCurve(20.0, 0.0, 2.0, new[] { 6_000.0, 10_000.0 })
			});
			AircraftFuelFlowMap testAfterburnerFuelFlow = new(new[]
			{
				new AircraftFuelFlowCurve(0.0, 0.0, 2.0, new[] { 18_000.0, 30_000.0 }),
				new AircraftFuelFlowCurve(20.0, 0.0, 2.0, new[] { 12_000.0, 24_000.0 })
			});
			AircraftEngineFuelFlowProfile testFuelFlowProfile = new("R780 synthetic flow test", "https://example.invalid/r780-fuel-flow-test",
				"Synthetic test-only two-altitude/two-Mach grid; not a real engine chart.",
				"Regression fixture for JSON package persistence and fixed-step fuel consumption.", 100.0, 2,
				testMilitaryFuelFlow, testAfterburnerFuelFlow);
			UnitDefinition fuelFlowTemplate = session.Catalog.GetUnit("f16c");
			UnitDefinitionDraft fuelFlowDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int jetIndex = FindTemplateIndex(templatePicker, fuelFlowTemplate.Id);
				Assert(jetIndex >= 0, "The Core authoring selector must expose the fixed-wing jet fuel-flow consumer template.");
				templatePicker.SelectedIndex = jetIndex;
				CheckBox profileToggle = GetPrivateField<CheckBox>(authoringDialog, "_engineFuelFlowProfileEnabled");
				DataGridView militaryGrid = GetPrivateField<DataGridView>(authoringDialog, "_engineFuelFlowMilitaryCurves");
				DataGridView afterburnerGrid = GetPrivateField<DataGridView>(authoringDialog, "_engineFuelFlowMaximumAfterburnerCurves");
				Assert(profileToggle.Enabled && !profileToggle.Checked,
					"Fixed-wing jets must be able to author a previously absent source fuel-flow profile.");
				profileToggle.Checked = true;
				GetPrivateField<TextBox>(authoringDialog, "_engineFuelFlowVariant").Text = testFuelFlowProfile.EngineVariant;
				GetPrivateField<TextBox>(authoringDialog, "_engineFuelFlowSourceUrl").Text = testFuelFlowProfile.SourceUrl;
				GetPrivateField<TextBox>(authoringDialog, "_engineFuelFlowSourceConditions").Text = testFuelFlowProfile.SourceConditions;
				GetPrivateField<TextBox>(authoringDialog, "_engineFuelFlowDataReadMethod").Text = testFuelFlowProfile.DataReadMethod;
				GetPrivateField<NumericUpDown>(authoringDialog, "_engineFuelFlowEngineCount").Value = testFuelFlowProfile.EngineCount;
				GetPrivateField<NumericUpDown>(authoringDialog, "_engineFuelFlowGraphResolution").Value = Convert.ToDecimal(
					testFuelFlowProfile.GraphReadResolutionPoundsPerHour, System.Globalization.CultureInfo.InvariantCulture);
				foreach (AircraftFuelFlowCurve curve in testFuelFlowProfile.Military.Curves)
					militaryGrid.Rows.Add(curve.AltitudeKm, curve.FirstMach, curve.MachStep,
						string.Join(", ", curve.PoundsPerHourSamples.Select(value => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture))));
				foreach (AircraftFuelFlowCurve curve in testFuelFlowProfile.MaximumAfterburner.Curves)
					afterburnerGrid.Rows.Add(curve.AltitudeKm, curve.FirstMach, curve.MachStep,
						string.Join(", ", curve.PoundsPerHourSamples.Select(value => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture))));
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "fuel-flow-profile-authoring-check";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Synthetic Fuel-Flow Authoring Check";
				fuelFlowDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("The engine fuel-flow authoring form returned no draft."));
				AircraftEngineFuelFlowProfile? draftedProfile = fuelFlowDraft.EditedDefinition.AircraftConfig?.EngineFuelFlowProfile;
				Assert(draftedProfile is not null
					&& draftedProfile.Military.Curves.Count == 2
					&& draftedProfile.MaximumAfterburner.Curves.Count == 2
					&& draftedProfile.Military.Curves.SelectMany(curve => curve.PoundsPerHourSamples)
						.SequenceEqual(testFuelFlowProfile.Military.Curves.SelectMany(curve => curve.PoundsPerHourSamples)),
					"The hidden form must build the existing source fuel-flow profile from both editable curve tables without reducing sample precision.");
				UnitDefinition helicopterTemplate = session.GetUnitTemplates().First(unit => unit.Kind == UnitKind.Helicopter);
				int helicopterIndex = FindTemplateIndex(templatePicker, helicopterTemplate.Id);
				templatePicker.SelectedIndex = helicopterIndex;
				Assert(!profileToggle.Enabled && !militaryGrid.Enabled && !afterburnerGrid.Enabled,
					"MIL/MAX AB fuel-flow editing must remain disabled on helicopter propulsion.");
				templatePicker.SelectedIndex = jetIndex;
			}
			UnitDefinition reloadedFuelFlowUnit = fuelFlowTemplate;
			Assert(session.TryCreateUnitType(fuelFlowDraft, out string fuelFlowId, out _, out _, out reason),
				"Core package authoring must accept the existing source-conditioned fuel-flow model: " + reason);
			ModCatalogLoadResult fuelFlowReload = ModPackageLoader.Load(root, ["r733editor"]);
			Assert(fuelFlowReload.Succeeded && fuelFlowReload.Catalog!.TryGetUnit(fuelFlowId, out reloadedFuelFlowUnit),
				"Fuel-flow profiles, both altitude/Mach maps and their numeric samples must survive a package reload: "
				+ string.Join("; ", fuelFlowReload.Diagnostics.Select(diagnostic => diagnostic.Message)));
			AircraftEngineFuelFlowProfile reloadedFuelFlowProfile = reloadedFuelFlowUnit.AircraftConfig!.EngineFuelFlowProfile;
			Assert(reloadedFuelFlowProfile.EngineVariant == testFuelFlowProfile.EngineVariant
				&& reloadedFuelFlowProfile.SourceUrl == testFuelFlowProfile.SourceUrl
				&& reloadedFuelFlowProfile.GraphReadResolutionPoundsPerHour == testFuelFlowProfile.GraphReadResolutionPoundsPerHour
				&& reloadedFuelFlowProfile.Military.Curves.SelectMany(curve => curve.PoundsPerHourSamples)
					.SequenceEqual(testFuelFlowProfile.Military.Curves.SelectMany(curve => curve.PoundsPerHourSamples))
				&& reloadedFuelFlowProfile.MaximumAfterburner.Curves.SelectMany(curve => curve.PoundsPerHourSamples)
					.SequenceEqual(testFuelFlowProfile.MaximumAfterburner.Curves.SelectMany(curve => curve.PoundsPerHourSamples)),
				"Fuel-flow source metadata and every source sample must remain exact through JSON authoring.");
			UnitDefinition helicopterTemplateForValidation = session.GetUnitTemplates().First(unit => unit.Kind == UnitKind.Helicopter);
			AssertRejectedDraft(session, new UnitDefinitionDraft(helicopterTemplateForValidation.Id,
				"fuel-flow-profile-on-helicopter-rejected", helicopterTemplateForValidation with
				{
					Name = "Invalid Engine Fuel-Flow Helicopter",
					AircraftConfig = helicopterTemplateForValidation.AircraftConfig! with
					{
						EngineFuelFlowProfile = testFuelFlowProfile
					}
				}), "Core must reject MIL/MAX AB fuel-flow maps attached to a helicopter.");
			AssertAuthoredFuelFlowConsumed(fuelFlowReload.Catalog!, fuelFlowTemplate, reloadedFuelFlowUnit);
			Console.WriteLine("UNIT-AUTHORING-ENGINE-PROFILES fuelFlow=ui+roundtrip+fixed-step invalidHelicopter=rejected afterburningThrust=ui+roundtrip+fixed-step provenance=retained");

			UnitDefinition heatSignatureTemplate = session.Catalog.GetUnit("fa18ef");
			UnitDefinitionDraft heatSignatureDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int aircraftIndex = FindTemplateIndex(templatePicker, heatSignatureTemplate.Id);
				Assert(aircraftIndex >= 0, "The Core authoring selector must expose a flare-capable fixed-wing template.");
				templatePicker.SelectedIndex = aircraftIndex;
				NumericUpDown heatSignature = GetPrivateField<NumericUpDown>(authoringDialog, "_infraredSignatureScale");
				Assert(heatSignature.Enabled,
					"The normalized infrared target-signature proxy must be authorable for aircraft using the flare seeker consumer.");
				UnitDefinition nonAirTemplate = session.Catalog.GetUnit("nasams_mml");
				int nonAirIndex = FindTemplateIndex(templatePicker, nonAirTemplate.Id);
				Assert(nonAirIndex >= 0, "The Core authoring selector must expose a non-air platform for applicability validation.");
				templatePicker.SelectedIndex = nonAirIndex;
				Assert(!heatSignature.Enabled,
					"The flare-vulnerability proxy must remain disabled for ground platforms where the seeker model does not consume it.");
				UnitDefinitionDraft nonAirDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("The non-air applicability check returned no unit draft."));
				Assert(nonAirDraft.EditedDefinition.InfraredSignatureScale == nonAirTemplate.InfraredSignatureScale,
					"A disabled non-air infrared proxy field must preserve the template value exactly.");
				templatePicker.SelectedIndex = aircraftIndex;
				heatSignature.Value = 10.0m;
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "infrared-flare-signature-authoring";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Infrared Flare Signature Authoring Check";
				heatSignatureDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("The infrared heat-signature authoring form returned no draft."));
			}
			Assert(heatSignatureDraft.EditedDefinition.InfraredSignatureScale == 10.0,
				"The unit authoring form must write the explicit game-model infrared coefficient without confusing it with RCS.");
			Assert(session.TryCreateUnitType(heatSignatureDraft, out string heatSignatureId, out _, out _, out reason),
				"Core package authoring must accept the existing infrared signature field: " + reason);
			ModCatalogLoadResult heatSignatureReload = ModPackageLoader.Load(root, ["r733editor"]);
			UnitDefinition authoredHeatSignature = heatSignatureTemplate;
			Assert(heatSignatureReload.Succeeded && heatSignatureReload.Catalog!.TryGetUnit(heatSignatureId, out authoredHeatSignature),
				"The authored infrared signature coefficient must survive package serialization and Core reload: "
				+ string.Join("; ", heatSignatureReload.Diagnostics.Select(diagnostic => diagnostic.Message)));
			Assert(authoredHeatSignature!.InfraredSignatureScale == 10.0,
				"The reloaded custom unit must retain the authored relative heat-signature coefficient exactly.");
			AssertRejectedDraft(session, new UnitDefinitionDraft(heatSignatureTemplate.Id,
				"negative-infrared-signature-rejected", heatSignatureTemplate with
				{
					Name = "Invalid Negative Infrared Signature",
					InfraredSignatureScale = -0.1
				}), "Core validation must reject a negative infrared scale instead of normalizing an invalid mod unit silently.");
			int? baselineFlareTarget = RunInfraredFlareScenario(heatSignatureReload.Catalog!, heatSignatureTemplate);
			int? authoredFlareTarget = RunInfraredFlareScenario(heatSignatureReload.Catalog!, authoredHeatSignature);
			Assert(baselineFlareTarget.HasValue && !authoredFlareTarget.HasValue,
				$"The package-authored heat-signature proxy must reach the live infrared seeker/flare signal comparison; baseline selected={baselineFlareTarget?.ToString() ?? "none"}, authored selected={authoredFlareTarget?.ToString() ?? "none"}.");
			Console.WriteLine($"UNIT-AUTHORING-INFRARED-FLARE baselineScale={heatSignatureTemplate.InfraredSignatureScale:0.#########} authoredScale={authoredHeatSignature.InfraredSignatureScale:0.#########} baselineSelectedFlare={baselineFlareTarget.HasValue} authoredSelectedFlare={authoredFlareTarget.HasValue}");

			UnitDefinition passiveSensorTemplate = session.Catalog.GetUnit("mi35m");
			UnitDefinition noSensorTemplate = session.GetUnitTemplates().First(unit => unit.DetectionKm <= 0.0);
			UnitDefinitionDraft sensorModalityDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int passiveAircraftIndex = FindTemplateIndex(templatePicker, passiveSensorTemplate.Id);
				Assert(passiveAircraftIndex >= 0, "The authoring selector must expose the passive-electro-optical helicopter template.");
				templatePicker.SelectedIndex = passiveAircraftIndex;
				ComboBox modalityPicker = GetPrivateField<ComboBox>(authoringDialog, "_sensorModality");
				Assert(modalityPicker.Enabled
					&& FindSensorModalityIndex(modalityPicker, SensorModality.PassiveElectroOptical) == modalityPicker.SelectedIndex,
					"A Core optical sensor with positive detection range must load its passive modality and allow authoring.");
				int activeRadarIndex = FindSensorModalityIndex(modalityPicker, SensorModality.ActiveRadar);
				Assert(activeRadarIndex >= 0, "The existing active-radar modality must be selectable in the same authoring control.");
				modalityPicker.SelectedIndex = activeRadarIndex;
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "passive-to-active-sensor-authoring";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Passive to Active Sensor Authoring Check";
				sensorModalityDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("The sensor modality authoring form returned no draft."));
				Assert(sensorModalityDraft.EditedDefinition.SensorModality == SensorModality.ActiveRadar,
					"The authoring form must put the selected sensor modality into the existing UnitDefinition field.");

				int noSensorIndex = FindTemplateIndex(templatePicker, noSensorTemplate.Id);
				Assert(noSensorIndex >= 0, "The authoring selector must expose a zero-range platform for modality applicability checks.");
				templatePicker.SelectedIndex = noSensorIndex;
				Assert(!modalityPicker.Enabled,
					"A platform with no detection range must not expose a sensor modality that has no active consumer.");
				UnitDefinitionDraft disabledModalityDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("The disabled sensor modality check returned no unit draft."));
				Assert(disabledModalityDraft.EditedDefinition.SensorModality == noSensorTemplate.SensorModality,
					"A disabled zero-range sensor modality must preserve the template value exactly.");
			}
			Assert(session.TryCreateUnitType(sensorModalityDraft, out string sensorModalityId, out _, out _, out reason),
				"Core must accept the authored sensor modality while preserving the existing unit model: " + reason);
			ModCatalogLoadResult sensorModalityReload = ModPackageLoader.Load(root, ["r733editor"]);
			UnitDefinition authoredActiveSensor = passiveSensorTemplate;
			Assert(sensorModalityReload.Succeeded && sensorModalityReload.Catalog!.TryGetUnit(sensorModalityId, out authoredActiveSensor)
				&& authoredActiveSensor!.SensorModality == SensorModality.ActiveRadar,
				"The authored active/passive sensor choice must survive Core package serialization and reload: "
				+ string.Join("; ", sensorModalityReload.Diagnostics.Select(diagnostic => diagnostic.Message)));
			TacticalTrackSource passiveSensorSources = RunSensorModalityScenario(sensorModalityReload.Catalog!, passiveSensorTemplate);
			TacticalTrackSource activeSensorSources = RunSensorModalityScenario(sensorModalityReload.Catalog!, authoredActiveSensor);
			Assert(passiveSensorSources.HasFlag(TacticalTrackSource.ElectroOptical)
				&& !passiveSensorSources.HasFlag(TacticalTrackSource.Radar)
				&& activeSensorSources.HasFlag(TacticalTrackSource.Radar),
				$"The reloaded modality must reach the real shared sensor pipeline; passive sources={passiveSensorSources}, authored active sources={activeSensorSources}.");
			Console.WriteLine($"UNIT-AUTHORING-SENSOR-MODALITY passiveSources={passiveSensorSources} authoredActiveSources={activeSensorSources} zeroRangeControl=disabled preserved=true");

			UnitDefinition template = session.Catalog.GetUnit("f16c");
			WeaponDefinition defaultWeapon = session.GetAuthorableWeapons().First(weapon =>
				template.CompatibleWeaponIds.Contains(weapon.Id, StringComparer.OrdinalIgnoreCase)
				&& weapon.Role != WeaponRole.Gun && session.TryGetWeaponPrice(weapon.Id, out _));
			AircraftConfig templateAircraft = template.AircraftConfig
				?? throw new InvalidOperationException("The F-16 Core template must carry AircraftConfig.");
			UnitDefinition edited = template with
			{
				Name = "F-16C Capability and Loadout Evaluation Variant",
				RadarFunctions = template.RadarFunctions | RadarFunction.MissileWarning,
				HasRwr = true,
				RwrDetectionKm = Math.Max(template.RwrDetectionKm, 80.0),
				RwrDetectableBands = [RadarBand.S, RadarBand.X],
				RwrCoverageDegrees = 360.0,
				RwrBearingResolution = RwrBearingResolution.TwelveDirections,
				RwrEmitterRecognition = RwrEmitterRecognition.Category,
				SupportsTws = true,
				CompatibleWeaponIds = template.CompatibleWeaponIds.ToArray(),
				DefaultLoadout = [new LoadoutEntry(defaultWeapon.Id, 2)],
				AircraftConfig = templateAircraft with { FuelMassKg = templateAircraft.FuelMassKg * 0.9 }
			};
			UnitDefinitionDraft draft = new("f16c", "f16c-eval", edited);
			Assert(session.GetUnitTemplates().Any(unit => unit.Id == draft.TemplateId),
				"The authoring dialog must use actual Core catalog definitions as templates.");
			long estimatePreview = session.EstimateUnitTypePlatformPrice(draft);
			Assert(session.TryBuildUnitTypeQuote(draft, out IReadOnlyList<BudgetCostLine> previewLines,
				out long previewTotal, out reason), "The draft must use Core weapon pricing for a pre-save quote: " + reason);
			Assert(estimatePreview > 0 && previewLines.Single(line => line.Kind == BudgetCostLineKind.Platform).UnitPriceUsd == estimatePreview
				&& previewLines.Single(line => line.ItemId == defaultWeapon.Id).Quantity == 2
				&& previewTotal == previewLines.Sum(line => line.LineTotalUsd),
				"The pre-save quote must include an explicit platform estimate and exact default-store prices.");

			long allocationStart = GC.GetTotalAllocatedBytes(precise: true);
			Stopwatch authoringTimer = Stopwatch.StartNew();
			bool createSucceeded = session.TryCreateUnitType(draft, out string customId, out long savedEstimate,
				out long savedDefaultDeploymentPrice, out reason);
			authoringTimer.Stop();
			long transactionAllocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocationStart;
			Console.WriteLine($"UNIT-AUTHORING-TRANSACTION sample=1 elapsedMs={authoringTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={transactionAllocatedBytes / 1048576.0:0.00} packageUnits={session.Catalog.Units.Count}");
			Assert(createSucceeded
				&& customId == "r733editor:f16c-eval" && savedEstimate == estimatePreview
				&& savedDefaultDeploymentPrice == previewTotal,
				"A confirmed capability/loadout definition must save with the same previewed Core price: " + reason);
			UnitDefinitionDraft airEnduranceUiDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int f16Index = -1;
				for (int index = 0; index < templatePicker.Items.Count; index++)
				{
					object item = templatePicker.Items[index]!;
					if (string.Equals(item.GetType().GetProperty("Id")?.GetValue(item) as string, "f16c", StringComparison.OrdinalIgnoreCase))
					{
						f16Index = index;
						break;
					}
				}
				Assert(f16Index >= 0, "The hidden authoring dialog must populate its template selector from Core.");
				templatePicker.SelectedIndex = f16Index;
				CheckBox rotorPowerModelEnabled = GetPrivateField<CheckBox>(authoringDialog, "_rotorPowerModelEnabled");
				NumericUpDown rotorDiskArea = GetPrivateField<NumericUpDown>(authoringDialog, "_rotorDiskAreaM2");
				NumericUpDown rotorShaftPower = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumRotorShaftPowerWatts");
				NumericUpDown rotorUsefulPowerFraction = GetPrivateField<NumericUpDown>(authoringDialog, "_rotorUsefulPowerFractionEstimate");
				NumericUpDown propellerShaftPower = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumShaftPowerKilowatts");
				NumericUpDown propellerEfficiency = GetPrivateField<NumericUpDown>(authoringDialog, "_propellerEfficiencyEstimate");
				NumericUpDown minimumPowerSpeed = GetPrivateField<NumericUpDown>(authoringDialog, "_minimumPowerSpeedMetersPerSecond");
				Assert(!rotorPowerModelEnabled.Enabled && !rotorDiskArea.Enabled && !rotorShaftPower.Enabled
					&& !rotorUsefulPowerFraction.Enabled && !propellerShaftPower.Enabled
					&& !propellerEfficiency.Enabled && !minimumPowerSpeed.Enabled,
					"Fixed-wing jet aircraft must not expose helicopter-rotor or turboprop-only authoring controls.");
				NumericUpDown fuelEndurance = GetPrivateField<NumericUpDown>(authoringDialog, "_fuelEnduranceMinutes");
				NumericUpDown airDefenseRange = GetPrivateField<NumericUpDown>(authoringDialog, "_airDefenseCoordinationRangeKm");
				TextBox airDefenseSystemLocalId = GetPrivateField<TextBox>(authoringDialog, "_airDefenseSystemLocalId");
				Assert(fuelEndurance.Enabled, "The shared unit form must enable Core fuel-endurance authoring for aircraft.");
				Assert(!airDefenseRange.Enabled && !airDefenseSystemLocalId.Enabled
					&& decimal.ToDouble(airDefenseRange.Value) == template.AirDefenseCoordinationRangeKm,
					"Non-air-defense templates must keep their Core coordination value intact while disabling air-defense group controls.");
				fuelEndurance.Value = 10m;
				UnitDefinitionDraft coreClampInputDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!
					.Invoke(authoringDialog, null) ?? throw new InvalidOperationException("Authoring form returned no unit draft."));
				Assert(coreClampInputDraft.EditedDefinition.FuelEnduranceMinutes == 10.0,
					"The editor must preserve the Core definition value; deployment-range clamping belongs to the Core consumer.");
				fuelEndurance.Value = 257.5m;
				NumericUpDown afterburnerFuelMultiplier = GetPrivateField<NumericUpDown>(authoringDialog, "_afterburnerFuelMultiplier");
				CheckBox maximumTakeoffMassEnabled = GetPrivateField<CheckBox>(authoringDialog, "_maximumTakeoffMassEnabled");
				NumericUpDown maximumTakeoffMass = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumTakeoffMassKg");
				CheckBox takeoffThrustEnabled = GetPrivateField<CheckBox>(authoringDialog, "_takeoffThrustEnabled");
				NumericUpDown takeoffThrust = GetPrivateField<NumericUpDown>(authoringDialog, "_takeoffThrustNewton");
				ComboBox militaryThrustCondition = GetPrivateField<ComboBox>(authoringDialog, "_militaryThrustRatingCondition");
				NumericUpDown supersonicDrag = GetPrivateField<NumericUpDown>(authoringDialog, "_supersonicDragIncrement");
				NumericUpDown liftSlope = GetPrivateField<NumericUpDown>(authoringDialog, "_liftSlopePerDegree");
				NumericUpDown trimLift = GetPrivateField<NumericUpDown>(authoringDialog, "_trimLiftCoefficient");
				NumericUpDown maximumLift = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumLiftCoefficient");
				NumericUpDown zeroLiftDrag = GetPrivateField<NumericUpDown>(authoringDialog, "_zeroLiftDragCoefficient");
				NumericUpDown inducedDrag = GetPrivateField<NumericUpDown>(authoringDialog, "_inducedDragFactor");
				NumericUpDown maximumPitchRate = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumPitchRate");
				NumericUpDown maximumRollRate = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumRollRate");
				NumericUpDown controlResponse = GetPrivateField<NumericUpDown>(authoringDialog, "_controlResponseSeconds");
				NumericUpDown maximumYawRate = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumYawRate");
				Assert(liftSlope.Enabled && trimLift.Enabled && maximumLift.Enabled && zeroLiftDrag.Enabled
					&& inducedDrag.Enabled && maximumPitchRate.Enabled && maximumRollRate.Enabled
					&& controlResponse.Enabled && maximumYawRate.Enabled
					&& afterburnerFuelMultiplier.Enabled && maximumTakeoffMassEnabled.Enabled
					&& takeoffThrustEnabled.Enabled && militaryThrustCondition.Enabled && supersonicDrag.Enabled,
					"Fixed-wing jet templates must expose their Core-consumed aerodynamic, thrust, fuel and gross-mass fields.");
				maximumTakeoffMassEnabled.Checked = true;
				maximumTakeoffMass.Value = decimal.Ceiling(Convert.ToDecimal(templateAircraft.ReferenceMassKg) + 2_000m);
				takeoffThrustEnabled.Checked = true;
				takeoffThrust.Value = Convert.ToDecimal(templateAircraft.MilitaryThrustNewton) + 5_000m;
				afterburnerFuelMultiplier.Value = 2.3m;
				militaryThrustCondition.SelectedItem = AircraftThrustRatingCondition.SeaLevelStatic;
				supersonicDrag.Value = 0.045m;
				liftSlope.Value = 0.115m;
				trimLift.Value = 0.48m;
				maximumLift.Value = 2.2m;
				zeroLiftDrag.Value = 0.05m;
				inducedDrag.Value = 0.09m;
				maximumPitchRate.Value = 36m;
				maximumRollRate.Value = 180m;
				controlResponse.Value = 0.16m;
				maximumYawRate.Value = 20m;
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "ui-binding-check";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "UI Binding Check";
				GetPrivateField<CheckBox>(authoringDialog, "_hasRwr").Checked = true;
				DataGridView weaponGrid = GetPrivateField<DataGridView>(authoringDialog, "_weapons");
				DataGridViewRow? weaponRow = weaponGrid.Rows.Cast<DataGridViewRow>()
					.FirstOrDefault(row => string.Equals(row.Tag as string, defaultWeapon.Id, StringComparison.OrdinalIgnoreCase));
				Assert(weaponRow is not null, "The hidden mount table must include the compatible Core weapon.");
				weaponRow!.Cells[0].Value = true;
				weaponRow.Cells[4].Value = 2;
				airEnduranceUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!
					.Invoke(authoringDialog, null) ?? throw new InvalidOperationException("Authoring form returned no unit draft."));
				Assert(!authoringDialog.Visible && airEnduranceUiDraft.LocalId == "ui-binding-check"
					&& airEnduranceUiDraft.EditedDefinition.Name == "UI Binding Check" && airEnduranceUiDraft.EditedDefinition.HasRwr
					&& airEnduranceUiDraft.EditedDefinition.FuelEnduranceMinutes == 257.5
					&& airEnduranceUiDraft.EditedDefinition.AircraftConfig is
						{ AfterburnerFuelMultiplier: 2.3, MaximumTakeoffMassKg: not null,
							TakeoffThrustNewton: not null, MilitaryThrustRatingCondition: AircraftThrustRatingCondition.SeaLevelStatic,
							SupersonicDragIncrementEstimate: 0.045 }
					&& airEnduranceUiDraft.EditedDefinition.AircraftConfig!.MaximumTakeoffMassKg
						== decimal.ToDouble(maximumTakeoffMass.Value)
					&& airEnduranceUiDraft.EditedDefinition.AircraftConfig.TakeoffThrustNewton
						== decimal.ToDouble(takeoffThrust.Value)
					&& airEnduranceUiDraft.EditedDefinition.AircraftConfig is { LiftSlopePerDegree: 0.115, TrimLiftCoefficient: 0.48,
						MaximumLiftCoefficient: 2.2, ZeroLiftDragCoefficient: 0.05, InducedDragFactor: 0.09,
						MaximumPitchRateDegreesPerSecond: 36.0, MaximumRollRateDegreesPerSecond: 180.0,
						ControlResponseSeconds: 0.16, MaximumYawRateDegreesPerSecond: 20.0 }
					&& airEnduranceUiDraft.EditedDefinition.AircraftConfig!.MaximumShaftPowerWatts
						== templateAircraft.MaximumShaftPowerWatts
					&& airEnduranceUiDraft.EditedDefinition.AircraftConfig.PropellerEfficiencyEstimate
						== templateAircraft.PropellerEfficiencyEstimate
					&& airEnduranceUiDraft.EditedDefinition.AircraftConfig.MinimumPowerSpeedMetersPerSecond
						== templateAircraft.MinimumPowerSpeedMetersPerSecond
					&& !GetPrivateField<ComboBox>(authoringDialog, "_sonarMode").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_submergedDepthKm").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_maximumCargoMassKg").Enabled
					&& !GetPrivateField<TextBox>(authoringDialog, "_maximumCargoMassDataStatus").Enabled
					&& !GetPrivateField<TextBox>(authoringDialog, "_maximumCargoMassSourceUrl").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_resupplyTimeMultiplier").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_maintenanceRadiusKm").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_maintenanceRateHitPointsPerMinute").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_communicationRelayRangeKm").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_dataLinkJammingResistanceBonus").Enabled
					&& airEnduranceUiDraft.EditedDefinition.MaximumCargoMassKg == template.MaximumCargoMassKg
					&& airEnduranceUiDraft.EditedDefinition.MaximumCargoMassDataStatus == template.MaximumCargoMassDataStatus
					&& airEnduranceUiDraft.EditedDefinition.MaximumCargoMassSourceUrl == template.MaximumCargoMassSourceUrl
					&& airEnduranceUiDraft.EditedDefinition.ResupplyTimeMultiplier == template.ResupplyTimeMultiplier
					&& airEnduranceUiDraft.EditedDefinition.MaintenanceRadiusKm == template.MaintenanceRadiusKm
					&& airEnduranceUiDraft.EditedDefinition.MaintenanceRateHitPointsPerMinute == template.MaintenanceRateHitPointsPerMinute
					&& airEnduranceUiDraft.EditedDefinition.CommunicationRelayRangeKm == template.CommunicationRelayRangeKm
					&& airEnduranceUiDraft.EditedDefinition.DataLinkJammingResistanceBonus == template.DataLinkJammingResistanceBonus
					&& airEnduranceUiDraft.EditedDefinition.AirDefenseCoordinationRangeKm == template.AirDefenseCoordinationRangeKm
					&& airEnduranceUiDraft.EditedDefinition.SonarMode == template.SonarMode
					&& airEnduranceUiDraft.EditedDefinition.ActiveSonarDetectionKm == template.ActiveSonarDetectionKm
					&& airEnduranceUiDraft.EditedDefinition.PassiveSonarDetectionKm == template.PassiveSonarDetectionKm
					&& airEnduranceUiDraft.EditedDefinition.HullNumberPrefix == template.HullNumberPrefix
					&& airEnduranceUiDraft.EditedDefinition.SubmergedDepthKm == template.SubmergedDepthKm
					&& airEnduranceUiDraft.EditedDefinition.CompatibleWeaponIds.Contains(defaultWeapon.Id, StringComparer.OrdinalIgnoreCase)
					&& airEnduranceUiDraft.EditedDefinition.DefaultLoadout.Single(entry => entry.WeaponId == defaultWeapon.Id).Count == 2,
					"The non-visible form controls must produce the intended Core draft without opening a window.");
			}
			airEnduranceUiDraft = airEnduranceUiDraft with
			{
				EditedDefinition = airEnduranceUiDraft.EditedDefinition with
				{
					AircraftConfig = airEnduranceUiDraft.EditedDefinition.AircraftConfig! with
					{
						DataStatus = "Published",
						ReferenceSourceUrl = "https://example.invalid/template-envelope-test",
						ReferenceConditions = "Synthetic provenance used only to verify invalidation.",
						PublicSpeedEnvelope =
						[
							new AircraftSpeedEnvelopePoint(0.0, 900.0, null, "synthetic sea-level point"),
							new AircraftSpeedEnvelopePoint(10.0, 1_500.0, null, "synthetic altitude point")
						]
					}
				}
			};
			Assert(session.TryCreateUnitType(airEnduranceUiDraft, out string airEnduranceCustomId,
				out _, out _, out reason),
				"The Core package transaction must save the authored aircraft endurance: " + reason);

			UnitDefinitionDraft helicopterEnduranceUiDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int helicopterIndex = FindTemplateIndex(templatePicker, "ka31");
				Assert(helicopterIndex >= 0, "The Core-backed authoring selector must expose the Ka-31 helicopter template.");
				templatePicker.SelectedIndex = helicopterIndex;
				NumericUpDown fuelEndurance = GetPrivateField<NumericUpDown>(authoringDialog, "_fuelEnduranceMinutes");
				CheckBox rotorPowerModelEnabled = GetPrivateField<CheckBox>(authoringDialog, "_rotorPowerModelEnabled");
				NumericUpDown rotorDiskArea = GetPrivateField<NumericUpDown>(authoringDialog, "_rotorDiskAreaM2");
				NumericUpDown rotorShaftPower = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumRotorShaftPowerWatts");
				NumericUpDown rotorUsefulPowerFraction = GetPrivateField<NumericUpDown>(authoringDialog, "_rotorUsefulPowerFractionEstimate");
				Assert(fuelEndurance.Enabled && fuelEndurance.Value == 150m,
					"The helicopter form must load its existing explicit Core endurance value.");
				Assert(rotorPowerModelEnabled.Enabled && rotorPowerModelEnabled.Checked
					&& rotorDiskArea.Enabled && rotorShaftPower.Enabled && rotorUsefulPowerFraction.Enabled
					&& rotorDiskArea.Value > 0m && rotorShaftPower.Value > 0m && rotorUsefulPowerFraction.Value >= 0.2m,
					"A source-profiled helicopter must load its existing rotor-power model into editable Core-backed controls.");
				Assert(!GetPrivateField<NumericUpDown>(authoringDialog, "_maximumShaftPowerKilowatts").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_propellerEfficiencyEstimate").Enabled
					&& !GetPrivateField<NumericUpDown>(authoringDialog, "_minimumPowerSpeedMetersPerSecond").Enabled,
					"Helicopters must use their separate rotor-power model rather than fixed-wing turboprop controls.");
				fuelEndurance.Value = 0m;
				rotorPowerModelEnabled.Checked = false;
				UnitDefinitionDraft rotorModelDisabledDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("Authoring form returned no rotor-disabled draft."));
				Assert(rotorModelDisabledDraft.EditedDefinition.AircraftConfig is
					{ RotorDiskAreaM2: 0.0, MaximumRotorShaftPowerWatts: 0.0, RotorUsefulPowerFractionEstimate: 0.0 },
					"Disabling the optional helicopter model must remove the complete three-field Core rotor-power profile.");
				rotorPowerModelEnabled.Checked = true;
				rotorDiskArea.Value = 180.25m;
				rotorShaftPower.Value = 1_200_000m;
				rotorUsefulPowerFraction.Value = 0.55m;
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "helicopter-core-default";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Helicopter Rotor Power Variant";
				helicopterEnduranceUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!
					.Invoke(authoringDialog, null) ?? throw new InvalidOperationException("Authoring form returned no helicopter draft."));
				Assert(!authoringDialog.Visible && helicopterEnduranceUiDraft.EditedDefinition.Kind == UnitKind.Helicopter
					&& helicopterEnduranceUiDraft.EditedDefinition.FuelEnduranceMinutes == 0.0
					&& helicopterEnduranceUiDraft.EditedDefinition.AircraftConfig is
						{ RotorDiskAreaM2: 180.25, MaximumRotorShaftPowerWatts: 1_200_000.0, RotorUsefulPowerFractionEstimate: 0.55 },
					"The hidden form must preserve the helicopter's Core-default endurance sentinel and exact authored rotor-power values.");
			}
			Assert(session.TryCreateUnitType(helicopterEnduranceUiDraft, out string helicopterEnduranceCustomId,
				out _, out _, out reason),
				"The Core package transaction must save the helicopter's Core-default endurance selection: " + reason);

			UnitDefinitionDraft turbopropUiDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int turbopropIndex = FindTemplateIndex(templatePicker, "mq9a");
				Assert(turbopropIndex >= 0, "The Core-backed authoring selector must expose the MQ-9 turboprop template.");
				templatePicker.SelectedIndex = turbopropIndex;
				UnitDefinition turbopropTemplate = session.Catalog.GetUnit("mq9a");
				AircraftConfig turbopropTemplateConfig = turbopropTemplate.AircraftConfig
					?? throw new InvalidOperationException("The MQ-9 Core template must carry AircraftConfig.");
				NumericUpDown shaftPower = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumShaftPowerKilowatts");
				NumericUpDown propellerEfficiency = GetPrivateField<NumericUpDown>(authoringDialog, "_propellerEfficiencyEstimate");
				NumericUpDown minimumPowerSpeed = GetPrivateField<NumericUpDown>(authoringDialog, "_minimumPowerSpeedMetersPerSecond");
				Assert(turbopropTemplate.Kind == UnitKind.Aircraft
					&& turbopropTemplateConfig.PropulsionKind == AircraftPropulsionKind.Turboprop
					&& shaftPower.Enabled && propellerEfficiency.Enabled && minimumPowerSpeed.Enabled
					&& Math.Abs(decimal.ToDouble(shaftPower.Value) * 1000.0 - turbopropTemplateConfig.MaximumShaftPowerWatts) < 0.001
					&& decimal.ToDouble(propellerEfficiency.Value) == turbopropTemplateConfig.PropellerEfficiencyEstimate
					&& decimal.ToDouble(minimumPowerSpeed.Value) == turbopropTemplateConfig.MinimumPowerSpeedMetersPerSecond,
					"Fixed-wing Core turboprop templates must load their exact shaft-power model into enabled authoring controls.");
				shaftPower.Value = 950m;
				propellerEfficiency.Value = 0.86m;
				minimumPowerSpeed.Value = 55m;
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "mq9a-propeller-check";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "MQ-9 Turboprop Performance Check";
				turbopropUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("Authoring form returned no turboprop draft."));
				Assert(!authoringDialog.Visible
					&& turbopropUiDraft.EditedDefinition.AircraftConfig is
						{ PropulsionKind: AircraftPropulsionKind.Turboprop,
							MaximumShaftPowerWatts: 950_000.0, PropellerEfficiencyEstimate: 0.86,
							MinimumPowerSpeedMetersPerSecond: 55.0 },
					"The hidden authoring form must write all fixed-wing turboprop values to the existing Core AircraftConfig.");
			}
		turbopropUiDraft = turbopropUiDraft with
		{
			EditedDefinition = turbopropUiDraft.EditedDefinition with
			{
				AircraftConfig = turbopropUiDraft.EditedDefinition.AircraftConfig! with
				{
					DataStatus = "Published",
					ReferenceSourceUrl = "https://example.invalid/turboprop-envelope-test",
					ReferenceConditions = "Synthetic provenance used only to verify turboprop field invalidation.",
					PublicSpeedEnvelope =
					[
						new AircraftSpeedEnvelopePoint(0.0, 360.0, null, "synthetic turboprop sea-level point"),
						new AircraftSpeedEnvelopePoint(8.0, null, 1.0, "synthetic turboprop altitude point")
					]
				}
			}
		};
		Assert(session.TryCreateUnitType(turbopropUiDraft, out string turbopropCustomId, out _, out _, out reason),
			"Core must validate and persist the author-edited turboprop profile: " + reason);

		UnitDefinitionDraft jetToTurbopropDraft;
		string jetToTurbopropCustomId;
		UnitDefinition jetTemplateWithEngineProfile = session.GetUnitTemplates().First(unit =>
			unit.Kind == UnitKind.Aircraft
			&& unit.AircraftConfig is
			{
				PropulsionKind: AircraftPropulsionKind.Jet,
				EngineMaximumAfterburningThrustProfile: not null
			});
		using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
		{
			authoringDialog.CreateControl();
			ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
			int jetTemplateIndex = FindTemplateIndex(templatePicker, jetTemplateWithEngineProfile.Id);
			Assert(jetTemplateIndex >= 0, "The authoring selector must expose a fixed-wing jet template with a Core engine profile.");
			templatePicker.SelectedIndex = jetTemplateIndex;
			ComboBox propulsionPicker = GetPrivateField<ComboBox>(authoringDialog, "_aircraftPropulsionKind");
			NumericUpDown shaftPower = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumShaftPowerKilowatts");
			NumericUpDown propellerEfficiency = GetPrivateField<NumericUpDown>(authoringDialog, "_propellerEfficiencyEstimate");
			NumericUpDown minimumPowerSpeed = GetPrivateField<NumericUpDown>(authoringDialog, "_minimumPowerSpeedMetersPerSecond");
			CheckBox jetThrustProfile = GetPrivateField<CheckBox>(authoringDialog, "_engineThrustProfileEnabled");
			CheckBox jetFuelProfile = GetPrivateField<CheckBox>(authoringDialog, "_engineFuelFlowProfileEnabled");
			Assert(propulsionPicker.Enabled && propulsionPicker.SelectedItem is AircraftPropulsionKind.Jet
				&& !shaftPower.Enabled && !propellerEfficiency.Enabled && !minimumPowerSpeed.Enabled
				&& jetThrustProfile.Enabled,
				"A fixed-wing jet template must expose its current propulsion type, disable propeller inputs, and keep jet-profile authoring available.");
			propulsionPicker.SelectedItem = AircraftPropulsionKind.Turboprop;
			Assert(shaftPower.Enabled && propellerEfficiency.Enabled && minimumPowerSpeed.Enabled
				&& !jetThrustProfile.Enabled && !jetFuelProfile.Enabled,
				"Selecting turboprop must activate Core shaft-power inputs and disable incompatible jet engine-profile inputs.");
			shaftPower.Value = 2_400m;
			propellerEfficiency.Value = 0.84m;
			minimumPowerSpeed.Value = 55m;
			GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "authored-propulsion-turboprop";
			GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Authored Turboprop Propulsion Variant";
			jetToTurbopropDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
				.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
				?? throw new InvalidOperationException("Authoring form returned no jet-to-turboprop draft."));
			AircraftConfig convertedConfig = jetToTurbopropDraft.EditedDefinition.AircraftConfig
				?? throw new InvalidOperationException("The converted fixed-wing draft must retain AircraftConfig.");
			Assert(convertedConfig.PropulsionKind == AircraftPropulsionKind.Turboprop
				&& convertedConfig.MaximumShaftPowerWatts == 2_400_000.0
				&& convertedConfig.PropellerEfficiencyEstimate == 0.84
				&& convertedConfig.MinimumPowerSpeedMetersPerSecond == 55.0
				&& convertedConfig.EngineMaximumAfterburningThrustProfile is null
				&& convertedConfig.EngineFuelFlowProfile is null
				&& convertedConfig.TakeoffThrustNewton is null,
				"Switching a jet template to turboprop must write the selected Core model and remove incompatible jet-only values from the same AircraftConfig.");
		}
		Assert(session.TryCreateUnitType(jetToTurbopropDraft, out jetToTurbopropCustomId, out _, out _, out reason),
			"Core must validate and persist a jet-template-derived turboprop variant: " + reason);
		AircraftConfig savedConvertedTurboprop = session.Catalog.GetUnit(jetToTurbopropCustomId).AircraftConfig
			?? throw new InvalidOperationException("The saved converted turboprop must keep AircraftConfig.");
		Assert(savedConvertedTurboprop.PropulsionKind == AircraftPropulsionKind.Turboprop
			&& savedConvertedTurboprop.MaximumShaftPowerWatts == 2_400_000.0
			&& savedConvertedTurboprop.DataStatus == "Estimated"
			&& savedConvertedTurboprop.ReferenceSourceUrl.Length == 0
			&& savedConvertedTurboprop.EngineMaximumAfterburningThrustProfile is null
			&& savedConvertedTurboprop.EngineFuelFlowProfile is null,
			"Changing only propulsion type must invalidate inherited aggregate calibration provenance and discard jet-only profiles in the committed Core definition.");

		UnitDefinitionDraft turbopropToJetDraft;
		string turbopropToJetCustomId;
		using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
		{
			authoringDialog.CreateControl();
			ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
			int turbopropIndex = FindTemplateIndex(templatePicker, "mq9a");
			Assert(turbopropIndex >= 0, "The Core-backed selector must expose the MQ-9 turboprop template for switching back to jet.");
			templatePicker.SelectedIndex = turbopropIndex;
			ComboBox propulsionPicker = GetPrivateField<ComboBox>(authoringDialog, "_aircraftPropulsionKind");
			NumericUpDown shaftPower = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumShaftPowerKilowatts");
			NumericUpDown propellerEfficiency = GetPrivateField<NumericUpDown>(authoringDialog, "_propellerEfficiencyEstimate");
			NumericUpDown minimumPowerSpeed = GetPrivateField<NumericUpDown>(authoringDialog, "_minimumPowerSpeedMetersPerSecond");
			Assert(propulsionPicker.SelectedItem is AircraftPropulsionKind.Turboprop
				&& shaftPower.Enabled && propellerEfficiency.Enabled && minimumPowerSpeed.Enabled,
				"An existing turboprop template must select and enable its original shaft-power model.");
			propulsionPicker.SelectedItem = AircraftPropulsionKind.Jet;
			Assert(!shaftPower.Enabled && !propellerEfficiency.Enabled && !minimumPowerSpeed.Enabled
				&& GetPrivateField<CheckBox>(authoringDialog, "_engineThrustProfileEnabled").Enabled,
				"Selecting jet must disable propeller inputs and enable the jet profile controls.");
			GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "authored-propulsion-jet";
			GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Authored Jet Propulsion Variant";
			turbopropToJetDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
				.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
				?? throw new InvalidOperationException("Authoring form returned no turboprop-to-jet draft."));
			AircraftConfig convertedConfig = turbopropToJetDraft.EditedDefinition.AircraftConfig
				?? throw new InvalidOperationException("The switched fixed-wing draft must retain AircraftConfig.");
			Assert(convertedConfig.PropulsionKind == AircraftPropulsionKind.Jet
				&& convertedConfig.MaximumShaftPowerWatts == 0.0
				&& convertedConfig.EngineMaximumAfterburningThrustProfile is null
				&& convertedConfig.EngineFuelFlowProfile is null,
				"Switching a turboprop template to jet must clear the now-incompatible shaft-power value and preserve jet-profile validation requirements.");
		}
		Assert(session.TryCreateUnitType(turbopropToJetDraft, out turbopropToJetCustomId, out _, out _, out reason),
			"Core must validate and persist a turboprop-template-derived jet variant: " + reason);

		UnitDefinitionDraft speedEnvelopeUiDraft;
		using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
		{
			authoringDialog.CreateControl();
			ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
			int su35Index = FindTemplateIndex(templatePicker, "su35s");
			Assert(su35Index >= 0, "The Core authoring selector must expose the source-backed Su-35S speed-envelope template.");
			templatePicker.SelectedIndex = su35Index;
			DataGridView envelopeGrid = GetPrivateField<DataGridView>(authoringDialog, "_publicSpeedEnvelope");
			Assert(envelopeGrid.Enabled && envelopeGrid.Rows.Count == 2,
				"The aircraft editor must load the template's two existing source-conditioned points into the editable grid.");
			envelopeGrid.Rows[0].Cells["AltitudeKm"].Value = 0.25;
			envelopeGrid.Rows[0].Cells["MaximumTrueAirspeedKph"].Value = 1_000.0;
			envelopeGrid.Rows[0].Cells["MaximumMach"].Value = null;
			envelopeGrid.Rows[0].Cells["Conditions"].Value = "Synthetic R779 regression point only; not an aircraft performance claim.";
			envelopeGrid.Rows[1].Cells["AltitudeKm"].Value = 10.5;
			envelopeGrid.Rows[1].Cells["MaximumTrueAirspeedKph"].Value = null;
			envelopeGrid.Rows[1].Cells["MaximumMach"].Value = 1.6;
			envelopeGrid.Rows[1].Cells["Conditions"].Value = "Synthetic R779 regression point only; Mach conversion uses Core ISA at this altitude.";
			NumericUpDown liftSlope = GetPrivateField<NumericUpDown>(authoringDialog, "_liftSlopePerDegree");
			liftSlope.Value += 0.001m;
			GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "su35-envelope-authoring-check";
			GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Su-35S Speed Envelope Authoring Check";
			speedEnvelopeUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
				.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
				?? throw new InvalidOperationException("Authoring form returned no public speed-envelope draft."));
			AircraftConfig authoredConfig = speedEnvelopeUiDraft.EditedDefinition.AircraftConfig
				?? throw new InvalidOperationException("The speed-envelope authoring form must keep the existing Core AircraftConfig.");
			Assert(!authoringDialog.Visible
				&& authoredConfig.PublicSpeedEnvelope.Count == 2
				&& authoredConfig.PublicSpeedEnvelope[0] == new AircraftSpeedEnvelopePoint(0.25, 1_000.0, null,
					"Synthetic R779 regression point only; not an aircraft performance claim.")
				&& authoredConfig.PublicSpeedEnvelope[1] == new AircraftSpeedEnvelopePoint(10.5, null, 1.6,
					"Synthetic R779 regression point only; Mach conversion uses Core ISA at this altitude."),
				"The hidden authoring form must write both TAS and Mach rows plus their distinct source/condition text into the existing Core model.");
		}
		Assert(session.TryCreateUnitType(speedEnvelopeUiDraft, out string speedEnvelopeCustomId, out _, out _, out reason),
			"Core must validate and save the authored public speed envelope through the actual package transaction: " + reason);
		ModCatalogLoadResult speedEnvelopeReload = ModPackageLoader.Load(root, ["r733editor"]);
		Assert(speedEnvelopeReload.Succeeded && speedEnvelopeReload.Catalog!.TryGetUnit(speedEnvelopeCustomId, out _),
			"The authored aircraft speed envelope must survive a fresh Core package reload.");
		UnitDefinition speedEnvelopeUnit = speedEnvelopeReload.Catalog!.GetUnit(speedEnvelopeCustomId);
		AircraftConfig reloadedSpeedEnvelope = speedEnvelopeUnit.AircraftConfig
			?? throw new InvalidOperationException("The reloaded speed-envelope package unit has no Core AircraftConfig.");
		double lowEnvelopeSpeed = SimulationWorld.GetMaximumTrueAirspeedKph(speedEnvelopeUnit, 0.25);
		double highEnvelopeSpeed = SimulationWorld.GetMaximumTrueAirspeedKph(speedEnvelopeUnit, 10.5);
		double midEnvelopeSpeed = SimulationWorld.GetMaximumTrueAirspeedKph(speedEnvelopeUnit, 5.375);
		double expectedMidEnvelopeSpeed = lowEnvelopeSpeed + ((highEnvelopeSpeed - lowEnvelopeSpeed) * 0.5);
		Assert(reloadedSpeedEnvelope.DataStatus == "Estimated"
			&& reloadedSpeedEnvelope.ReferenceSourceUrl.Length == 0
			&& reloadedSpeedEnvelope.ReferenceConditions.Contains("包线数据点单独保留", StringComparison.Ordinal)
			&& reloadedSpeedEnvelope.PublicSpeedEnvelope.Count == 2
			&& lowEnvelopeSpeed == 1_000.0
			&& Math.Abs(midEnvelopeSpeed - expectedMidEnvelopeSpeed) < 1e-9
			&& SimulationWorld.GetMaximumTrueAirspeedKph(speedEnvelopeUnit, 0.0) == lowEnvelopeSpeed
			&& SimulationWorld.GetMaximumTrueAirspeedKph(speedEnvelopeUnit, 30.0) == highEnvelopeSpeed
			&& highEnvelopeSpeed > lowEnvelopeSpeed,
			"Core reload must keep point-level source ownership, convert Mach at source altitude, interpolate continuously, and hold endpoints outside the authored interval.");
		Console.WriteLine($"UNIT-AUTHORING-SPEED-ENVELOPE points={reloadedSpeedEnvelope.PublicSpeedEnvelope.Count} lowKph={lowEnvelopeSpeed:0.###} midpointKph={midEnvelopeSpeed:0.###} highKph={highEnvelopeSpeed:0.###} pointSources=preserved inheritedTemplate=cleared invalidCoreCases=4 platformScope=aircraft+helicopter");

		UnitDefinition su35Template = session.Catalog.GetUnit("su35s");
		AircraftConfig su35TemplateConfig = su35Template.AircraftConfig
			?? throw new InvalidOperationException("The source-backed Su-35S template must retain its Core AircraftConfig.");
		UnitDefinitionDraft inheritedEnvelopeDraft = new("su35s", "su35-inherited-envelope-cleared-check",
			su35Template with
			{
				Name = "Su-35S Inherited Envelope Invalidation Check",
				MaxSpeedKph = su35Template.MaxSpeedKph + 1.0
			});
		Assert(session.TryCreateUnitType(inheritedEnvelopeDraft, out string inheritedEnvelopeId, out _, out _, out reason),
			"Core must accept a derived unit whose other speed-performance field changed: " + reason);
		AircraftConfig invalidatedTemplateEnvelope = session.Catalog.GetUnit(inheritedEnvelopeId).AircraftConfig
			?? throw new InvalidOperationException("The derived Su-35S must retain AircraftConfig after provenance invalidation.");
		Assert(invalidatedTemplateEnvelope.DataStatus == "Estimated"
			&& invalidatedTemplateEnvelope.ReferenceSourceUrl.Length == 0
			&& invalidatedTemplateEnvelope.PublicSpeedEnvelope.Count == 0,
			"Changing another speed-performance field without editing the envelope must clear inherited template points and aggregate source claims.");
		using (UnitDefinitionAuthoringDialog applicabilityDialog = new(session))
		{
			applicabilityDialog.CreateControl();
			ComboBox templatePicker = GetPrivateField<ComboBox>(applicabilityDialog, "_template");
			DataGridView envelopeGrid = GetPrivateField<DataGridView>(applicabilityDialog, "_publicSpeedEnvelope");
			UnitDefinition helicopterTemplate = session.GetUnitTemplates().First(unit => unit.Kind == UnitKind.Helicopter);
			int helicopterIndex = FindTemplateIndex(templatePicker, helicopterTemplate.Id);
			Assert(helicopterIndex >= 0, "The Core authoring selector must expose a helicopter template for speed-envelope applicability.");
			templatePicker.SelectedIndex = helicopterIndex;
			Assert(envelopeGrid.Enabled, "Helicopter AircraftConfig speed envelopes must use the same existing authoring control.");
			int su35Index = FindTemplateIndex(templatePicker, "su35s");
			templatePicker.SelectedIndex = su35Index;
			typeof(UnitDefinitionAuthoringDialog).GetMethod("AddPublicSpeedEnvelopePoint", BindingFlags.Instance | BindingFlags.NonPublic)!
				.Invoke(applicabilityDialog, null);
			Assert(envelopeGrid.Rows.Count == 3, "The speed-envelope editor must add a blank author row without inventing a value.");
			envelopeGrid.Rows[2].Selected = true;
			typeof(UnitDefinitionAuthoringDialog).GetMethod("RemoveSelectedPublicSpeedEnvelopePoints", BindingFlags.Instance | BindingFlags.NonPublic)!
				.Invoke(applicabilityDialog, null);
			Assert(envelopeGrid.Rows.Count == 2, "The speed-envelope editor must remove only the selected author row.");
			UnitDefinition nonAircraftTemplate = session.GetUnitTemplates().First(unit => unit.AircraftConfig is null);
			int nonAircraftIndex = FindTemplateIndex(templatePicker, nonAircraftTemplate.Id);
			Assert(nonAircraftIndex >= 0, "The Core authoring selector must retain at least one non-aircraft template.");
			templatePicker.SelectedIndex = nonAircraftIndex;
			Assert(!envelopeGrid.Enabled,
				"Speed-envelope authoring must remain disabled for definitions without the shared Core AircraftConfig.");
		}

		UnitDefinitionDraft InvalidSpeedEnvelopeDraft(string localId, AircraftSpeedEnvelopePoint[] points)
		{
			AircraftConfig draftConfig = speedEnvelopeUiDraft.EditedDefinition.AircraftConfig!
				with { PublicSpeedEnvelope = Array.AsReadOnly(points) };
			return speedEnvelopeUiDraft with
			{
				LocalId = localId,
				EditedDefinition = speedEnvelopeUiDraft.EditedDefinition with
				{
					Name = "Invalid Speed Envelope " + localId,
					AircraftConfig = draftConfig
				}
			};
		}
		AssertRejectedDraft(session, InvalidSpeedEnvelopeDraft("envelope-one-point-rejected",
			[new AircraftSpeedEnvelopePoint(1.0, 700.0, null, "synthetic test-only source")]),
			"Core must reject a non-empty speed envelope with fewer than two points.");
		AssertRejectedDraft(session, InvalidSpeedEnvelopeDraft("envelope-order-rejected",
			[
				new AircraftSpeedEnvelopePoint(2.0, 700.0, null, "synthetic test-only source"),
				new AircraftSpeedEnvelopePoint(1.0, 800.0, null, "synthetic test-only source")
			]), "Core must reject altitude points that are not strictly increasing.");
		AssertRejectedDraft(session, InvalidSpeedEnvelopeDraft("envelope-ambiguous-rejected",
			[
				new AircraftSpeedEnvelopePoint(1.0, 700.0, 1.2, "synthetic test-only source"),
				new AircraftSpeedEnvelopePoint(2.0, null, 1.3, "synthetic test-only source")
			]), "Core must reject points that provide both TAS and Mach instead of exactly one.");
		AssertRejectedDraft(session, InvalidSpeedEnvelopeDraft("envelope-source-rejected",
			[
				new AircraftSpeedEnvelopePoint(1.0, 700.0, null, string.Empty),
				new AircraftSpeedEnvelopePoint(2.0, null, 1.3, "synthetic test-only source")
			]), "Core must reject a public speed point with missing source/condition text.");

			UnitDefinitionDraft maritimeUiDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int submarineIndex = FindTemplateIndex(templatePicker, "virginia_ssn");
				Assert(submarineIndex >= 0, "The Core-backed authoring selector must expose the Virginia submarine template.");
				templatePicker.SelectedIndex = submarineIndex;
				ComboBox sonarMode = GetPrivateField<ComboBox>(authoringDialog, "_sonarMode");
				NumericUpDown activeSonarRange = GetPrivateField<NumericUpDown>(authoringDialog, "_activeSonarDetectionKm");
				NumericUpDown passiveSonarRange = GetPrivateField<NumericUpDown>(authoringDialog, "_passiveSonarDetectionKm");
				NumericUpDown sonarSignature = GetPrivateField<NumericUpDown>(authoringDialog, "_sonarSignatureScale");
				TextBox hullPrefix = GetPrivateField<TextBox>(authoringDialog, "_hullNumberPrefix");
				NumericUpDown hullNumberStart = GetPrivateField<NumericUpDown>(authoringDialog, "_hullNumberStart");
				NumericUpDown submergedDepth = GetPrivateField<NumericUpDown>(authoringDialog, "_submergedDepthKm");
				NumericUpDown fuelEndurance = GetPrivateField<NumericUpDown>(authoringDialog, "_fuelEnduranceMinutes");
				bool aerodynamicControlsDisabled = new[]
				{
					"_liftSlopePerDegree", "_trimLiftCoefficient", "_maximumLiftCoefficient", "_zeroLiftDragCoefficient",
					"_inducedDragFactor", "_maximumPitchRate", "_maximumRollRate", "_controlResponseSeconds", "_maximumYawRate",
					"_afterburnerFuelMultiplier", "_maximumTakeoffMassKg", "_takeoffThrustNewton", "_supersonicDragIncrement",
					"_maximumShaftPowerKilowatts", "_propellerEfficiencyEstimate", "_minimumPowerSpeedMetersPerSecond"
				}.All(fieldName => !GetPrivateField<NumericUpDown>(authoringDialog, fieldName).Enabled);
				Assert(sonarMode.Enabled && activeSonarRange.Enabled && hullPrefix.Enabled && submergedDepth.Enabled,
					"Selecting a submarine must enable its existing Core sonar, hull identity, and depth controls.");
				Assert(!fuelEndurance.Enabled && aerodynamicControlsDisabled
					&& !GetPrivateField<CheckBox>(authoringDialog, "_maximumTakeoffMassEnabled").Enabled
					&& !GetPrivateField<CheckBox>(authoringDialog, "_takeoffThrustEnabled").Enabled
					&& !GetPrivateField<ComboBox>(authoringDialog, "_militaryThrustRatingCondition").Enabled,
					"Fuel endurance and aircraft aerodynamic/response fields must remain disabled for a submarine template.");
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "maritime-sensor-check";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Maritime Sensor Check";
				sonarMode.SelectedItem = SonarMode.TowedArray;
				activeSonarRange.Value = 49.25m;
				passiveSonarRange.Value = 103.25m;
				sonarSignature.Value = 0.77m;
				hullPrefix.Text = "LAB-";
				hullNumberStart.Value = 901m;
				submergedDepth.Value = 0.18m;
				maritimeUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!
					.Invoke(authoringDialog, null) ?? throw new InvalidOperationException("Authoring form returned no maritime draft."));
				Assert(!authoringDialog.Visible && maritimeUiDraft.EditedDefinition.Kind == UnitKind.Submarine
					&& maritimeUiDraft.EditedDefinition.SonarMode == SonarMode.TowedArray
					&& maritimeUiDraft.EditedDefinition.ActiveSonarDetectionKm == 49.25
					&& maritimeUiDraft.EditedDefinition.PassiveSonarDetectionKm == 103.25
					&& maritimeUiDraft.EditedDefinition.SonarSignatureScale == 0.77
					&& maritimeUiDraft.EditedDefinition.HullNumberPrefix == "LAB-"
					&& maritimeUiDraft.EditedDefinition.HullNumberStart == 901
					&& maritimeUiDraft.EditedDefinition.SubmergedDepthKm == 0.18
					&& maritimeUiDraft.EditedDefinition.FuelEnduranceMinutes == session.Catalog.GetUnit("virginia_ssn").FuelEnduranceMinutes,
					"The hidden maritime editor form must produce the exact typed Core unit fields without opening a window.");
			}
			Assert(session.TryCreateUnitType(maritimeUiDraft, out string maritimeCustomId, out _, out _, out reason),
				"The edited maritime type must pass the same Core package/deployment validation and save transaction: " + reason);
			Assert(session.Catalog.TryGetUnit(maritimeCustomId, out UnitDefinition authoredMaritimeUnit)
				&& authoredMaritimeUnit.SonarMode == SonarMode.TowedArray
				&& authoredMaritimeUnit.ActiveSonarDetectionKm == 49.25
				&& authoredMaritimeUnit.PassiveSonarDetectionKm == 103.25
				&& authoredMaritimeUnit.SonarSignatureScale == 0.77
				&& authoredMaritimeUnit.HullNumberPrefix == "LAB-"
				&& authoredMaritimeUnit.HullNumberStart == 901
				&& authoredMaritimeUnit.SubmergedDepthKm == 0.18,
				"The package's production Core catalog must contain every authored sonar and hull field.");

			UnitDefinitionDraft logisticsUiDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int logisticsIndex = FindTemplateIndex(templatePicker, "m1075_pls");
				Assert(logisticsIndex >= 0, "The Core-backed authoring selector must expose the M1075 logistics template.");
				templatePicker.SelectedIndex = logisticsIndex;

				NumericUpDown cargoMass = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumCargoMassKg");
				TextBox cargoStatus = GetPrivateField<TextBox>(authoringDialog, "_maximumCargoMassDataStatus");
				TextBox cargoSource = GetPrivateField<TextBox>(authoringDialog, "_maximumCargoMassSourceUrl");
				NumericUpDown resupplyMultiplier = GetPrivateField<NumericUpDown>(authoringDialog, "_resupplyTimeMultiplier");
				NumericUpDown maintenanceRadius = GetPrivateField<NumericUpDown>(authoringDialog, "_maintenanceRadiusKm");
				NumericUpDown maintenanceRate = GetPrivateField<NumericUpDown>(authoringDialog, "_maintenanceRateHitPointsPerMinute");
				Assert(cargoMass.Enabled && cargoStatus.Enabled && cargoSource.Enabled
				&& resupplyMultiplier.Enabled && maintenanceRadius.Enabled && maintenanceRate.Enabled
				&& cargoMass.Value == 14_969m
				&& !string.IsNullOrWhiteSpace(cargoStatus.Text)
				&& Uri.TryCreate(cargoSource.Text, UriKind.Absolute, out Uri? inheritedCargoSource)
				&& inheritedCargoSource.Scheme is "http" or "https",
				"A logistics template must expose its inherited real cargo/source and Core-consumed support fields.");

				cargoMass.Value = 14_968m;
				Assert(cargoStatus.Text.Length == 0 && cargoSource.Text.Length == 0,
					"Changing inherited cargo capacity must immediately invalidate its source/status until the author supplies new provenance.");
				cargoMass.Value = 0m;
				Assert(cargoStatus.Text.Length == 0 && cargoSource.Text.Length == 0
					&& !cargoStatus.Enabled && !cargoSource.Enabled,
					"A logistics vehicle with no cargo capacity must not accept orphaned capacity provenance.");
				cargoMass.Value = 14_969m;
				Assert(cargoStatus.Enabled && cargoSource.Enabled,
					"Positive logistics capacity must enable the required provenance controls again.");
				cargoStatus.Text = session.Catalog.GetUnit("m1075_pls").MaximumCargoMassDataStatus!;
				cargoSource.Text = session.Catalog.GetUnit("m1075_pls").MaximumCargoMassSourceUrl!;
				resupplyMultiplier.Value = 0.35m;
				maintenanceRadius.Value = 32.5m;
				maintenanceRate.Value = 11.25m;
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "logistics-support-check";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Logistics Support Check";
				logisticsUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!
					.Invoke(authoringDialog, null) ?? throw new InvalidOperationException("Authoring form returned no logistics draft."));
				Assert(!authoringDialog.Visible && logisticsUiDraft.EditedDefinition.Kind == UnitKind.LogisticsVehicle
					&& logisticsUiDraft.EditedDefinition.MaximumCargoMassKg == 14_969.0
					&& logisticsUiDraft.EditedDefinition.MaximumCargoMassDataStatus == session.Catalog.GetUnit("m1075_pls").MaximumCargoMassDataStatus
					&& logisticsUiDraft.EditedDefinition.MaximumCargoMassSourceUrl == session.Catalog.GetUnit("m1075_pls").MaximumCargoMassSourceUrl
					&& logisticsUiDraft.EditedDefinition.ResupplyTimeMultiplier == 0.35
					&& logisticsUiDraft.EditedDefinition.MaintenanceRadiusKm == 32.5
					&& logisticsUiDraft.EditedDefinition.MaintenanceRateHitPointsPerMinute == 11.25,
					"The hidden editor must carry high-precision logistics values and unchanged provenance into the shared Core draft.");
			}
			Assert(session.TryCreateUnitType(logisticsUiDraft, out string logisticsCustomId, out _, out _, out reason),
				"The Core package transaction must accept the authored logistics definition and its public cargo provenance: " + reason);
			Assert(session.Catalog.TryGetUnit(logisticsCustomId, out UnitDefinition authoredLogisticsUnit)
				&& authoredLogisticsUnit.MaximumCargoMassKg == 14_969.0
				&& authoredLogisticsUnit.MaximumCargoMassDataStatus == logisticsUiDraft.EditedDefinition.MaximumCargoMassDataStatus
				&& authoredLogisticsUnit.MaximumCargoMassSourceUrl == logisticsUiDraft.EditedDefinition.MaximumCargoMassSourceUrl
				&& authoredLogisticsUnit.ResupplyTimeMultiplier == 0.35
				&& authoredLogisticsUnit.MaintenanceRadiusKm == 32.5
				&& authoredLogisticsUnit.MaintenanceRateHitPointsPerMinute == 11.25,
				"The saved Core definition must preserve every logistics field, including cargo provenance.");
			AssertRejectedDraft(session, logisticsUiDraft with
			{
				LocalId = "unproven-cargo-change",
				EditedDefinition = logisticsUiDraft.EditedDefinition with
				{
					MaximumCargoMassKg = 14_968.0,
					MaximumCargoMassDataStatus = null,
					MaximumCargoMassSourceUrl = null
				}
			}, "Core must reject a changed positive cargo capacity without provenance and leave the package untouched.");

			UnitDefinitionDraft fixedWingCargoUiDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int c130Index = FindTemplateIndex(templatePicker, "c130j30");
				Assert(c130Index >= 0, "The Core-backed authoring selector must expose the C-130J-30 tactical airlifter template.");
				templatePicker.SelectedIndex = c130Index;

				NumericUpDown cargoMass = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumCargoMassKg");
				TextBox cargoStatus = GetPrivateField<TextBox>(authoringDialog, "_maximumCargoMassDataStatus");
				TextBox cargoSource = GetPrivateField<TextBox>(authoringDialog, "_maximumCargoMassSourceUrl");
				NumericUpDown resupplyMultiplier = GetPrivateField<NumericUpDown>(authoringDialog, "_resupplyTimeMultiplier");
				NumericUpDown maintenanceRadius = GetPrivateField<NumericUpDown>(authoringDialog, "_maintenanceRadiusKm");
				NumericUpDown maintenanceRate = GetPrivateField<NumericUpDown>(authoringDialog, "_maintenanceRateHitPointsPerMinute");

				Assert(cargoMass.Enabled && cargoStatus.Enabled && cargoSource.Enabled
					&& !resupplyMultiplier.Enabled && !maintenanceRadius.Enabled && !maintenanceRate.Enabled
					&& cargoMass.Value == 21_183m
					&& !string.IsNullOrWhiteSpace(cargoStatus.Text)
					&& Uri.TryCreate(cargoSource.Text, UriKind.Absolute, out Uri? inheritedAirCargoSource)
					&& inheritedAirCargoSource.Scheme is "http" or "https",
					"A tactical air transport template must expose its cargo capacity and provenance while keeping ground support controls disabled.");

				cargoMass.Value = 20_000m;
				Assert(cargoStatus.Text.Length == 0 && cargoSource.Text.Length == 0,
					"Changing tactical air cargo capacity must invalidate inherited provenance.");
				cargoStatus.Text = "Custom intra-theater air cargo payload";
				cargoSource.Text = "https://example.org/c130-custom-cargo.pdf";
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "c130-custom-airlift";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "C-130 Custom Airlift";
				fixedWingCargoUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!
					.Invoke(authoringDialog, null) ?? throw new InvalidOperationException("Authoring form returned no air cargo draft."));
				Assert(!authoringDialog.Visible && fixedWingCargoUiDraft.EditedDefinition.Kind == UnitKind.Aircraft
					&& fixedWingCargoUiDraft.EditedDefinition.MaximumCargoMassKg == 20_000.0
					&& fixedWingCargoUiDraft.EditedDefinition.MaximumCargoMassDataStatus == "Custom intra-theater air cargo payload"
					&& fixedWingCargoUiDraft.EditedDefinition.MaximumCargoMassSourceUrl == "https://example.org/c130-custom-cargo.pdf"
					&& fixedWingCargoUiDraft.EditedDefinition.ResupplyTimeMultiplier == session.Catalog.GetUnit("c130j30").ResupplyTimeMultiplier,
					"The hidden editor must author tactical transport aircraft cargo payload and provenance into the shared Core draft.");
			}
			Assert(session.TryCreateUnitType(fixedWingCargoUiDraft, out string airCargoCustomId, out _, out _, out reason),
				"The Core package transaction must accept the authored air transport definition: " + reason);
			Assert(session.Catalog.TryGetUnit(airCargoCustomId, out UnitDefinition authoredAirTransportUnit)
				&& authoredAirTransportUnit.MaximumCargoMassKg == 20_000.0
				&& authoredAirTransportUnit.MaximumCargoMassDataStatus == "Custom intra-theater air cargo payload"
				&& authoredAirTransportUnit.MaximumCargoMassSourceUrl == "https://example.org/c130-custom-cargo.pdf",
				"The saved Core definition must preserve authored air transport cargo fields.");

			UnitDefinitionDraft rotaryCargoUiDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int ch47Index = FindTemplateIndex(templatePicker, "ch47f");
				Assert(ch47Index >= 0, "The Core-backed authoring selector must expose the CH-47F cargo helicopter template.");
				templatePicker.SelectedIndex = ch47Index;

				NumericUpDown cargoMass = GetPrivateField<NumericUpDown>(authoringDialog, "_maximumCargoMassKg");
				TextBox cargoStatus = GetPrivateField<TextBox>(authoringDialog, "_maximumCargoMassDataStatus");
				TextBox cargoSource = GetPrivateField<TextBox>(authoringDialog, "_maximumCargoMassSourceUrl");
				NumericUpDown resupplyMultiplier = GetPrivateField<NumericUpDown>(authoringDialog, "_resupplyTimeMultiplier");
				NumericUpDown maintenanceRadius = GetPrivateField<NumericUpDown>(authoringDialog, "_maintenanceRadiusKm");
				NumericUpDown maintenanceRate = GetPrivateField<NumericUpDown>(authoringDialog, "_maintenanceRateHitPointsPerMinute");

				Assert(cargoMass.Enabled && cargoStatus.Enabled && cargoSource.Enabled
					&& !resupplyMultiplier.Enabled && !maintenanceRadius.Enabled && !maintenanceRate.Enabled
					&& cargoMass.Value == (decimal)session.Catalog.GetUnit("ch47f").MaximumCargoMassKg
					&& !string.IsNullOrWhiteSpace(cargoStatus.Text)
					&& Uri.TryCreate(cargoSource.Text, UriKind.Absolute, out Uri? inheritedHelicopterCargoSource)
					&& inheritedHelicopterCargoSource.Scheme is "http" or "https",
					"A heavy cargo helicopter template must expose its cargo capacity and provenance while keeping ground support controls disabled.");

				cargoMass.Value = 12_000m;
				Assert(cargoStatus.Text.Length == 0 && cargoSource.Text.Length == 0,
					"Changing cargo helicopter capacity must invalidate inherited provenance.");
				cargoStatus.Text = "Custom heavy lift rotary cargo payload";
				cargoSource.Text = "https://example.org/ch47f-custom-cargo.pdf";
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "ch47f-custom-airlift";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "CH-47F Custom Airlift";
				rotaryCargoUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!
					.Invoke(authoringDialog, null) ?? throw new InvalidOperationException("Authoring form returned no rotary cargo draft."));
				Assert(!authoringDialog.Visible && rotaryCargoUiDraft.EditedDefinition.Kind == UnitKind.Helicopter
					&& rotaryCargoUiDraft.EditedDefinition.MaximumCargoMassKg == 12_000.0
					&& rotaryCargoUiDraft.EditedDefinition.MaximumCargoMassDataStatus == "Custom heavy lift rotary cargo payload"
					&& rotaryCargoUiDraft.EditedDefinition.MaximumCargoMassSourceUrl == "https://example.org/ch47f-custom-cargo.pdf"
					&& rotaryCargoUiDraft.EditedDefinition.ResupplyTimeMultiplier == session.Catalog.GetUnit("ch47f").ResupplyTimeMultiplier,
					"The hidden editor must author rotary transport cargo payload and provenance into the shared Core draft.");
			}
			Assert(session.TryCreateUnitType(rotaryCargoUiDraft, out string rotaryCargoCustomId, out _, out _, out reason),
				"The Core package transaction must accept the authored rotary transport definition: " + reason);
			Assert(session.Catalog.TryGetUnit(rotaryCargoCustomId, out UnitDefinition authoredRotaryTransportUnit)
				&& authoredRotaryTransportUnit.MaximumCargoMassKg == 12_000.0
				&& authoredRotaryTransportUnit.MaximumCargoMassDataStatus == "Custom heavy lift rotary cargo payload"
				&& authoredRotaryTransportUnit.MaximumCargoMassSourceUrl == "https://example.org/ch47f-custom-cargo.pdf",
				"The saved Core definition must preserve authored rotary transport cargo fields.");

			UnitDefinitionDraft communicationsUiDraft;
			using (UnitDefinitionAuthoringDialog authoringDialog = new(session))
			{
				authoringDialog.CreateControl();
				ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
				int communicationsIndex = FindTemplateIndex(templatePicker, "m142_jnn");
				Assert(communicationsIndex >= 0, "The Core-backed authoring selector must expose the M142 JNN communications relay template.");
				templatePicker.SelectedIndex = communicationsIndex;
				NumericUpDown relayRange = GetPrivateField<NumericUpDown>(authoringDialog, "_communicationRelayRangeKm");
				NumericUpDown resistanceBonus = GetPrivateField<NumericUpDown>(authoringDialog, "_dataLinkJammingResistanceBonus");
				Assert(relayRange.Enabled && resistanceBonus.Enabled
					&& relayRange.Value == 500m && resistanceBonus.Value == 0.30m,
					"Communications vehicles must expose their inherited Core relay range and resistance bonus.");
				relayRange.Value = 17.25m;
				resistanceBonus.Value = 0.36m;
				GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "communications-relay-check";
				GetPrivateField<TextBox>(authoringDialog, "_name").Text = "Communications Relay Authoring Check";
				communicationsUiDraft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
					.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
					?? throw new InvalidOperationException("Authoring form returned no communications relay draft."));
				Assert(!authoringDialog.Visible
					&& communicationsUiDraft.EditedDefinition.CommunicationRelayRangeKm == 17.25
					&& communicationsUiDraft.EditedDefinition.DataLinkJammingResistanceBonus == 0.36,
					"The hidden authoring form must pass both communication-support values to the shared Core UnitDefinition without rounding them to display units.");
			}
			Assert(session.TryCreateUnitType(communicationsUiDraft, out string communicationsCustomId, out _, out _, out reason),
				"The Core package transaction must accept and save the communications relay capability: " + reason);

			UnitDefinitionDraft sharedAirDefenseCommandDraft = BuildAirDefenseDraft(session,
				"gibka_s_9s937_mruk", "gibka-command-shared-check", "Gibka Shared Command Authoring Check",
				"gibka-shared-check", 17.25m);
			UnitDefinitionDraft sharedAirDefenseFireUnitDraft = BuildAirDefenseDraft(session,
				"gibka_s_9a332_bmo", "gibka-fire-shared-check", "Gibka Shared Fire Unit Authoring Check",
				"gibka-shared-check", 17.25m);
			Assert(sharedAirDefenseCommandDraft.AirDefenseSystemLocalId == sharedAirDefenseFireUnitDraft.AirDefenseSystemLocalId
				&& sharedAirDefenseCommandDraft.EditedDefinition.AirDefenseCoordinationRangeKm == 17.25
				&& sharedAirDefenseFireUnitDraft.EditedDefinition.AirDefenseCoordinationRangeKm == 17.25,
				"The hidden air-defense authoring form must submit the exact range and an explicit package-local group ID for both component roles.");
			long sourceCommandPlatformEstimate = UnitCostCatalog.CreateEstimatedUnitProfile(
				session.Catalog.GetUnit("gibka_s_9s937_mruk")).PlatformPriceUsd;
			long authoredCommandPlatformEstimate = session.EstimateUnitTypePlatformPrice(sharedAirDefenseCommandDraft);
			Assert(authoredCommandPlatformEstimate == sourceCommandPlatformEstimate + 5_000,
				"The Core estimated platform price must consume the authored 0.25 km coordination-range increase rather than treating it as UI-only data.");
			Assert(session.TryCreateUnitType(sharedAirDefenseCommandDraft, out string sharedAirDefenseCommandId, out _, out _, out reason),
				"Core package authoring must accept the grouped command-post definition: " + reason);
			Assert(session.TryCreateUnitType(sharedAirDefenseFireUnitDraft, out string sharedAirDefenseFireUnitId, out _, out _, out reason),
				"Core package authoring must accept the grouped networked fire-unit definition: " + reason);
			UnitDefinitionDraft isolatedAirDefenseCommandDraft = BuildAirDefenseDraft(session,
				"gibka_s_9s937_mruk", "gibka-isolated-authoring-check", "Gibka Isolated Command Authoring Check",
				string.Empty, 17.25m);
			Assert(session.TryCreateUnitType(isolatedAirDefenseCommandDraft, out string isolatedAirDefenseCommandId, out _, out _, out reason),
				"Leaving the group ID blank must retain the established isolated-derived-system behavior: " + reason);
			AssertRejectedDraft(session, airEnduranceUiDraft with
			{
				LocalId = "aircraft-cannot-join-air-defense",
				AirDefenseSystemLocalId = "gibka-shared-check"
			}, "A non-air-defense template must not be allowed to join a Core air-defense system.");
		AssertRejectedDraft(session, sharedAirDefenseCommandDraft with
			{
				LocalId = "air-defense-invalid-group-id",
				AirDefenseSystemLocalId = "invalid:namespace"
			}, "Air-defense group IDs must pass the same package-local identifier validation as other authoring IDs.");

			Assert(session.Catalog.TryGetUnit(customId, out UnitDefinition customUnit)
				&& customUnit.Name == edited.Name && customUnit.Kind == UnitKind.Aircraft
				&& customUnit.RadarFunctions.HasFlag(RadarFunction.MissileWarning)
				&& customUnit.HasRwr && customUnit.RwrDetectableBands!.Contains(RadarBand.X)
				&& customUnit.SupportsTws == true
				&& customUnit.DefaultLoadout.Single().WeaponId == defaultWeapon.Id
				&& customUnit.DefaultLoadout.Single().Count == 2
				&& customUnit.AircraftConfig!.DataStatus == "Estimated"
				&& customUnit.AircraftConfig.ReferenceSourceUrl.Length == 0
				&& customUnit.Notes.Contains("f16c", StringComparison.Ordinal)
				&& session.GetUnits().Any(choice => choice.Id == customId)
				&& session.TryGetUnitPrice(customId, out UnitCostProfile customPrice)
				&& customPrice.Evidence == CostEvidenceKind.Estimated && customPrice.PlatformPriceUsd == savedEstimate
				&& session.Catalog.UnitCosts.GetDefaultDeploymentPrice(customUnit) == savedDefaultDeploymentPrice,
				"The saved definition, edited capabilities, default stores, provenance, and Core quote must agree.");
			UnitDefinition catalogTemplateAfterSave = session.Catalog.GetUnit("f16c");
			Assert(catalogTemplateAfterSave.Name == template.Name
				&& catalogTemplateAfterSave.RadarFunctions == template.RadarFunctions
				&& catalogTemplateAfterSave.DefaultLoadout.SequenceEqual(template.DefaultLoadout)
				&& catalogTemplateAfterSave.CompatibleWeaponIds.SequenceEqual(template.CompatibleWeaponIds)
				&& catalogTemplateAfterSave.AircraftConfig == template.AircraftConfig,
				"Deriving a package unit must not mutate or replace the source Core template.");

			ModCatalogLoadResult reloadedAuthoringPackage = ModPackageLoader.Load(root, ["r733editor"]);
			Assert(reloadedAuthoringPackage.Succeeded && reloadedAuthoringPackage.Catalog!.TryGetUnit(customId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(airEnduranceCustomId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(helicopterEnduranceCustomId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(turbopropCustomId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(maritimeCustomId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(logisticsCustomId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(communicationsCustomId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(sharedAirDefenseCommandId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(sharedAirDefenseFireUnitId, out _)
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(isolatedAirDefenseCommandId, out _)
				&& File.Exists(Path.Combine(root, "r733editor", "units.json"))
				&& File.Exists(Path.Combine(root, "r733editor", "prices.json")),
				"Capabilities and mounts must survive reopening the actual package through Core.");
			var localModProvider = new LocalModProvider(root);
			ModCatalogLoadResult disabledPackageSnapshot = localModProvider.LoadEnabledCatalog();
			Assert(disabledPackageSnapshot.Succeeded && disabledPackageSnapshot.Catalog is not null
				&& !disabledPackageSnapshot.Catalog.TryGetUnit(customId, out _),
				"A saved but not explicitly enabled author package must not leak into the next game catalog.");
			ModProviderOperationResult enableAuthoredPackage = localModProvider.SetEnabled("r733editor", enabled: true);
			Assert(enableAuthoredPackage.Succeeded,
				"The same local provider used by the game must validate and enable the authored package: " + enableAuthoredPackage.Message);
			reloadedAuthoringPackage = localModProvider.LoadEnabledCatalog();
			UnitCostProfile enabledAuthoredCost = reloadedAuthoringPackage.Catalog?.UnitCosts.TryGetUnit(customId,
				out UnitCostProfile loadedAuthoredCost) == true
			? loadedAuthoredCost
			: throw new InvalidOperationException("The enabled authored type must keep its generated Core cost profile.");
			Assert(reloadedAuthoringPackage.Succeeded && reloadedAuthoringPackage.Catalog is not null
				&& reloadedAuthoringPackage.Catalog.TryGetUnit(customId, out UnitDefinition enabledAuthoredUnit)
				&& reloadedAuthoringPackage.Catalog.GetDeployableUnits().Any(unit => unit.Id == customId)
				&& enabledAuthoredCost.Evidence == CostEvidenceKind.Estimated
				&& enabledAuthoredCost.PlatformPriceUsd > 0,
				"The runtime provider must expose the authored type in the real deployable catalog with an explicit positive Estimated platform price.");
			SimulationContentCatalog activePackageSnapshot = reloadedAuthoringPackage.Catalog!;
			ModProviderOperationResult disableAuthoredPackage = localModProvider.SetEnabled("r733editor", enabled: false);
			ModCatalogLoadResult afterDisable = localModProvider.LoadEnabledCatalog();
			Assert(disableAuthoredPackage.Succeeded && afterDisable.Succeeded && afterDisable.Catalog is not null
				&& !afterDisable.Catalog.TryGetUnit(customId, out _)
				&& activePackageSnapshot.TryGetUnit(customId, out _)
				&& activePackageSnapshot.GetDeployableUnits().Any(unit => unit.Id == customId),
				"Disabling a package must affect a newly loaded catalog only; an already-created world keeps its immutable unit snapshot.");
			ModProviderOperationResult reenableAuthoredPackage = localModProvider.SetEnabled("r733editor", enabled: true);
			Assert(reenableAuthoredPackage.Succeeded,
				"The authoring package must be re-enableable after an isolated next-world disable test: " + reenableAuthoredPackage.Message);
			Console.WriteLine($"UNIT-AUTHORING-RUNTIME-CATALOG package=r733editor id={customId} explicitlyEnabled=true deployable=true estimatedPrice={enabledAuthoredCost.PlatformPriceUsd} disabledForNextSnapshot=true activeSnapshotPreserved=true");
			UnitDefinition reloadedUnit = reloadedAuthoringPackage.Catalog!.GetUnit(customId);
			VerifyAuthoredUnitBudgetScenarioRuntime(root, activePackageSnapshot, afterDisable.Catalog!, reloadedUnit);
			UnitDefinition reloadedAirEnduranceUnit = reloadedAuthoringPackage.Catalog.GetUnit(airEnduranceCustomId);
			UnitDefinition reloadedHelicopterEnduranceUnit = reloadedAuthoringPackage.Catalog.GetUnit(helicopterEnduranceCustomId);
			UnitDefinition reloadedTurbopropUnit = reloadedAuthoringPackage.Catalog.GetUnit(turbopropCustomId);
			UnitDefinition reloadedConvertedTurboprop = reloadedAuthoringPackage.Catalog.GetUnit(jetToTurbopropCustomId);
			UnitDefinition reloadedConvertedJet = reloadedAuthoringPackage.Catalog.GetUnit(turbopropToJetCustomId);
			UnitDefinition reloadedMaritimeUnit = reloadedAuthoringPackage.Catalog.GetUnit(maritimeCustomId);
			UnitDefinition reloadedCommunicationsUnit = reloadedAuthoringPackage.Catalog.GetUnit(communicationsCustomId);
			UnitDefinition reloadedSharedAirDefenseCommand = reloadedAuthoringPackage.Catalog.GetUnit(sharedAirDefenseCommandId);
			UnitDefinition reloadedSharedAirDefenseFireUnit = reloadedAuthoringPackage.Catalog.GetUnit(sharedAirDefenseFireUnitId);
			UnitDefinition reloadedIsolatedAirDefenseCommand = reloadedAuthoringPackage.Catalog.GetUnit(isolatedAirDefenseCommandId);
			Assert(reloadedSharedAirDefenseCommand.AirDefenseSystemId == "r733editor:gibka-shared-check"
				&& reloadedSharedAirDefenseFireUnit.AirDefenseSystemId == reloadedSharedAirDefenseCommand.AirDefenseSystemId
				&& reloadedSharedAirDefenseCommand.AirDefenseRole == AirDefenseComponentRole.CommandPost
				&& reloadedSharedAirDefenseFireUnit.AirDefenseRole == AirDefenseComponentRole.NetworkedFireUnit
				&& reloadedSharedAirDefenseCommand.AirDefenseCoordinationRangeKm == 17.25
				&& reloadedSharedAirDefenseFireUnit.AirDefenseCoordinationRangeKm == 17.25
				&& reloadedIsolatedAirDefenseCommand.AirDefenseSystemId == isolatedAirDefenseCommandId + ":system",
				"Core reload must preserve package-scoped shared system identity, component roles, exact coordination range, and blank-ID isolation.");
			Assert(reloadedAirEnduranceUnit.FuelEnduranceMinutes == 257.5
				&& reloadedHelicopterEnduranceUnit.FuelEnduranceMinutes == 0.0,
				"Core package save/reload must preserve explicit aircraft endurance and the helicopter Core-default sentinel.");
			AircraftConfig reloadedFlightConfig = reloadedAirEnduranceUnit.AircraftConfig
				?? throw new InvalidOperationException("The reloaded author-authored aircraft must retain its Core AircraftConfig.");
			AircraftConfig reloadedHelicopterConfig = reloadedHelicopterEnduranceUnit.AircraftConfig
				?? throw new InvalidOperationException("The reloaded author-authored helicopter must retain its Core AircraftConfig.");
			Assert(reloadedHelicopterConfig.RotorDiskAreaM2 == 180.25
				&& reloadedHelicopterConfig.MaximumRotorShaftPowerWatts == 1_200_000.0
				&& reloadedHelicopterConfig.RotorUsefulPowerFractionEstimate == 0.55
				&& reloadedHelicopterConfig.DataStatus == "Estimated"
				&& reloadedHelicopterConfig.ReferenceSourceUrl.Length == 0
				&& reloadedHelicopterConfig.PublicSpeedEnvelope.Count == 0,
				"Core package save/reload must preserve all three rotor-power parameters while invalidating inherited calibration provenance.");
			AircraftConfig reloadedTurbopropConfig = reloadedTurbopropUnit.AircraftConfig
				?? throw new InvalidOperationException("The reloaded author-authored turboprop must retain its Core AircraftConfig.");
			Assert(reloadedTurbopropConfig.PropulsionKind == AircraftPropulsionKind.Turboprop
				&& reloadedTurbopropConfig.MaximumShaftPowerWatts == 950_000.0
				&& reloadedTurbopropConfig.PropellerEfficiencyEstimate == 0.86
				&& reloadedTurbopropConfig.MinimumPowerSpeedMetersPerSecond == 55.0
				&& reloadedTurbopropConfig.DataStatus == "Estimated"
				&& reloadedTurbopropConfig.ReferenceSourceUrl.Length == 0
				&& reloadedTurbopropConfig.PublicSpeedEnvelope.Count == 2
				&& reloadedTurbopropConfig.PublicSpeedEnvelope[0] == new AircraftSpeedEnvelopePoint(0.0, 360.0, null, "synthetic turboprop sea-level point")
				&& reloadedTurbopropConfig.PublicSpeedEnvelope[1] == new AircraftSpeedEnvelopePoint(8.0, null, 1.0, "synthetic turboprop altitude point"),
				"Core package reload must retain edited turboprop values and the separately source-conditioned author envelope while clearing aggregate template provenance.");
			AircraftConfig reloadedConvertedTurbopropConfig = reloadedConvertedTurboprop.AircraftConfig
				?? throw new InvalidOperationException("The reloaded converted turboprop must retain AircraftConfig.");
			AircraftConfig reloadedConvertedJetConfig = reloadedConvertedJet.AircraftConfig
				?? throw new InvalidOperationException("The reloaded converted jet must retain AircraftConfig.");
			Assert(reloadedConvertedTurbopropConfig.PropulsionKind == AircraftPropulsionKind.Turboprop
				&& reloadedConvertedTurbopropConfig.MaximumShaftPowerWatts == 2_400_000.0
				&& reloadedConvertedTurbopropConfig.PropellerEfficiencyEstimate == 0.84
				&& reloadedConvertedTurbopropConfig.MinimumPowerSpeedMetersPerSecond == 55.0
				&& reloadedConvertedTurbopropConfig.DataStatus == "Estimated"
				&& reloadedConvertedTurbopropConfig.ReferenceSourceUrl.Length == 0
				&& reloadedConvertedTurbopropConfig.EngineMaximumAfterburningThrustProfile is null
				&& reloadedConvertedTurbopropConfig.EngineFuelFlowProfile is null
				&& reloadedConvertedTurbopropConfig.TakeoffThrustNewton is null,
				"Core package reload must preserve the newly selected turboprop model, its authored power inputs, and cleared incompatible/inherited data.");
			Assert(reloadedConvertedJetConfig.PropulsionKind == AircraftPropulsionKind.Jet
				&& reloadedConvertedJetConfig.MaximumShaftPowerWatts == 0.0
				&& reloadedConvertedJetConfig.DataStatus == "Estimated"
				&& reloadedConvertedJetConfig.ReferenceSourceUrl.Length == 0
				&& reloadedConvertedJetConfig.EngineMaximumAfterburningThrustProfile is null
				&& reloadedConvertedJetConfig.EngineFuelFlowProfile is null,
				"Core package reload must preserve the jet selection and remove incompatible turboprop shaft power and template-wide provenance.");
			Assert(reloadedFlightConfig.LiftSlopePerDegree == 0.115
				&& reloadedFlightConfig.AfterburnerFuelMultiplier == 2.3
				&& reloadedFlightConfig.MaximumTakeoffMassKg == Math.Ceiling(templateAircraft.ReferenceMassKg + 2_000.0)
				&& reloadedFlightConfig.TakeoffThrustNewton == templateAircraft.MilitaryThrustNewton + 5_000.0
				&& reloadedFlightConfig.MilitaryThrustRatingCondition == AircraftThrustRatingCondition.SeaLevelStatic
				&& reloadedFlightConfig.SupersonicDragIncrementEstimate == 0.045
				&& reloadedFlightConfig.TrimLiftCoefficient == 0.48
				&& reloadedFlightConfig.MaximumLiftCoefficient == 2.2
				&& reloadedFlightConfig.ZeroLiftDragCoefficient == 0.05
				&& reloadedFlightConfig.InducedDragFactor == 0.09
				&& reloadedFlightConfig.MaximumPitchRateDegreesPerSecond == 36.0
				&& reloadedFlightConfig.MaximumRollRateDegreesPerSecond == 180.0
				&& reloadedFlightConfig.ControlResponseSeconds == 0.16
				&& reloadedFlightConfig.MaximumYawRateDegreesPerSecond == 20.0
				&& reloadedFlightConfig.DataStatus == "Estimated"
				&& reloadedFlightConfig.ReferenceSourceUrl.Length == 0
				&& reloadedFlightConfig.PublicSpeedEnvelope.SequenceEqual(new[]
				{
					new AircraftSpeedEnvelopePoint(0.0, 900.0, null, "synthetic sea-level point"),
					new AircraftSpeedEnvelopePoint(10.0, 1_500.0, null, "synthetic altitude point")
				}),
				"The Core package roundtrip must preserve authored aerodynamic/response coefficients and per-point speed provenance without retaining the template-wide source claim.");
			AssertAuthoredAircraftPhysicsConsumed(reloadedAuthoringPackage.Catalog!, template, reloadedAirEnduranceUnit);
			AssertAuthoredHelicopterRotorPowerConsumed(reloadedAuthoringPackage.Catalog!,
				reloadedAuthoringPackage.Catalog.GetUnit("ka31"), reloadedHelicopterEnduranceUnit);
			AssertAuthoredTurbopropPowerConsumed(reloadedAuthoringPackage.Catalog!,
				reloadedAuthoringPackage.Catalog.GetUnit("mq9a"), reloadedTurbopropUnit);
			AssertAuthoredTurbopropPowerConsumed(reloadedAuthoringPackage.Catalog!,
				reloadedAuthoringPackage.Catalog.GetUnit("mq9a"), reloadedConvertedTurboprop);
			Assert(reloadedUnit.DefaultLoadout.Single().WeaponId == defaultWeapon.Id
				&& reloadedUnit.RwrDetectableBands!.Contains(RadarBand.X),
				"The loaded Core definition must retain its exact authored capability and payload values.");
			Assert(reloadedMaritimeUnit.SonarMode == SonarMode.TowedArray
				&& reloadedMaritimeUnit.ActiveSonarDetectionKm == 49.25
				&& reloadedMaritimeUnit.PassiveSonarDetectionKm == 103.25
				&& reloadedMaritimeUnit.SonarSignatureScale == 0.77
				&& reloadedMaritimeUnit.HullNumberPrefix == "LAB-"
				&& reloadedMaritimeUnit.HullNumberStart == 901
				&& reloadedMaritimeUnit.SubmergedDepthKm == 0.18,
				"Reopening the package through Core must preserve the exact sonar and hull parameters.");
			UnitDefinition reloadedLogisticsUnit = reloadedAuthoringPackage.Catalog.GetUnit(logisticsCustomId);
			Assert(reloadedLogisticsUnit.MaximumCargoMassKg == 14_969.0
				&& reloadedLogisticsUnit.MaximumCargoMassDataStatus == logisticsUiDraft.EditedDefinition.MaximumCargoMassDataStatus
				&& reloadedLogisticsUnit.MaximumCargoMassSourceUrl == logisticsUiDraft.EditedDefinition.MaximumCargoMassSourceUrl
				&& reloadedLogisticsUnit.ResupplyTimeMultiplier == 0.35
				&& reloadedLogisticsUnit.MaintenanceRadiusKm == 32.5
				&& reloadedLogisticsUnit.MaintenanceRateHitPointsPerMinute == 11.25,
				"Reloading the saved package through Core must retain logistics capacity, provenance, resupply, and maintenance values.");
			Assert(reloadedCommunicationsUnit.CommunicationRelayRangeKm == 17.25
				&& reloadedCommunicationsUnit.DataLinkJammingResistanceBonus == 0.36,
				"Reloading the saved package through Core must retain the authored communications relay range and resistance bonus.");
			SimulationWorld communicationsWorld = new(seed: 190740, catalog: reloadedAuthoringPackage.Catalog)
			{
				Mode = GameMode.Sandbox,
				PlayerFaction = Faction.Defender
			};
			communicationsWorld.SetBattlefieldSize(300.0, 200.0);
			Unit? communicationsHeadquarters = communicationsWorld.Deploy(reloadedAuthoringPackage.Catalog.GetUnit("hq"),
				Faction.Defender, 50.0, 100.0, out reason);
			Unit? communicationsTarget = communicationsWorld.Deploy(reloadedAuthoringPackage.Catalog.GetUnit("f16c"),
				Faction.Defender, 200.0, 100.0, out reason);
			Unit? communicationsJammer = communicationsWorld.Deploy(reloadedAuthoringPackage.Catalog.GetUnit("r330zh"),
				Faction.Attacker, 50.0, 100.0, out reason);
			Assert(communicationsHeadquarters is not null && communicationsTarget is not null && communicationsJammer is not null,
				"Core must deploy the authored relay test's headquarters, remote node, and communications jammer: " + reason);
			communicationsTarget!.DataLinkJammingResistance = 0.0;
			communicationsJammer!.CommunicationJammingRadiusKm = 120.0;
			communicationsJammer.CommunicationJammingEffect = 0.30;
			Assert(communicationsWorld.GetTacticalDataLinkStatus(Faction.Defender, communicationsTarget).State
					== TacticalDataLinkState.HeadquartersJammed,
				"Without relay coverage, the real Core data-link status must report the headquarters path as jammed.");
			Unit? authoredRelay = communicationsWorld.Deploy(reloadedCommunicationsUnit, Faction.Defender, 199.0, 100.0, out reason);
			Assert(authoredRelay is not null
				&& authoredRelay.CommunicationRelayRangeKm == 17.25
				&& authoredRelay.DataLinkJammingResistanceBonus == 0.36,
				"SimulationWorld deployment must consume both authored communications values: " + reason);
			Unit liveAuthoredRelay = authoredRelay!;
			TacticalDataLinkStatus protectedRelayStatus = communicationsWorld.GetTacticalDataLinkStatus(Faction.Defender, communicationsTarget);
			Assert(protectedRelayStatus.State == TacticalDataLinkState.Connected,
				$"The deployed authored relay's production resistance calculation must restore the remote target's jammed data link; actual state={protectedRelayStatus.State} local jam={protectedRelayStatus.LocalJammingStrength:0.###} HQ jam={protectedRelayStatus.HeadquartersJammingStrength:0.###}.");
			Console.WriteLine($"UNIT-AUTHORING-COMMUNICATION-RELAY rangeKm={liveAuthoredRelay.CommunicationRelayRangeKm:0.###} resistanceBonus={liveAuthoredRelay.DataLinkJammingResistanceBonus:0.###} statusInsideCoverage={protectedRelayStatus.State}");
			authoredRelay!.X = 182.0;
			Assert(communicationsWorld.GetTacticalDataLinkStatus(Faction.Defender, communicationsTarget).State
				== TacticalDataLinkState.HeadquartersJammed,
				"Moving the authored relay beyond its Core-defined range must remove its resistance benefit and restore the jammed state.");
			SimulationWorld airDefenseCoordinationWorld = new(seed: 190741, catalog: reloadedAuthoringPackage.Catalog)
			{
				Mode = GameMode.Sandbox,
				PlayerFaction = Faction.Defender
			};
			airDefenseCoordinationWorld.SetBattlefieldSize(100.0, 100.0);
			Unit? liveSharedCommand = airDefenseCoordinationWorld.Deploy(reloadedSharedAirDefenseCommand,
				Faction.Defender, 20.0, 20.0, out reason);
			Unit? liveSharedFireUnit = airDefenseCoordinationWorld.Deploy(reloadedSharedAirDefenseFireUnit,
				Faction.Defender, 37.1, 20.0, out reason);
			Unit? liveIsolatedCommand = airDefenseCoordinationWorld.Deploy(reloadedIsolatedAirDefenseCommand,
				Faction.Defender, 20.0, 80.0, out reason);
			Unit? liveCoreCommand = airDefenseCoordinationWorld.Deploy(
				reloadedAuthoringPackage.Catalog.GetUnit("gibka_s_9s937_mruk"), Faction.Defender, 20.0, 60.0, out reason);
			Unit? liveCoreFireUnit = airDefenseCoordinationWorld.Deploy(
				reloadedAuthoringPackage.Catalog.GetUnit("gibka_s_9a332_bmo"), Faction.Defender, 37.1, 60.0, out reason);
			Assert(liveSharedCommand is not null && liveSharedFireUnit is not null && liveIsolatedCommand is not null
				&& liveCoreCommand is not null && liveCoreFireUnit is not null,
				"Core must deploy all authored and source Gibka-S components for the coordination-boundary integration check: " + reason);
			AirDefenseBatteryStatus sharedInsideRange = airDefenseCoordinationWorld.GetAirDefenseBatteryStatus(liveSharedFireUnit!);
			AirDefenseBatteryStatus sourceOutsideRange = airDefenseCoordinationWorld.GetAirDefenseBatteryStatus(liveCoreFireUnit!);
			bool sharedPackageTopology = airDefenseCoordinationWorld.AreAirDefenseComponentsInSharedCommandTopology(liveSharedCommand!, liveSharedFireUnit!);
			Assert(sharedInsideRange.SystemId == "r733editor:gibka-shared-check"
				&& sharedInsideRange.CommandPostCount == 1 && sharedInsideRange.CanCoordinate
				&& sharedPackageTopology
				&& !liveSharedCommand!.CommandRootUnitId.HasValue && !liveSharedFireUnit!.CommandRootUnitId.HasValue
				&& !liveSharedCommand!.AirDefenseBatteryId.HasValue && !liveSharedFireUnit!.AirDefenseBatteryId.HasValue
				&& sourceOutsideRange.SystemId == "gibka_s" && sourceOutsideRange.CommandPostCount == 0,
				"At 17.1 km the explicit package-local group ID and authored 17.25 km range must connect the shared components without runtime command-root/battery IDs; the unchanged 17 km Core templates remain outside their range.");
			liveCoreFireUnit!.X = 36.9;
			AirDefenseBatteryStatus unassociatedCoreComponents = airDefenseCoordinationWorld.GetAirDefenseBatteryStatus(liveCoreFireUnit!);
			Assert(unassociatedCoreComponents.CommandPostCount == 0
				&& !airDefenseCoordinationWorld.AreAirDefenseComponentsInSharedCommandTopology(liveCoreCommand!, liveCoreFireUnit),
				"The source catalog's shared equipment-system ID must not implicitly associate directly deployed Core components, even inside their 17 km nominal range.");
			AirDefenseBatteryStatus isolatedStatus = airDefenseCoordinationWorld.GetAirDefenseBatteryStatus(liveIsolatedCommand!);
			Assert(isolatedStatus.SystemId == isolatedAirDefenseCommandId + ":system"
				&& isolatedStatus.CommandPostCount == 1,
				"A blank group ID must isolate a custom command post from every other package and Core air-defense system.");
			liveSharedCommand!.X = 19.8;
			AirDefenseBatteryStatus sharedOutsideRange = airDefenseCoordinationWorld.GetAirDefenseBatteryStatus(liveSharedFireUnit!);
			Assert(sharedOutsideRange.CommandPostCount == 0
				&& !airDefenseCoordinationWorld.AreAirDefenseComponentsInSharedCommandTopology(liveSharedCommand, liveSharedFireUnit),
				"Moving the shared command post beyond the authored 17.25 km three-dimensional boundary must immediately remove that command-post link (the fire unit may still operate autonomously).");
			Console.WriteLine($"UNIT-AUTHORING-AIR-DEFENSE-COORDINATION sharedSystem={sharedInsideRange.SystemId} inside17_1km={sharedInsideRange.CommandPostCount} source17_1km={sourceOutsideRange.CommandPostCount} unassociatedCoreInside17km={unassociatedCoreComponents.CommandPostCount} outside17_3km={sharedOutsideRange.CommandPostCount} isolatedSystem={isolatedStatus.SystemId}");
			SimulationWorld fuelEnduranceWorld = new(seed: 190739, catalog: reloadedAuthoringPackage.Catalog)
			{
				Mode = GameMode.Sandbox,
				IsPaused = false
			};
			Unit? authoredAircraft = fuelEnduranceWorld.Deploy(reloadedAirEnduranceUnit, Faction.Defender, 100.0, 100.0, out reason);
			Unit? authoredHelicopter = fuelEnduranceWorld.Deploy(reloadedHelicopterEnduranceUnit, Faction.Defender, 120.0, 100.0, out reason);
			Unit? coreClampedAircraft = fuelEnduranceWorld.Deploy(
				reloadedAirEnduranceUnit with { FuelEnduranceMinutes = 10.0 }, Faction.Defender, 140.0, 100.0, out reason);
			Assert(authoredAircraft is not null && authoredHelicopter is not null,
				"Core must deploy both authored air-platform endurance variants after package reload: " + reason);
			AircraftMassBreakdown authoredAircraftMass = SimulationWorld.GetAircraftMassBreakdown(authoredAircraft!);
			Assert(authoredAircraftMass.EstimatedGrossMassKg <= reloadedFlightConfig.MaximumTakeoffMassKg!.Value + 1e-6
				&& authoredAircraft!.AircraftPhysics.FuelMassKg < reloadedFlightConfig.FuelMassKg
				&& authoredAircraft.AircraftPhysics.MassKg == authoredAircraftMass.EstimatedGrossMassKg,
				"The authored maximum takeoff mass must constrain the real Core starting-fuel and mass calculation after package reload.");
			Assert(Math.Abs(authoredAircraft!.FuelMinutesCapacity - 257.5) < 1E-9
				&& Math.Abs(authoredHelicopter!.FuelMinutesCapacity - 135.0) < 1E-9
				&& Math.Abs(coreClampedAircraft!.FuelMinutesCapacity - 15.0) < 1E-9,
				"SimulationWorld deployment must consume explicit endurance, resolve zero to the helicopter default, and apply Core's minimum clamp.");
			Console.WriteLine($"UNIT-AUTHORING-FUEL-ENDURANCE explicitAircraftMinutes={authoredAircraft!.FuelMinutesCapacity:0.0} defaultHelicopterMinutes={authoredHelicopter!.FuelMinutesCapacity:0.0} coreMinimumClampMinutes={coreClampedAircraft!.FuelMinutesCapacity:0.0}");
			SimulationWorld logisticsWorld = new(seed: 190738, catalog: reloadedAuthoringPackage.Catalog)
			{
				Mode = GameMode.Sandbox,
				IsPaused = false
			};
			logisticsWorld.SetBattlefieldSize(200.0, 200.0);
			Unit? logisticsSource = logisticsWorld.Deploy(reloadedAuthoringPackage.Catalog.GetUnit("hq"), Faction.Defender, 100.0, 100.0, out reason);
			Unit? logisticsDestination = logisticsWorld.Deploy(reloadedAuthoringPackage.Catalog.GetUnit("hq"), Faction.Defender, 100.0, 100.0, out reason);
			Unit? authoredSupport = logisticsWorld.Deploy(reloadedLogisticsUnit, Faction.Defender, 100.0, 100.0,
				reloadedLogisticsUnit.DefaultLoadout, out reason);
			Assert(logisticsSource is not null && logisticsDestination is not null && authoredSupport is not null,
				"The reloaded authored logistics vehicle and Core storage nodes must deploy into the production simulation: " + reason);
			Unit liveSupport = authoredSupport!;
			Unit liveDestination = logisticsDestination!;
			Assert(Math.Abs(logisticsWorld.GetGroundResupplyDurationSeconds(liveDestination) - 210.0) < 0.001,
				"The deployed authored support must feed its 0.35 resupply modifier into the real Core timer.");
			string sparePartsMaterialId = LogisticsMaterialCatalog.SparePartsGram;
			Assert(logisticsWorld.ConfigureLogisticsStorage(liveSupport, 100.0, out reason),
				"The support-vehicle maintenance test must provision a real finite warehouse: " + reason);
			Assert(logisticsWorld.SetLogisticsStock(liveSupport, sparePartsMaterialId, 2_000, out reason),
				"The support-vehicle maintenance test must stock 2 kg of compatible one-gram spare parts: " + reason);
			int sparePartsBeforeMaintenance = logisticsWorld.GetAvailableLogisticsStock(liveSupport, sparePartsMaterialId);
			double damagedDestinationHitPoints = liveDestination.MaxHitPoints * 0.45;
			liveDestination.HitPoints = damagedDestinationHitPoints;
			logisticsWorld.Update(60.0);
			double repairedHitPoints = liveDestination.HitPoints - damagedDestinationHitPoints;
			int sparePartsAfterMaintenance = logisticsWorld.GetAvailableLogisticsStock(liveSupport, sparePartsMaterialId);
			Assert(Math.Abs(repairedHitPoints - 11.25) < 0.01
				&& sparePartsBeforeMaintenance - sparePartsAfterMaintenance == 1_125,
				$"The deployed authored support's maintenance radius/rate must repair through Core while consuming the corresponding real inventory; repaired={repairedHitPoints:0.###} HP, consumed={sparePartsBeforeMaintenance - sparePartsAfterMaintenance} g.");
			string authoredLogisticsMaterialId = SimulationWorld.GetLogisticsMaterialId("mim104c");
			Assert(logisticsWorld.TryGetLogisticsMaterial(authoredLogisticsMaterialId, out LogisticsMaterialDefinition authoredLogisticsMaterial),
				"The existing Core MIM-104C mass catalog must be available to the authoring integration test.");
			Assert(logisticsWorld.ConfigureLogisticsStorage(logisticsSource!, 50_000.0, out reason), reason);
			Assert(logisticsWorld.ConfigureLogisticsStorage(liveDestination, 50_000.0, out reason), reason);
			Assert(logisticsWorld.SetLogisticsStock(logisticsSource!, authoredLogisticsMaterialId, 20, out reason), reason);
			Assert(logisticsWorld.StartLogisticsTransfer(liveSupport, logisticsSource!, liveDestination,
				authoredLogisticsMaterialId, 20, out reason), reason);
			LogisticsTransferTask authoredTransfer = liveSupport.LogisticsTransferTask!;
			double authoredCargoMassKg = authoredLogisticsMaterial.MassKgPerUnit * authoredTransfer.PlannedCount;
			int expectedMassLimitedCount = (int)Math.Floor(
				reloadedLogisticsUnit.MaximumCargoMassKg / authoredLogisticsMaterial.MassKgPerUnit);
			Assert(authoredTransfer.RequestedCount == 20
				&& authoredLogisticsMaterial.PackagingMassIncludedInLogisticsMass
				&& expectedMassLimitedCount > 0 && expectedMassLimitedCount < authoredTransfer.RequestedCount
				&& authoredTransfer.PlannedCount == expectedMassLimitedCount
				&& authoredCargoMassKg <= reloadedLogisticsUnit.MaximumCargoMassKg
				&& authoredLogisticsMaterial.MassKgPerUnit * (authoredTransfer.PlannedCount + 1) > reloadedLogisticsUnit.MaximumCargoMassKg,
				$"The authored/reloaded capacity must constrain a real Core logistics transfer by gross missile mass including modeled packaging; planned={authoredTransfer.PlannedCount}, expected={expectedMassLimitedCount}, unitGrossKg={authoredLogisticsMaterial.MassKgPerUnit:0.###}, capacityKg={reloadedLogisticsUnit.MaximumCargoMassKg:0.###}.");
			Console.WriteLine($"UNIT-AUTHORING-LOGISTICS sample=1 cargoCapacityKg={reloadedLogisticsUnit.MaximumCargoMassKg:0.##} plannedMissiles={authoredTransfer.PlannedCount} resupplySeconds={logisticsWorld.GetGroundResupplyDurationSeconds(liveDestination):0.###} maintenanceIncreaseHp={liveDestination.HitPoints - damagedDestinationHitPoints:0.###}");
			SimulationWorld maritimeWorld = new(seed: 190737, catalog: reloadedAuthoringPackage.Catalog)
			{
				Mode = GameMode.Sandbox,
				IsPaused = false
			};
			maritimeWorld.SetBattlefieldSize(200.0, 200.0);
			Assert(maritimeWorld.AddTerrainZone(TerrainSurface.Water, 100.0, 100.0, 180.0, 0.0, 0.0, out reason),
				"The maritime sensor runtime test must establish a valid water region: " + reason);
			Unit? firstAuthoredSubmarine = maritimeWorld.Deploy(reloadedMaritimeUnit, Faction.Defender, 80.0, 100.0,
				reloadedMaritimeUnit.DefaultLoadout, out reason);
			Unit? secondAuthoredSubmarine = maritimeWorld.Deploy(reloadedMaritimeUnit, Faction.Defender, 90.0, 100.0,
				reloadedMaritimeUnit.DefaultLoadout, out reason);
			Unit? hostileSubmarine = maritimeWorld.Deploy(reloadedAuthoringPackage.Catalog.GetUnit("yasen_m"),
				Faction.Attacker, 100.0, 100.0, out reason);
			Assert(firstAuthoredSubmarine is not null && secondAuthoredSubmarine is not null && hostileSubmarine is not null,
				"Authored naval units and the Core hostile submarine must deploy into the production water map: " + reason);
			Assert(firstAuthoredSubmarine!.HullNumber == "LAB-901" && secondAuthoredSubmarine!.HullNumber == "LAB-902"
				&& firstAuthoredSubmarine.SubmergedDepthKm == 0.18
				&& firstAuthoredSubmarine.SonarMode == SonarMode.TowedArray
				&& Math.Abs(firstAuthoredSubmarine.ActiveSonarDetectionKm - 49.25) < 1e-9
				&& Math.Abs(firstAuthoredSubmarine.PassiveSonarDetectionKm - 103.25) < 1e-9,
				"The production deployment path must consume authored hull numbering, depth, sonar mode, and detection ranges.");
			maritimeWorld.RefreshSensorTracksNow();
			Assert(maritimeWorld.GetRadarContacts(firstAuthoredSubmarine)
				.Any(contact => contact.UnitId == hostileSubmarine!.Id && contact.IsSonarTrack),
				"The authored passive sonar range must produce a real Core sonar track against an enemy submarine at 20 km.");
			long deployAllocationStart = GC.GetTotalAllocatedBytes(precise: true);
			Stopwatch deployTimer = Stopwatch.StartNew();
			SimulationWorld deployWorld = new(seed: 190735, catalog: reloadedAuthoringPackage.Catalog);
			deployWorld.SetBattlefieldSize(200.0, 200.0);
			Unit? deployed = deployWorld.Deploy(reloadedUnit, Faction.Defender, 100.0, 100.0,
				reloadedUnit.DefaultLoadout, out reason);
			deployTimer.Stop();
			Console.WriteLine($"UNIT-AUTHORING-CORE-DEPLOY sample=1 elapsedMs={deployTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={(GC.GetTotalAllocatedBytes(precise: true) - deployAllocationStart) / 1048576.0:0.00}");
			Assert(deployed is not null && deployed.Loadout.Single().Definition.Id == defaultWeapon.Id
				&& deployed.Loadout.Single().InitialCount == 2,
				"The saved authored type and its exact default payload must deploy in the production Core world: " + reason);

			SimulationWorld purchaseWorld = new(seed: 190736, catalog: reloadedAuthoringPackage.Catalog)
			{
				Mode = GameMode.FreeBattle,
				PlayerFaction = Faction.Defender
			};
			purchaseWorld.SetBattlefieldSize(200.0, 200.0);
			BudgetMatchRules rules = new()
			{
				ScenarioId = "r736-unit-authoring",
				ScenarioName = "Authored unit purchase regression",
				ScenarioVersion = 1,
				PlayerFaction = Faction.Defender,
				DefenderInitialBudgetUsd = checked(savedDefaultDeploymentPrice + 1_000_000),
				AttackerInitialBudgetUsd = 1_000_000,
				PricePolicyVersion = purchaseWorld.Catalog.UnitCosts.PolicyVersion,
				PriceCatalogFingerprint = purchaseWorld.Catalog.UnitCosts.Fingerprint,
				AllowedUnitDefinitionIds = [customId, "hq", "su34"],
				DeploymentZones =
				[
					new() { Faction = Faction.Defender, MinimumXKm = 0.0, MaximumXKm = 100.0, MinimumYKm = 0.0, MaximumYKm = 200.0 },
					new() { Faction = Faction.Attacker, MinimumXKm = 100.0, MaximumXKm = 200.0, MinimumYKm = 0.0, MaximumYKm = 200.0 }
				]
			};
			Assert(purchaseWorld.TryBeginBudgetMatch(rules, out reason),
				"A scenario allow-list must be able to reference the newly authored stable package ID: " + reason);
			Assert(purchaseWorld.TryAddScenarioGrant("r736-test-hq", "hq", Faction.Defender, 10.0, 100.0,
				null, out _, out reason)
				&& purchaseWorld.TryAddScenarioGrant("r736-test-opponent", "su34", Faction.Attacker, 190.0, 100.0,
					null, out _, out reason),
				"The authored-unit budget regression must start from valid production-mode assets: " + reason);
			Assert(purchaseWorld.TryGetBudgetPurchaseQuote(customId, Faction.Defender, 40.0, 100.0,
				reloadedUnit.DefaultLoadout, out BudgetPurchaseQuote? authoredQuote, out reason)
				&& authoredQuote?.TotalUsd == savedDefaultDeploymentPrice,
				"The normal budget purchase quote must price a new package unit and its configured payload: " + reason);
			Assert(purchaseWorld.TryCommitBudgetPurchase("r736-authored-unit-purchase", authoredQuote!,
				out Unit? purchasedAuthoredUnit, out _, out reason) && purchasedAuthoredUnit is not null
				&& purchasedAuthoredUnit.Definition.Id == customId
				&& purchasedAuthoredUnit.Loadout.Single().InitialCount == 2
				&& purchaseWorld.TryGetBudgetBalance(Faction.Defender, out long postPurchaseBalance, out _)
				&& postPurchaseBalance == 1_000_000
				&& purchaseWorld.GetBudgetLedgerSnapshot().Any(entry => entry.RequestId == "r736-authored-unit-purchase"
					&& entry.AmountUsd == savedDefaultDeploymentPrice),
				"The authored type must be purchased through the normal atomic Core transaction at the displayed total: " + reason);
			Assert(purchaseWorld.StartFreeBattle(out reason), "The authored-unit purchase must enter the normal running simulation: " + reason);
			purchaseWorld.Update(1.0);
			Assert(purchaseWorld.ElapsedSimulationSeconds > 0.99 && purchasedAuthoredUnit!.IsAlive,
				"A purchased authored type must remain an active entity after the production simulation advances.");

			string packageDirectory = Path.Combine(root, "r733editor");
			string unitFilePath = Path.Combine(packageDirectory, "units.json");
			string pricesPath = Path.Combine(packageDirectory, "prices.json");
			string validUnitsJson = File.ReadAllText(unitFilePath);
			string validPricesJson = File.ReadAllText(pricesPath);
			string fingerprintBeforeRejectedUnit = session.Catalog.ContentFingerprint;
			AssertRejectedDraft(session, draft with
			{
				LocalId = "invalid-capability",
				EditedDefinition = edited with { RadarBand = (RadarBand)999 }
			}, "An unsupported sensor capability must be rejected by Core.");

			WeaponDefinition incompatibleWeapon = session.GetAuthorableWeapons().First(weapon =>
				!template.CompatibleWeaponIds.Contains(weapon.Id, StringComparer.OrdinalIgnoreCase)
				&& session.TryGetWeaponPrice(weapon.Id, out _));
			AssertRejectedDraft(session, draft with
			{
				LocalId = "invalid-mount",
				EditedDefinition = edited with { DefaultLoadout = [new LoadoutEntry(incompatibleWeapon.Id, 1)] }
			}, "A default weapon that the template cannot carry must fail Core deployment validation.");

			Assert(template.Hardpoints < 256, "The source template must allow a meaningful over-hardpoint regression case.");
			AssertRejectedDraft(session, draft with
			{
				LocalId = "over-hardpoints",
				EditedDefinition = edited with { DefaultLoadout = [new LoadoutEntry(defaultWeapon.Id, template.Hardpoints + 1)] }
			}, "A default payload above the Core hardpoint limit must be rejected.");

			Assert(session.Catalog.ContentFingerprint == fingerprintBeforeRejectedUnit
				&& File.ReadAllText(unitFilePath) == validUnitsJson
				&& File.ReadAllText(pricesPath) == validPricesJson
				&& session.Catalog.TryGetUnit(customId, out _),
				"Rejected capability/mount definitions must leave both package files and the last valid catalog unchanged.");
			Assert(Directory.EnumerateFiles(backupRoot, "*.prices.json").Any()
				&& Directory.EnumerateFiles(backupRoot, "*.units.json").Any(),
				"Authoring must retain recoverable backups of both replaced package files.");

			UnitCostProfile invalidProxy = profile with
			{
				PlatformPriceUsd = 250_000_000,
				Evidence = CostEvidenceKind.Proxy,
				ReferenceLowUsd = 240_000_000,
				ReferenceHighUsd = 260_000_000,
				ReferencePriceYear = 2026,
				ReferenceCurrency = "USD",
				SourceUrl = string.Empty,
				SourceAccessDate = "2026-10-26",
				ReferenceBasis = "Regression case",
				ReferenceQuantity = 1
			};
			Assert(!session.TrySave(invalidProxy, out _)
				&& session.TryGetUnitPrice("f35a", out UnitCostProfile afterRejectedSave)
				&& afterRejectedSave.PlatformPriceUsd == profile.PlatformPriceUsd,
				"Core validation failure must roll back the staged package and preserve the last valid profile.");

			File.WriteAllText(pricesPath,
				"{\"schemaVersion\":1,\"units\":[{\"definitionId\":\"f35a\",\"platformPriceUsd\":444000000,\"evidence\":\"Estimated\",\"referenceLowUsd\":null,\"referenceHighUsd\":null,\"referencePriceYear\":null,\"referenceCurrency\":\"\",\"sourceUrl\":\"\",\"methodology\":\"External change fixture.\",\"sourceAccessDate\":\"\",\"referenceBasis\":\"\",\"referenceQuantity\":null,\"referenceCostType\":\"Game-only estimate\",\"referenceInclusions\":\"Platform only.\"}],\"weapons\":[]}");
			UnitCostProfile staleEdit = profile with { PlatformPriceUsd = 333_000_000 };
			Assert(!session.TrySave(staleEdit, out string staleReason)
				&& staleReason.Contains("外部修改", StringComparison.Ordinal)
				&& ModPackageLoader.Load(root, ["r733editor"]).Catalog?.UnitCosts.TryGetUnit("f35a", out UnitCostProfile externalProfile) == true
				&& externalProfile.PlatformPriceUsd == 444_000_000,
				"Optimistic concurrency must preserve an external package edit rather than overwrite it.");

			string escapeName = Path.GetFileName(root) + "_escape";
			string outsideTarget = Path.Combine(Directory.GetParent(root)!.FullName, escapeName);
			Assert(!Directory.Exists(outsideTarget) && !File.Exists(outsideTarget)
				&& !PriceProfileEditorSession.TryCreateDataPackage(root, "..\\" + escapeName, "Invalid", out _, out _)
				&& !Directory.Exists(outsideTarget) && !File.Exists(outsideTarget),
				"Package creation must reject traversal IDs before creating a directory outside the chosen root.");
			Assert(PriceProfileEditorSession.TryOpen(root, "r733editor",
				out PriceProfileEditorSession? recoverySession, out reason, backupRoot)
				&& recoverySession is not null,
				"The unit-recovery integration must start from a fresh Core package snapshot: " + reason);
			RunUnitDefinitionDraftRecoveryRegression(recoverySession!, recoveryRoot);
			RunUnitAuthoringStalePackageWriteRegression(recoveryRoot);
			RunUnitAuthoringStaleDependencyWriteRegression(recoveryRoot);
			RunUnitAuthoringStaleTransitiveDependencyWriteRegression(recoveryRoot);
			RunPriceAuthoringStaleDependencySaveRegression(recoveryRoot);
			RunPriceAuthoringStaleTransitiveDependencySaveRegression(recoveryRoot);
			RunLoadoutPresetModalDraftRecoveryRegression(recoverySession!, recoveryRoot);
			RunUnitDefinitionDraftProcessCrashRecoveryRegression(recoveryRoot);
			RunPriceProfileDraftProcessCrashRecoveryRegression(recoveryRoot);
			RunPriceProfileDraftMultiPackageSwitchIsolationRegression(recoveryRoot);
			Console.WriteLine("PRICE PROFILE EDITOR SELF-TEST PASSED");
			return 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("PRICE PROFILE EDITOR SELF-TEST FAILED: " + exception);
			return 1;
		}
		finally
		{
			if (Directory.Exists(root))
				Directory.Delete(root, recursive: true);
			if (Directory.Exists(recoveryRoot))
				Directory.Delete(recoveryRoot, recursive: true);
		}
	}

	private static void RunLoadoutPresetModalDraftRecoveryRegression(PriceProfileEditorSession session,
		string recoveryRoot)
	{
		Assert(!LoadoutPresetAuthoringDialog.TryValidateDraftState(
			new LoadoutPresetAuthoringDraftState { TargetPresetId = "../outside" }, out _),
			"A corrupted modal target identity must be rejected before it can select or overwrite another preset.");
		string storeRoot = Path.Combine(recoveryRoot, "loadout-modal-draft-recovery");
		var store = new UnitDefinitionDraftRecoveryStore(storeRoot);
		UnitDefinition template = session.GetUnitTemplates().First(unit =>
			unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter
			&& unit.Hardpoints > 0
			&& unit.CompatibleWeaponIds.Any(weaponId => session.Catalog.TryGetWeapon(weaponId,
				out WeaponDefinition weapon) && weapon.Role != WeaponRole.Gun));
		string weaponId = template.CompatibleWeaponIds.First(id =>
			session.Catalog.TryGetWeapon(id, out WeaponDefinition weapon) && weapon.Role != WeaponRole.Gun);
		var existing = new LoadoutPreset("r869_existing", "R869 Existing Preset",
			"Existing preset edited by the modal recovery regression.",
			Array.AsReadOnly([new LoadoutEntry(weaponId, 1)]));
		string packageShaAtOpen = session.PackageContentSha256;
		string packageDirectory = Path.Combine(session.PackageRoot, session.PackageId);
		byte[] unitsBefore = File.ReadAllBytes(Path.Combine(packageDirectory, "units.json"));
		byte[] pricesBefore = File.ReadAllBytes(Path.Combine(packageDirectory, "prices.json"));
		RecoveredUnitDefinitionDraft savedDraft = null!;

		using (var parent = new UnitDefinitionAuthoringDialog(session, store,
			() => UnitDefinitionDraftExitChoice.Save))
		{
			parent.CreateControl();
			ComboBox templatePicker = GetPrivateField<ComboBox>(parent, "_template");
			int templateIndex = FindTemplateIndex(templatePicker, template.Id);
			Assert(templateIndex >= 0, "The modal recovery regression must select a real Core aircraft/heli template.");
			templatePicker.SelectedIndex = templateIndex;
			GetPrivateField<TextBox>(parent, "_localId").Text = "r869-modal-recovery";
			GetPrivateField<TextBox>(parent, "_name").Text = "R869 Modal Recovery Regression";
			object?[] upsertArgs = [existing, null, null];
			Assert(InvokePrivate(parent, "TryUpsertAuthoredLoadoutPreset", upsertArgs) is true,
				"The pending editor regression must first add its real preset to the parent document: "
				+ (upsertArgs[2] as string ?? string.Empty));

			using LoadoutPresetAuthoringDialog child = (LoadoutPresetAuthoringDialog)(InvokePrivate(parent,
				"CreateLoadoutPresetDialog", template, existing, null)
				?? throw new InvalidOperationException("The production modal factory returned no dialog."));
			child.CreateControl();
			GetPrivateFieldFrom<TextBox>(child, "_id").Text = "r869_modal_edited";
			GetPrivateFieldFrom<TextBox>(child, "_name").Text = "R869 Unfinished Preset";
			GetPrivateFieldFrom<TextBox>(child, "_description").Text = "Preserve malformed in-progress count input.";
			DataGridView grid = GetPrivateFieldFrom<DataGridView>(child, "_entries");
			DataGridViewRow row = grid.Rows.Cast<DataGridViewRow>().Single(item =>
				string.Equals(item.Tag as string, weaponId, StringComparison.OrdinalIgnoreCase));
			row.Cells["Selected"].Value = true;
			row.Cells["Count"].Value = "2x";
			InvokePrivate(child, "NotifyDraftStateChanged");
			Assert(!child.TryBuildPreset(out _, out _),
				"An incomplete count must remain invalid input instead of silently becoming an integer.");
			Assert(!GetPrivateField<Button>(parent, "_create").Enabled
				&& GetPrivateField<Button>(parent, "_resumeLoadoutPresetDraft").Enabled
				&& !GetPrivateField<Button>(parent, "_undoDraft").Enabled
				&& !GetPrivateField<Button>(parent, "_redoDraft").Enabled
				&& !templatePicker.Enabled
				&& (bool)(InvokePrivate(parent, "IsDraftDirty") ?? false),
				"A pending modal draft must block publication/template switching and expose a resumable dirty draft.");
			InvokePrivate(parent, "UndoDraftEdit");
			Assert(GetPrivateField<TextBox>(parent, "_name").Text == "R869 Modal Recovery Regression",
				"Programmatic parent Undo must not invalidate the separate pending modal draft transaction.");

			System.Windows.Forms.Timer timer = GetPrivateFieldFrom<System.Windows.Forms.Timer>(parent,
				"_draftRecoveryTimer");
			timer.Stop();
			timer.Interval = 25;
			timer.Start();
			Stopwatch wait = Stopwatch.StartNew();
			bool persisted = false;
			while (wait.Elapsed < TimeSpan.FromSeconds(4) && !persisted)
			{
				System.Windows.Forms.Application.DoEvents();
				if (store.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
					out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts, out _)
					&& drafts.Count == 1 && drafts[0].LocalId == "r869-modal-recovery")
				{
					savedDraft = drafts[0];
					persisted = true;
				}
				if (!persisted)
					Thread.Sleep(5);
			}
			timer.Stop();
			Assert(persisted, "The parent recovery timer must persist the live child-dialog draft.");
			Assert(store.TryLoad(session.PackageRoot, session.PackageId, packageShaAtOpen,
				savedDraft, out string payloadJson, out string loadReason),
				"The pending modal draft must be stored inside the matching parent recovery envelope: " + loadReason);
			using (JsonDocument payload = JsonDocument.Parse(payloadJson))
			{
				JsonElement pending = payload.RootElement.GetProperty("pendingLoadoutPreset");
				JsonElement entry = pending.GetProperty("entries").EnumerateArray().Single(item =>
					string.Equals(item.GetProperty("weaponId").GetString(), weaponId,
						StringComparison.OrdinalIgnoreCase));
				Assert(pending.GetProperty("targetPresetId").GetString() == existing.Id
					&& pending.GetProperty("id").GetString() == "r869_modal_edited"
					&& pending.GetProperty("name").GetString() == "R869 Unfinished Preset"
					&& entry.GetProperty("selected").GetBoolean()
					&& entry.GetProperty("countText").GetString() == "2x",
					"Recovery must preserve raw modal strings, selected weapon, invalid count text, and edited target identity.");
			}
			Assert(File.ReadAllBytes(Path.Combine(packageDirectory, "units.json")).SequenceEqual(unitsBefore)
				&& File.ReadAllBytes(Path.Combine(packageDirectory, "prices.json")).SequenceEqual(pricesBefore),
				"Saving an unfinished modal draft must leave the actual Core package byte-identical.");
		}

		Assert(store.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
			out IReadOnlyList<RecoveredUnitDefinitionDraft> recoveredDrafts, out _)
			&& recoveredDrafts.Count == 1,
			"A simulated abrupt parent-window loss must leave exactly one pending modal recovery point.");
		savedDraft = recoveredDrafts[0];
		using (var reopened = new UnitDefinitionAuthoringDialog(session, store,
			() => UnitDefinitionDraftExitChoice.Save))
		{
			reopened.CreateControl();
			object?[] restoreArgs = [savedDraft, null];
			Assert(InvokePrivate(reopened, "RestoreRecoveryDraft", restoreArgs) is true
				&& string.IsNullOrEmpty(restoreArgs[1] as string),
				"Reopening the parent document must recover its pending child draft: "
				+ (restoreArgs[1] as string ?? string.Empty));
			Assert(GetPrivateField<Button>(reopened, "_resumeLoadoutPresetDraft").Enabled,
				"The restored parent document must expose an explicit resume action.");
			LoadoutPresetAuthoringDraftState restoredPendingDraft =
				GetPrivateField<LoadoutPresetAuthoringDraftState>(reopened, "_pendingLoadoutPresetDraft");
			using LoadoutPresetAuthoringDialog resumedChild = (LoadoutPresetAuthoringDialog)(InvokePrivate(reopened,
				"CreateLoadoutPresetDialog", template, existing, restoredPendingDraft)
				?? throw new InvalidOperationException("The resumed modal factory returned no dialog."));
			resumedChild.CreateControl();
			TextBox resumedId = GetPrivateFieldFrom<TextBox>(resumedChild, "_id");
			TextBox resumedName = GetPrivateFieldFrom<TextBox>(resumedChild, "_name");
			DataGridView resumedGrid = GetPrivateFieldFrom<DataGridView>(resumedChild, "_entries");
			DataGridViewRow resumedRow = resumedGrid.Rows.Cast<DataGridViewRow>().Single(item =>
				string.Equals(item.Tag as string, weaponId, StringComparison.OrdinalIgnoreCase));
			Assert(resumedId.Text == "r869_modal_edited" && resumedName.Text == "R869 Unfinished Preset"
				&& resumedRow.Cells["Selected"].Value is true
				&& Convert.ToString(resumedRow.Cells["Count"].Value) == "2x"
				&& !resumedChild.TryBuildPreset(out _, out _),
				"Continuing the modal draft must restore all fields and keep invalid raw input invalid.");
			resumedRow.Cells["Count"].Value = "2";
			Assert(resumedChild.TryBuildPreset(out LoadoutPreset corrected, out string buildReason)
				&& corrected.Id == "r869_modal_edited" && corrected.Entries.Single().Count == 2,
				"Once corrected, the resumed form must use the existing Core preset validator: " + buildReason);
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(reopened, "_draftRecoveryTimer").Stop();
		}
		Console.WriteLine("UNIT-AUTHORING-LOADOUT-MODAL-RECOVERY autosave=true crashReopen=true rawInvalidInput=true targetIdentity=true packageUnchanged=true");
	}

	internal static int RunUnitDefinitionDraftRecoveryCrashChild(string[] args)
	{
		if (args.Length != 5)
			return 2;

		try
		{
			string packageRoot = args[1];
			string packageId = args[2];
			string recoveryRoot = args[3];
			string readyFilePath = args[4];
			if (!PriceProfileEditorSession.TryOpen(packageRoot, packageId,
				out PriceProfileEditorSession? session, out string reason,
				Path.Combine(recoveryRoot, "child-backups")) || session is null)
			{
				Console.Error.WriteLine("UNIT-DRAFT-CRASH-CHILD open failed: " + reason);
				return 3;
			}

			UnitDefinition template = session.GetUnitTemplates().First(unit =>
				unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter
				&& unit.Hardpoints > 0
				&& unit.CompatibleWeaponIds.Any(weaponId => session.Catalog.TryGetWeapon(weaponId,
					out WeaponDefinition weapon) && weapon.Role != WeaponRole.Gun));
			string weaponId = template.CompatibleWeaponIds.First(id =>
				session.Catalog.TryGetWeapon(id, out WeaponDefinition weapon) && weapon.Role != WeaponRole.Gun);
			var existing = new LoadoutPreset("r870_crash_existing", "R870 Existing Preset",
				"Existing preset retained in the interrupted unit document.",
				Array.AsReadOnly([new LoadoutEntry(weaponId, 1)]));
			var store = new UnitDefinitionDraftRecoveryStore(recoveryRoot);
			using var parent = new UnitDefinitionAuthoringDialog(session, store);
			parent.CreateControl();
			ComboBox templatePicker = GetPrivateField<ComboBox>(parent, "_template");
			int templateIndex = FindTemplateIndex(templatePicker, template.Id);
			if (templateIndex < 0)
				throw new InvalidOperationException("The selected Core aviation template is missing from the authoring form.");
			templatePicker.SelectedIndex = templateIndex;
			GetPrivateField<TextBox>(parent, "_localId").Text = "r870_process_crash_recovery";
			GetPrivateField<TextBox>(parent, "_name").Text = "R870 Process Crash Recovery";
			if (!parent.TryUpsertAuthoredLoadoutPreset(existing, null, out reason))
				throw new InvalidOperationException("The seeded Core-compatible preset could not be added: " + reason);

			using LoadoutPresetAuthoringDialog child = (LoadoutPresetAuthoringDialog)(InvokePrivate(parent,
				"CreateLoadoutPresetDialog", template, existing, null)
				?? throw new InvalidOperationException("The production loadout dialog factory returned no form."));
			child.CreateControl();
			GetPrivateFieldFrom<TextBox>(child, "_id").Text = "r870_crash_edited";
			GetPrivateFieldFrom<TextBox>(child, "_name").Text = "R870 Interrupted Edit";
			GetPrivateFieldFrom<TextBox>(child, "_description").Text = "Must survive a hard process termination.";
			DataGridView grid = GetPrivateFieldFrom<DataGridView>(child, "_entries");
			DataGridViewRow row = grid.Rows.Cast<DataGridViewRow>().Single(item =>
				string.Equals(item.Tag as string, weaponId, StringComparison.OrdinalIgnoreCase));
			row.Cells["Selected"].Value = true;
			row.Cells["Count"].Value = "3x";
			InvokePrivate(child, "NotifyDraftStateChanged");

			System.Windows.Forms.Timer timer = GetPrivateFieldFrom<System.Windows.Forms.Timer>(parent,
				"_draftRecoveryTimer");
			timer.Stop();
			timer.Interval = 25;
			timer.Start();
			Stopwatch wait = Stopwatch.StartNew();
			RecoveredUnitDefinitionDraft? saved = null;
			while (wait.Elapsed < TimeSpan.FromSeconds(30) && saved is null)
			{
				System.Windows.Forms.Application.DoEvents();
				if (store.TryListMatching(session.PackageRoot, session.PackageId, session.PackageContentSha256,
					out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts, out _)
					&& drafts.Count == 1 && drafts[0].LocalId == "r870_process_crash_recovery")
					saved = drafts[0];
				if (saved is null)
					Thread.Sleep(5);
			}
			if (saved is null)
				throw new TimeoutException("The production autosave timer did not persist the interrupted unit document.");
			timer.Stop();
			Directory.CreateDirectory(Path.GetDirectoryName(readyFilePath)!);
			string readyTempPath = readyFilePath + ".pending";
			File.WriteAllText(readyTempPath, JsonSerializer.Serialize(new
			{
				draftId = saved.DraftId,
				packageRoot = session.PackageRoot,
				packageId = session.PackageId,
				contentSha256 = session.PackageContentSha256,
				pendingTargetPresetId = existing.Id,
				pendingCountText = "3x"
			}));
			File.Move(readyTempPath, readyFilePath);
			Console.WriteLine($"UNIT-AUTHORING-CRASH-CHILD ready=true draft={saved.DraftId}");
			Console.Out.Flush();
			while (true)
			{
				System.Windows.Forms.Application.DoEvents();
				Thread.Sleep(10);
			}
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("UNIT-DRAFT-CRASH-CHILD failed: " + exception);
			return 9;
		}
	}

	private static void RunUnitDefinitionDraftProcessCrashRecoveryRegression(string recoveryRoot)
	{
		const string packageId = "r870processcrash";
		string caseRoot = Path.Combine(recoveryRoot, "unit-definition-process-crash");
		string packageRoot = Path.Combine(caseRoot, "packages");
		string storeRoot = Path.Combine(caseRoot, "recovery");
		string readyFilePath = Path.Combine(caseRoot, "writer-ready.json");
		string backupRoot = Path.Combine(caseRoot, "backups");
		Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, packageId,
			"R870 Unit Authoring Process Crash Recovery", out PriceProfileEditorSession? created,
			out string reason, backupRoot) && created is not null,
			"Process-level recovery must begin from a real Core-valid authoring data package: " + reason);
		string packageDirectory = Path.Combine(packageRoot, packageId);
		string unitsPath = Path.Combine(packageDirectory, "units.json");
		string pricesPath = Path.Combine(packageDirectory, "prices.json");
		bool unitsFileExistedBefore = File.Exists(unitsPath);
		byte[]? unitsBefore = unitsFileExistedBefore ? File.ReadAllBytes(unitsPath) : null;
		byte[] pricesBefore = File.ReadAllBytes(pricesPath);
		string packageContentSha256Before = created!.PackageContentSha256;
		string assemblyPath = typeof(PriceProfileEditorSelfTest).Assembly.Location;
		var startInfo = new ProcessStartInfo("dotnet")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			WorkingDirectory = Environment.CurrentDirectory
		};
		startInfo.ArgumentList.Add(assemblyPath);
		startInfo.ArgumentList.Add("--unit-definition-authoring-recovery-crash-child");
		startInfo.ArgumentList.Add(packageRoot);
		startInfo.ArgumentList.Add(packageId);
		startInfo.ArgumentList.Add(storeRoot);
		startInfo.ArgumentList.Add(readyFilePath);
		startInfo.Environment["DOTNET_PROCESSOR_COUNT"] = "1";

		Process? writer = null;
		try
		{
			writer = Process.Start(startInfo)
				?? throw new InvalidOperationException("The unit recovery-writer child process could not start.");
			writer.ProcessorAffinity = (IntPtr)1;
			Stopwatch wait = Stopwatch.StartNew();
			while (!File.Exists(readyFilePath))
			{
				if (writer.HasExited)
					throw new InvalidOperationException($"The unit recovery-writer exited before signaling a durable draft (exit={writer.ExitCode}).");
				if (wait.Elapsed > TimeSpan.FromSeconds(35))
					throw new TimeoutException("The unit recovery-writer did not reach the autosaved state within 35 seconds.");
				Thread.Sleep(25);
			}

			using JsonDocument ready = JsonDocument.Parse(File.ReadAllText(readyFilePath));
			string draftId = ready.RootElement.GetProperty("draftId").GetString() ?? string.Empty;
			string readyPackageId = ready.RootElement.GetProperty("packageId").GetString() ?? string.Empty;
			string contentSha256 = ready.RootElement.GetProperty("contentSha256").GetString() ?? string.Empty;
			string targetPresetId = ready.RootElement.GetProperty("pendingTargetPresetId").GetString() ?? string.Empty;
			string countText = ready.RootElement.GetProperty("pendingCountText").GetString() ?? string.Empty;
			Assert(!writer.HasExited && writer.ProcessorAffinity == (IntPtr)1
				&& !string.IsNullOrWhiteSpace(draftId) && readyPackageId == packageId
				&& contentSha256 == packageContentSha256Before
				&& targetPresetId == "r870_crash_existing" && countText == "3x",
				"The child must remain alive after the actual timer saved the target package and pending modal input within the CPU limit.");

			writer.Kill(entireProcessTree: true);
			Assert(writer.WaitForExit(10_000) && writer.ExitCode != 0,
				"The autosave writer must be force-terminated rather than allowed to shut down normally.");

			Assert(PriceProfileEditorSession.TryOpen(packageRoot, packageId,
				out PriceProfileEditorSession? reopenedSession, out reason, backupRoot)
				&& reopenedSession is not null,
				"The original Core package must reopen after the author process is killed: " + reason);
			PriceProfileEditorSession recoveredSession = reopenedSession!;
			var store = new UnitDefinitionDraftRecoveryStore(storeRoot);
			Assert(store.TryListMatching(packageRoot, packageId, recoveredSession.PackageContentSha256,
				out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts, out IReadOnlyList<string> warnings)
				&& warnings.Count == 0 && drafts.Count == 1 && drafts[0].DraftId == draftId
				&& drafts[0].LocalId == "r870_process_crash_recovery"
				&& Directory.EnumerateFiles(storeRoot, "*", SearchOption.TopDirectoryOnly).Count() == 1,
				"After hard process termination, the existing recovery store must discover exactly the flushed draft without stale temporary files: "
				+ string.Join("; ", warnings));
			RecoveredUnitDefinitionDraft recovered = drafts[0];
			Assert(store.TryLoad(packageRoot, packageId, recoveredSession.PackageContentSha256,
				recovered, out string payloadJson, out reason),
				"The post-crash recovery envelope must pass its package/SHA integrity check: " + reason);
			using (JsonDocument payload = JsonDocument.Parse(payloadJson))
			{
				JsonElement pending = payload.RootElement.GetProperty("pendingLoadoutPreset");
				JsonElement entry = pending.GetProperty("entries").EnumerateArray().Single(item =>
					item.GetProperty("selected").GetBoolean());
				Assert(pending.GetProperty("targetPresetId").GetString() == targetPresetId
					&& entry.GetProperty("countText").GetString() == countText,
					"The atomically saved child modal must retain its original target and incomplete count after a real process death.");
			}

		UnitDefinition template = recoveredSession.GetUnitTemplates().First(unit =>
			unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter
			&& unit.Hardpoints > 0
			&& unit.CompatibleWeaponIds.Any(weaponId => recoveredSession.Catalog.TryGetWeapon(weaponId,
				out WeaponDefinition weapon) && weapon.Role != WeaponRole.Gun));
		string weaponId = template.CompatibleWeaponIds.First(id =>
		recoveredSession.Catalog.TryGetWeapon(id, out WeaponDefinition weapon) && weapon.Role != WeaponRole.Gun);
		using (var restored = new UnitDefinitionAuthoringDialog(recoveredSession, store))
		{
			restored.CreateControl();
			object?[] restoreArgs = [recovered, null];
			Assert(InvokePrivate(restored, "RestoreRecoveryDraft", restoreArgs) is true
				&& GetPrivateField<Button>(restored, "_resumeLoadoutPresetDraft").Enabled,
				"A new editor process must restore the interrupted unit document and expose the resume command: "
				+ (restoreArgs[1] as string ?? string.Empty));
			LoadoutPresetAuthoringDraftState pending =
				GetPrivateField<LoadoutPresetAuthoringDraftState>(restored, "_pendingLoadoutPresetDraft");
			LoadoutPreset existing = GetPrivateField<List<LoadoutPreset>>(restored, "_authoredLoadoutPresets")
				.Single(preset => preset.Id == targetPresetId);
			using LoadoutPresetAuthoringDialog resumedChild = (LoadoutPresetAuthoringDialog)(InvokePrivate(restored,
				"CreateLoadoutPresetDialog", template, existing, pending)
				?? throw new InvalidOperationException("The recovered child modal could not be recreated."));
			resumedChild.CreateControl();
			DataGridView resumedGrid = GetPrivateFieldFrom<DataGridView>(resumedChild, "_entries");
			DataGridViewRow resumedRow = resumedGrid.Rows.Cast<DataGridViewRow>().Single(item =>
				string.Equals(item.Tag as string, weaponId, StringComparison.OrdinalIgnoreCase));
			Assert(GetPrivateFieldFrom<TextBox>(resumedChild, "_id").Text == "r870_crash_edited"
				&& resumedRow.Cells["Selected"].Value is true
				&& Convert.ToString(resumedRow.Cells["Count"].Value) == "3x"
				&& !resumedChild.TryBuildPreset(out _, out _)
				&& File.Exists(unitsPath) == unitsFileExistedBefore
				&& (!unitsFileExistedBefore || File.ReadAllBytes(unitsPath).SequenceEqual(unitsBefore!))
				&& File.ReadAllBytes(pricesPath).SequenceEqual(pricesBefore),
				"The actual resumed child editor must preserve and reject its invalid raw count without changing the Core package files or publishing a new units.json.");
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(restored, "_draftRecoveryTimer").Stop();
		}
		Console.WriteLine($"UNIT-AUTHORING-RECOVERY-PROCESS abruptKill=true restartDiscovery=true modalResume=true rawInput={countText} packageBytes=UNCHANGED affinity=0x1 id={packageId} PASS");
		}
		finally
		{
			if (writer is not null)
			{
				if (!writer.HasExited)
				{
					writer.Kill(entireProcessTree: true);
					writer.WaitForExit(10_000);
				}
				writer.Dispose();
			}
		}
	}

	internal static int RunPriceProfileDraftRecoveryCrashChild(string[] args)
	{
		if (args.Length != 5)
			return 2;

		try
		{
			string packageRoot = args[1];
			string packageId = args[2];
			string recoveryRoot = args[3];
			string readyFilePath = args[4];
			var store = new PriceProfileDraftRecoveryStore(recoveryRoot);
			using var form = new PriceProfileEditorForm(store);
			form.CreateControl();
			GetPrivateFieldFrom<TextBox>(form, "_rootPath").Text = packageRoot;
			InvokePrivate(form, "RefreshPackageList");
			PriceProfileEditorSession session = GetPrivateFieldFrom<PriceProfileEditorSession>(form, "_session");
			SelectPriceEditorDefinition(form, "f35a");
			if (!session.TryGetUnitPrice("f35a", out _)
				|| !string.Equals(GetPrivateFieldFrom<string>(form, "_selectedDefinitionId"), "f35a",
					StringComparison.OrdinalIgnoreCase))
				throw new InvalidOperationException("The production price editor did not open the Core F-35A profile.");

			PriceProfileFormDraft expected = CreateR871PriceRecoveryDraft();
			GetPrivateFieldFrom<NumericUpDown>(form, "_price").Value = 241_250_000;
			GetPrivateFieldFrom<ComboBox>(form, "_evidence").SelectedItem = CostEvidenceKind.Estimated;
			GetPrivateFieldFrom<NumericUpDown>(form, "_referenceLow").Value = 235_000_000;
			GetPrivateFieldFrom<NumericUpDown>(form, "_referenceHigh").Value = 250_000_000;
			GetPrivateFieldFrom<NumericUpDown>(form, "_referenceYear").Value = 2024;
			GetPrivateFieldFrom<NumericUpDown>(form, "_referenceQuantity").Value = 3;
			GetPrivateFieldFrom<TextBox>(form, "_currency").Text = "USD";
			GetPrivateFieldFrom<TextBox>(form, "_sourceUrl").Text = "https://example.invalid/r871-price-recovery";
			GetPrivateFieldFrom<TextBox>(form, "_accessDate").Text = "2026-10-29";
			GetPrivateFieldFrom<TextBox>(form, "_referenceBasis").Text = "FY2024 aircraft unit procurement";
			GetPrivateFieldFrom<TextBox>(form, "_methodology").Text = "R871 hard-kill recovery regression.";
			GetPrivateFieldFrom<TextBox>(form, "_costType").Text = "Estimated game-only platform value";
			GetPrivateFieldFrom<TextBox>(form, "_inclusions").Text = "Platform only; no operating costs.";

			System.Windows.Forms.Timer timer = GetPrivateFieldFrom<System.Windows.Forms.Timer>(form, "_draftRecoveryTimer");
			timer.Stop();
			timer.Interval = 25;
			timer.Start();
			Stopwatch wait = Stopwatch.StartNew();
			PriceProfileFormDraft? savedDraft = null;
			string loadReason = string.Empty;
			while (wait.Elapsed < TimeSpan.FromSeconds(30) && savedDraft is null)
			{
				System.Windows.Forms.Application.DoEvents();
				if (store.TryLoad(packageRoot, packageId, session.PackageContentSha256,
					out IReadOnlyList<PriceProfileFormDraft> drafts, out bool found, out loadReason)
					&& found && drafts.Count == 1 && drafts[0] == expected)
					savedDraft = drafts[0];
				if (savedDraft is null)
					Thread.Sleep(5);
			}
			if (savedDraft is null)
				throw new TimeoutException("The real price-editor autosave timer did not persist the complete F-35A draft: " + loadReason);
			timer.Stop();
			Directory.CreateDirectory(Path.GetDirectoryName(readyFilePath)!);
			string readyTempPath = readyFilePath + ".pending";
			File.WriteAllText(readyTempPath, JsonSerializer.Serialize(new
			{
				packageRoot = session.PackageRoot,
				packageId = session.PackageId,
				packageContentSha256 = session.PackageContentSha256,
				draft = savedDraft
			}));
			File.Move(readyTempPath, readyFilePath);
			Console.WriteLine($"PRICE-AUTHORING-CRASH-CHILD ready=true package={packageId} definition=f35a");
			Console.Out.Flush();
			while (true)
			{
				System.Windows.Forms.Application.DoEvents();
				Thread.Sleep(10);
			}
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("PRICE-DRAFT-CRASH-CHILD failed: " + exception);
			return 9;
		}
	}

	private static void RunPriceProfileDraftProcessCrashRecoveryRegression(string recoveryRoot)
	{
		const string packageId = "r871pricecrash";
		string caseRoot = Path.Combine(recoveryRoot, "price-profile-process-crash");
		string packageRoot = Path.Combine(caseRoot, "packages");
		string storeRoot = Path.Combine(caseRoot, "recovery");
		string readyFilePath = Path.Combine(caseRoot, "writer-ready.json");
		string backupRoot = Path.Combine(caseRoot, "backups");
		Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, packageId,
			"R871 Price Profile Process Crash Recovery", out PriceProfileEditorSession? created,
			out string reason, backupRoot) && created is not null,
			"Process-level price recovery must start from a Core-valid authoring package: " + reason);
		UnitCostProfile baseline = new("f35a", 240_000_000, CostEvidenceKind.Estimated,
			null, null, null, string.Empty, string.Empty, "R871 baseline profile.",
			ReferenceCostType: "Estimated game-only platform value", ReferenceInclusions: "Platform only.");
		Assert(created!.TrySave(baseline, out reason),
			"The isolated package must contain a real Core-approved F-35A price before the editor process starts: " + reason);
		string packageDirectory = Path.Combine(packageRoot, packageId);
		string pricesPath = Path.Combine(packageDirectory, "prices.json");
		string manifestPath = Path.Combine(packageDirectory, "manifest.json");
		byte[] pricesBefore = File.ReadAllBytes(pricesPath);
		byte[] manifestBefore = File.ReadAllBytes(manifestPath);
		string packageContentSha256Before = created.PackageContentSha256;
		PriceProfileFormDraft expected = CreateR871PriceRecoveryDraft();

		string assemblyPath = typeof(PriceProfileEditorSelfTest).Assembly.Location;
		var startInfo = new ProcessStartInfo("dotnet")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			WorkingDirectory = Environment.CurrentDirectory
		};
		startInfo.ArgumentList.Add(assemblyPath);
		startInfo.ArgumentList.Add("--price-profile-authoring-recovery-crash-child");
		startInfo.ArgumentList.Add(packageRoot);
		startInfo.ArgumentList.Add(packageId);
		startInfo.ArgumentList.Add(storeRoot);
		startInfo.ArgumentList.Add(readyFilePath);
		startInfo.Environment["DOTNET_PROCESSOR_COUNT"] = "1";

		Process? writer = null;
		try
		{
			writer = Process.Start(startInfo)
				?? throw new InvalidOperationException("The isolated price-authoring child process could not start.");
			writer.ProcessorAffinity = (IntPtr)1;
			Stopwatch wait = Stopwatch.StartNew();
			while (!File.Exists(readyFilePath))
			{
				if (writer.HasExited)
					throw new InvalidOperationException($"The price recovery writer exited before signaling its durable draft (exit={writer.ExitCode}).");
				if (wait.Elapsed > TimeSpan.FromSeconds(35))
					throw new TimeoutException("The price recovery writer did not reach an autosaved state within 35 seconds.");
				Thread.Sleep(25);
			}

			using JsonDocument ready = JsonDocument.Parse(File.ReadAllText(readyFilePath));
			string readyPackageRoot = ready.RootElement.GetProperty("packageRoot").GetString() ?? string.Empty;
			string readyPackageId = ready.RootElement.GetProperty("packageId").GetString() ?? string.Empty;
			string readyPackageSha = ready.RootElement.GetProperty("packageContentSha256").GetString() ?? string.Empty;
			PriceProfileFormDraft readyDraft = JsonSerializer.Deserialize<PriceProfileFormDraft>(
				ready.RootElement.GetProperty("draft").GetRawText())
				?? throw new InvalidDataException("The price writer ready marker contained no serialized draft.");
			Assert(!writer.HasExited && writer.ProcessorAffinity == (IntPtr)1
				&& readyPackageRoot == Path.GetFullPath(packageRoot) && readyPackageId == packageId
				&& readyPackageSha == packageContentSha256Before && readyDraft == expected,
				"The live child must signal a real timer-written draft bound to the exact package root, ID, and Core content SHA within the CPU cap.");
			writer.Kill(entireProcessTree: true);
			Assert(writer.WaitForExit(10_000) && writer.ExitCode != 0,
				"The price autosave writer must be force-terminated instead of closing normally.");

			Assert(PriceProfileEditorSession.TryOpen(packageRoot, packageId,
				out PriceProfileEditorSession? reopenedSession, out reason, backupRoot)
				&& reopenedSession is not null && reopenedSession.PackageContentSha256 == packageContentSha256Before,
				"The exact Core package must reopen with its original content identity after the writer is killed: " + reason);
			PriceProfileEditorSession recoveredSession = reopenedSession!;
			var store = new PriceProfileDraftRecoveryStore(storeRoot);
			Assert(store.TryLoad(packageRoot, packageId, recoveredSession.PackageContentSha256,
				out IReadOnlyList<PriceProfileFormDraft> recoveredDrafts, out bool found, out reason)
				&& found && recoveredDrafts.SequenceEqual([expected])
				&& Directory.EnumerateFiles(storeRoot, "*", SearchOption.TopDirectoryOnly).Count() == 1,
				"After abrupt process termination, the existing price store must load exactly the flushed complete draft with no stale temporary file: " + reason);

			using (var resumed = new PriceProfileEditorForm(store))
			{
				resumed.CreateControl();
				GetPrivateFieldFrom<TextBox>(resumed, "_rootPath").Text = packageRoot;
				InvokePrivate(resumed, "RefreshPackageList");
				SelectPriceEditorDefinition(resumed, "f35a");
				Assert(GetPrivateFieldFrom<NumericUpDown>(resumed, "_price").Value == 241_250_000
					&& GetPrivateFieldFrom<ComboBox>(resumed, "_evidence").SelectedItem?.ToString() == "Estimated"
					&& GetPrivateFieldFrom<NumericUpDown>(resumed, "_referenceLow").Value == 235_000_000
					&& GetPrivateFieldFrom<NumericUpDown>(resumed, "_referenceHigh").Value == 250_000_000
					&& GetPrivateFieldFrom<NumericUpDown>(resumed, "_referenceYear").Value == 2024
					&& GetPrivateFieldFrom<NumericUpDown>(resumed, "_referenceQuantity").Value == 3
					&& GetPrivateFieldFrom<TextBox>(resumed, "_currency").Text == expected.Currency
					&& GetPrivateFieldFrom<TextBox>(resumed, "_sourceUrl").Text == expected.SourceUrl
					&& GetPrivateFieldFrom<TextBox>(resumed, "_accessDate").Text == expected.AccessDate
					&& GetPrivateFieldFrom<TextBox>(resumed, "_referenceBasis").Text == expected.ReferenceBasis
					&& GetPrivateFieldFrom<TextBox>(resumed, "_methodology").Text == expected.Methodology
					&& GetPrivateFieldFrom<TextBox>(resumed, "_costType").Text == expected.CostType
					&& GetPrivateFieldFrom<TextBox>(resumed, "_inclusions").Text == expected.Inclusions
					&& File.ReadAllBytes(pricesPath).SequenceEqual(pricesBefore)
					&& File.ReadAllBytes(manifestPath).SequenceEqual(manifestBefore),
					"The production price editor must restore every form field after process death without publishing into the Core package.");
				GetPrivateFieldFrom<System.Windows.Forms.Timer>(resumed, "_draftRecoveryTimer").Stop();
			}
		Console.WriteLine($"PRICE-AUTHORING-RECOVERY-PROCESS abruptKill=true restartDiscovery=true productionFormResume=true fields=15 packageBytes=UNCHANGED affinity=0x1 id={packageId} PASS");
		}
		finally
		{
			if (writer is not null)
			{
				if (!writer.HasExited)
				{
					writer.Kill(entireProcessTree: true);
					writer.WaitForExit(10_000);
				}
				writer.Dispose();
			}
		}
	}

	private static PriceProfileFormDraft CreateR871PriceRecoveryDraft() => new(
		"f35a", true, "241250000", "Estimated", "235000000", "250000000", "2024", "3", "USD",
		"https://example.invalid/r871-price-recovery", "2026-10-29", "FY2024 aircraft unit procurement",
		"R871 hard-kill recovery regression.", "Estimated game-only platform value", "Platform only; no operating costs.");

	public static int RunPriceProfileDraftMultiPackageIsolationSelfTest()
	{
		string temporaryRoot = Path.Combine(Path.GetTempPath(), "SADPricePackageSwitchTest_" + Guid.NewGuid().ToString("N"));
		try
		{
			RunPriceProfileDraftMultiPackageSwitchIsolationRegression(temporaryRoot);
			return 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("PRICE PROFILE MULTI-PACKAGE SELF-TEST FAILED: " + exception);
			return 1;
		}
		finally
		{
			if (Directory.Exists(temporaryRoot))
				Directory.Delete(temporaryRoot, recursive: true);
		}
	}

	private static void RunPriceProfileDraftMultiPackageSwitchIsolationRegression(string recoveryRoot)
	{
		const string sharedPackageIdA = "r872alpha";
		const string sharedPackageIdB = "r872bravo";
		string packageRootA = Path.Combine(recoveryRoot, "price-switch-root-a");
		string packageRootB = Path.Combine(recoveryRoot, "price-switch-root-b");
		string storeRoot = Path.Combine(recoveryRoot, "price-switch-recovery");
		string backupRoot = Path.Combine(recoveryRoot, "price-switch-backups");
		PriceProfileEditorSession packageA = CreateR872PricePackage(packageRootA, sharedPackageIdA,
			"R872 Alpha Package", 231_000_000, backupRoot);
		PriceProfileEditorSession packageB = CreateR872PricePackage(packageRootA, sharedPackageIdB,
			"R872 Bravo Package", 262_000_000, backupRoot);
		PriceProfileEditorSession packageOtherRoot = CreateR872PricePackage(packageRootB, sharedPackageIdA,
			"R872 Alpha Package In Another Root", 293_000_000, backupRoot);
		Assert(packageA.PackageContentSha256 != packageB.PackageContentSha256
			&& packageA.PackageContentSha256 != packageOtherRoot.PackageContentSha256
			&& packageA.PackageRoot != packageOtherRoot.PackageRoot,
			"The isolation regression requires distinct Core content identities and two package roots sharing one package ID.");

		string packageDirectoryA = Path.Combine(packageRootA, sharedPackageIdA);
		string packageDirectoryB = Path.Combine(packageRootA, sharedPackageIdB);
		string packageDirectoryOtherRoot = Path.Combine(packageRootB, sharedPackageIdA);
		(string Directory, Dictionary<string, byte[]> Files)[] packageSnapshots =
		[
			(packageDirectoryA, CapturePricePackageBytes(packageDirectoryA)),
			(packageDirectoryB, CapturePricePackageBytes(packageDirectoryB)),
			(packageDirectoryOtherRoot, CapturePricePackageBytes(packageDirectoryOtherRoot))
		];
		PriceProfileFormDraft draftA = CreateR872PriceDraft(311_000_000, 300_000_000, 322_000_000,
			2024, 2, "root-a-alpha");
		PriceProfileFormDraft draftB = CreateR872PriceDraft(423_000_000, 410_000_000, 435_000_000,
			2025, 4, "root-a-bravo");
		PriceProfileFormDraft draftOtherRoot = CreateR872PriceDraft(537_000_000, 520_000_000, 550_000_000,
			2026, 6, "root-b-alpha");
		PriceProfileDraftRecoveryStore store = new(storeRoot);

		using (PriceProfileEditorForm form = new(store))
		{
			form.CreateControl();
			GetPrivateFieldFrom<TextBox>(form, "_rootPath").Text = packageRootA;
			InvokePrivate(form, "RefreshPackageList");
			SelectPriceEditorPackage(form, sharedPackageIdA);
			SelectPriceEditorDefinition(form, "f35a");
			SetPriceEditorDraftControls(form, draftA);
			PriceProfileFormDraft capturedA = CapturePriceEditorDraft(form);
			Assert(capturedA == draftA,
				$"The hidden production form must accept all 15 distinct Alpha draft fields before switching packages. Expected={draftA}; actual={capturedA}");

			SelectPriceEditorPackage(form, sharedPackageIdB);
			Assert(store.TryLoad(packageRootA, sharedPackageIdA, packageA.PackageContentSha256,
				out IReadOnlyList<PriceProfileFormDraft> storedA, out bool foundA, out string reason)
				&& foundA && storedA.SequenceEqual([draftA]),
				"Switching the production package selector must persist Alpha against its own root, ID, and content SHA: " + reason);
			Assert(store.TryLoad(packageRootA, sharedPackageIdB, packageB.PackageContentSha256,
				out IReadOnlyList<PriceProfileFormDraft> unexpectedB, out bool foundUnexpectedB, out reason)
				&& !foundUnexpectedB && unexpectedB.Count == 0,
				"Alpha's unpublished fields must not appear in Bravo when both packages share a root.");
			SelectPriceEditorDefinition(form, "f35a");
			SetPriceEditorDraftControls(form, draftB);
			Assert(CapturePriceEditorDraft(form) == draftB,
				"Bravo must have an independent 15-field draft before the reverse package switch.");
			SelectPriceEditorPackage(form, sharedPackageIdA);
			Assert(CapturePriceEditorDraft(form) == draftA,
				"Switching back must restore Alpha's own controls rather than Bravo's draft.");
			SelectPriceEditorPackage(form, sharedPackageIdB);
			Assert(CapturePriceEditorDraft(form) == draftB,
				"Switching to Bravo again must restore Bravo's own controls rather than Alpha's draft.");

			GetPrivateFieldFrom<TextBox>(form, "_rootPath").Text = packageRootB;
			InvokePrivate(form, "RefreshPackageList");
			Assert(ActivePricePackageMatches(form, packageOtherRoot),
				"Changing package root in the same form must load the Core package from the new root.");
			Assert(store.TryLoad(packageRootB, sharedPackageIdA, packageOtherRoot.PackageContentSha256,
				out IReadOnlyList<PriceProfileFormDraft> crossRootDrafts, out bool crossRootFound, out reason)
				&& !crossRootFound && crossRootDrafts.Count == 0,
				"A same-ID package in another root must not inherit the first root's recovery document: " + reason);
			SelectPriceEditorDefinition(form, "f35a");
			Assert(CapturePriceEditorDraft(form) != draftA && CapturePriceEditorDraft(form) != draftB,
				"The second root must display its own baseline, not either package's unpublished draft from the first root.");
			SetPriceEditorDraftControls(form, draftOtherRoot);
			Assert(CapturePriceEditorDraft(form) == draftOtherRoot,
				"The same-ID package in the second root must accept a distinct unpublished draft.");

			GetPrivateFieldFrom<TextBox>(form, "_rootPath").Text = packageRootA;
			InvokePrivate(form, "RefreshPackageList");
			SelectPriceEditorPackage(form, sharedPackageIdA);
			Assert(ActivePricePackageMatches(form, packageA)
				&& CapturePriceEditorDraft(form) == draftA,
				"Returning to the first root must restore its Alpha state, not the same-ID package from the other root.");
			SelectPriceEditorPackage(form, sharedPackageIdB);
			Assert(ActivePricePackageMatches(form, packageB)
				&& CapturePriceEditorDraft(form) == draftB,
				"The first root's Bravo state must remain isolated after cross-root switching.");

			GetPrivateFieldFrom<TextBox>(form, "_rootPath").Text = packageRootB;
			InvokePrivate(form, "RefreshPackageList");
			Assert(ActivePricePackageMatches(form, packageOtherRoot)
				&& CapturePriceEditorDraft(form) == draftOtherRoot,
				"Returning to the second root must restore its own same-ID draft and matching Core content SHA.");
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(form, "_draftRecoveryTimer").Stop();
		}

		Assert(store.TryLoad(packageRootA, sharedPackageIdA, packageA.PackageContentSha256,
			out IReadOnlyList<PriceProfileFormDraft> finalA, out bool finalAFound, out string finalReasonA)
			&& finalAFound && finalA.SequenceEqual([draftA]),
			"The final recovery store must retain only Alpha's matching package-root/ID/SHA draft: " + finalReasonA);
		Assert(store.TryLoad(packageRootA, sharedPackageIdB, packageB.PackageContentSha256,
			out IReadOnlyList<PriceProfileFormDraft> finalB, out bool finalBFound, out string finalReasonB)
			&& finalBFound && finalB.SequenceEqual([draftB]),
			"The final recovery store must retain Bravo's independent package-root/ID/SHA draft: " + finalReasonB);
		Assert(store.TryLoad(packageRootB, sharedPackageIdA, packageOtherRoot.PackageContentSha256,
			out IReadOnlyList<PriceProfileFormDraft> finalOtherRoot, out bool finalOtherRootFound, out string finalReasonOtherRoot)
			&& finalOtherRootFound && finalOtherRoot.SequenceEqual([draftOtherRoot]),
			"The final recovery store must retain the same-ID second-root draft under its distinct identity: " + finalReasonOtherRoot);
		Assert(packageSnapshots.All(snapshot => PricePackageBytesMatch(snapshot.Directory, snapshot.Files)),
			"Switching and recovering unpublished price drafts must leave every file in all three published Core packages byte-for-byte unchanged.");
		Console.WriteLine("PRICE-AUTHORING-MULTI-PACKAGE-ISOLATION packages=3 packageIds=2 roots=2 fieldsPerDraft=15 switchBackAndForth=true rootIdShaBound=true packageBytes=UNCHANGED productionForm=true PASS");
	}

	private static PriceProfileEditorSession CreateR872PricePackage(string packageRoot, string packageId,
		string packageName, long baselinePrice, string backupRoot)
	{
		Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, packageId, packageName,
			out PriceProfileEditorSession? created, out string reason, backupRoot) && created is not null,
			$"R872 must create a Core-valid package {packageId}: {reason}");
		UnitCostProfile baseline = new("f35a", baselinePrice, CostEvidenceKind.Estimated,
			null, null, null, string.Empty, string.Empty, "R872 package-specific installed baseline.",
			ReferenceCostType: "Estimated game-only platform value", ReferenceInclusions: "Platform only.");
		Assert(created!.TrySave(baseline, out reason),
			$"R872 must store a Core-validated F-35A baseline in package {packageId}: {reason}");
		Assert(PriceProfileEditorSession.TryOpen(packageRoot, packageId,
			out PriceProfileEditorSession? reopened, out reason, backupRoot) && reopened is not null,
			$"R872 must reopen package {packageId} through the shared Core loader: {reason}");
		return reopened!;
	}

	private static PriceProfileFormDraft CreateR872PriceDraft(long price, long low, long high,
		int year, int quantity, string identity) => new(
		"f35a", true, price.ToString(System.Globalization.CultureInfo.InvariantCulture), "Estimated",
		low.ToString(System.Globalization.CultureInfo.InvariantCulture),
		high.ToString(System.Globalization.CultureInfo.InvariantCulture), year.ToString(), quantity.ToString(), "USD",
		"https://example.invalid/" + identity, "2026-10-29", "R872 package identity " + identity,
		"Unpublished package-switch regression draft for " + identity + ".",
		"Estimated game-only platform value", "Platform only; draft " + identity + ".");

	private static Dictionary<string, byte[]> CapturePricePackageBytes(string packageDirectory)
		=> Directory.EnumerateFiles(packageDirectory, "*", SearchOption.AllDirectories)
			.ToDictionary(path => Path.GetRelativePath(packageDirectory, path), File.ReadAllBytes,
				StringComparer.OrdinalIgnoreCase);
	private static bool PricePackageBytesMatch(string packageDirectory, IReadOnlyDictionary<string, byte[]> expected)
	{
		Dictionary<string, byte[]> actual = CapturePricePackageBytes(packageDirectory);
		return actual.Count == expected.Count && expected.All(pair =>
			actual.TryGetValue(pair.Key, out byte[]? bytes) && bytes.SequenceEqual(pair.Value));
	}

	private static PriceProfileFormDraft CapturePriceEditorDraft(PriceProfileEditorForm form)
		=> (PriceProfileFormDraft)(InvokePrivate(form, "CaptureCurrentFormDraft")
			?? throw new InvalidOperationException("The production price form has no selected draft to capture."));

	private static void SetPriceEditorDraftControls(PriceProfileEditorForm form, PriceProfileFormDraft draft)
	{
		GetPrivateFieldFrom<NumericUpDown>(form, "_price").Value = decimal.Parse(draft.Price,
			System.Globalization.CultureInfo.InvariantCulture);
		GetPrivateFieldFrom<ComboBox>(form, "_evidence").SelectedItem =
			Enum.Parse<CostEvidenceKind>(draft.Evidence, ignoreCase: false);
		GetPrivateFieldFrom<NumericUpDown>(form, "_referenceLow").Value = decimal.Parse(draft.ReferenceLow,
			System.Globalization.CultureInfo.InvariantCulture);
		GetPrivateFieldFrom<NumericUpDown>(form, "_referenceHigh").Value = decimal.Parse(draft.ReferenceHigh,
			System.Globalization.CultureInfo.InvariantCulture);
		GetPrivateFieldFrom<NumericUpDown>(form, "_referenceYear").Value = int.Parse(draft.ReferenceYear,
			System.Globalization.CultureInfo.InvariantCulture);
		GetPrivateFieldFrom<NumericUpDown>(form, "_referenceQuantity").Value = int.Parse(draft.ReferenceQuantity,
			System.Globalization.CultureInfo.InvariantCulture);
		GetPrivateFieldFrom<TextBox>(form, "_currency").Text = draft.Currency;
		GetPrivateFieldFrom<TextBox>(form, "_sourceUrl").Text = draft.SourceUrl;
		GetPrivateFieldFrom<TextBox>(form, "_accessDate").Text = draft.AccessDate;
		GetPrivateFieldFrom<TextBox>(form, "_referenceBasis").Text = draft.ReferenceBasis;
		GetPrivateFieldFrom<TextBox>(form, "_methodology").Text = draft.Methodology;
		GetPrivateFieldFrom<TextBox>(form, "_costType").Text = draft.CostType;
		GetPrivateFieldFrom<TextBox>(form, "_inclusions").Text = draft.Inclusions;
	}

	private static void SelectPriceEditorPackage(PriceProfileEditorForm form, string packageId)
	{
		ComboBox packagePicker = GetPrivateFieldFrom<ComboBox>(form, "_packages");
		int targetIndex = -1;
		for (int index = 0; index < packagePicker.Items.Count; index++)
		{
			object item = packagePicker.Items[index]!;
			if (string.Equals(item.GetType().GetProperty("Id")?.GetValue(item) as string,
				packageId, StringComparison.OrdinalIgnoreCase))
			{
				targetIndex = index;
				break;
			}
		}
		Assert(targetIndex >= 0, $"The production package selector must contain {packageId}.");
		if (packagePicker.SelectedIndex == targetIndex)
			InvokePrivate(form, "LoadSelectedPackage");
		else
			packagePicker.SelectedIndex = targetIndex;
		Assert(GetPrivateFieldFrom<PriceProfileEditorSession>(form, "_session").PackageId == packageId,
			$"The production package selector must activate {packageId}.");
	}

	private static bool ActivePricePackageMatches(PriceProfileEditorForm form,
		PriceProfileEditorSession expected)
	{
		PriceProfileEditorSession actual = GetPrivateFieldFrom<PriceProfileEditorSession>(form, "_session");
		return string.Equals(actual.PackageRoot, expected.PackageRoot, StringComparison.OrdinalIgnoreCase)
			&& string.Equals(actual.PackageId, expected.PackageId, StringComparison.OrdinalIgnoreCase)
			&& string.Equals(actual.PackageContentSha256, expected.PackageContentSha256, StringComparison.OrdinalIgnoreCase);
	}

	private static void RunUnitDefinitionDraftRecoveryRegression(PriceProfileEditorSession session,
		string recoveryRoot)
	{
		string storeRoot = Path.Combine(recoveryRoot, "unit-definition-drafts");
		var store = new UnitDefinitionDraftRecoveryStore(storeRoot);
		UnitDefinition template = session.GetUnitTemplates().First(unit =>
			unit.Kind == UnitKind.Aircraft && unit.Hardpoints > 0
			&& unit.CompatibleWeaponIds.Any(weaponId => session.Catalog.TryGetWeapon(weaponId, out WeaponDefinition weapon)
				&& weapon.Role != WeaponRole.Gun));
		string weaponId = template.CompatibleWeaponIds.First(id =>
			session.Catalog.TryGetWeapon(id, out WeaponDefinition weapon) && weapon.Role != WeaponRole.Gun);
		string packageDirectory = Path.Combine(session.PackageRoot, session.PackageId);
		string unitsPath = Path.Combine(packageDirectory, "units.json");
		string pricesPath = Path.Combine(packageDirectory, "prices.json");
		byte[] unitsBefore = File.ReadAllBytes(unitsPath);
		byte[] pricesBefore = File.ReadAllBytes(pricesPath);
		string packageShaAtOpen = session.PackageContentSha256;
		RecoveredUnitDefinitionDraft savedDraft = null!;
		FormClosingEventArgs closeArgs = new(CloseReason.UserClosing, cancel: false);
		long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
		var captureTimer = Stopwatch.StartNew();
		using (var dialog = new UnitDefinitionAuthoringDialog(session, store,
			() => UnitDefinitionDraftExitChoice.Save))
		{
			dialog.CreateControl();
			System.Windows.Forms.Timer recoveryTimer = GetPrivateFieldFrom<System.Windows.Forms.Timer>(dialog,
				"_draftRecoveryTimer");
			recoveryTimer.Stop();
			recoveryTimer.Interval = 25;
			ComboBox templatePicker = GetPrivateField<ComboBox>(dialog, "_template");
			int templateIndex = FindTemplateIndex(templatePicker, template.Id);
			Assert(templateIndex >= 0, "The unit authoring recovery form must list the selected Core aircraft template.");
			templatePicker.SelectedIndex = templateIndex;
			GetPrivateField<TextBox>(dialog, "_localId").Text = "r868-unit-draft-recovery";
			GetPrivateField<TextBox>(dialog, "_name").Text = "R868 Recovery Draft A";
			var preset = new LoadoutPreset("r868_recovery_preset", "R868 Recovery Preset",
				"Synthetic authoring recovery data; not a real-world fit claim.",
				Array.AsReadOnly([new LoadoutEntry(weaponId, 1)]));
			Assert(dialog.TryUpsertAuthoredLoadoutPreset(preset, null, out string reason),
				"A valid custom loadout must enter the same unit document before recovery: " + reason);
			GetPrivateField<TextBox>(dialog, "_name").Text = "R868 Recovery Draft A";
			GetPrivateField<TextBox>(dialog, "_name").Text = "R868 Recovery Draft B";
			InvokePrivate(dialog, "UndoDraftEdit");
			Assert(GetPrivateField<TextBox>(dialog, "_name").Text == "R868 Recovery Draft A",
				"Unit-definition Undo must restore the complete preceding input snapshot.");
			InvokePrivate(dialog, "RedoDraftEdit");
			Assert(GetPrivateField<TextBox>(dialog, "_name").Text == "R868 Recovery Draft B",
				"Unit-definition Redo must restore the exact input snapshot.");

			bool autosaveObserved = false;
			Stopwatch wait = Stopwatch.StartNew();
			while (wait.Elapsed < TimeSpan.FromSeconds(3) && !autosaveObserved)
			{
				System.Windows.Forms.Application.DoEvents();
				if (store.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
					out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts, out _)
					&& drafts.Count == 1 && drafts[0].LocalId == "r868-unit-draft-recovery")
				{
					savedDraft = drafts[0];
					autosaveObserved = true;
				}
				if (!autosaveObserved)
					Thread.Sleep(5);
			}
			Assert(autosaveObserved,
				"Real hidden WinForms input changes must reach the debounced unit-draft recovery store.");
			Assert(File.ReadAllBytes(unitsPath).SequenceEqual(unitsBefore)
				&& File.ReadAllBytes(pricesPath).SequenceEqual(pricesBefore),
				"Autosaving an unpublished unit document must leave both Core package files byte-identical.");
			Assert(store.TryListMatching(session.PackageRoot + "-other-root", session.PackageId,
				packageShaAtOpen, out IReadOnlyList<RecoveredUnitDefinitionDraft> otherRootDrafts, out _)
				&& otherRootDrafts.Count == 0,
				"A unit recovery point must not cross package-root identity.");
			Assert(store.TryListMatching(session.PackageRoot, session.PackageId, new string('0', 64),
				out IReadOnlyList<RecoveredUnitDefinitionDraft> staleDrafts, out IReadOnlyList<string> staleWarnings)
				&& staleDrafts.Count == 0 && staleWarnings.Count > 0,
				"A stale package-content version must remain unapplied and be reported without deletion.");

		Assert(store.TryLoad(session.PackageRoot, session.PackageId, packageShaAtOpen,
			savedDraft, out string payloadJson, out reason),
			"The autosaved unit form payload must pass its file identity and digest checks: " + reason);
		string malformedPayload = payloadJson.Replace("\"controls\":[", "\"controls\":[null,",
			StringComparison.Ordinal);
		Assert(!string.Equals(malformedPayload, payloadJson, StringComparison.Ordinal),
			"The unit recovery payload fixture must locate its serialized control collection.");
		var malformedStore = new UnitDefinitionDraftRecoveryStore(Path.Combine(recoveryRoot,
			"unit-definition-malformed-payload"));
		Assert(malformedStore.TrySave(session.PackageRoot, session.PackageId, packageShaAtOpen,
			Guid.NewGuid().ToString("N"), template.Id, savedDraft.LocalId, malformedPayload, out reason),
			"A checksum-valid malformed document payload must remain available for safe validator testing: " + reason);
		Assert(malformedStore.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
			out IReadOnlyList<RecoveredUnitDefinitionDraft> malformedDrafts, out _) && malformedDrafts.Count == 1,
			"The malformed recovery fixture must be enumerated by its valid envelope identity.");
		RecoveredUnitDefinitionDraft malformedDraft = malformedDrafts[0];
		using (var malformedDialog = new UnitDefinitionAuthoringDialog(session, malformedStore))
		{
			malformedDialog.CreateControl();
			object?[] malformedRestoreArgs = [malformedDraft, null];
			Assert(InvokePrivate(malformedDialog, "RestoreRecoveryDraft", malformedRestoreArgs) is false
				&& malformedStore.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
					out IReadOnlyList<RecoveredUnitDefinitionDraft> preservedMalformedDrafts, out _)
				&& preservedMalformedDrafts.Count == 1,
				"A malformed nested collection must be rejected without throwing or deleting its recovery file. Reason: "
				+ (malformedRestoreArgs[1] as string ?? "<none>"));
		}
		string recoveryFile = Directory.EnumerateFiles(storeRoot, "*.sasunitdraft").Single();
			byte[] validRecoveryBytes = File.ReadAllBytes(recoveryFile);
			File.WriteAllText(recoveryFile, "corrupt existing unit draft");
			byte[] corruptRecoveryBytes = File.ReadAllBytes(recoveryFile);
			Assert(!store.TrySave(session.PackageRoot, session.PackageId, packageShaAtOpen,
				savedDraft.DraftId, template.Id, "r868-unit-draft-recovery", payloadJson, out _)
				&& File.ReadAllBytes(recoveryFile).SequenceEqual(corruptRecoveryBytes),
				"A corrupt existing unit recovery file must not be replaced by autosave.");
			File.WriteAllBytes(recoveryFile, validRecoveryBytes);
			closeArgs = new FormClosingEventArgs(CloseReason.UserClosing, cancel: false);
			InvokePrivate(dialog, "HandleFormClosing", dialog, closeArgs);
			Assert(!closeArgs.Cancel,
				"Choosing Save on the unit authoring exit prompt must persist the current recovery point and permit close.");
		}
		captureTimer.Stop();
		long captureAllocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;

		Assert(store.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
			out IReadOnlyList<RecoveredUnitDefinitionDraft> savedDrafts, out _)
			&& savedDrafts.Count == 1,
			"Saving during exit must retain one recoverable unit document.");
		savedDraft = savedDrafts[0];
		string sameSelectionRoot = Path.Combine(recoveryRoot, "unit-definition-same-selection");
		var sameSelectionStore = new UnitDefinitionDraftRecoveryStore(sameSelectionRoot);
		string sameSelectionReason;
		Assert(store.TryLoad(session.PackageRoot, session.PackageId, packageShaAtOpen,
			savedDraft, out string sameSelectionPayload, out sameSelectionReason),
			"The same-selection regression must read a valid recovery payload: " + sameSelectionReason);
		Assert(sameSelectionStore.TrySave(session.PackageRoot, session.PackageId, packageShaAtOpen,
			Guid.NewGuid().ToString("N"), template.Id, savedDraft.LocalId, sameSelectionPayload, out sameSelectionReason),
			"The same-selection regression must seed its isolated store: " + sameSelectionReason);
		Assert(sameSelectionStore.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
			out IReadOnlyList<RecoveredUnitDefinitionDraft> sameSelectionDrafts, out _)
			&& sameSelectionDrafts.Count == 1,
			"The same-selection regression must discover its isolated recovery record.");
		RecoveredUnitDefinitionDraft sameSelectionDraft = sameSelectionDrafts[0];
		using (var saveAndRestoreSameDraft = new UnitDefinitionAuthoringDialog(session, sameSelectionStore,
			() => UnitDefinitionDraftExitChoice.Save, () => DialogResult.Yes))
		{
			saveAndRestoreSameDraft.CreateControl();
			object?[] restoreArgs = [sameSelectionDraft, null];
			Assert(InvokePrivate(saveAndRestoreSameDraft, "RestoreRecoveryDraft", restoreArgs) is true,
				"The same-draft selector regression must begin from the exact recovered unit draft.");
			GetPrivateField<TextBox>(saveAndRestoreSameDraft, "_name").Text = "R868 Saved During Restore";
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(saveAndRestoreSameDraft,
				"_draftRecoveryTimer").Stop();
			InvokePrivate(saveAndRestoreSameDraft, "OpenRecoveryDrafts");
			Assert(GetPrivateField<TextBox>(saveAndRestoreSameDraft, "_name").Text == "R868 Saved During Restore"
				&& GetPrivateField<Label>(saveAndRestoreSameDraft, "_draftStatus").Text.Contains("已恢复", StringComparison.Ordinal),
				"Saving and reselecting the active recovery point must refresh its file fingerprint before restore.");
		}
		Assert(sameSelectionStore.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
			out IReadOnlyList<RecoveredUnitDefinitionDraft> sameDraftAfterSave, out _)
			&& sameDraftAfterSave.Count == 1,
			"Saving a selected active recovery point must retain exactly one refreshed record.");
		sameSelectionDraft = sameDraftAfterSave[0];
		using (var discardEditsAndRestoreSameDraft = new UnitDefinitionAuthoringDialog(session, sameSelectionStore,
			() => UnitDefinitionDraftExitChoice.Save, () => DialogResult.No))
		{
			discardEditsAndRestoreSameDraft.CreateControl();
			object?[] restoreArgs = [sameSelectionDraft, null];
			Assert(InvokePrivate(discardEditsAndRestoreSameDraft, "RestoreRecoveryDraft", restoreArgs) is true,
				"The same-draft discard regression must begin from the exact refreshed record.");
			GetPrivateField<TextBox>(discardEditsAndRestoreSameDraft, "_name").Text = "R868 Discarded Edit";
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(discardEditsAndRestoreSameDraft,
				"_draftRecoveryTimer").Stop();
			InvokePrivate(discardEditsAndRestoreSameDraft, "OpenRecoveryDrafts");
			Assert(GetPrivateField<TextBox>(discardEditsAndRestoreSameDraft, "_name").Text == "R868 Saved During Restore"
				&& GetPrivateField<Label>(discardEditsAndRestoreSameDraft, "_draftStatus").Text.Contains("已恢复", StringComparison.Ordinal)
				&& sameSelectionStore.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
					out IReadOnlyList<RecoveredUnitDefinitionDraft> restoredSameDrafts, out _)
				&& restoredSameDrafts.Count == 1 && restoredSameDrafts[0].DraftId == sameSelectionDraft.DraftId,
				"Discarding unsaved edits while selecting their own recovery point must preserve and restore that saved point.");
			Assert(sameSelectionStore.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
				out IReadOnlyList<RecoveredUnitDefinitionDraft> sameDraftAfterDiscard, out _)
				&& sameDraftAfterDiscard.Count == 1,
				"The restored current recovery point must remain available for subsequent editing.");
			sameSelectionDraft = sameDraftAfterDiscard[0];
		}
		using (var reopened = new UnitDefinitionAuthoringDialog(session, store,
			() => UnitDefinitionDraftExitChoice.Save))
		{
			reopened.CreateControl();
			object?[] restoreArgs = [savedDraft, null];
			Assert(InvokePrivate(reopened, "RestoreRecoveryDraft", restoreArgs) is true
				&& string.IsNullOrEmpty(restoreArgs[1] as string),
				"A newly-created unit authoring window must restore the exact matching package draft and history: "
				+ (restoreArgs[1] as string ?? string.Empty));
			Assert(GetPrivateField<TextBox>(reopened, "_name").Text == "R868 Recovery Draft B"
				&& GetPrivateField<ListBox>(reopened, "_loadoutPresetList").Items.Count == 1,
				"Reopening must restore unit fields and authored custom loadout presets together.");
			InvokePrivate(reopened, "UndoDraftEdit");
			Assert(GetPrivateField<TextBox>(reopened, "_name").Text == "R868 Recovery Draft A",
				"Undo history must survive recovery-file serialization and form recreation.");
			InvokePrivate(reopened, "RedoDraftEdit");
			Assert(GetPrivateField<TextBox>(reopened, "_name").Text == "R868 Recovery Draft B",
				"Redo history must survive recovery-file serialization and form recreation.");
			DataGridView restoredWeapons = GetPrivateField<DataGridView>(reopened, "_weapons");
			Assert(restoredWeapons.Rows.Cast<DataGridViewRow>().Any(row =>
				string.Equals(row.Tag as string, weaponId, StringComparison.OrdinalIgnoreCase)
				&& row.Cells[0].Value is true),
				"Recovery must preserve the real Core weapon compatibility grid and its stable row IDs.");

			GetPrivateField<TextBox>(reopened, "_localId").Clear();
			System.Windows.Forms.Timer recoveryTimer = GetPrivateFieldFrom<System.Windows.Forms.Timer>(reopened,
				"_draftRecoveryTimer");
			recoveryTimer.Stop();
			recoveryTimer.Interval = 25;
			recoveryTimer.Start();
			bool partialDraftObserved = false;
			Stopwatch partialWait = Stopwatch.StartNew();
			while (partialWait.Elapsed < TimeSpan.FromSeconds(3) && !partialDraftObserved)
			{
				System.Windows.Forms.Application.DoEvents();
				if (store.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
					out IReadOnlyList<RecoveredUnitDefinitionDraft> drafts, out _)
					&& drafts.Count == 1 && drafts[0].LocalId == string.Empty)
				{
					savedDraft = drafts[0];
					partialDraftObserved = true;
				}
				if (!partialDraftObserved)
					Thread.Sleep(5);
			}
			Assert(partialDraftObserved,
				"Raw incomplete authoring input must be saved without requiring the Core draft to validate first.");
			closeArgs = new FormClosingEventArgs(CloseReason.UserClosing, cancel: false);
			InvokePrivate(reopened, "HandleFormClosing", reopened, closeArgs);
			Assert(!closeArgs.Cancel, "The second authoring exit must save the partial draft without a package write.");
		}
		Assert(store.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
			out IReadOnlyList<RecoveredUnitDefinitionDraft> partialDrafts, out _)
			&& partialDrafts.Count == 1 && partialDrafts[0].LocalId == string.Empty,
			"Closing must retain the latest incomplete unit document under its exact package identity.");
		savedDraft = partialDrafts[0];
		using (var canceledClose = new UnitDefinitionAuthoringDialog(session, store,
			() => UnitDefinitionDraftExitChoice.Cancel))
		{
			canceledClose.CreateControl();
			GetPrivateField<TextBox>(canceledClose, "_name").Text = "Canceled close remains editable";
			var canceledArgs = new FormClosingEventArgs(CloseReason.UserClosing, cancel: false);
			InvokePrivate(canceledClose, "HandleFormClosing", canceledClose, canceledArgs);
			Assert(canceledArgs.Cancel && store.TryListMatching(session.PackageRoot, session.PackageId,
				packageShaAtOpen, out IReadOnlyList<RecoveredUnitDefinitionDraft> afterCancel, out _)
				&& afterCancel.Count == 1 && afterCancel[0].DraftId == savedDraft.DraftId,
				"Canceling the exit prompt must keep the active window open and leave existing recovery data untouched.");
		}
		using (var discardedClose = new UnitDefinitionAuthoringDialog(session, store,
			() => UnitDefinitionDraftExitChoice.Discard))
		{
			discardedClose.CreateControl();
			GetPrivateField<TextBox>(discardedClose, "_name").Text = "Explicit discard test";
			InvokePrivate(discardedClose, "SaveRecoveryDraft", false);
			Assert(Directory.EnumerateFiles(storeRoot, "*.sasunitdraft").Count() == 2,
				"An explicit draft save must create an independent new-unit recovery record.");
			var discardedArgs = new FormClosingEventArgs(CloseReason.UserClosing, cancel: false);
			InvokePrivate(discardedClose, "HandleFormClosing", discardedClose, discardedArgs);
			Assert(!discardedArgs.Cancel && Directory.EnumerateFiles(storeRoot, "*.sasunitdraft").Count() == 1
				&& store.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
					out IReadOnlyList<RecoveredUnitDefinitionDraft> afterDiscard, out _)
				&& afterDiscard.Count == 1 && afterDiscard[0].DraftId == savedDraft.DraftId,
				"Choosing Discard must remove only the current draft and preserve a different recoverable unit document.");
		}

		using (var resumed = new UnitDefinitionAuthoringDialog(session, store,
			() => UnitDefinitionDraftExitChoice.Save))
		{
			resumed.CreateControl();
			object?[] restoreArgs = [savedDraft, null];
			Assert(InvokePrivate(resumed, "RestoreRecoveryDraft", restoreArgs) is true
				&& string.IsNullOrEmpty(restoreArgs[1] as string)
				&& GetPrivateField<TextBox>(resumed, "_localId").Text == string.Empty,
				"A syntactically incomplete raw unit field must survive close and later recovery.");
			GetPrivateField<TextBox>(resumed, "_localId").Text = "r868-unit-draft-recovery";
			GetPrivateField<TextBox>(resumed, "_name").Text = "R868 Published Recovery Unit";
			GetPrivateField<CheckBox>(resumed, "_confirmEstimatedPrice").Checked = true;
			InvokePrivate(resumed, "UpdatePreview");
			Assert(GetPrivateField<Button>(resumed, "_create").Enabled,
				"A valid recovered unit definition must reach the existing Core-backed publish action.");
			InvokePrivate(resumed, "CreateUnitType");
			Assert(!string.IsNullOrWhiteSpace(resumed.CreatedDefinitionId)
				&& session.Catalog.TryGetUnit(resumed.CreatedDefinitionId, out UnitDefinition published)
				&& published.AvailableLoadoutPresets.Count == 1,
				"The real create action must publish the recovered definition and its preset through Core.");
		}
		Assert(!File.ReadAllBytes(unitsPath).SequenceEqual(unitsBefore)
			&& !File.ReadAllBytes(pricesPath).SequenceEqual(pricesBefore)
			&& store.TryListMatching(session.PackageRoot, session.PackageId, packageShaAtOpen,
				out IReadOnlyList<RecoveredUnitDefinitionDraft> afterPublishDrafts, out _)
			&& afterPublishDrafts.Count == 0,
			"Successful Core publication must change package content and clear only its matching unpublished recovery point.");
		ModCatalogLoadResult publishedCatalog = ModPackageLoader.Load(session.PackageRoot, [session.PackageId]);
		Assert(publishedCatalog.Succeeded
			&& publishedCatalog.Catalog!.TryGetUnit("r733editor:r868-unit-draft-recovery", out UnitDefinition reloaded)
			&& reloaded.AvailableLoadoutPresets.Count == 1,
			"The published unit and recovered preset must remain valid after a fresh Core package reload.");
		Console.WriteLine($"UNIT-AUTHORING-DRAFT-RECOVERY autosave=true formReopen=true incompleteInput=true undoRedo=roundtrip presets=restored sameDraftSaveRestore=true sameDraftDiscardRestore=true malformedRecoveryRejected=true packageUnchangedUntilPublish=true CorePublish=true captureMs={captureTimer.Elapsed.TotalMilliseconds:0.0} allocatedMiB={captureAllocated / 1048576.0:0.00}");
	}

	private static void RunUnitAuthoringStalePackageWriteRegression(string recoveryRoot)
	{
		string packageRoot = Path.Combine(recoveryRoot, "r890-stale-unit-package-root");
		string staleBackupRoot = Path.Combine(recoveryRoot, "r890-stale-unit-backups");
		string externalBackupRoot = Path.Combine(recoveryRoot, "r890-external-unit-backups");
		Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, "r890staleunit",
			"R890 Concurrent Unit Writer Regression", out PriceProfileEditorSession? staleWriter,
			out string reason, staleBackupRoot) && staleWriter is not null,
			"The stale unit writer regression must create a fresh isolated package: " + reason);
		Assert(PriceProfileEditorSession.TryOpen(packageRoot, "r890staleunit",
			out PriceProfileEditorSession? externalWriter, out reason, externalBackupRoot)
			&& externalWriter is not null
			&& string.Equals(staleWriter!.PackageContentSha256, externalWriter!.PackageContentSha256,
				StringComparison.Ordinal),
			"Two independent Core author sessions must begin from one exact package version: " + reason);
		UnitDefinition template = staleWriter!.GetUnitTemplates().First(unit =>
			unit.Kind == UnitKind.Aircraft && unit.Hardpoints > 0);
		Assert(externalWriter!.Catalog.TryGetUnit(template.Id, out _),
			"The second author session must resolve the same authoritative Core template.");

		UnitDefinitionDraft ConfigureDraft(UnitDefinitionAuthoringDialog dialog, string localId, string name)
		{
			dialog.CreateControl();
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(dialog, "_draftRecoveryTimer").Stop();
			ComboBox templatePicker = GetPrivateField<ComboBox>(dialog, "_template");
			int templateIndex = FindTemplateIndex(templatePicker, template.Id);
			Assert(templateIndex >= 0, "Both sessions must expose the same source template in the production authoring selector.");
			templatePicker.SelectedIndex = templateIndex;
			GetPrivateField<TextBox>(dialog, "_localId").Text = localId;
			GetPrivateField<TextBox>(dialog, "_name").Text = name;
			GetPrivateField<CheckBox>(dialog, "_confirmEstimatedPrice").Checked = true;
			InvokePrivate(dialog, "UpdatePreview");
			System.Windows.Forms.Application.DoEvents();
			Assert(GetPrivateField<Button>(dialog, "_create").Enabled,
				"The selected Core template must produce a valid, explicitly-confirmed authoring draft.");
			return (UnitDefinitionDraft)(InvokePrivate(dialog, "BuildDraft")
				?? throw new InvalidOperationException("The stale-package author form returned no unit draft."));
		}

		UnitDefinitionDraft staleDraft;
		string staleDialogStateBefore;
		int staleUndoCountBefore;
		int staleRedoCountBefore;
		string staleDefinitionId;
		string unitsPath = Path.Combine(packageRoot, "r890staleunit", "units.json");
		string pricesPath = Path.Combine(packageRoot, "r890staleunit", "prices.json");
		string manifestPath = Path.Combine(packageRoot, "r890staleunit", "manifest.json");
		byte[] unitsAfterExternalPublish;
		byte[] pricesAfterExternalPublish;
		byte[] manifestAfterExternalPublish;
		string externalPublishedId;
		using (var staleDialog = new UnitDefinitionAuthoringDialog(staleWriter!,
			new UnitDefinitionDraftRecoveryStore(Path.Combine(recoveryRoot, "r890-stale-unit-recovery"))))
		{
			staleDraft = ConfigureDraft(staleDialog, "r890_stale_attempt", "R890 Stale Attempt");
			staleDialogStateBefore = JsonSerializer.Serialize(InvokePrivate(staleDialog, "CaptureFormState"));
			List<UnitDefinitionAuthoringFormState> staleUndoHistory = GetPrivateField<List<UnitDefinitionAuthoringFormState>>(
				staleDialog, "_undoHistory");
			List<UnitDefinitionAuthoringFormState> staleRedoHistory = GetPrivateField<List<UnitDefinitionAuthoringFormState>>(
				staleDialog, "_redoHistory");
			staleUndoCountBefore = staleUndoHistory.Count;
			staleRedoCountBefore = staleRedoHistory.Count;

			using (var externalDialog = new UnitDefinitionAuthoringDialog(externalWriter!,
				new UnitDefinitionDraftRecoveryStore(Path.Combine(recoveryRoot, "r890-external-unit-recovery"))))
			{
				UnitDefinitionDraft externalDraft = ConfigureDraft(externalDialog,
					"r890_external_writer", "R890 External Update");
				Assert(externalWriter!.TryCreateUnitType(externalDraft, out externalPublishedId,
					out _, out _, out reason),
					"A concurrently opened author session must publish a valid unit through the Core package transaction: " + reason);
			}

			Assert(File.Exists(unitsPath) && File.Exists(pricesPath) && File.Exists(manifestPath),
				"The external Core publication must leave a complete package before testing stale rejection.");
			unitsAfterExternalPublish = File.ReadAllBytes(unitsPath);
			pricesAfterExternalPublish = File.ReadAllBytes(pricesPath);
			manifestAfterExternalPublish = File.ReadAllBytes(manifestPath);
			string externalVersion = externalWriter!.PackageContentSha256;
			bool staleAccepted = staleWriter!.TryCreateUnitType(staleDraft, out staleDefinitionId,
				out long staleEstimatedPrice, out long staleDeploymentQuote, out string staleReason);
			UnitDefinitionAuthoringFormState staleDialogStateAfter = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				staleDialog, "CaptureFormState") ?? throw new InvalidOperationException("The stale unit authoring window returned no state."));
			bool staleBackupCreated = Directory.Exists(staleBackupRoot)
				&& Directory.EnumerateFileSystemEntries(staleBackupRoot).Any();
			Assert(!staleAccepted && string.IsNullOrEmpty(staleDefinitionId)
				&& staleEstimatedPrice == 0 && staleDeploymentQuote == 0
				&& staleReason.Contains("外部修改", StringComparison.Ordinal)
				&& JsonSerializer.Serialize(staleDialogStateAfter) == staleDialogStateBefore
				&& GetPrivateField<List<UnitDefinitionAuthoringFormState>>(staleDialog, "_undoHistory").Count == staleUndoCountBefore
				&& GetPrivateField<List<UnitDefinitionAuthoringFormState>>(staleDialog, "_redoHistory").Count == staleRedoCountBefore
				&& !staleBackupCreated
				&& File.ReadAllBytes(unitsPath).SequenceEqual(unitsAfterExternalPublish)
				&& File.ReadAllBytes(pricesPath).SequenceEqual(pricesAfterExternalPublish)
				&& File.ReadAllBytes(manifestPath).SequenceEqual(manifestAfterExternalPublish)
				&& ModPackageLoader.TryGetPackageContentSha256(Path.Combine(packageRoot, "r890staleunit"),
					out string packageVersionAfterStaleAttempt, out string hashReason)
				&& string.Equals(packageVersionAfterStaleAttempt, externalVersion, StringComparison.Ordinal)
				&& string.IsNullOrEmpty(hashReason),
				"A stale unit writer must reject before staging/backups and preserve the newer package, full live draft, and edit history.");
			Assert(!staleWriter!.Catalog.TryGetUnit(externalPublishedId, out _),
				"The stale author's in-memory Core catalog must not pretend it has adopted an external package version.");
		}

		ModCatalogLoadResult refreshed = ModPackageLoader.Load(packageRoot, ["r890staleunit"]);
		Assert(refreshed.Succeeded && refreshed.Catalog!.TryGetUnit(externalPublishedId, out _)
			&& !refreshed.Catalog.TryGetUnit("r890staleunit:r890_stale_attempt", out _),
			"A fresh Core load must retain the external author’s published unit and exclude the rejected stale draft: "
			+ string.Join("; ", refreshed.Diagnostics.Select(diagnostic => diagnostic.Message)));
		Console.WriteLine("UNIT-AUTHORING-STALE-PACKAGE-WRITE externalCorePublish=true staleCreateRejected=true packageBytesPreserved=true dialogAndHistoryPreserved=true noStaleBackup=true freshCoreReload=true");
	}

	private static void RunUnitAuthoringStaleDependencyWriteRegression(string recoveryRoot)
	{
		RunUnitAuthoringStaleDependencyWriteScenario(recoveryRoot, transitive: false);
	}

	private static void RunUnitAuthoringStaleTransitiveDependencyWriteRegression(string recoveryRoot)
	{
		RunUnitAuthoringStaleDependencyWriteScenario(recoveryRoot, transitive: true);
	}

	private static void RunUnitAuthoringStaleDependencyWriteScenario(string recoveryRoot, bool transitive)
	{
		string scenario = transitive ? "r893" : "r891";
		string dependencyId = transitive ? "r893middle" : "r891dependency";
		string dependentId = transitive ? "r893dependent" : "r891dependent";
		string leafId = transitive ? "r893leaf" : dependencyId;
		string packageRoot = Path.Combine(recoveryRoot, scenario + "-stale-dependency-package-root");
		string staleBackupRoot = Path.Combine(recoveryRoot, scenario + "-stale-dependent-backups");
		string dependencyBackupRoot = Path.Combine(recoveryRoot, scenario + "-external-dependency-backups");
		Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, dependencyId,
			scenario.ToUpperInvariant() + " Dependency Package", out _, out string reason, dependencyBackupRoot),
			"The dependency concurrency regression must create an isolated dependency package: " + reason);
		Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, dependentId,
			scenario.ToUpperInvariant() + " Dependent Package", out _, out reason, staleBackupRoot),
			"The dependency concurrency regression must create an isolated dependent package: " + reason);
		if (transitive)
			Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, leafId,
				"R893 Leaf Package", out _, out reason, dependencyBackupRoot),
				"The transitive dependency regression must create an isolated leaf package: " + reason);

		string dependentDirectory = Path.Combine(packageRoot, dependentId);
		string dependentManifestPath = Path.Combine(dependentDirectory, "manifest.json");
		ModManifest dependentManifest = JsonSerializer.Deserialize<ModManifest>(File.ReadAllBytes(dependentManifestPath),
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
			?? throw new InvalidOperationException("The dependency concurrency fixture manifest could not be read.");
		dependentManifest.Dependencies.Add(new ModDependency(dependencyId, "1.0.0"));
		File.WriteAllText(dependentManifestPath, JsonSerializer.Serialize(dependentManifest,
			new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }),
			new System.Text.UTF8Encoding(false));
		string intermediateDirectory = Path.Combine(packageRoot, dependencyId);
		string intermediateManifestPath = Path.Combine(intermediateDirectory, "manifest.json");
		string externalPackageId = leafId;
		if (transitive)
		{
			ModManifest intermediateManifest = JsonSerializer.Deserialize<ModManifest>(File.ReadAllBytes(intermediateManifestPath),
				new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
				?? throw new InvalidOperationException("The R893 intermediate package manifest could not be read.");
			intermediateManifest.Dependencies.Add(new ModDependency(leafId, "1.0.0"));
			File.WriteAllText(intermediateManifestPath, JsonSerializer.Serialize(intermediateManifest,
				new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }),
				new System.Text.UTF8Encoding(false));
		}

		ModCatalogLoadResult initialClosure = ModPackageLoader.Load(packageRoot, [dependentId]);
		Assert(initialClosure.Succeeded && initialClosure.Packages.Count == (transitive ? 3 : 2)
			&& initialClosure.Packages.Any(package => string.Equals(package.Manifest.Id, dependencyId, StringComparison.OrdinalIgnoreCase))
			&& initialClosure.Packages.Any(package => string.Equals(package.Manifest.Id, dependentId, StringComparison.OrdinalIgnoreCase))
			&& (!transitive || initialClosure.Packages.Any(package =>
				string.Equals(package.Manifest.Id, leafId, StringComparison.OrdinalIgnoreCase))),
			"Core must load the selected package and its complete declared dependency closure before opening the stale author session: "
			+ string.Join("; ", initialClosure.Diagnostics.Select(diagnostic => diagnostic.Message)));
		Assert(PriceProfileEditorSession.TryOpen(packageRoot, dependentId,
			out PriceProfileEditorSession? staleWriter, out reason, staleBackupRoot) && staleWriter is not null,
			"The stale author session must open the dependent package through Core: " + reason);
		Assert(PriceProfileEditorSession.TryOpen(packageRoot, externalPackageId,
			out PriceProfileEditorSession? externalWriter, out reason, dependencyBackupRoot) && externalWriter is not null,
			"The independent writer must open the selected dependency through Core: " + reason);
		string intermediateIdentityBefore = string.Empty;
		if (transitive)
			Assert(ModPackageLoader.TryGetPackageContentSha256(intermediateDirectory,
				out intermediateIdentityBefore, out reason),
				"The transitive dependency regression must capture the intermediate package identity: " + reason);

		UnitDefinitionDraft ConfigureDraft(UnitDefinitionAuthoringDialog dialog,
			PriceProfileEditorSession authorSession, string localId, string name)
		{
			UnitDefinition template = authorSession.GetUnitTemplates().First(unit =>
				unit.Kind == UnitKind.Aircraft && unit.Hardpoints > 0);
			dialog.CreateControl();
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(dialog, "_draftRecoveryTimer").Stop();
			ComboBox templatePicker = GetPrivateField<ComboBox>(dialog, "_template");
			int templateIndex = FindTemplateIndex(templatePicker, template.Id);
			Assert(templateIndex >= 0,
				"The dependent and dependency authoring sessions must expose the selected Core aircraft template.");
			templatePicker.SelectedIndex = templateIndex;
			GetPrivateField<TextBox>(dialog, "_localId").Text = localId;
			GetPrivateField<TextBox>(dialog, "_name").Text = name;
			GetPrivateField<CheckBox>(dialog, "_confirmEstimatedPrice").Checked = true;
			InvokePrivate(dialog, "UpdatePreview");
			System.Windows.Forms.Application.DoEvents();
			Assert(GetPrivateField<Button>(dialog, "_create").Enabled,
				"A valid explicit Estimated-price authoring draft must be ready before the dependency changes.");
			return (UnitDefinitionDraft)(InvokePrivate(dialog, "BuildDraft")
				?? throw new InvalidOperationException("The dependency author form returned no unit draft."));
		}

		string targetUnitsPath = Path.Combine(dependentDirectory, "units.json");
		string targetPricesPath = Path.Combine(dependentDirectory, "prices.json");
		byte[] targetManifestBefore = File.ReadAllBytes(dependentManifestPath);
		byte[] targetPricesBefore = File.ReadAllBytes(targetPricesPath);
		bool targetUnitsExistedBefore = File.Exists(targetUnitsPath);
		byte[]? targetUnitsBefore = targetUnitsExistedBefore ? File.ReadAllBytes(targetUnitsPath) : null;
		string targetContentHashBefore = staleWriter!.PackageContentSha256;
		byte[] dependencyManifestBefore;
		byte[] dependencyPricesBefore;
		byte[] dependencyUnitsBefore;
		string dependencyPackageHashBefore = externalWriter!.PackageContentSha256;
		string externalPublishedId;
		string staleDialogStateBefore;
		string staleUndoHistoryBefore;
		string staleRedoHistoryBefore;
		string staleDraftId;
		using (var staleDialog = new UnitDefinitionAuthoringDialog(staleWriter,
			new UnitDefinitionDraftRecoveryStore(Path.Combine(recoveryRoot, scenario + "-stale-dependent-form-recovery"))))
		{
			UnitDefinitionDraft staleDraft = ConfigureDraft(staleDialog, staleWriter,
				"r891_stale_attempt", "R891 Stale Draft");
			staleDialogStateBefore = JsonSerializer.Serialize(InvokePrivate(staleDialog, "CaptureFormState"));
			staleUndoHistoryBefore = JsonSerializer.Serialize(GetPrivateField<List<UnitDefinitionAuthoringFormState>>(
				staleDialog, "_undoHistory"));
			staleRedoHistoryBefore = JsonSerializer.Serialize(GetPrivateField<List<UnitDefinitionAuthoringFormState>>(
				staleDialog, "_redoHistory"));

			using (var dependencyDialog = new UnitDefinitionAuthoringDialog(externalWriter,
				new UnitDefinitionDraftRecoveryStore(Path.Combine(recoveryRoot, scenario + "-external-dependency-form-recovery"))))
			{
				UnitDefinitionDraft dependencyDraft = ConfigureDraft(dependencyDialog, externalWriter,
					"r891_external_dependency_update", "R891 External Dependency Update");
				Assert(externalWriter.TryCreateUnitType(dependencyDraft, out externalPublishedId,
					out _, out _, out reason),
					"The independent Core writer must publish a valid unit to the declared dependency: " + reason);
			}

			string dependencyDirectory = Path.Combine(packageRoot, externalPackageId);
			dependencyManifestBefore = File.ReadAllBytes(Path.Combine(dependencyDirectory, "manifest.json"));
			dependencyPricesBefore = File.ReadAllBytes(Path.Combine(dependencyDirectory, "prices.json"));
			dependencyUnitsBefore = File.ReadAllBytes(Path.Combine(dependencyDirectory, "units.json"));
			string dependencyContentHashAfterExternalPublish = externalWriter.PackageContentSha256;
			bool staleAccepted = staleWriter.TryCreateUnitType(staleDraft, out staleDraftId,
				out long staleEstimatedPrice, out long staleDeploymentQuote, out string staleReason);
			UnitDefinitionAuthoringFormState staleDialogStateAfter = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				staleDialog, "CaptureFormState")
				?? throw new InvalidOperationException("The stale dependent-package author window returned no state."));
			string staleUndoHistoryAfter = JsonSerializer.Serialize(GetPrivateField<List<UnitDefinitionAuthoringFormState>>(
				staleDialog, "_undoHistory"));
			string staleRedoHistoryAfter = JsonSerializer.Serialize(GetPrivateField<List<UnitDefinitionAuthoringFormState>>(
				staleDialog, "_redoHistory"));
			bool staleBackupCreated = Directory.Exists(staleBackupRoot)
				&& Directory.EnumerateFileSystemEntries(staleBackupRoot).Any();
			bool staleStageCreated = Directory.EnumerateFiles(dependentDirectory)
				.Any(path => Path.GetFileName(path).Contains(".stage-", StringComparison.Ordinal)
					|| Path.GetFileName(path).Contains(".rollback-", StringComparison.Ordinal));
			bool targetUnitsUnchanged = File.Exists(targetUnitsPath) == targetUnitsExistedBefore
				&& (!targetUnitsExistedBefore || File.ReadAllBytes(targetUnitsPath).SequenceEqual(targetUnitsBefore!));
			string dependencyDirectoryAfter = Path.Combine(packageRoot, externalPackageId);
			bool intermediatePackageUnchanged = !transitive
				|| (ModPackageLoader.TryGetPackageContentSha256(intermediateDirectory,
					out string intermediateIdentityAfter, out string intermediateHashReason)
					&& string.Equals(intermediateIdentityAfter, intermediateIdentityBefore, StringComparison.Ordinal)
					&& string.IsNullOrEmpty(intermediateHashReason));
			Assert(!staleAccepted && string.IsNullOrEmpty(staleDraftId)
				&& staleEstimatedPrice == 0 && staleDeploymentQuote == 0
				&& staleReason.Contains("外部修改", StringComparison.Ordinal)
				&& JsonSerializer.Serialize(staleDialogStateAfter) == staleDialogStateBefore
				&& staleUndoHistoryAfter == staleUndoHistoryBefore
				&& staleRedoHistoryAfter == staleRedoHistoryBefore
				&& !staleBackupCreated && !staleStageCreated
				&& File.ReadAllBytes(dependentManifestPath).SequenceEqual(targetManifestBefore)
				&& File.ReadAllBytes(targetPricesPath).SequenceEqual(targetPricesBefore)
				&& targetUnitsUnchanged
				&& File.ReadAllBytes(Path.Combine(dependencyDirectoryAfter, "manifest.json")).SequenceEqual(dependencyManifestBefore)
				&& File.ReadAllBytes(Path.Combine(dependencyDirectoryAfter, "prices.json")).SequenceEqual(dependencyPricesBefore)
				&& File.ReadAllBytes(Path.Combine(dependencyDirectoryAfter, "units.json")).SequenceEqual(dependencyUnitsBefore)
				&& ModPackageLoader.TryGetPackageContentSha256(dependentDirectory, out string targetContentHashAfter,
					out string targetHashReason)
				&& string.Equals(targetContentHashAfter, targetContentHashBefore, StringComparison.Ordinal)
				&& string.IsNullOrEmpty(targetHashReason)
				&& ModPackageLoader.TryGetPackageContentSha256(dependencyDirectoryAfter, out string dependencyHashAfter,
					out string dependencyHashReason)
				&& string.Equals(dependencyHashAfter, dependencyContentHashAfterExternalPublish, StringComparison.Ordinal)
				&& !string.Equals(dependencyHashAfter, dependencyPackageHashBefore, StringComparison.Ordinal)
				&& string.IsNullOrEmpty(dependencyHashReason)
				&& intermediatePackageUnchanged,
				"A dependency change must reject the stale dependent-package write before staging/backups, preserving both package bytes and the complete author draft/history.");
			Assert(!staleWriter.Catalog.TryGetUnit(externalPublishedId, out _),
				"The stale dependent author session must not silently adopt the externally published dependency unit.");
		}

		ModCatalogLoadResult refreshed = ModPackageLoader.Load(packageRoot, [dependentId]);
		Assert(refreshed.Succeeded && refreshed.Catalog!.TryGetUnit(externalPublishedId, out _)
			&& !refreshed.Catalog.TryGetUnit(dependentId + ":r891_stale_attempt", out _),
			"A fresh Core reload of the dependent package must include the updated dependency and exclude the rejected stale draft: "
			+ string.Join("; ", refreshed.Diagnostics.Select(diagnostic => diagnostic.Message)));
		Console.WriteLine("UNIT-AUTHORING-STALE-DEPENDENCY-WRITE transitiveDependency="
			+ transitive.ToString().ToLowerInvariant()
			+ " dependencyCorePublish=true staleDependentCreateRejected=true packageBytesPreserved=true dialogAndHistoryPreserved=true noStaleBackupOrStage=true freshCoreReload=true");
	}

	private static void RunPriceAuthoringStaleDependencySaveRegression(string recoveryRoot)
	{
		RunPriceAuthoringStaleDependencySaveScenario(recoveryRoot, transitive: false);
	}

	private static void RunPriceAuthoringStaleTransitiveDependencySaveRegression(string recoveryRoot)
	{
		RunPriceAuthoringStaleDependencySaveScenario(recoveryRoot, transitive: true);
	}

	private static void RunPriceAuthoringStaleDependencySaveScenario(string recoveryRoot, bool transitive)
	{
		string scenario = transitive ? "r893" : "r892";
		string dependencyId = transitive ? "r893middle" : "r892dependency";
		string dependentId = transitive ? "r893prices" : "r892prices";
		string leafId = transitive ? "r893leaf" : dependencyId;
		string packageRoot = Path.Combine(recoveryRoot, scenario + "-stale-price-dependency-package-root");
		string targetBackupRoot = Path.Combine(recoveryRoot, scenario + "-stale-price-backups");
		string dependencyBackupRoot = Path.Combine(recoveryRoot, scenario + "-external-price-dependency-backups");
		string recoveryStoreRoot = Path.Combine(recoveryRoot, scenario + "-stale-price-recovery");
		var recoveryStore = new PriceProfileDraftRecoveryStore(recoveryStoreRoot);
		Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, dependencyId,
			scenario.ToUpperInvariant() + " Price Dependency Package", out _, out string reason, dependencyBackupRoot),
			"The price-editor dependency regression must create an isolated dependency package: " + reason);
		Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, dependentId,
			scenario.ToUpperInvariant() + " Price Profile Package", out _, out reason, targetBackupRoot),
			"The price-editor dependency regression must create an isolated price package: " + reason);
		if (transitive)
			Assert(PriceProfileEditorSession.TryCreateDataPackage(packageRoot, leafId,
				"R893 Price Leaf Package", out _, out reason, dependencyBackupRoot),
				"The transitive price dependency regression must create an isolated leaf package: " + reason);

		string dependentDirectory = Path.Combine(packageRoot, dependentId);
		string dependentManifestPath = Path.Combine(dependentDirectory, "manifest.json");
		ModManifest dependentManifest = JsonSerializer.Deserialize<ModManifest>(File.ReadAllBytes(dependentManifestPath),
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
			?? throw new InvalidOperationException("The R892 dependent package manifest could not be read.");
		dependentManifest.Dependencies.Add(new ModDependency(dependencyId, "1.0.0"));
		File.WriteAllText(dependentManifestPath, JsonSerializer.Serialize(dependentManifest,
			new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }),
			new System.Text.UTF8Encoding(false));
		string intermediateDirectory = Path.Combine(packageRoot, dependencyId);
		string intermediateManifestPath = Path.Combine(intermediateDirectory, "manifest.json");
		string externalPackageId = leafId;
		if (transitive)
		{
			ModManifest intermediateManifest = JsonSerializer.Deserialize<ModManifest>(File.ReadAllBytes(intermediateManifestPath),
				new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
				?? throw new InvalidOperationException("The R893 price intermediate package manifest could not be read.");
			intermediateManifest.Dependencies.Add(new ModDependency(leafId, "1.0.0"));
			File.WriteAllText(intermediateManifestPath, JsonSerializer.Serialize(intermediateManifest,
				new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }),
				new System.Text.UTF8Encoding(false));
		}

		ModCatalogLoadResult initialClosure = ModPackageLoader.Load(packageRoot, [dependentId]);
		Assert(initialClosure.Succeeded && initialClosure.Packages.Count == (transitive ? 3 : 2)
			&& initialClosure.Packages.Any(package => string.Equals(package.Manifest.Id, dependencyId, StringComparison.OrdinalIgnoreCase))
			&& initialClosure.Packages.Any(package => string.Equals(package.Manifest.Id, dependentId, StringComparison.OrdinalIgnoreCase))
			&& (!transitive || initialClosure.Packages.Any(package =>
				string.Equals(package.Manifest.Id, leafId, StringComparison.OrdinalIgnoreCase))),
			"Core must resolve the price package and its complete dependency closure before the hidden author form opens: "
			+ string.Join("; ", initialClosure.Diagnostics.Select(diagnostic => diagnostic.Message)));
		string intermediateIdentityBefore = string.Empty;
		if (transitive)
			Assert(ModPackageLoader.TryGetPackageContentSha256(intermediateDirectory,
				out intermediateIdentityBefore, out string intermediateHashReason),
				"The transitive price dependency regression must capture the intermediate package identity: " + intermediateHashReason);

		string targetPricesPath = Path.Combine(dependentDirectory, "prices.json");
		byte[] targetManifestBefore = File.ReadAllBytes(dependentManifestPath);
		byte[] targetPricesBefore = File.ReadAllBytes(targetPricesPath);
		bool targetUnitsExistedBefore = File.Exists(Path.Combine(dependentDirectory, "units.json"));
		byte[]? targetUnitsBefore = targetUnitsExistedBefore
			? File.ReadAllBytes(Path.Combine(dependentDirectory, "units.json")) : null;
		string targetPackageHashBefore;
		PriceProfileFormDraft expectedDraft = CreateR872PriceDraft(413_000_000, 400_000_000, 428_000_000,
			2025, 3, scenario + "-stale-dependency");
		string externalPublishedId;
		byte[] dependencyManifestAfterPublish;
		byte[] dependencyPricesAfterPublish;
		byte[] dependencyUnitsAfterPublish;
		string dependencyHashBefore;
		string dependencyHashAfterPublish;
		string undoHistoryBefore;
		string redoHistoryBefore;
		string staleStatus;

		using (var form = new PriceProfileEditorForm(recoveryStore, targetBackupRoot))
		{
			form.CreateControl();
			GetPrivateFieldFrom<TextBox>(form, "_rootPath").Text = packageRoot;
			InvokePrivate(form, "RefreshPackageList");
			SelectPriceEditorPackage(form, dependentId);
			SelectPriceEditorDefinition(form, "f35a");
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(form, "_draftRecoveryTimer").Stop();
			PriceProfileEditorSession stalePriceSession = GetPrivateFieldFrom<PriceProfileEditorSession>(form, "_session");
			targetPackageHashBefore = stalePriceSession.PackageContentSha256;
			Assert(stalePriceSession.Catalog.TryGetUnit("f35a", out _),
				"The active price form must be editing a real Core unit profile before the dependency update.");
			SetPriceEditorDraftControls(form, expectedDraft);
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(form, "_draftRecoveryTimer").Stop();
			Assert(CapturePriceEditorDraft(form) == expectedDraft,
				"The real price form must hold the complete intended unsaved draft before the dependency changes.");
			undoHistoryBefore = JsonSerializer.Serialize(GetPrivateFieldFrom<List<PriceProfileFormDraft>>(form, "_undoHistory"));
			redoHistoryBefore = JsonSerializer.Serialize(GetPrivateFieldFrom<List<PriceProfileFormDraft>>(form, "_redoHistory"));
			Assert((bool)(form.GetType().GetField("_currentProfileDirty", BindingFlags.Instance | BindingFlags.NonPublic)
				?.GetValue(form) ?? false),
				"The selected price profile must be marked dirty before attempting the stale save.");

			Assert(PriceProfileEditorSession.TryOpen(packageRoot, externalPackageId,
				out PriceProfileEditorSession? externalWriter, out reason, dependencyBackupRoot) && externalWriter is not null,
				"A separate Core session must open the selected dependency as the external writer: " + reason);
			UnitDefinition template = externalWriter!.GetUnitTemplates().First(unit =>
				unit.Kind == UnitKind.Aircraft && unit.Hardpoints > 0);
			UnitDefinitionDraft dependencyDraft = new(template.Id,
				transitive ? "r893_external_dependency_update" : "r892_external_dependency_update",
				template with { Name = scenario.ToUpperInvariant() + " External Dependency Update" });
			dependencyHashBefore = externalWriter.PackageContentSha256;
			Assert(externalWriter.TryCreateUnitType(dependencyDraft, out externalPublishedId,
				out _, out _, out reason),
				"The independent Core writer must publish a valid new unit into the selected dependency: " + reason);
			dependencyHashAfterPublish = externalWriter.PackageContentSha256;
			Assert(!string.Equals(dependencyHashBefore, dependencyHashAfterPublish, StringComparison.Ordinal),
				"The external Core transaction must actually change the dependency package identity.");
			string dependencyDirectory = Path.Combine(packageRoot, externalPackageId);
			dependencyManifestAfterPublish = File.ReadAllBytes(Path.Combine(dependencyDirectory, "manifest.json"));
			dependencyPricesAfterPublish = File.ReadAllBytes(Path.Combine(dependencyDirectory, "prices.json"));
			dependencyUnitsAfterPublish = File.ReadAllBytes(Path.Combine(dependencyDirectory, "units.json"));

			InvokePrivate(form, "SaveCurrentProfile");
			staleStatus = GetPrivateFieldFrom<Label>(form, "_status").Text;
			bool targetUnitsUnchanged = File.Exists(Path.Combine(dependentDirectory, "units.json")) == targetUnitsExistedBefore
				&& (!targetUnitsExistedBefore || File.ReadAllBytes(Path.Combine(dependentDirectory, "units.json"))
					.SequenceEqual(targetUnitsBefore!));
			bool dependencyBytesUnchangedByStaleSave = File.ReadAllBytes(Path.Combine(dependencyDirectory, "manifest.json"))
				.SequenceEqual(dependencyManifestAfterPublish)
				&& File.ReadAllBytes(Path.Combine(dependencyDirectory, "prices.json")).SequenceEqual(dependencyPricesAfterPublish)
				&& File.ReadAllBytes(Path.Combine(dependencyDirectory, "units.json")).SequenceEqual(dependencyUnitsAfterPublish);
			bool intermediatePackageUnchanged = !transitive
				|| (ModPackageLoader.TryGetPackageContentSha256(intermediateDirectory,
					out string intermediateIdentityAfter, out string intermediateCheckReason)
					&& string.Equals(intermediateIdentityAfter, intermediateIdentityBefore, StringComparison.Ordinal)
					&& string.IsNullOrEmpty(intermediateCheckReason));
			bool targetHasTemporaryFiles = Directory.EnumerateFiles(dependentDirectory)
				.Any(path => Path.GetFileName(path).Contains("stage", StringComparison.OrdinalIgnoreCase)
					|| Path.GetFileName(path).Contains("rollback", StringComparison.OrdinalIgnoreCase));
			Assert(staleStatus.Contains("未保存", StringComparison.Ordinal)
				&& staleStatus.Contains("外部修改", StringComparison.Ordinal)
				&& CapturePriceEditorDraft(form) == expectedDraft
				&& JsonSerializer.Serialize(GetPrivateFieldFrom<List<PriceProfileFormDraft>>(form, "_undoHistory")) == undoHistoryBefore
				&& JsonSerializer.Serialize(GetPrivateFieldFrom<List<PriceProfileFormDraft>>(form, "_redoHistory")) == redoHistoryBefore
				&& (bool)(form.GetType().GetField("_currentProfileDirty", BindingFlags.Instance | BindingFlags.NonPublic)
					?.GetValue(form) ?? false)
				&& File.ReadAllBytes(dependentManifestPath).SequenceEqual(targetManifestBefore)
				&& File.ReadAllBytes(targetPricesPath).SequenceEqual(targetPricesBefore)
				&& targetUnitsUnchanged && dependencyBytesUnchangedByStaleSave && intermediatePackageUnchanged
				&& !targetHasTemporaryFiles
				&& !Directory.Exists(targetBackupRoot)
				&& recoveryStore.TryLoad(packageRoot, dependentId, targetPackageHashBefore,
					out IReadOnlyList<PriceProfileFormDraft> savedDrafts, out bool recoveryFound, out reason)
				&& recoveryFound && savedDrafts.SequenceEqual([expectedDraft]),
				"A dependency-stale price save must preserve the full dirty form/history and all package bytes while journaling the exact draft before any backup/stage side effect: " + reason);
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(form, "_draftRecoveryTimer").Stop();
		}

		using (var recoveredForm = new PriceProfileEditorForm(recoveryStore, targetBackupRoot))
		{
			recoveredForm.CreateControl();
			GetPrivateFieldFrom<TextBox>(recoveredForm, "_rootPath").Text = packageRoot;
			InvokePrivate(recoveredForm, "RefreshPackageList");
			SelectPriceEditorPackage(recoveredForm, dependentId);
			SelectPriceEditorDefinition(recoveredForm, "f35a");
			GetPrivateFieldFrom<System.Windows.Forms.Timer>(recoveredForm, "_draftRecoveryTimer").Stop();
			Assert(CapturePriceEditorDraft(recoveredForm) == expectedDraft
				&& GetPrivateFieldFrom<PriceProfileEditorSession>(recoveredForm, "_session").Catalog.TryGetUnit(externalPublishedId, out _)
				&& CapturePriceEditorDraft(recoveredForm).DefinitionId == expectedDraft.DefinitionId,
				"A fresh production price form must recover the exact stale-save draft against the newly loaded dependency closure.");
			Assert(recoveryStore.TryLoad(packageRoot, dependentId, targetPackageHashBefore,
				out IReadOnlyList<PriceProfileFormDraft> remainingDrafts, out bool remainingFound, out reason)
				&& remainingFound && remainingDrafts.SequenceEqual([expectedDraft]),
				"Reloading the current dependency closure must not clear the still-unpublished price recovery draft: " + reason);
		}

		ModCatalogLoadResult refreshed = ModPackageLoader.Load(packageRoot, [dependentId]);
		Assert(refreshed.Succeeded && refreshed.Catalog!.TryGetUnit(externalPublishedId, out _)
			&& refreshed.Catalog.UnitCosts.TryGetUnit("f35a", out _)
			&& File.ReadAllBytes(targetPricesPath).SequenceEqual(targetPricesBefore)
			&& !Directory.Exists(targetBackupRoot)
			&& !string.Equals(dependencyHashBefore, dependencyHashAfterPublish, StringComparison.Ordinal),
			"A new Core load must retain the external dependency update while the price profile remains an unpublished recoverable draft: "
			+ string.Join("; ", refreshed.Diagnostics.Select(diagnostic => diagnostic.Message)));
		Console.WriteLine("PRICE-AUTHORING-STALE-DEPENDENCY-SAVE transitiveDependency="
			+ transitive.ToString().ToLowerInvariant()
			+ " externalCoreDependencyUpdate=true staleFormSaveRejected=true dirtyDraftAndHistoryPreserved=true recoveryDraftRestored=true recoveryNotCleared=true freshCoreReload=true");
	}

	private static UnitDefinitionDraft BuildAirDefenseDraft(PriceProfileEditorSession session, string templateId,
		string localId, string name, string systemLocalId, decimal coordinationRangeKm)
	{
		using UnitDefinitionAuthoringDialog authoringDialog = new(session);
		authoringDialog.CreateControl();
		ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
		int templateIndex = FindTemplateIndex(templatePicker, templateId);
		Assert(templateIndex >= 0, $"The Core authoring selector must expose air-defense template {templateId}.");
		templatePicker.SelectedIndex = templateIndex;
		TextBox systemIdField = GetPrivateField<TextBox>(authoringDialog, "_airDefenseSystemLocalId");
		NumericUpDown coordinationRangeField = GetPrivateField<NumericUpDown>(authoringDialog, "_airDefenseCoordinationRangeKm");
		Assert(systemIdField.Enabled && coordinationRangeField.Enabled,
			$"Air-defense template {templateId} must enable group and coordination authoring.");
		GetPrivateField<TextBox>(authoringDialog, "_localId").Text = localId;
		GetPrivateField<TextBox>(authoringDialog, "_name").Text = name;
		systemIdField.Text = systemLocalId;
		coordinationRangeField.Value = coordinationRangeKm;
		UnitDefinitionDraft draft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
			.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
			?? throw new InvalidOperationException($"Authoring form returned no draft for {templateId}."));
		Assert(!authoringDialog.Visible
			&& draft.AirDefenseSystemLocalId == systemLocalId
			&& draft.EditedDefinition.AirDefenseCoordinationRangeKm == decimal.ToDouble(coordinationRangeKm),
			$"The hidden form must return the exact authored air-defense group and range for {templateId}.");
		return draft;
	}

	private static void AssertRejectedDraft(PriceProfileEditorSession session, UnitDefinitionDraft draft, string message)
	{
		string packageDirectory = Path.Combine(session.PackageRoot, session.PackageId);
		string unitsBefore = File.ReadAllText(Path.Combine(packageDirectory, "units.json"));
		string pricesBefore = File.ReadAllText(Path.Combine(packageDirectory, "prices.json"));
		string fingerprintBefore = session.Catalog.ContentFingerprint;
		Assert(!session.TryCreateUnitType(draft, out string id, out _, out _, out _)
			&& string.IsNullOrEmpty(id)
			&& session.Catalog.ContentFingerprint == fingerprintBefore
			&& File.ReadAllText(Path.Combine(packageDirectory, "units.json")) == unitsBefore
			&& File.ReadAllText(Path.Combine(packageDirectory, "prices.json")) == pricesBefore
			&& !session.Catalog.TryGetUnit(session.PackageId + ":" + draft.LocalId, out _), message);
	}

	private static void RunAuthoredLoadoutPresetRegression(PriceProfileEditorSession session)
	{
		UnitDefinition? template = session.GetUnitTemplates().FirstOrDefault(unit =>
			unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter
			&& unit.Hardpoints > 0
			&& unit.AvailableLoadoutPresets.Count > 0
			&& unit.CompatibleWeaponIds.Any(weaponId =>
				session.Catalog.TryGetWeapon(weaponId, out WeaponDefinition weapon)
				&& weapon.Role != WeaponRole.Gun
				&& !unit.DefaultLoadout.Any(entry => string.Equals(entry.WeaponId, weaponId, StringComparison.OrdinalIgnoreCase))));
		Assert(template is not null,
			"The unit catalog must contain an aircraft/helicopter with inherited Core presets and a compatible non-default store for the authoring regression.");
		UnitDefinition presetTemplate = template!;
		string selectedWeaponId = presetTemplate.CompatibleWeaponIds.First(weaponId =>
			session.Catalog.TryGetWeapon(weaponId, out WeaponDefinition weapon)
			&& weapon.Role != WeaponRole.Gun
			&& session.TryGetWeaponPrice(weaponId, out _)
			&& !presetTemplate.DefaultLoadout.Any(entry => string.Equals(entry.WeaponId, weaponId, StringComparison.OrdinalIgnoreCase)));

		LoadoutPreset authoredPreset;
		using (var presetDialog = new LoadoutPresetAuthoringDialog(session, presetTemplate))
		{
			presetDialog.CreateControl();
			GetPrivateFieldFrom<TextBox>(presetDialog, "_id").Text = "r785_air_to_air";
			GetPrivateFieldFrom<TextBox>(presetDialog, "_name").Text = "R785 Authoring Regression";
			GetPrivateFieldFrom<TextBox>(presetDialog, "_description").Text = "Synthetic editor regression loadout; not a real-world fit claim.";
			DataGridView weaponGrid = GetPrivateFieldFrom<DataGridView>(presetDialog, "_entries");
			DataGridViewRow? selectedRow = weaponGrid.Rows.Cast<DataGridViewRow>()
				.FirstOrDefault(row => string.Equals(row.Tag as string, selectedWeaponId, StringComparison.OrdinalIgnoreCase));
			Assert(selectedRow is not null, "The preset editor must show the compatible weapon with its stable Core ID.");
			selectedRow!.Cells["Selected"].Value = true;
			selectedRow.Cells["Count"].Value = 1;
			Assert(presetDialog.TryBuildPreset(out authoredPreset, out string reason),
				"The hidden preset editor must create a valid author-defined loadout: " + reason);
			Assert(!presetDialog.Visible && authoredPreset.Entries.Count == 1
				&& authoredPreset.Entries[0].WeaponId == selectedWeaponId && authoredPreset.Entries[0].Count == 1,
				"The authoring dialog must return exact stable weapon identity and count without opening a visible window.");
		}

		WeaponDefinition incompatibleWeapon = session.GetAuthorableWeapons().First(weapon =>
			weapon.Role != WeaponRole.Gun
			&& !presetTemplate.CompatibleWeaponIds.Contains(weapon.Id, StringComparer.OrdinalIgnoreCase));
		string packageDirectory = Path.Combine(session.PackageRoot, session.PackageId);
		string unitsPath = Path.Combine(packageDirectory, "units.json");
		string pricesPath = Path.Combine(packageDirectory, "prices.json");
		byte[] packageUnitsBefore = File.ReadAllBytes(unitsPath);
		byte[] packagePricesBefore = File.ReadAllBytes(pricesPath);
		UnitDefinitionDraft draft;
		var failedUpsertRecoveryStore = new UnitDefinitionDraftRecoveryStore(
			Path.Combine(session.PackageRoot, "r886-unit-preset-transaction-recovery"));
		using (var authoringDialog = new UnitDefinitionAuthoringDialog(session, failedUpsertRecoveryStore))
		{
			authoringDialog.CreateControl();
			System.Windows.Forms.Timer draftRecoveryTimer = GetPrivateFieldFrom<System.Windows.Forms.Timer>(
				authoringDialog, "_draftRecoveryTimer");
			draftRecoveryTimer.Stop();
			ComboBox templatePicker = GetPrivateField<ComboBox>(authoringDialog, "_template");
			int templateIndex = FindTemplateIndex(templatePicker, presetTemplate.Id);
			Assert(templateIndex >= 0, "The unit authoring selector must expose the selected aircraft/helicopter template.");
			templatePicker.SelectedIndex = templateIndex;
			Assert(GetPrivateField<ListBox>(authoringDialog, "_loadoutPresetList").Items.Count == 0,
				"A template's Core-generated or explicit presets must not silently inherit into a new definition.");
			GetPrivateField<TextBox>(authoringDialog, "_localId").Text = "r785-loadout-preset";
			GetPrivateField<TextBox>(authoringDialog, "_name").Text = "R785 Custom Loadout Preset";
			Assert(authoringDialog.TryUpsertAuthoredLoadoutPreset(authoredPreset, null, out string reason),
				"The unit editor must accept the preset through its normal add/update state path: " + reason);
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formBeforeRejectedPreset = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no state snapshot."));
			string formBeforeRejectedPresetJson = JsonSerializer.Serialize(formBeforeRejectedPreset);
			List<UnitDefinitionAuthoringFormState> undoHistory = GetPrivateField<List<UnitDefinitionAuthoringFormState>>(
				authoringDialog, "_undoHistory");
			List<UnitDefinitionAuthoringFormState> redoHistory = GetPrivateField<List<UnitDefinitionAuthoringFormState>>(
				authoringDialog, "_redoHistory");
			int undoCountBeforeRejectedPreset = undoHistory.Count;
			int redoCountBeforeRejectedPreset = redoHistory.Count;
			LoadoutPreset incompatiblePreset = new("r886_incompatible", "Invalid compatibility transaction",
				"This operation must be rejected without changing the parent draft.",
				Array.AsReadOnly([new LoadoutEntry(incompatibleWeapon.Id, 1)]));
			bool invalidPresetAccepted = authoringDialog.TryUpsertAuthoredLoadoutPreset(incompatiblePreset,
				null, out string invalidPresetReason);
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterRejectedPreset = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no state snapshot."));
			Assert(!invalidPresetAccepted && !string.IsNullOrWhiteSpace(invalidPresetReason)
				&& JsonSerializer.Serialize(formAfterRejectedPreset) == formBeforeRejectedPresetJson
				&& undoHistory.Count == undoCountBeforeRejectedPreset
				&& redoHistory.Count == redoCountBeforeRejectedPreset
				&& File.ReadAllBytes(unitsPath).SequenceEqual(packageUnitsBefore)
				&& File.ReadAllBytes(pricesPath).SequenceEqual(packagePricesBefore),
				"A Core-incompatible preset upsert must reject atomically without changing the parent document, Undo/Redo history, or published package files.");
			draftRecoveryTimer.Stop();
			UnitDefinitionAuthoringFormState formBeforeRejectedReplacement = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no replacement snapshot."));
			string formBeforeRejectedReplacementJson = JsonSerializer.Serialize(formBeforeRejectedReplacement);
			LoadoutPreset incompatibleReplacement = new("r887_incompatible_replacement", "Invalid replacement",
				"A rejected replacement must preserve the existing authored preset.",
				Array.AsReadOnly([new LoadoutEntry(incompatibleWeapon.Id, 1)]));
			bool invalidReplacementAccepted = authoringDialog.TryUpsertAuthoredLoadoutPreset(incompatibleReplacement,
				authoredPreset.Id, out string invalidReplacementReason);
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterRejectedReplacement = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no replacement result."));
			Assert(!invalidReplacementAccepted && !string.IsNullOrWhiteSpace(invalidReplacementReason)
				&& JsonSerializer.Serialize(formAfterRejectedReplacement) == formBeforeRejectedReplacementJson
				&& undoHistory.Count == undoCountBeforeRejectedPreset
				&& redoHistory.Count == redoCountBeforeRejectedPreset
				&& File.ReadAllBytes(unitsPath).SequenceEqual(packageUnitsBefore)
				&& File.ReadAllBytes(pricesPath).SequenceEqual(packagePricesBefore),
				"A Core-incompatible replacement must preserve the original preset, the full parent form, Undo/Redo history, and published package bytes.");
			LoadoutPreset staleTargetReplacement = new("r887_stale_target", "Stale replacement target",
				"A missing replacement target must not turn an edit into an add.", authoredPreset.Entries);
			bool staleTargetAccepted = authoringDialog.TryUpsertAuthoredLoadoutPreset(staleTargetReplacement,
				"r887_missing_target", out string staleTargetReason);
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterStaleTarget = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no stale-target result."));
			Assert(!staleTargetAccepted && !string.IsNullOrWhiteSpace(staleTargetReason)
				&& JsonSerializer.Serialize(formAfterStaleTarget) == formBeforeRejectedReplacementJson
				&& undoHistory.Count == undoCountBeforeRejectedPreset
				&& redoHistory.Count == redoCountBeforeRejectedPreset
				&& File.ReadAllBytes(unitsPath).SequenceEqual(packageUnitsBefore)
				&& File.ReadAllBytes(pricesPath).SequenceEqual(packagePricesBefore),
				"A stale preset edit identity must be rejected instead of appending a new preset or mutating history/package state.");
			ListBox authoredPresetList = GetPrivateField<ListBox>(authoringDialog, "_loadoutPresetList");
			Assert(authoredPresetList.Items.Count == 1,
				"The valid preset must still be present after both rejected replacement operations.");
			authoredPresetList.SelectedIndex = 0;
			InvokePrivate(authoringDialog, "RemoveSelectedLoadoutPreset");
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterPresetRemoval = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no post-removal snapshot."));
			Assert(formAfterPresetRemoval.Presets.Count == 0
				&& undoHistory.Count == undoCountBeforeRejectedPreset + 1
				&& redoHistory.Count == 0,
				"Removing an authored preset must create exactly one undoable parent-document edit.");
			InvokePrivate(authoringDialog, "UndoDraftEdit");
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterPresetUndo = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no post-undo snapshot."));
			Assert(JsonSerializer.Serialize(formAfterPresetUndo) == formBeforeRejectedReplacementJson
				&& formAfterPresetUndo.Presets.Count == 1
				&& formAfterPresetUndo.Presets[0].Id == authoredPreset.Id
				&& formAfterPresetUndo.Presets[0].Entries.Count == authoredPreset.Entries.Count
				&& undoHistory.Count == undoCountBeforeRejectedPreset
				&& redoHistory.Count == 1,
				"Undo must restore the exact authored preset contents and move the deletion into redo history.");
			InvokePrivate(authoringDialog, "RedoDraftEdit");
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterPresetRedo = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no post-redo snapshot."));
			Assert(formAfterPresetRedo.Presets.Count == 0
				&& undoHistory.Count == undoCountBeforeRejectedPreset + 1
				&& redoHistory.Count == 0,
				"Redo must reapply the preset deletion exactly once.");
			InvokePrivate(authoringDialog, "UndoDraftEdit");
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterPresetRestore = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no restored snapshot."));
			Assert(JsonSerializer.Serialize(formAfterPresetRestore) == formBeforeRejectedReplacementJson
				&& File.ReadAllBytes(unitsPath).SequenceEqual(packageUnitsBefore)
				&& File.ReadAllBytes(pricesPath).SequenceEqual(packagePricesBefore),
				"Undo after redo must restore the exact parent form and leave published package bytes untouched.");
			UnitDefinition alternateTemplate = session.GetUnitTemplates().First(unit =>
				unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter
				&& !string.Equals(unit.Id, presetTemplate.Id, StringComparison.OrdinalIgnoreCase)
				&& unit.Hardpoints > 0);
			ComboBox templateSelectorForSwitch = GetPrivateField<ComboBox>(authoringDialog, "_template");
			int alternateTemplateIndex = FindTemplateIndex(templateSelectorForSwitch, alternateTemplate.Id);
			Assert(alternateTemplateIndex >= 0,
				"The unit authoring selector must expose a second aviation template for draft-switch recovery.");
			templateSelectorForSwitch.SelectedIndex = alternateTemplateIndex;
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterTemplateSwitch = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no alternate-template snapshot."));
			string formAfterTemplateSwitchJson = JsonSerializer.Serialize(formAfterTemplateSwitch);
			Assert(formAfterTemplateSwitch.TemplateId == alternateTemplate.Id
				&& formAfterTemplateSwitch.Presets.Count == 0
				&& undoHistory.Count == undoCountBeforeRejectedPreset + 1
				&& redoHistory.Count == 0,
				"Switching templates must clear presets that belong to the previous source while recording one reversible parent edit.");
			InvokePrivate(authoringDialog, "UndoDraftEdit");
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterTemplateUndo = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no template-undo snapshot."));
			Assert(JsonSerializer.Serialize(formAfterTemplateUndo) == formBeforeRejectedReplacementJson
				&& formAfterTemplateUndo.TemplateId == presetTemplate.Id
				&& formAfterTemplateUndo.Presets.Count == 1
				&& formAfterTemplateUndo.Presets[0].Id == authoredPreset.Id
				&& undoHistory.Count == undoCountBeforeRejectedPreset
				&& redoHistory.Count == 1,
				"Undo of a template switch must restore the prior template and exact custom preset data.");
			InvokePrivate(authoringDialog, "RedoDraftEdit");
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterTemplateRedo = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no template-redo snapshot."));
			Assert(JsonSerializer.Serialize(formAfterTemplateRedo) == formAfterTemplateSwitchJson
				&& formAfterTemplateRedo.TemplateId == alternateTemplate.Id
				&& formAfterTemplateRedo.Presets.Count == 0,
				"Redo of a template switch must reapply only the new template's draft state.");
			InvokePrivate(authoringDialog, "UndoDraftEdit");
			System.Windows.Forms.Application.DoEvents();
			UnitDefinitionAuthoringFormState formAfterTemplateRestore = (UnitDefinitionAuthoringFormState)(InvokePrivate(
				authoringDialog, "CaptureFormState") ?? throw new InvalidOperationException("The unit authoring form returned no restored template snapshot."));
			Assert(JsonSerializer.Serialize(formAfterTemplateRestore) == formBeforeRejectedReplacementJson,
				"A second undo must return to the exact prior authoring state after template redo.");
			draft = (UnitDefinitionDraft)(typeof(UnitDefinitionAuthoringDialog)
				.GetMethod("BuildDraft", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(authoringDialog, null)
				?? throw new InvalidOperationException("The loadout authoring form returned no unit draft."));
			Assert(draft.AuthoredLoadoutPresets?.Count == 1
				&& draft.AuthoredLoadoutPresets[0].Id == authoredPreset.Id
				&& draft.EditedDefinition.AvailableLoadoutPresets.Count == 0,
				"The authoring draft must carry only newly-authored presets, separate from the selected template data.");
		}

		Assert(session.TryCreateUnitType(draft, out string definitionId, out _, out _, out string createReason),
			"The normal unit-definition authoring and Core package writer must persist a custom preset: " + createReason);
		ModCatalogLoadResult reloaded = ModPackageLoader.Load(session.PackageRoot, [session.PackageId]);
		Assert(reloaded.Succeeded && reloaded.Catalog!.TryGetUnit(definitionId, out _),
			"The Core package reload must accept and recover the new unit with its authored preset: "
			+ string.Join("; ", reloaded.Diagnostics.Select(diagnostic => diagnostic.Message)));
		UnitDefinition authoredUnit = reloaded.Catalog!.GetUnit(definitionId);
		Assert(authoredUnit!.AvailableLoadoutPresets.Count == 1
			&& authoredUnit.AvailableLoadoutPresets[0].Id == authoredPreset.Id
			&& authoredUnit.AvailableLoadoutPresets[0].Name == authoredPreset.Name
			&& authoredUnit.AvailableLoadoutPresets[0].Description == authoredPreset.Description
			&& authoredUnit.AvailableLoadoutPresets[0].Entries.SequenceEqual(authoredPreset.Entries),
			"The package serialization roundtrip must preserve preset identity, description, weapon ID and exact count.");

		SimulationWorld world = new(seed: 20261027, catalog: reloaded.Catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = false
		};
		world.SetBattlefieldSize(200.0, 200.0);
		Unit? deployed = world.Deploy(authoredUnit, Faction.Defender, 100.0, 100.0, authoredUnit.DefaultLoadout, out string deployReason);
		Assert(deployed is not null, "Core must deploy the reloaded unit before switching to the new preset: " + deployReason);
		Assert(world.TrySetLoadoutPreset(deployed!, authoredPreset.Id, out string switchReason),
			"The normal in-battle Core loadout-preset API must find and apply the authored preset: " + switchReason);
		Assert(deployed!.Loadout.Count == 1
			&& deployed.Loadout[0].Definition.Id == selectedWeaponId
			&& deployed.Loadout[0].RemainingCount == 1,
			"Applying the authored preset must update the deployed aircraft's real mounted stores, not just display a selection.");
		RunAuthoredLoadoutPresetBudgetPurchaseRegression(reloaded.Catalog!, authoredUnit, authoredPreset,
			selectedWeaponId);

		AssertRejectedDraft(session, draft with
		{
			LocalId = "r785-incompatible-loadout",
			AuthoredLoadoutPresets = [new LoadoutPreset("invalid_incompatible", "Invalid", string.Empty,
				[new LoadoutEntry(incompatibleWeapon.Id, 1)])]
		}, "Core must reject a preset weapon absent from the platform compatibility list and leave both package files unchanged.");
		AssertRejectedDraft(session, draft with
		{
			LocalId = "r785-overfilled-loadout",
			AuthoredLoadoutPresets = [new LoadoutPreset("invalid_overfilled", "Invalid", string.Empty,
				[new LoadoutEntry(selectedWeaponId, presetTemplate.Hardpoints + 1)])]
		}, "Core must reject a preset that exceeds the platform's non-gun hardpoint capacity without modifying the package.");
		Console.WriteLine($"UNIT-AUTHORING-LOADOUT-PRESETS template={presetTemplate.Id} preset={authoredPreset.Id} weapon={selectedWeaponId} roundtrip=true runtimeSwitch=true budgetPurchase=true replaySafe=true failedUpsertAtomic=true failedReplacementAtomic=true staleReplacementRejected=true removalUndoRedo=true templateSwitchUndoRedo=true incompatibleRejected=true overfillRejected=true inheritedPresetCount=0");
	}

	private static void RunAuthoredLoadoutPresetBudgetPurchaseRegression(
		SimulationContentCatalog catalog,
		UnitDefinition definition,
		LoadoutPreset expectedPreset,
		string expectedWeaponId)
	{
		SimulationWorld purchaseWorld = new(seed: 20261028, catalog: catalog)
		{
			Mode = GameMode.FreeBattle,
			PlayerFaction = Faction.Defender
		};
		purchaseWorld.SetBattlefieldSize(200.0, 200.0);
		BudgetMatchRules rules = new()
		{
			ScenarioId = "r786-authored-loadout-purchase",
			ScenarioName = "Authored loadout purchase regression",
			ScenarioVersion = 1,
			PlayerFaction = Faction.Defender,
			DefenderInitialBudgetUsd = 1_000_000_000,
			AttackerInitialBudgetUsd = 1_000_000,
			PricePolicyVersion = purchaseWorld.Catalog.UnitCosts.PolicyVersion,
			PriceCatalogFingerprint = purchaseWorld.Catalog.UnitCosts.Fingerprint,
			AllowedUnitDefinitionIds = [definition.Id, "hq", "su34"],
			DeploymentZones =
			[
				new() { Faction = Faction.Defender, MinimumXKm = 0.0, MaximumXKm = 100.0, MinimumYKm = 0.0, MaximumYKm = 200.0 },
				new() { Faction = Faction.Attacker, MinimumXKm = 100.0, MaximumXKm = 200.0, MinimumYKm = 0.0, MaximumYKm = 200.0 }
			]
		};
		Assert(purchaseWorld.TryBeginBudgetMatch(rules, out string reason),
			"The newly authored unit must enter a real budget-mode world with the active price-catalog identity: " + reason);
		Assert(purchaseWorld.TryAddScenarioGrant("r786-purchase-hq", "hq", Faction.Defender, 10.0, 100.0,
			null, out _, out reason)
			&& purchaseWorld.TryAddScenarioGrant("r786-purchase-opponent", "su34", Faction.Attacker, 190.0, 100.0,
				null, out _, out reason),
			"The purchase regression must use the same Core grant path as a configured scenario's initial assets: " + reason);

		LoadoutPreset? activePreset = purchaseWorld.Catalog.GetLoadoutPresets(definition)
			.SingleOrDefault(preset => string.Equals(preset.Id, expectedPreset.Id, StringComparison.Ordinal));
		Assert(activePreset is not null && activePreset.Name == expectedPreset.Name
			&& activePreset.Entries.SequenceEqual(expectedPreset.Entries),
			"The active Core catalog must expose the package-authored preset that the deployment selector presents.");
		Assert(activePreset!.Entries.Count == 1
			&& string.Equals(activePreset.Entries[0].WeaponId, expectedWeaponId, StringComparison.OrdinalIgnoreCase)
			&& activePreset.Entries[0].Count == 1,
			"The named preset selection must resolve to its exact compatible weapon/count payload.");
		LoadoutPreset selectedPreset = activePreset!;

		Assert(purchaseWorld.TryGetBudgetLoadoutCostPreview(definition.Id, selectedPreset.Entries,
			out IReadOnlyList<BudgetCostLine> previewLines, out long previewTotalUsd, out reason),
			"The deployment selector's selected named preset must produce a real Core price preview: " + reason);
		Assert(purchaseWorld.TryGetBudgetPurchaseQuote(definition.Id, Faction.Defender, 40.0, 100.0,
			selectedPreset.Entries, out BudgetPurchaseQuote? quote, out reason) && quote is not null,
			"The normal budget quote API must accept the named preset selected from the reloaded Core catalog: " + reason);
		BudgetPurchaseQuote purchaseQuote = quote!;
		Assert(purchaseQuote.InitialLoadout.SequenceEqual(selectedPreset.Entries)
			&& purchaseQuote.Lines.Count == previewLines.Count
			&& purchaseQuote.Lines.Zip(previewLines).All(pair => pair.First.Kind == pair.Second.Kind
				&& pair.First.ItemId == pair.Second.ItemId && pair.First.Quantity == pair.Second.Quantity
				&& pair.First.UnitPriceUsd == pair.Second.UnitPriceUsd
				&& pair.First.LineTotalUsd == pair.Second.LineTotalUsd)
			&& purchaseQuote.TotalUsd == previewTotalUsd,
			"The user's named-preset preview and the authoritative purchase quote must have identical loadout and price lines.");
		BudgetCostLine? selectedWeaponLine = purchaseQuote.Lines.SingleOrDefault(line =>
			line.Kind == BudgetCostLineKind.Weapon
			&& string.Equals(line.ItemId, expectedWeaponId, StringComparison.OrdinalIgnoreCase));
		Assert(selectedWeaponLine is { Quantity: 1, UnitPriceUsd: > 0 }
			&& purchaseQuote.Lines.Count(line => line.Kind == BudgetCostLineKind.Weapon) == 1,
			"The selected preset's weapon must be explicitly priced once rather than omitted or charged alongside the default stores.");

		Assert(purchaseWorld.TryGetBudgetBalance(Faction.Defender, out long balanceBefore, out reason),
			"The purchase regression must read the Core-owned pre-transaction balance: " + reason);
		const string requestId = "r786-authored-preset-purchase";
		Assert(purchaseWorld.TryCommitBudgetPurchase(requestId, purchaseQuote, out Unit? purchasedUnit,
			out bool alreadyCommitted, out reason) && purchasedUnit is not null && !alreadyCommitted,
			"The named preset must be applied as the purchased unit's initial real loadout through the normal atomic commit: " + reason);
		Unit committedUnit = purchasedUnit!;
		Assert(committedUnit.Definition.Id == definition.Id && committedUnit.Loadout.Count == 1
			&& string.Equals(committedUnit.Loadout[0].Definition.Id, expectedWeaponId, StringComparison.OrdinalIgnoreCase)
			&& committedUnit.Loadout[0].InitialCount == 1
			&& committedUnit.Loadout[0].RemainingCount == 1,
			"The paid unit instance must contain exactly the weapon selected by its named preset.");
		Assert(purchaseWorld.TryGetBudgetBalance(Faction.Defender, out long balanceAfterCommit, out reason)
			&& balanceAfterCommit == balanceBefore - purchaseQuote.TotalUsd,
			"The exact quoted platform-plus-selected-payload total must be deducted once: " + reason);
		BudgetLedgerEntry purchaseEntry = purchaseWorld.GetBudgetLedgerSnapshot().Single(entry =>
			entry.Kind == BudgetLedgerEntryKind.Purchase && entry.RequestId == requestId);
		Assert(purchaseEntry.AmountUsd == purchaseQuote.TotalUsd && purchaseEntry.Units.Count == 1
			&& purchaseEntry.Units[0].DefinitionId == definition.Id
			&& purchaseEntry.Units[0].InitialLoadout.SequenceEqual(selectedPreset.Entries),
			"The Core purchase ledger and purchased-unit snapshot must retain the same authored initial preset and amount.");

		int unitCountAfterCommit = purchaseWorld.Units.Count;
		Assert(purchaseWorld.TryCommitBudgetPurchase(requestId, purchaseQuote, out Unit? replayedUnit,
			out bool replayWasCommitted, out reason) && replayWasCommitted
			&& ReferenceEquals(replayedUnit, committedUnit)
			&& purchaseWorld.Units.Count == unitCountAfterCommit
			&& purchaseWorld.TryGetBudgetBalance(Faction.Defender, out long balanceAfterReplay, out _)
			&& balanceAfterReplay == balanceAfterCommit
			&& purchaseWorld.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Purchase
				&& entry.RequestId == requestId) == 1,
			"Repeated confirmation of the same named-preset quote must return the original unit without a second charge or instance.");

		Assert(!purchaseWorld.TrySetLoadoutPreset(committedUnit, "default", out _)
			&& committedUnit.Loadout.Count == 1
			&& string.Equals(committedUnit.Loadout[0].Definition.Id, expectedWeaponId, StringComparison.OrdinalIgnoreCase)
			&& committedUnit.Loadout[0].RemainingCount == 1
			&& purchaseWorld.TryGetBudgetBalance(Faction.Defender, out long balanceAfterRejectedReconfiguration, out _)
			&& balanceAfterRejectedReconfiguration == balanceAfterCommit
			&& purchaseWorld.GetBudgetLedgerSnapshot().Count(entry => entry.Kind == BudgetLedgerEntryKind.Purchase) == 1,
			"A purchased unit cannot switch to another named preset for free; rejection must preserve its actual stores, balance and ledger.");
		Assert(purchaseWorld.StartFreeBattle(out reason),
			"A unit purchased with its author-defined named preset must be allowed into the same Core battle simulation: " + reason);
		purchaseWorld.Update(0.05);
		Assert(committedUnit.IsAlive && committedUnit.Loadout.Count == 1
			&& string.Equals(committedUnit.Loadout[0].Definition.Id, expectedWeaponId, StringComparison.OrdinalIgnoreCase),
			"The purchased preset payload must remain the live unit's actual mounted store after a simulation step.");
		Console.WriteLine($"BUDGET-AUTHORED-LOADOUT-PURCHASE preset={selectedPreset.Id} weapon={expectedWeaponId} previewMatchesQuote=true selectedWeaponPriced=true committedInventory=true replaySafe=true freePresetChangeRejected=true activeAfterTick=true");
	}

	private static T GetPrivateFieldFrom<T>(object instance, string name) where T : class
		=> instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(instance) as T
			?? throw new InvalidOperationException($"The control field {name} is unavailable on {instance.GetType().Name}.");

	private static int? RunInfraredFlareScenario(SimulationContentCatalog catalog, UnitDefinition targetDefinition)
	{
		SimulationWorld world = new(seed: 20261027, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = false
		};
		world.SetBattlefieldSize(600.0, 400.0);
		Unit? attacker = world.Deploy(catalog.GetUnit("f16c"), Faction.Attacker, 100.0, 200.0, out string attackerReason);
		Assert(attacker is not null, "Core must deploy the F-16 source before the infrared seeker regression: " + attackerReason);
		Unit? target = world.Deploy(targetDefinition, Faction.Defender, 98.0, 200.0, out string targetReason);
		Assert(target is not null, "Core must deploy the authored flare target before the infrared seeker regression: " + targetReason);
		Unit liveAttacker = attacker!;
		Unit liveTarget = target!;
		liveAttacker.AutoControl = false;
		liveTarget.AutoControl = false;
		liveAttacker.AltitudeKm = 6.0;
		liveTarget.AltitudeKm = 6.0;
		world.Update(3.0);
		Assert(world.CommandFire(liveAttacker, liveTarget, "aim9x", out string fireReason),
			"The F-16 must launch its existing AIM-9X against the radar-detected target before comparing flare signals: " + fireReason);
		Assert(world.ReleaseCountermeasures(liveTarget, CountermeasureType.Flare, out string flareReason),
			"The target must release a real flare countermeasure through the Core command: " + flareReason);
		world.Update(0.05);
		Projectile missile = world.Projectiles.Single(projectile => projectile.SourceUnitId == liveAttacker.Id);
		return missile.GuidanceCountermeasureId;
	}

	private static TacticalTrackSource RunSensorModalityScenario(SimulationContentCatalog catalog, UnitDefinition sensorDefinition)
	{
		SimulationWorld world = new(seed: 20261027, catalog: catalog)
		{
			Mode = GameMode.Sandbox,
			IsPaused = false
		};
		world.SetBattlefieldSize(600.0, 400.0);
		Unit? sensor = world.Deploy(sensorDefinition, Faction.Attacker, 100.0, 200.0, out string sensorReason);
		Assert(sensor is not null, "Core must deploy the sensor modality test unit: " + sensorReason);
		Unit? target = world.Deploy(catalog.GetUnit("f16c"), Faction.Defender, 101.5, 200.0, out string targetReason);
		Assert(target is not null, "Core must deploy a target for the sensor modality consumer test: " + targetReason);
		Unit liveSensor = sensor!;
		Unit liveTarget = target!;
		liveSensor.AutoControl = false;
		liveSensor.HeadingDegrees = 0.0;
		liveSensor.AltitudeKm = 0.3;
		liveTarget.AutoControl = false;
		liveTarget.AltitudeKm = 0.3;
		world.RefreshSensorTracksNow();
		RadarContact[] contacts = world.GetRadarContacts(liveSensor)
			.Where(contact => contact.UnitId == liveTarget.Id)
			.ToArray();
		Assert(contacts.Length == 1,
			$"The Core sensor modality scenario must yield one shared target contact for {sensorDefinition.Id}; found {contacts.Length}.");
		return contacts[0].Sources;
	}

	private static void AssertAuthoredEngineMaximumThrustConsumed(SimulationContentCatalog catalog,
		UnitDefinition template, UnitDefinition authoredDefinition)
	{
		static double Run(SimulationContentCatalog contentCatalog, UnitDefinition definition)
		{
			SimulationWorld world = new(seed: 20261027, catalog: contentCatalog)
			{
				Mode = GameMode.Sandbox,
				IsPaused = false
			};
			world.SetBattlefieldSize(600.0, 400.0);
			Unit? aircraft = world.Deploy(definition, Faction.Defender, 300.0, 200.0, out string deployReason);
			Assert(aircraft is not null, "Core must deploy the fixed-wing jet before maximum-thrust integration: " + deployReason);
			Unit liveAircraft = aircraft!;
			liveAircraft.AltitudeKm = 6.096;
			Assert(world.SetDirectFlightControl(liveAircraft, true, out string controlReason),
				"Core must grant direct control before the afterburner thrust test: " + controlReason);
			Assert(world.SetDirectFlightThrottle(liveAircraft, 1.0, out string throttleReason),
				"Core must accept full throttle before the afterburner thrust test: " + throttleReason);
			Assert(world.SetDirectFlightAfterburner(liveAircraft, true, out string afterburnerReason),
				"Core must accept the aircraft's afterburner command: " + afterburnerReason);
			world.Update(0.1);
			return liveAircraft.AircraftPhysics.ThrustNewton;
		}

		double baselineNewton = Run(catalog, template);
		double authoredNewton = Run(catalog, authoredDefinition);
		double expectedIncreaseNewton = 1_000.0 * authoredDefinition.AircraftConfig!.EngineMaximumAfterburningThrustProfile.EngineCount
			* 4.4482216152605;
		Assert(baselineNewton > 0.0 && authoredNewton > baselineNewton
			&& Math.Abs((authoredNewton - baselineNewton) - expectedIncreaseNewton) < 25.0,
			$"The package-reloaded source-backed per-engine thrust points must reach the existing fixed-step aircraft force integrator; baseline/authored={baselineNewton:0.###}/{authoredNewton:0.###} N, actual/expected delta={authoredNewton - baselineNewton:0.###}/{expectedIncreaseNewton:0.###} N.");
		Console.WriteLine($"UNIT-AUTHORING-ENGINE-THRUST-FIXED-STEP baseline={baselineNewton:0.###}N authored={authoredNewton:0.###}N delta={authoredNewton - baselineNewton:0.###}N");
	}

	private static void AssertAuthoredFuelFlowConsumed(SimulationContentCatalog catalog,
		UnitDefinition template, UnitDefinition authoredDefinition)
	{
		static double Run(SimulationContentCatalog contentCatalog, UnitDefinition definition)
		{
			SimulationWorld world = new(seed: 20261027, catalog: contentCatalog)
			{
				Mode = GameMode.Sandbox,
				IsPaused = false
			};
			world.SetBattlefieldSize(600.0, 400.0);
			Unit? aircraft = world.Deploy(definition, Faction.Defender, 300.0, 200.0, out string deployReason);
			Assert(aircraft is not null, "Core must deploy the fixed-wing aircraft before fuel-flow integration: " + deployReason);
			Unit liveAircraft = aircraft!;
			Assert(world.SetDirectFlightControl(liveAircraft, true, out string controlReason),
				"Core must grant direct control before the fuel-flow fixed step: " + controlReason);
			Assert(world.SetDirectFlightThrottle(liveAircraft, 1.0, out string throttleReason),
				"Core must accept full throttle before the fuel-flow fixed step: " + throttleReason);
			Assert(world.SetDirectFlightAfterburner(liveAircraft, true, out string afterburnerReason),
				"Core must accept the aircraft's afterburner command before fuel-flow integration: " + afterburnerReason);
			liveAircraft.AircraftPhysics.Throttle = 1.0;
			world.Update(0.1);
			return liveAircraft.AircraftPhysics.FuelMassKg;
		}

		double baselineMassKg = Run(catalog, template);
		double profiledMassKg = Run(catalog, authoredDefinition);
		Assert(baselineMassKg > profiledMassKg && profiledMassKg > 0.0,
			$"The reloaded source-conditioned fuel-flow chart must feed the existing fixed-step fuel owner; baseline/profiled remaining mass={baselineMassKg:0.###}/{profiledMassKg:0.###} kg.");
		Console.WriteLine($"UNIT-AUTHORING-ENGINE-FUEL-FLOW-FIXED-STEP baselineRemaining={baselineMassKg:0.###}kg profiledRemaining={profiledMassKg:0.###}kg burnDelta={baselineMassKg - profiledMassKg:0.###}kg");
	}

	private static void AssertAuthoredHelicopterRotorPowerConsumed(SimulationContentCatalog catalog,
		UnitDefinition template, UnitDefinition authoredDefinition)
	{
		static (double LiftNewton, double VerticalVelocityMps) Run(
			SimulationContentCatalog contentCatalog, UnitDefinition definition)
		{
			SimulationWorld world = new(seed: 20261027, catalog: contentCatalog)
			{
				Mode = GameMode.Sandbox,
				IsPaused = false
			};
			world.SetBattlefieldSize(600.0, 400.0);
			Unit? helicopter = world.Deploy(definition, Faction.Defender, 300.0, 200.0, out string deployReason);
			Assert(helicopter is not null, "Core must deploy the helicopter before rotor-power integration: " + deployReason);
			Unit liveHelicopter = helicopter!;
			liveHelicopter.AltitudeKm = 3.0;
			AircraftPhysicsState physics = liveHelicopter.AircraftPhysics;
			physics.SpeedKph = 0.0;
			physics.VelocityXKmPerSecond = 0.0;
			physics.VelocityYKmPerSecond = 0.0;
			physics.VerticalVelocityKmPerSecond = 0.0;
			physics.Orientation = FlightQuaternion.FromHeadingPitchRoll(liveHelicopter.HeadingDegrees, 0.0, 0.0);
			Assert(world.SetDirectFlightControl(liveHelicopter, true, out string controlReason),
				"Core must grant direct control for the helicopter rotor-power integration: " + controlReason);
			Assert(world.SetDirectFlightInput(liveHelicopter, 0.0, 0.0, 0.0, out string inputReason),
				"Core must accept neutral helicopter control input: " + inputReason);
			Assert(world.SetDirectFlightThrottle(liveHelicopter, 0.78, out string throttleReason),
				"Core must accept the helicopter collective command: " + throttleReason);
			world.Update(0.1);
			return (physics.LiftNewton, physics.VerticalVelocityKmPerSecond * 1000.0);
		}

		(double LiftNewton, double VerticalVelocityMps) baseline = Run(catalog, template);
		(double LiftNewton, double VerticalVelocityMps) authored = Run(catalog, authoredDefinition);
		Assert(baseline.LiftNewton > 0.0 && authored.LiftNewton > 0.0
			&& authored.LiftNewton < baseline.LiftNewton * 0.85
			&& authored.VerticalVelocityMps < baseline.VerticalVelocityMps - 0.2,
			$"The reloaded author-edited rotor area, installed power and useful-power fraction must alter production Core fixed-step rotor thrust and vertical acceleration; baseline/authored lift={baseline.LiftNewton:0.###}/{authored.LiftNewton:0.###} N and vertical speed={baseline.VerticalVelocityMps:0.###}/{authored.VerticalVelocityMps:0.###} m/s.");
		Console.WriteLine($"UNIT-AUTHORING-ROTOR-POWER baselineLift={baseline.LiftNewton:0.###}N authoredLift={authored.LiftNewton:0.###}N baselineVz={baseline.VerticalVelocityMps:0.###}mps authoredVz={authored.VerticalVelocityMps:0.###}mps");
	}

	private static void AssertAuthoredTurbopropPowerConsumed(SimulationContentCatalog catalog,
		UnitDefinition template, UnitDefinition authoredDefinition)
	{
		static (double ThrustNewton, double Throttle, double DensityFactor) Run(
			SimulationContentCatalog contentCatalog, UnitDefinition definition)
		{
			SimulationWorld world = new(seed: 20261028, catalog: contentCatalog)
			{
				Mode = GameMode.Sandbox,
				IsPaused = false
			};
			world.SetBattlefieldSize(600.0, 400.0);
			Unit? aircraft = world.Deploy(definition, Faction.Defender, 300.0, 200.0, out string deployReason);
			Assert(aircraft is not null, "Core must deploy the turboprop definition before shaft-power integration: " + deployReason);
			Unit liveAircraft = aircraft!;
			liveAircraft.AltitudeKm = 3.0;
			AircraftPhysicsState physics = liveAircraft.AircraftPhysics;
			const double testSpeedMetersPerSecond = 30.0;
			double headingRadians = liveAircraft.HeadingDegrees * Math.PI / 180.0;
			physics.SpeedKph = testSpeedMetersPerSecond * 3.6;
			physics.VelocityXKmPerSecond = Math.Cos(headingRadians) * testSpeedMetersPerSecond / 1000.0;
			physics.VelocityYKmPerSecond = Math.Sin(headingRadians) * testSpeedMetersPerSecond / 1000.0;
			physics.VerticalVelocityKmPerSecond = 0.0;
			physics.Orientation = FlightQuaternion.FromHeadingPitchRoll(liveAircraft.HeadingDegrees, 0.0, 0.0);
			Assert(world.SetDirectFlightControl(liveAircraft, true, out string controlReason),
				"Core must grant direct control for the turboprop shaft-power integration: " + controlReason);
			Assert(world.SetDirectFlightInput(liveAircraft, 0.0, 0.0, 0.0, out string inputReason),
				"Core must accept neutral turboprop control input: " + inputReason);
			Assert(world.SetDirectFlightThrottle(liveAircraft, 0.78, out string throttleReason),
				"Core must accept a fixed turboprop throttle command: " + throttleReason);
			world.Update(0.1);
			double densityFactor = Math.Clamp(Math.Pow(physics.AirDensityKgPerM3 / 1.225, 0.16), 0.62, 1.05);
			return (physics.ThrustNewton, physics.Throttle, densityFactor);
		}

		(double ThrustNewton, double Throttle, double DensityFactor) baseline = Run(catalog, template);
		(double ThrustNewton, double Throttle, double DensityFactor) authored = Run(catalog, authoredDefinition);
		AircraftConfig templateConfig = template.AircraftConfig
			?? throw new InvalidOperationException("The Core turboprop template is missing its power model.");
		AircraftConfig authoredConfig = authoredDefinition.AircraftConfig
			?? throw new InvalidOperationException("The reloaded authored turboprop is missing its power model.");
		const double testSpeedMetersPerSecond = 30.0;
		double expectedRatio = (authoredConfig.MaximumShaftPowerWatts * authored.Throttle * authored.DensityFactor
			* authoredConfig.PropellerEfficiencyEstimate
			/ Math.Max(authoredConfig.MinimumPowerSpeedMetersPerSecond, testSpeedMetersPerSecond))
			/ (templateConfig.MaximumShaftPowerWatts * baseline.Throttle * baseline.DensityFactor
				* templateConfig.PropellerEfficiencyEstimate
				/ Math.Max(templateConfig.MinimumPowerSpeedMetersPerSecond, testSpeedMetersPerSecond));
		double actualRatio = authored.ThrustNewton / baseline.ThrustNewton;
		Assert(baseline.ThrustNewton > 0.0 && authored.ThrustNewton > baseline.ThrustNewton
			&& Math.Abs(actualRatio - expectedRatio) < 1E-9,
			$"The reloaded author-edited shaft power, efficiency, low-speed denominator, actual throttle, and air-density factor must feed the existing Core fixed-step turboprop thrust model; baseline/authored={baseline.ThrustNewton:0.###}/{authored.ThrustNewton:0.###} N, observed/expected ratio={actualRatio:0.########}/{expectedRatio:0.########}.");
		Console.WriteLine($"UNIT-AUTHORING-TURBOPROP-POWER baselineThrust={baseline.ThrustNewton:0.###}N authoredThrust={authored.ThrustNewton:0.###}N ratio={actualRatio:0.######}");
	}

	private static void AssertAuthoredAircraftPhysicsConsumed(SimulationContentCatalog catalog,
		UnitDefinition template, UnitDefinition authoredDefinition)
	{
		static (double RollRate, double PitchRate, double YawRate, double Drag, double DisplacementKm) Run(
			SimulationContentCatalog contentCatalog, UnitDefinition definition)
		{
			SimulationWorld world = new(seed: 20261027, catalog: contentCatalog)
			{
				Mode = GameMode.Sandbox,
				IsPaused = false
			};
			world.SetBattlefieldSize(600.0, 400.0);
			Unit? aircraft = world.Deploy(definition, Faction.Defender, 300.0, 200.0, out string deployReason);
			Assert(aircraft is not null, "Core must deploy the aircraft variant before flight-model integration: " + deployReason);
			Unit liveAircraft = aircraft!;
			double startingX = liveAircraft.X;
			double startingY = liveAircraft.Y;
			AircraftPhysicsState initializedPhysics = liveAircraft.AircraftPhysics;
			double supersonicTestSpeedKph = Math.Min(liveAircraft.MaxSpeedKph * 0.82, 1_800.0);
			double headingRadians = liveAircraft.HeadingDegrees * Math.PI / 180.0;
			initializedPhysics.SpeedKph = supersonicTestSpeedKph;
			initializedPhysics.VelocityXKmPerSecond = Math.Cos(headingRadians) * supersonicTestSpeedKph / 3_600.0;
			initializedPhysics.VelocityYKmPerSecond = Math.Sin(headingRadians) * supersonicTestSpeedKph / 3_600.0;
			Assert(world.SetDirectFlightControl(liveAircraft, true, out string controlReason),
				"Core must grant direct control to the deployed authoring-test aircraft: " + controlReason);
			Assert(world.SetDirectFlightInput(liveAircraft, 0.7, 0.7, 0.7, out string inputReason),
				"Core must accept finite bank/pitch/yaw input for the fixed-step flight check: " + inputReason);
			Assert(world.SetDirectFlightThrottle(liveAircraft, 0.78, out string throttleReason),
				"Core must accept the shared direct-control throttle command: " + throttleReason);
			world.Update(0.1);
			AircraftPhysicsState physics = liveAircraft.AircraftPhysics;
			return (physics.RollRateDegreesPerSecond, physics.PitchRateDegreesPerSecond,
				physics.YawRateDegreesPerSecond, physics.DragNewton,
				Math.Sqrt(Math.Pow(liveAircraft.X - startingX, 2.0) + Math.Pow(liveAircraft.Y - startingY, 2.0)));
		}

		(double RollRate, double PitchRate, double YawRate, double Drag, double DisplacementKm) baseline = Run(catalog, template);
		(double RollRate, double PitchRate, double YawRate, double Drag, double DisplacementKm) authored = Run(catalog, authoredDefinition);
		UnitDefinition supersonicDragOnlyDefinition = template with
		{
			AircraftConfig = template.AircraftConfig! with { SupersonicDragIncrementEstimate = 0.045 }
		};
		(double RollRate, double PitchRate, double YawRate, double Drag, double DisplacementKm) supersonicDragOnly =
			Run(catalog, supersonicDragOnlyDefinition);
		Assert(authored.RollRate > baseline.RollRate * 2.0
			&& authored.PitchRate > baseline.PitchRate * 1.5
			&& authored.YawRate > baseline.YawRate * 2.0
			&& authored.Drag > baseline.Drag
			&& supersonicDragOnly.Drag > baseline.Drag * 1.15
			&& baseline.DisplacementKm > 0.001 && authored.DisplacementKm > 0.001,
			$"The reloaded authored AircraftConfig must measurably affect Core control response, subsonic aerodynamic drag and integrated position, and the independent transonic drag input must affect high-speed force; baseline/authored/dedicated high-speed drag={baseline.Drag:0.###}/{authored.Drag:0.###}/{supersonicDragOnly.Drag:0.###} N.");
		Console.WriteLine($"UNIT-AUTHORING-FLIGHT-MODEL baselineRollPitchYawDrag={baseline.RollRate:0.###}/{baseline.PitchRate:0.###}/{baseline.YawRate:0.###}/{baseline.Drag:0.###} authored={authored.RollRate:0.###}/{authored.PitchRate:0.###}/{authored.YawRate:0.###}/{authored.Drag:0.###} highSpeedDragOnly={supersonicDragOnly.Drag:0.###} displacementKm={authored.DisplacementKm:0.######}");
	}

	private static T GetPrivateField<T>(object instance, string name) where T : class
		=> typeof(UnitDefinitionAuthoringDialog).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(instance) as T
			?? throw new InvalidOperationException($"The authoring dialog field {name} is unavailable.");

	private static object? InvokePrivate(object instance, string name, params object?[] arguments)
	{
		MethodInfo method = instance.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
			?? throw new InvalidOperationException($"The editor method {name} is unavailable.");
		return method.Invoke(instance, arguments);
	}

	private static void SelectPriceEditorDefinition(PriceProfileEditorForm form, string definitionId)
	{
		InvokePrivate(form, "SelectDefinition", definitionId, true);
		InvokePrivate(form, "SelectGridRow", GetPrivateFieldFrom<DataGridView>(form, "_unitsGrid"), true);
	}

	private static int FindTemplateIndex(ComboBox picker, string id)
	{
		for (int index = 0; index < picker.Items.Count; index++)
		{
			object item = picker.Items[index]!;
			if (string.Equals(item.GetType().GetProperty("Id")?.GetValue(item) as string, id, StringComparison.OrdinalIgnoreCase))
				return index;
		}
		return -1;
	}

	private static int FindSensorModalityIndex(ComboBox picker, SensorModality modality)
	{
		for (int index = 0; index < picker.Items.Count; index++)
		{
			object item = picker.Items[index]!;
			if (item.GetType().GetProperty("Value")?.GetValue(item) is SensorModality value && value == modality)
				return index;
		}
		return -1;
	}

	private static void VerifyAuthoredUnitBudgetScenarioRuntime(string modRoot,
		SimulationContentCatalog enabledCatalog, SimulationContentCatalog disabledCatalog,
		UnitDefinition authoredUnit)
	{
		const string scenarioId = "scenario.r848-authored-unit-runtime";
		const string assetRequestId = "r848.authored-unit-purchase";
		string scenarioRoot = Path.Combine(modRoot, "r848-scenarios");
		Assert(enabledCatalog.EnabledMods.Any(package => package.Id == "r733editor"),
			"The enabled runtime catalog must carry the authored unit package identity before creating a dependent scenario.");
		ModPackageIdentity authoredPackageIdentity = enabledCatalog.EnabledMods.Single(package => package.Id == "r733editor");
		Assert(enabledCatalog.GetDeployableUnits().Any(unit => unit.Id == authoredUnit.Id),
			"A newly authored package unit must enter the same deployable catalog the scenario author consumes.");
		Assert(BudgetScenarioAuthoringSession.TryCreateFromStarter(scenarioRoot, scenarioId,
			"R848 Authored Unit Runtime Link", BudgetMatchScenarioFactory.StarterDefenseScenarioId,
			enabledCatalog, null, out BudgetScenarioAuthoringSession? created, out string reason)
			&& created is not null,
			"A real package-authored catalog must create a dependent scenario draft: " + reason);
		BudgetScenarioAuthoringSession session = created!;
		Assert(session.GetAllowedUnitDefinitionIds().Contains(authoredUnit.Id, StringComparer.OrdinalIgnoreCase),
			"The formal starter-derived purchase pool must include the active authored unit definition.");
		BudgetScenarioInitialAsset purchasedAsset = new()
		{
			RequestId = assetRequestId,
			Kind = BudgetScenarioAssetKind.PurchasedUnit,
			DefinitionId = authoredUnit.Id,
			Faction = Faction.Defender,
			XKm = 100.125,
			YKm = 120.75,
			InitialLoadout = authoredUnit.DefaultLoadout
				.Select(loadout => new LoadoutEntry(loadout.WeaponId, loadout.Count)).ToList()
		};
		Assert(session.TryReplaceInitialAssets(session.GetInitialAssets().Append(purchasedAsset), out reason),
			"The scenario editor must accept a purchase of the enabled authored unit through Core validation: " + reason);
		BudgetScenarioPlacementPreview preview = session.GetInitialAssetPlacementPreview();
		Assert(preview.IsValid && preview.InitialPurchaseCostUsd > 0
			&& preview.Composition.Any(line => line.DefinitionId == authoredUnit.Id),
			"The authored scenario must quote and preview the package unit as a real priced purchase.");
		Assert(session.TryPublishNewVersion("1.0.0", out BudgetScenarioPackageIdentity? published, out reason)
			&& published is not null,
			"The unit-dependent scenario must publish through the existing immutable package library: " + reason);
		BudgetScenarioPackageIdentity publishedIdentity = published
			?? throw new InvalidOperationException("The scenario publisher returned no immutable package identity.");
		if (!BudgetScenarioLibrary.TryOpen(scenarioRoot, enabledCatalog, null,
			out BudgetScenarioLibrary? library, out reason) || library is null)
			throw new InvalidOperationException("The production scenario loader must reopen the authored package against the same content snapshot: " + reason);
		if (!library.TryResolve(publishedIdentity, out BudgetScenarioPackageEntry? entry) || entry is null)
			throw new InvalidOperationException("The published unit-dependent scenario identity must resolve in the package library.");
		BudgetScenarioPackageManifest manifest = entry.CreateManifestCopy();
		BudgetScenarioPackageDependency dependency = manifest.Dependencies.SingleOrDefault(item => item.Id == "r733editor")
			?? throw new InvalidOperationException("The published scenario must pin its required authored-unit package.");
		BudgetScenarioTemplate packagedTemplate = entry.CreateTemplateCopy();
		Assert(dependency.Version == authoredPackageIdentity.Version
			&& dependency.ContentSha256 == authoredPackageIdentity.ContentSha256
			&& packagedTemplate.InitialAssets.Any(asset => asset.RequestId == assetRequestId
				&& asset.Kind == BudgetScenarioAssetKind.PurchasedUnit && asset.DefinitionId == authoredUnit.Id),
			"The scenario must preserve a stable unit reference and exact mod version/content fingerprint.");
		if (!BudgetMatchScenarioFactory.TryCreateScenario(scenarioId, enabledCatalog, null, library,
			out SimulationWorld? createdWorld, out reason) || createdWorld is null)
			throw new InvalidOperationException("The same Core factory used by the game must instantiate a scenario that references the authored unit: " + reason);
		SimulationWorld runtimeWorld = createdWorld;
		BudgetLedgerEntry purchase = runtimeWorld.GetBudgetLedgerSnapshot().SingleOrDefault(item => item.RequestId == assetRequestId)
			?? throw new InvalidOperationException("Runtime scenario creation must record the authored unit as a priced purchase.");
		BudgetMatchRules activeBudgetRules = runtimeWorld.ActiveBudgetRules
			?? throw new InvalidOperationException("The instantiated scenario must retain its authoritative budget rules.");
		Assert(purchase.Kind == BudgetLedgerEntryKind.Purchase && purchase.Faction == Faction.Defender
			&& purchase.AmountUsd > 0 && purchase.Units.Single().DefinitionId == authoredUnit.Id
			&& runtimeWorld.GetUnit(purchase.Units.Single().UnitId)?.Definition.Id == authoredUnit.Id
			&& activeBudgetRules.ScenarioPackageVersion == publishedIdentity.Version
			&& activeBudgetRules.ScenarioPackageContentSha256 == publishedIdentity.ContentSha256
			&& runtimeWorld.TryGetBudgetBalance(Faction.Defender, out long balance, out reason)
			&& balance < activeBudgetRules.DefenderInitialBudgetUsd,
			"The game factory must deploy the authored definition, charge its side's authoritative ledger, and retain the scenario identity: " + reason);
		Assert(runtimeWorld.StartFreeBattle(out reason),
			"The authored-unit scenario must start via the normal budget battle command: " + reason);
		runtimeWorld.Update(SimulationWorld.FixedSimulationStepSeconds);
		Assert(runtimeWorld.ElapsedSimulationSeconds >= SimulationWorld.FixedSimulationStepSeconds
			&& runtimeWorld.GetUnit(purchase.Units.Single().UnitId)?.IsAlive == true,
			"The authored unit must remain in the live scenario after a real Core fixed simulation step.");
		Assert(BudgetScenarioLibrary.TryOpen(scenarioRoot, disabledCatalog, null,
			out BudgetScenarioLibrary? missingDependencyLibrary, out _)
			&& missingDependencyLibrary is not null
			&& !missingDependencyLibrary.TryGetLatest(scenarioId, out _)
			&& !BudgetMatchScenarioFactory.TryCreateScenario(scenarioId, disabledCatalog, null,
				missingDependencyLibrary, out SimulationWorld? rejectedWorld, out _)
			&& rejectedWorld is null
			&& runtimeWorld.GetUnit(purchase.Units.Single().UnitId)?.IsAlive == true,
			"A missing enabled unit dependency must block a new scenario instance without invalidating the already-running world snapshot.");
		Console.WriteLine($"UNIT-AUTHORED-SCENARIO-RUNTIME scenario={scenarioId} unit={authoredUnit.Id} dependency={dependency.Version}/{dependency.ContentSha256} previewCost={preview.InitialPurchaseCostUsd} ledgerCost={purchase.AmountUsd} fixedStep={runtimeWorld.ElapsedSimulationSeconds:0.00}s missingDependencyRejected=true activeWorldPreserved=true");
	}

	private static void Assert(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
