using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Вікно нових систем. MetaUI дає йому порожній прокручуваний список і раз на чверть секунди викликає Refresh.</summary>
public abstract class MetaWindow
{
    public abstract string TitleKey { get; }
    public abstract void Build(RectTransform content);
    public virtual void Refresh() { }

    /// <summary>Вікно закривається само, коли гравець іде з в'язниці (на карту).</summary>
    public virtual bool RequiresPrison => true;

    /// <summary>Чи можна закрити вікно хрестиком або дотиком повз нього (вікно згоди — не можна).</summary>
    public virtual bool Closable => true;

    /// <summary>Чи закривається вікно дотиком повз нього (інакше — лише хрестиком).</summary>
    public virtual bool CloseOnOutsideTap => true;

    /// <summary>Викликається, коли вікно закрили (хрестиком, дотиком повз вікно або з коду).</summary>
    public virtual void OnClosed() { }

    protected static string L(string key) => LocalizationManager.Get(key);
    protected static string L(string key, params object[] args) => LocalizationManager.Get(key, args);

    protected static TextMeshProUGUI Paragraph(RectTransform content, string text, float size = 32f, Color? color = null)
    {
        TextMeshProUGUI label = UIFactory.Label(content, text, size, color ?? UIFactory.TextMuted);
        label.enableAutoSizing = false;
        var fitter = label.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return label;
    }

    protected static string Percent(float value01) => Mathf.RoundToInt(value01 * 100f) + "%";

    /// <summary>Текст нагороди на кнопці: «+5» і під ним блакитне «+25 XP».</summary>
    protected static string GemsAndXp(int gems, double xp) =>
        "+" + gems + (xp > 0 ? "\n<size=70%><color=#73D9FF>+" + NumberFormatter.Format(xp) + " " + L("xp_short") + "</color></size>" : string.Empty);

    /// <summary>Повідомлення після отримання: «+5 кристалів · +25 XP».</summary>
    protected static string GemsAndXpToast(int gems, double xp) =>
        L("toast_gems", gems) + (xp > 0 ? "  ·  +" + NumberFormatter.Format(xp) + " " + L("xp_short") : string.Empty);
}

// ======================================================================
// Досягнення
// ======================================================================

public class AchievementsWindow : MetaWindow
{
    private class Row
    {
        public AchievementDef def;
        public Image fill;
        public TextMeshProUGUI progress;
        public Button claim;
    }

    private readonly List<Row> rows = new List<Row>();

    public override string TitleKey => "title_achievements";

    public override void Build(RectTransform content)
    {
        rows.Clear();

        IEnumerable<AchievementDef> ordered = MetaProgress.Achievements
            .Where(d => d != null)
            .OrderBy(d => MetaProgress.CanClaim(d) ? 0 : MetaProgress.IsClaimed(d) ? 2 : 1)
            .ThenByDescending(d => MetaProgress.Progress01(d));

        foreach (AchievementDef def in ordered)
        {
            bool claimed = MetaProgress.IsClaimed(def);
            Image card = UIFactory.Box(content, claimed ? new Color(0.2f, 0.17f, 0.13f, 1f) : UIFactory.PanelLight, "Achievement_" + def.id);
            UIFactory.Size(card, -1, 170f);

            RectTransform row = UIFactory.HRow(card.transform, 16f, new RectOffset(22, 22, 16, 16));
            UIFactory.Fill(row);

            RectTransform info = UIFactory.VList(row, 8f, new RectOffset());
            UIFactory.Size(info, -1, -1, 1f);

            string target = def.stat == StatId.MoneyEarned ? NumberFormatter.Format(def.target) : def.target.ToString("0");
            TextMeshProUGUI title = UIFactory.Label(info, L("ach_" + def.stat, target), 34f,
                claimed ? UIFactory.TextMuted : UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UIFactory.Size(title, -1, 50f);

            Image fill = UIFactory.ProgressBar(info, (float)MetaProgress.Progress01(def), claimed ? UIFactory.Gray : UIFactory.Green);
            TextMeshProUGUI progress = UIFactory.Label(info, string.Empty, 26f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            UIFactory.Size(progress, -1, 34f);

            Button claim = claimed
                ? UIFactory.Button(row, L("ui_claimed"), UIFactory.Gray, null, 28f)
                : UIFactory.PriceButton(row, UIFactory.GemIcon, GemsAndXp(def.gems, GameBalance.Default.xpAchievement), UIFactory.Gold, () => OnClaim(def), 32f);
            UIFactory.Size(claim, 220f, 110f);
            claim.interactable = !claimed;

            rows.Add(new Row { def = def, fill = fill, progress = progress, claim = claim });
        }
    }

    private void OnClaim(AchievementDef def)
    {
        Row row = rows.Find(r => r.def == def);
        if (!MetaProgress.Claim(def))
        {
            MetaUI.Toast(L("toast_not_done"));
            return;
        }
        Feedback.Purchase(row != null ? row.claim.transform : null);
        MetaUI.Toast(GemsAndXpToast(def.gems, GameBalance.Default.xpAchievement));
        MetaUI.Rebuild();
    }

    public override void Refresh()
    {
        foreach (Row row in rows)
        {
            if (row.claim == null) continue;
            double value = Math.Min(MetaProgress.Get(row.def.stat), row.def.target);
            string current = row.def.stat == StatId.MoneyEarned ? NumberFormatter.Format(value) : value.ToString("0");
            string target = row.def.stat == StatId.MoneyEarned ? NumberFormatter.Format(row.def.target) : row.def.target.ToString("0");
            row.progress.text = current + " / " + target;
            UIFactory.SetProgress(row.fill, (float)MetaProgress.Progress01(row.def));

            if (!MetaProgress.IsClaimed(row.def))
            {
                bool ready = MetaProgress.CanClaim(row.def);
                row.claim.interactable = ready;
            }
        }
    }
}

// ======================================================================
// Картки охоронців
// ======================================================================

public class CardsWindow : MetaWindow
{
    private readonly List<(GuardDataSO guard, Button button)> buyButtons = new List<(GuardDataSO, Button)>();

    public override string TitleKey => "title_cards";

    public override void Build(RectTransform content)
    {
        buyButtons.Clear();
        Paragraph(content, L("cards_hint"), 30f);

        GameBalance balance = GameBalance.Default;
        AddSection(content, L("ui_base"), UIFactory.TextMuted, balance.starterGuards);

        foreach (GuardRarity rarity in Enum.GetValues(typeof(GuardRarity)))
        {
            GuardDataSO[] cards = balance.guardCards.Where(g => g != null && g.rarity == rarity).OrderBy(g => g.gemCost).ToArray();
            if (cards.Length == 0) continue;
            AddSection(content, L("rarity_" + rarity), UIFactory.RarityColor(rarity), cards);
        }
    }

    private void AddSection(RectTransform content, string title, Color color, GuardDataSO[] guards)
    {
        if (guards == null || guards.Length == 0) return;

        TextMeshProUGUI header = UIFactory.Label(content, title, 42f, color, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(header, -1, 70f);

        RectTransform grid = UIFactory.Node("Grid", content);
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(430f, 560f);
        layout.spacing = new Vector2(20f, 20f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 2;
        layout.childAlignment = TextAnchor.UpperCenter;

        foreach (GuardDataSO guard in guards)
            if (guard != null) AddCard(grid, guard);
    }

    private void AddCard(RectTransform grid, GuardDataSO guard)
    {
        bool starter = GuardCards.IsStarter(guard);
        Color frameColor = starter ? UIFactory.Gray : UIFactory.RarityColor(guard.rarity);

        Image frame = UIFactory.Box(grid, frameColor, "Card_" + guard.name);
        Image inner = UIFactory.Box(frame.transform, UIFactory.PanelLight, "Inner");
        UIFactory.Stretch(inner.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));

        RectTransform column = UIFactory.VList(inner.transform, 6f, new RectOffset(14, 14, 14, 14));
        UIFactory.Fill(column);

        GuardLevelData first = guard.GetLevelData(0);
        GuardLevelData last = guard.GetLevelData(Mathf.Max(0, guard.MaxLevel - 1));

        Image icon = UIFactory.Icon(column, first.uiIcon != null ? first.uiIcon : first.worldSprite, 180f);
        icon.color = guard.tint;
        UIFactory.Size(icon, -1, 180f);

        TextMeshProUGUI name = UIFactory.Label(column, guard.DisplayName, 38f, UIFactory.Text, TextAlignmentOptions.Center, FontStyles.Bold);
        UIFactory.Size(name, -1, 52f);

        TextMeshProUGUI stats = UIFactory.Label(column,
            L("card_stats", Percent(first.EscapeChance01), Percent(last.EscapeChance01),
                first.SpeedMultiplier.ToString("0.##"), last.SpeedMultiplier.ToString("0.##")),
            26f, UIFactory.TextMuted);
        UIFactory.Size(stats, -1, 120f);

        Button button;
        if (GuardCards.IsOwned(guard))
        {
            button = UIFactory.Button(column, starter ? L("ui_base") : L("ui_owned"), UIFactory.Gray, null, 30f);
            button.interactable = false;
        }
        else
        {
            button = UIFactory.PriceButton(column, UIFactory.GemIcon, guard.gemCost.ToString(), UIFactory.Blue, () => OnBuy(guard), 32f);
            AffordableTint.Attach(button, AffordableTint.Gems(() => guard.gemCost));
            buyButtons.Add((guard, button));
        }
        UIFactory.Size(button, -1, 96f);
    }

    private void OnBuy(GuardDataSO guard)
    {
        if (!GuardCards.CanAfford(guard))
        {
            MetaUI.Toast(L("toast_no_gems"));
            return;
        }
        if (!GuardCards.Buy(guard)) return;

        Feedback.Purchase(buyButtons.Find(b => b.guard == guard).button?.transform.parent);
        MetaUI.Toast(L("toast_card_bought", guard.DisplayName));
        MetaUI.Rebuild();
    }
}

// ======================================================================
// Вибір охоронця для цеху
// ======================================================================

public class GuardPickerWindow : MetaWindow
{
    private readonly WorkshopGuardSlot slot;

    public GuardPickerWindow(WorkshopGuardSlot slot)
    {
        this.slot = slot;
    }

    public override string TitleKey => "title_pick_guard";

    public override void Build(RectTransform content)
    {
        GuardHire hire = GuardHire.Instance;
        Workshop workshop = slot != null ? slot.Workshop : null;
        if (hire == null || workshop == null) return;

        Paragraph(content, L("picker_hint"), 30f);

        IEnumerable<GuardDataSO> guards = hire.GetOwnedGuards()
            .Where(g => g != null)
            .OrderBy(g => hire.IsUnlimited(g) ? 0 : 1)
            .ThenBy(g => hire.IsAvailable(g) ? 0 : 1)
            .ThenBy(g => (int)g.rarity)
            .ThenBy(g => g.gemCost);

        foreach (GuardDataSO guard in guards) AddRow(content, hire, workshop, guard);

        if (!GameBalance.Default.guardCards.Any(GuardCards.IsOwned))
        {
            Button more = UIFactory.Button(content, L("picker_more"), UIFactory.Blue, () => MetaUI.Open(new CharactersWindow(CharactersWindow.Section.Guards, CharactersWindow.GuardPage.Cards)), 32f);
            UIFactory.Size(more, -1, 110f);
        }
    }

    private void AddRow(RectTransform content, GuardHire hire, Workshop workshop, GuardDataSO guard)
    {
        bool unlimited = hire.IsUnlimited(guard);
        bool available = hire.IsAvailable(guard);
        Color frameColor = unlimited ? UIFactory.Gray : UIFactory.RarityColor(guard.rarity);

        Image frame = UIFactory.Box(content, frameColor, "Guard_" + guard.name);
        UIFactory.Size(frame, -1, 200f);
        Image inner = UIFactory.Box(frame.transform, available ? UIFactory.PanelLight : new Color(0.2f, 0.17f, 0.13f, 1f), "Inner");
        UIFactory.Stretch(inner.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));

        RectTransform row = UIFactory.HRow(inner.transform, 16f, new RectOffset(16, 16, 12, 12));
        UIFactory.Fill(row);

        GuardLevelData first = guard.GetLevelData(0);
        Image icon = UIFactory.Icon(row, first.uiIcon != null ? first.uiIcon : first.worldSprite, 150f);
        icon.color = available ? guard.tint : guard.tint * new Color(0.5f, 0.5f, 0.5f, 1f);

        RectTransform info = UIFactory.VList(row, 4f, new RectOffset());
        UIFactory.Size(info, -1, -1, 1f);

        string rarity = unlimited ? L("ui_base") : L("rarity_" + guard.rarity);
        TextMeshProUGUI name = UIFactory.Label(info, guard.DisplayName + "  <size=70%><color=#" +
            ColorUtility.ToHtmlStringRGB(frameColor) + ">" + rarity + "</color></size>",
            36f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(name, -1, 60f);

        TextMeshProUGUI stats = UIFactory.Label(info,
            L("picker_stats", Percent(first.EscapeChance01), first.SpeedMultiplier.ToString("0.##"), guard.MaxLevel),
            26f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(stats, -1, 100f);

        if (available)
        {
            double cost = hire.GetHireCost(workshop, guard);
            Button buy = UIFactory.PriceButton(row, UIFactory.CoinIcon, NumberFormatter.Format(cost), UIFactory.Green,
                () => OnHire(guard), 32f);
            UIFactory.Size(buy, 230f, 110f);
            AffordableTint.Attach(buy, AffordableTint.Money(() => hire.GetHireCost(workshop, guard)));
        }
        else
        {
            TextMeshProUGUI busy = UIFactory.Label(row, L("guard_busy"), 26f, UIFactory.TextMuted);
            UIFactory.Size(busy, 230f, 110f);
        }
    }

    private void OnHire(GuardDataSO guard)
    {
        if (slot == null || slot.Workshop == null || slot.Workshop.HasGuard)
        {
            MetaUI.Close();
            return;
        }

        if (EconomyManager.Instance != null && GuardHire.Instance != null &&
            EconomyManager.Instance.money < GuardHire.Instance.GetHireCost(slot.Workshop, guard))
        {
            MetaUI.Toast(L("toast_no_money"));
            return;
        }

        if (slot.Hire(guard)) MetaUI.Close();
    }

    public override void Refresh()
    {
        if (slot == null || slot.Workshop == null || slot.Workshop.HasGuard) MetaUI.Close();
    }
}

// ======================================================================
// Бусти
// ======================================================================

public class BoostsWindow : MetaWindow
{
    private readonly List<(BoostDef def, TextMeshProUGUI status, Button ad)> rows = new List<(BoostDef, TextMeshProUGUI, Button)>();

    public override string TitleKey => "title_boosts";

    public override void Build(RectTransform content)
    {
        rows.Clear();
        Paragraph(content, L("boosts_hint"), 30f);

        foreach (BoostDef def in GameBalance.Default.boosts)
        {
            if (def == null) continue;

            Image card = UIFactory.Box(content, UIFactory.PanelLight, "Boost_" + def.id);
            UIFactory.Size(card, -1, 190f);

            RectTransform row = UIFactory.HRow(card.transform, 14f, new RectOffset(22, 22, 18, 18));
            UIFactory.Fill(row);

            RectTransform info = UIFactory.VList(row, 6f, new RectOffset());
            UIFactory.Size(info, -1, -1, 1f);

            TextMeshProUGUI title = UIFactory.Label(info, L("boost_" + def.id), 38f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UIFactory.Size(title, -1, 56f);
            TextMeshProUGUI status = UIFactory.Label(info, string.Empty, 28f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            UIFactory.Size(status, -1, 60f);

            Button gems = UIFactory.PriceButton(row, UIFactory.GemIcon, def.gemCost.ToString(), UIFactory.Blue, () => OnGems(def), 32f);
            UIFactory.Size(gems, 170f, 110f);
            AffordableTint.Attach(gems, AffordableTint.Gems(() => def.gemCost));

            Button ad = null;
            if (def.allowAd && BuildFlavor.AdsEnabled)
            {
                ad = UIFactory.Button(row, Monetization.AdLabel("ui_ad"), UIFactory.Green, () => OnAd(def), 30f);
                UIFactory.Size(ad, 170f, 110f);
            }

            rows.Add((def, status, ad));
        }
    }

    private void OnGems(BoostDef def)
    {
        if (!Boosts.BuyWithGems(def))
        {
            MetaUI.Toast(L("toast_no_gems"));
            return;
        }
        Feedback.Purchase(null);
        Refresh();
    }

    private void OnAd(BoostDef def)
    {
        Boosts.BuyWithAd(def, ok =>
        {
            if (ok) Feedback.Purchase(null);
            Refresh();
        });
    }

    public override void Refresh()
    {
        foreach (var (def, status, ad) in rows)
        {
            if (status == null) continue;
            TimeSpan remaining = Boosts.Remaining(def);
            string duration = L("boost_duration", Mathf.RoundToInt(def.durationSeconds / 60f));
            status.text = remaining > TimeSpan.Zero
                ? "<color=#8EE07A>" + L("ui_active", UIFactory.FormatTime(remaining)) + "</color>  +" + duration
                : duration;
            if (ad != null) ad.interactable = Ads.IsReady;
        }
    }
}

// ======================================================================
// Престиж
// ======================================================================

public class PrestigeWindow : MetaWindow
{
    private TextMeshProUGUI current;
    private TextMeshProUGUI earned;
    private TextMeshProUGUI pending;
    private Button button;
    private float confirmUntil;

    public override string TitleKey => "title_prestige";

    public override void Build(RectTransform content)
    {
        // Попередження першим і червоним — гравці пропускали, що престиж скидає гроші, цехи й зеків
        Image warningBox = UIFactory.Box(content, new Color(0.45f, 0.1f, 0.08f, 1f), "Warning");
        TextMeshProUGUI warning = UIFactory.Label(warningBox.transform, L("prestige_warning"), 32f,
            new Color(1f, 0.85f, 0.8f), TextAlignmentOptions.Center, FontStyles.Bold);
        UIFactory.Stretch(warning.rectTransform, Vector2.zero, Vector2.one, new Vector2(20f, 10f), new Vector2(-20f, -10f));
        UIFactory.Size(warningBox, -1, 150f);

        Paragraph(content, L("prestige_info", Mathf.RoundToInt(GameBalance.Default.prestigeBonusPerPoint * 100f)), 32f);
        Paragraph(content, L("prestige_tokens_info"), 28f, new Color(0.79f, 0.64f, 1f));

        Image box = UIFactory.Box(content, UIFactory.PanelLight, "Stats");
        RectTransform list = UIFactory.VList(box.transform, 14f, new RectOffset(26, 26, 22, 22));
        UIFactory.Fill(list);
        UIFactory.Size(box, -1, 460f);

        current = UIFactory.Label(list, string.Empty, 38f, UIFactory.Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(current, -1, 120f);
        earned = UIFactory.Label(list, string.Empty, 32f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(earned, -1, 110f);
        pending = UIFactory.Label(list, string.Empty, 32f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(pending, -1, 150f);

        button = UIFactory.Button(content, string.Empty, new Color(0.6f, 0.35f, 0.85f), OnPrestige, 40f);
        UIFactory.Size(button, -1, 130f);
    }

    private void OnPrestige()
    {
        if (!Prestige.CanPrestige) return;

        if (Time.unscaledTime > confirmUntil)
        {
            confirmUntil = Time.unscaledTime + 3f;
            Feedback.Tap(button.transform);
            Refresh();
            return;
        }

        Feedback.Purchase(button.transform);
        MetaUI.Close();
        Prestige.DoPrestige();
    }

    public override void Refresh()
    {
        if (current == null) return;

        current.text = L("prestige_current", Prestige.Points, Prestige.Multiplier.ToString("0.##"));
        earned.text = L("prestige_earned", NumberFormatter.Format(Prestige.EarnedSincePrestige)) + "\n" +
                      L("prestige_next", NumberFormatter.Format(Prestige.EarningsForNextPoint));
        pending.text = L("prestige_pending", Prestige.PendingPoints, Prestige.MultiplierAfter.ToString("0.##")) + "\n<color=#C9A2FF>" +
                       L("prestige_tokens_pending", Prestige.PendingTokens) + "</color>";

        bool can = Prestige.CanPrestige;
        button.interactable = can;
        bool confirming = can && Time.unscaledTime <= confirmUntil;
        UIFactory.SetButtonText(button, !can ? L("prestige_locked")
            : confirming ? L("prestige_confirm")
            : L("prestige_button", Prestige.PendingPoints));
    }
}

// ======================================================================
// Щоденна нагорода
// ======================================================================

public class DailyWindow : MetaWindow
{
    private Button claim;

    public override string TitleKey => "title_daily";

    public override void Build(RectTransform content)
    {
        Paragraph(content, L("daily_info"), 30f);

        RectTransform grid = UIFactory.Node("Days", content);
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(205f, 285f);
        layout.spacing = new Vector2(16f, 16f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 4;
        layout.childAlignment = TextAnchor.UpperCenter;

        int today = DailyReward.CurrentDayIndex;
        bool claimedToday = !DailyReward.CanClaim;
        for (int day = 0; day < DailyReward.CycleLength; day++)
        {
            bool done = day < today || (day == today && claimedToday);
            bool isToday = day == today;
            Color color = done ? UIFactory.Gray : isToday ? UIFactory.Gold : UIFactory.PanelLight;

            Image cell = UIFactory.Box(grid, color, "Day" + (day + 1));
            RectTransform column = UIFactory.VList(cell.transform, 4f, new RectOffset(8, 8, 12, 12));
            UIFactory.Fill(column);
            column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            TextMeshProUGUI label = UIFactory.Label(column, L("daily_day", day + 1), 30f, UIFactory.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Size(label, -1, 50f);
            Image icon = UIFactory.Icon(column, UIFactory.GemIcon, 90f);
            UIFactory.Size(icon, -1, 90f);
            string gems = "+" + DailyReward.GemsForDay(day);
            TextMeshProUGUI amount = UIFactory.Label(column, done ? "<s>" + gems + "</s>" : gems, 36f, UIFactory.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Size(amount, -1, 56f);

            // Щодня ще й досвід
            int dailyXp = GameBalance.Default.xpDailyClaim;
            if (dailyXp > 0)
            {
                string xpText = "+" + dailyXp + " " + L("xp_short");
                TextMeshProUGUI xp = UIFactory.Label(column, done ? "<s>" + xpText + "</s>" : xpText, 26f,
                    new Color(0.45f, 0.85f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                UIFactory.Size(xp, -1, 32f);
            }
        }

        claim = UIFactory.Button(content, string.Empty, UIFactory.Gold, OnClaim, 42f);
        UIFactory.Size(claim, -1, 130f);

        BuildGemCard(content);
    }

    // Картка кристалів (покупка в магазині): щодня забирати кристали протягом N днів
    private Button cardClaim;
    private TextMeshProUGUI cardStatus;

    private void BuildGemCard(RectTransform content)
    {
        cardClaim = null;
        cardStatus = null;
        ShopProduct product = Monetization.GemCardProduct;
        if (product == null || !BuildFlavor.ShopEnabled) return;

        Image card = UIFactory.Box(content, UIFactory.PanelLight, "GemCard");
        UIFactory.Size(card, -1, 190f);
        RectTransform row = UIFactory.HRow(card.transform, 16f, new RectOffset(22, 22, 16, 16));
        UIFactory.Fill(row);
        UIFactory.Icon(row, UIFactory.GemIcon, 100f);

        RectTransform info = UIFactory.VList(row, 4f, new RectOffset());
        info.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        UIFactory.Size(info, -1, -1, 1f);
        TextMeshProUGUI title = UIFactory.Label(info, L("gemcard_title"), 36f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(title, -1, 54f);
        cardStatus = UIFactory.Label(info, string.Empty, 26f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(cardStatus, -1, 80f);

        if (Monetization.GemCardActive)
        {
            cardClaim = UIFactory.PriceButton(row, UIFactory.GemIcon, "+" + product.cardDailyGems, UIFactory.Gold, OnClaimCard, 32f);
            UIFactory.Size(cardClaim, 220f, 110f);
        }
        else
        {
            Button buy = UIFactory.Button(row, Store.GetPrice(product), UIFactory.Green, () =>
                Store.Buy(product, ok => { if (ok) Feedback.Purchase(null); MetaUI.Rebuild(); }), 32f);
            UIFactory.Size(buy, 220f, 110f);
        }
    }

    private void OnClaimCard()
    {
        int gems = Monetization.ClaimGemCard();
        if (gems <= 0) return;
        Feedback.Purchase(cardClaim != null ? cardClaim.transform : null);
        MetaUI.Toast(L("toast_gems", gems));
        MetaUI.Rebuild();
    }

    private void OnClaim()
    {
        int day = DailyReward.CurrentDayIndex;
        if (!DailyReward.Claim()) return;
        Feedback.Vibrate(35);
        MetaUI.Toast(L("toast_gems", DailyReward.GemsForDay(day)));
        MetaUI.Rebuild(); // вікно лишається відкритим: далі — завдання й досягнення у вкладках
    }

    public override void Refresh()
    {
        if (claim == null) return;
        bool can = DailyReward.CanClaim;
        claim.interactable = can;
        UIFactory.SetButtonText(claim, can ? L("ui_claim") : L("daily_come_back"));

        if (cardStatus != null)
        {
            ShopProduct product = Monetization.GemCardProduct;
            cardStatus.text = !Monetization.GemCardActive
                ? L("gemcard_desc", product != null ? product.gems : 0, product != null ? product.cardDailyGems : 0, product != null ? product.cardDays : 0)
                : L("gemcard_days_left", Monetization.GemCardDaysLeft);
        }
        if (cardClaim != null)
        {
            cardClaim.interactable = Monetization.GemCardCanClaim;
            if (!Monetization.GemCardCanClaim)
            {
                TextMeshProUGUI label = cardClaim.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = L("ui_claimed");
            }
        }
    }
}
