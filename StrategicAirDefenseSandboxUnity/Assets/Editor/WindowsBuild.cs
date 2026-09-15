using System;
using UnityEditor;

namespace StrategicAirDefenseSandbox.Unity.Editor
{
    /// <summary>无界面构建入口，保证命令行导出始终使用战略沙盒主场景。</summary>
    public static class WindowsBuild
    {
        public static void Build()
        {
            var output = ReadArgument("-buildOutput");
            if (string.IsNullOrEmpty(output))
                throw new InvalidOperationException("缺少 -buildOutput Windows 可执行文件路径。");

            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });

            if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Windows 构建失败：" + result.summary.result);
        }

        private static string ReadArgument(string name)
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                if (arguments[index] == name)
                    return arguments[index + 1];
            }

            return string.Empty;
        }
    }
}
