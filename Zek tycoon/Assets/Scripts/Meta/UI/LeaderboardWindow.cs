using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardWindow : MetaWindow
{
    private static readonly Color First = new Color(0.95f, 0.75f, 0.2f, 1f);
    private static readonly Color Second = new Color(0.78f, 0.8f, 0.84f, 1f);
    private static readonly Color Third = new Color(0.8f, 0.5f, 0.25f, 1f);
    private static readonly Color MyRow = new Color(0.22f, 0.4f, 0.28f, 1f);

    private bool editingName;
    private bool savingName;
    private string nameMessage;
    private TMP_InputField nameInput;
    private string draftName;
    private readonly bool accountMode;
    private Image levelFill;
    private readonly System.Collections.Generic.List<(TextMeshProUGUI label, System.Func<string> value)> statLabels =
        new System.Collections.Generic.List<(TextMeshProUGUI, System.Func<string>)>();

    public override string TitleKey => accountMode ? "title_account" : "title_leaderboard";
    public override bool RequiresPrison => false;

    public LeaderboardWindow() : this(false)
    {
    }

    protected LeaderboardWindow(bool account)
    {
        accountMode = account;
        editingName = !Leaderboard.HasChosenName;
        Leaderboard.Changed += OnChanged;
        Leaderboard.Refresh();
    }

    public override void OnClosed()
    {
        Leaderboard.Changed -= OnChanged;
    }

    private void OnChanged() => MetaUI.Rebuild();

    public static void OpenAccount() => MetaUI.Open(new AccountWindow());

    public override void Build(RectTransform content)
    {
        if (accountMode) BuildAccount(content);
        else BuildRanking(content);
    }

    private void BuildRanking(RectTransform content)
    {
        statLabels.Clear();
        levelFill = null;

        if (!Leaderboard.IsSupported)
        {
            Centered(content, L("lb_offline"));
            return;
        }

        if (editingName) BuildNameEditor(content);

        if (Leaderboard.IsLoading && Leaderboard.Top.Count == 0)
        {
            Centered(content, L("lb_loading"));
            return;
        }
        if (Leaderboard.LoadFailed)
        {
            Centered(content, L("lb_offline"));
            Button retry = UIFactory.Button(content, L("lb_retry"), UIFactory.Blue, Leaderboard.Refresh, 34f);
            UIFactory.Size(retry, -1, 110f);
            return;
        }
        if (Leaderboard.Top.Count == 0)
        {
            Centered(content, L("lb_empty"));
            return;
        }

        bool meInTop = false;
        foreach (Leaderboard.Row row in Leaderboard.Top)
        {
            AddRow(content, row);
            if (row.isMe) meInTop = true;
        }

        if (!meInTop && Leaderboard.Me.HasValue)
        {
            TextMeshProUGUI dots = UIFactory.Label(content, "...", 34f, UIFactory.TextMuted);
            UIFactory.Size(dots, -1, 50f);
            AddRow(content, Leaderboard.Me.Value);
        }
    }

    private void BuildAccount(RectTransform content)
    {
        statLabels.Clear();
        levelFill = null;

        if (Leaderboard.IsSupported)
        {
            if (editingName) BuildNameEditor(content);
            else BuildNameRow(content);
        }

        AddLevelCard(content);
        AddStat(content, "acc_play_time", UIFactory.Text, FormatPlayTime);
        AddStat(content, "acc_total_earned", UIFactory.Gold, () => "$" + NumberFormatter.Format(MetaProgress.Get(StatId.MoneyEarned)));
        AddStat(content, "acc_best_income", new Color(0.55f, 0.95f, 0.45f, 1f),
            () => L("income_per_sec", NumberFormatter.Format(MetaProgress.Get(StatId.MaxIncomePerSecond))));
        AddStat(content, "acc_rank", UIFactory.Text,
            () => Leaderboard.Me.HasValue ? "#" + Leaderboard.Me.Value.rank : "-");

        Refresh();
    }

    private void AddStat(RectTransform content, string titleKey, Color valueColor, System.Func<string> value)
    {
        Image card = UIFactory.Box(content, UIFactory.PanelLight, "Stat_" + titleKey);
        UIFactory.Size(card, -1, 130f);
        RectTransform row = UIFactory.HRow(card.transform, 16f, new RectOffset(26, 26, 12, 12));
        UIFactory.Fill(row);

        TextMeshProUGUI title = UIFactory.Label(row, L(titleKey), 32f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(title, -1, -1, 1f);

        TextMeshProUGUI label = UIFactory.Label(row, string.Empty, 40f, valueColor, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        UIFactory.Size(label, 360f);

        statLabels.Add((label, value));
    }

    private void AddLevelCard(RectTransform content)
    {
        Image card = UIFactory.Box(content, UIFactory.PanelLight, "Stat_level");
        UIFactory.Size(card, -1, 170f);
        RectTransform list = UIFactory.VList(card.transform, 8f, new RectOffset(26, 26, 14, 16));
        UIFactory.Fill(list);

        RectTransform row = UIFactory.HRow(list, 16f, new RectOffset());
        UIFactory.Size(row, -1, 70f);
        TextMeshProUGUI title = UIFactory.Label(row, L("acc_level"), 32f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(title, -1, -1, 1f);
        TextMeshProUGUI level = UIFactory.Label(row, string.Empty, 44f, UIFactory.Gold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        level.textWrappingMode = TextWrappingModes.NoWrap;
        UIFactory.Size(level, 300f);
        statLabels.Add((level, () => PlayerLevel.Level.ToString()));

        levelFill = UIFactory.ProgressBar(list, PlayerLevel.Progress01, new Color(0.55f, 0.95f, 0.45f, 1f), 24f);

        TextMeshProUGUI xp = UIFactory.Label(list, string.Empty, 26f, UIFactory.TextMuted, TextAlignmentOptions.MidlineRight);
        UIFactory.Size(xp, -1, 34f);
        statLabels.Add((xp, () => PlayerLevel.IsMaxLevel ? L("ui_max")
            : L("acc_xp_value", NumberFormatter.Format(PlayerLevel.XpIntoLevel), NumberFormatter.Format(PlayerLevel.XpForNextLevel))));
    }

    private static string FormatPlayTime()
    {
        long seconds = (long)MetaProgress.Get(StatId.PlaySeconds);
        return L("acc_play_time_value", seconds / 3600, seconds % 3600 / 60);
    }

    public override void Refresh()
    {
        foreach (var (label, value) in statLabels)
            if (label != null) label.text = value();
        if (levelFill != null) UIFactory.SetProgress(levelFill, PlayerLevel.Progress01);
    }

    private void BuildNameRow(RectTransform content)
    {
        Image card = UIFactory.Box(content, UIFactory.PanelLight, "PlayerName");
        UIFactory.Size(card, -1, 130f);
        RectTransform row = UIFactory.HRow(card.transform, 16f, new RectOffset(22, 22, 14, 14));
        UIFactory.Fill(row);

        string name = Leaderboard.PlayerName;
        TextMeshProUGUI label = UIFactory.Label(row, L("lb_your_name", string.IsNullOrEmpty(name) ? "-" : name), 32f,
            UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(label, -1, -1, 1f);

        Button change = UIFactory.Button(row, L("lb_change_name"), UIFactory.Blue, () =>
        {
            editingName = true;
            nameMessage = null;
            draftName = null;
            MetaUI.Rebuild();
        }, 28f);
        UIFactory.Size(change, 240f, 100f);
    }

    private void BuildNameEditor(RectTransform content)
    {
        TextMeshProUGUI hint = Paragraph(content, L("lb_name_hint"), 32f, UIFactory.Text);
        hint.alignment = TextAlignmentOptions.Center;

        nameInput = UIFactory.InputField(content, L("lb_name_placeholder"));
        nameInput.characterLimit = Leaderboard.MaxNameLength;
        if (draftName == null)
        {
            string current = Leaderboard.PlayerName;
            draftName = Leaderboard.HasChosenName && !string.IsNullOrEmpty(current) ? current : string.Empty;
        }
        nameInput.text = draftName;
        nameInput.onValueChanged.AddListener(value => draftName = value);
        nameInput.onSubmit.AddListener(_ => OnSaveName());

        Button save = UIFactory.Button(content, savingName ? L("lb_saving") : L("lb_save"), UIFactory.Green, OnSaveName, 36f);
        UIFactory.Size(save, -1, 110f);
        save.interactable = !savingName;

        if (!string.IsNullOrEmpty(nameMessage))
        {
            TextMeshProUGUI message = Paragraph(content, nameMessage, 30f, UIFactory.Red);
            message.alignment = TextAlignmentOptions.Center;
        }
    }

    private async void OnSaveName()
    {
        if (savingName || nameInput == null) return;

        string sanitized = Leaderboard.SanitizeName(nameInput.text);
        if (sanitized == null)
        {
            nameMessage = L("lb_name_invalid");
            MetaUI.Rebuild();
            return;
        }
        if (!NameFilter.IsAllowed(sanitized))
        {
            nameMessage = L("lb_name_bad");
            MetaUI.Rebuild();
            return;
        }

        savingName = true;
        nameMessage = null;
        string text = nameInput.text;
        MetaUI.Rebuild();

        Leaderboard.NameResult result = await Leaderboard.SetPlayerName(text);
        savingName = false;
        switch (result)
        {
            case Leaderboard.NameResult.Ok:
                editingName = false;
                Leaderboard.Refresh();
                break;
            case Leaderboard.NameResult.Taken:
                nameMessage = L("lb_name_taken");
                break;
            case Leaderboard.NameResult.Invalid:
                nameMessage = L("lb_name_invalid");
                break;
            default:
                nameMessage = L("lb_name_failed");
                break;
        }
        MetaUI.Rebuild();
    }

    private static void AddRow(RectTransform content, Leaderboard.Row entry)
    {
        Image card = UIFactory.Box(content, entry.isMe ? MyRow : UIFactory.PanelLight, "Rank_" + entry.rank);
        UIFactory.Size(card, -1, 120f);
        RectTransform row = UIFactory.HRow(card.transform, 16f, new RectOffset(22, 22, 10, 10));
        UIFactory.Fill(row);

        Color rankColor = entry.rank == 1 ? First : entry.rank == 2 ? Second : entry.rank == 3 ? Third : UIFactory.TextMuted;
        TextMeshProUGUI rank = UIFactory.Label(row, "#" + entry.rank, 38f, rankColor, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(rank, 130f);

        string name = string.IsNullOrEmpty(entry.name) ? "?" : entry.name;
        if (entry.isMe) name += " " + L("lb_you");
        if (entry.level > 0) name += "\n<size=75%><color=#C8B89A>" + L("zek_level_short", entry.level) + "</color></size>";
        TextMeshProUGUI nameLabel = UIFactory.Label(row, name, 32f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
        nameLabel.textWrappingMode = TextWrappingModes.NoWrap;
        nameLabel.overflowMode = TextOverflowModes.Ellipsis;
        UIFactory.Size(nameLabel, -1, -1, 1f);

        TextMeshProUGUI score = UIFactory.Label(row, L("income_per_sec", NumberFormatter.Format(entry.score)), 32f,
            UIFactory.Gold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        score.textWrappingMode = TextWrappingModes.NoWrap;
        UIFactory.Size(score, 260f);
    }

    private static void Centered(RectTransform content, string text)
    {
        TextMeshProUGUI label = Paragraph(content, text, 34f, UIFactory.TextMuted);
        label.alignment = TextAlignmentOptions.Center;
    }
}

public class AccountWindow : LeaderboardWindow
{
    public override bool CloseOnOutsideTap => false;

    public AccountWindow() : base(true)
    {
    }
}
