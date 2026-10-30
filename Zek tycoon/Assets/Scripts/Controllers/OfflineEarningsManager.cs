using System;
using System.Collections;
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

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(0.6f);

        CalculateOfflineEarnings();
    }

    private void CalculateOfflineEarnings()
    {
        if (!PlayerPrefs.HasKey(LAST_EXIT_KEY))
        {
            Debug.Log("[OfflineEarnings] Ключ LastExitTime відсутній.");
            return;
        }

        string savedTicksString = PlayerPrefs.GetString(LAST_EXIT_KEY);
        
        if (long.TryParse(savedTicksString, out long savedTicks))
        {
            DateTime lastExitTime = new DateTime(savedTicks, DateTimeKind.Utc);
            
            TimeSpan timePassed = DateTime.UtcNow - lastExitTime;
            double totalSecondsPassed = timePassed.TotalSeconds;

            Debug.Log($"[OfflineEarnings] Пройшло секунд: {totalSecondsPassed} | Дохід за сек: {EconomyManager.Instance.TotalIncomePerSecond}");

            // Захист від від'ємного часу (якщо щось пішло не так)
            if (totalSecondsPassed < 0)
            {
                Debug.LogWarning("[OfflineEarnings] Час у майбутньому, скидаємо.");
                ClearExitTime();
                return;
            }

            double maxSeconds = maxOfflineHours * 3600;
            if (totalSecondsPassed > maxSeconds)
            {
                totalSecondsPassed = maxSeconds;
            }

            // Зменшіть поки до 2-5 секунд для зручності тестування
            if (totalSecondsPassed >= 2)
            {
                if (EconomyManager.Instance != null && EconomyManager.Instance.TotalIncomePerSecond > 0)
                {
                    double earnedMoney = totalSecondsPassed * EconomyManager.Instance.TotalIncomePerSecond * offlineEarningsMultiplier;

                    if (earnedMoney > 0)
                    {
                        Debug.Log($"[OfflineEarnings] УСПІХ! Нараховуємо офлайн гроші: {earnedMoney}");
                        Show(earnedMoney, timePassed);
                    }
                }
                else
                {
                    Debug.Log("[OfflineEarnings] TotalIncomePerSecond <= 0");
                }
            }
            else
            {
                Debug.Log("[OfflineEarnings] Пройшло занадто мало часу (< 2 секунд).");
            }
        }
        else
        {
            Debug.Log("[OfflineEarnings] Помилка зчитування тіків, очищаємо ключ.");
            ClearExitTime();
        }
}

private void SaveExitTime()
{
    // Зберігаємо поточний UTC час у вигляді числа (Ticks) як рядок
    string currentTicks = DateTime.UtcNow.Ticks.ToString();
    PlayerPrefs.SetString(LAST_EXIT_KEY, currentTicks);
    PlayerPrefs.Save();
    Debug.Log("[OfflineEarnings] Час виходу (Ticks) збережено: " + currentTicks);
}

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveExitTime();
    }

    private void OnApplicationQuit()
    {
        SaveExitTime();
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
        ClearExitTime();
        ClosePanel();
    }

    private void OnDoubleWithAd()
    {
        ShowRewardedAd(() =>
        {
            EconomyManager.Instance.AddMoney(calculatedEarnings * 2);
            ClearExitTime();
            ClosePanel();
        });
    }

    private void OnDoubleWithGems()
    {
        if (EconomyManager.Instance.TrySpendGems(doubleWithGemsCost))
        {
            EconomyManager.Instance.AddMoney(calculatedEarnings * 2);
            ClearExitTime();
            ClosePanel();
        }
        else
        {
            Debug.Log("Not Enough Gems!");
        }
    }

    private void ClearExitTime()
    {
        PlayerPrefs.DeleteKey(LAST_EXIT_KEY);
        PlayerPrefs.Save();
    }

    private void ClosePanel()
    {
        if (panelObject != null) panelObject.SetActive(false);
    }

    private void ShowRewardedAd(Action onSuccess)
    {
        onSuccess?.Invoke();
    }

    private string FormatNumber(double number)
    {
        if (number >= 1_000_000) return (number / 1_000_000D).ToString("0.##") + "M";
        if (number >= 1_000) return (number / 1_000D).ToString("0.##") + "K";
        return number.ToString("0");
    }
}