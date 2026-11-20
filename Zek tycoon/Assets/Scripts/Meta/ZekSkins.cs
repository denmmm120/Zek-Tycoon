using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Скіни зеків і охоронців (з магазину або промокоду). Одягнений скін бачать усі зеки / охоронці в усіх в'язницях.
/// </summary>
public static class Skins
{
    public static event Action Changed;

    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    public static bool IsOwned(string skinId)
    {
        SaveData data = Data;
        return data != null && data.ownedSkins != null && !string.IsNullOrEmpty(skinId) && data.ownedSkins.Contains(skinId);
    }

    public static string EquippedId(SkinTarget target)
    {
        SaveData data = Data;
        if (data == null) return null;
        return target == SkinTarget.Guard ? data.equippedGuardSkin : data.equippedSkin;
    }

    /// <summary>Одягнений скін (null — звичайний вигляд).</summary>
    public static SkinDef Equipped(SkinTarget target)
    {
        string id = EquippedId(target);
        if (string.IsNullOrEmpty(id) || !IsOwned(id)) return null;
        SkinDef skin = ShopConfig.Default.GetSkin(id);
        return skin != null && skin.target == target ? skin : null;
    }

    /// <summary>Видає скін (після покупки, відновлення покупок або промокоду). Якщо equip — одразу одягається.</summary>
    public static void Unlock(string skinId, bool equip)
    {
        SaveData data = Data;
        if (data == null || string.IsNullOrEmpty(skinId)) return;
        if (data.ownedSkins == null) data.ownedSkins = new List<string>();

        if (!data.ownedSkins.Contains(skinId)) data.ownedSkins.Add(skinId);
        SkinDef skin = ShopConfig.Default.GetSkin(skinId);
        if (equip && skin != null) SetEquipped(data, skin.target, skinId);
        SaveSystem.Instance.SaveGame();
        Changed?.Invoke();
    }

    /// <summary>Одягнути скін (null — звичайний вигляд).</summary>
    public static void Equip(SkinTarget target, string skinId)
    {
        SaveData data = Data;
        if (data == null) return;
        if (!string.IsNullOrEmpty(skinId))
        {
            SkinDef skin = ShopConfig.Default.GetSkin(skinId);
            if (!IsOwned(skinId) || skin == null || skin.target != target) return;
        }

        SetEquipped(data, target, skinId);
        SaveSystem.Instance.SaveGame();
        Changed?.Invoke();
    }

    private static void SetEquipped(SaveData data, SkinTarget target, string skinId)
    {
        if (target == SkinTarget.Guard) data.equippedGuardSkin = skinId;
        else data.equippedSkin = skinId;
    }
}

/// <summary>Скін зеків.</summary>
public static class ZekSkins
{
    public static event Action Changed
    {
        add => Skins.Changed += value;
        remove => Skins.Changed -= value;
    }

    public static bool IsOwned(string skinId) => Skins.IsOwned(skinId);
    public static string EquippedId => Skins.EquippedId(SkinTarget.Zek);
    public static SkinDef Equipped => Skins.Equipped(SkinTarget.Zek);

    public static Color Tint => Equipped != null ? Equipped.tint : Color.white;

    public static ZekAnimationSet Animations =>
        Equipped != null && Equipped.animations != null ? Equipped.animations : ZekAnimationSet.Default;

    public static void Equip(string skinId) => Skins.Equip(SkinTarget.Zek, skinId);
}

/// <summary>Скін охоронців.</summary>
public static class GuardSkins
{
    public static SkinDef Equipped => Skins.Equipped(SkinTarget.Guard);

    public static Color Tint => Equipped != null ? Equipped.tint : Color.white;

    /// <summary>Власний аніматор скіна або null (тоді — аніматор самого охоронця).</summary>
    public static RuntimeAnimatorController Animator => Equipped != null ? Equipped.guardAnimator : null;

    /// <summary>Картинка охоронця для вікон (перший стартовий охоронець).</summary>
    public static Sprite PreviewSprite
    {
        get
        {
            foreach (GuardDataSO guard in GameBalance.Default.starterGuards)
            {
                if (guard == null || guard.levels == null || guard.levels.Count == 0) continue;
                GuardLevelData level = guard.levels[0];
                if (level.worldSprite != null) return level.worldSprite;
                if (level.uiIcon != null) return level.uiIcon;
            }
            return null;
        }
    }
}

/// <summary>Що отримує гравець за покупку в магазині.</summary>
public static class ShopRewards
{
    private const int MaxRememberedPurchases = 100;

    /// <summary>Скільки монет дасть набір зараз: кілька годин поточного доходу, але не менше мінімуму.</summary>
    public static double CoinsFor(ShopProduct product)
    {
        if (product == null) return 0;
        double coins = IncomeRate.TotalPerSecond * product.coinsHours * 3600.0;
        return Math.Round(Math.Max(product.minCoins, coins));
    }

    public static double TotalAutomatedIncome() => IncomeRate.AutomatedPerSecond;

    /// <summary>
    /// Видає нагороду за покупку. transactionId захищає від подвійної видачі (якщо магазин доставить покупку ще раз).
    /// Повертає текст для повідомлення гравцю або null, якщо нічого не видано.
    /// </summary>
    public static string Grant(string productId, string transactionId, bool restored = false)
    {
        SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
        ShopProduct product = ShopConfig.Default.GetProduct(productId);
        if (data == null || product == null || EconomyManager.Instance == null) return null;

        if (data.processedPurchases == null) data.processedPurchases = new List<string>();
        if (!string.IsNullOrEmpty(transactionId) && data.processedPurchases.Contains(transactionId))
            return null;

        string message = null;
        switch (product.kind)
        {
            case ShopProductKind.Gems:
                EconomyManager.Instance.AddGems(product.gems);
                message = LocalizationManager.Get("toast_gems", product.gems);
                break;

            case ShopProductKind.Coins:
                double coins = CoinsFor(product);
                EconomyManager.Instance.AddMoney(coins);
                message = "+$" + NumberFormatter.Format(coins);
                break;

            case ShopProductKind.Skin:
                if (Skins.IsOwned(product.skinId)) return null;
                Skins.Unlock(product.skinId, !restored);
                SkinDef skin = ShopConfig.Default.GetSkin(product.skinId);
                message = LocalizationManager.Get("toast_skin_unlocked",
                    skin != null ? LocalizationManager.Get(skin.nameKey) : product.skinId);
                break;

            case ShopProductKind.NoAds:
            case ShopProductKind.PermanentIncome:
                if (Monetization.Owns(product.id)) return null;
                Monetization.MarkOwned(product.id);
                message = LocalizationManager.Get(product.kind == ShopProductKind.NoAds ? "toast_noads_bought" : "toast_income_forever",
                    product.incomeMultiplier.ToString("0.#"));
                break;

            case ShopProductKind.StarterPack:
                if (Monetization.Owns(product.id)) return null;
                Monetization.MarkOwned(product.id);
                // Після перевстановлення повертається лише скін; кристали й монети вже були видані
                if (!string.IsNullOrEmpty(product.skinId) && !Skins.IsOwned(product.skinId)) Skins.Unlock(product.skinId, !restored);
                if (!restored)
                {
                    if (product.gems > 0) EconomyManager.Instance.AddGems(product.gems);
                    if (product.coinsHours > 0 || product.minCoins > 0) EconomyManager.Instance.AddMoney(CoinsFor(product));
                }
                message = LocalizationManager.Get("toast_starter_bought");
                break;

            case ShopProductKind.GemCard:
                Monetization.ActivateGemCard(product);
                if (product.gems > 0) EconomyManager.Instance.AddGems(product.gems);
                message = LocalizationManager.Get("toast_gemcard_bought", product.cardDailyGems, product.cardDays);
                break;
        }

        if (!string.IsNullOrEmpty(transactionId))
        {
            data.processedPurchases.Add(transactionId);
            if (data.processedPurchases.Count > MaxRememberedPurchases) data.processedPurchases.RemoveAt(0);
        }

        if (!restored) GameAnalytics.Event("iap_purchase", ("product", productId), ("kind", product.kind.ToString()));
        SaveSystem.Instance.SaveGame();
        return message;
    }
}
