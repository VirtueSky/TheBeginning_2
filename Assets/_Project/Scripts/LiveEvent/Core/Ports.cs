using System;
using System.Collections.Generic;
using UnityEngine;

namespace Base.LiveEventSystem
{
    // Các cổng nối Core với bên ngoài. Core chỉ biết interface, game quyết định dùng cài đặt nào.

    /// <summary>Nơi lưu dữ liệu dạng chuỗi. Set chỉ ghi vào bộ nhớ, Save mới ghi xuống đĩa.</summary>
    public interface ILiveEventStorage
    {
        /// <summary>Null nếu chưa có key.</summary>
        string Get(string key);

        void Set(string key, string value);
        void Delete(string key);
        void Save();
    }

    /// <summary>
    /// Cổng chờ API giờ server. Hàm được gọi thường xuyên nên phải trả về ngay:
    /// cài đặt tự gọi API ở nền, chưa có kết quả thì trả về false.
    /// </summary>
    public interface IServerTimeSource
    {
        bool TryGetUtcNow(out DateTime utcNow);
    }

    public enum ExpiredRewardAction
    {
        /// <summary>Trao cho người chơi.</summary>
        Grant,

        /// <summary>Bỏ luôn.</summary>
        Discard,

        /// <summary>Chưa quyết định được (vd đang chờ API), hỏi lại ở lần Refresh sau.</summary>
        Wait,
    }

    /// <summary>Cổng quyết định số phận phần thưởng đã đạt nhưng hết hạn nhận.</summary>
    public interface IExpiredRewardPolicy
    {
        ExpiredRewardAction Decide(LiveEvent liveEvent, EventReward reward);
    }

    /// <summary>Một cách trao thưởng, ứng với cột type trong config. Việc đánh dấu đã nhận do Core làm.</summary>
    public interface ILiveEventRewardGiver
    {
        string Type { get; }

        /// <summary>Giá trị có hợp lệ không. Kiểm tra cả lúc đọc config lẫn ngay trước khi trao.</summary>
        bool CanGive(RewardItem item);

        /// <param name="item">Món được trao</param>
        /// <param name="from">Vị trí hiệu ứng bay ra, default là không có hiệu ứng</param>
        void Give(RewardItem item, Vector3 from);
    }

    /// <summary>Mặc định khi chưa có API: không có giờ server, <see cref="LiveEventClock"/> dùng giờ máy.</summary>
    public class NoServerTimeSource : IServerTimeSource
    {
        public bool TryGetUtcNow(out DateTime utcNow)
        {
            utcNow = default;
            return false;
        }
    }

    /// <summary>Luôn trả về một quyết định cố định.</summary>
    public class FixedExpiredRewardPolicy : IExpiredRewardPolicy
    {
        private readonly ExpiredRewardAction action;

        public FixedExpiredRewardPolicy(ExpiredRewardAction action = ExpiredRewardAction.Grant)
        {
            this.action = action;
        }

        public ExpiredRewardAction Decide(LiveEvent liveEvent, EventReward reward) => action;
    }

    /// <summary>Mọi thứ Core cần từ game. Storage và PlayerLevel là bắt buộc.</summary>
    public class LiveEventPorts
    {
        public ILiveEventStorage Storage;
        public Func<int> PlayerLevel;
        public IServerTimeSource ServerTime = new NoServerTimeSource();
        public IExpiredRewardPolicy ExpiredRewards = new FixedExpiredRewardPolicy();
        public List<ILiveEventRewardGiver> RewardGivers = new List<ILiveEventRewardGiver>();
        public Func<DateTime> DeviceUtcNow = () => DateTime.UtcNow;
        public Action<string> LogError = message => Debug.LogError($"[LiveEvent] {message}");
    }
}
