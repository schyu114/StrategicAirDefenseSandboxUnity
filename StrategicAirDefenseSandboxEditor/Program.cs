namespace StrategicAirDefenseSandboxEditor;

internal static class Program
{
	[STAThread]
	private static int Main(string[] args)
	{
		if (args.Length == 1 && string.Equals(args[0], "--editor-window-layout-self-test", StringComparison.OrdinalIgnoreCase))
			return EditorWindowLayoutSelfTest.Run();
		if (args.Length == 2 && string.Equals(args[0], "--export-starter-budget-scenarios",
			StringComparison.OrdinalIgnoreCase))
			return BudgetScenarioStarterPackExporter.Run(args[1]);
		if (args.Length > 0 && string.Equals(args[0], "--budget-scenario-authoring-recovery-crash-child",
			StringComparison.OrdinalIgnoreCase))
			return BudgetScenarioAuthoringSelfTest.RunRecoveryCrashChild(args);
		if (args.Length > 0 && string.Equals(args[0], "--unit-definition-authoring-recovery-crash-child",
			StringComparison.OrdinalIgnoreCase))
			return PriceProfileEditorSelfTest.RunUnitDefinitionDraftRecoveryCrashChild(args);
		if (args.Length > 0 && string.Equals(args[0], "--price-profile-authoring-recovery-crash-child",
			StringComparison.OrdinalIgnoreCase))
			return PriceProfileEditorSelfTest.RunPriceProfileDraftRecoveryCrashChild(args);
		if (args.Any(argument => string.Equals(argument, "--budget-scenario-authoring-self-test", StringComparison.OrdinalIgnoreCase)))
			return BudgetScenarioAuthoringSelfTest.Run();
		int terrainAuthoringTestIndex = Array.FindIndex(args,
			argument => string.Equals(argument, "--terrain-authoring-self-test", StringComparison.OrdinalIgnoreCase));
		if (terrainAuthoringTestIndex >= 0)
		{
			if (args.Length == 1)
				return TerrainMapAuthoringSelfTest.Run();
			if (args.Length == 3 && terrainAuthoringTestIndex == 0
				&& string.Equals(args[1], "--export-package", StringComparison.OrdinalIgnoreCase)
				&& !string.IsNullOrWhiteSpace(args[2]))
				return TerrainMapAuthoringSelfTest.Run(args[2]);
			Console.Error.WriteLine("Usage: --terrain-authoring-self-test [--export-package <new .sasmap path>]");
			return 2;
		}
		if (args.Any(argument => string.Equals(argument, "--price-profile-multi-package-isolation-self-test", StringComparison.OrdinalIgnoreCase)))
			return PriceProfileEditorSelfTest.RunPriceProfileDraftMultiPackageIsolationSelfTest();
		if (args.Any(argument => string.Equals(argument, "--scenario-package-clean-root-closure-self-test", StringComparison.OrdinalIgnoreCase)))
			return BudgetScenarioAuthoringSelfTest.RunCleanContentRootPackageClosureSelfTest();
		if (args.Any(argument => string.Equals(argument, "--self-test", StringComparison.OrdinalIgnoreCase)))
		{
			int layoutResult = EditorWindowLayoutSelfTest.Run();
			if (layoutResult != 0)
				return layoutResult;
			int priceProfileResult = PriceProfileEditorSelfTest.Run();
			if (priceProfileResult != 0)
				return priceProfileResult;
			int scenarioResult = BudgetScenarioAuthoringSelfTest.Run();
			return scenarioResult != 0 ? scenarioResult : TerrainMapAuthoringSelfTest.Run();
		}

		ApplicationConfiguration.Initialize();
		Application.Run(new PriceProfileEditorForm());
		return 0;
	}
}
