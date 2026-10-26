using UnityEngine;

public class ZekClick : MonoBehaviour
{
    private ZekWorker myWorker;

    private void Start()
    {
        // Отримуємо посилання на скрипт робітника на цьому ж об'єкті
        myWorker = GetComponent<ZekWorker>();
    }

    // Вбудована функція Unity, яка спрацьовує при тапі/кліку по колайдеру
    private void OnMouseDown()
    {
        // Передаємо цього конкретного зека в глобальне меню прокачки
        if (ZekUpgradeUI.Instance != null)
        {
            ZekUpgradeUI.Instance.OpenPanel(myWorker);
        }
    }
}