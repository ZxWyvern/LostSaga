#if UNITY_EDITOR
using LostInFolds.Player;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class TurnInPlaceStepperTests
    {
        private const float Dt = 1f / 60f;

        private static TurnInPlaceStepper Create() => new TurnInPlaceStepper(40f, 80f, 0.18f, 0.35f);

        [Test]
        public void SmallAim_KeepsFeetPlanted()
        {
            var stepper = Create();
            for (int i = 0; i < 120; i++) stepper.Tick(8f, Dt);
            Assert.IsFalse(stepper.IsStepping);
            Assert.AreEqual(0f, stepper.BodyYaw, 0.001f);
        }

        [Test]
        public void MediumAim_StepsOnlyAfterHoldingTheTwist()
        {
            var stepper = Create();
            for (int i = 0; i < 10; i++) stepper.Tick(25f, Dt);
            Assert.IsFalse(stepper.IsStepping);
            for (int i = 0; i < 60; i++) stepper.Tick(25f, Dt);
            Assert.AreEqual(25f, stepper.BodyYaw, 0.01f);
        }

        [TestCase(60f, TurnInPlaceStepper.Right)]
        [TestCase(-60f, TurnInPlaceStepper.Left)]
        public void LargeAim_LeadsWithTheFootOnTheTurnSide(float aim, int leadFoot)
        {
            var stepper = Create();
            for (int i = 0; i < 5; i++) stepper.Tick(aim, Dt);
            Assert.Greater(stepper.GetLift(leadFoot), 0f);
            Assert.AreEqual(0f, stepper.GetLift(1 - leadFoot));
            Assert.AreEqual(0f, stepper.GetFootYaw(1 - leadFoot), 0.001f);
        }

        [Test]
        public void AimReversedMidStep_FootStopsTurningTheOldWay()
        {
            var stepper = Create();
            for (int i = 0; i < 5; i++) stepper.Tick(80f, Dt);
            float yaw = stepper.GetFootYaw(TurnInPlaceStepper.Right);
            float furthest = yaw;
            for (int i = 0; i < 120; i++)
            {
                stepper.Tick(-90f, Dt);
                furthest = System.Math.Max(furthest, stepper.GetFootYaw(TurnInPlaceStepper.Right));
            }

            Assert.AreEqual(yaw, furthest, 0.01f);
            Assert.AreEqual(-90f, stepper.BodyYaw, 0.01f);
        }

        [TestCase(170f)]
        [TestCase(-170f)]
        public void HalfTurn_AlternatesFeetAndFinishesWithinSettleAngle(float aim)
        {
            var stepper = Create();
            int steps = 0;
            int lastFoot = -1;
            for (int i = 0; i < 120; i++)
            {
                stepper.Tick(aim, Dt);
                int foot = stepper.GetLift(0) > 0.01f ? 0 : stepper.GetLift(1) > 0.01f ? 1 : -1;
                if (foot >= 0 && foot != lastFoot)
                {
                    steps++;
                    lastFoot = foot;
                }
            }

            Assert.GreaterOrEqual(steps, 4);
            Assert.IsFalse(stepper.IsStepping);
            Assert.AreEqual(aim, stepper.GetFootYaw(0), TurnInPlaceStepper.SettleAngle + 0.01f);
            Assert.AreEqual(aim, stepper.GetFootYaw(1), TurnInPlaceStepper.SettleAngle + 0.01f);
        }
    }
}
#endif
