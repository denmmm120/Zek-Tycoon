using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    private Workshop workshop;

    public double PricePerWood
    {
        get
        {
            if (workshop == null) workshop = GetComponentInParent<Workshop>();
            return GameBalance.Default.woodPrice * WorkshopManager.FactorOf(workshop);
        }
    }

    /// <summary>Зараховує гроші за здані дрова і повертає, скільки заробив гравець.</summary>
    public double ReceiveResources(int amount)
    {
        if (amount <= 0 || EconomyManager.Instance == null) return 0;

        double earnedMoney = amount * PricePerWood * EconomyManager.Instance.LiveIncomeMultiplier;
        EconomyManager.Instance.AddMoney(earnedMoney);
        IncomeRate.Register(earnedMoney);
        if (workshop == null) workshop = GetComponentInParent<Workshop>();
        PlayerLevel.OnWoodDelivered(amount, workshop);
        return earnedMoney;
    }
}
