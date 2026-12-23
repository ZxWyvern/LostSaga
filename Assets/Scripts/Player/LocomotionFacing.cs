using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Decides how the legs turn while the torso looks at the cursor. Legs follow the movement direction as far as
    /// the waist can twist; when walking away from the cursor they face it and the walk cycle plays backwards.
    /// Running never plays backwards: the whole body turns into the run and looks back only as far as is natural.
    /// </summary>
    public sealed class LocomotionFacing
    {
        private const float EnterBackwardAngle = 105f;
        private const float ExitBackwardAngle = 75f;
        private const float EnterLookAheadAngle = 120f;
        private const float ExitLookAheadAngle = 95f;

        public bool IsBackward { get; private set; }

        /// <summary>True while running with the cursor too far behind to look at.</summary>
        public bool IsLookingAhead { get; private set; }

        /// <summary>Legs run along the movement. Returns the yaw the upper body should look at.</summary>
        public float ComputeRunLookYaw(float moveYaw, float aimYaw)
        {
            float threshold = IsLookingAhead ? ExitLookAheadAngle : EnterLookAheadAngle;
            IsLookingAhead = Math.Abs(DeltaAngle(aimYaw, moveYaw)) > threshold;
            IsBackward = false;
            return IsLookingAhead ? moveYaw : aimYaw;
        }

        /// <summary>Returns the walking leg yaw in degrees for the given movement and aim yaws.</summary>
        public float ComputeLegYaw(float moveYaw, float aimYaw, float maxTwistDegrees)
        {
            IsLookingAhead = false;
            float threshold = IsBackward ? ExitBackwardAngle : EnterBackwardAngle;
            IsBackward = Math.Abs(DeltaAngle(aimYaw, moveYaw)) > threshold;

            float legYaw = IsBackward ? moveYaw + 180f : moveYaw;
            float offset = DeltaAngle(aimYaw, legYaw);
            return aimYaw + Math.Max(-maxTwistDegrees, Math.Min(maxTwistDegrees, offset));
        }

        public void Reset()
        {
            IsBackward = false;
            IsLookingAhead = false;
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
