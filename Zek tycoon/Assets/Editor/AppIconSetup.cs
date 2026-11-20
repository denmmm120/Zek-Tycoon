using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

[InitializeOnLoad]
internal static class AppIconSetup
{
    private const string IconPath = "Assets/Icons/AppIcon.png";
    private const string BackgroundPath = "Assets/Icons/AppIcon_Background.png";
    private const string ForegroundPath = "Assets/Icons/AppIcon_Foreground.png";

    static AppIconSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) return;

            Texture2D[] current = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            bool applied = current != null && current.Length > 0 && current[0] == icon;
            if (!applied) Apply(false);
        };
    }

    [MenuItem("Tools/Zek Tycoon/Apply App Icon", priority = 6)]
    private static void ApplyFromMenu() => Apply(true);

    private static void Apply(bool showDialog)
    {
        PrepareTexture(IconPath);
        PrepareTexture(BackgroundPath);
        PrepareTexture(ForegroundPath);

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        Texture2D background = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
        Texture2D foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(ForegroundPath);
        if (icon == null) return;

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        ApplyPlatform(NamedBuildTarget.Android, icon, background, foreground);
        ApplyPlatform(NamedBuildTarget.iOS, icon, background, foreground);
        AssetDatabase.SaveAssets();

        if (showDialog)
            EditorUtility.DisplayDialog("Zek Tycoon",
                "App icon applied: Default Icon, iOS and Android (adaptive, round, legacy).", "OK");
    }

    private static void ApplyPlatform(NamedBuildTarget target, Texture2D icon, Texture2D background, Texture2D foreground)
    {
        PlatformIconKind[] kinds;
        try { kinds = PlayerSettings.GetSupportedIconKinds(target); }
        catch (System.Exception) { return; }
        if (kinds == null) return;

        foreach (PlatformIconKind kind in kinds)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(target, kind);
            if (icons == null || icons.Length == 0) continue;

            foreach (PlatformIcon platformIcon in icons)
            {
                if (platformIcon.maxLayerCount >= 2 && background != null && foreground != null)
                    platformIcon.SetTextures(background, foreground);
                else
                    platformIcon.SetTexture(icon);
            }
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }
    }

    private static void PrepareTexture(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        bool changed = importer.textureType != TextureImporterType.Default ||
                       importer.mipmapEnabled ||
                       importer.textureCompression != TextureImporterCompression.Uncompressed ||
                       importer.npotScale != TextureImporterNPOTScale.None ||
                       importer.maxTextureSize < 1024;
        if (!changed) return;

        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 1024;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }
}
