using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// Промокоди: кристали, монети, скіни й бусти. Кожен код гравець може використати один раз.
///  - Коди зберігаються як хеш (SHA-256): з файлів гри їх не витягнути. На ShopConfig: ⋮ → Hash promo codes.
///  - Нові коди можна видавати без оновлення гри — у balance.json (поле "promoCodes", див. RemoteBalance).
///  - Дата початку й кінця дії, мінімальний рівень гравця.
///  - Захист від перебору: після кількох невдалих спроб — пауза.
/// </summary>
public static class PromoCodes
{
    public enum Result { Ok, Empty, Invalid, AlreadyUsed, Expired, NotReady, TooManyAttempts, LevelTooLow }

    private const string Salt = "zek-promo:";
    private const int MaxFailedAttempts = 5;
    private const float LockSeconds = 60f;
    private const string LockKey = "PromoLockUntil";

    private static int failedAttempts;

    private static string Normalize(string code) =>
        string.IsNullOrWhiteSpace(code) ? string.Empty : code.Trim().ToLowerInvariant();

    /// <summary>Хеш промокоду — так код зберігається в конфігурації (той самий алгоритм використовує редакторська команда).</summary>
    public static string Hash(string code)
    {
        string normalized = Normalize(code);
        if (normalized.Length == 0) return string.Empty;
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Salt + normalized));
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) builder.Append(b.ToString("x2"));
            return builder.ToString();
        }
    }

    /// <summary>Усі коди: зі ShopConfig і з віддаленого balance.json.</summary>
    private static IEnumerable<PromoCodeDef> AllCodes()
    {
        foreach (PromoCodeDef def in ShopConfig.Default.promoCodes) if (def != null) yield return def;
        foreach (PromoCodeDef def in RemoteBalance.PromoCodes) if (def != null) yield return def;
    }

    public static PromoCodeDef Find(string code)
    {
        string normalized = Normalize(code);
        if (normalized.Length == 0) return null;
        string hash = Hash(normalized);
        foreach (PromoCodeDef def in AllCodes())
        {
            if (!string.IsNullOrEmpty(def.codeHash) && string.Equals(def.codeHash.Trim(), hash, StringComparison.OrdinalIgnoreCase)) return def;
            if (!string.IsNullOrEmpty(def.code) && Normalize(def.code) == normalized) return def; // ще не захешований
        }
        return null;
    }

    /// <summary>Скільки секунд ще чекати після серії невдалих спроб (0 — можна вводити).</summary>
    public static int LockSecondsLeft
    {
        get
        {
            // Секунди Unix зберігаємо рядком: float у PlayerPrefs не має потрібної точності
            long.TryParse(PlayerPrefs.GetString(LockKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long until);
            double left = until - (TrustedTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;
            return left > 0 ? Mathf.CeilToInt((float)left) : 0;
        }
    }

    /// <summary>Перевіряє і видає нагороду. message — текст для гравця (що отримано або чому не вийшло).</summary>
    public static Result Redeem(string code, out string message)
    {
        string normalized = Normalize(code);
        SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

        Result result = Validate(normalized, data, out PromoCodeDef def);
        if (result != Result.Ok)
        {
            if (result == Result.Invalid) RegisterFailure();
            message = result == Result.TooManyAttempts ? LocalizationManager.Get("promo_locked", LockSecondsLeft)
                : result == Result.LevelTooLow ? LocalizationManager.Get("promo_level", def != null ? def.minPlayerLevel : 1)
                : LocalizationManager.Get(MessageKey(result));
            return result;
        }

        failedAttempts = 0;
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

        BoostDef boost = string.IsNullOrEmpty(def.boostId) ? null : GameBalance.Default.GetBoost(def.boostId);
        if (boost != null)
        {
            Boosts.Grant(boost, "promo");
            rewards.Add(LocalizationManager.Get("promo_reward_boost", LocalizationManager.Get("boost_" + boost.id)));
        }

        // Запам'ятовуємо хеш, а не сам код
        string hash = Hash(normalized);
        data.redeemedPromoCodes.Add(hash);
        SaveSystem.Instance.SaveGame();
        GameAnalytics.Event("promo_redeemed", ("code", hash.Substring(0, 10)));

        var text = new StringBuilder(LocalizationManager.Get("promo_success"));
        foreach (string reward in rewards) text.Append('\n').Append(reward);
        message = text.ToString();
        return Result.Ok;
    }

    private static void RegisterFailure()
    {
        failedAttempts++;
        if (failedAttempts < MaxFailedAttempts) return;
        failedAttempts = 0;
        long until = (long)(TrustedTime.UtcNow - DateTime.UnixEpoch).TotalSeconds + (long)LockSeconds;
        PlayerPrefs.SetString(LockKey, until.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
    }

    private static Result Validate(string normalized, SaveData data, out PromoCodeDef def)
    {
        def = null;
        if (normalized.Length == 0) return Result.Empty;
        if (LockSecondsLeft > 0) return Result.TooManyAttempts;
        if (data == null || EconomyManager.Instance == null) return Result.NotReady;

        def = Find(normalized);
        if (def == null) return Result.Invalid;

        if (data.redeemedPromoCodes == null) data.redeemedPromoCodes = new List<string>();
        // Старі збереження пам'ятають сам текст коду, нові — хеш
        if (data.redeemedPromoCodes.Contains(Hash(normalized)) || data.redeemedPromoCodes.Contains(normalized))
            return Result.AlreadyUsed;

        DateTime today = TrustedTime.UtcNow.Date;
        if (TryParseDay(def.validFrom, out DateTime firstDay) && today < firstDay) return Result.Invalid; // ще не діє — не розкриваємо
        if (TryParseDay(def.validUntil, out DateTime lastDay) && today > lastDay) return Result.Expired;
        if (PlayerLevel.Level < Math.Max(1, def.minPlayerLevel)) return Result.LevelTooLow;

        return Result.Ok;
    }

    private static bool TryParseDay(string value, out DateTime day)
    {
        day = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        if (!DateTime.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime parsed)) return false;
        day = parsed.Date;
        return true;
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
