using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace AnomalyCorridor
{
    /// <summary>
    /// 屏幕中心准星射线交互检测：检测门、门禁卡、逃生门并驱动手机端交互按钮提示。
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera playerCamera;
        public float interactDistance = 3.2f;

        public InteractableBase CurrentTarget { get; private set; }

        private void Update()
        {
            if (Time.timeScale <= 0.001f || playerCamera == null)
            {
                CurrentTarget = null;
                return;
            }

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
            {
                InteractableBase candidate = hit.collider.GetComponentInParent<InteractableBase>();
                CurrentTarget = (candidate != null && candidate.CanInteract()) ? candidate : null;
            }
            else
            {
                CurrentTarget = null;
            }

            if (!Application.isMobilePlatform && CurrentTarget != null && WasInteractKeyPressed())
            {
                TriggerInteract();
            }
        }

        public void TriggerInteract()
        {
            if (CurrentTarget != null && CurrentTarget.CanInteract())
            {
                CurrentTarget.Interact(gameObject);
            }
        }

        private static bool WasInteractKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }
    }
}
