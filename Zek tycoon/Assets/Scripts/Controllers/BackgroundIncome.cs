using System;
using UnityEngine.SceneManagement;

public static class BackgroundIncome
{
    private const double LiveGapSeconds = 30;
    private const float MaxStaleWait = 5f;

    private static float staleWaited;

    public static void Tick(float deltaSeconds)
    {
        SaveSystem save = SaveSystem.Instance;
        if (save == null || save.Data == null || save.Data.prisons == null || EconomyManager.Instance == null) return;

        if (TrustedTime.IsStale && staleWaited < MaxStaleWait)
        {
            staleWaited += deltaSeconds;
            return;
        }
        if (!TrustedTime.IsStale) staleWaited = 0f;

        string current = WorkshopManager.Instance != null ? SceneManager.GetActiveScene().name : null;
        DateTime now = TrustedTime.UtcNow;
        string nowIso = TrustedTime.ToIso(now);
        double live = 0;

        foreach (PrisonSaveData prison in save.Data.prisons)
        {
            if (prison == null || prison.sceneName == current) continue;

            double income = prison.automatedIncomePerSecond;
            if (income > 0)
            {
                DateTime? last = null;
                if (TrustedTime.TryParseIso(prison.lastVisitTime, out DateTime parsed)) last = parsed;
                else last = save.PreviousSessionExitUtc; 

                if (last.HasValue)
                {
                    TimeSpan gap = now - last.Value;
                    if (gap.TotalSeconds > LiveGapSeconds)
                    {
                        if (OfflineEarningsManager.Instance != null) OfflineEarningsManager.Instance.AddAwayEarnings(gap, income);
                    }
                    else if (gap.TotalSeconds > 0)
                    {
                        live += income * gap.TotalSeconds;
                    }
                }
            }

            prison.lastVisitTime = nowIso;
        }

        if (live > 0)
        {
            EconomyManager.Instance.AddMoney(live * Boosts.GetMultiplier(BoostType.Income));
            save.MarkDirty();
        }
    }
}
