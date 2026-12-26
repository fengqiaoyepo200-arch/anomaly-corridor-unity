using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 全局游戏状态机与变现闭环协调器：
    /// 负责选关进入、收集计数、道具透视提示(15秒)、强光定身弹领取、死亡复活、胜利结算与插屏时机控制。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("楼层配置列表（支持在 Inspector 中无限扩展换皮关卡）")]
        public List<FloorConfig> floors = new List<FloorConfig>();

        [Header("核心组件引用（一键生成工具自动绑定）")]
        public CorridorLevelGenerator levelGenerator;
        public FirstPersonController playerController;
        public FlashlightController flashlightController;
        public PlayerInteractor playerInteractor;
        public MainMenuUI mainMenuUI;
        public GameHUD gameHUD;

        public FloorConfig ActiveFloor { get; private set; }
        public bool IsPlaying { get; private set; }
        public int CollectedKeycards { get; private set; }
        public int RequiredKeycards => ActiveFloor != null ? ActiveFloor.requiredKeycards : 3;
        public int RemainingKeycards => Mathf.Max(0, RequiredKeycards - CollectedKeycards);
        public bool AreAllKeycardsCollected => CollectedKeycards >= RequiredKeycards;
        public float HintTimeRemaining { get; private set; }

        public event Action<string> OnToastRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            EnsureDefaultFloorsIfEmpty();

            if (playerController != null) playerController.ControlsEnabled = false;
            if (gameHUD != null) gameHUD.SetVisible(false);
            if (mainMenuUI != null) mainMenuUI.SetVisible(false);

            // 首屏强制先过 TapTap 隐私政策合规弹窗，同意后再进入主菜单并初始化 SDK
            Canvas rootCanvas = mainMenuUI != null ? mainMenuUI.GetComponentInParent<Canvas>() : UIRuntimeHelper.FindSceneObject<Canvas>();
            PrivacyPolicyPopup popup = gameObject.AddComponent<PrivacyPolicyPopup>();
            popup.ShowIfNeeded(rootCanvas != null ? rootCanvas.transform : null, OnPrivacyReady);
        }

        private void Update()
        {
            if (!IsPlaying) return;

            if (HintTimeRemaining > 0f)
            {
                HintTimeRemaining = Mathf.Max(0f, HintTimeRemaining - Time.deltaTime);
            }
        }

        private void OnPrivacyReady()
        {
            ShowMainMenu();
        }

        public void ShowMainMenu()
        {
            IsPlaying = false;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (playerController != null) playerController.ControlsEnabled = false;
            if (levelGenerator != null) levelGenerator.ClearLevel();
            if (gameHUD != null) gameHUD.SetVisible(false);
            if (mainMenuUI != null)
            {
                mainMenuUI.SetVisible(true);
                mainMenuUI.RefreshFloorList(floors);
            }

            // 仅在主菜单界面按合规规范开启底部 Banner
            TapAdManager.Instance?.SetBannerVisible(true);
        }

        public void StartFloor(FloorConfig config)
        {
            if (config == null) return;
            ActiveFloor = config;
            SaveManager.SelectedFloorIndex = config.floorIndex;

            CollectedKeycards = 0;
            HintTimeRemaining = 0f;
            IsPlaying = true;
            Time.timeScale = 1f;

            // 进入局内立刻隐藏 Banner（TapTap 合规防遮挡 & 防误触）
            TapAdManager.Instance?.SetBannerVisible(false);

            if (mainMenuUI != null) mainMenuUI.SetVisible(false);

            levelGenerator.GenerateFloor(
                config,
                playerController != null ? playerController.transform : null,
                flashlightController);

            if (playerController != null)
            {
                playerController.TeleportTo(levelGenerator.PlayerSpawnPosition, levelGenerator.PlayerSpawnRotation);
                playerController.ControlsEnabled = true;
            }
            if (flashlightController != null)
            {
                flashlightController.RefillBattery();
            }

            if (gameHUD != null)
            {
                gameHUD.SetVisible(true);
                gameHUD.HideResultPanels();
                gameHUD.RefreshMissionText();
            }

            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            ShowToast($"已进入 {config.floorTitle}：收集 {config.requiredKeycards} 张门禁卡逃离！");
        }

        public void NotifyKeycardCollected(string cardName)
        {
            CollectedKeycards++;
            gameHUD?.RefreshMissionText();

            if (AreAllKeycardsCollected)
            {
                ShowToast("全部门禁卡已集齐！逃生门已亮绿灯，快撤离！");
            }
            else
            {
                ShowToast($"已拾取 {cardName}（{CollectedKeycards}/{RequiredKeycards}）");
            }
        }

        /// <summary>
        /// 广告变现点位 #2：观看激励视频开启 15 秒穿墙道具透视指引。
        /// </summary>
        public void RequestHintAd()
        {
            if (!IsPlaying) return;
            TapAdManager.Instance.ShowRewardedAd(
                RewardAdPlacement.ItemHighlight,
                "透视所有剩余门禁卡/逃生门位置 15 秒",
                onRewardEarned: () =>
                {
                    HintTimeRemaining = 15f;
                    ShowToast("透视感应已激活（15 秒），跟随屏幕标记寻找目标！");
                },
                onFailedOrCancelled: () =>
                {
                    ShowToast("未完整观看广告，未能激活透视提示。");
                });
        }

        /// <summary>
        /// 广告变现点位 #3：观看激励视频免费领取强光定身弹 + 补满手电电量。
        /// </summary>
        public void RequestFlashStunAd()
        {
            if (!IsPlaying) return;
            TapAdManager.Instance.ShowRewardedAd(
                RewardAdPlacement.FlashStunItem,
                "强光定身弹 +1（可定身怪物 8 秒）并补满手电电量",
                onRewardEarned: () =>
                {
                    flashlightController?.AddFlashStunCharge(1);
                    flashlightController?.RefillBattery();
                    ShowToast("领取成功！强光定身弹 +1，手电已满电！");
                },
                onFailedOrCancelled: () =>
                {
                    ShowToast("未完整观看广告，未获得强光定身弹。");
                });
        }

        /// <summary>
        /// 被黑影怪物抓捕 -> 弹出死亡界面，主推【王牌点位 #1：看广告原地复活 + 定怪 10 秒】。
        /// </summary>
        public void TriggerPlayerCaught()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            Time.timeScale = 0f;
            if (playerController != null) playerController.ControlsEnabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            gameHUD?.ShowCaughtPanel();
        }

        /// <summary>
        /// 广告变现点位 #1：死亡原地复活 + 击退定身怪物 10 秒。
        /// </summary>
        public void RequestReviveAd()
        {
            TapAdManager.Instance.ShowRewardedAd(
                RewardAdPlacement.Revive,
                "原地复活 + 黑影击退定身 10 秒 + 满电手电",
                onRewardEarned: () =>
                {
                    gameHUD?.HideResultPanels();
                    flashlightController?.RefillBattery();
                    levelGenerator?.CurrentMonster?.RepelAfterRevive(10f);

                    Time.timeScale = 1f;
                    IsPlaying = true;
                    if (playerController != null) playerController.ControlsEnabled = true;

                    if (!Application.isMobilePlatform)
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }

                    ShowToast("已原地复活！黑影被定身 10 秒，抓住机会逃脱！");
                },
                onFailedOrCancelled: () =>
                {
                    ShowToast("未看完广告，复活取消。");
                });
        }

        public void TriggerVictory()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            Time.timeScale = 0f;
            if (playerController != null) playerController.ControlsEnabled = false;

            if (ActiveFloor != null)
            {
                SaveManager.MarkFloorCleared(ActiveFloor.floorId);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            gameHUD?.ShowVictoryPanel(ActiveFloor);
        }

        /// <summary>
        /// 自然断点重开本层（触发低频合规插屏检查）。
        /// </summary>
        public void RestartCurrentFloorWithInterstitial()
        {
            FloorConfig target = ActiveFloor;
            TapAdManager.Instance.TryShowInterstitial(() => StartFloor(target));
        }

        /// <summary>
        /// 自然断点返回主菜单（触发低频合规插屏检查）。
        /// </summary>
        public void ReturnToMenuWithInterstitial()
        {
            TapAdManager.Instance.TryShowInterstitial(ShowMainMenu);
        }

        public void ShowToast(string message)
        {
            Debug.Log($"[GameToast] {message}");
            OnToastRequested?.Invoke(message);
        }

        private void EnsureDefaultFloorsIfEmpty()
        {
            if (floors != null && floors.Count > 0) return;
            floors = CreateRuntimeDefaultFloorConfigs();
        }

        /// <summary>
        /// 预设 5 套不同氛围的主题楼层配置，一键开玩且开箱自带广告解锁漏斗。
        /// </summary>
        public static List<FloorConfig> CreateRuntimeDefaultFloorConfigs()
        {
            List<FloorConfig> list = new List<FloorConfig>();

            list.Add(MakeConfig(0, "floor_01", "第 1 层 · 异常回廊", "老旧居民楼深夜停电回廊。免费畅玩体验！",
                0, 3, 2.3f, 4.3f,
                new Color(0.29f, 0.31f, 0.30f), new Color(0.18f, 0.19f, 0.20f), new Color(0.14f, 0.15f, 0.16f),
                new Color(0.06f, 0.08f, 0.10f), new Color(0.03f, 0.04f, 0.05f), 0.06f, new Color(0.82f, 0.94f, 0.88f), 101));

            list.Add(MakeConfig(1, "floor_02", "第 2 层 · 停电地下车库", "阴冷水泥车库，黑影对脚步声更敏感。",
                1, 3, 2.6f, 4.7f,
                new Color(0.24f, 0.26f, 0.29f), new Color(0.14f, 0.15f, 0.17f), new Color(0.11f, 0.12f, 0.14f),
                new Color(0.05f, 0.07f, 0.11f), new Color(0.02f, 0.04f, 0.07f), 0.07f, new Color(0.75f, 0.86f, 1.0f), 202));

            list.Add(MakeConfig(2, "floor_03", "第 3 层 · 旧档案室", "中心穿堂开放！注意四面八方传来的动静。",
                2, 4, 2.8f, 5.0f,
                new Color(0.34f, 0.29f, 0.23f), new Color(0.20f, 0.16f, 0.13f), new Color(0.15f, 0.12f, 0.10f),
                new Color(0.08f, 0.06f, 0.04f), new Color(0.05f, 0.04f, 0.02f), 0.072f, new Color(1.0f, 0.86f, 0.65f), 303));

            list.Add(MakeConfig(3, "floor_04", "第 4 层 · 黄色后室", "经典潮湿黄墙与刺耳荧光灯，需要 4 张门禁卡。",
                2, 4, 3.0f, 5.2f,
                new Color(0.62f, 0.56f, 0.28f), new Color(0.38f, 0.34f, 0.18f), new Color(0.42f, 0.40f, 0.24f),
                new Color(0.11f, 0.10f, 0.05f), new Color(0.08f, 0.07f, 0.03f), 0.075f, new Color(1.0f, 0.96f, 0.72f), 404));

            list.Add(MakeConfig(4, "floor_05", "第 5 层 · 深层迷雾", "极限高难层！浓雾弥漫，黑影高速巡逻。",
                3, 5, 3.2f, 5.6f,
                new Color(0.24f, 0.21f, 0.26f), new Color(0.14f, 0.13f, 0.16f), new Color(0.10f, 0.09f, 0.12f),
                new Color(0.07f, 0.05f, 0.09f), new Color(0.05f, 0.04f, 0.07f), 0.095f, new Color(0.95f, 0.68f, 0.75f), 505));

            return list;
        }

        private static FloorConfig MakeConfig(
            int idx, string id, string title, string desc,
            int unlockAds, int cards, float patrolSpd, float chaseSpd,
            Color wall, Color floor, Color ceil, Color ambient, Color fog, float fogDens, Color lightCol, int seed)
        {
            FloorConfig cfg = ScriptableObject.CreateInstance<FloorConfig>();
            cfg.floorIndex = idx;
            cfg.floorId = id;
            cfg.floorTitle = title;
            cfg.floorDescription = desc;
            cfg.requiredAdsToUnlock = unlockAds;
            cfg.requiredKeycards = cards;
            cfg.monsterPatrolSpeed = patrolSpd;
            cfg.monsterChaseSpeed = chaseSpd;
            cfg.wallColor = wall;
            cfg.floorColor = floor;
            cfg.ceilingColor = ceil;
            cfg.ambientColor = ambient;
            cfg.fogColor = fog;
            cfg.fogDensity = fogDens;
            cfg.corridorLightColor = lightCol;
            cfg.layoutSeed = seed;
            return cfg;
        }
    }
}
