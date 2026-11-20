#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Reproducible Windows x64 player build entry point for CI.
/// Run with -executeMethod E445BuildCommand.PerformBuild.
/// </summary>
public static class E445BuildCommand
{
    public static void PerformBuild()
    {
        const string sceneFolder = "Assets/Scenes";
        const string scenePath = sceneFolder + "/Boot.unity";
        if (!Directory.Exists(sceneFolder)) Directory.CreateDirectory(sceneFolder);

        if (!File.Exists(scenePath))
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, scenePath))
                throw new Exception("Could not create the E445 boot scene.");
            AssetDatabase.Refresh();
        }

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };

        PlayerSettings.productName = "E445";
        PlayerSettings.companyName = "E445 Studio";
        PlayerSettings.defaultScreenWidth = 800;
        PlayerSettings.defaultScreenHeight = 600;
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = false;
        // Prefer D3D11 on capable cards, but keep Unity 2020.3's D3D9 fallback
        // for older Windows 7 / low-end GPUs.
#pragma warning disable 0618
        PlayerSettings.useDirect3D11 = true;
#pragma warning restore 0618

        string output = Environment.GetEnvironmentVariable("E445_BUILD_PATH");
        if (string.IsNullOrEmpty(output)) output = "Build/Windows/E445.exe";
        string directory = Path.GetDirectoryName(output);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("E445 Windows build failed: " + report.summary.result +
                " | errors: " + report.summary.totalErrors);
        Debug.Log("E445 Windows build succeeded: " + output +
            " | size: " + report.summary.totalSize + " bytes");
    }
}
#endif
