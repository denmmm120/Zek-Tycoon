using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct GuardLevelData
{
    [Header("Display")]
    public int levelNumber;
    public Sprite uiIcon;
    public Sprite worldSprite;

    [Header("Economics & Stats")]
    public double upgradeCost;
    public float escapeChance;
    public float prisonerSpeedMultiplier;

    /// <summary>Шанс втечі 0..1 (значення на кшталт 18 трактуються як відсотки).</summary>
    public float EscapeChance01 => Mathf.Clamp01(escapeChance > 1f ? escapeChance / 100f : escapeChance);

    /// <summary>Множник швидкості зеків (0 або менше = без бонусу).</summary>
    public float SpeedMultiplier => prisonerSpeedMultiplier > 0f ? prisonerSpeedMultiplier : 1f;
}

[CreateAssetMenu(fileName = "NewGuardData", menuName = "Prison/Guard Data")]
public class GuardDataSO : ScriptableObject
{
    [Header("General Info")]
    public string guardName;

    [Header("Hiring")]
    [Tooltip("Вага появи під час найму. Шанс = вага / сума ваг усіх охоронців (наприклад, 67 і 33 дають 67% і 33%).")]
    [Min(0f)] public float spawnWeight = 1f;

    [Header("Card")]
    public GuardRarity rarity = GuardRarity.Common;
    [Min(0)] public int gemCost;
    public Color tint = Color.white;

    [Header("Animation")]
    public RuntimeAnimatorController animatorController;

    [Header("Progression Levels")]
    public List<GuardLevelData> levels = new List<GuardLevelData>();
    public GuardLevelData GetLevelData(int levelIndex)
    {
        if (levels == null || levels.Count == 0)
        {
            Debug.LogError($"[GuardDataSO] List of levels is empty in {name}!");
            return default;
        }

        int clampedIndex = Mathf.Clamp(levelIndex, 0, levels.Count - 1);
        return levels[clampedIndex];
    }

    public bool HasNextLevel(int currentLevelIndex)
    {
        return levels != null && currentLevelIndex < levels.Count - 1;
    }

    public int MaxLevel => levels != null ? levels.Count : 0;

    public string DisplayName
    {
        get
        {
            string key = "guard_name_" + name;
            string value = LocalizationManager.Get(key);
            return string.IsNullOrEmpty(value) || value == key ? guardName : value;
        }
    }
}