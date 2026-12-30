using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Base.LiveEventSystem
{
    /// <summary>
    /// Điều phối mọi event: mở, đóng, chuyển tín hiệu cho module, lưu và trao thưởng.
    /// Không biết luật của từng loại event và không biết gì về game.
    /// </summary>
    public class LiveEventService
    {
        /// <summary>Giữ dấu vết lần chạy đã xong, để chỉnh giờ lùi lại cũng không chơi lại được.</summary>
        private const long KeepClosedSeconds = 30 * 24 * 3600;

        /// <summary>Danh sách event hoặc trạng thái của event vừa đổi. UI cần lấy lại <see cref="Events"/>.</summary>
        public event Action OnChanged;

        public event Action<LiveEvent> OnJoined;
        public event Action<LiveEvent> OnProgress;

        /// <summary>Hết giờ chơi. Bắn cả khi không còn thưởng, lúc đó event không còn trong danh sách.</summary>
        public event Action<LiveEvent> OnEnded;

        /// <summary>Vừa trao thưởng, kể cả thưởng quá hạn được trao tự động.</summary>
        public event Action<LiveEvent, EventReward> OnClaimed;

        private readonly LiveEventPorts ports;
        private readonly EventConfigReader reader;
        private readonly EventStore store;
        private readonly LiveEventClock clock;
        private readonly HashSet<string> reported = new HashSet<string>();

        // Đã tham gia, theo instance id. Lần chạy đã đóng không nằm ở đây
        private readonly Dictionary<string, LiveEvent> joined = new Dictionary<string, LiveEvent>();

        // Chưa tham gia, theo instance id
        private Dictionary<string, LiveEvent> offers = new Dictionary<string, LiveEvent>();
        private List<EventDefinition> definitions = new List<EventDefinition>();
        private List<LiveEvent> visible = new List<LiveEvent>();
        private string visibleSignature = "";
        private bool refreshing;

        public LiveEventService(LiveEventPorts ports, IEnumerable<LiveEventModule> modules)
        {
            this.ports = ports;
            reader = new EventConfigReader(modules, ports.RewardGivers);
            clock = new LiveEventClock(ports.Storage, ports.ServerTime, ports.DeviceUtcNow);
            store = new EventStore(ports.Storage, ports.LogError);
            foreach (EventRecord record in store.All.Where(r => !r.Closed)) Restore(record);
        }

        /// <summary>Event cần hiện, ưu tiên cao trước. Gồm cả sắp mở và chưa đủ level.</summary>
        public IReadOnlyList<LiveEvent> Events => visible;

        public DateTime UtcNow => LiveEventClock.FromUnix(clock.Now);

        /// <summary>Đang dùng giờ server hay giờ máy.</summary>
        public bool IsTimeTrusted => clock.IsTrusted;

        /// <summary>
        /// Thay toàn bộ config. False nếu JSON hỏng, khi đó giữ config đang dùng.
        /// Event tự tham gia sẽ chốt params ngay trong hàm này, nên hãy đợi Remote Config xong rồi mới gọi.
        /// </summary>
        public bool LoadConfig(string json)
        {
            var errors = new List<string>();
            List<EventDefinition> loaded = reader.Read(json, errors);
            foreach (string error in errors) ports.LogError(error);
            if (loaded == null) return false;

            definitions = loaded;
            offers.Clear();
            foreach (LiveEvent liveEvent in joined.Values) SyncWithConfig(liveEvent);
            visibleSignature = null;
            Refresh();
            return true;
        }

        /// <summary>Cập nhật theo giờ hiện tại. Gọi định kỳ và khi app quay lại foreground.</summary>
        public void Refresh()
        {
            // Callback của event có thể gọi ngược lại Refresh
            if (refreshing) return;
            refreshing = true;
            var notifications = new List<Action>();
            try
            {
                long now = clock.Now;
                foreach (LiveEvent liveEvent in joined.Values.ToList()) UpdateJoined(liveEvent, now, notifications);
                UpdateOffers(now, notifications);
                RemoveOldRecords(now);
                UpdateVisible(notifications);
            }
            finally
            {
                refreshing = false;
            }

            foreach (Action notify in notifications) notify();
        }

        /// <summary>Tham gia event cần bấm Join.</summary>
        public bool Join(LiveEvent liveEvent)
        {
            Refresh();
            if (!offers.TryGetValue(liveEvent.InstanceId, out LiveEvent offer)) return false;
            if (offer.State != LiveEventState.Active || offer.IsLocked) return false;
            StartPlaying(offer, clock.Now);
            OnJoined?.Invoke(offer);
            Refresh();
            return true;
        }

        /// <summary>Báo một việc vừa xảy ra trong game cho mọi event đang chơi.</summary>
        public void Signal(GameSignal signal)
        {
            Refresh();
            DateTime now = UtcNow;
            foreach (LiveEvent liveEvent in joined.Values.ToList())
            {
                if (liveEvent.State != LiveEventState.Active || liveEvent.Suspended) continue;
                Guard(liveEvent, () => liveEvent.Module.Signal(liveEvent, now, signal));
                if (WriteProgress(liveEvent)) OnProgress?.Invoke(liveEvent);
            }
        }

        /// <summary>Mọi phần thưởng của event, đã đạt hay chưa.</summary>
        public List<EventReward> GetRewards(LiveEvent liveEvent) => liveEvent.Module.ListRewards(liveEvent.ParamsObject).ToList();

        /// <summary>Phần thưởng đã đạt mà chưa nhận.</summary>
        public List<EventReward> GetClaimable(LiveEvent liveEvent)
        {
            var result = new List<EventReward>();
            if (!liveEvent.IsJoined || liveEvent.State == LiveEventState.Closed) return result;
            DateTime now = UtcNow;
            Guard(liveEvent, () => result.AddRange(GetRewards(liveEvent)
                .Where(reward => !IsClaimed(liveEvent, reward) && liveEvent.Module.HasEarned(liveEvent, now, reward))));
            return result;
        }

        public bool IsClaimed(LiveEvent liveEvent, EventReward reward) =>
            liveEvent.IsJoined && liveEvent.Record.Claimed.Contains(reward.Id);

        /// <summary>Trao một phần thưởng. False nếu chưa đạt, đã nhận hoặc event không còn trong danh sách.</summary>
        public bool Claim(LiveEvent liveEvent, string rewardId, Vector3 from = default)
        {
            Refresh();
            if (!visible.Contains(liveEvent)) return false;
            EventReward reward = GetClaimable(liveEvent).Find(r => r.Id == rewardId);
            if (reward == null || !Give(liveEvent, reward, from)) return false;
            OnClaimed?.Invoke(liveEvent, reward);
            Refresh();
            return true;
        }

        /// <summary>Nhận mọi phần thưởng đang chờ, trả về số phần đã nhận.</summary>
        public int ClaimAll(LiveEvent liveEvent, Vector3 from = default) =>
            GetClaimable(liveEvent).Count(reward => Claim(liveEvent, reward.Id, from));

        #region Vòng đời

        private void UpdateJoined(LiveEvent liveEvent, long now, List<Action> notifications)
        {
            EventRecord record = liveEvent.Record;
            if (!record.Ended && now >= record.End)
            {
                record.Ended = true;
                liveEvent.State = LiveEventState.Claiming;
                Guard(liveEvent, () => liveEvent.Module.End(liveEvent, LiveEventClock.FromUnix(now)));
                WriteProgress(liveEvent, true);
                store.Flush();
                notifications.Add(() => OnEnded?.Invoke(liveEvent));
            }

            if (!record.Ended) return;
            List<EventReward> waiting = GetClaimable(liveEvent);
            if (now >= record.ClaimUntil) waiting.RemoveAll(reward => SettleExpired(liveEvent, reward, notifications));
            if (waiting.Count == 0) Close(liveEvent);
        }

        /// <summary>True nếu phần thưởng quá hạn đã được xử lý xong.</summary>
        private bool SettleExpired(LiveEvent liveEvent, EventReward reward, List<Action> notifications)
        {
            var action = ExpiredRewardAction.Wait;
            Guard(liveEvent, () => action = ports.ExpiredRewards.Decide(liveEvent, reward));
            switch (action)
            {
                case ExpiredRewardAction.Grant:
                    if (!Give(liveEvent, reward, default)) return false;
                    notifications.Add(() => OnClaimed?.Invoke(liveEvent, reward));
                    return true;
                case ExpiredRewardAction.Discard:
                    return true;
                default:
                    return false;
            }
        }

        private void Close(LiveEvent liveEvent)
        {
            liveEvent.State = LiveEventState.Closed;
            liveEvent.Record.Closed = true;
            joined.Remove(liveEvent.InstanceId);
            store.Write(liveEvent.Record);
            store.Flush();
        }

        private void UpdateOffers(long now, List<Action> notifications)
        {
            var current = new Dictionary<string, LiveEvent>();
            int level = ports.PlayerLevel();
            foreach (EventDefinition definition in definitions)
            {
                // Đổi start khi người chơi đang chơi: cho họ chơi hết lần cũ trước
                if (!definition.Enabled || store.HasRunning(definition.Id)) continue;
                if (!definition.TryGetOccurrence(now, out long start)) continue;
                string id = EventRecord.MakeId(definition.Id, start);
                if (store.Contains(id)) continue;

                if (!offers.TryGetValue(id, out LiveEvent offer)) offer = CreateOffer(definition, start);
                offer.State = now < start ? LiveEventState.Upcoming : LiveEventState.Active;
                offer.IsLocked = level < definition.UnlockLevel;
                current[id] = offer;
            }

            offers = current;
            foreach (LiveEvent offer in current.Values.ToList())
            {
                if (offer.State != LiveEventState.Active || offer.IsLocked || FindDefinition(offer.Id).Join != EventDefinition.JoinAuto) continue;
                StartPlaying(offer, now);
                notifications.Add(() => OnJoined?.Invoke(offer));
            }
        }

        private LiveEvent CreateOffer(EventDefinition definition, long start)
        {
            LiveEventModule module = reader.FindModule(definition.Type);
            return new LiveEvent
            {
                Id = definition.Id,
                InstanceId = EventRecord.MakeId(definition.Id, start),
                Module = module,
                ParamsObject = module.ReadParams(definition.Params),
                Title = definition.Title,
                Theme = definition.Theme,
                Priority = definition.Priority,
                UnlockLevel = definition.UnlockLevel,
                StartUnix = start,
                EndUnix = start + definition.DurationSeconds,
                ClaimUntilUnix = start + definition.DurationSeconds + definition.ClaimSeconds,
            };
        }

        private void StartPlaying(LiveEvent offer, long now)
        {
            offer.Record = new EventRecord
            {
                EventId = offer.Id,
                Type = offer.Type,
                Start = offer.StartUnix,
                End = offer.EndUnix,
                ClaimUntil = offer.ClaimUntilUnix,
                Priority = offer.Priority,
                Title = offer.Title,
                Theme = offer.Theme,
                Params = (JObject)FindDefinition(offer.Id).Params.DeepClone(),
            };
            offer.ProgressObject = offer.Module.ReadProgress(null);
            offers.Remove(offer.InstanceId);
            joined[offer.InstanceId] = offer;
            Guard(offer, () => offer.Module.Join(offer, LiveEventClock.FromUnix(now)));
            WriteProgress(offer, true);
            store.Flush();
        }

        /// <summary>Dựng lại event đang chơi từ dữ liệu lưu. Không dựng được thì để nguyên, bản cập nhật sau có thể đọc được.</summary>
        private void Restore(EventRecord record)
        {
            LiveEventModule module = reader.FindModule(record.Type);
            if (module == null)
            {
                ports.LogError($"'{record.InstanceId}': build này không có loại '{record.Type}'");
                return;
            }

            try
            {
                joined[record.InstanceId] = new LiveEvent
                {
                    Id = record.EventId,
                    InstanceId = record.InstanceId,
                    Module = module,
                    Record = record,
                    ParamsObject = module.ReadParams(record.Params),
                    ProgressObject = module.ReadProgress(record.Progress),
                    Title = record.Title,
                    Theme = record.Theme,
                    Priority = record.Priority,
                    StartUnix = record.Start,
                    EndUnix = record.End,
                    ClaimUntilUnix = record.ClaimUntil,
                    State = record.Ended ? LiveEventState.Claiming : LiveEventState.Active,
                };
            }
            catch (Exception e)
            {
                ports.LogError($"Không khôi phục được '{record.InstanceId}': {e.Message}");
            }
        }

        /// <summary>
        /// Áp phần config có hiệu lực ngay: bật tắt, giờ kết thúc, giao diện. Params giữ nguyên.
        /// Event bị xoá khỏi config vẫn chạy tiếp theo dữ liệu đã chốt, muốn dừng thì đặt enabled = false.
        /// </summary>
        private void SyncWithConfig(LiveEvent liveEvent)
        {
            EventRecord record = liveEvent.Record;
            EventDefinition definition = FindDefinition(liveEvent.Id);
            liveEvent.Suspended = definition != null && !definition.Enabled;
            if (definition == null || definition.Type != record.Type) return;

            liveEvent.Title = record.Title = definition.Title;
            liveEvent.Theme = record.Theme = definition.Theme;
            liveEvent.Priority = record.Priority = definition.Priority;
            if (!record.Ended && definition.IsOccurrence(record.Start))
            {
                liveEvent.EndUnix = record.End = record.Start + definition.DurationSeconds;
                liveEvent.ClaimUntilUnix = record.ClaimUntil = record.End + definition.ClaimSeconds;
            }

            store.Write(record);
        }

        #endregion

        #region Nội bộ

        private bool Give(LiveEvent liveEvent, EventReward reward, Vector3 from)
        {
            if (!reader.CanGive(reward))
            {
                ReportOnce($"'{liveEvent.InstanceId}': không trao được phần thưởng '{reward.Id}'");
                return false;
            }

            // Đánh dấu trước khi trao: lỗi giữa chừng thì thà thiếu thưởng còn hơn nhận được nhiều lần
            liveEvent.Record.Claimed.Add(reward.Id);
            store.Write(liveEvent.Record);
            foreach (RewardItem item in reward.Items) Guard(liveEvent, () => reader.GetGiver(item).Give(item, from));
            store.Flush();
            return true;
        }

        /// <summary>Lưu tiến độ. False nếu không có gì đổi.</summary>
        private bool WriteProgress(LiveEvent liveEvent, bool force = false)
        {
            JObject progress = EventJson.From(liveEvent.ProgressObject);
            bool changed = !JToken.DeepEquals(progress, liveEvent.Record.Progress);
            if (!changed && !force) return false;
            liveEvent.Record.Progress = progress;
            store.Write(liveEvent.Record);
            return changed;
        }

        private void RemoveOldRecords(long now)
        {
            foreach (EventRecord record in store.All)
            {
                // joined còn giữ nghĩa là đang chơi hoặc đang chờ xử lý thưởng
                if (!joined.ContainsKey(record.InstanceId) && now >= record.ClaimUntil + KeepClosedSeconds) store.Delete(record);
            }
        }

        private void UpdateVisible(List<Action> notifications)
        {
            visible = joined.Values.Where(e => !e.Suspended).Concat(offers.Values)
                .OrderByDescending(e => e.Priority).ThenBy(e => e.EndUnix).ThenBy(e => e.InstanceId, StringComparer.Ordinal).ToList();
            string signature = string.Join("|", visible.Select(e => $"{e.InstanceId}:{e.State}:{e.IsLocked}:{e.IsJoined}"));
            if (signature == visibleSignature) return;
            visibleSignature = signature;
            notifications.Add(() => OnChanged?.Invoke());
        }

        private EventDefinition FindDefinition(string id) => definitions.Find(definition => definition.Id == id);

        /// <summary>Một event lỗi không được làm hỏng game hay các event khác.</summary>
        private void Guard(LiveEvent liveEvent, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                ReportOnce($"'{liveEvent.InstanceId}' lỗi: {e}");
            }
        }

        private void ReportOnce(string message)
        {
            if (reported.Add(message)) ports.LogError(message);
        }

        #endregion
    }
}
