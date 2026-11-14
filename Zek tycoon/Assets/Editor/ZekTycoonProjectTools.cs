using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Меню Tools → Zek Tycoon. Виправляє і перевіряє сцени та префаби проєкту.
/// Працює лише в редакторі, у білд не потрапляє.
/// </summary>
public static class ZekTycoonProjectTools
{
    // Тимчасове посилання на політику конфіденційності. Замініть на справжнє перед релізом!
    private const string PrivacyPolicyUrl =
        "https://img.magnific.com/free-photo/view-adorable-persian-domestic-cat_23-2151773871.jpg?semt=ais_hybrid&w=740&q=80";

    // Поля, без яких скрипт не працюватиме. Решта полів — необов'язкові.
    private static readonly Dictionary<string, string[]> RequiredFields = new Dictionary<string, string[]>
    {
        { nameof(EconomyManager), new[] { "tMoney" } },
        { nameof(WorkshopManager), new[] { "workshops", "globalBuyPanel", "guardPrefab" } },
        { nameof(GuardHire), new[] { "availableGuardDatas", "guardPrefab" } },
        { nameof(GuardUpgradeUI), new[] { "panelObject", "upgradeButton", "closeButton" } },
        { nameof(ZekUpgradeUI), new[] { "panelUpgradePrisoners", "database" } },
        { nameof(ConveyorManager), new[] { "conveyorPrefab", "lastConveyor", "parentWorkshop" } },
        { nameof(PrisonConfigurator), new[] { "currentPrisonData" } },
        { nameof(Conveyor), new[] { "worker" } },
        { nameof(ZekWorker), new[] { "treePoint", "storagePoint" } },
        { nameof(Workshop), new[] { "guardSP" } },
        { nameof(SettingsUI), new[] { "settingsPanel" } },
        { nameof(OfflineEarningsManager), new[] { "panelObject", "collectButton" } },
        { nameof(TutorialManager), new[] { "overlay", "hintText" } },
    };

    [MenuItem("Tools/Zek Tycoon/Fix Project", priority = 0)]
    public static void FixProject()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string startScene = SceneManager.GetActiveScene().path;
        var report = new StringBuilder("[Zek Tycoon] Fix Project:\n");

        // 1. Префаби — спочатку, бо сцени містять їхні екземпляри
        int prefabFixes = 0;
        foreach (string path in AllPrefabPaths())
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int removed = RemoveMissingScripts(root, report, path);
                if (removed > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    prefabFixes += removed;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        report.AppendLine($"Префаби: прибрано порожніх компонентів — {prefabFixes}");

        // 2. Сцени з Build Settings
        foreach (string scenePath in BuildScenePaths())
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int removed = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                removed += RemoveMissingScripts(root, report, scenePath);

            int urls = 0;
            foreach (SettingsUI settings in Object.FindObjectsByType<SettingsUI>(FindObjectsInactive.Include))
            {
                if (settings.privacyPolicyUrl == PrivacyPolicyUrl) continue;
                Undo.RecordObject(settings, "Set privacy URL");
                settings.privacyPolicyUrl = PrivacyPolicyUrl;
                EditorUtility.SetDirty(settings);
                urls++;
            }

            if (removed > 0 || urls > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            report.AppendLine($"{scene.name}: прибрано порожніх компонентів — {removed}, оновлено Privacy URL — {urls}");
        }

        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

        Debug.Log(report.ToString());
        ValidateProject();
    }

    [MenuItem("Tools/Zek Tycoon/Validate Project", priority = 1)]
    public static void ValidateProject()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string startScene = SceneManager.GetActiveScene().path;
        var problems = new List<string>();

        foreach (string scenePath in BuildScenePaths())
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (missing > 0) problems.Add($"{scene.name}: '{PathOf(t)}' — {missing} компонент(ів) без скрипта");
                }

                foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || !RequiredFields.TryGetValue(mb.GetType().Name, out string[] fields)) continue;

                    var so = new SerializedObject(mb);
                    foreach (string field in fields)
                    {
                        SerializedProperty p = so.FindProperty(field);
                        if (p == null) continue;
                        bool empty = p.isArray && p.propertyType != SerializedPropertyType.String
                            ? p.arraySize == 0
                            : p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null;
                        if (empty) problems.Add($"{scene.name}: {mb.GetType().Name} на '{PathOf(mb.transform)}' — не заповнено поле '{field}'");
                    }
                }
            }
        }

        string first = BuildScenePaths().FirstOrDefault();
        if (first == null || !first.EndsWith(SaveSystem.FirstPrisonScene + ".unity"))
            problems.Add($"Build Settings: першою сценою має бути {SaveSystem.FirstPrisonScene}");

        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

        if (problems.Count == 0)
            Debug.Log("[Zek Tycoon] Validate: проблем не знайдено ✔");
        else
            Debug.LogWarning($"[Zek Tycoon] Validate: знайдено проблем — {problems.Count}\n• " + string.Join("\n• ", problems));
    }

    [MenuItem("Tools/Zek Tycoon/Delete Save (savegame.json + PlayerPrefs)", priority = 20)]
    public static void DeleteSave()
    {
        if (!EditorUtility.DisplayDialog("Zek Tycoon", "Видалити збереження і PlayerPrefs на цьому комп'ютері?", "Видалити", "Скасувати"))
            return;

        string path = System.IO.Path.Combine(Application.persistentDataPath, "savegame.json");
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("[Zek Tycoon] Збереження видалено: " + path);
    }

    // ---------- Допоміжне ----------

    private static IEnumerable<string> BuildScenePaths() =>
        EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path);

    private static IEnumerable<string> AllPrefabPaths() =>
        AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath);

    private static int RemoveMissingScripts(GameObject root, StringBuilder report, string where)
    {
        int removed = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            GameObject go = t.gameObject;
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (count == 0) continue;

            // На екземплярі префаба порожній компонент зазвичай походить із самого префаба — його вже почищено вище
            if (PrefabUtility.IsPartOfPrefabInstance(go))
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(go);
                if (source != null && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(source) > 0)
                {
                    report.AppendLine($"  ! {where}: '{PathOf(t)}' — порожній компонент у вкладеному префабі, перевірте вручну");
                    continue;
                }
            }

            try
            {
                Undo.RegisterCompleteObjectUndo(go, "Remove missing scripts");
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            }
            catch (System.Exception e)
            {
                report.AppendLine($"  ! {where}: '{PathOf(t)}' — не вдалося прибрати автоматично ({e.Message}), видаліть компонент вручну");
            }
        }
        return removed;
    }

    private static string PathOf(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}
