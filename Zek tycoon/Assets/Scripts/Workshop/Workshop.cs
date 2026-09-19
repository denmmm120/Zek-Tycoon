using System.Collections.Generic;
using UnityEngine;

public class Workshop : MonoBehaviour
{
    [SerializeField] private int workshopIndex;
    [SerializeField] private string workshopName;

    public GuardController AssignedGuard { get; private set; }
   // public List<Conveyor> conveyors = new List<Conveyor>(); // 5 конвеєрів у цеху

    public bool HasGuard => AssignedGuard != null;

    public void SetGuard(GuardController guard)
    {
        AssignedGuard = guard;
    }
    public float GetCurrentEscapeChance()
    {
        return HasGuard ? AssignedGuard.CurrentLevel.escapeChance : 0.20f;
    }

    private void Update()
    {
        if (HasGuard)
        {
            //foreach (var conveyor in conveyors)
            //{
              //  conveyor.AutoDispatchInmates();
            //}
        }
    }
}