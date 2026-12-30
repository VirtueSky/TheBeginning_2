using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using VirtueSky.DataStorage;
using VirtueSky.RemoteConfigGenerated;
using Debug = UnityEngine.Debug;

namespace Base.AchievementSystem
{
    /// <summary>
    /// API của thành tựu, gọi được ở bất cứ đâu sau khi scene Service khởi tạo.
    /// Tiến độ lưu theo stat, không lưu theo mốc, nên đổi CSV không làm mất tiến độ.
    /// Thiết kế: Docs/Achievement_Design.md
    /// </summary>
    public static class Achievements
    {
        /// <summary>Một stat vừa đổi, kèm giá trị mới.</summary>
        public static event Action<StatType, long> OnStatChanged;

        /// <summary>Vừa đạt mốc, bắn một lần cho mỗi mốc. Không bắn cho mốc đã đạt sẵn khi mở game.</summary>
        public static event Action<Achievement> OnCompleted;

        /// <summary>Vừa nhận thưởng.</summary>
        public static event Action<Achievement> OnClaimed;

        /// <summary>Danh sách mốc vừa được thay (Remote Config). UI đang mở cần lấy lại <see cref="GetGroups"/>.</summary>
        public static event Action OnReloaded;

        private static readonly Dictionary<RewardType, IRewardGiver> Rewards = new Dictionary<RewardType, IRewardGiver>();
        private static AchievementConfig config;
        private static List<AchievementGroup> groups = new List<AchievementGroup>();

        private static IEnumerable<Achievement> All => groups.SelectMany(group => group.Tiers);

        /// <summary>Gọi sau Shop.Init, vì thưởng skin cần danh sách món của shop.</summary>
        public static void Init(AchievementConfig achievementConfig)
        {
            config = achievementConfig;

            // Thêm loại thưởng mới: đăng ký tại đây
            Rewards.Clear();
            Rewards[RewardType.Coin] = new CoinReward();
            Rewards[RewardType.Skin] = new SkinReward(config.OwnedSkinCoin);

            // Tracker đồng bộ stat khi chưa có mốc nào, nên người chơi cũ không bị báo hoàn thành dồn dập
            groups = new List<AchievementGroup>();
            AchievementTrackers.Init();
            Load(config.Csv, "achievements.csv");

            // Remote Config có thể load xong trước khi scene Service khởi tạo
            RemoteConfig.OnLoaded -= LoadRemote;
            if (RemoteConfig.IsLoaded) LoadRemote();
            else RemoteConfig.OnLoaded += LoadRemote;
        }

        #region Ghi tiến độ

        /// <summary>Stat cộng dồn: số màn thắng, coin đã tiêu...</summary>
        public static void Add(StatType stat, long amount = 1)
        {
            if (amount > 0) SetStat(stat, GetStat(stat) + amount);
        }

        /// <summary>Stat kỷ lục: chỉ đổi khi value lớn hơn giá trị hiện tại.</summary>
        public static void SetMax(StatType stat, long value)
        {
            if (value > GetStat(stat)) SetStat(stat, value);
        }

        #endregion

        #region Lấy dữ liệu

        public static long GetStat(StatType stat) => GameData.Get(StatKey(stat), 0L);

        public static AchievementState GetState(Achievement achievement)
        {
            if (GameData.Get(ClaimedKey(achievement), false)) return AchievementState.Claimed;
            return GetStat(achievement.Stat) >= achievement.Target ? AchievementState.Claimable : AchievementState.InProgress;
        }

        /// <summary>Chờ nhận lên đầu, rồi đang làm, rồi đã xong. Trong mỗi nhóm giữ thứ tự của CSV.</summary>
        public static List<AchievementGroup> GetGroups() => groups.OrderBy(SortOrder).ToList();

        /// <summary>Null nếu không có group này.</summary>
        public static AchievementGroup GetGroup(string id) => groups.Find(group => group.Id == id);

        /// <summary>Số mốc chờ nhận, dùng cho chấm đỏ.</summary>
        public static int ClaimableCount => All.Count(a => GetState(a) == AchievementState.Claimable);

        #endregion

        #region Nhận thưởng

        /// <summary>Trao thưởng và lưu. False nếu mốc chưa đạt, đã nhận hoặc không còn trong danh sách.</summary>
        public static bool Claim(Achievement achievement, Vector3 from = default)
        {
            if (!All.Contains(achievement) || GetState(achievement) != AchievementState.Claimable) return false;

            // Đánh dấu trước: AddCoin / Unlock tự lưu file, nên dấu đã nhận và phần thưởng nằm trong cùng một lần lưu
            GameData.Set(ClaimedKey(achievement), true);
            Rewards[achievement.RewardType].Give(achievement, from);
            GameData.Save();
            Log($"Nhận '{achievement.Id}': {achievement.RewardType} {achievement.Reward}");
            OnClaimed?.Invoke(achievement);
            return true;
        }

        /// <summary>
        /// Nhận mọi mốc đang chờ, trả về số mốc đã nhận.
        /// Mốc phát sinh trong lúc nhận (vd skin thưởng làm đạt mốc sở hữu skin) để người chơi nhận sau.
        /// </summary>
        public static int ClaimAll(Vector3 from = default)
        {
            List<Achievement> claimable = All.Where(a => GetState(a) == AchievementState.Claimable).ToList();
            return claimable.Count(a => Claim(a, from));
        }

        #endregion

        #region Nội bộ

        private static void SetStat(StatType stat, long value)
        {
            GameData.Set(StatKey(stat), value);
            OnStatChanged?.Invoke(stat, value);

            foreach (Achievement achievement in All.Where(a => a.Stat == stat).ToList())
            {
                if (GetState(achievement) != AchievementState.Claimable) continue;
                if (GameData.Get(NotifiedKey(achievement), false)) continue;
                GameData.Set(NotifiedKey(achievement), true);
                Log($"Đạt mốc '{achievement.Id}' ({stat} = {value})");
                OnCompleted?.Invoke(achievement);
            }
        }

        private static void LoadRemote()
        {
            RemoteConfig.OnLoaded -= LoadRemote;
            if (!string.IsNullOrWhiteSpace(RemoteData.AchievementCsv)) Load(RemoteData.AchievementCsv, "achievement_csv (remote)");
        }

        /// <summary>Thay danh sách mốc. Không có dòng nào hợp lệ thì giữ danh sách đang dùng.</summary>
        private static void Load(string csv, string source)
        {
            Log($"Đọc {source}");
            var errors = new List<string>();
            List<Achievement> rows = AchievementCsvParser.Parse(csv, errors);
            rows.RemoveAll(a =>
            {
                bool invalid = !Rewards.TryGetValue(a.RewardType, out IRewardGiver giver) || !giver.CanGive(a);
                if (invalid) errors.Add($"'{a.Id}' có phần thưởng không hợp lệ: {a.RewardType} '{a.Reward}'");
                return invalid;
            });
            List<AchievementGroup> loaded = AchievementCsvParser.BuildGroups(rows, errors);

            foreach (string error in errors) Debug.LogError($"[Achievement] {source} - {error}");
            if (loaded.Count == 0)
            {
                Debug.LogError($"[Achievement] {source} không có mốc nào hợp lệ, giữ danh sách cũ");
                return;
            }

            groups = loaded;
            foreach (AchievementGroup group in groups) group.Icon = config.GetIcon(group.Id);

            // Mốc đã đạt sẵn thì không báo nữa. Mốc bị tăng target thì được báo lại khi đạt
            foreach (Achievement achievement in All)
            {
                if (GetState(achievement) == AchievementState.InProgress) GameData.DeleteKey(NotifiedKey(achievement));
                else GameData.Set(NotifiedKey(achievement), true);
            }

            Log($"{source}: {groups.Count} group, {All.Count()} mốc, {ClaimableCount} chờ nhận");
            OnReloaded?.Invoke();
        }

        private static int SortOrder(AchievementGroup group)
        {
            Achievement current = group.Current;
            if (current == null) return 2;
            return GetState(current) == AchievementState.Claimable ? 0 : 1;
        }

        /// <summary>Chỉ log trong Editor và Development Build, bản release tự bỏ.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private static void Log(string message)
        {
#if UNITY_EDITOR
            // Cùng lý do với Shop.Log: AssetFinder của Sunflower2 có thể tắt log trong Editor
            Debug.unityLogger.logEnabled = true;
#endif
            Debug.Log($"[Achievement] {message}");
        }

        private static string StatKey(StatType stat) => $"{Constant.ACHIEVEMENT_STAT}_{stat}";
        private static string ClaimedKey(Achievement achievement) => $"{Constant.ACHIEVEMENT_CLAIMED}_{achievement.Id}";
        private static string NotifiedKey(Achievement achievement) => $"{Constant.ACHIEVEMENT_NOTIFIED}_{achievement.Id}";

        #endregion
    }
}
