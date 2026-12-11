using UnityEngine;
using UnityEngine.InputSystem;
using LifeEverySecond.Simulation.World;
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
        private Vector3 _velocity;
        private bool _isGrounded;

        // Unity Input System runtime actions (also ready for mobile virtual controls)
        private InputAction _moveAction;
        private InputAction _sprintAction;
        private InputAction _jumpAction;
        private InputAction _interactAction;
        private InputAction _pauseAction;

        // Future Mobile Touch Override Hooks
        private Vector2 _virtualMove;
        private bool _virtualSprint;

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

            _sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");

            _interactAction.performed += ctx =>
            {
                if (ControlsEnabled && OnInteractPressed != null)
                {
                    OnInteractPressed.Invoke();
                }
            };

            _pauseAction.performed += ctx =>
            {
                if (OnPausePressed != null)
                {
                    OnPausePressed.Invoke();
                }
            };
        }

        private void OnEnable()
        {
            if (_moveAction != null) _moveAction.Enable();
            if (_sprintAction != null) _sprintAction.Enable();
            if (_jumpAction != null) _jumpAction.Enable();
            if (_interactAction != null) _interactAction.Enable();
            if (_pauseAction != null) _pauseAction.Enable();
        }

        private void OnDisable()
        {
            if (_moveAction != null) _moveAction.Disable();
            if (_sprintAction != null) _sprintAction.Disable();
            if (_jumpAction != null) _jumpAction.Disable();
            if (_interactAction != null) _interactAction.Disable();
            if (_pauseAction != null) _pauseAction.Disable();
        }

        public void SetVirtualMoveInput(Vector2 move, bool sprint = false)
        {
            _virtualMove = move;
            _virtualSprint = sprint;
        }

        public void TriggerVirtualInteract()
        {
            if (ControlsEnabled && OnInteractPressed != null)
                OnInteractPressed.Invoke();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Simulation == null) return;

            if (!ControlsEnabled || !gm.Simulation.LifeCycle.CanWalkWorld)
            {
                gm.Simulation.IsPlayerRunning = false;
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

            float speedMultiplier = gm.Simulation.Health.MovementSpeedMultiplier;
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

            if (_jumpAction.WasPressedThisFrame() && _isGrounded)
            {
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            _velocity.y += gravity * Time.deltaTime;
            _cc.Move(_velocity * Time.deltaTime);

            // Sync position & age scale into Simulation
            UpdateAgeVisualScale(gm.Simulation.LifeCycle.AgeYears);
            gm.Simulation.World.UpdatePlayerZone(
                new WorldPosition(transform.position.x, transform.position.y, transform.position.z),
                false
            );
        }

        private void UpdateAgeVisualScale(int ageYears)
        {
            float heightScale = ageYears < 6 ? 0.72f : (ageYears < 13 ? 0.86f : 1.0f);
            transform.localScale = new Vector3(heightScale, heightScale, heightScale);
        }

        private void EnsureVisualModel()
        {
            if (transform.childCount > 0) return;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BodyMesh";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.65f, 0.55f);
            SetColor(body, new Color(0.18f, 0.45f, 0.82f));

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "HeadMesh";
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.52f, 0f);
            head.transform.localScale = new Vector3(0.36f, 0.36f, 0.36f);
            SetColor(head, new Color(0.84f, 0.66f, 0.52f));

            var backpack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backpack.name = "BackpackMesh";
            Destroy(backpack.GetComponent<Collider>());
            backpack.transform.SetParent(transform, false);
            backpack.transform.localPosition = new Vector3(0f, 0.96f, -0.26f);
            backpack.transform.localScale = new Vector3(0.36f, 0.44f, 0.18f);
            SetColor(backpack, new Color(0.85f, 0.35f, 0.16f));
        }

        private static void SetColor(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    r.material = new Material(shader);
                    r.material.color = c;
                }
            }
        }
    }
}
