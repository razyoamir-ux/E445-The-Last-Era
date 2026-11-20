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

    public static int SentinelKills { get { return Mathf.Max(0, PlayerPrefs.GetInt(SentinelKillsKey, 0)); } }
    public static int BossWins { get { return Mathf.Max(0, PlayerPrefs.GetInt(BossWinsKey, 0)); } }
    public static int BloodFuelCollected { get { return Mathf.Max(0, PlayerPrefs.GetInt(BloodFuelKey, 0)); } }
    public static int Deaths { get { return Mathf.Max(0, PlayerPrefs.GetInt(DeathsKey, 0)); } }
    public static int UnlockedChapter { get { return Mathf.Clamp(PlayerPrefs.GetInt(UnlockedChapterKey, 1), 1, 8); } }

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
