using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Перебудовує верхню панель під стиль вікон: темна панель із заокругленими кутами,
/// гроші / кристали / зеки — у «плашках» з іконкою, кнопки карти й налаштувань — кольорові квадрати.
/// Працює з об'єктами панелі за назвами (ImageMoney, TextMoney, ImageGems, ...). Чого немає — пропускається.
/// Розміри — в одиницях Canvas панелі (ширина 800).
/// </summary>
public static class TopBarStyle
{
    private const float Inset = 10f;
    private const float Height = 320f;
    private const float Padding = 16f;
    private const float RowHeight = 136f;
    private const float Gap = 12f;
    private const float IconSize = 96f;

    private static readonly Color ChipColor = new Color(0.3f, 0.23f, 0.17f, 1f);

    private const string MapFrameName = "FrameMap";

    /// <summary>Чи вже застосовано стиль (наприклад, у редакторі — тоді він збережений у сцені).</summary>
    public static bool IsApplied(Transform root) => Find<RectTransform>(root, "ChipMoney") != null;

    /// <summary>Застосовує стиль, сам знаходячи кнопки за назвами (для редакторського скрипта).</summary>
    public static GameObject Apply(Transform root)
    {
        Button settings = Find<Button>(root, "ButtonSettings");
        Button map = Find<Button>(root, "ButtonEarth");
        return Apply(root, settings, map != null ? map.gameObject : null);
    }

    /// <summary>
    /// Повертає рамку кнопки карти (щоб ховати її разом із кнопкою) або null.
    /// Якщо стиль уже застосовано, нічого не змінює.
    /// </summary>
    public static GameObject Apply(Transform root, Button settingsButton, GameObject mapButton)
    {
        if (IsApplied(root))
        {
            RectTransform existing = Find<RectTransform>(root, MapFrameName);
            return existing != null ? existing.gameObject : null;
        }

        Image panel = FindPanel(root);
        if (panel == null) return null;

        RectTransform panelRect = panel.rectTransform;
        panel.sprite = UIFactory.Rounded;
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 1f;
        panel.color = UIFactory.Panel;
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.offsetMin = new Vector2(Inset, -(Inset + Height));
        panelRect.offsetMax = new Vector2(-Inset, -Inset);

        float buttonsWidth = RowHeight * 2f + Gap;
        float row1Top = -Padding;
        float row2Top = -(Padding + RowHeight + Gap);

        // Гроші — широка плашка в першому рядку, під сумою ще поміститься дохід за секунду
        RectTransform money = Chip(panelRect, "ChipMoney", new Vector2(0f, 1f), new Vector2(1f, 1f),
            Padding, -(Padding + buttonsWidth + Padding), row1Top);
        Place(Find<Image>(root, "ImageMoney"), Find<TextMeshProUGUI>(root, "TextMoney"), money, true);

        // Кристали й зеки — по половині другого рядка
        RectTransform gems = Chip(panelRect, "ChipGems", new Vector2(0f, 1f), new Vector2(0.5f, 1f),
            Padding, -Gap * 0.5f, row2Top);
        Place(Find<Image>(root, "ImageGems"), Find<TextMeshProUGUI>(root, "TextGems"), gems, false);

        RectTransform prisoners = Chip(panelRect, "ChipPrisoners", new Vector2(0.5f, 1f), new Vector2(1f, 1f),
            Gap * 0.5f, -Padding, row2Top);
        Place(Find<Image>(root, "ImagePrisoners"), Find<TextMeshProUGUI>(root, "TextPrisoners"), prisoners, false);

        // Кнопки праворуч у першому рядку
        if (settingsButton != null) Frame(panelRect, settingsButton.transform, "FrameSettings", UIFactory.PanelLight, -Padding, row1Top);
        GameObject mapFrame = null;
        if (mapButton != null)
            mapFrame = Frame(panelRect, mapButton.transform, MapFrameName, UIFactory.Blue, -(Padding + RowHeight + Gap), row1Top);

        return mapFrame;
    }

    private static Image FindPanel(Transform root)
    {
        // Фон панелі — дочірній об'єкт з Image, у якому лежать іконки (у сцені він теж називається PanelTop)
        foreach (Image image in root.GetComponentsInChildren<Image>(true))
            if (image.transform != root && image.transform.Find("ImageMoney") != null) return image;
        return null;
    }

    private static T Find<T>(Transform root, string name) where T : Component
    {
        foreach (T component in root.GetComponentsInChildren<T>(true))
            if (component.name == name) return component;
        return null;
    }

    private static RectTransform Chip(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        float left, float right, float top)
    {
        Image chip = UIFactory.Box(parent, ChipColor, name);
        chip.transform.SetSiblingIndex(0);
        RectTransform rect = chip.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, top - RowHeight);
        rect.offsetMax = new Vector2(right, top);
        return rect;
    }

    private static void Place(Image icon, TextMeshProUGUI text, RectTransform chip, bool leaveRoomBelow)
    {
        if (icon != null)
        {
            RectTransform iconRect = icon.rectTransform;
            iconRect.SetParent(chip, false);
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(IconSize, IconSize);
            iconRect.anchoredPosition = new Vector2(Padding, 0f);
            icon.preserveAspect = true;
        }

        if (text != null)
        {
            RectTransform textRect = text.rectTransform;
            textRect.SetParent(chip, false);
            textRect.anchorMin = new Vector2(0f, leaveRoomBelow ? 0.42f : 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.offsetMin = new Vector2(Padding * 2f + IconSize, leaveRoomBelow ? 0f : 8f);
            textRect.offsetMax = new Vector2(-Padding, leaveRoomBelow ? -6f : -8f);

            text.alignment = leaveRoomBelow ? TextAlignmentOptions.BottomLeft : TextAlignmentOptions.MidlineLeft;
            text.fontStyle = FontStyles.Bold;
            text.color = UIFactory.Text;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSize = 56f;
            text.fontSizeMax = 56f;
            text.fontSizeMin = 24f;
            text.enableAutoSizing = true;
        }
    }

    private static GameObject Frame(RectTransform parent, Transform button, string name, Color color, float right, float top)
    {
        Image frame = UIFactory.Box(parent, color, name);
        RectTransform rect = frame.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = new Vector2(RowHeight, RowHeight);
        rect.anchoredPosition = new Vector2(right, top);

        var buttonRect = (RectTransform)button;
        buttonRect.SetParent(rect, false);
        UIFactory.Stretch(buttonRect, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -12f));
        Image icon = button.GetComponent<Image>();
        if (icon != null) icon.preserveAspect = true;
        return frame.gameObject;
    }
}
