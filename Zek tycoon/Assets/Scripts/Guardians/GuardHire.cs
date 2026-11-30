using System.Collections.Generic;
using UnityEngine;

public class GuardHire : MonoBehaviour
{
    public static GuardHire Instance { get; private set; }

    [Header("Available Guards")]
    [SerializeField] private GuardDataSO[] availableGuardDatas;
    [SerializeField] private GuardController guardPrefab;

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        else Destroy(this);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public List<GuardDataSO> GetOwnedGuards() => GuardCards.GetHirePool(availableGuardDatas);

    public bool IsUnlimited(GuardDataSO guard)
    {
        if (guard == null) return false;
        if (GuardCards.IsStarter(guard)) return true;
        if (availableGuardDatas != null)
            foreach (var starter in availableGuardDatas)
                if (starter == guard) return true;
        return false;
    }

    public bool IsAvailable(GuardDataSO guard)
    {
        if (guard == null || !GuardCards.IsOwned(guard) && !IsUnlimited(guard)) return false;
        if (IsUnlimited(guard)) return true;
        return WorkshopManager.Instance == null || !WorkshopManager.Instance.IsGuardWorking(guard);
    }

    public double GetHireCost(Workshop workshop, GuardDataSO guard)
    {
        if (guard == null) return 0;

        double cost = guard.GetLevelData(0).upgradeCost * PrisonConfigurator.CostMultiplier;

        WorkshopManager manager = WorkshopManager.Instance;
        if (manager != null)
        {
            cost *= System.Math.Pow(System.Math.Max(1.0, GameBalance.Default.guardHireCostGrowth), manager.CountGuards());
            cost *= manager.GetWorkshopCostFactor(workshop);
        }
        return System.Math.Round(cost);
    }

    public double GetHireCost(Workshop workshop)
    {
        double cheapest = double.MaxValue;
        foreach (var guard in GetOwnedGuards())
            if (IsAvailable(guard)) cheapest = System.Math.Min(cheapest, GetHireCost(workshop, guard));
        return cheapest == double.MaxValue ? 0 : cheapest;
    }

    public bool TryHireGuard(Workshop workshop, Transform spawnPoint, GuardDataSO guardData)
    {
        if (workshop == null || spawnPoint == null || guardPrefab == null || guardData == null) return false;
        if (workshop.HasGuard || !workshop.IsUnlocked || !IsAvailable(guardData)) return false;

        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendMoney(GetHireCost(workshop, guardData)))
            return false;

        GuardController newGuard = Instantiate(guardPrefab, spawnPoint.position, spawnPoint.rotation, spawnPoint);
        newGuard.Initialize(guardData);
        workshop.SetGuard(newGuard);

        MetaProgress.Add(StatId.GuardsHired);
        GameAnalytics.Event("guard_hired", ("guard", guardData.name), ("rarity", guardData.rarity.ToString()));
        Feedback.Purchase(newGuard.transform);

        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        return true;
    }

    public GuardDataSO GetGuardDataByName(string guardName)
    {
        if (string.IsNullOrEmpty(guardName)) return null;

        if (availableGuardDatas != null)
            foreach (var guardData in availableGuardDatas)
                if (guardData != null && guardData.name == guardName)
                    return guardData;

        return GameBalance.Default.FindGuard(guardName);
    }
}
