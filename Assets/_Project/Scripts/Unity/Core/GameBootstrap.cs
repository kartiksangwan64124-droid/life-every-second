using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using LifeEverySecond.Unity.Audio;
using LifeEverySecond.Unity.Config;
using LifeEverySecond.Unity.NPC;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;
using LifeEverySecond.Unity.World;

namespace LifeEverySecond.Unity.Core
{
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }

            var gm = FindAnyObjectByType<GameManager>();
            if (gm == null)
            {
                var gmObj = new GameObject("GameManager");
                gm = gmObj.AddComponent<GameManager>();
            }
            if (gm.configAsset == null)
            {
                gm.configAsset = Resources.Load<LifeGameConfigSO>("Config/LifeGameConfig");
            }

            var dnc = FindAnyObjectByType<DayNightCycleController>();
            if (dnc == null)
            {
                var dncObj = new GameObject("DayNightCycle");
                dnc = dncObj.AddComponent<DayNightCycleController>();
            }

            var wb = FindAnyObjectByType<NavjeevanNeighborhoodBuilder>();
            if (wb == null)
            {
                var wbObj = new GameObject("NavjeevanNeighborhoodBuilder");
                wb = wbObj.AddComponent<NavjeevanNeighborhoodBuilder>();
            }
            if (wb.visualCatalog == null)
            {
                wb.visualCatalog = Resources.Load<VisualThemeCatalogSO>("Config/VisualThemeCatalog");
            }
            wb.dayNightController = dnc;
            gm.worldBuilder = wb;

            var npcDir = FindAnyObjectByType<NPCSimulationDirector>();
            if (npcDir == null)
            {
                var dirObj = new GameObject("NPCSimulationDirector");
                npcDir = dirObj.AddComponent<NPCSimulationDirector>();
            }
            gm.npcDirector = npcDir;

            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }
            var tpc = mainCam.GetComponent<ThirdPersonCameraController>();
            if (tpc == null) tpc = mainCam.gameObject.AddComponent<ThirdPersonCameraController>();
            gm.cameraController = tpc;

            var pc = FindAnyObjectByType<PlayerController>();
            if (pc == null)
            {
                var pObj = new GameObject("PlayerCharacter");
                pObj.transform.position = new Vector3(-28f, 0.1f, -15.5f);
                pc = pObj.AddComponent<PlayerController>();
            }
            pc.cameraTransform = mainCam.transform;
            tpc.target = pc.transform;
            gm.playerController = pc;

            var interactor = pc.GetComponent<PlayerInteractor>();
            if (interactor == null) interactor = pc.gameObject.AddComponent<PlayerInteractor>();
            interactor.playerController = pc;

            var ui = FindAnyObjectByType<UIManager>();
            if (ui == null)
            {
                var uiObj = new GameObject("UIManager");
                ui = uiObj.AddComponent<UIManager>();
            }
            interactor.uiManager = ui;
            gm.uiManager = ui;

            if (FindAnyObjectByType<AudioManager>() == null)
            {
                var audioObj = new GameObject("AudioManager");
                audioObj.AddComponent<AudioManager>();
            }

            // If a DontDestroyOnLoad GameManager persisted from a previous scene, rebind to this scene's objects.
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RebindSceneReferences(wb, npcDir, pc, tpc, ui);
            }
        }
    }
}
