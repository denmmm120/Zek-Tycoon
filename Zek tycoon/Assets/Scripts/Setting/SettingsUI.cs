using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.IO;

public class SettingsUI : MonoBehaviour
{
    [Header("Task 7.1: Головна панель налаштувань")]
    public GameObject settingsPanel;

    [Header("Task 7.2: Налаштування звуку ( за бажанням )")]
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Task 7.3: Посилання на політику конфіденційності")]
    public string privacyPolicyUrl = "https://google.com"; // Замініть на ваше посилання

    [Header("Task 7.4: Вікно підтвердження скидання (опціонально)")]
    public GameObject confirmResetPopup;

    private void Start()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (confirmResetPopup != null)
            confirmResetPopup.SetActive(false);

        float savedMusic = PlayerPrefs.GetFloat("MusicVolume", 1f);
        float savedSfx = PlayerPrefs.GetFloat("SfxVolume", 1f);

        if (musicSlider != null)
        {
            musicSlider.value = savedMusic;
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = savedSfx;
            sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        }

        AudioListener.volume = savedMusic;
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    public void SetMusicVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("MusicVolume", value);
        PlayerPrefs.Save();
    }

    public void SetSfxVolume(float value)
    {
        PlayerPrefs.SetFloat("SfxVolume", value);
        PlayerPrefs.Save();
    }

    public void OpenPrivacyPolicy()
    {
        Application.OpenURL("https://img.magnific.com/free-photo/view-adorable-persian-domestic-cat_23-2151773871.jpg?semt=ais_hybrid&w=740&q=80");
    }

    public void ResetGameProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        string[] jsonFiles = Directory.GetFiles(Application.persistentDataPath, "*.json");
        foreach (string file in jsonFiles)
        {
            File.Delete(file);
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}