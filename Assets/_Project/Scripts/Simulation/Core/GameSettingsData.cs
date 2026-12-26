using System;
using System.Collections.Generic;
using System.IO;

namespace LifeEverySecond.Simulation.Core
{
    /// <summary>
    /// Platform-independent graphics, display, input, and audio settings model.
    /// Persisted to JSON and clamped safely against invalid values on load.
    /// </summary>
    public sealed class GameSettingsData
    {
        public int SchemaVersion = 1;

        // Graphics
        public int QualityLevel = 1;      // 0=Low, 1=Medium, 2=High, 3=Ultra (default Medium for Ryzen 5 / 8GB)
        public int ResolutionWidth = 1280;
        public int ResolutionHeight = 720;
        public bool Fullscreen = true;
        public bool VSync = true;
        public int ShadowQuality = 1;     // 0=Off/Low, 1=Medium, 2=High
        public int AntiAliasing = 2;      // 0, 2, 4
        public float RenderScale = 1.0f;  // 0.5 .. 1.0

        // Controls
        public float MouseSensitivity = 0.22f;

        // Audio (0..1)
        public float MasterVolume = 0.85f;
        public float MusicVolume = 0.45f;
        public float SfxVolume = 0.80f;
        public float AmbientVolume = 0.65f;

        public void Clamp()
        {
            if (QualityLevel < 0) QualityLevel = 0;
            if (QualityLevel > 3) QualityLevel = 3;

            if (ResolutionWidth < 640) ResolutionWidth = 640;
            if (ResolutionWidth > 7680) ResolutionWidth = 7680;
            if (ResolutionHeight < 360) ResolutionHeight = 360;
            if (ResolutionHeight > 4320) ResolutionHeight = 4320;

            if (ShadowQuality < 0) ShadowQuality = 0;
            if (ShadowQuality > 2) ShadowQuality = 2;

            if (AntiAliasing != 0 && AntiAliasing != 2 && AntiAliasing != 4)
                AntiAliasing = 2;

            RenderScale = ClampRange(RenderScale, 0.5f, 1.0f);
            MouseSensitivity = ClampRange(MouseSensitivity, 0.06f, 0.60f);

            MasterVolume = ClampRange(MasterVolume, 0f, 1f);
            MusicVolume = ClampRange(MusicVolume, 0f, 1f);
            SfxVolume = ClampRange(SfxVolume, 0f, 1f);
            AmbientVolume = ClampRange(AmbientVolume, 0f, 1f);
        }

        public string ToJson()
        {
            Clamp();
            var d = new Dictionary<string, object>();
            d["schema"] = SchemaVersion;
            d["quality"] = QualityLevel;
            d["resW"] = ResolutionWidth;
            d["resH"] = ResolutionHeight;
            d["fullscreen"] = Fullscreen;
            d["vsync"] = VSync;
            d["shadow"] = ShadowQuality;
            d["aa"] = AntiAliasing;
            d["renderScale"] = RenderScale;
            d["sens"] = MouseSensitivity;
            d["masterVol"] = MasterVolume;
            d["musicVol"] = MusicVolume;
            d["sfxVol"] = SfxVolume;
            d["ambientVol"] = AmbientVolume;
            return JsonCodec.Serialize(d);
        }

        public static GameSettingsData FromJson(string json)
        {
            var data = new GameSettingsData();
            if (string.IsNullOrEmpty(json)) return data;
            try
            {
                var d = JsonCodec.Deserialize(json) as Dictionary<string, object>;
                if (d == null) return data;
                data.SchemaVersion = JsonCodec.GetInt(d, "schema", 1);
                data.QualityLevel = JsonCodec.GetInt(d, "quality", data.QualityLevel);
                data.ResolutionWidth = JsonCodec.GetInt(d, "resW", data.ResolutionWidth);
                data.ResolutionHeight = JsonCodec.GetInt(d, "resH", data.ResolutionHeight);
                data.Fullscreen = JsonCodec.GetBool(d, "fullscreen", data.Fullscreen);
                data.VSync = JsonCodec.GetBool(d, "vsync", data.VSync);
                data.ShadowQuality = JsonCodec.GetInt(d, "shadow", data.ShadowQuality);
                data.AntiAliasing = JsonCodec.GetInt(d, "aa", data.AntiAliasing);
                data.RenderScale = JsonCodec.GetFloat(d, "renderScale", data.RenderScale);
                data.MouseSensitivity = JsonCodec.GetFloat(d, "sens", data.MouseSensitivity);
                data.MasterVolume = JsonCodec.GetFloat(d, "masterVol", data.MasterVolume);
                data.MusicVolume = JsonCodec.GetFloat(d, "musicVol", data.MusicVolume);
                data.SfxVolume = JsonCodec.GetFloat(d, "sfxVol", data.SfxVolume);
                data.AmbientVolume = JsonCodec.GetFloat(d, "ambientVol", data.AmbientVolume);
                data.Clamp();
            }
            catch
            {
                return new GameSettingsData();
            }
            return data;
        }

        public static bool SaveToFile(GameSettingsData data, string filePath, out string error)
        {
            error = string.Empty;
            if (data == null || string.IsNullOrEmpty(filePath))
            {
                error = "Invalid settings data or path.";
                return false;
            }
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string tmp = filePath + ".tmp";
                File.WriteAllText(tmp, data.ToJson());
                if (File.Exists(filePath)) File.Delete(filePath);
                File.Move(tmp, filePath);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static GameSettingsData LoadFromFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return new GameSettingsData();
            }
            try
            {
                return FromJson(File.ReadAllText(filePath));
            }
            catch
            {
                return new GameSettingsData();
            }
        }

        private static float ClampRange(float v, float min, float max)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return min;
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
