using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu Tools > Diorama Kenjeran > Build Windows (Desktop).
/// Hasil: Builds/Windows/DioramaPantaiKenjeran.exe (folder Builds tidak masuk git).
/// </summary>
public static class BuildDesktop
{
    const string ScenePath = "Assets/Scenes/Kenjeran.unity";
    const string OutDir = "Builds/Windows";

    [MenuItem("Tools/Diorama Kenjeran/Build Windows (Desktop)")]
    public static void Build()
    {
        PlayerSettings.companyName = "Kelompok Diorama Kenjeran";
        PlayerSettings.productName = "Diorama Pantai Kenjeran";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "id.ac.its.dioramakenjeran");

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Directory.CreateDirectory(OutDir);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutDir + "/DioramaPantaiKenjeran.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        if (summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            Debug.Log($"Build selesai: {Path.GetFullPath(options.locationPathName)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} detik)");
        else
            Debug.LogError($"Build gagal: {summary.result}, {summary.totalErrors} error");
    }
}
