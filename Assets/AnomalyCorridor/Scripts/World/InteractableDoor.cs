using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 可开关房门：平滑旋转开合，开门会产生声音吸引附近的黑影怪物。
    /// </summary>
    public class InteractableDoor : InteractableBase
    {
        public Transform hingePivot;
        public float openAngle = 92f;
        public float openSpeed = 5.5f;
        public float noiseRadius = 9.5f;

        private bool _isOpen;
        private float _currentAngle;

        private void Start()
        {
            if (hingePivot == null) hingePivot = transform;
            UpdatePrompt();
        }

        private void Update()
        {
            float target = _isOpen ? openAngle : 0f;
            if (Mathf.Abs(_currentAngle - target) > 0.1f)
            {
                _currentAngle = Mathf.Lerp(_currentAngle, target, Time.deltaTime * openSpeed);
                hingePivot.localRotation = Quaternion.Euler(0f, _currentAngle, 0f);
            }
        }

        public override void Interact(GameObject interactor)
        {
            _isOpen = !_isOpen;
            UpdatePrompt();
            ProceduralHorrorAudio.Instance?.PlayDoor();
            FirstPersonController.EmitNoise(transform.position, noiseRadius);
        }

        private void UpdatePrompt()
        {
            promptText = _isOpen ? "关门" : "推开门";
        }
    }
}
