using UnityEngine;

namespace LifeEverySecond.Unity.Config
{
    [CreateAssetMenu(fileName = "VisualThemeCatalog", menuName = "LIFE/Visual Theme Catalog")]
    public class VisualThemeCatalogSO : ScriptableObject
    {
        [Header("Optional Prefab Overrides (Procedural Fallbacks Used If Empty)")]
        public GameObject playerPrefabOverride;
        public GameObject npcPrefabOverride;

        [Header("Material Overrides")]
        public Material roadMaterial;
        public Material footpathMaterial;
        public Material grassMaterial;
        public Material homeWallMaterial;
        public Material schoolWallMaterial;
        public Material hospitalWallMaterial;
        public Material shopWallMaterial;
        public Material workplaceWallMaterial;
    }
}
