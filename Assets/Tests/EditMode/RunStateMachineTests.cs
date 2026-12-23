#if UNITY_EDITOR
using LostInFolds.Core;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class RunStateMachineTests
    {
        [Test]
        public void StartNewRun_EntersForwardPhaseAndResetsRunState()
        {
            var sm = new RunStateMachine(totalRooms: 5, initialBankedPaper: 12);
            sm.CollectPaper(5);
            sm.PickupComponent();
            sm.EnterRoom(3);

            sm.StartNewRun();

            Assert.AreEqual(RunPhase.Forward, sm.CurrentPhase);
            Assert.AreEqual(0, sm.CurrentRoomIndex);
            Assert.AreEqual(0, sm.CarriedPaper);
            Assert.AreEqual(12, sm.BankedPaper);
            Assert.IsFalse(sm.HasComponent);
        }

        [Test]
        public void PickupComponent_TransitionsToChasePhase()
        {
            var sm = new RunStateMachine(totalRooms: 5);
            sm.StartNewRun();

            sm.PickupComponent();

            Assert.IsTrue(sm.HasComponent);
            Assert.AreEqual(RunPhase.Chase, sm.CurrentPhase);
        }

        [Test]
        public void Extract_BanksCarriedPaperAndClearsCarried()
        {
            var sm = new RunStateMachine(totalRooms: 5, initialBankedPaper: 4);
            sm.StartNewRun();
            sm.CollectPaper(9);
            sm.PickupComponent();

            sm.Extract();

            Assert.AreEqual(RunPhase.Extracted, sm.CurrentPhase);
            Assert.AreEqual(0, sm.CarriedPaper);
            Assert.AreEqual(13, sm.BankedPaper);
            Assert.IsFalse(sm.HasComponent);
        }

        [Test]
        public void Fail_ClearsCarriedPaperOnlyAndKeepsBankedPaper()
        {
            var sm = new RunStateMachine(totalRooms: 5, initialBankedPaper: 10);
            sm.StartNewRun();
            sm.CollectPaper(7);
            sm.PickupComponent();

            sm.Fail();

            Assert.AreEqual(RunPhase.Failed, sm.CurrentPhase);
            Assert.AreEqual(0, sm.CarriedPaper);
            Assert.AreEqual(10, sm.BankedPaper);
            Assert.IsFalse(sm.HasComponent);
        }

        [Test]
        public void CompleteStory_TransitionsOpeningToVillageAndClosingToMenu()
        {
            var sm = new RunStateMachine(totalRooms: 5, initialPhase: RunPhase.OpeningStory);

            sm.CompleteStory();
            Assert.AreEqual(RunPhase.Village, sm.CurrentPhase);

            sm.SetPhase(RunPhase.ClosingStory);
            sm.CompleteStory();
            Assert.AreEqual(RunPhase.Menu, sm.CurrentPhase);
        }
    }
}
#endif
