using System;
using System.Collections.Generic;
using Base.Data;
using Base.Game;
using Base.UI;

namespace Base.LiveEventSystem
{
    /// <summary>
    /// Nơi duy nhất quyết định game này dùng gì cho live event.
    /// Thêm loại event, loại thưởng hay nối API đều sửa ở đây, không sửa Core.
    /// </summary>
    public static class LiveEventInstaller
    {
        /// <summary>Thêm loại event mới: đăng ký luật chơi tại đây...</summary>
        public static List<LiveEventModule> CreateModules() => new List<LiveEventModule>
        {
            new MilestoneModule(),
            new WinStreakModule(),
        };

        /// <summary>...và popup của nó tại đây.</summary>
        private static readonly Dictionary<string, Action<LiveEvent>> Popups = new Dictionary<string, Action<LiveEvent>>
        {
            [MilestoneModule.TypeId] = e => PopupManager.Show<PopupMilestoneEvent>(popup => popup.Setup(e), false),
            [WinStreakModule.TypeId] = e => PopupManager.Show<PopupWinStreakEvent>(popup => popup.Setup(e), false),
        };

        public static bool HasPopup(string type) => Popups.ContainsKey(type);
        public static void OpenPopup(LiveEvent liveEvent) => Popups[liveEvent.Type](liveEvent);

        public static LiveEventPorts CreatePorts(LiveEventConfig config) => new LiveEventPorts
        {
            Storage = new GameDataEventStorage(),
            PlayerLevel = () => UserData.CurrentLevel,

            // Cổng chờ API: có endpoint giờ server thì thay NoServerTimeSource
            ServerTime = LiveEventDebug.WithOffset(new NoServerTimeSource()),
            DeviceUtcNow = LiveEventDebug.DeviceUtcNow,

            // Cổng chờ API: đổi cách xử lý thưởng quá hạn thì thay class ở đây
            ExpiredRewards = new FixedExpiredRewardPolicy(ExpiredRewardAction.Grant),

            // Thêm loại thưởng mới: đăng ký tại đây
            RewardGivers = LiveEventRewards.Init(
                new CoinEventReward(config.CoinIcon),
                new SkinEventReward(config.OwnedSkinCoin)),
        };
    }
}
