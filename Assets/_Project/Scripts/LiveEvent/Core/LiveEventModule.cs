using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Base.LiveEventSystem
{
    /// <summary>Phần Core nhìn thấy của một loại event. Viết loại mới thì kế thừa bản generic bên dưới.</summary>
    public abstract class LiveEventModule
    {
        internal LiveEventModule()
        {
        }

        /// <summary>Tên loại trong config, cũng nằm trong dữ liệu lưu nên không đổi sau khi phát hành.</summary>
        public abstract string Type { get; }

        internal abstract object ReadParams(JObject json);
        internal abstract object ReadProgress(JObject json);
        internal abstract void ValidateParams(object parameters, List<string> errors);
        internal abstract IEnumerable<EventReward> ListRewards(object parameters);
        internal abstract void Join(LiveEvent liveEvent, DateTime now);
        internal abstract void Signal(LiveEvent liveEvent, DateTime now, GameSignal signal);
        internal abstract void End(LiveEvent liveEvent, DateTime now);
        internal abstract bool HasEarned(LiveEvent liveEvent, DateTime now, EventReward reward);
    }

    /// <summary>
    /// Luật chơi của một loại event. Module không giữ trạng thái: mọi thứ cần nhớ đặt trong TProgress, Core tự lưu.
    /// </summary>
    /// <typeparam name="TParams">Khối params trong config</typeparam>
    /// <typeparam name="TProgress">Tiến độ của người chơi, được lưu dạng JSON</typeparam>
    public abstract class LiveEventModule<TParams, TProgress> : LiveEventModule
        where TParams : class, new()
        where TProgress : class, new()
    {
        /// <summary>Kiểm tra params lúc đọc config. Có lỗi thì event bị bỏ qua.</summary>
        protected abstract void Validate(TParams parameters, List<string> errors);

        /// <summary>Toàn bộ phần thưởng có thể nhận, id không trùng nhau.</summary>
        public abstract IEnumerable<EventReward> GetRewards(TParams parameters);

        /// <summary>Người chơi đã đạt phần thưởng này chưa, không cần quan tâm đã nhận hay chưa.</summary>
        protected abstract bool IsEarned(EventContext<TParams, TProgress> context, EventReward reward);

        protected virtual void OnJoined(EventContext<TParams, TProgress> context)
        {
        }

        /// <summary>Chỉ được gọi khi event đang chạy và người chơi đã tham gia.</summary>
        protected abstract void OnSignal(EventContext<TParams, TProgress> context, GameSignal signal);

        /// <summary>Gọi đúng một lần khi hết giờ, kể cả khi hết giờ lúc game đang tắt.</summary>
        protected virtual void OnEnded(EventContext<TParams, TProgress> context)
        {
        }

        internal override object ReadParams(JObject json) => EventJson.To<TParams>(json);
        internal override object ReadProgress(JObject json) => json == null ? new TProgress() : EventJson.To<TProgress>(json);
        internal override void ValidateParams(object parameters, List<string> errors) => Validate((TParams)parameters, errors);
        internal override IEnumerable<EventReward> ListRewards(object parameters) => GetRewards((TParams)parameters);
        internal override void Join(LiveEvent liveEvent, DateTime now) => OnJoined(Context(liveEvent, now));
        internal override void Signal(LiveEvent liveEvent, DateTime now, GameSignal signal) => OnSignal(Context(liveEvent, now), signal);
        internal override void End(LiveEvent liveEvent, DateTime now) => OnEnded(Context(liveEvent, now));
        internal override bool HasEarned(LiveEvent liveEvent, DateTime now, EventReward reward) => IsEarned(Context(liveEvent, now), reward);

        private static EventContext<TParams, TProgress> Context(LiveEvent liveEvent, DateTime now) =>
            new EventContext<TParams, TProgress>(liveEvent, now);
    }

    /// <summary>Những gì module được dùng khi xử lý. Sửa thẳng vào Progress, Core tự lưu.</summary>
    public readonly struct EventContext<TParams, TProgress>
        where TParams : class
        where TProgress : class
    {
        public readonly LiveEvent Event;
        public readonly DateTime UtcNow;
        public TParams Params => Event.GetParams<TParams>();
        public TProgress Progress => Event.GetProgress<TProgress>();

        internal EventContext(LiveEvent liveEvent, DateTime utcNow)
        {
            Event = liveEvent;
            UtcNow = utcNow;
        }
    }
}
