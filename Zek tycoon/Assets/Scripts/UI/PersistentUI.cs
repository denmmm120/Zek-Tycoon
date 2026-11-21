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
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        LocalizationManager.OnLanguageChanged -= RefreshLeaderboardLabel;
        LocalizationManager.OnLanguageChanged -= RefreshLevel;
        LocalizationManager.OnLanguageChanged -= RefreshWheelLabel;
        PlayerLevel.Changed -= RefreshLevel;
    }

    private void Start() => RefreshLevel();

    private void RefreshLevel()
    {
        if (levelLabel != null) levelLabel.text = LocalizationManager.Get("zek_level_short", PlayerLevel.Level);
        if (levelFill != null) UIFactory.SetProgress(levelFill, PlayerLevel.Progress01);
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
