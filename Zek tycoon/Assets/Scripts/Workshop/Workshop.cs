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

    public bool IsUnlocked { get; private set; } = false;
    public double WorkshopCost => workshopCost * PrisonConfigurator.CostMultiplier;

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

    private void Awake()
    {
        EnsureConveyors();

        foreach (var c in GetComponentsInChildren<Conveyor>(true))
            RegisterConveyor(c);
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
        if (HasGuard) conveyor.SetAutomated(true);
    }

    public void UnlockWorkshop()
    {
        IsUnlocked = true;
    }

    public void LockWorkshop()
    {
        IsUnlocked = false;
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
