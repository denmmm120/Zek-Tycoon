using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorkshopGuardSlot : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private Transform guardSpawnPoint;

    [Header("UI Canvas")]
    [SerializeField] private GameObject hirePanel;
    [SerializeField] private Button hireButton;
    [Tooltip("Напис на кнопці найму з ціною. Якщо порожньо — шукається сам усередині панелі найму.")]
    [SerializeField] private TextMeshProUGUI hireCostText;

    private Workshop workshop;

    public Button HireButton => hireButton;

    private void Awake()
    {
        workshop = GetComponentInParent<Workshop>();
        FindHireCostText();
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += RefreshSlotState;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshSlotState;

    private void FindHireCostText()
    {
        if (hireCostText == null && hirePanel != null) hireCostText = hirePanel.GetComponentInChildren<TextMeshProUGUI>(true);
        if (hireCostText == null && hireButton != null) hireCostText = hireButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (hireCostText == null) hireCostText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (hireCostText == null) return;

        LocalizedText auto = hireCostText.GetComponent<LocalizedText>();
        if (auto != null) Destroy(auto);
    }

    private void Start()
    {
        if (hireButton != null)
        {
            hireButton.onClick.AddListener(OnHireButtonClicked);
            AffordableTint.Attach(hireButton, AffordableTint.Money(() =>
                GuardHire.Instance != null && workshop != null ? GuardHire.Instance.GetHireCost(workshop) : double.MaxValue));
        }
        RefreshSlotState();
    }

    private void OnHireButtonClicked()
    {
        if (GuardHire.Instance == null || workshop == null || workshop.HasGuard) return;
        MetaUI.Open(new GuardPickerWindow(this));
    }

    public bool Hire(GuardDataSO guard)
    {
        if (GuardHire.Instance == null || workshop == null) return false;

        Transform spawnPoint = guardSpawnPoint != null ? guardSpawnPoint
            : workshop.guardSP != null ? workshop.guardSP : workshop.transform;

        if (!GuardHire.Instance.TryHireGuard(workshop, spawnPoint, guard)) return false;

        if (WorkshopManager.Instance != null) WorkshopManager.Instance.RefreshGuardSlots();
        else RefreshSlotState();
        return true;
    }

    public Workshop Workshop => workshop;

    public void RefreshSlotState()
    {
        if (workshop == null) return;

        if (hirePanel != null) hirePanel.SetActive(!workshop.HasGuard);

        if (hireCostText != null && GuardHire.Instance != null && !workshop.HasGuard)
            hireCostText.text = LocalizationManager.Get("ui_hire_guard_from",
                NumberFormatter.Format(GuardHire.Instance.GetHireCost(workshop)));
    }
}
