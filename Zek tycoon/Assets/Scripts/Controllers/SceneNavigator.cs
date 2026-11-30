using UnityEngine;
using UnityEngine.SceneManagement;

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
        if (SceneManager.GetActiveScene().name == "Map") return;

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
