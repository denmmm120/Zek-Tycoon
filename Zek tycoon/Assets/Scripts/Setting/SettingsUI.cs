using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Налаштування. Сама панель — вікно SettingsWindow у спільному стилі вікон: воно живе між сценами,
/// тож відкривається і в'язницях, і на карті. Стара панель у сцені лишається прихованою.
/// Публічні методи залишено, бо на них можуть посилатись кнопки в сценах.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    private const string DefaultPrivacyUrl =
        "https://anastasiisush.github.io/Policy/";

    /// <summary>SettingsUI поточної сцени (на карті його немає).</summary>
    public static SettingsUI Instance { get; private set; }

    /// <summary>Для сумісності: SettingsUI поточної сцени.</summary>
    public static SettingsUI Current => Instance;

    /// <summary>Чи відкриті зараз налаштування (поки відкриті — карта не рухається, зеки не натискаються).</summary>
    public static bool IsOpen => MetaUI.Current is SettingsWindow;

    private static string privacyUrl = DefaultPrivacyUrl;

    [Header("Стара панель сцени (ховається)")]
    public GameObject settingsPanel;

    [Header("Privacy Policy")]
    public string privacyPolicyUrl = DefaultPrivacyUrl; // TODO: замінити на справжню сторінку

    private void Awake()
    {
        Instance = this;
        if (!string.IsNullOrWhiteSpace(privacyPolicyUrl)) privacyUrl = privacyPolicyUrl;
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Відкриває вікно налаштувань у будь-якій сцені.</summary>
    public static void Open() => MetaUI.Open(new SettingsWindow());

    public void OpenSettings() => Open();

    public void CloseSettings()
    {
        if (IsOpen) MetaUI.Close();
    }

    public void SetMusicVolume(float value) => GameAudioSettings.SetMusicVolume(value);

    public void SetSfxVolume(float value) => GameAudioSettings.SetSfxVolume(value);

    public void SwitchLanguage() => LocalizationManager.NextLanguage();

    public void ToggleLanguageList() => Open();

    /// <summary>Посилання з інспектора сцени (запасне; основне — GameBalance → Privacy Policy Url).</summary>
    public static string PrivacyUrl => privacyUrl;

    public static void OpenPrivacyUrl() => PrivacyConsent.OpenPolicy();

    public void OpenPrivacyPolicy() => OpenPrivacyUrl();

    /// <summary>У вікні скидання підтверджується повторним натисканням.</summary>
    public void AskResetGameProgress() => Open();

    public void CancelReset() { }

    public void ResetGameProgress() => ResetProgress();

    /// <summary>Залишено для старих кнопок у сценах.</summary>
    public void ResetGame() => ResetProgress();

    private static bool resetting;

    /// <summary>
    /// Повне скидання: прогрес на пристрої, онлайн-акаунт (ім'я в таблиці лідерів, хмарне збереження) — гра починається з нуля.
    /// </summary>
    public static async void ResetProgress()
    {
        if (resetting) return;
        resetting = true;
        MetaUI.Toast(LocalizationManager.Get("toast_resetting"));

        // Спершу акаунт: інакше хмарне збереження старого акаунта повернуло б прогрес, а ім'я лишилось би старим.
        // Чекаємо не довше кількох секунд — без інтернету скидаємо лише те, що на пристрої.
        System.Threading.Tasks.Task account = UgsServices.ResetAccountAsync();
        await System.Threading.Tasks.Task.WhenAny(account, System.Threading.Tasks.Task.Delay(8000));
        Leaderboard.ResetLocal();
        GooglePlayLogin.ResetLocal();
        resetting = false;

        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.ResetGame();
            return;
        }

        // Запасний варіант, якщо SaveSystem немає
        PlayerPrefs.DeleteAll();
        TutorialManager.OnProgressReset();
        PlayerPrefs.Save();
        foreach (string file in Directory.GetFiles(Application.persistentDataPath, "*.json"))
            File.Delete(file);
        SceneManager.LoadScene(0);
    }
}
