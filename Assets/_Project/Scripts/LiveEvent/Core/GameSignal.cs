namespace Base.LiveEventSystem
{
    /// <summary>Một việc vừa xảy ra trong game. Game chỉ phát, module tự chọn tín hiệu mình quan tâm.</summary>
    public readonly struct GameSignal
    {
        public readonly string Id;
        public readonly long Amount;

        /// <summary>Chi tiết thêm, vd loại vật phẩm vừa thu thập. Có thể null.</summary>
        public readonly string Arg;

        public GameSignal(string id, long amount = 1, string arg = null)
        {
            Id = id;
            Amount = amount;
            Arg = arg;
        }
    }

    /// <summary>
    /// Tín hiệu có sẵn ở mọi game. Game cần tín hiệu riêng thì khai báo const ở phía game, không sửa file này.
    /// </summary>
    public static class GameSignals
    {
        public const string LevelStarted = "level_started";
        public const string LevelWon = "level_won";
        public const string LevelLost = "level_lost";

        /// <summary>Bỏ màn giữa chừng: về Home, chơi lại, tắt app.</summary>
        public const string LevelAbandoned = "level_abandoned";

        public const string CoinSpent = "coin_spent";
    }
}
