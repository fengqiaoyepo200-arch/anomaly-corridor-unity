using System;
using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 广告总控单例（针对 TapTap 社区口碑与审核红线做过专项优化）：
    /// - 首次游玩前 180 秒新手保护期内绝不弹插屏；
    /// - 两次插屏最小冷却间隔 120 秒，且仅在结算/重开自然断点触发；
    /// - 局内强制隐藏 Banner，防误触且保评分；
    /// - 全部激励视频均由玩家主动点击触发。
    /// </summary>
    public class TapAdManager : MonoBehaviour
    {
        public static TapAdManager Instance { get; private set; }

        [Header("广告策略（TapTap 口碑友好配置）")]
        [Tooltip("启动后新手保护时间（秒），期间不弹插屏")]
        public float newSessionGraceSeconds = 180f;

        [Tooltip("两次插屏广告最小间隔（秒）")]
        public float interstitialCooldownSeconds = 120f;

        [Header("Provider 切换")]
        [Tooltip("勾选后启用 TapTap 小游戏正式广告模板；默认关闭，使用可交互 Mock 广告测试")]
        public bool useTapMiniGameProvider = false;

        private IAdProvider _provider;
        private float _sessionStartTime;
        private float _lastInterstitialTime = -9999f;
        private bool _consentReady;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _sessionStartTime = Time.realtimeSinceStartup;
        }

        public void InitializeAfterConsent()
        {
            if (_consentReady) return;
            _consentReady = true;

            if (useTapMiniGameProvider)
            {
                TapMiniGameAdProvider tapProvider = GetComponent<TapMiniGameAdProvider>();
                if (tapProvider == null) tapProvider = gameObject.AddComponent<TapMiniGameAdProvider>();
                _provider = tapProvider;
            }
            else
            {
                MockAdProvider mock = GetComponent<MockAdProvider>();
                if (mock == null) mock = gameObject.AddComponent<MockAdProvider>();
                _provider = mock;
            }

            _provider.Initialize();
        }

        public void ShowRewardedAd(
            RewardAdPlacement placement,
            string rewardSummary,
            Action onRewardEarned,
            Action onFailedOrCancelled = null)
        {
            EnsureProviderReady();
            _provider.ShowRewardedVideo(placement, rewardSummary, onRewardEarned, onFailedOrCancelled);
        }

        /// <summary>
        /// 尝试在自然断点（通关结算 / 主动重开）展示插屏广告，自动检查新手保护期与冷却时间。
        /// </summary>
        public void TryShowInterstitial(Action onFinished)
        {
            EnsureProviderReady();

            float elapsed = Time.realtimeSinceStartup - _sessionStartTime;
            float sinceLast = Time.realtimeSinceStartup - _lastInterstitialTime;

            if (elapsed < newSessionGraceSeconds)
            {
                Debug.Log($"[TapAdManager] 处于新手保护期（已玩 {elapsed:F0}s < {newSessionGraceSeconds:F0}s），跳过插屏。");
                onFinished?.Invoke();
                return;
            }

            if (sinceLast < interstitialCooldownSeconds)
            {
                Debug.Log($"[TapAdManager] 插屏冷却中（距上次 {sinceLast:F0}s < {interstitialCooldownSeconds:F0}s），跳过插屏。");
                onFinished?.Invoke();
                return;
            }

            _lastInterstitialTime = Time.realtimeSinceStartup;
            _provider.ShowInterstitial(onFinished);
        }

        public void SetBannerVisible(bool visible)
        {
            if (!_consentReady) return;
            EnsureProviderReady();
            _provider.SetBannerVisible(visible);
        }

        private void EnsureProviderReady()
        {
            if (_provider == null)
            {
                InitializeAfterConsent();
            }
        }
    }
}
