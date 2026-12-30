using TMPro;
using UnityEngine;

namespace Base.UI
{
    /// <summary>
    /// Thanh tiến độ dùng ảnh Simple + native size: ảnh fill giữ nguyên, chỉ đổi bề rộng khung RectMask2D bọc ngoài.
    /// </summary>
    public class AchievementProgressBar : MonoBehaviour
    {
        [SerializeField] private RectTransform mask;
        [SerializeField] private RectTransform fill;
        [SerializeField] private TextMeshProUGUI text;

        public void Show(long value, long target)
        {
            // Vượt mốc thì vẫn hiện 10/10, không hiện 37/10
            long shown = value < target ? value : target;
            mask.sizeDelta = new Vector2(fill.rect.width * shown / target, mask.sizeDelta.y);
            text.text = $"{shown:N0}/{target:N0}";
        }
    }
}
