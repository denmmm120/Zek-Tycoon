using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools → Zek Tycoon → Balance Simulator.
/// Показує, за скільки часу активної гри гравець відкриває кожен цех і кожну в'язницю з поточним GameBalance,
/// і експортує balance.json — його можна викласти на GitHub Pages, щоб змінити баланс без оновлення гри.
/// </summary>
public class BalanceSimulatorWindow : EditorWindow
{
    private const string VersionKey = "ZekTycoon.BalanceExportVersion";

    private BalanceModel.Result result;
    private Vector2 scroll;
    private float manualEfficiency = 0.5f;
    private float walkDistance = 3.5f;
    private float maxHours = 200f;

    [MenuItem("Tools/Zek Tycoon/Balance Simulator", priority = 20)]
    private static void Open() => GetWindow<BalanceSimulatorWindow>("Balance Simulator");

    private void OnEnable() => Simulate();

    private void OnGUI()
    {
        GameBalance balance = LoadBalance();
        if (balance == null)
        {
            EditorGUILayout.HelpBox("Не знайдено Assets/Resources/GameBalance.asset", MessageType.Error);
            return;
        }

        EditorGUILayout.HelpBox(
            "Бот купує те, що найшвидше окупається, і відкриває цехи та в'язниці, щойно вистачає грошей і рівня. " +
            "Рахується лише активна гра — без офлайн-доходу, бустів, реклами, престижу й рис зеків. " +
            "Реальні гравці з офлайном просуваються приблизно в 1.5–3 рази швидше.", MessageType.Info);

        EditorGUI.BeginChangeCheck();
        manualEfficiency = EditorGUILayout.Slider(new GUIContent("Ручна гра (без охоронця)",
            "Яку частку часу зек працює, поки гравець сам тисне RUN (1 — миттєво після кожної ходки)"), manualEfficiency, 0.1f, 1f);
        walkDistance = EditorGUILayout.Slider(new GUIContent("Відстань дерево–склад"), walkDistance, 1f, 8f);
        maxHours = EditorGUILayout.Slider(new GUIContent("Межа розрахунку (год)"), maxHours, 10f, 1000f);
        if (EditorGUI.EndChangeCheck()) Simulate();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Перерахувати", GUILayout.Height(28))) Simulate();
        if (GUILayout.Button("Відкрити GameBalance", GUILayout.Height(28))) Selection.activeObject = balance;
        if (GUILayout.Button("Експорт balance.json…", GUILayout.Height(28))) Export(balance);
        EditorGUILayout.EndHorizontal();

        if (result == null) return;

        EditorGUILayout.Space();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        Row("Подія", "Час гри", "Рівень", "Дохід/с", "Чекав рівня", true);
        foreach (BalanceModel.Milestone m in result.milestones)
            Row(m.title, BalanceModel.FormatTime(m.seconds), m.playerLevel.ToString(),
                BalanceModel.FormatNumber(m.incomePerSecond), m.waitedForLevel > 1 ? BalanceModel.FormatTime(m.waitedForLevel) : "—", false);
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Перше очко престижу", BalanceModel.FormatTime(result.firstPrestigeSeconds));
        EditorGUILayout.LabelField(result.finished ? "Усе відкрито за" : "За межу розрахунку не встиг",
            BalanceModel.FormatTime(result.totalSeconds) + $"  (рівень {result.finalLevel})");

        if (Event.current.type == EventType.Repaint && result != null) { }
    }

    private static void Row(string a, string b, string c, string d, string e, bool bold)
    {
        GUIStyle style = bold ? EditorStyles.boldLabel : EditorStyles.label;
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(a, style, GUILayout.Width(200));
        EditorGUILayout.LabelField(b, style, GUILayout.Width(110));
        EditorGUILayout.LabelField(c, style, GUILayout.Width(55));
        EditorGUILayout.LabelField(d, style, GUILayout.Width(90));
        EditorGUILayout.LabelField(e, style, GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();
    }

    private static GameBalance LoadBalance() => Resources.Load<GameBalance>("GameBalance");

    private void Simulate()
    {
        GameBalance balance = LoadBalance();
        if (balance == null) return;
        BalanceModel.Input input = BuildInput(balance);
        input.manualEfficiency = manualEfficiency;
        input.walkDistance = walkDistance;
        input.maxHours = maxHours;
        result = BalanceModel.Run(input);
        Repaint();
    }

    public static BalanceModel.Input BuildInput(GameBalance b)
    {
        var input = new BalanceModel.Input
        {
            woodPrice = b.woodPrice,
            workshopIncomeExponent = b.workshopIncomeExponent,
            conveyorBasePrice = b.conveyorBasePrice,
            conveyorPriceGrowth = b.conveyorPriceGrowth,
            maxConveyors = b.maxConveyorsPerWorkshop,
            guardHireCostGrowth = b.guardHireCostGrowth,
            levelBaseXp = b.levelBaseXp,
            levelXpGrowth = b.levelXpGrowth,
            maxPlayerLevel = b.maxPlayerLevel,
            xpPerWood = b.xpPerWood,
            xpWoodWorkshopBonus = b.xpWoodWorkshopBonus,
            xpWoodPrisonBonus = b.xpWoodPrisonBonus,
            xpConveyorBought = b.xpConveyorBought,
            xpZekUpgrade = b.xpZekUpgrade,
            xpGuardHired = b.xpGuardHired,
            xpGuardUpgrade = b.xpGuardUpgrade,
            xpWorkshopBought = b.xpWorkshopBought,
            xpPrisonBought = b.xpPrisonBought,
            prestigeBaseEarnings = b.prestigeBaseEarnings,
        };

        if (b.zekLevels != null && b.zekLevels.levels != null)
            input.zekLevels = Array.ConvertAll(b.zekLevels.levels, z => new BalanceModel.ZekLevel
            {
                cost = z.upgradeCost, speed = z.moveSpeed, capacity = z.woodCapacity, chop = z.chopDuration
            });

        GuardDataSO guard = b.starterGuards != null && b.starterGuards.Length > 0 ? b.starterGuards[0] : null;
        if (guard != null && guard.levels != null)
            input.guardLevels = guard.levels.ConvertAll(g => new BalanceModel.GuardLevel
            {
                cost = g.upgradeCost, speedMultiplier = g.SpeedMultiplier
            }).ToArray();

        if (b.prisons != null)
            input.prisons = Array.ConvertAll(b.prisons, p => new BalanceModel.Prison
            {
                name = p.sceneName,
                incomeMultiplier = p.incomeMultiplier,
                costMultiplier = p.costMultiplier,
                resourceValue = p.resource != null ? p.resource.valueMultiplier : 1,
                workshopCosts = p.workshopCosts,
                workshopLevels = p.workshopLevels
            });
        return input;
    }

    // ---------- Експорт ----------

    [Serializable]
    private class ZekLevelsExport
    {
        public ZekLevelsData.ZekLevelStats[] zekLevels;
    }

    private static void Export(GameBalance balance)
    {
        int version = EditorPrefs.GetInt(VersionKey, 0) + 1;
        string defaultFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs"));
        string path = EditorUtility.SaveFilePanel("Зберегти balance.json", Directory.Exists(defaultFolder) ? defaultFolder : "", "balance", "json");
        if (string.IsNullOrEmpty(path)) return;

        string balanceJson = StripReferences(JsonUtility.ToJson(balance));
        string zekJson = balance.zekLevels != null
            ? StripReferences(JsonUtility.ToJson(new ZekLevelsExport { zekLevels = balance.zekLevels.levels }))
            : "{}";
        // {"zekLevels":[...]} → [...]
        Match zek = Regex.Match(zekJson, "^\\{\"zekLevels\":(.*)\\}$", RegexOptions.Singleline);

        string json = "{\n  \"version\": " + version + ",\n  \"balance\": " + balanceJson +
                      (zek.Success ? ",\n  \"zekLevels\": " + zek.Groups[1].Value : "") + "\n}\n";
        File.WriteAllText(path, json);
        EditorPrefs.SetInt(VersionKey, version);
        EditorUtility.DisplayDialog("Balance Simulator",
            $"Збережено версію {version}:\n{path}\n\nВикладіть файл на GitHub Pages за адресою з GameBalance → Remote Balance Url. " +
            "Гравці отримають новий баланс при наступному запуску гри.", "OK");
    }

    /// <summary>Прибирає з JSON посилання на ассети ({"instanceID":…}) — у файлі балансу вони не потрібні.</summary>
    private static string StripReferences(string json)
    {
        json = Regex.Replace(json, "\"\\w+\":\\{\"instanceID\":-?\\d+\\},?", "");
        json = Regex.Replace(json, "\"\\w+\":\\[(\\{\"instanceID\":-?\\d+\\},?)*\\],?", "");
        json = Regex.Replace(json, ",\\s*([}\\]])", "$1");
        return json;
    }
}
