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

        foreach (var (family, style) in Candidates)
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
