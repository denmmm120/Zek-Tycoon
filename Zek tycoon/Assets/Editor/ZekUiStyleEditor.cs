using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Стиль інтерфейсу прямо в редакторі:
///  - створює спрайт панелей із заокругленими кутами (Assets/Resources/UI/RoundedRect.png);
///  - щойно відкривається сцена з верхньою панеллю (Boot), застосовує до неї стиль вікон,
///    тож панель виглядає так само і без запуску гри. Сцену після цього треба зберегти.
/// </summary>
[InitializeOnLoad]
internal static class ZekUiStyleEditor
{
    private const string SpritePath = "Assets/Resources/UI/RoundedRect.png";
    private const string FontFilePath = "Assets/Fonts/RussoOne/RussoOne-Regular.ttf";
    private const string FontAssetPath = "Assets/Resources/" + WorkshopTitleStyle.FontResource + ".asset";

    static ZekUiStyleEditor()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureRoundedSprite();
            EnsureFontAsset();
            for (int i = 0; i < SceneManager.sceneCount; i++) StyleScene(SceneManager.GetSceneAt(i));
        };
        EditorSceneManager.sceneOpened += (scene, mode) =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) StyleScene(scene);
        };
    }

    [MenuItem("Tools/Zek Tycoon/Apply UI Style (Top Bar)", priority = 5)]
    private static void ApplyFromMenu()
    {
        if (EditorApplication.isPlaying) return;
        EnsureRoundedSprite();
        EnsureFontAsset();

        bool styled = false;
        for (int i = 0; i < SceneManager.sceneCount; i++) styled |= StyleScene(SceneManager.GetSceneAt(i));

        if (!styled)
        {
            string boot = $"Assets/Scenes/{SaveSystem.BootScene}.unity";
            if (!File.Exists(boot) || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.OpenScene(boot, OpenSceneMode.Single);
            styled = StyleScene(scene);
        }

        Debug.Log(styled
            ? "[Zek Tycoon] Стиль верхньої панелі застосовано — збережіть сцену (Ctrl+S)."
            : "[Zek Tycoon] Верхня панель уже в новому стилі або її не знайдено.");
    }

    /// <summary>Застосовує стиль до верхньої панелі в сцені. true — якщо щось змінилось.</summary>
    private static bool StyleScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return false;

        bool changed = false;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (PersistentUI panel in root.GetComponentsInChildren<PersistentUI>(true))
            {
                if (TopBarStyle.IsApplied(panel.transform))
                {
                    if (TopBarStyle.HasLeaderboardButton(panel.transform) && TopBarStyle.HasLevelChip(panel.transform)) continue;

                    UIFactory.ResetRoundedCache();
                    Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "Add Top Button and Level");
                    TopBarStyle.AddLeaderboardButton(panel.transform);
                    TopBarStyle.AddLevelChip(panel.transform);
                    foreach (Transform child in panel.GetComponentsInChildren<Transform>(true))
                        EditorUtility.SetDirty(child.gameObject);
                    changed = true;
                    continue;
                }

                UIFactory.ResetRoundedCache();
                Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "Apply Top Bar Style");
                TopBarStyle.Apply(panel.transform);
                TopBarStyle.AddLeaderboardButton(panel.transform);
                TopBarStyle.AddLevelChip(panel.transform);
                foreach (Transform child in panel.GetComponentsInChildren<Transform>(true))
                    EditorUtility.SetDirty(child.gameObject);
                changed = true;
            }

            // Панель «Купити цех»
            foreach (WorkshopManager manager in root.GetComponentsInChildren<WorkshopManager>(true))
            {
                var so = new SerializedObject(manager);
                var buyPanel = so.FindProperty("globalBuyPanel")?.objectReferenceValue as GameObject;
                if (buyPanel == null || WorkshopPanelStyle.IsApplied(buyPanel)) continue;

                UIFactory.ResetRoundedCache();
                Undo.RegisterFullObjectHierarchyUndo(buyPanel, "Apply Workshop Panel Style");
                WorkshopPanelStyle.Apply(buyPanel,
                    so.FindProperty("buyWorkshopButton")?.objectReferenceValue as UnityEngine.UI.Button,
                    so.FindProperty("buyCostText")?.objectReferenceValue as TextMeshProUGUI);
                foreach (Transform child in buyPanel.GetComponentsInChildren<Transform>(true))
                    EditorUtility.SetDirty(child.gameObject);
                changed = true;
            }

            // Напис «Цех 1 / 4» у в'язницях
            foreach (WorkshopManager manager in root.GetComponentsInChildren<WorkshopManager>(true))
            {
                var title = new SerializedObject(manager).FindProperty("workshopTitleText")?.objectReferenceValue as TextMeshProUGUI;
                if (title == null) continue;

                bool needsFont = WorkshopTitleStyle.Font != null && title.font != WorkshopTitleStyle.Font;
                if (WorkshopTitleStyle.IsApplied(title) && !needsFont) continue;

                UIFactory.ResetRoundedCache();
                Undo.RegisterFullObjectHierarchyUndo(title.transform.parent.gameObject, "Apply Workshop Title Style");
                WorkshopTitleStyle.Apply(title);
                EditorUtility.SetDirty(title);
                EditorUtility.SetDirty(title.transform.parent.gameObject);
                changed = true;
            }
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Zek Tycoon] {scene.name}: інтерфейс переведено в новий стиль — збережіть сцену (Ctrl+S).");
        }
        return changed;
    }

    /// <summary>Створює шрифт TextMeshPro (динамічний) з Russo One, якщо його ще немає.</summary>
    private static void EnsureFontAsset()
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) != null) return;

        Font font = AssetDatabase.LoadAssetAtPath<Font>(FontFilePath);
        if (font == null) return;

        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        if (asset == null) return;

        Directory.CreateDirectory(Path.GetDirectoryName(FontAssetPath));
        asset.name = Path.GetFileNameWithoutExtension(FontAssetPath);
        AssetDatabase.CreateAsset(asset, FontAssetPath);

        if (asset.atlasTextures != null && asset.atlasTextures.Length > 0 && asset.atlasTextures[0] != null)
        {
            asset.atlasTextures[0].name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        }
        if (asset.material != null)
        {
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
        }

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(FontAssetPath);
    }

    /// <summary>Створює і налаштовує спрайт панелей, якщо його ще немає.</summary>
    private static void EnsureRoundedSprite()
    {
        if (!File.Exists(SpritePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));
            Texture2D texture = UIFactory.CreateRoundedTexture(UIFactory.RoundedSize, UIFactory.RoundedRadius);
            File.WriteAllBytes(SpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
        }

        var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
        if (importer == null) return;

        float r = UIFactory.RoundedRadius;
        Vector4 border = new Vector4(r, r, r, r);
        bool needsSetup = importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border;
        if (needsSetup)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border;
            settings.spritePixelsPerUnit = 100f;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Bilinear;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        UIFactory.ResetRoundedCache();
    }
}
