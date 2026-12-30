using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Base.LiveEventSystem.Tests
{
    public class LiveEventServiceTests
    {
        private static readonly DateTime Start = new DateTime(2027, 1, 8, 0, 0, 0, DateTimeKind.Utc);

        private MemoryStorage storage;
        private FakeServerTime server;
        private FakePolicy policy;
        private CoinGiver coin;
        private List<string> errors;
        private DateTime device;
        private int level;

        [SetUp]
        public void SetUp()
        {
            storage = new MemoryStorage();
            server = new FakeServerTime();
            policy = new FakePolicy();
            coin = new CoinGiver();
            errors = new List<string>();
            device = Start;
            level = 50;
        }

        #region Lịch

        [Test]
        public void Before_start_is_upcoming_then_active()
        {
            device = Start.AddHours(-1);
            LiveEventService service = Create(Config(Row()));
            Assert.AreEqual(LiveEventState.Upcoming, service.Events.Single().State);
            Assert.IsFalse(service.Events.Single().IsJoined);

            device = Start;
            service.Refresh();
            Assert.AreEqual(LiveEventState.Active, service.Events.Single().State);
            Assert.IsTrue(service.Events.Single().IsJoined);
        }

        [Test]
        public void Repeat_starts_new_instance_with_clean_progress()
        {
            LiveEventService service = Create(Config(Row(repeat: 168)));
            string first = service.Events.Single().InstanceId;
            service.Signal(new GameSignal(GameSignals.LevelWon));

            device = Start.AddHours(168);
            service.Refresh();
            LiveEvent second = service.Events.Single();
            Assert.AreNotEqual(first, second.InstanceId);
            Assert.AreEqual(0, second.GetProgress<CountProgress>().Count);
        }

        [Test]
        public void Between_occurrences_shows_next_one()
        {
            device = Start.AddHours(100);
            LiveEvent next = Create(Config(Row(repeat: 168))).Events.Single();
            Assert.AreEqual(LiveEventState.Upcoming, next.State);
            Assert.AreEqual(Start.AddHours(168), next.StartUtc);
        }

        [Test]
        public void One_time_event_disappears_after_end()
        {
            device = Start.AddHours(72);
            Assert.IsEmpty(Create(Config(Row())).Events);
        }

        [Test]
        public void Start_with_offset_is_converted_to_utc()
        {
            device = Start.AddDays(-1);
            string row = Row().Replace("2027-01-08T00:00:00Z", "2027-01-08T07:00:00+07:00");
            Assert.AreEqual(Start, Create(Config(row)).Events.Single().StartUtc);
        }

        [Test]
        public void Higher_priority_comes_first()
        {
            LiveEventService service = Create(Config(Row("a", priority: 1), Row("b", priority: 5)));
            CollectionAssert.AreEqual(new[] { "b", "a" }, service.Events.Select(e => e.Id));
        }

        #endregion

        #region Tham gia

        [Test]
        public void Locked_until_player_reaches_level()
        {
            level = 5;
            LiveEventService service = Create(Config(Row(unlock: 20)));
            Assert.IsTrue(service.Events.Single().IsLocked);
            Assert.IsFalse(service.Events.Single().IsJoined);

            level = 20;
            service.Refresh();
            Assert.IsTrue(service.Events.Single().IsJoined);
        }

        [Test]
        public void Manual_event_ignores_signals_until_joined()
        {
            LiveEventService service = Create(Config(Row(join: "manual")));
            LiveEvent e = service.Events.Single();
            service.Signal(new GameSignal(GameSignals.LevelWon));
            Assert.IsNull(e.GetProgress<CountProgress>());

            Assert.IsTrue(service.Join(e));
            Assert.IsFalse(service.Join(e));
            service.Signal(new GameSignal(GameSignals.LevelWon));
            Assert.AreEqual(1, e.GetProgress<CountProgress>().Count);
        }

        #endregion

        #region Lưu và config

        [Test]
        public void Progress_and_claims_survive_restart()
        {
            LiveEventService service = Create(Config(Row()));
            Win(service, 2);
            Assert.IsTrue(service.Claim(service.Events.Single(), "r2"));

            service = Create(Config(Row()));
            LiveEvent e = service.Events.Single();
            Assert.AreEqual(2, e.GetProgress<CountProgress>().Count);
            Assert.IsFalse(service.Claim(e, "r2"));
            Assert.AreEqual(100, coin.Total);
        }

        [Test]
        public void Params_are_frozen_after_join()
        {
            LiveEventService service = Create(Config(Row()));
            Assert.IsTrue(service.LoadConfig(Config(Row(target: 9))));
            Assert.AreEqual(2, service.Events.Single().GetParams<CountParams>().Target);

            Assert.AreEqual(2, Create(Config(Row(target: 9))).Events.Single().GetParams<CountParams>().Target);
        }

        [Test]
        public void New_end_time_applies_to_joined_event()
        {
            LiveEventService service = Create(Config(Row()));
            service.LoadConfig(Config(Row(duration: 10)));
            Assert.AreEqual(Start.AddHours(10), service.Events.Single().EndUtc);
        }

        [Test]
        public void Disabled_event_is_hidden_and_stops_counting_then_can_resume()
        {
            LiveEventService service = Create(Config(Row()));
            Win(service, 1);
            service.LoadConfig(Config(Row(enabled: false)));
            Assert.IsEmpty(service.Events);
            Win(service, 5);

            service.LoadConfig(Config(Row()));
            Assert.AreEqual(1, service.Events.Single().GetProgress<CountProgress>().Count);
        }

        [Test]
        public void Event_removed_from_config_keeps_running_for_joined_player()
        {
            LiveEventService service = Create(Config(Row()));
            service.LoadConfig(Config());
            Win(service, 2);
            Assert.IsTrue(service.Claim(service.Events.Single(), "r2"));
        }

        [Test]
        public void Moving_start_does_not_run_two_instances()
        {
            LiveEventService service = Create(Config(Row()));
            string running = service.Events.Single().InstanceId;
            device = Start.AddHours(2);
            service.LoadConfig(Config(Row().Replace("T00:00:00Z", "T01:00:00Z")));
            Assert.AreEqual(running, service.Events.Single().InstanceId);
        }

        [Test]
        public void Broken_json_keeps_current_config()
        {
            LiveEventService service = Create(Config(Row()));
            Assert.IsFalse(service.LoadConfig("{ broken"));
            Assert.IsFalse(service.LoadConfig("{}"));
            Assert.AreEqual(1, service.Events.Count);
            Assert.AreEqual(2, errors.Count);
        }

        [Test]
        public void Invalid_events_are_skipped_one_by_one()
        {
            string[] bad =
            {
                Row("bad_type").Replace("\"count\"", "\"unknown\""),
                Row("bad_params", target: 0),
                Row("bad_reward").Replace("coin", "gem"),
                Row("bad_repeat", repeat: 1),
                Row("bad_join", join: "maybe"),
                Row("bad_start").Replace("2027-01-08T00:00:00Z", "soon"),
                Row("good"),
                "5",
            };
            LiveEventService service = Create(Config(bad.Prepend(Row("good")).ToArray()));
            Assert.AreEqual("good", service.Events.Single().Id);
            Assert.AreEqual(bad.Length, errors.Count, string.Join("\n", errors));
        }

        [Test]
        public void Corrupt_save_does_not_block_other_events()
        {
            Create(Config(Row("a"), Row("b")));
            string key = storage.Data.Keys.Single(k => k.StartsWith("LIVE_EVENT_a@"));
            storage.Data[key] = "{ broken";
            LiveEventService service = Create(Config(Row("a"), Row("b")));
            Assert.AreEqual(2, service.Events.Count);
            Assert.AreEqual(1, errors.Count);
        }

        #endregion

        #region Nhận thưởng

        [Test]
        public void Reward_is_given_once()
        {
            LiveEventService service = Create(Config(Row()));
            LiveEvent e = service.Events.Single();
            Assert.IsFalse(service.Claim(e, "r2"));
            Win(service, 2);
            Assert.AreEqual(1, service.ClaimAll(e));
            Assert.AreEqual(0, service.ClaimAll(e));
            Assert.AreEqual(100, coin.Total);
        }

        [Test]
        public void Claiming_window_allows_claim_then_closes()
        {
            LiveEventService service = Create(Config(Row()));
            LiveEvent e = service.Events.Single();
            Win(service, 2);
            device = Start.AddHours(73);
            Win(service, 1);
            Assert.AreEqual(LiveEventState.Claiming, e.State);
            Assert.AreEqual(2, e.GetProgress<CountProgress>().Count);
            Assert.IsTrue(service.Claim(e, "r2"));
            Assert.AreEqual(LiveEventState.Closed, e.State);
            Assert.IsEmpty(service.Events);
        }

        [Test]
        public void Ended_fires_once_even_when_it_ended_while_game_was_closed()
        {
            Win(Create(Config(Row())), 2);
            device = Start.AddHours(73);
            var service = new LiveEventService(Ports(), new[] { new CountModule() });
            int ended = 0;
            service.OnEnded += _ => ended++;
            service.LoadConfig(Config(Row()));
            service.Refresh();
            Assert.AreEqual(1, ended);
            Assert.AreEqual(1, service.Events.Single().GetProgress<CountProgress>().Ended);
        }

        [TestCase(ExpiredRewardAction.Grant, 100)]
        [TestCase(ExpiredRewardAction.Discard, 0)]
        public void Expired_reward_follows_policy(ExpiredRewardAction action, int expected)
        {
            policy.Action = action;
            LiveEventService service = Create(Config(Row()));
            Win(service, 2);
            device = Start.AddHours(200);
            service.Refresh();
            service.Refresh();
            Assert.AreEqual(expected, coin.Total);
            Assert.IsEmpty(service.Events);
        }

        [Test]
        public void Expired_reward_waits_for_api_answer()
        {
            policy.Action = ExpiredRewardAction.Wait;
            Win(Create(Config(Row())), 2);
            device = Start.AddDays(90);
            LiveEventService service = Create(Config(Row()));
            Assert.AreEqual(0, coin.Total);

            policy.Action = ExpiredRewardAction.Grant;
            service.Refresh();
            Assert.AreEqual(100, coin.Total);
        }

        #endregion

        #region Thời gian

        [Test]
        public void Rolling_device_clock_back_does_not_reopen_event()
        {
            LiveEventService service = Create(Config(Row()));
            device = Start.AddHours(80);
            service.Refresh();
            device = Start;
            service.Refresh();
            Assert.IsEmpty(service.Events);
            Assert.IsEmpty(Create(Config(Row())).Events);
        }

        [Test]
        public void Server_time_wins_and_unfreezes_future_clock()
        {
            device = Start.AddDays(-1);
            LiveEventService service = Create(Config(Row()));
            device = Start.AddYears(1);
            service.Refresh();
            Assert.IsEmpty(service.Events);

            server.Now = Start.AddHours(1);
            service.Refresh();
            Assert.IsTrue(service.IsTimeTrusted);
            Assert.AreEqual(LiveEventState.Active, service.Events.Single().State);
        }

        [Test]
        public void Finished_instance_cannot_be_replayed_when_server_corrects_time()
        {
            LiveEventService service = Create(Config(Row()));
            Win(service, 2);
            device = Start.AddHours(200);
            service.Refresh();
            server.Now = Start.AddHours(1);
            service.Refresh();
            Assert.IsEmpty(service.Events);
        }

        #endregion

        [Test]
        public void Clear_data_starts_over()
        {
            LiveEventService service = Create(Config(Row()));
            Win(service, 2);
            service.ClaimAll(service.Events.Single());
            device = Start.AddHours(200);
            service.Refresh();

            LiveEvents.ClearData(storage);
            Assert.IsEmpty(storage.Data);
            device = Start;
            Assert.AreEqual(0, Create(Config(Row())).Events.Single().GetProgress<CountProgress>().Count);
        }

        [Test]
        public void Module_exception_does_not_stop_other_events()
        {
            LiveEventService service = Create(Config(Row("a", priority: 9), Row("b")));
            service.Signal(new GameSignal("boom", 1, "a"));
            Win(service, 1);
            Assert.IsTrue(service.Events.All(e => e.GetProgress<CountProgress>().Count == 1));
            Assert.AreEqual(1, errors.Count);
        }

        [Test]
        public void Changed_fires_only_when_something_changed()
        {
            LiveEventService service = Create(Config(Row()));
            int changed = 0;
            service.OnChanged += () => changed++;
            service.Refresh();
            Assert.AreEqual(0, changed);
            device = Start.AddHours(73);
            service.Refresh();
            Assert.AreEqual(1, changed);
        }

        #region Hỗ trợ

        private LiveEventPorts Ports() => new LiveEventPorts
        {
            Storage = storage,
            PlayerLevel = () => level,
            ServerTime = server,
            ExpiredRewards = policy,
            RewardGivers = { coin },
            DeviceUtcNow = () => device,
            LogError = errors.Add,
        };

        private LiveEventService Create(string config)
        {
            var service = new LiveEventService(Ports(), new[] { new CountModule() });
            Assert.IsTrue(service.LoadConfig(config));
            return service;
        }

        private static void Win(LiveEventService service, int count)
        {
            for (int i = 0; i < count; i++) service.Signal(new GameSignal(GameSignals.LevelWon));
        }

        private static string Config(params string[] rows) => $"{{\"events\":[{string.Join(",", rows)}]}}";

        private static string Row(string id = "test", int duration = 72, int repeat = 0, int unlock = 0, int priority = 0,
            string join = "auto", bool enabled = true, int target = 2) =>
            $"{{\"id\":\"{id}\",\"type\":\"count\",\"enabled\":{(enabled ? "true" : "false")},\"start\":\"2027-01-08T00:00:00Z\"," +
            $"\"durationHours\":{duration},\"repeatHours\":{repeat},\"claimHours\":48,\"unlockLevel\":{unlock},\"priority\":{priority}," +
            $"\"join\":\"{join}\",\"params\":{{\"Target\":{target},\"Items\":[{{\"type\":\"coin\",\"value\":\"100\"}}]}}}}";

        private class CountParams
        {
            public int Target;
            public List<RewardItem> Items;
        }

        private class CountProgress
        {
            public int Count;
            public int Ended;
        }

        private class CountModule : LiveEventModule<CountParams, CountProgress>
        {
            public override string Type => "count";

            protected override void Validate(CountParams parameters, List<string> errors)
            {
                if (parameters.Target <= 0) errors.Add("Target phải lớn hơn 0");
            }

            public override IEnumerable<EventReward> GetRewards(CountParams parameters)
            {
                yield return new EventReward($"r{parameters.Target}", parameters.Items);
            }

            protected override bool IsEarned(EventContext<CountParams, CountProgress> context, EventReward reward) =>
                context.Progress.Count >= context.Params.Target;

            protected override void OnSignal(EventContext<CountParams, CountProgress> context, GameSignal signal)
            {
                if (signal.Id == "boom" && signal.Arg == context.Event.Id) throw new InvalidOperationException("boom");
                if (signal.Id == GameSignals.LevelWon) context.Progress.Count += (int)signal.Amount;
            }

            protected override void OnEnded(EventContext<CountParams, CountProgress> context) => context.Progress.Ended++;
        }

        private class FakeServerTime : IServerTimeSource
        {
            public DateTime? Now;

            public bool TryGetUtcNow(out DateTime utcNow)
            {
                utcNow = Now ?? default;
                return Now.HasValue;
            }
        }

        private class FakePolicy : IExpiredRewardPolicy
        {
            public ExpiredRewardAction Action = ExpiredRewardAction.Grant;
            public ExpiredRewardAction Decide(LiveEvent liveEvent, EventReward reward) => Action;
        }

        #endregion
    }
}
