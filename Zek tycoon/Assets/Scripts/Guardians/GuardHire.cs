using System.Collections.Generic;
using UnityEngine;

public class GuardHire : MonoBehaviour
{
    public static GuardHire Instance { get; private set; }

    [Header("Available Guards")]
    [SerializeField] private GuardDataSO[] availableGuardDatas;
    [SerializeField] private GuardController guardPrefab;

    [Header("Hire Price")]
    [Tooltip("У скільки разів дорожчає найм за кожного вже найнятого охоронця в цій в'язниці")]
    [SerializeField, Min(1f)] private float hireCostGrowth = 1.5f;

    // Охоронець, якого пропонують у кожному цеху. Обирається заздалегідь, щоб гравець бачив ціну до покупки.
    private readonly Dictionary<Workshop, GuardDataSO> candidates = new Dictionary<Workshop, GuardDataSO>();

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        else Destroy(this);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public GuardDataSO GetCandidate(Workshop workshop)
    {
        if (workshop == null || availableGuardDatas == null || availableGuardDatas.Length == 0) return null;

        if (!candidates.TryGetValue(workshop, out GuardDataSO candidate) || candidate == null)
        {
            candidate = PickRandomGuard();
            candidates[workshop] = candidate;
        }
        return candidate;
    }

    // Випадковий охоронець з урахуванням ваги появи (GuardDataSO.spawnWeight)
    private GuardDataSO PickRandomGuard()
    {
        float totalWeight = 0f;
        foreach (var data in availableGuardDatas)
            if (data != null) totalWeight += Mathf.Max(0f, data.spawnWeight);

        // Ваги не задані — усі рівноймовірні
        if (totalWeight <= 0f) return availableGuardDatas[Random.Range(0, availableGuardDatas.Length)];

        float roll = Random.value * totalWeight;
        GuardDataSO last = null;
        foreach (var data in availableGuardDatas)
        {
            if (data == null || data.spawnWeight <= 0f) continue;
            last = data;
            roll -= data.spawnWeight;
            if (roll < 0f) return data;
        }
        return last;
    }

    public double GetHireCost(Workshop workshop)
    {
        GuardDataSO candidate = GetCandidate(workshop);
        if (candidate == null) return 0;

        double cost = candidate.GetLevelData(0).upgradeCost * PrisonConfigurator.CostMultiplier;

        // Кожен наступний охоронець дорожчий, а в дорожчому цеху охоронець коштує більше
        WorkshopManager manager = WorkshopManager.Instance;
        if (manager != null)
        {
            cost *= System.Math.Pow(Mathf.Max(1f, hireCostGrowth), manager.CountGuards());
            cost *= manager.GetWorkshopCostFactor(workshop);
        }
        return System.Math.Round(cost);
    }

    public bool TryHireGuard(Workshop workshop, Transform spawnPoint)
    {
        if (workshop == null || spawnPoint == null || guardPrefab == null) return false;
        if (workshop.HasGuard || !workshop.IsUnlocked) return false;

        GuardDataSO guardData = GetCandidate(workshop);
        if (guardData == null) return false;

        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendMoney(GetHireCost(workshop)))
            return false;

        GuardController newGuard = Instantiate(guardPrefab, spawnPoint.position, spawnPoint.rotation, spawnPoint);
        newGuard.Initialize(guardData);
        workshop.SetGuard(newGuard);
        candidates.Remove(workshop);

        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        return true;
    }

    public GuardDataSO GetGuardDataByName(string guardName)
    {
        if (availableGuardDatas == null || string.IsNullOrEmpty(guardName)) return null;

        foreach (var guardData in availableGuardDatas)
        {
            if (guardData != null && guardData.name == guardName)
                return guardData;
        }
        return null;
    }
}
