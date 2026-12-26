using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace AnomalyCorridor
{
    /// <summary>
    /// 手机手电筒与强光定身弹控制器：
    /// - 开关手电筒（开灯提高怪物可视距离，电量缓慢消耗并在关灯时缓慢恢复）；
    /// - 闪光定身弹（可通过激励视频领取，瞬间强光致盲并定身黑影怪物 8 秒）。
    /// </summary>
    public class FlashlightController : MonoBehaviour
    {
        public Light spotLight;
        public float baseIntensity = 4.2f;
        public float drainPerSecond = 2.6f;
        public float rechargePerSecond = 4.5f;

        public bool IsLightOn { get; private set; } = true;
        public float Battery01 { get; private set; } = 1f;
        public int FlashStunCharges { get; private set; } = 1;

        private Coroutine _flashBurstRoutine;

        private void Start()
        {
            ApplyLightState();
        }

        private void Update()
        {
            if (Time.timeScale <= 0.001f) return;

            if (!Application.isMobilePlatform)
            {
                if (WasFlashlightKeyPressed()) ToggleFlashlight();
                if (WasStunKeyPressed()) TryUseFlashStun();
            }

            if (IsLightOn)
            {
                Battery01 = Mathf.Max(0f, Battery01 - (drainPerSecond * 0.01f) * Time.deltaTime);
                if (Battery01 <= 0.001f)
                {
                    IsLightOn = false;
                    ApplyLightState();
                }
                else if (spotLight != null && _flashBurstRoutine == null)
                {
                    // 低电量时轻微闪烁提示紧张感
                    float lowFlicker = Battery01 < 0.18f
                        ? (0.55f + 0.45f * Mathf.PerlinNoise(Time.time * 18f, 0f))
                        : 1f;
                    spotLight.intensity = baseIntensity * lowFlicker;
                }
            }
            else
            {
                Battery01 = Mathf.Min(1f, Battery01 + (rechargePerSecond * 0.01f) * Time.deltaTime);
            }
        }

        public void ToggleFlashlight()
        {
            if (!IsLightOn && Battery01 < 0.05f) return;
            IsLightOn = !IsLightOn;
            ProceduralHorrorAudio.Instance?.PlayFlashlightClick();
            ApplyLightState();
        }

        public void RefillBattery()
        {
            Battery01 = 1f;
            IsLightOn = true;
            ApplyLightState();
        }

        public void AddFlashStunCharge(int count = 1)
        {
            FlashStunCharges += Mathf.Max(1, count);
        }

        /// <summary>
        /// 释放强光定身弹：瞬间照亮走廊并定身怪物 8 秒。
        /// </summary>
        public bool TryUseFlashStun()
        {
            if (FlashStunCharges <= 0)
            {
                GameManager.Instance?.ShowToast("强光定身弹已用完！点击右上角看广告可免费领取");
                return false;
            }

            FlashStunCharges--;
            ProceduralHorrorAudio.Instance?.PlayFlashStun();

            if (_flashBurstRoutine != null) StopCoroutine(_flashBurstRoutine);
            _flashBurstRoutine = StartCoroutine(FlashBurstEffect());

            ShadowMonsterAI monster = UIRuntimeHelper.FindSceneObject<ShadowMonsterAI>();
            if (monster != null)
            {
                monster.Stun(8f);
                GameManager.Instance?.ShowToast("强光命中！黑影已定身 8 秒，快撤离！");
            }
            else
            {
                GameManager.Instance?.ShowToast("已释放强光定身弹！");
            }

            return true;
        }

        private IEnumerator FlashBurstEffect()
        {
            if (spotLight != null)
            {
                bool prevEnabled = spotLight.enabled;
                float prevAngle = spotLight.spotAngle;
                float prevRange = spotLight.range;

                spotLight.enabled = true;
                spotLight.intensity = baseIntensity * 4.5f;
                spotLight.spotAngle = 120f;
                spotLight.range = 28f;

                yield return new WaitForSeconds(0.28f);

                spotLight.spotAngle = prevAngle;
                spotLight.range = prevRange;
                spotLight.intensity = baseIntensity;
                spotLight.enabled = prevEnabled && IsLightOn;
            }
            _flashBurstRoutine = null;
        }

        private void ApplyLightState()
        {
            if (spotLight != null)
            {
                spotLight.enabled = IsLightOn;
                if (IsLightOn) spotLight.intensity = baseIntensity;
            }
        }

        private static bool WasFlashlightKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F);
#endif
        }

        private static bool WasStunKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Q);
#endif
        }
    }
}
