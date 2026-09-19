using System;
using UnityEngine;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [Header("Starting Values")]
    [SerializeField] private double startingMoney = 500.0;
    [SerializeField] private int startingGems = 10;
    [SerializeField] private int startingInmates = 1;
    public double Money { get; private set; }
    public int Gems { get; private set; }
    public int TotalInmates { get; private set; }
    public event Action OnBalanceChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializeEconomy();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeEconomy()
    {
        Money = startingMoney;
        Gems = startingGems;
        TotalInmates = startingInmates;
    }
    public void AddMoney(double amount)
    {
        if (amount <= 0) return;

        Money += amount;
        OnBalanceChanged?.Invoke();
    }
    public bool TrySpendMoney(double amount)
    {
        if (amount <= 0) return true;

        if (Money >= amount)
        {
            Money -= amount;
            OnBalanceChanged?.Invoke();
            return true;
        }

        return false;
    }
    public void AddGems(int amount)
    {
        if (amount <= 0) return;

        Gems += amount;
        OnBalanceChanged?.Invoke();
    }
    public bool TrySpendGems(int amount)
    {
        if (amount <= 0) return true;

        if (Gems >= amount)
        {
            Gems -= amount;
            OnBalanceChanged?.Invoke();
            return true;
        }

        return false;
    }
    public void AddInmates(int count = 1)
    {
        TotalInmates += count;
        OnBalanceChanged?.Invoke();
    }
    public void RemoveInmates(int count = 1)
    {
        TotalInmates = Mathf.Max(0, TotalInmates - count);
        OnBalanceChanged?.Invoke();
    }
    public void SetTotalInmates(int count)
    {
        TotalInmates = count;
        OnBalanceChanged?.Invoke();
    }
}