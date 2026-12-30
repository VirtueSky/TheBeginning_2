using System.Collections.Generic;
using Newtonsoft.Json;

namespace Base.LiveEventSystem
{
    public class MilestoneParams
    {
        /// <summary>Tín hiệu được đếm, vd level_won. Xem <see cref="GameSignals"/>.</summary>
        [JsonProperty("signal")] public string Signal;

        /// <summary>Chỉ đếm tín hiệu có Arg này. Bỏ trống là đếm hết.</summary>
        [JsonProperty("arg")] public string Arg;

        /// <summary>Mô tả một mốc, {target} được thay bằng số cần đạt.</summary>
        [JsonProperty("desc")] public string Desc = "";

        /// <summary>Các mốc, target tăng dần.</summary>
        [JsonProperty("steps")] public List<MilestoneStep> Steps = new List<MilestoneStep>();
    }

    public class MilestoneStep
    {
        [JsonProperty("target")] public long Target;
        [JsonProperty("rewards")] public List<RewardItem> Rewards;
    }

    public class MilestoneProgress
    {
        [JsonProperty("count")] public long Count;
    }

    /// <summary>Cộng dồn một tín hiệu, đạt từng mốc thì nhận thưởng. Tiến độ không bao giờ giảm.</summary>
    public class MilestoneModule : LiveEventModule<MilestoneParams, MilestoneProgress>
    {
        public const string TypeId = "milestone";
        public override string Type => TypeId;

        /// <param name="index">Thứ tự mốc trong steps, từ 0</param>
        public static string RewardId(int index) => $"step_{index + 1}";

        protected override void Validate(MilestoneParams parameters, List<string> errors)
        {
            if (string.IsNullOrEmpty(parameters.Signal)) errors.Add("milestone thiếu signal");
            if (parameters.Steps == null || parameters.Steps.Count == 0)
            {
                errors.Add("milestone cần ít nhất một mốc");
                return;
            }

            long previous = 0;
            foreach (MilestoneStep step in parameters.Steps)
            {
                if (step.Target <= previous) errors.Add($"target {step.Target} phải lớn hơn {previous}");
                previous = step.Target;
            }
        }

        public override IEnumerable<EventReward> GetRewards(MilestoneParams parameters)
        {
            for (int i = 0; i < parameters.Steps.Count; i++) yield return new EventReward(RewardId(i), parameters.Steps[i].Rewards);
        }

        protected override bool IsEarned(EventContext<MilestoneParams, MilestoneProgress> context, EventReward reward)
        {
            List<MilestoneStep> steps = context.Params.Steps;
            for (int i = 0; i < steps.Count; i++)
            {
                if (RewardId(i) == reward.Id) return context.Progress.Count >= steps[i].Target;
            }

            return false;
        }

        protected override void OnSignal(EventContext<MilestoneParams, MilestoneProgress> context, GameSignal signal)
        {
            if (signal.Id != context.Params.Signal) return;
            if (!string.IsNullOrEmpty(context.Params.Arg) && signal.Arg != context.Params.Arg) return;
            if (signal.Amount > 0) context.Progress.Count += signal.Amount;
        }
    }
}
