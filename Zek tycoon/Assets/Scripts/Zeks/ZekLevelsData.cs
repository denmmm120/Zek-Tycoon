using UnityEngine;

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
        public Sprite icon;
    }

    [Header("Список усіх рівнів (по порядку)")]
    public ZekLevelStats[] levels;

    public int MaxLevel => levels != null ? levels.Length : 0;
}
