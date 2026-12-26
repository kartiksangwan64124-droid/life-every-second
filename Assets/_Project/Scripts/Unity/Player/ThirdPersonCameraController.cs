using UnityEngine;
using UnityEngine.InputSystem;

namespace LifeEverySecond.Unity.Player
{
    public class ThirdPersonCameraController : MonoBehaviour
    {
        public Transform target;
        public Vector3 targetOffset = new Vector3(0f, 1.35f, 0f);
        public float distance = 5.2f;
        public float minPitch = -20f;
        public float maxPitch = 65f;
        public float mouseSensitivity = 0.18f;
        public float followSmooth = 14f;
        public LayerMask collisionMask = ~0;

        private float _yaw = 0f;
        private float _pitch = 18f;
        private InputAction _lookAction;
        private InputAction _gamepadLookAction;
        private InputAction _scrollAction;
        private bool _orbitEnabled;
        private bool _cursorLockedMode;

        public bool OrbitEnabled
        {
            get { return _orbitEnabled; }
            set
            {
                _orbitEnabled = value;
                if (!value)
                {
                    _cursorLockedMode = false;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    ApplyCursorState();
                }
            }
        }

        public void ToggleCursorLockMode()
        {
            if (!_orbitEnabled) return;
            _cursorLockedMode = !_cursorLockedMode;
            ApplyCursorState();
        }

        private void ApplyCursorState()
        {
            Cursor.lockState = _cursorLockedMode ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !_cursorLockedMode;
        }

        private void Awake()
        {
            _lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            _gamepadLookAction = new InputAction("GamepadLook", InputActionType.Value, "<Gamepad>/rightStick");
            _scrollAction = new InputAction("Zoom", InputActionType.Value, "<Mouse>/scroll");
        }

        private void OnEnable()
        {
            if (_lookAction != null) _lookAction.Enable();
            if (_gamepadLookAction != null) _gamepadLookAction.Enable();
            if (_scrollAction != null) _scrollAction.Enable();
        }

        private void OnDisable()
        {
            if (_lookAction != null) _lookAction.Disable();
            if (_gamepadLookAction != null) _gamepadLookAction.Disable();
            if (_scrollAction != null) _scrollAction.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            if (_lookAction != null) _lookAction.Dispose();
            if (_gamepadLookAction != null) _gamepadLookAction.Dispose();
            if (_scrollAction != null) _scrollAction.Dispose();
        }

        public void AddVirtualLookDelta(Vector2 delta)
        {
            _yaw += delta.x * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (_orbitEnabled)
            {
                if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
                {
                    ToggleCursorLockMode();
                }

                bool rmbHeld = Mouse.current != null && Mouse.current.rightButton.isPressed;
                if (_cursorLockedMode || rmbHeld)
                {
                    Vector2 look = _lookAction.ReadValue<Vector2>();
                    _yaw += look.x * mouseSensitivity;
                    _pitch = Mathf.Clamp(_pitch - look.y * mouseSensitivity, minPitch, maxPitch);
                }

                Vector2 gpLook = _gamepadLookAction.ReadValue<Vector2>();
                if (gpLook.sqrMagnitude > 0.04f)
                {
                    _yaw += gpLook.x * 110f * Time.deltaTime;
                    _pitch = Mathf.Clamp(_pitch - gpLook.y * 85f * Time.deltaTime, minPitch, maxPitch);
                }

                Vector2 scroll = _scrollAction.ReadValue<Vector2>();
                if (Mathf.Abs(scroll.y) > 0.01f)
                {
                    distance = Mathf.Clamp(distance - Mathf.Sign(scroll.y) * 0.45f, 2.5f, 10f);
                }
            }

            Vector3 pivot = target.position + targetOffset;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredPos = pivot - (rot * Vector3.forward) * distance;

            RaycastHit hit;
            Vector3 dir = desiredPos - pivot;
            if (Physics.SphereCast(pivot, 0.22f, dir.normalized, out hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform != target && !hit.transform.IsChildOf(target))
                {
                    desiredPos = pivot + dir.normalized * Mathf.Max(1.0f, hit.distance - 0.15f);
                }
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, followSmooth * Time.deltaTime);
            transform.LookAt(pivot);
        }
    }
}
