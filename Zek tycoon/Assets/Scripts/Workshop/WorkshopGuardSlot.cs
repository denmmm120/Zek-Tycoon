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
    [Tooltip("Необов'язково: текст із ціною найму")]
    [SerializeField] private TextMeshProUGUI hireCostText;

    private Workshop workshop;

    private void Awake()
    {
        workshop = GetComponentInParent<Workshop>();
    }

    private void Start()
    {
        if (hireButton != null) hireButton.onClick.AddListener(OnHireButtonClicked);
        RefreshSlotState();
    }

    private void OnHireButtonClicked()
    {
        if (GuardHire.Instance == null || workshop == null) return;

        Transform spawnPoint = guardSpawnPoint != null ? guardSpawnPoint
            : workshop.guardSP != null ? workshop.guardSP : workshop.transform;

        if (GuardHire.Instance.TryHireGuard(workshop, spawnPoint))
            RefreshSlotState();
    }

    public void RefreshSlotState()
    {
        if (workshop == null) return;

        if (hirePanel != null) hirePanel.SetActive(!workshop.HasGuard);

        if (hireCostText != null && GuardHire.Instance != null && !workshop.HasGuard)
            hireCostText.text = "$" + NumberFormatter.Format(GuardHire.Instance.GetHireCost(workshop));
    }
}
