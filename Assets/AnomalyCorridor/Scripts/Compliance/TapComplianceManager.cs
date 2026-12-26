using System;
using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// TapTap 合规与防沉迷管理占位：
    /// 严格遵守“用户同意隐私政策后才初始化第三方 SDK”规范。
    /// 上架前在 InitializeAfterConsent 内接入官方 TapSDK 实名认证与防沉迷校验即可。
    /// </summary>
    public class TapComplianceManager : MonoBehaviour
    {
        public static TapComplianceManager Instance { get; private set; }

        public bool IsComplianceReady { get; private set; }
        public event Action OnComplianceReady;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// 仅在玩家点击《隐私政策》“同意”后调用。
        /// </summary>
        public void InitializeAfterConsent()
        {
            if (IsComplianceReady) return;

            Debug.Log("[TapCompliance] 用户已同意隐私政策，开始初始化 TapSDK 合规与防沉迷模块...");

            // TODO [上架前替换]: 在此处初始化 TapTap 登录与实名防沉迷 SDK
            // 示例（导入 TapSDK 后取消注释）:
            // TapTapCompliance.RegisterComplianceCallback((code, extra) => { ... });
            // TapTapCompliance.Startup(userIdentifier);

            IsComplianceReady = true;
            OnComplianceReady?.Invoke();

            // 同步初始化广告服务
            TapAdManager.Instance?.InitializeAfterConsent();
        }
    }
}
