using System;
using LostInFolds.Player;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class RootMotionSpeedTests
    {
        private const float Tolerance = 0.001f;

        private static RootMotionSpeed Create()
        {
            return new RootMotionSpeed(new[] { 0f, 2f, 5f });
        }

        [Test]
        public void MatchingClip_KeepsItsOwnSpeed()
        {
            RootMotionSpeed motion = Create();
            motion.AddStep(0.5f, 0.1f, 1f, 5f);
            Assert.AreEqual(5f, motion.Value, Tolerance);
        }

        [Test]
        public void ClipRhythm_IsKept_WhileAverageFollowsTuning()
        {
            RootMotionSpeed motion = Create();
            motion.AddStep(0.22f, 0.1f, 0.5f, 2.4f);
            Assert.AreEqual(2.64f, motion.Value, Tolerance);
        }

        [Test]
        public void ClipSwitchJolt_IsLimited()
        {
            RootMotionSpeed motion = Create();
            motion.AddStep(2f, 0.1f, 1f, 5f);
            Assert.AreEqual(5.75f, motion.Value, Tolerance);
        }

        [Test]
        public void BackwardPlayback_StillGivesForwardSpeed()
        {
            RootMotionSpeed motion = Create();
            motion.AddStep(-0.2f, 0.1f, 0.5f, 2f);
            Assert.AreEqual(2f, motion.Value, Tolerance);
        }

        [Test]
        public void Idle_StopsCompletely()
        {
            RootMotionSpeed motion = Create();
            motion.AddStep(0.5f, 0.1f, 1f, 5f);
            motion.AddStep(0.01f, 0.1f, 0f, 0f);
            Assert.AreEqual(0f, motion.Value, Tolerance);
        }

        [Test]
        public void MissingMeasurements_Throw()
        {
            Assert.Throws<ArgumentException>(() => new RootMotionSpeed(new[] { 1f }));
        }
    }
}
