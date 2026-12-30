using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Base.LiveEventSystem
{
    /// <summary>
    /// Dữ liệu lưu của một lần chạy đã tham gia. Tên trong JsonProperty là định dạng lưu, không đổi sau khi phát hành.
    /// </summary>
    internal class EventRecord
    {
        [JsonProperty("id")] public string EventId;
        [JsonProperty("type")] public string Type;
        [JsonProperty("start")] public long Start;
        [JsonProperty("end")] public long End;
        [JsonProperty("claim")] public long ClaimUntil;
        [JsonProperty("priority")] public int Priority;
        [JsonProperty("theme")] public string Theme;
        [JsonProperty("title")] public string Title;

        /// <summary>Tham số chốt lúc tham gia, đổi config sau đó không ảnh hưởng.</summary>
        [JsonProperty("params")] public JObject Params;

        [JsonProperty("progress")] public JObject Progress;
        [JsonProperty("claimed")] public List<string> Claimed = new List<string>();
        [JsonProperty("ended")] public bool Ended;

        /// <summary>Đã xong hẳn. Giữ lại một thời gian để không tham gia lại được cùng một lần chạy.</summary>
        [JsonProperty("closed")] public bool Closed;

        [JsonIgnore] public string InstanceId => MakeId(EventId, Start);

        /// <summary>Theo giờ bắt đầu chứ không theo số thứ tự, nên đổi chu kỳ lặp không làm lẫn các lần chạy.</summary>
        public static string MakeId(string eventId, long start) => $"{eventId}@{start}";
    }
}
