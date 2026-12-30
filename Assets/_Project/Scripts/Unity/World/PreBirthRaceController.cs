using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.UI;

namespace LifeEverySecond.Unity.World
{
    /// <summary>
    /// Playable 3D Pre-Birth Conception Race ("The Great Beginning") inspired by
    /// organic tunnel racing: steer with A/D or Mouse, boost/kick with Space,
    /// dodge white blood cells, hug the slipstream, reach the Ovum, and hammer
    /// Space through the shell to earn "YOU EXIST" before entering Prenatal & Birth.
    /// </summary>
    public class PreBirthRaceController : MonoBehaviour
    {
        private enum RacePhase
        {
            Inactive = 0,
            Racing = 1,
            OnShell = 2,
            Finished = 3
        }

        private class RivalSwimmer
        {
            public Transform Root;
            public Transform Tail;
            public float Distance;
            public float Angle;
            public float Radius;
            public float BaseSpeed;
        }

        private class HazardCell
        {
            public Transform Root;
            public float Distance;
            public float Angle;
            public float Radius;
            public float HitRadius;
        }

        private const float TrackLength = 420f;
        private const float TunnelRadius = 6.2f;
        private static readonly Vector3 ArenaOrigin = new Vector3(0f, 520f, 0f);

        private RacePhase _phase = RacePhase.Inactive;
        private Action<bool, float, int, float> _onComplete;

        private GameObject _arenaRoot;
        private Camera _raceCam;
        private Camera _prevMainCam;
        private Light _raceLight;

        private Transform _playerRoot;
        private Transform _playerTail;
        private Transform _ovumRoot;

        private readonly List<RivalSwimmer> _rivals = new List<RivalSwimmer>();
        private readonly List<HazardCell> _hazards = new List<HazardCell>();

        private float _playerDist;
        private float _playerAngle;
        private float _playerRadialOffset = 1.6f;
        private float _playerSpeed;
        private float _topSpeed;
        private float _stamina = 100f;
        private float _elapsedTime;
        private float _shellProgress;
        private float _hitCooldown;
        private int _rank = 50;
        private int _overtakes = 0;

        // UI Overlay
        private Canvas _uiCanvas;
        private Text _stageTitleText;
        private Text _stageSubText;
        private Text _rankText;
        private Text _telemetryText;
        private Image _progressFill;
        private Image _staminaFill;
        private GameObject _shellBarObj;
        private Image _shellFill;
        private GameObject _finishPanel;
        private Text _finishStatsText;

        public bool IsActive { get { return _phase != RacePhase.Inactive; } }

        public void BeginRace(Action<bool, float, int, float> onComplete)
        {
            if (_phase != RacePhase.Inactive) return;
            _onComplete = onComplete;

            _phase = RacePhase.Racing;
            _playerDist = 0f;
            _playerAngle = 0f;
            _playerRadialOffset = 1.8f;
            _playerSpeed = 14f;
            _topSpeed = 14f;
            _stamina = 100f;
            _elapsedTime = 0f;
            _shellProgress = 0f;
            _hitCooldown = 0f;
            _rank = 50;
            _overtakes = 0;

            BuildArena();
            BuildRaceUI();
        }

        public void ForceCompleteForTest()
        {
            if (_phase == RacePhase.Inactive) return;
            FinishRace(true);
        }

        private void BuildArena()
        {
            _arenaRoot = new GameObject("PreBirthRace_Arena");
            _arenaRoot.transform.position = ArenaOrigin;

            // Warm organic lighting
            var lightObj = new GameObject("ArenaLight");
            lightObj.transform.SetParent(_arenaRoot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 10f, -20f);
            _raceLight = lightObj.AddComponent<Light>();
            _raceLight.type = LightType.Directional;
            _raceLight.color = new Color(1.0f, 0.78f, 0.68f);
            _raceLight.intensity = 1.35f;
            lightObj.transform.rotation = Quaternion.Euler(25f, 15f, 0f);

            // Dedicated race camera (preserves Main Camera state)
            _prevMainCam = Camera.main;
            if (_prevMainCam != null) _prevMainCam.gameObject.SetActive(false);

            var camObj = new GameObject("PreBirthCamera");
            camObj.transform.SetParent(_arenaRoot.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0.8f, -4.2f);
            _raceCam = camObj.AddComponent<Camera>();
            _raceCam.clearFlags = CameraClearFlags.SolidColor;
            _raceCam.backgroundColor = new Color(0.24f, 0.06f, 0.08f);
            _raceCam.fieldOfView = 70f;
            _raceCam.nearClipPlane = 0.1f;
            _raceCam.farClipPlane = 260f;

            // Build organic tunnel segments along +Z
            Color wallA = new Color(0.54f, 0.18f, 0.20f);
            Color wallB = new Color(0.68f, 0.24f, 0.26f);
            Color ringGlow = new Color(0.86f, 0.48f, 0.36f);

            int ringCount = 54;
            for (int r = 0; r < ringCount; r++)
            {
                float z = r * (TrackLength / ringCount);
                float radiusScale = r > 44 ? Mathf.Lerp(TunnelRadius, TunnelRadius * 1.9f, (r - 44) / 10f) : TunnelRadius;
                int sides = 10;
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f + (r % 2) * 0.15f;
                    var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    seg.name = "TunnelSeg";
                    var col = seg.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    seg.transform.SetParent(_arenaRoot.transform, false);
                    seg.transform.localPosition = new Vector3(Mathf.Cos(a) * radiusScale, Mathf.Sin(a) * radiusScale, z);
                    seg.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    seg.transform.localScale = new Vector3(1.1f, 4.4f, 8.6f);
                    Color c = (r + s) % 2 == 0 ? wallA : wallB;
                    if (r > 43 && s % 2 == 0) c = Color.Lerp(c, ringGlow, 0.5f);
                    MaterialPalette.Apply(seg, c, 0.35f, 0.05f);
                }
            }

            // Player golden swimmer
            _playerRoot = new GameObject("PlayerSwimmer").transform;
            _playerRoot.SetParent(_arenaRoot.transform, false);
            var pHead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(pHead.GetComponent<Collider>());
            pHead.transform.SetParent(_playerRoot, false);
            pHead.transform.localScale = new Vector3(0.46f, 0.40f, 0.72f);
            MaterialPalette.Apply(pHead, new Color(1.0f, 0.76f, 0.18f), 0.75f, 0.15f);

            _playerTail = new GameObject("PlayerTail").transform;
            _playerTail.SetParent(_playerRoot, false);
            _playerTail.localPosition = new Vector3(0f, 0f, -0.35f);
            var pTailMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(pTailMesh.GetComponent<Collider>());
            pTailMesh.transform.SetParent(_playerTail, false);
            pTailMesh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            pTailMesh.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            pTailMesh.transform.localScale = new Vector3(0.11f, 0.60f, 0.11f);
            MaterialPalette.Apply(pTailMesh, new Color(1.0f, 0.84f, 0.32f), 0.65f, 0.1f);

            // Glowing Ovum / Egg at finish line
            _ovumRoot = new GameObject("OvumTarget").transform;
            _ovumRoot.SetParent(_arenaRoot.transform, false);
            _ovumRoot.localPosition = new Vector3(0f, 0f, TrackLength + 6f);
            var eggCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(eggCore.GetComponent<Collider>());
            eggCore.transform.SetParent(_ovumRoot, false);
            eggCore.transform.localScale = new Vector3(13f, 13f, 13f);
            MaterialPalette.Apply(eggCore, new Color(0.96f, 0.74f, 0.38f), 0.72f, 0.1f);

            // Rival swimmers (48)
            _rivals.Clear();
            var rng = new System.Random(2026);
            for (int i = 0; i < 48; i++)
            {
                var rObj = new GameObject("Rival_" + i).transform;
                rObj.SetParent(_arenaRoot.transform, false);
                var rHead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(rHead.GetComponent<Collider>());
                rHead.transform.SetParent(rObj, false);
                rHead.transform.localScale = new Vector3(0.36f, 0.32f, 0.56f);
                MaterialPalette.Apply(rHead, new Color(0.82f, 0.86f, 0.94f), 0.55f, 0.05f);

                var rTail = new GameObject("Tail").transform;
                rTail.SetParent(rObj, false);
                rTail.localPosition = new Vector3(0f, 0f, -0.25f);
                var rtMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(rtMesh.GetComponent<Collider>());
                rtMesh.transform.SetParent(rTail, false);
                rtMesh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                rtMesh.transform.localPosition = new Vector3(0f, 0f, -0.45f);
                rtMesh.transform.localScale = new Vector3(0.08f, 0.45f, 0.08f);
                MaterialPalette.Apply(rtMesh, new Color(0.75f, 0.80f, 0.90f), 0.45f, 0f);

                _rivals.Add(new RivalSwimmer
                {
                    Root = rObj,
                    Tail = rTail,
                    Distance = 2f + (float)(rng.NextDouble() * 38f),
                    Angle = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                    Radius = 1.2f + (float)(rng.NextDouble() * 3.4f),
                    BaseSpeed = 12.2f + (float)(rng.NextDouble() * 4.8f)
                });
            }

            // White Blood Cell hazards in The Cavity & Tube (z = 135..290)
            _hazards.Clear();
            for (int h = 0; h < 22; h++)
            {
                float dist = 135f + h * 7.2f;
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float rad = 1.0f + (float)(rng.NextDouble() * 3.2f);

                var cell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cell.name = "WhiteBloodCell_" + h;
                Destroy(cell.GetComponent<Collider>());
                cell.transform.SetParent(_arenaRoot.transform, false);
                cell.transform.localScale = new Vector3(2.2f, 2.2f, 2.2f);
                MaterialPalette.Apply(cell, new Color(0.92f, 0.92f, 0.96f), 0.40f, 0f);

                _hazards.Add(new HazardCell
                {
                    Root = cell.transform,
                    Distance = dist,
                    Angle = ang,
                    Radius = rad,
                    HitRadius = 1.45f
                });
            }
        }

        private void BuildRaceUI()
        {
            var cObj = new GameObject("PreBirthRaceCanvas");
            cObj.transform.SetParent(_arenaRoot.transform, false);
            _uiCanvas = cObj.AddComponent<Canvas>();
            _uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _uiCanvas.sortingOrder = 40;
            var scaler = cObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            cObj.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Top Stage Title & Rank
            _stageTitleText = CreateUIText(cObj.transform, font, "PERFECT LAUNCH", 30, new Color(1f, 0.94f, 0.80f),
                new Vector2(0.20f, 0.86f), new Vector2(0.80f, 0.95f), TextAnchor.MiddleCenter);
            _stageSubText = CreateUIText(cObj.transform, font, "A / D or Mouse to Steer  |  SPACE to Kick & Boost", 15, new Color(0.95f, 0.82f, 0.68f),
                new Vector2(0.20f, 0.80f), new Vector2(0.80f, 0.86f), TextAnchor.MiddleCenter);
            _rankText = CreateUIText(cObj.transform, font, "TOP 50", 26, new Color(1f, 0.82f, 0.30f),
                new Vector2(0.03f, 0.86f), new Vector2(0.22f, 0.95f), TextAnchor.MiddleLeft);
            _telemetryText = CreateUIText(cObj.transform, font, "00:00  |  0 um/s", 16, Color.white,
                new Vector2(0.76f, 0.86f), new Vector2(0.97f, 0.95f), TextAnchor.MiddleRight);

            // Progress bar (top center)
            var progBg = CreateUIBox(cObj.transform, "ProgressBg", new Color(0.10f, 0.04f, 0.05f, 0.82f), new Vector2(0.30f, 0.77f), new Vector2(0.70f, 0.79f));
            var progFillGo = CreateUIBox(progBg.transform, "Fill", new Color(1.0f, 0.76f, 0.22f), Vector2.zero, new Vector2(0f, 1f));
            _progressFill = progFillGo.GetComponent<Image>();

            // Stamina bar (bottom center)
            var stamBg = CreateUIBox(cObj.transform, "StaminaBg", new Color(0.10f, 0.04f, 0.05f, 0.82f), new Vector2(0.36f, 0.06f), new Vector2(0.64f, 0.085f));
            var stamFillGo = CreateUIBox(stamBg.transform, "Fill", new Color(0.35f, 0.88f, 0.56f), Vector2.zero, new Vector2(1f, 1f));
            _staminaFill = stamFillGo.GetComponent<Image>();

            // On-the-shell progress bar
            _shellBarObj = CreateUIBox(cObj.transform, "ShellBar", new Color(0.12f, 0.06f, 0.04f, 0.90f), new Vector2(0.30f, 0.62f), new Vector2(0.70f, 0.67f));
            var shellFillGo = CreateUIBox(_shellBarObj.transform, "Fill", new Color(1.0f, 0.68f, 0.20f), Vector2.zero, new Vector2(0f, 1f));
            _shellFill = shellFillGo.GetComponent<Image>();
            _shellBarObj.SetActive(false);

            // Skip button (bottom right)
            var skipGo = CreateUIBox(cObj.transform, "SkipBtn", new Color(0.18f, 0.16f, 0.22f, 0.85f), new Vector2(0.84f, 0.04f), new Vector2(0.97f, 0.10f));
            var skipBtn = skipGo.AddComponent<Button>();
            skipBtn.onClick.AddListener(delegate { FinishRace(false); });
            CreateUIText(skipGo.transform, font, "Skip to Prenatal", 13, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            // Finish Panel ("YOU EXIST")
            _finishPanel = CreateUIBox(cObj.transform, "FinishPanel", new Color(0.06f, 0.03f, 0.04f, 0.92f), new Vector2(0.24f, 0.18f), new Vector2(0.76f, 0.82f));
            CreateUIText(_finishPanel.transform, font, "1 OF 214,008,311", 16, new Color(1f, 0.84f, 0.45f), new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.92f), TextAnchor.MiddleCenter);
            CreateUIText(_finishPanel.transform, font, "YOU EXIST", 44, new Color(1f, 0.94f, 0.78f), new Vector2(0.05f, 0.60f), new Vector2(0.95f, 0.80f), TextAnchor.MiddleCenter);
            CreateUIText(_finishPanel.transform, font, "FIRST THROUGH THE SHELL", 16, new Color(0.86f, 0.92f, 1f), new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.60f), TextAnchor.MiddleCenter);
            _finishStatsText = CreateUIText(_finishPanel.transform, font, "", 18, Color.white, new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.48f), TextAnchor.MiddleCenter);

            var contGo = CreateUIBox(_finishPanel.transform, "ContinueBtn", new Color(0.18f, 0.60f, 0.40f), new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.20f));
            var contBtn = contGo.AddComponent<Button>();
            contBtn.onClick.AddListener(delegate { CloseAndInvokeCallback(true); });
            CreateUIText(contGo.transform, font, "Begin Prenatal & Hospital Birth", 18, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            _finishPanel.SetActive(false);
        }

        private void Update()
        {
            if (_phase == RacePhase.Inactive || _phase == RacePhase.Finished) return;

            _elapsedTime += Time.deltaTime;
            if (_hitCooldown > 0f) _hitCooldown -= Time.deltaTime;

            var kb = Keyboard.current;
            float steer = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
            }
            if (Mouse.current != null && Mathf.Abs(steer) < 0.01f)
            {
                float mx = Mouse.current.delta.ReadValue().x;
                steer = Mathf.Clamp(mx * 0.08f, -1f, 1f);
            }

            if (_phase == RacePhase.Racing)
            {
                _playerAngle += steer * 2.5f * Time.deltaTime;
                bool boosting = kb != null && kb.spaceKey.isPressed && _stamina > 3f;
                if (boosting)
                {
                    _stamina = Mathf.Max(0f, _stamina - 28f * Time.deltaTime);
                    _playerSpeed = Mathf.MoveTowards(_playerSpeed, 23.5f, 18f * Time.deltaTime);
                }
                else
                {
                    _stamina = Mathf.Min(100f, _stamina + 16f * Time.deltaTime);
                    float targetCruise = _playerDist > 210f && _playerDist < 310f ? 13.5f : 15.8f; // current resistance in The Tube
                    _playerSpeed = Mathf.MoveTowards(_playerSpeed, targetCruise, 10f * Time.deltaTime);
                }

                _playerDist += _playerSpeed * Time.deltaTime;
                if (_playerSpeed > _topSpeed) _topSpeed = _playerSpeed;

                Vector3 pPos = new Vector3(
                    Mathf.Cos(_playerAngle) * _playerRadialOffset,
                    Mathf.Sin(_playerAngle) * _playerRadialOffset,
                    _playerDist);
                _playerRoot.localPosition = pPos;
                _playerRoot.localRotation = Quaternion.Euler(0f, 0f, _playerAngle * Mathf.Rad2Deg);
                if (_playerTail != null)
                {
                    _playerTail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_elapsedTime * (boosting ? 24f : 14f)) * 24f, 0f);
                }

                // Update rivals & rank
                int ahead = 0;
                for (int i = 0; i < _rivals.Count; i++)
                {
                    var rv = _rivals[i];
                    rv.Distance += rv.BaseSpeed * Time.deltaTime;
                    if (rv.Distance > TrackLength) rv.Distance = TrackLength;
                    rv.Root.localPosition = new Vector3(Mathf.Cos(rv.Angle) * rv.Radius, Mathf.Sin(rv.Angle) * rv.Radius, rv.Distance);
                    if (rv.Tail != null) rv.Tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_elapsedTime * 15f + i) * 20f, 0f);
                    if (rv.Distance > _playerDist) ahead++;
                }
                _rank = 1 + ahead;
                _overtakes = Mathf.Max(_overtakes, 48 - ahead);

                // Hazard collision check (White Blood Cells)
                for (int h = 0; h < _hazards.Count; h++)
                {
                    var hz = _hazards[h];
                    hz.Angle += 0.45f * Time.deltaTime;
                    Vector3 hPos = new Vector3(Mathf.Cos(hz.Angle) * hz.Radius, Mathf.Sin(hz.Angle) * hz.Radius, hz.Distance);
                    hz.Root.localPosition = hPos;
                    if (_hitCooldown <= 0f && Vector3.Distance(pPos, hPos) < hz.HitRadius)
                    {
                        _hitCooldown = 1.1f;
                        _playerSpeed = 7.5f;
                        _stamina = Mathf.Max(0f, _stamina - 18f);
                    }
                }

                // Camera chase inside tunnel (local space relative to ArenaOrigin)
                Vector3 pLocal = _playerRoot.localPosition;
                Vector3 camLocal = _raceCam.transform.localPosition;
                camLocal.x = Mathf.Lerp(camLocal.x, pLocal.x * 0.55f, Time.deltaTime * 8f);
                camLocal.y = Mathf.Lerp(camLocal.y, pLocal.y * 0.55f + 0.65f, Time.deltaTime * 8f);
                camLocal.z = pLocal.z - 4.2f;
                _raceCam.transform.localPosition = camLocal;
                _raceCam.transform.LookAt(_playerRoot.position + Vector3.forward * 10f);

                UpdateStageBanner();
                if (_playerDist >= TrackLength)
                {
                    _phase = RacePhase.OnShell;
                    _shellBarObj.SetActive(true);
                    _stageTitleText.text = "ON THE SHELL";
                    _stageSubText.text = "PRESS [SPACE] REPEATEDLY TO BREAK THROUGH!";
                }
            }
            else if (_phase == RacePhase.OnShell)
            {
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.spaceKey.isPressed))
                {
                    _shellProgress += (kb.spaceKey.wasPressedThisFrame ? 16f : 38f * Time.deltaTime);
                }
                _shellFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_shellProgress / 100f), 1f);
                _raceCam.transform.LookAt(_ovumRoot.position);
                if (_shellProgress >= 100f)
                {
                    FinishRace(true);
                }
            }

            if (_progressFill != null) _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_playerDist / TrackLength), 1f);
            if (_staminaFill != null) _staminaFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_stamina / 100f), 1f);
            if (_rankText != null) _rankText.text = _rank <= 1 ? "1ST!" : "TOP " + _rank;
            if (_telemetryText != null)
            {
                _telemetryText.text = string.Format("{0:0.0}s  |  {1:0} um/s", _elapsedTime, _playerSpeed * 22f);
            }
        }

        private void UpdateStageBanner()
        {
            if (_stageTitleText == null) return;
            if (_playerDist < 70f)
            {
                _stageTitleText.text = "PERFECT LAUNCH";
                _stageSubText.text = "A / D or Mouse to Steer  |  SPACE to Boost";
            }
            else if (_playerDist < 135f)
            {
                _stageTitleText.text = "CERVICAL CANAL";
                _stageSubText.text = "Keep momentum — hold SPACE in the slipstream!";
            }
            else if (_playerDist < 225f)
            {
                _stageTitleText.text = "THE CAVITY";
                _stageSubText.text = "WHITE CELLS AHEAD — STEER CLEAR!";
            }
            else if (_playerDist < 330f)
            {
                _stageTitleText.text = "THE TUBE";
                _stageSubText.text = "Current against you — push forward!";
            }
            else
            {
                _stageTitleText.text = "THE AMPULLA";
                _stageSubText.text = "She is here — full speed!";
            }
        }

        private void FinishRace(bool won)
        {
            _phase = RacePhase.Finished;
            if (_shellBarObj != null) _shellBarObj.SetActive(false);
            if (!won)
            {
                CloseAndInvokeCallback(false);
                return;
            }
            if (_finishPanel != null)
            {
                _finishStatsText.text = string.Format(
                    "TIME: {0:0.00}s   |   OVERTAKES: {1}   |   TOP SPEED: {2:0} um/s\n\nYou won the race of a lifetime!",
                    _elapsedTime, _overtakes, _topSpeed * 22f);
                _finishPanel.SetActive(true);
            }
        }

        private void CloseAndInvokeCallback(bool won)
        {
            _phase = RacePhase.Inactive;
            if (_prevMainCam != null) _prevMainCam.gameObject.SetActive(true);
            if (_arenaRoot != null) Destroy(_arenaRoot);
            _rivals.Clear();
            _hazards.Clear();

            var cb = _onComplete;
            _onComplete = null;
            if (cb != null) cb(won, _elapsedTime, _overtakes, _topSpeed * 22f);
        }

        private static GameObject CreateUIBox(Transform parent, string name, Color col, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = col;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static Text CreateUIText(Transform parent, Font font, string text, int size, Color col, Vector2 anchorMin, Vector2 anchorMax, TextAnchor align)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = col;
            t.alignment = align;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return t;
        }
    }
}
