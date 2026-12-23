using System;
using LostInFolds.Enemies;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class StrideMotionTests
    {
        [TestCase(1.27f, 0.3f, 1f)]
        [TestCase(3.4f, 0.35f, 0.35f)]
        public void AverageSpeed_StaysTheTunedOne(float rate, float ground, float pulse)
        {
            var stride = new StrideMotion(rate, ground, pulse);
            float distance = 0f;
            int frames = (int)Math.Round(20f / rate * 60f);
            for (int i = 0; i < frames; i++)
            {
                distance += stride.Advance(1f / 60f, 3f);
            }

            Assert.AreEqual(3f * frames / 60f, distance, 0.1f);
        }

        [Test]
        public void FullPulse_DoesNotSlideOnTheGround()
        {
            var stride = new StrideMotion(1f, 0.4f, 1f);
            Assert.AreEqual(0f, stride.Advance(0.3f, 2f), 0.0001f);
            Assert.IsFalse(stride.IsAirborne);
            Assert.Greater(stride.Squash, 0f);
            Assert.Greater(stride.Advance(0.3f, 2f), 0f);
            Assert.IsTrue(stride.IsAirborne);
            Assert.Greater(stride.Lift, 0f);
        }

        [Test]
        public void Settle_LandsAndThenRests()
        {
            var stride = new StrideMotion(1f, 0.4f, 1f);
            stride.Advance(0.7f, 2f);
            Assert.Greater(stride.Settle(0.1f, 2f), 0f);
            Assert.Greater(stride.Settle(1f, 2f), 0f);
            Assert.AreEqual(0f, stride.Lift, 0.0001f);
            Assert.AreEqual(0f, stride.Settle(0.1f, 2f), 0.0001f);
        }

        [Test]
        public void InvalidSettings_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StrideMotion(0f, 0.4f, 1f));
        }
    }
}
