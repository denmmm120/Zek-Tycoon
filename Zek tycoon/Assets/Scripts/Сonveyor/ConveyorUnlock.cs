using UnityEngine;
using TMPro;

public class ConveyorUnlock : MonoBehaviour
{
    [Header("Налаштування ціни")]
    public double unlockPrice = 50.0; // Вартість відкриття

    [Header("Об'єкти для керування")]
    public GameObject conveyorContent; // Об'єкт або батьківська смуга (дерево, склад, зек)
    public GameObject lockUI;          // Кнопка/панель розблокування ("Купити за 50$")
    public TextMeshProUGUI priceText;  // Текст вартості

    private void Start()
    {
        // Початковий стан: конвеєр вимкнений, кнопка покупки видима
        if (conveyorContent != null)
            conveyorContent.SetActive(false);

        if (lockUI != null)
            lockUI.SetActive(true);

        if (priceText != null)
            priceText.text = unlockPrice.ToString("0") + " $";
    }

    // Метод для виклику при натисканні на кнопку
    public void BuyConveyor()
    {
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(unlockPrice))
        {
            // Активуємо конвеєр і ховаємо кнопку покупки
            if (conveyorContent != null)
                conveyorContent.SetActive(true);

            if (lockUI != null)
                lockUI.SetActive(false);
        }
        else
        {
            Debug.Log("Недостатньо грошей для розблокування!");
        }
    }
}