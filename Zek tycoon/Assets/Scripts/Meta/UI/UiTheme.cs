using UnityEngine;

/// <summary>
/// Оформлення вікон і панелей, які гра будує з коду (магазин, нагороди, налаштування, нижня панель тощо).
/// Файл: Assets/Resources/UiTheme.asset. Міняйте кольори й розмір тексту в інспекторі —
/// під час гри відкрите вікно одразу перебудується, а решта підхопить зміни при наступному відкритті.
/// </summary>
[CreateAssetMenu(fileName = "UiTheme", menuName = "Tycoon/UI Theme")]
public class UiTheme : ScriptableObject
{
    private const string RESOURCE = "UiTheme";

    [Header("Фон")]
    [Tooltip("Фон вікон і панелей")]
    public Color panel = new Color(0.16f, 0.12f, 0.09f, 0.97f);
    [Tooltip("Картки й рядки всередині вікон")]
    public Color panelLight = new Color(0.26f, 0.2f, 0.15f, 1f);

    [Header("Текст")]
    public Color text = new Color(0.98f, 0.95f, 0.88f, 1f);
    [Tooltip("Другорядний текст: описи, підказки")]
    public Color textMuted = new Color(0.78f, 0.72f, 0.62f, 1f);
    [Tooltip("Множник розміру всього тексту у вікнах (1 — як задумано)")]
    [Range(0.7f, 1.4f)] public float fontScale = 1f;

    [Header("Кнопки й акценти")]
    [Tooltip("Головні дії: купити, забрати, підтвердити")]
    public Color green = new Color(0.3f, 0.7f, 0.3f, 1f);
    [Tooltip("Реклама, кристали, другорядні дії")]
    public Color blue = new Color(0.25f, 0.5f, 0.85f, 1f);
    [Tooltip("Заголовки, гроші, рівні")]
    public Color gold = new Color(0.95f, 0.72f, 0.2f, 1f);
    [Tooltip("Недоступні та нейтральні кнопки")]
    public Color gray = new Color(0.4f, 0.38f, 0.35f, 1f);
    [Tooltip("Закрити, скинути, небезпечні дії")]
    public Color red = new Color(0.85f, 0.25f, 0.2f, 1f);

    private static UiTheme cached;

    public static UiTheme Current
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<UiTheme>(RESOURCE);
                if (cached == null) cached = CreateInstance<UiTheme>(); // значення за замовчуванням — як було в коді
            }
            return cached;
        }
    }

#if UNITY_EDITOR
    // Змінили в інспекторі під час гри — перебудовуємо відкрите вікно, щоб одразу побачити результат
    private void OnValidate()
    {
        if (Application.isPlaying && cached == this) UnityEditor.EditorApplication.delayCall += MetaUI.Rebuild;
    }
#endif
}
