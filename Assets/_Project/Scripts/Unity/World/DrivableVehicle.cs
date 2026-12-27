using UnityEngine;
using UnityEngine.InputSystem;
using LifeEverySecond.Simulation.Tasks;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.World
{
    /// <summary>
    /// Physics-driven vehicle controller using Rigidbody momentum, collision response,
    /// lateral tire grip damping, spinning/steering wheel visuals, rotating steering wheel,
    /// and obstacle-checked safe exit.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(Rigidbody))]
    public class DrivableVehicle : MonoBehaviour, IInteractable
    {
        public string vehicleDisplayName = "Navjeevan Hatchback";
        public float maxForwardSpeed = 16.0f;
        public float maxReverseSpeed = 6.5f;
        public float engineForce = 12.0f;
        public float brakeForce = 20.0f;
        public float turnRateDeg = 66.0f;
        public float lateralGrip = 7.5f;

        public Transform steeringWheelTransform;
        public Transform[] wheelTransforms = new Transform[0];

        private Rigidbody _rb;
        private bool _isOccupied;
        private float _steerInput;
        private float _throttleInput;
        private float _wheelSpinAngle;
        private PlayerController _driver;
        private ThirdPersonCameraController _cam;
        private Transform _prevCamTarget;
        private float _prevCamDist;
        private bool _justEntered;

        public bool IsOccupied { get { return _isOccupied; } }
        public float CurrentSpeedKmh { get { return _rb != null ? _rb.linearVelocity.magnitude * 3.6f : 0f; } }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 1150f;
            _rb.linearDamping = 0.65f;
            _rb.angularDamping = 4.5f;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        public string GetInteractionPrompt()
        {
            return _isOccupied
                ? "Exit " + vehicleDisplayName + " [E]"
                : "Drive " + vehicleDisplayName + " [E]";
        }

        public void Interact(GameManager gm, UIManager ui)
        {
            if (!_isOccupied)
            {
                EnterVehicle(gm, ui);
            }
            else
            {
                ExitVehicle(ui);
            }
        }

        private void EnterVehicle(GameManager gm, UIManager ui)
        {
            if (gm == null || gm.playerController == null) return;
            _driver = gm.playerController;
            _cam = gm.cameraController;
            _isOccupied = true;
            _justEntered = true;
            _steerInput = 0f;
            _throttleInput = 0f;

            var cc = _driver.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _driver.ControlsEnabled = false;
            _driver.transform.SetParent(transform, false);
            _driver.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            _driver.gameObject.SetActive(false);

            if (_cam != null)
            {
                _prevCamTarget = _cam.target;
                _prevCamDist = _cam.distance;
                _cam.target = transform;
                _cam.distance = 8.0f;
                _cam.OrbitEnabled = true;
            }

            if (gm.Simulation != null)
            {
                gm.Simulation.ReportTaskAction(TaskActionKind.DriveVehicle, 1);
            }
            if (ui != null)
            {
                ui.ShowNotificationToast("Driving " + vehicleDisplayName + " — WASD to drive, Space handbrake, [E] exit.");
            }
        }

        private void ExitVehicle(UIManager ui)
        {
            _isOccupied = false;
            _steerInput = 0f;
            _throttleInput = 0f;

            if (_driver != null)
            {
                _driver.transform.SetParent(null, true);
                Vector3 exitPos = FindSafeExitPosition();
                _driver.transform.position = exitPos;
                _driver.gameObject.SetActive(true);
                var cc = _driver.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = true;
                _driver.ControlsEnabled = true;
            }

            if (_cam != null && _prevCamTarget != null)
            {
                _cam.target = _prevCamTarget;
                _cam.distance = _prevCamDist > 0.5f ? _prevCamDist : 5.2f;
            }

            if (ui != null)
            {
                ui.ShowNotificationToast("Parked & exited " + vehicleDisplayName + ".");
            }
            _driver = null;
        }

        private Vector3 FindSafeExitPosition()
        {
            Vector3[] candidates = new Vector3[]
            {
                transform.position - transform.right * 2.1f + Vector3.up * 0.2f,
                transform.position + transform.right * 2.1f + Vector3.up * 0.2f,
                transform.position - transform.forward * 2.8f + Vector3.up * 0.2f,
                transform.position + Vector3.up * 1.8f
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                Vector3 p = candidates[i];
                if (!Physics.CheckCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.4f, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    return p;
                }
            }
            return candidates[candidates.Length - 1];
        }

        private void Update()
        {
            if (!_isOccupied)
            {
                _throttleInput = 0f;
                _steerInput = 0f;
                return;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (_justEntered)
            {
                _justEntered = false;
                return;
            }

            if (kb.eKey.wasPressedThisFrame)
            {
                var ui = GameManager.Instance != null ? GameManager.Instance.uiManager : null;
                ExitVehicle(ui);
                return;
            }

            float throttle = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
            _throttleInput = throttle;

            float steer = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
            _steerInput = steer;

            // Update visual wheel spin & steering wheel angle
            float fwdSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            _wheelSpinAngle += (fwdSpeed / 0.28f) * Mathf.Rad2Deg * Time.deltaTime;
            for (int i = 0; i < wheelTransforms.Length; i++)
            {
                if (wheelTransforms[i] == null) continue;
                bool isFront = i < 2;
                float steerYaw = isFront ? _steerInput * 26f : 0f;
                wheelTransforms[i].localRotation = Quaternion.Euler(_wheelSpinAngle, steerYaw, 90f);
            }
            if (steeringWheelTransform != null)
            {
                steeringWheelTransform.localRotation = Quaternion.Euler(70f, 0f, -_steerInput * 95f);
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            // Clamp within city boundaries gently
            Vector3 p = _rb.position;
            if (Mathf.Abs(p.x) > 72f || Mathf.Abs(p.z) > 72f)
            {
                p.x = Mathf.Clamp(p.x, -72f, 72f);
                p.z = Mathf.Clamp(p.z, -72f, 72f);
                _rb.position = p;
                _rb.linearVelocity *= 0.2f;
            }

            Vector3 localVel = transform.InverseTransformDirection(_rb.linearVelocity);
            float forwardSpeed = localVel.z;

            // Lateral tire grip eliminates sideways ice-skating
            localVel.x = Mathf.Lerp(localVel.x, 0f, lateralGrip * Time.fixedDeltaTime);

            bool handbrake = _isOccupied && Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            if (_isOccupied && !handbrake)
            {
                if (_throttleInput > 0.01f)
                {
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, maxForwardSpeed, engineForce * Time.fixedDeltaTime);
                }
                else if (_throttleInput < -0.01f)
                {
                    float decel = forwardSpeed > 0.5f ? brakeForce : engineForce * 0.7f;
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, -maxReverseSpeed, decel * Time.fixedDeltaTime);
                }
                else
                {
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, 3.8f * Time.fixedDeltaTime);
                }

                if (Mathf.Abs(forwardSpeed) > 0.25f && Mathf.Abs(_steerInput) > 0.01f)
                {
                    float dirSign = forwardSpeed >= 0f ? 1f : -1f;
                    float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 4.0f);
                    float yawDelta = _steerInput * turnRateDeg * dirSign * speedFactor * Time.fixedDeltaTime;
                    _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
                }
            }
            else
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, (handbrake ? brakeForce * 1.2f : 5.5f) * Time.fixedDeltaTime);
            }

            localVel.z = forwardSpeed;
            _rb.linearVelocity = transform.TransformDirection(localVel);
        }
    }
}
