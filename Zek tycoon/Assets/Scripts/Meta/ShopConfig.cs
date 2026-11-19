using System;
using UnityEngine;

public enum ShopProductKind { Gems, Coins, Skin }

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
}

[Serializable]
public class PromoCodeDef
{
    [Tooltip("Текст промокоду. Регістр і пробіли по краях не важливі")]
    public string code;
    public int gems;
    [Tooltip("Фіксована кількість монет")]
    public double coins;
    [Tooltip("Додатково: скільки годин поточного доходу дати монетами")]
    public float coinsHours;
    [Tooltip("ID скінів зі списку Skins")]
    public string[] skinIds = Array.Empty<string>();
    [Tooltip("Останній день дії у форматі 2026-12-31 (порожньо — без обмеження)")]
    public string validUntil;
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
