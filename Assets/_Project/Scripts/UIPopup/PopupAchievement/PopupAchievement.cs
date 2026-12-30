using System;
using System.Collections.Generic;
using System.Linq;
using Base.AchievementSystem;
using Base.Game;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Danh sách thành tựu, mỗi group một dòng. Thiết kế: Docs/Achievement_Design.md</summary>
    public class PopupAchievement : UIPopup
    {
        [SerializeField] private AchievementProgressBar totalProgress;
        [SerializeField] private Button claimAllButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private AchievementItemView itemPrefab;

        private readonly List<AchievementItemView> views = new List<AchievementItemView>();

        private void Awake()
        {
            closeButton.onClick.AddListener(Hide);
            claimAllButton.onClick.AddListener(() => Achievements.ClaimAll(claimAllButton.transform.position));
        }

        private void OnEnable()
        {
            Achievements.OnClaimed += OnAchievementChanged;
            Achievements.OnCompleted += OnAchievementChanged;
            Achievements.OnReloaded += Refresh;
        }

        private void OnDisable()
        {
            Achievements.OnClaimed -= OnAchievementChanged;
            Achievements.OnCompleted -= OnAchievementChanged;
            Achievements.OnReloaded -= Refresh;
        }

        protected override void OnBeforeShow()
        {
            base.OnBeforeShow();
            Refresh();
            scroll.verticalNormalizedPosition = 1;
        }

        private void OnAchievementChanged(Achievement achievement) => Refresh();

        private void Refresh()
        {
            List<AchievementGroup> groups = Achievements.GetGroups();
            while (views.Count < groups.Count) views.Add(Instantiate(itemPrefab, scroll.content));
            for (int i = 0; i < views.Count; i++)
            {
                views[i].gameObject.SetActive(i < groups.Count);
                if (i < groups.Count) views[i].Setup(groups[i], GetGoAction);
            }

            List<Achievement> all = groups.SelectMany(group => group.Tiers).ToList();
            totalProgress.Show(all.Count(a => Achievements.GetState(a) == AchievementState.Claimed), all.Count);
            claimAllButton.gameObject.SetActive(Achievements.ClaimableCount >= 2);
        }

        /// <summary>Nơi người chơi làm được nhiệm vụ. Null nếu không có chỗ nào để đi.</summary>
        private Action GetGoAction(StatType stat)
        {
            switch (stat)
            {
                case StatType.LevelWin:
                case StatType.LevelReached:
                case StatType.WinStreak:
                    return () => GameManager.Instance.PlayCurrentLevel();
                case StatType.SkinUnlock:
                case StatType.CoinSpent:
                    return () => PopupManager.Show<PopupShop>();
                case StatType.DailyRewardClaim:
                    return () =>
                    {
                        Hide();
                        PopupManager.Show<PopupDailyReward>(false);
                    };
                default:
                    return null;
            }
        }
    }
}
