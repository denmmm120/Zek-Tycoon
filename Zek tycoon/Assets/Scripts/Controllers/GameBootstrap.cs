using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Глобальні менеджери (SaveSystem, EconomyManager, OfflineEarnings, верхня панель) лежать у сцені Prison_1.
/// Якщо гра стартує з іншої сцени (наприклад, Play з Map чи Prison_2 у редакторі),
/// спершу завантажуємо Prison_1, щоб менеджери створились, а потім повертаємось у потрібну сцену.
/// </summary>
public static class GameBootstrap
{
    private static string pendingScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureManagers()
    {
        if (SaveSystem.Instance != null) return;

        string current = SceneManager.GetActiveScene().name;
        if (current == SaveSystem.FirstPrisonScene) return;

        pendingScene = current;
        SceneManager.sceneLoaded += OnBootSceneLoaded;
        SceneManager.LoadScene(SaveSystem.FirstPrisonScene);
    }

    private static void OnBootSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SaveSystem.FirstPrisonScene) return;

        SceneManager.sceneLoaded -= OnBootSceneLoaded;
        string target = pendingScene;
        pendingScene = null;
        if (!string.IsNullOrEmpty(target)) SceneManager.LoadScene(target);
    }
}
