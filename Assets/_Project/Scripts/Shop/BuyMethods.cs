using System;
using Base.Global.Currency;
using Base.Services;

namespace Base.ShopSystem
{
    /// <summary>
    /// Một cách trả giá cho món hàng. Chỉ lo phần thanh toán, việc mở khoá do <see cref="Shop"/> làm.
    /// Phải gọi done đúng một lần, kể cả khi thất bại.
    /// </summary>
    public interface IBuyMethod
    {
        void Pay(ShopItem item, Action<BuyResult> done);
    }

    public class CoinBuyMethod : IBuyMethod
    {
        public void Pay(ShopItem item, Action<BuyResult> done)
        {
            if (CoinSystem.GetCurrentCoin() < item.Price)
            {
                done(BuyResult.NotEnoughCoin);
                return;
            }

            CoinSystem.MinusCoin(item.Price);
            done(BuyResult.Success);
        }
    }

    public class AdsBuyMethod : IBuyMethod
    {
        private readonly RewardAdWrapper rewardAd;

        public AdsBuyMethod(RewardAdWrapper rewardAd)
        {
            this.rewardAd = rewardAd;
        }

        public void Pay(ShopItem item, Action<BuyResult> done)
        {
            rewardAd.Show(
                completed: () => done(BuyResult.Success),
                skipped: () => done(BuyResult.Cancelled),
                notReady: () => done(BuyResult.AdNotReady));
        }
    }
}
