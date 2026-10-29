using System;
using UnityEngine;
using TMPro;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [Header("Starting Values")]
    [SerializeField] private double startingMoney = 5;
    [SerializeField] private int startingGems = 10;
    [SerializeField] private int startingPrisoners = 1;
    [SerializeField] public TextMeshProUGUI tMoney;
    [SerializeField] public TextMeshProUGUI tGems;
    [SerializeField] public TextMeshProUGUI tPrisoners;

    public double money { get; private set; }
    public int gems { get; private set; }
    public int totalPrisoners { get; private set; }

    public double TotalIncomePerSecond { get; private set; } = 0;

    public event Action OnBalanceChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeEconomy();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (TotalIncomePerSecond > 0)
        {
            AddMoney(TotalIncomePerSecond * Time.deltaTime);
        }

        if (tMoney != null) tMoney.text = FormatNumber(money);
        if (tGems != null) tGems.text = FormatNumber(gems);
        if (tPrisoners != null) tPrisoners.text = FormatNumber(totalPrisoners);
    }

    public void RecalculateTotalIncome(double newTotalIncomePerSecond)
    {
        TotalIncomePerSecond = newTotalIncomePerSecond;
    }

    private void InitializeEconomy()
    {
        money = startingMoney;
        gems = startingGems;
        totalPrisoners = startingPrisoners;
    }

    public void AddMoney(double amount)
    {
        if (amount <= 0) return;

        money += amount;
        OnBalanceChanged?.Invoke();
    }

    public void SetMoney(double newMoney)
    {
        money = newMoney;
    }

    public bool TrySpendMoney(double amount)
    {
        if (amount <= 0) return true;

        if (money >= amount)
        {
            money -= amount;
            OnBalanceChanged?.Invoke();
            return true;
        }

        return false;
    }

    public void AddGems(int amount)
    {
        if (amount <= 0) return;

        gems += amount;
        OnBalanceChanged?.Invoke();
    }

    public bool TrySpendGems(int amount)
    {
        if (amount <= 0) return true;

        if (gems >= amount)
        {
            gems -= amount;
            OnBalanceChanged?.Invoke();
            return true;
        }

        return false;
    }

    public void AddInmates(int count = 1)
    {
        totalPrisoners += count;
        OnBalanceChanged?.Invoke();
    }

    public void RemoveInmates(int count = 1)
    {
        totalPrisoners = Mathf.Max(0, totalPrisoners - count);
        OnBalanceChanged?.Invoke();
    }

    private string FormatNumber(double number)
    {
        if (number >= 1_000_000_000) return (number / 1_000_000_000D).ToString("0.##") + "B";
        if (number >= 1_000_000) return (number / 1_000_000D).ToString("0.##") + "M";
        if (number >= 1_000) return (number / 1_000D).ToString("0.##") + "K";
        return number.ToString("0");
    }
}