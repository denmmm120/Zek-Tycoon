using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Випадкові події у в'язниці: перевірка, контрабанда, бунт, термінове замовлення, підкоп.
/// Раз на кілька хвилин (GameBalance → Random Events) у в'язниці стається одна подія.
/// Події не зберігаються: якщо гравець піде з в'язниці чи закриє гру, подія скасовується.
/// Створюється MetaRunner і живе між сценами.
/// </summary>
public class RandomEvents : MonoBehaviour
{
    private const int SortingOrder = 19990; // під вікнами MetaUI, але над грою
    private const float BannerTop = -640f;
    private const float BannerHeight = 170f;

    private static RandomEvents instance;

    /// <summary>Множник шансу втечі (бунт).</summary>
    public static float EscapeMultiplier => instance != null && instance.IsActive(RandomEventType.Riot) ? Mathf.Max(1f, instance.active.multiplier) : 1f;

    /// <summary>Множник паузи між перевірками втечі (бунт — перевірки частіші).</summary>
    public static float EscapeIntervalMultiplier => instance != null && instance.IsActive(RandomEventType.Riot) ? 0.35f : 1f;

    /// <summary>Множник доходу (термінове замовлення).</summary>
    public static float IncomeMultiplier => instance != null && instance.IsActive(RandomEventType.RushOrder) ? Mathf.Max(1f, instance.active.multiplier) : 1f;

    public static bool HasActiveEvent => instance != null && instance.active != null;

    private RandomEventDef active;
    private float timeLeft;
    private float nextEventIn = -1f;
    private bool failed;
    private int taps;
    private ZekWorker tunnelZek;

    private RectTransform root;
    private RectTransform banner;
    private Image bannerFrame;
    private TextMeshProUGUI bannerTitle;
    private TextMeshProUGUI bannerText;
    private Button actionButton;
    private Image actionFill;
    private Button package;

    public static void Create(GameObject host)
    {
        if (instance != null || host == null) return;
        instance = host.AddComponent<RandomEvents>();
    }

    // ---------- Для тестів (вікно Tools → Zek Tycoon → Event Tester) ----------

    /// <summary>Назва події, що йде зараз (або null).</summary>
    public static string ActiveEventId => instance != null && instance.active != null ? instance.active.id : null;

    /// <summary>Скільки секунд лишилось до наступної події (від'ємне — ще не заплановано).</summary>
    public static float SecondsUntilNext => instance != null ? instance.nextEventIn : -1f;

    /// <summary>Скільки секунд лишилось до кінця поточної події.</summary>
    public static float ActiveTimeLeft => instance != null && instance.active != null ? instance.timeLeft : 0f;

    /// <summary>Чому події зараз не йдуть самі (null — усе гаразд).</summary>
    public static string BlockReason
    {
        get
        {
            if (WorkshopManager.Instance == null) return "not_in_prison";
            if (TutorialManager.IsActive) return "tutorial";
            if (PlayerLevel.Level < Balance.eventMinPlayerLevel) return "player_level";
            if (Balance.randomEvents == null || Balance.randomEvents.Length == 0) return "no_events";
            return null;
        }
    }

    /// <summary>
    /// Запускає подію просто зараз, оминаючи паузу, рівень гравця й вагу. Поточна подія скасовується.
    /// Повертає null, якщо подію запущено, або причину, чому ні.
    /// </summary>
    public static string DebugStart(string id)
    {
        if (instance == null) return "RandomEvents ще не створено (запусти Play Mode)";
        if (WorkshopManager.Instance == null) return "Події працюють лише у в'язниці (Prison_1…4)";

        RandomEventDef def = null;
        foreach (RandomEventDef candidate in Balance.randomEvents)
            if (candidate != null && candidate.id == id) { def = candidate; break; }
        if (def == null) return "Немає події з id '" + id + "' у GameBalance";

        if (def.type == RandomEventType.Tunnel && FindTunnelZek() == null)
            return "Для підкопу потрібен зек, що працює в поточному цеху (натисни RUN або найми охоронця)";

        if (instance.active != null) instance.Finish(false, true);
        instance.StartEvent(def);
        return instance.active == def ? null : "Подію скасовано одразу після старту";
    }

    /// <summary>Наступна випадкова подія — через стільки секунд.</summary>
    public static void DebugScheduleIn(float seconds)
    {
        if (instance != null) instance.nextEventIn = Mathf.Max(0.1f, seconds);
    }

    /// <summary>Завершує поточну подію: успіхом (з нагородою) або провалом.</summary>
    public static void DebugFinish(bool success)
    {
        if (instance != null && instance.active != null) instance.Finish(success);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        ZekWorker.EscapeCompleted += OnEscapeCompleted;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        ZekWorker.EscapeCompleted -= OnEscapeCompleted;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private bool IsActive(RandomEventType type) => active != null && active.type == type;

    private static GameBalance Balance => GameBalance.Default;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Подія не переходить в іншу сцену; наступна — через звичайну паузу
        if (active != null) Finish(false, true);
        ScheduleNext();
    }

    private void ScheduleNext()
    {
        if (PromoMode.Enabled)
        {
            nextEventIn = Mathf.Max(1f, Balance.promoEventInterval);
            return;
        }
        float min = Mathf.Max(10f, Balance.eventMinInterval);
        float max = Mathf.Max(min, Balance.eventMaxInterval);
        nextEventIn = Random.Range(min, max);
    }

    // Події йдуть лише тоді, коли гравець справді грає у в'язниці
    private static bool CanRunEvents =>
        WorkshopManager.Instance != null && !TutorialManager.IsActive && !SettingsUI.IsOpen &&
        PlayerLevel.Level >= Balance.eventMinPlayerLevel && Balance.randomEvents != null && Balance.randomEvents.Length > 0;

    private void Update()
    {
        if (active != null)
        {
            UpdateActive();
            return;
        }

        if (!CanRunEvents || MetaUI.IsWindowOpen) return;
        if (nextEventIn < 0f) ScheduleNext();

        nextEventIn -= Time.deltaTime;
        if (nextEventIn > 0f) return;

        RandomEventDef def = Pick();
        if (def != null) StartEvent(def);
        else ScheduleNext();
    }

    // ---------- Вибір і старт ----------

    private static RandomEventDef Pick()
    {
        var pool = new List<RandomEventDef>();
        float total = 0f;
        foreach (RandomEventDef def in Balance.randomEvents)
        {
            if (def == null || def.weight <= 0f || PlayerLevel.Level < def.minPlayerLevel) continue;
            // Без утеч (буст) бунт і підкоп не мають сенсу
            if (Boosts.NoEscapes && (def.type == RandomEventType.Riot || def.type == RandomEventType.Tunnel)) continue;
            if (def.type == RandomEventType.Tunnel && (ZekWorker.AnyEscaping || FindTunnelZek() == null)) continue; // тікає лише один зек за раз
            pool.Add(def);
            total += def.weight;
        }
        if (pool.Count == 0) return null;

        float roll = Random.value * total;
        foreach (RandomEventDef def in pool)
        {
            roll -= def.weight;
            if (roll <= 0f) return def;
        }
        return pool[pool.Count - 1];
    }

    private static ZekWorker FindTunnelZek()
    {
        Workshop workshop = WorkshopManager.Instance != null ? WorkshopManager.Instance.CurrentWorkshop : null;
        if (workshop == null || !workshop.IsUnlocked) return null;

        var candidates = new List<ZekWorker>();
        foreach (Conveyor conveyor in workshop.conveyors)
        {
            ZekWorker zek = conveyor != null ? conveyor.worker : null;
            if (zek != null && zek.isActiveAndEnabled && !zek.IsEscaping && zek.currentState != ZekWorker.WorkerState.Waiting)
                candidates.Add(zek);
        }
        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    private void StartEvent(RandomEventDef def)
    {
        active = def;
        timeLeft = Mathf.Max(3f, def.durationSeconds);
        failed = false;
        taps = 0;
        tunnelZek = null;

        EnsureUI();
        ShowBanner();

        switch (def.type)
        {
            case RandomEventType.Contraband:
                ShowPackage();
                break;
            case RandomEventType.Tunnel:
                tunnelZek = FindTunnelZek();
                if (tunnelZek == null) { Finish(false, true); return; }
                tunnelZek.ForceEscape(true);
                break;
        }

        Sfx.PlayEscape(Camera.main != null ? Camera.main.transform.position : Vector3.zero);
        Feedback.Vibrate(30);
        GameAnalytics.Event("event_started", ("event", def.id));
    }

    // ---------- Перебіг ----------

    private void UpdateActive()
    {
        if (WorkshopManager.Instance == null)
        {
            Finish(false, true);
            return;
        }

        timeLeft -= Time.deltaTime;
        if (bannerText != null) bannerText.text = BannerText();

        if (actionFill != null && active.type == RandomEventType.Riot)
            UIFactory.SetProgress(actionFill, (float)taps / Mathf.Max(1, active.tapsRequired));

        // Підкоп: подія триває, поки втікач біжить (спійманий ще йде назад до складу); спіймав — нагорода, утік — ні
        if (active.type == RandomEventType.Tunnel && (tunnelZek == null || !tunnelZek.IsEscaping))
        {
            Finish(!failed && tunnelZek != null);
            return;
        }

        if (timeLeft > 0f) return;

        switch (active.type)
        {
            case RandomEventType.Inspection: Finish(!failed); break;
            case RandomEventType.RushOrder: Finish(true); break;
            default: Finish(false); break; // контрабанду не встигли забрати, бунт не придушили
        }
    }

    private string BannerText()
    {
        string seconds = Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) + LocalizationManager.Get("event_seconds");
        string description = LocalizationManager.Get("event_" + active.id + "_desc", Mathf.RoundToInt(active.multiplier));
        return description + "   <color=#FFD166>" + seconds + "</color>";
    }

    private void OnEscapeCompleted(ZekWorker zek, int lostLevel)
    {
        if (active == null) return;
        // Під бустом «Без втеч» інспекція не зривається (буст і є захистом від утеч)
        if (active.type == RandomEventType.Inspection && !Boosts.NoEscapes) failed = true;
        if (active.type == RandomEventType.Tunnel && zek == tunnelZek) failed = true;
    }

    private void OnActionTap()
    {
        if (active == null || active.type != RandomEventType.Riot) return;
        taps++;
        Feedback.Vibrate(10);
        Feedback.Punch(actionButton != null ? actionButton.transform : null, 0.06f, 0.12f);
        if (taps >= Mathf.Max(1, active.tapsRequired)) Finish(true);
    }

    private void OnPackageTap()
    {
        if (active == null || active.type != RandomEventType.Contraband) return;
        Finish(true);
    }

    private void Finish(bool success, bool silent = false)
    {
        RandomEventDef def = active;
        active = null;
        tunnelZek = null;
        HideUI();
        ScheduleNext();
        if (def == null || silent) return;

        if (!success)
        {
            MetaUI.Toast(LocalizationManager.Get("event_" + def.id + "_fail"));
            GameAnalytics.Event("event_failed", ("event", def.id));
            return;
        }

        int gems = Mathf.Max(0, def.rewardGems);
        double money = def.rewardIncomeSeconds > 0f || def.rewardMinMoney > 0
            ? System.Math.Max(def.rewardMinMoney, IncomeRate.TotalPerSecond * def.rewardIncomeSeconds)
            : 0;
        money = System.Math.Round(money);

        if (EconomyManager.Instance != null)
        {
            if (gems > 0) EconomyManager.Instance.AddGems(gems);
            if (money > 0) EconomyManager.Instance.AddMoney(money);
        }
        MetaProgress.Add(StatId.EventsCompleted);
        Feedback.Purchase(null);

        string reward = gems > 0 && money > 0
            ? LocalizationManager.Get("event_reward_both", NumberFormatter.Format(money), gems)
            : gems > 0 ? LocalizationManager.Get("toast_gems", gems)
            : money > 0 ? LocalizationManager.Get("event_reward_money", NumberFormatter.Format(money))
            : string.Empty;
        string text = LocalizationManager.Get("event_" + def.id + "_success");
        MetaUI.Toast(string.IsNullOrEmpty(reward) ? text : text + "\n" + reward);
        GameAnalytics.Event("event_completed", ("event", def.id), ("gems", gems));
    }

    // ---------- Інтерфейс ----------

    private void EnsureUI()
    {
        if (root != null) return;

        var canvasObject = new GameObject("EventsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = 5;
        canvasObject.transform.SetParent(transform, false);

        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        AdaptiveUI.Apply(scaler);

        root = (RectTransform)canvasObject.transform;

        // Плашка події вгорі, під назвою цеху
        bannerFrame = UIFactory.Box(root, UIFactory.Gold, "EventBanner");
        banner = bannerFrame.rectTransform;
        banner.anchorMin = new Vector2(0.04f, 1f);
        banner.anchorMax = new Vector2(0.96f, 1f);
        banner.pivot = new Vector2(0.5f, 1f);
        banner.offsetMin = new Vector2(0f, BannerTop - BannerHeight);
        banner.offsetMax = new Vector2(0f, BannerTop);

        Image inner = UIFactory.Box(banner, new Color(0.13f, 0.1f, 0.08f, 0.95f), "Inner");
        UIFactory.Stretch(inner.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));

        RectTransform row = UIFactory.HRow(inner.transform, 14f, new RectOffset(22, 16, 10, 10));
        UIFactory.Fill(row);

        RectTransform column = UIFactory.VList(row, 2f, new RectOffset());
        column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        UIFactory.Size(column, -1, -1, 1f);
        bannerTitle = UIFactory.Label(column, string.Empty, 38f, UIFactory.Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(bannerTitle, -1, 56f);
        bannerText = UIFactory.Label(column, string.Empty, 28f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(bannerText, -1, 80f);

        actionButton = UIFactory.Button(row, string.Empty, UIFactory.Red, OnActionTap, 32f);
        actionButton.transition = Selectable.Transition.None;
        UIFactory.Size(actionButton, 260f, -1);
        Image progressBack = UIFactory.Box(actionButton.transform, new Color(0f, 0f, 0f, 0.4f), "Progress");
        UIFactory.Stretch(progressBack.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.22f));
        actionFill = UIFactory.Box(progressBack.transform, UIFactory.Gold, "Fill");

        // Пакунок контрабанди — окрема кнопка посеред екрана
        package = UIFactory.Button(root, string.Empty, new Color(0.55f, 0.35f, 0.15f), OnPackageTap, 34f);
        RectTransform packageRect = (RectTransform)package.transform;
        packageRect.sizeDelta = new Vector2(260f, 200f);
        Image tape = UIFactory.Box(package.transform, UIFactory.Gold, "Tape");
        UIFactory.Stretch(tape.rectTransform, new Vector2(0.44f, 0f), new Vector2(0.56f, 1f));
        tape.transform.SetAsFirstSibling();

        HideUI();
    }

    private void ShowBanner()
    {
        banner.gameObject.SetActive(true);
        bannerFrame.color = active.type == RandomEventType.Riot || active.type == RandomEventType.Tunnel ? UIFactory.Red
            : active.type == RandomEventType.RushOrder ? UIFactory.Green : UIFactory.Gold;
        bannerTitle.text = LocalizationManager.Get("event_" + active.id + "_title");
        bannerText.text = BannerText();

        bool riot = active.type == RandomEventType.Riot;
        actionButton.gameObject.SetActive(riot);
        if (riot)
        {
            UIFactory.SetButtonText(actionButton, LocalizationManager.Get("event_riot_button"));
            UIFactory.SetProgress(actionFill, 0f);
        }
        Feedback.Punch(banner, 0.08f, 0.25f);
    }

    private void ShowPackage()
    {
        RectTransform rect = (RectTransform)package.transform;
        Vector2 anchor = new Vector2(Random.Range(0.2f, 0.8f), Random.Range(0.35f, 0.6f));
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        UIFactory.SetButtonText(package, LocalizationManager.Get("event_contraband_button"));
        package.gameObject.SetActive(true);
        PulseScale.Begin(package.transform);
    }

    private void HideUI()
    {
        if (banner != null) banner.gameObject.SetActive(false);
        if (package != null)
        {
            PulseScale.End(package.transform);
            package.gameObject.SetActive(false);
        }
    }
}
