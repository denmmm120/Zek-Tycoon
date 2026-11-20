using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Статистика гравця (скільки купив, заробив, покращив) і досягнення за неї.</summary>
public static class MetaProgress
{
    public static event Action Changed;

    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    private static void EnsureLists(SaveData data)
    {
        if (data.stats == null) data.stats = new List<StatEntry>();
        if (data.claimedAchievements == null) data.claimedAchievements = new List<string>();
        if (data.ownedGuards == null) data.ownedGuards = new List<string>();
        if (data.boosts == null) data.boosts = new List<BoostSave>();
    }

    public static double Get(StatId stat)
    {
        SaveData data = Data;
        if (data == null) return 0;
        EnsureLists(data);

        string id = stat.ToString();
        foreach (var entry in data.stats)
            if (entry != null && entry.id == id) return entry.value;
        return 0;
    }

    public static void Add(StatId stat, double amount = 1)
    {
        SaveData data = Data;
        if (data == null || amount <= 0) return;
        EnsureLists(data);

        string id = stat.ToString();
        StatEntry found = null;
        foreach (var entry in data.stats)
            if (entry != null && entry.id == id) { found = entry; break; }

        if (found == null)
        {
            found = new StatEntry { id = id };
            data.stats.Add(found);
        }

        int before = ClaimableCount();
        found.value += amount;
        SaveSystem.Instance.MarkDirty();

        bool quiet = stat == StatId.MoneyEarned || stat == StatId.PlaySeconds ||
                     stat == StatId.MaxIncomePerSecond || stat == StatId.Experience ||
                     stat == StatId.ResourcesDelivered;
        if (!quiet || ClaimableCount() != before) Changed?.Invoke();

        PlayerLevel.OnStat(stat, amount);
    }

    public static void SetMax(StatId stat, double value)
    {
        double current = Get(stat);
        if (value > current) Add(stat, value - current);
    }

    // ---------- Досягнення ----------

    public static AchievementDef[] Achievements => GameBalance.Default.achievements ?? Array.Empty<AchievementDef>();

    public static bool IsClaimed(AchievementDef def)
    {
        SaveData data = Data;
        if (data == null || def == null) return false;
        EnsureLists(data);
        return data.claimedAchievements.Contains(def.id);
    }

    public static double Progress01(AchievementDef def) =>
        def == null || def.target <= 0 ? 1 : Math.Min(1.0, Get(def.stat) / def.target);

    public static bool CanClaim(AchievementDef def) =>
        def != null && !IsClaimed(def) && Get(def.stat) >= def.target;

    public static int ClaimableCount()
    {
        int count = 0;
        foreach (var def in Achievements) if (CanClaim(def)) count++;
        return count;
    }

    public static bool Claim(AchievementDef def)
    {
        if (!CanClaim(def) || EconomyManager.Instance == null) return false;

        Data.claimedAchievements.Add(def.id);
        EconomyManager.Instance.AddGems(def.gems);
        GameAnalytics.Event("achievement_claimed", ("achievement_id", def.id), ("gems", def.gems));
        PlayerLevel.AddXp(GameBalance.Default.xpAchievement);
        Changed?.Invoke();
        return true;
    }

    public static void NotifyChanged() => Changed?.Invoke();
}
