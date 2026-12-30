using System;
using System.Collections.Generic;
using System.Linq;

namespace Base.AchievementSystem
{
    /// <summary>
    /// Đọc achievements.csv. Dòng lỗi bị bỏ qua và ghi vào errors, các dòng còn lại vẫn dùng được.
    /// </summary>
    public static class AchievementCsvParser
    {
        private static readonly string[] Columns =
            { "id", "group", "tier", "stat", "target", "reward_type", "reward", "title", "desc" };

        public static List<Achievement> Parse(string csv, List<string> errors)
        {
            var achievements = new List<Achievement>();
            var ids = new HashSet<string>();
            string[] lines = csv.TrimStart('\uFEFF').Split('\n');

            // Excel ở một số ngôn ngữ (có tiếng Việt) lưu CSV bằng dấu ';'
            char separator = lines[0].Contains(";") ? ';' : ',';
            string[] header = Split(lines[0], separator);

            var indexes = new Dictionary<string, int>();
            foreach (string column in Columns)
            {
                indexes[column] = Array.IndexOf(header, column);
                if (indexes[column] < 0) errors.Add($"Thiếu cột '{column}'");
            }

            if (errors.Count > 0) return achievements;

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] cells = Split(lines[i], separator);
                Achievement achievement = null;
                string error = cells.Length != header.Length
                    ? $"có {cells.Length} cột, cần {header.Length} (text không được chứa '{separator}')"
                    : ParseRow(column => cells[indexes[column]], out achievement);
                if (error == null && !ids.Add(achievement.Id)) error = $"trùng id '{achievement.Id}'";

                if (error == null) achievements.Add(achievement);
                else errors.Add($"Dòng {i + 1}: {error}");
            }

            return achievements;
        }

        /// <summary>
        /// Gộp các mốc theo group, giữ thứ tự group trong CSV. Mốc có target không lớn hơn tier trước bị bỏ.
        /// </summary>
        public static List<AchievementGroup> BuildGroups(List<Achievement> achievements, List<string> errors)
        {
            var groups = new List<AchievementGroup>();
            foreach (var rows in achievements.GroupBy(a => a.Group))
            {
                var group = new AchievementGroup { Id = rows.Key };
                foreach (Achievement achievement in rows.OrderBy(a => a.Tier))
                {
                    Achievement previous = group.Tiers.LastOrDefault();
                    if (previous != null && achievement.Tier == previous.Tier)
                        errors.Add($"'{achievement.Id}' trùng tier {achievement.Tier} với '{previous.Id}'");
                    else if (previous != null && achievement.Stat != previous.Stat)
                        errors.Add($"'{achievement.Id}' khác stat với '{previous.Id}' trong cùng group");
                    else if (previous != null && achievement.Target <= previous.Target)
                        errors.Add($"'{achievement.Id}' có target {achievement.Target}, phải lớn hơn {previous.Target} của '{previous.Id}'");
                    else
                        group.Tiers.Add(achievement);
                }

                groups.Add(group);
            }

            return groups;
        }

        /// <summary>Trả về nội dung lỗi, null nếu hợp lệ.</summary>
        private static string ParseRow(Func<string, string> cell, out Achievement achievement)
        {
            achievement = new Achievement
            {
                Id = cell("id"),
                Group = cell("group"),
                Reward = cell("reward"),
                Title = cell("title"),
                Desc = cell("desc"),
            };

            if (achievement.Id == "") return "id trống";
            if (achievement.Group == "") return "group trống";
            if (!int.TryParse(cell("tier"), out achievement.Tier) || achievement.Tier <= 0) return $"tier '{cell("tier")}' không hợp lệ";
            if (!TryParseEnum(cell("stat"), out achievement.Stat)) return $"stat '{cell("stat")}' không có trong StatType";
            if (!long.TryParse(cell("target"), out achievement.Target) || achievement.Target <= 0) return $"target '{cell("target")}' không hợp lệ";
            if (!TryParseEnum(cell("reward_type"), out achievement.RewardType)) return $"reward_type '{cell("reward_type")}' không có trong RewardType";
            return null;
        }

        // Enum.TryParse nhận cả số ("99"), nên phải so đúng tên
        private static bool TryParseEnum<T>(string text, out T value) where T : struct, Enum
        {
            return Enum.TryParse(text, out value) && Enum.IsDefined(typeof(T), text);
        }

        private static string[] Split(string line, char separator)
        {
            string[] cells = line.Split(separator);
            for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
            return cells;
        }
    }
}
