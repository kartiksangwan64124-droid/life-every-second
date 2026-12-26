using System.Collections.Generic;
using UnityEngine;

namespace LifeEverySecond.Unity.World
{
    /// <summary>
    /// Shared, GPU-instanced URP Lit material cache to minimize draw calls and prevent
    /// per-primitive material leaks.
    /// </summary>
    public static class MaterialPalette
    {
        private static readonly Dictionary<int, Material> _cache = new Dictionary<int, Material>();
        private static Shader _cachedShader;

        private static Shader GetBaseShader()
        {
            if (_cachedShader == null)
            {
                _cachedShader = Shader.Find("Universal Render Pipeline/Lit")
                             ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                             ?? Shader.Find("Standard");
            }
            return _cachedShader;
        }

        public static Material Get(Color color, float smoothness = 0.25f, float metallic = 0.0f)
        {
            int r = Mathf.RoundToInt(color.r * 50f);
            int g = Mathf.RoundToInt(color.g * 50f);
            int b = Mathf.RoundToInt(color.b * 50f);
            int s = Mathf.RoundToInt(smoothness * 10f);
            int m = Mathf.RoundToInt(metallic * 10f);
            int key = (r * 73856093) ^ (g * 19349663) ^ (b * 83492791) ^ (s * 49979687) ^ (m * 15485863);

            Material existing;
            if (_cache.TryGetValue(key, out existing) && existing != null)
            {
                return existing;
            }

            Shader shader = GetBaseShader();
            if (shader == null) return null;

            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            mat.name = string.Format("Mat_{0}_{1}_{2}_{3}_{4}", r, g, b, s, m);
            _cache[key] = mat;
            return mat;
        }

        public static Material Apply(GameObject go, Color color, float smoothness = 0.25f, float metallic = 0.0f, Material overrideMat = null)
        {
            if (go == null) return null;
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return null;

            Material target = overrideMat != null ? overrideMat : Get(color, smoothness, metallic);
            if (target != null)
            {
                renderer.sharedMaterial = target;
            }
            return target;
        }

        public static void ClearCache()
        {
            foreach (Material mat in _cache.Values)
            {
                if (mat != null) Object.Destroy(mat);
            }
            _cache.Clear();
            _cachedShader = null;
        }
    }
}
