using System;
using System.Globalization;

/// <summary>Щоденна нагорода за вхід. Серія з 7 днів; якщо пропустити день — починається спочатку.</summary>
public static class DailyReward
{
    private const string DateFormat = "yyyy-MM-dd";

    public static event Action Changed;

    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    private static string Today => TrustedTime.LocalToday.ToString(DateFormat, CultureInfo.InvariantCulture);
    private static string Yesterday => TrustedTime.LocalToday.AddDays(-1).ToString(DateFormat, CultureInfo.InvariantCulture);

    public static int CycleLength => Math.Max(1, GameBalance.Default.dailyGems != null ? GameBalance.Default.dailyGems.Length : 1);

    public static bool CanClaim => Data != null && Data.lastDailyClaimDate != Today;

    /// <summary>Який день серії (0..6) гравець отримає сьогодні, або вже отримав.</summary>
    public static int CurrentDayIndex
    {
        get
        {
            SaveData data = Data;
            if (data == null) return 0;
            if (data.lastDailyClaimDate == Today) return Math.Max(0, data.dailyStreak - 1) % CycleLength;
            if (data.lastDailyClaimDate == Yesterday) return data.dailyStreak % CycleLength;
            return 0;
        }
    }

    public static int GemsForDay(int dayIndex)
    {
        int[] gems = GameBalance.Default.dailyGems;
        if (gems == null || gems.Length == 0) return 0;
        return gems[Math.Max(0, Math.Min(dayIndex, gems.Length - 1))];
    }

    public static bool Claim()
    {
        SaveData data = Data;
        if (!CanClaim || EconomyManager.Instance == null) return false;

        int day = CurrentDayIndex;
        bool continues = data.lastDailyClaimDate == Yesterday;
        data.dailyStreak = continues ? data.dailyStreak + 1 : 1;
        data.lastDailyClaimDate = Today;

        int gems = GemsForDay(day);
        EconomyManager.Instance.AddGems(gems);
        MetaProgress.Add(StatId.DailyClaims);
        GameAnalytics.Event("daily_claimed", ("day", day + 1), ("gems", gems));
        Changed?.Invoke();
        return true;
    }
}
