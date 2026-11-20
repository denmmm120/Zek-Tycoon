using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    private Workshop workshop;

    /// <summary>
    /// Ціна дерева в цьому цеху. Дорожчий цех платить більше, але слабше, ніж росте його ціна
    /// (workshopIncomeExponent у GameBalance: 1 — пропорційно ціні цеху, менше — повільніше).
    /// </summary>
    public double PricePerWood
    {
        get
        {
            if (workshop == null) workshop = GetComponentInParent<Workshop>();
            GameBalance balance = GameBalance.Default;
            double factor = WorkshopManager.FactorOf(workshop);
            return balance.woodPrice * System.Math.Pow(factor, System.Math.Max(0.0, balance.workshopIncomeExponent));
        }
    }

    /// <summary>Зараховує гроші за здані дрова і повертає, скільки заробив гравець.</summary>
    public double ReceiveResources(int amount)
    {
        if (amount <= 0 || EconomyManager.Instance == null) return 0;

        if (workshop == null) workshop = GetComponentInParent<Workshop>();
        double earnedMoney = amount * PricePerWood * EconomyManager.Instance.LiveIncomeMultiplier;
        EconomyManager.Instance.AddMoney(earnedMoney);
        IncomeRate.Register(earnedMoney, workshop != null && workshop.HasGuard);
        PlayerLevel.OnWoodDelivered(amount, workshop);
        return earnedMoney;
    }
}
