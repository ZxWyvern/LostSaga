#if UNITY_EDITOR
using System;
using LostInFolds.Village;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class InMemoryVillageSaveRepository : IVillageSaveRepository
    {
        private VillagerProgressSnapshot _stored;

        public void Save(VillagerProgressSnapshot snapshot)
        {
            _stored = snapshot;
        }

        public bool TryLoad(out VillagerProgressSnapshot snapshot)
        {
            snapshot = _stored;
            return _stored != null;
        }

        public VillagerProgressSnapshot LoadOrDefault(int maxVillagers = VillagerProgress.DefaultMaxVillagers)
        {
            if (_stored == null)
            {
                return new VillagerProgressSnapshot(0, 0, 0, 0, 0);
            }

            int clampedVillagers = Math.Max(0, Math.Min(Math.Max(1, maxVillagers), _stored.RestoredVillagers));
            return new VillagerProgressSnapshot(
                clampedVillagers,
                _stored.BankedPaper,
                _stored.DodgeLevel,
                _stored.HealthLevel,
                _stored.DamageLevel);
        }

        public void Clear()
        {
            _stored = null;
        }
    }

    public sealed class VillageRepositoryTests
    {
        [Test]
        public void InMemoryRepository_RoundTripsAndClearsSnapshot()
        {
            IVillageSaveRepository repo = new InMemoryVillageSaveRepository();

            Assert.IsFalse(repo.TryLoad(out _));
            Assert.AreEqual(0, repo.LoadOrDefault().RestoredVillagers);

            var snapshot = new VillagerProgressSnapshot(
                restoredVillagers: 2,
                bankedPaper: 15,
                dodgeLevel: 1,
                healthLevel: 2,
                damageLevel: 1);

            repo.Save(snapshot);

            Assert.IsTrue(repo.TryLoad(out VillagerProgressSnapshot loaded));
            Assert.AreEqual(snapshot, loaded);

            repo.Clear();
            Assert.IsFalse(repo.TryLoad(out _));
        }

        [Test]
        public void LoadOrDefault_ClampsRestoredVillagersToMax()
        {
            IVillageSaveRepository repo = new InMemoryVillageSaveRepository();
            repo.Save(new VillagerProgressSnapshot(5, 10, 0, 0, 0));

            VillagerProgressSnapshot loaded = repo.LoadOrDefault(maxVillagers: 3);

            Assert.AreEqual(3, loaded.RestoredVillagers);
            Assert.AreEqual(10, loaded.BankedPaper);
        }

        [Test]
        public void Repository_PreservesRestoredVillagersAcrossReload()
        {
            IVillageSaveRepository repo = new InMemoryVillageSaveRepository();
            var progress = new VillagerProgress(maxVillagers: 3);
            progress.SetBankedPaper(12);
            Assert.IsTrue(progress.TryRestoreNextVillager(cost: 10));
            progress.ApplyUpgrade(UpgradeType.DamageBoost);

            repo.Save(progress.CreateSnapshot());

            var reloaded = new VillagerProgress(maxVillagers: 3);
            reloaded.RestoreFromSnapshot(repo.LoadOrDefault(maxVillagers: 3));

            Assert.AreEqual(1, reloaded.RestoredVillagers);
            Assert.AreEqual(2, reloaded.BankedPaper);
            Assert.AreEqual(1, reloaded.DamageLevel);
            Assert.AreEqual(1.25f, reloaded.GetDamageMultiplier(), 0.0001f);
        }
    }
}
#endif
