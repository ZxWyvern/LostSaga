using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Timing of the combat gestures shown on the character: raised gun arm, recoil and hit jolt.
    /// Only drives visuals; damage and cooldowns live in the weapons themselves.
    /// </summary>
    public sealed class CombatPoseModel
    {
        private readonly float _aimHoldSeconds;
        private readonly float _aimLowerSeconds;
        private readonly float _recoilSeconds;
        private readonly float _hitSeconds;
        private float _aimRemaining;
        private float _recoilRemaining;
        private float _hitRemaining;

        public CombatPoseModel(float aimHoldSeconds, float aimLowerSeconds, float recoilSeconds, float hitSeconds)
        {
            _aimHoldSeconds = Positive(aimHoldSeconds, nameof(aimHoldSeconds));
            _aimLowerSeconds = Positive(aimLowerSeconds, nameof(aimLowerSeconds));
            _recoilSeconds = Positive(recoilSeconds, nameof(recoilSeconds));
            _hitSeconds = Positive(hitSeconds, nameof(hitSeconds));
        }

        /// <summary>1 while the gun arm points at the target, then down to 0 as it lowers.</summary>
        public float AimWeight => Math.Min(1f, _aimRemaining / _aimLowerSeconds);
        /// <summary>1 at the shot, 0 once the arm has settled.</summary>
        public float Recoil => _recoilRemaining / _recoilSeconds;
        /// <summary>1 at the hit, 0 once recovered.</summary>
        public float Hit => _hitRemaining / _hitSeconds;

        public void Shoot()
        {
            _aimRemaining = _aimHoldSeconds + _aimLowerSeconds;
            _recoilRemaining = _recoilSeconds;
        }

        public void TakeHit()
        {
            _hitRemaining = _hitSeconds;
        }

        public void Tick(float deltaTime)
        {
            _aimRemaining = Math.Max(0f, _aimRemaining - deltaTime);
            _recoilRemaining = Math.Max(0f, _recoilRemaining - deltaTime);
            _hitRemaining = Math.Max(0f, _hitRemaining - deltaTime);
        }

        public void Reset()
        {
            _aimRemaining = _recoilRemaining = _hitRemaining = 0f;
        }

        private static float Positive(float value, string name)
        {
            return value > 0f ? value : throw new ArgumentOutOfRangeException(name, "Must be greater than 0.");
        }
    }
}
