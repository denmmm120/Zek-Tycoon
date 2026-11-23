using System;
using UnityEngine.SceneManagement;

/// <summary>
/// Дохід в'язниць, у яких гравця зараз немає (і всіх в'язниць, поки він на карті).
/// Відкрита в'язниця заробляє сама — її зеки здають дрова. Решта щосекунди отримують свій автоматичний дохід
/// (цехи з охоронцями, × буст доходу), а час lastVisitTime зсувається на «зараз» — тож при вході в'язниця
/// не виплачує ці гроші вдруге.
/// Якщо з минулого нарахування минуло багато часу (гра була згорнута чи закрита) — це офлайн-дохід:
/// він іде через OfflineEarningsManager (ліміт годин, частка доходу, вікно «Поки вас не було»).
/// Викликається раз на секунду з MetaRunner.
/// </summary>
public static class BackgroundIncome
{
    /// <summary>Довший проміжок — гра не працювала, рахуємо як офлайн.</summary>
    private const double LiveGapSeconds = 30;
    /// <summary>Скільки чекати звірки часу з сервером (без інтернету — далі беремо годинник пристрою).</summary>
    private const float MaxStaleWait = 5f;

    private static float staleWaited;

    public static void Tick(float deltaSeconds)
    {
        SaveSystem save = SaveSystem.Instance;
        if (save == null || save.Data == null || save.Data.prisons == null || EconomyManager.Instance == null) return;

        // Після запуску чи повернення з фону спершу звіряємо час, щоб правильно порахувати перерву
        if (TrustedTime.IsStale && staleWaited < MaxStaleWait)
        {
            staleWaited += deltaSeconds;
            return;
        }
        if (!TrustedTime.IsStale) staleWaited = 0f;

        // Поточна в'язниця заробляє наживо, її не чіпаємо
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
                else last = save.PreviousSessionExitUtc; // старі збереження без часу візиту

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
