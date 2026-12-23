using System;

namespace LostInFolds.Village
{
    /// <summary>
    /// Repository abstraction for persisting permanent village progression.
    /// Allows swapping PlayerPrefs JSON storage for an in-memory store in tests.
    /// </summary>
    public interface IVillageSaveRepository
    {
        void Save(VillagerProgressSnapshot snapshot);
        bool TryLoad(out VillagerProgressSnapshot snapshot);
        VillagerProgressSnapshot LoadOrDefault(int maxVillagers = VillagerProgress.DefaultMaxVillagers);
        void Clear();
    }

    /// <summary>
    /// WebGL-safe PlayerPrefs repository delegating to LightweightSave for backward compatibility.
    /// </summary>
    public sealed class PlayerPrefsVillageSaveRepository : IVillageSaveRepository
    {
        public void Save(VillagerProgressSnapshot snapshot)
        {
            LightweightSave.Save(snapshot);
        }

        public bool TryLoad(out VillagerProgressSnapshot snapshot)
        {
            return LightweightSave.TryLoad(out snapshot);
        }

        public VillagerProgressSnapshot LoadOrDefault(int maxVillagers = VillagerProgress.DefaultMaxVillagers)
        {
            VillagerProgressSnapshot snapshot = LightweightSave.LoadOrDefault();
            int clampedVillagers = Math.Max(0, Math.Min(Math.Max(1, maxVillagers), snapshot.RestoredVillagers));
            if (clampedVillagers == snapshot.RestoredVillagers)
            {
                return snapshot;
            }

            return new VillagerProgressSnapshot(
                clampedVillagers,
                snapshot.BankedPaper,
                snapshot.DodgeLevel,
                snapshot.HealthLevel,
                snapshot.DamageLevel);
        }

        public void Clear()
        {
            LightweightSave.Clear();
        }
    }
}
