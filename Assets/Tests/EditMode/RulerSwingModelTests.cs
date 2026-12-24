using System;
using LostInFolds.Player;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class RulerSwingModelTests
    {
        private const float Tolerance = 0.001f;

        /// <summary>Swing 0.2 s, out until 0.5 s, hand on the back until 0.6 s, arm down at 0.8 s.</summary>
        private static RulerSwingModel Create()
        {
            return new RulerSwingModel(0.2f, 0.3f, 0.1f, 0.2f);
        }

        [Test]
        public void StartsOnTheBack()
        {
            RulerSwingModel model = Create();
            model.Tick(0.1f);
            Assert.IsFalse(model.IsDrawn);
            Assert.AreEqual(0f, model.ArmWeight, Tolerance);
        }

        [Test]
        public void Swing_GoesFromStartToEnd_AndSlowsDown()
        {
            RulerSwingModel model = Create();
            model.Swing();
            Assert.IsTrue(model.IsDrawn);
            Assert.AreEqual(0f, model.Position, Tolerance);
            model.Tick(0.1f);
            Assert.AreEqual(0.75f, model.Position, Tolerance);
            model.Tick(0.1f);
            Assert.AreEqual(1f, model.Position, Tolerance);
        }

        [Test]
        public void AfterASwing_RulerGoesOnTheBack_ThenTheArmLowers()
        {
            RulerSwingModel model = Create();
            model.Swing();
            model.Tick(0.45f);
            Assert.IsTrue(model.IsDrawn);
            model.Tick(0.1f);
            Assert.IsFalse(model.IsDrawn);
            Assert.AreEqual(1f, model.ArmWeight, Tolerance);
            model.Tick(0.15f);
            Assert.AreEqual(0.5f, model.ArmWeight, Tolerance);
            model.Tick(0.2f);
            Assert.AreEqual(0f, model.ArmWeight, Tolerance);
        }

        [Test]
        public void SwingWhileTheRulerIsOut_GoesBackTheOtherWay()
        {
            RulerSwingModel model = Create();
            model.Swing();
            model.Tick(0.45f);
            model.Swing();
            Assert.AreEqual(1f, model.Position, Tolerance);
            model.Tick(0.2f);
            Assert.AreEqual(0f, model.Position, Tolerance);
            model.Swing();
            Assert.AreEqual(0f, model.Position, Tolerance, "The third swing starts where the second ended");
        }

        [Test]
        public void SwingFromTheBack_AlwaysStartsAtTheShoulder()
        {
            RulerSwingModel model = Create();
            model.Swing();
            model.Tick(0.45f);
            model.Swing();
            model.Tick(0.55f);
            model.Swing();
            Assert.AreEqual(0f, model.Position, Tolerance);
            model.Tick(0.2f);
            Assert.AreEqual(1f, model.Position, Tolerance);
        }

        [Test]
        public void Reset_PutsTheRulerBackAtOnce()
        {
            RulerSwingModel model = Create();
            model.Swing();
            model.Reset();
            Assert.IsFalse(model.IsDrawn);
            Assert.AreEqual(0f, model.ArmWeight, Tolerance);
        }

        [Test]
        public void NonPositiveDuration_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RulerSwingModel(0f, 0.3f, 0.1f, 0.2f));
        }
    }
}
