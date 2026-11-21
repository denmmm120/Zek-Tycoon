using System;
using UnityEngine;

/// <summary>
/// Видає дохід, який в'язниця накопичила без гравця:
///  - коли гравець заходить у в'язницю (після іншої в'язниці, карти або запуску гри) — викликає WorkshopManager,
///  - після повернення з фону на телефоні — для поточної в'язниці.
/// Заробляють лише цехи з охоронцем. Після довгої відсутності показується вікно OfflineEarningsWindow,
/// де дохід можна подвоїти за рекламу або кристали.
/// </summary>
public class OfflineEarningsManager : MonoBehaviour
{
    public static OfflineEarningsManager Instance { get; private set; }

    private const string LEGACY_EXIT_KEY = "LastExitTime";

    // Ліміт годин, множник, мінімальна відсутність і ціна подвоєння — у GameBalance → Offline Earnings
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

        // Старий ключ більше не використовується — час виходу тепер у файлі збереження
        PlayerPrefs.DeleteKey(LEGACY_EXIT_KEY);
    }

    /// <summary>Нарахувати дохід в'язниці за час, поки гравця в ній не було.</summary>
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

    // Після повернення з фону спершу звіряємо час із сервером, а вже потім рахуємо, скільки гравця не було
    private System.Collections.IEnumerator ProcessResume(DateTime pausedAt)
    {
        yield return TrustedTime.WaitUntilFresh();

        // Інші в'язниці рахують свій час самі (за часом останнього візиту)
        double income = WorkshopManager.Instance != null ? WorkshopManager.Instance.GetAutomatedIncomePerSecond() : 0;
        ProcessTimeAway(TrustedTime.UtcNow - pausedAt, income);
    }

    /// <summary>Скасувати нарахування (наприклад, після скидання прогресу).</summary>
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
        if (seconds <= 0) return; // годинник перевели назад

        // Магазин престижу додає години до ліміту і підвищує частку офлайн-доходу (не більше 100%)
        double cappedSeconds = Math.Min(seconds, (Balance.maxOfflineHours + PrestigeShop.OfflineHoursBonus) * 3600.0);
        double rate = Math.Min(1.0, Balance.offlineEarningsMultiplier + PrestigeShop.OfflineRateBonus);
        double earned = cappedSeconds * incomePerSecond * rate;
        if (earned <= 0) return;

        pendingEarnings += earned;

        // Вікно показуємо лише після довгої відсутності; дрібні суми видаємо одразу
        if (seconds >= Balance.minSecondsAway)
            Show(timeAway);
        else
            Collect(1);
    }

    private void Show(TimeSpan timeAway)
    {
        if (MetaUI.Current is OfflineEarningsWindow) return; // вікно вже відкрите — сума в ньому оновиться сама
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
