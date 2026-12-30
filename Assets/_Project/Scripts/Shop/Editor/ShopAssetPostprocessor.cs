using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Base.ShopSystem.Editor
{
    /// <summary>
    /// Để việc thêm hàng chỉ còn là sửa CSV + thả PNG:
    /// tự đặt import settings cho ảnh shop, tự nạp icon vào ShopConfig và kiểm tra CSV ngay khi lưu.
    /// </summary>
    public class ShopAssetPostprocessor : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/_Project/Sprites/UI/Shop/";
        private const string IconFolder = ArtFolder + "Items";
        private const string CsvPath = "Assets/_Project/Config/shop_items.csv";
        private const string ConfigPath = "Assets/_Project/Config/ShopConfig.asset";

        private void OnPreprocessTexture()
        {
            // Chỉ đặt lần đầu, sau đó chỉnh tay thoải mái
            if (!assetPath.StartsWith(ArtFolder) || !assetImporter.importSettingsMissing) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool changed = imported.Concat(deleted).Concat(moved).Concat(movedFrom)
                .Any(path => path == CsvPath || path.StartsWith(IconFolder + "/"));
            if (changed) Sync();
        }

        [MenuItem("TheBeginning_2/Shop/Validate", priority = 200)]
        private static void Sync()
        {
            var config = AssetDatabase.LoadAssetAtPath<ShopConfig>(ConfigPath);
            if (config == null) return;
            List<Sprite> icons = AssetDatabase.FindAssets("t:Sprite", new[] { IconFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(icon => icon.name).ToList();
            config.SetIcons(icons);
            AssetDatabase.SaveAssetIfDirty(config);
            Debug.Log($"[Shop] {config.LoadItems().Count} món, {icons.Count} icon");
        }
    }
}
