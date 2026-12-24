#if UNITY_EDITOR
using LostInFolds.Player;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class LocomotionFacingTests
    {
        [Test]
        public void MovingTowardCursor_LegsFollowMovement()
        {
            var facing = new LocomotionFacing();
            Assert.AreEqual(30f, facing.ComputeLegYaw(30f, 0f, 60f), 0.001f);
            Assert.IsFalse(facing.IsBackward);
        }

        [Test]
        public void MovingSideways_TwistIsLimited()
        {
            Assert.AreEqual(60f, new LocomotionFacing().ComputeLegYaw(90f, 0f, 60f), 0.001f);
        }

        [Test]
        public void MovingAwayFromCursor_FacesCursorAndPlaysBackward()
        {
            var facing = new LocomotionFacing();
            Assert.AreEqual(0f, facing.ComputeLegYaw(180f, 0f, 60f), 0.001f);
            Assert.IsTrue(facing.IsBackward);
        }

        [Test]
        public void NearSideways_DoesNotFlickerBetweenForwardAndBackward()
        {
            var facing = new LocomotionFacing();
            facing.ComputeLegYaw(180f, 0f, 60f);
            facing.ComputeLegYaw(90f, 0f, 60f);
            Assert.IsTrue(facing.IsBackward);
            facing.ComputeLegYaw(60f, 0f, 60f);
            Assert.IsFalse(facing.IsBackward);
            facing.ComputeLegYaw(90f, 0f, 60f);
            Assert.IsFalse(facing.IsBackward);
        }

        [Test]
        public void RunningAwayFromCursor_LooksAheadAndNeverRunsBackward()
        {
            var facing = new LocomotionFacing();
            facing.ComputeLegYaw(180f, 0f, 60f);
            Assert.AreEqual(180f, facing.ComputeRunLookYaw(180f, 0f), 0.001f);
            Assert.IsFalse(facing.IsBackward);
            Assert.IsTrue(facing.IsLookingAhead);
        }

        [Test]
        public void RunningSideways_StillLooksAtCursor()
        {
            var facing = new LocomotionFacing();
            Assert.AreEqual(0f, facing.ComputeRunLookYaw(90f, 0f), 0.001f);
            facing.ComputeRunLookYaw(130f, 0f);
            Assert.AreEqual(110f, facing.ComputeRunLookYaw(110f, 0f), 0.001f, "Must not flicker between both looks");
            Assert.AreEqual(0f, facing.ComputeRunLookYaw(90f, 0f), 0.001f);
        }

        [Test]
        public void RunningAwayWhileShooting_LooksOverTheSameShoulder()
        {
            var facing = new LocomotionFacing();
            Assert.AreEqual(150f, facing.ComputeRunLookYaw(0f, 180f, true), 0.001f, "Right shoulder first: the stapler is there");
            Assert.AreEqual(150f, facing.ComputeRunLookYaw(0f, -170f, true), 0.001f, "Must not flip while the target is straight behind");
            Assert.AreEqual(-140f, facing.ComputeRunLookYaw(0f, -140f, true), 0.001f);
            Assert.AreEqual(-150f, facing.ComputeRunLookYaw(0f, 170f, true), 0.001f, "Now the left shoulder is kept");
            Assert.IsFalse(facing.IsBackward);
            Assert.IsFalse(facing.IsLookingAhead);
        }

        [Test]
        public void RunningTowardTargetWhileShooting_LooksAtIt()
        {
            Assert.AreEqual(40f, new LocomotionFacing().ComputeRunLookYaw(10f, 40f, true), 0.001f);
        }

        [Test]
        public void AnglesWrapAround360()
        {
            Assert.AreEqual(370f, new LocomotionFacing().ComputeLegYaw(10f, 350f, 60f), 0.001f);
        }
    }
}
#endif
