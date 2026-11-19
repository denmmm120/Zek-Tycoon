using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    private const string TUTORIAL_DONE_KEY = "TutorialDone";
    private const string TUTORIAL_STEP_KEY = "TutorialStep";
    private const string HIGHLIGHT_LAYER = "TutorialHighlight";
    private const int FRONT_LAYER_ORDER = 3000;
    private const int SKIP_BUTTON_ORDER = 4000;
    private const int TOP_PANEL_ORDER = 5000;

    private const float POINTER_GAP = 10f;        // відступ стрілки від цілі (у пікселях Canvas)
    private const float POINTER_WORLD_GAP = 34f;  // над об'єктом світу ще є напис рівня
    private const float POINTER_BOB = 14f;        // наскільки стрілка «стрибає»
    private const float POINTER_BOB_SPEED = 4f;

    public static TutorialManager Instance { get; private set; }
    public static bool IsActive => Instance != null && Instance.isRunning;

    /// <summary>Затемнення туторіалу, поки він іде (інакше null). Камера дозволяє скролити крізь нього.</summary>
    public static Transform OverlayRoot =>
        IsActive && Instance.overlay != null ? Instance.overlay.transform : null;

    [Header("UI")]
    [Tooltip("Повноекранне затемнення. Його Image вмикається лише на кроках, де треба натиснути конкретну кнопку.")]
    [SerializeField] private GameObject overlay;
    [SerializeField] private TextMeshProUGUI hintText;
    [Tooltip("Кнопка пропуску туторіалу. Якщо порожньо — створюється автоматично в кутку оверлея.")]
    [SerializeField] private Button skipButton;

    private enum Mode { None, Wait, Point, Focus, Tap }

    private class Step
    {
        public string textKey;               // підказка, коли можна діяти
        public string waitKey;               // підказка, поки збираємо гроші: {0} — є, {1} — треба
        public Func<double> cost;            // скільки грошей потрібно для кроку (null — не потрібно)
        public Func<bool> done;              // крок виконано (null — виконується натисканням кнопки)
        public Func<Button> button;          // кнопка, яку треба натиснути (екран затемнюється)
        public Func<Transform> worldTarget;  // об'єкт світу, на який показує стрілка (без затемнення)
        public Func<bool> hidePointer;       // коли стрілку треба сховати (наприклад, відкрита панель)
        public Action prepare;               // що зробити перед показом кнопки (наприклад, повернути камеру до цеху)
        public bool tapToContinue;           // інформаційний крок: далі — дотиком будь-де
        public string barButton;             // кнопка нижньої панелі (MetaUI), на яку показує стрілка
        public Func<object[]> textArgs;      // значення для підстановки в текст підказки
        public Func<Transform> uiTarget;     // елемент інтерфейсу поверх гри, на який показує стрілка (кнопка «Лови!»)
    }

    /// <summary>Чи показувати нижню панель кнопок під час поточного кроку (кроки про досягнення, бусти, престиж).</summary>
    public static bool ShowsMetaBar =>
        IsActive && Instance.stepIndex >= 0 && Instance.stepIndex < Instance.steps.Count &&
        !string.IsNullOrEmpty(Instance.steps[Instance.stepIndex].barButton);

    private readonly List<Step> steps = new List<Step>();
    private bool isRunning;
    private int stepIndex;
    private Mode mode = Mode.None;
    private Button currentButton;
    private bool targetClicked;
    private string shownText;
    private ZekWorker escapee;   // зек, який тікає на показовому кроці
    private bool escapeStarted;
    private ZekWorker catchZek;  // зек, якого вчимося ловити
    private bool catchSucceeded;

    private Image dimImage;
    private GameObject tapCatcher;
    private RectTransform overlayRect;
    private RectTransform frontLayer;
    private RectTransform pointer;
    private Camera uiCamera;
    private readonly Vector3[] corners = new Vector3[4];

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

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshText;
        ZekWorker.Caught += OnZekCaught;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshText;
        ZekWorker.Caught -= OnZekCaught;
    }

    private void OnZekCaught(ZekWorker zek)
    {
        if (zek != null && zek == catchZek) catchSucceeded = true;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        RestoreTopPanel();
    }

    /// <summary>Позначає туторіал пройденим (прогрес гравця відновлено з хмари).</summary>
    public static void MarkDone()
    {
        if (Instance != null) Instance.isRunning = false;
        PlayerPrefs.SetInt(TUTORIAL_DONE_KEY, 1);
        PlayerPrefs.DeleteKey(TUTORIAL_STEP_KEY);
        PlayerPrefs.Save();
    }

    /// <summary>Викликається при скиданні прогресу: після перезавантаження сцени туторіал має початися заново.</summary>
    public static void OnProgressReset()
    {
        if (Instance != null) Instance.isRunning = false;
        PlayerPrefs.DeleteKey(TUTORIAL_DONE_KEY);
        PlayerPrefs.DeleteKey(TUTORIAL_STEP_KEY);
    }

    private void Start()
    {
        if (overlay != null) overlay.SetActive(false);

        // Туторіал показується лише на початку нової гри або після скидання прогресу
        if (PlayerPrefs.GetInt(TUTORIAL_DONE_KEY, 0) == 1) return;
        StartTutorial();
    }

    public void StartTutorial()
    {
        if (overlay == null) return;

        BuildSteps();
        SetupOverlay();
        SetupSkipButton();

        stepIndex = Mathf.Clamp(PlayerPrefs.GetInt(TUTORIAL_STEP_KEY, 0), 0, steps.Count - 1);
        mode = Mode.None;
        isRunning = true;
        overlay.SetActive(true);
        GameAnalytics.Event("tutorial_step", ("step", stepIndex + 1), ("step_id", CurrentStepId));
        // Сам крок показується в Update — до того часу цехи вже завантажили збереження
    }

    public void SkipTutorial()
    {
        if (!isRunning) return;
        GameAnalytics.Event("tutorial_skipped", ("step", stepIndex + 1), ("step_id", CurrentStepId));
        FinishTutorial();
    }

    private string CurrentStepId =>
        stepIndex >= 0 && stepIndex < steps.Count && steps[stepIndex] != null ? steps[stepIndex].textKey : string.Empty;

    // ---------- Сценарій ----------

    private static Workshop FirstWorkshop =>
        WorkshopManager.Instance != null ? WorkshopManager.Instance.FirstWorkshop : null;

    private static Conveyor FirstConveyor
    {
        get
        {
            Workshop workshop = FirstWorkshop;
            return workshop != null && workshop.conveyors.Count > 0 ? workshop.conveyors[0] : null;
        }
    }

    private static Button RunButton
    {
        get
        {
            Conveyor conveyor = FirstConveyor;
            return conveyor != null && conveyor.workButton != null ? conveyor.workButton.GetComponent<Button>() : null;
        }
    }

    private static void ShowFirstWorkshop()
    {
        if (WorkshopManager.Instance != null) WorkshopManager.Instance.ShowWorkshop(0);
    }

    private void BuildSteps()
    {
        steps.Clear();

        // 0. Привітання
        steps.Add(new Step { textKey = "tutorial_intro", tapToContinue = true });

        // 1. Перша ходка
        steps.Add(new Step
        {
            textKey = "tutorial_run",
            prepare = ShowFirstWorkshop,
            button = () => RunButton,
            // З охоронцем кнопки запуску вже немає — зеки працюють самі
            done = () => targetClicked || (FirstWorkshop != null && FirstWorkshop.HasGuard)
        });

        // 2. Назбирати на другу лінію і купити її
        steps.Add(new Step
        {
            waitKey = "tutorial_line_wait",
            textKey = "tutorial_line_buy",
            cost = () => ConveyorManager.Instance != null ? ConveyorManager.Instance.GetPriceFor(FirstWorkshop) : 0,
            prepare = ShowFirstWorkshop,
            button = () => ConveyorManager.Instance != null && ConveyorManager.Instance.buyButton != null
                ? ConveyorManager.Instance.buyButton.GetComponent<Button>() : null,
            done = () => FirstWorkshop != null && FirstWorkshop.conveyors.Count > 1
        });

        // 3. Покращити зека (панель відкривається дотиком до нього, тому екран не затемнюємо)
        steps.Add(new Step
        {
            waitKey = "tutorial_upgrade_wait",
            textKey = "tutorial_upgrade",
            cost = GetZekUpgradeCost,
            worldTarget = () => FirstConveyor != null && FirstConveyor.worker != null ? FirstConveyor.worker.transform : null,
            hidePointer = () => ZekUpgradeUI.IsOpen,
            // Чекаємо, поки гравець закриє панель, — інакше він не побачить, що буде далі
            done = () => FindUpgradedZek(out bool skip) != null && !ZekUpgradeUI.IsOpen || skip
        });

        // 4. Щойно покращений зек тікає. Випадкових втеч під час туторіалу немає (ZekWorker), це єдина.
        escapee = null;
        escapeStarted = false;
        steps.Add(new Step
        {
            textKey = "tutorial_escape",
            worldTarget = () => escapee != null ? escapee.transform : null,
            done = UpdateEscape
        });

        // 5. Пояснюємо, що сталося: на місці втікача — новачок першого рівня
        steps.Add(new Step { textKey = "tutorial_escape_info", tapToContinue = true });

        // 5а. Тікає ще один — тепер гравець ловить його кнопкою «Лови!». Не встиг — він тікає знову, поки не спіймає.
        catchZek = null;
        catchSucceeded = false;
        steps.Add(new Step
        {
            textKey = "tutorial_catch",
            uiTarget = MetaUI.GetCatchButton,
            done = UpdateCatchLesson
        });

        // 6. Найняти охоронця
        steps.Add(new Step
        {
            waitKey = "tutorial_guard_wait",
            textKey = "tutorial_guard_hire",
            cost = () => GuardHire.Instance != null ? GuardHire.Instance.GetHireCost(FirstWorkshop) : 0,
            prepare = ShowFirstWorkshop,
            button = () =>
            {
                Workshop workshop = FirstWorkshop;
                WorkshopGuardSlot slot = workshop != null ? workshop.GetComponentInChildren<WorkshopGuardSlot>(true) : null;
                return slot != null ? slot.HireButton : null;
            },
            done = () => FirstWorkshop != null && FirstWorkshop.HasGuard
        });

        // 7–9. Нижня панель: досягнення, бусти, престиж (стрілка показує на відповідну кнопку)
        steps.Add(new Step { textKey = "tutorial_achievements", tapToContinue = true, barButton = "achievements" });
        steps.Add(new Step { textKey = "tutorial_boosts", tapToContinue = true, barButton = "boosts" });
        steps.Add(new Step
        {
            textKey = "tutorial_prestige",
            tapToContinue = true,
            barButton = "prestige",
            textArgs = () => new object[] { Mathf.RoundToInt(GameBalance.Default.prestigeBonusPerPoint * 100f) }
        });

        // 10. Що далі
        steps.Add(new Step { textKey = "tutorial_outro", tapToContinue = true });
    }

    // Урок «спіймай зека»: запускає втечу, яку можна зупинити. Крок закінчується, коли зека спіймано.
    private bool UpdateCatchLesson()
    {
        if (catchSucceeded) return true;
        if (catchZek != null && catchZek.IsEscaping) return false; // біжить — чекаємо на гравця

        Workshop workshop = FirstWorkshop;
        if (workshop == null) return false;

        ZekWorker runner = null;
        foreach (Conveyor conveyor in workshop.conveyors)
            if (conveyor != null && conveyor.worker != null && !conveyor.worker.IsEscaping && conveyor.worker.isActiveAndEnabled)
            {
                runner = conveyor.worker;
                break;
            }
        if (runner == null) return false;

        ShowFirstWorkshop();
        catchZek = runner;
        runner.ForceEscape(true);
        return false;
    }

    // Запускає показову втечу і чекає, поки на місце втікача приведуть новачка
    private bool UpdateEscape()
    {
        if (!escapeStarted)
        {
            escapee = FindUpgradedZek(out _);
            if (escapee == null) return true; // покращеного зека немає — показувати нічого, йдемо далі

            escapee.ForceEscape();
            escapeStarted = true;
            return false;
        }

        return escapee == null || escapee.currentState != ZekWorker.WorkerState.Escaping;
    }

    private static double GetZekUpgradeCost()
    {
        ZekLevelsData database = ZekUpgradeUI.Database;
        if (database == null || database.MaxLevel < 2) return 0;
        return database.levels[1].upgradeCost * PrisonConfigurator.CostMultiplier;
    }

    /// <summary>Покращений зек першого цеху. skip = true, якщо покращувати нічим (немає бази рівнів) і крок треба пропустити.</summary>
    private static ZekWorker FindUpgradedZek(out bool skip)
    {
        ZekLevelsData database = ZekUpgradeUI.Database;
        skip = database == null || database.MaxLevel < 2;
        if (skip) return null;

        Workshop workshop = FirstWorkshop;
        if (workshop == null) return null;

        foreach (Conveyor conveyor in workshop.conveyors)
            if (conveyor != null && conveyor.worker != null && conveyor.worker.level > 1) return conveyor.worker;
        return null;
    }

    // ---------- Хід туторіалу ----------

    private void Update()
    {
        if (!isRunning) return;

        Step step = steps[stepIndex];

        bool done = step.done != null ? step.done() : targetClicked;
        if (done)
        {
            NextStep();
            return;
        }

        Mode wanted = GetMode(step);
        if (wanted != mode) EnterMode(step, wanted);

        UpdateText(step);
        UpdatePointer(step);
        UpdateRunPulses();
    }

    // Усі кнопки RUN у цеху пульсують, поки їхній зек чекає команди, — не лише перша
    private readonly HashSet<Transform> runPulses = new HashSet<Transform>();
    private readonly HashSet<Transform> wantedRunPulses = new HashSet<Transform>();

    private void UpdateRunPulses()
    {
        wantedRunPulses.Clear();
        Workshop workshop = isRunning && WorkshopManager.Instance != null ? WorkshopManager.Instance.CurrentWorkshop : null;
        if (workshop != null)
        {
            foreach (Conveyor conveyor in workshop.conveyors)
            {
                if (conveyor == null || conveyor.workButton == null || !conveyor.workButton.activeInHierarchy) continue;
                if (conveyor.worker == null || conveyor.worker.currentState != ZekWorker.WorkerState.Waiting) continue;
                wantedRunPulses.Add(conveyor.workButton.transform);
            }
        }

        foreach (Transform button in runPulses)
            if (button != null && button != pulseTarget && !wantedRunPulses.Contains(button)) PulseScale.End(button);
        foreach (Transform button in wantedRunPulses) PulseScale.Begin(button);

        runPulses.Clear();
        runPulses.UnionWith(wantedRunPulses);
    }

    private void StopRunPulses()
    {
        foreach (Transform button in runPulses)
            if (button != null) PulseScale.End(button);
        runPulses.Clear();
    }

    private Mode GetMode(Step step)
    {
        if (step.tapToContinue) return Mode.Tap;

        if (step.cost != null && EconomyManager.Instance != null && EconomyManager.Instance.money < step.cost())
            return Mode.Wait;

        if (step.button != null)
        {
            // Кнопки зараз немає на екрані — не затемнюємо, щоб гравець не застряг
            Button button = step.button();
            return button != null && button.gameObject.activeInHierarchy ? Mode.Focus : Mode.Wait;
        }
        return Mode.Point;
    }

    private void EnterMode(Step step, Mode newMode)
    {
        ClearHighlights();
        mode = newMode;

        bool dim = newMode == Mode.Focus || newMode == Mode.Tap;
        if (dimImage != null) dimImage.enabled = dim;
        if (tapCatcher != null) tapCatcher.SetActive(newMode == Mode.Tap);
        if (dim) RaiseTopPanel(); else RestoreTopPanel();

        if (newMode == Mode.Focus)
        {
            step.prepare?.Invoke();
            currentButton = step.button();
            if (currentButton != null)
            {
                ScrollTo(currentButton.transform);
                HighlightUI(currentButton.gameObject);
                currentButton.onClick.AddListener(OnTargetClicked);

                // Разом із кнопкою запуску підсвічуємо і сам конвеєр
                Conveyor conveyor = currentButton.GetComponentInParent<Conveyor>();
                if (conveyor != null) HighlightWorld(conveyor.gameObject);
            }
        }

        shownText = null; // текст оновиться в цьому ж кадрі
    }

    private void OnTargetClicked() => targetClicked = true;

    private void OnTapAnywhere()
    {
        if (isRunning && mode == Mode.Tap) NextStep();
    }

    private void NextStep()
    {
        ClearHighlights();
        targetClicked = false;
        mode = Mode.None;
        stepIndex++;

        if (stepIndex >= steps.Count)
        {
            GameAnalytics.Event("tutorial_completed");
            FinishTutorial();
            return;
        }

        PlayerPrefs.SetInt(TUTORIAL_STEP_KEY, stepIndex);
        PlayerPrefs.Save();
        GameAnalytics.Event("tutorial_step", ("step", stepIndex + 1), ("step_id", CurrentStepId));
    }

    private void FinishTutorial()
    {
        ClearHighlights();
        StopRunPulses();
        isRunning = false;
        mode = Mode.None;
        if (overlay != null) overlay.SetActive(false);
        RestoreTopPanel();
        PlayerPrefs.SetInt(TUTORIAL_DONE_KEY, 1);
        PlayerPrefs.DeleteKey(TUTORIAL_STEP_KEY);
        PlayerPrefs.Save();
    }

    private void ClearHighlights()
    {
        if (currentButton != null) currentButton.onClick.RemoveListener(OnTargetClicked);
        currentButton = null;
        SetPulseTarget(null);

        RestoreCanvases();
        RestoreRenderers();
    }

    // ---------- Текст підказки ----------

    private void RefreshText() => shownText = null;

    private void UpdateText(Step step)
    {
        if (hintText == null) return;

        string text;
        if (mode == Mode.Wait && !string.IsNullOrEmpty(step.waitKey) && step.cost != null)
        {
            double money = EconomyManager.Instance != null ? EconomyManager.Instance.money : 0;
            text = LocalizationManager.Get(step.waitKey,
                NumberFormatter.Format(Math.Floor(money)), NumberFormatter.Format(step.cost()));
        }
        else
        {
            text = step.textArgs != null
                ? LocalizationManager.Get(step.textKey, step.textArgs())
                : LocalizationManager.Get(step.textKey);
            if (mode == Mode.Tap)
                text += "\n<size=65%><color=#FFD95A>" + LocalizationManager.Get("tutorial_tap") + "</color></size>";
        }

        if (text == shownText) return;
        shownText = text;
        hintText.text = text;
    }

    // ---------- Оверлей: затемнення, підказка, стрілка ----------

    private void SetupOverlay()
    {
        if (overlayRect != null) return; // уже налаштовано

        overlayRect = overlay.transform as RectTransform;
        dimImage = overlay.GetComponent<Image>();
        if (dimImage != null) dimImage.enabled = false;

        Canvas canvas = overlay.GetComponentInParent<Canvas>(true);
        Canvas root = canvas != null ? canvas.rootCanvas : null;
        uiCamera = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;

        frontLayer = CreateFrontLayer();
        SetupHint();
        CreateTapCatcher();
        CreatePointer();
    }

    // Підказка і стрілка лежать на власному Canvas поверх затемнення та підсвічених об'єктів —
    // інакше підсвічений конвеєр малюється поверх тексту. Натискань цей Canvas не перехоплює.
    private RectTransform CreateFrontLayer()
    {
        var layerObject = new GameObject("TutorialFront", typeof(RectTransform), typeof(Canvas));
        layerObject.layer = overlay.layer;

        var rect = (RectTransform)layerObject.transform;
        rect.SetParent(overlay.transform, false);
        Stretch(rect, Vector2.zero, Vector2.one);

        var canvas = layerObject.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerName = HIGHLIGHT_LAYER;
        canvas.sortingOrder = FRONT_LAYER_ORDER;
        return rect;
    }

    // Підказка — смуга у вільній частині екрана (небо між назвою цеху і будівлею) на темній підкладці
    private void SetupHint()
    {
        if (hintText == null) return;

        Vector2 anchorMin = new Vector2(0.05f, 0.61f);
        Vector2 anchorMax = new Vector2(0.95f, 0.73f);

        var backgroundObject = new GameObject("HintBackground", typeof(RectTransform), typeof(Image));
        backgroundObject.layer = overlay.layer;
        var backgroundRect = (RectTransform)backgroundObject.transform;
        backgroundRect.SetParent(frontLayer, false);
        hintText.rectTransform.SetParent(frontLayer, false);
        Stretch(backgroundRect, anchorMin, anchorMax);

        var background = backgroundObject.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.78f);
        background.raycastTarget = false;

        Stretch(hintText.rectTransform, anchorMin, anchorMax);
        hintText.raycastTarget = false; // крізь підказку можна і натискати, і скролити
        hintText.richText = true;
        hintText.color = Color.white;
        hintText.alignment = TextAlignmentOptions.Center;
        hintText.textWrappingMode = TextWrappingModes.Normal;
        hintText.margin = new Vector4(18f, 10f, 18f, 10f);
        hintText.fontSizeMin = 14f;
        hintText.fontSizeMax = 40f;
        hintText.enableAutoSizing = true;
        hintText.text = string.Empty;
    }

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    // Невидима кнопка на весь екран для кроків «торкніться, щоб продовжити»
    private void CreateTapCatcher()
    {
        tapCatcher = new GameObject("TapCatcher", typeof(RectTransform), typeof(Image), typeof(Button));
        tapCatcher.layer = overlay.layer;

        var rect = (RectTransform)tapCatcher.transform;
        rect.SetParent(overlay.transform, false);
        rect.SetAsFirstSibling(); // під підказкою і кнопкою Skip
        Stretch(rect, Vector2.zero, Vector2.one);

        var image = tapCatcher.GetComponent<Image>();
        image.color = Color.clear;

        var button = tapCatcher.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(OnTapAnywhere);

        tapCatcher.SetActive(false);
    }

    private void CreatePointer()
    {
        var pointerObject = new GameObject("TutorialPointer", typeof(RectTransform), typeof(TutorialPointerGraphic), typeof(Outline));
        pointerObject.layer = overlay.layer;

        pointer = (RectTransform)pointerObject.transform;
        pointer.SetParent(frontLayer, false);
        pointer.anchorMin = pointer.anchorMax = new Vector2(0.5f, 0.5f);
        pointer.pivot = new Vector2(0.5f, 0f); // вістря стрілки — внизу
        pointer.sizeDelta = new Vector2(46f, 38f);

        var graphic = pointerObject.GetComponent<TutorialPointerGraphic>();
        graphic.color = new Color(1f, 0.85f, 0.25f);
        graphic.raycastTarget = false;

        var outline = pointerObject.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        pointerObject.SetActive(false);
    }

    private Transform GetPointerTarget(Step step)
    {
        if (step.hidePointer != null && step.hidePointer()) return null;

        if (step.uiTarget != null) return step.uiTarget();
        if (!string.IsNullOrEmpty(step.barButton)) return MetaUI.GetBarButton(step.barButton);

        switch (mode)
        {
            case Mode.Focus:
                return currentButton != null ? currentButton.transform : null;
            case Mode.Point:
                return step.worldTarget != null ? step.worldTarget() : null;
            case Mode.Wait:
                // Поки збираємо гроші, показуємо на кнопку запуску, коли зек чекає команди
                Conveyor conveyor = FirstConveyor;
                Button run = RunButton;
                bool idle = conveyor != null && conveyor.worker != null &&
                            conveyor.worker.currentState == ZekWorker.WorkerState.Waiting;
                return idle && run != null ? run.transform : null;
            default:
                return null;
        }
    }

    // Кнопка, на яку показує стрілка, ще й «пульсує» — так одразу видно, що натискати
    private Transform pulseTarget;

    private void SetPulseTarget(Transform target)
    {
        if (target == pulseTarget) return;
        if (pulseTarget != null && !runPulses.Contains(pulseTarget)) PulseScale.End(pulseTarget);
        pulseTarget = target;
        PulseScale.Begin(pulseTarget);
    }

    // Кнопка в світі гри (нова лінія під конвеєрами) може бути нижче екрана — прокручуємо камеру до неї
    private static void ScrollTo(Transform target)
    {
        if (target == null) return;
        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.rootCanvas.renderMode != RenderMode.WorldSpace) return;

        CameraController cameraController = FindAnyObjectByType<CameraController>();
        if (cameraController != null) cameraController.FocusOnY(target.position.y);
    }

    private void UpdatePointer(Step step)
    {
        if (pointer == null || overlayRect == null) return;

        Transform target = GetPointerTarget(step);
        Camera cam = Camera.main;
        bool visible = target != null && target.gameObject.activeInHierarchy && cam != null;
        if (pointer.gameObject.activeSelf != visible) pointer.gameObject.SetActive(visible);
        SetPulseTarget(visible && target is RectTransform ? target : null);
        if (!visible) return;

        float gap = POINTER_GAP;
        Vector3 world;
        if (target is RectTransform rect)
        {
            rect.GetWorldCorners(corners);
            world = (corners[1] + corners[2]) * 0.5f; // середина верхнього краю
        }
        else
        {
            Renderer targetRenderer = target.GetComponent<Renderer>();
            if (targetRenderer == null) targetRenderer = target.GetComponentInChildren<Renderer>();
            world = targetRenderer != null
                ? new Vector3(targetRenderer.bounds.center.x, targetRenderer.bounds.max.y, target.position.z)
                : target.position;
            gap = POINTER_WORLD_GAP;
        }

        // Кнопки нижньої панелі лежать на Canvas поверх екрана (Overlay) — їхні координати вже екранні
        Canvas targetCanvas = target.GetComponentInParent<Canvas>();
        bool overlay = targetCanvas != null && targetCanvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(overlay ? null : cam, world);
        if (overlay) gap += 24f; // стрілка має бути над панеллю, а не під нею
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screen, uiCamera, out Vector2 local)) return;

        float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * POINTER_BOB_SPEED)) * POINTER_BOB;
        pointer.localPosition = new Vector3(local.x, local.y + gap + bob, 0f);
    }

    // ---------- Верхня панель ----------

    // Затемнення і підсвічені об'єкти не повинні перекривати верхню панель з грошима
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
        // Угорі праворуч, одразу під верхньою панеллю (вона займає приблизно верхні 22% екрана)
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.775f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-16f, 0f);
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

    private void HighlightWorld(GameObject obj)
    {
        if (obj == null) return;
        foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
        {
            savedRenderers.Add((r, r.sortingLayerName, r.sortingOrder));
            r.sortingLayerName = HIGHLIGHT_LAYER; // окремий верхній Sorting Layer
            r.sortingOrder += 1000;               // зберігає порядок усередині об'єкта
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

/// <summary>Стрілка-трикутник вістрям донизу, яка показує, куди натискати. Малюється без картинки.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class TutorialPointerGraphic : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        Color32 c = color;
        vh.AddVert(new Vector3(r.xMin, r.yMax), c, Vector2.zero);
        vh.AddVert(new Vector3(r.xMax, r.yMax), c, Vector2.zero);
        vh.AddVert(new Vector3(r.center.x, r.yMin), c, Vector2.zero);
        vh.AddTriangle(0, 1, 2);
    }
}
