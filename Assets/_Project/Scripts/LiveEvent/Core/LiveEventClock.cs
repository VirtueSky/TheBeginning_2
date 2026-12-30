using System;
using System.Globalization;

namespace Base.LiveEventSystem
{
    /// <summary>
    /// Giờ dùng cho mọi event. Có giờ server thì dùng giờ server.
    /// Không có thì dùng giờ máy, nhưng không cho lùi trước mốc lớn nhất đã thấy.
    /// </summary>
    public class LiveEventClock
    {
        private const string LastSeenKey = "LIVE_EVENT_LAST_SEEN";
        private const long PersistStepSeconds = 60;

        private readonly ILiveEventStorage storage;
        private readonly IServerTimeSource server;
        private readonly Func<DateTime> deviceUtcNow;
        private long lastSeen;
        private long persisted;

        public LiveEventClock(ILiveEventStorage storage, IServerTimeSource server, Func<DateTime> deviceUtcNow)
        {
            this.storage = storage;
            this.server = server;
            this.deviceUtcNow = deviceUtcNow;
            long.TryParse(storage.Get(LastSeenKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out lastSeen);
            persisted = lastSeen;
        }

        /// <summary>Lần đọc gần nhất có phải giờ server không.</summary>
        public bool IsTrusted { get; private set; }

        /// <summary>Giây Unix, UTC.</summary>
        public long Now
        {
            get
            {
                IsTrusted = server.TryGetUtcNow(out DateTime serverNow);
                // Giờ server được phép kéo mốc lùi lại, để người từng chỉnh giờ máy tới tương lai không bị kẹt
                lastSeen = IsTrusted ? ToUnix(serverNow) : Math.Max(lastSeen, ToUnix(deviceUtcNow()));
                if (Math.Abs(lastSeen - persisted) >= PersistStepSeconds)
                {
                    persisted = lastSeen;
                    storage.Set(LastSeenKey, lastSeen.ToString(CultureInfo.InvariantCulture));
                }

                return lastSeen;
            }
        }

        internal static void Clear(ILiveEventStorage storage) => storage.Delete(LastSeenKey);

        public static long ToUnix(DateTime utc) => new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToUnixTimeSeconds();
        public static DateTime FromUnix(long seconds) => DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
    }
}
