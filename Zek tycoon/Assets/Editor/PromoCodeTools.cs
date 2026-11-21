using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Промокоди в ShopConfig: замінює текст коду на його хеш, щоб код не можна було витягнути з файлів гри.
///  - ⋮ (меню компонента) на ShopConfig → Hash promo codes, або Tools → Zek Tycoon → Hash promo codes;
///  - перед кожною збіркою це робиться автоматично.
/// Сам код після хешування ніде не зберігається — запишіть його собі (поле Note — для підказки, без самого коду).
/// </summary>
public class PromoCodeTools : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    [MenuItem("CONTEXT/ShopConfig/Hash promo codes")]
    private static void HashFromContext(MenuCommand command) => HashCodes(command.context as ShopConfig, true);

    [MenuItem("Tools/Zek Tycoon/Hash promo codes", priority = 40)]
    private static void HashFromMenu() => HashCodes(Resources.Load<ShopConfig>("ShopConfig"), true);

    public void OnPreprocessBuild(BuildReport report) => HashCodes(Resources.Load<ShopConfig>("ShopConfig"), false);

    private static void HashCodes(ShopConfig config, bool showDialog)
    {
        if (config == null || config.promoCodes == null) return;

        int hashed = 0;
        foreach (PromoCodeDef def in config.promoCodes)
        {
            if (def == null || string.IsNullOrWhiteSpace(def.code)) continue;
            def.codeHash = PromoCodes.Hash(def.code);
            def.code = string.Empty;
            hashed++;
        }

        if (hashed > 0)
        {
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PromoCodes] Захешовано промокодів: {hashed}");
        }
        if (showDialog)
            EditorUtility.DisplayDialog("Промокоди",
                hashed > 0 ? $"Захешовано: {hashed}. Текст кодів прибрано з гри — збережіть їх у себе." : "Усі промокоди вже захешовані.", "OK");
    }

    [MenuItem("Tools/Zek Tycoon/Copy promo code hash…", priority = 41)]
    private static void CopyHash()
    {
        // Для balance.json: хеш нового коду, який видається без оновлення гри
        string code = EditorInputDialog.Show("Хеш промокоду", "Введіть код:", "");
        if (string.IsNullOrWhiteSpace(code)) return;
        string hash = PromoCodes.Hash(code);
        EditorGUIUtility.systemCopyBuffer = hash;
        EditorUtility.DisplayDialog("Хеш промокоду", $"Скопійовано в буфер обміну:\n{hash}\n\nВставте його в balance.json → promoCodes → codeHash.", "OK");
    }
}

/// <summary>Просте вікно з полем введення (у Unity немає вбудованого).</summary>
public class EditorInputDialog : EditorWindow
{
    private string message;
    private string value;
    private bool done;

    public static string Show(string title, string message, string initial)
    {
        var window = CreateInstance<EditorInputDialog>();
        window.titleContent = new GUIContent(title);
        window.message = message;
        window.value = initial;
        window.minSize = window.maxSize = new Vector2(360, 110);
        window.ShowModalUtility();
        return window.done ? window.value : null;
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField(message);
        GUI.SetNextControlName("value");
        value = EditorGUILayout.TextField(value);
        EditorGUI.FocusTextInControl("value");
        GUILayout.FlexibleSpace();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("OK") || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return))
        {
            done = true;
            Close();
        }
        if (GUILayout.Button("Скасувати")) Close();
        EditorGUILayout.EndHorizontal();
    }
}
