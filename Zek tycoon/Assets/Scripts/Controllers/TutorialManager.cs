using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Покроковий туторіал для нового гравця (12 кроків, список — у BuildSteps):
/// RUN → купити лінію → покращити зека → утеча → спіймати втікача → найняти охоронця →
/// нагороди, бусти, престиж (стрілка на кнопки нижньої панелі) → завершення.
/// - Затемнює екран і підсвічує кнопку, яку треба натиснути; на об'єкти світу показує стрілкою.
/// - Якщо на крок бракує грошей — показує, скільки ще назбирати.
/// - Прогрес у PlayerPrefs (TutorialDone, TutorialStep): після перезапуску продовжується з того ж кроку; можна пропустити.
/// Інші системи перевіряють TutorialManager.IsActive (поки йде туторіал — немає випадкових утеч і подій).
/// Висить у сцені першої в'язниці; поля overlay і hintText обов'язкові.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    private const string TUTORIAL_DONE_KEY = "TutorialDone";
    private const string TUTORIAL_STEP_KEY = "TutorialStep";
    private const string HIGHLIGHT_LAYER = "TutorialHighlight";
    private const int FRONT_LAYER_ORDER = 3000;
    private const int SKIP_BUTTON_ORDER = 4000;
    private const int TOP_PANEL_ORDER = 5000;

    private const float POINTER_GAP = 10f;
    private const float POINTER_WORLD_GAP = 34f;
    private const float POINTER_BOB = 14f;
    private const float POINTER_BOB_SPEED = 4f;

    public static TutorialManager Instance { get; private set; }

    /// <summary>
    /// Туторіал зараз щось показує. Поки він «спить» (чекає на рівень чи гроші для наступного кроку),
    /// гра йде як звичайно: втечі, події, вікна.
    /// </summary>
    public static bool IsActive => Instance != null && Instance.isRunning && !Instance.dormant;

    // ---------- Поступове відкриття інтерфейсу ----------

    public const string UnlockArrows = "arrows";
    public const string UnlockWheel = "wheel";
    public const string UnlockAccount = "account"; // плашка рівня й «Топ» на верхній панелі
    public const string UnlockMap = "map";

    /// <summary>Друга в'язниця — крок туторіалу «купи нову в'язницю» чекає її рівня.</summary>
    private const string SecondPrisonScene = "Prison_2";

    private static int SecondPrisonLevel
    {
        get
        {
            PrisonBalance prison = GameBalance.Default.GetPrison(SecondPrisonScene);
            return prison != null ? Math.Max(1, prison.GetRequiredLevel(0)) : 10;
        }
    }
    private const string UNLOCK_PREFIX = "TutorialUnlock_";
    private const string TUTORIAL_VERSION_KEY = "TutorialVersion";
    private const int TUTORIAL_VERSION = 2;

    // Усе, що відкривається туторіалом: кнопки нижньої панелі, стрілки між цехами, колесо фортуни
    private static readonly string[] UnlockIds =
        { "achievements", "characters", "shop", "boosts", "prestige", UnlockArrows, UnlockWheel, UnlockAccount, UnlockMap };
    private static HashSet<string> unlockedCache;
    private static int doneCache = -1;

    /// <summary>
    /// Чи вже показано гравцю цю частину інтерфейсу (кнопку нижньої панелі за id, стрілки, колесо).
    /// Після туторіалу (або якщо його пропущено) відкрито все.
    /// </summary>
    public static bool IsUnlocked(string id)
    {
        if (doneCache < 0) doneCache = PlayerPrefs.GetInt(TUTORIAL_DONE_KEY, 0);
        if (doneCache == 1) return true;

        if (unlockedCache == null)
        {
            unlockedCache = new HashSet<string>();
            foreach (string known in UnlockIds)
                if (PlayerPrefs.GetInt(UNLOCK_PREFIX + known, 0) == 1) unlockedCache.Add(known);
        }
        if (unlockedCache.Contains(id)) return true;

        // Запобіжник: туторіал живе лише в першій в'язниці. Якщо гравець пішов далі, не дочекавшись кроку, —
        // нічого не ховаємо назавжди
        bool outsideFirstPrison = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != SaveSystem.FirstPrisonScene;
        return PlayerLevel.Level >= FallbackLevel(id) ||
               (outsideFirstPrison && (id == UnlockArrows || id == UnlockMap || id == UnlockAccount));
    }

    private static int FallbackLevel(string id)
    {
        GameBalance b = GameBalance.Default;
        switch (id)
        {
            case "achievements": return 3;
            case UnlockAccount: return 3;
            case UnlockMap: return SecondPrisonLevel + 3;
            case UnlockArrows: return 4;
            case "characters": return b.unlockCharactersLevel + 3;
            case UnlockWheel: return b.wheelMinPlayerLevel + 3;
            case "shop": return b.unlockShopLevel + 3;
            case "boosts": return b.unlockBoostsLevel + 3;
            case "prestige": return b.unlockPrestigeLevel + 3;
            default: return 0;
        }
    }

    private static void Unlock(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        PlayerPrefs.SetInt(UNLOCK_PREFIX + id, 1);
        PlayerPrefs.Save();
        if (unlockedCache != null) unlockedCache.Add(id);
    }

    private static void ResetUnlocks()
    {
        foreach (string id in UnlockIds) PlayerPrefs.DeleteKey(UNLOCK_PREFIX + id);
        unlockedCache = null;
        doneCache = -1;
    }

    public static Transform OverlayRoot =>
        IsActive && Instance.overlay != null ? Instance.overlay.transform : null;

    [Header("UI")]
    [Tooltip("Повноекранне затемнення. Його Image вмикається лише на кроках, де треба натиснути конкретну кнопку.")]
    [SerializeField] private GameObject overlay;
    [SerializeField] private TextMeshProUGUI hintText;
    [Tooltip("Кнопка пропуску туторіалу. Якщо порожньо — створюється автоматично в кутку оверлея.")]
    [SerializeField] private Button skipButton;

    private enum Mode { None, Wait, Point, Focus, Tap, Open, Callout }

    private class Step
    {
        public string textKey;
        public string waitKey;
        public Func<double> cost;
        public Func<bool> done;
        public Func<Button> button;
        public Func<Transform> worldTarget;
        public Func<bool> hidePointer;
        public Action prepare;
        public bool tapToContinue;
        public string barButton;
        public Func<object[]> textArgs;
        public Func<Transform> uiTarget;

        /// <summary>Поки false — туторіал «спить», а зверху написано, що зробити далі (goal).</summary>
        public Func<bool> gate;
        public Func<string> goal;
        /// <summary>Що відкривається гравцю, коли крок почався (кнопка панелі, стрілки, колесо).</summary>
        public string unlock;
        /// <summary>Крок не потрібен (наприклад, магазин вимкнено) — пропускаємо.</summary>
        public Func<bool> skip;

        /// <summary>Вікно, про яке крок: Open — чекаємо, поки гравець його відкриє; Callout — пояснення поверх нього.</summary>
        public Func<MetaWindow, bool> window;
        public bool callout;
        /// <summary>Друге пояснення (після дії у вікні) і коли на нього переходити; кнопка «Далі» — лише тоді.</summary>
        public string calloutDoneKey;
        public Func<bool> calloutActionDone;

        /// <summary>Кнопка на верхній панелі, яку треба натиснути (без перенесення в інший Canvas, як у button).</summary>
        public Func<Button> listenButton;
        /// <summary>Крок зараховується одразу при натисканні (кнопка змінює сцену — Update уже не встигне).</summary>
        public bool advanceOnClick;
    }

    private bool dormant;
    private bool calloutNext;
    private int wokenStep = -1; // крок, який уже почався (його не присипляємо через відкрите вікно)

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
    private ZekWorker escapee;
    private bool escapeStarted;
    private ZekWorker catchZek;
    private bool catchSucceeded;

    private Image dimImage;
    private GameObject tapCatcher;
    private RectTransform overlayRect;
    private RectTransform frontLayer;
    private RectTransform pointer;
    private Camera uiCamera;
    private readonly Vector3[] corners = new Vector3[4];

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
        UnhookMapButton(); // кнопка карти живе між сценами, а туторіал — ні
        RestoreTopPanel();
        PersistentUI.SetTutorialGoal(null);
        MetaUI.HideCallout();
    }

    public static void MarkDone()
    {
        if (Instance != null) Instance.isRunning = false;
        PlayerPrefs.SetInt(TUTORIAL_DONE_KEY, 1);
        PlayerPrefs.DeleteKey(TUTORIAL_STEP_KEY);
        PlayerPrefs.Save();
        doneCache = 1;
        PersistentUI.SetTutorialGoal(null);
    }

    public static void OnProgressReset()
    {
        if (Instance != null) Instance.isRunning = false;
        PlayerPrefs.DeleteKey(TUTORIAL_DONE_KEY);
        PlayerPrefs.DeleteKey(TUTORIAL_STEP_KEY);
        ResetUnlocks();
        PersistentUI.SetTutorialGoal(null);
    }

    private void Start()
    {
        if (overlay != null) overlay.SetActive(false);

        if (PlayerPrefs.GetInt(TUTORIAL_DONE_KEY, 0) == 1) return;
        StartTutorial();
    }

    // Збереження зі старого туторіалу (12 кроків): перші 8 кроків ті самі, а з 9-го (нагороди / бусти / престиж / кінець)
    // продовжуємо з нового знайомства з нижньою панеллю
    private static int LoadSavedStep()
    {
        int step = PlayerPrefs.GetInt(TUTORIAL_STEP_KEY, 0);
        if (PlayerPrefs.GetInt(TUTORIAL_VERSION_KEY, 1) < TUTORIAL_VERSION)
        {
            if (step > FirstPanelStep) step = FirstPanelStep;
            PlayerPrefs.SetInt(TUTORIAL_VERSION_KEY, TUTORIAL_VERSION);
        }
        return step;
    }

    private const int FirstPanelStep = 8;

    public void StartTutorial()
    {
        if (overlay == null) return;

        BuildSteps();
        SetupOverlay();
        SetupSkipButton();

        stepIndex = Mathf.Clamp(LoadSavedStep(), 0, steps.Count - 1);
        mode = Mode.None;
        isRunning = true;
        dormant = false;
        overlay.SetActive(true);
        GameAnalytics.Event("tutorial_step", ("step", stepIndex + 1), ("step_id", CurrentStepId));
    }

    public void SkipTutorial()
    {
        if (!isRunning) return;
        GameAnalytics.Event("tutorial_skipped", ("step", stepIndex + 1), ("step_id", CurrentStepId));
        FinishTutorial();
    }

    private string CurrentStepId =>
        stepIndex >= 0 && stepIndex < steps.Count && steps[stepIndex] != null ? steps[stepIndex].textKey : string.Empty;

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

        steps.Add(new Step { textKey = "tutorial_intro", tapToContinue = true });

        steps.Add(new Step
        {
            textKey = "tutorial_run",
            prepare = ShowFirstWorkshop,
            button = () => RunButton,
            done = () => targetClicked || (FirstWorkshop != null && FirstWorkshop.HasGuard)
        });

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

        steps.Add(new Step
        {
            waitKey = "tutorial_upgrade_wait",
            textKey = "tutorial_upgrade",
            cost = GetZekUpgradeCost,
            worldTarget = () => FirstConveyor != null && FirstConveyor.worker != null ? FirstConveyor.worker.transform : null,
            hidePointer = () => ZekUpgradeUI.IsOpen,
            done = () => FindUpgradedZek(out bool skip) != null && !ZekUpgradeUI.IsOpen || skip
        });

        escapee = null;
        escapeStarted = false;
        steps.Add(new Step
        {
            textKey = "tutorial_escape",
            worldTarget = () => escapee != null ? escapee.transform : null,
            done = UpdateEscape
        });

        steps.Add(new Step
        {
            textKey = "tutorial_escape_info",
            tapToContinue = true,
            textArgs = () => new object[] { Mathf.Max(0, GameBalance.Default.escapeLevelLoss) }
        });

        catchZek = null;
        catchSucceeded = false;
        steps.Add(new Step
        {
            textKey = "tutorial_catch",
            uiTarget = MetaUI.GetCatchButton,
            done = UpdateCatchLesson
        });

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

        // ---------- Знайомство з інтерфейсом: кнопки з'являються по одній, гравець сам відкриває кожне вікно ----------
        // (індекс першого з цих кроків — FirstPanelStep)
        GameBalance balance = GameBalance.Default;

        AddWindowSteps("achievements", "tutorial_rewards_open", "tutorial_rewards_info",
            w => w is TabbedWindow t && t.TitleKey == "title_rewards");

        // Акаунт: ім'я для таблиці лідерів
        steps.Add(new Step
        {
            textKey = "tutorial_account_open",
            unlock = UnlockAccount,
            uiTarget = () => PersistentUI.LevelChip,
            window = w => w is AccountWindow
        });
        steps.Add(new Step
        {
            textKey = "tutorial_account_info",
            calloutDoneKey = "tutorial_account_done",
            calloutActionDone = () => Leaderboard.HasChosenName,
            window = w => w is AccountWindow,
            callout = true
        });

        // Назбирав грошей — з'являються стрілки, а за ними новий цех
        steps.Add(new Step
        {
            textKey = "tutorial_arrows",
            gate = () => EconomyManager.Instance != null && EconomyManager.Instance.money >= balance.tutorialArrowsMoney,
            goal = () => LocalizationManager.Get("tutorial_goal_money",
                NumberFormatter.Format(Math.Floor(EconomyManager.Instance != null ? EconomyManager.Instance.money : 0)),
                NumberFormatter.Format(balance.tutorialArrowsMoney)),
            unlock = UnlockArrows,
            prepare = ShowFirstWorkshop,
            button = () => WorkshopManager.Instance != null ? WorkshopManager.Instance.RightArrow : null
        });
        steps.Add(new Step
        {
            textKey = "tutorial_workshop_info",
            tapToContinue = true,
            uiTarget = () => WorkshopManager.Instance != null && WorkshopManager.Instance.BuyWorkshopButton != null
                ? WorkshopManager.Instance.BuyWorkshopButton.transform : null
        });

        AddWindowSteps("characters", "tutorial_characters_open", "tutorial_characters_info",
            w => w is CharactersWindow, balance.unlockCharactersLevel, "meta_characters");

        // Колесо фортуни
        steps.Add(new Step
        {
            textKey = "tutorial_wheel_open",
            gate = () => FortuneWheel.LevelReached,
            goal = () => LevelGoal(balance.wheelMinPlayerLevel, "wheel_hud"),
            skip = () => GameBalance.Default.wheelPrizes == null || GameBalance.Default.wheelPrizes.Length < 2,
            unlock = UnlockWheel,
            uiTarget = () => PersistentUI.WheelButton,
            window = w => w is FortuneWheelWindow
        });
        steps.Add(new Step
        {
            textKey = "tutorial_wheel_info",
            textArgs = () => new object[] { Mathf.RoundToInt(balance.wheelFreeSpinHours), balance.wheelSpinGems },
            window = w => w is FortuneWheelWindow,
            callout = true,
            skip = () => !TutorialManager.IsUnlocked(UnlockWheel)
        });

        AddWindowSteps("shop", "tutorial_shop_open", "tutorial_shop_info",
            w => w is ShopWindow, balance.unlockShopLevel, "meta_shop", () => !BuildFlavor.ShopEnabled);

        AddWindowSteps("boosts", "tutorial_boosts_open", "tutorial_boosts_info",
            w => w is BoostsWindow, balance.unlockBoostsLevel, "meta_boosts");

        AddWindowSteps("prestige", "tutorial_prestige_open", "tutorial_prestige_info",
            w => w is TabbedWindow t && t.TitleKey == "title_prestige", balance.unlockPrestigeLevel, "meta_prestige",
            null, () => new object[] { Mathf.RoundToInt(balance.prestigeBonusPerPoint * 100f) });

        // Нова в'язниця: з'являється карта. Останній крок — натиснути карту (сцена зміниться, тож крок
        // зараховується одразу при натисканні)
        prisonStepIndex = steps.Count;
        steps.Add(new Step
        {
            textKey = "tutorial_prison_info",
            tapToContinue = true,
            gate = () => PlayerLevel.Level >= SecondPrisonLevel,
            goal = () => LevelGoal(SecondPrisonLevel, "meta_map"),
            unlock = UnlockMap,
            uiTarget = () => MapButtonTarget,
            textArgs = () => new object[] { NumberFormatter.Format(SecondPrisonCost) }
        });
        steps.Add(new Step { textKey = "tutorial_outro", tapToContinue = true });
        steps.Add(new Step
        {
            textKey = "tutorial_prison_map",
            listenButton = () => PersistentUI.MapButton,
            uiTarget = () => MapButtonTarget,
            advanceOnClick = true
        });
    }

    // ---------- Карта натиснута раніше, ніж просив туторіал ----------
    // Карта з'являється вже на кроці з поясненням. Якщо гравець одразу її натисне, туторіал завершується —
    // інакше після повернення в першу в'язницю останні кроки показалися б знову.

    private int prisonStepIndex = int.MaxValue;
    private Button hookedMap;

    private void HookMapButton()
    {
        Button map = PersistentUI.MapButton;
        if (map == hookedMap) return;
        UnhookMapButton();
        hookedMap = map;
        if (hookedMap != null) hookedMap.onClick.AddListener(OnMapClicked);
    }

    private void UnhookMapButton()
    {
        if (hookedMap != null) hookedMap.onClick.RemoveListener(OnMapClicked);
        hookedMap = null;
    }

    private void OnMapClicked()
    {
        if (!isRunning || dormant || stepIndex < prisonStepIndex) return;
        GameAnalytics.Event("tutorial_completed");
        FinishTutorial();
    }

    private static Transform MapButtonTarget
    {
        get
        {
            Button map = PersistentUI.MapButton;
            return map != null && map.gameObject.activeInHierarchy ? map.transform : null;
        }
    }

    /// <summary>Ціна другої в'язниці (її перший цех × множник ціни в'язниці).</summary>
    private static double SecondPrisonCost
    {
        get
        {
            PrisonBalance prison = GameBalance.Default.GetPrison(SecondPrisonScene);
            if (prison == null || prison.workshopCosts == null || prison.workshopCosts.Length == 0) return 0;
            return prison.workshopCosts[0] * prison.costMultiplier;
        }
    }

    /// <summary>
    /// Два кроки для кнопки нижньої панелі: (1) кнопка з'являється, стрілка показує на неї — гравець відкриває вікно;
    /// (2) пояснення поверх вікна, гравець може в ньому поклацати й натискає «Далі».
    /// </summary>
    private void AddWindowSteps(string barId, string openKey, string infoKey, Func<MetaWindow, bool> window,
        int level = 0, string featureKey = null, Func<bool> skip = null, Func<object[]> infoArgs = null)
    {
        steps.Add(new Step
        {
            textKey = openKey,
            barButton = barId,
            unlock = barId,
            gate = level > 1 ? () => PlayerLevel.Level >= level : (Func<bool>)null,
            goal = level > 1 ? () => LevelGoal(level, featureKey) : (Func<string>)null,
            skip = skip,
            window = window
        });
        steps.Add(new Step
        {
            textKey = infoKey,
            textArgs = infoArgs,
            window = window,
            callout = true,
            skip = () => skip != null && skip()
        });
    }

    private static string LevelGoal(int level, string featureKey) =>
        LocalizationManager.Get("tutorial_goal_level", level,
            NumberFormatter.Format(Math.Floor(PlayerLevel.XpIntoLevel)), NumberFormatter.Format(Math.Ceiling(PlayerLevel.XpForNextLevel)),
            string.IsNullOrEmpty(featureKey) ? string.Empty : LocalizationManager.Get(featureKey));

    private bool UpdateCatchLesson()
    {
        if (catchSucceeded) return true;
        if (catchZek != null && catchZek.IsEscaping) return false;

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

    private bool UpdateEscape()
    {
        if (!escapeStarted)
        {
            escapee = FindUpgradedZek(out _);
            if (escapee == null) return true;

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

    private void Update()
    {
        if (!isRunning) return;

        Step step = steps[stepIndex];

        if (step.skip != null && step.skip())
        {
            NextStep();
            return;
        }

        // Наступний крок ще не настав (бракує рівня чи грошей) або гравець зайнятий — туторіал «спить»
        // CanWake перевіряємо лише на старті кроку: коли крок уже почався, гравець сам відкриває вікно,
        // і це не привід знову «засинати» (інакше крок «відкрий Персонажі» не міг завершитись)
        bool gateOpen = step.gate == null || step.gate();
        bool awake = gateOpen && (wokenStep == stepIndex || CanWake(step));
        if (awake) wokenStep = stepIndex;
        if (!awake)
        {
            if (!dormant) EnterDormant();
            UpdateGoal(gateOpen || step.goal == null ? null : step.goal());
            return;
        }
        if (dormant) ExitDormant();
        if (!string.IsNullOrEmpty(step.unlock) && !IsUnlocked(step.unlock)) Unlock(step.unlock);
        if (stepIndex >= prisonStepIndex) HookMapButton();

        bool done = IsStepDone(step);
        if (done)
        {
            NextStep();
            return;
        }

        Mode wanted = GetMode(step);
        if (wanted != mode) EnterMode(step, wanted);
        SyncSkipWithTitle();

        UpdateText(step);
        UpdatePointer(step);
        UpdateRunPulses();
        UpdateGoal(null); // поки туторіал щось показує, ціль уже написана в його підказці
    }

    private bool IsStepDone(Step step)
    {
        if (step.done != null) return step.done();
        if (step.listenButton != null)
        {
            // Кнопку могли сховати (немає на екрані) — тоді не тримаємо гравця
            Button listened = step.listenButton();
            return targetClicked || listened == null;
        }
        if (step.window != null)
        {
            bool open = MetaUI.Current != null && step.window(MetaUI.Current);
            // Пояснення: «Далі» або закрили вікно. Відкриття: вікно відкрито
            return step.callout ? calloutNext || !open : open;
        }
        return targetClicked;
    }

    // Не перебиваємо гравця: крок починається, коли немає інших вікон, налаштувань і втеч
    private static bool CanWake(Step step)
    {
        if (step.callout) return true; // пояснення до вікна, яке гравець щойно відкрив
        if (step.gate == null) return true; // кроки основного навчання йдуть одразу
        return !MetaUI.IsWindowOpen && !SettingsUI.IsOpen && !ZekWorker.AnyEscaping;
    }

    private void EnterDormant()
    {
        ClearHighlights();
        StopRunPulses();
        MetaUI.HideCallout();
        mode = Mode.None;
        dormant = true;
        if (overlay != null) overlay.SetActive(false);
        RestoreTopPanel();
    }

    private void ExitDormant()
    {
        dormant = false;
        mode = Mode.None;
        if (overlay != null) overlay.SetActive(true);
        UpdateGoal(null);
    }

    private string shownGoal;

    private void UpdateGoal(string text)
    {
        if (SettingsUI.IsOpen) text = null;
        if (text == shownGoal) return;
        shownGoal = text;
        PersistentUI.SetTutorialGoal(text);
    }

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
        if (step.window != null) return step.callout ? Mode.Callout : Mode.Open;
        if (step.listenButton != null) return Mode.Open;

        if (step.cost != null && EconomyManager.Instance != null && EconomyManager.Instance.money < step.cost())
            return Mode.Wait;

        if (step.button != null)
        {
            Button button = step.button();
            return button != null && button.gameObject.activeInHierarchy ? Mode.Focus : Mode.Wait;
        }
        return Mode.Point;
    }

    private void EnterMode(Step step, Mode newMode)
    {
        ClearHighlights();
        if (mode == Mode.Callout) MetaUI.HideCallout();
        mode = newMode;
        calloutNext = false;

        // Пояснення поверх вікна малює MetaUI — затемнення й підказка туторіалу тоді не потрібні
        if (overlay != null) overlay.SetActive(newMode != Mode.Callout);

        bool dim = newMode == Mode.Focus || newMode == Mode.Tap || newMode == Mode.Open;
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

                Conveyor conveyor = currentButton.GetComponentInParent<Conveyor>();
                if (conveyor != null) HighlightWorld(conveyor.gameObject);
            }
        }
        else if (newMode == Mode.Open && step.listenButton != null)
        {
            // Кнопка верхньої панелі: панель і так піднята над затемненням, лише слухаємо натискання
            currentButton = step.listenButton();
            if (currentButton != null) currentButton.onClick.AddListener(OnTargetClicked);
        }

        shownText = null;
    }

    private void OnTargetClicked()
    {
        targetClicked = true;

        // Кнопка змінює сцену (карта) — зараховуємо крок одразу, поки туторіал ще живий
        if (isRunning && !dormant && stepIndex >= 0 && stepIndex < steps.Count && steps[stepIndex].advanceOnClick)
            NextStep();
    }

    private void OnTapAnywhere()
    {
        if (isRunning && mode == Mode.Tap) NextStep();
    }

    private void NextStep()
    {
        ClearHighlights();
        if (mode == Mode.Callout)
        {
            MetaUI.HideCallout();
            if (overlay != null && !dormant) overlay.SetActive(true);
        }
        targetClicked = false;
        calloutNext = false;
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
        MetaUI.HideCallout();
        UnhookMapButton();
        isRunning = false;
        dormant = false;
        mode = Mode.None;
        if (overlay != null) overlay.SetActive(false);
        RestoreTopPanel();
        UpdateGoal(null);
        PlayerPrefs.SetInt(TUTORIAL_DONE_KEY, 1);
        PlayerPrefs.DeleteKey(TUTORIAL_STEP_KEY);
        PlayerPrefs.Save();
        doneCache = 1; // після туторіалу (чи пропуску) відкрито весь інтерфейс
    }

    private void ClearHighlights()
    {
        if (currentButton != null) currentButton.onClick.RemoveListener(OnTargetClicked);
        currentButton = null;
        SetPulseTarget(null);

        RestoreCanvases();
        RestoreRenderers();
    }

    private void RefreshText() => shownText = null;

    private void UpdateText(Step step)
    {
        if (mode == Mode.Callout)
        {
            // Спершу — що зробити у вікні; коли зроблено (або дії немає) — пояснення і кнопка «Далі»
            bool actionDone = step.calloutActionDone == null || step.calloutActionDone();
            string key = actionDone && !string.IsNullOrEmpty(step.calloutDoneKey) ? step.calloutDoneKey : step.textKey;
            string calloutText = step.textArgs != null ? LocalizationManager.Get(key, step.textArgs()) : LocalizationManager.Get(key);
            string signature = calloutText + (actionDone ? "|next" : "|wait");
            if (signature == shownText) return;
            shownText = signature;
            MetaUI.ShowCallout(calloutText, actionDone ? LocalizationManager.Get("tutorial_next") : null, () => calloutNext = true);
            return;
        }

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

    private void SetupOverlay()
    {
        if (overlayRect != null) return;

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

    private void SetupHint()
    {
        if (hintText == null) return;

        // Під рядком «Цех 1 / 4» + «Пропустити», з відступом, щоб нічого не налазило
        Vector2 anchorMin = new Vector2(0.04f, 0.565f);
        Vector2 anchorMax = new Vector2(0.96f, 0.705f);

        var backgroundObject = new GameObject("HintBackground", typeof(RectTransform), typeof(Image));
        backgroundObject.layer = overlay.layer;
        var backgroundRect = (RectTransform)backgroundObject.transform;
        backgroundRect.SetParent(frontLayer, false);
        hintText.rectTransform.SetParent(frontLayer, false);
        Stretch(backgroundRect, anchorMin, anchorMax);

        var background = backgroundObject.GetComponent<Image>();
        background.color = new Color(0.08f, 0.06f, 0.04f, 0.92f); // як панелі гри
        background.raycastTarget = false;
        var frame = backgroundObject.AddComponent<Outline>();
        frame.effectColor = new Color(1f, 0.82f, 0.3f, 0.9f);
        frame.effectDistance = new Vector2(3f, -3f);

        Stretch(hintText.rectTransform, anchorMin, anchorMax);
        hintText.raycastTarget = false;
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

    private void CreateTapCatcher()
    {
        tapCatcher = new GameObject("TapCatcher", typeof(RectTransform), typeof(Image), typeof(Button));
        tapCatcher.layer = overlay.layer;

        var rect = (RectTransform)tapCatcher.transform;
        rect.SetParent(overlay.transform, false);
        rect.SetAsFirstSibling();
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
        pointer.pivot = new Vector2(0.5f, 0f);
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
        if (mode == Mode.Callout) return null;

        if (step.uiTarget != null) return step.uiTarget();
        if (!string.IsNullOrEmpty(step.barButton)) return MetaUI.GetBarButton(step.barButton);

        switch (mode)
        {
            case Mode.Focus:
                return currentButton != null ? currentButton.transform : null;
            case Mode.Point:
                return step.worldTarget != null ? step.worldTarget() : null;
            case Mode.Wait:
                Conveyor conveyor = FirstConveyor;
                Button run = RunButton;
                bool idle = conveyor != null && conveyor.worker != null &&
                            conveyor.worker.currentState == ZekWorker.WorkerState.Waiting;
                return idle && run != null ? run.transform : null;
            default:
                return null;
        }
    }

    private Transform pulseTarget;

    private void SetPulseTarget(Transform target)
    {
        if (target == pulseTarget) return;
        if (pulseTarget != null && !runPulses.Contains(pulseTarget)) PulseScale.End(pulseTarget);
        pulseTarget = target;
        PulseScale.Begin(pulseTarget);
    }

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
            world = (corners[1] + corners[2]) * 0.5f;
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

        Canvas targetCanvas = target.GetComponentInParent<Canvas>();
        bool overlay = targetCanvas != null && targetCanvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(overlay ? null : cam, world);
        if (overlay) gap += 24f;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screen, uiCamera, out Vector2 local)) return;

        float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * POINTER_BOB_SPEED)) * POINTER_BOB;
        pointer.localPosition = new Vector3(local.x, local.y + gap + bob, 0f);
    }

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

    private void SetupSkipButton()
    {
        if (skipButton == null) skipButton = CreateSkipButton();
        if (skipButton == null) return;

        skipButton.gameObject.SetActive(true);
        skipButton.onClick.RemoveListener(SkipTutorial);
        skipButton.onClick.AddListener(SkipTutorial);

        Canvas canvas = skipButton.GetComponent<Canvas>();
        if (canvas == null) canvas = skipButton.gameObject.AddComponent<Canvas>();
        if (canvas == null) return;
        canvas.overrideSorting = true;
        canvas.sortingLayerName = HIGHLIGHT_LAYER;
        canvas.sortingOrder = SKIP_BUTTON_ORDER;
        if (skipButton.GetComponent<GraphicRaycaster>() == null)
            skipButton.gameObject.AddComponent<GraphicRaycaster>();
    }

    // ---------- «Пропустити» — дзеркальна пара до плашки «Цех 1 / 4» ----------

    private RectTransform titlePill;
    private bool titlePillUnavailable; // плашка в іншому Canvas — тоді кнопка лишається на запасному місці
    private bool skipStyled;
    private readonly Vector3[] pillCorners = new Vector3[4];
    private readonly Vector3[] overlayCorners = new Vector3[4];

    /// <summary>
    /// Кнопка «Пропустити» стоїть праворуч на тій самій висоті, що й плашка «Цех 1 / 4» ліворуч,
    /// з тим самим відступом від краю, такого ж розміру й вигляду (фон, шрифт, колір).
    /// </summary>
    private void SyncSkipWithTitle()
    {
        if (titlePillUnavailable || skipButton == null || overlayRect == null || !skipButton.gameObject.activeInHierarchy) return;

        if (titlePill == null)
        {
            GameObject found = GameObject.Find(WorkshopTitleStyle.PillName);
            if (found == null || !(found.transform is RectTransform rect) || found.GetComponent<Image>() == null) return;
            // Порівнюємо світові координати — це коректно лише в одному Canvas
            Canvas pillCanvas = rect.GetComponentInParent<Canvas>();
            Canvas skipCanvas = skipButton.transform.parent != null ? skipButton.transform.parent.GetComponentInParent<Canvas>() : null;
            if (pillCanvas == null || skipCanvas == null || pillCanvas.rootCanvas != skipCanvas.rootCanvas)
            {
                titlePillUnavailable = true;
                return;
            }
            titlePill = rect;
            skipStyled = false;
        }

        var skipRect = (RectTransform)skipButton.transform;
        if (!skipStyled)
        {
            // Фон — та сама картинка (з заокругленими кутами) і колір
            Image pillImage = titlePill.GetComponent<Image>();
            Image skipImage = skipButton.GetComponent<Image>();
            if (pillImage != null && skipImage != null)
            {
                skipImage.sprite = pillImage.sprite;
                skipImage.type = pillImage.type;
                skipImage.pixelsPerUnitMultiplier = pillImage.pixelsPerUnitMultiplier;
                skipImage.color = pillImage.color;
            }
            foreach (Outline outline in skipButton.GetComponents<Outline>()) Destroy(outline);
            skipRect.anchorMin = skipRect.anchorMax = new Vector2(1f, 1f);
            skipRect.pivot = new Vector2(1f, 1f);
            skipStyled = true;
        }

        // Розмір плашки (з поправкою, якщо вони в різних Canvas) і дзеркальна позиція
        Transform parent = skipRect.parent;
        float scale = parent != null && parent.lossyScale.x > 0f ? titlePill.lossyScale.x / parent.lossyScale.x : 1f;
        Vector2 size = titlePill.rect.size * scale;
        if (size.x < 1f || size.y < 1f) return;
        skipRect.sizeDelta = size;

        titlePill.GetWorldCorners(pillCorners);
        overlayRect.GetWorldCorners(overlayCorners);
        float leftGap = pillCorners[1].x - overlayCorners[1].x;
        skipRect.position = new Vector3(overlayCorners[2].x - leftGap, pillCorners[1].y, skipRect.position.z);
    }

    private Button CreateSkipButton()
    {
        if (overlay == null) return null;

        var buttonObject = new GameObject("ButtonSkipTutorial", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.layer = overlay.layer;

        var rect = (RectTransform)buttonObject.transform;
        rect.SetParent(overlay.transform, false);
        // Праворуч у рядку «Цех 1 / 4» (колесо під час навчання сховане), над підказкою
        rect.anchorMin = rect.anchorMax = new Vector2(0.96f, 0.72f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(250f, 72f);

        var background = buttonObject.GetComponent<Image>();
        background.color = UIFactory.Panel;

        var labelObject = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.layer = overlay.layer;

        var labelRect = (RectTransform)labelObject.transform;
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

        // Той самий стиль, що й у плашки «Цех 1 / 4»: шрифт, золотий колір, розрядка
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset titleFont = WorkshopTitleStyle.Font;
        if (titleFont != null) label.font = titleFont;
        else if (hintText != null && hintText.font != null) label.font = hintText.font;
        label.text = LocalizationManager.Get("ui_skip");
        labelObject.AddComponent<LocalizedText>().SetKey("ui_skip");
        label.fontSize = 40f;
        label.enableAutoSizing = true; // довгі переклади («Überspringen») — в один рядок
        label.fontSizeMin = 18f;
        label.fontSizeMax = 40f;
        label.characterSpacing = 2f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.margin = new Vector4(20f, 6f, 20f, 6f);
        label.alignment = TextAlignmentOptions.Center;
        label.color = UIFactory.Gold;
        label.raycastTarget = false;

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        return button;
    }

    private void HighlightUI(GameObject target)
    {
        Canvas ownCanvas = target.GetComponent<Canvas>();
        Canvas parentCanvas = ownCanvas != null ? ownCanvas : target.GetComponentInParent<Canvas>();

        if (parentCanvas != null && !parentCanvas.isRootCanvas)
        {
            SaveAndRaise(parentCanvas);
            return;
        }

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

        foreach (var r in addedRaycasters)
            if (r != null) DestroyImmediate(r);
        addedRaycasters.Clear();

        foreach (var c in addedCanvases)
            if (c != null) Destroy(c);
        addedCanvases.Clear();
    }

    private void HighlightWorld(GameObject obj)
    {
        if (obj == null) return;
        foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
        {
            savedRenderers.Add((r, r.sortingLayerName, r.sortingOrder));
            r.sortingLayerName = HIGHLIGHT_LAYER;
            r.sortingOrder += 1000;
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

/// <summary>Стрілка туторіалу: UI-трикутник вершиною вниз, малюється кодом (без спрайту).</summary>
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
