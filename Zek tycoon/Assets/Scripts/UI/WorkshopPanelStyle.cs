using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Панель «Купити цех» у стилі вікон: темна заокруглена панель, золотий заголовок «ЗАЧИНЕНО»
/// шрифтом Russo One і зелена кнопка купівлі. Застосовується і в редакторі (ZekUiStyleEditor),
/// і під час гри — повторно нічого не змінює.
/// </summary>
public static class WorkshopPanelStyle
{
    private const string TitleName = "LockedTitle";
    private const string TitleKey = "ui_locked";

    public static bool IsApplied(GameObject panel) =>
        panel != null && panel.transform.Find(TitleName) != null;

    public static void Apply(GameObject panel, Button button, TextMeshProUGUI costText)
    {
        if (panel == null || IsApplied(panel)) return;

        TMP_FontAsset font = WorkshopTitleStyle.Font;

        // Фон
        Image background = panel.GetComponent<Image>();
        if (background != null)
        {
            background.sprite = UIFactory.Rounded;
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 0.8f;
            background.color = new Color(UIFactory.Panel.r, UIFactory.Panel.g, UIFactory.Panel.b, 0.94f);
        }

        // Заголовок
        TextMeshProUGUI title = UIFactory.Label(panel.transform, LocalizationManager.Get(TitleKey), 64f, UIFactory.Gold);
        title.name = TitleName;
        title.gameObject.layer = panel.layer;
        if (font != null) title.font = font;
        title.enableAutoSizing = false;
        title.characterSpacing = 4f;
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0.5f);
        titleRect.anchorMax = new Vector2(1f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(-40f, 90f);
        titleRect.anchoredPosition = new Vector2(0f, 170f);
        title.gameObject.AddComponent<LocalizedText>().SetKey(TitleKey);

        // Кнопка купівлі
        if (button != null)
        {
            var buttonRect = (RectTransform)button.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.sizeDelta = new Vector2(480f, 170f);
            buttonRect.anchoredPosition = new Vector2(0f, -10f);

            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = UIFactory.Rounded;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
                image.color = UIFactory.Green;
                image.preserveAspect = false;
            }

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);
            button.colors = colors;
        }

        if (costText != null)
        {
            if (font != null) costText.font = font;
            costText.color = UIFactory.Text;
            costText.fontStyle = FontStyles.Normal;
            costText.alignment = TextAlignmentOptions.Center;
            costText.textWrappingMode = TextWrappingModes.Normal;
            costText.fontSize = 46f;
            costText.fontSizeMax = 46f;
            costText.fontSizeMin = 20f;
            costText.enableAutoSizing = true;
            costText.margin = new Vector4(20f, 10f, 20f, 10f);
            costText.raycastTarget = false;
        }
    }
}
