using System;
using LostInFolds.Player;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class CombatPoseModelTests
    {
        private const float Tolerance = 0.001f;

        private static CombatPoseModel Create()
        {
            return new CombatPoseModel(0.5f, 0.2f, 0.1f, 0.2f);
        }

        [Test]
        public void StartsAtRest()
        {
            CombatPoseModel model = Create();
            Assert.AreEqual(0f, model.AimWeight, Tolerance);
            Assert.AreEqual(0f, model.Recoil, Tolerance);
            Assert.AreEqual(0f, model.Hit, Tolerance);
        }

        [Test]
        public void Shoot_HoldsArmUp_ThenLowersIt()
        {
            CombatPoseModel model = Create();
            model.Shoot();
            model.Tick(0.5f);
            Assert.AreEqual(1f, model.AimWeight, Tolerance);
            Assert.AreEqual(0f, model.Recoil, Tolerance);
            model.Tick(0.1f);
            Assert.AreEqual(0.5f, model.AimWeight, Tolerance);
            model.Tick(1f);
            Assert.AreEqual(0f, model.AimWeight, Tolerance);
        }

        [Test]
        public void ShootingAgain_KeepsArmUp_AndRestartsRecoil()
        {
            CombatPoseModel model = Create();
            model.Shoot();
            model.Tick(0.6f);
            model.Shoot();
            Assert.AreEqual(1f, model.AimWeight, Tolerance);
            Assert.AreEqual(1f, model.Recoil, Tolerance);
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            CombatPoseModel model = Create();
            model.Shoot();
            model.TakeHit();
            model.Reset();
            Assert.AreEqual(0f, model.AimWeight + model.Recoil + model.Hit, Tolerance);
        }

        [Test]
        public void NonPositiveDuration_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CombatPoseModel(0f, 0.2f, 0.1f, 0.2f));
        }
    }
}
