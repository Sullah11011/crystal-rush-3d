#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One-click WebGL build for this game.
/// Menu: Build > WebGL (browser build), or from the command line:
///   Unity.exe -batchmode -quit -projectPath . -executeMethod WebGLBuildTool.Build -logFile build.log
/// Output goes to Builds/WebGL, uncompressed, so any static host (Hugging Face Spaces, GitHub Pages) can serve it.
/// </summary>
public static class WebGLBuildTool
{
    [MenuItem("Build/WebGL (browser build)")]
    public static void BuildFromMenu() => Run(false);

    public static void Build() => Run(true);

    static void Run(bool exitWhenDone)
    {
        string outDir = Environment.GetEnvironmentVariable("WEBGL_OUT");
        if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine("Builds", "WebGL");

        string product = Environment.GetEnvironmentVariable("GAME_NAME");
        if (!string.IsNullOrEmpty(product)) PlayerSettings.productName = product;
        PlayerSettings.companyName = "Saad Ullah";

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
            scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        Debug.Log("[WebGLBuildTool] Building " + string.Join(", ", scenes) + " -> " + outDir);
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log($"[WebGLBuildTool] Result: {s.result}, errors: {s.totalErrors}, size: {s.totalSize / (1024 * 1024)} MB");

        if (exitWhenDone) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
    }
}
#endif
