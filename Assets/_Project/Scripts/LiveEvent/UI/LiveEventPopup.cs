using System.Collections.Generic;
using System.Linq;
using Base.LiveEventSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>
    /// Phần chung của mọi popup event: tên, ảnh theme, đồng hồ, Join, Claim All và tự cập nhật.
    /// Popup của loại event mới kế thừa lớp này và chỉ viết <see cref="ShowContent"/>.
    /// </summary>
    public abstract class LiveEventPopup : UIPopup
    {
        [SerializeField] private LiveEventConfig config;
        [SerializeField] private Image themeBackground;
        [SerializeField] private Image themeTitle;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Button claimAllButton;

        [Tooltip("Chỉ hiện với event join = manual")] [SerializeField]
        private Button joinButton;

        [SerializeField] private Button closeButton;

        private float nextTick;

        protected LiveEvent Event { get; private set; }

        /// <summary>Đang chơi được: đã tham gia và chưa hết giờ.</summary>
        protected bool IsPlaying => Event.IsJoined && Event.State == LiveEventState.Active;

        protected virtual void Awake()
        {
            closeButton.onClick.AddListener(Hide);
            claimAllButton.onClick.AddListener(() => LiveEvents.ClaimAll(Event, claimAllButton.transform.position));
            joinButton.onClick.AddListener(() => LiveEvents.Join(Event));
        }

        /// <summary>Gọi ngay trước khi Show.</summary>
        public void Setup(LiveEvent liveEvent) => Event = liveEvent;

        /// <summary>Hiện phần riêng của loại event. Được gọi lại mỗi khi có gì thay đổi.</summary>
        /// <param name="theme">Bộ ảnh của event</param>
        /// <param name="rewards">Mọi phần thưởng của event</param>
        /// <param name="claimable">Id các phần thưởng đang chờ nhận</param>
        protected abstract void ShowContent(LiveEventTheme theme, List<EventReward> rewards, HashSet<string> claimable);

        protected virtual void OnEnable()
        {
            LiveEvents.OnChanged += OnListChanged;
            LiveEvents.OnProgress += OnEventChanged;
            LiveEvents.OnClaimed += OnClaimed;
        }

        protected virtual void OnDisable()
        {
            LiveEvents.OnChanged -= OnListChanged;
            LiveEvents.OnProgress -= OnEventChanged;
            LiveEvents.OnClaimed -= OnClaimed;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 1;
            statusText.text = LiveEventTimeText.Status(Event);
        }

        protected override void OnBeforeShow()
        {
            base.OnBeforeShow();
            Refresh();
        }

        private void OnListChanged()
        {
            if (!LiveEvents.IsReady)
            {
                Hide();
                return;
            }

            // Nạp lại config có thể tạo object mới cho cùng một lần chạy
            Event = LiveEvents.Events.FirstOrDefault(e => e.InstanceId == Event.InstanceId) ?? Event;
            Refresh();
        }

        private void OnEventChanged(LiveEvent changed)
        {
            if (changed == Event) Refresh();
        }

        private void OnClaimed(LiveEvent changed, EventReward reward) => OnEventChanged(changed);

        private void Refresh()
        {
            LiveEventTheme theme = config.GetTheme(Event.Theme);
            LiveEventTheme.Apply(themeBackground, theme.PopupBackground);
            LiveEventTheme.Apply(themeTitle, theme.PopupTitle);
            titleText.text = Event.Title;
            statusText.text = LiveEventTimeText.Status(Event);

            var claimable = new HashSet<string>(LiveEvents.GetClaimable(Event).Select(reward => reward.Id));
            claimAllButton.gameObject.SetActive(claimable.Count >= 2);
            joinButton.gameObject.SetActive(!Event.IsJoined && Event.State == LiveEventState.Active);
            ShowContent(theme, LiveEvents.GetRewards(Event), claimable);
        }
    }
}
