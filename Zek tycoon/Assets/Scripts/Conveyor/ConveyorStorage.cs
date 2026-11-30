using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    private Workshop workshop;

    public double LastXp { get; private set; }

    private void Awake()
    {
        PrisonResources.ApplyLook(this);
    }

    public double PricePerWood
    {
        get
        {
            if (workshop == null) workshop = GetComponentInParent<Workshop>();
            return GameBalance.Default.woodPrice * PrisonResources.Current.valueMultiplier * WorkshopManager.IncomeFactorOf(workshop);
        }
    }

    public double ReceiveResources(int amount, float incomeMultiplier = 1f, float xpMultiplier = 1f)
    {
        LastXp = 0;
        if (amount <= 0 || EconomyManager.Instance == null) return 0;

        if (workshop == null) workshop = GetComponentInParent<Workshop>();
        double earnedMoney = amount * PricePerWood * EconomyManager.Instance.LiveIncomeMultiplier * System.Math.Max(0f, incomeMultiplier);
        EconomyManager.Instance.AddMoney(earnedMoney);
        IncomeRate.Register(earnedMoney, workshop != null && workshop.HasGuard);
        LastXp = PlayerLevel.OnWoodDelivered(amount, workshop, xpMultiplier);
        MetaProgress.Add(StatId.ResourcesDelivered, amount);
        return earnedMoney;
    }
}
