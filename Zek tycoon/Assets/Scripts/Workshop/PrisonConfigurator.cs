using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Застосовує налаштування в'язниці до сцени: вигляд — з PrisonDataSO,
/// економіку (множники доходу та цін, шанс втечі) — з GameBalance за назвою сцени.
/// </summary>
[DefaultExecutionOrder(-50)]
public class PrisonConfigurator : MonoBehaviour
{
    /// <summary>Дані поточної в'язниці (null на карті).</summary>
    public static PrisonDataSO Current { get; private set; }

    /// <summary>Економіка поточної в'язниці (null на карті).</summary>
    public static PrisonBalance CurrentBalance { get; private set; }

    /// <summary>Множник цін поточної в'язниці. 1 — якщо в'язниці немає.</summary>
    public static float CostMultiplier => CurrentBalance != null && CurrentBalance.costMultiplier > 0 ? CurrentBalance.costMultiplier : 1f;

    [Header("Active Configuration")]
    [SerializeField] private PrisonDataSO currentPrisonData;

    [Header("References to All Workshops")]
    [Tooltip("Перетягніть сюди воркшопи зі сцени або залиште пустим, щоб скрипт знайшов їх сам")]
    [SerializeField] private Workshop[] workshops;

    /// <summary>Дані в'язниці цієї сцени (доступні ще до Awake — WorkshopManager бере звідси розташування цехів).</summary>
    public PrisonDataSO Data => currentPrisonData;

    private void Awake()
    {
        Current = currentPrisonData;
        CurrentBalance = GameBalance.Default.GetPrison(SceneManager.GetActiveScene().name);

        // Завжди шукаємо самі: частину цехів WorkshopManager створює під час запуску, у списку з інспектора їх немає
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
        }
    }

    private void Start()
    {
        // У Start, бо EconomyManager може ще не існувати під час нашого Awake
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
