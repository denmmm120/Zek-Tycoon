using System.Collections.Generic;
using UnityEngine;

public class Workshop : MonoBehaviour
{
    [Header("Workshop Settings")]
    [SerializeField] private int workshopIndex;
    [SerializeField] private string workshopName;
    [SerializeField] private double workshopCost = 500.0;
    [SerializeField] public Transform guardSP;

    public bool IsUnlocked { get; private set; } = false;
    public double WorkshopCost => workshopCost;

    public GuardController AssignedGuard { get; private set; }
    public List<Conveyor> conveyors = new List<Conveyor>();

    public bool HasGuard => AssignedGuard != null;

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
    }
    public void RemoveGuard()
    {
        if (AssignedGuard != null)
        {
            Destroy(AssignedGuard.gameObject);
            AssignedGuard = null;
        }
    }

    public float GetCurrentEscapeChance()
    {
        return HasGuard ? AssignedGuard.CurrentLevel.escapeChance : 0.20f;
    }

    private void Update()
    {
        if (IsUnlocked && HasGuard)
        {
            foreach (var conveyor in conveyors)
            {
                conveyor.AutoDispatchInmates();
            }
        }
    }
}