using System.Linq;
using NUnit.Framework;

namespace Base.LiveEventSystem.Tests
{
    public class WinStreakModuleTests
    {
        private const string Steps = "\"steps\":[{\"wins\":2,\"rewards\":[{\"type\":\"coin\",\"value\":\"10\"}]}," +
                                     "{\"wins\":4,\"rewards\":[{\"type\":\"coin\",\"value\":\"50\"}]}]";

        private static ModuleHarness Create(string onLose = "reset") =>
            new ModuleHarness(new WinStreakModule(), "{\"onLose\":\"" + onLose + "\"," + Steps + "}");

        private static void Win(ModuleHarness h, int count)
        {
            for (int i = 0; i < count; i++) h.Send(GameSignals.LevelWon);
        }

        private static long Streak(ModuleHarness h) => h.Event.GetProgress<WinStreakProgress>().Streak;

        [TestCase(GameSignals.LevelLost)]
        [TestCase(GameSignals.LevelAbandoned)]
        public void Losing_or_leaving_resets_streak(string signal)
        {
            ModuleHarness h = Create();
            Win(h, 3);
            h.Send(signal);
            Assert.AreEqual(0, Streak(h));
        }

        [TestCase(1, 0)]
        [TestCase(2, 2)]
        [TestCase(3, 2)]
        public void Checkpoint_falls_back_to_last_step(int wins, int expected)
        {
            ModuleHarness h = Create("checkpoint");
            Win(h, wins);
            h.Send(GameSignals.LevelLost);
            Assert.AreEqual(expected, Streak(h));
        }

        [Test]
        public void Reached_reward_is_kept_after_losing_and_given_once()
        {
            ModuleHarness h = Create();
            Win(h, 2);
            h.Send(GameSignals.LevelLost);
            CollectionAssert.AreEqual(new[] { "step_1" }, h.Service.GetClaimable(h.Event).Select(r => r.Id));
            Assert.AreEqual(1, h.Service.ClaimAll(h.Event));
            Win(h, 2);
            Assert.AreEqual(0, h.Service.ClaimAll(h.Event));
            Assert.AreEqual(10, h.Coin.Total);
        }

        [Test]
        public void Broken_streak_does_not_add_up()
        {
            ModuleHarness h = Create();
            Win(h, 3);
            h.Send(GameSignals.LevelLost);
            Win(h, 3);
            Assert.AreEqual(1, h.Service.GetClaimable(h.Event).Count);
        }

        [Test]
        public void Completed_streak_is_not_lost()
        {
            ModuleHarness h = Create();
            Win(h, 6);
            h.Send(GameSignals.LevelLost);
            Assert.AreEqual(4, Streak(h));
        }

        [Test]
        public void Other_signals_are_ignored()
        {
            ModuleHarness h = Create();
            Win(h, 1);
            h.Send(GameSignals.LevelStarted);
            h.Send(GameSignals.CoinSpent, 500);
            Assert.AreEqual(1, Streak(h));
        }

        [TestCase("{\"onLose\":\"maybe\"," + Steps + "}")]
        [TestCase("{\"steps\":[]}")]
        [TestCase("{\"steps\":[{\"wins\":0,\"rewards\":[{\"type\":\"coin\",\"value\":\"1\"}]}]}")]
        public void Invalid_params_are_rejected(string parameters)
        {
            var h = new ModuleHarness(new WinStreakModule(), parameters);
            Assert.IsNull(h.Event);
            Assert.AreEqual(1, h.Errors.Count);
        }
    }
}
