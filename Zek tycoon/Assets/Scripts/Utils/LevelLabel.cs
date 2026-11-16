using TMPro;
using UnityEngine;

/// <summary>Невеликий напис рівня («Lv. 3») над персонажем у світі гри — для зеків і охоронців.</summary>
public static class LevelLabel
{
    private const float OFFSET_Y = 0.15f;   // наскільки напис вище за голову
    private const float FONT_SIZE = 2.2f;

    public static TextMeshPro Create(Transform owner, SpriteRenderer sprite)
    {
        var labelObject = new GameObject("LevelLabel");
        labelObject.layer = owner.gameObject.layer;
        labelObject.transform.SetParent(owner, false);

        var label = labelObject.AddComponent<TextMeshPro>();
        label.rectTransform.sizeDelta = new Vector2(3f, 0.6f);
        label.fontSize = FONT_SIZE;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Color.white;
        label.outlineColor = Color.black;
        label.outlineWidth = 0.25f;

        // Розмір напису не залежить від масштабу персонажа
        float scale = owner.lossyScale.x;
        if (!Mathf.Approximately(scale, 0f)) labelObject.transform.localScale = Vector3.one / Mathf.Abs(scale);

        float top = sprite != null && sprite.sprite != null ? sprite.bounds.max.y : owner.position.y + 0.5f;
        labelObject.transform.position = new Vector3(owner.position.x, top + OFFSET_Y, owner.position.z);

        if (sprite != null)
        {
            label.sortingLayerID = sprite.sortingLayerID;
            label.sortingOrder = sprite.sortingOrder + 1;
        }
        return label;
    }

    public static void SetLevel(TextMeshPro label, int level)
    {
        if (label != null) label.text = LocalizationManager.Get("zek_level_short", level);
    }
}
