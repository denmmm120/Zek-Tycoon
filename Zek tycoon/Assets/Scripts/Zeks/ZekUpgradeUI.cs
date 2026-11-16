using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ZekUpgradeUI : MonoBehaviour
{
    public static ZekUpgradeUI Instance { get; private set; }

    /// <summary>База рівнів зеків поточної сцени (потрібна для відновлення збереження).</summary>
    public static ZekLevelsData Database => Instance != null ? Instance.database : null;

    /// <summary>Чи відкрита зараз панель покращення зека.</summary>
    public static bool IsOpen =>
        Instance != null && Instance.panelUpgradePrisoners != null && Instance.panelUpgradePrisoners.activeInHierarchy;

    [Header("Головний об'єкт панелі")]
    public GameObject panelUpgradePrisoners;

    [Header("UI Тексти")]
    public TextMeshProUGUI textLevel;
    public TextMeshProUGUI textName;
    public TextMeshProUGUI textInfo;
    public TextMeshProUGUI textCost;
    [SerializeField] private Image zekIcon;
    [SerializeField] private Button upgradeButton;

    [Header("База даних")]
    public ZekLevelsData database;

    [Tooltip("Стрілки перемикання цехів — ховаються, поки відкрита панель")]
    [SerializeField] private GameObject[] arrows;

    private ZekWorker selectedZek;

    private void Awake()
    {
        Instance = this;
        if (panelUpgradePrisoners != null) panelUpgradePrisoners.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += UpdateUI;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= UpdateUI;


    public void OpenPanel(ZekWorker zek)
    {
        if (zek == null || database == null || database.MaxLevel == 0)
        {
            Debug.LogWarning("[ZekUpgradeUI] Не задано базу рівнів зеків");
            return;
        }

        selectedZek = zek;
        UpdateUI();
        if (panelUpgradePrisoners != null) panelUpgradePrisoners.SetActive(true);
        SetArrowsActive(false);
    }

    public void ClosePanel()
    {
        if (panelUpgradePrisoners != null) panelUpgradePrisoners.SetActive(false);
        SetArrowsActive(true);
        selectedZek = null;
    }

    private double GetUpgradeCost()
    {
        return database.levels[selectedZek.level].upgradeCost * PrisonConfigurator.CostMultiplier;
    }

    public void BuyUpgrade()
    {
        if (selectedZek == null || database == null || selectedZek.level >= database.MaxLevel) return;

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(GetUpgradeCost()))
        {
            selectedZek.SetLevel(selectedZek.level + 1, database);
            UpdateUI();
            if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        }
        else
        {
            Debug.Log("Недостатньо грошей для прокачки!");
        }
    }

    private void UpdateUI()
    {
        if (selectedZek == null || database == null || database.MaxLevel == 0) return;

        int currentIndex = Mathf.Clamp(selectedZek.level - 1, 0, database.MaxLevel - 1);
        var currentStats = database.levels[currentIndex];

        if (textLevel != null) textLevel.text = LocalizationManager.Get("zek_level", selectedZek.level);
        if (textName != null) textName.text = currentStats.levelName;
        if (zekIcon != null && currentStats.icon != null) zekIcon.sprite = currentStats.icon;

        if (textInfo != null)
        {
            textInfo.text = LocalizationManager.Get("zek_info",
                currentStats.moveSpeed, currentStats.woodCapacity, currentStats.chopDuration);
        }

        bool canUpgrade = selectedZek.level < database.MaxLevel;
        if (textCost != null)
            textCost.text = canUpgrade
                ? LocalizationManager.Get("zek_cost", NumberFormatter.Format(GetUpgradeCost()))
                : LocalizationManager.Get("ui_max");
        if (upgradeButton != null) upgradeButton.interactable = canUpgrade;
    }

    private void SetArrowsActive(bool active)
    {
        if (arrows == null) return;
        foreach (var a in arrows) if (a != null) a.SetActive(active);
    }
}
