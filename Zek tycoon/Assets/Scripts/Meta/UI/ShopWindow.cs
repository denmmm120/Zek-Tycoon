using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Магазин за справжні гроші: кристали, монети і скіни зеків.</summary>
public class ShopWindow : MetaWindow
{
    private readonly List<(ShopProduct product, Button button)> priceButtons = new List<(ShopProduct, Button)>();
    private readonly List<(ShopProduct product, TextMeshProUGUI label)> coinLabels = new List<(ShopProduct, TextMeshProUGUI)>();
    private bool busy;

    public override string TitleKey => "title_shop";
    public override bool RequiresPrison => false;

    public override void Build(RectTransform content)
    {
        priceButtons.Clear();
        coinLabels.Clear();

        ShopConfig config = ShopConfig.Default;
        BuildOffers(content, config);

        Section(content, L("shop_section_gems"), UIFactory.Blue);
        foreach (ShopProduct product in config.products)
            if (product != null && product.kind == ShopProductKind.Gems)
                AddCurrencyRow(content, product, UIFactory.GemIcon, "+" + product.gems, L("shop_gems_desc"));

        Section(content, L("shop_section_coins"), UIFactory.Gold);
        foreach (ShopProduct product in config.products)
        {
            if (product == null || product.kind != ShopProductKind.Coins) continue;
            TextMeshProUGUI amount = AddCurrencyRow(content, product, UIFactory.CoinIcon, string.Empty,
                L("shop_coins_desc", product.coinsHours.ToString("0.#")));
            coinLabels.Add((product, amount));
        }

        Section(content, L("shop_section_skins"), new Color(0.65f, 0.35f, 0.9f));
        Paragraph(content, L("shop_skins_hint"), 28f);
        Button wardrobe = UIFactory.Button(content, L("shop_open_wardrobe"), new Color(0.65f, 0.35f, 0.9f), () =>
        {
            Feedback.Tap(null);
            MetaUI.Open(new CharactersWindow(CharactersWindow.Section.Zeks));
        }, 32f);
        UIFactory.Size(wardrobe, -1, 100f);
        foreach (ShopProduct product in config.products)
            if (product != null && product.kind == ShopProductKind.Skin)
                AddSkinRow(content, product, config.GetSkin(product.skinId));

        Button restore = UIFactory.Button(content, L("shop_restore"), UIFactory.Gray, Store.RestorePurchases, 30f);
        UIFactory.Size(restore, -1, 100f);
    }

    // ---------- Спецпропозиції ----------

    private static readonly Color OfferColor = new Color(0.95f, 0.45f, 0.2f);
    private TextMeshProUGUI starterTimer;
    private TextMeshProUGUI gemCardStatus;

    private void BuildOffers(RectTransform content, ShopConfig config)
    {
        starterTimer = null;
        gemCardStatus = null;

        var offers = new List<ShopProduct>();
        foreach (ShopProduct product in config.products)
        {
            if (product == null || string.IsNullOrEmpty(product.id)) continue;
            if (product.kind == ShopProductKind.StarterPack && !Monetization.StarterOfferAvailable) continue;
            if (product.kind == ShopProductKind.StarterPack || product.kind == ShopProductKind.NoAds ||
                product.kind == ShopProductKind.PermanentIncome || product.kind == ShopProductKind.GemCard)
                offers.Add(product);
        }
        if (offers.Count == 0) return;

        Section(content, L("shop_section_offers"), OfferColor);
        foreach (ShopProduct product in offers) AddOfferRow(content, product);
    }

    private void AddOfferRow(RectTransform content, ShopProduct product)
    {
        bool starter = product.kind == ShopProductKind.StarterPack;
        Image frame = UIFactory.Box(content, starter ? UIFactory.Gold : OfferColor, "Offer_" + product.id);
        UIFactory.Size(frame, -1, starter ? 230f : 190f);
        Image inner = UIFactory.Box(frame.transform, UIFactory.PanelLight, "Inner");
        UIFactory.Stretch(inner.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));

        RectTransform row = UIFactory.HRow(inner.transform, 16f, new RectOffset(22, 22, 12, 12));
        UIFactory.Fill(row);
        UIFactory.Icon(row, product.kind == ShopProductKind.PermanentIncome ? UIFactory.CoinIcon : UIFactory.GemIcon, 100f);

        RectTransform info = UIFactory.VList(row, 4f, new RectOffset());
        info.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        UIFactory.Size(info, -1, -1, 1f);

        TextMeshProUGUI title = UIFactory.Label(info, OfferTitle(product), 38f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(title, -1, 54f);
        TextMeshProUGUI desc = UIFactory.Label(info, OfferDescription(product), 25f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(desc, -1, starter ? 100f : 76f);
        if (starter) starterTimer = desc;
        if (product.kind == ShopProductKind.GemCard) gemCardStatus = desc;

        bool owned = product.IsPermanent && Monetization.Owns(product.id);
        if (owned)
        {
            Button ownedButton = UIFactory.Button(row, L("ui_owned"), UIFactory.Gray, null, 30f);
            ownedButton.interactable = false;
            UIFactory.Size(ownedButton, 230f, 110f);
        }
        else
        {
            AddPriceButton(row, product);
        }
    }

    public static string OfferTitle(ShopProduct product)
    {
        switch (product.kind)
        {
            case ShopProductKind.StarterPack: return L("offer_starter_title");
            case ShopProductKind.NoAds: return L("offer_noads_title");
            case ShopProductKind.PermanentIncome: return L("offer_income_title", product.incomeMultiplier.ToString("0.#"));
            case ShopProductKind.GemCard: return L("gemcard_title");
            default: return product.id;
        }
    }

    public static string OfferDescription(ShopProduct product)
    {
        switch (product.kind)
        {
            case ShopProductKind.StarterPack:
                string old = string.IsNullOrEmpty(product.oldPrice) ? string.Empty : "  <s><color=#9A8F80>" + product.oldPrice + "</color></s>";
                return L("offer_starter_desc", product.gems, product.coinsHours.ToString("0.#"),
                           SkinName(product.skinId)) + old;
            case ShopProductKind.NoAds: return L("offer_noads_desc");
            case ShopProductKind.PermanentIncome: return L("offer_income_desc", product.incomeMultiplier.ToString("0.#"));
            case ShopProductKind.GemCard:
                return Monetization.GemCardActive
                    ? L("gemcard_days_left", Monetization.GemCardDaysLeft)
                    : L("gemcard_desc", product.gems, product.cardDailyGems, product.cardDays);
            default: return string.Empty;
        }
    }

    private static string SkinName(string skinId)
    {
        SkinDef skin = ShopConfig.Default.GetSkin(skinId);
        return skin != null ? L(skin.nameKey) : string.Empty;
    }

    private static void Section(RectTransform content, string title, Color color)
    {
        TextMeshProUGUI header = UIFactory.Label(content, title, 42f, color, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(header, -1, 70f);
    }

    // Рядок набору кристалів або монет. Повертає підпис із кількістю (для монет він оновлюється)
    private TextMeshProUGUI AddCurrencyRow(RectTransform content, ShopProduct product, Sprite icon, string amount, string description)
    {
        Image card = UIFactory.Box(content, UIFactory.PanelLight, "Product_" + product.id);
        UIFactory.Size(card, -1, 170f);

        RectTransform row = UIFactory.HRow(card.transform, 18f, new RectOffset(22, 22, 14, 14));
        UIFactory.Fill(row);
        UIFactory.Icon(row, icon, 110f);

        RectTransform info = UIFactory.VList(row, 4f, new RectOffset());
        info.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        UIFactory.Size(info, -1, -1, 1f);

        TextMeshProUGUI title = UIFactory.Label(info, amount, 44f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(title, -1, 60f);
        string badge = string.IsNullOrEmpty(product.badgeKey) ? string.Empty
            : "  <color=#FFD95A>" + L(product.badgeKey) + "</color>";
        TextMeshProUGUI desc = UIFactory.Label(info, description + badge, 26f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(desc, -1, 44f);

        AddPriceButton(row, product);
        return title;
    }

    private void AddSkinRow(RectTransform content, ShopProduct product, SkinDef skin)
    {
        if (skin == null) return;

        string title = L(skin.nameKey) + "\n<size=70%><color=#C7B89E>"
            + L(skin.target == SkinTarget.Guard ? "wardrobe_tab_guards" : "wardrobe_tab_zeks") + "</color></size>";
        RectTransform row = WardrobeWindow.SkinCard(content, skin.target, "Skin_" + skin.id, skin.tint, title,
            new Color(0.65f, 0.35f, 0.9f), skin.preview);
        if (Skins.IsOwned(skin.id))
        {
            bool equipped = Skins.EquippedId(skin.target) == skin.id;
            Button button = UIFactory.Button(row, equipped ? L("shop_equipped") : L("shop_equip"),
                equipped ? UIFactory.Gray : UIFactory.Green, () => OnEquip(skin.target, skin.id), 30f);
            button.interactable = !equipped;
            UIFactory.Size(button, 230f, 110f);
        }
        else
        {
            AddPriceButton(row, product);
        }
    }

    private void AddPriceButton(RectTransform row, ShopProduct product)
    {
        Button button = UIFactory.Button(row, Store.GetPrice(product), UIFactory.Green, () => OnBuy(product), 34f);
        UIFactory.Size(button, 230f, 110f);
        priceButtons.Add((product, button));
    }

    private void OnBuy(ShopProduct product)
    {
        if (busy) return;
        busy = true;
        Feedback.Tap(null);
        Store.Buy(product, success =>
        {
            busy = false;
            if (success) Feedback.Purchase(null);
            MetaUI.Rebuild();
        });
    }

    private void OnEquip(SkinTarget target, string skinId)
    {
        Skins.Equip(target, skinId);
        Feedback.Tap(null);
        MetaUI.Rebuild();
    }

    public override void Refresh()
    {
        foreach (var (product, button) in priceButtons)
        {
            if (button == null) continue;
            UIFactory.SetButtonText(button, Store.GetPrice(product));
            button.interactable = !busy;
        }

        foreach (var (product, label) in coinLabels)
            if (label != null) label.text = "+$" + NumberFormatter.Format(ShopRewards.CoinsFor(product));

        ShopProduct starter = Monetization.StarterProduct;
        if (starterTimer != null && starter != null)
            starterTimer.text = OfferDescription(starter) + "\n<color=#FFB35A>" +
                                L("offer_ends_in", UIFactory.FormatTime(Monetization.StarterOfferTimeLeft)) + "</color>";
        ShopProduct card = Monetization.GemCardProduct;
        if (gemCardStatus != null && card != null) gemCardStatus.text = OfferDescription(card);
    }
}
