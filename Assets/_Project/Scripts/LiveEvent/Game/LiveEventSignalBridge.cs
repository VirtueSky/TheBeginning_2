using Base.Game;
using Base.Global.Currency;
using Base.Levels;
using VirtueSky.DataStorage;

namespace Base.LiveEventSystem
{
    /// <summary>
    /// Nơi duy nhất đổi event của game thành tín hiệu. Game có tín hiệu riêng thì đăng ký thêm trong Subscribe,
    /// hoặc gọi thẳng <see cref="LiveEvents.Signal"/> từ gameplay.
    /// </summary>
    public static class LiveEventSignalBridge
    {
        public static void Subscribe()
        {
            Unsubscribe();
            GameManager.OnStartLevel += OnStartLevel;
            GameManager.OnWinLevel += OnWinLevel;
            GameManager.OnLoseLevel += OnLoseLevel;
            GameManager.OnChangeStateGame += OnChangeState;
            CoinSystem.OnCurrencySubtracted += OnCoinSpent;
        }

        public static void Unsubscribe()
        {
            GameManager.OnStartLevel -= OnStartLevel;
            GameManager.OnWinLevel -= OnWinLevel;
            GameManager.OnLoseLevel -= OnLoseLevel;
            GameManager.OnChangeStateGame -= OnChangeState;
            CoinSystem.OnCurrencySubtracted -= OnCoinSpent;
        }

        private static void OnStartLevel(Level level)
        {
            // Chơi lại giữa chừng: màn trước chưa có kết quả
            AbandonIfInLevel();
            IsInLevel = true;
            LiveEvents.Signal(GameSignals.LevelStarted);
        }

        private static void OnWinLevel(Level level)
        {
            IsInLevel = false;
            LiveEvents.Signal(GameSignals.LevelWon);
        }

        private static void OnLoseLevel(Level level)
        {
            IsInLevel = false;
            LiveEvents.Signal(GameSignals.LevelLost);
        }

        // Về Home giữa chừng. Tắt app giữa chừng cũng vào đây ở lần mở game sau, vì cờ được lưu
        private static void OnChangeState(GameState state)
        {
            if (state == GameState.Lobby) AbandonIfInLevel();
        }

        private static void OnCoinSpent(int amount) => LiveEvents.Signal(GameSignals.CoinSpent, amount);

        private static void AbandonIfInLevel()
        {
            if (!IsInLevel) return;
            IsInLevel = false;
            LiveEvents.Signal(GameSignals.LevelAbandoned);
        }

        private static bool IsInLevel
        {
            get => GameData.Get(Constant.LIVE_EVENT_IN_LEVEL, false);
            set => GameData.Set(Constant.LIVE_EVENT_IN_LEVEL, value);
        }
    }
}
