using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigator : MonoBehaviour
{    public static string LastPrisonSceneName { get; private set; } = "Prison_1";

    public void OpenMapScene()
    {
        LastPrisonSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene("Map");
    }
    public void OpenPR1Scene()
    {
        SceneManager.LoadScene("Prison_1");
    }
    public void OpenCMScene()
    {
        SceneManager.LoadScene("ComingSoon");
    }
    public void ExitMapToPreviousPrison()
    {
        SceneManager.LoadScene(LastPrisonSceneName);
    }
}