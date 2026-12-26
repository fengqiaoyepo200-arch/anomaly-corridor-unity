using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AnomalyCorridor
{
    /// <summary>
    /// 开发调试专用模拟广告提供者：
    /// 提供真实可交互的模拟激励视频（含倒计时与中途关闭测试）、插屏弹窗以及底部合规 Banner 占位，
    /// 让你在还没拿到软著和广告位 ID 前就能完整测通所有变现闭环。
    /// </summary>
    public class MockAdProvider : MonoBehaviour, IAdProvider
    {
        [Header("模拟参数")]
        public float mockRewardDuration = 3.0f;
        public float mockInterstitialDuration = 2.0f;

        public bool IsInitialized { get; private set; }

        private Canvas _overlayCanvas;
        private GameObject _bannerBar;
        private GameObject _modalRoot;
        private Coroutine _activeAdRoutine;

        public void Initialize()
        {
            if (IsInitialized) return;
            EnsureOverlayCanvas();
            IsInitialized = true;
            Debug.Log("[MockAdProvider] 模拟广告服务已初始化（测试模式）。");
        }

        public void ShowRewardedVideo(
            RewardAdPlacement placement,
            string rewardSummary,
            Action onRewardEarned,
            Action onClosedWithoutReward)
        {
            if (!IsInitialized) Initialize();
            if (_activeAdRoutine != null) return;

            _activeAdRoutine = StartCoroutine(RunMockAdCoroutine(
                title: $"【模拟激励视频 · 广告】\n点位：{placement}",
                subtitle: $"看完即可获得：{rewardSummary}",
                duration: mockRewardDuration,
                allowEarlySkipCancel: true,
                onComplete: () =>
                {
                    SaveManager.RecordAdWatched();
                    onRewardEarned?.Invoke();
                },
                onCancel: () =>
                {
                    onClosedWithoutReward?.Invoke();
                }));
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (!IsInitialized) Initialize();
            if (_activeAdRoutine != null) return;

            _activeAdRoutine = StartCoroutine(RunMockAdCoroutine(
                title: "【模拟插屏 · 广告】",
                subtitle: "感谢支持个人独立游戏，即将返回...",
                duration: mockInterstitialDuration,
                allowEarlySkipCancel: false,
                onComplete: () =>
                {
                    SaveManager.RecordAdWatched();
                    onClosed?.Invoke();
                },
                onCancel: () =>
                {
                    onClosed?.Invoke();
                }));
        }

        public void SetBannerVisible(bool visible)
        {
            if (!IsInitialized && visible) Initialize();
            if (_overlayCanvas == null) return;

            if (_bannerBar == null && visible)
            {
                // 合规 Banner：固定在底部、高度 <= 屏幕 8%、带明确“广告”标注和关闭按钮
                _bannerBar = new GameObject("MockBannerAd", typeof(RectTransform), typeof(Image));
                _bannerBar.transform.SetParent(_overlayCanvas.transform, false);
                RectTransform rt = _bannerBar.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.15f, 0f);
                rt.anchorMax = new Vector2(0.85f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 8f);
                rt.sizeDelta = new Vector2(0f, 64f);
                _bannerBar.GetComponent<Image>().color = new Color(0.14f, 0.16f, 0.20f, 0.92f);

                Text label = UIRuntimeHelper.CreateText(
                    _bannerBar.transform,
                    "BannerText",
                    "广告 | 模拟底部 Banner 位（仅非局内界面展示，不遮挡操作区）",
                    20,
                    new Color(0.86f, 0.88f, 0.92f));
                UIRuntimeHelper.StretchFill(label.rectTransform);

                Button closeBtn = UIRuntimeHelper.CreateButton(
                    _bannerBar.transform,
                    "CloseBannerBtn",
                    "×",
                    new Color(0.32f, 0.32f, 0.36f, 0.9f),
                    Color.white,
                    22);
                RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
                closeRt.anchorMin = new Vector2(1f, 0.5f);
                closeRt.anchorMax = new Vector2(1f, 0.5f);
                closeRt.pivot = new Vector2(1f, 0.5f);
                closeRt.anchoredPosition = new Vector2(-8f, 0f);
                closeRt.sizeDelta = new Vector2(44f, 44f);
                closeBtn.onClick.AddListener(() => _bannerBar.SetActive(false));
            }

            if (_bannerBar != null)
            {
                _bannerBar.SetActive(visible);
            }
        }

        private IEnumerator RunMockAdCoroutine(
            string title,
            string subtitle,
            float duration,
            bool allowEarlySkipCancel,
            Action onComplete,
            Action onCancel)
        {
            float prevTimeScale = Time.timeScale;
            CursorLockMode prevLock = Cursor.lockState;
            bool prevVisible = Cursor.visible;

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            bool finished = false;
            bool cancelled = false;

            _modalRoot = new GameObject("MockAdOverlay", typeof(RectTransform), typeof(Image));
            _modalRoot.transform.SetParent(_overlayCanvas.transform, false);
            UIRuntimeHelper.StretchFill(_modalRoot.GetComponent<RectTransform>());
            _modalRoot.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.96f);

            Text titleTxt = UIRuntimeHelper.CreateText(_modalRoot.transform, "AdTitle", title, 36, Color.white);
            RectTransform tRt = titleTxt.rectTransform;
            tRt.anchorMin = new Vector2(0.1f, 0.58f);
            tRt.anchorMax = new Vector2(0.9f, 0.82f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            Text subTxt = UIRuntimeHelper.CreateText(_modalRoot.transform, "AdSub", subtitle, 26, new Color(0.95f, 0.85f, 0.45f));
            RectTransform sRt = subTxt.rectTransform;
            sRt.anchorMin = new Vector2(0.1f, 0.42f);
            sRt.anchorMax = new Vector2(0.9f, 0.56f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            Text timerTxt = UIRuntimeHelper.CreateText(_modalRoot.transform, "AdTimer", "", 30, new Color(0.45f, 0.92f, 0.65f));
            RectTransform tmRt = timerTxt.rectTransform;
            tmRt.anchorMin = new Vector2(0.2f, 0.28f);
            tmRt.anchorMax = new Vector2(0.8f, 0.40f);
            tmRt.offsetMin = Vector2.zero;
            tmRt.offsetMax = Vector2.zero;

            Button closeBtn = UIRuntimeHelper.CreateButton(
                _modalRoot.transform,
                "CloseAdBtn",
                allowEarlySkipCancel ? "中途关闭（无奖励）" : "关闭广告",
                new Color(0.45f, 0.18f, 0.18f),
                Color.white,
                22);
            RectTransform cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(1f, 1f);
            cRt.anchoredPosition = new Vector2(-30f, -30f);
            cRt.sizeDelta = new Vector2(240f, 64f);
            closeBtn.onClick.AddListener(() =>
            {
                cancelled = true;
                finished = true;
            });

            float remaining = duration;
            while (remaining > 0f && !finished)
            {
                timerTxt.text = $"模拟播放中... 剩余 {Mathf.CeilToInt(remaining)} 秒";
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (!cancelled)
            {
                timerTxt.text = "广告播放完毕，奖励已发放！";
                yield return new WaitForSecondsRealtime(0.35f);
            }

            if (_modalRoot != null)
            {
                Destroy(_modalRoot);
                _modalRoot = null;
            }

            Time.timeScale = prevTimeScale;
            Cursor.lockState = prevLock;
            Cursor.visible = prevVisible;
            _activeAdRoutine = null;

            if (cancelled && allowEarlySkipCancel)
            {
                onCancel?.Invoke();
            }
            else
            {
                onComplete?.Invoke();
            }
        }

        private void EnsureOverlayCanvas()
        {
            if (_overlayCanvas != null) return;

            GameObject canvasGo = new GameObject("MockAdOverlayCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            _overlayCanvas = canvasGo.GetComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 999;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
    }
}
