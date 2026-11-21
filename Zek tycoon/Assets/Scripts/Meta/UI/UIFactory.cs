using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Збирає елементи інтерфейсу з коду: панелі із заокругленими кутами, тексти, кнопки, списки.</summary>
public static class UIFactory
{
    // Кольори беруться з Assets/Resources/UiTheme.asset — їх можна міняти в інспекторі, навіть під час гри
    public static Color Panel => UiTheme.Current.panel;
    public static Color PanelLight => UiTheme.Current.panelLight;
    public static Color Text => UiTheme.Current.text;
    public static Color TextMuted => UiTheme.Current.textMuted;
    public static Color Green => UiTheme.Current.green;
    public static Color Blue => UiTheme.Current.blue;
    public static Color Gold => UiTheme.Current.gold;
    public static Color Gray => UiTheme.Current.gray;
    public static Color Red => UiTheme.Current.red;

    public static TMP_FontAsset Font;
    public static Sprite GemIcon;
    public static Sprite CoinIcon;

    /// <summary>Спрайт панелей у Resources (створює редакторський скрипт ZekUiStyleEditor). Без нього спрайт малюється в пам'яті.</summary>
    public const string RoundedResource = "UI/RoundedRect";
    public const int RoundedSize = 64;
    public const int RoundedRadius = 22;

    private static Sprite rounded;

    public static Sprite Rounded
    {
        get
        {
            if (rounded == null) rounded = Resources.Load<Sprite>(RoundedResource);
            if (rounded == null) rounded = CreateRoundedSprite(RoundedSize, RoundedRadius);
            return rounded;
        }
    }

    /// <summary>Скидає збережений спрайт (редактор викликає після створення файлу спрайту).</summary>
    public static void ResetRoundedCache() => rounded = null;

    public static Color RarityColor(GuardRarity rarity)
    {
        switch (rarity)
        {
            case GuardRarity.Uncommon: return new Color(0.35f, 0.75f, 0.35f);
            case GuardRarity.Rare: return new Color(0.3f, 0.55f, 0.95f);
            case GuardRarity.Epic: return new Color(0.65f, 0.35f, 0.9f);
            case GuardRarity.Legendary: return new Color(1f, 0.7f, 0.15f);
            default: return new Color(0.6f, 0.6f, 0.6f);
        }
    }

    // ---------- Основа ----------

    public static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static RectTransform Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    public static RectTransform Fill(RectTransform rect) => Stretch(rect, Vector2.zero, Vector2.one);

    public static Image Box(Transform parent, Color color, string name = "Box", bool raycast = false)
    {
        RectTransform rect = Node(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = Rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1.4f;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    public static TextMeshProUGUI Label(Transform parent, string text, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
    {
        RectTransform rect = Node("Text", parent);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (Font != null) label.font = Font;
        label.text = text;
        size *= UiTheme.Current.fontScale; // загальний розмір тексту вікон — у UiTheme
        label.fontSize = size;
        label.fontSizeMax = size;
        label.fontSizeMin = Mathf.Min(14f, size);
        label.enableAutoSizing = true;
        label.color = color;
        label.alignment = alignment;
        label.fontStyle = style;
        label.richText = true;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        return label;
    }

    public static Image Icon(Transform parent, Sprite sprite, float size)
    {
        RectTransform rect = Node("Icon", parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = sprite != null;
        Size(image, size, size);
        return image;
    }

    public static Button Button(Transform parent, string text, Color color, UnityAction onClick, float fontSize = 34f)
    {
        Image background = Box(parent, color, "Button", true);
        var button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(onClick);

        TextMeshProUGUI label = Label(background.transform, text, fontSize, Text, TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 6f), new Vector2(-10f, -6f));
        return button;
    }

    /// <summary>Кнопка з іконкою ціни (кристал або монета) і числом.</summary>
    public static Button PriceButton(Transform parent, Sprite icon, string text, Color color, UnityAction onClick, float fontSize = 34f)
    {
        Image background = Box(parent, color, "PriceButton", true);
        var button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        if (onClick != null) button.onClick.AddListener(onClick);

        RectTransform row = HRow(background.transform, 8f, new RectOffset(12, 12, 6, 6), TextAnchor.MiddleCenter);
        Fill(row);
        row.GetComponent<HorizontalLayoutGroup>().childControlWidth = true;
        Icon(row, icon, fontSize * 1.2f);
        TextMeshProUGUI label = Label(row, text, fontSize, Text, TextAlignmentOptions.Center, FontStyles.Bold);
        label.enableAutoSizing = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        var fitter = label.gameObject.AddComponent<LayoutElement>();
        fitter.preferredWidth = -1;
        return button;
    }

    /// <summary>Поле для введення тексту (на телефоні відкриває клавіатуру).</summary>
    public static TMP_InputField InputField(Transform parent, string placeholder, float fontSize = 40f, float height = 120f)
    {
        Image background = Box(parent, new Color(0.1f, 0.075f, 0.055f, 1f), "InputField", true);
        Size(background, -1, height);

        RectTransform area = Node("TextArea", background.transform);
        Stretch(area, Vector2.zero, Vector2.one, new Vector2(28f, 10f), new Vector2(-28f, -10f));
        area.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI hint = Label(area, placeholder, fontSize, new Color(TextMuted.r, TextMuted.g, TextMuted.b, 0.6f),
            TextAlignmentOptions.MidlineLeft);
        Fill(hint.rectTransform);
        hint.enableAutoSizing = false;
        hint.textWrappingMode = TextWrappingModes.NoWrap;
        hint.fontStyle = FontStyles.Italic;

        TextMeshProUGUI text = Label(area, string.Empty, fontSize, Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        Fill(text.rectTransform);
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.richText = false;

        // Поле налаштовується вимкненим: TMP_InputField створює курсор в OnEnable, коли вже знає свій текст
        background.gameObject.SetActive(false);
        var input = background.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = hint;
        input.fontAsset = text.font;
        input.pointSize = fontSize;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = 32;
        input.caretColor = Gold;
        input.caretWidth = 4;
        input.customCaretColor = true;
        input.selectionColor = new Color(Gold.r, Gold.g, Gold.b, 0.35f);
        input.richText = false;
        background.gameObject.SetActive(true);
        return input;
    }

    public static void SetButtonText(Button button, string text)
    {
        if (button == null) return;
        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = text;
    }

    // ---------- Розмітка ----------

    public static LayoutElement Size(Component target, float width = -1f, float height = -1f, float flexibleWidth = -1f)
    {
        LayoutElement element = target.GetComponent<LayoutElement>();
        if (element == null) element = target.gameObject.AddComponent<LayoutElement>();
        if (width >= 0) { element.preferredWidth = width; element.minWidth = width; }
        if (height >= 0) { element.preferredHeight = height; element.minHeight = height; }
        if (flexibleWidth >= 0) element.flexibleWidth = flexibleWidth;
        return element;
    }

    public static RectTransform VList(Transform parent, float spacing, RectOffset padding, string name = "List")
    {
        RectTransform rect = Node(name, parent);
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = padding ?? new RectOffset();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperCenter;
        return rect;
    }

    public static RectTransform HRow(Transform parent, float spacing, RectOffset padding, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        RectTransform rect = Node("Row", parent);
        var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = padding ?? new RectOffset();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        layout.childAlignment = alignment;
        return rect;
    }

    /// <summary>Прокручуваний список. Повертає контейнер, у який додаються рядки.</summary>
    public static RectTransform Scroll(Transform parent, float spacing, RectOffset padding)
    {
        RectTransform root = Node("Scroll", parent);
        Fill(root);
        var scroll = root.gameObject.AddComponent<ScrollRect>();
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = Color.clear;

        RectTransform viewport = Node("Viewport", root);
        Fill(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = VList(viewport, spacing, padding, "Content");
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30f;
        return content;
    }

    /// <summary>Повзунок 0..1 у стилі вікон.</summary>
    public static Slider Slider(Transform parent, float value, UnityAction<float> onChanged, float height = 70f)
    {
        RectTransform root = Node("Slider", parent);
        Size(root, -1, height);
        var slider = root.gameObject.AddComponent<Slider>();

        Image background = Box(root, new Color(0f, 0f, 0f, 0.45f), "Background", true);
        Stretch(background.rectTransform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));

        RectTransform fillArea = Node("Fill Area", root);
        Stretch(fillArea, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));
        Image fill = Box(fillArea, Gold, "Fill");
        fill.rectTransform.sizeDelta = Vector2.zero;

        RectTransform handleArea = Node("Handle Slide Area", root);
        Stretch(handleArea, Vector2.zero, Vector2.one, new Vector2(height * 0.4f, 0f), new Vector2(-height * 0.4f, 0f));
        Image handle = Box(handleArea, Text, "Handle", true);
        handle.rectTransform.sizeDelta = new Vector2(height * 0.8f, 0f);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(Mathf.Clamp01(value));
        if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
        return slider;
    }

    /// <summary>Картка-заголовок вікна: іконка ліворуч і кілька рядків тексту праворуч.</summary>
    public static RectTransform HeaderCard(Transform parent, Sprite icon, Color iconTint, Color frameColor, float height,
        out RectTransform info)
    {
        Image frame = Box(parent, frameColor, "Card");
        Size(frame, -1, height);
        Image inner = Box(frame.transform, PanelLight, "Inner");
        Stretch(inner.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));

        RectTransform row = HRow(inner.transform, 20f, new RectOffset(20, 20, 14, 14));
        Fill(row);
        Image image = Icon(row, icon, height - 40f);
        image.color = iconTint;

        info = VList(row, 6f, new RectOffset());
        info.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        Size(info, -1, -1, 1f);
        return frame.rectTransform;
    }

    public static Image ProgressBar(Transform parent, float value01, Color fillColor, float height = 26f)
    {
        Image background = Box(parent, new Color(0f, 0f, 0f, 0.45f), "Progress");
        Size(background, -1, height);
        Image fill = Box(background.transform, fillColor, "Fill");
        SetProgress(fill, value01);
        return fill;
    }

    public static void SetProgress(Image fill, float value01)
    {
        if (fill == null) return;
        RectTransform rect = fill.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(Mathf.Clamp01(value01), 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        fill.enabled = value01 > 0.001f;
    }

    public static string FormatTime(TimeSpan time)
    {
        if (time.TotalHours >= 1) return $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}";
        return $"{(int)time.TotalMinutes}:{time.Seconds:00}";
    }

    // ---------- Спрайт із заокругленими кутами ----------

    private static Sprite CreateRoundedSprite(int size, int radius)
    {
        Texture2D texture = CreateRoundedTexture(size, radius);
        Vector4 border = new Vector4(radius, radius, radius, radius);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, border);
    }

    /// <summary>Біла текстура із заокругленими кутами (для спрайту панелей).</summary>
    public static Texture2D CreateRoundedTexture(int size, int radius)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "RoundedRect"
        };

        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
