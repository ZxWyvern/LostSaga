using System;

namespace LostInFolds.Player
{
    public enum TraversalKind
    {
        /// <summary>Up a cliff: along the sloping face first, then onto the top.</summary>
        ClimbUp,
        /// <summary>A short hop off a cliff.</summary>
        HopDown
    }

    public enum KimiAction
    {
        None,
        Climb,
        Jump,
        Land,
        /// <summary>Ramming something open with the shoulder.</summary>
        Bash,
        HeadShake,
        /// <summary>Kneeling down to examine something, and getting up again.</summary>
        Kneel
    }

    /// <summary>Pure shape of the scripted moves: where between start and end, how high above, and which pose.</summary>
    public readonly struct TraversalPath
    {
        private const float ClimbRiseShare = 0.68f;
        /// <summary>Forward share covered on the way up, so Kimi stays close to the leaning cliff face.</summary>
        private const float ClimbFaceShare = 0.5f;
        private const float HopArc = 0.7f;
        private const float HopLandAt = 0.86f;

        private TraversalPath(float along, float rise, float extraHeight, KimiAction action, float clipTime)
        {
            Along = along;
            Rise = rise;
            ExtraHeight = extraHeight;
            Action = action;
            ClipTime = clipTime;
        }

        /// <summary>Horizontal progress from start to end.</summary>
        public float Along { get; }
        /// <summary>Vertical progress from start to end.</summary>
        public float Rise { get; }
        /// <summary>Height added on top, in world units.</summary>
        public float ExtraHeight { get; }
        public KimiAction Action { get; }
        /// <summary>Normalized time inside the action's clip.</summary>
        public float ClipTime { get; }

        public static TraversalPath Evaluate(TraversalKind kind, float progress)
        {
            float p = Clamp01(progress);
            switch (kind)
            {
                case TraversalKind.ClimbUp:
                    float rise = Smooth(p / ClimbRiseShare);
                    float over = Smooth((p - ClimbRiseShare) / (1f - ClimbRiseShare));
                    return new TraversalPath(
                        rise * ClimbFaceShare + over * (1f - ClimbFaceShare), rise, 0f, KimiAction.Climb, p);

                default:
                    float air = Clamp01(p / HopLandAt);
                    float arc = 4f * air * (1f - air) * HopArc;
                    return p < HopLandAt
                        ? new TraversalPath(air, air * air, arc, KimiAction.Jump, 0.08f + air * 0.4f)
                        : new TraversalPath(1f, 1f, 0f, KimiAction.Land, 0.05f + Clamp01((p - HopLandAt) / (1f - HopLandAt)) * 0.25f);
            }
        }

        private static float Smooth(float value)
        {
            float t = Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
