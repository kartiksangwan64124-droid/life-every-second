using System.Collections.Generic;
using UnityEngine;
using LifeEverySecond.Simulation.Time;
using LifeEverySecond.Simulation.World;
using LifeEverySecond.Unity.Core;

namespace LifeEverySecond.Unity.World
{
    public class DayNightCycleController : MonoBehaviour
    {
        public Light sunLight;
        public List<Light> streetLamps = new List<Light>();

        private ParticleSystem _rainSystem;
        private Camera _mainCam;
        private WeatherType _lastWeather = (WeatherType)(-1);
        private bool _cameraFlagsInitialized;

        private readonly Color _dawnColor = new Color(1.0f, 0.72f, 0.50f);
        private readonly Color _noonColor = new Color(1.0f, 0.96f, 0.88f);
        private readonly Color _duskColor = new Color(0.96f, 0.50f, 0.32f);
        private readonly Color _nightColor = new Color(0.20f, 0.28f, 0.48f);

        private readonly Color _skyDay = new Color(0.46f, 0.73f, 0.95f);
        private readonly Color _skyDusk = new Color(0.28f, 0.19f, 0.30f);
        private readonly Color _skyNight = new Color(0.04f, 0.06f, 0.13f);
        private readonly Color _skyMonsoon = new Color(0.32f, 0.39f, 0.46f);

        private void Awake()
        {
            if (sunLight == null)
            {
                sunLight = FindAnyObjectByType<Light>();
                if (sunLight == null || sunLight.type != LightType.Directional)
                {
                    var sunObj = new GameObject("NavjeevanSun");
                    sunLight = sunObj.AddComponent<Light>();
                    sunLight.type = LightType.Directional;
                    sunLight.shadows = LightShadows.Soft;
                }
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            SetupRainParticles();
        }

        private void SetupRainParticles()
        {
            var go = new GameObject("MonsoonRain");
            go.transform.SetParent(transform, false);
            _rainSystem = go.AddComponent<ParticleSystem>();
            var main = _rainSystem.main;
            main.loop = true;
            main.startLifetime = 0.85f;
            main.startSpeed = 24f;
            main.startSize = 0.08f;
            main.maxParticles = 600;
            main.startColor = new Color(0.75f, 0.85f, 0.95f, 0.55f);

            var shape = _rainSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(45f, 1f, 45f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var emission = _rainSystem.emission;
            emission.rateOverTime = 0f;
            _rainSystem.Stop();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Simulation == null) return;

            float t = gm.Simulation.Time.Current.NormalizedTimeOfDay;
            Season season = gm.Simulation.Time.Current.GetSeason();
            WeatherType weather = gm.Simulation.World.CurrentWeather;
            float sunAngle = (t - 0.25f) * 360f;
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, 35f, 0f);

            bool isNight = t < 0.23f || t > 0.78f;
            bool isRain = weather == WeatherType.LightRain || weather == WeatherType.MonsoonStorm;
            float dayFactor = Mathf.Clamp01(Mathf.Sin((t - 0.22f) * Mathf.PI / 0.56f));

            if (t >= 0.22f && t < 0.34f)
            {
                sunLight.color = Color.Lerp(_dawnColor, _noonColor, (t - 0.22f) / 0.12f);
            }
            else if (t >= 0.34f && t < 0.66f)
            {
                sunLight.color = _noonColor;
            }
            else if (t >= 0.66f && t <= 0.79f)
            {
                sunLight.color = Color.Lerp(_noonColor, _duskColor, (t - 0.66f) / 0.13f);
            }
            else
            {
                sunLight.color = _nightColor;
            }

            // Seasonal color mood tinting
            if (season == Season.Summer && weather == WeatherType.SunnyHeat && !isNight)
                sunLight.color = Color.Lerp(sunLight.color, new Color(1.0f, 0.90f, 0.72f), 0.35f);
            else if (isRain)
                sunLight.color = Color.Lerp(sunLight.color, new Color(0.68f, 0.74f, 0.84f), 0.55f);

            float weatherDim = weather == WeatherType.MonsoonStorm ? 0.58f : (weather == WeatherType.LightRain ? 0.75f : 1.0f);
            sunLight.intensity = (isNight ? 0.24f : Mathf.Lerp(0.45f, 1.40f, dayFactor)) * weatherDim;

            Color targetSky = isNight ? _skyNight : (isRain ? Color.Lerp(_skyDusk, _skyMonsoon, dayFactor) : Color.Lerp(_skyDusk, _skyDay, dayFactor));
            RenderSettings.ambientLight = targetSky * (isNight ? 0.58f : 0.72f);
            RenderSettings.fogColor = targetSky;
            RenderSettings.fogDensity = weather == WeatherType.WinterFog ? 0.018f
                                      : (weather == WeatherType.MonsoonStorm ? 0.012f
                                      : (weather == WeatherType.LightRain ? 0.008f : 0.0038f));

            if (_mainCam == null)
            {
                _mainCam = Camera.main;
            }
            if (_mainCam != null)
            {
                if (!_cameraFlagsInitialized)
                {
                    _cameraFlagsInitialized = true;
                    _mainCam.clearFlags = CameraClearFlags.SolidColor;
                }
                _mainCam.backgroundColor = targetSky;
                if (_rainSystem != null)
                {
                    _rainSystem.transform.position = _mainCam.transform.position + new Vector3(0f, 14f, 0f);
                }
            }

            if (weather != _lastWeather && _rainSystem != null)
            {
                _lastWeather = weather;
                var emission = _rainSystem.emission;
                if (weather == WeatherType.MonsoonStorm)
                {
                    emission.rateOverTime = 420f;
                    _rainSystem.Play();
                }
                else if (weather == WeatherType.LightRain)
                {
                    emission.rateOverTime = 160f;
                    _rainSystem.Play();
                }
                else
                {
                    emission.rateOverTime = 0f;
                    _rainSystem.Stop();
                }
            }

            for (int i = 0; i < streetLamps.Count; i++)
            {
                if (streetLamps[i] != null)
                {
                    streetLamps[i].enabled = isNight || weather == WeatherType.MonsoonStorm;
                }
            }
        }
    }
}
