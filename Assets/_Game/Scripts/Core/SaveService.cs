using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Luo2.Core
{
    [Serializable]
    public sealed class SaveSlotEntry
    {
        public bool occupied;
        public string timestamp = "";
        public string locationLabel = "";
        public bool inExteriorGate;
        public int subStage = 1;
        public bool gateOpened;
        public int activeHeroId = (int)HeroId.Xia;
        public float heroX = 2.4f;
        public float heroY = StreetBounds.DefaultLaneY;
        public float luoHp = 220f;
        public float xiaHp = 180f;
        public float zhuoHp = 190f;
        public int partySlot0 = (int)CharacterFormId.None;
        public int partySlot1 = (int)CharacterFormId.LuoClassic;
        public int partySlot2 = 0;
        public int activeSlotIndex = -1; // -1 = opening XiaClassic (not deployed)
        public int potionCount = 3;
        public bool attackUnlocked = true;
        public bool potionUnlocked;
        public bool swapUnlocked;
        public bool postGateWuIntroPlayed;
        public bool luoSkillUnlocked;
        public bool postGateAmbushCleared;
        public int magicCrystals;
        public bool shopUnlocked;
        public bool xiaWindUnlocked;
        public bool teamUnlocked;
        public bool zhuoUnlocked;
        public bool zhuoStoryDone;
        public bool postAmbushTutorialDone;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version = 4;
        public string language = "zh"; // Default Simplified Chinese (V21)
        public bool fullscreen = true; // Default Borderless Fullscreen (V23)
        public bool showTouchOnDesktop = false;
        public string lastSeenAnnouncementId = "";
        public float bgmVolume = 1.0f;
        public float sfxVolume = 1.0f;
        public float voiceVolume = 1.0f;
        public int checkpointIndex = 0;
        public float checkpointX = 2.0f;
        public List<int> unlockedWeaponIds = new List<int>();
        public int equippedWeaponId = (int)WeaponId.None;
        public SaveSlotEntry[] slots = new SaveSlotEntry[3];
    }

    /// <summary>
    /// Single unified persistence entry point. No other class touches PlayerPrefs or save files.
    /// </summary>
    public static class SaveService
    {
        private static SaveData _current;
        private static string SaveFilePath =>
            Path.Combine(Application.persistentDataPath, "luoxiang2_remake_save.json");
        private static string BackupFilePath => SaveFilePath + ".bak";
        private static string TempFilePath => SaveFilePath + ".tmp";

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
            // Main file first, then the .bak copy of the previous good save,
            // then a leftover .tmp from a crash mid-save. A corrupt main file
            // must not wipe the whole save.
            foreach (string candidate in new[] { SaveFilePath, BackupFilePath, TempFilePath })
            {
            try
            {
                if (File.Exists(candidate))
                {
                    string json = File.ReadAllText(candidate);
                    var parsed = JsonUtility.FromJson<SaveData>(json);
                    if (parsed != null && parsed.version >= 1 && parsed.version <= 100)
                    {
                        _current = parsed;
                        if (_current.version < 2)
                        {
                            _current.version = 2;
                            _current.language = "zh";
                        }
                        if (_current.version < 3)
                        {
                            _current.version = 3;
                            _current.fullscreen = true;
                        }
                        if (_current.version < 4)
                        {
                            _current.version = 4;
                            _current.voiceVolume = 1.0f;
                        }
                        if (string.IsNullOrEmpty(_current.language))
                            _current.language = "zh";
                        if (_current.unlockedWeaponIds == null)
                            _current.unlockedWeaponIds = new List<int>();
                        _current.bgmVolume = Mathf.Clamp01(_current.bgmVolume);
                        _current.sfxVolume = Mathf.Clamp01(_current.sfxVolume);
                        _current.voiceVolume = Mathf.Clamp01(_current.voiceVolume);
                        EnsureSlotsArray(_current);
                        if (candidate != SaveFilePath)
                        {
                            Debug.LogWarning($"[SaveService] Recovered save from {Path.GetFileName(candidate)}; rewriting main file.");
                            Save();
                        }
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Failed reading {Path.GetFileName(candidate)}: {ex.Message}");
            }
            }

            _current = new SaveData();
            EnsureSlotsArray(_current);
        }

        private static void EnsureSlotsArray(SaveData d)
        {
            if (d.slots == null || d.slots.Length != 3)
            {
                var next = new SaveSlotEntry[3];
                if (d.slots != null)
                {
                    for (int i = 0; i < Mathf.Min(3, d.slots.Length); i++)
                        next[i] = d.slots[i];
                }
                d.slots = next;
            }
            for (int i = 0; i < 3; i++)
                if (d.slots[i] == null) d.slots[i] = new SaveSlotEntry();
        }

        public static void Save()
        {
            if (_current == null) _current = new SaveData();
            try
            {
                string json = JsonUtility.ToJson(_current, true);
                // Never replace a good save with unparseable output.
                if (JsonUtility.FromJson<SaveData>(json) == null)
                    throw new InvalidDataException("serialized save did not round-trip");
                File.WriteAllText(TempFilePath, json);
                if (File.Exists(SaveFilePath))
                {
                    // Atomic replace keeps the previous good save as .bak;
                    // no delete-then-move window where no save exists.
                    try
                    {
                        File.Replace(TempFilePath, SaveFilePath, BackupFilePath, true);
                        return;
                    }
                    catch
                    {
                        File.Copy(SaveFilePath, BackupFilePath, true);
                        File.Delete(SaveFilePath);
                    }
                }
                File.Move(TempFilePath, SaveFilePath);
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

        public static void SetFullscreen(bool full)
        {
            Data.fullscreen = full;
            Save();
        }

        public static void SetShowTouchOnDesktop(bool show)
        {
            Data.showTouchOnDesktop = show;
            Save();
        }

        public static void SetBgmVolume(float vol)
        {
            Data.bgmVolume = Mathf.Clamp01(vol);
            Save();
        }

        public static void SetSfxVolume(float vol)
        {
            Data.sfxVolume = Mathf.Clamp01(vol);
            Save();
        }

        public static void SetVoiceVolume(float vol)
        {
            Data.voiceVolume = Mathf.Clamp01(vol);
            Save();
        }

        public static void SetLastSeenAnnouncementId(string id)
        {
            Data.lastSeenAnnouncementId = id ?? "";
            Save();
        }

        public static SaveSlotEntry GetSlot(int index)
        {
            EnsureSlotsArray(Data);
            if (index < 0 || index >= 3) return null;
            return Data.slots[index];
        }

        public static void SaveSlot(int index, SaveSlotEntry entry)
        {
            EnsureSlotsArray(Data);
            if (index < 0 || index >= 3 || entry == null) return;
            entry.occupied = true;
            Data.slots[index] = entry;
            Save();
        }

        public static void DeleteSlot(int index)
        {
            EnsureSlotsArray(Data);
            if (index < 0 || index >= 3) return;
            Data.slots[index] = new SaveSlotEntry();
            Save();
        }

        public static bool HasAnySaveSlot()
        {
            EnsureSlotsArray(Data);
            for (int i = 0; i < 3; i++)
                if (Data.slots[i] != null && Data.slots[i].occupied) return true;
            return false;
        }

        public static int FindFirstOccupiedSlot()
        {
            EnsureSlotsArray(Data);
            for (int i = 0; i < 3; i++)
                if (Data.slots[i] != null && Data.slots[i].occupied) return i;
            return -1;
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
