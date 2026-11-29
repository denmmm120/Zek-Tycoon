using UnityEngine;

/// <summary>Джерело ресурсу на лінії (дерево, камінь, вугілля...). Вигляд береться з ресурсу в'язниці.</summary>
public class ResourceNode : MonoBehaviour
{
    public int totalWood = 1000;

    // Awake, а не Start: зек у своєму Start рахує, де зупинятись, за розмірами джерела ресурсу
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
