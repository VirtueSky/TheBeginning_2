using System;
using System.Collections.Generic;
using Base.LiveEventSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Danh sách mốc cuộn dọc, dùng chung cho mọi loại event có mốc.</summary>
    public class LiveEventStepList : MonoBehaviour
    {
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private LiveEventStepView stepPrefab;

        private readonly List<LiveEventStepView> views = new List<LiveEventStepView>();

        private void OnEnable() => scroll.verticalNormalizedPosition = 1;

        /// <param name="liveEvent">Event đang hiện</param>
        /// <param name="rewards">Phần thưởng của từng mốc, theo thứ tự</param>
        /// <param name="targets">Số cần đạt của từng mốc, cùng thứ tự với rewards</param>
        /// <param name="count">Tiến độ hiện tại</param>
        /// <param name="desc">Mô tả, {target} được thay bằng số cần đạt</param>
        /// <param name="claimable">Id các phần thưởng đang chờ nhận</param>
        /// <param name="theme">Bộ ảnh của event</param>
        /// <param name="onGo">Nơi người chơi tăng được tiến độ. Null thì ẩn nút Go</param>
        public void Show(LiveEvent liveEvent, List<EventReward> rewards, IReadOnlyList<long> targets, long count, string desc,
            HashSet<string> claimable, LiveEventTheme theme, Action onGo)
        {
            while (views.Count < rewards.Count) views.Add(Instantiate(stepPrefab, scroll.content));
            for (int i = 0; i < views.Count; i++)
            {
                views[i].gameObject.SetActive(i < rewards.Count);
                if (i >= rewards.Count) continue;
                EventReward reward = rewards[i];
                bool claimed = LiveEvents.IsClaimed(liveEvent, reward);
                Action<Vector3> claim = null;
                if (claimable.Contains(reward.Id)) claim = from => LiveEvents.Claim(liveEvent, reward.Id, from);
                // Mốc đã đạt thì luôn đầy, kể cả khi tiến độ tụt lại về sau
                long shown = claimed || claim != null ? targets[i] : count;
                views[i].Setup(i, targets[i], reward.Items, desc.Replace("{target}", targets[i].ToString("N0")), shown, claimed, theme, claim, onGo);
            }
        }
    }
}
