using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Промокоди зі ShopConfig: дають кристали, монети і скіни. Кожен код гравець може використати один раз.
/// </summary>
public static class PromoCodes
{
    public enum Result { Ok, Empty, Invalid, AlreadyUsed, Expired, NotReady }

    private static string Normalize(string code) =>
        string.IsNullOrWhiteSpace(code) ? string.Empty : code.Trim().ToLowerInvariant();

    public static PromoCodeDef Find(string code)
    {
        string normalized = Normalize(code);
        if (normalized.Length == 0) return null;
        foreach (PromoCodeDef def in ShopConfig.Default.promoCodes)
            if (def != null && Normalize(def.code) == normalized) return def;
        return null;
    }

    /// <summary>Перевіряє і видає нагороду. message — текст для гравця (що отримано або чому не вийшло).</summary>
    public static Result Redeem(string code, out string message)
    {
        string normalized = Normalize(code);
        SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

        Result result = Validate(normalized, data, out PromoCodeDef def);
        if (result != Result.Ok)
        {
            message = LocalizationManager.Get(MessageKey(result));
            return result;
        }

        var rewards = new List<string>();

        if (def.gems > 0)
        {
            EconomyManager.Instance.AddGems(def.gems);
            rewards.Add(LocalizationManager.Get("toast_gems", def.gems));
        }

        double coins = Math.Max(0, def.coins);
        if (def.coinsHours > 0f)
            coins += ShopRewards.CoinsFor(new ShopProduct { coinsHours = def.coinsHours, minCoins = 0 });
        coins = Math.Round(coins);
        if (coins > 0)
        {
            EconomyManager.Instance.AddMoney(coins);
            rewards.Add("+$" + NumberFormatter.Format(coins));
        }

        if (def.skinIds != null)
        {
            foreach (string skinId in def.skinIds)
            {
                SkinDef skin = ShopConfig.Default.GetSkin(skinId);
                if (skin == null || Skins.IsOwned(skinId)) continue;
                Skins.Unlock(skinId, true);
                rewards.Add(LocalizationManager.Get("toast_skin_unlocked", LocalizationManager.Get(skin.nameKey)));
            }
        }

        data.redeemedPromoCodes.Add(normalized);
        SaveSystem.Instance.SaveGame();
        GameAnalytics.Event("promo_redeemed", ("code", normalized));

        var text = new StringBuilder(LocalizationManager.Get("promo_success"));
        foreach (string reward in rewards) text.Append('\n').Append(reward);
        message = text.ToString();
        return Result.Ok;
    }

    private static Result Validate(string normalized, SaveData data, out PromoCodeDef def)
    {
        def = null;
        if (normalized.Length == 0) return Result.Empty;
        if (data == null || EconomyManager.Instance == null) return Result.NotReady;

        def = Find(normalized);
        if (def == null) return Result.Invalid;

        if (data.redeemedPromoCodes == null) data.redeemedPromoCodes = new List<string>();
        if (data.redeemedPromoCodes.Contains(normalized)) return Result.AlreadyUsed;

        if (!string.IsNullOrWhiteSpace(def.validUntil))
        {
            if (DateTime.TryParseExact(def.validUntil.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime lastDay)
                && TrustedTime.UtcNow.Date > lastDay.Date)
                return Result.Expired;
        }

        return Result.Ok;
    }

    private static string MessageKey(Result result)
    {
        switch (result)
        {
            case Result.Empty: return "promo_empty";
            case Result.AlreadyUsed: return "promo_used";
            case Result.Expired: return "promo_expired";
            case Result.NotReady: return "promo_not_ready";
            default: return "promo_invalid";
        }
    }
}
