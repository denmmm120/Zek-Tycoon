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

    [Header("Workshops")]
    [Tooltip("Ціни цехів цієї в'язниці (без множника цін). Скільки тут чисел — стільки цехів буде у в'язниці: " +
             "у сцені достатньо одного цеху, решта створюються з нього під час запуску.")]
    public double[] workshopCosts = { 500, 1000, 5000, 50000 };
    [Tooltip("Відстань між сусідніми цехами по горизонталі")]
    public float workshopSpacing = 7.5f;

    [Header("Security / Mechanics")]
    public float baseEscapeChance = 0.20f;
}