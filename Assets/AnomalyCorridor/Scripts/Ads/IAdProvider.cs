using System;

namespace AnomalyCorridor
{
    public enum RewardAdPlacement
    {
        Revive,          // 死亡原地复活 + 怪物定身10秒
        ItemHighlight,   // 道具透视高亮15秒
        FlashStunItem,   // 领取强光定身弹
        UnlockFloor      // 主界面看广告解锁楼层
    }

    /// <summary>
    /// 广告平台抽象接口：
    /// 开发期使用 MockAdProvider；上架时替换为 TapMiniGameAdProvider / TapADN / AdMob，业务代码零改动。
    /// </summary>
    public interface IAdProvider
    {
        bool IsInitialized { get; }
        void Initialize();
        void ShowRewardedVideo(RewardAdPlacement placement, string rewardSummary, Action onRewardEarned, Action onClosedWithoutReward);
        void ShowInterstitial(Action onClosed);
        void SetBannerVisible(bool visible);
    }
}
