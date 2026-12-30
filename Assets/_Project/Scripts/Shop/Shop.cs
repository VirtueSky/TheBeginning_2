using System;
using System.Collections.Generic;
using System.Diagnostics;
using Base.Global.Currency;
using UnityEngine;
using VirtueSky.DataStorage;
using Debug = UnityEngine.Debug;

namespace Base.ShopSystem
{
    /// <summary>
    /// API của shop, gọi được ở bất cứ đâu sau khi scene Service khởi tạo.
    /// Hướng dẫn: Docs/SkinShop.md
    /// </summary>
    public static class Shop
    {
        /// <summary>Một món vừa được mở khoá (mua, tặng...).</summary>
        public static event Action<ShopItem> OnUnlocked;

        /// <summary>Đổi món đang dùng. Gameplay nghe event này để thay skin.</summary>
        public static event Action<ShopItem> OnEquipped;

        private static readonly Dictionary<BuyType, IBuyMethod> BuyMethods = new Dictionary<BuyType, IBuyMethod>();
        private static List<ShopItem> items = new List<ShopItem>();

        public static void Init(ShopConfig config)
        {
            items = config.LoadItems();

            // Thêm kiểu mua mới: đăng ký tại đây
            BuyMethods.Clear();
            BuyMethods[BuyType.Coin] = new CoinBuyMethod();
            BuyMethods[BuyType.Ads] = new AdsBuyMethod(config.RewardAd);
        }

        #region Lấy dữ liệu

        /// <summary>Các món của một loại, theo đúng thứ tự trong CSV.</summary>
        public static List<ShopItem> GetItems(ItemType type) => items.FindAll(item => item.Type == type);

        /// <summary>Null nếu không có id này.</summary>
        public static ShopItem GetItem(string id) => items.Find(item => item.Id == id);

        /// <summary>Món đang dùng. Chưa chọn món nào thì trả về món Default đầu tiên của loại đó.</summary>
        public static ShopItem GetEquipped(ItemType type)
        {
            ShopItem saved = GetItem(GameData.Get(EquipKey(type), ""));
            if (saved != null && saved.Type == type && IsUnlocked(saved)) return saved;
            return items.Find(item => item.Type == type && item.BuyType == BuyType.Default);
        }

        public static bool IsEquipped(ShopItem item) => GetEquipped(item.Type) == item;

        public static bool IsUnlocked(ShopItem item) =>
            item.BuyType == BuyType.Default || GameData.Get(UnlockKey(item), false);

        /// <summary>Số món đã mở khoá của mọi loại, tính cả món Default.</summary>
        public static int UnlockedCount => items.FindAll(IsUnlocked).Count;

        #endregion

        #region Hành động

        /// <summary>Thanh toán, thành công thì mở khoá và dùng luôn.</summary>
        public static void Buy(ShopItem item, Action<BuyResult> done = null)
        {
            if (IsUnlocked(item))
            {
                Equip(item);
                done?.Invoke(BuyResult.Success);
                return;
            }

            if (!BuyMethods.TryGetValue(item.BuyType, out IBuyMethod method))
            {
                Debug.LogError($"[Shop] Chưa đăng ký IBuyMethod cho BuyType.{item.BuyType}");
                done?.Invoke(BuyResult.Cancelled);
                return;
            }

            int oldCoin = CoinSystem.GetCurrentCoin();
            method.Pay(item, result =>
            {
                Log($"Mua '{item.Id}' ({item.BuyType}, giá {item.Price}): {result}, coin {oldCoin} -> {CoinSystem.GetCurrentCoin()}");
                if (result == BuyResult.Success)
                {
                    Unlock(item);
                    Equip(item);
                }

                done?.Invoke(result);
            });
        }

        /// <summary>Mở khoá không cần trả giá (daily reward, quà...). Không tự đổi món đang dùng.</summary>
        public static void Unlock(ShopItem item)
        {
            if (IsUnlocked(item)) return;
            GameData.Set(UnlockKey(item), true);
            GameData.Save();
            Log($"Mở khoá '{item.Id}'");
            OnUnlocked?.Invoke(item);
        }

        public static void UnlockAll()
        {
            foreach (ShopItem item in items) Unlock(item);
        }

        /// <summary>Dùng một món đã mở khoá. Món cũ cùng loại tự được gỡ.</summary>
        public static void Equip(ShopItem item)
        {
            if (!IsUnlocked(item))
            {
                Debug.LogWarning($"[Shop] '{item.Id}' chưa mở khoá");
                return;
            }

            if (IsEquipped(item)) return;
            string oldId = GetEquipped(item.Type)?.Id;
            GameData.Set(EquipKey(item.Type), item.Id);
            GameData.Save();
            Log($"Đổi {item.Type}: {oldId} -> {item.Id}");
            OnEquipped?.Invoke(item);
        }

        #endregion

        /// <summary>Chỉ log trong Editor và Development Build, bản release tự bỏ.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message)
        {
#if UNITY_EDITOR
            // AssetFinder của Sunflower2 có lỗi làm tắt hết log trong Editor (AssetFinderDev.NoLog), nên phải bật lại
            Debug.unityLogger.logEnabled = true;
#endif
            Debug.Log($"[Shop] {message}");
        }

        private static string UnlockKey(ShopItem item) => $"{Constant.UNLOCK_ITEM}_{item.Id}";
        private static string EquipKey(ItemType type) => $"{Constant.EQUIP_ITEM}_{type}";
    }
}
