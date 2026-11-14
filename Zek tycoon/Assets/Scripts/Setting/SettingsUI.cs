using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SettingsUI : MonoBehaviour
{
    /// <summary>SettingsUI поточної сцени (у кожній в'язниці свій).</summary>
    public static SettingsUI Instance { get; private set; }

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

    [Header("Кнопки переходу, які ховаються, поки відкриті налаштування")]
    [Tooltip("Якщо порожньо — ховаються стрілки цехів (з WorkshopManager) і кнопка карти на верхній панелі")]
    public GameObject[] hideWhileOpen;

    private void Awake()
    {
        Instance = this;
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

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(GameAudioSettings.MusicVolume);
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(GameAudioSettings.SfxVolume);
            sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        }
    }

    public void OpenSettings()
    {
        if (settingsPanel == null) return;
        settingsPanel.SetActive(true);
        SetNavigationVisible(false);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (confirmResetPopup != null) confirmResetPopup.SetActive(false);
        SetNavigationVisible(true);
    }

    // ---------- Мова ----------

    private void OnEnable() => LocalizationManager.OnLanguageChanged += RefreshLanguageLabel;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshLanguageLabel;

    /// <summary>Перемикає мову на наступну. Можна призначити на власну кнопку.</summary>
    public void SwitchLanguage() => LocalizationManager.NextLanguage();

    private void SetupLanguageButton()
    {
        if (languageButton == null) languageButton = CreateLanguageButton();
        if (languageButton == null) return;

        languageButton.onClick.RemoveListener(SwitchLanguage);
        languageButton.onClick.AddListener(SwitchLanguage);

        languageLabel = languageButton.GetComponentInChildren<TMP_Text>(true);
        if (languageLabel != null)
        {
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
