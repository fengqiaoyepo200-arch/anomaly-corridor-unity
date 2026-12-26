using UnityEngine;
using UnityEngine.EventSystems;

namespace AnomalyCorridor
{
    /// <summary>
    /// 手机左半屏隐形/半透明虚拟摇杆：支持手指按下位置自动居中跟随，防误触。
    /// </summary>
    public class TouchJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform background;
        public RectTransform handle;
        public float handleRange = 75f;

        public Vector2 Direction { get; private set; }
        public bool IsPressed { get; private set; }

        private Vector2 _defaultBgPos;
        private Canvas _rootCanvas;

        private void Awake()
        {
            _rootCanvas = GetComponentInParent<Canvas>();
            if (background != null)
            {
                _defaultBgPos = background.anchoredPosition;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsPressed = true;
            if (background != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)transform, eventData.position, eventData.pressEventCamera, out Vector2 localPos))
            {
                background.anchoredPosition = localPos;
            }
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null) return;
            Camera uiCam = _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _rootCanvas.worldCamera
                : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background, eventData.position, uiCam, out Vector2 offset))
                return;

            Vector2 clamped = Vector2.ClampMagnitude(offset, handleRange);
            Direction = clamped / Mathf.Max(1f, handleRange);

            if (handle != null)
            {
                handle.anchoredPosition = clamped;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetJoystick();
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void ResetJoystick()
        {
            IsPressed = false;
            Direction = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (background != null) background.anchoredPosition = _defaultBgPos;
        }
    }
}
