using UnityEngine;

public class GuardHire : MonoBehaviour
{
    public static GuardHire Instance { get; private set; }

    [Header("Available Guards")]
    [SerializeField] private GuardDataSO[] availableGuardDatas;
    [SerializeField] private GuardController guardPrefab;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public bool TryHireGuard(Workshop workshop, Transform spawnPoint)
    {
        if (workshop == null || spawnPoint == null) return false;

        if (workshop.HasGuard)
        {
            return false;
        }

        if (availableGuardDatas == null || availableGuardDatas.Length == 0)
        {
            return false;
        }

        int randomIndex = Random.Range(0, availableGuardDatas.Length);
        GuardDataSO randomGuardData = availableGuardDatas[randomIndex];
        double hireCost = randomGuardData.GetLevelData(0).upgradeCost;

        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(hireCost))
        {
            GuardController newGuard = Instantiate(guardPrefab, spawnPoint.position, spawnPoint.rotation, spawnPoint);
            newGuard.Initialize(randomGuardData);
            workshop.SetGuard(newGuard);
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.SaveGame();
            }
            return true;
        }

        return false;
    }
    public GuardDataSO GetGuardDataByName(string guardName)
    {
        if (availableGuardDatas == null || string.IsNullOrEmpty(guardName)) return null;

        foreach (var guardData in availableGuardDatas)
        {
            if (guardData != null && guardData.name == guardName)
            {
                return guardData;
            }
        }
        return null;
    }
}