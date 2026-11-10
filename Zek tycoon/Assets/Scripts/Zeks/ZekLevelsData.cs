using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "ZekLevels", menuName = "Tycoon/Zek Levels Database")]
public class ZekLevelsData : ScriptableObject
{
    [System.Serializable]
    public class ZekLevelStats
    {
        public string levelName;      
        public double upgradeCost;   
        public float moveSpeed;      
        public int woodCapacity;      
        public float chopDuration;    
        public Image ImageIcon;
    }

    [Header("Список усіх рівнів (по порядку)")]
    public ZekLevelStats[] levels;
}