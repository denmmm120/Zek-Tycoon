using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Вікно щоденних і тижневих завдань.</summary>
public class QuestsWindow : MetaWindow
{
    private class Row
    {
        public QuestPeriod period;
        public QuestSave quest;
        public Image fill;
        public TextMeshProUGUI progress;
        public Button claim;
    }

    private readonly List<Row> rows = new List<Row>();
    private readonly Dictionary<QuestPeriod, TextMeshProUGUI> timers = new Dictionary<QuestPeriod, TextMeshProUGUI>();
    private readonly Dictionary<QuestPeriod, Button> bonusButtons = new Dictionary<QuestPeriod, Button>();

    public override string TitleKey => "title_quests";

    public override void Build(RectTransform content)
    {
        rows.Clear();
        timers.Clear();
        bonusButtons.Clear();
        Quests.EnsureCurrent();

        Paragraph(content, L("quests_hint"), 30f);
        AddSection(content, QuestPeriod.Daily, "quests_daily");
        AddSection(content, QuestPeriod.Weekly, "quests_weekly");
    }

    private void AddSection(RectTransform content, QuestPeriod period, string titleKey)
    {
        RectTransform header = UIFactory.HRow(content, 10f, new RectOffset());
        UIFactory.Size(header, -1, 70f);
        TextMeshProUGUI title = UIFactory.Label(header, L(titleKey), 42f, UIFactory.Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(title, -1, -1, 1f);
        TextMeshProUGUI timer = UIFactory.Label(header, string.Empty, 28f, UIFactory.TextMuted, TextAlignmentOptions.MidlineRight);
        UIFactory.Size(timer, 330f, -1);
        timers[period] = timer;

        List<QuestSave> active = Quests.Active(period);
        if (active.Count == 0)
        {
            Paragraph(content, L("quests_none"), 30f);
            return;
        }

        foreach (QuestSave quest in active)
        {
            QuestDef def = Quests.Find(period, quest.id);
            if (def == null) continue;

            Image card = UIFactory.Box(content, quest.claimed ? new Color(0.2f, 0.17f, 0.13f, 1f) : UIFactory.PanelLight, "Quest_" + quest.id);
            UIFactory.Size(card, -1, 170f);

            RectTransform row = UIFactory.HRow(card.transform, 16f, new RectOffset(22, 22, 16, 16));
            UIFactory.Fill(row);

            RectTransform info = UIFactory.VList(row, 8f, new RectOffset());
            UIFactory.Size(info, -1, -1, 1f);

            TextMeshProUGUI name = UIFactory.Label(info, Quests.Title(period, quest), 34f,
                quest.claimed ? UIFactory.TextMuted : UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UIFactory.Size(name, -1, 50f);

            Image fill = UIFactory.ProgressBar(info, (float)Quests.Progress01(period, quest), quest.claimed ? UIFactory.Gray : UIFactory.Green);
            TextMeshProUGUI progress = UIFactory.Label(info, string.Empty, 26f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            UIFactory.Size(progress, -1, 34f);

            Button claim = quest.claimed
                ? UIFactory.Button(row, L("ui_claimed"), UIFactory.Gray, null, 28f)
                : UIFactory.PriceButton(row, UIFactory.GemIcon, GemsAndXp(def.gems, def.xp), UIFactory.Gold, () => OnClaim(period, quest), 32f);
            UIFactory.Size(claim, 220f, 110f);
            claim.interactable = !quest.claimed;

            rows.Add(new Row { period = period, quest = quest, fill = fill, progress = progress, claim = claim });
        }

        // Бонус за всі завдання періоду
        int bonus = Quests.BonusGems(period);
        if (bonus > 0)
        {
            bool claimed = Quests.BonusClaimed(period);
            Button bonusButton = UIFactory.PriceButton(content, UIFactory.GemIcon,
                claimed ? L("ui_claimed") : L("quests_bonus", bonus), claimed ? UIFactory.Gray : UIFactory.Blue,
                () => OnBonus(period), 32f);
            UIFactory.Size(bonusButton, -1, 110f);
            bonusButtons[period] = bonusButton;
        }
    }

    private void OnClaim(QuestPeriod period, QuestSave quest)
    {
        Row row = rows.Find(r => r.quest == quest);
        QuestDef def = Quests.Find(period, quest.id);
        if (def == null || !Quests.Claim(period, quest))
        {
            MetaUI.Toast(L("toast_not_done"));
            return;
        }
        Feedback.Purchase(row != null ? row.claim.transform : null);
        MetaUI.Toast(GemsAndXpToast(def.gems, def.xp));
        MetaUI.Rebuild();
    }

    private void OnBonus(QuestPeriod period)
    {
        if (!Quests.ClaimBonus(period))
        {
            if (!Quests.BonusClaimed(period)) MetaUI.Toast(L("quests_bonus_locked"));
            return;
        }
        Feedback.Purchase(bonusButtons.TryGetValue(period, out Button button) ? button.transform : null);
        MetaUI.Toast(L("toast_gems", Quests.BonusGems(period)));
        MetaUI.Rebuild();
    }

    public override void Refresh()
    {
        foreach (var pair in timers)
            if (pair.Value != null) pair.Value.text = L("quests_reset_in", UIFactory.FormatTime(Quests.TimeUntilReset(pair.Key)));

        foreach (Row row in rows)
        {
            if (row.claim == null) continue;
            QuestDef def = Quests.Find(row.period, row.quest.id);
            if (def == null) continue;

            row.progress.text = Quests.FormatValue(def.stat, Quests.Progress(row.period, row.quest)) + " / " +
                                Quests.FormatValue(def.stat, row.quest.target);
            UIFactory.SetProgress(row.fill, (float)Quests.Progress01(row.period, row.quest));
            if (!row.quest.claimed) row.claim.interactable = Quests.CanClaim(row.period, row.quest);
        }

        foreach (var pair in bonusButtons)
            if (pair.Value != null && !Quests.BonusClaimed(pair.Key)) pair.Value.interactable = Quests.CanClaimBonus(pair.Key);

        // Настав новий день — завдання змінились
        foreach (Row row in rows)
            if (!Quests.Active(row.period).Contains(row.quest)) { MetaUI.Rebuild(); return; }
    }
}
