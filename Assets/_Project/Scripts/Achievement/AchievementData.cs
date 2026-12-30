using System.Collections.Generic;
using UnityEngine;

namespace Base.AchievementSystem
{
    /// <summary>
    /// Con số game đếm. Tên trùng cột stat trong CSV và là key lưu dữ liệu, nên không đổi tên sau khi phát hành.
    /// </summary>
    public enum StatType
    {
        LevelWin,
        LevelReached,
        WinStreak,
        LoginDay,
        DailyRewardClaim,
        SkinUnlock,
        CoinSpent,
    }

    /// <summary>Loại thưởng. Mỗi loại cần một <see cref="IRewardGiver"/>.</summary>
    public enum RewardType
    {
        Coin,
        Skin,
    }

    public enum AchievementState
    {
        InProgress,
        Claimable,
        Claimed,
    }

    /// <summary>Một mốc, là một dòng trong achievements.csv.</summary>
    public class Achievement
    {
        public string Id;
        public string Group;
        public int Tier;
        public StatType Stat;
        public long Target;
        public RewardType RewardType;

        /// <summary>Số lượng, hoặc id skin khi RewardType là Skin.</summary>
        public string Reward;

        public string Title;
        public string Desc;

        public string Description => Desc.Replace("{target}", Target.ToString("N0"));
    }

    /// <summary>Các mốc cùng group, hiện thành một dòng trên UI.</summary>
    public class AchievementGroup
    {
        public string Id;

        /// <summary>Ảnh ic_[group].png. Null nếu group đến từ Remote Config mà build chưa có ảnh.</summary>
        public Sprite Icon;

        /// <summary>Xếp theo tier tăng dần, luôn có ít nhất một mốc.</summary>
        public List<Achievement> Tiers = new List<Achievement>();

        /// <summary>Mốc đầu tiên chưa nhận. Null nếu đã nhận hết.</summary>
        public Achievement Current => Tiers.Find(a => Achievements.GetState(a) != AchievementState.Claimed);
    }
}
