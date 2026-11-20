using UnityEngine;

/// <summary>Offline player progression: earned V-Credits and permanent melee upgrades.</summary>
public static class E445Progression
{
    private const string CreditsKey = "e445_vcredits";
    private const string WeaponLevelKey = "e445_weapon_level";

    public static int Credits { get { return Mathf.Max(0, PlayerPrefs.GetInt(CreditsKey, 0)); } }
    public static int WeaponLevel { get { return Mathf.Clamp(PlayerPrefs.GetInt(WeaponLevelKey, 0), 0, 5); } }
    public static int NextUpgradeCost { get { return 100 + WeaponLevel * 125; } }
    public static float DamageMultiplier { get { return 1f + WeaponLevel * 0.18f; } }

    public static void AddCredits(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(CreditsKey, Credits + amount);
        PlayerPrefs.Save();
    }

    public static bool BuyWeaponUpgrade()
    {
        if (WeaponLevel >= 5 || Credits < NextUpgradeCost) return false;
        PlayerPrefs.SetInt(CreditsKey, Credits - NextUpgradeCost);
        PlayerPrefs.SetInt(WeaponLevelKey, WeaponLevel + 1);
        PlayerPrefs.Save();
        return true;
    }
}
