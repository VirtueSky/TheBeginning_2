using System;
using System.Collections.Generic;
using System.Linq;
using Base.AchievementSystem;
using Base.ShopSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Một dòng trong popup, ứng với một group. Chỉ hiển thị và báo click.</summary>
    public class AchievementItemView : MonoBehaviour
    {
        [Header("Nền theo trạng thái")] [SerializeField]
        private Image row;

        [SerializeField] private Sprite rowNormal;
        [SerializeField] private Sprite rowClaimable;
        [SerializeField] private Sprite rowDone;

        [Header("Huy hiệu")] [SerializeField] private Image frame;

        [Tooltip("Theo thứ tự tier 1, 2, 3...")] [SerializeField]
        private List<Sprite> tierFrames = new List<Sprite>();

        [SerializeField] private Image icon;

        [Header("Nội dung")] [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descText;
        [SerializeField] private AchievementProgressBar progress;

        [Header("Phần thưởng")] [SerializeField]
        private GameObject reward;

        [SerializeField] private Image rewardIcon;
        [SerializeField] private TextMeshProUGUI rewardText;
        [SerializeField] private Sprite coinIcon;

        [Tooltip("Ảnh skin của shop to hơn nhiều so với icon coin")] [SerializeField]
        private float skinIconScale = .35f;

        [Header("Nút")] [SerializeField] private Button claimButton;
        [SerializeField] private Button goButton;
        [SerializeField] private GameObject doneMark;

        private Achievement achievement;
        private Action goAction;

        private void Awake()
        {
            claimButton.onClick.AddListener(() => Achievements.Claim(achievement, rewardIcon.transform.position));
            goButton.onClick.AddListener(() => goAction?.Invoke());
        }

        private void Update()
        {
            if (claimButton.gameObject.activeSelf)
                claimButton.transform.localScale = Vector3.one * (1 + .04f * Mathf.Sin(Time.unscaledTime * 6));
        }

        /// <param name="group">Group cần hiện</param>
        /// <param name="getGoAction">Nơi nút Go đưa tới, null thì ẩn nút</param>
        public void Setup(AchievementGroup group, Func<StatType, Action> getGoAction)
        {
            // Nhận hết rồi thì hiện mốc cuối cùng
            achievement = group.Current ?? group.Tiers.Last();
            goAction = getGoAction(achievement.Stat);
            AchievementState state = Achievements.GetState(achievement);

            row.sprite = state == AchievementState.InProgress ? rowNormal : state == AchievementState.Claimable ? rowClaimable : rowDone;
            frame.sprite = tierFrames[Mathf.Clamp(achievement.Tier, 1, tierFrames.Count) - 1];
            icon.sprite = group.Icon;
            icon.enabled = group.Icon != null;
            icon.SetNativeSize();

            titleText.text = achievement.Title;
            descText.text = achievement.Description;
            // Đã nhận thì luôn đầy, kể cả khi Remote Config tăng target về sau
            progress.Show(state == AchievementState.Claimed ? achievement.Target : Achievements.GetStat(achievement.Stat), achievement.Target);

            reward.SetActive(state != AchievementState.Claimed);
            claimButton.gameObject.SetActive(state == AchievementState.Claimable);
            goButton.gameObject.SetActive(state == AchievementState.InProgress && goAction != null);
            doneMark.SetActive(state == AchievementState.Claimed);
            ShowReward();
        }

        // Thêm RewardType mới: thêm cách hiện ở đây
        private void ShowReward()
        {
            switch (achievement.RewardType)
            {
                case RewardType.Coin:
                    SetReward(coinIcon, int.Parse(achievement.Reward).ToString("N0"), 1);
                    break;
                case RewardType.Skin:
                    ShopItem item = Shop.GetItem(achievement.Reward);
                    SetReward(item.Icon, item.Name, skinIconScale);
                    break;
            }
        }

        private void SetReward(Sprite sprite, string text, float scale)
        {
            rewardIcon.sprite = sprite;
            rewardIcon.SetNativeSize();
            rewardIcon.transform.localScale = Vector3.one * scale;
            rewardText.text = text;
        }
    }
}
