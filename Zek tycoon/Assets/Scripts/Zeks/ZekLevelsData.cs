using UnityEngine;
using UnityEngine.UI;

// Цей рядок додає нове меню для створення файлу в Unity
[CreateAssetMenu(fileName = "ZekLevels", menuName = "Tycoon/Zek Levels Database")]
public class ZekLevelsData : ScriptableObject
{
    [System.Serializable]
    public class ZekLevelStats
    {
        public string levelName;      // Наприклад "Рівень 1" (просто для зручності в Інспекторі)
        public double upgradeCost;    // Ціна для переходу на ЦЕЙ рівень (для 1-го рівня = 0)
        public float moveSpeed;       // Швидкість пересування
        public int woodCapacity;      // Скільки дров несе
        public float chopDuration;    // Час рубання (чим менше, тим краще)
        public Image ImageIcon;
    }

    [Header("Список усіх рівнів (по порядку)")]
    public ZekLevelStats[] levels;
}