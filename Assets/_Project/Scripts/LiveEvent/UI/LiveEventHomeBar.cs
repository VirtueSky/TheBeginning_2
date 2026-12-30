using System.Collections.Generic;
using System.Linq;
using Base.LiveEventSystem;
using UnityEngine;
using VirtueSky.DataStorage;
using VirtueSky.Pattern;

namespace Base.UI
{
    /// <summary>
    /// Cột nút event ở Home, tự sinh theo danh sách event đang chạy.
    /// Mỗi lần về Home tự mở tối đa một popup: event mới, hoặc event vừa hết giờ còn thưởng.
    /// </summary>
    public class LiveEventHomeBar : MonoBehaviour
    {
        [SerializeField] private LiveEventConfig config;
        [SerializeField] private LiveEventHomeButton buttonPrefab;

        [Tooltip("Số nút tối đa cho vừa màn hình, event ưu tiên thấp bị ẩn")] [SerializeField]
        private int maxButtons = 3;

        private readonly List<LiveEventHomeButton> buttons = new List<LiveEventHomeButton>();
        private float nextTick;

        // Event sắp mở chưa cần hiện ở Home
        private static IEnumerable<LiveEvent> Running => LiveEvents.Events.Where(e => e.State != LiveEventState.Upcoming);

        private void OnEnable()
        {
            LiveEvents.OnChanged += Refresh;
            LiveEvents.OnProgress += OnEventChanged;
            LiveEvents.OnClaimed += OnClaimed;
            EventName.PopupHomeShowed.AddListener(OpenNext);
            Refresh();
        }

        private void OnDisable()
        {
            LiveEvents.OnChanged -= Refresh;
            LiveEvents.OnProgress -= OnEventChanged;
            LiveEvents.OnClaimed -= OnClaimed;
            EventName.PopupHomeShowed.RemoveListener(OpenNext);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 1;
            foreach (LiveEventHomeButton button in buttons.Where(b => b.gameObject.activeSelf)) button.UpdateLabel();
        }

        private void OnEventChanged(LiveEvent liveEvent) => Refresh();
        private void OnClaimed(LiveEvent liveEvent, EventReward reward) => Refresh();

        private void Refresh()
        {
            List<LiveEvent> events = Running.Take(maxButtons).ToList();
            while (buttons.Count < events.Count) buttons.Add(Instantiate(buttonPrefab, transform));
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].gameObject.SetActive(i < events.Count);
                if (i < events.Count) buttons[i].Setup(events[i], config.GetTheme(events[i].Theme));
            }
        }

        private void OpenNext()
        {
            foreach (LiveEvent liveEvent in Running)
            {
                if (liveEvent.IsLocked) continue;
                // Nhớ theo event chứ không theo lần chạy, nên dữ liệu lưu không phình ra theo thời gian
                string key = $"{Constant.LIVE_EVENT_SEEN}_{liveEvent.Id}";
                string seen = $"{liveEvent.InstanceId}:{liveEvent.State}";
                if (GameData.Get(key, "") == seen) continue;
                GameData.Set(key, seen);
                LiveEventInstaller.OpenPopup(liveEvent);
                return;
            }
        }
    }
}
