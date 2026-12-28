using System;
using System.Collections.Generic;
using Base.Game;
using UnityEngine;
using UnityEngine.UI;

namespace Base.UI
{
    public enum NavTab
    {
        Shop,
        Home,
        ComingSoon
    }

    /// <summary>
    /// Bottom bar of the lobby. Lives on its own canvas, above screens and below popups.
    /// It follows PopupManager.CurrentScreen, so it stays correct whoever opens a screen,
    /// and hides itself on screens that are not a tab (InGame, Win, Lose...).
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(GraphicRaycaster))]
    public class NavBar : MonoBehaviour
    {
        [Serializable]
        private class TabView
        {
            public NavTab tab;
            public Button button;
            public RectTransform icon;
            public Graphic label;
        }

        [SerializeField] private Canvas canvas;
        [SerializeField] private GameObject content;
        [SerializeField] private RectTransform selectedFrame;
        [SerializeField] private List<TabView> tabs = new List<TabView>();
        [SerializeField] private float iconYNormal = 95f;
        [SerializeField] private float iconYSelected = 165f;
        [SerializeField] private float iconScaleNormal = .85f;

        [Tooltip("Approximate time for the frame to reach the selected tab (0 = instant)")] [SerializeField]
        private float smoothTime = .1f;

        // Longest step per frame: a hitch while a screen is loading slows the slide instead of making it jump
        private const float MaxStep = 1f / 30f;

        private float targetX;
        private float velocityX;
        private bool isMoving;

        private void Awake()
        {
            canvas.overrideSorting = true;
            canvas.sortingOrder = PopupManager.NavBarOrder;
            foreach (var view in tabs)
            {
                var tab = view.tab;
                view.button.onClick.AddListener(() => OnClickTab(tab));
            }

            PopupManager.OnScreenChanged += Refresh;
            Refresh(null);
        }

        private void OnDestroy()
        {
            PopupManager.OnScreenChanged -= Refresh;
        }

        private static void OnClickTab(NavTab tab)
        {
            // A level may already be starting while its popup is still loading
            if (GameManager.Instance.GameState != GameState.Lobby) return;
            switch (tab)
            {
                case NavTab.Shop:
                    PopupManager.Show<PopupShop>();
                    break;
                case NavTab.Home:
                    PopupManager.Show<PopupHome>();
                    break;
                case NavTab.ComingSoon:
                    PopupManager.Show<PopupComingSoon>();
                    break;
            }
        }

        private static NavTab? GetTab(UIPopup screen)
        {
            switch (screen)
            {
                case PopupShop _: return NavTab.Shop;
                case PopupHome _: return NavTab.Home;
                case PopupComingSoon _: return NavTab.ComingSoon;
                default: return null;
            }
        }

        private void Refresh(UIPopup screen)
        {
            var current = GetTab(screen);
            bool wasVisible = content.activeSelf;
            content.SetActive(current.HasValue);
            if (!current.HasValue)
            {
                isMoving = false;
                return;
            }

            targetX = tabs.Find(view => view.tab == current.Value).icon.anchoredPosition.x;

            // Slide between tabs, but snap when the bar has just appeared
            if (wasVisible && smoothTime > 0)
            {
                isMoving = true;
                return;
            }

            isMoving = false;
            velocityX = 0;
            SetFrameX(targetX);
        }

        private void Update()
        {
            if (!isMoving) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            if (dt <= 0) return;

            // Velocity is kept between calls, so changing tab mid-slide stays smooth
            float x = Mathf.SmoothDamp(selectedFrame.anchoredPosition.x, targetX, ref velocityX, smoothTime, Mathf.Infinity, dt);
            if (Mathf.Abs(x - targetX) < .1f && Mathf.Abs(velocityX) < 5f)
            {
                x = targetX;
                velocityX = 0;
                isMoving = false;
            }

            SetFrameX(x);
        }

        /// <summary>
        /// Places the frame and derives icons and labels from it: the closer the frame, the more a tab is raised.
        /// </summary>
        private void SetFrameX(float x)
        {
            var framePos = selectedFrame.anchoredPosition;
            framePos.x = x;
            selectedFrame.anchoredPosition = framePos;

            foreach (var view in tabs)
            {
                var pos = view.icon.anchoredPosition;
                float weight = Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(x - pos.x) / selectedFrame.rect.width);
                pos.y = Mathf.Lerp(iconYNormal, iconYSelected, weight);
                view.icon.anchoredPosition = pos;
                view.icon.localScale = Vector3.one * Mathf.Lerp(iconScaleNormal, 1f, weight);
                view.label.canvasRenderer.SetAlpha(Mathf.InverseLerp(.5f, 1f, weight));
            }
        }
    }
}
