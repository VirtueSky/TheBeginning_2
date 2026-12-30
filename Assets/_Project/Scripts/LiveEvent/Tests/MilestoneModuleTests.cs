using System.Linq;
using NUnit.Framework;

namespace Base.LiveEventSystem.Tests
{
    public class MilestoneModuleTests
    {
        private const string Steps = "\"steps\":[{\"target\":2,\"rewards\":[{\"type\":\"coin\",\"value\":\"10\"}]}," +
                                     "{\"target\":5,\"rewards\":[{\"type\":\"coin\",\"value\":\"10\"},{\"type\":\"coin\",\"value\":\"20\"}]}]";

        [Test]
        public void Counts_only_configured_signal()
        {
            var h = new ModuleHarness(new MilestoneModule(), "{\"signal\":\"level_won\"," + Steps + "}");
            h.Send(GameSignals.LevelStarted);
            h.Send(GameSignals.LevelWon);
            Assert.AreEqual(1, h.Event.GetProgress<MilestoneProgress>().Count);
        }

        [Test]
        public void Arg_filters_and_amount_adds_up()
        {
            var h = new ModuleHarness(new MilestoneModule(), "{\"signal\":\"collect\",\"arg\":\"red\"," + Steps + "}");
            h.Send("collect", 3, "blue");
            h.Send("collect", 3, "red");
            Assert.AreEqual(3, h.Event.GetProgress<MilestoneProgress>().Count);
        }

        [Test]
        public void Steps_are_claimable_one_after_another()
        {
            var h = new ModuleHarness(new MilestoneModule(), "{\"signal\":\"level_won\"," + Steps + "}");
            h.Send(GameSignals.LevelWon, 2);
            CollectionAssert.AreEqual(new[] { "step_1" }, h.Service.GetClaimable(h.Event).Select(r => r.Id));
            h.Send(GameSignals.LevelWon, 3);
            Assert.AreEqual(2, h.Service.ClaimAll(h.Event));
            Assert.AreEqual(40, h.Coin.Total);
        }

        [TestCase("{\"signal\":\"level_won\",\"steps\":[]}")]
        [TestCase("{" + Steps + "}")]
        [TestCase("{\"signal\":\"level_won\",\"steps\":[{\"target\":0,\"rewards\":[{\"type\":\"coin\",\"value\":\"1\"}]}]}")]
        [TestCase("{\"signal\":\"level_won\",\"steps\":[{\"target\":1}]}")]
        public void Invalid_params_are_rejected(string parameters)
        {
            var h = new ModuleHarness(new MilestoneModule(), parameters);
            Assert.IsNull(h.Event);
            Assert.AreEqual(1, h.Errors.Count);
        }
    }
}
