using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 零外部音频资源依赖的程序化恐怖音效合成器：
    /// 拖入空项目立即拥有低频环境底噪、脚步声、动态心跳声、手电开关、拾取、开门、闪光定身与被抓惊吓音。
    /// 后期也可直接在 Inspector 中拖入自定义 AudioClip 覆盖对应音效。
    /// </summary>
    public class ProceduralHorrorAudio : MonoBehaviour
    {
        public static ProceduralHorrorAudio Instance { get; private set; }

        [Header("可选自定义覆盖音效（留空则自动程序化合成）")]
        public AudioClip customAmbientClip;
        public AudioClip customFootstepClip;
        public AudioClip customHeartbeatClip;
        public AudioClip customFlashlightClickClip;
        public AudioClip customPickupClip;
        public AudioClip customDoorClip;
        public AudioClip customFlashStunClip;
        public AudioClip customCaughtStingClip;
        public AudioClip customVictoryClip;

        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private AudioSource _heartbeatSource;

        private AudioClip _footstepClip;
        private AudioClip _heartbeatClip;
        private AudioClip _clickClip;
        private AudioClip _pickupClip;
        private AudioClip _doorClip;
        private AudioClip _stunClip;
        private AudioClip _caughtClip;
        private AudioClip _victoryClip;

        private float _heartbeatTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.volume = 0.22f;
            _ambientSource.spatialBlend = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 0.72f;

            _heartbeatSource = gameObject.AddComponent<AudioSource>();
            _heartbeatSource.spatialBlend = 0f;
            _heartbeatSource.volume = 0f;

            BuildAllClips();
        }

        private void Start()
        {
            if (_ambientSource.clip != null)
            {
                _ambientSource.Play();
            }
        }

        private void BuildAllClips()
        {
            _ambientSource.clip = customAmbientClip != null ? customAmbientClip : CreateAmbientDroneClip();
            _footstepClip = customFootstepClip != null ? customFootstepClip : CreateFootstepClip();
            _heartbeatClip = customHeartbeatClip != null ? customHeartbeatClip : CreateHeartbeatClip();
            _clickClip = customFlashlightClickClip != null ? customFlashlightClickClip : CreateClickClip();
            _pickupClip = customPickupClip != null ? customPickupClip : CreateChimeClip(660f, 990f, 0.28f);
            _doorClip = customDoorClip != null ? customDoorClip : CreateDoorCreakClip();
            _stunClip = customFlashStunClip != null ? customFlashStunClip : CreateFlashStunClip();
            _caughtClip = customCaughtStingClip != null ? customCaughtStingClip : CreateCaughtStingClip();
            _victoryClip = customVictoryClip != null ? customVictoryClip : CreateChimeClip(523.25f, 783.99f, 0.55f);
        }

        public void PlayFootstep(bool isSprinting)
        {
            if (_footstepClip == null) return;
            _sfxSource.pitch = Random.Range(isSprinting ? 1.02f : 0.85f, isSprinting ? 1.18f : 1.0f);
            _sfxSource.PlayOneShot(_footstepClip, isSprinting ? 0.55f : 0.30f);
        }

        public void PlayFlashlightClick()
        {
            if (_clickClip == null) return;
            _sfxSource.pitch = Random.Range(0.95f, 1.05f);
            _sfxSource.PlayOneShot(_clickClip, 0.55f);
        }

        public void PlayPickup()
        {
            if (_pickupClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_pickupClip, 0.65f);
        }

        public void PlayDoor()
        {
            if (_doorClip == null) return;
            _sfxSource.pitch = Random.Range(0.92f, 1.08f);
            _sfxSource.PlayOneShot(_doorClip, 0.60f);
        }

        public void PlayFlashStun()
        {
            if (_stunClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_stunClip, 0.80f);
        }

        public void PlayCaughtSting()
        {
            if (_caughtClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_caughtClip, 0.90f);
        }

        public void PlayVictory()
        {
            if (_victoryClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_victoryClip, 0.75f);
        }

        /// <summary>
        /// 根据怪物接近程度（0=安全，1=贴脸）动态驱动心跳频率与音量。
        /// </summary>
        public void UpdateDangerHeartbeat(float danger01)
        {
            if (_heartbeatClip == null || danger01 <= 0.05f)
            {
                _heartbeatTimer = 0f;
                return;
            }

            float interval = Mathf.Lerp(1.15f, 0.34f, danger01);
            _heartbeatTimer -= Time.deltaTime;
            if (_heartbeatTimer <= 0f)
            {
                _heartbeatTimer = interval;
                _heartbeatSource.volume = Mathf.Lerp(0.15f, 0.85f, danger01);
                _heartbeatSource.pitch = Mathf.Lerp(0.9f, 1.15f, danger01);
                _heartbeatSource.PlayOneShot(_heartbeatClip);
            }
        }

        private static AudioClip CreateAmbientDroneClip()
        {
            const int sr = 22050;
            int samples = sr * 4;
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float hum = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.35f
                          + Mathf.Sin(2f * Mathf.PI * 78.5f * t) * 0.22f
                          + Mathf.Sin(2f * Mathf.PI * 104f * t) * 0.10f;
                float slowMod = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                float noise = (Random.value * 2f - 1f) * 0.04f;
                data[i] = Mathf.Clamp(hum * slowMod + noise, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ProceduralAmbientDrone", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFootstepClip()
        {
            const int sr = 22050;
            int samples = (int)(sr * 0.14f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 28f);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 55f, t / 0.14f) * t);
                float grit = (Random.value * 2f - 1f) * 0.45f;
                data[i] = Mathf.Clamp((thud * 0.7f + grit) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ProceduralFootstep", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateHeartbeatClip()
        {
            const int sr = 22050;
            int samples = (int)(sr * 0.32f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float beat1 = Mathf.Exp(-Mathf.Pow((t - 0.05f) * 32f, 2f)) * Mathf.Sin(2f * Mathf.PI * 62f * t);
                float beat2 = Mathf.Exp(-Mathf.Pow((t - 0.17f) * 36f, 2f)) * Mathf.Sin(2f * Mathf.PI * 54f * t) * 0.78f;
                data[i] = Mathf.Clamp((beat1 + beat2) * 1.15f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ProceduralHeartbeat", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateClickClip()
        {
            const int sr = 22050;
            int samples = (int)(sr * 0.05f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 95f);
                data[i] = Mathf.Clamp(((Random.value * 2f - 1f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1600f * t) * 0.5f) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ProceduralClick", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChimeClip(float freqA, float freqB, float duration)
        {
            const int sr = 22050;
            int samples = (int)(sr * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 5f);
                float freq = t < duration * 0.45f ? freqA : freqB;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.6f;
            }
            AudioClip clip = AudioClip.Create("ProceduralChime", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDoorCreakClip()
        {
            const int sr = 22050;
            int samples = (int)(sr * 0.42f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Sin(Mathf.PI * (t / 0.42f));
                float freq = Mathf.Lerp(180f, 340f, t / 0.42f) + Mathf.Sin(t * 45f) * 18f;
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.45f + (Random.value * 2f - 1f) * 0.15f;
                data[i] = Mathf.Clamp(wave * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ProceduralDoor", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFlashStunClip()
        {
            const int sr = 22050;
            int samples = (int)(sr * 0.5f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 6.5f);
                float freq = Mathf.Lerp(2600f, 420f, t / 0.5f);
                data[i] = Mathf.Clamp((Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f + (Random.value * 2f - 1f) * 0.35f) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ProceduralFlashStun", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCaughtStingClip()
        {
            const int sr = 22050;
            int samples = (int)(sr * 0.85f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 3.2f);
                float chord = Mathf.Sin(2f * Mathf.PI * 110f * t)
                            + Mathf.Sin(2f * Mathf.PI * 117f * t)
                            + Mathf.Sin(2f * Mathf.PI * 311f * t) * 0.7f
                            + (Random.value * 2f - 1f) * 0.45f;
                data[i] = Mathf.Clamp(chord * 0.35f * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ProceduralCaughtSting", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
