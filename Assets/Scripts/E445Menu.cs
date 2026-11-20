using UnityEngine;

/// <summary>Stylized main menu and settings. Character and boss dialogue is intentionally authored by the project owner.</summary>
public class E445Menu : MonoBehaviour
{
    private enum Page { Main, Chapters, Settings, Credits, Armory }
    private Page page = Page.Main;
    private GUIStyle title, button, small, panel, label;
    private Texture2D background;
    private bool initialized;
    private bool started;
    private float music, sfx, sensitivity;
    private int quality;
    private bool fullscreen;

    private void Start()
    {
        music = E445Settings.Music; sfx = E445Settings.Sfx; sensitivity = E445Settings.Sensitivity;
        quality = E445Settings.Quality; fullscreen = E445Settings.Fullscreen;
        background = new Texture2D(1, 1);
        background.SetPixel(0, 0, new Color(0.018f, 0.028f, 0.055f)); background.Apply();
    }

    private void InitStyles()
    {
        if (initialized) return;
        title = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.25f, 0.82f, 1f) } };
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fixedHeight = 48 };
        small = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.65f, 0.76f, 0.88f) } };
        label = new GUIStyle(GUI.skin.label) { fontSize = 17, normal = { textColor = Color.white } };
        panel = new GUIStyle(GUI.skin.box); initialized = true;
    }

    private void OnGUI()
    {
        if (started) return;
        InitStyles();
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), background);
        // Minimal graphic composition: layered geometric panels, no expensive post-processing.
        GUI.color = new Color(0.02f, 0.12f, 0.2f, 0.55f);
        GUI.DrawTexture(new Rect(Screen.width * 0.08f, 0, Screen.width * 0.84f, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        float w = Mathf.Min(560, Screen.width - 36);
        float x = (Screen.width - w) * 0.5f;
        GUI.Label(new Rect(x, Screen.height * 0.09f, w, 70), "E445", title);
        GUI.Label(new Rect(x, Screen.height * 0.09f + 62, w, 32), "THE LAST ERA  |  آخرین عصر", small);
        GUI.Label(new Rect(x, Screen.height * 0.09f + 94, w, 26), "یک خاطره می‌تواند سرنوشت یک جهان را تغییر دهد", small);
        float y = Screen.height * 0.36f;
        if (page == Page.Main)
        {
            if (MenuButton(x, y, w, "شروع بازی")) { started = true; E445Gameplay.Begin(); }
            if (MenuButton(x, y += 58, w, "انتخاب فصل‌ها")) page = Page.Chapters;
            if (MenuButton(x, y += 58, w, "زرادخانه")) page = Page.Armory;
            if (MenuButton(x, y += 58, w, "تنظیمات")) page = Page.Settings;
            if (MenuButton(x, y += 58, w, "درباره بازی")) page = Page.Credits;
            if (MenuButton(x, y += 58, w, "خروج")) Application.Quit();
        }
        else if (page == Page.Chapters)
        {
            GUI.Box(new Rect(x, y, w, 370), "فصل‌های داستان");
            GUI.Label(new Rect(x + 22, y + 42, w - 44, 30), "فصل‌های آزادشده: " + E445SaveSystem.UnlockedChapter + " از 8", label);
            GUI.Label(new Rect(x + 22, y + 76, w - 44, 28), "نگهبان‌ها: " + E445SaveSystem.SentinelKills + " | خاطرات: " + E445SaveSystem.MemoryFragments, small);
            if (GUI.Button(new Rect(x + 24, y + 112, w - 48, 42), "فصل اول: صدای بیداری")) { started = true; E445Gameplay.Begin(1); }
            GUI.enabled = E445SaveSystem.UnlockedChapter >= 2;
            if (GUI.Button(new Rect(x + 24, y + 162, w - 48, 42), E445SaveSystem.UnlockedChapter >= 2 ? "فصل دوم: شهر بی‌نام" : "فصل دوم: قفل است")) { started = true; E445Gameplay.Begin(2); }
            GUI.enabled = E445SaveSystem.UnlockedChapter >= 3;
            if (GUI.Button(new Rect(x + 24, y + 212, w - 48, 42), E445SaveSystem.UnlockedChapter >= 3 ? "فصل سوم: کتابخانه فراموش‌شدگان" : "فصل سوم: قفل است")) { started = true; E445Gameplay.Begin(3); }
            GUI.enabled = E445SaveSystem.UnlockedChapter >= 4;
            if (GUI.Button(new Rect(x + 24, y + 262, w - 48, 42), E445SaveSystem.UnlockedChapter >= 4 ? "فصل چهارم: هفت دروازه" : "فصل چهارم: قفل است")) { started = true; E445Gameplay.Begin(4); }
            GUI.enabled = E445SaveSystem.UnlockedChapter >= 5;
            if (GUI.Button(new Rect(x + 24, y + 312, w - 48, 42), E445SaveSystem.UnlockedChapter >= 5 ? "فصل پنجم: گناه سازندگان" : "فصل پنجم: قفل است")) { started = true; E445Gameplay.Begin(5); }
            GUI.enabled = E445SaveSystem.UnlockedChapter >= 6;
            if (GUI.Button(new Rect(x + 24, y + 362, w - 48, 42), E445SaveSystem.UnlockedChapter >= 6 ? "فصل ششم: فرمان آخر" : "فصل ششم: قفل است")) { started = true; E445Gameplay.Begin(6); }
            GUI.enabled = false;
            GUI.Button(new Rect(x + 24, y + 412, w - 48, 42), "فصل هفتم: آن سوی آینه (به‌زودی)");
            GUI.enabled = true;
            if (MenuButton(x, y + 462, w, "بازگشت")) page = Page.Main;
        }
        else if (page == Page.Settings)
        {
            GUI.BeginGroup(new Rect(x, y - 8, w, 270), GUI.skin.box);
            GUI.Label(new Rect(20, 8, w - 40, 32), "تنظیمات بازی", title);
            GUI.Label(new Rect(24, 55, 150, 26), "موسیقی", label);
            music = GUI.HorizontalSlider(new Rect(180, 63, w - 215, 18), music, 0, 1);
            GUI.Label(new Rect(24, 88, 150, 26), "افکت‌های صوتی", label);
            sfx = GUI.HorizontalSlider(new Rect(180, 96, w - 215, 18), sfx, 0, 1);
            GUI.Label(new Rect(24, 121, 150, 26), "حساسیت ماوس", label);
            sensitivity = GUI.HorizontalSlider(new Rect(180, 129, w - 215, 18), sensitivity, 0.2f, 8f);
            GUI.Label(new Rect(24, 154, 150, 26), "کیفیت گرافیک", label);
            if (GUI.Button(new Rect(180, 151, 100, 30), quality == 0 ? "خیلی پایین" : quality == 1 ? "پایین" : quality == 2 ? "متوسط" : "بالا")) quality = (quality + 1) % 4;
            if (GUI.Button(new Rect(290, 151, 145, 30), fullscreen ? "تمام‌صفحه: روشن" : "تمام‌صفحه: خاموش")) fullscreen = !fullscreen;
            if (GUI.Button(new Rect(24, 202, 145, 42), "ذخیره")) SaveSettings();
            if (GUI.Button(new Rect(180, 202, 145, 42), "بازگشت")) { SaveSettings(); page = Page.Main; }
            GUI.EndGroup();
        }
        else if (page == Page.Armory)
        {
            GUI.Box(new Rect(x, y, w, 235), "زرادخانه E445");
            GUI.Label(new Rect(x + 24, y + 42, w - 48, 35), "اعتبار: " + E445Progression.Credits + " V-Credits", label);
            GUI.Label(new Rect(x + 24, y + 78, w - 48, 30), "سطح سلاح: " + E445Progression.WeaponLevel + " / 5", label);
            GUI.Label(new Rect(x + 24, y + 110, w - 48, 30), "قدرت ضربه: " + Mathf.RoundToInt(E445Progression.DamageMultiplier * 100f) + "%", label);
            string upgradeText = E445Progression.WeaponLevel >= 5 ? "سلاح در بالاترین سطح است" : "ارتقای سلاح - " + E445Progression.NextUpgradeCost + " اعتبار";
            if (GUI.Button(new Rect(x + 24, y + 150, w - 48, 38), upgradeText) && E445Progression.BuyWeaponUpgrade())
            {
                quality = E445Settings.Quality;
            }
            if (MenuButton(x, y + 195, w, "بازگشت")) page = Page.Main;
        }
        else
        {
            GUI.Box(new Rect(x, y, w, 190), "درباره E445");
            GUI.Label(new Rect(x + 24, y + 42, w - 48, 95), "E445: THE LAST ERA\nیک ماجراجویی علمی‌تخیلی اول‌شخص و آفلاین.\nداستان با زیرنویس فارسی روایت می‌شود؛ شخصیت‌ها و باس‌ها دیالوگ صوتی ندارند.", small);
            if (MenuButton(x, y + 130, w, "بازگشت")) page = Page.Main;
        }
        GUI.Label(new Rect(0, Screen.height - 30, Screen.width, 22), "نسخه توسعه | رایگان | آفلاین", small);
    }

    private bool MenuButton(float x, float y, float w, string text)
    {
        return GUI.Button(new Rect(x + w * 0.18f, y, w * 0.64f, 48), text, button);
    }

    public void ResetToMainMenu()
    {
        started = false;
        page = Page.Main;
        enabled = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void SaveSettings()
    {
        E445Settings.Music = music; E445Settings.Sfx = sfx; E445Settings.Sensitivity = sensitivity;
        E445Settings.Quality = quality; E445Settings.Fullscreen = fullscreen;
        if (E445Audio.Instance != null) E445Audio.Instance.ApplyVolumes();
    }
}
