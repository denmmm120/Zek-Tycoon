using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Точка входу гри. Спрацьовує автоматично після завантаження першої сцени (RuntimeInitializeOnLoadMethod).
/// - Якщо глобальних менеджерів (SaveSystem, EconomyManager...) ще немає — спершу вантажить сцену Boot,
///   а потім повертає ту сцену, з якої запустили гру. Тому в редакторі Play можна натискати з будь-якої сцени.
/// - Зі сцени Boot відкриває в'язницю, в якій гравець був востаннє (SaveData.lastPrisonScene).
/// У сцену додавати не треба.
/// </summary>
public static class GameBootstrap
{
    private static string pendingScene;
    private static string managersScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureManagers()
    {
        string current = SceneManager.GetActiveScene().name;

        if (SaveSystem.Instance != null)
        {
            if (current == SaveSystem.BootScene) SceneManager.LoadScene(GetStartPrison());
            else if (current == SaveSystem.FirstPrisonScene) OpenLastPrison();
            return;
        }

        managersScene = Application.CanStreamedLevelBeLoaded(SaveSystem.BootScene)
            ? SaveSystem.BootScene
            : SaveSystem.FirstPrisonScene;
        if (current == managersScene) return;

        pendingScene = current;
        SceneManager.sceneLoaded += OnManagersSceneLoaded;
        SceneManager.LoadScene(managersScene);
    }

    private static string GetStartPrison()
    {
        string last = SaveSystem.Instance != null && SaveSystem.Instance.Data != null
            ? SaveSystem.Instance.Data.lastPrisonScene
            : null;

        return !string.IsNullOrEmpty(last) && Application.CanStreamedLevelBeLoaded(last)
            ? last
            : SaveSystem.FirstPrisonScene;
    }

    private static void OpenLastPrison()
    {
        string start = GetStartPrison();
        if (start != SaveSystem.FirstPrisonScene) SceneManager.LoadScene(start);
    }

    private static void OnManagersSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != managersScene) return;

        SceneManager.sceneLoaded -= OnManagersSceneLoaded;
        string target = pendingScene;
        pendingScene = null;
        if (!string.IsNullOrEmpty(target)) SceneManager.LoadScene(target);
    }
}
