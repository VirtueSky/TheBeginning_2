using System.Collections.Generic;
using System.Linq;
using Base.Game;
using Base.LiveEventSystem;
using TMPro;
using UnityEngine;

namespace Base.UI
{
    /// <summary>Popup của event loại win_streak: chuỗi thắng hiện tại, các mốc và lời nhắc sẽ mất gì khi thua.</summary>
    public class PopupWinStreakEvent : LiveEventPopup
    {
        [Tooltip("Chuỗi hiện tại trên mốc cuối")] [SerializeField]
        private AchievementProgressBar streakProgress;

        [SerializeField] private LiveEventStepList steps;
        [SerializeField] private TextMeshProUGUI hintText;

        protected override void ShowContent(LiveEventTheme theme, List<EventReward> rewards, HashSet<string> claimable)
        {
            var parameters = Event.GetParams<WinStreakParams>();
            WinStreakProgress progress = Event.GetProgress<WinStreakProgress>() ?? new WinStreakProgress();
            bool completed = WinStreakModule.IsCompleted(parameters, progress);

            streakProgress.Show(progress.Streak, parameters.Steps.Last().Wins);
            hintText.text = GetHint(parameters, progress, completed);
            steps.Show(Event, rewards, parameters.Steps.Select(step => step.Wins).ToList(), progress.Streak, parameters.Desc,
                claimable, theme, IsPlaying && !completed ? () => GameManager.Instance.PlayCurrentLevel() : null);
        }

        private string GetHint(WinStreakParams parameters, WinStreakProgress progress, bool completed)
        {
            if (completed) return "Streak completed!";
            if (Event.State != LiveEventState.Active) return "Time is up. Claim your rewards!";
            if (progress.Streak == 0) return "Win levels in a row. Don't lose or quit!";
            long left = WinStreakModule.StreakAfterLose(parameters, progress.Streak);
            return left == progress.Streak ? "Checkpoint reached. Your streak is safe!" : $"Lose or quit and your streak drops to {left}!";
        }
    }
}
