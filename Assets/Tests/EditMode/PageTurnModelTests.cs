#if UNITY_EDITOR
using LostInFolds.Dungeon;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class PageTurnModelTests
    {
        private static PageTurnModel CreateModel(int pageCount = 2, int startPage = 0)
        {
            return new PageTurnModel(pageCount, foldSeconds: 0.5f, turnSeconds: 1f, unfoldSeconds: 0.5f, startPage: startPage);
        }

        private static void FinishTurn(PageTurnModel model)
        {
            for (int i = 0; i < 3; i++)
            {
                model.Tick(1f);
            }
        }

        [Test]
        public void Forward_RunsAllPhasesAndChangesPageAfterSheetTurn()
        {
            PageTurnModel model = CreateModel();

            Assert.IsTrue(model.TryBegin(1));
            Assert.AreEqual(PageTurnPhase.FoldingOldPage, model.Phase);

            Assert.IsTrue(model.Tick(0.5f));
            Assert.AreEqual(PageTurnPhase.TurningSheet, model.Phase);
            Assert.AreEqual(0, model.CurrentPage);

            Assert.IsFalse(model.Tick(0.5f));
            Assert.AreEqual(0.5f, model.PhaseProgress, 0.0001f);

            Assert.IsTrue(model.Tick(0.5f));
            Assert.AreEqual(PageTurnPhase.UnfoldingNewPage, model.Phase);
            Assert.AreEqual(1, model.CurrentPage);

            Assert.IsTrue(model.Tick(0.5f));
            Assert.IsFalse(model.IsTurning);
        }

        [Test]
        public void Backward_ReturnsToPreviousPage()
        {
            PageTurnModel model = CreateModel(startPage: 1);

            Assert.IsTrue(model.TryBegin(-1));
            FinishTurn(model);

            Assert.AreEqual(0, model.CurrentPage);
            Assert.IsFalse(model.IsTurning);
        }

        [Test]
        public void TryBegin_RejectsPagesOutsideTheBook()
        {
            Assert.IsFalse(CreateModel(startPage: 0).TryBegin(-1));
            Assert.IsFalse(CreateModel(startPage: 1).TryBegin(1));
        }

        [Test]
        public void TryBegin_RejectsWhileAlreadyTurning()
        {
            PageTurnModel model = CreateModel(pageCount: 3);
            model.TryBegin(1);

            Assert.IsFalse(model.TryBegin(1));
            FinishTurn(model);
            Assert.AreEqual(1, model.CurrentPage);
        }

        [Test]
        public void Tick_WithZeroDelta_DoesNotAdvanceWhilePaused()
        {
            PageTurnModel model = CreateModel();
            model.TryBegin(1);

            Assert.IsFalse(model.Tick(0f));
            Assert.AreEqual(0f, model.PhaseProgress);
        }
    }
}
#endif
