using System;
using UnityEngine;

/// <summary>
/// Згода з політикою конфіденційності. Поки гравець її не прийняв, аналітика й реклама не запускаються.
/// Під час першого запуску (і після зміни версії політики в GameBalance) MetaUI показує вікно згоди.
/// </summary>
public static class PrivacyConsent
{
    public const string AcceptedVersionKey = "PrivacyAcceptedVersion";

    public static event Action Accepted;

    public static bool IsAccepted =>
        PlayerPrefs.GetInt(AcceptedVersionKey, 0) >= Mathf.Max(1, GameBalance.Default.privacyPolicyVersion);

    public static void Accept()
    {
        PlayerPrefs.SetInt(AcceptedVersionKey, Mathf.Max(1, GameBalance.Default.privacyPolicyVersion));
        PlayerPrefs.Save();
        GameAnalytics.Event("privacy_accepted");
        Accepted?.Invoke();
    }

    /// <summary>Відкриває політику в браузері. Посилання — з GameBalance (запасне — з SettingsUI сцени).</summary>
    public static void OpenPolicy()
    {
        string url = GameBalance.Default.privacyPolicyUrl;
        if (string.IsNullOrWhiteSpace(url)) url = SettingsUI.PrivacyUrl;
        if (!string.IsNullOrWhiteSpace(url)) Application.OpenURL(url);
    }
}
