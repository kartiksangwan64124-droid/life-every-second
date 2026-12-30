using UnityEngine;
using UnityEngine.InputSystem;
using LifeEverySecond.Simulation.Tasks;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.World
{
    /// <summary>
    /// Force-based Rigidbody vehicle controller with speed-dependent steering,
    /// aerodynamic drag, lateral tire grip, handbrake drift, subtle suspension body-roll,
    /// active brake lights, spinning/steering wheels, rotating steering wheel,
    /// collision feedback, and live speed/gear telemetry for the driving HUD.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(Rigidbody))]
    public class DrivableVehicle : MonoBehaviour, IInteractable
    {
        public string vehicleDisplayName = "Navjeevan Hatchback";
        public float maxForwardSpeed = 20.0f;
        public float maxReverseSpeed = 7.0f;
        public float engineForce = 15.0f;
        public float brakeForce = 24.0f;
        public float turnRateDeg = 68.0f;
        public float lateralGrip = 8.0f;

        public Transform steeringWheelTransform;
        public Transform[] wheelTransforms = new Transform[0];
        public Renderer[] brakeLightRenderers = new Renderer[0];

        public static DrivableVehicle ActiveVehicle { get; private set; }

        private Rigidbody _rb;
        private bool _isOccupied;
        private float _steerInput;
        private float _throttleInput;
        private float _wheelSpinAngle;
        private float _lastCrashToastTime = -10f;
        private bool _lastBrakingState;
        private PlayerController _driver;
        private ThirdPersonCameraController _cam;
        private Transform _prevCamTarget;
        private float _prevCamDist;
        private bool _justEntered;

        public bool IsOccupied { get { return _isOccupied; } }
        public float CurrentSpeedKmh { get { return _rb != null ? _rb.linearVelocity.magnitude * 3.6f : 0f; } }

        public string CurrentGearLabel
        {
            get
            {
                if (_rb == null) return "P";
                float fwd = Vector3.Dot(_rb.linearVelocity, transform.forward);
                if (Mathf.Abs(fwd) < 0.35f) return "N";
                if (fwd < -0.35f) return "R";
                float kmh = fwd * 3.6f;
                if (kmh < 18f) return "1";
                if (kmh < 36f) return "2";
                if (kmh < 56f) return "3";
                return "4";
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 1150f;
            _rb.linearDamping = 0.25f;
            _rb.angularDamping = 4.0f;
            _rb.centerOfMass = new Vector3(0f, -0.25f, 0f);
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.None;
        }

        private void OnDestroy()
        {
            if (ActiveVehicle == this) ActiveVehicle = null;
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
            ActiveVehicle = this;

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
                _cam.distance = 8.2f;
                _cam.OrbitEnabled = true;
            }

            if (gm.Simulation != null)
            {
                gm.Simulation.ReportTaskAction(TaskActionKind.DriveVehicle, 1);
            }
            if (ui != null)
            {
                ui.ShowNotificationToast("Driving " + vehicleDisplayName + " — WASD drive, Space handbrake, [E] exit.");
            }
        }

        private void ExitVehicle(UIManager ui)
        {
            _isOccupied = false;
            _steerInput = 0f;
            _throttleInput = 0f;
            if (ActiveVehicle == this) ActiveVehicle = null;
            SetBrakeLights(false);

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

            bool braking = (kb.spaceKey.isPressed) || (_throttleInput < -0.01f && Vector3.Dot(_rb.linearVelocity, transform.forward) > 0.5f);
            SetBrakeLights(braking);

            // Visual wheel spin & steering angle
            float fwdSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            _wheelSpinAngle += (fwdSpeed / 0.31f) * Mathf.Rad2Deg * Time.deltaTime;
            for (int i = 0; i < wheelTransforms.Length; i++)
            {
                if (wheelTransforms[i] == null) continue;
                bool isFront = i < 2;
                float steerYaw = isFront ? _steerInput * 26f : 0f;
                wheelTransforms[i].localRotation = Quaternion.Euler(_wheelSpinAngle, steerYaw, 90f);
            }
            if (steeringWheelTransform != null)
            {
                steeringWheelTransform.localRotation = Quaternion.Euler(70f, 0f, -_steerInput * 105f);
            }
        }

        private void SetBrakeLights(bool active)
        {
            if (active == _lastBrakingState) return;
            _lastBrakingState = active;
            Color col = active ? new Color(1.0f, 0.20f, 0.14f) : new Color(0.78f, 0.10f, 0.10f);
            Material mat = MaterialPalette.Get(col, 0.85f, 0.2f);
            for (int i = 0; i < brakeLightRenderers.Length; i++)
            {
                if (brakeLightRenderers[i] != null && mat != null)
                {
                    brakeLightRenderers[i].sharedMaterial = mat;
                }
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            // Keep within city bounds cleanly
            Vector3 p = _rb.position;
            if (Mathf.Abs(p.x) > 74f || Mathf.Abs(p.z) > 74f)
            {
                p.x = Mathf.Clamp(p.x, -74f, 74f);
                p.z = Mathf.Clamp(p.z, -74f, 74f);
                _rb.position = p;
                _rb.linearVelocity *= 0.25f;
            }

            // Self-righting anti-roll & pitch stabilizer (allows subtle body roll without flipping)
            Vector3 uprightAxis = Vector3.Cross(transform.up, Vector3.up);
            _rb.AddTorque(uprightAxis * 4500f - _rb.angularVelocity * 650f, ForceMode.Force);

            Vector3 localVel = transform.InverseTransformDirection(_rb.linearVelocity);
            float forwardSpeed = localVel.z;
            bool handbrake = _isOccupied && Keyboard.current != null && Keyboard.current.spaceKey.isPressed;

            // Lateral tire grip (looser during handbrake for realistic sliding)
            float grip = handbrake ? lateralGrip * 0.28f : lateralGrip;
            localVel.x = Mathf.Lerp(localVel.x, 0f, grip * Time.fixedDeltaTime);
            _rb.linearVelocity = transform.TransformDirection(localVel);

            if (_isOccupied && !handbrake)
            {
                if (_throttleInput > 0.01f && forwardSpeed < maxForwardSpeed)
                {
                    // Realistic force-based acceleration with slight nose-up squat
                    _rb.AddForce(transform.forward * (_rb.mass * engineForce * _throttleInput), ForceMode.Force);
                }
                else if (_throttleInput < -0.01f)
                {
                    if (forwardSpeed > 0.5f)
                    {
                        _rb.AddForce(-transform.forward * (_rb.mass * brakeForce), ForceMode.Force);
                    }
                    else if (forwardSpeed > -maxReverseSpeed)
                    {
                        _rb.AddForce(-transform.forward * (_rb.mass * engineForce * 0.65f), ForceMode.Force);
                    }
                }

                // Speed-dependent steering
                if (Mathf.Abs(forwardSpeed) > 0.35f && Mathf.Abs(_steerInput) > 0.01f)
                {
                    float dirSign = forwardSpeed >= 0f ? 1f : -1f;
                    float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 4.5f);
                    float yawDelta = _steerInput * turnRateDeg * dirSign * speedFactor * Time.fixedDeltaTime;
                    _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
                }
            }
            else if (handbrake && Mathf.Abs(forwardSpeed) > 0.2f)
            {
                _rb.AddForce(-transform.forward * (Mathf.Sign(forwardSpeed) * _rb.mass * brakeForce * 1.15f), ForceMode.Force);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_isOccupied) return;
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 5.5f && Time.time - _lastCrashToastTime > 2.5f)
            {
                _lastCrashToastTime = Time.time;
                var ui = GameManager.Instance != null ? GameManager.Instance.uiManager : null;
                if (ui != null)
                {
                    ui.ShowNotificationToast(string.Format("Impact! ({0:0} km/h)", impact * 3.6f));
                }
            }
        }
    }
}
