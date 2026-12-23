#if UNITY_EDITOR
using LostInFolds.Player;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class SteppedAnimationClockTests
    {
        [Test]
        public void Tick_At60Fps_StepsTwelveTimesPerSecondWithoutLosingTime()
        {
            var clock = new SteppedAnimationClock();
            int steps = 0;
            float total = 0f;

            for (int i = 0; i < 60; i++)
            {
                float step = clock.Tick(1f / 60f, 12f);
                steps += step > 0f ? 1 : 0;
                total += step;
            }

            Assert.AreEqual(12, steps);
            Assert.AreEqual(1f, total, 0.001f);
        }

        [Test]
        public void Tick_WhenFrameIsLongerThanStep_ReturnsWholeFrame()
        {
            Assert.AreEqual(0.2f, new SteppedAnimationClock().Tick(0.2f, 12f), 0.0001f);
        }

        [Test]
        public void Tick_WhilePaused_HoldsPose()
        {
            Assert.AreEqual(0f, new SteppedAnimationClock().Tick(0f, 12f));
        }
    }
}
#endif
