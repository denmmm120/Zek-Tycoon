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
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        panelObject.SetActive(false);

        upgradeButton.onClick.AddListener(OnUpgradeClicked);
        closeButton.onClick.AddListener(HidePanel);
        if (fireButton != null) fireButton.onClick.AddListener(OnFireClicked);
    }

    public void ShowPanel(GuardController guard)
    {
        currentGuard = guard;
        panelObject.SetActive(true);
        if (arrows != null)
        {
            for (int i = 0; i < arrows.Length; i++)
            {
                arrows[i].gameObject.SetActive(false);
            }
        }
        RefreshUI();
    }

    public void HidePanel()
    {
        panelObject.SetActive(false);
        if (arrows != null)
        {
            for (int i = 0; i < arrows.Length; i++)
            {
                arrows[i].gameObject.SetActive(true);
            }
        }
        currentGuard = null;
    }

    public void RefreshUI()
    {
        if (currentGuard == null || currentGuard.Data == null) return;

        var current = currentGuard.CurrentLevel;

        nameText.text = currentGuard.Data.guardName;
        levelText.text = $"Level {current.levelNumber}";
        guardIcon.sprite = current.uiIcon;

        if (currentGuard.CanUpgrade)
        {
            var next = currentGuard.NextLevel;
            statsText.text = $"Escape chance: {current.escapeChance * 100}% ➔ <color=green>{next.escapeChance * 100}%</color>\n" +
                             $"Speed: x{current.prisonerSpeedMultiplier} ➔ <color=green>x{next.prisonerSpeedMultiplier}</color>";

            upgradeCostText.text = $"${FormatNumber(next.upgradeCost)}";
            upgradeButton.interactable = true;
        }
        else
        {
            statsText.text = $"MAX LEVEL\nEscape: {current.escapeChance * 100}%\nSpeed: x{current.prisonerSpeedMultiplier}";
            upgradeCostText.text = "MAX";
            upgradeButton.interactable = false;
        }
    }

    private void OnUpgradeClicked()
    {
        if (currentGuard == null) return;

        double cost = currentGuard.NextLevel.upgradeCost;
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(cost))
        {
            if (currentGuard.Upgrade())
            {
                RefreshUI();
                if (SaveSystem.Instance != null)
                {
                    SaveSystem.Instance.SaveGame();
                }
            }
        }
    }
    private void OnFireClicked()
    {
        if (currentGuard == null) return;

        Workshop workshop = currentGuard.GetComponentInParent<Workshop>();
        if (workshop != null)
        {
            workshop.RemoveGuard();
            HidePanel();

            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.SaveGame();
            }

            WorkshopGuardSlot[] allSlots = FindObjectsByType<WorkshopGuardSlot>(FindObjectsInactive.Exclude);
            foreach (var slot in allSlots)
            {
                slot.RefreshSlotState();
            }
        }
    }

    private string FormatNumber(double number)
    {
        if (number >= 1_000_000_000) return (number / 1_000_000_000D).ToString("0.##") + "B";
        if (number >= 1_000_000) return (number / 1_000_000D).ToString("0.##") + "M";
        if (number >= 1_000) return (number / 1_000D).ToString("0.##") + "K";
        return number.ToString("0");
    }
}