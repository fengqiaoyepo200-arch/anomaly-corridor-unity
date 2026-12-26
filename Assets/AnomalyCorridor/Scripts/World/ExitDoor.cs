using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 逃生安全门：集齐本层全部门禁卡后可开启通关。
    /// </summary>
    public class ExitDoor : InteractableBase
    {
        public Light statusLight;
        public Renderer indicatorRenderer;

        private bool _unlockedVisualApplied;

        private void Update()
        {
            if (GameManager.Instance == null) return;
            bool ready = GameManager.Instance.AreAllKeycardsCollected;
            if (ready && !_unlockedVisualApplied)
            {
                _unlockedVisualApplied = true;
                ApplyIndicatorColor(new Color(0.15f, 0.95f, 0.40f));
            }
            else if (!ready && _unlockedVisualApplied)
            {
                _unlockedVisualApplied = false;
                ApplyIndicatorColor(new Color(0.95f, 0.20f, 0.18f));
            }
        }

        public override string GetPromptText()
        {
            if (GameManager.Instance != null && GameManager.Instance.AreAllKeycardsCollected)
            {
                return "打开逃生门（通关）";
            }
            int remain = GameManager.Instance != null ? GameManager.Instance.RemainingKeycards : 1;
            return $"逃生门已锁（还差 {remain} 张门禁卡）";
        }

        public override void Interact(GameObject interactor)
        {
            if (GameManager.Instance == null) return;

            if (GameManager.Instance.AreAllKeycardsCollected)
            {
                ProceduralHorrorAudio.Instance?.PlayVictory();
                GameManager.Instance.TriggerVictory();
            }
            else
            {
                ProceduralHorrorAudio.Instance?.PlayDoor();
                GameManager.Instance.ShowToast($"安全门未通电！还需要收集 {GameManager.Instance.RemainingKeycards} 张异常门禁卡");
            }
        }

        private void ApplyIndicatorColor(Color color)
        {
            if (statusLight != null) statusLight.color = color;
            if (indicatorRenderer != null && indicatorRenderer.material != null)
            {
                if (indicatorRenderer.material.HasProperty("_BaseColor"))
                    indicatorRenderer.material.SetColor("_BaseColor", color);
                if (indicatorRenderer.material.HasProperty("_Color"))
                    indicatorRenderer.material.SetColor("_Color", color);
                if (indicatorRenderer.material.HasProperty("_EmissionColor"))
                    indicatorRenderer.material.SetColor("_EmissionColor", color * 2.2f);
            }
        }
    }
}
