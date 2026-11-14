using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class TutorialStep
{
    public string id;
    [Tooltip("Кнопка, яку має натиснути гравець. Якщо порожньо — крок закривається кнопкою Continue або автоматично.")]
    public Button targetButton;
    public GameObject[] highlightObjects;
    [TextArea] public string message;
}

public class TutorialManager : MonoBehaviour
{
    private const string TUTORIAL_DONE_KEY = "TutorialDone";
    private const string HIGHLIGHT_LAYER = "TutorialHighlight";
    private const int SKIP_BUTTON_ORDER = 4000; // вище за підсвічені об'єкти (у них порядок +1000)
    private const int TOP_PANEL_ORDER = 5000;

    public static TutorialManager Instance { get; private set; }
    public static bool IsActive => Instance != null && Instance.isRunning;

    [Header("UI")]
    [SerializeField] private GameObject overlay;
    [SerializeField] private TextMeshProUGUI hintText;
    [Tooltip("Необов'язкова кнопка для кроків без targetButton")]
    [SerializeField] private Button continueButton;
    [SerializeField] private float autoAdvanceDelay = 3f;
    [Tooltip("Кнопка пропуску туторіалу. Якщо порожньо — створюється автоматично в кутку оверлея.")]
    [SerializeField] private Button skipButton;

    [Header("Steps")]
    [SerializeField] private TutorialStep[] steps;

    private bool isRunning;
    private int stepIndex = -1;
    private Button currentButton;
    private Coroutine autoAdvanceRoutine;
    private bool isQuitting;

    // Верхня панель (PersistentUI) живе між сценами, тому її сортування зберігаємо окремо
    private Canvas topPanelCanvas;
    private string topPanelLayer;
    private int topPanelOrder;

    private readonly List<(Canvas c, string layer, int order, bool ovr)> savedCanvases = new();
    private readonly List<Canvas> addedCanvases = new();
    private readonly List<GraphicRaycaster> addedRaycasters = new();
    private readonly List<(Renderer r, string layer, int order)> savedRenderers = new();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += RefreshTexts;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshTexts;

    // Тексти кроків беруться з бази перекладів за текстом, набраним в інспекторі
    private void RefreshTexts()
    {
        if (!isRunning || steps == null || stepIndex < 0 || stepIndex >= steps.Length) return;
        if (hintText != null) hintText.text = LocalizationManager.TranslateText(steps[stepIndex].message);
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;

        // Гравець пішов зі сцени посеред туторіалу (карта, інша в'язниця) — вдруге не показуємо.
        // Якщо ж гру закрили, туторіал почнеться заново при наступному запуску.
        if (isRunning && !isQuitting)
        {
            isRunning = false;
            PlayerPrefs.SetInt(TUTORIAL_DONE_KEY, 1);
            PlayerPrefs.Save();
        }

        RestoreTopPanel();
    }

    /// <summary>Викликається при скиданні прогресу: після перезавантаження сцени туторіал має початися заново.</summary>
    public static void OnProgressReset()
    {
        if (Instance != null) Instance.isRunning = false;
        PlayerPrefs.DeleteKey(TUTORIAL_DONE_KEY);
    }

    private void Start()
    {
        if (overlay != null) overlay.SetActive(false);
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(false);
            continueButton.onClick.AddListener(NextStep);
        }

        // Туторіал показується лише на початку нової гри або після скидання прогресу
        if (PlayerPrefs.GetInt(TUTORIAL_DONE_KEY, 0) == 1) return;
        StartTutorial();
    }

    public void StartTutorial()
    {
        if (steps == null || steps.Length == 0) return;
        isRunning = true;
        stepIndex = -1;
        if (overlay != null) overlay.SetActive(true);
        RaiseTopPanel();
        SetupSkipButton();
        NextStep();
    }

    public void SkipTutorial()
    {
        if (!isRunning) return;
        ClearStep();
        FinishTutorial();
    }

    private void NextStep()
    {
        if (!isRunning) return;

        ClearStep();
        stepIndex++;

        if (stepIndex >= steps.Length)
        {
            FinishTutorial();
            return;
        }

        TutorialStep step = steps[stepIndex];
        if (hintText != null) hintText.text = LocalizationManager.TranslateText(step.message);
        HighlightWorld(step.highlightObjects);

        currentButton = step.targetButton;
        if (currentButton != null)
        {
            HighlightUI(currentButton.gameObject);
            currentButton.onClick.AddListener(OnTargetClicked);
        }
        else if (continueButton != null)
        {
            continueButton.gameObject.SetActive(true);
            HighlightUI(continueButton.gameObject);
        }
        else
        {
            // Немає на що натискати — інакше туторіал завис би назавжди
            autoAdvanceRoutine = StartCoroutine(AutoAdvance());
        }
    }

    private IEnumerator AutoAdvance()
    {
        yield return new WaitForSeconds(autoAdvanceDelay);
        autoAdvanceRoutine = null;
        NextStep();
    }

    private void OnTargetClicked()
    {
        // Кнопка виконує свою звичайну дію + ми йдемо до наступного кроку
        NextStep();
    }

    private void ClearStep()
    {
        if (currentButton != null)
            currentButton.onClick.RemoveListener(OnTargetClicked);
        currentButton = null;

        if (autoAdvanceRoutine != null)
        {
            StopCoroutine(autoAdvanceRoutine);
            autoAdvanceRoutine = null;
        }

        if (continueButton != null) continueButton.gameObject.SetActive(false);

        RestoreCanvases();
        RestoreRenderers();
    }

    private void FinishTutorial()
    {
        isRunning = false;
        if (overlay != null) overlay.SetActive(false);
        RestoreTopPanel();
        PlayerPrefs.SetInt(TUTORIAL_DONE_KEY, 1);
        PlayerPrefs.Save();
    }

    // ---------- Верхня панель ----------

    // Оверлей і підсвічені об'єкти не повинні перекривати верхню панель з грошима
    private void RaiseTopPanel()
    {
        if (topPanelCanvas != null) return;

        PersistentUI topPanel = FindAnyObjectByType<PersistentUI>();
        if (topPanel == null) return;

        topPanelCanvas = topPanel.GetComponent<Canvas>();
        if (topPanelCanvas == null) return;

        topPanelLayer = topPanelCanvas.sortingLayerName;
        topPanelOrder = topPanelCanvas.sortingOrder;
        topPanelCanvas.sortingLayerName = HIGHLIGHT_LAYER;
        topPanelCanvas.sortingOrder = TOP_PANEL_ORDER;
    }

    private void RestoreTopPanel()
    {
        if (topPanelCanvas != null)
        {
            topPanelCanvas.sortingLayerName = topPanelLayer;
            topPanelCanvas.sortingOrder = topPanelOrder;
        }
        topPanelCanvas = null;
    }

    // ---------- Кнопка Skip ----------

    private void SetupSkipButton()
    {
        if (skipButton == null) skipButton = CreateSkipButton();
        if (skipButton == null) return;

        skipButton.gameObject.SetActive(true);
        skipButton.onClick.RemoveListener(SkipTutorial);
        skipButton.onClick.AddListener(SkipTutorial);

        // Власний Canvas поверх підсвічених об'єктів, щоб кнопку завжди було видно і можна було натиснути
        Canvas canvas = skipButton.GetComponent<Canvas>();
        if (canvas == null) canvas = skipButton.gameObject.AddComponent<Canvas>();
        if (canvas == null) return;
        canvas.overrideSorting = true;
        canvas.sortingLayerName = HIGHLIGHT_LAYER;
        canvas.sortingOrder = SKIP_BUTTON_ORDER;
        if (skipButton.GetComponent<GraphicRaycaster>() == null)
            skipButton.gameObject.AddComponent<GraphicRaycaster>();
    }

    private Button CreateSkipButton()
    {
        if (overlay == null) return null;

        var buttonObject = new GameObject("ButtonSkipTutorial", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.layer = overlay.layer;

        var rect = (RectTransform)buttonObject.transform;
        rect.SetParent(overlay.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f); // правий нижній кут
        rect.anchoredPosition = new Vector2(-20f, 20f);
        rect.sizeDelta = new Vector2(180f, 70f);

        var background = buttonObject.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.75f);

        var labelObject = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.layer = overlay.layer;

        var labelRect = (RectTransform)labelObject.transform;
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

        var label = labelObject.GetComponent<TextMeshProUGUI>();
        if (hintText != null && hintText.font != null) label.font = hintText.font;
        label.text = LocalizationManager.Get("ui_skip");
        labelObject.AddComponent<LocalizedText>().SetKey("ui_skip");
        label.fontSize = 36f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        return button;
    }

    // ---------- Підсвічування UI ----------

    private void HighlightUI(GameObject target)
    {
        Canvas ownCanvas = target.GetComponent<Canvas>();
        Canvas parentCanvas = ownCanvas != null ? ownCanvas : target.GetComponentInParent<Canvas>();

        if (parentCanvas != null && !parentCanvas.isRootCanvas)
        {
            // Вкладений Canvas: тимчасово піднімаємо його
            SaveAndRaise(parentCanvas);
            return;
        }

        // Власного Canvas немає: додаємо тимчасовий
        Canvas c = target.AddComponent<Canvas>();
        if (c == null) return;
        addedCanvases.Add(c);
        SaveAndRaise(c);

        if (target.GetComponent<GraphicRaycaster>() == null)
            addedRaycasters.Add(target.AddComponent<GraphicRaycaster>());
    }

    private void SaveAndRaise(Canvas c)
    {
        savedCanvases.Add((c, c.sortingLayerName, c.sortingOrder, c.overrideSorting));
        c.overrideSorting = true;
        c.sortingLayerName = HIGHLIGHT_LAYER;
        c.sortingOrder = 0;
    }

    private void RestoreCanvases()
    {
        foreach (var s in savedCanvases)
        {
            if (s.c == null) continue;
            s.c.sortingLayerName = s.layer;
            s.c.sortingOrder = s.order;
            s.c.overrideSorting = s.ovr;
        }
        savedCanvases.Clear();

        // GraphicRaycaster залежить від Canvas, тому прибираємо його першим і одразу
        foreach (var r in addedRaycasters)
            if (r != null) DestroyImmediate(r);
        addedRaycasters.Clear();

        foreach (var c in addedCanvases)
            if (c != null) Destroy(c);
        addedCanvases.Clear();
    }

    // ---------- Підсвічування об'єктів світу ----------

    private void HighlightWorld(GameObject[] objects)
    {
        if (objects == null) return;
        foreach (var obj in objects)
        {
            if (obj == null) continue;
            foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
            {
                savedRenderers.Add((r, r.sortingLayerName, r.sortingOrder));
                r.sortingLayerName = HIGHLIGHT_LAYER; // окремий верхній Sorting Layer
                r.sortingOrder += 1000;               // зберігає порядок усередині об'єкта
            }
        }
    }

    private void RestoreRenderers()
    {
        foreach (var s in savedRenderers)
        {
            if (s.r == null) continue;
            s.r.sortingLayerName = s.layer;
            s.r.sortingOrder = s.order;
        }
        savedRenderers.Clear();
    }
}
