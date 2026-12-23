using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Turns smooth frame time into held animation steps for the cut-out paper look.
    /// Time is never lost: each step returns everything accumulated since the previous one.
    /// </summary>
    public sealed class SteppedAnimationClock
    {
        private float _accumulated;

        /// <summary>Returns the seconds to advance this frame, or 0 while the current pose is held.</summary>
        /// <param name="stepNow">Shows a new pose right away instead of waiting for the next beat.</param>
        public float Tick(float deltaTime, float framesPerSecond, bool stepNow = false)
        {
            if (deltaTime <= 0f)
            {
                return 0f;
            }

            _accumulated += deltaTime;
            if (!stepNow && _accumulated + 0.0001f < 1f / Math.Max(1f, framesPerSecond))
            {
                return 0f;
            }

            float step = _accumulated;
            _accumulated = 0f;
            return step;
        }
    }
}
