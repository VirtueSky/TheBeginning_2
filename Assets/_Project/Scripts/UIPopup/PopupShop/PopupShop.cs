using System;
using System.Collections.Generic;
using Base.Global.Currency;
using Base.Services;
using Base.ShopSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Tab Shop: chọn loại hàng và hiện danh sách món. Hướng dẫn: Docs/SkinShop.md</summary>
    public class PopupShop : UIPopup
    {
        [Serializable]
        private class TabView
        {
            public ItemType type;
            public Button button;
        }

        [SerializeField] private List<TabView> tabs = new List<TabView>();
        [SerializeField] private Sprite tabOn;
        [SerializeField] private Sprite tabOff;
        [SerializeField] private ShopPreview preview;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private ShopItemView itemPrefab;

        // Thẻ được dùng lại khi đổi tab
        private readonly List<ShopItemView> views = new List<ShopItemView>();
        private ItemType currentType;

        public override PopupLayer Layer => PopupLayer.Screen;

        private void Awake()
        {
            foreach (TabView tab in tabs) tab.button.onClick.AddListener(() => SelectTab(tab.type));
        }

        private void OnEnable()
        {
            Shop.OnUnlocked += OnItemChanged;
            Shop.OnEquipped += OnItemEquipped;
            CoinSystem.OnCurrencyChanged += OnCoinChanged;
        }

        private void OnDisable()
        {
            Shop.OnUnlocked -= OnItemChanged;
            Shop.OnEquipped -= OnItemEquipped;
            CoinSystem.OnCurrencyChanged -= OnCoinChanged;
        }

        protected override void OnBeforeShow()
        {
            base.OnBeforeShow();
            SelectTab(currentType);
        }

        public void SelectTab(ItemType type)
        {
            currentType = type;
            foreach (TabView tab in tabs) tab.button.image.sprite = tab.type == type ? tabOn : tabOff;

            List<ShopItem> items = Shop.GetItems(type);
            while (views.Count < items.Count) views.Add(Instantiate(itemPrefab, scroll.content));
            for (int i = 0; i < views.Count; i++)
            {
                views[i].gameObject.SetActive(i < items.Count);
                if (i < items.Count) views[i].Setup(items[i], SelectItem);
            }

            scroll.verticalNormalizedPosition = 1;
            preview.Show(Shop.GetEquipped(type));
        }

        /// <summary>Xem thử một món, chưa mua và chưa đổi món đang dùng.</summary>
        private void SelectItem(ShopItem item)
        {
            Shop.Log($"Xem thử '{item.Id}' ({item.Name}), đang dùng '{Shop.GetEquipped(item.Type)?.Id}'");
            preview.Show(item);
        }

        private void OnItemEquipped(ShopItem item)
        {
            RefreshViews();
            preview.Show(item);
        }

        private void OnItemChanged(ShopItem item) => RefreshViews();
        private void OnCoinChanged(int oldValue, int newValue) => RefreshViews();

        private void RefreshViews()
        {
            foreach (ShopItemView view in views)
            {
                if (view.gameObject.activeSelf) view.Refresh();
            }
        }

        /// <summary>Báo cho người chơi khi mua không thành công.</summary>
        public static void ShowResult(BuyResult result)
        {
            switch (result)
            {
                case BuyResult.NotEnoughCoin:
                    NotificationInGame.Show("Not enough coins");
                    break;
                case BuyResult.AdNotReady:
                    NotificationInGame.Show("Ad is not ready, try again later");
                    break;
            }
        }
    }
}
