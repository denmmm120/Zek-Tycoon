using System;

/// <summary>
/// Престиж: гравець скидає в'язниці й гроші, а натомість отримує очки престижу.
/// Кожне очко назавжди збільшує весь дохід (prestigeBonusPerPoint).
/// Кристали, картки охоронців, досягнення й щоденна серія не скидаються.
/// </summary>
public static class Prestige
{
    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    public static int Points => Data != null ? Data.prestigePoints : 0;

    public static double EarnedSincePrestige => Data != null ? Data.earnedSincePrestige : 0;

    public static float Multiplier => 1f + Points * GameBalance.Default.prestigeBonusPerPoint;

    public static int PendingPoints
    {
        get
        {
            GameBalance balance = GameBalance.Default;
            if (balance.prestigeBaseEarnings <= 0) return 0;
            double ratio = EarnedSincePrestige / balance.prestigeBaseEarnings;
            if (ratio < 1) return 0;
            return (int)Math.Floor(Math.Pow(ratio, balance.prestigeExponent));
        }
    }

    /// <summary>Скільки ще треба заробити до першого очка престижу.</summary>
    public static double EarningsForNextPoint
    {
        get
        {
            GameBalance balance = GameBalance.Default;
            double nextPoints = PendingPoints + 1;
            double exponent = balance.prestigeExponent > 0 ? balance.prestigeExponent : 1;
            return balance.prestigeBaseEarnings * Math.Pow(nextPoints, 1.0 / exponent);
        }
    }

    public static float MultiplierAfter => 1f + (Points + PendingPoints) * GameBalance.Default.prestigeBonusPerPoint;

    public static bool CanPrestige => PendingPoints >= 1 && SaveSystem.Instance != null;

    /// <summary>Скільки знаків престижу (валюта магазину престижу) дасть престиж зараз.</summary>
    public static int PendingTokens =>
        (int)Math.Floor(PendingPoints * Math.Max(0f, GameBalance.Default.prestigeTokensPerPoint));

    public static void AddEarned(double amount)
    {
        SaveData data = Data;
        if (data != null && amount > 0) data.earnedSincePrestige += amount;
    }

    public static bool DoPrestige()
    {
        if (!CanPrestige) return false;

        int gained = PendingPoints;
        int tokens = PendingTokens;
        SaveData data = Data;
        data.prestigePoints += gained;
        data.prestigeTokens += tokens;
        data.earnedSincePrestige = 0;
        MetaProgress.Add(StatId.Prestiges);
        GameAnalytics.Event("prestige", ("gained", gained), ("total", data.prestigePoints), ("tokens", tokens));

        SaveSystem.Instance.PrestigeReset();
        return true;
    }
}
