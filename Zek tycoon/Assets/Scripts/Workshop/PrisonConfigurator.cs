using UnityEngine;

/// <summary>Застосовує налаштування в'язниці (PrisonDataSO) до сцени: фон цехів, множники доходу та цін, шанс втечі.</summary>
[DefaultExecutionOrder(-50)]
public class PrisonConfigurator : MonoBehaviour
{
    /// <summary>Дані поточної в'язниці (null на карті).</summary>
    public static PrisonDataSO Current { get; private set; }

    /// <summary>Множник цін поточної в'язниці. 1 — якщо в'язниці немає.</summary>
    public static float CostMultiplier => Current != null && Current.upgradeCostMultiplier > 0 ? Current.upgradeCostMultiplier : 1f;

    [Header("Active Configuration")]
    [SerializeField] private PrisonDataSO currentPrisonData;

    [Header("References to All Workshops")]
    [Tooltip("Перетягніть сюди воркшопи зі сцени або залиште пустим, щоб скрипт знайшов їх сам")]
    [SerializeField] private Workshop[] workshops;

    /// <summary>Дані в'язниці цієї сцени (доступні ще до Awake — WorkshopManager бере звідси список цехів).</summary>
    public PrisonDataSO Data => currentPrisonData;

    private void Awake()
    {
        Current = currentPrisonData;

        // Завжди шукаємо самі: частину цехів WorkshopManager створює під час запуску, у списку з інспектора їх немає
        workshops = FindObjectsByType<Workshop>(FindObjectsInactive.Exclude);

        if (currentPrisonData == null)
        {
            Debug.LogWarning("[PrisonConfigurator] PrisonDataSO не призначено!");
            return;
        }

        foreach (var workshop in workshops)
        {
            if (workshop == null) continue;

            workshop.BaseEscapeChance = Mathf.Clamp01(currentPrisonData.baseEscapeChance);

            SpriteRenderer bg = workshop.BackgroundRenderer;
            if (bg != null && currentPrisonData.backgroundSprite != null)
            {
                bg.sprite = currentPrisonData.backgroundSprite;
                bg.color = currentPrisonData.themeColor;
            }
        }
    }

    private void Start()
    {
        // У Start, бо EconomyManager може ще не існувати під час нашого Awake
        if (EconomyManager.Instance != null && currentPrisonData != null)
            EconomyManager.Instance.SetIncomeMultiplier(currentPrisonData.incomeMultiplier);
    }

    private void OnDestroy()
    {
        if (Current == currentPrisonData) Current = null;
        if (EconomyManager.Instance != null) EconomyManager.Instance.SetIncomeMultiplier(1f);
    }
}
