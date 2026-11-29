using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ZekTycoonProjectTools
{
    private const string PrivacyPolicyUrl =
        "https://anastasiisush.github.io/Policy/";
    private static readonly Dictionary<string, string[]> RequiredFields = new Dictionary<string, string[]>
    {
        { nameof(EconomyManager), new[] { "tMoney" } },
        { nameof(WorkshopManager), new[] { "workshops", "globalBuyPanel", "guardPrefab" } },
        { nameof(GuardHire), new[] { "availableGuardDatas", "guardPrefab" } },
        { nameof(ConveyorManager), new[] { "conveyorPrefab", "parentWorkshop" } },
        { nameof(PrisonConfigurator), new[] { "currentPrisonData" } },
        { nameof(Conveyor), new[] { "worker" } },
        { nameof(ZekWorker), new[] { "treePoint", "storagePoint" } },
        { nameof(Workshop), new[] { "guardSP" } },
        { nameof(TutorialManager), new[] { "overlay", "hintText" } },
    };

    [MenuItem("Tools/Zek Tycoon/Fix Project", priority = 0)]
    public static void FixProject()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string startScene = SceneManager.GetActiveScene().path;
        var report = new StringBuilder("[Zek Tycoon] Fix Project:\n");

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
        bool hasBoot = BuildScenePaths().Any(p => p.EndsWith("/" + SaveSystem.BootScene + ".unity"));
        string expectedFirst = hasBoot ? SaveSystem.BootScene : SaveSystem.FirstPrisonScene;
        if (first == null || !first.EndsWith("/" + expectedFirst + ".unity"))
            problems.Add($"Build Settings: першою сценою має бути {expectedFirst}");

        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

        if (problems.Count == 0)
            Debug.Log("[Zek Tycoon] Validate: проблем не знайдено ✔");
        else
            Debug.LogWarning($"[Zek Tycoon] Validate: знайдено проблем — {problems.Count}\n• " + string.Join("\n• ", problems));
    }

    [MenuItem("Tools/Zek Tycoon/Remove Static Conveyors", priority = 2)]
    public static void RemoveStaticConveyors()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string startScene = SceneManager.GetActiveScene().path;
        var report = new StringBuilder("[Zek Tycoon] Remove Static Conveyors:\n");

        foreach (string path in AllPrefabPaths())
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int removed = 0;
                foreach (Workshop workshop in root.GetComponentsInChildren<Workshop>(true))
                    removed += RemoveStaticLines(workshop);

                if (removed > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine($"{path}: прибрано конвеєрів — {removed}");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        foreach (string scenePath in BuildScenePaths())
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int removed = 0;
            foreach (Workshop workshop in Object.FindObjectsByType<Workshop>(FindObjectsInactive.Include))
                removed += RemoveStaticLines(workshop);

            if (removed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            report.AppendLine($"{scene.name}: прибрано конвеєрів — {removed}");
        }

        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
        Debug.Log(report.ToString());
    }
    [MenuItem("Tools/Zek Tycoon/Remove Extra Workshops From Scenes", priority = 3)]
    public static void RemoveExtraWorkshops()
    {
        if (!EditorUtility.DisplayDialog("Zek Tycoon",
                "У кожній сцені залишиться тільки перший цех, решту буде видалено зі сцен.\n" +
                "Під час гри цехи створюються з першого за списком цін у GameBalance → Prisons → Workshop Costs.",
                "Видалити зайві", "Скасувати"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string startScene = SceneManager.GetActiveScene().path;
        var report = new StringBuilder("[Zek Tycoon] Remove Extra Workshops:\n");

        foreach (string scenePath in BuildScenePaths())
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            WorkshopManager manager = Object.FindAnyObjectByType<WorkshopManager>(FindObjectsInactive.Include);
            if (manager == null) continue;

            var so = new SerializedObject(manager);
            SerializedProperty list = so.FindProperty("workshops");
            Object first = list.arraySize > 0 ? list.GetArrayElementAtIndex(0).objectReferenceValue : null;
            if (first == null)
            {
                report.AppendLine($"{scene.name}: у WorkshopManager не заповнено список цехів — пропущено");
                continue;
            }

            int removed = 0;
            foreach (Workshop workshop in Object.FindObjectsByType<Workshop>(FindObjectsInactive.Include))
            {
                if (workshop == first) continue;
                Object.DestroyImmediate(workshop.gameObject);
                removed++;
            }

            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = first;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (removed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            report.AppendLine($"{scene.name}: видалено цехів — {removed}");
        }

        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
        Debug.Log(report.ToString());
    }
    [MenuItem("Tools/Zek Tycoon/Create Boot Scene", priority = 4)]
    public static void CreateBootScene()
    {
        string bootPath = $"Assets/Scenes/{SaveSystem.BootScene}.unity";
        if (System.IO.File.Exists(bootPath))
        {
            EditorUtility.DisplayDialog("Zek Tycoon", $"Сцена {bootPath} уже існує.", "OK");
            return;
        }

        string prisonPath = BuildScenePaths().FirstOrDefault(p => p.EndsWith("/" + SaveSystem.FirstPrisonScene + ".unity"))
                            ?? $"Assets/Scenes/{SaveSystem.FirstPrisonScene}.unity";

        if (!EditorUtility.DisplayDialog("Zek Tycoon",
                $"Глобальні менеджери й верхню панель буде перенесено з {SaveSystem.FirstPrisonScene} у нову сцену {SaveSystem.BootScene}, " +
                "яка стане першою в Build Settings.",
                "Створити", "Скасувати"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene prison = EditorSceneManager.OpenScene(prisonPath, OpenSceneMode.Single);
        Scene boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

        var moved = new List<string>();
        foreach (GameObject root in prison.GetRootGameObjects())
        {
            bool isManager = root.GetComponent<SaveSystem>() != null || root.GetComponent<EconomyManager>() != null ||
                             root.GetComponent<OfflineEarningsManager>() != null || root.GetComponent<PersistentUI>() != null;
            if (!isManager) continue;

            if (PrefabUtility.IsPartOfPrefabInstance(root) && !PrefabUtility.IsOutermostPrefabInstanceRoot(root)) continue;
            SceneManager.MoveGameObjectToScene(root, boot);
            moved.Add(root.name);
        }

        if (moved.Count == 0)
        {
            EditorSceneManager.CloseScene(boot, true);
            EditorUtility.DisplayDialog("Zek Tycoon", $"У {SaveSystem.FirstPrisonScene} не знайдено менеджерів — нічого не перенесено.", "OK");
            return;
        }

        SceneManager.SetActiveScene(boot);
        var cameraObject = new GameObject("Boot Camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        cameraObject.tag = "MainCamera";

        EditorSceneManager.SaveScene(boot, bootPath);
        EditorSceneManager.MarkSceneDirty(prison);
        EditorSceneManager.SaveScene(prison);

        var scenes = EditorBuildSettings.scenes.Where(s => s.path != bootPath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(bootPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(prisonPath, OpenSceneMode.Single);
        Debug.Log($"[Zek Tycoon] Створено {bootPath}. Перенесено: {string.Join(", ", moved)}. Boot тепер перша сцена в Build Settings.");
    }

    private static int RemoveStaticLines(Workshop workshop)
    {
        var lines = new HashSet<GameObject>();
        foreach (ConveyorStorage storage in workshop.GetComponentsInChildren<ConveyorStorage>(true))
        {
            Transform line = storage.transform.parent;
            if (line == null || line == workshop.transform) continue;

            if (PrefabUtility.IsPartOfPrefabInstance(line.gameObject) &&
                !PrefabUtility.IsAddedGameObjectOverride(line.gameObject)) continue;

            lines.Add(line.gameObject);
        }

        foreach (GameObject line in lines) Object.DestroyImmediate(line);
        return lines.Count;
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

    private const string PromoMenu = "Tools/Zek Tycoon/Promo Video Mode";

    [MenuItem(PromoMenu, priority = 30)]
    public static void TogglePromoMode()
    {
        GameBalance balance = Resources.Load<GameBalance>("GameBalance");
        if (balance == null) { Debug.LogError("[Zek Tycoon] Не знайдено Resources/GameBalance.asset"); return; }

        Undo.RecordObject(balance, "Toggle Promo Mode");
        balance.promoMode = !balance.promoMode;
        EditorUtility.SetDirty(balance);
        AssetDatabase.SaveAssets();
        Debug.Log(balance.promoMode
            ? "[Zek Tycoon] Промо-режим УВІМКНЕНО (прискорена гра для зйомки). Не забудьте вимкнути перед релізом!"
            : "[Zek Tycoon] Промо-режим вимкнено.");
    }

    [MenuItem(PromoMenu, true)]
    private static bool TogglePromoModeValidate()
    {
        GameBalance balance = Resources.Load<GameBalance>("GameBalance");
        Menu.SetChecked(PromoMenu, balance != null && balance.promoMode);
        return !Application.isPlaying;
    }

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

/// <summary>Нагадує перед збіркою, якщо промо-режим (прискорена гра для реклами) лишився увімкненим.</summary>
public class PromoModeBuildCheck : UnityEditor.Build.IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
    {
        GameBalance balance = Resources.Load<GameBalance>("GameBalance");
        if (balance == null || !balance.promoMode) return;

        if (!Application.isBatchMode &&
            EditorUtility.DisplayDialog("Zek Tycoon",
                "Увімкнено Promo Video Mode — гра буде прискорена (гроші ×" + balance.promoIncomeMultiplier +
                "). Це лише для зйомки реклами.\n\nПродовжити збірку?", "Так, це для зйомки", "Скасувати"))
            return;

        throw new UnityEditor.Build.BuildFailedException("Promo Video Mode увімкнено — вимкніть його в Tools/Zek Tycoon перед релізом.");
    }
}
