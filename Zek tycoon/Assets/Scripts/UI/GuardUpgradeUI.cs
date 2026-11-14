using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GuardUpgradeUI : MonoBehaviour
{
    public static GuardUpgradeUI Instance { get; private set; }

    [Header("UI Elements")]
    [SerializeField] private GameObject panelObject;
    [SerializeField] private Image guardIcon;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI statsText;
    [SerializeField] private TextMeshProUGUI upgradeCostText;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameObject[] arrows;
    [SerializeField] private Button fireButton;

    private GuardController currentGuard;

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        else { Destroy(this); return; }

        if (panelObject != null) panelObject.SetActive(false);
        if (upgradeButton != null) upgradeButton.onClick.AddListener(OnUpgradeClicked);
        if (closeButton != null) closeButton.onClick.AddListener(HidePanel);
        if (fireButton != null) fireButton.onClick.AddListener(OnFireClicked);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += RefreshUI;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshUI;


    public void ShowPanel(GuardController guard)
    {
        if (guard == null || guard.Data == null) return;

        currentGuard = guard;
        if (panelObject != null) panelObject.SetActive(true);
        SetArrowsActive(false);
        RefreshUI();
    }

    public void HidePanel()
    {
        if (panelObject != null) panelObject.SetActive(false);
        SetArrowsActive(true);
        currentGuard = null;
    }

    private static string Percent(float chance01) => Mathf.RoundToInt(chance01 * 100f) + "%";

    private double GetUpgradeCost() => currentGuard.NextLevel.upgradeCost * PrisonConfigurator.CostMultiplier;

    public void RefreshUI()
    {
        if (currentGuard == null || currentGuard.Data == null) return;

        var current = currentGuard.CurrentLevel;

        if (nameText != null) nameText.text = currentGuard.Data.guardName;
        if (levelText != null) levelText.text = LocalizationManager.Get("guard_level", currentGuard.CurrentLevelIndex + 1);
        if (guardIcon != null && current.uiIcon != null) guardIcon.sprite = current.uiIcon;

        if (currentGuard.CanUpgrade)
        {
            var next = currentGuard.NextLevel;
            if (statsText != null)
                statsText.text = LocalizationManager.Get("guard_stats",
                    Percent(current.EscapeChance01), Percent(next.EscapeChance01),
                    current.SpeedMultiplier.ToString("0.##"), next.SpeedMultiplier.ToString("0.##"));

            if (upgradeCostText != null) upgradeCostText.text = "$" + NumberFormatter.Format(GetUpgradeCost());
            if (upgradeButton != null) upgradeButton.interactable = true;
        }
        else
        {
            if (statsText != null)
                statsText.text = LocalizationManager.Get("guard_stats_max",
                    Percent(current.EscapeChance01), current.SpeedMultiplier.ToString("0.##"));
            if (upgradeCostText != null) upgradeCostText.text = LocalizationManager.Get("ui_max");
            if (upgradeButton != null) upgradeButton.interactable = false;
        }
    }

    private void OnUpgradeClicked()
    {
        if (currentGuard == null || !currentGuard.CanUpgrade) return;

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(GetUpgradeCost()))
        {
            currentGuard.Upgrade();
            RefreshUI();
            if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        }
    }

    private void OnFireClicked()
    {
        if (currentGuard == null) return;

        Workshop workshop = currentGuard.GetComponentInParent<Workshop>();
        if (workshop == null) return;

        workshop.RemoveGuard();
        HidePanel();

        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();

        foreach (var slot in FindObjectsByType<WorkshopGuardSlot>(FindObjectsInactive.Exclude))
            slot.RefreshSlotState();
    }

    private void SetArrowsActive(bool active)
    {
        if (arrows == null) return;
        foreach (var a in arrows) if (a != null) a.SetActive(active);
    }
}
