using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    [SerializeField] private int pricePerWood = 5; 

    public void ReceiveResources(int amount)
    {
        int earnedMoney = amount * pricePerWood;
        
        if (EconomyManager.Instance != null)
        {
            EconomyManager.Instance.AddMoney(earnedMoney);
        }
    }
}