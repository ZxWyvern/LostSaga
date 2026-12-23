using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Decides how the legs turn while the torso looks at the cursor. Legs follow the movement direction as far as
    /// the waist can twist; when moving away from the cursor they face it and the walk cycle plays backwards.
    /// </summary>
    public sealed class LocomotionFacing
    {
        private const float EnterBackwardAngle = 105f;
        private const float ExitBackwardAngle = 75f;

        public bool IsBackward { get; private set; }

        /// <summary>Returns the leg yaw in degrees for the given movement and aim yaws.</summary>
        public float ComputeLegYaw(float moveYaw, float aimYaw, float maxTwistDegrees)
        {
            float threshold = IsBackward ? ExitBackwardAngle : EnterBackwardAngle;
            IsBackward = Math.Abs(DeltaAngle(aimYaw, moveYaw)) > threshold;

            float legYaw = IsBackward ? moveYaw + 180f : moveYaw;
            float offset = DeltaAngle(aimYaw, legYaw);
            return aimYaw + Math.Max(-maxTwistDegrees, Math.Min(maxTwistDegrees, offset));
        }

        public void Reset()
        {
            IsBackward = false;
        }

        private static float DeltaAngle(float from, float to)
        {
            float delta = (to - from) % 360f;
            if (delta > 180f) delta -= 360f;
            if (delta < -180f) delta += 360f;
            return delta;
        }
    }
}
