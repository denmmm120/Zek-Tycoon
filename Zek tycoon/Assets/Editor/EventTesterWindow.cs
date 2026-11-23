using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools → Zek Tycoon → Event Tester.
/// Запуск випадкових подій вручну в Play Mode: будь-яку подію одразу, наступну випадкову через кілька секунд,
/// завершити поточну успіхом чи провалом. Лише для редактора — у білд не потрапляє.
/// </summary>
public class EventTesterWindow : EditorWindow
{
    [MenuItem("Tools/Zek Tycoon/Event Tester", priority = 21)]
    private static void Open() => GetWindow<EventTesterWindow>("Event Tester");

    private string message;
    private MessageType messageType = MessageType.Info;

    private void OnInspectorUpdate() => Repaint(); // таймери оновлюються кілька разів на секунду

    private void OnGUI()
    {
        GameBalance balance = Resources.Load<GameBalance>("GameBalance");
        if (balance == null)
        {
            EditorGUILayout.HelpBox("Не знайдено Assets/Resources/GameBalance.asset", MessageType.Error);
            return;
        }

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Запусти Play Mode і зайди у в'язницю — тоді кнопки запрацюють.", MessageType.Info);
            DrawList(balance, false);
            return;
        }

        // Стан
        string activeId = RandomEvents.ActiveEventId;
        EditorGUILayout.LabelField("Зараз", activeId != null
            ? $"{activeId}  (ще {RandomEvents.ActiveTimeLeft:0} с)"
            : "подій немає", EditorStyles.boldLabel);

        float next = RandomEvents.SecondsUntilNext;
        string block = RandomEvents.BlockReason;
        EditorGUILayout.LabelField("Наступна випадкова", block != null ? "не йде: " + BlockText(block)
            : next >= 0f ? $"через {next:0} с" : "ще не заплановано");

        EditorGUILayout.Space();
        DrawList(balance, true);

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Випадкова через 3 с", GUILayout.Height(26)))
        {
            RandomEvents.DebugScheduleIn(3f);
            Show(block != null ? "Таймер виставлено, але події зараз не йдуть самі: " + BlockText(block) : "Наступна подія — за 3 с",
                block != null ? MessageType.Warning : MessageType.Info);
        }
        GUI.enabled = activeId != null;
        if (GUILayout.Button("Завершити ✔", GUILayout.Height(26))) RandomEvents.DebugFinish(true);
        if (GUILayout.Button("Завершити ✖", GUILayout.Height(26))) RandomEvents.DebugFinish(false);
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, messageType);
    }

    private void DrawList(GameBalance balance, bool interactive)
    {
        EditorGUILayout.LabelField("Запустити зараз", EditorStyles.boldLabel);
        if (balance.randomEvents == null || balance.randomEvents.Length == 0)
        {
            EditorGUILayout.HelpBox("У GameBalance → Random Events немає подій.", MessageType.Warning);
            return;
        }

        GUI.enabled = interactive;
        foreach (RandomEventDef def in balance.randomEvents)
        {
            if (def == null) continue;
            if (GUILayout.Button($"{def.id}   ({def.type}, {def.durationSeconds:0} с)", GUILayout.Height(24)))
            {
                string error = RandomEvents.DebugStart(def.id);
                Show(error ?? $"Запущено: {def.id}", error != null ? MessageType.Warning : MessageType.Info);
            }
        }
        GUI.enabled = true;
    }

    private void Show(string text, MessageType type)
    {
        message = text;
        messageType = type;
    }

    private static string BlockText(string reason)
    {
        switch (reason)
        {
            case "not_in_prison": return "ти не у в'язниці";
            case "tutorial": return "іде туторіал";
            case "player_level": return "рівень гравця нижчий за Event Min Player Level";
            case "no_events": return "список подій порожній";
            default: return reason;
        }
    }
}
