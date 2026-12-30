using System;

namespace Base.LiveEventSystem
{
    public enum LiveEventState
    {
        /// <summary>Chưa tới giờ.</summary>
        Upcoming,

        /// <summary>Đang chạy.</summary>
        Active,

        /// <summary>Hết giờ chơi, còn thưởng chờ nhận.</summary>
        Claiming,

        /// <summary>Xong hẳn, không còn trong danh sách.</summary>
        Closed,
    }

    /// <summary>Một lần chạy của event, dùng cho UI. Chỉ đọc, mọi thay đổi đi qua <see cref="LiveEventService"/>.</summary>
    public class LiveEvent
    {
        internal EventRecord Record;
        internal LiveEventModule Module;
        internal object ParamsObject;
        internal object ProgressObject;
        internal bool Suspended;

        internal LiveEvent()
        {
        }

        public string Id { get; internal set; }

        /// <summary>Khác nhau giữa các lần chạy của cùng một event.</summary>
        public string InstanceId { get; internal set; }

        public string Type => Module.Type;
        public string Title { get; internal set; }
        public string Theme { get; internal set; }
        public int Priority { get; internal set; }
        public int UnlockLevel { get; internal set; }
        public LiveEventState State { get; internal set; }

        /// <summary>Người chơi chưa đủ level.</summary>
        public bool IsLocked { get; internal set; }

        public bool IsJoined => Record != null;
        public DateTime StartUtc => LiveEventClock.FromUnix(StartUnix);
        public DateTime EndUtc => LiveEventClock.FromUnix(EndUnix);
        public DateTime ClaimUntilUtc => LiveEventClock.FromUnix(ClaimUntilUnix);

        internal long StartUnix;
        internal long EndUnix;
        internal long ClaimUntilUnix;

        /// <summary>Tham số của event, kiểu do module quy định.</summary>
        public T GetParams<T>() where T : class => (T)ParamsObject;

        /// <summary>Tiến độ, kiểu do module quy định. Null nếu chưa tham gia. Không sửa trực tiếp.</summary>
        public T GetProgress<T>() where T : class => (T)ProgressObject;
    }
}
