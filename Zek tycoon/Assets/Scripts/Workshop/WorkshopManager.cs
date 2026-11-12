using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorkshopManager : MonoBehaviour
{
    public static WorkshopManager Instance { get; private set; }

    [Header("Workshops on Scene")]
    [SerializeField] private Workshop[] workshops;

    [Header("UI Controls (Single Global Panel)")]
    [SerializeField] private GameObject globalBuyPanel;
    [SerializeField] private Button buyWorkshopButton;
    [SerializeField] private TextMeshProUGUI buyCostText;
    [SerializeField] private Button leftArrowButton;
    [SerializeField] private Button rightArrowButton;
    [SerializeField] private TextMeshProUGUI workshopTitleText;

    [Header("Camera Reference")]
    [SerializeField] private CameraController cameraController;

    [Header("Guard Restoration Settings")]
    [SerializeField] private GuardController guardPrefab;
    [SerializeField] private GuardDataSO defaultGuardConfig;
    private int currentIndex = 0;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (cameraController == null) cameraController = FindAnyObjectByType<CameraController>();

        if (buyWorkshopButton != null) buyWorkshopButton.onClick.AddListener(TryBuyCurrentWorkshop);

        if (leftArrowButton != null) leftArrowButton.onClick.AddListener(() => {
            if (currentIndex > 0)
            {
                currentIndex--;
                MoveCameraToCurrentWorkshop(false);
                RefreshUI();
            }
        });

        if (rightArrowButton != null) rightArrowButton.onClick.AddListener(() => {
            if (currentIndex < workshops.Length - 1)
            {
                currentIndex++;
                MoveCameraToCurrentWorkshop(false);
                RefreshUI();
            }
        });

        LoadOrInitWorkshops();
        MoveCameraToCurrentWorkshop(true);
        RefreshUI();
    }

    private void MoveCameraToCurrentWorkshop(bool immediate)
    {
        if (workshops == null || workshops.Length == 0 || currentIndex >= workshops.Length) return;

        if (cameraController != null)
        {
            Vector3 targetPos = workshops[currentIndex].transform.position;
            cameraController.MoveToPosition(targetPos, immediate);
        }
    }

    public void TryBuyCurrentWorkshop()
    {
        if (workshops == null || currentIndex < 0 || currentIndex >= workshops.Length) return;

        Workshop currentWorkshop = workshops[currentIndex];
        if (currentWorkshop.IsUnlocked) return;

        double cost = currentWorkshop.WorkshopCost;

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(cost))
        {
            currentWorkshop.UnlockWorkshop();
            RefreshUI();
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.SaveGame();
            }
        }
    }

    public void RefreshUI()
    {
        if (leftArrowButton != null) leftArrowButton.interactable = (currentIndex > 0);
        if (rightArrowButton != null) rightArrowButton.interactable = (currentIndex < workshops.Length - 1);

        if (workshopTitleText != null)
        {
            workshopTitleText.text = $"Workshop {currentIndex + 1} / {workshops.Length}";
        }

        if (workshops == null || currentIndex < 0 || currentIndex >= workshops.Length)
        {
            Debug.LogError($"[WorkshopManager] Некоректний індекс цеху: {currentIndex} або масив порожній!");
            return;
        }

        Workshop currentWorkshop = workshops[currentIndex];
        Debug.Log($"[WorkshopManager] Перевірка цеху №{currentIndex + 1}. Статус IsUnlocked: {currentWorkshop.IsUnlocked}");

        if (globalBuyPanel != null)
        {
            if (currentWorkshop.IsUnlocked)
            {
                globalBuyPanel.SetActive(false);
                Debug.Log("[WorkshopManager] Цех відкритий -> Панель покупки СХОВАНО.");
            }
            else
            {
                globalBuyPanel.SetActive(true);
                if (buyCostText != null)
                {
                    buyCostText.text = $"Buy Workshop: ${FormatNumber(currentWorkshop.WorkshopCost)}";
                }
                Debug.Log($"[WorkshopManager] Цех заблоковано -> Панель покупки ПОКАЗАНО. Ціна: {currentWorkshop.WorkshopCost}");
            }
        }
        else
        {
            Debug.LogWarning("[WorkshopManager] Поле 'Global Buy Panel' не заповнено в Інспекторі (NULL)!");
        }
    }

    private void LoadOrInitWorkshops()
    {
        bool loadedFromSave = false;

        if (SaveSystem.Instance != null)
        {
            SaveData data = SaveSystem.Instance.LoadGame();
            if (data != null && data.workshops != null && data.workshops.Count > 0)
            {
                print("LoadOrInitWorkshops");

                RestoreWorkshopsFromSave(data);
                loadedFromSave = true;
            }
        }

        if (!loadedFromSave)
        {
            if (workshops != null && workshops.Length > 0)
            {
                workshops[0].UnlockWorkshop();

                for (int i = 1; i < workshops.Length; i++)
                {
                    workshops[i].LockWorkshop();
                }
            }
        }
    }

    public void RestoreWorkshopsFromSave(SaveData saveData)
    {

        if (saveData == null || saveData.workshops == null) return;

        foreach (var wData in saveData.workshops)
        {
            if (wData.workshopIndex >= 0 && wData.workshopIndex < workshops.Length)
            {
                Workshop workshop = workshops[wData.workshopIndex];
                if (workshop != null)
                {
                    if (wData.isUnlocked)
                    {
                        workshop.UnlockWorkshop();
                    }
                    else
                    {
                        workshop.LockWorkshop();
                    }

                    if (wData.hasGuard && !workshop.HasGuard && guardPrefab != null)
                    {
                        Transform spawnPoint = workshop.guardSP;

                        GuardController newGuard = Instantiate(guardPrefab, spawnPoint.position, spawnPoint.rotation, workshop.transform);

                        GuardDataSO guardToUse = null;
                        if (GuardHire.Instance != null)
                        {
                            guardToUse = GuardHire.Instance.GetGuardDataByName(wData.guardId);
                        }

                        if (guardToUse == null)
                        {
                            guardToUse = defaultGuardConfig;
                        }

                        if (guardToUse != null)
                        {
                            newGuard.Initialize(guardToUse);

                            for (int i = 0; i < wData.guardLevel; i++)
                            {
                                newGuard.Upgrade();
                            }
                        }

                        workshop.SetGuard(newGuard);
                    }   
                }
            }
        }
        WorkshopGuardSlot[] allSlots = FindObjectsByType<WorkshopGuardSlot>(FindObjectsInactive.Exclude);
        foreach (var slot in allSlots)
        {
            slot.RefreshSlotState();
        }
    }

    public List<WorkshopSaveData> GetWorkshopsSaveData()
{
    List<WorkshopSaveData> saveDataList = new List<WorkshopSaveData>();

    for (int i = 0; i < workshops.Length; i++)
    {
        Workshop workshop = workshops[i];
        if (workshop == null) continue;

        WorkshopSaveData wData = new WorkshopSaveData
        {
            workshopIndex = i,
            isUnlocked = workshop.IsUnlocked,
            hasGuard = workshop.HasGuard,
            guardLevel = workshop.HasGuard ? workshop.AssignedGuard.CurrentLevelIndex : 0,
            
            guardId = (workshop.HasGuard && workshop.AssignedGuard.Data != null) ? workshop.AssignedGuard.Data.name : string.Empty
        };

        saveDataList.Add(wData);
    }

    return saveDataList;
}

    private string FormatName(double number) => FormatNumber(number);

    private string FormatNumber(double number)
    {
        if (number >= 1_000_000_000) return (number / 1_000_000_000D).ToString("0.##") + "B";
        if (number >= 1_000_000) return (number / 1_000_000D).ToString("0.##") + "M";
        if (number >= 1_000) return (number / 1_000D).ToString("0.##") + "K";
        return number.ToString("0");
    }
}