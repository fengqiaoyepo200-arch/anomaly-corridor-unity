using System;
using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// TapTap 小游戏（Dirichlet 零分成广告）正式接入模板。
    /// 使用方式：
    /// 1. 在 Package Manager 导入 https://github.com/taptap/minigame-sdk-unity.git
    /// 2. 在 Project Settings -> Player -> Scripting Define Symbols 添加 TAPTAP_MINIGAME_SDK
    /// 3. 将 Dirichlet 后台申请到的广告位 ID 填入下方字段，并在 TapAdManager 勾选 useTapMiniGameProvider。
    /// </summary>
    public class TapMiniGameAdProvider : MonoBehaviour, IAdProvider
    {
        [Header("Dirichlet / TapTap 小游戏广告位 ID（上架前填入）")]
        public string rewardedVideoAdUnitId = "YOUR_REWARDED_AD_UNIT_ID";
        public string interstitialAdUnitId = "YOUR_INTERSTITIAL_AD_UNIT_ID";
        public string bannerAdUnitId = "YOUR_BANNER_AD_UNIT_ID";

        public bool IsInitialized { get; private set; }

        public void Initialize()
        {
            if (IsInitialized) return;
#if TAPTAP_MINIGAME_SDK
            Debug.Log("[TapMiniGameAd] 已启用 TapTap 小游戏广告接口。");
#else
            Debug.LogWarning("[TapMiniGameAd] 未定义宏 TAPTAP_MINIGAME_SDK，当前仅作为占位，请使用 MockAdProvider 测试。");
#endif
            IsInitialized = true;
        }

        public void ShowRewardedVideo(
            RewardAdPlacement placement,
            string rewardSummary,
            Action onRewardEarned,
            Action onClosedWithoutReward)
        {
#if TAPTAP_MINIGAME_SDK
            // 参考 TapTap 小游戏官方文档（Unity 广告接入）：
            // var ad = TapTapMiniGame.Tap.CreateRewardedVideoAd(new CreateRewardedVideoAdParam { adUnitId = rewardedVideoAdUnitId });
            // ad.OnClose((res) =>
            // {
            //     if (res != null && res.isEnded)
            //     {
            //         SaveManager.RecordAdWatched();
            //         onRewardEarned?.Invoke();
            //     }
            //     else
            //     {
            //         onClosedWithoutReward?.Invoke();
            //     }
            // });
            // ad.Show();
            Debug.Log($"[TapMiniGameAd] 触发激励视频: {placement} ({rewardedVideoAdUnitId})");
            onRewardEarned?.Invoke();
#else
            Debug.LogWarning("[TapMiniGameAd] 请先接入 SDK 并定义 TAPTAP_MINIGAME_SDK，当前自动回退为取消。");
            onClosedWithoutReward?.Invoke();
#endif
        }

        public void ShowInterstitial(Action onClosed)
        {
#if TAPTAP_MINIGAME_SDK
            // var ad = TapTapMiniGame.Tap.CreateInterstitialAd(new CreateInterstitialAdParam { adUnitId = interstitialAdUnitId });
            // ad.OnClose(() => onClosed?.Invoke());
            // ad.Show();
            onClosed?.Invoke();
#else
            onClosed?.Invoke();
#endif
        }

        public void SetBannerVisible(bool visible)
        {
#if TAPTAP_MINIGAME_SDK
            // 按 TapTap 小游戏规范创建/隐藏底部 Banner（高度不超过屏幕 10%，且不在局内展示）
#endif
        }
    }
}
