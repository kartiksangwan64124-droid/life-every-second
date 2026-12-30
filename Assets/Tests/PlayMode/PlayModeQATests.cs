using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using LifeEverySecond.Simulation;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.Time;
using LifeEverySecond.Unity.Audio;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.NPC;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;
using LifeEverySecond.Unity.World;

namespace LifeEverySecond.PlayModeTests
{
    public class PlayModeQATests
    {
        private readonly List<string> _runtimeErrors = new List<string>();

        [SetUp]
        public void SetupLogListener()
        {
            _runtimeErrors.Clear();
            Application.logMessageReceived += HandleLog;
        }

        [TearDown]
        public void TearDownLogListener()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private void HandleLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _runtimeErrors.Add(type + ": " + condition);
            }
        }

        [UnityTest]
        public IEnumerator QA_01_MainMenuScene_LoadsAndInitializesCleanly()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/MainMenu.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;

            Assert.IsNotNull(GameManager.Instance, "GameManager.Instance missing in MainMenu");
            Assert.IsNotNull(Object.FindAnyObjectByType<UIManager>(), "UIManager missing in MainMenu");
            Assert.IsNotNull(Object.FindAnyObjectByType<EventSystem>(), "EventSystem missing in MainMenu");
            Assert.IsNotNull(Object.FindAnyObjectByType<AudioManager>(), "AudioManager missing in MainMenu");

            var buttons = Object.FindObjectsByType<Button>();
            Assert.GreaterOrEqual(buttons.Length, 1, "MainMenu should expose clickable UI buttons");

            TryCaptureCameraPng("Logs/Screenshots/main_menu.png");

            Assert.AreEqual(0, _runtimeErrors.Count, "Unexpected runtime errors in MainMenu: " + string.Join(" | ", _runtimeErrors));
        }

        [UnityTest]
        public IEnumerator QA_02_NavjeevanCity_FullGameplayLoopAndMaterials()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/NavjeevanCity.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var gm = GameManager.Instance;
            Assert.IsNotNull(gm, "GameManager missing in NavjeevanCity");
            var wb = Object.FindAnyObjectByType<NavjeevanNeighborhoodBuilder>();
            Assert.IsNotNull(wb, "NavjeevanNeighborhoodBuilder missing");
            var dnc = Object.FindAnyObjectByType<DayNightCycleController>();
            Assert.IsNotNull(dnc, "DayNightCycleController missing");
            var ui = Object.FindAnyObjectByType<UIManager>();
            Assert.IsNotNull(ui, "UIManager missing");

            // Verify generated world exists
            Assert.IsNotNull(GameObject.Find("NavjeevanCity_World"), "NavjeevanCity_World was not built");
            Assert.IsNotNull(GameObject.Find("SharmaResidence"), "SharmaResidence missing");
            Assert.IsNotNull(GameObject.Find("NavjeevanSchool"), "NavjeevanSchool missing");
            Assert.IsNotNull(GameObject.Find("GuptaKiranaShop"), "GuptaKiranaShop missing");
            Assert.IsNotNull(GameObject.Find("NavjeevanHospital"), "NavjeevanHospital missing");

            // Verify all renderers have valid non-error materials
            var renderers = Object.FindObjectsByType<Renderer>();
            Assert.Greater(renderers.Length, 20, "Expected rich Navjeevan City renderer count");
            int brokenMats = 0;
            var brokenNames = new List<string>();
            for (int i = 0; i < renderers.Length; i++)
            {
                var mat = renderers[i].sharedMaterial;
                if (mat == null || mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                {
                    brokenMats++;
                    brokenNames.Add(renderers[i].gameObject.name + "(" + renderers[i].GetType().Name + ")");
                }
            }
            Assert.AreEqual(0, brokenMats, "Found renderers with null or error shaders: " + string.Join(", ", brokenNames));

            // Start a real playable life (age 10 quick-start)
            gm.StartNewLife("QA Aarav", GenderOption.Male, 2026, StartingLifeMode.MvpAgeTen);
            yield return null;
            yield return null;

            // Verify player spawning & camera targeting
            var pc = gm.playerController;
            Assert.IsNotNull(pc, "PlayerController missing");
            Assert.IsNotNull(gm.cameraController, "ThirdPersonCameraController missing");
            Assert.AreEqual(pc.transform, gm.cameraController.target, "Camera is not targeting player");
            Assert.IsTrue(pc.ControlsEnabled, "Player controls should be enabled after StartNewLife");

            // Verify NPC spawning (>= 12)
            var npcs = Object.FindObjectsByType<NPCAgentController>();
            Assert.GreaterOrEqual(npcs.Length, 12, "Expected >= 12 spawned NPCAgentControllers");

            // Test player movement using virtual input hook
            Vector3 startPos = pc.transform.position;
            pc.SetVirtualMoveInput(Vector2.up, false);
            for (int f = 0; f < 15; f++)
            {
                yield return null;
            }
            pc.SetVirtualMoveInput(Vector2.zero, false);
            float movedDist = Vector3.Distance(startPos, pc.transform.position);
            Assert.Greater(movedDist, 0.1f, "Player did not move under forward input; moved=" + movedDist);

            // Capture Navjeevan City screenshot (when real graphics device available)
            TryCaptureCameraPng("Logs/Screenshots/navjeevan_city.png");

            // Also capture close-up of detailed Navjeevan Hatchback
            var hatch = GameObject.Find("DrivableCar_NavjeevanHatchback");
            if (hatch != null && Camera.main != null)
            {
                var cam = Camera.main;
                Vector3 oldPos = cam.transform.position;
                Quaternion oldRot = cam.transform.rotation;
                cam.transform.position = hatch.transform.position + new Vector3(-3.8f, 1.8f, -3.4f);
                cam.transform.LookAt(hatch.transform.position + Vector3.up * 0.6f);
                TryCaptureCameraPng("Logs/Screenshots/realistic_car.png");
                cam.transform.position = oldPos;
                cam.transform.rotation = oldRot;
            }

            // Test time progression & day/night sun rotation
            long minsBefore = gm.Simulation.Time.TotalSimMinutes;
            Quaternion sunBefore = dnc.sunLight != null ? dnc.sunLight.transform.rotation : Quaternion.identity;
            float hungerBefore = gm.Simulation.Needs.Hunger;
            float energyBefore = gm.Simulation.Needs.Energy;

            gm.Simulation.AdvanceSimMinutes(240);
            yield return null;
            yield return null;

            Assert.Greater(gm.Simulation.Time.TotalSimMinutes, minsBefore, "Simulation time did not advance");
            Assert.Less(gm.Simulation.Needs.Hunger, hungerBefore, "Hunger did not decay over 240 sim minutes");
            Assert.Less(gm.Simulation.Needs.Energy, energyBefore, "Energy did not decay over 240 sim minutes");
            if (dnc.sunLight != null)
            {
                Assert.AreNotEqual(sunBefore, dnc.sunLight.transform.rotation, "Day/Night sun did not rotate after 4 sim hours");
            }

            // Test money system
            float cashBefore = gm.Simulation.Economy.CashINR;
            gm.Simulation.Economy.EarnMoney(500f, "QA Test Stipend");
            Assert.AreEqual(cashBefore + 500f, gm.Simulation.Economy.CashINR, 0.01f, "Economy cash did not update");

            // Test opening core UI panels without exceptions
            ui.OpenSmartphonePanel("Contacts");
            yield return null;
            ui.OpenEducationCareerPanel();
            yield return null;
            ui.OpenSettingsPanel();
            yield return null;
            ui.OpenMapPanel();
            yield return null;
            ui.OpenJournalPanel();
            yield return null;
            ui.OpenSaveLoadPanel(false);
            yield return null;
            ui.TogglePauseMenu();
            yield return null;
            ui.TogglePauseMenu();
            yield return null;

            Assert.AreEqual(0, _runtimeErrors.Count, "Unexpected runtime errors in NavjeevanCity: " + string.Join(" | ", _runtimeErrors));
        }

        [UnityTest]
        public IEnumerator QA_03_DeepNPC_AvoidanceSpacingAndSignboards()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/NavjeevanCity.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var gm = GameManager.Instance;
            gm.StartNewLife("QA DeepNPC", GenderOption.Male, 2026, StartingLifeMode.MvpAgeTen);
            yield return null;
            yield return null;

            // Verify high-contrast signboards exist on buildings
            var signs = GameObject.FindObjectsByType<TextMesh>();
            int signboardCount = 0;
            for (int i = 0; i < signs.Length; i++)
            {
                if (signs[i].gameObject.name == "BuildingSignText") signboardCount++;
            }
            Assert.GreaterOrEqual(signboardCount, 14, "Expected high-contrast signboards on all 14+ buildings, found " + signboardCount);

            // Verify NPC NavMeshAgent settings, unique priorities & no exact stacking
            var npcs = Object.FindObjectsByType<NPCAgentController>();
            Assert.GreaterOrEqual(npcs.Length, 12, "Expected >= 12 NPCs");
            var priorities = new HashSet<int>();
            for (int i = 0; i < npcs.Length; i++)
            {
                var agent = npcs[i].GetComponent<NavMeshAgent>();
                Assert.IsNotNull(agent, npcs[i].name + " missing NavMeshAgent");
                Assert.AreEqual(ObstacleAvoidanceType.HighQualityObstacleAvoidance, agent.obstacleAvoidanceType, "Expected HighQualityObstacleAvoidance");
                Assert.GreaterOrEqual(agent.radius, 0.45f, "NPC radius should prevent tight clipping");
                priorities.Add(agent.avoidancePriority);
            }
            Assert.Greater(priorities.Count, 3, "NPCs should have diverse avoidance priorities to prevent head-on deadlocks");

            // Step 25 frames and measure unscaled PlayMode frame time & memory
            int frames = 25;
            float t0 = Time.realtimeSinceStartup;
            for (int f = 0; f < frames; f++) yield return null;
            float elapsed = Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
            float avgFps = frames / elapsed;
            float allocMb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
            Debug.Log(string.Format("QA_PERF: PlayMode avgFPS={0:F1} (over {1} frames / {2:F2}s), AllocatedMB={3:F1}", avgFps, frames, elapsed, allocMb));

            // Check no NPC NaN positions & measure minimum pair distance
            float minDist = float.MaxValue;
            int exactOverlaps = 0;
            for (int i = 0; i < npcs.Length; i++)
            {
                Vector3 pi = npcs[i].transform.position;
                Assert.IsFalse(float.IsNaN(pi.x) || float.IsNaN(pi.z), "NPC position NaN: " + npcs[i].name);
                for (int j = i + 1; j < npcs.Length; j++)
                {
                    float d = Vector3.Distance(pi, npcs[j].transform.position);
                    if (d < minDist) minDist = d;
                    if (d < 0.25f) exactOverlaps++;
                }
            }
            Debug.Log(string.Format("QA_NPC: count={0}, minPairDist={1:F2}m, exactOverlaps={2}, uniquePriorities={3}", npcs.Length, minDist, exactOverlaps, priorities.Count));
            Assert.AreEqual(0, exactOverlaps, "Found NPCs stacked inside exact same coordinate (<0.25m)");

            Assert.AreEqual(0, _runtimeErrors.Count, "Unexpected runtime errors in QA_03: " + string.Join(" | ", _runtimeErrors));
        }

        [UnityTest]
        public IEnumerator QA_04_VehiclePhysics_AllThreeVehiclesAndSafeExit()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/NavjeevanCity.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var gm = GameManager.Instance;
            gm.StartNewLife("QA Driver", GenderOption.Male, 2026, StartingLifeMode.MvpAgeTen);
            yield return null;
            yield return null;

            var vehicles = Object.FindObjectsByType<DrivableVehicle>();
            Assert.AreEqual(8, vehicles.Length, "Expected all 8 drivable vehicles across Navjeevan City");

            for (int i = 0; i < vehicles.Length; i++)
            {
                var v = vehicles[i];
                var rb = v.GetComponent<Rigidbody>();
                Assert.IsNotNull(rb, v.name + " missing Rigidbody");
                Assert.IsFalse(rb.isKinematic, v.name + " Rigidbody must be non-kinematic for physics collisions");
                Assert.GreaterOrEqual(rb.mass, 1000f, v.name + " mass too light");
                Assert.AreEqual(CollisionDetectionMode.ContinuousDynamic, rb.collisionDetectionMode, v.name + " should use ContinuousDynamic collision detection");
                Assert.IsNotNull(v.steeringWheelTransform, v.name + " missing steeringWheelTransform");
                Assert.AreEqual(4, v.wheelTransforms.Length, v.name + " should wire all 4 wheel transforms");
                Assert.GreaterOrEqual(v.brakeLightRenderers.Length, 2, v.name + " should wire brakeLightRenderers");

                // Enter and exit safely
                v.Interact(gm, gm.uiManager);
                yield return null;
                Assert.IsTrue(v.IsOccupied, v.name + " failed to enter");
                Assert.AreEqual(v.transform, gm.cameraController.target, "Camera did not switch to vehicle");

                // Simulate forward velocity impulse & check physics speed telemetry
                rb.AddForce(v.transform.forward * 3500f, ForceMode.Impulse);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.Greater(v.CurrentSpeedKmh, 1.0f, v.name + " speed did not increase under physics impulse");
                Assert.IsFalse(float.IsNaN(v.transform.position.x), v.name + " position NaN after physics step");

                v.Interact(gm, gm.uiManager);
                yield return null;
                Assert.IsFalse(v.IsOccupied, v.name + " failed to exit");
                Assert.IsTrue(gm.playerController.gameObject.activeSelf, "Player not reactivated on exit");
                Assert.AreEqual(gm.playerController.transform, gm.cameraController.target, "Camera did not return to player");
            }

            Assert.AreEqual(0, _runtimeErrors.Count, "Unexpected runtime errors in QA_04: " + string.Join(" | ", _runtimeErrors));
        }

        [UnityTest]
        public IEnumerator QA_05_TaskMenu_OpenCloseAndIsolation()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/NavjeevanCity.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var gm = GameManager.Instance;
            gm.StartNewLife("QA Tasks", GenderOption.Male, 2026, StartingLifeMode.MvpAgeTen);
            yield return null;
            yield return null;

            var ui = gm.uiManager;
            Assert.IsNotNull(ui, "UIManager missing");
            Assert.IsTrue(gm.playerController.ControlsEnabled, "Controls should start enabled");

            // 1. Open Task Menu -> disables gameplay controls & camera orbit
            ui.OpenTasksPanel();
            yield return null;
            Assert.IsTrue(ui.IsTasksMenuOpen, "Task Menu should be open");
            Assert.IsFalse(gm.playerController.ControlsEnabled, "Player controls should pause while Task Menu is open");
            Assert.IsFalse(gm.cameraController.OrbitEnabled, "Camera orbit should pause while Task Menu is open");

            // 2. Toggle [T] again -> closes Task Menu & restores controls
            ui.OpenTasksPanel();
            yield return null;
            Assert.IsFalse(ui.IsModalOpen, "Task Menu should close on second toggle");
            Assert.IsTrue(gm.playerController.ControlsEnabled, "Player controls should restore after close");
            Assert.IsTrue(gm.cameraController.OrbitEnabled, "Camera orbit should restore after close");

            // 3. [Escape] (TogglePauseMenu) closes Task Menu & restores controls
            ui.OpenTasksPanel();
            yield return null;
            Assert.IsTrue(ui.IsTasksMenuOpen, "Task Menu reopened");
            ui.TogglePauseMenu();
            yield return null;
            Assert.IsFalse(ui.IsModalOpen, "Escape handler should close Task Menu");
            Assert.IsTrue(gm.playerController.ControlsEnabled, "Player controls restored after Escape");

            // 4. Mouse [X] close button click closes Task Menu & restores controls
            ui.OpenTasksPanel();
            yield return null;
            var closeBtnObj = GameObject.Find("CloseBtn");
            Assert.IsNotNull(closeBtnObj, "CloseBtn missing in ModalHeader");
            var xButton = closeBtnObj.GetComponentInChildren<Button>();
            Assert.IsNotNull(xButton, "[X] Button missing under CloseBtn");
            xButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(ui.IsModalOpen, "[X] button should close Task Menu");
            Assert.IsTrue(gm.playerController.ControlsEnabled, "Player controls restored after [X] click");

            // 5. Repeated open/close cycles do not duplicate UI objects
            int initialButtons = Object.FindObjectsByType<Button>().Length;
            for (int i = 0; i < 4; i++)
            {
                ui.OpenTasksPanel();
                yield return null;
                ui.CloseModal();
                yield return null;
            }
            Assert.AreEqual(initialButtons, Object.FindObjectsByType<Button>().Length, "Button count grew after repeated Task Menu open/close");

            // 6. Smartphone panel isolation (IsTasksMenuOpen must be false)
            ui.OpenSmartphonePanel("Home");
            yield return null;
            Assert.IsTrue(ui.IsModalOpen, "Smartphone should be open");
            Assert.IsFalse(ui.IsTasksMenuOpen, "Smartphone must NOT be marked as Task Menu");
            ui.CloseModal();
            yield return null;

            Assert.AreEqual(0, _runtimeErrors.Count, "Unexpected runtime errors in QA_05: " + string.Join(" | ", _runtimeErrors));
        }

        [UnityTest]
        public IEnumerator QA_06_PreBirthRace_StartsFromConceptionAndTransitionsToPrenatal()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/NavjeevanCity.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var gm = GameManager.Instance;
            gm.StartNewLife("QA Baby", GenderOption.Female, 2026, StartingLifeMode.FromConception);
            yield return null;
            yield return null;

            var race = Object.FindAnyObjectByType<PreBirthRaceController>();
            Assert.IsNotNull(race, "PreBirthRaceController should spawn on FromConception start");
            Assert.IsTrue(race.IsActive, "PreBirthRaceController should be active before birth");

            // Step a few frames of the race and capture screenshot from PreBirthCamera
            for (int f = 0; f < 10; f++) yield return null;
            var raceCamObj = GameObject.Find("PreBirthCamera");
            if (raceCamObj != null)
            {
                var rc = raceCamObj.GetComponent<Camera>();
                if (rc != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    var rt = new RenderTexture(1280, 720, 24);
                    rc.targetTexture = rt;
                    rc.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes("Logs/Screenshots/prebirth_race.png", tex.EncodeToPNG());
                    Object.Destroy(tex);
                    rc.targetTexture = null;
                    RenderTexture.active = null;
                    Object.Destroy(rt);
                }
            }

            // Complete race & verify clean transition to Prenatal & FirstThroughTheShell tag
            race.ForceCompleteForTest();
            yield return null;
            var contBtnObj = GameObject.Find("ContinueBtn");
            Assert.IsNotNull(contBtnObj, "ContinueBtn missing on YOU EXIST finish panel");
            contBtnObj.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.IsFalse(race.IsActive, "Race should deactivate after clicking Continue");
            Assert.IsTrue(gm.Simulation.DecisionHistory.Contains("FirstThroughTheShell"), "Winning race awards FirstThroughTheShell tag");
            Assert.IsNotNull(GameObject.Find("PrenatalPanel"), "PrenatalPanel should be active after Pre-Birth Race");

            Assert.AreEqual(0, _runtimeErrors.Count, "Unexpected runtime errors in QA_06: " + string.Join(" | ", _runtimeErrors));
        }

        private static void TryCaptureCameraPng(string relativePath)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                return;
            }
            var cam = Camera.main;
            if (cam == null) return;

            int w = 1280;
            int h = 720;
            var rt = new RenderTexture(w, h, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();

                string dir = Path.GetDirectoryName(relativePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(relativePath, tex.EncodeToPNG());
                Object.Destroy(tex);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.Destroy(rt);
            }
        }
    }
}
