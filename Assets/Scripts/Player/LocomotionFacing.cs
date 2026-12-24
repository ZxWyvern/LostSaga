using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Decides how the legs turn while the torso looks at the cursor. Legs follow the movement direction as far as
    /// the waist can twist; when walking away from the cursor they face it and the walk cycle plays backwards.
    /// Running never plays backwards: the whole body turns into the run and looks back only as far as is natural,
    /// or as far as it can while a weapon is used.
    /// </summary>
    public sealed class LocomotionFacing
    {
        private const float EnterBackwardAngle = 105f;
        private const float ExitBackwardAngle = 75f;
        private const float EnterLookAheadAngle = 120f;
        private const float ExitLookAheadAngle = 95f;
        /// <summary>Beyond this the target counts as straight behind, and Kimi keeps looking over the same shoulder.</summary>
        private const float LookBehindAngle = 150f;

        /// <summary>1 = over the right shoulder, the side of the stapler.</summary>
        private float _lookBehindSide = 1f;

        public bool IsBackward { get; private set; }

        /// <summary>True while running with the cursor too far behind to look at.</summary>
        public bool IsLookingAhead { get; private set; }

        /// <summary>Legs run along the movement. Returns the yaw the upper body should look at.</summary>
        /// <param name="mustFaceAim">Look at the aim even when it is behind, to shoot or strike while running away.</param>
        public float ComputeRunLookYaw(float moveYaw, float aimYaw, bool mustFaceAim = false)
        {
            IsBackward = false;
            float aimOffset = DeltaAngle(moveYaw, aimYaw);
            if (Math.Abs(aimOffset) < LookBehindAngle)
            {
                _lookBehindSide = aimOffset < 0f ? -1f : 1f;
            }

            if (mustFaceAim)
            {
                IsLookingAhead = false;
                return moveYaw + (Math.Abs(aimOffset) < LookBehindAngle ? aimOffset : _lookBehindSide * LookBehindAngle);
            }

            float threshold = IsLookingAhead ? ExitLookAheadAngle : EnterLookAheadAngle;
            IsLookingAhead = Math.Abs(aimOffset) > threshold;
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
            _lookBehindSide = 1f;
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
