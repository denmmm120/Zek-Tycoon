using UnityEngine;
using TMPro;

public class ConveyorSpawner : MonoBehaviour
{
    [Header("Налаштування ціни")]
    public double unlockPrice = 50.0;

    [Header("Префаб та місце спавну")]
    public GameObject conveyorPrefab; // Сюди перетягнемо префаб з папки
    public Transform spawnPoint;      // Сюди перетягнемо порожній об'єкт (точку появи)

    [Header("UI Елементи")]
    public GameObject lockUI;          // Кнопка покупки
    public TextMeshProUGUI priceText;

    private void Start()
    {
        if (priceText != null)
            priceText.text = unlockPrice.ToString("0") + " $";
    }

    public void BuyConveyor()
    {
        // Перевіряємо баланс через ваш менеджер економіки
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(unlockPrice))
        {
            // Спавнимо префаб на координатах spawnPoint
            Instantiate(conveyorPrefab, spawnPoint.position, Quaternion.identity);

            // Видаляємо кнопку покупки назавжди, щоб звільнити пам'ять
            if (lockUI != null)
                Destroy(lockUI);
        }
        else
        {
            Debug.Log("Недостатньо грошей для розблокування!");
        }
    }
}