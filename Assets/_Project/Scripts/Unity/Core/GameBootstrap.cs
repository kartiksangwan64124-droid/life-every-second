using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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
            // Ensure EventSystem with Unity Input System UI module
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }

            // Ensure GameManager
            var gm = FindFirstObjectByType<GameManager>();
            if (gm == null)
            {
                var gmObj = new GameObject("GameManager");
                gm = gmObj.AddComponent<GameManager>();
            }

            // Ensure DayNightCycleController
            var dnc = FindFirstObjectByType<DayNightCycleController>();
            if (dnc == null)
            {
                var dncObj = new GameObject("DayNightCycle");
                dnc = dncObj.AddComponent<DayNightCycleController>();
            }

            // Ensure NavjeevanNeighborhoodBuilder
            var wb = FindFirstObjectByType<NavjeevanNeighborhoodBuilder>();
            if (wb == null)
            {
                var wbObj = new GameObject("NavjeevanNeighborhoodBuilder");
                wb = wbObj.AddComponent<NavjeevanNeighborhoodBuilder>();
            }
            wb.dayNightController = dnc;
            gm.worldBuilder = wb;

            // Ensure NPCSimulationDirector
            var npcDir = FindFirstObjectByType<NPCSimulationDirector>();
            if (npcDir == null)
            {
                var dirObj = new GameObject("NPCSimulationDirector");
                npcDir = dirObj.AddComponent<NPCSimulationDirector>();
            }
            gm.npcDirector = npcDir;

            // Ensure Camera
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

            // Ensure PlayerController & Interactor
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc == null)
            {
                var pObj = new GameObject("PlayerCharacter");
                pObj.transform.position = new Vector3(-28f, 0.1f, -15.8f);
                pc = pObj.AddComponent<PlayerController>();
            }
            pc.cameraTransform = mainCam.transform;
            tpc.target = pc.transform;
            gm.playerController = pc;

            var interactor = pc.GetComponent<PlayerInteractor>();
            if (interactor == null) interactor = pc.gameObject.AddComponent<PlayerInteractor>();
            interactor.playerController = pc;

            // Ensure UIManager
            var ui = FindFirstObjectByType<UIManager>();
            if (ui == null)
            {
                var uiObj = new GameObject("UIManager");
                ui = uiObj.AddComponent<UIManager>();
            }
            interactor.uiManager = ui;
            gm.uiManager = ui;
        }
    }
}
