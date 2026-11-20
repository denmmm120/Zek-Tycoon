using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Вікно з вкладками: угорі ряд кнопок, під ними — вміст вибраного підвікна (звичайного MetaWindow).
/// Підвікно не знає, що воно у вкладці: його MetaUI.Rebuild() перебудовує все вікно, а вибрана вкладка лишається.
/// </summary>
public class TabbedWindow : MetaWindow
{
    public class Tab
    {
        public string labelKey;
        public Func<MetaWindow> create;
        /// <summary>Скільки нагород можна забрати у вкладці (значок на кнопці). Може бути null.</summary>
        public Func<int> badge;
    }

    private readonly string titleKey;
    private readonly List<Tab> tabs;
    private int index;
    private MetaWindow current;
    private readonly List<(Tab tab, Image badge, TextMeshProUGUI count)> badges = new List<(Tab, Image, TextMeshProUGUI)>();

    public TabbedWindow(string titleKey, List<Tab> tabs, int startIndex = 0)
    {
        this.titleKey = titleKey;
        this.tabs = tabs ?? new List<Tab>();
        index = Mathf.Clamp(startIndex, 0, Mathf.Max(0, this.tabs.Count - 1));
    }

    public override string TitleKey => titleKey;

    public MetaWindow Current => current;
    public int Index => index;

    public override bool RequiresPrison => current == null || current.RequiresPrison;

    public void Select(int tabIndex)
    {
        if (tabIndex < 0 || tabIndex >= tabs.Count || tabIndex == index) return;
        current?.OnClosed();
        index = tabIndex;
        current = null;
        Feedback.Tap(null);
        MetaUI.Rebuild();
    }

    public override void Build(RectTransform content)
    {
        badges.Clear();
        if (tabs.Count == 0) return;
        if (current == null) current = tabs[index].create();

        RectTransform row = UIFactory.HRow(content, 12f, new RectOffset(), TextAnchor.MiddleCenter);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        UIFactory.Size(row, -1, 100f);

        for (int i = 0; i < tabs.Count; i++)
        {
            int captured = i;
            bool selected = i == index;
            Button button = UIFactory.Button(row, L(tabs[i].labelKey), selected ? UIFactory.Gold : UIFactory.PanelLight,
                () => Select(captured), 30f);
            UIFactory.Size(button, -1, -1, 1f);
            if (selected) button.GetComponentInChildren<TextMeshProUGUI>().color = new Color(0.2f, 0.12f, 0.05f);

            if (tabs[i].badge != null)
            {
                Image badge = UIFactory.Box(button.transform, UIFactory.Red, "Badge");
                RectTransform rect = badge.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(46f, 46f);
                rect.anchoredPosition = new Vector2(-10f, -8f);
                TextMeshProUGUI count = UIFactory.Label(badge.transform, string.Empty, 26f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                UIFactory.Fill(count.rectTransform);
                badges.Add((tabs[i], badge, count));
            }
        }

        current.Build(content);
        RefreshBadges();
    }

    public override void Refresh()
    {
        current?.Refresh();
        RefreshBadges();
    }

    private void RefreshBadges()
    {
        foreach (var (tab, badge, count) in badges)
        {
            if (badge == null) continue;
            int value = tab.badge();
            badge.gameObject.SetActive(value > 0);
            count.text = value.ToString();
        }
    }

    public override void OnClosed() => current?.OnClosed();
}

/// <summary>Вікна з вкладками, що відкриваються з нижньої панелі.</summary>
public static class TabbedWindows
{
    public const int RewardsDaily = 0;
    public const int RewardsQuests = 1;
    public const int RewardsAchievements = 2;

    /// <summary>Скільки нагород чекає у вікні «Нагороди» (значок на кнопці нижньої панелі).</summary>
    public static int RewardsClaimable() =>
        DailyClaimable() + Quests.ClaimableCount() + MetaProgress.ClaimableCount();

    private static int DailyClaimable() => (DailyReward.CanClaim ? 1 : 0) + (Monetization.GemCardCanClaim ? 1 : 0);

    /// <summary>Нагороди: щоденна нагорода, завдання, досягнення. Без startTab відкривається вкладка, де є що забрати.</summary>
    public static TabbedWindow Rewards(int startTab = -1)
    {
        if (startTab < 0)
            startTab = DailyClaimable() > 0 ? RewardsDaily
                : Quests.ClaimableCount() > 0 ? RewardsQuests
                : MetaProgress.ClaimableCount() > 0 ? RewardsAchievements
                : RewardsQuests;

        return new TabbedWindow("title_rewards", new List<TabbedWindow.Tab>
        {
            new TabbedWindow.Tab { labelKey = "rewards_tab_daily", create = () => new DailyWindow(), badge = DailyClaimable },
            new TabbedWindow.Tab { labelKey = "rewards_tab_quests", create = () => new QuestsWindow(), badge = Quests.ClaimableCount },
            new TabbedWindow.Tab { labelKey = "rewards_tab_achievements", create = () => new AchievementsWindow(), badge = MetaProgress.ClaimableCount }
        }, startTab);
    }

    /// <summary>Престиж і магазин престижу.</summary>
    public static TabbedWindow Prestige(int startTab = 0) =>
        new TabbedWindow("title_prestige", new List<TabbedWindow.Tab>
        {
            new TabbedWindow.Tab { labelKey = "prestige_tab_reset", create = () => new PrestigeWindow() },
            new TabbedWindow.Tab { labelKey = "prestige_tab_shop", create = () => new PrestigeShopWindow(), badge = PrestigeShop.AffordableCount }
        }, startTab);
}
