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
        public bool UsedBackupRecovery;
    }

    public interface ISaveStorage
    {
        void WriteText(string slotId, string content);
        string ReadText(string slotId);
        string ReadBackupText(string slotId);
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
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new InvalidOperationException("Refusing to write empty save payload.");
            }

            string target = GetPath(slotId);
            string temp = target + ".tmp";
            string backup = target + ".bak";

            File.WriteAllText(temp, content);
            if (File.Exists(target))
            {
                string existing = File.ReadAllText(target);
                if (!string.IsNullOrWhiteSpace(existing))
                {
                    File.Copy(target, backup, true);
                }
                File.Delete(target);
            }
            File.Move(temp, target);
        }

        public string ReadText(string slotId)
        {
            string target = GetPath(slotId);
            if (File.Exists(target)) return File.ReadAllText(target);
            return ReadBackupText(slotId);
        }

        public string ReadBackupText(string slotId)
        {
            string backup = GetPath(slotId) + ".bak";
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
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();
            if (!Directory.Exists(_baseDir)) return list;

            string[] jsonFiles = Directory.GetFiles(_baseDir, "*.json");
            for (int i = 0; i < jsonFiles.Length; i++)
            {
                string name = Path.GetFileNameWithoutExtension(jsonFiles[i]);
                if (seen.Add(name)) list.Add(name);
            }

            string[] bakFiles = Directory.GetFiles(_baseDir, "*.json.bak");
            for (int i = 0; i < bakFiles.Length; i++)
            {
                string fileName = Path.GetFileName(bakFiles[i]);
                if (fileName.EndsWith(".json.bak", StringComparison.OrdinalIgnoreCase))
                {
                    string slot = fileName.Substring(0, fileName.Length - ".json.bak".Length);
                    if (seen.Add(slot)) list.Add(slot);
                }
            }
            return list;
        }
    }

    public sealed class SaveSystem
    {
        public const int CurrentSaveVersion = 2;
        private readonly ISaveStorage _storage;

        public SaveSystem(ISaveStorage storage)
        {
            _storage = storage;
        }

        public bool Save(SimulationManager sim, string slotId, out string error)
        {
            if (sim == null)
            {
                error = "Simulation instance is null.";
                return false;
            }

            try
            {
                Dictionary<string, object> rawState = sim.ExportSaveDictionary(CurrentSaveVersion);
                string compactRaw = JsonCodec.Serialize(rawState, false);
                Dictionary<string, object> canonicalPayload = JsonCodec.DeserializeObject(compactRaw);
                string canonicalString = JsonCodec.Serialize(canonicalPayload, false);
                string checksum = HashUtility.ComputeSha256Hex(canonicalString);

                var summary = new Dictionary<string, object>();
                summary["fullName"] = sim.Stats.FullName;
                summary["ageYears"] = sim.LifeCycle.AgeYears;
                summary["cash"] = sim.Economy.CashINR;
                summary["date"] = sim.Time.Current.FormatDate();

                var envelope = new Dictionary<string, object>();
                envelope["version"] = CurrentSaveVersion;
                envelope["savedAtUtc"] = DateTime.UtcNow.ToString("o");
                envelope["checksum"] = checksum;
                envelope["summary"] = summary;
                envelope["payload"] = canonicalPayload;

                string json = JsonCodec.Serialize(envelope, true);
                if (string.IsNullOrWhiteSpace(json))
                {
                    error = "Serialized save output was empty.";
                    return false;
                }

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
            if (sim == null)
            {
                error = "Simulation target is null.";
                return false;
            }

            string primaryRaw = _storage.ReadText(slotId);
            string primaryErr;
            Dictionary<string, object> payload;
            int version;

            if (TryParseAndValidate(primaryRaw, out payload, out version, out primaryErr))
            {
                sim.ImportSaveDictionary(payload);
                error = string.Empty;
                return true;
            }

            // Primary failed or corrupted: attempt automatic backup recovery
            string backupRaw = _storage.ReadBackupText(slotId);
            if (!string.IsNullOrEmpty(backupRaw) && backupRaw != primaryRaw)
            {
                string backupErr;
                if (TryParseAndValidate(backupRaw, out payload, out version, out backupErr))
                {
                    sim.ImportSaveDictionary(payload);
                    error = string.Empty;
                    return true;
                }
                error = "Primary save failed (" + primaryErr + "); backup also invalid (" + backupErr + ").";
                return false;
            }

            error = string.IsNullOrEmpty(primaryRaw) ? "Save slot does not exist or is empty." : primaryErr;
            return false;
        }

        private static bool TryParseAndValidate(string rawJson, out Dictionary<string, object> payload, out int version, out string error)
        {
            payload = null;
            version = 0;
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                error = "Save file is empty.";
                return false;
            }

            try
            {
                Dictionary<string, object> root = JsonCodec.DeserializeObject(rawJson);
                if (root == null)
                {
                    error = "Corrupted save file JSON.";
                    return false;
                }

                version = JsonCodec.GetInt(root, "version", 0);
                if (version <= 0 || version > CurrentSaveVersion)
                {
                    error = "Unsupported save version: " + version;
                    return false;
                }

                if (version == 1)
                {
                    // Safe v1 migration: validate minimal required sections exist
                    if (JsonCodec.GetDict(root, "time") == null || JsonCodec.GetDict(root, "life") == null || JsonCodec.GetDict(root, "stats") == null)
                    {
                        error = "Legacy v1 save missing required sections.";
                        return false;
                    }
                    payload = root;
                    error = string.Empty;
                    return true;
                }

                // v2 integrity verification
                string storedChecksum = JsonCodec.GetString(root, "checksum", string.Empty);
                Dictionary<string, object> inner = JsonCodec.GetDict(root, "payload");
                if (inner == null || string.IsNullOrEmpty(storedChecksum))
                {
                    error = "Save file missing v2 payload or checksum.";
                    return false;
                }

                string computed = HashUtility.ComputeSha256Hex(JsonCodec.Serialize(inner, false));
                if (!string.Equals(storedChecksum, computed, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Save integrity checksum mismatch (corrupted or tampered file).";
                    return false;
                }

                payload = inner;
                error = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                error = "Corrupted save JSON: " + ex.Message;
                return false;
            }
        }

        public List<SaveSlotMetadata> GetAllSlotsMetadata()
        {
            var result = new List<SaveSlotMetadata>();
            List<string> slots = _storage.ListSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                bool recovered = false;
                string raw = _storage.ReadText(slots[i]);
                Dictionary<string, object> payload;
                int ver;
                string err;
                if (!TryParseAndValidate(raw, out payload, out ver, out err))
                {
                    string bak = _storage.ReadBackupText(slots[i]);
                    if (!TryParseAndValidate(bak, out payload, out ver, out err))
                    {
                        continue;
                    }
                    raw = bak;
                    recovered = true;
                }

                try
                {
                    Dictionary<string, object> outer = JsonCodec.DeserializeObject(raw);
                    var stats = JsonCodec.GetDict(payload, "stats");
                    var life = JsonCodec.GetDict(payload, "life");
                    var eco = JsonCodec.GetDict(payload, "economy");
                    var time = JsonCodec.GetDict(payload, "time");

                    result.Add(new SaveSlotMetadata
                    {
                        SlotId = slots[i],
                        Version = ver,
                        PlayerName = JsonCodec.GetString(stats, "fullName", "Unknown"),
                        AgeYears = JsonCodec.GetInt(life, "ageYears", 0),
                        CashINR = JsonCodec.GetFloat(eco, "cash", 0f),
                        SavedDateText = string.Format("{0:00}/{1:00}/{2}",
                            JsonCodec.GetInt(time, "day", 1),
                            JsonCodec.GetInt(time, "month", 1),
                            JsonCodec.GetInt(time, "year", 2016)),
                        RealSavedTimestamp = JsonCodec.GetString(outer, "savedAtUtc", ""),
                        UsedBackupRecovery = recovered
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
