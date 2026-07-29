using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class AndroidDiagnosticBuild
{
    [InitializeOnLoadMethod]
    private static void BuildWhenRequested()
    {
        ApplyAndroidReleaseDefaults();

        const string marker = "Temp/IceArrowBuild.request";
        if (Application.isBatchMode || !File.Exists(marker))
            return;
        File.Delete(marker);
        EditorApplication.delayCall += Build;
    }

    public static void Build()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(
            BuildTargetGroup.Android, BuildTarget.Android);
        ApplyAndroidReleaseDefaults();
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "build/diagnostic/ArcheryMaster-ice-arrow.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException(report.summary.result.ToString());
    }

    private static void ApplyAndroidReleaseDefaults()
    {
        EditorUserBuildSettings.development = false;
        EditorUserBuildSettings.allowDebugging = false;
        EditorUserBuildSettings.connectProfiler = false;
        EditorUserBuildSettings.buildWithDeepProfilingSupport = false;
        EditorUserBuildSettings.waitForManagedDebugger = false;
    }
}
