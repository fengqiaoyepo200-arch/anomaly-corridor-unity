using System;
using UnityEngine;
using UnityEngine.UI;

namespace AnomalyCorridor
{
    /// <summary>
    /// TapTap 审核必过项：首次启动弹出《用户协议与隐私政策》。
    /// 未点击同意前不初始化任何广告/统计/防沉迷 SDK；点击拒绝则退出应用。
    /// </summary>
    public class PrivacyPolicyPopup : MonoBehaviour
    {
        private GameObject _panelRoot;
        private Action _onAgreed;

        public void ShowIfNeeded(Transform canvasParent, Action onAgreed)
        {
            _onAgreed = onAgreed;

            if (SaveManager.HasAgreedPrivacy)
            {
                TapComplianceManager.Instance?.InitializeAfterConsent();
                _onAgreed?.Invoke();
                return;
            }

            BuildPopupUI(canvasParent);
        }

        private void BuildPopupUI(Transform canvasParent)
        {
            _panelRoot = new GameObject("PrivacyPolicyPopup", typeof(RectTransform), typeof(Image));
            _panelRoot.transform.SetParent(canvasParent, false);
            UIRuntimeHelper.StretchFill(_panelRoot.GetComponent<RectTransform>());
            _panelRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.88f);

            GameObject card = new GameObject("DialogCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_panelRoot.transform, false);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(760f, 520f);
            card.GetComponent<Image>().color = new Color(0.11f, 0.13f, 0.15f, 0.98f);

            Text title = UIRuntimeHelper.CreateText(
                card.transform,
                "Title",
                "用户协议与隐私政策提示",
                32,
                new Color(0.95f, 0.95f, 0.95f));
            RectTransform titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -24f);
            titleRt.sizeDelta = new Vector2(-40f, 50f);

            string policyBody =
                "欢迎游玩《异常回廊》！\n\n" +
                "1. 本游戏为免费悬疑微恐逃脱游戏，不含任何内购收费项目，仅包含可选激励视频广告与合规结算广告，以支持个人独立开发。\n" +
                "2. 在您点击“同意并进入”前，我们不会初始化任何第三方 SDK，也不会收集您的设备信息。\n" +
                "3. 点击同意后，为保障未成年人防沉迷与正常展示广告，我们将按 TapTap 与广告平台合规要求接入实名校验及广告服务。\n" +
                "4. 您可随时在系统设置中管理权限，若不同意请点击“暂不同意并退出”。";

            Text body = UIRuntimeHelper.CreateText(
                card.transform,
                "Body",
                policyBody,
                22,
                new Color(0.82f, 0.85f, 0.88f),
                TextAnchor.UpperLeft);
            RectTransform bodyRt = body.rectTransform;
            bodyRt.anchorMin = new Vector2(0f, 0f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.offsetMin = new Vector2(36f, 110f);
            bodyRt.offsetMax = new Vector2(-36f, -92f);

            Button declineBtn = UIRuntimeHelper.CreateButton(
                card.transform,
                "DeclineButton",
                "暂不同意并退出",
                new Color(0.28f, 0.28f, 0.30f),
                Color.white,
                24);
            RectTransform decRt = declineBtn.GetComponent<RectTransform>();
            decRt.anchorMin = new Vector2(0f, 0f);
            decRt.anchorMax = new Vector2(0.45f, 0f);
            decRt.pivot = new Vector2(0.5f, 0f);
            decRt.anchoredPosition = new Vector2(0f, 26f);
            decRt.offsetMin = new Vector2(36f, 26f);
            decRt.offsetMax = new Vector2(-12f, 92f);
            declineBtn.onClick.AddListener(OnDeclineClicked);

            Button agreeBtn = UIRuntimeHelper.CreateButton(
                card.transform,
                "AgreeButton",
                "同意并进入游戏",
                new Color(0.16f, 0.56f, 0.36f),
                Color.white,
                26);
            RectTransform agrRt = agreeBtn.GetComponent<RectTransform>();
            agrRt.anchorMin = new Vector2(0.45f, 0f);
            agrRt.anchorMax = new Vector2(1f, 0f);
            agrRt.pivot = new Vector2(0.5f, 0f);
            agrRt.offsetMin = new Vector2(12f, 26f);
            agrRt.offsetMax = new Vector2(-36f, 92f);
            agreeBtn.onClick.AddListener(OnAgreeClicked);
        }

        private void OnAgreeClicked()
        {
            SaveManager.HasAgreedPrivacy = true;
            if (_panelRoot != null) Destroy(_panelRoot);

            TapComplianceManager.Instance?.InitializeAfterConsent();
            _onAgreed?.Invoke();
        }

        private void OnDeclineClicked()
        {
            Debug.Log("[PrivacyPolicy] 用户拒绝隐私政策，退出应用。");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
