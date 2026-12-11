using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    // Menu: Qatt > 9 Build Windows. Batchmode: -executeMethod BuildScript.BuildWindows
    [MenuItem("Qatt/9 Build Windows")]
    public static void BuildWindows()
    {
        var scenes = QattSceneBuilder.ScenePaths;
        foreach (var s in scenes)
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(s) == null)
            {
                Fail($"Scene missing: {s}. Run Qatt > Build All Scenes first.");
                return;
            }
        EditorBuildSettings.scenes = System.Array.ConvertAll(scenes, s => new EditorBuildSettingsScene(s, true));
        BuildReport report = BuildPipeline.BuildPlayer(scenes, "Builds/Windows/Qatt.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) { Fail("Windows build failed: " + report.summary.result); return; }
        Debug.Log($"[Qatt] Windows build succeeded: Builds/Windows/Qatt.exe ({report.summary.totalSize} bytes).");
    }

    static void Fail(string message)
    {
        Debug.LogError("[Qatt] " + message);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
