using System;
using System.Collections.Generic;
using UnityEngine;

namespace Base.LiveEventSystem.Tests
{
    internal class MemoryStorage : ILiveEventStorage
    {
        public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
        public string Get(string key) => Data.TryGetValue(key, out string value) ? value : null;
        public void Set(string key, string value) => Data[key] = value;
        public void Delete(string key) => Data.Remove(key);

        public void Save()
        {
        }
    }

    internal class CoinGiver : ILiveEventRewardGiver
    {
        public int Total;
        public string Type => "coin";
        public bool CanGive(RewardItem item) => int.TryParse(item.Value, out int value) && value > 0;
        public void Give(RewardItem item, Vector3 from) => Total += int.Parse(item.Value);
    }

    /// <summary>Service với một module thật, dùng để test luật chơi. Event luôn bắt đầu tại <see cref="Start"/>.</summary>
    internal class ModuleHarness
    {
        public static readonly DateTime Start = new DateTime(2027, 1, 8, 0, 0, 0, DateTimeKind.Utc);
        public readonly CoinGiver Coin = new CoinGiver();
        public readonly List<string> Errors = new List<string>();
        public readonly LiveEventService Service;
        public DateTime Now = Start;

        public ModuleHarness(LiveEventModule module, string parameters)
        {
            Service = new LiveEventService(new LiveEventPorts
            {
                Storage = new MemoryStorage(),
                PlayerLevel = () => 1,
                RewardGivers = { Coin },
                DeviceUtcNow = () => Now,
                LogError = Errors.Add,
            }, new[] { module });
            Service.LoadConfig("{\"events\":[{\"id\":\"test\",\"type\":\"" + module.Type +
                               "\",\"start\":\"2027-01-08T00:00:00Z\",\"durationHours\":72,\"claimHours\":24,\"params\":" + parameters + "}]}");
        }

        public LiveEvent Event => Service.Events.Count > 0 ? Service.Events[0] : null;

        public void Send(string id, long amount = 1, string arg = null) => Service.Signal(new GameSignal(id, amount, arg));
    }
}
