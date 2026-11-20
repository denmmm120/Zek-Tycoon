using UnityEngine;

/// <summary>Джерело ресурсу на лінії (дерево, камінь, вугілля...). Вигляд береться з ресурсу в'язниці.</summary>
public class ResourceNode : MonoBehaviour
{
    public int totalWood = 1000;

    private void Start()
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
