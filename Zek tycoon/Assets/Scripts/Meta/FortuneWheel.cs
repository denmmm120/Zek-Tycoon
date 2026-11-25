using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Колесо фортуни: раз на добу безкоштовно, далі — за кристали. Сектори й шанси — GameBalance → Fortune Wheel.
/// Шанси кожного сектора показуються гравцю у вікні (вимога Google Play для випадкових нагород за внутрішню валюту).
/// </summary>
public static class FortuneWheel
{
    public static event Action Changed;

    private static GameBalance Balance => GameBalance.Default;
    private static SaveData Data => SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;

    public static WheelPrizeDef[] Prizes => Balance.wheelPrizes ?? Array.Empty<WheelPrizeDef>();

    /// <summary>Чи досяг гравець рівня колеса (є сектори і рівень достатній).</summary>
    public static bool LevelReached =>
        Prizes.Length > 1 && Data != null && PlayerLevel.Level >= Math.Max(1, Balance.wheelMinPlayerLevel);

    /// <summary>Чи показувати колесо: рівень досягнуто і туторіал уже познайомив з ним гравця.</summary>
    public static bool IsAvailable => LevelReached && TutorialManager.IsUnlocked(TutorialManager.UnlockWheel);

    public static int SpinCost => Math.Max(0, Balance.wheelSpinGems);

    /// <summary>Скільки ще чекати безкоштовного обертання (Zero — вже можна).</summary>
    public static TimeSpan FreeSpinIn
    {
        get
        {
            SaveData data = Data;
            if (data == null || data.wheelLastFreeTicks <= 0) return TimeSpan.Zero;
            DateTime next = new DateTime(data.wheelLastFreeTicks, DateTimeKind.Utc).AddHours(Math.Max(0.1f, Balance.wheelFreeSpinHours));
            TimeSpan left = next - TrustedTime.UtcNow;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public static bool HasFreeSpin => Data != null && FreeSpinIn <= TimeSpan.Zero;

    /// <summary>Шанс сектора у відсотках (для таблиці шансів).</summary>
    public static float ChancePercent(int index)
    {
        float total = 0f;
        foreach (WheelPrizeDef prize in Prizes) if (prize != null) total += Mathf.Max(0f, prize.weight);
        WheelPrizeDef def = index >= 0 && index < Prizes.Length ? Prizes[index] : null;
        return total > 0f && def != null ? Mathf.Max(0f, def.weight) / total * 100f : 0f;
    }

    /// <summary>
    /// Списує плату (або безкоштовне обертання) і вибирає сектор. Нагороду видає Claim — після анімації.
    /// Повертає -1, якщо крутити не можна (немає кристалів / безкоштовного обертання).
    /// </summary>
    public static int Spin(bool free)
    {
        SaveData data = Data;
        if (data == null || Prizes.Length == 0 || EconomyManager.Instance == null) return -1;

        if (free)
        {
            if (!HasFreeSpin) return -1;
            data.wheelLastFreeTicks = TrustedTime.UtcNow.Ticks;
        }
        else if (!EconomyManager.Instance.TrySpendGems(SpinCost))
        {
            return -1;
        }

        int index = PickIndex();
        data.wheelSpins++;
        data.wheelPendingPrize = index; // якщо гру закриють під час анімації — виграш видасться при наступному запуску
        SaveSystem.Instance.SaveGame();
        GameAnalytics.Event("wheel_spin", ("prize", Prizes[index].id ?? index.ToString()), ("paid", !free));
        Changed?.Invoke();
        return index;
    }

    private static int PickIndex()
    {
        float total = 0f;
        foreach (WheelPrizeDef prize in Prizes) if (prize != null) total += Mathf.Max(0f, prize.weight);
        float roll = UnityEngine.Random.value * total;
        for (int i = 0; i < Prizes.Length; i++)
        {
            if (Prizes[i] == null) continue;
            roll -= Mathf.Max(0f, Prizes[i].weight);
            if (roll <= 0f) return i;
        }
        return Prizes.Length - 1;
    }

    /// <summary>Видає виграш, що лишився невиданим (гру закрили під час обертання). Повертає текст або null.</summary>
    public static string ClaimPending()
    {
        SaveData data = Data;
        if (data == null || data.wheelPendingPrize < 0 || EconomyManager.Instance == null) return null;
        return Claim(data.wheelPendingPrize);
    }

    /// <summary>Видає нагороду сектора і повертає текст для гравця.</summary>
    public static string Claim(int index)
    {
        SaveData data = Data;
        if (data == null || data.wheelPendingPrize != index || EconomyManager.Instance == null) return string.Empty; // уже видано / ще рано
        data.wheelPendingPrize = -1;

        WheelPrizeDef prize = index >= 0 && index < Prizes.Length ? Prizes[index] : null;
        if (prize == null) return string.Empty;

        string text;
        switch (prize.type)
        {
            case WheelPrizeType.Coins:
                double coins = CoinsFor(prize);
                EconomyManager.Instance.AddMoney(coins);
                text = "+$" + NumberFormatter.Format(coins);
                break;

            case WheelPrizeType.Gems:
                int gems = Mathf.Max(1, Mathf.RoundToInt(prize.amount));
                EconomyManager.Instance.AddGems(gems);
                text = LocalizationManager.Get("toast_gems", gems);
                break;

            case WheelPrizeType.Boost:
                BoostDef boost = Balance.GetBoost(prize.boostId);
                if (boost == null) { text = string.Empty; break; }
                Boosts.Grant(boost, "wheel");
                text = LocalizationManager.Get("promo_reward_boost", LocalizationManager.Get("boost_" + boost.id));
                break;

            case WheelPrizeType.Skin:
                SkinDef skin = RandomMissingSkin();
                if (skin != null)
                {
                    Skins.Unlock(skin.id, true);
                    text = LocalizationManager.Get("toast_skin_unlocked", LocalizationManager.Get(skin.nameKey));
                }
                else
                {
                    EconomyManager.Instance.AddGems(Mathf.Max(1, prize.fallbackGems));
                    text = LocalizationManager.Get("toast_gems", Mathf.Max(1, prize.fallbackGems));
                }
                break;

            default: // Xp
                double xp = Math.Max(1, Math.Round(PlayerLevel.XpForNextLevel * Math.Max(0f, prize.amount)));
                PlayerLevel.AddXp(xp);
                text = "+" + NumberFormatter.Format(xp) + " " + LocalizationManager.Get("xp_short");
                break;
        }

        SaveSystem.Instance?.SaveGame();
        Changed?.Invoke();
        return text;
    }

    /// <summary>
    /// Сума грошей за сектор: amount (наприклад, $500) на старті, а далі росте пропорційно доходу за секунду —
    /// amount × (дохід / wheelCoinsBaseIncome), але не менше amount.
    /// </summary>
    public static double CoinsFor(WheelPrizeDef prize)
    {
        double baseCoins = Math.Max(0f, prize.amount);
        double baseIncome = Math.Max(0.01, Balance.wheelCoinsBaseIncome);
        double scale = Math.Max(1.0, IncomeRate.TotalPerSecond / baseIncome);
        return Math.Round(baseCoins * scale);
    }

    private static SkinDef RandomMissingSkin()
    {
        var missing = new List<SkinDef>();
        foreach (SkinDef skin in ShopConfig.Default.skins)
            if (skin != null && !Skins.IsOwned(skin.id)) missing.Add(skin);
        return missing.Count > 0 ? missing[UnityEngine.Random.Range(0, missing.Count)] : null;
    }

    // ---------- Картинка колеса ----------

    private static Sprite wheelSprite;

    /// <summary>Колесо з кольорових секторів (малюється в пам'яті з кольорів секторів у GameBalance).</summary>
    public static Sprite WheelSprite
    {
        get
        {
            if (wheelSprite == null) wheelSprite = CreateWheelSprite(256);
            return wheelSprite;
        }
    }

    /// <summary>Сектори рахуються проти годинникової стрілки від верху: так само їх розставляє вікно.</summary>
    public static Sprite CreateWheelSprite(int size)
    {
        WheelPrizeDef[] prizes = Prizes;
        int count = Math.Max(1, prizes.Length);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var pixels = new Color32[size * size];

        float radius = size * 0.5f;
        float rim = radius * 0.08f;
        float hub = radius * 0.16f;
        float step = 360f / count;
        Color rimColor = new Color(0.95f, 0.72f, 0.2f);
        Color lineColor = new Color(0.25f, 0.17f, 0.1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance); // згладжений край

                Color color;
                if (distance > radius - rim) color = rimColor;
                else if (distance < hub) color = distance > hub - 2f ? lineColor : rimColor;
                else
                {
                    float angle = Mathf.Atan2(-dx, dy) * Mathf.Rad2Deg; // від верху проти годинникової
                    if (angle < 0f) angle += 360f;
                    int sector = Mathf.Min(count - 1, (int)(angle / step));
                    WheelPrizeDef prize = sector < prizes.Length ? prizes[sector] : null;
                    color = prize != null ? prize.color : Color.gray;
                    if (sector % 2 == 1) color = Color.Lerp(color, Color.black, 0.12f);

                    // Тонкі лінії між секторами
                    float edge = Mathf.Min(angle % step, step - angle % step) * Mathf.Deg2Rad * distance;
                    if (edge < 1.5f) color = lineColor;
                }

                color.a = alpha;
                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
