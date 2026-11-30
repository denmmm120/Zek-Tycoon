using System;
using UnityEngine;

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

    public static void OpenPolicy()
    {
        string url = GameBalance.Default.privacyPolicyUrl;
        if (string.IsNullOrWhiteSpace(url)) url = SettingsUI.PrivacyUrl;
        if (!string.IsNullOrWhiteSpace(url)) Application.OpenURL(url);
    }
}
