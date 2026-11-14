using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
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

    private bool HasWorkshops => workshops != null && workshops.Length > 0;

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        else Destroy(this);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += RefreshUI;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshUI;

    private void Start()
    {
        if (cameraController == null) cameraController = FindAnyObjectByType<CameraController>();

        if (buyWorkshopButton != null) buyWorkshopButton.onClick.AddListener(TryBuyCurrentWorkshop);
        if (leftArrowButton != null) leftArrowButton.onClick.AddListener(ShowPreviousWorkshop);
        if (rightArrowButton != null) rightArrowButton.onClick.AddListener(ShowNextWorkshop);

        LoadOrInitWorkshops();
        MoveCameraToCurrentWorkshop(true);
        RefreshUI();
    }

    public void ShowPreviousWorkshop()
    {
        if (currentIndex <= 0) return;
        currentIndex--;
        MoveCameraToCurrentWorkshop(false);
        RefreshUI();
    }

    public void ShowNextWorkshop()
    {
        if (!HasWorkshops || currentIndex >= workshops.Length - 1) return;
        currentIndex++;
        MoveCameraToCurrentWorkshop(false);
        RefreshUI();
    }

    private void MoveCameraToCurrentWorkshop(bool immediate)
    {
        if (!HasWorkshops || currentIndex >= workshops.Length || workshops[currentIndex] == null) return;

        if (cameraController != null)
            cameraController.MoveToPosition(workshops[currentIndex].transform.position, immediate);
    }

    /// <summary>Показує / ховає стрілки перемикання цехів (наприклад, поки відкриті налаштування).</summary>
    public void SetArrowsVisible(bool visible)
    {
        if (leftArrowButton != null) leftArrowButton.gameObject.SetActive(visible);
        if (rightArrowButton != null) rightArrowButton.gameObject.SetActive(visible);
    }

    public void TryBuyCurrentWorkshop()
    {
        if (!HasWorkshops || currentIndex < 0 || currentIndex >= workshops.Length) return;

        Workshop currentWorkshop = workshops[currentIndex];
        if (currentWorkshop == null || currentWorkshop.IsUnlocked) return;

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(currentWorkshop.WorkshopCost))
        {
            currentWorkshop.UnlockWorkshop();
            RefreshUI();
            RefreshGuardSlots();
            if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        }
    }

    public void RefreshUI()
    {
        if (!HasWorkshops || currentIndex < 0 || currentIndex >= workshops.Length) return;

        if (leftArrowButton != null) leftArrowButton.interactable = currentIndex > 0;
        if (rightArrowButton != null) rightArrowButton.interactable = currentIndex < workshops.Length - 1;
        if (workshopTitleText != null) workshopTitleText.text = LocalizationManager.Get("ui_workshop_index", currentIndex + 1, workshops.Length);

        Workshop currentWorkshop = workshops[currentIndex];
        if (currentWorkshop == null || globalBuyPanel == null) return;

        globalBuyPanel.SetActive(!currentWorkshop.IsUnlocked);
        if (!currentWorkshop.IsUnlocked && buyCostText != null)
            buyCostText.text = LocalizationManager.Get("ui_buy_workshop", NumberFormatter.Format(currentWorkshop.WorkshopCost));
    }

    // ---------- Збереження ----------

    private static string SceneName => SceneManager.GetActiveScene().name;

    private void LoadOrInitWorkshops()
    {
        if (!HasWorkshops) return;

        PrisonSaveData prison = SaveSystem.Instance != null ? SaveSystem.Instance.Data.GetPrison(SceneName) : null;

        if (prison != null && prison.workshops != null && prison.workshops.Count > 0)
        {
            RestoreFromSave(prison);
        }
        else
        {
            workshops[0].UnlockWorkshop();
            for (int i = 1; i < workshops.Length; i++) workshops[i].LockWorkshop();
        }

        RefreshGuardSlots();
    }

    private void RestoreFromSave(PrisonSaveData prison)
    {
        // 1. Спершу куплені конвеєри — щоб потім відновити рівні їхніх зеків
        if (ConveyorManager.Instance != null) ConveyorManager.Instance.RestoreBought(prison.boughtConveyors);

        ZekLevelsData zekDatabase = ZekUpgradeUI.Database;

        foreach (var wData in prison.workshops)
        {
            if (wData.workshopIndex < 0 || wData.workshopIndex >= workshops.Length) continue;
            Workshop workshop = workshops[wData.workshopIndex];
            if (workshop == null) continue;

            // 2. Відкритий / закритий
            if (wData.isUnlocked) workshop.UnlockWorkshop();
            else workshop.LockWorkshop();

            // 3. Рівні зеків
            if (wData.conveyors != null)
            {
                foreach (var cData in wData.conveyors)
                {
                    if (cData.conveyorIndex < 0 || cData.conveyorIndex >= workshop.conveyors.Count) continue;
                    ZekWorker worker = workshop.conveyors[cData.conveyorIndex].worker;
                    if (worker != null) worker.SetLevel(cData.zekLevel, zekDatabase);
                }
            }

            // 4. Охоронець
            if (wData.hasGuard && !workshop.HasGuard) RestoreGuard(workshop, wData);
        }
    }

    private void RestoreGuard(Workshop workshop, WorkshopSaveData wData)
    {
        if (guardPrefab == null) return;

        GuardDataSO guardData = GuardHire.Instance != null ? GuardHire.Instance.GetGuardDataByName(wData.guardId) : null;
        if (guardData == null) guardData = defaultGuardConfig;
        if (guardData == null)
        {
            Debug.LogWarning($"[WorkshopManager] Не знайдено дані охоронця '{wData.guardId}'");
            return;
        }

        Transform spawnPoint = workshop.guardSP != null ? workshop.guardSP : workshop.transform;
        GuardController guard = Instantiate(guardPrefab, spawnPoint.position, spawnPoint.rotation, spawnPoint);
        guard.Initialize(guardData);
        for (int i = 0; i < wData.guardLevel; i++) guard.Upgrade();

        workshop.SetGuard(guard);
    }

    private void RefreshGuardSlots()
    {
        foreach (var slot in FindObjectsByType<WorkshopGuardSlot>(FindObjectsInactive.Exclude))
            slot.RefreshSlotState();
    }

    public PrisonSaveData GetPrisonSaveData()
    {
        if (!HasWorkshops) return null;

        var prison = new PrisonSaveData
        {
            sceneName = SceneName,
            boughtConveyors = ConveyorManager.Instance != null ? ConveyorManager.Instance.BoughtCount : 0
        };

        for (int i = 0; i < workshops.Length; i++)
        {
            Workshop workshop = workshops[i];
            if (workshop == null) continue;

            var wData = new WorkshopSaveData
            {
                workshopIndex = i,
                isUnlocked = workshop.IsUnlocked,
                hasGuard = workshop.HasGuard,
                guardLevel = workshop.HasGuard ? workshop.AssignedGuard.CurrentLevelIndex : 0,
                guardId = workshop.HasGuard && workshop.AssignedGuard.Data != null ? workshop.AssignedGuard.Data.name : string.Empty
            };

            for (int c = 0; c < workshop.conveyors.Count; c++)
            {
                Conveyor conveyor = workshop.conveyors[c];
                if (conveyor == null || conveyor.worker == null) continue;
                wData.conveyors.Add(new ConveyorSaveData { conveyorIndex = c, zekLevel = conveyor.worker.level });
            }

            prison.workshops.Add(wData);
            prison.automatedIncomePerSecond += workshop.EstimateAutomatedIncomePerSecond();
        }

        return prison;
    }
}
