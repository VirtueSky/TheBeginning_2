using Base.LiveEventSystem;
using Base.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    /// <summary>Nút của một event ở Home. Dùng chung cho mọi loại event.</summary>
    public class LiveEventHomeButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private GameObject badge;
        [SerializeField] private GameObject lockMark;

        private LiveEvent liveEvent;

        private void Awake()
        {
            button.onClick.AddListener(OnClick);
        }

        public void Setup(LiveEvent value, LiveEventTheme theme)
        {
            liveEvent = value;
            LiveEventTheme.Apply(icon, theme.HomeIcon);
            lockMark.SetActive(liveEvent.IsLocked);
            // Chưa tham gia thì cũng bật chấm đỏ để mời vào
            badge.SetActive(!liveEvent.IsLocked && (!liveEvent.IsJoined || LiveEvents.GetClaimable(liveEvent).Count > 0));
            UpdateLabel();
        }

        public void UpdateLabel()
        {
            label.text = liveEvent.IsLocked ? $"Lv.{liveEvent.UnlockLevel}"
                : liveEvent.State == LiveEventState.Claiming ? "Claim"
                : LiveEventTimeText.Format(liveEvent.EndUtc - LiveEvents.UtcNow);
        }

        private void OnClick()
        {
            if (liveEvent.IsLocked) NotificationInGame.Show($"Unlocks at level {liveEvent.UnlockLevel}");
            else LiveEventInstaller.OpenPopup(liveEvent);
        }
    }
}
