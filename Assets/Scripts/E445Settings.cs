using UnityEngine;
using System;

/// <summary>Low-end PC quality and launch argument handling.</summary>
public static class E445Settings
{
    private const string MusicKey = "e445_music";
    private const string SfxKey = "e445_sfx";
    private const string QualityKey = "e445_quality";
    private const string SensitivityKey = "e445_sensitivity";
    private const string FullscreenKey = "e445_fullscreen";
    private const string LanguageKey = "e445_language";
    private const string DifficultyKey = "e445_difficulty";

    public static float Music { get { return PlayerPrefs.GetFloat(MusicKey, 0.75f); } set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); } }
    public static float Sfx { get { return PlayerPrefs.GetFloat(SfxKey, 0.85f); } set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); } }
    public static float Sensitivity { get { return PlayerPrefs.GetFloat(SensitivityKey, 2f); } set { PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, 0.2f, 8f)); PlayerPrefs.Save(); } }
    public static int Quality { get { return PlayerPrefs.GetInt(QualityKey, 0); } set { PlayerPrefs.SetInt(QualityKey, Mathf.Clamp(value, 0, 3)); ApplyQuality(); PlayerPrefs.Save(); } }
    public static bool Fullscreen { get { return PlayerPrefs.GetInt(FullscreenKey, 0) == 1; } set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Screen.fullScreen = value; PlayerPrefs.Save(); } }
    public static string Language { get { return PlayerPrefs.GetString(LanguageKey, "fa"); } set { PlayerPrefs.SetString(LanguageKey, value == "en" ? "en" : "fa"); PlayerPrefs.Save(); } }
    // 0 = story/easy, 1 = standard, 2 = hard.
    public static int Difficulty { get { return Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, 2); } set { PlayerPrefs.SetInt(DifficultyKey, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); } }
    public static float EnemyDamageMultiplier { get { return Difficulty == 0 ? 0.72f : (Difficulty == 2 ? 1.35f : 1f); } }
    public static float EnemyHealthMultiplier { get { return Difficulty == 0 ? 0.85f : (Difficulty == 2 ? 1.25f : 1f); } }
    public static string DifficultyName { get { return Difficulty == 0 ? "داستانی" : (Difficulty == 2 ? "سخت" : "معمولی"); } }

    public static void ApplyLaunchArguments()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-e445-quality" && i + 1 < args.Length)
            {
                string q = args[++i].ToLowerInvariant();
                Quality = q == "high" ? 3 : q == "medium" ? 2 : q == "low" ? 1 : 0;
            }
            else if (args[i] == "-e445-width" && i + 1 < args.Length)
            {
                int width;
                if (int.TryParse(args[++i], out width)) PlayerPrefs.SetInt("e445_launch_width", Mathf.Clamp(width, 640, 1920));
            }
            else if (args[i] == "-e445-height" && i + 1 < args.Length)
            {
                int height;
                if (int.TryParse(args[++i], out height)) PlayerPrefs.SetInt("e445_launch_height", Mathf.Clamp(height, 480, 1080));
            }
            else if (args[i] == "-e445-windowed") Fullscreen = false;
            else if (args[i] == "-e445-fullscreen") Fullscreen = true;
        }
        int w = PlayerPrefs.GetInt("e445_launch_width", 800);
        int h = PlayerPrefs.GetInt("e445_launch_height", 600);
        Screen.SetResolution(w, h, Fullscreen);
    }

    public static void ApplyQuality()
    {
        int q = Quality;
        QualitySettings.SetQualityLevel(q, true);
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.shadowDistance = 0f;
        QualitySettings.pixelLightCount = q >= 2 ? 1 : 0;
        QualitySettings.lodBias = q == 0 ? 0.4f : (q == 1 ? 0.6f : (q == 2 ? 0.8f : 1f));
        QualitySettings.maximumLODLevel = q <= 1 ? 1 : 0;
        QualitySettings.masterTextureLimit = q == 0 ? 2 : (q == 1 ? 1 : 0);
        QualitySettings.particleRaycastBudget = 16;
        Application.targetFrameRate = q >= 3 ? 60 : (q == 2 ? 45 : 30);
        Screen.fullScreen = Fullscreen;
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(MusicKey); PlayerPrefs.DeleteKey(SfxKey); PlayerPrefs.DeleteKey(QualityKey);
        PlayerPrefs.DeleteKey(SensitivityKey); PlayerPrefs.DeleteKey(FullscreenKey); PlayerPrefs.DeleteKey(LanguageKey); PlayerPrefs.DeleteKey(DifficultyKey);
        PlayerPrefs.DeleteKey("e445_launch_width"); PlayerPrefs.DeleteKey("e445_launch_height");
        PlayerPrefs.Save();
        ApplyQuality();
    }
}
