using System;
using UnityEngine;
#if ZEK_NOTIFICATIONS && UNITY_ANDROID
using Unity.Notifications.Android;
#endif

/// <summary>
/// Сповіщення на телефон (пакет Mobile Notifications, Android):
///  - коли офлайн-дохід досяг максимуму (maxOfflineHours після виходу з гри);
///  - коли чекає щоденна нагорода.
/// Плануються, коли гра згортається, і скасовуються, коли гравець повертається.
/// </summary>
public static class GameNotifications
{
    private const string ChannelId = "zek_main";
    private const string PermissionAskedKey = "NotificationsPermissionAsked";
    private const int DailyReminderHour = 10;

    private static bool initialized;

    public static void Initialize()
    {
        if (initialized) return;
        initialized = true;
#if ZEK_NOTIFICATIONS && UNITY_ANDROID
        try
        {
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
                ChannelId, "Zek Tycoon", "Zek Tycoon", Importance.Default));
        }
        catch (Exception)
        {
        }
#endif
    }

    /// <summary>Android 13+: один раз питаємо дозвіл на сповіщення (після туторіалу).</summary>
    public static void RequestPermissionOnce()
    {
        if (PlayerPrefs.GetInt(PermissionAskedKey, 0) == 1) return;
        PlayerPrefs.SetInt(PermissionAskedKey, 1);
        PlayerPrefs.Save();
#if ZEK_NOTIFICATIONS && UNITY_ANDROID && !UNITY_EDITOR
        const string permission = "android.permission.POST_NOTIFICATIONS";
        if (AndroidSdkInt() >= 33 && !UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))
            UnityEngine.Android.Permission.RequestUserPermission(permission);
#endif
    }

    public static void OnPaused(double offlineIncomePerSecond)
    {
#if ZEK_NOTIFICATIONS && UNITY_ANDROID
        try
        {
            Initialize();
            AndroidNotificationCenter.CancelAllScheduledNotifications();

            GameBalance balance = GameBalance.Default;
            if (offlineIncomePerSecond > 0 && balance.maxOfflineHours > 0)
                Schedule(LocalizationManager.Get("notif_offline_title"), LocalizationManager.Get("notif_offline_text"),
                    DateTime.Now.AddHours(balance.maxOfflineHours));

            DateTime tomorrow = DateTime.Now.Date.AddDays(1).AddHours(DailyReminderHour);
            DateTime dailyAt = DailyReward.CanClaim && DateTime.Now.Hour < DailyReminderHour - 1
                ? DateTime.Now.Date.AddHours(DailyReminderHour)
                : tomorrow;
            Schedule(LocalizationManager.Get("notif_daily_title"), LocalizationManager.Get("notif_daily_text"), dailyAt);
        }
        catch (Exception)
        {
        }
#endif
    }

    public static void OnResumed()
    {
#if ZEK_NOTIFICATIONS && UNITY_ANDROID
        try
        {
            AndroidNotificationCenter.CancelAllScheduledNotifications();
            AndroidNotificationCenter.CancelAllDisplayedNotifications();
        }
        catch (Exception)
        {
        }
#endif
    }

#if ZEK_NOTIFICATIONS && UNITY_ANDROID
    private static void Schedule(string title, string text, DateTime fireTimeLocal)
    {
        var notification = new AndroidNotification
        {
            Title = title,
            Text = text,
            FireTime = fireTimeLocal
        };
        AndroidNotificationCenter.SendNotification(notification, ChannelId);
    }

    private static int AndroidSdkInt()
    {
        try
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                return version.GetStatic<int>("SDK_INT");
        }
        catch (Exception)
        {
            return 0;
        }
    }
#endif
}
