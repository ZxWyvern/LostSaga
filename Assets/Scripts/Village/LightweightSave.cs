using System;
using UnityEngine;

namespace LostInFolds.Village
{
    /// <summary>
    /// WebGL-safe JSON persistence for permanent village progress using PlayerPrefs.
    /// </summary>
    public static class LightweightSave
    {
        public const string VillageSaveKey = "LostInFolds.Save.VillageProgress";

        [Serializable]
        private struct SaveData
        {
            public int restoredVillagers;
            public int bankedPaper;
            public int dodgeLevel;
            public int healthLevel;
            public int damageLevel;
        }

        public static void Save(VillagerProgress progress)
        {
            if (progress == null)
            {
                return;
            }

            Save(progress.CreateSnapshot());
        }

        public static void Save(VillagerProgressSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            SaveData data = new SaveData
            {
                restoredVillagers = snapshot.RestoredVillagers,
                bankedPaper = snapshot.BankedPaper,
                dodgeLevel = snapshot.DodgeLevel,
                healthLevel = snapshot.HealthLevel,
                damageLevel = snapshot.DamageLevel
            };

            string json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(VillageSaveKey, json);
            PlayerPrefs.Save();
        }

        public static bool TryLoad(out VillagerProgressSnapshot snapshot)
        {
            snapshot = null;
            if (!PlayerPrefs.HasKey(VillageSaveKey))
            {
                return false;
            }

            string json = PlayerPrefs.GetString(VillageSaveKey, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            SaveData data = JsonUtility.FromJson<SaveData>(json);
            snapshot = new VillagerProgressSnapshot(
                data.restoredVillagers,
                data.bankedPaper,
                data.dodgeLevel,
                data.healthLevel,
                data.damageLevel);
            return true;
        }

        public static VillagerProgressSnapshot LoadOrDefault()
        {
            if (TryLoad(out VillagerProgressSnapshot snapshot))
            {
                return snapshot;
            }

            return new VillagerProgressSnapshot(0, 0, 0, 0, 0);
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(VillageSaveKey);
            PlayerPrefs.Save();
        }
    }
}
