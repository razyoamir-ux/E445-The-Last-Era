using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Loads optional Unity AssetBundles from the user's Mods folder.
/// Supported bundles contain prefabs whose names begin with E445Mod_.
/// Managed assemblies/DLL mods are intentionally not loaded.
/// </summary>
public static class E445ModLoader
{
    private const string EnabledPrefix = "e445_mod_enabled_";
    private const int MaximumModFiles = 8;
    private const int MaximumSpawnedPrefabs = 24;
    private static readonly List<AssetBundle> LoadedBundles = new List<AssetBundle>();
    private static readonly List<GameObject> SpawnedObjects = new List<GameObject>();
    private static string modsDirectory;

    public static string ModsDirectory
    {
        get
        {
            EnsureDirectory();
            return modsDirectory;
        }
    }

    private static void EnsureDirectory()
    {
        if (string.IsNullOrEmpty(modsDirectory))
            modsDirectory = Path.Combine(Application.persistentDataPath, "Mods");
        if (!Directory.Exists(modsDirectory))
            Directory.CreateDirectory(modsDirectory);
    }

    public static string[] GetModFiles()
    {
        EnsureDirectory();
        string[] files = Directory.GetFiles(modsDirectory, "*", SearchOption.TopDirectoryOnly);
        List<string> supported = new List<string>();
        for (int i = 0; i < files.Length; i++)
        {
            string extension = Path.GetExtension(files[i]).ToLowerInvariant();
            if (extension == ".e445mod" || extension == ".unity3d")
                supported.Add(files[i]);
        }
        supported.Sort(StringComparer.OrdinalIgnoreCase);
        return supported.ToArray();
    }

    private static string PreferenceKey(string filePath)
    {
        return EnabledPrefix + Path.GetFileName(filePath).ToLowerInvariant();
    }

    public static bool IsEnabled(string filePath)
    {
        return PlayerPrefs.GetInt(PreferenceKey(filePath), 0) == 1;
    }

    public static void SetEnabled(string filePath, bool enabled)
    {
        PlayerPrefs.SetInt(PreferenceKey(filePath), enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Releases the current gameplay session's spawned mod objects and bundle file data.
    /// Call when the owning gameplay root is destroyed to avoid retaining bundles in the menu.
    /// </summary>
    public static void ReleaseSession()
    {
        for (int i = 0; i < SpawnedObjects.Count; i++)
            if (SpawnedObjects[i] != null) UnityEngine.Object.Destroy(SpawnedObjects[i]);
        SpawnedObjects.Clear();

        for (int i = 0; i < LoadedBundles.Count; i++)
            if (LoadedBundles[i] != null) LoadedBundles[i].Unload(false);
        LoadedBundles.Clear();
    }

    public static int LoadEnabledMods(Transform parent)
    {
        EnsureDirectory();
        for (int i = 0; i < SpawnedObjects.Count; i++)
            if (SpawnedObjects[i] != null) UnityEngine.Object.Destroy(SpawnedObjects[i]);
        SpawnedObjects.Clear();
        for (int i = 0; i < LoadedBundles.Count; i++)
            if (LoadedBundles[i] != null) LoadedBundles[i].Unload(false);
        LoadedBundles.Clear();

        string[] files = GetModFiles();
        int spawned = 0;
        int processedBundles = 0;
        for (int i = 0; i < files.Length && processedBundles < MaximumModFiles && spawned < MaximumSpawnedPrefabs; i++)
        {
            if (!IsEnabled(files[i])) continue;
            processedBundles++;
            AssetBundle bundle = null;
            List<GameObject> createdForBundle = new List<GameObject>();
            try
            {
                // Reject unexpectedly large bundles before Unity allocates their asset data.
                FileInfo bundleInfo = new FileInfo(files[i]);
                if (!bundleInfo.Exists || bundleInfo.Length <= 0 || bundleInfo.Length > 32L * 1024L * 1024L)
                {
                    Debug.LogWarning("E445: Mod bundle skipped (missing, empty, or larger than 32 MB): " + Path.GetFileName(files[i]));
                    continue;
                }

                bundle = AssetBundle.LoadFromFile(files[i]);
                if (bundle == null)
                {
                    Debug.LogWarning("E445: Could not load mod bundle: " + Path.GetFileName(files[i]));
                    continue;
                }
                LoadedBundles.Add(bundle);
                GameObject[] prefabs = bundle.LoadAllAssets<GameObject>();
                for (int p = 0; p < prefabs.Length; p++)
                {
                    if (prefabs[p] == null || !prefabs[p].name.StartsWith("E445Mod_", StringComparison.Ordinal))
                        continue;
                    GameObject instance = parent != null
                        ? UnityEngine.Object.Instantiate(prefabs[p], parent, false)
                        : UnityEngine.Object.Instantiate(prefabs[p]);
                    SpawnedObjects.Add(instance);
                    createdForBundle.Add(instance);
                    spawned++;
                    if (spawned >= MaximumSpawnedPrefabs) break;
                }
                Debug.Log("E445: Loaded mod " + Path.GetFileName(files[i]) + " (" + prefabs.Length + " prefab assets).");
            }
            catch (Exception ex)
            {
                for (int created = 0; created < createdForBundle.Count; created++)
                {
                    GameObject instance = createdForBundle[created];
                    if (instance != null)
                    {
                        SpawnedObjects.Remove(instance);
                        UnityEngine.Object.Destroy(instance);
                    }
                }
                // Roll back the quota as well as the instances. Otherwise one
                // failed bundle could incorrectly consume the global prefab cap.
                spawned = Mathf.Max(0, spawned - createdForBundle.Count);
                if (bundle != null)
                {
                    bundle.Unload(false);
                    LoadedBundles.Remove(bundle);
                }
                Debug.LogWarning("E445: Mod load failed for " + Path.GetFileName(files[i]) + ": " + ex.Message);
            }
        }
        return spawned;
    }
}
