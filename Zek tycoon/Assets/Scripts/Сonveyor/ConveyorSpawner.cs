using UnityEngine;
using TMPro;

public class ConveyorSpawner : MonoBehaviour
{
    [Header("Економіка")]
    public double currentPrice = 50.0;
    public TextMeshProUGUI priceText;

    [Header("Налаштування Спавну")]
    public GameObject conveyorPrefab;   
    public Transform lastConveyor;      
    public float verticalOffset = 3.5f; 
    
    [Header("Батьківський об'єкт (Папка)")]
    public Transform parentWorkshop; // <--- Додали поле для Workshop

    private void Start()
    {
        UpdateUI();
    }

    public void BuyNextConveyor()
    {
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(currentPrice))
        {
            Vector3 newPos = new Vector3(0, lastConveyor.position.y - verticalOffset, 0);

            // Створюємо новий конвеєр і одразу кажемо йому стати дочірнім до parentWorkshop
            GameObject newConveyor = Instantiate(conveyorPrefab, newPos, Quaternion.identity, parentWorkshop);

            //ScaleToFitScreenWidth(newConveyor);

            lastConveyor = newConveyor.transform;
            currentPrice *= 1.5; 
            
            transform.position = new Vector3(transform.position.x, transform.position.y - verticalOffset, transform.position.z);
            
            UpdateUI();
        }
        else
        {
            Debug.Log("Недостатньо грошей для покупки!");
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
            float targetScale = screenWorldWidth / spriteWidth;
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