using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 悬疑微恐氛围灵魂：老旧荧光灯管偶发电压不稳闪烁（极低性能消耗，兼容移动端 60fps）。
    /// </summary>
    public class FlickeringLight : MonoBehaviour
    {
        public Light targetLight;
        public Renderer tubeRenderer;
        public float baseIntensity = 1.6f;
        [Range(0f, 1f)]
        public float flickerChance = 0.08f;

        private float _timer;
        private bool _isDimmed;

        private void Awake()
        {
            if (targetLight == null) targetLight = GetComponent<Light>();
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            if (_isDimmed)
            {
                _isDimmed = false;
                _timer = Random.Range(1.2f, 4.5f);
                SetEmission(baseIntensity);
            }
            else if (Random.value < flickerChance)
            {
                _isDimmed = true;
                _timer = Random.Range(0.05f, 0.18f);
                SetEmission(baseIntensity * Random.Range(0.12f, 0.35f));
            }
            else
            {
                _timer = Random.Range(0.25f, 0.8f);
            }
        }

        private void SetEmission(float intensity)
        {
            if (targetLight != null)
            {
                targetLight.intensity = intensity;
            }
            if (tubeRenderer != null && tubeRenderer.material != null && tubeRenderer.material.HasProperty("_EmissionColor"))
            {
                Color c = targetLight != null ? targetLight.color : Color.white;
                tubeRenderer.material.SetColor("_EmissionColor", c * (intensity * 0.9f));
            }
        }
    }
}
