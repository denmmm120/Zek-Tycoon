using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(-100)]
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
    private bool navigationHidden;

    private bool HasWorkshops => workshops != null && workshops.Length > 0;

    public Workshop CurrentWorkshop =>
        HasWorkshops && currentIndex >= 0 && currentIndex < workshops.Length ? workshops[currentIndex] : null;

    public int CurrentIndex => currentIndex;

    public Workshop FirstWorkshop => HasWorkshops ? workshops[0] : null;

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        else { Destroy(this); return; }

        BuildWorkshops();
    }

    private void BuildWorkshops()
    {
        var list = new List<Workshop>();
        if (workshops != null)
            foreach (var workshop in workshops)
                if (workshop != null) list.Add(workshop);

        if (list.Count == 0)
        {
            list.AddRange(FindObjectsByType<Workshop>(FindObjectsInactive.Exclude));
            list.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        }

        PrisonConfigurator configurator = FindAnyObjectByType<PrisonConfigurator>();
        PrisonDataSO data = configurator != null ? configurator.Data : null;
        double[] costs = GameBalance.Default.GetPrison(SceneName).workshopCosts;

        if (list.Count > 0 && costs != null && costs.Length > 0)
        {
            Workshop template = list[0];
            float spacing = data != null && data.workshopSpacing > 0f ? data.workshopSpacing : 7.5f;

            while (list.Count < costs.Length)
            {
                int index = list.Count;
                Vector3 position = template.transform.position + Vector3.right * (spacing * index);
                Workshop copy = Instantiate(template, position, template.transform.rotation, template.transform.parent);
                copy.name = "Workshop_" + (index + 1);
                list.Add(copy);
            }

            for (int i = 0; i < list.Count && i < costs.Length; i++)
                list[i].Configure(i, costs[i]);
        }

        workshops = list.ToArray();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshUI;
        PlayerLevel.Changed += OnPlayerLevelChanged;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshUI;
        PlayerLevel.Changed -= OnPlayerLevelChanged;
    }

    private int shownLevel = -1;

    private void OnPlayerLevelChanged()
    {
        int level = PlayerLevel.Level;
        if (level == shownLevel) return;
        shownLevel = level;
        RefreshUI();
    }

    public int GetRequiredLevel(int workshopIndex) =>
        GameBalance.Default.GetPrison(SceneName).GetRequiredLevel(workshopIndex);

    private void Start()
    {
        if (cameraController == null) cameraController = FindAnyObjectByType<CameraController>();

        if (buyWorkshopButton != null)
        {
            buyWorkshopButton.onClick.AddListener(TryBuyCurrentWorkshop);
            AffordableTint.Attach(buyWorkshopButton, AffordableTint.Money(() =>
                CurrentWorkshop != null ? CurrentWorkshop.WorkshopCost : double.MaxValue));
        }
        if (leftArrowButton != null) leftArrowButton.onClick.AddListener(ShowPreviousWorkshop);
        if (rightArrowButton != null) rightArrowButton.onClick.AddListener(ShowNextWorkshop);
        StretchArrowsToScreen();
        WorkshopTitleStyle.Apply(workshopTitleText as TextMeshProUGUI);
        WorkshopPanelStyle.Apply(globalBuyPanel, buyWorkshopButton, buyCostText);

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

    public void ShowWorkshop(int index)
    {
        if (!HasWorkshops || index < 0 || index >= workshops.Length) return;
        currentIndex = index;
        MoveCameraToCurrentWorkshop(false);
        RefreshUI();
    }

    private void MoveCameraToCurrentWorkshop(bool immediate)
    {
        if (!HasWorkshops || currentIndex >= workshops.Length || workshops[currentIndex] == null) return;

        if (cameraController != null)
            cameraController.MoveToPosition(workshops[currentIndex].transform.position, immediate);
    }

    private void StretchArrowsToScreen()
    {
        Transform arrow = leftArrowButton != null ? leftArrowButton.transform : rightArrowButton != null ? rightArrowButton.transform : null;
        if (arrow == null || !(arrow.parent is RectTransform panel)) return;
        if (panel.GetComponent<Canvas>() != null) return;

        float height = panel.rect.height;
        Vector2 position = panel.anchoredPosition;
        panel.anchorMin = new Vector2(0f, panel.anchorMin.y);
        panel.anchorMax = new Vector2(1f, panel.anchorMax.y);
        panel.sizeDelta = new Vector2(0f, height);
        panel.anchoredPosition = new Vector2(0f, position.y);
    }

    public void SetArrowsVisible(bool visible)
    {
        navigationHidden = !visible;
        ApplyArrowsVisibility();
        RefreshUI();
    }

    public Button RightArrow => rightArrowButton;

    public Button BuyWorkshopButton => buyWorkshopButton;

    private bool ArrowsAllowed => !navigationHidden && TutorialManager.IsUnlocked(TutorialManager.UnlockArrows);

    private void ApplyArrowsVisibility()
    {
        bool visible = ArrowsAllowed;
        if (leftArrowButton != null && leftArrowButton.gameObject.activeSelf != visible) leftArrowButton.gameObject.SetActive(visible);
        if (rightArrowButton != null && rightArrowButton.gameObject.activeSelf != visible) rightArrowButton.gameObject.SetActive(visible);
    }

    private void Update()
    {
        ApplyArrowsVisibility();
    }

    public void TryBuyCurrentWorkshop()
    {
        if (!HasWorkshops || currentIndex < 0 || currentIndex >= workshops.Length) return;

        Workshop currentWorkshop = workshops[currentIndex];
        if (currentWorkshop == null || currentWorkshop.IsUnlocked) return;

        if (!IsPrisonOwned && currentIndex != 0) return;

        bool isPrisonPurchase = !IsPrisonOwned && currentIndex == 0;

        int requiredLevel = GetRequiredLevel(currentIndex);
        if (!PlayerLevel.Meets(requiredLevel))
        {
            MetaUI.Toast(LocalizationManager.Get("toast_need_level", requiredLevel));
            return;
        }

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(currentWorkshop.WorkshopCost))
        {
            currentWorkshop.UnlockWorkshop();
            RefreshUI();
            RefreshGuardSlots();

            MetaProgress.Add(StatId.WorkshopsBought);
            if (isPrisonPurchase) MetaProgress.Add(StatId.PrisonsBought);
            GameAnalytics.Event(isPrisonPurchase ? "prison_bought" : "workshop_unlocked",
                ("prison", SceneName), ("workshop", currentIndex + 1));
            Feedback.Purchase(currentWorkshop.transform);

            if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        }
    }

    public void RefreshUI()
    {
        if (!HasWorkshops || currentIndex < 0 || currentIndex >= workshops.Length) return;

        if (ConveyorManager.Instance != null) ConveyorManager.Instance.Refresh();

        if (leftArrowButton != null) leftArrowButton.interactable = currentIndex > 0;
        if (rightArrowButton != null) rightArrowButton.interactable = currentIndex < workshops.Length - 1;
        if (workshopTitleText != null)
        {
            PrisonResourceSO resource = PrisonResources.Current;
            workshopTitleText.text = LocalizationManager.Get("ui_workshop_index", currentIndex + 1, workshops.Length) +
                "\n<size=60%><color=#" + ColorUtility.ToHtmlStringRGB(resource.textColor) + ">" + resource.SiteName + "</color></size>";
        }

        Workshop currentWorkshop = workshops[currentIndex];
        if (currentWorkshop == null || globalBuyPanel == null) return;

        globalBuyPanel.SetActive(!currentWorkshop.IsUnlocked && !navigationHidden && (currentIndex == 0 || ArrowsAllowed));
        if (currentWorkshop.IsUnlocked) return;

        bool needsPrison = !IsPrisonOwned;
        bool isPrisonPurchase = needsPrison && currentIndex == 0;
        int requiredLevel = GetRequiredLevel(currentIndex);
        bool levelLocked = !PlayerLevel.Meets(requiredLevel);
        shownLevel = PlayerLevel.Level;
        if (buyWorkshopButton != null) buyWorkshopButton.interactable = (!needsPrison || isPrisonPurchase) && !levelLocked;

        if (buyCostText != null)
        {
            string cost = NumberFormatter.Format(currentWorkshop.WorkshopCost);
            buyCostText.text = levelLocked && (!needsPrison || isPrisonPurchase)
                ? LocalizationManager.Get("ui_requires_level", requiredLevel, cost)
                : isPrisonPurchase ? LocalizationManager.Get("ui_buy_prison", cost)
                : needsPrison ? LocalizationManager.Get("ui_buy_prison_first")
                : LocalizationManager.Get("ui_buy_workshop", cost);
        }
    }

    private static string SceneName => SceneManager.GetActiveScene().name;

    private static bool IsFirstPrison => SceneName == SaveSystem.FirstPrisonScene;

    public bool IsPrisonOwned =>
        IsFirstPrison || (HasWorkshops && workshops[0] != null && workshops[0].IsUnlocked);

    private void LoadOrInitWorkshops()
    {
        if (!HasWorkshops) return;

        PrisonSaveData prison = SaveSystem.Instance != null ? SaveSystem.Instance.Data.GetPrison(SceneName) : null;

        if (prison != null && prison.workshops != null && prison.workshops.Count > 0)
        {
            RestoreFromSave(prison);
            StartCoroutine(GiveAwayEarnings(prison));
        }
        else
        {
            for (int i = 0; i < workshops.Length; i++)
                if (workshops[i] != null) workshops[i].LockWorkshop();
            if (IsFirstPrison && workshops[0] != null) workshops[0].UnlockWorkshop();
        }

        RefreshGuardSlots();
    }

    private IEnumerator GiveAwayEarnings(PrisonSaveData prison)
    {
        double income = prison.automatedIncomePerSecond;
        if (income <= 0) yield break;

        DateTime? lastVisit = null;
        if (TrustedTime.TryParseIso(prison.lastVisitTime, out DateTime parsed))
            lastVisit = parsed;
        else if (SaveSystem.Instance != null)
            lastVisit = SaveSystem.Instance.PreviousSessionExitUtc;

        if (!lastVisit.HasValue) yield break;

        yield return null;
        yield return TrustedTime.WaitUntilFresh();
        TimeSpan timeAway = TrustedTime.UtcNow - lastVisit.Value;

        if (OfflineEarningsManager.Instance != null)
            OfflineEarningsManager.Instance.AddAwayEarnings(timeAway, income);
    }

    public double GetAutomatedIncomePerSecond()
    {
        double total = 0;
        if (HasWorkshops)
            foreach (var workshop in workshops)
                if (workshop != null) total += workshop.EstimateAutomatedIncomePerSecond();
        return total;
    }

    public int CountPrisoners()
    {
        int total = 0;
        if (!HasWorkshops) return total;

        foreach (var workshop in workshops)
        {
            if (workshop == null || !workshop.IsUnlocked) continue;
            foreach (var conveyor in workshop.conveyors)
                if (conveyor != null && conveyor.worker != null) total++;
        }
        return total;
    }

    private void RestoreFromSave(PrisonSaveData prison)
    {
        ZekLevelsData zekDatabase = ZekUpgradeUI.Database;

        foreach (var wData in prison.workshops)
        {
            if (wData.workshopIndex < 0 || wData.workshopIndex >= workshops.Length) continue;
            Workshop workshop = workshops[wData.workshopIndex];
            if (workshop == null) continue;

            if (wData.isUnlocked) workshop.UnlockWorkshop();
            else workshop.LockWorkshop();

            int bought = wData.boughtConveyors;
            if (bought == 0 && wData.workshopIndex == 0) bought = prison.boughtConveyors;
            if (bought > 0 && ConveyorManager.Instance != null) ConveyorManager.Instance.RestoreBought(workshop, bought);

            if (wData.conveyors != null)
            {
                foreach (var cData in wData.conveyors)
                {
                    if (cData.conveyorIndex < 0 || cData.conveyorIndex >= workshop.conveyors.Count) continue;
                    ZekWorker worker = workshop.conveyors[cData.conveyorIndex].worker;
                    if (worker == null) continue;
                    worker.SetLevel(cData.zekLevel, zekDatabase);
                    ZekTraitSO trait = GameBalance.Default.FindTrait(cData.traitId);
                    if (trait != null) worker.SetTrait(trait);
                }
            }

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

    public bool IsGuardWorking(GuardDataSO guard)
    {
        if (guard == null || !HasWorkshops) return false;
        foreach (var workshop in workshops)
            if (workshop != null && workshop.HasGuard && workshop.AssignedGuard.Data == guard) return true;
        return false;
    }

    public int CountGuards()
    {
        int total = 0;
        if (HasWorkshops)
            foreach (var workshop in workshops)
                if (workshop != null && workshop.HasGuard) total++;
        return total;
    }

    public static double FactorOf(Workshop target) =>
        Instance != null ? Instance.GetWorkshopCostFactor(target) : 1.0;

    public static double IncomeFactorOf(Workshop target) =>
        Math.Pow(FactorOf(target), Math.Max(0.0, GameBalance.Default.workshopIncomeExponent));

    public double GetWorkshopCostFactor(Workshop target)
    {
        if (target == null || !HasWorkshops) return 1;

        double cheapest = double.MaxValue;
        foreach (var workshop in workshops)
            if (workshop != null && workshop.BaseCost > 0 && workshop.BaseCost < cheapest) cheapest = workshop.BaseCost;

        if (cheapest == double.MaxValue || target.BaseCost <= 0) return 1;
        return Math.Max(1.0, target.BaseCost / cheapest);
    }

    public void RefreshGuardSlots()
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
            lastVisitTime = TrustedTime.ToIso(TrustedTime.UtcNow)
        };

        for (int i = 0; i < workshops.Length; i++)
        {
            Workshop workshop = workshops[i];
            if (workshop == null) continue;

            var wData = new WorkshopSaveData
            {
                workshopIndex = i,
                isUnlocked = workshop.IsUnlocked,
                boughtConveyors = ConveyorManager.Instance != null ? ConveyorManager.Instance.GetBought(workshop) : 0,
                hasGuard = workshop.HasGuard,
                guardLevel = workshop.HasGuard ? workshop.AssignedGuard.CurrentLevelIndex : 0,
                guardId = workshop.HasGuard && workshop.AssignedGuard.Data != null ? workshop.AssignedGuard.Data.name : string.Empty
            };

            for (int c = 0; c < workshop.conveyors.Count; c++)
            {
                Conveyor conveyor = workshop.conveyors[c];
                if (conveyor == null || conveyor.worker == null) continue;
                wData.conveyors.Add(new ConveyorSaveData
                {
                    conveyorIndex = c,
                    zekLevel = conveyor.worker.level,
                    traitId = conveyor.worker.trait != null ? conveyor.worker.trait.name : string.Empty
                });
            }

            prison.workshops.Add(wData);
            prison.automatedIncomePerSecond += workshop.EstimateAutomatedIncomePerSecond();
        }

        return prison;
    }
}
