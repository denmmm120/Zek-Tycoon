using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [Header("Starting Values")]
    [SerializeField] private double startingMoney = 5;
    [SerializeField] private int startingGems = 10;
    [SerializeField] private int startingPrisoners = 1;

    [Header("UI")]
    [SerializeField] public TextMeshProUGUI tMoney;
    [SerializeField] public TextMeshProUGUI tGems;
    [SerializeField] public TextMeshProUGUI tPrisoners;
    [SerializeField] private float uiRefreshInterval = 0.1f;

    public double money { get; private set; }
    public int gems { get; private set; }
    public int totalPrisoners { get; private set; }

    /// <summary>Множник доходу поточної в'язниці (з PrisonDataSO).</summary>
    public float IncomeMultiplier { get; private set; } = 1.0f;

    /// <summary>
    /// Дохід за секунду від в'язниць, у яких гравця зараз немає.
    /// У поточній в'язниці гроші дають лише самі зеки, коли приносять дрова на склад.
    /// </summary>
    public double AwayIncomePerSecond { get; private set; }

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

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Instance == this) RecalculateAwayIncome();
    }

    private void Start()
    {
        InitializeEconomy();
    }

    /// <summary>
    /// Рахує, скільки монет за секунду заробляють зеки в інших в'язницях.
    /// Дохід кожного зека (місткість, швидкість, час рубки, шанс втечі) рахується в ZekWorker.EstimateIncomePerSecond
    /// і зберігається разом із в'язницею, коли гравець виходить із неї. Самі працюють лише цехи з охоронцем.
    /// </summary>
    public void RecalculateAwayIncome()
    {
        AwayIncomePerSecond = 0;
        if (SaveSystem.Instance == null || SaveSystem.Instance.Data == null) return;

        string currentScene = SceneManager.GetActiveScene().name;
        foreach (var prison in SaveSystem.Instance.Data.prisons)
        {
            if (prison != null && prison.sceneName != currentScene)
                AwayIncomePerSecond += prison.automatedIncomePerSecond;
        }
    }

    private void Update()
    {
        if (AwayIncomePerSecond > 0)
        {
            AddMoney(AwayIncomePerSecond * Time.deltaTime);
        }

        // Оновлюємо текст не щокадру, а кілька разів на секунду — менше сміття для GC на телефоні
        uiTimer += Time.unscaledDeltaTime;
        if (uiTimer >= uiRefreshInterval)
        {
            uiTimer = 0f;
            RefreshUI();
        }
    }

    private void RefreshUI()
    {
        if (tMoney != null) tMoney.text = NumberFormatter.Format(money);
        if (tGems != null) tGems.text = NumberFormatter.Format(gems);
        if (tPrisoners != null) tPrisoners.text = NumberFormatter.Format(totalPrisoners);
    }

    public void SetIncomeMultiplier(float multiplier)
    {
        IncomeMultiplier = multiplier > 0 ? multiplier : 1f;
    }

    /// <summary>Офлайн-дохід за секунду: цехи з охоронцями в усіх в'язницях.</summary>
    public double GetOfflineIncomePerSecond()
    {
        return SaveSystem.Instance != null ? SaveSystem.Instance.Data.GetTotalAutomatedIncome() : 0;
    }

    public void InitializeEconomy()
    {
        money = startingMoney;
        gems = startingGems;
        totalPrisoners = startingPrisoners;

        SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.LoadGame() : null;
        if (data != null && !string.IsNullOrEmpty(data.lastExitTime))
        {
            money = data.money;
            gems = data.gems;
            totalPrisoners = data.totalPrisoners;
        }

        RecalculateAwayIncome();
        OnBalanceChanged?.Invoke();
        RefreshUI();
    }

    // Дрібні зміни (дохід з інших в'язниць, продаж дров) — збережуться автозбереженням.
    private void MarkDirty()
    {
        if (SaveSystem.Instance != null) SaveSystem.Instance.MarkDirty();
    }

    // Покупки — зберігаємо одразу, щоб не втратити витрачене.
    private void SaveNow()
    {
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
    }

    public void AddMoney(double amount)
    {
        if (amount <= 0) return;

        money += amount;
        OnBalanceChanged?.Invoke();
        MarkDirty();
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
