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
}

[CreateAssetMenu(fileName = "NewGuardData", menuName = "Prison/Guard Data")]
public class GuardDataSO : ScriptableObject
{
    [Header("General Info")]
    public string guardName;
    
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
}