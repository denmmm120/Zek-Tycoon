using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Магазин престижу: постійні покращення за знаки престижу.</summary>
public class PrestigeShopWindow : MetaWindow
{
    private static readonly Color Purple = new Color(0.6f, 0.35f, 0.85f);

    private class Row
    {
        public PrestigeUpgradeDef def;
        public TextMeshProUGUI level;
        public TextMeshProUGUI value;
        public Button buy;
    }

    private readonly List<Row> rows = new List<Row>();
    private TextMeshProUGUI balance;

    public override string TitleKey => "title_prestige_shop";

    public override void Build(RectTransform content)
    {
        rows.Clear();
        Paragraph(content, L("pshop_hint"), 30f);

        Image box = UIFactory.Box(content, Purple, "Tokens");
        UIFactory.Size(box, -1, 110f);
        balance = UIFactory.Label(box.transform, string.Empty, 44f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        UIFactory.Fill(balance.rectTransform);

        foreach (PrestigeUpgradeDef def in PrestigeShop.Upgrades)
        {
            if (def == null || string.IsNullOrEmpty(def.id)) continue;

            Image card = UIFactory.Box(content, UIFactory.PanelLight, "Upgrade_" + def.id);
            UIFactory.Size(card, -1, 200f);
            RectTransform row = UIFactory.HRow(card.transform, 16f, new RectOffset(22, 22, 14, 14));
            UIFactory.Fill(row);

            RectTransform info = UIFactory.VList(row, 4f, new RectOffset());
            info.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            UIFactory.Size(info, -1, -1, 1f);

            TextMeshProUGUI title = UIFactory.Label(info, L("pshop_" + def.id), 36f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UIFactory.Size(title, -1, 52f);
            TextMeshProUGUI desc = UIFactory.Label(info, L("pshop_" + def.id + "_desc"), 26f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            UIFactory.Size(desc, -1, 44f);
            TextMeshProUGUI value = UIFactory.Label(info, string.Empty, 28f, new Color(0.79f, 0.64f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UIFactory.Size(value, -1, 40f);

            RectTransform side = UIFactory.VList(row, 4f, new RectOffset());
            UIFactory.Size(side, 230f, -1);
            TextMeshProUGUI level = UIFactory.Label(side, string.Empty, 26f, UIFactory.Gold, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Size(level, -1, 40f);
            Button buy = UIFactory.Button(side, string.Empty, Purple, () => OnBuy(def), 32f);
            UIFactory.Size(buy, -1, 100f);
            AffordableTint.Attach(buy, () => PrestigeShop.IsMaxed(def) || PrestigeShop.CanBuy(def));

            rows.Add(new Row { def = def, level = level, value = value, buy = buy });
        }
    }

    private void OnBuy(PrestigeUpgradeDef def)
    {
        if (PrestigeShop.IsMaxed(def)) return;
        if (!PrestigeShop.Buy(def))
        {
            MetaUI.Toast(L("pshop_no_tokens"));
            return;
        }
        Row row = rows.Find(r => r.def == def);
        Feedback.Purchase(row != null ? row.buy.transform : null);
        MetaUI.Toast(L("pshop_bought", L("pshop_" + def.id), PrestigeShop.Level(def)));
        Refresh();
    }

    public override void Refresh()
    {
        if (balance != null) balance.text = L("pshop_balance", PrestigeShop.Tokens);

        foreach (Row row in rows)
        {
            int level = PrestigeShop.Level(row.def);
            bool maxed = PrestigeShop.IsMaxed(row.def);
            row.level.text = L("pshop_level", level, row.def.maxLevel);
            row.value.text = maxed
                ? PrestigeShop.FormatValue(row.def, level)
                : PrestigeShop.FormatValue(row.def, level) + "  →  " + PrestigeShop.FormatValue(row.def, level + 1);
            UIFactory.SetButtonText(row.buy, maxed ? L("ui_max") : L("pshop_cost", PrestigeShop.Cost(row.def)));
            row.buy.interactable = !maxed;
        }
    }
}
