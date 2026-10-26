using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class OfflineEarningsManager : MonoBehaviour
{
    public static OfflineEarningsManager Instance { get; private set; }
    private const string LAST_EXIT_KEY = "LastExitTime";

    [Header("Settings")]
    [SerializeField] private float maxOfflineHours = 2f;
    [SerializeField] private float offlineEarningsMultiplier = 0.5f;
    [SerializeField] private int doubleWithGemsCost = 10;

    [Header("UI")]
    [SerializeField] private GameObject panelObject;
    [SerializeField] private TextMeshProUGUI earningsAmountText;
    [SerializeField] private TextMeshProUGUI welcomeText;
    [SerializeField] private Button doubleAdButton;
    [SerializeField] private Button collectButton;
    [SerializeField] private Button doubleGemsButton;
    private double calculatedEarnings;
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (panelObject != null) panelObject.SetActive(false);

        if (collectButton != null) collectButton.onClick.AddListener(OnCollectNormal);
        if (doubleAdButton != null) doubleAdButton.onClick.AddListener(OnDoubleWithAd);
        if (doubleGemsButton != null) doubleGemsButton.onClick.AddListener(OnDoubleWithGems);
    }

    private void Start()
    {
        Invoke(nameof(CalculateOfflineEarnings), 0.2f);
    }

    private void CalculateOfflineEarnings()
    {
        if (!PlayerPrefs.HasKey(LAST_EXIT_KEY)) return;

        string savedTimeString = PlayerPrefs.GetString(LAST_EXIT_KEY);
        if (DateTime.TryParse(savedTimeString, out DateTime lastExitTime))
        {
            TimeSpan timePassed = DateTime.UtcNow - lastExitTime;
            double totalSecondsPassed = timePassed.TotalSeconds;

            double maxSeconds = maxOfflineHours * 3600;
            if (totalSecondsPassed > maxSeconds)
            {
                totalSecondsPassed = maxSeconds;
            }

            if (totalSecondsPassed >= 10)
            {
                if (EconomyManager.Instance != null && EconomyManager.Instance.TotalIncomePerSecond > 0)
                {
                    double earnedMoney = totalSecondsPassed * EconomyManager.Instance.TotalIncomePerSecond * offlineEarningsMultiplier;

                    if (earnedMoney > 0)
                    {
                        Show(earnedMoney, timePassed);
                    }
                }
            }
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveExitTime();
    }

    private void OnApplicationQuit()
    {
        SaveExitTime();
    }

    private void SaveExitTime()
    {
        PlayerPrefs.SetString(LAST_EXIT_KEY, DateTime.UtcNow.ToString("o"));
        PlayerPrefs.Save();
    }
    public void Show(double earnings, TimeSpan timeAway)
    {
        calculatedEarnings = earnings;
        if (panelObject != null) panelObject.SetActive(true);

        welcomeText.text = $"Welcome back!\nYou were offline: {timeAway.Hours}h {timeAway.Minutes}m";
        earningsAmountText.text = $"${FormatNumber(calculatedEarnings)}";
    }

    private void OnCollectNormal()
    {
        EconomyManager.Instance.AddMoney(calculatedEarnings);
        ClosePanel();
    }

    private void OnDoubleWithAd()
    {
        ShowRewardedAd(() =>
        {
            EconomyManager.Instance.AddMoney(calculatedEarnings * 2);
            ClosePanel();
        });
    }

    private void OnDoubleWithGems()
    {
        if (EconomyManager.Instance.TrySpendGems(doubleWithGemsCost))
        {
            EconomyManager.Instance.AddMoney(calculatedEarnings * 2);
            ClosePanel();
        }
        else
        {
            Debug.Log("Not Enough!");
        }
    }

    private void ClosePanel()
    {
        if (panelObject != null) panelObject.SetActive(false);
    }

    private void ShowRewardedAd(Action onSuccess)
    {

    }

    private string FormatNumber(double number)
    {
        if (number >= 1_000_000) return (number / 1_000_000D).ToString("0.##") + "M";
        if (number >= 1_000) return (number / 1_000D).ToString("0.##") + "K";
        return number.ToString("0");
    }
}