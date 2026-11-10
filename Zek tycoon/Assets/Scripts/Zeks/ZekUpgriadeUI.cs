using UnityEngine;
using TMPro; 
using UnityEngine.UI;

public class ZekUpgradeUI : MonoBehaviour
{
    public static ZekUpgradeUI Instance;

    [Header("Головний об'єкт панелі")]
    public GameObject panelUpgradePrisoners; 

    [Header("UI Тексти")]
    public TextMeshProUGUI textLevel;
    public TextMeshProUGUI textName;
    public TextMeshProUGUI textInfo;
    public TextMeshProUGUI textCost;

    [Header("База даних")]
    public ZekLevelsData database;

    [SerializeField] private GameObject[] arrows;

    private ZekWorker selectedZek;
    private int maxLevel;

    private void Awake()
    {
        Instance = this;
        if (panelUpgradePrisoners != null) panelUpgradePrisoners.SetActive(false);
        
        if (database != null) maxLevel = database.levels.Length;
    }

    public void OpenPanel(ZekWorker zek)
    {
        selectedZek = zek;
        UpdateUI();
        panelUpgradePrisoners.SetActive(true);
    }

    public void ClosePanel()
    {
        panelUpgradePrisoners.SetActive(false);
    }

    public void BuyUpgrade()
    {
        if (selectedZek == null || selectedZek.level >= maxLevel || database == null) return;

        double cost = database.levels[selectedZek.level].upgradeCost;

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(cost))
        {
            selectedZek.level++; 
            ApplyStats(selectedZek);
            UpdateUI(); 
        }
        else
        {
            Debug.Log("Недостатньо грошей для прокачки!");
        }
    }

    private void ApplyStats(ZekWorker zek)
    {
        int index = zek.level - 1;
        var stats = database.levels[index];

        zek.moveSpeed = stats.moveSpeed;
        zek.woodCapacity = stats.woodCapacity;
        zek.chopDuration = stats.chopDuration;
    }

    private void UpdateUI()
    {
        int currentIndex = selectedZek.level - 1;
        var currentStats = database.levels[currentIndex];

        if (textLevel != null) textLevel.text = "Рівень: " + selectedZek.level;
        if (textName != null) textName.text = currentStats.levelName;

        if (textInfo != null)
        {
            textInfo.text = $"Швидкість: {currentStats.moveSpeed}\n" +
                            $"Місткість: {currentStats.woodCapacity} дров\n" +
                            $"Час рубки: {currentStats.chopDuration} сек";
        }

        if (selectedZek.level < maxLevel)
        {
            if (textCost != null) textCost.text = "Ціна: " + database.levels[selectedZek.level].upgradeCost.ToString("0") + "$";
        }
        else
        {
            if (textCost != null) textCost.text = "МАКСИМУМ";
        }
    }
}