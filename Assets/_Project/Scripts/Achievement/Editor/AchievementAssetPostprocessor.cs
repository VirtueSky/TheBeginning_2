using System.Collections.Generic;
using System.Linq;
using Base.ShopSystem;
using UnityEditor;
using UnityEngine;

namespace Base.AchievementSystem.Editor
{
    /// <summary>
    /// Để việc thêm mốc chỉ còn là sửa CSV + thả PNG:
    /// tự đặt import settings cho ảnh, tự nạp icon group vào AchievementConfig và kiểm tra CSV ngay khi lưu.
    /// </summary>
    public class AchievementAssetPostprocessor : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/_Project/Sprites/UI/Achievement/";
        private const string IconFolder = ArtFolder + "Groups";
        private const string CsvPath = "Assets/_Project/Config/achievements.csv";
        private const string ConfigPath = "Assets/_Project/Config/AchievementConfig.asset";
        private const string ShopConfigPath = "Assets/_Project/Config/ShopConfig.asset";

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

        [MenuItem("TheBeginning_2/Achievement/Validate", priority = 201)]
        private static void Sync()
        {
            var config = AssetDatabase.LoadAssetAtPath<AchievementConfig>(ConfigPath);
            if (config == null || !AssetDatabase.IsValidFolder(IconFolder)) return;
            List<Sprite> icons = AssetDatabase.FindAssets("t:Sprite", new[] { IconFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(icon => icon.name).ToList();
            config.SetIcons(icons);
            AssetDatabase.SaveAssetIfDirty(config);

            var errors = new List<string>();
            List<Achievement> achievements = AchievementCsvParser.Parse(config.Csv, errors);
            List<AchievementGroup> groups = AchievementCsvParser.BuildGroups(achievements, errors);
            errors.AddRange(groups.Where(group => config.GetIcon(group.Id) == null).Select(group => $"group '{group.Id}' chưa có ảnh ic_{group.Id}.png"));

            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(ShopConfigPath);
            if (shop != null)
            {
                List<ShopItem> items = shop.LoadItems();
                errors.AddRange(achievements.Where(a => a.RewardType == RewardType.Skin && items.All(item => item.Id != a.Reward))
                    .Select(a => $"'{a.Id}' thưởng skin '{a.Reward}' không có trong shop"));
            }

            // AssetFinder của Sunflower2 có thể tắt hết log trong Editor, xem Shop.Log
            Debug.unityLogger.logEnabled = true;
            foreach (string error in errors) Debug.LogError($"[Achievement] achievements.csv - {error}", config);
            Debug.Log($"[Achievement] {groups.Count} group, {groups.Sum(group => group.Tiers.Count)} mốc, {icons.Count} icon, {errors.Count} lỗi");
        }
    }
}
