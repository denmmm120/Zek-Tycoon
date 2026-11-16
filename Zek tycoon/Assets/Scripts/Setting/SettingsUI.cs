using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SettingsUI : MonoBehaviour
{
    /// <summary>SettingsUI поточної сцени (у кожній в'язниці свій).</summary>
    public static SettingsUI Instance { get; private set; }

    /// <summary>Чи відкрита зараз панель налаштувань (поки відкрита — карта не рухається, зеки не натискаються).</summary>
    public static bool IsOpen => IsPanelOpen(Instance) || IsPanelOpen(fallback);

    /// <summary>
    /// SettingsUI, який треба відкривати зараз: свій у поточній сцені, а якщо в сцені його немає (карта) —
    /// запасний, що живе між сценами.
    /// </summary>
    public static SettingsUI Current => Instance != null ? Instance : fallback;

    // Запасна панель: копія панелі налаштувань на власному Canvas, який не знищується при зміні сцени.
    // Створюється з першої ж в'язниці, тож працює і в сценах без SettingsUI.
    private const int FALLBACK_SORTING_ORDER = 30000;
    private static SettingsUI fallback;
    private static bool creatingFallback;
    private bool isFallback;

    private static bool IsPanelOpen(SettingsUI ui) =>
        ui != null && ui.settingsPanel != null && ui.settingsPanel.activeInHierarchy;

    [Header("Головна панель налаштувань")]
    public GameObject settingsPanel;

    [Header("Налаштування звуку")]
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Політика конфіденційності")]
    [Tooltip("Посилання на сторінку Privacy Policy (обов'язково для Google Play / App Store)")]
    public string privacyPolicyUrl = "https://img.magnific.com/free-photo/view-adorable-persian-domestic-cat_23-2151773871.jpg?semt=ais_hybrid&w=740&q=80"; // TODO: замінити на справжню сторінку

    [Header("Вікно підтвердження скидання (опціонально)")]
    public GameObject confirmResetPopup;

    [Header("Мова")]
    [Tooltip("Кнопка перемикання мови. Якщо порожньо — створюється автоматично (копія кнопки Privacy) між Privacy і Reset.")]
    public Button languageButton;

    private TMP_Text languageLabel;
    private GameObject languageList;
    private readonly List<(GameLanguage language, TMP_Text label)> languageItems = new List<(GameLanguage, TMP_Text)>();

    private static readonly Color SelectedLanguageColor = new Color(0.25f, 0.85f, 0.3f);
    private Color normalLanguageColor = Color.white; // колір тексту звичайної кнопки панелі

    [Header("Кнопки переходу, які ховаються, поки відкриті налаштування")]
    [Tooltip("Якщо порожньо — ховаються стрілки цехів (з WorkshopManager) і кнопка карти на верхній панелі")]
    public GameObject[] hideWhileOpen;

    private void Awake()
    {
        if (creatingFallback)
        {
            isFallback = true;
            return;
        }

        Instance = this;
        if (fallback == null) CreateFallback();
    }

    // ---------- Запасна панель для сцен без SettingsUI ----------

    private void CreateFallback()
    {
        if (settingsPanel == null) return;

        Canvas sourceCanvas = settingsPanel.GetComponentInParent<Canvas>(true);
        Canvas rootCanvas = sourceCanvas != null ? sourceCanvas.rootCanvas : null;

        var host = new GameObject("SettingsCanvas (Persistent)",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        host.layer = settingsPanel.layer;
        DontDestroyOnLoad(host);

        Canvas canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = FALLBACK_SORTING_ORDER;

        // Той самий масштаб, що й у рідного Canvas, — панель виглядає так само, як у в'язниці
        CanvasScaler sourceScaler = rootCanvas != null ? rootCanvas.GetComponent<CanvasScaler>() : null;
        if (sourceScaler != null)
        {
            CanvasScaler scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = sourceScaler.uiScaleMode;
            scaler.referenceResolution = sourceScaler.referenceResolution;
            scaler.screenMatchMode = sourceScaler.screenMatchMode;
            scaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;
            scaler.referencePixelsPerUnit = sourceScaler.referencePixelsPerUnit;
            scaler.scaleFactor = sourceScaler.scaleFactor;
        }

        // Повторюємо порожні батьківські об'єкти між Canvas і панеллю, щоб збереглись її розмір і положення
        var chain = new List<RectTransform>();
        for (Transform t = settingsPanel.transform.parent; t != null; t = t.parent)
        {
            if (rootCanvas != null && t == rootCanvas.transform) break;
            if (t is RectTransform rect) chain.Add(rect);
        }
        chain.Reverse();

        Transform parent = host.transform;
        foreach (RectTransform source in chain)
        {
            var copyObject = new GameObject(source.name, typeof(RectTransform));
            copyObject.layer = source.gameObject.layer;

            var copy = (RectTransform)copyObject.transform;
            copy.SetParent(parent, false);
            copy.anchorMin = source.anchorMin;
            copy.anchorMax = source.anchorMax;
            copy.pivot = source.pivot;
            copy.anchoredPosition = source.anchoredPosition;
            copy.sizeDelta = source.sizeDelta;
            copy.localScale = source.localScale;
            parent = copy;
        }

        GameObject panel = Instantiate(settingsPanel, parent, false);
        panel.name = settingsPanel.name;
        panel.SetActive(false);
        LocalizationManager.Localize(panel);

        creatingFallback = true;
        try { fallback = host.AddComponent<SettingsUI>(); }
        finally { creatingFallback = false; }

        fallback.settingsPanel = panel;
        fallback.privacyPolicyUrl = privacyPolicyUrl;
        fallback.RebindPanel();
    }

    // Кнопки й повзунки скопійованої панелі досі викликають SettingsUI сцени, з якої їх скопійовано.
    // Перемикаємо їх на себе.
    private void RebindPanel()
    {
        foreach (Button button in settingsPanel.GetComponentsInChildren<Button>(true))
        {
            UnityEventBase clicked = button.onClick;
            for (int i = 0; i < clicked.GetPersistentEventCount(); i++)
            {
                if (!(clicked.GetPersistentTarget(i) is SettingsUI)) continue;

                UnityAction action = GetAction(clicked.GetPersistentMethodName(i));
                clicked.SetPersistentListenerState(i, UnityEventCallState.Off);
                if (action != null) button.onClick.AddListener(action);
            }
        }

        // Повзунки підключає BindSliders у Start
    }

    // Знаходить повзунки музики та звуків, якщо їх не призначили в інспекторі:
    // спершу за дією, призначеною на повзунок у сцені, потім за назвою об'єкта.
    private void BindSliders()
    {
        if (settingsPanel == null) return;

        foreach (Slider slider in settingsPanel.GetComponentsInChildren<Slider>(true))
        {
            UnityEventBase changed = slider.onValueChanged;
            for (int i = 0; i < changed.GetPersistentEventCount(); i++)
            {
                if (!(changed.GetPersistentTarget(i) is SettingsUI)) continue;

                // Дію зі сцени вимикаємо: Start підпише повзунок сам, інакше гучність записувалась би двічі
                string method = changed.GetPersistentMethodName(i);
                changed.SetPersistentListenerState(i, UnityEventCallState.Off);
                if (method == nameof(SetMusicVolume) && musicSlider == null) musicSlider = slider;
                else if (method == nameof(SetSfxVolume) && sfxSlider == null) sfxSlider = slider;
            }
        }

        foreach (Slider slider in settingsPanel.GetComponentsInChildren<Slider>(true))
        {
            if (slider == musicSlider || slider == sfxSlider) continue;

            string sliderName = slider.name.ToLowerInvariant();
            if (musicSlider == null && sliderName.Contains("mus")) musicSlider = slider;
            else if (sfxSlider == null && (sliderName.Contains("sfx") || sliderName.Contains("sound"))) sfxSlider = slider;
        }
    }

    // Кнопка скидання в сцені може викликати SaveSystem напряму. SaveSystem лежить в іншій сцені (Boot),
    // тож таке посилання не зберігається — перемикаємо кнопку на себе.
    private void BindResetButtons()
    {
        if (settingsPanel == null) return;

        foreach (Button button in settingsPanel.GetComponentsInChildren<Button>(true))
        {
            UnityEventBase clicked = button.onClick;
            for (int i = 0; i < clicked.GetPersistentEventCount(); i++)
            {
                string method = clicked.GetPersistentMethodName(i);
                if (method != nameof(ResetGame) && method != nameof(ResetGameProgress)) continue;

                if (clicked.GetPersistentTarget(i) is SettingsUI) continue; // уже веде на панель налаштувань

                clicked.SetPersistentListenerState(i, UnityEventCallState.Off);
                button.onClick.RemoveListener(AskResetGameProgress);
                button.onClick.AddListener(AskResetGameProgress);
            }
        }
    }

    private static void SetupSlider(Slider slider, float value)
    {
        if (slider == null) return;
        slider.wholeNumbers = false;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
    }

    // Показує на повзунках збережену гучність (на початку гри — 100%)
    private void RefreshSliders()
    {
        SetupSlider(musicSlider, GameAudioSettings.MusicVolume);
        SetupSlider(sfxSlider, GameAudioSettings.SfxVolume);
    }

    private UnityAction GetAction(string method)
    {
        switch (method)
        {
            case nameof(OpenSettings): return OpenSettings;
            case nameof(CloseSettings): return CloseSettings;
            case nameof(OpenPrivacyPolicy): return OpenPrivacyPolicy;
            case nameof(AskResetGameProgress): return AskResetGameProgress;
            case nameof(CancelReset): return CancelReset;
            case nameof(ResetGameProgress): return ResetGameProgress;
            case nameof(ResetGame): return ResetGame;
            case nameof(SwitchLanguage): return SwitchLanguage;
            case nameof(ToggleLanguageList): return ToggleLanguageList;
            default: return null;
        }
    }

    // Запасна панель переживає зміну сцени — закриваємо її, щоб не висіла в новій сцені
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isFallback && IsPanelOpen(this)) CloseSettings();
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        // Сцену закрили з відкритими налаштуваннями — кнопка карти живе між сценами, повертаємо її
        if (PersistentUI.Instance != null) PersistentUI.Instance.SetMapButtonVisible(true);
    }

    private void SetNavigationVisible(bool visible)
    {
        if (hideWhileOpen != null)
            foreach (var go in hideWhileOpen) if (go != null) go.SetActive(visible);

        if (WorkshopManager.Instance != null) WorkshopManager.Instance.SetArrowsVisible(visible);
        if (PersistentUI.Instance != null) PersistentUI.Instance.SetMapButtonVisible(visible);
    }

    private void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (confirmResetPopup != null) confirmResetPopup.SetActive(false);
        SetNavigationVisible(true);
        SetupLanguageButton();

        BindResetButtons();
        BindSliders();
        RefreshSliders();
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(SetMusicVolume);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(SetSfxVolume);
    }

    public void OpenSettings()
    {
        if (settingsPanel == null) return;
        RefreshSliders(); // гучність могли змінити в панелі іншої сцени
        settingsPanel.SetActive(true);
        SetNavigationVisible(false);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (confirmResetPopup != null) confirmResetPopup.SetActive(false);
        CloseLanguageList();
        SetNavigationVisible(true);
    }

    // ---------- Мова ----------

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshLanguageLabel;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshLanguageLabel;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>Перемикає мову на наступну по колу (запасний варіант для власної кнопки без списку).</summary>
    public void SwitchLanguage() => LocalizationManager.NextLanguage();

    private void SetupLanguageButton()
    {
        if (languageButton == null) languageButton = CreateLanguageButton();
        if (languageButton == null) return;

        languageButton.onClick.RemoveListener(ToggleLanguageList);
        languageButton.onClick.AddListener(ToggleLanguageList);

        languageLabel = languageButton.GetComponentInChildren<TMP_Text>(true);
        if (languageLabel != null)
        {
            normalLanguageColor = languageLabel.color;

            // Напис цієї кнопки оновлюємо самі — показує назву поточної мови
            LocalizedText auto = languageLabel.GetComponent<LocalizedText>();
            if (auto != null) DestroyImmediate(auto);

            // Довгий напис стискається, а не вилазить за кнопку
            languageLabel.fontSizeMax = languageLabel.fontSize;
            languageLabel.fontSizeMin = Mathf.Min(8f, languageLabel.fontSize);
            languageLabel.enableAutoSizing = true;
        }
        RefreshLanguageLabel();
    }

    private void RefreshLanguageLabel()
    {
        if (languageLabel != null) languageLabel.text = LocalizationManager.Get("ui_language");

        // У списку поточна мова підсвічена
        foreach (var item in languageItems)
            if (item.label != null)
                item.label.color = item.language == LocalizationManager.CurrentLanguage ? SelectedLanguageColor : normalLanguageColor;
    }

    /// <summary>Відкриває / закриває список мов. Призначено на кнопку мови.</summary>
    public void ToggleLanguageList()
    {
        if (languageList == null) languageList = CreateLanguageList();
        if (languageList == null) return;

        bool show = !languageList.activeSelf;
        languageList.SetActive(show);
        if (show)
        {
            languageList.transform.SetAsLastSibling(); // поверх решти елементів панелі
            RefreshLanguageLabel();
        }
    }

    private void CloseLanguageList()
    {
        if (languageList != null) languageList.SetActive(false);
    }

    private void ChooseLanguage(GameLanguage language)
    {
        LocalizationManager.SetLanguage(language);
        CloseLanguageList();
    }

    // Список будується з копій кнопки мови — по одному пункту на кожну мову з GameLanguage
    private GameObject CreateLanguageList()
    {
        if (languageButton == null) return null;

        const float gap = 12f;
        const float padding = 20f;

        var buttonRect = (RectTransform)languageButton.transform;
        Vector2 itemSize = Vector2.Scale(buttonRect.rect.size, buttonRect.localScale);
        var languages = (GameLanguage[])Enum.GetValues(typeof(GameLanguage));

        var listObject = new GameObject("LanguageList", typeof(RectTransform), typeof(Image));
        listObject.layer = languageButton.gameObject.layer;

        // Список з'являється по центру кнопки мови
        var listRect = (RectTransform)listObject.transform;
        listRect.SetParent(buttonRect.parent, false);
        listRect.anchorMin = buttonRect.anchorMin;
        listRect.anchorMax = buttonRect.anchorMax;
        listRect.pivot = new Vector2(0.5f, 0.5f);
        listRect.anchoredPosition = buttonRect.anchoredPosition
            + Vector2.Scale(new Vector2(0.5f, 0.5f) - buttonRect.pivot, itemSize);
        listRect.sizeDelta = new Vector2(
            itemSize.x + padding * 2f,
            languages.Length * itemSize.y + (languages.Length - 1) * gap + padding * 2f);

        listObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.9f);

        float y = listRect.sizeDelta.y * 0.5f - padding - itemSize.y * 0.5f;
        foreach (GameLanguage language in languages)
        {
            GameObject item = Instantiate(languageButton.gameObject, listRect);
            item.name = "Language_" + language;

            var itemRect = (RectTransform)item.transform;
            itemRect.anchorMin = itemRect.anchorMax = itemRect.pivot = new Vector2(0.5f, 0.5f);
            itemRect.anchoredPosition = new Vector2(0f, y);
            y -= itemSize.y + gap;

            GameLanguage captured = language;
            Button button = item.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => ChooseLanguage(captured));

            TMP_Text label = item.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = LocalizationManager.GetLanguageName(language);
            languageItems.Add((language, label));
        }

        listObject.SetActive(false);
        return listObject;
    }

    // Копіюємо вже наявну кнопку панелі, щоб кнопка мови виглядала так само
    private Button CreateLanguageButton()
    {
        if (settingsPanel == null) return null;

        Button template = FindButton("ButtonPrivase");
        Button reset = FindButton("ButtonReset");
        if (template == null) template = reset;
        if (template == null) return null;

        GameObject copy = Instantiate(template.gameObject, template.transform.parent);
        copy.name = "ButtonLanguage";

        Button button = copy.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent(); // прибираємо дію скопійованої кнопки

        var rect = (RectTransform)copy.transform;
        var templateRect = (RectTransform)template.transform;
        if (reset != null && reset != template)
        {
            // Посередині між Privacy і Reset
            rect.anchoredPosition = (templateRect.anchoredPosition + ((RectTransform)reset.transform).anchoredPosition) * 0.5f;
        }
        else
        {
            rect.anchoredPosition = templateRect.anchoredPosition + new Vector2(0f, templateRect.rect.height * 1.5f);
        }

        return button;
    }

    private Button FindButton(string buttonName)
    {
        foreach (Button b in settingsPanel.GetComponentsInChildren<Button>(true))
            if (b.name == buttonName) return b;
        return null;
    }

    public void SetMusicVolume(float value) => GameAudioSettings.SetMusicVolume(value);

    public void SetSfxVolume(float value) => GameAudioSettings.SetSfxVolume(value);

    public void OpenPrivacyPolicy()
    {
        if (string.IsNullOrWhiteSpace(privacyPolicyUrl))
        {
            Debug.LogWarning("[SettingsUI] Не вказано privacyPolicyUrl");
            return;
        }
        Application.OpenURL(privacyPolicyUrl);
    }

    /// <summary>Показати підтвердження (якщо є), інакше скинути одразу.</summary>
    public void AskResetGameProgress()
    {
        if (confirmResetPopup != null) confirmResetPopup.SetActive(true);
        else ResetGameProgress();
    }

    public void CancelReset()
    {
        if (confirmResetPopup != null) confirmResetPopup.SetActive(false);
    }

    public void ResetGameProgress()
    {
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.ResetGame();
            return;
        }

        // Запасний варіант, якщо SaveSystem немає в сцені
        PlayerPrefs.DeleteAll();
        TutorialManager.OnProgressReset();
        PlayerPrefs.Save();
        foreach (string file in Directory.GetFiles(Application.persistentDataPath, "*.json"))
            File.Delete(file);
        SceneManager.LoadScene(0);
    }

    /// <summary>Залишено для старих кнопок у сценах.</summary>
    public void ResetGame() => ResetGameProgress();
}
