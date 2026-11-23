using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Фоновий об'єкт, що живе між сценами: запускає сервіси (час, реклама, хмара, аналітика, сповіщення),
/// стежить за бустами і створює інтерфейс нових систем. Створюється сам під час запуску гри.
/// </summary>
public class MetaRunner : MonoBehaviour
{
    private static MetaRunner instance;
    private static readonly Queue<Action> mainThread = new Queue<Action>();
    private static readonly object queueLock = new object();

    private float secondTimer;
    private bool permissionRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("MetaRunner");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MetaRunner>();
    }

    public static void RunOnMainThread(Action action)
    {
        if (action == null) return;
        lock (queueLock) mainThread.Enqueue(action);
    }

    public static void RunDelayed(float seconds, Action action)
    {
        if (instance != null && action != null) instance.StartCoroutine(instance.Delayed(seconds, action));
    }

    public static Coroutine Run(IEnumerator routine) => instance != null ? instance.StartCoroutine(routine) : null;

    private IEnumerator Delayed(float seconds, Action action)
    {
        yield return new WaitForSecondsRealtime(seconds);
        action();
    }

    private void Start()
    {
        StartCoroutine(TrustedTime.Sync(GameBalance.Default.timeServerUrl));
        StartCoroutine(RemoteBalance.Fetch()); // свіжий баланс з сервера (без оновлення гри)

        if (BuildFlavor.ShopEnabled) Store.Initialize();
        GameNotifications.Initialize();
        GameNotifications.OnResumed();
        StartServices();

        // Реклама й аналітика — лише після згоди з політикою конфіденційності
        if (PrivacyConsent.IsAccepted) StartConsentServices();
        else PrivacyConsent.Accepted += StartConsentServices;

        gameObject.AddComponent<MetaUI>();
        RandomEvents.Create(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private static async void StartServices()
    {
#if ZEK_UGS_ANALYTICS || ZEK_UGS_CLOUDSAVE
        if (!await UgsServices.InitializeAsync()) return;
        CloudSave.LoadAtStartup();
#else
        await System.Threading.Tasks.Task.CompletedTask;
#endif
    }

    private static bool consentServicesStarted;

    private static async void StartConsentServices()
    {
        if (consentServicesStarted) return;
        consentServicesStarted = true;
        PrivacyConsent.Accepted -= StartConsentServices;

        if (BuildFlavor.AdsEnabled) Ads.Initialize();
#if ZEK_UGS_ANALYTICS || ZEK_UGS_CLOUDSAVE
        if (!await UgsServices.InitializeAsync()) return;
#else
        await System.Threading.Tasks.Task.CompletedTask;
#endif
        GameAnalytics.Start();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (WorkshopManager.Instance != null)
            GameAnalytics.Event("prison_entered", ("prison", scene.name));
    }

    private void Update()
    {
        while (true)
        {
            Action action;
            lock (queueLock)
            {
                if (mainThread.Count == 0) break;
                action = mainThread.Dequeue();
            }
            try { action(); }
            catch (Exception) { }
        }

        secondTimer += Time.unscaledDeltaTime;
        if (secondTimer < 1f) return;
        float elapsed = Math.Min(secondTimer, 5f);
        secondTimer = 0f;

        BackgroundIncome.Tick(elapsed); // дохід в'язниць, де гравця зараз немає
        Boosts.Cleanup();
        PlayerLevel.EnsureMigrated();
        Quests.EnsureCurrent();
        Monetization.Tick();
        MetaProgress.Add(StatId.PlaySeconds);
        if (WorkshopManager.Instance != null) MetaProgress.SetMax(StatId.MaxIncomePerSecond, Leaderboard.CurrentScore);
        Leaderboard.Tick();

        if (!permissionRequested && WorkshopManager.Instance != null && !TutorialManager.IsActive &&
            PlayerPrefs.GetInt("TutorialDone", 0) == 1)
        {
            permissionRequested = true;
            GameNotifications.RequestPermissionOnce();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            TrustedTime.MarkStale(); // після повернення час звіряється заново
            TrustedTime.Save();
            GameNotifications.OnPaused(TotalOfflineIncome());
            SendProgressSnapshot();
            CloudSave.Push(true);
        }
        else
        {
            GameNotifications.OnResumed();
            StartCoroutine(TrustedTime.Sync(GameBalance.Default.timeServerUrl));
        }
    }

    private void OnApplicationQuit()
    {
        TrustedTime.Save();
        GameNotifications.OnPaused(TotalOfflineIncome());
        SendProgressSnapshot();
    }

    private static double TotalOfflineIncome()
    {
        return IncomeRate.AutomatedPerSecond;
    }

    // Де гравець зупинився: в'язниця, скільки цехів відкрито, скільки грошей
    private static void SendProgressSnapshot()
    {
        SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
        if (data == null) return;

        int unlocked = 0;
        int highestWorkshop = 0;
        foreach (var prison in data.prisons)
        {
            if (prison == null || prison.workshops == null) continue;
            foreach (var workshop in prison.workshops)
            {
                if (workshop == null || !workshop.isUnlocked) continue;
                unlocked++;
                if (prison.sceneName == data.lastPrisonScene) highestWorkshop = Math.Max(highestWorkshop, workshop.workshopIndex + 1);
            }
        }

        GameAnalytics.Event("progress_snapshot",
            ("prison", data.lastPrisonScene ?? string.Empty),
            ("highest_workshop", highestWorkshop),
            ("workshops_unlocked", unlocked),
            ("prestige", data.prestigePoints),
            ("money", Math.Floor(data.money)));
    }
}
