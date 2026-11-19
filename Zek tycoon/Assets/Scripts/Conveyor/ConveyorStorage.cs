using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    public double PricePerWood => GameBalance.Default.woodPrice;

    /// <summary>Зараховує гроші за здані дрова і повертає, скільки заробив гравець.</summary>
    public double ReceiveResources(int amount)
    {
        if (amount <= 0 || EconomyManager.Instance == null) return 0;

        double earnedMoney = amount * PricePerWood * EconomyManager.Instance.LiveIncomeMultiplier;
        EconomyManager.Instance.AddMoney(earnedMoney);
        IncomeRate.Register(earnedMoney);
        return earnedMoney;
    }
}
