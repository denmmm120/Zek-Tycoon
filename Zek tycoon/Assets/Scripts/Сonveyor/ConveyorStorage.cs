using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    public int totalMoney = 0; 
    public int pricePerWood = 5; 

    public void ReceiveResources(int woodAmount)
    {
    int earnedMoney = woodAmount * pricePerWood;

    // Передаємо зароблені монети в EconomyManager
    if (EconomyManager.Instance != null)
    {
        EconomyManager.Instance.AddMoney(earnedMoney);
    }
    }

    
}