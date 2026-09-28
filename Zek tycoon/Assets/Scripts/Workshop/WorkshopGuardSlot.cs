using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorkshopGuardSlot : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private Workshop workshop;
    [SerializeField] private GuardDataSO guardConfig;
    [SerializeField] private Transform guardSpawnPoint;

    [Header("UI Canvas")]
    [SerializeField] private GameObject hireCanvasObject;
    [SerializeField] private Button hireButton;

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
        if (GuardHire.Instance != null)
        {
            bool success = GuardHire.Instance.TryHireGuard(workshop, guardConfig, guardSpawnPoint);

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

        if (hireCanvasObject != null)
            hireCanvasObject.SetActive(!hasGuard);
    }
}