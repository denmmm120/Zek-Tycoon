using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ресурс, який добувають зеки в'язниці (дерево, камінь, вугілля, руда...).
/// Призначається в GameBalance → Prisons → Resource. Спрайти необов'язкові: поки їх немає,
/// у сцені лишається дерево, а змінюються назва ресурсу й кольори.
/// </summary>
[CreateAssetMenu(fileName = "NewResource", menuName = "Tycoon/Prison Resource")]
public class PrisonResourceSO : ScriptableObject
{
    [Tooltip("Ключ назви в базі перекладів (наприклад, res_stone). Текст має бути у формі «N штук»: «камінь», «stone»")]
    public string nameKey = "res_wood";
    [Tooltip("Ключ назви місця видобутку (лісоповал, каменоломня) — показується під назвою цеху")]
    public string siteKey = "site_wood";

    [Header("Economy")]
    [Tooltip("Додатковий множник ціни ресурсу. Основний множник доходу — у GameBalance → Prisons → Income Multiplier")]
    [Min(0.01f)] public float valueMultiplier = 1f;

    [Header("Look (optional)")]
    [Tooltip("Спрайт джерела ресурсу замість дерева (якщо порожньо — лишається дерево зі сцени)")]
    public Sprite nodeSprite;
    [Tooltip("Відтінок джерела ресурсу (білий — без змін)")]
    public Color nodeTint = Color.white;
    [Tooltip("Спрайт складу, куди зеки відносять ресурс (якщо порожньо — склад з дровами)")]
    public Sprite storageSprite;
    [Tooltip("Анімації зека для цього ресурсу: добування, хода, отримання ресурсу. " +
             "Зазвичай AnimatorOverrideController на основі Zek.controller. Порожньо — анімації з дровами")]
    public RuntimeAnimatorController zekAnimator;
    [Tooltip("Іконка ресурсу для інтерфейсу")]
    public Sprite icon;
    [Tooltip("Колір назви ресурсу в текстах")]
    public Color textColor = new Color(0.85f, 0.65f, 0.4f, 1f);

    public string DisplayName => LocalizationManager.Get(nameKey);
    public string SiteName => LocalizationManager.Get(siteKey);
    public string ColoredName => "<color=#" + ColorUtility.ToHtmlStringRGB(textColor) + ">" + DisplayName + "</color>";
}

/// <summary>Ресурс поточної в'язниці (з GameBalance). Якщо його не задано — звичайне дерево.</summary>
public static class PrisonResources
{
    private static PrisonResourceSO fallback;

    public static PrisonResourceSO Current
    {
        get
        {
            PrisonBalance balance = PrisonConfigurator.CurrentBalance ?? GameBalance.Default.GetPrison(SceneManager.GetActiveScene().name);
            if (balance != null && balance.resource != null) return balance.resource;
            if (fallback == null)
            {
                fallback = ScriptableObject.CreateInstance<PrisonResourceSO>();
                fallback.name = "Wood";
            }
            return fallback;
        }
    }

    /// <summary>Підміняє вигляд джерела ресурсу в цеху, якщо в ресурсу є свій спрайт або відтінок.</summary>
    public static void ApplyLook(ResourceNode node)
    {
        if (node == null) return;
        PrisonResourceSO resource = Current;
        SpriteRenderer renderer = node.GetComponentInChildren<SpriteRenderer>();
        if (renderer == null) return;
        if (resource.nodeSprite != null) SwapSprite(renderer, resource.nodeSprite);
        if (resource.nodeTint != Color.white) renderer.color = resource.nodeTint;
    }

    /// <summary>Підміняє склад на склад цього ресурсу (вугільний, золотий, місце для урану).</summary>
    public static void ApplyLook(ConveyorStorage storage)
    {
        if (storage == null) return;
        PrisonResourceSO resource = Current;
        if (resource.storageSprite == null) return;
        SpriteRenderer renderer = storage.GetComponentInChildren<SpriteRenderer>();
        if (renderer != null) SwapSprite(renderer, resource.storageSprite);
    }

    /// <summary>Анімації зека для ресурсу поточної в'язниці (null — стандартні, з дровами).</summary>
    public static RuntimeAnimatorController ZekAnimator => Current.zekAnimator;

    // Нова картинка може бути іншої висоти (пласка вода з золотом, менше місце для урану) —
    // ставимо її низом туди ж, де стояв низ старої, щоб вона не висіла в повітрі
    private static void SwapSprite(SpriteRenderer renderer, Sprite sprite)
    {
        if (renderer.sprite == sprite) return;
        float oldBottom = renderer.bounds.min.y;
        bool hadSprite = renderer.sprite != null;
        renderer.sprite = sprite;
        if (!hadSprite) return;
        float shift = oldBottom - renderer.bounds.min.y;
        if (Mathf.Abs(shift) > 0.001f) renderer.transform.position += new Vector3(0f, shift, 0f);
    }
}
