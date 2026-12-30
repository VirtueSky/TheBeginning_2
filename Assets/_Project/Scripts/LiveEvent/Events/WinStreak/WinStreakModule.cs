using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Base.LiveEventSystem
{
    public class WinStreakParams
    {
        /// <summary>Thua là về 0.</summary>
        public const string LoseReset = "reset";

        /// <summary>Thua thì lùi về mốc gần nhất đã qua.</summary>
        public const string LoseCheckpoint = "checkpoint";

        /// <summary>Mô tả một mốc, {target} được thay bằng số màn cần thắng.</summary>
        [JsonProperty("desc")] public string Desc = "";

        /// <summary><see cref="LoseReset"/> hoặc <see cref="LoseCheckpoint"/>.</summary>
        [JsonProperty("onLose")] public string OnLose = LoseReset;

        /// <summary>Các mốc, wins tăng dần. Đạt mốc cuối là hoàn thành event.</summary>
        [JsonProperty("steps")] public List<WinStreakStep> Steps = new List<WinStreakStep>();
    }

    public class WinStreakStep
    {
        [JsonProperty("wins")] public long Wins;
        [JsonProperty("rewards")] public List<RewardItem> Rewards;
    }

    public class WinStreakProgress
    {
        /// <summary>Số màn đang thắng liên tiếp.</summary>
        [JsonProperty("streak")] public long Streak;

        /// <summary>Chuỗi dài nhất từng đạt. Phần thưởng tính theo số này, nên thua không làm mất thưởng đã đạt.</summary>
        [JsonProperty("best")] public long Best;
    }

    /// <summary>Thắng liên tiếp để qua từng mốc. Thua hoặc bỏ màn thì mất chuỗi.</summary>
    public class WinStreakModule : LiveEventModule<WinStreakParams, WinStreakProgress>
    {
        public const string TypeId = "win_streak";
        public override string Type => TypeId;

        /// <param name="index">Thứ tự mốc trong steps, từ 0</param>
        public static string RewardId(int index) => $"step_{index + 1}";

        /// <summary>Đã qua mốc cuối, chuỗi không tăng giảm nữa.</summary>
        public static bool IsCompleted(WinStreakParams parameters, WinStreakProgress progress) =>
            progress.Best >= parameters.Steps[parameters.Steps.Count - 1].Wins;

        /// <summary>Chuỗi còn lại nếu thua ngay bây giờ.</summary>
        public static long StreakAfterLose(WinStreakParams parameters, long streak) =>
            parameters.OnLose == WinStreakParams.LoseCheckpoint
                ? parameters.Steps.Where(step => step.Wins <= streak).Select(step => step.Wins).DefaultIfEmpty(0).Max()
                : 0;

        protected override void Validate(WinStreakParams parameters, List<string> errors)
        {
            if (parameters.OnLose != WinStreakParams.LoseReset && parameters.OnLose != WinStreakParams.LoseCheckpoint)
                errors.Add($"onLose phải là '{WinStreakParams.LoseReset}' hoặc '{WinStreakParams.LoseCheckpoint}'");
            if (parameters.Steps == null || parameters.Steps.Count == 0)
            {
                errors.Add("win_streak cần ít nhất một mốc");
                return;
            }

            long previous = 0;
            foreach (WinStreakStep step in parameters.Steps)
            {
                if (step.Wins <= previous) errors.Add($"wins {step.Wins} phải lớn hơn {previous}");
                previous = step.Wins;
            }
        }

        public override IEnumerable<EventReward> GetRewards(WinStreakParams parameters)
        {
            for (int i = 0; i < parameters.Steps.Count; i++) yield return new EventReward(RewardId(i), parameters.Steps[i].Rewards);
        }

        protected override bool IsEarned(EventContext<WinStreakParams, WinStreakProgress> context, EventReward reward)
        {
            List<WinStreakStep> steps = context.Params.Steps;
            for (int i = 0; i < steps.Count; i++)
            {
                if (RewardId(i) == reward.Id) return context.Progress.Best >= steps[i].Wins;
            }

            return false;
        }

        protected override void OnSignal(EventContext<WinStreakParams, WinStreakProgress> context, GameSignal signal)
        {
            WinStreakProgress progress = context.Progress;
            if (IsCompleted(context.Params, progress)) return;
            switch (signal.Id)
            {
                case GameSignals.LevelWon:
                    progress.Streak++;
                    progress.Best = Math.Max(progress.Best, progress.Streak);
                    break;
                case GameSignals.LevelLost:
                case GameSignals.LevelAbandoned:
                    progress.Streak = StreakAfterLose(context.Params, progress.Streak);
                    break;
            }
        }
    }
}
