using System;
using System.Collections.Generic;
using Base.LiveEventSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Các món của một phần thưởng, xếp ngang và tự thu nhỏ cho vừa bề rộng.</summary>
    public class LiveEventRewardList : MonoBehaviour
    {
        [Serializable]
        private class Slot
        {
            public RectTransform root;
            public Image icon;
            public TextMeshProUGUI text;
        }

        [SerializeField] private List<Slot> slots = new List<Slot>();
        [SerializeField] private float slotWidth = 215;
        [SerializeField] private float maxWidth = 240;

        public void Show(IReadOnlyList<RewardItem> items)
        {
            while (slots.Count < items.Count) slots.Add(CloneSlot(slots[0]));
            float scale = Mathf.Min(1, maxWidth / (slotWidth * items.Count));
            for (int i = 0; i < slots.Count; i++)
            {
                Slot slot = slots[i];
                slot.root.gameObject.SetActive(i < items.Count);
                if (i >= items.Count) continue;
                EventRewardVisual visual = LiveEventRewards.GetVisual(items[i]);
                slot.icon.sprite = visual.Icon;
                slot.icon.SetNativeSize();
                slot.icon.transform.localScale = Vector3.one * visual.IconScale;
                slot.text.text = visual.Text;
                slot.root.localScale = Vector3.one * scale;
                slot.root.anchoredPosition = new Vector2((i - (items.Count - 1) / 2f) * slotWidth * scale, 0);
            }
        }

        private Slot CloneSlot(Slot source)
        {
            RectTransform root = Instantiate(source.root, transform);
            return new Slot
            {
                root = root,
                icon = root.Find(source.icon.name).GetComponent<Image>(),
                text = root.Find(source.text.name).GetComponent<TextMeshProUGUI>(),
            };
        }
    }
}
