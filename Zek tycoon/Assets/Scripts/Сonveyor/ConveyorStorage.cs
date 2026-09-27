using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    public int totalMoney = 0; 
    public int pricePerWood = 5; 

    public void ReceiveResources(int woodAmount)
    {
        int earnedMoney = woodAmount * pricePerWood;
        totalMoney += earnedMoney;
        Debug.Log($"Зек приніс {woodAmount} дров. Зароблено: {earnedMoney}. Баланс: {totalMoney}");
    }
}