using Base.Game;
using Base.LiveEventSystem;
using UnityEngine;
using VirtueSky.Inspector;
using VirtueSky.RemoteConfigGenerated;

namespace Base.Services
{
    /// <summary>
    /// Bật live event và giữ cho nó chạy theo thời gian.
    /// Phải đứng sau ItemSkinShopInitialization, vì thưởng skin cần danh sách món của shop.
    /// </summary>
    [HideMonoScript]
    public class LiveEventInitialization : ServiceInitialization
    {
        private const float RefreshInterval = 1f;

        [SerializeField] private LiveEventConfig config;

        private static LiveEventInitialization instance;
        private float nextRefresh;

        public override void Initialization()
        {
            instance = this;
            LiveEvents.Shutdown();
            LiveEventTracking.Subscribe();

            // Đăng ký trước bridge: lần đầu vào Lobby phải nạp config xong rồi mới báo màn bị bỏ dở
            GameManager.OnChangeStateGame += OnChangeState;
            RemoteConfig.OnLoaded += Load;
            LiveEventSignalBridge.Subscribe();
        }

        /// <summary>Nạp lại từ đầu, dùng khi thử event.</summary>
        public static void Reload()
        {
            if (instance != null) instance.Load();
        }

        // Không nạp trong Initialization: thưởng quá hạn được trao ngay khi nạp, lúc đó CoinSystem có thể chưa Awake
        private void Start()
        {
            if (RemoteConfig.IsLoaded) Load();
        }

        private void OnDestroy()
        {
            GameManager.OnChangeStateGame -= OnChangeState;
            RemoteConfig.OnLoaded -= Load;
            LiveEventSignalBridge.Unsubscribe();
            LiveEventTracking.Unsubscribe();
            LiveEvents.Shutdown();
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextRefresh) Refresh();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) Refresh();
        }

        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + RefreshInterval;
            LiveEvents.Refresh();
        }

        // Không có Firebase hoặc mất mạng thì Remote Config có thể không bao giờ xong, nên vào Lobby là nạp luôn
        private void OnChangeState(GameState state)
        {
            if (state != GameState.Lobby) return;
            GameManager.OnChangeStateGame -= OnChangeState;
            if (!LiveEvents.IsReady) Load();
        }

        private void Load()
        {
            if (!RemoteData.LiveEventEnable)
            {
                LiveEvents.Shutdown();
                return;
            }

            if (!LiveEvents.IsReady) LiveEvents.Init(LiveEventInstaller.CreatePorts(config), LiveEventInstaller.CreateModules());

            // Remote hỏng thì dùng bản trong build
            string remote = RemoteData.LiveEventConfig;
            if (string.IsNullOrWhiteSpace(remote) || !LiveEvents.LoadConfig(remote)) LiveEvents.LoadConfig(config.Json);
        }
    }
}
