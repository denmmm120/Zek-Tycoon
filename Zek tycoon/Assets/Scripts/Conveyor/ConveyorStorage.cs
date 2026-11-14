using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    [SerializeField] private int pricePerWood = 5;

    public int PricePerWood => pricePerWood;

    public void ReceiveResources(int amount)
    {
        if (amount <= 0 || EconomyManager.Instance == null) return;

        double earnedMoney = amount * pricePerWood * EconomyManager.Instance.IncomeMultiplier;
        EconomyManager.Instance.AddMoney(earnedMoney);
    }
}
