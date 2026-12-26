using UnityEngine;
using UnityEngine.EventSystems;

namespace AnomalyCorridor
{
    /// <summary>
    /// 手机右半屏滑屏视角控制区：记录单指滑动增量，支持多指同时移动+转视角。
    /// </summary>
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int _activePointerId = -999;
        private Vector2 _pendingDelta;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId == -999)
            {
                _activePointerId = eventData.pointerId;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                _pendingDelta += eventData.delta;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                _activePointerId = -999;
            }
        }

        private void OnDisable()
        {
            _activePointerId = -999;
            _pendingDelta = Vector2.zero;
        }

        public Vector2 ConsumeDelta()
        {
            Vector2 delta = _pendingDelta;
            _pendingDelta = Vector2.zero;
            return delta;
        }
    }
}
