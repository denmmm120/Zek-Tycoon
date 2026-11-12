using UnityEngine;

[CreateAssetMenu(fileName = "NewPrisonData", menuName = "Prison/Prison Data")]
public class PrisonDataSO : ScriptableObject
{
    [Header("General Info")]
    public string prisonName;
    [TextArea] public string description;

    [Header("Visual Configurations")]
    public Sprite backgroundSprite;
    public Color themeColor = Color.white;

    [Header("Economic Configurations")]
    public float incomeMultiplier = 1.0f;
    public float upgradeCostMultiplier = 1.0f;
    public int basePrisonerCapacity = 10;

    [Header("Security / Mechanics")]
    public float baseEscapeChance = 0.20f;
}