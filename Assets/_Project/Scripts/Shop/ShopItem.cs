using UnityEngine;

namespace Base.ShopSystem
{
    /// <summary>Loại hàng. Mỗi loại là một tab và có một món đang dùng riêng.</summary>
    public enum ItemType
    {
        PlayerSkin,
        WeaponSkin,
    }

    /// <summary>Kiểu mua. Trừ Default, mỗi kiểu cần một <see cref="IBuyMethod"/>.</summary>
    public enum BuyType
    {
        /// <summary>Có sẵn, dùng được luôn.</summary>
        Default,
        Coin,
        Ads,
    }

    public enum BuyResult
    {
        Success,
        NotEnoughCoin,
        AdNotReady,
        Cancelled,
    }

    /// <summary>Một dòng trong shop_items.csv.</summary>
    public class ShopItem
    {
        public string Id;
        public ItemType Type;
        public string Name;
        public BuyType BuyType;
        public int Price;
        public Sprite Icon;
    }
}
