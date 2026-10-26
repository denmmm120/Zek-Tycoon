using UnityEngine;
using TMPro;

public class ConveyorManager : MonoBehaviour
{
    public static ConveyorManager Instance; // Singleton для легкого доступу (за бажанням)

    [Header("Економіка")]
    public double currentPrice = 50.0;
    public TextMeshProUGUI priceText;
    
    [Header("Кнопка розблокування")]
    public GameObject buyButton;        // Сам об'єкт кнопки, щоб опускати її нижче

    [Header("Налаштування Спавну")]
    public GameObject conveyorPrefab;   
    public Transform lastConveyor;      // Спочатку сюди перетягнемо 1-й конвеєр. Потім скрипт сам його оновлюватиме!
    public float verticalOffset = 3.5f; 
    
    [Header("Батьківський об'єкт")]
    public Transform parentWorkshop; 

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        UpdateUI();
    }

    // Цю функцію ми повісимо на кнопку в інспекторі
    public void BuyNextConveyor()
    {
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(currentPrice))
        {
            // 1. Рахуємо позицію відносно ОСТАННЬОГО конвеєра
            Vector3 newPos = new Vector3(0, lastConveyor.position.y - verticalOffset, 0);

            // 2. Створюємо новий конвеєр
            GameObject newConveyor = Instantiate(conveyorPrefab, newPos, Quaternion.identity, parentWorkshop);
            //ScaleToFitScreenWidth(newConveyor);

            // 3. НАЙГОЛОВНІШЕ: Оновлюємо посилання! Тепер створений конвеєр стає останнім.
            // Наступний поверх буде рахувати координати вже від нього.
            lastConveyor = newConveyor.transform;

            // 4. Підвищуємо ціну
            currentPrice *= 1.5; 
            
            // 5. Опускаємо кнопку покупки ще нижче
            if (buyButton != null)
            {
                buyButton.transform.position = new Vector3(buyButton.transform.position.x, buyButton.transform.position.y - verticalOffset, buyButton.transform.position.z);
            }
            
            UpdateUI();
        }
        else
        {
            Debug.Log("Недостатньо грошей!");
        }
    }

    private void ScaleToFitScreenWidth(GameObject conveyor)
    {
        Camera cam = Camera.main;
        float screenWorldWidth = cam.orthographicSize * 2f * cam.aspect;
        SpriteRenderer sr = conveyor.GetComponentInChildren<SpriteRenderer>();
        
        if (sr != null)
        {
            float spriteWidth = sr.sprite.bounds.size.x / conveyor.transform.localScale.x;
            // Додав * 0.8f, як ми обговорювали раніше, щоб він був трохи меншим по краях (за бажанням)
            float targetScale = (screenWorldWidth / spriteWidth) * 0.8f; 
            conveyor.transform.localScale = new Vector3(targetScale, targetScale, 1f);
        }
    }

    private void UpdateUI()
    {
        if (priceText != null)
        {
            priceText.text = "Unlock " + currentPrice.ToString("0") + "$";
        }
    }
}