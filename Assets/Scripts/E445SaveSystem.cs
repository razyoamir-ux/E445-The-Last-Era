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
    private const string ChapterSevenCompletionsKey = "e445_chapter_seven_completions";
    private const string ChapterEightCompletionsKey = "e445_chapter_eight_completions";
    private const string StoryChoiceKey = "e445_story_choice";
    private const string EchoMaskPrefix = "e445_echo_mask_";
    private const string EchoRewardPrefix = "e445_echo_reward_";
    private const string EchoTrialPrefix = "e445_echo_trial_";
    private const string CurrentChapterKey = "e445_current_chapter";
    private const string CheckpointChapterKey = "e445_checkpoint_chapter";
    private const string CheckpointXKey = "e445_checkpoint_x";
    private const string CheckpointZKey = "e445_checkpoint_z";
    private const string HasCheckpointKey = "e445_has_checkpoint";
    private const string SurvivalBestWaveKey = "e445_survival_best_wave";

    public static int SentinelKills { get { return Mathf.Max(0, PlayerPrefs.GetInt(SentinelKillsKey, 0)); } }
    public static int BossWins { get { return Mathf.Max(0, PlayerPrefs.GetInt(BossWinsKey, 0)); } }
    public static int BloodFuelCollected { get { return Mathf.Max(0, PlayerPrefs.GetInt(BloodFuelKey, 0)); } }
    public static int Deaths { get { return Mathf.Max(0, PlayerPrefs.GetInt(DeathsKey, 0)); } }
    public static int UnlockedChapter { get { return Mathf.Clamp(PlayerPrefs.GetInt(UnlockedChapterKey, 1), 1, 8); } }
    public static int CurrentChapter { get { return Mathf.Clamp(PlayerPrefs.GetInt(CurrentChapterKey, 1), 1, 8); } }
    public static int SurvivalBestWave { get { return Mathf.Clamp(PlayerPrefs.GetInt(SurvivalBestWaveKey, 0), 0, 10); } }
    public static int MemoryFragments { get { return Mathf.Max(0, PlayerPrefs.GetInt(MemoryFragmentsKey, 0)); } }
    public static int ChapterTwoCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterTwoCompletionsKey, 0)); } }
    public static int ChapterThreeCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterThreeCompletionsKey, 0)); } }
    public static int ChapterFourCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterFourCompletionsKey, 0)); } }
    public static int ChapterFiveCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterFiveCompletionsKey, 0)); } }
    public static int ChapterSixCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterSixCompletionsKey, 0)); } }
    public static int ChapterSevenCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterSevenCompletionsKey, 0)); } }
    public static int ChapterEightCompletions { get { return Mathf.Max(0, PlayerPrefs.GetInt(ChapterEightCompletionsKey, 0)); } }
    public static int StoryChoice { get { return Mathf.Clamp(PlayerPrefs.GetInt(StoryChoiceKey, 0), 0, 2); } }
    public static int TotalEchoTrials
    {
        get
        {
            int total = 0;
            for (int chapter = 2; chapter <= 8; chapter++) if (IsEchoTrialComplete(chapter)) total++;
            return total;
        }
    }
    public static int TotalEchoCaches
    {
        get
        {
            int total = 0;
            for (int chapter = 1; chapter <= 8; chapter++)
            {
                int mask = GetEchoCacheMask(chapter);
                for (int i = 0; i < 3; i++) if ((mask & (1 << i)) != 0) total++;
            }
            return total;
        }
    }

    public static void RecordSurvivalBestWave(int wave)
    {
        int best = Mathf.Clamp(wave, 0, 10);
        if (best > SurvivalBestWave)
        {
            PlayerPrefs.SetInt(SurvivalBestWaveKey, best);
            PlayerPrefs.Save();
        }
    }

    public static void SetCurrentChapter(int chapter)
    {
        PlayerPrefs.SetInt(CurrentChapterKey, Mathf.Clamp(chapter, 1, 8));
        PlayerPrefs.Save();
    }

    public static void ClearStoryChoice()
    {
        PlayerPrefs.SetInt(StoryChoiceKey, 0);
        PlayerPrefs.Save();
    }

    public static void SaveCheckpoint(int chapter, Vector3 position)
    {
        PlayerPrefs.SetInt(CheckpointChapterKey, Mathf.Clamp(chapter, 1, 8));
        PlayerPrefs.SetFloat(CheckpointXKey, position.x);
        PlayerPrefs.SetFloat(CheckpointZKey, position.z);
        PlayerPrefs.SetInt(HasCheckpointKey, 1);
        PlayerPrefs.Save();
    }

    public static bool TryLoadCheckpoint(int chapter, out Vector3 position)
    {
        bool valid = PlayerPrefs.GetInt(HasCheckpointKey, 0) == 1
            && PlayerPrefs.GetInt(CheckpointChapterKey, 0) == chapter;
        position = valid
            ? new Vector3(PlayerPrefs.GetFloat(CheckpointXKey, 0f), 0.1f, PlayerPrefs.GetFloat(CheckpointZKey, 0f))
            : Vector3.zero;
        return valid;
    }

    public static void ClearCheckpoint(int chapter)
    {
        if (PlayerPrefs.GetInt(CheckpointChapterKey, 0) != chapter) return;
        PlayerPrefs.DeleteKey(CheckpointChapterKey);
        PlayerPrefs.DeleteKey(CheckpointXKey);
        PlayerPrefs.DeleteKey(CheckpointZKey);
        PlayerPrefs.DeleteKey(HasCheckpointKey);
        PlayerPrefs.Save();
    }

    public static int GetEchoCacheMask(int chapter)
    {
        return PlayerPrefs.GetInt(EchoMaskPrefix + Mathf.Clamp(chapter, 1, 8), 0) & 7;
    }

    public static bool RecordEchoCache(int chapter, int index)
    {
        if (chapter < 1 || chapter > 8 || index < 0 || index > 2) return false;
        int mask = GetEchoCacheMask(chapter);
        int bit = 1 << index;
        if ((mask & bit) != 0) return false;
        PlayerPrefs.SetInt(EchoMaskPrefix + chapter, mask | bit);
        PlayerPrefs.Save();
        return true;
    }

    public static bool HasEchoSetReward(int chapter)
    {
        return PlayerPrefs.GetInt(EchoRewardPrefix + Mathf.Clamp(chapter, 1, 8), 0) == 1;
    }

    public static bool RecordEchoSetReward(int chapter)
    {
        if (chapter < 1 || chapter > 8 || HasEchoSetReward(chapter)) return false;
        PlayerPrefs.SetInt(EchoRewardPrefix + chapter, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static bool IsEchoTrialComplete(int chapter)
    {
        return PlayerPrefs.GetInt(EchoTrialPrefix + Mathf.Clamp(chapter, 1, 8), 0) == 1;
    }

    public static bool RecordEchoTrialComplete(int chapter)
    {
        if (chapter < 2 || chapter > 8 || IsEchoTrialComplete(chapter)) return false;
        PlayerPrefs.SetInt(EchoTrialPrefix + chapter, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void SetStoryChoice(int choice)
    {
        if (choice < 1 || choice > 2) return;
        PlayerPrefs.SetInt(StoryChoiceKey, choice);
        PlayerPrefs.Save();
    }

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

    public static void RecordChapterSevenComplete()
    {
        Increment(ChapterSevenCompletionsKey, 1);
        if (UnlockedChapter < 8) PlayerPrefs.SetInt(UnlockedChapterKey, 8);
        PlayerPrefs.Save();
    }

    public static void RecordChapterEightComplete()
    {
        Increment(ChapterEightCompletionsKey, 1);
        if (UnlockedChapter < 8) PlayerPrefs.SetInt(UnlockedChapterKey, 8);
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
