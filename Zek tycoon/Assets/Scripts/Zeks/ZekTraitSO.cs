using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Риса характеру зека (Шустрий, Силач, Втікач...). Кожен новий зек отримує випадкову рису за вагою.
/// Риси перелічені в GameBalance → Zek Traits. Ключі тексту: trait_{назва файлу}, trait_{назва файлу}_desc.
/// Усі множники: 1 — без змін.
/// </summary>
[CreateAssetMenu(fileName = "NewZekTrait", menuName = "Tycoon/Zek Trait")]
public class ZekTraitSO : ScriptableObject
{
    [Header("Appearance")]
    public GuardRarity rarity = GuardRarity.Common;
    [Tooltip("Ймовірність випасти: вага / сума ваг усіх рис")]
    [Min(0f)] public float weight = 10f;

    [Header("Modifiers")]
    [Tooltip("Швидкість ходьби")]
    [Min(0.1f)] public float moveSpeedMultiplier = 1f;
    [Tooltip("Скільки ресурсу несе за ходку")]
    [Min(0.1f)] public float capacityMultiplier = 1f;
    [Tooltip("Швидкість роботи біля джерела (більше — швидше рубає)")]
    [Min(0.1f)] public float workSpeedMultiplier = 1f;
    [Tooltip("Шанс утечі")]
    [Min(0f)] public float escapeChanceMultiplier = 1f;
    [Tooltip("Ціна зданого ресурсу")]
    [Min(0f)] public float incomeMultiplier = 1f;
    [Tooltip("Досвід за зданий ресурс")]
    [Min(0f)] public float xpMultiplier = 1f;

    public string NameKey => "trait_" + name;
    public string DescriptionKey => "trait_" + name + "_desc";

    public string DisplayName
    {
        get
        {
            string value = LocalizationManager.Get(NameKey);
            return value == NameKey ? name : value;
        }
    }

    public string Description
    {
        get
        {
            string value = LocalizationManager.Get(DescriptionKey);
            return value == DescriptionKey ? string.Empty : value;
        }
    }

    /// <summary>Чи робить риса хоч щось (звичайний зек — без бонусів).</summary>
    public bool HasEffect =>
        !Mathf.Approximately(moveSpeedMultiplier, 1f) || !Mathf.Approximately(capacityMultiplier, 1f) ||
        !Mathf.Approximately(workSpeedMultiplier, 1f) || !Mathf.Approximately(escapeChanceMultiplier, 1f) ||
        !Mathf.Approximately(incomeMultiplier, 1f) || !Mathf.Approximately(xpMultiplier, 1f);

    // ---------- Випадковий вибір ----------

    /// <summary>Випадкова риса з GameBalance за вагою (except — щоб при зміні риси не випала та сама).</summary>
    public static ZekTraitSO PickRandom(ZekTraitSO except = null)
    {
        ZekTraitSO[] traits = GameBalance.Default.zekTraits;
        if (traits == null || traits.Length == 0) return null;

        var pool = new List<ZekTraitSO>();
        float total = 0f;
        foreach (ZekTraitSO trait in traits)
        {
            if (trait == null || trait.weight <= 0f || trait == except) continue;
            pool.Add(trait);
            total += trait.weight;
        }
        if (pool.Count == 0) return except;

        float roll = Random.value * total;
        foreach (ZekTraitSO trait in pool)
        {
            roll -= trait.weight;
            if (roll <= 0f) return trait;
        }
        return pool[pool.Count - 1];
    }

    /// <summary>Короткий опис бонусів для вікна зека: «Швидкість +25%, Втечі −50%».</summary>
    public string EffectSummary()
    {
        var parts = new List<string>();
        Add(parts, "trait_fx_speed", moveSpeedMultiplier, false);
        Add(parts, "trait_fx_capacity", capacityMultiplier, false);
        Add(parts, "trait_fx_work", workSpeedMultiplier, false);
        Add(parts, "trait_fx_escape", escapeChanceMultiplier, true);
        Add(parts, "trait_fx_income", incomeMultiplier, false);
        Add(parts, "trait_fx_xp", xpMultiplier, false);
        return parts.Count == 0 ? LocalizationManager.Get("trait_fx_none") : string.Join(", ", parts);
    }

    private static void Add(List<string> parts, string key, float multiplier, bool lowerIsBetter)
    {
        if (Mathf.Approximately(multiplier, 1f)) return;
        int percent = Mathf.RoundToInt((multiplier - 1f) * 100f);
        bool good = lowerIsBetter ? percent < 0 : percent > 0;
        string sign = percent > 0 ? "+" : "−";
        parts.Add(LocalizationManager.Get(key) + " <color=" + (good ? "#8EE07A" : "#FF7A6B") + ">" + sign + Mathf.Abs(percent) + "%</color>");
    }
}
