using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AnomalyCorridor.EditorTools
{
    /// <summary>
    /// 一键生成完整可玩项目工具：
    /// 自动创建 5 层主题配置文件、完整主场景、双端玩家、手机摇杆与全套广告 UI，零手动拖拽即可直接运行与打包。
    /// </summary>
    public static class CorridorGameBuilder
    {
        private const string RootDir = "Assets/AnomalyCorridor";
        private const string ConfigDir = RootDir + "/Configs";
        private const string SceneDir = RootDir + "/Scenes";
        private const string MainScenePath = SceneDir + "/AnomalyCorridor_Main.unity";

        [MenuItem("异常回廊/1. 一键生成完整可玩工程 (5关+UI+模拟广告)", false, 1)]
        public static void BuildCompleteProject()
        {
            EnsureFolder(RootDir);
            EnsureFolder(ConfigDir);
            EnsureFolder(SceneDir);

            // 1. 生成 5 个可编辑的 ScriptableObject 楼层配置资产
            List<FloorConfig> floorAssets = CreateOrLoadFloorConfigAssets();

            // 2. 创建全新场景并配置横屏移动端默认设置
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureMobileDefaults();

            // 3. 创建 EventSystem（自动兼容新旧 InputSystem）
            CreateCompatibleEventSystem();

            // 4. 创建核心管理器对象
            GameObject managersGo = new GameObject("GameManagers");
            TapComplianceManager compliance = managersGo.AddComponent<TapComplianceManager>();
            TapAdManager adManager = managersGo.AddComponent<TapAdManager>();
            ProceduralHorrorAudio audio = managersGo.AddComponent<ProceduralHorrorAudio>();
            CorridorLevelGenerator levelGen = managersGo.AddComponent<CorridorLevelGenerator>();
            GameManager gameManager = managersGo.AddComponent<GameManager>();
            gameManager.floors = floorAssets;
            gameManager.levelGenerator = levelGen;

            // 5. 创建第一人称玩家 + 摄像机 + 手电筒
            GameObject playerGo = CreatePlayerRig(out FirstPersonController fps, out FlashlightController fl, out PlayerInteractor interactor);
            gameManager.playerController = fps;
            gameManager.flashlightController = fl;
            gameManager.playerInteractor = interactor;

            // 6. 创建主 UI Canvas（主菜单 + 局内手机操控 HUD + 广告与结算面板）
            Canvas canvas = CreateMainCanvas();
            MainMenuUI mainMenu = BuildMainMenuUI(canvas.transform);
            GameHUD gameHUD = BuildGameHUD(canvas.transform, out TouchJoystick joystick, out TouchLookArea lookArea);

            fps.moveJoystick = joystick;
            fps.lookArea = lookArea;
            gameManager.mainMenuUI = mainMenu;
            gameManager.gameHUD = gameHUD;

            // 防止未使用变量告警
            _ = compliance;
            _ = adManager;
            _ = audio;
            _ = playerGo;

            // 7. 保存场景并自动写入 Build Settings 首位
            EditorSceneManager.SaveScene(scene, MainScenePath);
            RegisterSceneInBuildSettings(MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "异常回廊 · 生成成功！",
                "完整 5 关可玩工程已自动搭建完毕！\n\n" +
                "▶ 现在直接点击 Unity 顶部【Play (播放)】即可测试：\n" +
                "  1. 首屏 TapTap 隐私政策合规弹窗\n" +
                "  2. 5 层主题选关与【看广告解锁】\n" +
                "  3. PC（WASD + 鼠标右键/锁定转视角 + E交互 + F手电 + Q强光弹 + C蹲下）\n" +
                "  4. 手机触控摇杆、复活/透视/强光弹全套模拟广告闭环\n\n" +
                "▶ 想直接装手机玩：File -> Build Settings -> 切到 Android -> Build And Run。",
                "太棒了，马上试玩");
        }

        [MenuItem("异常回廊/调试：重置本地存档与隐私弹窗状态", false, 50)]
        public static void ResetSaveData()
        {
            SaveManager.ResetAllForDebug();
            Debug.Log("[异常回廊] 已清空本地 PlayerPrefs 存档，下次点击 Play 将重新弹出隐私政策与初始关卡锁。");
        }

        private static List<FloorConfig> CreateOrLoadFloorConfigAssets()
        {
            List<FloorConfig> defaults = GameManager.CreateRuntimeDefaultFloorConfigs();
            List<FloorConfig> saved = new List<FloorConfig>();

            for (int i = 0; i < defaults.Count; i++)
            {
                FloorConfig src = defaults[i];
                string assetPath = $"{ConfigDir}/Floor_0{i + 1}_{src.floorId}.asset";
                FloorConfig existing = AssetDatabase.LoadAssetAtPath<FloorConfig>(assetPath);
                if (existing != null)
                {
                    saved.Add(existing);
                    UnityEngine.Object.DestroyImmediate(src);
                }
                else
                {
                    AssetDatabase.CreateAsset(src, assetPath);
                    saved.Add(src);
                }
            }

            AssetDatabase.SaveAssets();
            return saved;
        }

        private static void ConfigureMobileDefaults()
        {
            PlayerSettings.productName = "异常回廊";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        private static void CreateCompatibleEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Type newUiModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (newUiModule != null)
            {
                esGo.AddComponent(newUiModule);
                return;
            }
#endif
            esGo.AddComponent<StandaloneInputModule>();
        }

        private static GameObject CreatePlayerRig(
            out FirstPersonController fps,
            out FlashlightController fl,
            out PlayerInteractor interactor)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(4f, 0.2f, 4f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.3f;

            GameObject pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.62f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 65f;
            cam.fieldOfView = 64f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.03f, 0.04f);
            camGo.AddComponent<AudioListener>();

            GameObject lightGo = new GameObject("FlashlightSpot");
            lightGo.transform.SetParent(camGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0.14f, -0.10f, 0.15f);
            Light spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 20f;
            spot.spotAngle = 62f;
            spot.intensity = 4.2f;
            spot.color = new Color(1f, 0.97f, 0.90f);
            spot.shadows = LightShadows.Soft;

            fps = player.AddComponent<FirstPersonController>();
            fps.cameraPivot = pivot.transform;

            fl = player.AddComponent<FlashlightController>();
            fl.spotLight = spot;

            interactor = player.AddComponent<PlayerInteractor>();
            interactor.playerCamera = cam;

            return player;
        }

        private static Canvas CreateMainCanvas()
        {
            GameObject canvasGo = new GameObject("MainCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static MainMenuUI BuildMainMenuUI(Transform canvasRoot)
        {
            GameObject root = new GameObject("MainMenuPanel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvasRoot, false);
            UIRuntimeHelper.StretchFill(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.08f, 0.97f);

            MainMenuUI menu = root.AddComponent<MainMenuUI>();
            menu.panelRoot = root;

            Text title = UIRuntimeHelper.CreateText(root.transform, "GameTitle", "异常回廊 · ANOMALY CORRIDOR", 52, new Color(0.90f, 0.96f, 0.93f));
            RectTransform tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0.05f, 0.84f);
            tRt.anchorMax = new Vector2(0.95f, 0.96f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            Text stats = UIRuntimeHelper.CreateText(root.transform, "StatsText", "纯单机悬疑微恐 · 零内购", 22, new Color(0.68f, 0.78f, 0.75f));
            RectTransform sRt = stats.rectTransform;
            sRt.anchorMin = new Vector2(0.05f, 0.78f);
            sRt.anchorMax = new Vector2(0.95f, 0.84f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            menu.statsText = stats;

            // 楼层卡片列表容器
            GameObject listBox = new GameObject("FloorListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            listBox.transform.SetParent(root.transform, false);
            RectTransform lRt = listBox.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.10f, 0.16f);
            lRt.anchorMax = new Vector2(0.90f, 0.76f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            VerticalLayoutGroup vlg = listBox.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            menu.floorListContainer = listBox.transform;

            // 视角灵敏度调节条（放在底部 Banner 上方，互不遮挡）
            Text sensLabel = UIRuntimeHelper.CreateText(root.transform, "SensLabel", "视角灵敏度：22%", 22, Color.white, TextAnchor.MiddleRight);
            RectTransform slRt = sensLabel.rectTransform;
            slRt.anchorMin = new Vector2(0.10f, 0.08f);
            slRt.anchorMax = new Vector2(0.32f, 0.14f);
            slRt.offsetMin = Vector2.zero;
            slRt.offsetMax = Vector2.zero;
            menu.sensitivityValueText = sensLabel;

            Slider slider = CreateSimpleSlider(root.transform, "SensitivitySlider");
            RectTransform sldRt = slider.GetComponent<RectTransform>();
            sldRt.anchorMin = new Vector2(0.34f, 0.095f);
            sldRt.anchorMax = new Vector2(0.70f, 0.125f);
            sldRt.offsetMin = Vector2.zero;
            sldRt.offsetMax = Vector2.zero;
            menu.sensitivitySlider = slider;

            return menu;
        }

        private static GameHUD BuildGameHUD(Transform canvasRoot, out TouchJoystick joystick, out TouchLookArea lookArea)
        {
            GameObject root = new GameObject("GameHUDPanel", typeof(RectTransform));
            root.transform.SetParent(canvasRoot, false);
            UIRuntimeHelper.StretchFill(root.GetComponent<RectTransform>());

            GameHUD hud = root.AddComponent<GameHUD>();
            hud.hudRoot = root;

            // 1. 透视标记容器（放在最底层避免遮挡按钮点击）
            GameObject markerBox = new GameObject("HintMarkerContainer", typeof(RectTransform));
            markerBox.transform.SetParent(root.transform, false);
            UIRuntimeHelper.StretchFill(markerBox.GetComponent<RectTransform>());
            hud.hintMarkerContainer = markerBox.GetComponent<RectTransform>();

            // 2. 左半屏虚拟摇杆区域
            GameObject joyArea = new GameObject("LeftJoystickArea", typeof(RectTransform), typeof(Image));
            joyArea.transform.SetParent(root.transform, false);
            RectTransform jaRt = joyArea.GetComponent<RectTransform>();
            jaRt.anchorMin = new Vector2(0f, 0f);
            jaRt.anchorMax = new Vector2(0.45f, 0.78f);
            jaRt.offsetMin = Vector2.zero;
            jaRt.offsetMax = Vector2.zero;
            joyArea.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);

            GameObject joyBg = new GameObject("JoystickBG", typeof(RectTransform), typeof(Image));
            joyBg.transform.SetParent(joyArea.transform, false);
            RectTransform jbRt = joyBg.GetComponent<RectTransform>();
            jbRt.anchorMin = new Vector2(0f, 0f);
            jbRt.anchorMax = new Vector2(0f, 0f);
            jbRt.pivot = new Vector2(0.5f, 0.5f);
            jbRt.anchoredPosition = new Vector2(210f, 210f);
            jbRt.sizeDelta = new Vector2(210f, 210f);
            joyBg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);
            joyBg.GetComponent<Image>().raycastTarget = false;

            GameObject joyHandle = new GameObject("JoystickHandle", typeof(RectTransform), typeof(Image));
            joyHandle.transform.SetParent(joyBg.transform, false);
            RectTransform jhRt = joyHandle.GetComponent<RectTransform>();
            jhRt.anchorMin = new Vector2(0.5f, 0.5f);
            jhRt.anchorMax = new Vector2(0.5f, 0.5f);
            jhRt.sizeDelta = new Vector2(84f, 84f);
            joyHandle.GetComponent<Image>().color = new Color(0.85f, 0.95f, 0.92f, 0.45f);
            joyHandle.GetComponent<Image>().raycastTarget = false;

            joystick = joyArea.AddComponent<TouchJoystick>();
            joystick.background = jbRt;
            joystick.handle = jhRt;

            // 3. 右半屏视角滑动区域
            GameObject lookGo = new GameObject("RightTouchLookArea", typeof(RectTransform), typeof(Image));
            lookGo.transform.SetParent(root.transform, false);
            RectTransform lkRt = lookGo.GetComponent<RectTransform>();
            lkRt.anchorMin = new Vector2(0.45f, 0f);
            lkRt.anchorMax = new Vector2(1f, 0.82f);
            lkRt.offsetMin = Vector2.zero;
            lkRt.offsetMax = Vector2.zero;
            lookGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
            lookArea = lookGo.AddComponent<TouchLookArea>();

            // 4. 中心准星与交互文字
            GameObject dot = new GameObject("CrosshairDot", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(root.transform, false);
            RectTransform dotRt = dot.GetComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0.5f, 0.5f);
            dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(10f, 10f);
            dot.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.85f);
            dot.GetComponent<Image>().raycastTarget = false;

            Text prompt = UIRuntimeHelper.CreateText(root.transform, "InteractPrompt", "", 28, new Color(1f, 0.94f, 0.55f));
            RectTransform prRt = prompt.rectTransform;
            prRt.anchorMin = new Vector2(0.25f, 0.54f);
            prRt.anchorMax = new Vector2(0.75f, 0.62f);
            prRt.offsetMin = Vector2.zero;
            prRt.offsetMax = Vector2.zero;
            hud.interactPromptText = prompt;

            // 5. 左上角楼层任务与电量状态
            hud.floorTitleText = UIRuntimeHelper.CreateText(root.transform, "FloorTitle", "第 1 层 · 异常回廊", 28, Color.white, TextAnchor.UpperLeft);
            SetAnchorBox(hud.floorTitleText.rectTransform, 0.02f, 0.90f, 0.42f, 0.97f);

            hud.missionText = UIRuntimeHelper.CreateText(root.transform, "MissionText", "目标：收集异常门禁卡 (0/3)", 24, new Color(0.45f, 0.95f, 0.98f), TextAnchor.UpperLeft);
            SetAnchorBox(hud.missionText.rectTransform, 0.02f, 0.84f, 0.50f, 0.90f);

            hud.batteryText = UIRuntimeHelper.CreateText(root.transform, "BatteryText", "手电电量：100%", 22, new Color(0.95f, 0.88f, 0.55f), TextAnchor.UpperLeft);
            SetAnchorBox(hud.batteryText.rectTransform, 0.02f, 0.78f, 0.42f, 0.84f);

            // 6. 顶部中央 Toast 提示条
            hud.toastText = UIRuntimeHelper.CreateText(root.transform, "ToastText", "", 26, new Color(1f, 0.92f, 0.48f));
            SetAnchorBox(hud.toastText.rectTransform, 0.18f, 0.70f, 0.82f, 0.78f);
            hud.toastText.gameObject.SetActive(false);

            // 7. 右上角高转化激励视频按钮组（清晰标注“[广告]”，合规不误触）
            hud.hintAdButton = CreateAnchoredBtn(root.transform, "HintAdBtn", "[广告] 透视找卡(15秒)", new Color(0.12f, 0.46f, 0.62f, 0.92f), 0.54f, 0.89f, 0.73f, 0.97f, 22);
            hud.getStunAdButton = CreateAnchoredBtn(root.transform, "GetStunAdBtn", "[广告] 领强光弹+满电", new Color(0.65f, 0.42f, 0.10f, 0.92f), 0.74f, 0.89f, 0.90f, 0.97f, 21);
            hud.pauseMenuButton = CreateAnchoredBtn(root.transform, "MenuBtn", "菜单", new Color(0.24f, 0.26f, 0.30f, 0.88f), 0.91f, 0.89f, 0.985f, 0.97f, 22);

            // 8. 右下角手机端大拇指功能按钮（交互 / 手电 / 蹲下 / 强光弹）
            hud.interactButton = CreateAnchoredBtn(root.transform, "InteractBtn", "交互", new Color(0.16f, 0.62f, 0.38f, 0.92f), 0.82f, 0.26f, 0.96f, 0.42f, 28);
            hud.flashlightButton = CreateAnchoredBtn(root.transform, "FlashlightBtn", "手电\n(开/关)", new Color(0.22f, 0.28f, 0.36f, 0.88f), 0.84f, 0.06f, 0.96f, 0.22f, 22);
            hud.crouchButton = CreateAnchoredBtn(root.transform, "CrouchBtn", "蹲下\n(静音)", new Color(0.22f, 0.25f, 0.30f, 0.88f), 0.70f, 0.06f, 0.82f, 0.22f, 22);
            hud.useStunButton = CreateAnchoredBtn(root.transform, "UseStunBtn", "强光弹\nx1", new Color(0.70f, 0.38f, 0.12f, 0.90f), 0.70f, 0.26f, 0.81f, 0.42f, 22);
            hud.stunCountText = hud.useStunButton.GetComponentInChildren<Text>();

            // 9. 被抓死亡面板（主推王牌激励视频：看广告原地复活+定怪10秒）
            BuildCaughtPanel(root.transform, hud);

            // 10. 胜利通关面板
            BuildVictoryPanel(root.transform, hud);

            return hud;
        }

        private static void BuildCaughtPanel(Transform parent, GameHUD hud)
        {
            GameObject panel = new GameObject("CaughtPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            UIRuntimeHelper.StretchFill(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = new Color(0.18f, 0.02f, 0.02f, 0.88f);
            hud.caughtPanel = panel;

            Text title = UIRuntimeHelper.CreateText(panel.transform, "CaughtTitle", "你被黑影发现了！", 56, new Color(1f, 0.36f, 0.36f));
            SetAnchorBox(title.rectTransform, 0.15f, 0.66f, 0.85f, 0.82f);

            Text sub = UIRuntimeHelper.CreateText(panel.transform, "CaughtSub", "已收集的门禁卡进度将为你保留！", 26, new Color(0.95f, 0.90f, 0.85f));
            SetAnchorBox(sub.rectTransform, 0.20f, 0.56f, 0.80f, 0.65f);

            hud.reviveAdButton = CreateAnchoredBtn(panel.transform, "ReviveAdBtn", "[广告] 原地复活 + 定身黑影 10 秒 + 满电手电", new Color(0.14f, 0.62f, 0.34f), 0.24f, 0.38f, 0.76f, 0.51f, 28);
            hud.caughtRestartButton = CreateAnchoredBtn(panel.transform, "RestartBtn", "重新挑战本层", new Color(0.32f, 0.34f, 0.38f), 0.24f, 0.23f, 0.49f, 0.33f, 24);
            hud.caughtMenuButton = CreateAnchoredBtn(panel.transform, "BackMenuBtn", "返回主菜单", new Color(0.24f, 0.25f, 0.28f), 0.51f, 0.23f, 0.76f, 0.33f, 24);

            panel.SetActive(false);
        }

        private static void BuildVictoryPanel(Transform parent, GameHUD hud)
        {
            GameObject panel = new GameObject("VictoryPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            UIRuntimeHelper.StretchFill(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = new Color(0.03f, 0.14f, 0.10f, 0.90f);
            hud.victoryPanel = panel;

            Text title = UIRuntimeHelper.CreateText(panel.transform, "VictoryTitle", "成功逃离异常楼层！", 54, new Color(0.45f, 1f, 0.65f));
            SetAnchorBox(title.rectTransform, 0.15f, 0.66f, 0.85f, 0.82f);

            hud.victoryDetailText = UIRuntimeHelper.CreateText(panel.transform, "VictoryDetail", "恭喜通关！", 26, Color.white);
            SetAnchorBox(hud.victoryDetailText.rectTransform, 0.15f, 0.48f, 0.85f, 0.64f);

            hud.victoryMenuButton = CreateAnchoredBtn(panel.transform, "VictoryMenuBtn", "返回主菜单 · 挑战下一层", new Color(0.14f, 0.58f, 0.38f), 0.26f, 0.30f, 0.74f, 0.43f, 28);
            hud.victoryNextOrReplayButton = CreateAnchoredBtn(panel.transform, "VictoryReplayBtn", "再玩一次本层", new Color(0.28f, 0.32f, 0.36f), 0.34f, 0.16f, 0.66f, 0.26f, 24);

            panel.SetActive(false);
        }

        private static Slider CreateSimpleSlider(Transform parent, string name)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Slider));
            root.transform.SetParent(parent, false);
            Slider slider = root.GetComponent<Slider>();

            GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(root.transform, false);
            UIRuntimeHelper.StretchFill(bg.GetComponent<RectTransform>());
            bg.GetComponent<Image>().color = new Color(0.22f, 0.25f, 0.28f);

            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            UIRuntimeHelper.StretchFill(fillArea.GetComponent<RectTransform>());

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            UIRuntimeHelper.StretchFill(fill.GetComponent<RectTransform>());
            fill.GetComponent<Image>().color = new Color(0.20f, 0.72f, 0.48f);

            GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            UIRuntimeHelper.StretchFill(handleArea.GetComponent<RectTransform>());

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(30f, 36f);
            handle.GetComponent<Image>().color = Color.white;

            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = hRt;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static Button CreateAnchoredBtn(
            Transform parent, string name, string label, Color color,
            float minX, float minY, float maxX, float maxY, int fontSize)
        {
            Button btn = UIRuntimeHelper.CreateButton(parent, name, label, color, Color.white, fontSize);
            SetAnchorBox(btn.GetComponent<RectTransform>(), minX, minY, maxX, maxY);
            return btn;
        }

        private static void SetAnchorBox(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
