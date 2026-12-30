using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using LifeEverySecond.Simulation;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.Events;
using LifeEverySecond.Simulation.Save;
using LifeEverySecond.Simulation.Time;
using LifeEverySecond.Unity.Audio;
using LifeEverySecond.Unity.Config;
using LifeEverySecond.Unity.NPC;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;
using LifeEverySecond.Unity.World;

namespace LifeEverySecond.Unity.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Config")]
        public LifeGameConfigSO configAsset;

        [Header("Scene Systems")]
        public NavjeevanNeighborhoodBuilder worldBuilder;
        public NPCSimulationDirector npcDirector;
        public PlayerController playerController;
        public ThirdPersonCameraController cameraController;
        public UIManager uiManager;

        public SimulationManager Simulation { get; private set; }
        public SaveSystem SaveSys { get; private set; }
        public GameSettingsData Settings { get; private set; }

        private int _lastAutoSaveDay = -1;
        private bool _isModalPaused;
        private string _settingsPath;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            string saveDir = Path.Combine(Application.persistentDataPath, "Saves");
            SaveSys = new SaveSystem(new FileSaveStorage(saveDir));
            _settingsPath = Path.Combine(Application.persistentDataPath, "settings.json");
            Settings = GameSettingsData.LoadFromFile(_settingsPath);
        }

        private void Start()
        {
            if (worldBuilder != null)
            {
                worldBuilder.BuildIfNeeded();
            }

            if (playerController != null)
            {
                playerController.OnPausePressed += HandlePauseToggle;
            }

            ApplySettings(Settings, false);
            SetGameplayInputActive(false);
            if (uiManager != null) uiManager.ShowMainMenu();
        }

        private void OnDestroy()
        {
            if (playerController != null)
            {
                playerController.OnPausePressed -= HandlePauseToggle;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (Simulation == null || _isModalPaused) return;

            Simulation.StepRealTime(Time.deltaTime);

            // Daily autosave when day changes
            if (Simulation.LifeCycle.IsAlive && !Simulation.LifeCycle.IsPrenatal)
            {
                if (_lastAutoSaveDay != Simulation.Time.TotalSimDays && Simulation.Time.TotalSimDays > 0)
                {
                    _lastAutoSaveDay = Simulation.Time.TotalSimDays;
                    string err;
                    SaveSys.Save(Simulation, "autosave", out err);
                }
            }
        }

        public void StartNewLife(string playerName, GenderOption gender, int seed, StartingLifeMode mode)
        {
            SimulationConfig cfg = configAsset != null
                ? configAsset.ToSimulationConfig()
                : SimulationConfig.CreateDefault();

            Simulation = new SimulationManager(playerName, gender, seed, mode, cfg);
            BindSimulationEvents();

            _lastAutoSaveDay = Simulation.Time.TotalSimDays;
            _isModalPaused = false;

            var homePos = Simulation.World.PlayerPosition;
            TeleportPlayer(new Vector3(homePos.X, 0.1f, homePos.Z + 5.5f));
            if (npcDirector != null) npcDirector.RebuildAgentsFromSimulation(this);

            if (mode == StartingLifeMode.FromConception)
            {
                SetGameplayInputActive(false);
                if (uiManager != null) uiManager.HideAllForPreBirthRace();
                var race = FindAnyObjectByType<PreBirthRaceController>();
                if (race == null)
                {
                    var raceObj = new GameObject("PreBirthRaceController");
                    race = raceObj.AddComponent<PreBirthRaceController>();
                }
                race.BeginRace(delegate(bool won, float timeSec, int overtakes, float topSpeed)
                {
                    if (Simulation != null)
                    {
                        if (won)
                        {
                            Simulation.Stats.ModifyReputation(3f);
                            if (!Simulation.DecisionHistory.Contains("FirstThroughTheShell"))
                                Simulation.DecisionHistory.Add("FirstThroughTheShell");
                            Simulation.AddJournal(string.Format("Won the Race of Life ({0:0.0}s, {1} overtakes)!", timeSec, overtakes));
                        }
                    }
                    if (uiManager != null) uiManager.ShowPrenatalTimeline();
                });
            }
            else
            {
                SetGameplayInputActive(true);
                if (uiManager != null) uiManager.ShowGameplayHUD();
            }
        }

        public bool SaveToSlot(string slotId, out string error)
        {
            if (Simulation == null)
            {
                error = "No active life to save.";
                return false;
            }
            bool ok = SaveSys.Save(Simulation, slotId, out error);
            if (ok && uiManager != null) uiManager.ShowNotificationToast("Game saved to " + slotId + ".");
            return ok;
        }

        public bool LoadFromSlot(string slotId, out string error)
        {
            SimulationConfig cfg = configAsset != null
                ? configAsset.ToSimulationConfig()
                : SimulationConfig.CreateDefault();

            var loaded = new SimulationManager("Citizen", GenderOption.Male, 101, StartingLifeMode.MvpAgeTen, cfg);
            if (!SaveSys.Load(loaded, slotId, out error))
            {
                return false;
            }

            Simulation = loaded;
            BindSimulationEvents();
            _lastAutoSaveDay = Simulation.Time.TotalSimDays;
            _isModalPaused = false;

            var pos = Simulation.World.PlayerPosition;
            TeleportPlayer(new Vector3(pos.X, 0.1f, pos.Z));
            if (npcDirector != null) npcDirector.RebuildAgentsFromSimulation(this);

            if (Simulation.LifeCycle.IsPrenatal)
            {
                SetGameplayInputActive(false);
                if (uiManager != null) uiManager.ShowPrenatalTimeline();
            }
            else
            {
                SetGameplayInputActive(true);
                if (uiManager != null) uiManager.ShowGameplayHUD();
            }
            if (uiManager != null) uiManager.ShowNotificationToast("Loaded " + slotId + ".");
            return true;
        }

        public List<SaveSlotMetadata> GetSaveSlots()
        {
            return SaveSys != null ? SaveSys.GetAllSlotsMetadata() : new List<SaveSlotMetadata>();
        }

        public void TeleportPlayer(Vector3 worldPos)
        {
            if (playerController == null) return;
            var cc = playerController.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerController.transform.position = worldPos;
            if (cc != null) cc.enabled = true;
        }

        public void SetGameplayInputActive(bool active)
        {
            if (playerController != null) playerController.ControlsEnabled = active;
            if (cameraController != null) cameraController.OrbitEnabled = active;
            _isModalPaused = !active;
        }

        /// <summary>
        /// Rebinds scene-local references when transitioning from MainMenu to NavjeevanCity
        /// while keeping the DontDestroyOnLoad GameManager alive.
        /// </summary>
        public void RebindSceneReferences(
            NavjeevanNeighborhoodBuilder newWorldBuilder,
            NPCSimulationDirector newNpcDirector,
            PlayerController newPlayerController,
            ThirdPersonCameraController newCameraController,
            UIManager newUiManager)
        {
            if (playerController != null)
            {
                playerController.OnPausePressed -= HandlePauseToggle;
            }

            if (newWorldBuilder != null) worldBuilder = newWorldBuilder;
            if (newNpcDirector != null) npcDirector = newNpcDirector;
            if (newPlayerController != null) playerController = newPlayerController;
            if (newCameraController != null) cameraController = newCameraController;
            if (newUiManager != null) uiManager = newUiManager;

            if (playerController != null)
            {
                playerController.OnPausePressed += HandlePauseToggle;
            }
            if (worldBuilder != null)
            {
                worldBuilder.BuildIfNeeded();
            }
        }

        public void SetSimulationSpeed(SimulationSpeed speed)
        {
            if (Simulation != null) Simulation.Time.SetSpeed(speed);
        }

        public void SetQualityLevel(int index)
        {
            string[] names = QualitySettings.names;
            if (names != null && index >= 0 && index < names.Length)
            {
                QualitySettings.SetQualityLevel(index, true);
                if (Settings != null)
                {
                    Settings.QualityLevel = index;
                    string err;
                    GameSettingsData.SaveToFile(Settings, _settingsPath, out err);
                }
                if (uiManager != null) uiManager.ShowNotificationToast("Graphics Quality: " + names[index]);
            }
        }

        public void ApplySettings(GameSettingsData data, bool saveToDisk = true)
        {
            if (data == null) return;
            data.Clamp();
            Settings = data;

            string[] names = QualitySettings.names;
            if (names != null && data.QualityLevel >= 0 && data.QualityLevel < names.Length)
            {
                QualitySettings.SetQualityLevel(data.QualityLevel, true);
            }

            QualitySettings.vSyncCount = data.VSync ? 1 : 0;
            QualitySettings.antiAliasing = data.AntiAliasing;
            if (data.ShadowQuality == 0) QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
            else if (data.ShadowQuality == 1) QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
            else QualitySettings.shadows = UnityEngine.ShadowQuality.All;

            var urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset != null)
            {
                urpAsset.renderScale = data.RenderScale;
                urpAsset.msaaSampleCount = data.AntiAliasing == 0 ? 1 : data.AntiAliasing;
            }

            if (!Application.isEditor)
            {
                Screen.SetResolution(data.ResolutionWidth, data.ResolutionHeight, data.Fullscreen);
            }

            if (cameraController != null)
            {
                cameraController.mouseSensitivity = data.MouseSensitivity;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetVolumes(data.MasterVolume, data.MusicVolume, data.SfxVolume, data.AmbientVolume);
            }

            if (saveToDisk && !string.IsNullOrEmpty(_settingsPath))
            {
                string err;
                GameSettingsData.SaveToFile(data, _settingsPath, out err);
            }
        }

        private void HandlePauseToggle()
        {
            if (Simulation == null) return;
            if (uiManager != null) uiManager.TogglePauseMenu();
        }

        private void BindSimulationEvents()
        {
            if (Simulation == null) return;
            Simulation.Events.OnEventTriggered += delegate(GameEventDefinition ev)
            {
                SetGameplayInputActive(false);
                if (uiManager != null) uiManager.ShowEventModal(ev);
            };
            Simulation.LifeCycle.OnDeath += delegate(string cause)
            {
                SetGameplayInputActive(false);
                if (uiManager != null) uiManager.ShowDeathSummary(cause);
            };
        }
    }
}
