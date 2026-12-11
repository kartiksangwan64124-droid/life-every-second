using System.Collections.Generic;
using UnityEngine;
using LifeEverySecond.Unity.Core;

namespace LifeEverySecond.Unity.World
{
    public class DayNightCycleController : MonoBehaviour
    {
        public Light sunLight;
        public List<Light> streetLamps = new List<Light>();

        private readonly Color _dawnColor = new Color(1.0f, 0.72f, 0.52f);
        private readonly Color _noonColor = new Color(1.0f, 0.96f, 0.88f);
        private readonly Color _duskColor = new Color(0.95f, 0.52f, 0.35f);
        private readonly Color _nightColor = new Color(0.22f, 0.28f, 0.48f);

        private readonly Color _skyDay = new Color(0.45f, 0.72f, 0.94f);
        private readonly Color _skyDusk = new Color(0.26f, 0.18f, 0.28f);
        private readonly Color _skyNight = new Color(0.04f, 0.06f, 0.12f);

        private void Awake()
        {
            if (sunLight == null)
            {
                sunLight = FindFirstObjectByType<Light>();
                if (sunLight == null || sunLight.type != LightType.Directional)
                {
                    var sunObj = new GameObject("NavjeevanSun");
                    sunLight = sunObj.AddComponent<Light>();
                    sunLight.type = LightType.Directional;
                    sunLight.shadows = LightShadows.Soft;
                }
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Simulation == null) return;

            float t = gm.Simulation.Time.Current.NormalizedTimeOfDay; // 0..1 (0.25 = 6am, 0.5 = 12pm, 0.75 = 6pm)
            float sunAngle = (t - 0.25f) * 360f;
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, 35f, 0f);

            bool isNight = t < 0.23f || t > 0.78f;
            float dayFactor = Mathf.Clamp01(Mathf.Sin((t - 0.22f) * Mathf.PI / 0.56f));

            if (t >= 0.22f && t < 0.34f)
            {
                float k = (t - 0.22f) / 0.12f;
                sunLight.color = Color.Lerp(_dawnColor, _noonColor, k);
            }
            else if (t >= 0.34f && t < 0.66f)
            {
                sunLight.color = _noonColor;
            }
            else if (t >= 0.66f && t <= 0.79f)
            {
                float k = (t - 0.66f) / 0.13f;
                sunLight.color = Color.Lerp(_noonColor, _duskColor, k);
            }
            else
            {
                sunLight.color = _nightColor;
            }

            sunLight.intensity = isNight ? 0.22f : Mathf.Lerp(0.45f, 1.35f, dayFactor);

            Color ambient = isNight ? _skyNight : Color.Lerp(_skyDusk, _skyDay, dayFactor);
            RenderSettings.ambientLight = ambient * 0.65f;
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = ambient;
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
            }

            for (int i = 0; i < streetLamps.Count; i++)
            {
                if (streetLamps[i] != null)
                {
                    streetLamps[i].enabled = isNight;
                }
            }
        }
    }
}
