using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public static class CjkFontFallback
{
    private static readonly (string family, string style)[] Candidates =
    {
        ("Noto Sans CJK SC", "Regular"),
        ("Noto Sans SC", "Regular"),
        ("Source Han Sans SC", "Regular"),
        ("Noto Sans CJK JP", "Regular"),
        ("Droid Sans Fallback", "Regular"),
        ("PingFang SC", "Regular"),
        ("Hiragino Sans GB", "W3"),
        ("Heiti SC", "Light"),
        ("STHeiti", "Light"),
        ("Microsoft YaHei", "Regular"),
        ("SimHei", "Regular"),
    };

    private static TMP_FontAsset font;
    private static List<TMP_FontAsset> patchedList;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (font != null) return;

        // Спершу пробуємо шрифти, які справді є в системі (так шукається швидше).
        // TextMeshPro пише в консоль рядок про кожен ненайдений шрифт — на час пошуку вимикаємо лог,
        // щоб не засмічувати консоль 9 «помилками», які насправді не є помилками.
        var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (string name in Font.GetOSInstalledFontNames()) installed.Add(name);
        }
        catch (Exception)
        {
        }

        var ordered = new List<(string family, string style)>();
        foreach (var candidate in Candidates) if (installed.Contains(candidate.family)) ordered.Add(candidate);
        foreach (var candidate in Candidates) if (!installed.Contains(candidate.family)) ordered.Add(candidate);

        bool logWasEnabled = Debug.unityLogger.logEnabled;
        Debug.unityLogger.logEnabled = false;
        try
        {
            foreach (var (family, style) in ordered)
            {
                try
                {
                    font = TMP_FontAsset.CreateFontAsset(family, style);
                }
                catch (Exception)
                {
                    font = null;
                }
                if (font != null) break;
            }
        }
        finally
        {
            Debug.unityLogger.logEnabled = logWasEnabled;
        }
        if (font == null) return;

        font.name = "CJK Fallback";

        List<TMP_FontAsset> fallbacks;
        try
        {
            fallbacks = TMP_Settings.fallbackFontAssets;
            if (fallbacks == null)
            {
                fallbacks = new List<TMP_FontAsset>();
                TMP_Settings.fallbackFontAssets = fallbacks;
            }
        }
        catch (Exception)
        {
            return;
        }

        if (!fallbacks.Contains(font)) fallbacks.Add(font);
        patchedList = fallbacks;
        Application.quitting += Uninstall;
    }

    private static void Uninstall()
    {
        if (patchedList != null && font != null) patchedList.Remove(font);
        patchedList = null;
    }
}
