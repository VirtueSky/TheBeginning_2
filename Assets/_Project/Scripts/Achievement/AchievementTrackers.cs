using System;
using Base.Data;
using Base.Game;
using Base.Global.Currency;
using Base.Levels;
using Base.ShopSystem;
using VirtueSky.DataStorage;
using VirtueSky.Pattern;

namespace Base.AchievementSystem
{
    /// <summary>
    /// Nơi duy nhất nối event của game vào stat. Thêm stat mới: đăng ký event trong Subscribe rồi gọi Add hoặc SetMax.
    /// </summary>
    public static class AchievementTrackers
    {
        public static void Init()
        {
            Subscribe();
            ImportOldProgress();
            SyncLevel();
            SyncDailyReward();
            SyncSkin();
            CountLoginDay();
        }

        // Luôn gỡ trước khi đăng ký, nên Init chạy lại cũng không bị đếm hai lần
        private static void Subscribe()
        {
            GameManager.OnStartLevel -= OnStartLevel;
            GameManager.OnStartLevel += OnStartLevel;
            GameManager.OnWinLevel -= OnWinLevel;
            GameManager.OnWinLevel += OnWinLevel;
            GameManager.OnLoseLevel -= OnLoseLevel;
            GameManager.OnLoseLevel += OnLoseLevel;
            CoinSystem.OnCurrencySubtracted -= OnCoinSpent;
            CoinSystem.OnCurrencySubtracted += OnCoinSpent;
            Shop.OnUnlocked -= OnSkinUnlocked;
            Shop.OnUnlocked += OnSkinUnlocked;
            EventName.CurrentLevelChanged.RemoveListener(SyncLevel);
            EventName.CurrentLevelChanged.AddListener(SyncLevel);
            EventName.ClaimDailyReward.RemoveListener(SyncDailyReward);
            EventName.ClaimDailyReward.AddListener(SyncDailyReward);
        }

        #region Level

        private static void OnStartLevel(Level level)
        {
            // Cờ còn bật nghĩa là màn trước bị bỏ dở (về Home, chơi lại, tắt app): mất chuỗi thắng
            if (IsInLevel) CurrentStreak = 0;
            IsInLevel = true;

            // App có thể nằm trong bộ nhớ nhiều ngày mà không khởi động lại
            CountLoginDay();
        }

        private static void OnWinLevel(Level level)
        {
            IsInLevel = false;
            CurrentStreak++;
            Achievements.Add(StatType.LevelWin);
            Achievements.SetMax(StatType.WinStreak, CurrentStreak);
        }

        private static void OnLoseLevel(Level level)
        {
            IsInLevel = false;
            CurrentStreak = 0;
        }

        private static void SyncLevel() => Achievements.SetMax(StatType.LevelReached, UserData.CurrentLevel);

        private static int CurrentStreak
        {
            get => GameData.Get(Constant.ACHIEVEMENT_STREAK, 0);
            set => GameData.Set(Constant.ACHIEVEMENT_STREAK, value);
        }

        private static bool IsInLevel
        {
            get => GameData.Get(Constant.ACHIEVEMENT_IN_LEVEL, false);
            set => GameData.Set(Constant.ACHIEVEMENT_IN_LEVEL, value);
        }

        #endregion

        #region Tính năng khác

        private static void OnCoinSpent(int amount) => Achievements.Add(StatType.CoinSpent, amount);

        private static void OnSkinUnlocked(ShopItem item) => SyncSkin();

        private static void SyncSkin() => Achievements.SetMax(StatType.SkinUnlock, Shop.UnlockedCount);

        private static void SyncDailyReward() => Achievements.SetMax(StatType.DailyRewardClaim, UserData.TotalClaimDailyReward);

        /// <summary>Mỗi ngày có chơi chỉ tính một lần.</summary>
        private static void CountLoginDay()
        {
            DateTime now = DateTime.Now;
            int today = now.Year * 10000 + now.Month * 100 + now.Day;
            if (GameData.Get(Constant.ACHIEVEMENT_LAST_LOGIN, 0) == today) return;
            GameData.Set(Constant.ACHIEVEMENT_LAST_LOGIN, today);
            Achievements.Add(StatType.LoginDay);
        }

        #endregion

        /// <summary>
        /// Người chơi có từ trước feature này: số màn thắng không được lưu, ước lượng theo level hiện tại.
        /// Chỉ chạy một lần, nếu không các màn bỏ qua (skip) sẽ bị tính là thắng ở lần mở game sau.
        /// </summary>
        private static void ImportOldProgress()
        {
            if (GameData.Get(Constant.ACHIEVEMENT_IMPORTED, false)) return;
            GameData.Set(Constant.ACHIEVEMENT_IMPORTED, true);
            Achievements.SetMax(StatType.LevelWin, UserData.CurrentLevel - 1);
        }
    }
}
