using UnityEngine;
using UnityEngine.InputSystem;
using LifeEverySecond.Simulation.World;
using LifeEverySecond.Unity.Audio;
using LifeEverySecond.Unity.Character;
using LifeEverySecond.Unity.Core;

namespace LifeEverySecond.Unity.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        public float walkSpeed = 4.2f;
        public float runSpeed = 7.4f;
        public float rotationSpeed = 12f;
        public float jumpHeight = 1.15f;
        public float gravity = -19.62f;

        [Header("References")]
        public Transform cameraTransform;

        private CharacterController _cc;
        private CharacterVisualPresenter _presenter;
        private Vector3 _velocity;
        private bool _isGrounded;

        private InputAction _moveAction;
        private InputAction _sprintAction;
        private InputAction _jumpAction;
        private InputAction _interactAction;
        private InputAction _pauseAction;
        private InputAction _vehicleAction;

        // Mobile Touch Override Hooks
        private Vector2 _virtualMove;
        private bool _virtualSprint;
        private bool _virtualJumpQueued;

        public bool ControlsEnabled { get; set; }

        public event System.Action OnInteractPressed;
        public event System.Action OnPausePressed;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _cc.height = 1.55f;
            _cc.radius = 0.34f;
            _cc.center = new Vector3(0f, 0.78f, 0f);

            SetupInputActions();
            EnsureVisualModel();
        }

        private void SetupInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _sprintAction = new InputAction("Sprint", InputActionType.Button);
            _sprintAction.AddBinding("<Keyboard>/leftShift");
            _sprintAction.AddBinding("<Gamepad>/leftStickPress");

            _jumpAction = new InputAction("Jump", InputActionType.Button);
            _jumpAction.AddBinding("<Keyboard>/space");
            _jumpAction.AddBinding("<Gamepad>/buttonSouth");

            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Gamepad>/buttonWest");

            _pauseAction = new InputAction("Pause", InputActionType.Button);
            _pauseAction.AddBinding("<Keyboard>/escape");
            _pauseAction.AddBinding("<Gamepad>/start");

            _vehicleAction = new InputAction("Vehicle", InputActionType.Button);
            _vehicleAction.AddBinding("<Keyboard>/v");

            _interactAction.performed += HandleInteractAction;
            _pauseAction.performed += HandlePauseAction;
            _vehicleAction.performed += HandleVehicleAction;
        }

        private void HandleInteractAction(InputAction.CallbackContext ctx)
        {
            if (ControlsEnabled && OnInteractPressed != null)
            {
                if (_presenter != null) _presenter.CurrentState = CharacterAnimState.Interact;
                OnInteractPressed.Invoke();
            }
        }

        private void HandlePauseAction(InputAction.CallbackContext ctx)
        {
            if (OnPausePressed != null)
            {
                OnPausePressed.Invoke();
            }
        }

        private void HandleVehicleAction(InputAction.CallbackContext ctx)
        {
            var gm = GameManager.Instance;
            if (!ControlsEnabled || gm == null || gm.Simulation == null) return;
            bool active = gm.Simulation.World.ToggleVehicleActive();
            if (gm.uiManager != null)
            {
                string msg = gm.Simulation.World.EquippedVehicle == VehicleType.None
                    ? "Visit Gupta/City Shop or Career menu to buy a Bicycle or Scooter."
                    : (active ? "Mounted " + gm.Simulation.World.EquippedVehicle : "Dismounted vehicle.");
                gm.uiManager.ShowNotificationToast(msg);
            }
        }

        private void OnEnable()
        {
            if (_moveAction != null) _moveAction.Enable();
            if (_sprintAction != null) _sprintAction.Enable();
            if (_jumpAction != null) _jumpAction.Enable();
            if (_interactAction != null) _interactAction.Enable();
            if (_pauseAction != null) _pauseAction.Enable();
            if (_vehicleAction != null) _vehicleAction.Enable();
        }

        private void OnDisable()
        {
            if (_moveAction != null) _moveAction.Disable();
            if (_sprintAction != null) _sprintAction.Disable();
            if (_jumpAction != null) _jumpAction.Disable();
            if (_interactAction != null) _interactAction.Disable();
            if (_pauseAction != null) _pauseAction.Disable();
            if (_vehicleAction != null) _vehicleAction.Disable();
        }

        private void OnDestroy()
        {
            if (_interactAction != null) _interactAction.performed -= HandleInteractAction;
            if (_pauseAction != null) _pauseAction.performed -= HandlePauseAction;
            if (_vehicleAction != null) _vehicleAction.performed -= HandleVehicleAction;

            if (_moveAction != null) _moveAction.Dispose();
            if (_sprintAction != null) _sprintAction.Dispose();
            if (_jumpAction != null) _jumpAction.Dispose();
            if (_interactAction != null) _interactAction.Dispose();
            if (_pauseAction != null) _pauseAction.Dispose();
            if (_vehicleAction != null) _vehicleAction.Dispose();
        }

        public void SetVirtualMoveInput(Vector2 move, bool sprint = false)
        {
            _virtualMove = move;
            _virtualSprint = sprint;
        }

        public void SetVirtualSprint(bool sprint)
        {
            _virtualSprint = sprint;
        }

        public void TriggerVirtualJump()
        {
            _virtualJumpQueued = true;
        }

        public void TriggerVirtualInteract()
        {
            if (ControlsEnabled && OnInteractPressed != null)
            {
                if (_presenter != null) _presenter.CurrentState = CharacterAnimState.Interact;
                OnInteractPressed.Invoke();
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Simulation == null) return;

            if (_presenter != null)
            {
                _presenter.ApplyAgeStageVisuals(gm.Simulation.LifeCycle.AgeYears);
            }

            if (!ControlsEnabled || !gm.Simulation.LifeCycle.CanWalkWorld)
            {
                gm.Simulation.IsPlayerRunning = false;
                if (_presenter != null) _presenter.TickAnimation(Time.deltaTime, 0f);
                return;
            }

            _isGrounded = _cc.isGrounded;
            if (_isGrounded && _velocity.y < 0f)
            {
                _velocity.y = -2f;
            }

            Vector2 moveInput = _moveAction.ReadValue<Vector2>();
            if (_virtualMove.sqrMagnitude > 0.01f)
            {
                moveInput = _virtualMove;
            }

            bool isSprinting = _sprintAction.IsPressed() || _virtualSprint;
            bool canSprint = !gm.Simulation.Needs.IsExhausted;
            bool runningNow = isSprinting && canSprint && moveInput.sqrMagnitude > 0.05f;
            gm.Simulation.IsPlayerRunning = runningNow;

            float speedMultiplier = gm.Simulation.Health.MovementSpeedMultiplier
                                  * gm.Simulation.Needs.GetMovementSpeedModifier(gm.Simulation.LifeCycle.AgeYears)
                                  * gm.Simulation.World.GetVehicleSpeedMultiplier();
            float targetSpeed = (runningNow ? runSpeed : walkSpeed) * speedMultiplier;

            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;
            if (cameraTransform != null)
            {
                camForward = Vector3.Scale(cameraTransform.forward, new Vector3(1f, 0f, 1f)).normalized;
                camRight = Vector3.Scale(cameraTransform.right, new Vector3(1f, 0f, 1f)).normalized;
                if (camForward.sqrMagnitude < 0.001f) camForward = Vector3.forward;
                if (camRight.sqrMagnitude < 0.001f) camRight = Vector3.right;
            }

            Vector3 moveDir = (camForward * moveInput.y + camRight * moveInput.x);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            _cc.Move(moveDir * targetSpeed * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            bool wantJump = _jumpAction.WasPressedThisFrame() || _virtualJumpQueued;
            _virtualJumpQueued = false;
            if (wantJump && _isGrounded)
            {
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (_presenter != null) _presenter.CurrentState = CharacterAnimState.Jump;
            }

            _velocity.y += gravity * Time.deltaTime;
            _cc.Move(_velocity * Time.deltaTime);

            float currentHorizSpeed = moveDir.magnitude * targetSpeed;
            if (_presenter != null)
            {
                _presenter.TickAnimation(Time.deltaTime, currentHorizSpeed);
            }
            if (_isGrounded && AudioManager.Instance != null)
            {
                AudioManager.Instance.NotifyFootstep(currentHorizSpeed, Time.deltaTime);
            }

            gm.Simulation.World.UpdatePlayerZone(
                new WorldPosition(transform.position.x, transform.position.y, transform.position.z),
                false
            );
        }

        private void EnsureVisualModel()
        {
            if (_presenter != null) return;
            _presenter = gameObject.AddComponent<CharacterVisualPresenter>();
            _presenter.Configure(
                new Color(0.18f, 0.45f, 0.82f),
                new Color(0.84f, 0.66f, 0.52f),
                new Color(0.14f, 0.17f, 0.24f),
                true,
                10
            );
        }
    }
}
