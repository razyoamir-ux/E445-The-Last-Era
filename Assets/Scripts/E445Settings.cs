using UnityEngine;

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
    public static int Quality { get { return PlayerPrefs.GetInt(QualityKey, 1); } set { PlayerPrefs.SetInt(QualityKey, Mathf.Clamp(value, 0, 2)); ApplyQuality(); PlayerPrefs.Save(); } }
    public static bool Fullscreen { get { return PlayerPrefs.GetInt(FullscreenKey, 1) == 1; } set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Screen.fullScreen = value; PlayerPrefs.Save(); } }
    public static string Language { get { return PlayerPrefs.GetString(LanguageKey, "fa"); } set { PlayerPrefs.SetString(LanguageKey, value == "en" ? "en" : "fa"); PlayerPrefs.Save(); } }

    public static void ApplyQuality()
    {
        int q = Quality;
        QualitySettings.SetQualityLevel(q, true);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = q == 0 ? 30 : (q == 1 ? 45 : 60);
        QualitySettings.shadows = q == 2 ? ShadowQuality.HardOnly : ShadowQuality.Disable;
        QualitySettings.antiAliasing = 0;
        Screen.fullScreen = Fullscreen;
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(MusicKey); PlayerPrefs.DeleteKey(SfxKey); PlayerPrefs.DeleteKey(QualityKey);
        PlayerPrefs.DeleteKey(SensitivityKey); PlayerPrefs.DeleteKey(FullscreenKey); PlayerPrefs.DeleteKey(LanguageKey);
        PlayerPrefs.Save(); ApplyQuality();
    }
}
