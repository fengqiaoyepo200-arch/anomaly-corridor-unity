using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AnomalyCorridor
{
    /// <summary>
    /// 局内 HUD 与全套手机触控按钮 + 透视指引标记 + 死亡复活/胜利结算界面。
    /// 严格不在游玩界面放置 Banner，所有广告按钮均清晰标注“[广告]”。
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("基础引用")]
        public GameObject hudRoot;
        public Text floorTitleText;
        public Text missionText;
        public Text batteryText;
        public Text stunCountText;
        public Text toastText;
        public Text interactPromptText;
        public Button interactButton;
        public Button flashlightButton;
        public Button crouchButton;
        public Button useStunButton;
        public Button hintAdButton;
        public Button getStunAdButton;
        public Button pauseMenuButton;
        public RectTransform hintMarkerContainer;

        [Header("结算面板")]
        public GameObject caughtPanel;
        public Button reviveAdButton;
        public Button caughtRestartButton;
        public Button caughtMenuButton;

        public GameObject victoryPanel;
        public Text victoryDetailText;
        public Button victoryNextOrReplayButton;
        public Button victoryMenuButton;

        private readonly List<Text> _markerPool = new List<Text>();
        private float _toastTimer;
        private Camera _mainCam;

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnToastRequested += DisplayToast;
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnToastRequested -= DisplayToast;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnToastRequested -= DisplayToast;
                GameManager.Instance.OnToastRequested += DisplayToast;
            }

            BindButtons();
        }

        private void BindButtons()
        {
            if (interactButton != null)
                interactButton.onClick.AddListener(() => GameManager.Instance?.playerInteractor?.TriggerInteract());
            if (flashlightButton != null)
                flashlightButton.onClick.AddListener(() => GameManager.Instance?.flashlightController?.ToggleFlashlight());
            if (crouchButton != null)
                crouchButton.onClick.AddListener(() => GameManager.Instance?.playerController?.ToggleCrouch());
            if (useStunButton != null)
                useStunButton.onClick.AddListener(() => GameManager.Instance?.flashlightController?.TryUseFlashStun());
            if (hintAdButton != null)
                hintAdButton.onClick.AddListener(() => GameManager.Instance?.RequestHintAd());
            if (getStunAdButton != null)
                getStunAdButton.onClick.AddListener(() => GameManager.Instance?.RequestFlashStunAd());
            if (pauseMenuButton != null)
                pauseMenuButton.onClick.AddListener(() => GameManager.Instance?.ReturnToMenuWithInterstitial());

            if (reviveAdButton != null)
                reviveAdButton.onClick.AddListener(() => GameManager.Instance?.RequestReviveAd());
            if (caughtRestartButton != null)
                caughtRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartCurrentFloorWithInterstitial());
            if (caughtMenuButton != null)
                caughtMenuButton.onClick.AddListener(() => GameManager.Instance?.ReturnToMenuWithInterstitial());

            if (victoryNextOrReplayButton != null)
                victoryNextOrReplayButton.onClick.AddListener(() => GameManager.Instance?.RestartCurrentFloorWithInterstitial());
            if (victoryMenuButton != null)
                victoryMenuButton.onClick.AddListener(() => GameManager.Instance?.ReturnToMenuWithInterstitial());
        }

        public void SetVisible(bool visible)
        {
            if (hudRoot != null) hudRoot.SetActive(visible);
        }

        public void HideResultPanels()
        {
            if (caughtPanel != null) caughtPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
        }

        public void ShowCaughtPanel()
        {
            if (caughtPanel != null) caughtPanel.SetActive(true);
            if (victoryPanel != null) victoryPanel.SetActive(false);
        }

        public void ShowVictoryPanel(FloorConfig floor)
        {
            if (caughtPanel != null) caughtPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(true);
            if (victoryDetailText != null && floor != null)
            {
                victoryDetailText.text = $"成功逃离 {floor.floorTitle}！\n返回主菜单可继续挑战下一层异常空间。";
            }
        }

        public void RefreshMissionText()
        {
            if (GameManager.Instance == null) return;
            if (floorTitleText != null && GameManager.Instance.ActiveFloor != null)
            {
                floorTitleText.text = GameManager.Instance.ActiveFloor.floorTitle;
            }
            if (missionText != null)
            {
                missionText.text = GameManager.Instance.AreAllKeycardsCollected
                    ? "目标：全部门禁卡已集齐！前往绿灯逃生门撤离"
                    : $"目标：收集异常门禁卡 ({GameManager.Instance.CollectedKeycards}/{GameManager.Instance.RequiredKeycards})";
            }
        }

        private void Update()
        {
            if (hudRoot == null || !hudRoot.activeSelf || GameManager.Instance == null) return;

            UpdateStatusReadouts();
            UpdateInteractPrompt();
            UpdateToastTimer();
            UpdateHintMarkers();
        }

        private void UpdateStatusReadouts()
        {
            FlashlightController fl = GameManager.Instance.flashlightController;
            if (fl != null)
            {
                if (batteryText != null)
                {
                    int pct = Mathf.RoundToInt(fl.Battery01 * 100f);
                    batteryText.text = $"手电电量：{pct}%  {(fl.IsLightOn ? "[开]" : "[关/充电中]")}";
                }
                if (stunCountText != null)
                {
                    stunCountText.text = $"强光弹\nx{fl.FlashStunCharges}";
                }
            }

            FirstPersonController fps = GameManager.Instance.playerController;
            if (crouchButton != null && fps != null)
            {
                Text lbl = crouchButton.GetComponentInChildren<Text>();
                if (lbl != null) lbl.text = fps.IsCrouching ? "站起" : "蹲下\n(静音)";
            }
        }

        private void UpdateInteractPrompt()
        {
            PlayerInteractor interactor = GameManager.Instance.playerInteractor;
            InteractableBase target = interactor != null ? interactor.CurrentTarget : null;

            if (interactPromptText != null)
            {
                interactPromptText.gameObject.SetActive(target != null);
                if (target != null)
                {
                    string keyHint = Application.isMobilePlatform ? "" : " [E]";
                    interactPromptText.text = target.GetPromptText() + keyHint;
                }
            }

            if (interactButton != null)
            {
                interactButton.interactable = target != null;
            }
        }

        private void DisplayToast(string msg)
        {
            if (toastText == null) return;
            toastText.text = msg;
            toastText.gameObject.SetActive(true);
            _toastTimer = 3.2f;
        }

        private void UpdateToastTimer()
        {
            if (toastText == null || !toastText.gameObject.activeSelf) return;
            _toastTimer -= Time.unscaledDeltaTime;
            if (_toastTimer <= 0f)
            {
                toastText.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 广告变现点位 #2 视觉表现：将未收集的门禁卡或逃生门实时投影到屏幕穿墙透视标记（100% 兼容 URP 与 WebGL）。
        /// </summary>
        private void UpdateHintMarkers()
        {
            if (hintMarkerContainer == null) return;

            bool hintOn = GameManager.Instance.HintTimeRemaining > 0f && GameManager.Instance.IsPlaying;
            if (!hintOn)
            {
                foreach (Text t in _markerPool)
                {
                    if (t != null) t.gameObject.SetActive(false);
                }
                return;
            }

            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;

            List<(Vector3 pos, string label, Color color)> targets = new List<(Vector3, string, Color)>();
            if (!GameManager.Instance.AreAllKeycardsCollected)
            {
                foreach (CollectibleKeycard card in CollectibleKeycard.ActiveKeycards)
                {
                    if (card != null && card.gameObject.activeInHierarchy)
                    {
                        targets.Add((card.transform.position, card.cardName, new Color(0.25f, 0.95f, 1f)));
                    }
                }
            }
            else if (GameManager.Instance.levelGenerator != null && GameManager.Instance.levelGenerator.CurrentExitDoor != null)
            {
                targets.Add((GameManager.Instance.levelGenerator.CurrentExitDoor.transform.position, "逃生门", new Color(0.3f, 1f, 0.45f)));
            }

            while (_markerPool.Count < targets.Count)
            {
                Text m = UIRuntimeHelper.CreateText(hintMarkerContainer, $"HintMarker_{_markerPool.Count}", "", 22, Color.cyan);
                m.rectTransform.sizeDelta = new Vector2(220f, 54f);
                _markerPool.Add(m);
            }

            for (int i = 0; i < _markerPool.Count; i++)
            {
                if (i >= targets.Count)
                {
                    _markerPool[i].gameObject.SetActive(false);
                    continue;
                }

                var item = targets[i];
                Vector3 sp = _mainCam.WorldToScreenPoint(item.pos);
                float dist = Vector3.Distance(_mainCam.transform.position, item.pos);

                if (sp.z < 0f)
                {
                    sp.x = Screen.width - sp.x;
                    sp.y = 40f;
                }

                sp.x = Mathf.Clamp(sp.x, 90f, Screen.width - 90f);
                sp.y = Mathf.Clamp(sp.y, 90f, Screen.height - 90f);

                Text marker = _markerPool[i];
                marker.gameObject.SetActive(true);
                marker.color = item.color;
                marker.text = $"◆ {item.label}\n{dist:F1}m";
                marker.rectTransform.position = new Vector3(sp.x, sp.y, 0f);
            }
        }
    }
}
