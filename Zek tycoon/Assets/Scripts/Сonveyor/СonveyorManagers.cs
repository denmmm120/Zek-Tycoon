using UnityEngine;
using TMPro;

public class ConveyorManager : MonoBehaviour
{
    public static ConveyorManager Instance; 

    [Header("Економіка")]
    public double currentPrice = 50.0;
    public TextMeshProUGUI priceText;
    
    [Header("Кнопка розблокування")]
    public GameObject buyButton;        

    [Header("Налаштування Спавну")]
    public GameObject conveyorPrefab;   
    public Transform lastConveyor;      
    public float verticalOffset = 1.8f; 
    
    [Header("Батьківський об'єкт (Папка)")]
    public Transform parentWorkshop; 

    [Header("Run prisoner")]
    public ZekWorker worker;
    public GameObject workButton; 

    private void Awake()
    {
        // Робимо скрипт глобально доступним
        if (Instance == null)
            Instance = this;
    }

    private void Start()
    {
        UpdateUI();
    }

    public void BuyNextConveyor()
    {
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(currentPrice))
        {
            Vector3 newPos = new Vector3(0, lastConveyor.position.y - verticalOffset, 0);

            GameObject newConveyor = Instantiate(conveyorPrefab, newPos, Quaternion.identity, parentWorkshop);
            
            // ScaleToFitScreenWidth(newConveyor);

            lastConveyor = newConveyor.transform;

            currentPrice *= 1.5; 
            
            if (buyButton != null)
            {
                buyButton.transform.position = new Vector3(buyButton.transform.position.x, buyButton.transform.position.y - verticalOffset, buyButton.transform.position.z);
            }
            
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

    public void OnWorkButtonClicked()
    {
        if (worker != null)
        {
            worker.SendToWork();
        }
    }

    public void AutoDispatchInmates()
    {
        if (workButton != null && workButton.activeSelf)
        {
            workButton.SetActive(false);
        }

        if (worker != null)
        {
            worker.SendToWork();
        }
    }
}