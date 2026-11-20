using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Керує активною мовою гри.
///  - створюється сам під час запуску й живе між сценами (у сцену додавати не треба);
///  - пам'ятає вибрану мову в PlayerPrefs;
///  - при зміні мови викликає OnLanguageChanged — усі LocalizedText та панелі оновлюють текст без перезавантаження сцени;
///  - після завантаження сцени сам чіпляє LocalizedText до написів, текст яких є в базі перекладів.
/// </summary>
public class LocalizationManager : MonoBehaviour
{
    public const string LanguageKey = "Language";
    private const string DATABASE_RESOURCE = "Localization";

    public static LocalizationManager Instance { get; private set; }

    /// <summary>Викликається після зміни мови.</summary>
    public static event Action OnLanguageChanged;

    public static GameLanguage CurrentLanguage { get; private set; } = GameLanguage.English;

    private static readonly Dictionary<string, LocalizationData.Entry> byKey = new Dictionary<string, LocalizationData.Entry>();
    private static readonly Dictionary<string, LocalizationData.Entry> byText = new Dictionary<string, LocalizationData.Entry>();
    private static bool isLoaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject(nameof(LocalizationManager));
        go.AddComponent<LocalizationManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureLoaded();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            TryAttach(text);
    }

    // ---------- Завантаження ----------

    private static void EnsureLoaded()
    {
        if (isLoaded) return;
        isLoaded = true;

        byKey.Clear();
        byText.Clear();

        LocalizationData data = Resources.Load<LocalizationData>(DATABASE_RESOURCE);
        if (data == null)
        {
            Debug.LogWarning("[Localization] Не знайдено базу перекладів Assets/Resources/Localization.asset");
        }
        else
        {
            foreach (var entry in data.entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
                byKey[entry.key] = entry;
                AddTextLookup(entry.english, entry);
                AddTextLookup(entry.ukrainian, entry);
                AddTextLookup(entry.spanish, entry);
                AddTextLookup(entry.german, entry);
                AddTextLookup(entry.italian, entry);
                AddTextLookup(entry.polish, entry);
                AddTextLookup(entry.chinese, entry);
                AddTextLookup(entry.sceneText, entry);
            }
        }

        CurrentLanguage = LoadSavedLanguage();
    }

    private static void AddTextLookup(string text, LocalizationData.Entry entry)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        string normalized = text.Trim();
        if (!byText.ContainsKey(normalized)) byText[normalized] = entry;
    }

    private static GameLanguage LoadSavedLanguage()
    {
        if (PlayerPrefs.HasKey(LanguageKey))
        {
            int saved = PlayerPrefs.GetInt(LanguageKey);
            if (Enum.IsDefined(typeof(GameLanguage), saved)) return (GameLanguage)saved;
        }

        // Перший запуск: беремо мову телефону
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Ukrainian: return GameLanguage.Ukrainian;
            case SystemLanguage.Spanish: return GameLanguage.Spanish;
            case SystemLanguage.German: return GameLanguage.German;
            case SystemLanguage.Italian: return GameLanguage.Italian;
            case SystemLanguage.Polish: return GameLanguage.Polish;
            case SystemLanguage.Chinese:
            case SystemLanguage.ChineseSimplified:
            case SystemLanguage.ChineseTraditional: return GameLanguage.Chinese;
            default: return GameLanguage.English;
        }
    }

    // ---------- Мова ----------

    /// <summary>Назва мови її ж мовою — для списку вибору в налаштуваннях.</summary>
    public static string GetLanguageName(GameLanguage language)
    {
        switch (language)
        {
            case GameLanguage.Ukrainian: return "Українська";
            case GameLanguage.Spanish: return "Español";
            case GameLanguage.German: return "Deutsch";
            case GameLanguage.Italian: return "Italiano";
            case GameLanguage.Polish: return "Polski";
            case GameLanguage.Chinese: return "中文";
            default: return "English";
        }
    }

    public static void SetLanguage(GameLanguage language)
    {
        EnsureLoaded();
        if (language == CurrentLanguage) return;

        CurrentLanguage = language;
        PlayerPrefs.SetInt(LanguageKey, (int)language);
        PlayerPrefs.Save();
        OnLanguageChanged?.Invoke();
    }

    /// <summary>Перемикає на наступну мову по колу (для кнопки в налаштуваннях).</summary>
    public static void NextLanguage()
    {
        EnsureLoaded();
        int count = Enum.GetValues(typeof(GameLanguage)).Length;
        SetLanguage((GameLanguage)(((int)CurrentLanguage + 1) % count));
    }

    // ---------- Переклад ----------

    /// <summary>Текст за ключем поточною мовою. Якщо ключа немає — повертає сам ключ.</summary>
    public static string Get(string key)
    {
        EnsureLoaded();
        return !string.IsNullOrEmpty(key) && byKey.TryGetValue(key, out var entry) ? entry.Get(CurrentLanguage) : key;
    }

    /// <summary>Текст за ключем із підстановкою значень: "Level {0}".</summary>
    public static string Get(string key, params object[] args)
    {
        string format = Get(key);
        try
        {
            return string.Format(format, args);
        }
        catch (FormatException)
        {
            return format;
        }
    }

    /// <summary>Перекладає готовий текст, якщо він є в базі (будь-якою мовою). Інакше повертає його без змін.</summary>
    public static string TranslateText(string text)
    {
        EnsureLoaded();
        if (string.IsNullOrWhiteSpace(text)) return text;
        return byText.TryGetValue(text.Trim(), out var entry) ? entry.Get(CurrentLanguage) : text;
    }

    public static bool HasKey(string key)
    {
        EnsureLoaded();
        return !string.IsNullOrEmpty(key) && byKey.ContainsKey(key);
    }

    // ---------- Автоматичне підключення написів ----------

    /// <summary>Чіпляє LocalizedText до всіх написів об'єкта, текст яких є в базі. Для об'єктів, створених під час гри.</summary>
    public static void Localize(GameObject root)
    {
        if (root == null) return;
        EnsureLoaded();
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            TryAttach(text);
    }

    private static void TryAttach(TMP_Text text)
    {
        if (text == null || text.GetComponent<LocalizedText>() != null) return;

        string current = text.text;
        if (string.IsNullOrWhiteSpace(current)) return;
        if (!byText.TryGetValue(current.Trim(), out var entry)) return;

        text.gameObject.AddComponent<LocalizedText>().SetKey(entry.key);
    }
}
