using System.Collections.Generic;

/// <summary>
/// Картки охоронців. Базові (Анжела, Піт) доступні завжди. Решту гравець купує за кристали —
/// після цього їх можна обрати під час найму в цеху (кожного — в один цех на в'язницю).
/// </summary>
public static class GuardCards
{
    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    public static bool IsStarter(GuardDataSO guard)
    {
        if (guard == null) return false;
        foreach (var starter in GameBalance.Default.starterGuards)
            if (starter == guard) return true;
        return false;
    }

    public static bool IsOwned(GuardDataSO guard)
    {
        if (guard == null) return false;
        if (IsStarter(guard)) return true;
        SaveData data = Data;
        return data != null && data.ownedGuards != null && data.ownedGuards.Contains(guard.name);
    }

    public static bool CanAfford(GuardDataSO guard) =>
        guard != null && EconomyManager.Instance != null && EconomyManager.Instance.gems >= guard.gemCost;

    public static bool Buy(GuardDataSO guard)
    {
        SaveData data = Data;
        if (guard == null || data == null || IsOwned(guard) || EconomyManager.Instance == null) return false;
        if (!EconomyManager.Instance.TrySpendGems(guard.gemCost)) return false;

        if (data.ownedGuards == null) data.ownedGuards = new List<string>();
        data.ownedGuards.Add(guard.name);
        MetaProgress.Add(StatId.CardsBought);
        GameAnalytics.Event("card_bought", ("guard", guard.name), ("rarity", guard.rarity.ToString()), ("gems", guard.gemCost));

        if (WorkshopManager.Instance != null) WorkshopManager.Instance.RefreshGuardSlots();
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        return true;
    }

    /// <summary>Охоронці, яких можна найняти в цехах: базові зі сцени + базові з балансу + куплені картки.</summary>
    public static List<GuardDataSO> GetHirePool(GuardDataSO[] sceneStarters)
    {
        var pool = new List<GuardDataSO>();
        if (sceneStarters != null)
            foreach (var guard in sceneStarters)
                if (guard != null && !pool.Contains(guard)) pool.Add(guard);

        foreach (var guard in GameBalance.Default.starterGuards)
            if (guard != null && !pool.Contains(guard)) pool.Add(guard);

        foreach (var guard in GameBalance.Default.guardCards)
            if (guard != null && !pool.Contains(guard) && IsOwned(guard)) pool.Add(guard);

        return pool;
    }
}
