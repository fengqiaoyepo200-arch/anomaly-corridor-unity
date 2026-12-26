using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AnomalyCorridor
{
    /// <summary>
    /// 主菜单与 5 层关卡选择界面：
    /// 第 1 层直接免费游玩，第 2~5 层支持“看广告累计永久解锁”（变现点位 #4），并附带灵敏度调节滑条。
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public Transform floorListContainer;
        public Text statsText;
        public Slider sensitivitySlider;
        public Text sensitivityValueText;

        private readonly List<GameObject> _spawnedCards = new List<GameObject>();
        private List<FloorConfig> _cachedFloors;

        private void Start()
        {
            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.08f;
                sensitivitySlider.maxValue = 0.55f;
                sensitivitySlider.value = SaveManager.LookSensitivity;
                sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
                UpdateSensitivityLabel(sensitivitySlider.value);
            }
        }

        public void SetVisible(bool visible)
        {
            if (panelRoot != null) panelRoot.SetActive(visible);
        }

        public void RefreshFloorList(List<FloorConfig> floors)
        {
            _cachedFloors = floors;
            if (floorListContainer == null || floors == null) return;

            foreach (GameObject old in _spawnedCards)
            {
                if (old != null) Destroy(old);
            }
            _spawnedCards.Clear();

            if (statsText != null)
            {
                statsText.text = $"纯单机悬疑微恐 · 零内购 | 本机已助力观看广告：{SaveManager.TotalAdsWatched} 次";
            }

            foreach (FloorConfig floor in floors)
            {
                if (floor == null) continue;
                GameObject card = CreateFloorCard(floor);
                _spawnedCards.Add(card);
            }
        }

        private GameObject CreateFloorCard(FloorConfig floor)
        {
            bool unlocked = SaveManager.IsFloorUnlocked(floor);
            bool cleared = SaveManager.IsFloorCleared(floor.floorId);
            int progress = SaveManager.GetFloorAdProgress(floor.floorId);

            GameObject card = new GameObject($"Card_{floor.floorId}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(floorListContainer, false);
            card.GetComponent<Image>().color = unlocked
                ? new Color(0.13f, 0.16f, 0.19f, 0.96f)
                : new Color(0.10f, 0.11f, 0.13f, 0.92f);

            LayoutElement le = card.GetComponent<LayoutElement>();
            le.preferredHeight = 112f;
            le.flexibleWidth = 1f;

            string statusTag = cleared ? " [已通关]" : (unlocked ? " [已解锁]" : " [未解锁]");
            Text title = UIRuntimeHelper.CreateText(
                card.transform,
                "Title",
                floor.floorTitle + statusTag,
                28,
                cleared ? new Color(0.45f, 0.95f, 0.60f) : Color.white,
                TextAnchor.MiddleLeft);
            RectTransform tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0f, 0.5f);
            tRt.anchorMax = new Vector2(0.70f, 1f);
            tRt.offsetMin = new Vector2(24f, 0f);
            tRt.offsetMax = new Vector2(-10f, -8f);

            Text desc = UIRuntimeHelper.CreateText(
                card.transform,
                "Desc",
                $"{floor.floorDescription}（门禁卡：{floor.requiredKeycards} 张）",
                20,
                new Color(0.72f, 0.76f, 0.80f),
                TextAnchor.MiddleLeft);
            RectTransform dRt = desc.rectTransform;
            dRt.anchorMin = new Vector2(0f, 0f);
            dRt.anchorMax = new Vector2(0.70f, 0.52f);
            dRt.offsetMin = new Vector2(24f, 8f);
            dRt.offsetMax = new Vector2(-10f, 0f);

            string btnLabel = unlocked
                ? "进入楼层"
                : $"[广告] 解锁 ({progress}/{floor.requiredAdsToUnlock})";
            Color btnColor = unlocked
                ? new Color(0.15f, 0.55f, 0.36f)
                : new Color(0.68f, 0.44f, 0.12f);

            Button actionBtn = UIRuntimeHelper.CreateButton(card.transform, "ActionBtn", btnLabel, btnColor, Color.white, 24);
            RectTransform bRt = actionBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.72f, 0.16f);
            bRt.anchorMax = new Vector2(0.98f, 0.84f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            FloorConfig captured = floor;
            actionBtn.onClick.AddListener(() => OnFloorButtonClicked(captured));

            return card;
        }

        private void OnFloorButtonClicked(FloorConfig floor)
        {
            if (SaveManager.IsFloorUnlocked(floor))
            {
                GameManager.Instance.StartFloor(floor);
                return;
            }

            // 变现点位 #4：看激励视频累计解锁后续楼层
            TapAdManager.Instance.ShowRewardedAd(
                RewardAdPlacement.UnlockFloor,
                $"解锁进度 +1（{floor.floorTitle}）",
                onRewardEarned: () =>
                {
                    int now = SaveManager.AddFloorAdProgress(floor.floorId);
                    RefreshFloorList(_cachedFloors);
                    if (now >= floor.requiredAdsToUnlock)
                    {
                        GameManager.Instance.ShowToast($"{floor.floorTitle} 已永久解锁！");
                    }
                },
                onFailedOrCancelled: () =>
                {
                    GameManager.Instance.ShowToast("未看完广告，未增加解锁进度。");
                });
        }

        private void OnSensitivityChanged(float val)
        {
            SaveManager.LookSensitivity = val;
            UpdateSensitivityLabel(val);
        }

        private void UpdateSensitivityLabel(float val)
        {
            if (sensitivityValueText != null)
            {
                sensitivityValueText.text = $"视角灵敏度：{Mathf.RoundToInt(val * 100f)}%";
            }
        }
    }
}
