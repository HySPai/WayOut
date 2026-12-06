using UnityEngine;
using YuHy.GameSdk;

namespace WayOut
{
    /// <summary>
    /// Cầu nối giữa nút UI và YuHy Game SDK (Ads). Ad unit cấu hình trong Tools > YuHy GameSdk > Manager.
    /// </summary>
    public sealed class AdsController : MonoBehaviour
    {
        private const string SkipPlacement = "skip_level";

        public void ShowBanner() => Ads.ShowBanner();

        public void HideBanner() => Ads.HideBanner();

        public void ShowRewardedSkip()
        {
            Ads.ShowRewarded(SkipPlacement, rewarded =>
            {
                if (rewarded && GameController.HasInstance) GameController.Instance.SkipLevel();
            });
        }
    }
}
