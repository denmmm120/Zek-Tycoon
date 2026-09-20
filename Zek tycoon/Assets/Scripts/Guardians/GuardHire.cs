using UnityEngine;

public class GuardHire : MonoBehaviour
{
    public static GuardHire Instance { get; private set; }

    [SerializeField] private GuardController guardPrefab;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public bool TryHireGuard(Workshop workshop, GuardDataSO guardData, Transform spawnPoint)
    {
        if (workshop == null || guardData == null || spawnPoint == null) return false;

        if (workshop.HasGuard)
        {
            Debug.LogWarning($"[GuardHire] Workshop already has Guard {workshop.name}!");
            return false;
        }

        double hireCost = guardData.GetLevelData(0).upgradeCost;

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(hireCost))
        {
            GuardController newGuard = Instantiate(guardPrefab, spawnPoint.position, spawnPoint.rotation, spawnPoint);
            newGuard.Initialize(guardData);
            workshop.SetGuard(newGuard);
            return true;
        }

        return false;
    }
}