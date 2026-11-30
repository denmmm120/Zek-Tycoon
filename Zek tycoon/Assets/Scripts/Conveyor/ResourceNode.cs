using UnityEngine;

public class ResourceNode : MonoBehaviour
{
    public int totalWood = 1000;

    private void Awake()
    {
        PrisonResources.ApplyLook(this);
    }

    public int ChopWood(int amount)
    {
        if (totalWood >= amount)
        {
            totalWood -= amount;
            return amount;
        }
        else
        {
            int remaining = totalWood;
            totalWood = 0;
            return remaining;
        }
    }
}
