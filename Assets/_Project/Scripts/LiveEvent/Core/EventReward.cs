using System.Collections.Generic;
using Newtonsoft.Json;

namespace Base.LiveEventSystem
{
    /// <summary>Một món thưởng trong config, vd { "type": "coin", "value": "300" }.</summary>
    public class RewardItem
    {
        [JsonProperty("type")] public string Type;
        [JsonProperty("value")] public string Value;
    }

    /// <summary>Một phần thưởng nhận một lần, gồm một hoặc nhiều món.</summary>
    public class EventReward
    {
        /// <summary>Không trùng trong cùng event. Là key đánh dấu đã nhận.</summary>
        public readonly string Id;

        public readonly IReadOnlyList<RewardItem> Items;

        public EventReward(string id, IReadOnlyList<RewardItem> items)
        {
            Id = id;
            Items = items;
        }
    }
}
