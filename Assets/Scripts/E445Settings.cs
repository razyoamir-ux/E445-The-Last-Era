using UnityEngine;

/// <summary>
/// Conservative runtime quality settings for low-end Windows PCs.
/// Quality 0 is the default profile: 30 FPS, no realtime shadows,
/// no anti-aliasing, minimal pixel lights and short view distance.
/// </summary>
public static class E445Settings
{
    private const string MusicKey = "e445_music";
    private const string SfxKey = "e445_sfx";
    private const string QualityKey = "e445_quality";
    private const string SensitivityKey = "e445_sensitivity";
    private const string FullscreenKey = "e445_fullscreen";
    private const string LanguageKey = "e445_language";

    public static float Music { get { return PlayerPrefs.GetFloat(MusicKey, 0.75f); } set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); } }
    public static float Sfx { get { return PlayerPrefs.GetFloat(SfxKey, 0.85f); } set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); } }
    public static float Sensitivity { get { return PlayerPrefs.GetFloat(SensitivityKey, 2f); } set { PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, 0.2f, 8f)); PlayerPrefs.Save(); } }
    public static int Quality { get { return PlayerPrefs.GetInt(QualityKey, 0); } set { PlayerPrefs.SetInt(QualityKey, Mathf.Clamp(value, 0, 2)); ApplyQuality(); PlayerPrefs.Save(); } }
    public static bool Fullscreen { get { return PlayerPrefs.GetInt(FullscreenKey, 0) == 1; } set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Screen.fullScreen = value; PlayerPrefs.Save(); } }
    public static string Language { get { return PlayerPrefs.GetString(LanguageKey, "fa"); } set { PlayerPrefs.SetString(LanguageKey, value == "en" ? "en" : "fa"); PlayerPrefs.Save(); } }

    public static void ApplyQuality()
    {
        int q = Quality;
        QualitySettings.SetQualityLevel(q, true);
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.shadowDistance = 0f;
        QualitySettings.pixelLightCount = q == 2 ? 1 : 0;
        QualitySettings.lodBias = q == 0 ? 0.5f : (q == 1 ? 0.75f : 1f);
        QualitySettings.maximumLODLevel = q == 0 ? 1 : 0;
        QualitySettings.masterTextureLimit = q == 0 ? 1 : 0;
        QualitySettings.particleRaycastBudget = 16;
        Application.targetFrameRate = q == 2 ? 45 : 30;
        Screen.fullScreen = Fullscreen;
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(MusicKey); PlayerPrefs.DeleteKey(SfxKey); PlayerPrefs.DeleteKey(QualityKey);
        PlayerPrefs.DeleteKey(SensitivityKey); PlayerPrefs.DeleteKey(FullscreenKey); PlayerPrefs.DeleteKey(LanguageKey);
        PlayerPrefs.Save();
        ApplyQuality();
    }
}
