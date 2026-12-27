#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using LifeEverySecond.Unity.Audio;
using LifeEverySecond.Unity.Config;
using LifeEverySecond.Unity.Core;
using LifeEverySecond.Unity.NPC;
using LifeEverySecond.Unity.Player;
using LifeEverySecond.Unity.UI;
using LifeEverySecond.Unity.World;

namespace LifeEverySecond.Editor
{
    public static class LifeProjectSetupEditor
    {
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameWorldScenePath = "Assets/_Project/Scenes/NavjeevanCity.unity";
        private const string ConfigAssetPath = "Assets/_Project/Resources/Config/LifeGameConfig.asset";
        private const string ThemeAssetPath = "Assets/_Project/Resources/Config/VisualThemeCatalog.asset";

        [MenuItem("LIFE/Setup Navjeevan City Scene & Config")]
        public static void SetupSceneAndConfig()
        {
            EnsureProjectFolders();

            var cfg = EnsureLifeGameConfig();
            var theme = EnsureVisualThemeCatalogWithMaterials();
            var playerPrefab = EnsurePlayerPrefab();
            var systemsPrefab = EnsureGameSystemsPrefab();

            CreateMainMenuScene(cfg, theme);
            CreateNavjeevanCityScene(cfg, theme, playerPrefab, systemsPrefab);

            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ValidateAllScenes();
            Debug.Log("LIFE: EVERY SECOND — Full project folders, URP materials, prefabs, scenes, and build settings configured!");
        }

        public static void SetupAndValidateFromBatch()
        {
            try
            {
                SetupSceneAndConfig();
                int missing = ValidateAllScenes();
                if (missing > 0)
                {
                    Debug.LogError("LIFE: Missing script references found: " + missing);
                    EditorApplication.Exit(2);
                    return;
                }
                Debug.Log("LIFE: Batch setup and scene validation PASSED.");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("LIFE/Validate All Build Scenes")]
        public static int ValidateAllScenes()
        {
            int missingTotal = 0;
            var scenes = EditorBuildSettings.scenes;
            Debug.Log("LIFE: Validating " + scenes.Length + " scenes in Build Settings...");
            for (int i = 0; i < scenes.Length; i++)
            {
                var sc = scenes[i];
                if (string.IsNullOrEmpty(sc.path)) continue;
                var opened = EditorSceneManager.OpenScene(sc.path, OpenSceneMode.Single);
                int sceneMissing = 0;
                var roots = opened.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    var transforms = roots[r].GetComponentsInChildren<Transform>(true);
                    for (int t = 0; t < transforms.Length; t++)
                    {
                        sceneMissing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transforms[t].gameObject);
                    }
                }
                missingTotal += sceneMissing;
                Debug.Log(string.Format("LIFE: Scene [{0}] {1} — roots: {2}, missing scripts: {3}", i, sc.path, roots.Length, sceneMissing));
            }
            return missingTotal;
        }

        private static void EnsureProjectFolders()
        {
            string[] folders = new string[]
            {
                "Assets/_Project/Scenes",
                "Assets/_Project/Scripts",
                "Assets/_Project/Prefabs",
                "Assets/_Project/Materials",
                "Assets/_Project/Models",
                "Assets/_Project/Audio",
                "Assets/_Project/UI",
                "Assets/_Project/Settings",
                "Assets/_Project/Resources/Config"
            };
            for (int i = 0; i < folders.Length; i++)
            {
                EnsureFolder(folders[i]);
            }
        }

        private static LifeGameConfigSO EnsureLifeGameConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<LifeGameConfigSO>(ConfigAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<LifeGameConfigSO>();
                AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
            }
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static VisualThemeCatalogSO EnsureVisualThemeCatalogWithMaterials()
        {
            var theme = AssetDatabase.LoadAssetAtPath<VisualThemeCatalogSO>(ThemeAssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<VisualThemeCatalogSO>();
                AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            }

            theme.grassMaterial = EnsureUrpMaterial("Mat_Grass", new Color(0.24f, 0.38f, 0.22f), 0.12f, 0f);
            theme.roadMaterial = EnsureUrpMaterial("Mat_Road", new Color(0.15f, 0.16f, 0.18f), 0.18f, 0f);
            theme.footpathMaterial = EnsureUrpMaterial("Mat_Footpath", new Color(0.62f, 0.60f, 0.56f), 0.15f, 0f);
            theme.homeWallMaterial = EnsureUrpMaterial("Mat_HomeWall", new Color(0.93f, 0.86f, 0.74f), 0.18f, 0f);
            theme.schoolWallMaterial = EnsureUrpMaterial("Mat_SchoolWall", new Color(0.95f, 0.89f, 0.68f), 0.18f, 0f);
            theme.shopWallMaterial = EnsureUrpMaterial("Mat_ShopWall", new Color(0.90f, 0.78f, 0.56f), 0.18f, 0f);
            theme.hospitalWallMaterial = EnsureUrpMaterial("Mat_HospitalWall", new Color(0.94f, 0.96f, 0.98f), 0.22f, 0f);
            theme.workplaceWallMaterial = EnsureUrpMaterial("Mat_WorkplaceWall", new Color(0.32f, 0.42f, 0.54f), 0.35f, 0.15f);

            EditorUtility.SetDirty(theme);
            return theme;
        }

        private static Material EnsureUrpMaterial(string name, Color color, float smoothness, float metallic)
        {
            string path = "Assets/_Project/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                             ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                             ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.name = name;
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject EnsurePlayerPrefab()
        {
            string path = "Assets/_Project/Prefabs/PlayerCharacter.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject("PlayerCharacter");
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.55f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.78f, 0f);
            var pc = go.AddComponent<PlayerController>();
            var interactor = go.AddComponent<PlayerInteractor>();
            interactor.playerController = pc;

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject EnsureGameSystemsPrefab()
        {
            string path = "Assets/_Project/Prefabs/GameSystems.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject("GameSystems");
            root.AddComponent<GameManager>();
            root.AddComponent<DayNightCycleController>();
            root.AddComponent<NavjeevanNeighborhoodBuilder>();
            root.AddComponent<NPCSimulationDirector>();
            root.AddComponent<UIManager>();
            root.AddComponent<AudioManager>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateMainMenuScene(LifeGameConfigSO cfg, VisualThemeCatalogSO theme)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Directional Light");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.color = new Color(1.0f, 0.95f, 0.86f);
            light.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(45f, 35f, 0f);

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.14f, 0.24f);
            camObj.AddComponent<AudioListener>();
            camObj.transform.position = new Vector3(-16f, 12f, -34f);
            camObj.transform.LookAt(new Vector3(0f, 2f, 0f));

            var esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            var bootstrapObj = new GameObject("GameBootstrap");
            bootstrapObj.AddComponent<GameBootstrap>();

            var gmObj = new GameObject("GameManager");
            var gm = gmObj.AddComponent<GameManager>();
            gm.configAsset = cfg;

            var dncObj = new GameObject("DayNightCycle");
            var dnc = dncObj.AddComponent<DayNightCycleController>();
            dnc.sunLight = light;

            var wbObj = new GameObject("NavjeevanNeighborhoodBuilder");
            var wb = wbObj.AddComponent<NavjeevanNeighborhoodBuilder>();
            wb.visualCatalog = theme;
            wb.dayNightController = dnc;
            gm.worldBuilder = wb;

            var npcObj = new GameObject("NPCSimulationDirector");
            gm.npcDirector = npcObj.AddComponent<NPCSimulationDirector>();

            var uiObj = new GameObject("UIManager");
            gm.uiManager = uiObj.AddComponent<UIManager>();

            var audioObj = new GameObject("AudioManager");
            audioObj.AddComponent<AudioManager>();

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void CreateNavjeevanCityScene(LifeGameConfigSO cfg, VisualThemeCatalogSO theme, GameObject playerPrefab, GameObject systemsPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("NavjeevanSun");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.color = new Color(1.0f, 0.96f, 0.88f);
            light.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(50f, 35f, 0f);

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.46f, 0.73f, 0.95f);
            camObj.AddComponent<AudioListener>();
            var tpc = camObj.AddComponent<ThirdPersonCameraController>();
            camObj.transform.position = new Vector3(-28f, 5.5f, -22f);

            var esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            var bootstrapObj = new GameObject("GameBootstrap");
            bootstrapObj.AddComponent<GameBootstrap>();

            var gmObj = new GameObject("GameManager");
            var gm = gmObj.AddComponent<GameManager>();
            gm.configAsset = cfg;
            gm.cameraController = tpc;

            var dncObj = new GameObject("DayNightCycle");
            var dnc = dncObj.AddComponent<DayNightCycleController>();
            dnc.sunLight = light;

            var wbObj = new GameObject("NavjeevanNeighborhoodBuilder");
            var wb = wbObj.AddComponent<NavjeevanNeighborhoodBuilder>();
            wb.visualCatalog = theme;
            wb.dayNightController = dnc;
            gm.worldBuilder = wb;

            var npcObj = new GameObject("NPCSimulationDirector");
            gm.npcDirector = npcObj.AddComponent<NPCSimulationDirector>();

            GameObject playerObj;
            if (playerPrefab != null)
            {
                playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            }
            else
            {
                playerObj = new GameObject("PlayerCharacter");
                playerObj.AddComponent<CharacterController>();
                playerObj.AddComponent<PlayerController>();
                playerObj.AddComponent<PlayerInteractor>();
            }
            playerObj.transform.position = new Vector3(-28f, 0.1f, -15.5f);
            var pc = playerObj.GetComponent<PlayerController>();
            pc.cameraTransform = camObj.transform;
            tpc.target = playerObj.transform;
            gm.playerController = pc;

            var uiObj = new GameObject("UIManager");
            var ui = uiObj.AddComponent<UIManager>();
            gm.uiManager = ui;

            var interactor = playerObj.GetComponent<PlayerInteractor>();
            if (interactor != null)
            {
                interactor.playerController = pc;
                interactor.uiManager = ui;
            }

            var audioObj = new GameObject("AudioManager");
            audioObj.AddComponent<AudioManager>();

            RenderSettings.sun = light;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0038f;
            RenderSettings.fogColor = new Color(0.46f, 0.73f, 0.95f);

            EditorSceneManager.SaveScene(scene, GameWorldScenePath);
        }

        private static void UpdateBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameWorldScenePath, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int idx = path.LastIndexOf('/');
            string parent = path.Substring(0, idx);
            string child = path.Substring(idx + 1);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
