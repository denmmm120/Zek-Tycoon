using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigator : MonoBehaviour
{
    public static string LastPrisonSceneName { get; private set; } = "Prison_1";

    public void OpenMapScene()
    {
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.SaveGame();
        }

        LastPrisonSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene("Map");
    }

    public void OpenScene(string sceneName)
    {
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.SaveGame();
        }

        SceneManager.LoadScene(sceneName);
    }

    public void OpenCMScene()
    {
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.SaveGame();
        }

        SceneManager.LoadScene("ComingSoon");
    }

    public void ExitMapToPreviousPrison()
    {
        if (SaveSystem.Instance != null)
        {
            SaveSystem.Instance.SaveGame();
        }

        SceneManager.LoadScene(LastPrisonSceneName);
    }
}