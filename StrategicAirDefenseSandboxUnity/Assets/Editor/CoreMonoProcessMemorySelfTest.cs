using System;
using StrategicAirDefenseSandbox;
using UnityEditor;
using UnityEngine;

namespace StrategicAirDefenseSandbox.Unity.Editor
{
    /// <summary>
    /// Runs the shared Core self-tests inside Unity's own managed runtime without
    /// building or opening a Player window. This verifies the plugin/Core boundary.
    /// </summary>
    public static class CoreMonoProcessMemorySelfTest
    {
        public static void Run()
        {
            if (!Application.isBatchMode)
            {
                throw new InvalidOperationException(
                    "Core integration self-tests must run with Unity -batchmode -nographics.");
            }

            var exitCode = 1;
            try
            {
                exitCode = EngineSelfTest.Run();
                if (exitCode == 0)
                {
                    exitCode = EngineSelfTest.RunPerformanceSelfTest(1);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
            }

            Debug.Log(exitCode == 0
                ? "UNITY CORE MONO PROCESS-MEMORY SELF-TEST PASSED"
                : "UNITY CORE MONO PROCESS-MEMORY SELF-TEST FAILED");
            EditorApplication.Exit(exitCode);
        }
    }
}
