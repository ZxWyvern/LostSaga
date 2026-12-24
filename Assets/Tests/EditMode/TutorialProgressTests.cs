using System.Collections.Generic;
using LostInFolds.Tutorial;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class TutorialProgressTests
    {
        private static TutorialProgress Create()
        {
            return new TutorialProgress(new[]
            {
                new KeyValuePair<TutorialStep, int>(TutorialStep.PullRuler, 2),
                new KeyValuePair<TutorialStep, int>(TutorialStep.Dodge, 1)
            });
        }

        [Test]
        public void OnlyTheCurrentStep_MakesProgress()
        {
            TutorialProgress progress = Create();
            Assert.IsFalse(progress.Report(TutorialStep.Dodge));
            Assert.IsTrue(progress.Report(TutorialStep.PullRuler));
            Assert.AreEqual(1, progress.Done);
        }

        [Test]
        public void Advance_WaitsUntilTheStepIsDone()
        {
            TutorialProgress progress = Create();
            progress.Report(TutorialStep.PullRuler);
            Assert.IsFalse(progress.Advance());
            progress.Report(TutorialStep.PullRuler);
            Assert.IsTrue(progress.IsStepDone);
            Assert.IsTrue(progress.Advance());
            Assert.IsTrue(progress.IsCurrent(TutorialStep.Dodge));
            Assert.AreEqual(0, progress.Done);
        }

        [Test]
        public void ExtraSuccesses_DoNotCountForTheNextStep()
        {
            TutorialProgress progress = Create();
            for (int i = 0; i < 5; i++) progress.Report(TutorialStep.PullRuler);
            Assert.AreEqual(2, progress.Done);
            progress.Advance();
            Assert.AreEqual(0, progress.Done);
        }

        [Test]
        public void LastStep_FinishesTheTutorial()
        {
            TutorialProgress progress = Create();
            progress.Report(TutorialStep.PullRuler);
            progress.Report(TutorialStep.PullRuler);
            progress.Advance();
            progress.Report(TutorialStep.Dodge);
            progress.Advance();
            Assert.IsTrue(progress.IsFinished);
            Assert.IsFalse(progress.Report(TutorialStep.Dodge));
            Assert.IsFalse(progress.Advance());
        }

        [Test]
        public void SkipAll_Finishes()
        {
            TutorialProgress progress = Create();
            progress.SkipAll();
            Assert.IsTrue(progress.IsFinished);
        }

        [Test]
        public void EmptyList_IsFinishedAtOnce()
        {
            Assert.IsTrue(new TutorialProgress(new KeyValuePair<TutorialStep, int>[0]).IsFinished);
        }
    }
}
