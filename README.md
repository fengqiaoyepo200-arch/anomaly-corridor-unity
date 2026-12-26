# 异常回廊（Anomaly Corridor）—— Unity 3D 移动端 TapTap 广告变现完整工程包

专为个人开发者打造、**零第三方美术/音频依赖、一键自动生成 5 关可玩场景、全套 TapTap 合规与广告变现闭环**的 Unity URP 3D 第一人称悬疑微恐逃脱游戏框架。

---

## 一、3 分钟极速跑通指南

1. **安装 Unity**：推荐 **Unity 2022.3 LTS** 或 **团结引擎 1.4+**，勾选 `Android Build Support`（含 OpenJDK + SDK/NDK）与 `WebGL Build Support`。
2. **新建空白项目**：在 Unity Hub 选择 **`3D (URP)`** 模板，项目路径不要带中文（如 `D:\UnityProjects\AnomalyCorridor`）。
3. **导入本脚本包**：把本仓库里的 `Assets/AnomalyCorridor` 整个文件夹复制到你项目的 `Assets/` 目录下，等待 Unity 自动编译（约 10 秒）。
4. **一键生成完整游戏**：
   * 点击 Unity 顶部菜单：**`异常回廊` → `1. 一键生成完整可玩工程 (5关+UI+模拟广告)`**。
   * 自动生成 5 个楼层主题配置、主场景、双端第一人称玩家、全套手机摇杆与广告 UI，并自动加入 Build Settings。
5. **立即试玩**：点击顶部 **Play（▶）** 按钮！
   * 电脑测试操作：`WASD` 移动、`按住鼠标右键或锁定鼠标` 转视角、`E` 交互、`F` 开关手电、`C` 蹲下静音、`Q` 强光定身弹、`Esc` 释放鼠标。
   * 手机真机测试：`File → Build Settings → Android → Switch Platform → Build And Run`。

---

## 二、已内置的 TapTap 合规与 4 大广告变现点位

| 模块 | 实现位置 | 说明 |
| :--- | :--- | :--- |
| **首屏隐私政策弹窗** | `PrivacyPolicyPopup.cs` | 符合 TapTap 审核规范：玩家同意前不初始化任何 SDK，拒绝则退出应用。 |
| **防沉迷合规占位** | `TapComplianceManager.cs` | 预留 TapSDK 登录与防沉迷回调入口。 |
| **点位① 死亡原地复活** | `GameManager.RequestReviveAd` | 被抓后看激励视频原地复活 + 黑影击退定身 10 秒 + 手电满电（转化率最高）。 |
| **点位② 道具透视指引** | `GameManager.RequestHintAd` | 看激励视频开启 15 秒穿墙透视菱形标记（直指剩余门禁卡/逃生门）。 |
| **点位③ 强光定身弹** | `GameManager.RequestFlashStunAd` | 看激励视频领取强光定身弹（定身黑影 8 秒）+ 补满手电。 |
| **点位④ 广告解锁楼层** | `MainMenuUI.cs` | 第 1 层免费爽玩保评分，第 2~5 层看广告累计永久解锁。 |
| **口碑友好型插屏 & Banner** | `TapAdManager.cs` | 启动前 180 秒免弹插屏、插屏冷却 ≥120 秒、仅自然断点触发；局内隐藏 Banner 防误触。 |

> 开发阶段内置了 **可交互模拟广告（`MockAdProvider`）**，可直接测试“完整看完发奖励”和“中途关闭不发奖励”两种分支。

---

## 三、零代码无限换皮扩展新关卡

打开 `Assets/AnomalyCorridor/Configs/` 下的任意 `Floor_0X.asset` 文件，即可直接调整：
* 墙壁/地板/雾效/荧光灯管颜色（轻松做出车库、档案室、黄色后室、迷雾楼层等风格）；
* 门禁卡数量、黑影巡逻与追逐速度、随机布局种子；
* 需要观看几次广告解锁。

右键 `Create → 异常回廊 → 新建楼层配置 (FloorConfig)` 拖入场景 `GameManagers` 物体上 `GameManager.floors` 列表即可无限加关！

---

## 四、一键导出电子软著源码 & 接入真实广告

1. **免费办理电子软著**：
   * 点击 Unity 顶部菜单：**`异常回廊` → `2. 导出电子软著源代码文档 (自动排版)`**，自动生成按 50 行/页排好版的源码文件；
   * 配合游戏截图整理 10 页左右说明书，在中国版权保护中心官网（https://www.ccopyright.com.cn/ ）个人免费在线提交。
2. **接入 TapTap 小游戏（Dirichlet 零分成广告）**：
   * 在 Unity `Package Manager` 点击 `+` → `Add package from git URL...` 输入：`https://github.com/taptap/minigame-sdk-unity.git`；
   * 拿到 Dirichlet 广告位 ID 后，填入 `TapMiniGameAdProvider.cs`，在 `Player Settings → Scripting Define Symbols` 添加 `TAPTAP_MINIGAME_SDK`，勾选 `TapAdManager` 上的 `useTapMiniGameProvider` 即可切换为真实变现广告！
