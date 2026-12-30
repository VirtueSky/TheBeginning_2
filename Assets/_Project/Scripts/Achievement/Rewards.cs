using Base.Global.Currency;
using Base.ShopSystem;
using UnityEngine;

namespace Base.AchievementSystem
{
    /// <summary>
    /// Một cách trao thưởng. Chỉ lo phần trao, việc đánh dấu đã nhận do <see cref="Achievements"/> làm.
    /// </summary>
    public interface IRewardGiver
    {
        /// <summary>Cột reward có hợp lệ không. Kiểm tra lúc đọc CSV, mốc không hợp lệ bị bỏ.</summary>
        bool CanGive(Achievement achievement);

        /// <param name="achievement">Mốc được nhận</param>
        /// <param name="from">Vị trí hiệu ứng bay ra, default là không có hiệu ứng</param>
        void Give(Achievement achievement, Vector3 from);
    }

    public class CoinReward : IRewardGiver
    {
        public bool CanGive(Achievement achievement) => int.TryParse(achievement.Reward, out int coin) && coin > 0;

        public void Give(Achievement achievement, Vector3 from) => CoinSystem.AddCoin(int.Parse(achievement.Reward), from);
    }

    public class SkinReward : IRewardGiver
    {
        private readonly int ownedSkinCoin;

        public SkinReward(int ownedSkinCoin)
        {
            this.ownedSkinCoin = ownedSkinCoin;
        }

        public bool CanGive(Achievement achievement) => Shop.GetItem(achievement.Reward) != null;

        public void Give(Achievement achievement, Vector3 from)
        {
            ShopItem item = Shop.GetItem(achievement.Reward);
            if (Shop.IsUnlocked(item)) CoinSystem.AddCoin(ownedSkinCoin, from);
            else Shop.Unlock(item);
        }
    }
}
