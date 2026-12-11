using System;
using System.Collections.Generic;
using System.IO;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Save
{
    public sealed class SaveSlotMetadata
    {
        public string SlotId;
        public int Version;
        public string PlayerName;
        public int AgeYears;
        public string SavedDateText;
        public float CashINR;
        public string RealSavedTimestamp;
    }

    public interface ISaveStorage
    {
        void WriteText(string slotId, string content);
        string ReadText(string slotId);
        bool Exists(string slotId);
        void Delete(string slotId);
        List<string> ListSlots();
    }

    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _baseDir;

        public FileSaveStorage(string baseDirectory)
        {
            _baseDir = baseDirectory;
            if (!Directory.Exists(_baseDir))
            {
                Directory.CreateDirectory(_baseDir);
            }
        }

        private string GetPath(string slotId)
        {
            string safe = string.IsNullOrEmpty(slotId) ? "slot_1" : slotId.Replace("..", "_").Replace("/", "_").Replace("\\", "_");
            return Path.Combine(_baseDir, safe + ".json");
        }

        public void WriteText(string slotId, string content)
        {
            string target = GetPath(slotId);
            string temp = target + ".tmp";
            string backup = target + ".bak";

            File.WriteAllText(temp, content);
            if (File.Exists(target))
            {
                File.Copy(target, backup, true);
                File.Delete(target);
            }
            File.Move(temp, target);
        }

        public string ReadText(string slotId)
        {
            string target = GetPath(slotId);
            if (File.Exists(target)) return File.ReadAllText(target);
            string backup = target + ".bak";
            if (File.Exists(backup)) return File.ReadAllText(backup);
            return null;
        }

        public bool Exists(string slotId)
        {
            string target = GetPath(slotId);
            return File.Exists(target) || File.Exists(target + ".bak");
        }

        public void Delete(string slotId)
        {
            string target = GetPath(slotId);
            if (File.Exists(target)) File.Delete(target);
            if (File.Exists(target + ".bak")) File.Delete(target + ".bak");
        }

        public List<string> ListSlots()
        {
            var list = new List<string>();
            if (!Directory.Exists(_baseDir)) return list;
            string[] files = Directory.GetFiles(_baseDir, "*.json");
            for (int i = 0; i < files.Length; i++)
            {
                list.Add(Path.GetFileNameWithoutExtension(files[i]));
            }
            return list;
        }
    }

    public sealed class SaveSystem
    {
        public const int CurrentSaveVersion = 1;
        private readonly ISaveStorage _storage;

        public SaveSystem(ISaveStorage storage)
        {
            _storage = storage;
        }

        public bool Save(SimulationManager sim, string slotId, out string error)
        {
            try
            {
                Dictionary<string, object> root = sim.ExportSaveDictionary(CurrentSaveVersion);
                string json = JsonCodec.Serialize(root, true);
                _storage.WriteText(slotId, json);
                error = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public bool Load(SimulationManager sim, string slotId, out string error)
        {
            try
            {
                string json = _storage.ReadText(slotId);
                if (string.IsNullOrEmpty(json))
                {
                    error = "Save slot does not exist or is empty.";
                    return false;
                }

                Dictionary<string, object> root = JsonCodec.DeserializeObject(json);
                if (root == null)
                {
                    error = "Corrupted save file JSON.";
                    return false;
                }

                int version = JsonCodec.GetInt(root, "version", 0);
                if (version <= 0 || version > CurrentSaveVersion)
                {
                    error = "Unsupported save version: " + version;
                    return false;
                }

                sim.ImportSaveDictionary(root);
                error = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public List<SaveSlotMetadata> GetAllSlotsMetadata()
        {
            var result = new List<SaveSlotMetadata>();
            List<string> slots = _storage.ListSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                string raw = _storage.ReadText(slots[i]);
                if (string.IsNullOrEmpty(raw)) continue;
                try
                {
                    Dictionary<string, object> root = JsonCodec.DeserializeObject(raw);
                    if (root == null) continue;
                    var stats = JsonCodec.GetDict(root, "stats");
                    var life = JsonCodec.GetDict(root, "life");
                    var eco = JsonCodec.GetDict(root, "economy");
                    var time = JsonCodec.GetDict(root, "time");

                    result.Add(new SaveSlotMetadata
                    {
                        SlotId = slots[i],
                        Version = JsonCodec.GetInt(root, "version", 1),
                        PlayerName = JsonCodec.GetString(stats, "fullName", "Unknown"),
                        AgeYears = JsonCodec.GetInt(life, "ageYears", 0),
                        CashINR = JsonCodec.GetFloat(eco, "cash", 0f),
                        SavedDateText = string.Format("{0:00}/{1:00}/{2}",
                            JsonCodec.GetInt(time, "day", 1),
                            JsonCodec.GetInt(time, "month", 1),
                            JsonCodec.GetInt(time, "year", 2016)),
                        RealSavedTimestamp = JsonCodec.GetString(root, "savedAtUtc", "")
                    });
                }
                catch
                {
                    // Skip unreadable slot cleanly
                }
            }
            return result;
        }
    }
}
