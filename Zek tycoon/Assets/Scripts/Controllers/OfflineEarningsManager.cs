using System;
using UnityEngine;

/// <summary>
/// Офлайн-дохід: скільки грошей заробили цехи з охоронцем, поки гравця не було.
/// - Після повернення з фону рахує дохід поточної в'язниці; WorkshopManager викликає AddAwayEarnings для в'язниць,
///   у які гравець заходить після перерви.
/// - Ліміт годин і частка доходу — GameBalance → Offline Earnings + бонуси магазину престижу.
/// - Після довгої відсутності показує вікно OfflineEarningsWindow (забрати, x2 за рекламу або кристали).
/// Синглтон, живе в сцені Boot.
/// </summary>
public class OfflineEarningsManager : MonoBehaviour
{
    public static OfflineEarningsManager Instance { get; private set; }

    private const string LEGACY_EXIT_KEY = "LastExitTime";

    private static GameBalance Balance => GameBalance.Default;

    private double pendingEarnings;
    private DateTime? pausedAtUtc;

    public double PendingEarnings => pendingEarnings;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        PlayerPrefs.DeleteKey(LEGACY_EXIT_KEY);
    }

    public void AddAwayEarnings(TimeSpan timeAway, double incomePerSecond)
    {
        ProcessTimeAway(timeAway, incomePerSecond);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            pausedAtUtc = TrustedTime.UtcNow;
            TrustedTime.MarkStale();
        }
        else if (pausedAtUtc.HasValue)
        {
            DateTime pausedAt = pausedAtUtc.Value;
            pausedAtUtc = null;
            StartCoroutine(ProcessResume(pausedAt));
        }
    }

    private System.Collections.IEnumerator ProcessResume(DateTime pausedAt)
    {
        yield return TrustedTime.WaitUntilFresh();

        double income = WorkshopManager.Instance != null ? WorkshopManager.Instance.GetAutomatedIncomePerSecond() : 0;
        ProcessTimeAway(TrustedTime.UtcNow - pausedAt, income);
    }

    public void CancelPending()
    {
        pendingEarnings = 0;
        pausedAtUtc = null;
        CloseWindow();
    }

    private void ProcessTimeAway(TimeSpan timeAway, double incomePerSecond)
    {
        if (EconomyManager.Instance == null || incomePerSecond <= 0) return;

        double seconds = timeAway.TotalSeconds;
        if (seconds <= 0) return;

        double cappedSeconds = Math.Min(seconds, (Balance.maxOfflineHours + PrestigeShop.OfflineHoursBonus) * 3600.0);
        double rate = Math.Min(1.0, Balance.offlineEarningsMultiplier + PrestigeShop.OfflineRateBonus);
        double earned = cappedSeconds * incomePerSecond * rate;
        if (earned <= 0) return;

        pendingEarnings += earned;

        if (seconds >= Balance.minSecondsAway)
            Show(timeAway);
        else
            Collect(1);
    }

    private void Show(TimeSpan timeAway)
    {
        if (MetaUI.Current is OfflineEarningsWindow) return;
        MetaUI.Open(new OfflineEarningsWindow(this, timeAway));
    }

    private void Collect(double multiplier)
    {
        if (pendingEarnings > 0 && EconomyManager.Instance != null)
        {
            EconomyManager.Instance.AddMoney(pendingEarnings * multiplier);
            if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        }
        pendingEarnings = 0;
        CloseWindow();
    }

    public void CollectNormal() => Collect(1);

    public void DoubleWithAd()
    {
        if (pendingEarnings <= 0) return;
        Ads.ShowRewarded("offline_double", rewarded =>
        {
            if (rewarded) Collect(2);
        });
    }

    public void DoubleWithGems()
    {
        if (pendingEarnings <= 0 || EconomyManager.Instance == null) return;

        if (EconomyManager.Instance.TrySpendGems(Balance.offlineDoubleGemsCost))
        {
            Feedback.Vibrate(35);
            Collect(2);
        }
        else
        {
            MetaUI.Toast(LocalizationManager.Get("toast_no_gems"));
        }
    }

    private static void CloseWindow()
    {
        if (MetaUI.Current is OfflineEarningsWindow) MetaUI.Close();
    }
}
