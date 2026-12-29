using Base.ShopSystem;
using UnityEngine;
using VirtueSky.Inspector;

namespace Base.Services
{
    [HideMonoScript]
    public class ItemSkinShopInitialization : ServiceInitialization
    {
        [SerializeField] private ShopConfig shopConfig;

        public override void Initialization()
        {
            Shop.Init(shopConfig);
        }
    }
}