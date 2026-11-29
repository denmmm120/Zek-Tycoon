using System;
using UnityEngine;

/// <summary>Нові види дописуються лише в кінець: ShopConfig зберігає номер виду.</summary>
public enum ShopProductKind
{
    Gems,
    Coins,
    Skin,
    /// <summary>Назавжди: реклама за винагороду не показується, нагорода видається одразу.</summary>
    NoAds,
    /// <summary>Разовий набір за знижкою (кристали + монети + скін), діє обмежений час.</summary>
    StarterPack,
    /// <summary>Назавжди: множник усього доходу.</summary>
    PermanentIncome,
    /// <summary>Картка кристалів: кристали одразу та щодня протягом кількох днів.</summary>
    GemCard
}

[Serializable]
public class ShopProduct
{
    [Tooltip("ID товару — такий самий, як у Google Play Console (Монетизація → Товари в застосунку)")]
    public string id;
    public ShopProductKind kind;
    [Tooltip("Gems: скільки кристалів дає покупка")]
    public int gems;
    [Tooltip("Coins: скільки годин поточного доходу дає покупка")]
    public float coinsHours = 2f;
    [Tooltip("Coins: мінімальна сума, якщо дохід ще маленький")]
    public double minCoins = 5000;
    [Tooltip("Skin: ID скіна зі списку Skins нижче")]
    public string skinId;
    [Tooltip("Ціна, яку видно, поки магазин Google Play ще не відповів (наприклад, у редакторі)")]
    public string fallbackPrice = "$0.99";
    [Tooltip("Необов'язкова позначка: ключ перекладу, наприклад shop_badge_popular")]
    public string badgeKey;

    [Header("Special offers")]
    [Tooltip("PermanentIncome: множник доходу назавжди (2 = x2)")]
    public float incomeMultiplier = 2f;
    [Tooltip("GemCard: скільки днів діє картка")]
    public int cardDays = 30;
    [Tooltip("GemCard: скільки кристалів можна забирати щодня")]
    public int cardDailyGems = 20;
    [Tooltip("StarterPack: скільки годин діє пропозиція після того, як гравець пройшов туторіал")]
    public float offerHours = 48f;
    [Tooltip("Закреслена «стара» ціна для показу знижки (необов'язково)")]
    public string oldPrice;

    /// <summary>Купується один раз і лишається назавжди (магазин відновлює такі покупки).</summary>
    public bool IsPermanent =>
        kind == ShopProductKind.Skin || kind == ShopProductKind.NoAds ||
        kind == ShopProductKind.PermanentIncome || kind == ShopProductKind.StarterPack;
}

public enum SkinTarget { Zek, Guard }

[Serializable]
public class SkinDef
{
    public string id;
    [Tooltip("Для кого скін: зеки чи охоронці")]
    public SkinTarget target;
    [Tooltip("Ключ перекладу назви скіна")]
    public string nameKey;
    [Tooltip("Відтінок спрайтів")]
    public Color tint = Color.white;
    [Tooltip("Zek: необов'язково — власні кадри анімації зека")]
    public ZekAnimationSet animations;
    [Tooltip("Guard: необов'язково — власний аніматор для всіх охоронців")]
    public RuntimeAnimatorController guardAnimator;
    [Tooltip("Картинка скіна у вікнах (гардероб, магазин). Порожньо — звичайний зек / охоронець з відтінком скіна")]
    public Sprite preview;
}

[Serializable]
public class PromoCodeDef
{
    [Tooltip("Текст промокоду. ⚠ Перед збіркою натисніть ⋮ → Hash promo codes на ShopConfig: текст заміниться на хеш, " +
             "і код неможливо буде витягнути з файлів гри. Регістр і пробіли по краях не важливі")]
    public string code;
    [Tooltip("Хеш коду (заповнюється командою Hash promo codes). Сам текст коду в гру не потрапляє")]
    public string codeHash;
    [Tooltip("Для себе: що це за код (наприклад, «стрім 12.12»). Сам код сюди не пишіть")]
    public string note;
    public int gems;
    [Tooltip("Фіксована кількість монет")]
    public double coins;
    [Tooltip("Додатково: скільки годин поточного доходу дати монетами")]
    public float coinsHours;
    [Tooltip("ID скінів зі списку Skins")]
    public string[] skinIds = Array.Empty<string>();
    [Tooltip("ID бусту з GameBalance → Boosts, який увімкнеться безкоштовно (наприклад, income_x2)")]
    public string boostId;
    [Tooltip("Перший день дії у форматі 2026-12-01 (порожньо — одразу)")]
    public string validFrom;
    [Tooltip("Останній день дії у форматі 2026-12-31 (порожньо — без обмеження)")]
    public string validUntil;
    [Tooltip("З якого рівня гравця код працює")]
    [Min(1)] public int minPlayerLevel = 1;
}

/// <summary>
/// Магазин за справжні гроші: набори кристалів, монет і скіни зеків.
/// Файл лежить у Assets/Resources/ShopConfig.asset. ID товарів мають збігатися з Google Play Console.
/// </summary>
[CreateAssetMenu(fileName = "ShopConfig", menuName = "Tycoon/Shop Config")]
public class ShopConfig : ScriptableObject
{
    private const string RESOURCE = "ShopConfig";

    public ShopProduct[] products = Array.Empty<ShopProduct>();
    public SkinDef[] skins = Array.Empty<SkinDef>();
    [Tooltip("Промокоди: кожен гравець може використати код один раз")]
    public PromoCodeDef[] promoCodes = Array.Empty<PromoCodeDef>();

    private static ShopConfig cached;

    public static ShopConfig Default
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<ShopConfig>(RESOURCE);
                if (cached == null) cached = CreateInstance<ShopConfig>();
            }
            return cached;
        }
    }

    public ShopProduct GetProduct(string id)
    {
        foreach (var product in products)
            if (product != null && product.id == id) return product;
        return null;
    }

    /// <summary>Перший товар цього виду (наприклад, картка кристалів) або null.</summary>
    public ShopProduct GetFirst(ShopProductKind kind)
    {
        foreach (var product in products)
            if (product != null && product.kind == kind && !string.IsNullOrEmpty(product.id)) return product;
        return null;
    }

    /// <summary>Товар магазину, що продає цей скін (або null, якщо скін можна отримати лише промокодом).</summary>
    public ShopProduct GetSkinProduct(string skinId)
    {
        foreach (var product in products)
            if (product != null && product.kind == ShopProductKind.Skin && product.skinId == skinId) return product;
        return null;
    }

    public SkinDef GetSkin(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var skin in skins)
            if (skin != null && skin.id == id) return skin;
        return null;
    }
}
