using Base.AchievementSystem;
using UnityEngine;
using VirtueSky.Inspector;

namespace Base.Services
{
    /// <summary>Phải đứng sau ItemSkinShopInitialization trong RuntimeInitialization.</summary>
    [HideMonoScript]
    public class AchievementInitialization : ServiceInitialization
    {
        [SerializeField] private AchievementConfig achievementConfig;

        public override void Initialization()
        {
            Achievements.Init(achievementConfig);
        }
    }
}
