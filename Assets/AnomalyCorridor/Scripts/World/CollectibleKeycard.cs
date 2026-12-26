using System.Collections.Generic;
using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 可收集的目标道具（门禁卡 / 异常核心）：自带轻微悬浮旋转与微弱发光，便于在昏暗走廊辨识。
    /// </summary>
    public class CollectibleKeycard : InteractableBase
    {
        public static readonly List<CollectibleKeycard> ActiveKeycards = new List<CollectibleKeycard>();

        public string cardName = "异常门禁卡";
        public float bobSpeed = 2.4f;
        public float bobAmplitude = 0.08f;
        public float rotateSpeed = 55f;

        private Vector3 _baseLocalPos;
        private bool _collected;

        private void OnEnable()
        {
            if (!ActiveKeycards.Contains(this))
            {
                ActiveKeycards.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveKeycards.Remove(this);
        }

        private void Start()
        {
            _baseLocalPos = transform.localPosition;
            promptText = $"拾取 {cardName}";
        }

        private void Update()
        {
            if (_collected) return;
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            Vector3 p = _baseLocalPos;
            p.y += Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.localPosition = p;
        }

        public override bool CanInteract() => !_collected;

        public override void Interact(GameObject interactor)
        {
            if (_collected) return;
            _collected = true;
            ActiveKeycards.Remove(this);

            ProceduralHorrorAudio.Instance?.PlayPickup();
            GameManager.Instance?.NotifyKeycardCollected(cardName);
            gameObject.SetActive(false);
        }
    }
}
