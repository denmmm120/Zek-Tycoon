using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Напис «Цех 1 / 4»: шрифт Russo One, золотий текст на темній плашці під верхньою панеллю.
/// Застосовується і в редакторі (ZekUiStyleEditor), і під час гри — повторно нічого не змінює.
/// Розміри — в одиницях Canvas сцени (ширина 800), як і у верхньої панелі.
/// </summary>
public static class WorkshopTitleStyle
{
    public const string FontResource = "Fonts/RussoOne SDF";
    public const string PillName = "WorkshopIndexPill";

    private const float Left = 10f;
    private const float Top = -342f;      // одразу під верхньою панеллю (відступ 10 + висота 320 + 12)
    private const float FontSize = 40f;

    public static TMP_FontAsset Font => Resources.Load<TMP_FontAsset>(FontResource);

    public static bool IsApplied(TMP_Text text) =>
        text != null && text.transform.parent != null && text.transform.parent.name == PillName;

    public static void Apply(TextMeshProUGUI text)
    {
        if (text == null) return;

        if (!IsApplied(text))
        {
            Transform parent = text.transform.parent;
            Image pill = UIFactory.Box(parent, UIFactory.Panel, PillName);
            pill.gameObject.layer = text.gameObject.layer;
            pill.transform.SetSiblingIndex(text.transform.GetSiblingIndex());

            RectTransform rect = pill.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(Left, Top);

            var layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 10, 12);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var fitter = pill.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            text.rectTransform.SetParent(rect, false);
        }

        TMP_FontAsset font = Font;
        if (font != null) text.font = font;
        text.fontSize = FontSize;
        text.enableAutoSizing = false;
        text.fontStyle = FontStyles.Normal;
        text.color = UIFactory.Gold;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.characterSpacing = 2f;
        text.margin = Vector4.zero;
        text.raycastTarget = false;
    }
}
