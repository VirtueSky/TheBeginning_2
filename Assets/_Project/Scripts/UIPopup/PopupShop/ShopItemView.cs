using System;
using System.Collections.Generic;
using Base.Global.Currency;
using Base.ShopSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Một thẻ hàng. Chỉ hiển thị và báo click, luật mua nằm trong <see cref="Shop"/>.</summary>
    public class ShopItemView : MonoBehaviour
    {
        [Serializable]
        private class BuyButton
        {
            public BuyType buyType;
            public Button button;

            [Tooltip("Để trống nếu nút không hiện giá")]
            public TextMeshProUGUI priceText;
        }

        [Tooltip("Bấm vào thẻ để xem thử")] [SerializeField]
        private Button selectButton;

        [SerializeField] private Image card;
        [SerializeField] private Sprite cardNormal;
        [SerializeField] private Sprite cardEquipped;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;

        [Tooltip("Mỗi BuyType một nút")] [SerializeField]
        private List<BuyButton> buyButtons = new List<BuyButton>();

        [SerializeField] private Button equipButton;
        [SerializeField] private GameObject equippedLabel;
        [SerializeField] private Color notEnoughColor = new Color(1f, .45f, .45f);

        private ShopItem item;
        private Action<ShopItem> onSelect;

        private void Awake()
        {
            foreach (BuyButton view in buyButtons) view.button.onClick.AddListener(() => Shop.Buy(item, PopupShop.ShowResult));
            selectButton.onClick.AddListener(() => onSelect(item));
            equipButton.onClick.AddListener(() => Shop.Equip(item));
        }

        public void Setup(ShopItem newItem, Action<ShopItem> selectCallback)
        {
            item = newItem;
            onSelect = selectCallback;
            nameText.text = item.Name;
            icon.sprite = item.Icon;
            icon.enabled = item.Icon != null;
            icon.SetNativeSize();
            Refresh();
        }

        public void Refresh()
        {
            bool isUnlocked = Shop.IsUnlocked(item);
            bool isEquipped = Shop.IsEquipped(item);

            card.sprite = isEquipped ? cardEquipped : cardNormal;
            equippedLabel.SetActive(isEquipped);
            equipButton.gameObject.SetActive(isUnlocked && !isEquipped);

            foreach (BuyButton view in buyButtons)
            {
                view.button.gameObject.SetActive(!isUnlocked && view.buyType == item.BuyType);
                if (view.priceText == null) continue;
                view.priceText.text = item.Price.ToString();
                bool isShort = item.BuyType == BuyType.Coin && CoinSystem.GetCurrentCoin() < item.Price;
                view.priceText.color = isShort ? notEnoughColor : Color.white;
            }
        }
    }
}
