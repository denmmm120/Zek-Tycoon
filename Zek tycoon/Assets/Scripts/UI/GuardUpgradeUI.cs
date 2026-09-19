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
    private GuardController currentGuard;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        panelObject.SetActive(false);

        upgradeButton.onClick.AddListener(OnUpgradeClicked);
        closeButton.onClick.AddListener(HidePanel);
    }

    public void ShowPanel(GuardController guard)
    {
        currentGuard = guard;
        panelObject.SetActive(true);
        RefreshUI();
    }

    public void HidePanel()
    {
        panelObject.SetActive(false);
        currentGuard = null;
    }

    public void RefreshUI()
    {
        if (currentGuard == null || currentGuard.Data == null) return;

        var current = currentGuard.CurrentLevel;

        nameText.text = currentGuard.Data.guardName;
        levelText.text = $"Рівень {current.levelNumber}";
        guardIcon.sprite = current.uiIcon;

        if (currentGuard.CanUpgrade)
        {
            var next = currentGuard.NextLevel;
            statsText.text = $"Втеча: {current.escapeChance * 100}% ➔ <color=green>{next.escapeChance * 100}%</color>\n" +
                             $"Швидкість: x{current.inmateSpeedMultiplier} ➔ <color=green>x{next.inmateSpeedMultiplier}</color>";

            upgradeCostText.text = $"${FormatNumber(next.upgradeCost)}";
            upgradeButton.interactable = true;
        }
        else
        {
            statsText.text = $"MAX РІВЕНЬ\nВтеча: {current.escapeChance * 100}%\nШвидкість: x{current.inmateSpeedMultiplier}";
            upgradeCostText.text = "MAX";
            upgradeButton.interactable = false;
        }
    }

    private void OnUpgradeClicked()
    {
        if (currentGuard == null) return;

        double cost = currentGuard.NextLevel.upgradeCost;

        // Перевірка грошей та зняття через EconomyManager
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(cost))
        {
            if (currentGuard.Upgrade())
            {
                RefreshUI();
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