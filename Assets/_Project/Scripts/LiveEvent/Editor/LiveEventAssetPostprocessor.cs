using System;
using System.Collections.Generic;
using System.Linq;
using Base.ShopSystem;
using UnityEditor;
using UnityEngine;

namespace Base.LiveEventSystem.Editor
{
    /// <summary>
    /// Tự nạp theme vào LiveEventConfig và kiểm tra live_events.json ngay khi lưu,
    /// dùng đúng bộ đọc và luật kiểm tra của game.
    /// </summary>
    public class LiveEventAssetPostprocessor : AssetPostprocessor
    {
        private const string JsonPath = "Assets/_Project/Config/live_events.json";
        private const string ThemeFolder = "Assets/_Project/Config/LiveEventThemes";
        private const string ConfigPath = "Assets/_Project/Config/LiveEventConfig.asset";
        private const string ShopConfigPath = "Assets/_Project/Config/ShopConfig.asset";

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool changed = imported.Concat(deleted).Concat(moved).Concat(movedFrom)
                .Any(path => path == JsonPath || path.StartsWith(ThemeFolder + "/"));
            if (changed) Sync();
        }

        [MenuItem("TheBeginning_2/Live Event/Validate", priority = 202)]
        private static void Sync()
        {
            var config = AssetDatabase.LoadAssetAtPath<LiveEventConfig>(ConfigPath);
            if (config == null || !AssetDatabase.IsValidFolder(ThemeFolder)) return;
            config.SetThemes(AssetDatabase.FindAssets("t:LiveEventTheme", new[] { ThemeFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<LiveEventTheme>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(theme => theme.name).ToList());
            AssetDatabase.SaveAssetIfDirty(config);

            var errors = new List<string>();
            var warnings = new List<string>();
            int count = Validate(config, errors, warnings);

            // AssetFinder của Sunflower2 có thể tắt hết log trong Editor, xem Shop.Log
            Debug.unityLogger.logEnabled = true;
            foreach (string error in errors) Debug.LogError($"[LiveEvent] live_events.json - {error}", config);
            foreach (string warning in warnings) Debug.LogWarning($"[LiveEvent] live_events.json - {warning}", config);
            Debug.Log($"[LiveEvent] {count} event hợp lệ, {errors.Count} lỗi, {warnings.Count} cảnh báo");
        }

        /// <summary>Trả về số event hợp lệ.</summary>
        private static int Validate(LiveEventConfig config, List<string> errors, List<string> warnings)
        {
            // Thưởng skin cần danh sách món. Khi đang chơi thì game đã nạp rồi
            var shop = AssetDatabase.LoadAssetAtPath<ShopConfig>(ShopConfigPath);
            if (!Application.isPlaying && shop != null) Shop.Init(shop);

            var reader = new EventConfigReader(LiveEventInstaller.CreateModules(), LiveEventInstaller.CreatePorts(config).RewardGivers);
            List<EventDefinition> events = reader.Read(config.Json, errors);
            if (events == null) return 0;

            long now = LiveEventClock.ToUnix(DateTime.UtcNow);
            foreach (EventDefinition e in events)
            {
                if (!LiveEventInstaller.HasPopup(e.Type)) errors.Add($"event '{e.Id}': loại '{e.Type}' chưa đăng ký popup trong LiveEventInstaller");
                if (!config.HasTheme(e.Theme)) warnings.Add($"event '{e.Id}': không có theme '{e.Theme}', sẽ dùng theme đầu tiên");
                if (string.IsNullOrWhiteSpace(e.Title)) warnings.Add($"event '{e.Id}': chưa có title");
                if (!e.TryGetOccurrence(now, out _)) warnings.Add($"event '{e.Id}': đã kết thúc, không còn chạy lần nào");
            }

            return events.Count;
        }
    }
}
