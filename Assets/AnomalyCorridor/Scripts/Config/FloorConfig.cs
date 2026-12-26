using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 楼层关卡配置（ScriptableObject），用于零代码快速换皮扩展多张地图。
    /// </summary>
    [CreateAssetMenu(fileName = "FloorConfig", menuName = "异常回廊/新建楼层配置 (FloorConfig)")]
    public class FloorConfig : ScriptableObject
    {
        [Header("基础信息")]
        public int floorIndex = 0;
        public string floorId = "floor_01";
        public string floorTitle = "第 1 层 · 异常回廊";
        [TextArea(2, 4)]
        public string floorDescription = "收集 3 张异常门禁卡，打开安全逃生门。注意听黑影的脚步声。";

        [Header("解锁条件（广告变现点位）")]
        [Tooltip("0 表示免费游玩；>0 表示需要观看指定次数激励视频永久解锁")]
        public int requiredAdsToUnlock = 0;

        [Header("玩法数值")]
        [Range(1, 8)]
        public int requiredKeycards = 3;
        public float monsterPatrolSpeed = 2.4f;
        public float monsterChaseSpeed = 4.6f;
        public float monsterHearingRange = 11f;
        public float monsterSightRange = 13f;

        [Header("视觉换皮参数（一套白盒轻松变5种主题）")]
        public Color wallColor = new Color(0.28f, 0.30f, 0.29f);
        public Color floorColor = new Color(0.18f, 0.18f, 0.19f);
        public Color ceilingColor = new Color(0.14f, 0.15f, 0.16f);
        public Color ambientColor = new Color(0.06f, 0.08f, 0.11f);
        public Color fogColor = new Color(0.03f, 0.04f, 0.06f);
        [Range(0.02f, 0.15f)]
        public float fogDensity = 0.065f;
        public Color corridorLightColor = new Color(0.82f, 0.94f, 0.88f);
        public int layoutSeed = 101;
    }
}
