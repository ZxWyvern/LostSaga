#if UNITY_EDITOR
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Eraser;
using LostInFolds.Village;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class HorizontalSliceFlowTests
    {
        [Test]
        public void FullHorizontalSlice_DrivesLoopRepositoryAndPublishesEdaEvents()
        {
            var bus = new GameEventBus();
            var repo = new InMemoryVillageSaveRepository();
            var run = new RunStateMachine(totalRooms: 5, initialBankedPaper: 0, initialPhase: RunPhase.Menu);
            var eraser = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 6f, warningSeconds: 2f);
            var village = new VillagerProgress(maxVillagers: 3);

            var phases = new List<RunPhase>();
            var paperSnapshots = new List<(int carried, int banked)>();
            int restoredEvents = 0;
            int upgradeEvents = 0;
            int extractedPaper = -1;
            int failedLostPaper = -1;

            RunPhase prevPhase = run.CurrentPhase;
            run.OnPhaseChanged += next =>
            {
                bus.Publish(new RunPhaseChangedEvent(prevPhase, next));
                prevPhase = next;
            };
            run.OnPaperChanged += (carried, banked) => bus.Publish(new PaperChangedEvent(carried, banked));

            bus.Subscribe<RunPhaseChangedEvent>(e => phases.Add(e.Current));
            bus.Subscribe<PaperChangedEvent>(e => paperSnapshots.Add((e.Carried, e.Banked)));
            bus.Subscribe<VillagerRestoredEvent>(_ => restoredEvents++);
            bus.Subscribe<UpgradeAppliedEvent>(_ => upgradeEvents++);
            bus.Subscribe<RunExtractedEvent>(e => extractedPaper = e.BankedPaper);
            bus.Subscribe<RunFailedEvent>(e => failedLostPaper = e.LostCarriedPaper);

            // Menu -> OpeningStory -> Village
            run.SetPhase(RunPhase.OpeningStory);
            run.CompleteStory();
            Assert.AreEqual(RunPhase.Village, run.CurrentPhase);

            // Village -> Forward -> ComponentPickup -> Chase
            run.StartNewRun();
            run.EnterRoom(4);
            run.PickupComponent();
            eraser.Activate(startRoomIndex: 4, totalRooms: 5);
            Assert.AreEqual(RunPhase.Chase, run.CurrentPhase);
            Assert.IsTrue(eraser.IsActive);

            // Kill stall (+2s) + side treasure Paper
            Assert.AreEqual(2f, eraser.NotifyEnemyKilled(), 0.0001f);
            Assert.AreEqual(10f, eraser.RemainingRoomSeconds, 0.0001f);
            run.EnterRoom(5); // side treasure room
            run.CollectPaper(12);
            run.EnterRoom(0);

            // Extract -> bank Paper -> restore villager -> apply upgrade -> save to repository
            run.Extract();
            eraser.Reset();
            bus.Publish(new RunExtractedEvent(run.BankedPaper));

            village.SetBankedPaper(run.BankedPaper);
            Assert.IsTrue(village.TryRestoreNextVillager(cost: 10));
            bus.Publish(new VillagerRestoredEvent(village.RestoredVillagers, village.BankedPaper));

            village.ApplyUpgrade(UpgradeType.FasterDodge);
            bus.Publish(new UpgradeAppliedEvent(UpgradeType.FasterDodge));
            repo.Save(village.CreateSnapshot());
            run.SetBankedPaper(village.BankedPaper);

            // Next run fails: carried Paper lost, restored villager persists in repository
            run.StartNewRun();
            run.CollectPaper(7);
            int lostPaper = run.CarriedPaper;
            run.Fail();
            bus.Publish(new RunFailedEvent(lostPaper));

            var reloadedVillage = new VillagerProgress(maxVillagers: 3);
            reloadedVillage.RestoreFromSnapshot(repo.LoadOrDefault(maxVillagers: 3));

            Assert.AreEqual(12, extractedPaper);
            Assert.AreEqual(7, failedLostPaper);
            Assert.AreEqual(0, run.CarriedPaper);
            Assert.AreEqual(2, run.BankedPaper);
            Assert.AreEqual(1, reloadedVillage.RestoredVillagers);
            Assert.AreEqual(1, reloadedVillage.DodgeLevel);
            Assert.AreEqual(0.8f, reloadedVillage.GetDodgeCooldownMultiplier(), 0.0001f);
            Assert.AreEqual(1, restoredEvents);
            Assert.AreEqual(1, upgradeEvents);
            Assert.IsTrue(paperSnapshots.Count >= 3);
            Assert.AreEqual(
                new[] { RunPhase.OpeningStory, RunPhase.Village, RunPhase.Forward, RunPhase.Chase, RunPhase.Extracted, RunPhase.Forward, RunPhase.Failed },
                phases.ToArray());
        }
    }
}
#endif
