using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorkshopGuardSlot : MonoBehaviour
{
    [Header("Links")]
    private Workshop workshop;
    [SerializeField] private Transform guardSpawnPoint;

    [Header("UI Canvas")]
    [SerializeField] private GameObject hirePanel;
    [SerializeField] private Button hireButton;

    private void Awake()
    {
        if (workshop == null)
        {
            workshop = GetComponentInParent<Workshop>();
        }
    }

    private void Start()
    {
        if (hireButton != null)
        {
            hireButton.onClick.AddListener(OnHireButtonClicked);
        }

        RefreshSlotState();
    }

    private void OnHireButtonClicked()
    {
        if (GuardHire.Instance != null && workshop != null)
        {
            Transform spawnPoint = guardSpawnPoint != null ? guardSpawnPoint : workshop.transform;

            bool success = GuardHire.Instance.TryHireGuard(workshop, spawnPoint);

            if (success)
            {
                RefreshSlotState();
            }
        }
    }

    public void RefreshSlotState()
    {
        if (workshop == null) return;

        bool hasGuard = workshop.HasGuard;

        if (hirePanel != null)
        {
            hirePanel.SetActive(!hasGuard);
        }
    }
}