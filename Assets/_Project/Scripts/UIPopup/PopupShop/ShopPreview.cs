using System;
using System.Collections;
using System.Collections.Generic;
using Base.ShopSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Khung xem thử: hiện món đang chọn cùng món đang dùng của các loại hàng khác.</summary>
    public class ShopPreview : MonoBehaviour
    {
        [Serializable]
        private class Slot
        {
            public ItemType type;
            public Image image;
        }

        private const float PopTime = .2f;

        [Tooltip("Mỗi ItemType một ảnh")] [SerializeField]
        private List<Slot> slots = new List<Slot>();

        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI statusText;

        public void Show(ShopItem selected)
        {
            if (selected == null) return;
            nameText.text = selected.Name;
            statusText.text = Shop.IsEquipped(selected) ? "Equipped" : "Trying on";

            foreach (Slot slot in slots)
            {
                ShopItem item = slot.type == selected.Type ? selected : Shop.GetEquipped(slot.type);
                Sprite sprite = item?.Icon;
                bool isChanged = slot.image.sprite != sprite;
                slot.image.sprite = sprite;
                slot.image.enabled = sprite != null;
                slot.image.SetNativeSize();
                if (isChanged && isActiveAndEnabled) StartCoroutine(Pop(slot.image.transform));
            }
        }

        private void OnDisable()
        {
            foreach (Slot slot in slots) slot.image.transform.localScale = Vector3.one;
        }

        // Nảy nhẹ để dễ thấy món vừa đổi
        private static IEnumerator Pop(Transform target)
        {
            for (float time = 0; time < PopTime; time += Time.unscaledDeltaTime)
            {
                target.localScale = Vector3.one * (1 + .15f * Mathf.Sin(time / PopTime * Mathf.PI));
                yield return null;
            }

            target.localScale = Vector3.one;
        }
    }
}
