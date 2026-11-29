using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class ZekWorker : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    public enum WorkerState
    {
        Waiting,
        MovingToTree,
        Chopping,
        MovingToStorage,
        Unloading,
        Escaping
    }

    private const float UNLOAD_DURATION = 0.5f;
    private const float TAP_MAX_MOVE = 0.02f;           // частка висоти екрана: більший рух пальця — це вже перетягування карти
    private const float ESCAPE_OFFSCREEN = 1f;          // наскільки далеко за край екрана він вибігає
    private const float SCREEN_MARGIN = 0.02f;      // відступ дерева і складу від краю екрана

    [Header("Точки взаємодії")]
    public Transform treePoint;
    public Transform storagePoint;

    [Header("Характеристики")]
    public int level = 1;
    public float moveSpeed = 2.5f;
    public float chopDuration = 2.0f;
    public int woodCapacity = 5;

    [Header("Риса характеру (якщо порожньо — випадкова з GameBalance)")]
    public ZekTraitSO trait;

    public WorkerState currentState = WorkerState.Waiting;
    public int currentWoodCarried = 0;

    private SpriteRenderer spriteRenderer;
    private Workshop workshop;
    private ConveyorStorage storage;

    // Зек ходить лише вздовж дороги (по горизонталі): від краю складу до краю дерева
    private Vector3 treeWalkPoint;
    private Vector3 storageWalkPoint;
    private bool walkPointsReady;

    private TextMeshPro levelLabel;

    // Покадрова анімація
    private const float RECEIVE_DURATION = 0.6f; // скільки зек показує здобуті дрова після рубки
    private ZekAnimationSet animations;
    private Animator animator;
    private bool isReceiving;
    private bool isEscaping;

    private Vector2 pressPosition;
    private bool pressValid;

    // Множник швидкості роботи від охоронця цеху: прискорює і ходьбу, і рубку, і розвантаження
    private float WorkSpeedMultiplier =>
        Mathf.Max(0.01f, (workshop != null ? workshop.GetSpeedMultiplier() : 1f) * Boosts.GetMultiplier(BoostType.ZekSpeed) *
                         PrestigeShop.ZekSpeedMultiplier * PromoMode.ZekSpeedMultiplier);
    private float EffectiveSpeed => moveSpeed * WorkSpeedMultiplier * (trait != null ? trait.moveSpeedMultiplier : 1f);
    private float EffectiveChopDuration => chopDuration / (WorkSpeedMultiplier * (trait != null ? Mathf.Max(0.1f, trait.workSpeedMultiplier) : 1f));
    private float EffectiveUnloadDuration => UNLOAD_DURATION / WorkSpeedMultiplier;

    /// <summary>Скільки ресурсу зек несе за ходку з урахуванням риси.</summary>
    public int EffectiveCapacity => Mathf.Max(1, Mathf.RoundToInt(woodCapacity * (trait != null ? trait.capacityMultiplier : 1f)));

    /// <summary>Шанс утечі на одну перевірку: цех (охоронець) × риса × випадкова подія (бунт).</summary>
    private float EffectiveEscapeChance =>
        workshop == null ? 0f : Mathf.Clamp01(Mathf.Max(PromoMode.Enabled ? GameBalance.Default.promoMinEscapeChance : 0f,
                                                        workshop.GetCurrentEscapeChance() *
                                                        (trait != null ? trait.escapeChanceMultiplier : 1f) * RandomEvents.EscapeMultiplier *
                                                        PrestigeShop.EscapeMultiplier));

    private static float EscapeCheckInterval =>
        Mathf.Max(1f, (PromoMode.Enabled ? GameBalance.Default.promoEscapeCheckInterval : GameBalance.Default.escapeCheckInterval) *
                      RandomEvents.EscapeIntervalMultiplier);

    /// <summary>Нова риса (зміна за кристали, новий зек після втечі, відновлення зі збереження).</summary>
    public void SetTrait(ZekTraitSO newTrait)
    {
        if (newTrait != null) trait = newTrait;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        if (animator == null) animator = gameObject.AddComponent<Animator>();
        workshop = GetComponentInParent<Workshop>();
        if (storagePoint != null) storage = storagePoint.GetComponent<ConveyorStorage>();

        lastEscapeCheckTime = Time.time;

        // Характеристики беремо з таблиці рівнів (GameBalance → Zek Levels), а не зі значень у префабі.
        // Рівень зі збереження WorkshopManager виставить пізніше тим самим SetLevel.
        // «Досвідчені новачки» з магазину престижу: нові зеки приходять на кілька рівнів вище
        SetLevel(Mathf.Max(level, 1 + PrestigeShop.NewcomerLevelBonus), ZekUpgradeUI.Database);

        // Новий зек приходить зі своєю рисою. Риса зі збереження (WorkshopManager) замінить її пізніше.
        if (trait == null) trait = ZekTraitSO.PickRandom();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshLevelLabel;
        ZekSkins.Changed += ApplySkin;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshLevelLabel;
        ZekSkins.Changed -= ApplySkin;
        escapers.Remove(this); // вимкнений зек не має блокувати втечі інших
    }

    // Скін з магазину: відтінок і, якщо задано, власні кадри анімації
    private void ApplySkin()
    {
        if (spriteRenderer != null) spriteRenderer.color = ZekSkins.Tint;
        ZekAnimationSet skinAnimations = ZekSkins.Animations;
        if (skinAnimations != null && skinAnimations != animations) animations = skinAnimations;

        // Скін зі своїми кадрами — головніший; інакше анімації ресурсу в'язниці (кайло, вугілля, золото, уран)
        RuntimeAnimatorController controller = animations != null ? animations.zekController : null;
        bool skinHasOwnFrames = animations != null && animations != ZekAnimationSet.Default;
        RuntimeAnimatorController resourceController = PrisonResources.ZekAnimator;
        if (!skinHasOwnFrames && resourceController != null) controller = resourceController;
        if (animator != null && controller != null && animator.runtimeAnimatorController != controller)
        {
            animator.runtimeAnimatorController = controller;
            Animate();
            animator.Update(0f);
        }
    }

    private void Start()
    {
        currentState = WorkerState.Waiting;

        // Спершу ставимо кадр «стоїть», щоб розміри й напис рівня рахувались від нової картинки
        animations = ZekSkins.Animations;
        ApplySkin();

        FitToScreen();
        StandOnGround();
        CalculateWalkPoints();

        Conveyor conveyor = GetComponentInParent<Conveyor>();
        if (conveyor != null && TryGetBounds(storagePoint, out Bounds storageBounds))
            conveyor.PlaceWorkButtonAbove(storageBounds);
        if (storagePoint != null)
            transform.position = new Vector3(storageWalkPoint.x, transform.position.y, transform.position.z);

        CreateLevelLabel();
    }

    // ---------- Розташування ----------

    private static bool TryGetBounds(Transform target, out Bounds bounds)
    {
        Renderer r = target != null ? target.GetComponentInChildren<Renderer>() : null;
        bounds = r != null ? r.bounds : default;
        return r != null;
    }

    /// <summary>Зсуває дерево і склад так, щоб вони повністю вміщались на екрані за будь-якого співвідношення сторін.</summary>
    private void FitToScreen()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        // Камера завжди стоїть по центру цеху і рухається лише вгору-вниз
        float centerX = workshop != null ? workshop.transform.position.x : cam.transform.position.x;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float left = centerX - halfWidth + SCREEN_MARGIN;
        float right = centerX + halfWidth - SCREEN_MARGIN;

        ShiftInside(treePoint, left, right);
        ShiftInside(storagePoint, left, right);
    }

    /// <summary>
    /// Ставить зека ногами на ту саму висоту, де стоїть склад (на сіру платформу).
    /// Кадри зеків мають різні прозорі поля знизу, тож без цього зек міг з'являтися нижче платформи.
    /// </summary>
    private void StandOnGround()
    {
        if (spriteRenderer == null || storagePoint == null) return;

        // Міряємо по кадру анімації «стоїть», а не по картинці з префаба
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            Animate();
            animator.Update(0f);
        }

        SpriteRenderer ground = storagePoint.GetComponentInChildren<SpriteRenderer>();
        if (!TryVisibleBottom(spriteRenderer, out float feet) || !TryVisibleBottom(ground, out float floor)) return;

        float shift = floor - feet;
        if (Mathf.Abs(shift) > 0.01f) transform.position += new Vector3(0f, shift, 0f);
    }

    /// <summary>Нижній край намальованої частини спрайта (без прозорих полів) у світових координатах.</summary>
    private static bool TryVisibleBottom(SpriteRenderer renderer, out float bottom)
    {
        bottom = 0f;
        if (renderer == null || renderer.sprite == null) return false;

        Vector2[] vertices = renderer.sprite.vertices;
        if (vertices == null || vertices.Length == 0)
        {
            bottom = renderer.bounds.min.y;
            return true;
        }

        bottom = float.MaxValue;
        Transform t = renderer.transform;
        foreach (Vector2 v in vertices)
            bottom = Mathf.Min(bottom, t.TransformPoint(new Vector3(v.x, renderer.flipY ? -v.y : v.y, 0f)).y);
        return true;
    }

    private static void ShiftInside(Transform target, float left, float right)
    {
        if (!TryGetBounds(target, out Bounds b) || b.size.x >= right - left) return;

        float shift = 0f;
        if (b.max.x > right) shift = right - b.max.x;
        else if (b.min.x < left) shift = left - b.min.x;

        if (shift != 0f) target.position += new Vector3(shift, 0f, 0f);
    }

    private void CalculateWalkPoints()
    {
        if (treePoint == null || storagePoint == null) return;

        float treeX = treePoint.position.x;
        float storageX = storagePoint.position.x;
        bool treeOnRight = treeX >= storageX;

        // Зупиняємось біля краю дерева / складу, а не в їхньому центрі
        float treeEdge = TryGetBounds(treePoint, out Bounds tree) ? (treeOnRight ? tree.min.x : tree.max.x) : treeX;
        float storageEdge = TryGetBounds(storagePoint, out Bounds store) ? (treeOnRight ? store.max.x : store.min.x) : storageX;

        // Якщо дерево і склад перекриваються — ходимо між їхніми центрами
        if (treeOnRight ? storageEdge < treeEdge : storageEdge > treeEdge)
        {
            treeX = treeEdge;
            storageX = storageEdge;
        }

        Vector3 road = transform.position; // висота дороги = висота, на якій стоїть зек
        treeWalkPoint = new Vector3(treeX, road.y, road.z);
        storageWalkPoint = new Vector3(storageX, road.y, road.z);
        walkPointsReady = true;
    }

    // ---------- Напис рівня ----------

    private void CreateLevelLabel()
    {
        if (levelLabel != null) return;

        levelLabel = LevelLabel.Create(transform, spriteRenderer);
        RefreshLevelLabel();
    }

    private void RefreshLevelLabel()
    {
        if (isEscaping) return; // поки тікає, над ним напис «Втік!»
        LevelLabel.SetLevel(levelLabel, level);
    }

    // ---------- Анімація ----------

    private void Animate()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        int state;
        if (isReceiving || currentState == WorkerState.Unloading) state = ZekAnimationSet.STATE_RECEIVE;
        else if (currentState == WorkerState.Chopping) state = ZekAnimationSet.STATE_CHOP;
        else if (currentState == WorkerState.Waiting) state = ZekAnimationSet.STATE_IDLE;
        else state = ZekAnimationSet.STATE_WALK;

        if (animator.GetInteger(ZekAnimationSet.StateParameter) != state)
            animator.SetInteger(ZekAnimationSet.StateParameter, state);
    }

    private void Update()
    {
        Animate();

        switch (currentState)
        {
            case WorkerState.MovingToTree:
                if (walkPointsReady) MoveTowards(treeWalkPoint, () => StartCoroutine(ChopRoutine()));
                break;
            case WorkerState.MovingToStorage:
                if (walkPointsReady) MoveTowards(storageWalkPoint, () => StartCoroutine(UnloadRoutine()));
                break;
        }
    }

    /// <summary>Задає дерево і склад, якщо їх не призначили в інспекторі (викликає Conveyor.AutoSetup).</summary>
    public void SetPoints(Transform tree, Transform storageTransform)
    {
        if (treePoint == null) treePoint = tree;
        if (storagePoint == null) storagePoint = storageTransform;
        if (storage == null && storagePoint != null) storage = storagePoint.GetComponent<ConveyorStorage>();
    }

    public void SendToWork()
    {
        if (currentState == WorkerState.Waiting)
            currentState = WorkerState.MovingToTree;
    }

    /// <summary>Встановлює рівень і характеристики з бази рівнів.</summary>
    public void SetLevel(int newLevel, ZekLevelsData database)
    {
        if (database == null || database.levels == null || database.levels.Length == 0)
        {
            level = Mathf.Max(1, newLevel);
            RefreshLevelLabel();
            return;
        }

        level = Mathf.Clamp(newLevel, 1, database.levels.Length);
        var stats = database.levels[level - 1];
        moveSpeed = stats.moveSpeed;
        woodCapacity = stats.woodCapacity;
        chopDuration = stats.chopDuration;
        RefreshLevelLabel();
    }

    /// <summary>Приблизний дохід за секунду при безперервній роботі (для офлайн-доходу).</summary>
    public double EstimateIncomePerSecond()
    {
        if (treePoint == null || storagePoint == null || storage == null) return 0;

        float distance = walkPointsReady
            ? Mathf.Abs(treeWalkPoint.x - storageWalkPoint.x)
            : Vector2.Distance(treePoint.position, storagePoint.position);
        float speed = Mathf.Max(0.01f, EffectiveSpeed);
        float cycleSeconds = 2f * distance / speed + EffectiveChopDuration + EffectiveUnloadDuration;
        if (cycleSeconds <= 0) return 0;

        // Шанс утечі перевіряється раз на escapeCheckInterval, тож на одну ходку припадає лише його частка
        // Для офлайн-доходу беремо звичайний шанс, без випадкових подій
        float interval = Mathf.Max(cycleSeconds, GameBalance.Default.escapeCheckInterval);
        float baseEscape = workshop != null
            ? workshop.GetCurrentEscapeChance() * (trait != null ? trait.escapeChanceMultiplier : 1f) * PrestigeShop.EscapeMultiplier
            : 0f;
        float escape = Mathf.Clamp01(baseEscape) * cycleSeconds / interval;
        double multiplier = EconomyManager.Instance != null ? EconomyManager.Instance.PassiveIncomeMultiplier : 1.0;
        double traitIncome = trait != null ? trait.incomeMultiplier : 1.0;
        return EffectiveCapacity * storage.PricePerWood * multiplier * traitIncome * Mathf.Clamp01(1f - escape) / cycleSeconds;
    }

    private void MoveTowards(Vector3 targetPosition, System.Action onReached)
    {
        if (spriteRenderer != null)
        {
            if (targetPosition.x > transform.position.x) spriteRenderer.flipX = false;
            else if (targetPosition.x < transform.position.x) spriteRenderer.flipX = true;
        }

        transform.position = Vector3.MoveTowards(transform.position, targetPosition, EffectiveSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetPosition) <= 0.02f)
            onReached?.Invoke();
    }

    private IEnumerator ChopRoutine()
    {
        currentState = WorkerState.Chopping;

        // Зек рубає обличчям до дерева
        if (spriteRenderer != null && walkPointsReady) spriteRenderer.flipX = treeWalkPoint.x < storageWalkPoint.x;

        // Наприкінці рубки коротко показує здобуті дрова (загальний час рубки не змінюється)
        float chopTime = EffectiveChopDuration; // з охоронцем зек рубає швидше
        float receiveTime = Mathf.Min(RECEIVE_DURATION, chopTime * 0.4f);
        yield return new WaitForSeconds(chopTime - receiveTime);
        isReceiving = true;
        yield return new WaitForSeconds(receiveTime);
        isReceiving = false;

        // Шанс втечі: замість нести дрова зек тікає, ходка пропадає. Охоронець зменшує цей шанс.
        // Шанс перевіряється не після кожної ходки, а не частіше ніж раз на escapeCheckInterval секунд.
        // Під час туторіалу випадкових втеч немає: гравець ще не знає про них, туторіал сам покаже одну.
        // Риса зека та бунт (випадкова подія) змінюють і шанс, і частоту перевірок.
        // Тікає лише один зек за раз, і не тоді, коли гравець читає якесь вікно (він би не встиг зловити)
        bool checkNow = Time.time - lastEscapeCheckTime >= EscapeCheckInterval;
        float escape = checkNow && workshop != null && !TutorialManager.IsActive && !Boosts.NoEscapes &&
                       !AnyEscaping && !IsPlayerBusy
            ? EffectiveEscapeChance : 0f;
        if (checkNow) lastEscapeCheckTime = Time.time;
        if (Random.value < escape)
        {
            StartCoroutine(EscapeRoutine());
            yield break;
        }

        currentWoodCarried = EffectiveCapacity;
        currentState = WorkerState.MovingToStorage;
    }

    /// <summary>
    /// Змушує зека втекти просто зараз, хоч би що він робив (туторіал показує так втечу).
    /// catchable — чи можна його спіймати (у туторіалі є окремий крок, де вчать ловити).
    /// </summary>
    public void ForceEscape(bool catchable = false)
    {
        if (isEscaping || !isActiveAndEnabled) return;
        if (!walkPointsReady) CalculateWalkPoints();
        forcedCatchable = catchable;

        StopAllCoroutines(); // перериваємо рубку / розвантаження
        isReceiving = false;
        StartCoroutine(EscapeRoutine());
    }

    // ---------- Втеча ----------

    /// <summary>Зек почав тікати (MetaUI показує кнопку «Лови!»).</summary>
    public static event System.Action<ZekWorker> EscapeStarted;

    /// <summary>Зек утік: на його місце прийшов новачок. Другий параметр — рівень утікача (новачок має нижчий, zek.level).</summary>
    public static event System.Action<ZekWorker, int> EscapeCompleted;

    /// <summary>Гравець спіймав утікача.</summary>
    public static event System.Action<ZekWorker> Caught;

    private bool catchAllowed;
    private bool caught;
    private bool forcedCatchable;
    private float lastEscapeCheckTime; // новий зек перші escapeCheckInterval секунд не тікає

    public Workshop Workshop => workshop;

    public bool IsEscaping => isEscaping;

    // Зеки, що тікають просто зараз (у всій грі)
    private static readonly HashSet<ZekWorker> escapers = new HashSet<ZekWorker>();

    /// <summary>Чи тікає зараз хоч один зек. Поки тікає один, нові втечі не починаються.</summary>
    public static bool AnyEscaping
    {
        get
        {
            escapers.RemoveWhere(z => z == null || !z.isEscaping || !z.isActiveAndEnabled);
            return escapers.Count > 0;
        }
    }

    /// <summary>Гравець зараз у вікні (покращення, налаштування тощо) — кнопки «Лови!» не видно, тож утікач чекає.</summary>
    public static bool IsPlayerBusy => MetaUI.IsWindowOpen;

    /// <summary>Повертає на роботу всіх утікачів (увімкнули буст «Без втеч»). Це не рахується як спіймання.</summary>
    public static void ReturnAllEscaping()
    {
        foreach (ZekWorker zek in new List<ZekWorker>(escapers))
            if (zek != null && zek.isEscaping && !zek.caught) zek.caught = true;
    }

    /// <summary>Чи можна зараз спіймати цього зека (він тікає, і це не показова втеча в туторіалі).</summary>
    public bool CanBeCaught => isEscaping && catchAllowed && !caught;

    /// <summary>Гравець спіймав утікача — він повертається на роботу зі своїм рівнем.</summary>
    public void Catch()
    {
        if (!CanBeCaught) return;
        caught = true;
        MetaProgress.Add(StatId.ZeksCaught);
        Caught?.Invoke(this);
    }

    // Риса втікача — щоб повернути її разом із рівнем (за рекламу чи кристали)
    private ZekTraitSO traitBeforeEscape;

    /// <summary>Повертає рівень (і рису) зека, що втік (за перегляд реклами або кристали).</summary>
    public void RestoreLevel(int restoredLevel)
    {
        if (restoredLevel <= level) return;
        SetLevel(restoredLevel, ZekUpgradeUI.Database);
        if (traitBeforeEscape != null) SetTrait(traitBeforeEscape);
        traitBeforeEscape = null;
        Feedback.Purchase(transform);
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
    }

    // Зек кидає роботу, вибігає за край екрана, а за кілька секунд на склад приводять нового.
    // Поки він тікає (і ще трохи після), його можна спіймати.
    private IEnumerator EscapeRoutine()
    {
        currentState = WorkerState.Escaping;
        currentWoodCarried = 0;
        isEscaping = true;
        escapers.Add(this);
        caught = false;
        catchAllowed = !TutorialManager.IsActive || forcedCatchable;
        bool tutorialCatch = TutorialManager.IsActive && forcedCatchable;
        forcedCatchable = false;
        Sfx.PlayEscape(transform.position);
        MetaProgress.Add(StatId.Escapes);
        if (catchAllowed) EscapeStarted?.Invoke(this);

        Color labelColor = Color.white;
        if (levelLabel != null)
        {
            labelColor = levelLabel.color;
            levelLabel.text = LocalizationManager.Get("zek_escaped");
            levelLabel.color = Color.red;
        }

        // Тікає в бік дерева, за край екрана
        float direction = treeWalkPoint.x >= storageWalkPoint.x ? 1f : -1f;
        Camera cam = Camera.main;
        float centerX = workshop != null ? workshop.transform.position.x : transform.position.x;
        float halfWidth = cam != null && cam.orthographic ? cam.orthographicSize * cam.aspect : 3f;
        Vector3 exitPoint = new Vector3(centerX + direction * (halfWidth + ESCAPE_OFFSCREEN), transform.position.y, transform.position.z);

        if (spriteRenderer != null) spriteRenderer.flipX = direction < 0f;
        while (Mathf.Abs(transform.position.x - exitPoint.x) > 0.02f && !caught)
        {
            // Поки гравець у вікні (кнопки «Лови!» не видно), утікач стоїть — зловити можна буде, щойно вікно закриють
            if (IsPlayerBusy && !tutorialCatch)
            {
                yield return null;
                continue;
            }

            // У навчанні утікач біжить повільніше — щоб гравець устиг розібратися з кнопкою
            float runSpeed = moveSpeed * GameBalance.Default.escapeRunSpeedMultiplier * (tutorialCatch ? 0.5f : 1f);
            transform.position = Vector3.MoveTowards(transform.position, exitPoint, runSpeed * Time.deltaTime);
            yield return null;
        }

        if (!caught)
        {
            SetVisible(false);
            float waited = 0f;
            while (waited < GameBalance.Default.escapeReturnDelay && !caught)
            {
                if (!IsPlayerBusy) waited += Time.deltaTime;
                yield return null;
            }
        }

        if (caught)
        {
            yield return CaughtRoutine(labelColor);
            yield break;
        }

        // Замість утікача приводять новачка: він трохи нижчого рівня (GameBalance → Escape Level Loss)
        // і зі своєю рисою характеру. 0 у налаштуванні — новачок завжди 1-го рівня.
        int lostLevel = level;
        int loss = GameBalance.Default.escapeLevelLoss;
        int newcomerLevel = Mathf.Max(loss <= 0 ? 1 : level - loss, 1 + PrestigeShop.NewcomerLevelBonus);
        newcomerLevel = Mathf.Min(newcomerLevel, level); // новачок не буває сильнішим за втікача
        transform.position = storageWalkPoint;
        if (levelLabel != null) levelLabel.color = labelColor;
        isEscaping = false;
        catchAllowed = false;
        SetLevel(newcomerLevel, ZekUpgradeUI.Database);
        traitBeforeEscape = trait;
        if (!TutorialManager.IsActive) SetTrait(ZekTraitSO.PickRandom());
        RefreshLevelLabel();
        if (SaveSystem.Instance != null) SaveSystem.Instance.MarkDirty();
        SetVisible(true);

        currentState = WorkerState.Waiting;
        if (!TutorialManager.IsActive) EscapeCompleted?.Invoke(this, lostLevel);
    }

    // Спійманий зек під конвоєм іде назад до складу і працює далі з тим самим рівнем
    private IEnumerator CaughtRoutine(Color labelColor)
    {
        catchAllowed = false;
        SetVisible(true);
        if (levelLabel != null)
        {
            levelLabel.text = LocalizationManager.Get("zek_caught");
            levelLabel.color = new Color(0.45f, 1f, 0.45f);
        }
        Feedback.Punch(transform, 0.25f);
        GameAnalytics.Event("zek_caught", ("level", level));

        if (spriteRenderer != null) spriteRenderer.flipX = storageWalkPoint.x < transform.position.x;
        while (Mathf.Abs(transform.position.x - storageWalkPoint.x) > 0.02f)
        {
            transform.position = Vector3.MoveTowards(transform.position, storageWalkPoint, EffectiveSpeed * 1.5f * Time.deltaTime);
            yield return null;
        }

        if (levelLabel != null) levelLabel.color = labelColor;
        isEscaping = false;
        caught = false;
        RefreshLevelLabel();
        currentState = WorkerState.Waiting;
    }

    private void SetVisible(bool visible)
    {
        if (spriteRenderer != null) spriteRenderer.enabled = visible;
        if (levelLabel != null) levelLabel.enabled = visible;
    }

    private IEnumerator UnloadRoutine()
    {
        currentState = WorkerState.Unloading;
        yield return new WaitForSeconds(EffectiveUnloadDuration);

        if (storage != null)
        {
            double earned = storage.ReceiveResources(currentWoodCarried,
                trait != null ? trait.incomeMultiplier : 1f, trait != null ? trait.xpMultiplier : 1f);

            // Монетка й сума над складом — дрова здано, гроші отримано
            if (currentWoodCarried > 0 && spriteRenderer != null)
            {
                Vector3 coinPosition = TryGetBounds(storagePoint, out Bounds storageBounds)
                    ? new Vector3(storageBounds.center.x, storageBounds.max.y, storagePoint.position.z)
                    : storagePoint.position + Vector3.up * 0.5f;
                CoinEffect.Play(coinPosition, spriteRenderer.sortingLayerID, spriteRenderer.sortingOrder + 5);
                Sfx.PlayCoin(coinPosition);

                if (earned > 0)
                {
                    bool boosted = Boosts.GetMultiplier(BoostType.Income) > 1f || RandomEvents.IncomeMultiplier > 1f;
                    FloatingText.Spawn(coinPosition + new Vector3(0.45f, 0.15f, 0f), "+$" + NumberFormatter.Format(earned),
                        boosted ? new Color(1f, 0.8f, 0.25f) : new Color(0.6f, 1f, 0.45f),
                        spriteRenderer.sortingLayerID, spriteRenderer.sortingOrder + 6);
                }

                // Скільки досвіду дала ця ходка — над грошима, блакитним
                if (storage.LastXp > 0)
                {
                    FloatingText.Spawn(coinPosition + new Vector3(0.45f, 0.65f, 0f),
                        "+" + FormatXp(storage.LastXp) + " " + LocalizationManager.Get("xp_short"),
                        new Color(0.45f, 0.85f, 1f), spriteRenderer.sortingLayerID, spriteRenderer.sortingOrder + 6);
                }
            }
        }

        currentWoodCarried = 0;
        currentState = WorkerState.Waiting;
    }

    // Досвід буває дробовим (0.6 за дерево): до 10 — з одним знаком після коми, далі — як гроші (1.2K)
    private static string FormatXp(double xp)
    {
        if (xp >= 10) return NumberFormatter.Format(System.Math.Round(xp));
        double rounded = System.Math.Round(xp, 1);
        return rounded.ToString(rounded % 1 == 0 ? "0" : "0.0", System.Globalization.CultureInfo.InvariantCulture);
    }

    // ---------- Натискання ----------
    // Через EventSystem (Physics2DRaycaster на камері), як і в охоронця. Якщо палець над кнопкою чи панеллю,
    // подію отримає UI, а не зек, тож окремо перевіряти UI не треба.

    public void OnPointerDown(PointerEventData eventData)
    {
        pressPosition = eventData.position;
        pressValid = !SettingsUI.IsOpen && !MetaUI.IsWindowOpen;
    }

    // Панель відкриваємо лише на короткий дотик. Якщо палець потягнув карту — це не натискання на зека.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!pressValid) return;
        pressValid = false;

        if ((eventData.position - pressPosition).magnitude > Screen.height * TAP_MAX_MOVE) return;
        if (SettingsUI.IsOpen || MetaUI.IsWindowOpen) return;

        if (ZekUpgradeUI.Instance != null)
            ZekUpgradeUI.Instance.OpenPanel(this);
    }
}
