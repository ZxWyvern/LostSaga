using System;

namespace LostInFolds.Enemies
{
    /// <summary>
    /// Root motion for enemies without a skeleton: one cycle of pushing off, flying and landing drives the travel,
    /// the height and the squash together, so the body never slides while it is pressed on the ground.
    /// Average speed is exactly the requested one; only its rhythm changes.
    /// </summary>
    public sealed class StrideMotion
    {
        private readonly float _cyclesPerSecond;
        private readonly float _groundShare;
        private readonly float _pulse;
        private float _phase;

        /// <param name="groundShare">Part of the cycle spent on the ground (0-1).</param>
        /// <param name="pulse">1 = travels only while airborne, 0 = constant speed.</param>
        public StrideMotion(float cyclesPerSecond, float groundShare, float pulse)
        {
            if (cyclesPerSecond <= 0f || groundShare <= 0f || groundShare >= 1f || pulse < 0f || pulse > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(cyclesPerSecond), "Stride settings are out of range.");
            }

            _cyclesPerSecond = cyclesPerSecond;
            _groundShare = groundShare;
            _pulse = pulse;
        }

        public bool IsAirborne => _phase > _groundShare;

        /// <summary>Height above the ground, 0-1.</summary>
        public float Lift
        {
            get
            {
                float air = AirProgress(_phase);
                return 4f * air * (1f - air);
            }
        }

        /// <summary>How far the body is pressed down while on the ground, 0-1.</summary>
        public float Squash => IsAirborne ? 0f : (float)Math.Sin(Math.PI * _phase / _groundShare);

        /// <summary>Starts at a different point of the cycle so a group does not move in lockstep.</summary>
        public void SetPhase(float phase)
        {
            _phase = Wrap(phase);
        }

        /// <summary>Advances the cycle and returns the distance to travel.</summary>
        public float Advance(float deltaTime, float averageSpeed)
        {
            if (deltaTime <= 0f)
            {
                return 0f;
            }

            float end = _phase + deltaTime * _cyclesPerSecond;
            float cycles = Travel(end) - Travel(_phase);
            _phase = Wrap(end);
            return cycles * averageSpeed / _cyclesPerSecond;
        }

        /// <summary>Finishes the current jump, then rests on the ground. Returns the distance to travel.</summary>
        public float Settle(float deltaTime, float averageSpeed)
        {
            if (!IsAirborne || deltaTime <= 0f)
            {
                _phase = 0f;
                return 0f;
            }

            float end = Math.Min(1f, _phase + deltaTime * _cyclesPerSecond);
            float cycles = Travel(end) - Travel(_phase);
            _phase = Wrap(end);
            return cycles * averageSpeed / _cyclesPerSecond;
        }

        private float Travel(float phase)
        {
            float whole = (float)Math.Floor(phase);
            float part = phase - whole;
            return whole + part * (1f - _pulse) + AirProgress(part) * _pulse;
        }

        private float AirProgress(float phase)
        {
            return Math.Max(0f, (phase - _groundShare) / (1f - _groundShare));
        }

        private static float Wrap(float phase)
        {
            return phase - (float)Math.Floor(phase);
        }
    }
}
