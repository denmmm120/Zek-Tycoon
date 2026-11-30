using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SettingsUI : MonoBehaviour
{
    private const string DefaultPrivacyUrl =
        "https://anastasiisush.github.io/Policy/";

    public static SettingsUI Instance { get; private set; }

    public static SettingsUI Current => Instance;

    public static bool IsOpen => MetaUI.Current is SettingsWindow;

    private static string privacyUrl = DefaultPrivacyUrl;

    [Header("Стара панель сцени (ховається)")]
    public GameObject settingsPanel;

    [Header("Privacy Policy")]
    public string privacyPolicyUrl = DefaultPrivacyUrl;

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

    public static string PrivacyUrl => privacyUrl;

    public static void OpenPrivacyUrl() => PrivacyConsent.OpenPolicy();

    public void OpenPrivacyPolicy() => OpenPrivacyUrl();

    public void AskResetGameProgress() => Open();

    public void CancelReset() { }

    public void ResetGameProgress() => ResetProgress();

    public void ResetGame() => ResetProgress();

    private static bool resetting;

    public static async void ResetProgress()
    {
        if (resetting) return;
        resetting = true;
        MetaUI.Toast(LocalizationManager.Get("toast_resetting"));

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

        PlayerPrefs.DeleteAll();
        TutorialManager.OnProgressReset();
        PlayerPrefs.Save();
        foreach (string file in Directory.GetFiles(Application.persistentDataPath, "*.json"))
            File.Delete(file);
        SceneManager.LoadScene(0);
    }
}
