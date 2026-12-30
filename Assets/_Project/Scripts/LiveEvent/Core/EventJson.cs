using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Base.LiveEventSystem
{
    /// <summary>Đọc ghi JSON theo một kiểu thống nhất. Không tự đổi chuỗi giống ngày tháng thành DateTime.</summary>
    internal static class EventJson
    {
        private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None,
        });

        public static JObject Parse(string json)
        {
            using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
            return JObject.Load(reader);
        }

        public static JObject From(object value) => JObject.FromObject(value, Serializer);
        public static T To<T>(JObject json) => json.ToObject<T>(Serializer);
        public static string ToText(object value) => From(value).ToString(Formatting.None);
    }
}
