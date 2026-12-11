#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LifeEverySecond.Unity.Config;
using LifeEverySecond.Unity.Core;

namespace LifeEverySecond.Editor
{
    public static class LifeProjectSetupEditor
    {
        [MenuItem("LIFE/Setup Navjeevan City Scene & Config")]
        public static void SetupSceneAndConfig()
        {
            EnsureFolder("Assets/_Project/ScriptableObjects");
            EnsureFolder("Assets/_Project/ScriptableObjects/ConfigData");

            var cfgPath = "Assets/_Project/ScriptableObjects/ConfigData/LifeGameConfig.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<LifeGameConfigSO>(cfgPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<LifeGameConfigSO>();
                AssetDatabase.CreateAsset(cfg, cfgPath);
            }

            var themePath = "Assets/_Project/ScriptableObjects/ConfigData/VisualThemeCatalog.asset";
            var theme = AssetDatabase.LoadAssetAtPath<VisualThemeCatalogSO>(themePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<VisualThemeCatalogSO>();
                AssetDatabase.CreateAsset(theme, themePath);
            }

            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var bootstrap = new GameObject("GameBootstrap");
            bootstrap.AddComponent<GameBootstrap>();
            var gmObj = new GameObject("GameManager");
            var gm = gmObj.AddComponent<GameManager>();
            gm.configAsset = cfg;

            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/NavjeevanCity.unity");
            Debug.Log("LIFE: EVERY SECOND — NavjeevanCity scene and ScriptableObjects initialized!");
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
