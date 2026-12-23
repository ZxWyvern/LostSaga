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
