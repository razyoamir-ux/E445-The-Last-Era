using UnityEngine;

/// <summary>
/// Lightweight offline campaign statistics and chapter unlock persistence.
/// Uses PlayerPrefs only; no account, server, or external save dependency.
/// </summary>
public static class E445SaveSystem
{
    private const string SentinelKillsKey = "e445_stat_sentinel_kills";
    private const string BossWinsKey = "e445_stat_boss_wins";
    private const string BloodFuelKey = "e445_stat_blood_fuel";
    private const string DeathsKey = "e445_stat_deaths";
    private const string UnlockedChapterKey = "e445_unlocked_chapter";
    private const string MemoryFragmentsKey = "e445_memory_fragments";
    private const string ChapterTwoCompletionsKey = "e445_chapter_two_completions";
    private const string ChapterThreeCompletionsKey = "e445_chapter_three_completions";
    private const string ChapterFourCompletionsKey = "e445_chapter_four_completions";
    private const string ChapterFiveCompletionsKey = "e445_chapter_five_completions";
    private const string ChapterSixCompletionsKey = "e445_chapter_six_completions";

    public static int SentinelKills { get { return Mathf.Max(0, PlayerPrefs.GetInt(SentinelKillsKey, 0)); } }
    public static int BossWins { get { return Mathf.Max(0, PlayerPrefs.GetInt(BossWinsKey, 0)); } }
    public static int BloodFuelCollected { get { return Mathf.Max(0, PlayerPrefs.GetInt(BloodFuelKey, 0)); } }
    public static int Deaths { get { return Mathf.Max(0, PlayerPrefs.GetInt(DeathsKey, 0)); } }
    public static int UnlockedChapter { get { return Mathf.Clamp(PlayerPrefs.GetInt(UnlockedChapterKey, 1), 1, 8); } }
    public static int MemoryFragments { get { return Mathf.Max(0, PlayerPrefs.GetInt(MemoryFragmentsKey, 0)); } }
    public static int ChapterTwoCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterTwoCompletionsKey, 0)); } }
    public static int ChapterThreeCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterThreeCompletionsKey, 0)); } }
    public static int ChapterFourCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterFourCompletionsKey, 0)); } }
    public static int ChapterFiveCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterFiveCompletionsKey, 0)); } }
    public static int ChapterSixCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterSixCompletionsKey, 0)); } }

    public static void RecordSentinelDefeated()
    {
        Increment(SentinelKillsKey, 1);
    }

    public static void RecordBloodFuel(int amount)
    {
        if (amount > 0) Increment(BloodFuelKey, amount);
    }

    public static void RecordBossDefeated()
    {
        Increment(BossWinsKey, 1);
        if (UnlockedChapter < 2) PlayerPrefs.SetInt(UnlockedChapterKey, 2);
        PlayerPrefs.Save();
    }

    public static void RecordMemoryFragment()
    {
        Increment(MemoryFragmentsKey, 1);
    }

    public static void RecordChapterTwoComplete()
    {
        Increment(ChapterTwoCompletionsKey, 1);
        if (UnlockedChapter < 3) PlayerPrefs.SetInt(UnlockedChapterKey, 3);
        PlayerPrefs.Save();
    }

    public static void RecordChapterThreeComplete()
    {
        Increment(ChapterThreeCompletionsKey, 1);
        if (UnlockedChapter < 4) PlayerPrefs.SetInt(UnlockedChapterKey, 4);
        PlayerPrefs.Save();
    }

    public static void RecordChapterFourComplete()
    {
        Increment(ChapterFourCompletionsKey, 1);
        if (UnlockedChapter < 5) PlayerPrefs.SetInt(UnlockedChapterKey, 5);
        PlayerPrefs.Save();
    }

    public static void RecordChapterFiveComplete()
    {
        Increment(ChapterFiveCompletionsKey, 1);
        if (UnlockedChapter < 6) PlayerPrefs.SetInt(UnlockedChapterKey, 6);
        PlayerPrefs.Save();
    }

    public static void RecordChapterSixComplete()
    {
        Increment(ChapterSixCompletionsKey, 1);
        if (UnlockedChapter < 7) PlayerPrefs.SetInt(UnlockedChapterKey, 7);
        PlayerPrefs.Save();
    }

    public static void RecordPlayerDeath()
    {
        Increment(DeathsKey, 1);
    }

    private static void Increment(string key, int amount)
    {
        if (amount <= 0) return;
        int current = Mathf.Max(0, PlayerPrefs.GetInt(key, 0));
        PlayerPrefs.SetInt(key, current + amount);
        PlayerPrefs.Save();
    }
}
