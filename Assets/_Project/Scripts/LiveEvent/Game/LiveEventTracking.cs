using System.Collections.Generic;
using VirtueSky.Tracking;

namespace Base.LiveEventSystem
{
    /// <summary>Gửi analytics chung cho mọi loại event: tham gia, kết thúc, nhận thưởng.</summary>
    public static class LiveEventTracking
    {
        public static void Subscribe()
        {
            Unsubscribe();
            LiveEvents.OnJoined += OnJoined;
            LiveEvents.OnEnded += OnEnded;
            LiveEvents.OnClaimed += OnClaimed;
        }

        public static void Unsubscribe()
        {
            LiveEvents.OnJoined -= OnJoined;
            LiveEvents.OnEnded -= OnEnded;
            LiveEvents.OnClaimed -= OnClaimed;
        }

        private static void OnJoined(LiveEvent liveEvent) => Trackings.Track("live_event_join", Params(liveEvent));
        private static void OnEnded(LiveEvent liveEvent) => Trackings.Track("live_event_end", Params(liveEvent));

        private static void OnClaimed(LiveEvent liveEvent, EventReward reward)
        {
            Dictionary<string, object> param = Params(liveEvent);
            param["reward_id"] = reward.Id;
            Trackings.Track("live_event_claim", param);
        }

        private static Dictionary<string, object> Params(LiveEvent liveEvent) => new Dictionary<string, object>
        {
            ["event_id"] = liveEvent.Id,
            ["event_type"] = liveEvent.Type,
            ["event_instance"] = liveEvent.InstanceId,
        };
    }
}
