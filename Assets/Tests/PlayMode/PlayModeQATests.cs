using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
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
