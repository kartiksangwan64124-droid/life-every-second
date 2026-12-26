using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LifeEverySecond.Unity.Core;

namespace LifeEverySecond.Unity.UI
{
    public sealed class VirtualJoystickPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        public float maxRadius = 46f;
        public Vector2 Value { get; private set; }

        private RectTransform _bg;

        private void Awake()
        {
            _bg = GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_bg == null) return;
            Vector2 localPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, eventData.position, eventData.pressEventCamera, out localPoint))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPoint, maxRadius);
                Value = clamped / maxRadius;
                if (handle != null) handle.anchoredPosition = clamped;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
    }

    public sealed class CameraSwipePad : MonoBehaviour, IDragHandler
    {
        public float sensitivity = 0.25f;

        public void OnDrag(PointerEventData eventData)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.cameraController != null)
            {
                gm.cameraController.AddVirtualLookDelta(eventData.delta * sensitivity);
            }
        }
    }

    /// <summary>
    /// Touch-friendly mobile overlay connected directly to PlayerController and ThirdPersonCameraController.
    /// Auto-enables on mobile platforms and can be toggled in Settings on desktop.
    /// </summary>
    public class MobileControlsOverlay : MonoBehaviour
    {
        private GameObject _root;
        private VirtualJoystickPad _joystick;
        private bool _sprintToggled;
        private Text _sprintLabel;

        public bool IsVisible
        {
            get { return _root != null && _root.activeSelf; }
        }

        public void Build(Transform canvasTransform, Font font)
        {
            if (_root != null) return;

            _root = new GameObject("MobileControlsOverlay");
            _root.transform.SetParent(canvasTransform, false);
            var rt = _root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Camera swipe area on right half (transparent)
            var swipeObj = new GameObject("CameraSwipePad");
            swipeObj.transform.SetParent(_root.transform, false);
            var srt = swipeObj.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.55f, 0.20f);
            srt.anchorMax = new Vector2(1.0f, 0.85f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            var sImg = swipeObj.AddComponent<Image>();
            sImg.color = new Color(1f, 1f, 1f, 0.005f);
            swipeObj.AddComponent<CameraSwipePad>();

            // Virtual Joystick bottom-left
            var joyBg = new GameObject("VirtualJoystick");
            joyBg.transform.SetParent(_root.transform, false);
            var jrt = joyBg.AddComponent<RectTransform>();
            jrt.anchorMin = new Vector2(0.03f, 0.14f);
            jrt.anchorMax = new Vector2(0.03f, 0.14f);
            jrt.pivot = new Vector2(0f, 0f);
            jrt.sizeDelta = new Vector2(128f, 128f);
            var jImg = joyBg.AddComponent<Image>();
            jImg.color = new Color(0.08f, 0.12f, 0.18f, 0.55f);

            var handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(joyBg.transform, false);
            var hrt = handleObj.AddComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.5f, 0.5f);
            hrt.anchorMax = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(52f, 52f);
            var hImg = handleObj.AddComponent<Image>();
            hImg.color = new Color(0.45f, 0.72f, 0.96f, 0.85f);

            _joystick = joyBg.AddComponent<VirtualJoystickPad>();
            _joystick.handle = hrt;

            // Touch Action Buttons bottom-right
            CreateTouchButton(_root.transform, font, "Interact\n[E]", new Vector2(0.84f, 0.18f), new Color(0.18f, 0.62f, 0.42f, 0.82f), delegate
            {
                if (GameManager.Instance != null && GameManager.Instance.playerController != null)
                    GameManager.Instance.playerController.TriggerVirtualInteract();
            });

            CreateTouchButton(_root.transform, font, "Jump", new Vector2(0.92f, 0.28f), new Color(0.24f, 0.48f, 0.78f, 0.82f), delegate
            {
                if (GameManager.Instance != null && GameManager.Instance.playerController != null)
                    GameManager.Instance.playerController.TriggerVirtualJump();
            });

            var sprintBtn = CreateTouchButton(_root.transform, font, "Sprint\nOFF", new Vector2(0.76f, 0.18f), new Color(0.68f, 0.46f, 0.18f, 0.82f), delegate
            {
                _sprintToggled = !_sprintToggled;
                if (_sprintLabel != null) _sprintLabel.text = _sprintToggled ? "Sprint\nON" : "Sprint\nOFF";
                if (GameManager.Instance != null && GameManager.Instance.playerController != null)
                    GameManager.Instance.playerController.SetVirtualSprint(_sprintToggled);
            });
            _sprintLabel = sprintBtn.GetComponentInChildren<Text>();

            _root.SetActive(Application.isMobilePlatform);
        }

        public void SetVisible(bool visible)
        {
            if (_root != null) _root.SetActive(visible);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf || _joystick == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.playerController != null)
            {
                gm.playerController.SetVirtualMoveInput(_joystick.Value, _sprintToggled);
            }
        }

        private static Button CreateTouchButton(Transform parent, Font font, string label, Vector2 anchor, Color color, System.Action onClick)
        {
            var go = new GameObject("TouchBtn_" + label.Replace("\n", "_"));
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(78f, 64f);
            var img = go.AddComponent<Image>();
            img.color = color;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(delegate { if (onClick != null) onClick(); });

            var tObj = new GameObject("Label");
            tObj.transform.SetParent(go.transform, false);
            var trt = tObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var txt = tObj.AddComponent<Text>();
            txt.font = font;
            txt.text = label;
            txt.fontSize = 13;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            return btn;
        }
    }
}
