using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class ZekWorker : MonoBehaviour
{
    public enum WorkerState
    {
        Waiting,
        MovingToTree,
        Chopping,
        MovingToStorage,
        Unloading
    }

    private const float UNLOAD_DURATION = 0.5f;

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

    private float EffectiveSpeed => moveSpeed * (workshop != null ? workshop.GetSpeedMultiplier() : 1f);

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        workshop = GetComponentInParent<Workshop>();
        if (storagePoint != null) storage = storagePoint.GetComponent<ConveyorStorage>();
    }

    private void Start()
    {
        currentState = WorkerState.Waiting;
    }

    private void Update()
    {
        switch (currentState)
        {
            case WorkerState.MovingToTree:
                if (treePoint != null) MoveTowards(treePoint.position, () => StartCoroutine(ChopRoutine()));
                break;
            case WorkerState.MovingToStorage:
                if (storagePoint != null) MoveTowards(storagePoint.position, () => StartCoroutine(UnloadRoutine()));
                break;
        }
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
            return;
        }

        level = Mathf.Clamp(newLevel, 1, database.levels.Length);
        var stats = database.levels[level - 1];
        moveSpeed = stats.moveSpeed;
        woodCapacity = stats.woodCapacity;
        chopDuration = stats.chopDuration;
    }

    /// <summary>Приблизний дохід за секунду при безперервній роботі (для офлайн-доходу).</summary>
    public double EstimateIncomePerSecond()
    {
        if (treePoint == null || storagePoint == null || storage == null) return 0;

        float distance = Vector2.Distance(treePoint.position, storagePoint.position);
        float speed = Mathf.Max(0.01f, EffectiveSpeed);
        float cycleSeconds = 2f * distance / speed + chopDuration + UNLOAD_DURATION;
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

        transform.position = Vector2.MoveTowards(transform.position, targetPosition, EffectiveSpeed * Time.deltaTime);

        if (Vector2.Distance(transform.position, targetPosition) <= 0.1f)
            onReached?.Invoke();
    }

    private IEnumerator ChopRoutine()
    {
        currentState = WorkerState.Chopping;
        yield return new WaitForSeconds(chopDuration);
        currentWoodCarried = woodCapacity;
        currentState = WorkerState.MovingToStorage;
    }

    private IEnumerator UnloadRoutine()
    {
        currentState = WorkerState.Unloading;
        yield return new WaitForSeconds(UNLOAD_DURATION);

        // Шанс втечі: зек кидає дрова і тікає, ходка пропадає. Охоронець зменшує цей шанс.
        float escape = workshop != null ? workshop.GetCurrentEscapeChance() : 0f;
        bool escaped = Random.value < escape;

        if (!escaped && storage != null) storage.ReceiveResources(currentWoodCarried);

        currentWoodCarried = 0;
        currentState = WorkerState.Waiting;
    }

    private void OnMouseDown()
    {
        // Не відкриваємо панель, якщо натиснули по UI поверх зека
        if (EventSystem.current != null)
        {
            if (Input.touchCount > 0 && EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)) return;
            if (EventSystem.current.IsPointerOverGameObject()) return;
        }

        if (ZekUpgradeUI.Instance != null)
            ZekUpgradeUI.Instance.OpenPanel(this);
    }
}
