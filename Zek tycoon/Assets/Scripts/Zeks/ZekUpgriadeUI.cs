using UnityEngine;
using TMPro; // Потрібно для TextMeshPro
using UnityEngine.UI; // Потрібно, якщо захочете змінювати ImageIcon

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
        // Ховаємо панель при старті гри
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

        // Списуємо гроші
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(cost))
        {
            selectedZek.level++; 
            ApplyStats(selectedZek);
            UpdateUI(); // Одразу оновлюємо тексти на екрані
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

        // 1. Оновлюємо рівень та ім'я
        if (textLevel != null) textLevel.text = "Рівень: " + selectedZek.level;
        if (textName != null) textName.text = currentStats.levelName; // Беремо ім'я рівня з бази даних

        // 2. Формуємо інформацію про характеристики зека
        if (textInfo != null)
        {
            textInfo.text = $"Швидкість: {currentStats.moveSpeed}\n" +
                            $"Місткість: {currentStats.woodCapacity} дров\n" +
                            $"Час рубки: {currentStats.chopDuration} сек";
        }

        // 3. Оновлюємо ціну апгрейду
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