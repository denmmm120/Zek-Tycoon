using System;

public static class PlayerLevel
{
    public static event Action Changed;

    private static bool migrated;
    private static double woodXpRemainder;

    public static double Xp => MetaProgress.Get(StatId.Experience);

    public static int Level => LevelForXp(Xp);

    public static bool IsMaxLevel => Level >= MaxLevel;

    private static int MaxLevel => Math.Max(1, GameBalance.Default.maxPlayerLevel);

    private static double[] thresholds;

    private static double[] Thresholds
    {
        get
        {
            if (thresholds != null && thresholds.Length == MaxLevel + 1) return thresholds;

            GameBalance balance = GameBalance.Default;
            thresholds = new double[MaxLevel + 1];
            double step = Math.Max(1, balance.levelBaseXp);
            double growth = Math.Max(1, balance.levelXpGrowth);
            for (int level = 2; level <= MaxLevel; level++)
            {
                thresholds[level] = thresholds[level - 1] + Math.Round(step);
                step *= growth;
            }
            return thresholds;
        }
    }

    public static double XpToReach(int level)
    {
        double[] table = Thresholds;
        return table[Math.Max(1, Math.Min(level, MaxLevel))];
    }

    public static int LevelForXp(double xp)
    {
        double[] table = Thresholds;
        int level = 1;
        while (level < MaxLevel && xp >= table[level + 1]) level++;
        return level;
    }

    public static double XpIntoLevel => Xp - XpToReach(Level);

    public static double XpForNextLevel => IsMaxLevel ? 0 : XpToReach(Level + 1) - XpToReach(Level);

    public static float Progress01
    {
        get
        {
            double need = XpForNextLevel;
            return need <= 0 ? 1f : (float)Math.Min(1.0, Math.Max(0.0, XpIntoLevel / need));
        }
    }

    public static bool Meets(int requiredLevel) => Level >= requiredLevel;

    /// <summary>
    /// Гравець отримав досвід не за дрова (покупка, покращення, досягнення, завдання…) — верхня панель показує «+N XP».
    /// За дрова підпис уже з'являється над складом, тож про них ця подія не повідомляє.
    /// </summary>
    public static event Action<double> XpGained;

    public static void AddXp(double amount) => AddXp(amount, true);

    public static void AddXp(double amount, bool announce)
    {
        if (amount <= 0 || SaveSystem.Instance == null) return;
        EnsureMigrated();

        int before = Level;
        double rounded = Math.Round(amount * PromoMode.XpMultiplier);
        MetaProgress.Add(StatId.Experience, rounded);
        int after = Level;

        if (after > before) OnLevelUp(before, after);
        Changed?.Invoke();
        if (announce && rounded > 0) XpGained?.Invoke(rounded);
    }

    public static void OnStat(StatId stat, double amount)
    {
        int perUnit = XpFor(stat);
        if (perUnit > 0) AddXp(perUnit * amount);
    }

    /// <summary>Скільки досвіду дасть здача ресурсу в цьому цеху (може бути дробовим — для підпису над складом).</summary>
    public static double XpForWood(int wood, Workshop workshop, float xpMultiplier = 1f)
    {
        if (wood <= 0 || xpMultiplier <= 0f) return 0;
        GameBalance balance = GameBalance.Default;
        int workshopIndex = workshop != null ? workshop.Index : 0;
        double bonus = (1.0 + workshopIndex * Math.Max(0f, balance.xpWoodWorkshopBonus))
                     * (1.0 + (PrisonNumber() - 1) * Math.Max(0f, balance.xpWoodPrisonBonus));
        return (double)wood * balance.xpPerWood * bonus * xpMultiplier;
    }

    /// <summary>Нараховує досвід за здачу ресурсу і повертає, скільки його було (дробове значення).</summary>
    public static double OnWoodDelivered(int wood, Workshop workshop, float xpMultiplier = 1f)
    {
        double xp = XpForWood(wood, workshop, xpMultiplier);
        if (xp <= 0) return 0;
        // Досвід за дерево може бути дробовим — копимо залишок, щоб 0.6 за дерево не округлювалось до 1
        woodXpRemainder += xp;
        double whole = Math.Floor(woodXpRemainder);
        if (whole >= 1)
        {
            woodXpRemainder -= whole;
            AddXp(whole, false); // підпис уже показано над складом
        }
        return xp;
    }

    private static int PrisonNumber()
    {
        PrisonBalance[] prisons = GameBalance.Default.prisons;
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (prisons != null)
            for (int i = 0; i < prisons.Length; i++)
                if (prisons[i] != null && prisons[i].sceneName == scene) return i + 1;
        return 1;
    }

    public static void EnsureMigrated()
    {
        if (migrated || SaveSystem.Instance == null) return;
        migrated = true;
        if (MetaProgress.Get(StatId.Experience) > 0) return;

        double xp = 0;
        foreach (StatId stat in Enum.GetValues(typeof(StatId)))
            xp += XpFor(stat) * MetaProgress.Get(stat);
        xp += MetaProgress.Get(StatId.MoneyEarned) / Math.Max(1, GameBalance.Default.woodPrice) * GameBalance.Default.xpPerWood;

        if (xp <= 0) return;
        MetaProgress.Add(StatId.Experience, Math.Round(xp));
        Changed?.Invoke();
    }

    private static int XpFor(StatId stat)
    {
        GameBalance balance = GameBalance.Default;
        switch (stat)
        {
            case StatId.ConveyorsBought: return balance.xpConveyorBought;
            case StatId.ZekUpgrades: return balance.xpZekUpgrade;
            case StatId.GuardsHired: return balance.xpGuardHired;
            case StatId.GuardUpgrades: return balance.xpGuardUpgrade;
            case StatId.WorkshopsBought: return balance.xpWorkshopBought;
            case StatId.PrisonsBought: return balance.xpPrisonBought;
            case StatId.DailyClaims: return balance.xpDailyClaim;
            default: return 0;
        }
    }

    private static void OnLevelUp(int before, int after)
    {
        int gems = Math.Max(0, GameBalance.Default.levelUpGems) * (after - before);
        if (gems > 0 && EconomyManager.Instance != null) EconomyManager.Instance.AddGems(gems);

        MetaUI.Toast(gems > 0
            ? LocalizationManager.Get("toast_level_up_gems", after, gems)
            : LocalizationManager.Get("toast_level_up", after));
        Feedback.Vibrate(40);
        GameAnalytics.Event("level_up", ("level", after));
        Leaderboard.MarkDirty();
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
    }
}
