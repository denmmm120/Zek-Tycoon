using System.Collections.Generic;
using UnityEngine;

public class Workshop : MonoBehaviour
{
    [Header("Workshop Settings")]
    [SerializeField] private int workshopIndex;
    [SerializeField] private string workshopName;
    [SerializeField] private double workshopCost = 500.0;
    [SerializeField] public Transform guardSP;
    [Tooltip("Фон цеху, який перефарбовує PrisonConfigurator. Якщо порожньо — шукається дочірній об'єкт Background.")]
    [SerializeField] private SpriteRenderer backgroundRenderer;

    [Header("First Conveyor")]
    [Tooltip("Префаб конвеєра. Перший конвеєр цеху створюється з нього під час запуску. Якщо порожньо — береться з ConveyorManager.")]
    [SerializeField] private GameObject conveyorPrefab;
    [Tooltip("Де в цеху стоїть перший конвеєр (локальні координати цеху)")]
    [SerializeField] private Vector3 firstConveyorLocalPosition = new Vector3(0f, -4.012009f, 0f);

    public bool IsUnlocked { get; private set; } = false;
    public double WorkshopCost => workshopCost * PrisonConfigurator.CostMultiplier;
    /// <summary>Ціна цеху без множника в'язниці (для порівняння цехів між собою).</summary>
    public double BaseCost => workshopCost;
    public int Index => workshopIndex;

    public GuardController AssignedGuard { get; private set; }

    /// <summary>Конвеєри цеху. Заповнюється автоматично з дочірніх об'єктів + куплені через ConveyorManager.</summary>
    public List<Conveyor> conveyors = new List<Conveyor>();

    /// <summary>Шанс втечі без охоронця (задається з PrisonDataSO).</summary>
    public float BaseEscapeChance { get; set; } = 0.20f;

    public bool HasGuard => AssignedGuard != null;

    public SpriteRenderer BackgroundRenderer
    {
        get
        {
            if (backgroundRenderer == null)
            {
                Transform bg = transform.Find("Background");
                backgroundRenderer = bg != null ? bg.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
            }
            return backgroundRenderer;
        }
    }

    /// <summary>Задає номер і ціну цеху (WorkshopManager бере їх із даних в'язниці).</summary>
    public void Configure(int index, double cost)
    {
        workshopIndex = index;
        workshopCost = cost;
    }

    private void Awake()
    {
        // Цех, скопійований з іншого цеху, отримує і його список конвеєрів — збираємо свій наново
        conveyors.Clear();

        if (!SpawnFirstConveyor()) EnsureConveyors(); // без префаба працюємо з тим, що стоїть у сцені

        foreach (var c in GetComponentsInChildren<Conveyor>(true))
            RegisterConveyor(c);
    }

    // Перший конвеєр цеху створюється з того ж префаба, що й куплені, — тому всі лінії однакові.
    // Якщо в сцені / префабі цеху ще стоїть конвеєр, розставлений вручну, він прибирається.
    private bool SpawnFirstConveyor()
    {
        GameObject prefab = conveyorPrefab;
        if (prefab == null)
        {
            ConveyorManager manager = FindAnyObjectByType<ConveyorManager>();
            if (manager != null) prefab = manager.conveyorPrefab;
        }
        if (prefab == null)
        {
            Debug.LogWarning($"[Workshop] {name}: не задано conveyorPrefab — перший конвеєр береться зі сцени");
            return false;
        }

        foreach (var storage in GetComponentsInChildren<ConveyorStorage>(true))
        {
            Transform line = storage.transform.parent;
            if (line == null || line == transform) continue;

            // Знищення відбудеться наприкінці кадру, тому одразу від'єднуємо лінію від цеху
            line.gameObject.SetActive(false);
            line.SetParent(null);
            Destroy(line.gameObject);
        }

        GameObject first = Instantiate(prefab, transform);
        first.name = prefab.name;
        first.transform.localPosition = firstConveyorLocalPosition;
        first.transform.localRotation = Quaternion.identity;
        LocalizationManager.Localize(first);
        return true;
    }

    // У кожного складу має бути свій конвеєр. Якщо в сцені на лінію забули повісити скрипт Conveyor —
    // додаємо його тут, і він сам знаходить зека, дерево, склад та кнопку запуску.
    private void EnsureConveyors()
    {
        foreach (var storage in GetComponentsInChildren<ConveyorStorage>(true))
        {
            Transform line = storage.transform.parent;
            if (line == null || line == transform) continue;

            Conveyor conveyor = line.GetComponent<Conveyor>();
            if (conveyor == null) line.gameObject.AddComponent<Conveyor>(); // Awake одразу викликає AutoSetup
            else conveyor.AutoSetup();
        }
    }

    public void RegisterConveyor(Conveyor conveyor)
    {
        if (conveyor == null || conveyors.Contains(conveyor)) return;
        conveyors.Add(conveyor);
        conveyor.gameObject.SetActive(IsUnlocked);
        if (HasGuard) conveyor.SetAutomated(true);
    }

    public void UnlockWorkshop()
    {
        IsUnlocked = true;
        SetConveyorsVisible(true);
    }

    public void LockWorkshop()
    {
        IsUnlocked = false;
        SetConveyorsVisible(false);
    }

    // Поки цех не куплено, його конвеєрів (із зеком, деревом і складом) на сцені не видно
    private void SetConveyorsVisible(bool visible)
    {
        foreach (var c in conveyors)
            if (c != null && c.gameObject.activeSelf != visible) c.gameObject.SetActive(visible);
    }

    public void SetGuard(GuardController guard)
    {
        AssignedGuard = guard;
        foreach (var c in conveyors) if (c != null) c.SetAutomated(true);
    }

    public void RemoveGuard()
    {
        if (AssignedGuard != null)
        {
            Destroy(AssignedGuard.gameObject);
            AssignedGuard = null;
        }
        foreach (var c in conveyors) if (c != null) c.SetAutomated(false);
    }

    public float GetCurrentEscapeChance()
    {
        return HasGuard && AssignedGuard.Data != null ? AssignedGuard.CurrentLevel.EscapeChance01 : BaseEscapeChance;
    }

    public float GetSpeedMultiplier()
    {
        return HasGuard && AssignedGuard.Data != null ? AssignedGuard.CurrentLevel.SpeedMultiplier : 1f;
    }

    /// <summary>Скільки грошей на секунду приносить цех, якщо працює автоматично (для офлайн-доходу).</summary>
    public double EstimateAutomatedIncomePerSecond()
    {
        if (!IsUnlocked || !HasGuard) return 0;

        double total = 0;
        foreach (var c in conveyors)
            if (c != null && c.worker != null) total += c.worker.EstimateIncomePerSecond();
        return total;
    }

    private void Update()
    {
        if (IsUnlocked && HasGuard)
        {
            foreach (var conveyor in conveyors)
            {
                if (conveyor != null) conveyor.AutoDispatchInmates();
            }
        }
    }
}
