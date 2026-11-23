using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Верхня панель, яка живе між сценами.</summary>
public class PersistentUI : MonoBehaviour
{
    public static PersistentUI Instance { get; private set; }

    [Tooltip("Кнопка налаштувань. Якщо порожньо — шукається дочірній об'єкт ButtonSettings.")]
    [SerializeField] private Button settingsButton;
    [Tooltip("Кнопка переходу на карту. Якщо порожньо — шукається дочірній об'єкт ButtonEarth.")]
    [SerializeField] private GameObject mapButton;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (settingsButton == null) settingsButton = FindChild<Button>("ButtonSettings");
        if (mapButton == null)
        {
            Button map = FindChild<Button>("ButtonEarth");
            if (map != null) mapButton = map.gameObject;
        }

        // Панель переживає зміну сцени, а SettingsUI у кожній сцені свій.
        // Тому кнопка щоразу звертається до SettingsUI поточної сцени, а не до того, що був у першій.
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);

        // Вигляд як у вікон гри: темна панель, плашки з іконками, кольорові кнопки
        mapButtonFrame = TopBarStyle.Apply(transform, settingsButton, mapButton);
        Button levelChip = TopBarStyle.AddLevelChip(transform);
        if (levelChip != null)
        {
            levelChip.onClick.AddListener(OpenAccount);
            levelLabel = FindChild<TextMeshProUGUI>(TopBarStyle.LevelTextName);
            levelFill = FindChild<Image>(TopBarStyle.LevelFillName);
        }

        SplitIntoOwnCanvas("ChipMoney", false);
        SplitIntoOwnCanvas(TopBarStyle.LevelChipName, true);

        Button leaderboardButton = TopBarStyle.AddLeaderboardButton(transform);
        if (leaderboardButton != null)
        {
            leaderboardButton.onClick.AddListener(OpenLeaderboard);
            leaderboardLabel = leaderboardButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }
        RefreshLeaderboardLabel();

        wheelButton = TopBarStyle.AddWheelButton(transform, out wheelIcon, out wheelBadge);
        if (wheelButton != null)
        {
            wheelButton.onClick.AddListener(OpenWheel);
            wheelButton.gameObject.SetActive(false);
        }
    }

    // ---------- Колесо фортуни ----------

    private Button wheelButton;
    private RectTransform wheelIcon;
    private GameObject wheelBadge;
    private float wheelTimer;

    private static void OpenWheel()
    {
        if (SettingsUI.IsOpen || MetaUI.IsWindowOpen) return;
        Feedback.Tap(null);
        MetaUI.Open(new FortuneWheelWindow());
    }

    private void Update()
    {
        AnimateXpPopup();
        if (wheelButton == null) return;

        // Колесо повільно обертається, а з безкоштовним обертанням — швидше, щоб привернути увагу
        if (wheelButton.gameObject.activeSelf && wheelIcon != null)
            wheelIcon.Rotate(0f, 0f, -(wheelBadge != null && wheelBadge.activeSelf ? 90f : 20f) * Time.unscaledDeltaTime);

        wheelTimer -= Time.unscaledDeltaTime;
        if (wheelTimer > 0f) return;
        wheelTimer = 0.5f;

        bool show = WorkshopManager.Instance != null && FortuneWheel.IsAvailable && !SettingsUI.IsOpen;
        if (wheelButton.gameObject.activeSelf != show) wheelButton.gameObject.SetActive(show);
        if (show && wheelBadge != null)
        {
            bool free = FortuneWheel.HasFreeSpin;
            if (wheelBadge.activeSelf != free) wheelBadge.SetActive(free);
        }
    }

    private void RefreshWheelLabel()
    {
        if (wheelButton == null) return;
        TextMeshProUGUI label = wheelButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null && label.name == "WheelLabel") label.text = LocalizationManager.Get("wheel_hud");
    }

    private GameObject mapButtonFrame;
    private TextMeshProUGUI leaderboardLabel;
    private TextMeshProUGUI levelLabel;
    private Image levelFill;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        LocalizationManager.OnLanguageChanged += RefreshLeaderboardLabel;
        LocalizationManager.OnLanguageChanged += RefreshLevel;
        LocalizationManager.OnLanguageChanged += RefreshWheelLabel;
        PlayerLevel.Changed += RefreshLevel;
        PlayerLevel.XpGained += ShowXpGained;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        LocalizationManager.OnLanguageChanged -= RefreshLeaderboardLabel;
        LocalizationManager.OnLanguageChanged -= RefreshLevel;
        LocalizationManager.OnLanguageChanged -= RefreshWheelLabel;
        PlayerLevel.Changed -= RefreshLevel;
        PlayerLevel.XpGained -= ShowXpGained;
    }

    private void Start() => RefreshLevel();

    private void RefreshLevel()
    {
        if (levelLabel != null) levelLabel.text = LocalizationManager.Get("zek_level_short", PlayerLevel.Level);
        if (levelFill != null) UIFactory.SetProgress(levelFill, PlayerLevel.Progress01);
    }

    // ---------- «+N XP» біля рівня ----------

    private TextMeshProUGUI xpPopup;
    private double xpPopupAmount;
    private float xpPopupTime;
    private const float XpPopupDuration = 1.4f;

    /// <summary>Досвід за покупку, досягнення, завдання тощо: «+N XP» вилітає з плашки рівня (кілька поспіль — додаються).</summary>
    private void ShowXpGained(double amount)
    {
        if (levelLabel == null) return;
        RectTransform chip = levelLabel.transform.parent as RectTransform;
        if (chip == null) return;

        if (xpPopup == null)
        {
            xpPopup = UIFactory.Label(chip, string.Empty, 40f, new Color(0.45f, 0.85f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            xpPopup.name = "XpPopup";
            xpPopup.enableAutoSizing = false;
            xpPopup.textWrappingMode = TextWrappingModes.NoWrap;
            xpPopup.outlineWidth = 0.2f;
            xpPopup.outlineColor = new Color32(20, 30, 50, 255);
            if (levelLabel.font != null) xpPopup.font = levelLabel.font;
            RectTransform rect = xpPopup.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(260f, 60f);
            Canvas popupCanvas = xpPopup.gameObject.AddComponent<Canvas>(); // поверх сусідніх плашок
            popupCanvas.overrideSorting = true;
            popupCanvas.sortingOrder = 50;
        }

        // Якщо попередній підпис ще видно — додаємо до нього
        xpPopupAmount = xpPopupTime > 0f ? xpPopupAmount + amount : amount;
        xpPopupTime = XpPopupDuration;
        xpPopup.text = "+" + NumberFormatter.Format(xpPopupAmount) + " " + LocalizationManager.Get("xp_short");
        xpPopup.gameObject.SetActive(true);
    }

    private void AnimateXpPopup()
    {
        if (xpPopup == null || xpPopupTime <= 0f) return;
        xpPopupTime -= Time.unscaledDeltaTime;
        float t = 1f - Mathf.Clamp01(xpPopupTime / XpPopupDuration);
        xpPopup.rectTransform.anchoredPosition = new Vector2(0f, -10f - 50f * t);
        Color color = xpPopup.color;
        color.a = t < 0.7f ? 1f : Mathf.InverseLerp(1f, 0.7f, t);
        xpPopup.color = color;
        if (xpPopupTime <= 0f) xpPopup.gameObject.SetActive(false);
    }

    private static void OpenAccount()
    {
        if (SettingsUI.IsOpen) return;
        Feedback.Tap(null);
        LeaderboardWindow.OpenAccount();
    }

    private void RefreshLeaderboardLabel()
    {
        if (leaderboardLabel != null) leaderboardLabel.text = LocalizationManager.Get("meta_leaderboard");
    }

    private static void OpenLeaderboard()
    {
        if (SettingsUI.IsOpen) return;
        Feedback.Tap(null);
        MetaUI.Open(new LeaderboardWindow());
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Панель малюється через камеру сцени. Камера в кожній сцені своя, тому після переходу підключаємо нову.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceCamera) return;

        Camera cam = Camera.main;
        if (cam != null) canvas.worldCamera = cam;
        RefreshLevel();
    }

    private static void OpenSettings()
    {
        // Вікно налаштувань живе між сценами, тож відкривається і в'язницях, і на карті
        SettingsUI.Open();
    }

    /// <summary>Показує / ховає кнопку переходу на карту (ховається, поки відкриті налаштування).</summary>
    public void SetMapButtonVisible(bool visible)
    {
        if (mapButtonFrame != null) mapButtonFrame.SetActive(visible);
        else if (mapButton != null) mapButton.SetActive(visible);
    }

    private void SplitIntoOwnCanvas(string childName, bool interactive)
    {
        RectTransform part = FindChild<RectTransform>(childName);
        if (part == null || part.GetComponent<Canvas>() != null) return;

        part.gameObject.AddComponent<Canvas>();
        if (interactive) part.gameObject.AddComponent<GraphicRaycaster>();
    }

    private T FindChild<T>(string childName) where T : Component
    {
        foreach (T component in GetComponentsInChildren<T>(true))
            if (component.name == childName) return component;
        return null;
    }
}
