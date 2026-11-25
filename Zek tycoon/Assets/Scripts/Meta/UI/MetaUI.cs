using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Інтерфейс нових систем поверх гри: нижня панель кнопок (досягнення, охоронці, бусти, престиж, щоденна нагорода),
/// активні бусти, дохід за секунду біля грошей, підказки-тости і самі вікна.
/// Створюється з коду (MetaRunner) і живе між сценами.
/// </summary>
public class MetaUI : MonoBehaviour
{
    private const int SortingOrder = 20000;
    private const float RefreshInterval = 0.25f;
    private const float BarHeight = 170f;

    private static MetaUI instance;

    private RectTransform root;
    private RectTransform bar;
    private RectTransform boostStrip;
    private RectTransform windowLayer;
    private RectTransform windowContent;
    private TextMeshProUGUI windowTitle;
    private TextMeshProUGUI toastLabel;
    private CanvasGroup toastGroup;
    private float toastTime;

    private readonly Dictionary<string, (Button button, TextMeshProUGUI badge)> barButtons =
        new Dictionary<string, (Button, TextMeshProUGUI)>();

    private MetaWindow currentWindow;
    private float refreshTimer;
    // День, за який вікно щоденної нагороди вже показано (гра може пролежати у фоні до наступного дня)
    private System.DateTime dailyShownForDay;
    private bool starterShownThisSession;
    private TextMeshProUGUI incomeLabel;
    private string lastBoostSignature;

    public static bool IsWindowOpen => instance != null && instance.currentWindow != null;

    /// <summary>Відкрите зараз вікно (або null).</summary>
    public static MetaWindow Current => instance != null ? instance.currentWindow : null;

    private MetaWindow pendingWindow;
    private GameObject closeButton;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        BuildCanvas();
        SceneManager.sceneLoaded += OnSceneLoaded;
        LocalizationManager.OnLanguageChanged += OnLanguageChanged;
        MetaProgress.Changed += RefreshBadges;
        DailyReward.Changed += RefreshBadges;
        Boosts.Changed += RebuildBoostStrip;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        MetaWindow waiting = pendingWindow;
        pendingWindow = null;

        // Перший запуск: спершу згода з політикою конфіденційності, решта вікон — після неї
        if (!PrivacyConsent.IsAccepted) OpenWindow(new ConsentWindow());
        if (waiting != null) OpenWindow(waiting);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
        MetaProgress.Changed -= RefreshBadges;
        DailyReward.Changed -= RefreshBadges;
        Boosts.Changed -= RebuildBoostStrip;
        ZekWorker.EscapeStarted -= OnEscapeStarted;
        ZekWorker.EscapeCompleted -= OnEscapeCompleted;
        if (instance == this) instance = null;
    }

    // ---------- Публічне ----------

    /// <summary>Кнопка нижньої панелі за назвою (achievements, cards, boosts, prestige, daily) — для стрілки туторіалу.</summary>
    /// <summary>Кнопка «Лови!», якщо вона зараз на екрані (для стрілки туторіалу).</summary>
    public static Transform GetCatchButton() =>
        instance != null && instance.catchButton != null && instance.catchButton.gameObject.activeInHierarchy
            ? instance.catchButton : null;

    public static Transform GetBarButton(string id)
    {
        if (instance == null || !instance.barButtons.TryGetValue(id, out var entry) || entry.button == null) return null;
        return entry.button.transform;
    }

    // ---------- Туторіал: підказка поверх вікна ----------

    private RectTransform callout;
    private TextMeshProUGUI calloutText;
    private Button calloutButton;
    private System.Action calloutNext;

    /// <summary>
    /// Пояснення туторіалу поверх відкритого вікна (внизу екрана): гравець може клацати по вікну,
    /// а коли прочитає — натискає кнопку. buttonText = null — без кнопки.
    /// </summary>
    public static void ShowCallout(string text, string buttonText, System.Action onNext)
    {
        if (instance == null || instance.root == null) return;
        instance.BuildCallout();
        instance.calloutText.text = text;
        instance.calloutNext = onNext;
        bool hasButton = !string.IsNullOrEmpty(buttonText);
        instance.calloutButton.gameObject.SetActive(hasButton);
        if (hasButton) UIFactory.SetButtonText(instance.calloutButton, buttonText);
        instance.callout.SetAsLastSibling();
        if (!instance.callout.gameObject.activeSelf) instance.callout.gameObject.SetActive(true);
    }

    public static void HideCallout()
    {
        if (instance == null || instance.callout == null) return;
        instance.callout.gameObject.SetActive(false);
        instance.calloutNext = null;
    }

    private void BuildCallout()
    {
        if (callout != null) return;

        Image background = UIFactory.Box(root, new Color(0.08f, 0.06f, 0.04f, 0.96f), "TutorialCallout", true);
        callout = background.rectTransform;
        callout.anchorMin = new Vector2(0f, 0f);
        callout.anchorMax = new Vector2(1f, 0f);
        callout.pivot = new Vector2(0.5f, 0f);
        callout.offsetMin = new Vector2(30f, 30f);
        callout.offsetMax = new Vector2(-30f, 30f + 330f);
        Outline outline = background.gameObject.AddComponent<Outline>();
        outline.effectColor = UIFactory.Gold;
        outline.effectDistance = new Vector2(4f, -4f);

        calloutText = UIFactory.Label(callout, string.Empty, 34f, Color.white, TextAlignmentOptions.Center);
        UIFactory.Stretch(calloutText.rectTransform, new Vector2(0f, 0.36f), Vector2.one, new Vector2(24f, 0f), new Vector2(-24f, -14f));
        calloutText.textWrappingMode = TextWrappingModes.Normal;
        calloutText.overflowMode = TextOverflowModes.Ellipsis;
        calloutText.enableAutoSizing = true;
        calloutText.fontSizeMin = 18f;
        calloutText.fontSizeMax = 34f;
        calloutText.richText = true;

        calloutButton = UIFactory.Button(callout, string.Empty, UIFactory.Green, () =>
        {
            System.Action next = calloutNext;
            calloutNext = null;
            Feedback.Tap(null);
            next?.Invoke();
        }, 32f);
        RectTransform buttonRect = (RectTransform)calloutButton.transform;
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.sizeDelta = new Vector2(380f, 100f);
        buttonRect.anchoredPosition = new Vector2(0f, 18f);
        PulseScale.Begin(buttonRect);

        callout.gameObject.SetActive(false);
    }

    public static void Toast(string text)
    {
        if (instance == null || instance.toastLabel == null || string.IsNullOrEmpty(text)) return;
        instance.toastLabel.text = text;
        instance.toastTime = 2.5f;
        instance.toastGroup.alpha = 1f;
        instance.toastGroup.gameObject.SetActive(true);
    }

    public static void Open(MetaWindow window)
    {
        if (instance != null) instance.OpenWindow(window);
    }

    public static void Close()
    {
        if (instance != null) instance.CloseWindow();
    }

    /// <summary>Перебудовує вміст відкритого вікна (після покупки, отримання нагороди).</summary>
    public static void Rebuild()
    {
        if (instance != null && instance.currentWindow != null) instance.BuildWindowContent();
    }

    // ---------- Побудова ----------

    private void BuildCanvas()
    {
        UIFactory.Font = FindGameFont();

        var canvasObject = new GameObject("MetaCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
        AdaptiveUI.Apply(scaler); // на планшеті не роздуваємо панелі й вікна

        root = (RectTransform)canvasObject.transform;

        BuildBar();
        BuildBoostStrip();
        BuildCatchButton();
        BuildToast();
        BuildWindowLayer();

        ZekWorker.EscapeStarted += OnEscapeStarted;
        ZekWorker.EscapeCompleted += OnEscapeCompleted;
    }

    // ---------- Втеча зека: «Лови!» і повернення за рекламу ----------

    private readonly List<ZekWorker> escapees = new List<ZekWorker>();
    private RectTransform catchButton;
    private Image catchFill;
    private ZekWorker catchTarget;
    private float catchProgress;
    private float lastEscapeOfferTime = -1000f;

    private void BuildCatchButton()
    {
        Button button = UIFactory.Button(root, string.Empty, UIFactory.Red, OnCatchTap, 40f);
        button.transition = Selectable.Transition.None;
        catchButton = (RectTransform)button.transform;
        catchButton.name = "CatchButton";
        catchButton.anchorMin = catchButton.anchorMax = new Vector2(0.5f, 0f);
        catchButton.pivot = new Vector2(0.5f, 0f);
        catchButton.sizeDelta = new Vector2(620f, 170f);
        catchButton.anchoredPosition = new Vector2(0f, BarHeight + 240f);

        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
        UIFactory.Stretch(label.rectTransform, new Vector2(0f, 0.3f), Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, -8f));
        label.text = LocalizationManager.Get("catch_button");

        Image progressBack = UIFactory.Box(catchButton, new Color(0f, 0f, 0f, 0.4f), "Progress");
        UIFactory.Stretch(progressBack.rectTransform, new Vector2(0.06f, 0.1f), new Vector2(0.94f, 0.28f));
        catchFill = UIFactory.Box(progressBack.transform, UIFactory.Gold, "Fill");
        UIFactory.SetProgress(catchFill, 0f);

        catchButton.gameObject.SetActive(false);
    }

    private void OnEscapeStarted(ZekWorker zek)
    {
        if (zek != null && !escapees.Contains(zek)) escapees.Add(zek);
    }

    private void OnCatchTap()
    {
        if (catchTarget == null || !catchTarget.CanBeCaught) return;

        int required = Mathf.Max(2, GameBalance.Default.catchTapsRequired - PrestigeShop.CatchTapsReduction);
        catchProgress += 1f / required;
        Feedback.Vibrate(12);
        if (catchButton.GetComponent<PulseScale>() == null) Feedback.Punch(catchButton, 0.06f, 0.12f);

        if (catchProgress >= 1f)
        {
            catchTarget.Catch();
            escapees.Remove(catchTarget);
            catchTarget = null;
            catchProgress = 0f;
            Feedback.Vibrate(40);
            Toast(LocalizationManager.Get("toast_zek_caught"));
            PlayerLevel.AddXp(GameBalance.Default.xpZekCaught);
        }
    }

    private void UpdateCatchButton()
    {
        if (catchButton == null) return;

        Workshop current = WorkshopManager.Instance != null ? WorkshopManager.Instance.CurrentWorkshop : null;
        escapees.RemoveAll(z => z == null || !z.CanBeCaught);

        ZekWorker target = null;
        if (currentWindow == null && !SettingsUI.IsOpen && escapees.Count > 0)
        {
            if (catchTarget != null && escapees.Contains(catchTarget)) target = catchTarget;
            else
            {
                foreach (ZekWorker zek in escapees)
                    if (zek.Workshop == current) { target = zek; break; }
                if (target == null) target = escapees[0];
            }
        }

        if (target != catchTarget)
        {
            catchTarget = target;
            catchProgress = 0f;
        }

        bool show = catchTarget != null;
        if (catchButton.gameObject.activeSelf != show) catchButton.gameObject.SetActive(show);
        if (!show) return;

        float decay = GameBalance.Default.catchProgressDecay * (TutorialManager.IsActive ? 0.4f : 1f); // у навчанні легше
        catchProgress = Mathf.Max(0f, catchProgress - decay * Time.unscaledDeltaTime);
        UIFactory.SetProgress(catchFill, catchProgress);
    }

    private void OnEscapeCompleted(ZekWorker zek, int lostLevel)
    {
        // Новачок того самого рівня (утік зек 1-го рівня) — повертати нічого
        if (zek == null || lostLevel <= zek.level || TutorialManager.IsActive || WorkshopManager.Instance == null) return;
        if (currentWindow is EscapeOfferWindow || pendingWindow is EscapeOfferWindow) return;
        if (Time.unscaledTime - lastEscapeOfferTime < GameBalance.Default.escapeOfferCooldown) return;

        lastEscapeOfferTime = Time.unscaledTime;
        var offer = new EscapeOfferWindow(zek, lostLevel);

        // Якщо гравець зараз в іншому вікні — пропозиція з'явиться одразу, як він його закриє
        if (currentWindow != null)
        {
            if (pendingWindow == null) pendingWindow = offer;
            return;
        }
        OpenWindow(offer);
    }

    private static TMP_FontAsset FindGameFont()
    {
        if (EconomyManager.Instance != null && EconomyManager.Instance.tMoney != null && EconomyManager.Instance.tMoney.font != null)
            return EconomyManager.Instance.tMoney.font;
        return TMP_Settings.defaultFontAsset;
    }

    private static void FindIcons()
    {
        if (UIFactory.GemIcon != null && UIFactory.CoinIcon != null) return;
        if (PersistentUI.Instance == null) return;

        foreach (Image image in PersistentUI.Instance.GetComponentsInChildren<Image>(true))
        {
            if (image.name == "ImageGems" && UIFactory.GemIcon == null) UIFactory.GemIcon = image.sprite;
            else if (image.name == "ImageMoney" && UIFactory.CoinIcon == null) UIFactory.CoinIcon = image.sprite;
        }
    }

    private void BuildBar()
    {
        Image background = UIFactory.Box(root, new Color(0.1f, 0.07f, 0.05f, 0.88f), "MetaBar", true);
        bar = background.rectTransform;
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.offsetMin = new Vector2(12f, 12f);
        bar.offsetMax = new Vector2(-12f, 12f + BarHeight);

        RectTransform row = UIFactory.HRow(bar, 10f, new RectOffset(12, 12, 14, 14), TextAnchor.MiddleCenter);
        UIFactory.Fill(row);
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.childForceExpandWidth = true;

        if (BuildFlavor.ShopEnabled)
            AddBarButton(row, "shop", "meta_shop", new Color(0.95f, 0.5f, 0.15f), () => OpenWindow(new ShopWindow()));
        // «Нагороди»: щоденна нагорода, завдання й досягнення — вкладки одного вікна (id лишився "achievements" для туторіалу)
        AddBarButton(row, "achievements", "meta_achievements", UIFactory.Gold, () => OpenWindow(TabbedWindows.Rewards()));
        // «Персонажі»: охоронці (картки й скіни) і зеки (скіни) — одне вікно замість «Скінів» і «Охоронців»
        AddBarButton(row, "characters", "meta_characters", UIFactory.Blue, () => OpenWindow(new CharactersWindow()));
        AddBarButton(row, "boosts", "meta_boosts", UIFactory.Green, () => OpenWindow(new BoostsWindow()));
        AddBarButton(row, "prestige", "meta_prestige", new Color(0.6f, 0.35f, 0.85f), () => OpenWindow(TabbedWindows.Prestige()));
    }

    private void AddBarButton(RectTransform row, string id, string labelKey, Color color, UnityEngine.Events.UnityAction onClick)
    {
        Button button = UIFactory.Button(row, LocalizationManager.Get(labelKey), color, () =>
        {
            Feedback.Tap(barButtons[id].button.transform);
            onClick();
        }, 30f);
        UIFactory.Size(button, -1, -1, 1f);
        button.gameObject.name = "Bar_" + id;

        Image badgeBackground = UIFactory.Box(button.transform, UIFactory.Red, "Badge");
        RectTransform badgeRect = badgeBackground.rectTransform;
        badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(0.5f, 0.5f);
        badgeRect.sizeDelta = new Vector2(52f, 52f);
        badgeRect.anchoredPosition = new Vector2(-8f, -8f);
        TextMeshProUGUI badge = UIFactory.Label(badgeBackground.transform, "!", 30f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        UIFactory.Fill(badge.rectTransform);
        badgeBackground.gameObject.SetActive(false);

        barButtons[id] = (button, badge);
    }

    private void BuildBoostStrip()
    {
        boostStrip = UIFactory.HRow(root, 10f, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter);
        boostStrip.name = "BoostStrip";
        boostStrip.anchorMin = new Vector2(0f, 0f);
        boostStrip.anchorMax = new Vector2(1f, 0f);
        boostStrip.pivot = new Vector2(0.5f, 0f);
        boostStrip.offsetMin = new Vector2(20f, BarHeight + 24f);
        boostStrip.offsetMax = new Vector2(-20f, BarHeight + 24f + 64f);
        boostStrip.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
    }

    private void BuildToast()
    {
        Image background = UIFactory.Box(root, new Color(0f, 0f, 0f, 0.82f), "Toast");
        RectTransform rect = background.rectTransform;
        rect.anchorMin = new Vector2(0.1f, 0f);
        rect.anchorMax = new Vector2(0.9f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(0f, BarHeight + 100f);
        rect.offsetMax = new Vector2(0f, BarHeight + 100f + 110f);

        toastLabel = UIFactory.Label(rect, string.Empty, 34f, Color.white);
        UIFactory.Stretch(toastLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(20f, 8f), new Vector2(-20f, -8f));
        toastGroup = background.gameObject.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;
        background.gameObject.SetActive(false);
    }

    private void BuildWindowLayer()
    {
        windowLayer = UIFactory.Node("Window", root);
        UIFactory.Fill(windowLayer);

        var dim = windowLayer.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.6f);
        var dimButton = windowLayer.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.onClick.AddListener(OnOutsideTap);

        Image panel = UIFactory.Box(windowLayer, UIFactory.Panel, "Panel", true);
        UIFactory.Stretch(panel.rectTransform, new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.86f));

        Image header = UIFactory.Box(panel.transform, UIFactory.PanelLight, "Header");
        RectTransform headerRect = header.rectTransform;
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.offsetMin = new Vector2(0f, -130f);
        headerRect.offsetMax = Vector2.zero;

        windowTitle = UIFactory.Label(headerRect, string.Empty, 52f, UIFactory.Gold, TextAlignmentOptions.Center, FontStyles.Bold);
        UIFactory.Stretch(windowTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(130f, 10f), new Vector2(-130f, -10f));

        Button close = UIFactory.Button(headerRect, "X", UIFactory.Red, CloseByPlayer, 44f);
        closeButton = close.gameObject;
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 0.5f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.sizeDelta = new Vector2(96f, 96f);
        closeRect.anchoredPosition = new Vector2(-18f, 0f);

        RectTransform body = UIFactory.Node("Body", panel.transform);
        UIFactory.Stretch(body, Vector2.zero, Vector2.one, new Vector2(0f, 16f), new Vector2(0f, -140f));
        windowContent = UIFactory.Scroll(body, 18f, new RectOffset(26, 26, 10, 30));

        windowLayer.gameObject.SetActive(false);
    }

    // ---------- Вікна ----------

    private void OpenWindow(MetaWindow window)
    {
        if (window == null) return;
        if (windowLayer == null)
        {
            pendingWindow = window; // інтерфейс ще будується — відкриємо одразу після нього
            return;
        }

        // Вікно, яке не можна закрити (згода), лишається; нове відкриється одразу після нього
        if (currentWindow != null && !currentWindow.Closable && currentWindow != window)
        {
            pendingWindow = window;
            return;
        }

        FindIcons();
        MetaWindow previous = currentWindow;
        currentWindow = window;
        if (previous != null && previous != window) previous.OnClosed();
        if (closeButton != null) closeButton.SetActive(window.Closable);
        windowLayer.gameObject.SetActive(true);
        BuildWindowContent();
        Feedback.Punch(windowLayer.Find("Panel"), 0.06f, 0.22f);
    }

    private void BuildWindowContent()
    {
        if (currentWindow == null) return;
        for (int i = windowContent.childCount - 1; i >= 0; i--) Destroy(windowContent.GetChild(i).gameObject);
        windowTitle.text = LocalizationManager.Get(currentWindow.TitleKey);
        currentWindow.Build(windowContent);
        currentWindow.Refresh();
    }

    // Дотик повз вікно: деякі вікна (пропозиція повернути втікача) закриваються лише хрестиком
    private void OnOutsideTap()
    {
        if (currentWindow != null && !currentWindow.CloseOnOutsideTap) return;
        CloseByPlayer();
    }

    // Хрестик або дотик повз вікно
    private void CloseByPlayer()
    {
        if (currentWindow != null && !currentWindow.Closable) return;
        CloseWindow();
    }

    private void CloseWindow()
    {
        MetaWindow closed = currentWindow;
        currentWindow = null;
        if (windowLayer != null) windowLayer.gameObject.SetActive(false);
        if (closed != null) closed.OnClosed();

        // Вікно, що чекало (наприклад, офлайн-дохід після згоди), відкриваємо зараз
        if (pendingWindow != null && windowLayer != null)
        {
            MetaWindow next = pendingWindow;
            pendingWindow = null;
            OpenWindow(next);
        }
    }

    // ---------- Оновлення ----------

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (currentWindow == null || currentWindow.Closable) CloseWindow(); // вікно згоди лишається відкритим
        FindIcons();
        if (UIFactory.Font == null || UIFactory.Font == TMP_Settings.defaultFontAsset) UIFactory.Font = FindGameFont();
        CreateIncomeLabel();
        RefreshBadges();
        RebuildBoostStrip();
    }

    private void OnLanguageChanged()
    {
        foreach (var pair in barButtons)
        {
            string key = "meta_" + pair.Key;
            UIFactory.SetButtonText(pair.Value.button, LocalizationManager.Get(key));
            pair.Value.badge.text = pair.Value.badge.text;
        }
        RefreshBadges();
        if (catchButton != null)
        {
            TextMeshProUGUI catchLabel = catchButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (catchLabel != null) catchLabel.text = LocalizationManager.Get("catch_button");
        }
        lastBoostSignature = null;
        RebuildBoostStrip();
        if (currentWindow != null) BuildWindowContent();
    }

    private void Update()
    {
        bool inPrison = WorkshopManager.Instance != null;
        // Кнопки панелі з'являються поступово — коли туторіал знайомить з ними гравця
        bool anyUnlocked = false;
        foreach (var pair in barButtons)
        {
            bool unlocked = TutorialManager.IsUnlocked(pair.Key);
            if (pair.Value.button != null && pair.Value.button.gameObject.activeSelf != unlocked) pair.Value.button.gameObject.SetActive(unlocked);
            anyUnlocked |= unlocked;
        }
        bool show = inPrison && anyUnlocked && (!TutorialManager.IsActive || TutorialManager.ShowsMetaBar) && !SettingsUI.IsOpen;
        if (callout != null && callout.gameObject.activeSelf && currentWindow == null) HideCallout();
        if (bar != null && bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
        if (boostStrip != null && boostStrip.gameObject.activeSelf != show) boostStrip.gameObject.SetActive(show);
        if (!inPrison && currentWindow != null && currentWindow.RequiresPrison) CloseWindow();

        UpdateCatchButton();

        if (toastTime > 0f)
        {
            toastTime -= Time.unscaledDeltaTime;
            toastGroup.alpha = Mathf.Clamp01(toastTime / 0.4f);
            if (toastTime <= 0f) toastGroup.gameObject.SetActive(false);
        }

        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer < RefreshInterval) return;
        refreshTimer = 0f;

        UpdateIncomeLabel();
        UpdateBoostStrip();
        RefreshBadges();
        if (currentWindow != null) currentWindow.Refresh();

        // Після повернення з фону чекаємо звірки часу, щоб правильно визначити, чи настав новий день
        if (show && !TutorialManager.IsActive && currentWindow == null && !TrustedTime.IsStale &&
            dailyShownForDay != TrustedTime.LocalToday && DailyReward.CanClaim)
        {
            dailyShownForDay = TrustedTime.LocalToday;
            OpenWindow(TabbedWindows.Rewards(TabbedWindows.RewardsDaily));
        }

        // Стартовий набір: одна пропозиція за сеанс, поки діє обмежена пропозиція
        if (show && !TutorialManager.IsActive && !starterShownThisSession && currentWindow == null && Monetization.ShouldShowStarterPopup)
        {
            starterShownThisSession = true;
            Monetization.MarkStarterPopupShown();
            OpenWindow(new StarterPackWindow());
        }
    }

    private void RefreshBadges()
    {
        SetBadge("achievements", TabbedWindows.RewardsClaimable());
        SetBadge("prestige", Prestige.CanPrestige || PrestigeShop.AffordableCount() > 0 ? 1 : 0, "!");
    }

    private void SetBadge(string id, int count, string text = null)
    {
        if (!barButtons.TryGetValue(id, out var entry) || entry.badge == null) return;
        GameObject badge = entry.badge.transform.parent.gameObject;
        badge.SetActive(count > 0);
        entry.badge.text = text ?? count.ToString();
    }

    // ---------- Активні бусти ----------

    private void RebuildBoostStrip()
    {
        if (boostStrip == null) return;
        string signature = BoostSignature();
        if (signature == lastBoostSignature) return;
        lastBoostSignature = signature;

        for (int i = boostStrip.childCount - 1; i >= 0; i--) Destroy(boostStrip.GetChild(i).gameObject);

        foreach (var def in GameBalance.Default.boosts)
        {
            if (def == null || !Boosts.IsActive(def)) continue;
            Image chip = UIFactory.Box(boostStrip, new Color(0.15f, 0.45f, 0.2f, 0.92f), "Boost_" + def.id);
            UIFactory.Size(chip, 300f, 64f);
            TextMeshProUGUI label = UIFactory.Label(chip.transform, string.Empty, 28f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f));
            label.name = def.id;
        }
        UpdateBoostStrip();
    }

    private static string BoostSignature()
    {
        var builder = new System.Text.StringBuilder();
        foreach (var def in GameBalance.Default.boosts)
            if (def != null && Boosts.IsActive(def)) builder.Append(def.id).Append(';');
        return builder.ToString();
    }

    private void UpdateBoostStrip()
    {
        if (boostStrip == null) return;
        if (BoostSignature() != lastBoostSignature)
        {
            RebuildBoostStrip();
            return;
        }

        foreach (TextMeshProUGUI label in boostStrip.GetComponentsInChildren<TextMeshProUGUI>())
        {
            BoostDef def = GameBalance.Default.GetBoost(label.name);
            if (def == null) continue;
            label.text = LocalizationManager.Get("boost_short_" + def.id) + "  " + UIFactory.FormatTime(Boosts.Remaining(def));
        }
    }

    // ---------- Дохід за секунду ----------

    private void CreateIncomeLabel()
    {
        if (incomeLabel != null) return;
        if (EconomyManager.Instance == null || EconomyManager.Instance.tMoney == null) return;

        TextMeshProUGUI money = EconomyManager.Instance.tMoney;

        // Сума не вилазить за плашку: шрифт зменшується, а не виходить за межі
        money.enableAutoSizing = true;
        money.fontSizeMin = Mathf.Min(money.fontSizeMin, 14f);
        money.textWrappingMode = TextWrappingModes.NoWrap;
        money.overflowMode = TextOverflowModes.Ellipsis;

        var go = new GameObject("TextIncomeRate", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = money.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(money.transform, false);
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(0f, money.rectTransform.rect.height * 0.55f);
        rect.anchoredPosition = new Vector2(0f, 2f);

        incomeLabel = go.GetComponent<TextMeshProUGUI>();
        incomeLabel.font = money.font;
        incomeLabel.fontSize = money.fontSizeMax * 0.5f;
        incomeLabel.fontSizeMax = money.fontSizeMax * 0.5f;
        incomeLabel.fontSizeMin = 10f;
        incomeLabel.enableAutoSizing = true;
        incomeLabel.alignment = TextAlignmentOptions.TopLeft;
        incomeLabel.textWrappingMode = TextWrappingModes.NoWrap;
        incomeLabel.overflowMode = TextOverflowModes.Ellipsis;
        incomeLabel.color = new Color(0.55f, 0.95f, 0.45f, 1f);
        incomeLabel.raycastTarget = false;
    }

    private void UpdateIncomeLabel()
    {
        if (incomeLabel == null) return;

        double rate = TotalIncomePerSecond();
        bool show = rate > 0 || WorkshopManager.Instance != null;
        if (incomeLabel.gameObject.activeSelf != show) incomeLabel.gameObject.SetActive(show);
        if (!show) return;

        incomeLabel.text = LocalizationManager.Get("income_per_sec", NumberFormatter.Format(rate));
    }

    /// <summary>Дохід за секунду з усіх в'язниць і цехів — однаковий у кожній сцені (див. IncomeRate.TotalPerSecond).</summary>
    public static double TotalIncomePerSecond() => IncomeRate.TotalPerSecond;
}
