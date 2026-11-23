using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Переходи між сценами для кнопок UI (призначаються в інспекторі через OnClick):
/// в'язниця → Карта, Карта → назад у попередню в'язницю, будь-яка сцена за назвою, сцена ComingSoon.
/// Перед кожним переходом зберігає гру. Запам'ятовує останню в'язницю (LastPrisonSceneName).
/// </summary>
public class SceneNavigator : MonoBehaviour
{
    public static string LastPrisonSceneName { get; private set; } = SaveSystem.FirstPrisonScene;

    public static void ResetLastPrison() => LastPrisonSceneName = SaveSystem.FirstPrisonScene;

    private static void SaveBeforeLeaving()
    {
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
    }

    public void OpenMapScene()
    {
        SaveBeforeLeaving();
        LastPrisonSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene("Map");
    }

    public void OpenScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[SceneNavigator] Не вказано назву сцени для кнопки");
            return;
        }

        SaveBeforeLeaving();
        SceneManager.LoadScene(sceneName);
    }

    public void OpenCMScene()
    {
        SaveBeforeLeaving();
        SceneManager.LoadScene("ComingSoon");
    }

    public void ExitMapToPreviousPrison()
    {
        SaveBeforeLeaving();
        SceneManager.LoadScene(LastPrisonSceneName);
    }
}
