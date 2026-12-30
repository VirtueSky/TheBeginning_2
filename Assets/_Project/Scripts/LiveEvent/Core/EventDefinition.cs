using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Base.LiveEventSystem
{
    /// <summary>Một event trong config: chạy khi nào, luật nào, tham số gì.</summary>
    public class EventDefinition
    {
        public const string JoinAuto = "auto";
        public const string JoinManual = "manual";

        /// <summary>Không đổi sau khi phát hành. Muốn làm event khác thì đặt id mới.</summary>
        [JsonProperty("id")] public string Id;

        /// <summary>Loại luật chơi, trùng <see cref="LiveEventModule.Type"/>.</summary>
        [JsonProperty("type")] public string Type;

        /// <summary>Tên hiện cho người chơi.</summary>
        [JsonProperty("title")] public string Title = "";

        /// <summary>False: ẩn và ngừng tính tiến độ ngay. Thưởng đã đạt vẫn được xử lý khi hết hạn nhận.</summary>
        [JsonProperty("enabled")] public bool Enabled = true;

        /// <summary>ISO 8601. Không ghi múi giờ thì hiểu là UTC.</summary>
        [JsonProperty("start")] public string Start;

        [JsonProperty("durationHours")] public double DurationHours;

        /// <summary>Khoảng cách giữa hai lần bắt đầu. 0 là chỉ chạy một lần.</summary>
        [JsonProperty("repeatHours")] public double RepeatHours;

        /// <summary>Thời gian chờ nhận thưởng sau khi event kết thúc.</summary>
        [JsonProperty("claimHours")] public double ClaimHours;

        [JsonProperty("unlockLevel")] public int UnlockLevel;

        /// <summary>Số lớn đứng trước.</summary>
        [JsonProperty("priority")] public int Priority;

        [JsonProperty("join")] public string Join = JoinAuto;
        [JsonProperty("theme")] public string Theme = "default";
        [JsonProperty("params")] public JObject Params = new JObject();

        [JsonIgnore] public long StartUnix { get; private set; }
        [JsonIgnore] public long DurationSeconds => ToSeconds(DurationHours);
        [JsonIgnore] public long RepeatSeconds => ToSeconds(RepeatHours);
        [JsonIgnore] public long ClaimSeconds => ToSeconds(ClaimHours);

        /// <summary>Kiểm tra phần chung. Tham số riêng do module kiểm tra.</summary>
        internal void Validate(List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("thiếu id");
            if (DateTimeOffset.TryParse(Start, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset start))
                StartUnix = start.ToUnixTimeSeconds();
            else errors.Add($"start không hợp lệ: '{Start}'");

            if (DurationSeconds <= 0) errors.Add("durationHours phải lớn hơn 0");
            if (RepeatHours < 0) errors.Add("repeatHours không được âm");
            else if (RepeatHours > 0 && RepeatSeconds < DurationSeconds) errors.Add("repeatHours phải lớn hơn hoặc bằng durationHours");
            if (ClaimHours < 0) errors.Add("claimHours không được âm");
            if (Join != JoinAuto && Join != JoinManual) errors.Add($"join phải là '{JoinAuto}' hoặc '{JoinManual}'");
            if (Params == null) errors.Add("params không được null");
        }

        /// <summary>
        /// Giờ bắt đầu của lần đang chạy, hoặc lần kế tiếp nếu đang ở giữa hai lần. False nếu event đã kết thúc hẳn.
        /// </summary>
        public bool TryGetOccurrence(long now, out long start)
        {
            start = StartUnix;
            if (now < StartUnix) return true;
            if (RepeatSeconds == 0) return now < start + DurationSeconds;

            start += (now - StartUnix) / RepeatSeconds * RepeatSeconds;
            if (now >= start + DurationSeconds) start += RepeatSeconds;
            return true;
        }

        /// <summary>start có phải giờ bắt đầu của một lần chạy theo lịch này không.</summary>
        public bool IsOccurrence(long start)
        {
            long offset = start - StartUnix;
            return RepeatSeconds == 0 ? offset == 0 : offset >= 0 && offset % RepeatSeconds == 0;
        }

        private static long ToSeconds(double hours) => (long)Math.Round(hours * 3600);
    }
}
