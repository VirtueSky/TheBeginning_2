using System;
using System.Collections.Generic;
using System.Linq;
using Base.Game;
using Base.LiveEventSystem;
using UnityEngine;

namespace Base.UI
{
    /// <summary>Popup của event loại milestone.</summary>
    public class PopupMilestoneEvent : LiveEventPopup
    {
        [Tooltip("Số mốc đã nhận trên tổng số mốc")] [SerializeField]
        private AchievementProgressBar totalProgress;

        [SerializeField] private LiveEventStepList steps;

        protected override void ShowContent(LiveEventTheme theme, List<EventReward> rewards, HashSet<string> claimable)
        {
            var parameters = Event.GetParams<MilestoneParams>();
            long count = Event.GetProgress<MilestoneProgress>()?.Count ?? 0;
            totalProgress.Show(rewards.Count(reward => LiveEvents.IsClaimed(Event, reward)), rewards.Count);
            steps.Show(Event, rewards, parameters.Steps.Select(step => step.Target).ToList(), count, parameters.Desc,
                claimable, theme, IsPlaying ? GetGoAction(parameters.Signal) : null);
        }

        /// <summary>Nơi người chơi tăng được tiến độ. Null nếu không có chỗ nào để đi.</summary>
        private static Action GetGoAction(string signal)
        {
            switch (signal)
            {
                case GameSignals.LevelStarted:
                case GameSignals.LevelWon:
                    return () => GameManager.Instance.PlayCurrentLevel();
                case GameSignals.CoinSpent:
                    return () => PopupManager.Show<PopupShop>();
                default:
                    return null;
            }
        }
    }
}
