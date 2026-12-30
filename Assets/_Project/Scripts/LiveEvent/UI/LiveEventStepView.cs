using System;
using System.Collections.Generic;
using Base.LiveEventSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Một mốc trong popup event, dùng chung cho mọi loại event có mốc. Chỉ hiển thị và báo click.</summary>
    public class LiveEventStepView : MonoBehaviour
    {
        [Header("Nền theo trạng thái")] [SerializeField]
        private Image row;

        [SerializeField] private Sprite rowNormal;
        [SerializeField] private Sprite rowClaimable;
        [SerializeField] private Sprite rowDone;

        [Header("Huy hiệu")] [SerializeField] private Image frame;

        [Tooltip("Theo thứ tự mốc 1, 2, 3..., các mốc sau dùng khung cuối")] [SerializeField]
        private List<Sprite> stepFrames = new List<Sprite>();

        [SerializeField] private Image icon;

        [Header("Nội dung")] [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descText;
        [SerializeField] private AchievementProgressBar progress;
        [SerializeField] private LiveEventRewardList rewards;

        [Header("Nút")] [SerializeField] private Button claimButton;
        [SerializeField] private Button goButton;
        [SerializeField] private GameObject doneMark;

        private Action<Vector3> claimAction;
        private Action goAction;

        private void Awake()
        {
            claimButton.onClick.AddListener(() => claimAction?.Invoke(rewards.transform.position));
            goButton.onClick.AddListener(() => goAction?.Invoke());
        }

        private void Update()
        {
            if (claimButton.gameObject.activeSelf)
                claimButton.transform.localScale = Vector3.one * (1 + .04f * Mathf.Sin(Time.unscaledTime * 6));
        }

        /// <param name="index">Thứ tự mốc, từ 0</param>
        /// <param name="target">Số cần đạt</param>
        /// <param name="items">Phần thưởng của mốc</param>
        /// <param name="desc">Mô tả đã điền số</param>
        /// <param name="count">Tiến độ hiện tại</param>
        /// <param name="claimed">Đã nhận thưởng chưa</param>
        /// <param name="theme">Bộ ảnh của event</param>
        /// <param name="onClaim">Bấm Claim, kèm vị trí hiệu ứng bay ra. Null thì ẩn nút</param>
        /// <param name="onGo">Bấm Go. Null thì ẩn nút</param>
        public void Setup(int index, long target, IReadOnlyList<RewardItem> items, string desc, long count, bool claimed, LiveEventTheme theme,
            Action<Vector3> onClaim, Action onGo)
        {
            claimAction = onClaim;
            goAction = onGo;

            row.sprite = claimed ? rowDone : onClaim != null ? rowClaimable : rowNormal;
            frame.sprite = stepFrames[Mathf.Min(index, stepFrames.Count - 1)];
            LiveEventTheme.Apply(icon, theme.ProgressIcon);
            titleText.text = $"Step {index + 1}";
            descText.text = desc;
            progress.Show(count, target);
            rewards.gameObject.SetActive(!claimed);
            if (!claimed) rewards.Show(items);

            claimButton.gameObject.SetActive(onClaim != null);
            goButton.gameObject.SetActive(!claimed && onClaim == null && onGo != null);
            doneMark.SetActive(claimed);
        }
    }
}
