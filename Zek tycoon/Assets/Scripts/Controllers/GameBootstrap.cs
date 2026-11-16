using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Запуск гри. Глобальні менеджери (SaveSystem, EconomyManager, OfflineEarnings, верхня панель) лежать
/// у сцені-завантажувачі Boot — вона перша в Build Settings, у ній немає в'язниці.
/// Після її завантаження одразу переходимо туди, де гравець має опинитись:
///  - у в'язницю, в якій він був востаннє (зі збереження), або в першу в'язницю;
///  - у редакторі — у сцену, з якої натиснули Play (наприклад, Map чи Prison_2).
///
/// Якщо сцени Boot ще немає (її створює Tools → Zek Tycoon → Create Boot Scene), працює старий варіант:
/// менеджери лежать у Prison_1.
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
            // Менеджери вже є: ми в сцені, де вони лежать
            if (current == SaveSystem.BootScene) SceneManager.LoadScene(GetStartPrison());
            else if (current == SaveSystem.FirstPrisonScene) OpenLastPrison(); // старий варіант без Boot
            return;
        }

        // Play у редакторі зі сцени без менеджерів: спершу завантажуємо сцену з ними, потім повертаємось
        managersScene = Application.CanStreamedLevelBeLoaded(SaveSystem.BootScene)
            ? SaveSystem.BootScene
            : SaveSystem.FirstPrisonScene;
        if (current == managersScene) return; // менеджерів немає і взяти їх нізвідки

        pendingScene = current;
        SceneManager.sceneLoaded += OnManagersSceneLoaded;
        SceneManager.LoadScene(managersScene);
    }

    /// <summary>В'язниця, з якої починається сеанс: остання відвідана або перша.</summary>
    private static string GetStartPrison()
    {
        string last = SaveSystem.Instance != null && SaveSystem.Instance.Data != null
            ? SaveSystem.Instance.Data.lastPrisonScene
            : null;

        // Сцену могли перейменувати або прибрати з білда — тоді відкриваємо першу в'язницю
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
