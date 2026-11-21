using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Час, який не накручується переведенням годинника на телефоні.
///  - Раз на запуск / повернення з фону звіряємо час із сервером (заголовок Date у відповіді).
///  - Між звірками рахуємо час від монотонного годинника системи (Android: elapsedRealtime),
///    який не змінюється, коли гравець переводить дату. Він обнуляється лише після перезавантаження телефону.
///  - Без звірки й після перезавантаження беремо час пристрою, але не даємо йому піти назад.
/// </summary>
public static class TrustedTime
{
    private const string AnchorUtcKey = "TrustedTime_AnchorUtc";
    private const string AnchorElapsedKey = "TrustedTime_AnchorElapsed";
    private const string MaxSeenKey = "TrustedTime_MaxSeen";
    // Версія годинника: якщо змінилось джерело монотонного часу (iOS), старий «якір» несумісний і відкидається
    private const string ClockVersionKey = "TrustedTime_ClockVersion";
    private const int ClockVersion = 2;
    private const int RequestTimeoutSeconds = 6;

    private static bool loaded;
    private static long anchorUtcTicks;
    private static long anchorElapsedMs;
    private static long maxSeenTicks;
    private static bool syncing;

    /// <summary>Чи вдалося звірити час із сервером у цьому сеансі.</summary>
    public static bool IsSynced { get; private set; }

    public static event Action Synced;

    /// <summary>
    /// Час ще не звірено після запуску або повернення з фону. Поки так, офлайн-дохід чекає звірки (WaitUntilFresh),
    /// щоб не порахувати відсутність за неточним годинником пристрою.
    /// </summary>
    public static bool IsStale { get; private set; } = true;

    /// <summary>Гра йде у фон — після повернення час треба звірити заново.</summary>
    public static void MarkStale() => IsStale = true;

    /// <summary>Чекає свіжої звірки з сервером, але не довше timeoutSeconds (без інтернету — береться годинник пристрою).</summary>
    public static IEnumerator WaitUntilFresh(float timeoutSeconds = 5f)
    {
        float waited = 0f;
        while (IsStale && waited < timeoutSeconds)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    public static DateTime UtcNow
    {
        get
        {
            Load();
            long elapsed = ElapsedMs();
            DateTime now;
            if (anchorUtcTicks > 0 && elapsed >= anchorElapsedMs)
            {
                now = new DateTime(anchorUtcTicks + (elapsed - anchorElapsedMs) * TimeSpan.TicksPerMillisecond, DateTimeKind.Utc);
            }
            else
            {
                now = DateTime.UtcNow;
                if (now.Ticks < maxSeenTicks) now = new DateTime(maxSeenTicks, DateTimeKind.Utc);
            }

            if (now.Ticks > maxSeenTicks) maxSeenTicks = now.Ticks;
            return now;
        }
    }

    /// <summary>Сьогоднішня дата за місцевим часом гравця (для щоденної нагороди).</summary>
    public static DateTime LocalToday
    {
        get
        {
            DateTime utc = UtcNow;
            return (utc + TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow)).Date;
        }
    }

    public static string ToIso(DateTime utc) => utc.ToString("o", CultureInfo.InvariantCulture);

    public static bool TryParseIso(string value, out DateTime utc)
    {
        if (!string.IsNullOrEmpty(value) &&
            DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
        {
            utc = parsed.ToUniversalTime();
            return true;
        }
        utc = default;
        return false;
    }

    public static void Save()
    {
        Load();
        PlayerPrefs.SetString(AnchorUtcKey, anchorUtcTicks.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(AnchorElapsedKey, anchorElapsedMs.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(MaxSeenKey, maxSeenTicks.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetInt(ClockVersionKey, ClockVersion);
    }

    public static IEnumerator Sync(string url)
    {
        if (syncing || string.IsNullOrEmpty(url)) yield break;
        syncing = true;

        long sentAt = ElapsedMs();
        using (UnityWebRequest request = UnityWebRequest.Head(url))
        {
            request.timeout = RequestTimeoutSeconds;
            yield return request.SendWebRequest();

            long receivedAt = ElapsedMs();
            string header = request.GetResponseHeader("Date");
            if (!string.IsNullOrEmpty(header) &&
                DateTime.TryParseExact(header, "r", CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime server))
            {
                Load();
                long halfTrip = Math.Max(0, receivedAt - sentAt) / 2;
                anchorUtcTicks = server.Ticks + halfTrip * TimeSpan.TicksPerMillisecond;
                anchorElapsedMs = receivedAt;
                IsSynced = true;
                IsStale = false;
                Save();
                PlayerPrefs.Save();
                Synced?.Invoke();
            }
        }

        syncing = false;
    }

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        long.TryParse(PlayerPrefs.GetString(AnchorUtcKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out anchorUtcTicks);
        long.TryParse(PlayerPrefs.GetString(AnchorElapsedKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out anchorElapsedMs);
        long.TryParse(PlayerPrefs.GetString(MaxSeenKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out maxSeenTicks);

        // Якір, збережений зі старим годинником, рахує час інакше — до наступної звірки з сервером беремо час пристрою
        if (PlayerPrefs.GetInt(ClockVersionKey, 0) != ClockVersion)
        {
            anchorUtcTicks = 0;
            anchorElapsedMs = 0;
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaClass systemClock;

    private static long ElapsedMs()
    {
        try
        {
            if (systemClock == null) systemClock = new AndroidJavaClass("android.os.SystemClock");
            return systemClock.CallStatic<long>("elapsedRealtime");
        }
        catch (Exception)
        {
            return MonotonicMs();
        }
    }
#elif UNITY_IOS && !UNITY_EDITOR
    // Stopwatch на iOS зупиняється, поки телефон спить або гра у фоні, — офлайн-час виходив «0 хв».
    // CLOCK_MONOTONIC на iOS продовжує йти і під час сну, як elapsedRealtime на Android.
    private const int ClockMonotonic = 6; // _CLOCK_MONOTONIC у <time.h> Darwin

    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern ulong clock_gettime_nsec_np(int clockId);

    private static long ElapsedMs()
    {
        try
        {
            ulong nanoseconds = clock_gettime_nsec_np(ClockMonotonic);
            if (nanoseconds > 0) return (long)(nanoseconds / 1000000UL);
        }
        catch (Exception)
        {
        }
        return MonotonicMs();
    }
#else
    private static long ElapsedMs() => MonotonicMs();
#endif

    private static long MonotonicMs() =>
        System.Diagnostics.Stopwatch.GetTimestamp() / Math.Max(1, System.Diagnostics.Stopwatch.Frequency / 1000);
}
