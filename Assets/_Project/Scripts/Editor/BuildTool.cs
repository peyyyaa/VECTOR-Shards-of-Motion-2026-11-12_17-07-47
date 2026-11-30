using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Tools > Shards of Motion > Build > Windows: builds the game for Windows (64-bit) into Builds/Windows/ (git-ignored),
/// from the scenes ticked in Build Profiles (Title, Village, Region1_ShatteredGrounds). Opens the folder when done.
///   Release     - what players get: no dev overlay or dev keys (DevTools is compiled out).
///   Development - the same plus the dev overlay/keys and Unity's development console, for testing a build.
/// Player settings (product name, fullscreen at native resolution) are left as they are in Project Settings.
/// The result (size, time, errors) is logged; the build log is Unity's Editor.log.
/// </summary>
public static class BuildTool
{
    private const string Folder = "Builds/Windows";

    [MenuItem("Tools/Shards of Motion/Build/Windows (Release)")]
    public static void Release() => Build(false);

    [MenuItem("Tools/Shards of Motion/Build/Windows (Development)")]
    public static void Development() => Build(true);

    private static void Build(bool development)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) { Debug.LogError("Build: no scenes are ticked in Build Profiles. Nothing was built."); return; }
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; // cancelled

        string folder = development ? Folder + "-Dev" : Folder;
        Directory.CreateDirectory(folder);
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, PlayerSettings.productName + ".exe"),
            target = BuildTarget.StandaloneWindows64,
            options = development ? BuildOptions.Development : BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary s = report.summary;
        if (s.result == BuildResult.Succeeded)
        {
            Debug.Log($"Build: {(development ? "development" : "release")} build done in {s.totalTime.TotalSeconds:0}s, " +
                      $"{s.totalSize / (1024f * 1024f):0} MB, at {Path.GetFullPath(options.locationPathName)} " +
                      $"(scenes: {string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension))}).");
            EditorUtility.RevealInFinder(options.locationPathName);
        }
        else Debug.LogError($"Build: {s.result} with {s.totalErrors} error(s). See the Console above for the first one.");
    }
}
