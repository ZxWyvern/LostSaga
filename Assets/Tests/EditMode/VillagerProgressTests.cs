#if UNITY_EDITOR
using LostInFolds.Core;
using LostInFolds.Village;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class VillagerProgressTests
    {
        [Test]
        public void TryRestoreNextVillager_DeductsPaperAndRespectsMax()
        {
            var progress = new VillagerProgress(maxVillagers: 3);
            progress.SetBankedPaper(25);

            Assert.IsTrue(progress.TryRestoreNextVillager(cost: 10));
            Assert.AreEqual(1, progress.RestoredVillagers);
            Assert.AreEqual(15, progress.BankedPaper);

            Assert.IsTrue(progress.TryRestoreNextVillager(cost: 10));
            Assert.AreEqual(2, progress.RestoredVillagers);
            Assert.AreEqual(5, progress.BankedPaper);

            Assert.IsFalse(progress.TryRestoreNextVillager(cost: 10));
            Assert.AreEqual(2, progress.RestoredVillagers);
            Assert.AreEqual(5, progress.BankedPaper);
        }

        [Test]
        public void RestoredVillagers_RemainPermanentAfterFailedRun()
        {
            var progress = new VillagerProgress(maxVillagers: 3);
            var sm = new RunStateMachine(totalRooms: 5, initialBankedPaper: 0);

            sm.StartNewRun();
            sm.CollectPaper(10);
            sm.Extract();
            progress.SetBankedPaper(sm.BankedPaper);
            Assert.IsTrue(progress.TryRestoreNextVillager(cost: 10));
            sm.SetBankedPaper(progress.BankedPaper);

            VillagerProgressSnapshot savedBeforeFail = progress.CreateSnapshot();

            sm.StartNewRun();
            sm.CollectPaper(8);
            sm.Fail();

            Assert.AreEqual(0, sm.CarriedPaper);
            Assert.AreEqual(1, progress.RestoredVillagers);
            Assert.AreEqual(savedBeforeFail, progress.CreateSnapshot());
        }

        [Test]
        public void Upgrades_ComputeExpectedMultipliersAndBonuses()
        {
            var progress = new VillagerProgress(
                maxVillagers: 3,
                dodgeUpgradeCooldownMultiplier: 0.8f,
                healthUpgradeBonus: 25f,
                damageUpgradeMultiplier: 1.25f);

            progress.ApplyUpgrade(UpgradeType.FasterDodge);
            progress.ApplyUpgrade(UpgradeType.MaxHealth);
            progress.ApplyUpgrade(UpgradeType.MaxHealth);
            progress.ApplyUpgrade(UpgradeType.DamageBoost);

            Assert.AreEqual(0.8f, progress.GetDodgeCooldownMultiplier(), 0.0001f);
            Assert.AreEqual(50f, progress.GetMaxHealthBonus(), 0.0001f);
            Assert.AreEqual(1.25f, progress.GetDamageMultiplier(), 0.0001f);
        }

        [Test]
        public void Snapshot_IsImmutableRoundTrip()
        {
            var progress = new VillagerProgress(maxVillagers: 3);
            progress.SetBankedPaper(14);
            progress.TryRestoreNextVillager(cost: 10);
            progress.ApplyUpgrade(UpgradeType.DamageBoost);

            VillagerProgressSnapshot snapshot = progress.CreateSnapshot();

            progress.AddBankedPaper(50);
            progress.ApplyUpgrade(UpgradeType.FasterDodge);

            Assert.AreEqual(1, snapshot.RestoredVillagers);
            Assert.AreEqual(4, snapshot.BankedPaper);
            Assert.AreEqual(0, snapshot.DodgeLevel);
            Assert.AreEqual(1, snapshot.DamageLevel);

            var restored = new VillagerProgress(maxVillagers: 3);
            restored.RestoreFromSnapshot(snapshot);
            Assert.AreEqual(snapshot, restored.CreateSnapshot());
        }
    }
}
#endif
