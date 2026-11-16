using System.Collections;
using TMPro;
using UnityEngine;

public class ZekWorker : MonoBehaviour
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
    private const float ESCAPE_SPEED_MULTIPLIER = 1.2f; // тікає трохи швидше, ніж ходить (бонус охоронця тут не діє)
    private const float ESCAPE_RETURN_DELAY = 3f;       // за скільки секунд на його місце приводять нового зека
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
    private Sprite[] currentFrames;
    private float animationTime;
    private int shownFrame = -1;
    private bool isReceiving;
    private bool isEscaping;

    private Vector2 pressPosition;
    private bool pressValid;

    // Множник швидкості роботи від охоронця цеху: прискорює і ходьбу, і рубку, і розвантаження
    private float WorkSpeedMultiplier => workshop != null ? Mathf.Max(0.01f, workshop.GetSpeedMultiplier()) : 1f;
    private float EffectiveSpeed => moveSpeed * WorkSpeedMultiplier;
    private float EffectiveChopDuration => chopDuration / WorkSpeedMultiplier;
    private float EffectiveUnloadDuration => UNLOAD_DURATION / WorkSpeedMultiplier;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        workshop = GetComponentInParent<Workshop>();
        if (storagePoint != null) storage = storagePoint.GetComponent<ConveyorStorage>();
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += RefreshLevelLabel;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshLevelLabel;

    private void Start()
    {
        currentState = WorkerState.Waiting;

        // Спершу ставимо кадр «стоїть», щоб розміри й напис рівня рахувались від нової картинки
        animations = ZekAnimationSet.Default;
        Animate();

        FitToScreen();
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
        if (animations == null || spriteRenderer == null) return;

        Sprite[] frames;
        float fps;
        if (isReceiving || currentState == WorkerState.Unloading)
        {
            frames = animations.receive; fps = animations.receiveFps;
        }
        else if (currentState == WorkerState.Chopping)
        {
            frames = animations.chop; fps = animations.chopFps;
        }
        else if (currentState == WorkerState.Waiting)
        {
            frames = animations.idle; fps = animations.idleFps;
        }
        else
        {
            frames = animations.walk; fps = animations.walkFps;
        }

        if (frames == null || frames.Length == 0) return;

        if (frames != currentFrames)
        {
            currentFrames = frames;
            animationTime = 0f;
            shownFrame = -1;
        }
        else
        {
            animationTime += Time.deltaTime;
        }

        int frame = (int)(animationTime * Mathf.Max(1f, fps)) % frames.Length;
        if (frame == shownFrame) return;

        shownFrame = frame;
        if (frames[frame] != null) spriteRenderer.sprite = frames[frame];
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

        float escape = workshop != null ? workshop.GetCurrentEscapeChance() : 0f;
        float multiplier = EconomyManager.Instance != null ? EconomyManager.Instance.IncomeMultiplier : 1f;
        return woodCapacity * storage.PricePerWood * multiplier * (1f - escape) / cycleSeconds;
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
        // Під час туторіалу випадкових втеч немає: гравець ще не знає про них, туторіал сам покаже одну.
        float escape = workshop != null && !TutorialManager.IsActive ? workshop.GetCurrentEscapeChance() : 0f;
        if (Random.value < escape)
        {
            StartCoroutine(EscapeRoutine());
            yield break;
        }

        currentWoodCarried = woodCapacity;
        currentState = WorkerState.MovingToStorage;
    }

    /// <summary>Змушує зека втекти просто зараз, хоч би що він робив (туторіал показує так втечу).</summary>
    public void ForceEscape()
    {
        if (isEscaping || !isActiveAndEnabled) return;
        if (!walkPointsReady) CalculateWalkPoints();

        StopAllCoroutines(); // перериваємо рубку / розвантаження
        isReceiving = false;
        StartCoroutine(EscapeRoutine());
    }

    // Зек кидає роботу, вибігає за край екрана, а за кілька секунд на склад приводять нового
    private IEnumerator EscapeRoutine()
    {
        currentState = WorkerState.Escaping;
        currentWoodCarried = 0;
        isEscaping = true;
        Sfx.PlayEscape(transform.position);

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
        while (Mathf.Abs(transform.position.x - exitPoint.x) > 0.02f)
        {
            transform.position = Vector3.MoveTowards(transform.position, exitPoint,
                moveSpeed * ESCAPE_SPEED_MULTIPLIER * Time.deltaTime);
            yield return null;
        }

        SetVisible(false);
        yield return new WaitForSeconds(ESCAPE_RETURN_DELAY);

        // Замість утікача приводять новачка: рівень скидається до першого
        transform.position = storageWalkPoint;
        if (levelLabel != null) levelLabel.color = labelColor;
        isEscaping = false;
        SetLevel(1, ZekUpgradeUI.Database);
        RefreshLevelLabel();
        if (SaveSystem.Instance != null) SaveSystem.Instance.MarkDirty();
        SetVisible(true);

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
            storage.ReceiveResources(currentWoodCarried);

            // Монетка над складом — дрова здано, гроші отримано
            if (currentWoodCarried > 0 && spriteRenderer != null)
            {
                Vector3 coinPosition = TryGetBounds(storagePoint, out Bounds storageBounds)
                    ? new Vector3(storageBounds.center.x, storageBounds.max.y, storagePoint.position.z)
                    : storagePoint.position + Vector3.up * 0.5f;
                CoinEffect.Play(coinPosition, spriteRenderer.sortingLayerID, spriteRenderer.sortingOrder + 5);
                Sfx.PlayCoin(coinPosition);
            }
        }

        currentWoodCarried = 0;
        currentState = WorkerState.Waiting;
    }

    // ---------- Натискання ----------

    private void OnMouseDown()
    {
        pressPosition = PointerUtil.ScreenPosition;
        pressValid = !SettingsUI.IsOpen && !PointerUtil.IsOverUI(pressPosition);
    }

    // Панель відкриваємо лише на короткий дотик. Якщо палець потягнув карту — це не натискання на зека.
    private void OnMouseUpAsButton()
    {
        if (!pressValid) return;
        pressValid = false;

        Vector2 releasePosition = PointerUtil.ScreenPosition;
        if ((releasePosition - pressPosition).magnitude > Screen.height * TAP_MAX_MOVE) return;
        if (SettingsUI.IsOpen || PointerUtil.IsOverUI(releasePosition)) return;

        if (ZekUpgradeUI.Instance != null)
            ZekUpgradeUI.Instance.OpenPanel(this);
    }
}
