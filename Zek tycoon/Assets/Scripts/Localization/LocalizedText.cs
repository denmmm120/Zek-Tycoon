using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [Tooltip("Ключ із бази перекладів, наприклад ui_settings_title")]
    [SerializeField] private string key;

    private TMP_Text label;

    public string Key => key;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= Refresh;
    }

    public void SetKey(string newKey)
    {
        key = newKey;
        Refresh();
    }

    public void Refresh()
    {
        if (string.IsNullOrEmpty(key) || !LocalizationManager.HasKey(key)) return;
        if (label == null) label = GetComponent<TMP_Text>();
        if (label != null) label.text = LocalizationManager.Get(key);
    }
}
