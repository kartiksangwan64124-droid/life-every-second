using UnityEngine;
using LifeEverySecond.Simulation.World;
using LifeEverySecond.Unity.Core;

namespace LifeEverySecond.Unity.Audio
{
    /// <summary>
    /// Lightweight procedural + spatial audio manager requiring zero paid assets.
    /// Generates compact loopable AudioClips for city traffic ambience, park birds,
    /// monsoon rain, thunder, soft background music, and footsteps.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _cityAmbientSrc;
        private AudioSource _natureAmbientSrc;
        private AudioSource _rainSrc;
        private AudioSource _musicSrc;
        private AudioSource _sfxSrc;
        private AudioLowPassFilter _indoorLowPass;

        private AudioClip _thunderClip;
        private AudioClip _footstepClip;
        private AudioClip _uiClickClip;

        private float _masterVol = 0.85f;
        private float _musicVol = 0.45f;
        private float _sfxVol = 0.80f;
        private float _ambientVol = 0.65f;

        private float _footstepTimer;
        private Transform _listenerTransform;
        private readonly Vector3 _parkCenter = new Vector3(0f, 0f, 26f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SetupSources();
            GenerateLightweightClips();
            StartAmbientBeds();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void SetupSources()
        {
            _cityAmbientSrc = CreateSource("CityAmbience", true, 0f);
            _natureAmbientSrc = CreateSource("ParkNatureAmbience", true, 0f);
            _rainSrc = CreateSource("MonsoonRainLoop", true, 0f);
            _musicSrc = CreateSource("BackgroundMusic", true, 0f);
            _sfxSrc = CreateSource("SFX_OneShot", false, 0f);

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                _listenerTransform = mainCam.transform;
                _indoorLowPass = mainCam.GetComponent<AudioLowPassFilter>();
                if (_indoorLowPass == null)
                {
                    _indoorLowPass = mainCam.gameObject.AddComponent<AudioLowPassFilter>();
                }
                _indoorLowPass.cutoffFrequency = 22000f;
            }
        }

        private AudioSource CreateSource(string label, bool loop, float spatialBlend)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = spatialBlend;
            return src;
        }

        private void GenerateLightweightClips()
        {
            // Keep sample rate low (11025 Hz) and clip lengths compact for 8 GB RAM budget
            _cityAmbientSrc.clip = BuildFilteredNoiseClip("CityHum", 11025, 2.5f, 0.12f, 0.08f);
            _natureAmbientSrc.clip = BuildBirdNatureClip("ParkBirds", 11025, 3.0f);
            _rainSrc.clip = BuildFilteredNoiseClip("RainNoise", 11025, 2.0f, 0.35f, 0.32f);
            _musicSrc.clip = BuildSoftAmbientMusicClip("NavjeevanPad", 11025, 8.0f);
            _thunderClip = BuildThunderClip("Thunder", 11025, 2.8f);
            _footstepClip = BuildFootstepClip("Footstep", 11025, 0.14f);
            _uiClickClip = BuildClickClip("UIClick", 11025, 0.06f);
        }

        private void StartAmbientBeds()
        {
            if (_cityAmbientSrc.clip != null) _cityAmbientSrc.Play();
            if (_natureAmbientSrc.clip != null) _natureAmbientSrc.Play();
            if (_musicSrc.clip != null) _musicSrc.Play();
            if (_rainSrc.clip != null) _rainSrc.Play();
            ApplyVolumes(0f, false);
        }

        public void SetVolumes(float master, float music, float sfx, float ambient)
        {
            _masterVol = Mathf.Clamp01(master);
            _musicVol = Mathf.Clamp01(music);
            _sfxVol = Mathf.Clamp01(sfx);
            _ambientVol = Mathf.Clamp01(ambient);
            AudioListener.volume = _masterVol;
        }

        public void PlayThunder()
        {
            if (_sfxSrc != null && _thunderClip != null)
            {
                _sfxSrc.PlayOneShot(_thunderClip, _sfxVol * 0.85f);
            }
        }

        public void PlayUIClick()
        {
            if (_sfxSrc != null && _uiClickClip != null)
            {
                _sfxSrc.PlayOneShot(_uiClickClip, _sfxVol * 0.35f);
            }
        }

        public void NotifyFootstep(float moveSpeed, float deltaTime)
        {
            if (moveSpeed < 0.8f || _sfxSrc == null || _footstepClip == null)
            {
                _footstepTimer = 0f;
                return;
            }
            float interval = moveSpeed > 5.0f ? 0.30f : 0.44f;
            _footstepTimer += deltaTime;
            if (_footstepTimer >= interval)
            {
                _footstepTimer = 0f;
                _sfxSrc.pitch = Random.Range(0.92f, 1.08f);
                _sfxSrc.PlayOneShot(_footstepClip, _sfxVol * 0.32f);
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Simulation == null) return;

            WeatherType weather = gm.Simulation.World.CurrentWeather;
            float targetRain = weather == WeatherType.MonsoonStorm ? 1.0f
                             : (weather == WeatherType.LightRain ? 0.48f : 0f);

            bool isIndoors = false;
            if (gm.playerController != null)
            {
                Vector3 p = gm.playerController.transform.position;
                // Simple bounding check for indoor muffling inside Sharma Residence / School / Shop / Hospital / Workplace
                isIndoors = (Mathf.Abs(p.x - (-28f)) < 5.8f && Mathf.Abs(p.z - (-24f)) < 4.8f)
                         || (Mathf.Abs(p.x - 40f) < 7.8f && Mathf.Abs(p.z - 24f) < 5.8f)
                         || (Mathf.Abs(p.x - (-26f)) < 4.8f && Mathf.Abs(p.z - 18f) < 3.8f)
                         || (Mathf.Abs(p.x - 42f) < 6.8f && Mathf.Abs(p.z - (-24f)) < 4.8f)
                         || (Mathf.Abs(p.x - 10f) < 7.8f && Mathf.Abs(p.z - (-38f)) < 5.8f);
            }

            ApplyVolumes(targetRain, isIndoors);
        }

        private void ApplyVolumes(float rainFactor, bool isIndoors)
        {
            float parkWeight = 0.22f;
            var gm = GameManager.Instance;
            if (gm != null && gm.playerController != null)
            {
                float d = Vector3.Distance(gm.playerController.transform.position, _parkCenter);
                parkWeight = Mathf.Lerp(1.0f, 0.15f, Mathf.Clamp01(d / 38f));
            }

            float indoorDamp = isIndoors ? 0.35f : 1.0f;
            if (_cityAmbientSrc != null) _cityAmbientSrc.volume = _ambientVol * 0.28f * indoorDamp;
            if (_natureAmbientSrc != null) _natureAmbientSrc.volume = _ambientVol * 0.32f * parkWeight * indoorDamp * (1f - rainFactor * 0.65f);
            if (_rainSrc != null) _rainSrc.volume = _ambientVol * 0.55f * rainFactor * (isIndoors ? 0.45f : 1.0f);
            if (_musicSrc != null) _musicSrc.volume = _musicVol * 0.30f;

            if (_indoorLowPass != null)
            {
                float targetCutoff = isIndoors ? 1400f : 22000f;
                _indoorLowPass.cutoffFrequency = Mathf.Lerp(_indoorLowPass.cutoffFrequency, targetCutoff, Time.deltaTime * 6f);
            }
            if (_listenerTransform == null && Camera.main != null)
            {
                _listenerTransform = Camera.main.transform;
                _indoorLowPass = Camera.main.GetComponent<AudioLowPassFilter>() ?? Camera.main.gameObject.AddComponent<AudioLowPassFilter>();
            }
        }

        private static AudioClip BuildFilteredNoiseClip(string name, int sampleRate, float seconds, float alpha, float gain)
        {
            int samples = Mathf.RoundToInt(sampleRate * seconds);
            float[] data = new float[samples];
            float prev = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev + alpha * (white - prev);
                data[i] = prev * gain;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildBirdNatureClip(string name, int sampleRate, float seconds)
        {
            int samples = Mathf.RoundToInt(sampleRate * seconds);
            float[] data = new float[samples];
            float prev = 0f;
            var rng = new System.Random(4211);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev + 0.04f * (white - prev);
                float chirp = 0f;
                if ((t > 0.35f && t < 0.50f) || (t > 1.75f && t < 1.92f) || (t > 2.30f && t < 2.40f))
                {
                    float freq = 2200f + Mathf.Sin(t * 48f) * 450f;
                    chirp = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.09f;
                }
                data[i] = prev * 0.06f + chirp;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSoftAmbientMusicClip(string name, int sampleRate, float seconds)
        {
            int samples = Mathf.RoundToInt(sampleRate * seconds);
            float[] data = new float[samples];
            // Soft pentatonic warm pad (C4, D4, E4, G4, A4)
            float[] freqs = new float[] { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f };
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t / seconds);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * t + f * 0.8f);
                }
                data[i] = (sum / freqs.Length) * 0.14f * (0.65f + 0.35f * env);
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildThunderClip(string name, int sampleRate, float seconds)
        {
            int samples = Mathf.RoundToInt(sampleRate * seconds);
            float[] data = new float[samples];
            float prev = 0f;
            var rng = new System.Random(9001);
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float env = Mathf.Exp(-norm * 2.8f) * Mathf.Clamp01(norm * 18f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev + 0.05f * (white - prev);
                data[i] = prev * env * 1.4f;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildFootstepClip(string name, int sampleRate, float seconds)
        {
            int samples = Mathf.RoundToInt(sampleRate * seconds);
            float[] data = new float[samples];
            var rng = new System.Random(303);
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float env = Mathf.Exp(-norm * 22f);
                float thud = Mathf.Sin(2f * Mathf.PI * 115f * i / sampleRate);
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                data[i] = (thud * 0.5f + grit) * env * 0.4f;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildClickClip(string name, int sampleRate, float seconds)
        {
            int samples = Mathf.RoundToInt(sampleRate * seconds);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float env = Mathf.Exp(-norm * 35f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 820f * i / sampleRate) * env * 0.25f;
            }
            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
