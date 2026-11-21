using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вікна, що замінили панелі сцен (охоронець, зек, налаштування, офлайн-дохід) — у тому самому стилі, що й решта вікон.

// ======================================================================
// Покращення охоронця
// ======================================================================

public class GuardUpgradeWindow : MetaWindow
{
    private readonly GuardController guard;
    private TextMeshProUGUI level;
    private TextMeshProUGUI stats;
    private Button upgrade;
    private TextMeshProUGUI upgradePrice;
    private Button fire;
    private float fireConfirmUntil;

    public GuardUpgradeWindow(GuardController guard)
    {
        this.guard = guard;
    }

    public GuardController Guard => guard;

    public override string TitleKey => "title_guard";

    public override void Build(RectTransform content)
    {
        if (guard == null || guard.Data == null) return;

        GuardDataSO data = guard.Data;
        bool starter = GuardHire.Instance != null ? GuardHire.Instance.IsUnlimited(data) : GuardCards.IsStarter(data);
        Color rarityColor = starter ? UIFactory.Gray : UIFactory.RarityColor(data.rarity);
        GuardLevelData current = guard.CurrentLevel;

        UIFactory.HeaderCard(content, current.uiIcon != null ? current.uiIcon : current.worldSprite, data.tint, rarityColor, 260f,
            out RectTransform info);

        TextMeshProUGUI name = UIFactory.Label(info, data.DisplayName, 46f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(name, -1, 64f);
        TextMeshProUGUI rarity = UIFactory.Label(info, starter ? L("ui_base") : L("rarity_" + data.rarity), 30f, rarityColor,
            TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(rarity, -1, 44f);
        level = UIFactory.Label(info, string.Empty, 34f, UIFactory.Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(level, -1, 50f);

        Image statsBox = UIFactory.Box(content, UIFactory.PanelLight, "Stats");
        UIFactory.Size(statsBox, -1, 190f);
        stats = UIFactory.Label(statsBox.transform, string.Empty, 36f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
        UIFactory.Stretch(stats.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 14f), new Vector2(-28f, -14f));

        upgrade = UIFactory.PriceButton(content, UIFactory.CoinIcon, string.Empty, UIFactory.Green, OnUpgrade, 40f);
        UIFactory.Size(upgrade, -1, 130f);
        upgradePrice = upgrade.GetComponentInChildren<TextMeshProUGUI>();
        AffordableTint.Attach(upgrade, () => guard == null || !guard.CanUpgrade ||
            (EconomyManager.Instance != null && EconomyManager.Instance.money >= GuardUpgradeUI.GetUpgradeCost(guard)));

        fire = UIFactory.Button(content, string.Empty, UIFactory.Red, OnFire, 32f);
        UIFactory.Size(fire, -1, 100f);
    }

    private void OnUpgrade()
    {
        if (guard == null || !guard.CanUpgrade) return;
        if (!GuardUpgradeUI.TryUpgrade(guard))
        {
            MetaUI.Toast(L("toast_no_money"));
            return;
        }
        if (upgrade != null) Feedback.Punch(upgrade.transform, 0.08f);
        Refresh();
    }

    private void OnFire()
    {
        if (guard == null) return;
        if (Time.unscaledTime > fireConfirmUntil)
        {
            fireConfirmUntil = Time.unscaledTime + 3f;
            Feedback.Tap(fire.transform);
            Refresh();
            return;
        }

        MetaUI.Close();
        GuardUpgradeUI.Fire(guard);
    }

    public override void Refresh()
    {
        if (guard == null || guard.Data == null)
        {
            MetaUI.Close();
            return;
        }
        if (level == null) return;

        GuardLevelData current = guard.CurrentLevel;
        level.text = L("guard_level", guard.CurrentLevelIndex + 1) + " / " + guard.Data.MaxLevel;

        if (guard.CanUpgrade)
        {
            GuardLevelData next = guard.NextLevel;
            stats.text = L("guard_stats", Percent(current.EscapeChance01), Percent(next.EscapeChance01),
                current.SpeedMultiplier.ToString("0.##"), next.SpeedMultiplier.ToString("0.##"));
            upgradePrice.text = L("ui_upgrade_for", NumberFormatter.Format(GuardUpgradeUI.GetUpgradeCost(guard)));
            upgrade.interactable = true;
        }
        else
        {
            stats.text = L("guard_stats_max", Percent(current.EscapeChance01), current.SpeedMultiplier.ToString("0.##"));
            upgradePrice.text = L("ui_max");
            upgrade.interactable = false;
        }

        UIFactory.SetButtonText(fire, Time.unscaledTime <= fireConfirmUntil ? L("guard_fire_confirm") : L("guard_fire"));
    }
}

// ======================================================================
// Покращення зека
// ======================================================================

public class ZekUpgradeWindow : MetaWindow
{
    private readonly ZekWorker zek;
    private TextMeshProUGUI name;
    private TextMeshProUGUI level;
    private TextMeshProUGUI info;
    private TextMeshProUGUI traitInfo;
    private Image traitFrame;
    private Button upgrade;
    private TextMeshProUGUI upgradePrice;
    private Button reroll;
    private float rerollConfirmUntil;

    public ZekUpgradeWindow(ZekWorker zek)
    {
        this.zek = zek;
    }

    public ZekWorker Zek => zek;

    public override string TitleKey => "title_zek";

    public override void Build(RectTransform content)
    {
        if (zek == null) return;

        SpriteRenderer sprite = zek.GetComponent<SpriteRenderer>();
        Sprite icon = ZekAnimationSet.Default != null && ZekAnimationSet.Default.icon != null
            ? ZekAnimationSet.Default.icon
            : sprite != null ? sprite.sprite : null;

        UIFactory.HeaderCard(content, icon, Color.white, UIFactory.Gold, 260f, out RectTransform header);
        name = UIFactory.Label(header, string.Empty, 44f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(name, -1, 64f);
        level = UIFactory.Label(header, string.Empty, 34f, UIFactory.Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(level, -1, 50f);

        Image infoBox = UIFactory.Box(content, UIFactory.PanelLight, "Info");
        UIFactory.Size(infoBox, -1, 230f);
        info = UIFactory.Label(infoBox.transform, string.Empty, 36f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
        UIFactory.Stretch(info.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 14f), new Vector2(-28f, -14f));

        // Риса характеру: назва кольором рідкості, опис і бонуси
        if (GameBalance.Default.zekTraits != null && GameBalance.Default.zekTraits.Length > 0)
        {
            traitFrame = UIFactory.Box(content, UIFactory.Gray, "Trait");
            UIFactory.Size(traitFrame, -1, 220f);
            Image inner = UIFactory.Box(traitFrame.transform, UIFactory.PanelLight, "Inner");
            UIFactory.Stretch(inner.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            traitInfo = UIFactory.Label(inner.transform, string.Empty, 32f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
            UIFactory.Stretch(traitInfo.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 10f), new Vector2(-24f, -10f));
        }

        upgrade = UIFactory.PriceButton(content, UIFactory.CoinIcon, string.Empty, UIFactory.Green, OnUpgrade, 40f);
        UIFactory.Size(upgrade, -1, 130f);
        upgradePrice = upgrade.GetComponentInChildren<TextMeshProUGUI>();
        AffordableTint.Attach(upgrade, () => !ZekUpgradeUI.CanUpgrade(zek) ||
            (EconomyManager.Instance != null && EconomyManager.Instance.money >= ZekUpgradeUI.GetUpgradeCost(zek)));

        if (traitInfo != null && !TutorialManager.IsActive)
        {
            int cost = GameBalance.Default.traitRerollGems;
            reroll = UIFactory.PriceButton(content, UIFactory.GemIcon, string.Empty, UIFactory.Blue, OnReroll, 32f);
            UIFactory.Size(reroll, -1, 110f);
            AffordableTint.Attach(reroll, AffordableTint.Gems(() => cost));
        }
    }

    // Нова випадкова риса за кристали (з підтвердженням другим натисканням)
    private void OnReroll()
    {
        if (zek == null) return;
        if (Time.unscaledTime > rerollConfirmUntil)
        {
            rerollConfirmUntil = Time.unscaledTime + 3f;
            Feedback.Tap(reroll.transform);
            Refresh();
            return;
        }

        rerollConfirmUntil = 0f;
        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGems(GameBalance.Default.traitRerollGems))
        {
            MetaUI.Toast(L("toast_no_gems"));
            return;
        }

        ZekTraitSO next = ZekTraitSO.PickRandom(zek.trait);
        zek.SetTrait(next);
        Feedback.Purchase(traitFrame != null ? traitFrame.transform : null);
        GameAnalytics.Event("zek_trait_rerolled", ("trait", next != null ? next.name : string.Empty));
        if (next != null) MetaUI.Toast(L("toast_trait_new", next.DisplayName));
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        Refresh();
    }

    private void OnUpgrade()
    {
        if (!ZekUpgradeUI.CanUpgrade(zek)) return;
        if (!ZekUpgradeUI.TryUpgrade(zek))
        {
            MetaUI.Toast(L("toast_no_money"));
            return;
        }
        if (upgrade != null) Feedback.Punch(upgrade.transform, 0.08f);
        Refresh();
    }

    public override void Refresh()
    {
        if (zek == null)
        {
            MetaUI.Close();
            return;
        }
        if (info == null) return;

        ZekLevelsData database = ZekUpgradeUI.Database;
        if (database == null || database.MaxLevel == 0) return;

        var stats = database.levels[Mathf.Clamp(zek.level - 1, 0, database.MaxLevel - 1)];
        ZekTraitSO trait = zek.trait;
        name.text = trait != null ? trait.DisplayName : stats.levelName;
        name.color = trait != null ? UIFactory.RarityColor(trait.rarity) : UIFactory.Text;
        level.text = L("zek_level", zek.level) + " / " + database.MaxLevel;
        info.text = L("zek_info", stats.moveSpeed, zek.EffectiveCapacity, stats.chopDuration, PrisonResources.Current.ColoredName);

        if (traitInfo != null)
        {
            if (traitFrame != null) traitFrame.color = trait != null ? UIFactory.RarityColor(trait.rarity) : UIFactory.Gray;
            string rarity = trait != null ? L("rarity_" + trait.rarity) : string.Empty;
            string description = trait != null ? trait.Description : string.Empty;
            traitInfo.text = trait == null ? L("trait_fx_none")
                : "<b>" + L("trait_label") + ":</b> " + trait.DisplayName + "  <size=75%>(" + rarity + ")</size>\n" +
                  (string.IsNullOrEmpty(description) ? string.Empty : "<size=85%><color=#C8B89E>" + description + "</color></size>\n") +
                  "<size=85%>" + trait.EffectSummary() + "</size>";
        }

        if (reroll != null)
        {
            bool confirming = Time.unscaledTime <= rerollConfirmUntil;
            TextMeshProUGUI rerollLabel = reroll.GetComponentInChildren<TextMeshProUGUI>();
            if (rerollLabel != null)
                rerollLabel.text = confirming ? L("trait_reroll_confirm", GameBalance.Default.traitRerollGems)
                                              : L("trait_reroll", GameBalance.Default.traitRerollGems);
        }

        bool canUpgrade = ZekUpgradeUI.CanUpgrade(zek);
        upgrade.interactable = canUpgrade;
        upgradePrice.text = canUpgrade
            ? L("ui_upgrade_for", NumberFormatter.Format(ZekUpgradeUI.GetUpgradeCost(zek)))
            : L("ui_max");
    }
}

// ======================================================================
// Згода з політикою конфіденційності (перший запуск)
// ======================================================================

public class ConsentWindow : MetaWindow
{
    public override string TitleKey => "title_privacy";
    public override bool RequiresPrison => false;
    public override bool Closable => false;

    public override void Build(RectTransform content)
    {
        Paragraph(content, L("privacy_intro"), 34f, UIFactory.Text);
        Paragraph(content, L("privacy_details"), 28f);

        Button read = UIFactory.Button(content, L("privacy_read"), UIFactory.Blue, PrivacyConsent.OpenPolicy, 34f);
        UIFactory.Size(read, -1, 110f);

        Button accept = UIFactory.Button(content, L("privacy_accept"), UIFactory.Green, OnAccept, 40f);
        UIFactory.Size(accept, -1, 130f);
    }

    private static void OnAccept()
    {
        PrivacyConsent.Accept();
        MetaUI.Close();
    }
}

// ======================================================================
// Зек утік: повернути за рекламу
// ======================================================================

public class EscapeOfferWindow : MetaWindow
{
    private readonly ZekWorker zek;
    private readonly int lostLevel;
    private readonly int newcomerLevel;
    private Button adButton;

    public EscapeOfferWindow(ZekWorker zek, int lostLevel)
    {
        this.zek = zek;
        this.lostLevel = lostLevel;
        newcomerLevel = zek != null ? zek.level : 1;
    }

    public override string TitleKey => "title_escape";

    // Щоб не закрити пропозицію випадковим дотиком — лише хрестиком або кнопкою «Ні»
    public override bool CloseOnOutsideTap => false;

    // Платимо лише за втрачені рівні (новачок приходить не з нуля)
    private int GemCost => Mathf.Max(1, GameBalance.Default.escapeReturnGemsPerLevel * Mathf.Max(1, lostLevel - newcomerLevel));

    public override void Build(RectTransform content)
    {
        SpriteRenderer sprite = zek != null ? zek.GetComponent<SpriteRenderer>() : null;
        Sprite icon = ZekSkins.Animations != null && ZekSkins.Animations.icon != null
            ? ZekSkins.Animations.icon
            : sprite != null ? sprite.sprite : null;

        UIFactory.HeaderCard(content, icon, ZekSkins.Tint, UIFactory.Red, 240f, out RectTransform info);
        TextMeshProUGUI title = UIFactory.Label(info, L("escape_title"), 44f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(title, -1, 64f);
        TextMeshProUGUI lost = UIFactory.Label(info, L("escape_lost_level", lostLevel, newcomerLevel), 32f, UIFactory.Gold, TextAlignmentOptions.MidlineLeft);
        UIFactory.Size(lost, -1, 90f);

        Paragraph(content, L("escape_offer"), 32f, UIFactory.Text);

        if (BuildFlavor.AdsEnabled)
        {
            adButton = UIFactory.Button(content, Monetization.AdLabel("escape_return_ad"), UIFactory.Green, OnWatchAd, 38f);
            UIFactory.Size(adButton, -1, 130f);
        }

        int gemCost = GemCost;
        Button gems = UIFactory.PriceButton(content, UIFactory.GemIcon, gemCost.ToString(), UIFactory.Blue, OnPayGems, 38f);
        UIFactory.Size(gems, -1, 130f);
        AffordableTint.Attach(gems, AffordableTint.Gems(() => gemCost));

        Button skip = UIFactory.Button(content, L("escape_skip"), UIFactory.Gray, MetaUI.Close, 32f);
        UIFactory.Size(skip, -1, 100f);
    }

    private void OnWatchAd()
    {
        Ads.ShowRewarded("zek_return", rewarded =>
        {
            if (!rewarded) return;
            Return("ad");
        });
    }

    private void OnPayGems()
    {
        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGems(GemCost))
        {
            MetaUI.Toast(L("toast_no_gems"));
            return;
        }
        Feedback.Purchase(null);
        Return("gems");
    }

    private void Return(string method)
    {
        if (zek != null) zek.RestoreLevel(lostLevel);
        GameAnalytics.Event("zek_returned", ("level", lostLevel), ("method", method));
        MetaUI.Toast(L("toast_zek_returned", lostLevel));
        MetaUI.Close();
    }

    public override void Refresh()
    {
        if (zek == null) MetaUI.Close();
        else if (adButton != null) adButton.interactable = Ads.IsReady;
    }
}

// ======================================================================
// Налаштування
// ======================================================================

public class SettingsWindow : MetaWindow
{
    private Button vibration;
    private Button googlePlay;
    private Button reset;
    private float resetConfirmUntil;

    public override string TitleKey => "ui_settings_title";
    public override bool RequiresPrison => false;

    // Налаштування закриваються лише хрестиком: повзунки звуку легко «промахнути» повз вікно
    public override bool CloseOnOutsideTap => false;

    public override void Build(RectTransform content)
    {
        AddSlider(content, "ui_music", GameAudioSettings.MusicVolume, GameAudioSettings.SetMusicVolume);
        AddSlider(content, "ui_sfx", GameAudioSettings.SfxVolume, GameAudioSettings.SetSfxVolume);

        vibration = UIFactory.Button(content, string.Empty, UIFactory.PanelLight, OnVibration, 34f);
        UIFactory.Size(vibration, -1, 110f);

        TextMeshProUGUI languageTitle = UIFactory.Label(content, L("ui_language"), 34f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(languageTitle, -1, 60f);
        RectTransform languages = null;
        int inRow = 0;
        foreach (GameLanguage language in Enum.GetValues(typeof(GameLanguage)))
        {
            if (languages == null || inRow == 4)
            {
                languages = UIFactory.HRow(content, 14f, new RectOffset(), TextAnchor.MiddleCenter);
                languages.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
                UIFactory.Size(languages, -1, 100f);
                inRow = 0;
            }
            inRow++;
            GameLanguage captured = language;
            bool selected = language == LocalizationManager.CurrentLanguage;
            Button button = UIFactory.Button(languages, LocalizationManager.GetLanguageName(language),
                selected ? UIFactory.Green : UIFactory.PanelLight, () => OnLanguage(captured), 30f);
            UIFactory.Size(button, -1, -1, 1f);
        }

        if (BuildFlavor.GooglePlayEnabled)
        {
            googlePlay = UIFactory.Button(content, string.Empty, UIFactory.Green, OnGooglePlay, 34f);
            UIFactory.Size(googlePlay, -1, 110f);
        }

        Button promo = UIFactory.Button(content, L("ui_promo_code"), UIFactory.Gold, () =>
        {
            Feedback.Tap(null);
            MetaUI.Open(new PromoCodeWindow());
        }, 34f);
        UIFactory.Size(promo, -1, 110f);

        Button privacy = UIFactory.Button(content, L("ui_privacy"), UIFactory.Blue, SettingsUI.OpenPrivacyUrl, 34f);
        UIFactory.Size(privacy, -1, 110f);

        reset = UIFactory.Button(content, string.Empty, UIFactory.Red, OnReset, 34f);
        UIFactory.Size(reset, -1, 110f);
    }

    private static void AddSlider(RectTransform content, string titleKey, float value, Action<float> onChanged)
    {
        Image box = UIFactory.Box(content, UIFactory.PanelLight, "Volume_" + titleKey);
        UIFactory.Size(box, -1, 170f);
        RectTransform column = UIFactory.VList(box.transform, 6f, new RectOffset(28, 28, 14, 14));
        UIFactory.Fill(column);

        TextMeshProUGUI title = UIFactory.Label(column, L(titleKey), 34f, UIFactory.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(title, -1, 54f);
        UIFactory.Slider(column, value, v => onChanged(v));
    }

    private void OnVibration()
    {
        Feedback.VibrationEnabled = !Feedback.VibrationEnabled;
        Feedback.Tap(vibration.transform);
        Refresh();
    }

    private void OnGooglePlay()
    {
        if (GooglePlayLogin.IsBusy) return;
        if (GooglePlayLogin.IsLinked)
        {
            MetaUI.Toast(L("toast_gp_already"));
            return;
        }
        if (!GooglePlayLogin.IsAvailable)
        {
            MetaUI.Toast(L("toast_gp_unavailable"));
            return;
        }

        Feedback.Tap(googlePlay.transform);
        GooglePlayLogin.Connect((ok, messageKey) =>
        {
            MetaUI.Toast(L(messageKey));
            Refresh();
        });
        Refresh();
    }

    private void OnLanguage(GameLanguage language)
    {
        LocalizationManager.SetLanguage(language);
        MetaUI.Rebuild();
    }

    private void OnReset()
    {
        if (Time.unscaledTime > resetConfirmUntil)
        {
            resetConfirmUntil = Time.unscaledTime + 3f;
            Feedback.Tap(reset.transform);
            Refresh();
            return;
        }

        MetaUI.Close();
        SettingsUI.ResetProgress();
    }

    public override void Refresh()
    {
        if (vibration == null) return;
        UIFactory.SetButtonText(vibration, L("ui_vibration", Feedback.VibrationEnabled ? L("ui_on") : L("ui_off")));

        if (googlePlay != null)
        {
            string name = GooglePlayLogin.PlayerName;
            string label = GooglePlayLogin.IsBusy ? L("gp_connecting")
                : GooglePlayLogin.IsLinked ? L("gp_connected", string.IsNullOrEmpty(name) ? "Google Play" : name)
                : L("gp_connect");
            UIFactory.SetButtonText(googlePlay, label);
            googlePlay.interactable = !GooglePlayLogin.IsBusy;
            googlePlay.targetGraphic.color = GooglePlayLogin.IsLinked ? UIFactory.PanelLight : UIFactory.Green;
        }
        UIFactory.SetButtonText(reset, Time.unscaledTime <= resetConfirmUntil ? L("ui_reset_confirm") : L("ui_reset"));
    }
}

// ======================================================================
// Офлайн-дохід
// ======================================================================

public class OfflineEarningsWindow : MetaWindow
{
    private readonly OfflineEarningsManager manager;
    private readonly TimeSpan timeAway;
    private TextMeshProUGUI amount;
    private Button ad;

    public OfflineEarningsWindow(OfflineEarningsManager manager, TimeSpan timeAway)
    {
        this.manager = manager;
        this.timeAway = timeAway;
    }

    public override string TitleKey => "title_offline";
    public override bool RequiresPrison => false;

    public override void Build(RectTransform content)
    {
        TextMeshProUGUI welcome = Paragraph(content, L("offline_welcome", (int)timeAway.TotalHours, timeAway.Minutes), 36f, UIFactory.Text);
        welcome.alignment = TextAlignmentOptions.Center;

        Image box = UIFactory.Box(content, UIFactory.PanelLight, "Amount");
        UIFactory.Size(box, -1, 200f);
        RectTransform row = UIFactory.HRow(box.transform, 16f, new RectOffset(20, 20, 10, 10), TextAnchor.MiddleCenter);
        UIFactory.Fill(row);
        UIFactory.Icon(row, UIFactory.CoinIcon, 110f);
        amount = UIFactory.Label(row, string.Empty, 72f, UIFactory.Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        amount.enableAutoSizing = false;
        amount.textWrappingMode = TextWrappingModes.NoWrap;

        Button collect = UIFactory.Button(content, L("offline_collect"), UIFactory.Green, () => manager.CollectNormal(), 40f);
        UIFactory.Size(collect, -1, 130f);

        RectTransform doubles = UIFactory.HRow(content, 16f, new RectOffset(), TextAnchor.MiddleCenter);
        doubles.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        UIFactory.Size(doubles, -1, 120f);

        if (BuildFlavor.AdsEnabled)
        {
            ad = UIFactory.Button(doubles, Monetization.AdLabel("offline_double_ad"), UIFactory.Blue, () => manager.DoubleWithAd(), 30f);
            UIFactory.Size(ad, -1, -1, 1f);
        }

        int gemsCost = GameBalance.Default.offlineDoubleGemsCost;
        Button gems = UIFactory.PriceButton(doubles, UIFactory.GemIcon, gemsCost + "  x2", UIFactory.Blue, () => manager.DoubleWithGems(), 34f);
        UIFactory.Size(gems, -1, -1, 1f);
        AffordableTint.Attach(gems, AffordableTint.Gems(() => gemsCost));
    }

    public override void Refresh()
    {
        if (amount == null || manager == null) return;
        amount.text = NumberFormatter.Format(manager.PendingEarnings);
        if (ad != null) ad.interactable = Ads.IsReady;
    }

    // Закрили хрестиком чи дотиком повз вікно — гроші однаково зараховуються (без подвоєння)
    public override void OnClosed()
    {
        if (manager != null) manager.CollectNormal();
    }
}
