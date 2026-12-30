using Base.AchievementSystem;
using UnityEngine;
using VirtueSky.RemoteConfigGenerated;

namespace Base.UI
{
    /// <summary>
    /// Bật chấm đỏ khi có mốc chờ nhận, ẩn cả nút khi Remote Config tắt tính năng.
    /// Gắn ở object cha của nút, để vẫn nghe được event khi nút đang ẩn.
    /// </summary>
    public class AchievementHomeButton : MonoBehaviour
    {
        [SerializeField] private GameObject button;
        [SerializeField] private GameObject badge;

        private void OnEnable()
        {
            Achievements.OnCompleted += OnAchievementChanged;
            Achievements.OnClaimed += OnAchievementChanged;
            Achievements.OnReloaded += Refresh;
            RemoteConfig.OnLoaded += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Achievements.OnCompleted -= OnAchievementChanged;
            Achievements.OnClaimed -= OnAchievementChanged;
            Achievements.OnReloaded -= Refresh;
            RemoteConfig.OnLoaded -= Refresh;
        }

        private void OnAchievementChanged(Achievement achievement) => Refresh();

        private void Refresh()
        {
            button.SetActive(RemoteData.AchievementEnable);
            badge.SetActive(Achievements.ClaimableCount > 0);
        }
    }
}
