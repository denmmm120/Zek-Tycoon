using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-50)]
public class PrisonConfigurator : MonoBehaviour
{
    public static PrisonDataSO Current { get; private set; }

    public static PrisonBalance CurrentBalance { get; private set; }

    public static float CostMultiplier => CurrentBalance != null && CurrentBalance.costMultiplier > 0 ? CurrentBalance.costMultiplier : 1f;

    [Header("Active Configuration")]
    [SerializeField] private PrisonDataSO currentPrisonData;

    [Header("References to All Workshops")]
    [Tooltip("Перетягніть сюди воркшопи зі сцени або залиште пустим, щоб скрипт знайшов їх сам")]
    [SerializeField] private Workshop[] workshops;

    public PrisonDataSO Data => currentPrisonData;

    private void Awake()
    {
        Current = currentPrisonData;
        CurrentBalance = GameBalance.Default.GetPrison(SceneManager.GetActiveScene().name);

        workshops = FindObjectsByType<Workshop>(FindObjectsInactive.Exclude);

        foreach (var workshop in workshops)
        {
            if (workshop == null) continue;

            workshop.BaseEscapeChance = Mathf.Clamp01(CurrentBalance.baseEscapeChance);

            SpriteRenderer bg = workshop.BackgroundRenderer;
            if (bg != null && currentPrisonData != null && currentPrisonData.backgroundSprite != null)
            {
                bg.sprite = currentPrisonData.backgroundSprite;
                bg.color = currentPrisonData.themeColor;
            }

            SpriteRenderer tower = workshop.TowerRenderer;
            if (tower != null && currentPrisonData != null && currentPrisonData.towerSprite != null)
                tower.sprite = currentPrisonData.towerSprite;
        }
    }

    private void Start()
    {
        if (EconomyManager.Instance != null && CurrentBalance != null)
            EconomyManager.Instance.SetIncomeMultiplier(CurrentBalance.incomeMultiplier);
    }

    private void OnDestroy()
    {
        if (Current == currentPrisonData) Current = null;
        CurrentBalance = null;
        if (EconomyManager.Instance != null) EconomyManager.Instance.SetIncomeMultiplier(1f);
    }
}
