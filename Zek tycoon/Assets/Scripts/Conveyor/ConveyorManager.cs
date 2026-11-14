using System;
using UnityEngine;
using TMPro;

/// <summary>Купівля нових конвеєрів (з зеком) у цеху.</summary>
public class ConveyorManager : MonoBehaviour
{
    public static ConveyorManager Instance { get; private set; }

    [Header("Економіка")]
    [Tooltip("Ціна першого конвеєра. Кожен наступний дорожчий у priceGrowth разів.")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("currentPrice")]
    private double basePrice = 50.0;
    [SerializeField] private double priceGrowth = 1.5;
    public TextMeshProUGUI priceText;

    [Header("Кнопка розблокування")]
    public GameObject buyButton;

    [Header("Налаштування Спавну")]
    public GameObject conveyorPrefab;
    public Transform lastConveyor;
    public float verticalOffset = 1.8f;

    [Header("Батьківський об'єкт (цех)")]
    public Transform parentWorkshop;

    public int BoughtCount { get; private set; }
    public double CurrentPrice => basePrice * Math.Pow(priceGrowth, BoughtCount) * PrisonConfigurator.CostMultiplier;

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        else Destroy(this);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += UpdateUI;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= UpdateUI;

    private void Start()
    {
        UpdateUI();
    }

    public void BuyNextConveyor()
    {
        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendMoney(CurrentPrice))
        {
            Debug.Log("Недостатньо грошей для покупки!");
            return;
        }

        SpawnConveyor();
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
    }

    /// <summary>Відновлює куплені конвеєри зі збереження (без оплати).</summary>
    public void RestoreBought(int count)
    {
        for (int i = BoughtCount; i < count; i++) SpawnConveyor();
    }

    private void SpawnConveyor()
    {
        if (conveyorPrefab == null || lastConveyor == null)
        {
            Debug.LogError("[ConveyorManager] Не задано conveyorPrefab або lastConveyor");
            return;
        }

        Vector3 lastPos = lastConveyor.position;
        Vector3 newPos = new Vector3(lastPos.x, lastPos.y - verticalOffset, lastPos.z);
        GameObject newConveyor = Instantiate(conveyorPrefab, newPos, Quaternion.identity, parentWorkshop);
        lastConveyor = newConveyor.transform;
        BoughtCount++;

        Workshop workshop = parentWorkshop != null ? parentWorkshop.GetComponentInParent<Workshop>() : null;
        Conveyor conveyor = newConveyor.GetComponent<Conveyor>();
        if (workshop != null && conveyor != null) workshop.RegisterConveyor(conveyor);
        LocalizationManager.Localize(newConveyor); // напис на кнопці нового конвеєра

        if (buyButton != null)
        {
            Vector3 p = buyButton.transform.position;
            buyButton.transform.position = new Vector3(p.x, p.y - verticalOffset, p.z);
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (priceText != null)
            priceText.text = LocalizationManager.Get("ui_unlock_conveyor", NumberFormatter.Format(CurrentPrice));
    }
}
