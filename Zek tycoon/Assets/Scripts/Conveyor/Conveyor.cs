using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Conveyor : MonoBehaviour
{
    [Header("Run prisoner")]
    public ZekWorker worker;
    public GameObject workButton;

    // У спрайта кнопки є прозорі поля: сама кнопка займає приблизно цю частку висоти картинки
    private const float BUTTON_VISIBLE_HEIGHT = 0.62f;
    private const float BUTTON_GAP = 0.03f;

    private bool isAutomated;
    private bool clickHooked;

    private void Awake()
    {
        AutoSetup();
        CancelClickOnDrag.AttachToWorldCanvases(gameObject);
    }

    /// <summary>
    /// Сам знаходить і з'єднує зека, дерево, склад і кнопку, якщо їх не призначили в інспекторі.
    /// Завдяки цьому конвеєр працює в будь-якому цеху, навіть якщо його забули налаштувати в сцені.
    /// </summary>
    public void AutoSetup()
    {
        // 1. Кнопка запуску
        Button button = workButton != null ? workButton.GetComponent<Button>() : null;
        if (button == null)
        {
            button = GetComponentInChildren<Button>(true);
            if (button != null) workButton = button.gameObject;
        }

        // 2. Зек
        if (worker == null) worker = GetComponentInChildren<ZekWorker>(true);
        if (worker == null)
        {
            Transform zek = FindZekObject();
            if (zek != null) worker = zek.gameObject.AddComponent<ZekWorker>();
        }

        // 3. Дерево і склад для зека
        if (worker != null)
        {
            ResourceNode tree = GetComponentInChildren<ResourceNode>(true);
            ConveyorStorage storage = GetComponentInChildren<ConveyorStorage>(true);
            worker.SetPoints(tree != null ? tree.transform : null, storage != null ? storage.transform : null);
        }

        // 4. Натискання кнопки запускає зека (якщо це ще не призначено в інспекторі)
        if (button != null && !clickHooked && !HasInspectorClick(button))
        {
            button.onClick.AddListener(OnWorkButtonClicked);
            clickHooked = true;
        }

        if (workButton != null)
        {
            // Анімація натискання
            if (workButton.GetComponent<ButtonPressEffect>() == null)
                workButton.AddComponent<ButtonPressEffect>();

            SetupRunLabel();
        }
    }

    // ---------- Сіра платформа на всю ширину екрана ----------

    private const string PLATFORM_PREFIX = "Float";
    private SpriteRenderer platform;
    private float fittedAspect = -1f;
    private float fittedSize = -1f;

    private void Start()
    {
        FitPlatformToScreen();
    }

    // Екран міг змінитися (поворот, інше вікно в редакторі) — підганяємо платформу заново
    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam != null && (!Mathf.Approximately(cam.aspect, fittedAspect) || !Mathf.Approximately(cam.orthographicSize, fittedSize)))
            FitPlatformToScreen();
    }

    /// <summary>
    /// Розтягує нижню сіру платформу конвеєра від лівого до правого краю екрана.
    /// Камера завжди стоїть по центру цеху, тож платформа центрується по цеху.
    /// </summary>
    private void FitPlatformToScreen()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        if (platform == null)
        {
            foreach (SpriteRenderer sprite in GetComponentsInChildren<SpriteRenderer>(true))
                if (sprite.name == PLATFORM_PREFIX || sprite.name.StartsWith(PLATFORM_PREFIX + " ("))
                {
                    platform = sprite;
                    break;
                }
        }
        if (platform == null || platform.sprite == null) return;

        fittedAspect = cam.aspect;
        fittedSize = cam.orthographicSize;

        Workshop workshop = GetComponentInParent<Workshop>();
        float centerX = workshop != null ? workshop.transform.position.x : cam.transform.position.x;
        float width = cam.orthographicSize * cam.aspect * 2f + 0.2f; // трохи більше екрана, щоб краї не просвічували

        Transform t = platform.transform;
        float spriteWidth = platform.sprite.bounds.size.x;
        float parentScale = t.parent != null ? Mathf.Abs(t.parent.lossyScale.x) : 1f;
        if (spriteWidth <= 0f || parentScale <= 0f) return;

        t.localScale = new Vector3(width / (spriteWidth * parentScale), t.localScale.y, t.localScale.z);
        t.position = new Vector3(centerX, t.position.y, t.position.z);
    }

    // ---------- Напис на кнопці запуску (перекладається) ----------

    private const string RUN_LABEL = "RunLabel";
    private const string RUN_BLANK_SPRITE = "UI/RunButtonBlank";
    private static Sprite runBlankSprite;
    private TextMeshProUGUI runLabel;

    private static Sprite RunBlankSprite
    {
        get
        {
            if (runBlankSprite == null)
            {
                Sprite[] sprites = Resources.LoadAll<Sprite>(RUN_BLANK_SPRITE);
                if (sprites != null && sprites.Length > 0) runBlankSprite = sprites[0];
            }
            return runBlankSprite;
        }
    }

    /// <summary>
    /// Ставить на кнопку чисту картинку (без намальованого «RUN») і перекладений напис поверх неї.
    /// Якщо чистої картинки немає — лишається стара з намальованим словом.
    /// </summary>
    private void SetupRunLabel()
    {
        foreach (var label in workButton.GetComponentsInChildren<TMP_Text>(true))
            if (label.name != RUN_LABEL) label.gameObject.SetActive(false);

        Image image = workButton.GetComponent<Image>();
        Sprite blank = RunBlankSprite;
        bool oldArt = image != null && blank != null;
        if (oldArt) image.sprite = blank;

        if (runLabel == null)
        {
            Transform existing = workButton.transform.Find(RUN_LABEL);
            runLabel = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;
        }

        if (runLabel == null)
        {
            var go = new GameObject(RUN_LABEL, typeof(RectTransform));
            go.layer = workButton.layer;
            go.transform.SetParent(workButton.transform, false);
            runLabel = go.AddComponent<TextMeshProUGUI>();
        }

        // Видима частина кнопки — по центру картинки; напис займає її середину
        RectTransform rect = runLabel.rectTransform;
        RectTransform buttonRect = workButton.transform as RectTransform;
        float height = buttonRect != null ? buttonRect.rect.height : 8f;
        float width = buttonRect != null ? buttonRect.rect.width : 16f;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        float side = Mathf.Min(width, height);
        rect.sizeDelta = oldArt
            ? new Vector2(Mathf.Min(width, height * 1.18f) * 0.74f, height * BUTTON_VISIBLE_HEIGHT * 0.62f)
            : new Vector2(side * 0.68f, side * 0.4f);

        TMP_FontAsset font = WorkshopTitleStyle.Font;
        if (font != null) runLabel.font = font;
        runLabel.enableAutoSizing = true;
        runLabel.fontSizeMin = 0.1f;
        runLabel.fontSizeMax = 100f;
        runLabel.alignment = TextAlignmentOptions.Center;
        runLabel.textWrappingMode = TextWrappingModes.NoWrap;
        runLabel.color = new Color32(196, 82, 10, 255);
        runLabel.raycastTarget = false;
        runLabel.margin = Vector4.zero;
        runLabel.gameObject.SetActive(true);

        UpdateRunLabel();
    }

    private void UpdateRunLabel()
    {
        if (runLabel != null) runLabel.text = LocalizationManager.Get("ui_run");
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += UpdateRunLabel;
        UpdateRunLabel();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= UpdateRunLabel;
    }

    // Зек — це об'єкт зі спрайтом і колайдером, який не є деревом чи складом
    private Transform FindZekObject()
    {
        foreach (var col in GetComponentsInChildren<Collider2D>(true))
        {
            if (col.GetComponent<SpriteRenderer>() == null) continue;
            if (col.GetComponent<ResourceNode>() != null || col.GetComponent<ConveyorStorage>() != null) continue;
            return col.transform;
        }
        return null;
    }

    private bool HasInspectorClick(Button button)
    {
        int count = button.onClick.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            if (button.onClick.GetPersistentTarget(i) == this &&
                button.onClick.GetPersistentMethodName(i) == nameof(OnWorkButtonClicked))
                return true;
        }
        return false;
    }

    /// <summary>Ставить кнопку запуску одразу над складом (викликає ZekWorker після розстановки складу на екрані).</summary>
    public void PlaceWorkButtonAbove(Bounds storageBounds)
    {
        if (workButton == null) return;

        var rect = workButton.transform as RectTransform;
        float worldHeight = rect != null ? rect.rect.height * rect.lossyScale.y : 1f;
        float y = storageBounds.max.y + worldHeight * BUTTON_VISIBLE_HEIGHT * 0.5f + BUTTON_GAP;

        workButton.transform.position = new Vector3(storageBounds.center.x, y, workButton.transform.position.z);
    }

    public void OnWorkButtonClicked()
    {
        if (worker != null)
            worker.SendToWork();
        else
            Debug.LogWarning($"[Conveyor] На {name} не підключено ZekWorker");
    }

    /// <summary>Вмикає/вимикає автоматичну роботу (коли в цеху є охоронець).</summary>
    public void SetAutomated(bool automated)
    {
        isAutomated = automated;
        if (workButton != null) workButton.SetActive(!automated);
    }

    public void AutoDispatchInmates()
    {
        if (!isAutomated) SetAutomated(true);
        if (worker != null) worker.SendToWork();
    }
}
