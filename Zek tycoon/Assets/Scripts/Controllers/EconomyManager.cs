using System;
using UnityEngine;
using TMPro;

/// <summary>
/// Гаманець гравця: гроші, кристали і кількість зеків. Синглтон (Instance), живе між сценами (сцена Boot).
/// - Усі покупки йдуть через TrySpendMoney / TrySpendGems, усі нагороди — через AddMoney / AddGems.
/// - Рахує множники доходу: PassiveIncomeMultiplier (в'язниця × престиж × магазин престижу × «Дохід x2»)
///   і LiveIncomeMultiplier (те саме × бусти × подія «Термінове замовлення»).
/// - Значення беруться зі збереження (SaveSystem), стартові — з GameBalance.
/// - Оновлює тексти грошей / кристалів / зеків на верхній панелі.
/// </summary>
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [Header("Starting Values")]
    [SerializeField] private int startingPrisoners = 1;

    [Header("UI")]
    [SerializeField] public TextMeshProUGUI tMoney;
    [SerializeField] public TextMeshProUGUI tGems;
    [SerializeField] public TextMeshProUGUI tPrisoners;
    [SerializeField] private float uiRefreshInterval = 0.1f;

    public double money { get; private set; }
    public int gems { get; private set; }
    public int totalPrisoners { get; private set; }
    public float IncomeMultiplier { get; private set; } = 1.0f;
    public double PassiveIncomeMultiplier =>
        IncomeMultiplier * Prestige.Multiplier * PrestigeShop.IncomeMultiplier * Monetization.PermanentIncomeMultiplier *
        PromoMode.IncomeMultiplier;
    public double LiveIncomeMultiplier => PassiveIncomeMultiplier * Boosts.GetMultiplier(BoostType.Income) * RandomEvents.IncomeMultiplier;

    public event Action OnBalanceChanged;

    private float uiTimer;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        InitializeEconomy();
    }

    private void Update()
    {
        uiTimer += Time.unscaledDeltaTime;
        if (uiTimer >= uiRefreshInterval)
        {
            uiTimer = 0f;
            RefreshUI();
        }
    }

    private void RecountPrisoners()
    {
        if (SaveSystem.Instance == null || SaveSystem.Instance.Data == null) return;

        int total = 0;
        string currentScene = null;
        if (WorkshopManager.Instance != null)
        {
            currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            total += WorkshopManager.Instance.CountPrisoners();
        }

        foreach (var prison in SaveSystem.Instance.Data.prisons)
        {
            if (prison == null || prison.workshops == null || prison.sceneName == currentScene) continue;
            foreach (var workshop in prison.workshops)
                if (workshop != null && workshop.isUnlocked && workshop.conveyors != null) total += workshop.conveyors.Count;
        }

        totalPrisoners = total;
    }

    private void RefreshUI()
    {
        RecountPrisoners();
        if (tMoney != null) tMoney.text = NumberFormatter.Format(money);
        if (tGems != null) tGems.text = NumberFormatter.Format(gems);
        if (tPrisoners != null) tPrisoners.text = NumberFormatter.Format(totalPrisoners);
    }

    public void SetIncomeMultiplier(float multiplier)
    {
        IncomeMultiplier = multiplier > 0 ? multiplier : 1f;
    }

    public void InitializeEconomy()
    {
        money = GameBalance.Default.startingMoney;
        gems = GameBalance.Default.startingGems;
        totalPrisoners = startingPrisoners;

        SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.LoadGame() : null;
        if (data != null && !string.IsNullOrEmpty(data.lastExitTime))
        {
            money = data.money;
            gems = data.gems;
            totalPrisoners = data.totalPrisoners;
        }

        OnBalanceChanged?.Invoke();
        RefreshUI();
    }

    private void MarkDirty()
    {
        if (SaveSystem.Instance != null) SaveSystem.Instance.MarkDirty();
    }

    private void SaveNow()
    {
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
    }

    public void AddMoney(double amount)
    {
        if (amount <= 0) return;

        money += amount;
        Prestige.AddEarned(amount);
        MetaProgress.Add(StatId.MoneyEarned, amount);
        OnBalanceChanged?.Invoke();
        MarkDirty();
    }

    public void ResetMoneyForPrestige()
    {
        money = GameBalance.Default.startingMoney + PrestigeShop.StartMoney;
        OnBalanceChanged?.Invoke();
        RefreshUI();
    }

    public bool TrySpendMoney(double amount)
    {
        if (amount <= 0) return true;
        if (money < amount) return false;

        money -= amount;
        OnBalanceChanged?.Invoke();
        RefreshUI();
        SaveNow();
        return true;
    }

    public void AddGems(int amount)
    {
        if (amount <= 0) return;

        gems += amount;
        OnBalanceChanged?.Invoke();
        SaveNow();
    }

    public bool TrySpendGems(int amount)
    {
        if (amount <= 0) return true;
        if (gems < amount) return false;

        gems -= amount;
        OnBalanceChanged?.Invoke();
        RefreshUI();
        SaveNow();
        return true;
    }

    public void AddInmates(int count = 1)
    {
        totalPrisoners += count;
        OnBalanceChanged?.Invoke();
        SaveNow();
    }

    public void RemoveInmates(int count = 1)
    {
        totalPrisoners = Mathf.Max(0, totalPrisoners - count);
        OnBalanceChanged?.Invoke();
        SaveNow();
    }
}
