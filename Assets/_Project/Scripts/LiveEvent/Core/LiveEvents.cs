using System;
using System.Collections.Generic;
using UnityEngine;

namespace Base.LiveEventSystem
{
    /// <summary>
    /// API của live event, gọi được ở bất cứ đâu. Trước khi Init thì danh sách rỗng và mọi lệnh bị bỏ qua.
    /// Phần xử lý nằm ở <see cref="LiveEventService"/>.
    /// </summary>
    public static class LiveEvents
    {
        public static event Action OnChanged;
        public static event Action<LiveEvent> OnJoined;
        public static event Action<LiveEvent> OnProgress;
        public static event Action<LiveEvent> OnEnded;
        public static event Action<LiveEvent, EventReward> OnClaimed;

        private static LiveEventService service;

        public static bool IsReady => service != null;
        public static IReadOnlyList<LiveEvent> Events => service != null ? service.Events : Array.Empty<LiveEvent>();
        public static DateTime UtcNow => service?.UtcNow ?? DateTime.UtcNow;

        public static void Init(LiveEventPorts ports, IEnumerable<LiveEventModule> modules)
        {
            // Service cũ (Domain Reload tắt) không còn ai gọi tới nên không cần gỡ event
            service = new LiveEventService(ports, modules);
            service.OnChanged += () => OnChanged?.Invoke();
            service.OnJoined += e => OnJoined?.Invoke(e);
            service.OnProgress += e => OnProgress?.Invoke(e);
            service.OnEnded += e => OnEnded?.Invoke(e);
            service.OnClaimed += (e, reward) => OnClaimed?.Invoke(e, reward);
        }

        /// <summary>Tắt toàn bộ, UI nhận danh sách rỗng. Dữ liệu đã lưu giữ nguyên, Init lại là chơi tiếp được.</summary>
        public static void Shutdown()
        {
            if (service == null) return;
            service = null;
            OnChanged?.Invoke();
        }

        /// <summary>Xoá mọi tiến độ và mốc giờ đã lưu. Chỉ dùng để thử, gọi sau <see cref="Shutdown"/> rồi Init lại.</summary>
        public static void ClearData(ILiveEventStorage storage)
        {
            EventStore.Clear(storage);
            LiveEventClock.Clear(storage);
            storage.Save();
        }

        /// <inheritdoc cref="LiveEventService.LoadConfig"/>
        public static bool LoadConfig(string json) => service != null && service.LoadConfig(json);

        public static void Refresh() => service?.Refresh();
        public static void Signal(string id, long amount = 1, string arg = null) => service?.Signal(new GameSignal(id, amount, arg));
        public static bool Join(LiveEvent liveEvent) => service != null && service.Join(liveEvent);
        public static List<EventReward> GetRewards(LiveEvent liveEvent) => service?.GetRewards(liveEvent) ?? new List<EventReward>();
        public static List<EventReward> GetClaimable(LiveEvent liveEvent) => service?.GetClaimable(liveEvent) ?? new List<EventReward>();
        public static bool IsClaimed(LiveEvent liveEvent, EventReward reward) => service != null && service.IsClaimed(liveEvent, reward);
        public static bool Claim(LiveEvent liveEvent, string rewardId, Vector3 from = default) => service != null && service.Claim(liveEvent, rewardId, from);
        public static int ClaimAll(LiveEvent liveEvent, Vector3 from = default) => service?.ClaimAll(liveEvent, from) ?? 0;
    }
}
