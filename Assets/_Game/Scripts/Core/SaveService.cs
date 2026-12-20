using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Luo2.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public string language = "en"; // Default English per project spec
        public bool showTouchOnDesktop = false;
        public int checkpointIndex = 0;
        public float checkpointX = 2.0f;
        public List<int> unlockedWeaponIds = new List<int>();
        public int equippedWeaponId = (int)WeaponId.None;
    }

    /// <summary>
    /// Single unified persistence entry point. No other class touches PlayerPrefs or save files.
    /// </summary>
    public static class SaveService
    {
        private static SaveData _current;
        private static string SaveFilePath =>
            Path.Combine(Application.persistentDataPath, "luoxiang2_remake_save.json");

        public static SaveData Data
        {
            get
            {
                if (_current == null) Load();
                return _current;
            }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    var parsed = JsonUtility.FromJson<SaveData>(json);
                    if (parsed != null)
                    {
                        _current = parsed;
                        if (string.IsNullOrEmpty(_current.language))
                            _current.language = "en";
                        if (_current.unlockedWeaponIds == null)
                            _current.unlockedWeaponIds = new List<int>();
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Failed reading save, creating fresh data: {ex.Message}");
            }

            _current = new SaveData();
        }

        public static void Save()
        {
            if (_current == null) _current = new SaveData();
            try
            {
                string tmp = SaveFilePath + ".tmp";
                string json = JsonUtility.ToJson(_current, true);
                File.WriteAllText(tmp, json);
                if (File.Exists(SaveFilePath))
                    File.Delete(SaveFilePath);
                File.Move(tmp, SaveFilePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveService] Save failed: {ex.Message}");
            }
        }

        public static void SetLanguage(string langCode)
        {
            Data.language = langCode == "zh" ? "zh" : "en";
            Save();
        }

        public static void SetShowTouchOnDesktop(bool show)
        {
            Data.showTouchOnDesktop = show;
            Save();
        }

        public static void RecordCheckpoint(int index, float worldX)
        {
            if (index >= Data.checkpointIndex)
            {
                Data.checkpointIndex = index;
                Data.checkpointX = worldX;
                Save();
            }
        }

        public static bool UnlockWeapon(WeaponId id)
        {
            if (id == WeaponId.None) return false;
            int raw = (int)id;
            bool added = false;
            if (!Data.unlockedWeaponIds.Contains(raw))
            {
                Data.unlockedWeaponIds.Add(raw);
                added = true;
            }
            Data.equippedWeaponId = raw;
            Save();
            return added;
        }

        public static void SetEquippedWeapon(WeaponId id)
        {
            Data.equippedWeaponId = (int)id;
            Save();
        }

        public static bool IsWeaponUnlocked(WeaponId id)
        {
            return id != WeaponId.None && Data.unlockedWeaponIds.Contains((int)id);
        }

        public static List<WeaponId> GetUnlockedWeapons()
        {
            var result = new List<WeaponId>();
            foreach (int raw in Data.unlockedWeaponIds)
            {
                if (Enum.IsDefined(typeof(WeaponId), raw) && raw != (int)WeaponId.None)
                    result.Add((WeaponId)raw);
            }
            return result;
        }

        /// <summary>
        /// Starts a clean run (weapons locked at start per core design rule), keeping language/UI prefs.
        /// </summary>
        public static void ResetRunProgress(bool saveToDisk = true)
        {
            Data.checkpointIndex = 0;
            Data.checkpointX = 2.0f;
            Data.unlockedWeaponIds.Clear();
            Data.equippedWeaponId = (int)WeaponId.None;
            if (saveToDisk) Save();
        }
    }
}
