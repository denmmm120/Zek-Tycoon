using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Верхня панель, яка живе між сценами.</summary>
public class PersistentUI : MonoBehaviour
{
    public static PersistentUI Instance { get; private set; }

    [Tooltip("Кнопка налаштувань. Якщо порожньо — шукається дочірній об'єкт ButtonSettings.")]
    [SerializeField] private Button settingsButton;
    [Tooltip("Кнопка переходу на карту. Якщо порожньо — шукається дочірній об'єкт ButtonEarth.")]
    [SerializeField] private GameObject mapButton;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (settingsButton == null) settingsButton = FindChild<Button>("ButtonSettings");
        if (mapButton == null)
        {
            Button map = FindChild<Button>("ButtonEarth");
            if (map != null) mapButton = map.gameObject;
        }

        // Панель переживає зміну сцени, а SettingsUI у кожній сцені свій.
        // Тому кнопка щоразу звертається до SettingsUI поточної сцени, а не до того, що був у першій.
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Панель малюється через камеру сцени. Камера в кожній сцені своя, тому після переходу підключаємо нову.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceCamera) return;

        Camera cam = Camera.main;
        if (cam != null) canvas.worldCamera = cam;
    }

    private static void OpenSettings()
    {
        // У сценах без власного SettingsUI (карта) відкривається запасна панель, що живе між сценами
        SettingsUI settings = SettingsUI.Current;
        if (settings != null) settings.OpenSettings();
    }

    /// <summary>Показує / ховає кнопку переходу на карту (ховається, поки відкриті налаштування).</summary>
    public void SetMapButtonVisible(bool visible)
    {
        if (mapButton != null) mapButton.SetActive(visible);
    }

    private T FindChild<T>(string childName) where T : Component
    {
        foreach (T component in GetComponentsInChildren<T>(true))
            if (component.name == childName) return component;
        return null;
    }
}
