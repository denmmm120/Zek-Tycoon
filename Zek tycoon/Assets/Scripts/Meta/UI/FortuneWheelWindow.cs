using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Вікно колеса фортуни: колесо з анімацією, кнопки «Безкоштовно» / «За кристали» і таблиця шансів.</summary>
public class FortuneWheelWindow : MetaWindow
{
    private const float WheelSize = 620f;
    private const float SpinSeconds = 4f;

    private RectTransform wheel;
    private Button freeButton;
    private Button paidButton;
    private TextMeshProUGUI resultLabel;
    private bool spinning;
    private float currentAngle;

    public override string TitleKey => "wheel_title";
    public override bool RequiresPrison => false;
    public override bool CloseOnOutsideTap => !spinning;
    public override bool Closable => !spinning; // поки колесо крутиться, вікно не закривається

    public override void Build(RectTransform content)
    {
        // Виграш, що лишився з минулого разу (гру закрили, поки колесо крутилося)
        string pending = FortuneWheel.ClaimPending();
        if (!string.IsNullOrEmpty(pending)) MetaUI.Toast(LocalizationManager.Get("wheel_won", pending));

        BuildWheel(content);

        resultLabel = Paragraph(content, string.Empty, 40f, UIFactory.Gold);
        resultLabel.alignment = TextAlignmentOptions.Center;
        resultLabel.fontStyle = FontStyles.Bold;

        RectTransform buttons = UIFactory.HRow(content, 16f, new RectOffset(), TextAnchor.MiddleCenter);
        buttons.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        UIFactory.Size(buttons, -1, 130f);

        freeButton = UIFactory.Button(buttons, string.Empty, UIFactory.Green, () => OnSpin(true), 34f);
        UIFactory.Size(freeButton, -1, -1, 1f);

        int cost = FortuneWheel.SpinCost;
        paidButton = UIFactory.PriceButton(buttons, UIFactory.GemIcon, cost.ToString(), UIFactory.Blue, () => OnSpin(false), 38f);
        UIFactory.Size(paidButton, -1, -1, 1f);
        AffordableTint.Attach(paidButton, AffordableTint.Gems(() => cost));

        BuildOdds(content);
    }

    private void BuildWheel(RectTransform content)
    {
        // Рамка фіксованої висоти, в центрі — колесо і стрілка над ним
        RectTransform holder = UIFactory.Node("WheelHolder", content);
        UIFactory.Size(holder, -1, WheelSize + 60f);

        Image wheelImage = UIFactory.Icon(holder, FortuneWheel.WheelSprite, WheelSize);
        wheelImage.name = "Wheel";
        wheel = wheelImage.rectTransform;
        wheel.anchorMin = wheel.anchorMax = new Vector2(0.5f, 0.5f);
        wheel.pivot = new Vector2(0.5f, 0.5f);
        wheel.anchoredPosition = new Vector2(0f, -20f);
        wheel.sizeDelta = new Vector2(WheelSize, WheelSize);
        wheel.localEulerAngles = new Vector3(0f, 0f, currentAngle);

        // Підписи секторів обертаються разом із колесом
        WheelPrizeDef[] prizes = FortuneWheel.Prizes;
        float step = 360f / Mathf.Max(1, prizes.Length);
        for (int i = 0; i < prizes.Length; i++)
        {
            if (prizes[i] == null) continue;
            float angle = (i + 0.5f) * step;
            RectTransform slot = UIFactory.Node("Prize_" + i, wheel);
            slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
            slot.sizeDelta = new Vector2(150f, 110f);
            float radians = angle * Mathf.Deg2Rad;
            slot.anchoredPosition = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)) * WheelSize * 0.32f;
            slot.localEulerAngles = new Vector3(0f, 0f, angle);
            BuildPrizeLabel(slot, prizes[i]);
        }

        // Стрілка-вказівник угорі (квадрат, повернутий на 45°, наполовину схований під рамкою)
        Image pointer = UIFactory.Box(holder, UIFactory.Red, "Pointer");
        RectTransform pointerRect = pointer.rectTransform;
        pointerRect.anchorMin = pointerRect.anchorMax = new Vector2(0.5f, 0.5f);
        pointerRect.sizeDelta = new Vector2(64f, 64f);
        pointerRect.anchoredPosition = new Vector2(0f, -20f + WheelSize * 0.5f + 6f);
        pointerRect.localEulerAngles = new Vector3(0f, 0f, 45f);
    }

    private static void BuildPrizeLabel(RectTransform slot, WheelPrizeDef prize)
    {
        RectTransform column = UIFactory.VList(slot, 2f, new RectOffset(), "Column");
        UIFactory.Fill(column);
        column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        column.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;

        Sprite icon = prize.type == WheelPrizeType.Coins ? UIFactory.CoinIcon
            : prize.type == WheelPrizeType.Gems ? UIFactory.GemIcon : null;
        if (icon != null) UIFactory.Icon(column, icon, 50f);

        TextMeshProUGUI label = UIFactory.Label(column, ShortLabel(prize), 30f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.outlineWidth = 0.2f;
        label.outlineColor = new Color32(40, 25, 10, 255);
        UIFactory.Size(label, 150f, 44f);
    }

    private static string ShortLabel(WheelPrizeDef prize)
    {
        switch (prize.type)
        {
            // Сума в доларах (з урахуванням поточного доходу), а не «години доходу»
            case WheelPrizeType.Coins: return "$" + NumberFormatter.Format(FortuneWheel.CoinsFor(prize));
            case WheelPrizeType.Gems: return "+" + Mathf.RoundToInt(prize.amount);
            case WheelPrizeType.Boost: return LocalizationManager.Get("wheel_short_boost_" + prize.boostId);
            case WheelPrizeType.Skin: return LocalizationManager.Get("wheel_short_skin");
            default: return "XP";
        }
    }

    // Таблиця шансів — обов'язкова для випадкових нагород за кристали
    private static void BuildOdds(RectTransform content)
    {
        TextMeshProUGUI header = UIFactory.Label(content, L("wheel_odds"), 34f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        UIFactory.Size(header, -1, 56f);

        WheelPrizeDef[] prizes = FortuneWheel.Prizes;
        for (int i = 0; i < prizes.Length; i++)
        {
            WheelPrizeDef prize = prizes[i];
            if (prize == null) continue;

            Image row = UIFactory.Box(content, UIFactory.PanelLight, "Odds_" + i);
            UIFactory.Size(row, -1, 76f);
            RectTransform line = UIFactory.HRow(row.transform, 14f, new RectOffset(18, 18, 8, 8));
            UIFactory.Fill(line);

            Image swatch = UIFactory.Box(line, prize.color, "Color");
            UIFactory.Size(swatch, 40f, 40f);
            TextMeshProUGUI name = UIFactory.Label(line, FullLabel(prize), 28f, UIFactory.Text, TextAlignmentOptions.MidlineLeft);
            UIFactory.Size(name, -1, -1, 1f);
            TextMeshProUGUI chance = UIFactory.Label(line, FortuneWheel.ChancePercent(i).ToString("0.#") + "%", 28f,
                UIFactory.Gold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            UIFactory.Size(chance, 120f, -1);
        }
    }

    private static string FullLabel(WheelPrizeDef prize)
    {
        switch (prize.type)
        {
            case WheelPrizeType.Coins: return "+$" + NumberFormatter.Format(FortuneWheel.CoinsFor(prize));
            case WheelPrizeType.Gems: return L("toast_gems", Mathf.RoundToInt(prize.amount));
            case WheelPrizeType.Boost: return L("promo_reward_boost", L("boost_" + prize.boostId));
            case WheelPrizeType.Skin: return L("wheel_prize_skin");
            default: return L("wheel_prize_xp", Mathf.RoundToInt(prize.amount * 100f));
        }
    }

    private void OnSpin(bool free)
    {
        if (spinning) return;

        int index = FortuneWheel.Spin(free);
        if (index < 0)
        {
            MetaUI.Toast(L(free ? "wheel_no_free" : "toast_no_gems"));
            return;
        }

        spinning = true;
        resultLabel.text = string.Empty;
        Feedback.Tap(null);
        Refresh();
        wheel.GetComponent<Image>().StartCoroutine(SpinTo(index));
    }

    private IEnumerator SpinTo(int index)
    {
        int count = Mathf.Max(1, FortuneWheel.Prizes.Length);
        float step = 360f / count;

        // Сектор index має стати під стрілку: колесо повертається за годинниковою стрілкою (кут зменшується)
        float jitter = Random.Range(-0.35f, 0.35f) * step;
        float target = -((index + 0.5f) * step + jitter);
        float start = currentAngle;
        float minEnd = start - 360f * 5f; // щонайменше 5 повних обертів
        float end = target - 360f * Mathf.Ceil((target - minEnd) / 360f);

        float time = 0f;
        float lastTick = start;
        while (time < SpinSeconds)
        {
            if (wheel == null) yield break; // вікно закрили (наприклад, зміна сцени) — виграш видасться при наступному відкритті
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / SpinSeconds);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // швидко на початку, плавна зупинка
            currentAngle = Mathf.LerpUnclamped(start, end, eased);
            wheel.localEulerAngles = new Vector3(0f, 0f, currentAngle);

            if (Mathf.Abs(currentAngle - lastTick) >= step)
            {
                lastTick = currentAngle;
                Feedback.Vibrate(5); // «тріскіт» на кожному секторі
            }
            yield return null;
        }

        currentAngle = Mathf.Repeat(end, 360f);
        wheel.localEulerAngles = new Vector3(0f, 0f, currentAngle);

        string won = FortuneWheel.Claim(index);
        spinning = false;
        if (resultLabel != null) resultLabel.text = L("wheel_won", won);
        Feedback.Purchase(wheel);
        MetaUI.Toast(L("wheel_won", won));
        Refresh();
    }

    public override void Refresh()
    {
        if (freeButton == null) return;

        bool free = FortuneWheel.HasFreeSpin;
        UIFactory.SetButtonText(freeButton, free ? L("wheel_free") : L("wheel_free_in", UIFactory.FormatTime(FortuneWheel.FreeSpinIn)));
        freeButton.interactable = free && !spinning;
        freeButton.targetGraphic.color = free ? UIFactory.Green : UIFactory.Gray;
        paidButton.interactable = !spinning;
    }

    public override void OnClosed()
    {
        // Якщо вікно закрилося під час обертання (зміна сцени), виграш не пропадає — видаємо одразу
        string pending = FortuneWheel.ClaimPending();
        if (!string.IsNullOrEmpty(pending)) MetaUI.Toast(L("wheel_won", pending));
        spinning = false;
    }
}
