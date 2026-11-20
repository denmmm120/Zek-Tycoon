using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Вікно обмеженої пропозиції стартового набору (відкривається саме кілька разів, поки діє пропозиція).</summary>
public class StarterPackWindow : MetaWindow
{
    private TextMeshProUGUI timer;
    private Button buy;
    private bool busy;

    public override string TitleKey => "offer_starter_title";

    public override void Build(RectTransform content)
    {
        ShopProduct product = Monetization.StarterProduct;
        if (product == null) return;

        UIFactory.HeaderCard(content, UIFactory.GemIcon, Color.white, UIFactory.Gold, 240f, out RectTransform info);
        TextMeshProUGUI title = UIFactory.Label(info, L("offer_starter_headline"), 42f, UIFactory.Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(title, -1, 60f);
        TextMeshProUGUI desc = UIFactory.Label(info, ShopWindow.OfferDescription(product), 28f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(desc, -1, 130f);

        timer = Paragraph(content, string.Empty, 34f, new Color(1f, 0.7f, 0.35f));
        timer.alignment = TextAlignmentOptions.Center;

        buy = UIFactory.Button(content, Store.GetPrice(product), UIFactory.Green, () => OnBuy(product), 44f);
        UIFactory.Size(buy, -1, 140f);

        Button later = UIFactory.Button(content, L("offer_later"), UIFactory.Gray, MetaUI.Close, 30f);
        UIFactory.Size(later, -1, 100f);
    }

    private void OnBuy(ShopProduct product)
    {
        if (busy) return;
        busy = true;
        Store.Buy(product, success =>
        {
            busy = false;
            if (!success) return;
            Feedback.Purchase(null);
            MetaUI.Close();
        });
    }

    public override void Refresh()
    {
        if (!Monetization.StarterOfferAvailable)
        {
            MetaUI.Close();
            return;
        }
        if (timer != null) timer.text = L("offer_ends_in", UIFactory.FormatTime(Monetization.StarterOfferTimeLeft));
        if (buy != null)
        {
            buy.interactable = !busy;
            UIFactory.SetButtonText(buy, Store.GetPrice(Monetization.StarterProduct));
        }
    }
}
