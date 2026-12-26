using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace AnomalyCorridor
{
    /// <summary>
    /// PC（WASD+鼠标）与手机（虚拟摇杆+右半屏滑屏）双端兼容第一人称控制器。
    /// 内置蹲下静音、跑步噪音广播、镜头轻微呼吸晃动与防穿墙重力。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("移动参数")]
        public float walkSpeed = 3.4f;
        public float sprintSpeed = 5.2f;
        public float crouchSpeed = 1.9f;
        public float gravity = -18f;

        [Header("视角参数")]
        public Transform cameraPivot;
        public float minPitch = -70f;
        public float maxPitch = 75f;
        public float standEyeHeight = 1.62f;
        public float crouchEyeHeight = 1.02f;

        [Header("触控引用（由一键生成工具自动绑定）")]
        public TouchJoystick moveJoystick;
        public TouchLookArea lookArea;

        public bool IsCrouching { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool ControlsEnabled { get; set; } = true;

        /// <summary>
        /// 噪音事件：(世界坐标, 噪音传播半径)
        /// </summary>
        public static event Action<Vector3, float> OnNoiseEmitted;

        private CharacterController _cc;
        private float _pitch;
        private float _verticalVelocity;
        private float _stepTimer;
        private float _bobPhase;

        public static void EmitNoise(Vector3 position, float radius)
        {
            OnNoiseEmitted?.Invoke(position, radius);
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (!ControlsEnabled || Time.timeScale <= 0.001f) return;

            HandleDesktopCursorToggle();
            HandleLook();
            HandleMovement();
            HandleHeadBobAndFootsteps();
        }

        public void ToggleCrouch()
        {
            IsCrouching = !IsCrouching;
        }

        public void TeleportTo(Vector3 pos, Quaternion rot)
        {
            _cc.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            _verticalVelocity = 0f;
            _pitch = 0f;
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.identity;
            }
            _cc.enabled = true;
        }

        private void HandleDesktopCursorToggle()
        {
#if UNITY_STANDALONE || UNITY_EDITOR || UNITY_WEBGL
            if (Application.isMobilePlatform) return;

            if (WasEscapePressed())
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
#endif
        }

        private void HandleLook()
        {
            float sens = SaveManager.LookSensitivity;
            Vector2 lookDelta = Vector2.zero;

            if (lookArea != null)
            {
                lookDelta += lookArea.ConsumeDelta() * sens;
            }

            if (!Application.isMobilePlatform)
            {
                bool rightHeldOrLocked = Cursor.lockState == CursorLockMode.Locked || IsRightMouseHeld();
                if (rightHeldOrLocked)
                {
                    lookDelta += ReadMouseDelta() * (sens * 8.5f);
                }
            }

            if (lookDelta.sqrMagnitude > 0.0001f)
            {
                transform.Rotate(Vector3.up, lookDelta.x);
                _pitch = Mathf.Clamp(_pitch - lookDelta.y, minPitch, maxPitch);
                if (cameraPivot != null)
                {
                    cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                }
            }
        }

        private void HandleMovement()
        {
            Vector2 input = Vector2.zero;
            bool sprintInput = false;

            if (moveJoystick != null && moveJoystick.Direction.sqrMagnitude > 0.01f)
            {
                input = moveJoystick.Direction;
                sprintInput = input.magnitude > 0.88f;
            }

            if (!Application.isMobilePlatform)
            {
                Vector2 kb = ReadKeyboardMove();
                if (kb.sqrMagnitude > 0.01f)
                {
                    input = Vector2.ClampMagnitude(kb, 1f);
                }
                if (IsSprintKeyHeld()) sprintInput = true;
                if (WasCrouchPressed()) ToggleCrouch();
            }

            IsMoving = input.sqrMagnitude > 0.04f;
            IsSprinting = IsMoving && sprintInput && !IsCrouching;

            float targetSpeed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
            Vector3 moveDir = transform.right * input.x + transform.forward * input.y;
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            if (_cc.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDir * targetSpeed;
            velocity.y = _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);

            // 平滑过渡站立/蹲下视角高度
            if (cameraPivot != null)
            {
                float targetEye = IsCrouching ? crouchEyeHeight : standEyeHeight;
                Vector3 lp = cameraPivot.localPosition;
                lp.y = Mathf.Lerp(lp.y, targetEye, Time.deltaTime * 10f);
                cameraPivot.localPosition = lp;
            }
        }

        private void HandleHeadBobAndFootsteps()
        {
            if (!IsMoving || !_cc.isGrounded)
            {
                _stepTimer = 0.12f;
                return;
            }

            float stepInterval = IsCrouching ? 0.68f : (IsSprinting ? 0.34f : 0.48f);
            _stepTimer -= Time.deltaTime;
            _bobPhase += Time.deltaTime * (IsSprinting ? 13f : 8.5f);

            if (cameraPivot != null)
            {
                Vector3 lp = cameraPivot.localPosition;
                lp.x = Mathf.Sin(_bobPhase * 0.5f) * (IsCrouching ? 0.015f : 0.03f);
                cameraPivot.localPosition = lp;
            }

            if (_stepTimer <= 0f)
            {
                _stepTimer = stepInterval;
                ProceduralHorrorAudio.Instance?.PlayFootstep(IsSprinting);

                if (!IsCrouching)
                {
                    EmitNoise(transform.position, IsSprinting ? 12.5f : 5.5f);
                }
            }
        }

        private static Vector2 ReadKeyboardMove()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                    - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                    - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        private static Vector2 ReadMouseDelta()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var mouse = Mouse.current;
            return mouse != null ? mouse.delta.ReadValue() * 0.1f : Vector2.zero;
#else
            return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
        }

        private static bool IsRightMouseHeld()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }

        private static bool IsSprintKeyHeld()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
            return Input.GetKey(KeyCode.LeftShift);
#endif
        }

        private static bool WasCrouchPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.C);
#endif
        }

        private static bool WasEscapePressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
