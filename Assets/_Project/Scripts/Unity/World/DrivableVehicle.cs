using UnityEngine;
using UnityEngine.InputSystem;
using LifeEverySecond.Simulation.Tasks;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.World
{
    /// <summary>
    /// Functional drivable vehicle controller for Navjeevan City cars.
    /// Players can enter/exit with [E], accelerate/brake/reverse with W/S, steer with A/D,
    /// and transition the third-person camera seamlessly between walking and driving.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class DrivableVehicle : MonoBehaviour, IInteractable
    {
        public string vehicleDisplayName = "Navjeevan Hatchback";
        public float maxSpeed = 14.5f;
        public float acceleration = 9.0f;
        public float brakeDecel = 14.0f;
        public float turnRateDeg = 68.0f;

        private bool _isOccupied;
        private float _currentSpeed;
        private PlayerController _driver;
        private ThirdPersonCameraController _cam;
        private Transform _prevCamTarget;
        private float _prevCamDist;
        private bool _justEntered;

        public bool IsOccupied { get { return _isOccupied; } }
        public float CurrentSpeedKmh { get { return Mathf.Abs(_currentSpeed) * 3.6f; } }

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
            _currentSpeed = 0f;

            // Hide player capsule while seated inside vehicle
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
                ui.ShowNotificationToast("Driving " + vehicleDisplayName + " — WASD to drive, [E] to exit.");
            }
        }

        private void ExitVehicle(UIManager ui)
        {
            _isOccupied = false;
            _currentSpeed = 0f;

            if (_driver != null)
            {
                _driver.transform.SetParent(null, true);
                _driver.transform.position = transform.position - transform.right * 2.1f + Vector3.up * 0.15f;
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

        private void Update()
        {
            if (!_isOccupied) return;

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

            float steer = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;

            if (throttle > 0.01f)
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, maxSpeed, acceleration * Time.deltaTime);
            }
            else if (throttle < -0.01f)
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, -maxSpeed * 0.45f, brakeDecel * Time.deltaTime);
            }
            else
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, 7.5f * Time.deltaTime);
            }

            if (Mathf.Abs(_currentSpeed) > 0.25f && Mathf.Abs(steer) > 0.01f)
            {
                float dirSign = _currentSpeed >= 0f ? 1f : -1f;
                transform.Rotate(0f, steer * turnRateDeg * dirSign * Time.deltaTime, 0f);
            }

            Vector3 nextPos = transform.position + transform.forward * (_currentSpeed * Time.deltaTime);
            // Keep vehicle inside city road bounds
            nextPos.x = Mathf.Clamp(nextPos.x, -68f, 68f);
            nextPos.z = Mathf.Clamp(nextPos.z, -68f, 68f);
            transform.position = nextPos;
        }
    }
}
