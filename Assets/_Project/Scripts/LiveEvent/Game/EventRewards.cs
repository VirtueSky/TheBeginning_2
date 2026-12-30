using System.Collections.Generic;
using System.Linq;
using Base.Global.Currency;
using Base.ShopSystem;
using UnityEngine;

namespace Base.LiveEventSystem
{
    /// <summary>Cách hiện một món thưởng trên UI.</summary>
    public struct EventRewardVisual
    {
        public Sprite Icon;
        public string Text;

        /// <summary>Tỉ lệ so với native size của ảnh.</summary>
        public float IconScale;
    }

    /// <summary>Một loại thưởng của game: vừa biết trao, vừa biết hiện. Loại mới kế thừa lớp này.</summary>
    public abstract class GameEventReward : ILiveEventRewardGiver
    {
        public abstract string Type { get; }
        public abstract bool CanGive(RewardItem item);
        public abstract void Give(RewardItem item, Vector3 from);
        public abstract EventRewardVisual GetVisual(RewardItem item);
    }

    /// <summary>Danh sách loại thưởng game đang dùng.</summary>
    public static class LiveEventRewards
    {
        private static List<GameEventReward> all = new List<GameEventReward>();

        public static List<ILiveEventRewardGiver> Init(params GameEventReward[] rewards)
        {
            all = rewards.ToList();
            return new List<ILiveEventRewardGiver>(rewards);
        }

        /// <summary>Chỉ gọi với món đã qua kiểm tra config, nên loại luôn tồn tại.</summary>
        public static EventRewardVisual GetVisual(RewardItem item) => all.Find(reward => reward.Type == item.Type).GetVisual(item);
    }

    /// <summary>{ "type": "coin", "value": "300" }</summary>
    public class CoinEventReward : GameEventReward
    {
        private readonly Sprite icon;

        public CoinEventReward(Sprite icon)
        {
            this.icon = icon;
        }

        public override string Type => "coin";
        public override bool CanGive(RewardItem item) => int.TryParse(item.Value, out int coin) && coin > 0;
        public override void Give(RewardItem item, Vector3 from) => CoinSystem.AddCoin(int.Parse(item.Value), from);

        public override EventRewardVisual GetVisual(RewardItem item) =>
            new EventRewardVisual { Icon = icon, Text = int.Parse(item.Value).ToString("N0"), IconScale = 1 };
    }

    /// <summary>{ "type": "skin", "value": "player_06" }. Đã có skin thì đổi thành coin.</summary>
    public class SkinEventReward : GameEventReward
    {
        /// <summary>Ảnh skin của shop to hơn nhiều so với icon coin.</summary>
        private const float ShopIconScale = .35f;

        private readonly int ownedSkinCoin;

        public SkinEventReward(int ownedSkinCoin)
        {
            this.ownedSkinCoin = ownedSkinCoin;
        }

        public override string Type => "skin";
        public override bool CanGive(RewardItem item) => Shop.GetItem(item.Value) != null;

        public override void Give(RewardItem item, Vector3 from)
        {
            ShopItem skin = Shop.GetItem(item.Value);
            if (Shop.IsUnlocked(skin)) CoinSystem.AddCoin(ownedSkinCoin, from);
            else Shop.Unlock(skin);
        }

        public override EventRewardVisual GetVisual(RewardItem item)
        {
            ShopItem skin = Shop.GetItem(item.Value);
            return new EventRewardVisual { Icon = skin.Icon, Text = skin.Name, IconScale = ShopIconScale };
        }
    }
}
