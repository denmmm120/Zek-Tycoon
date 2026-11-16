using System;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Видає дохід, який в'язниця накопичила без гравця:
///  - коли гравець заходить у в'язницю (після іншої в'язниці, карти або запуску гри) — викликає WorkshopManager,
///  - після повернення з фону на телефоні — для поточної в'язниці.
/// Заробляють лише цехи з охоронцем.
/// </summary>
public class OfflineEarningsManager : MonoBehaviour
{
    public static OfflineEarningsManager Instance { get; private set; }

    private const string LEGACY_EXIT_KEY = "LastExitTime";
    private const string PANEL_NAME = "PanelOfflineEarning";
    private const string WELCOME_TEXT_NAME = "WelcomeText";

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
        HookButtons();

        // Старий ключ більше не використовується — час виходу тепер у файлі збереження
        PlayerPrefs.DeleteKey(LEGACY_EXIT_KEY);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BindSceneUI();

    // Менеджер живе між сценами, а вікно «Поки вас не було» у кожній в'язниці своє.
    // Тому після зміни сцени шукаємо вікно поточної сцени за назвами об'єктів.
    private void BindSceneUI()
    {
        if (panelObject != null) return; // вікно поточної сцени вже підключене

        GameObject panel = null;
        foreach (RectTransform rect in FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
        {
            if (rect.name != PANEL_NAME) continue;
            panel = rect.gameObject;
            break;
        }
        if (panel == null) return; // у цій сцені вікна немає (карта) — дохід видається без нього

        panelObject = panel;
        welcomeText = null;
        earningsAmountText = null;
        foreach (Transform child in panel.transform)
        {
            var text = child.GetComponent<TextMeshProUGUI>();
            if (text == null) continue;

            if (child.name == WELCOME_TEXT_NAME) welcomeText = text;
            else if (earningsAmountText == null) earningsAmountText = text;
        }

        collectButton = FindButton(panel, "ButtonCollect");
        doubleAdButton = FindButton(panel, "ButtonDoubleAd");
        doubleGemsButton = FindButton(panel, "ButtonDoubleGems");
        HookButtons();

        panel.SetActive(false);
    }

    private static Button FindButton(GameObject panel, string buttonName)
    {
        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
            if (button.name == buttonName) return button;
        return null;
    }

    private void HookButtons()
    {
        Hook(collectButton, OnCollectNormal);
        Hook(doubleAdButton, OnDoubleWithAd);
        Hook(doubleGemsButton, OnDoubleWithGems);
    }

    private static void Hook(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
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
            pausedAtUtc = DateTime.UtcNow;
        }
        else if (pausedAtUtc.HasValue)
        {
            // Інші в'язниці рахують свій час самі (за часом останнього візиту)
            double income = WorkshopManager.Instance != null ? WorkshopManager.Instance.GetAutomatedIncomePerSecond() : 0;
            ProcessTimeAway(DateTime.UtcNow - pausedAtUtc.Value, income);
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

    private void ProcessTimeAway(TimeSpan timeAway, double incomePerSecond)
    {
        if (EconomyManager.Instance == null || incomePerSecond <= 0) return;
        BindSceneUI();

        double seconds = timeAway.TotalSeconds;
        if (seconds <= 0) return; // годинник перевели назад

        double cappedSeconds = Math.Min(seconds, maxOfflineHours * 3600.0);
        double earned = cappedSeconds * incomePerSecond * offlineEarningsMultiplier;
        if (earned <= 0) return;

        pendingEarnings += earned;

        // Вікно показуємо лише після довгої відсутності; дрібні суми (або якщо панелі в сцені немає) видаємо одразу
        if (panelObject != null && seconds >= minSecondsAway)
            Show(pendingEarnings, timeAway);
        else
            Collect(1);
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
