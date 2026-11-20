using System;
using UnityEngine;
#if ZEK_LEVELPLAY
using Unity.Services.LevelPlay;
#endif

/// <summary>
/// Реклама за винагороду через LevelPlay (пакет Ads Mediation).
/// Код SDK вмикається сам, коли пакет встановлено (символ ZEK_LEVELPLAY ставить редакторський скрипт).
/// Без пакета: у редакторі нагорода видається одразу (для перевірки), у білді реклама недоступна.
/// </summary>
public static class Ads
{
    private const float RetryDelay = 15f;

#pragma warning disable 0649, 0067 // без пакета LevelPlay ці поля не використовуються
    private static Action<bool> pending;
    public static event Action ReadyChanged;
#pragma warning restore 0649, 0067
    private static bool initialized;

    public static void Initialize()
    {
        if (initialized) return;
        initialized = true;
#if ZEK_LEVELPLAY
        InitLevelPlay();
#endif
    }

    public static bool IsReady
    {
        get
        {
            if (Monetization.SkipAds) return true; // «Без реклами»: нагорода видається одразу
#if ZEK_LEVELPLAY
            return rewarded != null && rewarded.IsAdReady();
#elif UNITY_EDITOR
            return AdsConfig.Default.grantRewardInEditor;
#else
            return false;
#endif
        }
    }

    /// <summary>Показує рекламу. done(true) — гравець додивився і має отримати нагороду.</summary>
    public static void ShowRewarded(string placement, Action<bool> done)
    {
        if (pending != null)
        {
            done?.Invoke(false);
            return;
        }

        // Куплено «Без реклами»: нагорода без перегляду (статистику реклами не рахуємо)
        if (Monetization.SkipAds)
        {
            GameAnalytics.Event("ad_skipped_noads", ("placement", placement ?? string.Empty));
            done?.Invoke(true);
            return;
        }

#if ZEK_LEVELPLAY
        if (rewarded == null || !rewarded.IsAdReady())
        {
            MetaUI.Toast(LocalizationManager.Get("ads_not_ready"));
            done?.Invoke(false);
            LoadRewarded();
            return;
        }

        pending = done;
        rewardEarned = false;
        currentPlacement = placement;
        rewarded.ShowAd(placement);
#elif UNITY_EDITOR
        if (AdsConfig.Default.grantRewardInEditor) Complete(placement, true, done);
        else done?.Invoke(false);
#else
        MetaUI.Toast(LocalizationManager.Get("ads_not_ready"));
        done?.Invoke(false);
#endif
    }

    private static void Complete(string placement, bool rewardedResult, Action<bool> callback)
    {
        if (rewardedResult)
        {
            MetaProgress.Add(StatId.AdsWatched);
            GameAnalytics.Event("ad_rewarded", ("placement", placement ?? string.Empty));
        }
        callback?.Invoke(rewardedResult);
    }

#if ZEK_LEVELPLAY
    private static LevelPlayRewardedAd rewarded;
    private static bool rewardEarned;
    private static string currentPlacement;

    private static void InitLevelPlay()
    {
        AdsConfig config = AdsConfig.Default;
        if (string.IsNullOrEmpty(config.AppKey) || string.IsNullOrEmpty(config.RewardedAdUnitId)) return;

        if (config.validateIntegration) LevelPlay.ValidateIntegration();
        LevelPlayPrivacySettings.SetGDPRConsent(PrivacyConsent.IsAccepted); // GDPR: гравець прийняв політику конфіденційності

        LevelPlay.OnInitSuccess += _ => MetaRunner.RunOnMainThread(CreateRewarded);
        LevelPlay.OnInitFailed += _ => MetaRunner.RunOnMainThread(() => MetaRunner.RunDelayed(RetryDelay * 4, () => LevelPlay.Init(config.AppKey)));
        LevelPlay.Init(config.AppKey);
    }

    private static void CreateRewarded()
    {
        if (rewarded != null) return;

        rewarded = new LevelPlayRewardedAd(AdsConfig.Default.RewardedAdUnitId);
        rewarded.OnAdLoaded += _ => MetaRunner.RunOnMainThread(() => ReadyChanged?.Invoke());
        rewarded.OnAdLoadFailed += _ => MetaRunner.RunOnMainThread(() => MetaRunner.RunDelayed(RetryDelay, LoadRewarded));
        rewarded.OnAdRewarded += (info, reward) => MetaRunner.RunOnMainThread(() => rewardEarned = true);
        rewarded.OnAdClosed += _ => MetaRunner.RunOnMainThread(OnClosed);
        LoadRewarded();
    }

    private static void LoadRewarded()
    {
        if (rewarded != null && !rewarded.IsAdReady()) rewarded.LoadAd();
    }

    private static void OnClosed()
    {
        Action<bool> callback = pending;
        pending = null;
        Complete(currentPlacement, rewardEarned, callback);
        rewardEarned = false;
        ReadyChanged?.Invoke();
        LoadRewarded();
    }
#endif
}
