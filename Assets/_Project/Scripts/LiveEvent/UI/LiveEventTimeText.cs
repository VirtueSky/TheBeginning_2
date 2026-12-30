using System;
using Base.LiveEventSystem;

namespace Base.UI
{
    /// <summary>Chữ đếm ngược dùng chung cho nút Home và popup.</summary>
    public static class LiveEventTimeText
    {
        /// <summary>Hai đơn vị lớn nhất: "2d 5h", "5h 12m", "12m 30s".</summary>
        public static string Format(TimeSpan time)
        {
            if (time < TimeSpan.Zero) time = TimeSpan.Zero;
            if (time.TotalDays >= 1) return $"{(int)time.TotalDays}d {time.Hours}h";
            if (time.TotalHours >= 1) return $"{time.Hours}h {time.Minutes}m";
            return $"{time.Minutes}m {time.Seconds}s";
        }

        /// <summary>Dòng trạng thái đầy đủ trong popup.</summary>
        public static string Status(LiveEvent liveEvent)
        {
            switch (liveEvent.State)
            {
                case LiveEventState.Active: return $"Ends in {Format(liveEvent.EndUtc - LiveEvents.UtcNow)}";
                case LiveEventState.Claiming: return $"Claim within {Format(liveEvent.ClaimUntilUtc - LiveEvents.UtcNow)}";
                default: return "Event ended";
            }
        }
    }
}
