using System.Collections.Generic;
#if ZEK_UGS_ANALYTICS
using Unity.Services.Analytics;
#endif

/// <summary>
/// Події аналітики (Unity Analytics). Без пакета Analytics виклики нічого не роблять.
/// Події, що прийшли до запуску сервісу, чекають у черзі.
/// Кожну подію треба один раз описати в Unity Dashboard → Analytics → Event Manager.
/// </summary>
public static class GameAnalytics
{
    private struct Pending
    {
        public string name;
        public (string key, object value)[] parameters;
    }

    private static readonly List<Pending> queue = new List<Pending>();
    private static bool started;

    public static void Event(string name, params (string key, object value)[] parameters)
    {
        if (string.IsNullOrEmpty(name)) return;

        if (!started)
        {
            if (queue.Count < 200) queue.Add(new Pending { name = name, parameters = parameters });
            return;
        }
        Send(name, parameters);
    }

    /// <summary>Вмикає збір даних після запуску UGS і відправляє події з черги.</summary>
    public static void Start()
    {
        if (started) return;
#if ZEK_UGS_ANALYTICS
        try
        {
#if ENABLE_UNITY_CONSENT
            // Нова схема згоди Unity: дозволяємо лише аналітику, решту згод не чіпаємо
            UnityEngine.UnityConsent.ConsentState consent = UnityEngine.UnityConsent.EndUserConsent.GetConsentState();
            consent.AnalyticsIntent = UnityEngine.UnityConsent.ConsentStatus.Granted;
            UnityEngine.UnityConsent.EndUserConsent.SetConsentState(consent);
#else
            AnalyticsService.Instance.StartDataCollection();
#endif
        }
        catch (System.Exception) { return; }
#endif
        started = true;
        foreach (var item in queue) Send(item.name, item.parameters);
        queue.Clear();
    }

    private static void Send(string name, (string key, object value)[] parameters)
    {
#if ZEK_UGS_ANALYTICS
        try
        {
            var analyticsEvent = new CustomEvent(name);
            if (parameters != null)
                foreach (var (key, value) in parameters)
                    if (!string.IsNullOrEmpty(key) && value != null) analyticsEvent.Add(key, value);
            AnalyticsService.Instance.RecordEvent(analyticsEvent);
        }
        catch (System.Exception)
        {
        }
#endif
    }
}
