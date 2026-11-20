#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

/// <summary>Creates a clean boot scene and registers it for Windows builds.</summary>
[InitializeOnLoad]
public static class E445ProjectSetup
{
    static E445ProjectSetup()
    {
        EditorApplication.delayCall += EnsureBootScene;
    }

    private static void EnsureBootScene()
    {
        PlayerSettings.productName = "E445";
        PlayerSettings.companyName = "E445 Studio";
        PlayerSettings.defaultScreenWidth = 800;
        PlayerSettings.defaultScreenHeight = 600;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = false;
        const string folder = "Assets/Scenes";
        const string scenePath = folder + "/Boot.unity";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

        if (!File.Exists(scenePath))
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();
        }

        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        bool found = false;
        foreach (EditorBuildSettingsScene item in scenes)
            if (item.path == scenePath) found = true;

        if (!found)
        {
            var updated = new EditorBuildSettingsScene[scenes.Length + 1];
            for (int i = 0; i < scenes.Length; i++) updated[i] = scenes[i];
            updated[scenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = updated;
        }
        Debug.Log("E445 setup complete: Boot scene is ready for Windows builds.");
    }
}
#endif
