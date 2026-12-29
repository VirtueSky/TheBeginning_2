using System;
using Base.Data;
using UnityEngine;
using VirtueSky.Ads;

namespace Base.Services
{
    [CreateAssetMenu(fileName = "reward_ads_wrapper", menuName = "Ads Wrapper/Reward")]
    public class RewardAdWrapper : AdWrapper
    {
        public override void Init()
        {
        }

        bool Conditions(AdUnit ad)
        {
            return ad != null && ad.IsReady() && !UserData.IsOffRewardAdsDebug;
        }

        /// <param name="notReady">Ads chưa tải xong hoặc không hiển thị được</param>
        public void Show(Action completed = null, Action skipped = null, Action displayed = null, Action closed = null,
            Action notReady = null)
        {
#if UNITY_EDITOR
            // SDK không hiển thị ads trong Editor: coi như xem xong, bật "Is Off Reward" để thử trường hợp chưa có ads
            if (UserData.IsOffRewardAdsDebug) notReady?.Invoke();
            else completed?.Invoke();
#else
            AdUnit ad = Advertising.RewardAd(AdMediation.Admob);
            if (!Conditions(ad))
            {
                notReady?.Invoke();
                return;
            }

            ad.Show().OnCompleted(completed).OnSkipped(skipped)
                .OnDisplayed(adsInfo => displayed?.Invoke())
                .OnClosed(info => closed?.Invoke())
                .OnFailedToDisplay(error => notReady?.Invoke());
#endif
        }
    }
}
