using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ======================================================================
// Промокод
// ======================================================================

public class PromoCodeWindow : MetaWindow
{
    private TMP_InputField input;
    private TextMeshProUGUI result;

    public override string TitleKey => "title_promo";
    public override bool CloseOnOutsideTap => false; // відкривається з налаштувань — закривається так само, хрестиком
    public override bool RequiresPrison => false;

    public override void Build(RectTransform content)
    {
        TextMeshProUGUI hint = Paragraph(content, L("promo_hint"), 32f, UIFactory.TextMuted);
        hint.alignment = TextAlignmentOptions.Center;

        input = UIFactory.InputField(content, L("promo_placeholder"));
        input.onSubmit.AddListener(_ => OnRedeem());

        Button redeem = UIFactory.Button(content, L("promo_redeem"), UIFactory.Green, OnRedeem, 38f);
        UIFactory.Size(redeem, -1, 120f);

        result = Paragraph(content, string.Empty, 32f, UIFactory.Text);
        result.alignment = TextAlignmentOptions.Center;

        Button back = UIFactory.Button(content, L("ui_back"), UIFactory.Gray, () => MetaUI.Open(new SettingsWindow()), 32f);
        UIFactory.Size(back, -1, 100f);
    }

    private void OnRedeem()
    {
        if (input == null) return;

        PromoCodes.Result outcome = PromoCodes.Redeem(input.text, out string message);
        bool ok = outcome == PromoCodes.Result.Ok;

        result.text = message;
        result.color = ok ? UIFactory.Green : UIFactory.Red;
        if (ok)
        {
            input.text = string.Empty;
            Feedback.Purchase(result.transform);
            MetaUI.Toast(message.Replace('\n', ' '));
        }
        else
        {
            Feedback.Tap(result.transform);
        }
    }
}

// ======================================================================
// Гардероб: скіни зеків і охоронців
// ======================================================================

public class WardrobeWindow : MetaWindow
{
    private static SkinTarget lastTab = SkinTarget.Zek;
    private readonly SkinTarget tab;

    public WardrobeWindow() : this(lastTab) { }

    public WardrobeWindow(SkinTarget tab)
    {
        this.tab = tab;
        lastTab = tab;
    }

    public override string TitleKey => "title_wardrobe";
    public override bool RequiresPrison => false;

    private static readonly Color SkinColor = new Color(0.65f, 0.35f, 0.9f);

    public override void Build(RectTransform content)
    {
        RectTransform tabs = UIFactory.HRow(content, 14f, new RectOffset(), TextAnchor.MiddleCenter);
        tabs.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        UIFactory.Size(tabs, -1, 110f);
        AddTab(tabs, SkinTarget.Zek, "wardrobe_tab_zeks");
        AddTab(tabs, SkinTarget.Guard, "wardrobe_tab_guards");

        AddDefaultRow(content);

        bool any = false;
        foreach (SkinDef skin in ShopConfig.Default.skins)
        {
            if (skin == null || skin.target != tab) continue;
            AddSkinRow(content, skin);
            any = true;
        }

        if (!any) Paragraph(content, L("wardrobe_empty"), 30f).alignment = TextAlignmentOptions.Center;

        Paragraph(content, L(BuildFlavor.ShopEnabled ? "wardrobe_hint" : "wardrobe_hint_promo"), 26f).alignment = TextAlignmentOptions.Center;
    }

    private void AddTab(RectTransform row, SkinTarget target, string labelKey)
    {
        bool selected = target == tab;
        Button button = UIFactory.Button(row, L(labelKey), selected ? SkinColor : UIFactory.PanelLight, () =>
        {
            if (target == tab) return;
            Feedback.Tap(null);
            MetaUI.Open(new WardrobeWindow(target));
        }, 34f);
        UIFactory.Size(button, -1, -1, 1f);
    }

    private void AddDefaultRow(RectTransform content)
    {
        bool equipped = Skins.Equipped(tab) == null;
        RectTransform row = SkinCard(content, tab, "Skin_default", Color.white, L("skin_default"), UIFactory.Gray);
        AddEquipButton(row, null, equipped);
    }

    private void AddSkinRow(RectTransform content, SkinDef skin)
    {
        bool owned = Skins.IsOwned(skin.id);
        RectTransform row = SkinCard(content, tab, "Skin_" + skin.id, skin.tint, L(skin.nameKey), owned ? SkinColor : UIFactory.Gray);

        if (owned)
        {
            AddEquipButton(row, skin.id, Skins.EquippedId(tab) == skin.id);
            return;
        }

        if (BuildFlavor.ShopEnabled && ShopConfig.Default.GetSkinProduct(skin.id) != null)
        {
            Button shop = UIFactory.Button(row, L("wardrobe_to_shop"), UIFactory.Gold, () =>
            {
                Feedback.Tap(null);
                MetaUI.Open(new ShopWindow());
            }, 30f);
            UIFactory.Size(shop, 230f, 110f);
        }
        else
        {
            TextMeshProUGUI locked = UIFactory.Label(row, L("wardrobe_locked"), 28f, UIFactory.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Size(locked, 230f, 110f);
        }
    }

    private void AddEquipButton(RectTransform row, string skinId, bool equipped)
    {
        Button button = UIFactory.Button(row, equipped ? L("shop_equipped") : L("shop_equip"),
            equipped ? UIFactory.Gray : UIFactory.Green, () =>
            {
                Skins.Equip(tab, skinId);
                Feedback.Tap(null);
                MetaUI.Rebuild();
            }, 30f);
        button.interactable = !equipped;
        UIFactory.Size(button, 230f, 110f);
    }

    /// <summary>Картка скіна: рамка, картинка зека чи охоронця з відтінком скіна і назва. Повертає рядок для кнопки.</summary>
    public static RectTransform SkinCard(RectTransform content, SkinTarget target, string name, Color tint, string title, Color frameColor)
    {
        Image frame = UIFactory.Box(content, frameColor, name);
        UIFactory.Size(frame, -1, 200f);
        Image inner = UIFactory.Box(frame.transform, UIFactory.PanelLight, "Inner");
        UIFactory.Stretch(inner.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));

        RectTransform row = UIFactory.HRow(inner.transform, 18f, new RectOffset(18, 18, 12, 12));
        UIFactory.Fill(row);
        Image icon = UIFactory.Icon(row, PreviewSprite(target), 150f);
        icon.color = tint;

        TextMeshProUGUI label = UIFactory.Label(row, title, 38f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(label, -1, -1, 1f);
        return row;
    }

    public static Sprite PreviewSprite(SkinTarget target)
    {
        if (target == SkinTarget.Guard) return GuardSkins.PreviewSprite;
        ZekAnimationSet set = ZekAnimationSet.Default;
        return set != null ? set.icon : null;
    }
}
