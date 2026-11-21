using System;
using System.Collections.Generic;

/// <summary>Тимчасові бусти (дохід x2, швидкість x2, без втеч). Купуються за кристали або за рекламу.</summary>
public static class Boosts
{
    public static event Action Changed;

    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    private static List<BoostSave> Active
    {
        get
        {
            SaveData data = Data;
            if (data == null) return null;
            if (data.boosts == null) data.boosts = new List<BoostSave>();
            return data.boosts;
        }
    }

    public static TimeSpan Remaining(BoostDef def)
    {
        List<BoostSave> active = Active;
        if (def == null || active == null) return TimeSpan.Zero;

        long now = TrustedTime.UtcNow.Ticks;
        foreach (var boost in active)
            if (boost != null && boost.id == def.id && boost.endTicks > now)
                return TimeSpan.FromTicks(boost.endTicks - now);
        return TimeSpan.Zero;
    }

    public static bool IsActive(BoostDef def) => Remaining(def) > TimeSpan.Zero;

    public static float GetMultiplier(BoostType type)
    {
        float result = 1f;
        foreach (var def in GameBalance.Default.boosts)
            if (def != null && def.type == type && def.multiplier > 0f && IsActive(def)) result *= def.multiplier;
        return result;
    }

    public static bool NoEscapes
    {
        get
        {
            foreach (var def in GameBalance.Default.boosts)
                if (def != null && def.type == BoostType.NoEscapes && IsActive(def)) return true;
            return false;
        }
    }

    public static bool BuyWithGems(BoostDef def)
    {
        if (def == null || EconomyManager.Instance == null) return false;
        if (!EconomyManager.Instance.TrySpendGems(def.gemCost)) return false;
        Activate(def, "gems");
        return true;
    }

    /// <summary>Безкоштовний буст (нагорода за промокод тощо).</summary>
    public static void Grant(BoostDef def, string source)
    {
        if (def != null) Activate(def, source);
    }

    public static void BuyWithAd(BoostDef def, Action<bool> done)
    {
        if (def == null || !def.allowAd)
        {
            done?.Invoke(false);
            return;
        }

        Ads.ShowRewarded("boost_" + def.id, rewarded =>
        {
            if (rewarded) Activate(def, "ad");
            done?.Invoke(rewarded);
        });
    }

    private static void Activate(BoostDef def, string source)
    {
        List<BoostSave> active = Active;
        if (active == null) return;

        long now = TrustedTime.UtcNow.Ticks;
        long duration = TimeSpan.FromSeconds(def.durationSeconds).Ticks;

        BoostSave found = active.Find(b => b != null && b.id == def.id);
        if (found == null)
        {
            found = new BoostSave { id = def.id };
            active.Add(found);
        }
        found.endTicks = Math.Max(found.endTicks, now) + duration;

        // «Без втеч» діє одразу: утікачі, що вже біжать, повертаються на роботу
        // (інакше їхня втеча ще могла б зірвати, наприклад, «Інспекцію»)
        if (def.type == BoostType.NoEscapes) ZekWorker.ReturnAllEscaping();

        MetaProgress.Add(StatId.BoostsUsed);
        GameAnalytics.Event("boost_activated", ("boost", def.id), ("source", source));
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        Changed?.Invoke();
    }

    /// <summary>Прибирає бусти, що закінчились (викликається раз на секунду).</summary>
    public static void Cleanup()
    {
        List<BoostSave> active = Active;
        if (active == null || active.Count == 0) return;

        long now = TrustedTime.UtcNow.Ticks;
        if (active.RemoveAll(b => b == null || b.endTicks <= now) > 0) Changed?.Invoke();
    }
}
