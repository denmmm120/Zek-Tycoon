using System;
using System.Collections.Generic;

/// <summary>
/// Магазин престижу: постійні покращення за знаки престижу (їх дає кожен престиж).
/// Покращення не скидаються престижем. Список і ціни — у GameBalance → Prestige → Prestige Upgrades.
/// </summary>
public static class PrestigeShop
{
    public static event Action Changed;

    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    public static PrestigeUpgradeDef[] Upgrades => GameBalance.Default.prestigeUpgrades ?? Array.Empty<PrestigeUpgradeDef>();

    public static int Tokens => Data != null ? Data.prestigeTokens : 0;

    // ---------- Рівні та ціни ----------

    public static int Level(PrestigeUpgradeDef def)
    {
        SaveData data = Data;
        if (data == null || def == null || data.prestigeUpgrades == null) return 0;
        foreach (StatEntry entry in data.prestigeUpgrades)
            if (entry != null && entry.id == def.id) return Math.Min(def.maxLevel, (int)entry.value);
        return 0;
    }

    public static bool IsMaxed(PrestigeUpgradeDef def) => def != null && Level(def) >= def.maxLevel;

    public static int Cost(PrestigeUpgradeDef def)
    {
        if (def == null) return int.MaxValue;
        return Math.Max(1, (int)Math.Round(def.baseCost * Math.Pow(Math.Max(1f, def.costGrowth), Level(def))));
    }

    public static bool CanBuy(PrestigeUpgradeDef def) => def != null && !IsMaxed(def) && Tokens >= Cost(def);

    /// <summary>Скільки покращень можна купити просто зараз (для значка).</summary>
    public static int AffordableCount()
    {
        int count = 0;
        foreach (PrestigeUpgradeDef def in Upgrades) if (CanBuy(def)) count++;
        return count;
    }

    public static bool Buy(PrestigeUpgradeDef def)
    {
        SaveData data = Data;
        if (data == null || !CanBuy(def)) return false;

        data.prestigeTokens -= Cost(def);
        if (data.prestigeUpgrades == null) data.prestigeUpgrades = new List<StatEntry>();
        StatEntry entry = data.prestigeUpgrades.Find(e => e != null && e.id == def.id);
        if (entry == null)
        {
            entry = new StatEntry { id = def.id };
            data.prestigeUpgrades.Add(entry);
        }
        entry.value = Level(def) + 1;

        GameAnalytics.Event("prestige_upgrade", ("upgrade", def.id), ("level", (int)entry.value));
        SaveSystem.Instance.SaveGame();
        Changed?.Invoke();
        return true;
    }

    // ---------- Ефекти ----------

    /// <summary>Сума бонусів усіх покращень цього типу.</summary>
    public static float Value(PrestigeUpgradeType type)
    {
        float total = 0f;
        foreach (PrestigeUpgradeDef def in Upgrades)
            if (def != null && def.type == type) total += Level(def) * def.valuePerLevel;
        return total;
    }

    public static float IncomeMultiplier => 1f + Math.Max(0f, Value(PrestigeUpgradeType.Income));
    public static float OfflineHoursBonus => Math.Max(0f, Value(PrestigeUpgradeType.OfflineHours));
    public static float OfflineRateBonus => Math.Max(0f, Value(PrestigeUpgradeType.OfflineRate));
    public static double StartMoney => Math.Max(0f, Value(PrestigeUpgradeType.StartMoney));
    public static float EscapeMultiplier => Math.Max(0.05f, 1f - Value(PrestigeUpgradeType.EscapeReduction));
    public static float ZekSpeedMultiplier => 1f + Math.Max(0f, Value(PrestigeUpgradeType.ZekSpeed));
    public static int NewcomerLevelBonus => Math.Max(0, (int)Math.Round(Value(PrestigeUpgradeType.NewcomerLevel)));
    public static int CatchTapsReduction => Math.Max(0, (int)Math.Round(Value(PrestigeUpgradeType.CatchTaps)));

    /// <summary>Значення бонусу для тексту: «+10%», «+1 год», «$5K».</summary>
    public static string FormatValue(PrestigeUpgradeDef def, int level)
    {
        float value = def.valuePerLevel * level;
        switch (def.type)
        {
            case PrestigeUpgradeType.OfflineHours: return "+" + value.ToString("0.#") + LocalizationManager.Get("pshop_unit_hours");
            case PrestigeUpgradeType.StartMoney: return "$" + NumberFormatter.Format(value);
            case PrestigeUpgradeType.NewcomerLevel:
            case PrestigeUpgradeType.CatchTaps: return (def.type == PrestigeUpgradeType.CatchTaps ? "−" : "+") + Math.Round(value).ToString("0");
            case PrestigeUpgradeType.EscapeReduction: return "−" + Math.Round(value * 100f) + "%";
            default: return "+" + Math.Round(value * 100f) + "%";
        }
    }
}
