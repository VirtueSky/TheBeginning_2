using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Base.LiveEventSystem
{
    /// <summary>Đọc và kiểm tra config. Không đụng tới dữ liệu người chơi, nên Editor cũng dùng được.</summary>
    public class EventConfigReader
    {
        private readonly IReadOnlyDictionary<string, LiveEventModule> modules;
        private readonly IReadOnlyDictionary<string, ILiveEventRewardGiver> givers;

        public EventConfigReader(IEnumerable<LiveEventModule> modules, IEnumerable<ILiveEventRewardGiver> givers)
        {
            this.modules = modules.ToDictionary(module => module.Type);
            this.givers = givers.ToDictionary(giver => giver.Type);
        }

        /// <summary>
        /// Null nếu cả file không đọc được. Event lỗi bị bỏ riêng và ghi lý do vào errors.
        /// Danh sách rỗng là hợp lệ, nghĩa là không chạy event nào.
        /// </summary>
        public List<EventDefinition> Read(string json, List<string> errors)
        {
            JArray rows;
            try
            {
                rows = EventJson.Parse(json)["events"] as JArray;
            }
            catch (Exception e)
            {
                errors.Add($"JSON hỏng: {e.Message}");
                return null;
            }

            if (rows == null)
            {
                errors.Add("thiếu mảng 'events'");
                return null;
            }

            var definitions = new List<EventDefinition>();
            for (int i = 0; i < rows.Count; i++)
            {
                var rowErrors = new List<string>();
                EventDefinition definition = ReadRow(rows[i], rowErrors);
                if (definition != null && definitions.Any(d => d.Id == definition.Id)) rowErrors.Add("trùng id");
                if (rowErrors.Count == 0) definitions.Add(definition);
                else errors.AddRange(rowErrors.Select(error => $"event '{definition?.Id ?? $"#{i}"}': {error}"));
            }

            return definitions;
        }

        private EventDefinition ReadRow(JToken row, List<string> errors)
        {
            EventDefinition definition = null;
            try
            {
                if (!(row is JObject json))
                {
                    errors.Add("không phải object");
                    return null;
                }

                definition = EventJson.To<EventDefinition>(json);
                definition.Validate(errors);
                if (definition.Type == null || !modules.TryGetValue(definition.Type, out LiveEventModule module))
                {
                    // Bình thường với build cũ khi config đã có loại event mới
                    errors.Add($"build này không có loại '{definition.Type}'");
                    return definition;
                }

                if (definition.Params == null) return definition;
                object parameters = module.ReadParams(definition.Params);
                int before = errors.Count;
                module.ValidateParams(parameters, errors);
                if (errors.Count == before) ValidateRewards(module.ListRewards(parameters), errors);
            }
            catch (Exception e)
            {
                errors.Add(e.Message);
            }

            return definition;
        }

        private void ValidateRewards(IEnumerable<EventReward> rewards, List<string> errors)
        {
            var ids = new HashSet<string>();
            foreach (EventReward reward in rewards)
            {
                if (!ids.Add(reward.Id)) errors.Add($"trùng id phần thưởng '{reward.Id}'");
                if (reward.Items == null || reward.Items.Count == 0) errors.Add($"phần thưởng '{reward.Id}' rỗng");
                else if (!CanGive(reward)) errors.Add($"phần thưởng '{reward.Id}' có món không hợp lệ");
            }
        }

        internal bool CanGive(EventReward reward) => reward.Items.All(item =>
            item?.Type != null && givers.TryGetValue(item.Type, out ILiveEventRewardGiver giver) && giver.CanGive(item));

        internal ILiveEventRewardGiver GetGiver(RewardItem item) => givers[item.Type];
        internal LiveEventModule FindModule(string type) => type != null && modules.TryGetValue(type, out LiveEventModule module) ? module : null;
    }
}
