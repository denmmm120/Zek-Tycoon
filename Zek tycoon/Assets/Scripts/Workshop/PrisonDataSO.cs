using UnityEngine;

/// <summary>
/// Вигляд в'язниці. Економіка в'язниці (множники доходу й цін, ціни цехів, шанс втечі)
/// лежить у GameBalance → Prisons, за назвою сцени.
/// </summary>
[CreateAssetMenu(fileName = "NewPrisonData", menuName = "Prison/Prison Data")]
public class PrisonDataSO : ScriptableObject
{
    [Header("General Info")]
    public string prisonName;
    [TextArea] public string description;

    [Header("Visual Configurations")]
    public Sprite backgroundSprite;
    public Color themeColor = Color.white;

    [Header("Layout")]
    [Tooltip("Відстань між сусідніми цехами по горизонталі")]
    public float workshopSpacing = 7.5f;
}
