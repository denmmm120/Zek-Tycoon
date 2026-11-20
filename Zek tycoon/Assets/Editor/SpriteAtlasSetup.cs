using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

[InitializeOnLoad]
internal static class SpriteAtlasSetup
{
    private const string Folder = "Assets/Atlases";

    private static readonly (string name, string source, int maxSize)[] Atlases =
    {
        ("Zeks_Atlas", "Assets/Sprites/Prisoners", 4096),
        ("Guards_Atlas", "Assets/Sprites/Guardians", 4096),
        ("World_Atlas", "Assets/Sprites/Objects", 2048),
    };

    private static readonly string[] UiAtlases =
    {
        "Assets/Sprites/UI/Buttons.spriteatlasv2",
        "Assets/Sprites/UI/UII.spriteatlasv2",
    };

    static SpriteAtlasSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (var (name, _, _) in Atlases)
                if (!File.Exists(PathOf(name))) { Apply(false); return; }
        };
    }

    [MenuItem("Tools/Zek Tycoon/Create Sprite Atlases", priority = 7)]
    private static void ApplyFromMenu() => Apply(true);

    private static string PathOf(string name) => $"{Folder}/{name}.spriteatlasv2";

    private static void Apply(bool showDialog)
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Atlases");

        int created = 0;
        foreach (var (name, source, maxSize) in Atlases)
        {
            string path = PathOf(name);
            if (!File.Exists(path))
            {
                Object folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(source);
                if (folder == null) continue;

                var atlas = new SpriteAtlasAsset();
                atlas.Add(new[] { folder });
                SpriteAtlasAsset.Save(atlas, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                created++;
            }
            Configure(path, maxSize);
        }

        foreach (string path in UiAtlases)
            if (File.Exists(path)) Configure(path, 0);

        AssetDatabase.SaveAssets();
        SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);

        if (showDialog)
            EditorUtility.DisplayDialog("Zek Tycoon",
                $"Sprite atlases ready in {Folder} (new: {created}). UI atlases updated: no rotation, no tight packing.", "OK");
    }

    private static void Configure(string path, int maxSize)
    {
        if (!(AssetImporter.GetAtPath(path) is SpriteAtlasImporter importer)) return;

        importer.includeInBuild = true;
        importer.packingSettings = new SpriteAtlasPackingSettings
        {
            enableRotation = false,
            enableTightPacking = false,
            enableAlphaDilation = false,
            padding = 4,
            blockOffset = 1
        };
        importer.textureSettings = new SpriteAtlasTextureSettings
        {
            readable = false,
            generateMipMaps = false,
            sRGB = true,
            filterMode = FilterMode.Bilinear
        };

        if (maxSize > 0)
        {
            TextureImporterPlatformSettings platform = importer.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = maxSize;
            platform.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformSettings(platform);
        }

        importer.SaveAndReimport();
    }
}
