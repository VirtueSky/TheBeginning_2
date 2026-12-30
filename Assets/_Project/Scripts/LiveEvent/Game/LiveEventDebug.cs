using System;
using Base.Services;
using VirtueSky.DataStorage;

namespace Base.LiveEventSystem
{
    /// <summary>Công cụ thử event cho dev và QA: tua giờ, xoá dữ liệu. Chỉ trang Debug View gọi tới.</summary>
    public static class LiveEventDebug
    {
        /// <summary>Số giờ đã tua. Được lưu, nên mở lại app vẫn ở đúng thời điểm đã tua tới.</summary>
        public static TimeSpan Offset => TimeSpan.FromSeconds(GameData.Get(Constant.LIVE_EVENT_DEBUG_OFFSET, 0L));

        public static DateTime DeviceUtcNow() => DateTime.UtcNow + Offset;

        /// <summary>Bọc nguồn giờ server để tua giờ vẫn có tác dụng khi đã nối API thật.</summary>
        public static IServerTimeSource WithOffset(IServerTimeSource source) => new ShiftedTimeSource(source);

        /// <summary>Tua tới. Muốn quay lại thì dùng <see cref="ResetAll"/>.</summary>
        public static void Skip(TimeSpan time)
        {
            GameData.Set(Constant.LIVE_EVENT_DEBUG_OFFSET, (long)(Offset + time).TotalSeconds);
            GameData.Save();
            LiveEvents.Refresh();
        }

        /// <summary>Xoá mọi tiến độ event và trở về giờ thật. Coin, skin đã nhận giữ nguyên.</summary>
        public static void ResetAll()
        {
            foreach (LiveEvent liveEvent in LiveEvents.Events) GameData.DeleteKey($"{Constant.LIVE_EVENT_SEEN}_{liveEvent.Id}");
            LiveEvents.Shutdown();
            LiveEvents.ClearData(new GameDataEventStorage());
            GameData.DeleteKey(Constant.LIVE_EVENT_DEBUG_OFFSET);
            GameData.Save();
            LiveEventInitialization.Reload();
        }

        private class ShiftedTimeSource : IServerTimeSource
        {
            private readonly IServerTimeSource source;

            public ShiftedTimeSource(IServerTimeSource source)
            {
                this.source = source;
            }

            public bool TryGetUtcNow(out DateTime utcNow)
            {
                if (!source.TryGetUtcNow(out utcNow)) return false;
                utcNow += Offset;
                return true;
            }
        }
    }
}
