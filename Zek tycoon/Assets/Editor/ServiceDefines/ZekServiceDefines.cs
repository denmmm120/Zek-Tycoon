using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

/// <summary>
/// Вмикає код сервісів, коли встановлено відповідний пакет:
///  Ads Mediation (LevelPlay) → ZEK_LEVELPLAY, Authentication → ZEK_UGS_AUTH, Cloud Save → ZEK_UGS_CLOUDSAVE,
///  Analytics → ZEK_UGS_ANALYTICS, Mobile Notifications → ZEK_NOTIFICATIONS, Google Play Games → ZEK_GPGS,
///  In-App Purchasing → ZEK_IAP.
/// Лежить в окремій збірці, тож працює, навіть якщо основний код тимчасово не компілюється.
/// </summary>
[InitializeOnLoad]
internal static class ZekServiceDefines
{
    // Пакет або папка в Assets (Google Play Games for Unity ставиться і як .unitypackage, і як пакет)
    private static readonly (string define, string package, string folder)[] Services =
    {
        ("ZEK_LEVELPLAY", "com.unity.services.levelplay", null),
        ("ZEK_UGS_AUTH", "com.unity.services.authentication", null),
        ("ZEK_UGS_CLOUDSAVE", "com.unity.services.cloudsave", null),
        ("ZEK_UGS_LEADERBOARDS", "com.unity.services.leaderboards", null),
        ("ZEK_UGS_ANALYTICS", "com.unity.services.analytics", null),
        ("ZEK_NOTIFICATIONS", "com.unity.mobile.notifications", null),
        ("ZEK_GPGS", "com.google.play.games", "Assets/GooglePlayGames"),
        ("ZEK_IAP", "com.unity.purchasing", null),
    };

    private static readonly NamedBuildTarget[] Targets =
    {
        NamedBuildTarget.Android,
        NamedBuildTarget.iOS,
        NamedBuildTarget.Standalone,
    };

    // Під Web сервісні символи не ставляться взагалі (ці SDK там не працюють), а прапорець itch.io — так
    private static readonly NamedBuildTarget[] ItchTargets =
    {
        NamedBuildTarget.Android,
        NamedBuildTarget.Standalone,
        NamedBuildTarget.WebGL,
    };

    // ---------- Збірка для itch.io ----------

    private const string ItchDefine = "ZEK_ITCHIO";
    private const string ItchMenu = "Tools/Zek Tycoon/Itch.io Build";

    /// <summary>Сервіси, яких немає в збірці для itch.io: реклама, магазин Google Play і Google Play Games.</summary>
    private static readonly HashSet<string> DisabledForItch = new HashSet<string> { "ZEK_LEVELPLAY", "ZEK_IAP", "ZEK_GPGS" };

    private static bool IsItchBuild
    {
        get
        {
            try { return PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';').Contains(ItchDefine); }
            catch (Exception) { return false; }
        }
    }

    [MenuItem(ItchMenu, priority = 31)]
    private static void ToggleItchBuild()
    {
        bool enable = !IsItchBuild;
        foreach (NamedBuildTarget target in ItchTargets)
        {
            string current;
            try { current = PlayerSettings.GetScriptingDefineSymbols(target); }
            catch (Exception) { continue; }

            var defines = new List<string>(current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
            defines.Remove(ItchDefine);
            if (enable) defines.Add(ItchDefine);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
        }

        Apply();
        EditorUtility.DisplayDialog("Zek Tycoon", enable
            ? "Увімкнено збірку для itch.io: без магазину, реклами й Google Play.\n\nНе забудьте вимкнути перед збіркою для Google Play."
            : "Вимкнено збірку для itch.io: магазин, реклама й Google Play знову працюють.", "OK");
    }

    [MenuItem(ItchMenu, true)]
    private static bool ToggleItchBuildValidate()
    {
        Menu.SetChecked(ItchMenu, IsItchBuild);
        return true;
    }

    static ZekServiceDefines()
    {
        EditorApplication.delayCall += Apply;
        UnityEditor.PackageManager.Events.registeredPackages += _ => EditorApplication.delayCall += Apply;
    }

    [MenuItem("Tools/Zek Tycoon/Refresh Service Defines", priority = 30)]
    private static void Apply()
    {
        var found = new HashSet<string>();
        foreach (var (_, package, folder) in Services)
        {
            try
            {
                if (UnityEditor.PackageManager.PackageInfo.FindForPackageName(package) != null ||
                    (!string.IsNullOrEmpty(folder) && AssetDatabase.IsValidFolder(folder)))
                    found.Add(package);
            }
            catch (Exception)
            {
            }
        }

        foreach (NamedBuildTarget target in Targets)
        {
            string current;
            try { current = PlayerSettings.GetScriptingDefineSymbols(target); }
            catch (Exception) { continue; }

            var defines = new List<string>(current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
            bool itch = defines.Contains(ItchDefine);
            bool changed = false;
            foreach (var (define, package, _) in Services)
            {
                bool want = found.Contains(package) && !(itch && DisabledForItch.Contains(define));
                bool has = defines.Contains(define);
                if (want && !has) { defines.Add(define); changed = true; }
                else if (!want && has) { defines.Remove(define); changed = true; }
            }

            if (changed) PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
        }
    }
}
