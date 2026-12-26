using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 本地存档管理：记录隐私政策同意状态、广告解锁关卡次数、通关状态及触控灵敏度。
    /// 兼容 Android 与 WebGL/TapTap 小游戏。
    /// </summary>
    public static class SaveManager
    {
        private const string KeyPrivacyAgreed = "AC_PrivacyAgreed_v1";
        private const string KeySensitivity = "AC_LookSensitivity";
        private const string KeySelectedFloor = "AC_SelectedFloorIndex";
        private const string PrefixAdProgress = "AC_FloorAdCount_";
        private const string PrefixFloorCleared = "AC_FloorCleared_";
        private const string KeyTotalAdsWatched = "AC_TotalAdsWatched";

        public static bool HasAgreedPrivacy
        {
            get => PlayerPrefs.GetInt(KeyPrivacyAgreed, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyPrivacyAgreed, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static float LookSensitivity
        {
            get => PlayerPrefs.GetFloat(KeySensitivity, 0.22f);
            set
            {
                PlayerPrefs.SetFloat(KeySensitivity, Mathf.Clamp(value, 0.08f, 0.6f));
                PlayerPrefs.Save();
            }
        }

        public static int SelectedFloorIndex
        {
            get => PlayerPrefs.GetInt(KeySelectedFloor, 0);
            set
            {
                PlayerPrefs.SetInt(KeySelectedFloor, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int TotalAdsWatched
        {
            get => PlayerPrefs.GetInt(KeyTotalAdsWatched, 0);
            private set
            {
                PlayerPrefs.SetInt(KeyTotalAdsWatched, value);
                PlayerPrefs.Save();
            }
        }

        public static void RecordAdWatched()
        {
            TotalAdsWatched = TotalAdsWatched + 1;
        }

        public static int GetFloorAdProgress(string floorId)
        {
            return PlayerPrefs.GetInt(PrefixAdProgress + floorId, 0);
        }

        public static int AddFloorAdProgress(string floorId)
        {
            int next = GetFloorAdProgress(floorId) + 1;
            PlayerPrefs.SetInt(PrefixAdProgress + floorId, next);
            PlayerPrefs.Save();
            return next;
        }

        public static bool IsFloorUnlocked(FloorConfig config)
        {
            if (config == null) return false;
            if (config.requiredAdsToUnlock <= 0) return true;
            return GetFloorAdProgress(config.floorId) >= config.requiredAdsToUnlock;
        }

        public static bool IsFloorCleared(string floorId)
        {
            return PlayerPrefs.GetInt(PrefixFloorCleared + floorId, 0) == 1;
        }

        public static void MarkFloorCleared(string floorId)
        {
            PlayerPrefs.SetInt(PrefixFloorCleared + floorId, 1);
            PlayerPrefs.Save();
        }

        public static void ResetAllForDebug()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }
    }
}
