using System.Collections.Generic;
using Base.AchievementSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VirtueSky.Core;
using VirtueSky.RemoteConfigGenerated;
using VirtueSky.Tweening;

namespace Base.UI
{
    /// <summary>
    /// Báo vừa đạt mốc, không chặn thao tác. Nhiều mốc cùng lúc thì hiện lần lượt.
    /// Nằm trong scene Service nên hiện được ở mọi màn hình.
    /// </summary>
    public class AchievementToast : MonoBehaviour
    {
        [SerializeField] private RectTransform container;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descText;
        [SerializeField] private float posYShow = -275;
        [SerializeField] private float posYHide = 150;
        [SerializeField] private float timeMove = .4f;
        [SerializeField] private float timeStay = 1.6f;

        private readonly Queue<Achievement> queue = new Queue<Achievement>();
        private bool isShowing;

        private void Awake()
        {
            container.gameObject.SetActive(false);
            Achievements.OnCompleted += Enqueue;
        }

        private void OnDestroy()
        {
            Achievements.OnCompleted -= Enqueue;
        }

        private void Enqueue(Achievement achievement)
        {
            if (!RemoteData.AchievementEnable) return;
            queue.Enqueue(achievement);
            if (!isShowing) ShowNext();
        }

        private void ShowNext()
        {
            isShowing = queue.Count > 0;
            container.gameObject.SetActive(isShowing);
            if (!isShowing) return;

            Achievement achievement = queue.Dequeue();
            titleText.text = achievement.Title;
            descText.text = achievement.Description;
            icon.sprite = Achievements.GetGroup(achievement.Group)?.Icon;
            icon.enabled = icon.sprite != null;
            icon.SetNativeSize();

            Tween.Create(posYHide, posYShow, timeMove).WithEase(Ease.OutBack)
                .WithOnComplete(() => App.Delay(timeStay, HideCurrent)).BindToAnchoredPositionY(container);
        }

        private void HideCurrent()
        {
            if (this == null) return;
            Tween.Create(posYShow, posYHide, timeMove).WithEase(Ease.InBack)
                .WithOnComplete(ShowNext).BindToAnchoredPositionY(container);
        }
    }
}
