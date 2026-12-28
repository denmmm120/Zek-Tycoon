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
    [Tooltip("Вежа охоронця, спрайт якої міняє PrisonConfigurator")]
    [SerializeField] private SpriteRenderer towerRenderer;

    [Header("First Conveyor")]
    [Tooltip("Префаб конвеєра. Перший конвеєр цеху створюється з нього під час запуску. Якщо порожньо — береться з ConveyorManager.")]
    [SerializeField] private GameObject conveyorPrefab;
    [Tooltip("Де в цеху стоїть перший конвеєр (локальні координати цеху)")]
    [SerializeField] private Vector3 firstConveyorLocalPosition = new Vector3(0f, -4.012009f, 0f);

    public bool IsUnlocked { get; private set; } = false;
    public double WorkshopCost => workshopCost * PrisonConfigurator.CostMultiplier;
    public double BaseCost => workshopCost;
    public int Index => workshopIndex;

    public GuardController AssignedGuard { get; private set; }

    public List<Conveyor> conveyors = new List<Conveyor>();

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

    public SpriteRenderer TowerRenderer => towerRenderer;

    public void Configure(int index, double cost)
    {
        workshopIndex = index;
        workshopCost = cost;
    }

    private void Awake()
    {
        conveyors.Clear();

        if (!SpawnFirstConveyor()) EnsureConveyors();

        foreach (var c in GetComponentsInChildren<Conveyor>(true))
            RegisterConveyor(c);
    }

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

    private void EnsureConveyors()
    {
        foreach (var storage in GetComponentsInChildren<ConveyorStorage>(true))
        {
            Transform line = storage.transform.parent;
            if (line == null || line == transform) continue;

            Conveyor conveyor = line.GetComponent<Conveyor>();
            if (conveyor == null) line.gameObject.AddComponent<Conveyor>();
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
