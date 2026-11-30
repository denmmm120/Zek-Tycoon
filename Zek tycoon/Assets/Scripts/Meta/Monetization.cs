using System;
using System.Collections.Generic;
using System.Globalization;

public static class Monetization
{
    private const string DateFormat = "yyyy-MM-dd";
    private const int StarterOfferMinLevel = 3;
    private const int StarterPopupMaxShows = 3;

    public static event Action Changed;

    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    private static ShopConfig Config => ShopConfig.Default;

    public static bool Owns(string productId)
    {
        SaveData data = Data;
        return data != null && data.ownedProducts != null && !string.IsNullOrEmpty(productId) && data.ownedProducts.Contains(productId);
    }

    public static bool OwnsKind(ShopProductKind kind)
    {
        foreach (ShopProduct product in Config.products)
            if (product != null && product.kind == kind && Owns(product.id)) return true;
        return false;
    }

    public static void MarkOwned(string productId)
    {
        SaveData data = Data;
        if (data == null || string.IsNullOrEmpty(productId)) return;
        if (data.ownedProducts == null) data.ownedProducts = new List<string>();
        if (!data.ownedProducts.Contains(productId)) data.ownedProducts.Add(productId);
        Changed?.Invoke();
    }

    public static bool SkipAds => OwnsKind(ShopProductKind.NoAds);

    public static float PermanentIncomeMultiplier
    {
        get
        {
            float result = 1f;
            foreach (ShopProduct product in Config.products)
                if (product != null && product.kind == ShopProductKind.PermanentIncome && Owns(product.id))
                    result *= Math.Max(1f, product.incomeMultiplier);
            return result;
        }
    }

    public static ShopProduct GemCardProduct => Config.GetFirst(ShopProductKind.GemCard);

    public static bool GemCardActive => Data != null && Data.gemCardEndTicks > TrustedTime.UtcNow.Ticks;

    public static int GemCardDaysLeft =>
        GemCardActive ? Math.Max(1, (int)Math.Ceiling(TimeSpan.FromTicks(Data.gemCardEndTicks - TrustedTime.UtcNow.Ticks).TotalDays)) : 0;

    private static string Today => TrustedTime.LocalToday.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static bool GemCardCanClaim => GemCardActive && Data.gemCardLastClaim != Today && GemCardProduct != null;

    public static int ClaimGemCard()
    {
        if (!GemCardCanClaim || EconomyManager.Instance == null) return 0;
        int gems = Math.Max(0, GemCardProduct.cardDailyGems);
        Data.gemCardLastClaim = Today;
        EconomyManager.Instance.AddGems(gems);
        GameAnalytics.Event("gem_card_claimed", ("gems", gems));
        Changed?.Invoke();
        return gems;
    }

    public static void ActivateGemCard(ShopProduct product)
    {
        SaveData data = Data;
        if (data == null || product == null) return;
        long now = TrustedTime.UtcNow.Ticks;
        data.gemCardEndTicks = Math.Max(data.gemCardEndTicks, now) + TimeSpan.FromDays(Math.Max(1, product.cardDays)).Ticks;
        Changed?.Invoke();
    }

    public static ShopProduct StarterProduct => Config.GetFirst(ShopProductKind.StarterPack);

    public static bool StarterOfferAvailable
    {
        get
        {
            ShopProduct product = StarterProduct;
            SaveData data = Data;
            if (product == null || data == null || !BuildFlavor.ShopEnabled || Owns(product.id) || data.starterOfferStartTicks <= 0) return false;
            return StarterOfferTimeLeft > TimeSpan.Zero;
        }
    }

    public static TimeSpan StarterOfferTimeLeft
    {
        get
        {
            ShopProduct product = StarterProduct;
            SaveData data = Data;
            if (product == null || data == null || data.starterOfferStartTicks <= 0) return TimeSpan.Zero;
            long end = data.starterOfferStartTicks + TimeSpan.FromHours(Math.Max(1f, product.offerHours)).Ticks;
            long left = end - TrustedTime.UtcNow.Ticks;
            return left > 0 ? TimeSpan.FromTicks(left) : TimeSpan.Zero;
        }
    }

    public static bool ShouldShowStarterPopup => StarterOfferAvailable && Data.starterPopupShows < StarterPopupMaxShows;

    public static void MarkStarterPopupShown()
    {
        if (Data == null) return;
        Data.starterPopupShows++;
        SaveSystem.Instance.MarkDirty();
    }

    public static void Tick()
    {
        SaveData data = Data;
        if (data == null || data.starterOfferStartTicks > 0 || StarterProduct == null || !BuildFlavor.ShopEnabled) return;
        if (TutorialManager.IsActive || WorkshopManager.Instance == null || PlayerLevel.Level < StarterOfferMinLevel) return;

        data.starterOfferStartTicks = TrustedTime.UtcNow.Ticks;
        SaveSystem.Instance.MarkDirty();
        GameAnalytics.Event("starter_offer_started");
        Changed?.Invoke();
    }

    public static string AdLabel(string key)
    {
        if (!SkipAds) return LocalizationManager.Get(key);
        string free = key + "_free";
        return LocalizationManager.HasKey(free) ? LocalizationManager.Get(free) : LocalizationManager.Get("ui_ad_free");
    }
}
