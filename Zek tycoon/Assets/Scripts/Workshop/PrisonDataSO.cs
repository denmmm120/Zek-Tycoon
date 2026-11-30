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

    [Header("Layout")]
    [Tooltip("Відстань між сусідніми цехами по горизонталі")]
    public float workshopSpacing = 7.5f;
}
