using System;
using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Нараховує дохід за час, коли гравця не було в грі:
///  - після запуску гри (від часу останнього збереження),
///  - після повернення з фону на телефоні.
/// </summary>
public class OfflineEarningsManager : MonoBehaviour
{
    public static OfflineEarningsManager Instance { get; private set; }

    private const string LEGACY_EXIT_KEY = "LastExitTime";

    [Header("Settings")]
    [SerializeField] private float maxOfflineHours = 2f;
    [SerializeField] private float offlineEarningsMultiplier = 0.5f;
    [SerializeField] private int doubleWithGemsCost = 10;
    [SerializeField] private float minSecondsAway = 30f;

    [Header("UI")]
    [SerializeField] private GameObject panelObject;
    [SerializeField] private TextMeshProUGUI earningsAmountText;
    [SerializeField] private TextMeshProUGUI welcomeText;
    [SerializeField] private Button doubleAdButton;
    [SerializeField] private Button collectButton;
    [SerializeField] private Button doubleGemsButton;

    private double pendingEarnings;
    private DateTime? pausedAtUtc;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (panelObject != null) panelObject.SetActive(false);

        if (collectButton != null) collectButton.onClick.AddListener(OnCollectNormal);
        if (doubleAdButton != null) doubleAdButton.onClick.AddListener(OnDoubleWithAd);
        if (doubleGemsButton != null) doubleGemsButton.onClick.AddListener(OnDoubleWithGems);

        // Старий ключ більше не використовується — час виходу тепер у файлі збереження
        PlayerPrefs.DeleteKey(LEGACY_EXIT_KEY);
    }

    private IEnumerator Start()
    {
        // Чекаємо, поки EconomyManager завантажить баланс
        yield return null;

        if (SaveSystem.Instance != null && SaveSystem.Instance.PreviousSessionExitUtc.HasValue)
        {
            ProcessTimeAway(DateTime.UtcNow - SaveSystem.Instance.PreviousSessionExitUtc.Value);
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            pausedAtUtc = DateTime.UtcNow;
        }
        else if (pausedAtUtc.HasValue)
        {
            ProcessTimeAway(DateTime.UtcNow - pausedAtUtc.Value);
            pausedAtUtc = null;
        }
    }

    /// <summary>Скасувати нарахування (наприклад, після скидання прогресу).</summary>
    public void CancelPending()
    {
        pendingEarnings = 0;
        pausedAtUtc = null;
        ClosePanel();
    }

    private void ProcessTimeAway(TimeSpan timeAway)
    {
        if (EconomyManager.Instance == null) return;

        double seconds = timeAway.TotalSeconds;
        if (seconds < minSecondsAway) return; // захищає також від переведеного назад годинника

        double cappedSeconds = Math.Min(seconds, maxOfflineHours * 3600.0);
        double earned = cappedSeconds * EconomyManager.Instance.GetOfflineIncomePerSecond() * offlineEarningsMultiplier;
        if (earned <= 0) return;

        pendingEarnings += earned;

        if (panelObject != null)
            Show(pendingEarnings, timeAway);
        else
            Collect(1); // панелі в цій сцені немає — просто нараховуємо
    }

    public void Show(double earnings, TimeSpan timeAway)
    {
        pendingEarnings = earnings;
        panelObject.SetActive(true);

        int hours = (int)timeAway.TotalHours;
        if (welcomeText != null)
            welcomeText.text = LocalizationManager.Get("offline_welcome", hours, timeAway.Minutes);
        if (earningsAmountText != null)
            earningsAmountText.text = $"${NumberFormatter.Format(pendingEarnings)}";
        if (doubleGemsButton != null)
            doubleGemsButton.interactable = EconomyManager.Instance.gems >= doubleWithGemsCost;
    }

    private void Collect(double multiplier)
    {
        if (pendingEarnings > 0 && EconomyManager.Instance != null)
        {
            EconomyManager.Instance.AddMoney(pendingEarnings * multiplier);
            if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        }
        pendingEarnings = 0;
        ClosePanel();
    }

    private void OnCollectNormal() => Collect(1);

    private void OnDoubleWithAd()
    {
        ShowRewardedAd(() => Collect(2));
    }

    private void OnDoubleWithGems()
    {
        if (EconomyManager.Instance.TrySpendGems(doubleWithGemsCost))
            Collect(2);
        else
            Debug.Log("[OfflineEarnings] Недостатньо кристалів");
    }

    private void ClosePanel()
    {
        if (panelObject != null) panelObject.SetActive(false);
    }

    private void ShowRewardedAd(Action onSuccess)
    {
        // TODO: підключити рекламу (Unity Ads / LevelPlay). Поки що нагорода видається одразу.
        onSuccess?.Invoke();
    }
}
