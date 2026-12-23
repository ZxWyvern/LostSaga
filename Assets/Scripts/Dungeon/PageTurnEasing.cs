using System;

namespace LostInFolds.Dungeon
{
    /// <summary>Pure easing curves for the pop-up book motion.</summary>
    public static class PageTurnEasing
    {
        /// <summary>Remaps a slice of a phase to 0..1, so parts can start and finish at different moments.</summary>
        public static float Slice(float progress, float start, float end)
        {
            return Clamp01((progress - start) / Math.Max(0.0001f, end - start));
        }

        /// <summary>Soft start and stop with no sudden change in acceleration.</summary>
        public static float Smoother(float t)
        {
            t = Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        /// <summary>A sheet of paper: lifted off gently, then it falls onto the other page instead of hovering above it.</summary>
        public static float LiftAndFall(float t)
        {
            const float LandingSpeed = 1f;
            t = Clamp01(t);
            return t * t * ((LandingSpeed - 2f) * t + 3f - LandingSpeed);
        }

        /// <summary>Springs up from 0, passes 1 slightly, then settles exactly on 1.</summary>
        public static float PopUp(float t, float overshoot)
        {
            float u = Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
