using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Щоденні та тижневі завдання. Щодня (і щопонеділка) з пулів GameBalance → Quests видається кілька
/// випадкових завдань. Прогрес рахується з тієї самої статистики, що й досягнення: значення зараз − значення на момент видачі.
/// Мета деяких завдань росте з рівнем гравця та його доходом, тож вони не стають надто легкими.
/// </summary>
public static class Quests
{
    private const string DateFormat = "yyyy-MM-dd";

    public static event Action Changed;

    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    private static string DayKey => TrustedTime.LocalToday.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static DateTime WeekStart
    {
        get
        {
            DateTime today = TrustedTime.LocalToday.Date;
            int sinceMonday = ((int)today.DayOfWeek + 6) % 7;
            return today.AddDays(-sinceMonday);
        }
    }

    private static string WeekKey => WeekStart.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static TimeSpan TimeUntilReset(QuestPeriod period)
    {
        DateTime next = period == QuestPeriod.Daily ? TrustedTime.LocalToday.Date.AddDays(1) : WeekStart.AddDays(7);
        DateTime now = TrustedTime.UtcNow + TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);
        TimeSpan left = next - now;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    // ---------- Видача ----------

    /// <summary>Перевіряє, чи настав новий день / тиждень, і видає нові завдання (викликається раз на секунду).</summary>
    public static void EnsureCurrent()
    {
        SaveData data = Data;
        if (data == null) return;
        if (data.dailyQuests == null) data.dailyQuests = new List<QuestSave>();
        if (data.weeklyQuests == null) data.weeklyQuests = new List<QuestSave>();

        bool changed = false;
        string day = DayKey;
        if (data.questDayKey != day)
        {
            data.questDayKey = day;
            data.dailyQuestBonusClaimed = false;
            Roll(data.dailyQuests, GameBalance.Default.dailyQuests, GameBalance.Default.dailyQuestCount);
            changed = true;
        }

        string week = WeekKey;
        if (data.questWeekKey != week)
        {
            data.questWeekKey = week;
            data.weeklyQuestBonusClaimed = false;
            Roll(data.weeklyQuests, GameBalance.Default.weeklyQuests, GameBalance.Default.weeklyQuestCount);
            changed = true;
        }

        if (!changed) return;
        SaveSystem.Instance.MarkDirty();
        Changed?.Invoke();
    }

    private static void Roll(List<QuestSave> target, QuestDef[] pool, int count)
    {
        target.Clear();
        if (pool == null || pool.Length == 0) return;

        int playerLevel = PlayerLevel.Level;
        var candidates = new List<QuestDef>();
        foreach (QuestDef def in pool)
            if (def != null && !string.IsNullOrEmpty(def.id) && def.weight > 0f && playerLevel >= def.minPlayerLevel)
                candidates.Add(def);

        var random = new Random();
        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            float total = 0f;
            foreach (QuestDef def in candidates) total += def.weight;

            double roll = random.NextDouble() * total;
            QuestDef picked = candidates[candidates.Count - 1];
            foreach (QuestDef def in candidates)
            {
                roll -= def.weight;
                if (roll <= 0) { picked = def; break; }
            }
            candidates.Remove(picked);

            target.Add(new QuestSave
            {
                id = picked.id,
                baseline = MetaProgress.Get(picked.stat),
                target = ComputeTarget(picked, playerLevel),
                claimed = false
            });
        }
    }

    private static double ComputeTarget(QuestDef def, int playerLevel)
    {
        double target = def.target + Math.Max(0, def.targetPerPlayerLevel) * Math.Max(0, playerLevel - 1);
        if (def.incomeSeconds > 0f)
            target = Math.Max(target, IncomeRate.TotalPerSecond * def.incomeSeconds);
        return Math.Max(1, Math.Round(target));
    }

    // ---------- Стан ----------

    public static List<QuestSave> Active(QuestPeriod period)
    {
        SaveData data = Data;
        if (data == null) return new List<QuestSave>();
        List<QuestSave> list = period == QuestPeriod.Daily ? data.dailyQuests : data.weeklyQuests;
        return list ?? new List<QuestSave>();
    }

    public static QuestDef Find(QuestPeriod period, string id)
    {
        QuestDef[] pool = period == QuestPeriod.Daily ? GameBalance.Default.dailyQuests : GameBalance.Default.weeklyQuests;
        if (pool != null)
            foreach (QuestDef def in pool)
                if (def != null && def.id == id) return def;
        return null;
    }

    public static double Progress(QuestPeriod period, QuestSave quest)
    {
        QuestDef def = quest != null ? Find(period, quest.id) : null;
        if (def == null) return 0;
        return Math.Max(0, Math.Min(quest.target, MetaProgress.Get(def.stat) - quest.baseline));
    }

    public static double Progress01(QuestPeriod period, QuestSave quest) =>
        quest == null || quest.target <= 0 ? 1 : Progress(period, quest) / quest.target;

    public static bool IsDone(QuestPeriod period, QuestSave quest) =>
        quest != null && Progress(period, quest) >= quest.target;

    public static bool CanClaim(QuestPeriod period, QuestSave quest) =>
        quest != null && !quest.claimed && Find(period, quest.id) != null && IsDone(period, quest);

    public static bool AllClaimed(QuestPeriod period)
    {
        List<QuestSave> list = Active(period);
        if (list.Count == 0) return false;
        foreach (QuestSave quest in list) if (quest == null || !quest.claimed) return false;
        return true;
    }

    public static bool BonusClaimed(QuestPeriod period)
    {
        SaveData data = Data;
        return data != null && (period == QuestPeriod.Daily ? data.dailyQuestBonusClaimed : data.weeklyQuestBonusClaimed);
    }

    public static int BonusGems(QuestPeriod period) =>
        Math.Max(0, period == QuestPeriod.Daily ? GameBalance.Default.dailyAllBonusGems : GameBalance.Default.weeklyAllBonusGems);

    public static bool CanClaimBonus(QuestPeriod period) => BonusGems(period) > 0 && AllClaimed(period) && !BonusClaimed(period);

    /// <summary>Скільки нагород можна забрати просто зараз (для значка на кнопці).</summary>
    public static int ClaimableCount()
    {
        int count = 0;
        foreach (QuestPeriod period in new[] { QuestPeriod.Daily, QuestPeriod.Weekly })
        {
            foreach (QuestSave quest in Active(period)) if (CanClaim(period, quest)) count++;
            if (CanClaimBonus(period)) count++;
        }
        return count;
    }

    // ---------- Нагороди ----------

    public static bool Claim(QuestPeriod period, QuestSave quest)
    {
        if (!CanClaim(period, quest) || EconomyManager.Instance == null) return false;
        QuestDef def = Find(period, quest.id);

        quest.claimed = true;
        if (def.gems > 0) EconomyManager.Instance.AddGems(def.gems);
        if (def.xp > 0) PlayerLevel.AddXp(def.xp);
        if (period == QuestPeriod.Daily) MetaProgress.Add(StatId.QuestsCompleted);
        GameAnalytics.Event("quest_claimed", ("quest_id", def.id), ("period", period.ToString()), ("gems", def.gems));
        SaveSystem.Instance.SaveGame();
        Changed?.Invoke();
        return true;
    }

    public static bool ClaimBonus(QuestPeriod period)
    {
        SaveData data = Data;
        if (data == null || !CanClaimBonus(period) || EconomyManager.Instance == null) return false;

        if (period == QuestPeriod.Daily) data.dailyQuestBonusClaimed = true;
        else data.weeklyQuestBonusClaimed = true;
        EconomyManager.Instance.AddGems(BonusGems(period));
        GameAnalytics.Event("quest_bonus_claimed", ("period", period.ToString()), ("gems", BonusGems(period)));
        SaveSystem.Instance.SaveGame();
        Changed?.Invoke();
        return true;
    }

    // ---------- Текст ----------

    /// <summary>Назва завдання: «Спіймай 5 утікачів», «Зароби $12K», «Грай 15 хв».</summary>
    public static string Title(QuestPeriod period, QuestSave quest)
    {
        QuestDef def = quest != null ? Find(period, quest.id) : null;
        if (def == null) return string.Empty;
        return LocalizationManager.Get("ach_" + def.stat, FormatValue(def.stat, quest.target));
    }

    public static string FormatValue(StatId stat, double value)
    {
        switch (stat)
        {
            case StatId.MoneyEarned: return NumberFormatter.Format(value);
            case StatId.PlaySeconds: return Math.Ceiling(value / 60.0).ToString("0", CultureInfo.InvariantCulture);
            case StatId.ResourcesDelivered: return NumberFormatter.Format(value);
            default: return value.ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
