using UnityEngine;

/// <summary>Stylized main menu and settings. Character and boss dialogue is intentionally authored by the project owner.</summary>
public class E445Menu : MonoBehaviour
{
    private enum Page { Main, Chapters, Settings, Credits, Armory, Statistics, Mods }
    private Page page = Page.Main;
    private GUIStyle title, button, small, panel, label;
    private Texture2D background;
    private bool initialized;
    private bool started;
    private float music, sfx, sensitivity;
    private int quality;
    private bool fullscreen;
    private int difficulty;

    private void Start()
    {
        music = E445Settings.Music; sfx = E445Settings.Sfx; sensitivity = E445Settings.Sensitivity;
        quality = E445Settings.Quality; fullscreen = E445Settings.Fullscreen; difficulty = E445Settings.Difficulty;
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
        float y = Mathf.Max(28f, Mathf.Min(Screen.height * 0.25f, Screen.height - 410f));
        if (page == Page.Main)
        {
            float mainGap = Screen.height < 700 ? 52f : 58f;
            if (MenuButton(x, y, w, "ادامه داستان")) { started = true; E445Gameplay.Begin(E445SaveSystem.CurrentChapter, true); }
            if (MenuButton(x, y += mainGap, w, "انتخاب فصل‌ها")) page = Page.Chapters;
            if (MenuButton(x, y += mainGap, w, "میدان بقا | ۱۰ موج")) { started = true; E445Gameplay.BeginSurvival(); }
            if (MenuButton(x, y += mainGap, w, "زرادخانه")) page = Page.Armory;
            if (MenuButton(x, y += mainGap, w, "مدیریت مادها")) page = Page.Mods;
            if (MenuButton(x, y += mainGap, w, "تنظیمات")) page = Page.Settings;
            if (MenuButton(x, y += mainGap, w, "آمار و دستاوردها")) page = Page.Statistics;
            if (MenuButton(x, y += mainGap, w, "درباره بازی")) page = Page.Credits;
            if (MenuButton(x, y += mainGap, w, "خروج")) Application.Quit();
        }
        else if (page == Page.Chapters)
        {
            GUI.Box(new Rect(x, y, w, 370), "فصل‌های داستان");
            GUI.Label(new Rect(x + 18, y + 38, w - 36, 28), "پیشرفت: " + E445SaveSystem.UnlockedChapter + " از 8", small);
            string[] names = { "۱ | صدای بیداری", "۲ | شهر بی‌نام", "۳ | کتابخانه فراموش‌شدگان", "۴ | هفت دروازه", "۵ | گناه سازندگان", "۶ | فرمان آخر", "۷ | آن سوی آینه", "۸ | آخرین عصر" };
            float colW = (w - 52f) * 0.5f;
            for (int i = 0; i < 8; i++)
            {
                int chapter = i + 1;
                float bx = x + 18f + (i % 2) * (colW + 10f);
                float by = y + 72f + (i / 2) * 54f;
                bool unlocked = E445SaveSystem.UnlockedChapter >= chapter;
                GUI.enabled = unlocked;
                if (GUI.Button(new Rect(bx, by, colW, 48), unlocked ? names[i] : "قفل | " + names[i]))
                {
                    started = true;
                    E445Gameplay.Begin(chapter, false);
                }
            }
            GUI.enabled = true;
            string route = E445SaveSystem.StoryChoice == 1 ? "مسیر خاطرات" : E445SaveSystem.StoryChoice == 2 ? "مسیر رهایی" : "انتخاب نشده";
            GUI.Label(new Rect(x + 16, y + 292, w - 32, 22), "مسیر ثبت‌شده: " + route, small);
            if (MenuButton(x, y + 316, w, "بازگشت")) page = Page.Main;
        }
        else if (page == Page.Settings)
        {
            GUI.BeginGroup(new Rect(x, y - 8, w, 310), GUI.skin.box);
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
            GUI.Label(new Rect(24, 190, 150, 26), "سختی بازی", label);
            string[] difficultyNames = { "داستانی", "معمولی", "سخت" };
            if (GUI.Button(new Rect(180, 186, 145, 30), difficultyNames[difficulty])) difficulty = (difficulty + 1) % 3;
            if (GUI.Button(new Rect(24, 232, 145, 42), "ذخیره")) SaveSettings();
            if (GUI.Button(new Rect(180, 232, 145, 42), "بازگشت")) { SaveSettings(); page = Page.Main; }
            GUI.EndGroup();
        }
        else if (page == Page.Mods)
        {
            string[] modFiles = E445ModLoader.GetModFiles();
            float panelHeight = Mathf.Min(Screen.height - y - 42f, 420f);
            GUI.Box(new Rect(x, y, w, panelHeight), "مدیریت مادهای E445");
            GUI.Label(new Rect(x + 18, y + 34, w - 36, 42), "فایل‌های .e445mod یا .unity3d را در پوشه زیر قرار بده:", small);
            GUI.Label(new Rect(x + 18, y + 78, w - 36, 44), E445ModLoader.ModsDirectory, small);
            GUI.Label(new Rect(x + 18, y + 120, w - 36, 26), "فقط AssetBundleهای سازگار با Unity 2020.3 پشتیبانی می‌شوند.", small);
            int visible = Mathf.Min(modFiles.Length, 5);
            for (int i = 0; i < visible; i++)
            {
                float rowY = y + 154f + i * 38f;
                string file = modFiles[i];
                bool enabled = E445ModLoader.IsEnabled(file);
                string caption = (enabled ? "[روشن] " : "[خاموش] ") + System.IO.Path.GetFileName(file);
                if (GUI.Button(new Rect(x + 22, rowY, w - 44, 32), caption))
                    E445ModLoader.SetEnabled(file, !enabled);
            }
            if (modFiles.Length == 0)
                GUI.Label(new Rect(x + 20, y + 165, w - 40, 48), "هنوز مادی نصب نشده است. فایل ماد را در پوشه بالا کپی کن.", small);
            else if (modFiles.Length > visible)
                GUI.Label(new Rect(x + 20, y + 154f + visible * 38f, w - 40, 24), "برای سبک ماندن منو، فقط ۵ ماد اول نمایش داده می‌شوند.", small);
            GUI.Label(new Rect(x + 20, y + panelHeight - 66f, w - 40, 36), "مادهای فعال هنگام شروع مرحله بارگذاری می‌شوند؛ برای اعمال تغییر، مرحله را دوباره آغاز کن.", small);
            if (MenuButton(x, y + panelHeight - 48f, w, "بازگشت")) page = Page.Main;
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
        else if (page == Page.Statistics)
        {
            GUI.Box(new Rect(x, y, w, 370), "گزارش مأموریت E445");
            GUI.Label(new Rect(x + 24, y + 48, w - 48, 26), "دشمنان نابودشده: " + E445SaveSystem.SentinelKills, label);
            GUI.Label(new Rect(x + 24, y + 82, w - 48, 26), "باس‌های شکست‌خورده: " + E445SaveSystem.BossWins, label);
            GUI.Label(new Rect(x + 24, y + 116, w - 48, 26), "جوهره خون جذب‌شده: " + E445SaveSystem.BloodFuelCollected, label);
            GUI.Label(new Rect(x + 24, y + 150, w - 48, 26), "خاطرات بازیابی‌شده: " + E445SaveSystem.MemoryFragments, label);
            GUI.Label(new Rect(x + 24, y + 184, w - 48, 26), "پژواک‌های مخفی: " + E445SaveSystem.TotalEchoCaches + " / 24", label);
            GUI.Label(new Rect(x + 24, y + 218, w - 48, 26), "تعداد شکست‌ها: " + E445SaveSystem.Deaths, label);
            GUI.Label(new Rect(x + 24, y + 252, w - 48, 26), "مأموریت‌های مخفی کامل‌شده: " + E445SaveSystem.TotalEchoTrials + " / 7", label);
            GUI.Label(new Rect(x + 24, y + 286, w - 48, 26), "بهترین رکورد میدان بقا: موج " + E445SaveSystem.SurvivalBestWave + " / 10", label);
            if (MenuButton(x, y + 320, w, "بازگشت")) page = Page.Main;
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
        E445Settings.Quality = quality; E445Settings.Fullscreen = fullscreen; E445Settings.Difficulty = difficulty;
        if (E445Audio.Instance != null) E445Audio.Instance.ApplyVolumes();
    }
}
