namespace StrategicAirDefenseSandbox;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Any(static arg => string.Equals(arg, "--perf-ux-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = PerformanceAndUxSelfTest.Run();
            return;
        }
        if (args.Any(static arg => string.Equals(arg, "--irst-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = InfraredSensorSelfTest.Run();
            return;
        }
        if (args.Any(static arg => string.Equals(arg, "--custom-aircraft-loadouts-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = AircraftLoadoutPresetSelfTest.Run();
            return;
        }
        if (args.Any(static arg => string.Equals(arg, "--desktop-presentation-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = DesktopPresentationSelfTest.Run();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--terrain-map-document-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                TerrainMapDocumentSelfTest.Run();
                Console.WriteLine("TERRAIN MAP DOCUMENT SELF-TEST PASSED.");
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("TERRAIN MAP DOCUMENT SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--area-patrol-esm-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetMatchSelfTest.RunAreaPatrolEsmRegression();
                Console.WriteLine("AREA-PATROL-ESM-SELF-TEST PASSED.");
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AREA-PATROL-ESM-SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--airport-approach-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetMatchSelfTest.RunAirportApproachRegression();
                Console.WriteLine("AIRPORT-APPROACH-SELF-TEST PASSED.");
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AIRPORT-APPROACH-SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--technology-research-gate-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunPackagedResearchGateSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("TECHTREE TR-M01 RESEARCH GATE SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--technology-air-logistics-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunTechnologyAirLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("TECHTREE-AIR-LOGISTICS-SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--budget-technology-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.Run();
                Console.WriteLine("BUDGET-TECHNOLOGY-SELF-TEST PASSED.");
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("BUDGET-TECHNOLOGY-SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-aim9l-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAim9lLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AIM-9L LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-aim120d-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAim120dLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AIM-120D LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-agm65b-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAgm65bLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AGM-65B LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-agm65f-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAgm65fLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AGM-65F LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-agm114l5-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAgm114l5LogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AGM-114L-5 LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-agm114k2-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAgm114k2LogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AGM-114K2 LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-agm114n5-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAgm114n5LogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AGM-114N-5 LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-f92-stinger-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunF92StingerLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("FIM-92 STINGER LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-aim7f-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAim7fLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AIM-7F LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-agm65h-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAgm65hLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AGM-65H LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--logistics-agm65d-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                BudgetTechnologySelfTest.RunAgm65dLogisticsSelfTest();
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("AGM-65D LOGISTICS SELF-TEST FAILED: " + exception);
                Environment.ExitCode = 1;
            }
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--mixed-command-group-logistics-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = SelfTest.RunMixedCommandGroupLogisticsSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            int coreResult = SelfTest.Run();
            Environment.ExitCode = coreResult == 0 ? DesktopPresentationSelfTest.Run() : coreResult;
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--helicopter-logistics-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunHelicopterLogisticsSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--extended-core-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            // 与 Unity/Godot 共用同一份 EngineSelfTest，便于无界面桌面进程做完整
            // 的传感器、动力学、武器和来源融合回归，而不是只验证目录级 SelfTest。
            Environment.ExitCode = EngineSelfTest.Run();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--multi-association-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunMultiAssociationSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--multi-association-remaining-stress-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunMultiAssociationRemainingStressSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--multi-association-intercept-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunMultiAssociationAircraftInterceptSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--multi-association-stress-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunMultiAssociationSelfTest(includeStress: true);
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--aircraft-intercept-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunAircraftInterceptSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--gbu54-guidance-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunGbu54GuidanceSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--fa18e-transonic-drag-sweep-diagnostic", StringComparison.OrdinalIgnoreCase)))
        {
            // Isolates the source-conditioned F/A-18E/F acceleration sensitivity analysis without opening WinForms.
            Environment.ExitCode = EngineSelfTest.RunFa18eTransonicDragSweepDiagnostic();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--minuteman-stage-profile-diagnostic", StringComparison.OrdinalIgnoreCase)))
        {
            // Compares the real production fixed-step missile path with the
            // representative public stage-event profile without opening WinForms.
            Environment.ExitCode = EngineSelfTest.RunMinutemanStageProfileDiagnostic();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--terrain-crash-lifecycle-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            // Isolate the production crash-authority regression from the known
            // missile-calibration failure in the broader extended suite.
            Environment.ExitCode = EngineSelfTest.RunTerrainCrashLifecycleSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--invalid-public-input-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunInvalidPublicInputSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--strategic-ballistic-public-data-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            // Isolates the source-backed catalog and exact save-migration regression from
            // the separate, intentionally still-failing absolute missile-calibration case.
            Environment.ExitCode = EngineSelfTest.RunStrategicBallisticPublicDataSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--simulation-random-persistence-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunSimulationRandomPersistenceSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--performance-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            // 直接调用共享核心的压力诊断，便于独立 .NET profiler 采样；它不启动
            // WinForms，也不复制一套飞行/传感器状态。
            Environment.ExitCode = EngineSelfTest.RunPerformanceSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--sensor-scan-profile-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            // This diagnostic returns before WinForms initialization and exercises the same
            // SimulationWorld sensor scan used by the Unity PlayerLoop profile.
            int workers = ReadIntegerOption(args, "--profile-sensor-scan-workers", 1);
            int scale = ReadIntegerOption(args, "--profile-sensor-scan-scale", 1);
            int repetitions = ReadIntegerOption(args, "--profile-sensor-scan-repetitions", 9);
            string? terrainProfileId = ReadStringOption(args, "--profile-terrain-id");
            string? allocationSampleName = ReadStringOption(args, "--profile-sensor-scan-allocation-scope");
            Environment.ExitCode = EngineSelfTest.RunSensorScanProfileSelfTest(
                workers, scale, repetitions, terrainProfileId, allocationSampleName);
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--scheduled-sensor-scan-profile-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            // Measures the normal fixed-step refresh budget instead of forcing every radar
            // to scan on every measured sample.
            int workers = ReadIntegerOption(args, "--profile-sensor-scan-workers", 1);
            int scale = ReadIntegerOption(args, "--profile-sensor-scan-scale", 1);
            int frames = ReadIntegerOption(args, "--profile-sensor-scan-frames", 240);
            string? terrainProfileId = ReadStringOption(args, "--profile-terrain-id");
            bool captureSampleBreakdown = args.Any(static arg => string.Equals(
                arg, "--profile-simulation-sample-breakdown", StringComparison.OrdinalIgnoreCase));
            Environment.ExitCode = EngineSelfTest.RunScheduledSensorScanProfileSelfTest(
                workers, scale, frames, terrainProfileId, captureSampleBreakdown);
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--direct-flight-performance-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunDirectFlightPerformanceSelfTest();
            return;
        }

        if (args.Any(static arg => string.Equals(arg, "--long-direct-flight-input-replay-self-test", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.ExitCode = EngineSelfTest.RunLongDirectFlightInputReplaySelfTest();
            return;
        }

        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        Application.Run(new Form1());
    }

    private static int ReadIntegerOption(string[] args, string option, int defaultValue)
    {
        string prefix = option + "=";
        string? argument = args.FirstOrDefault(value => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        if (argument is null)
        {
            return defaultValue;
        }
        if (!int.TryParse(argument.AsSpan(prefix.Length), out int value))
        {
            throw new ArgumentException($"{option} must be an integer value.", nameof(args));
        }
        return value;
    }

    private static string? ReadStringOption(string[] args, string option)
    {
        string prefix = option + "=";
        string? argument = args.FirstOrDefault(value => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        return argument is null ? null : argument.Substring(prefix.Length);
    }
}
