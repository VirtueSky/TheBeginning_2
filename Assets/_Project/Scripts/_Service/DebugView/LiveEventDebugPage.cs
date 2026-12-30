using System;
using System.Collections;
using System.Threading.Tasks;
using Base.LiveEventSystem;
using UnityDebugSheet.Runtime.Core.Scripts;
using UnityEngine;

namespace Base.Services
{
    /// <summary>Thử live event: xem trạng thái, tua giờ, giả lập thắng thua, xoá tiến độ.</summary>
    public class LiveEventDebugPage : DefaultDebugPageBase
    {
        private Sprite iconNext;
        private Sprite iconWin;
        private Sprite iconLose;
        private Sprite iconReset;
        protected override string Title => "Live Event Debug";

        public void Init(Sprite _iconNext, Sprite _iconWin, Sprite _iconLose, Sprite _iconReset)
        {
            iconNext = _iconNext;
            iconWin = _iconWin;
            iconLose = _iconLose;
            iconReset = _iconReset;
        }

#if UDS_USE_ASYNC_METHODS
        public override Task Initialize()
        {
            Build();
            return base.Initialize();
        }
#else
        public override IEnumerator Initialize()
        {
            Build();
            return base.Initialize();
        }
#endif

        private void Build()
        {
            AddLabel($"{LiveEvents.UtcNow:yyyy-MM-dd HH:mm} UTC", $"Skipped {LiveEventDebug.Offset.TotalHours:0.#} hours");
            if (!LiveEvents.IsReady) AddLabel("Live events are off", "live_event_enable = false, or Home was not opened yet");
            foreach (LiveEvent liveEvent in LiveEvents.Events) AddLabel($"{liveEvent.Title} ({liveEvent.Id})", Describe(liveEvent));

            AddAction("Skip 1 hour", iconNext, () => LiveEventDebug.Skip(TimeSpan.FromHours(1)));
            AddAction("Skip 1 day", iconNext, () => LiveEventDebug.Skip(TimeSpan.FromDays(1)));
            AddAction("Skip 7 days", iconNext, () => LiveEventDebug.Skip(TimeSpan.FromDays(7)));
            AddAction("Signal: win a level", iconWin, () => LiveEvents.Signal(GameSignals.LevelWon));
            AddAction("Signal: lose a level", iconLose, () => LiveEvents.Signal(GameSignals.LevelLost));
            AddAction("Reset all events and time", iconReset, LiveEventDebug.ResetAll);
        }

        private void AddAction(string text, Sprite icon, Action action)
        {
            AddButton(text, icon: icon, clicked: () =>
            {
                action();
                ClearItems();
                Build();
                Reload();
            });
        }

        private static string Describe(LiveEvent liveEvent)
        {
            string state = liveEvent.IsLocked ? $"Locked until level {liveEvent.UnlockLevel}" : liveEvent.State.ToString();
            string joined = liveEvent.IsJoined ? $"joined, {LiveEvents.GetClaimable(liveEvent).Count} to claim" : "not joined";
            return $"{state}, {joined}, {liveEvent.StartUtc:MM-dd HH:mm} to {liveEvent.EndUtc:MM-dd HH:mm}";
        }
    }
}
