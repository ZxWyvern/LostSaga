using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Timing of the ruler: drawn from the back, swung, held for a moment and put back. A swing that comes while the
    /// ruler is still out goes back the other way. Only drives visuals; damage and cooldown live in RulerSlash.
    /// </summary>
    public sealed class RulerSwingModel
    {
        private readonly float _swingEnd;
        private readonly float _drawnEnd;
        private readonly float _sheatheEnd;
        private readonly float _lowerSeconds;
        private float _elapsed = float.PositiveInfinity;
        private bool _isBackhand;

        /// <param name="holdSeconds">Time the ruler stays out after a swing.</param>
        /// <param name="sheatheSeconds">Time the hand stays on the ruler's grip while it is put on the back.</param>
        /// <param name="lowerSeconds">Time the empty arm needs to go down.</param>
        public RulerSwingModel(float swingSeconds, float holdSeconds, float sheatheSeconds, float lowerSeconds)
        {
            _swingEnd = Positive(swingSeconds, nameof(swingSeconds));
            _drawnEnd = _swingEnd + Positive(holdSeconds, nameof(holdSeconds));
            _sheatheEnd = _drawnEnd + Positive(sheatheSeconds, nameof(sheatheSeconds));
            _lowerSeconds = Positive(lowerSeconds, nameof(lowerSeconds));
        }

        /// <summary>The ruler is in the hand instead of on the back.</summary>
        public bool IsDrawn => _elapsed < _drawnEnd;

        /// <summary>0 = drawn back over the left shoulder, 1 = at the right hip. Fast at first, then slowing down.</summary>
        public float Position
        {
            get
            {
                float left = 1f - Math.Min(1f, _elapsed / _swingEnd);
                float swung = 1f - left * left;
                return _isBackhand ? 1f - swung : swung;
            }
        }

        /// <summary>1 while the arm belongs to the ruler, then down to 0 as it lowers.</summary>
        public float ArmWeight => Math.Max(0f, Math.Min(1f, 1f - (_elapsed - _sheatheEnd) / _lowerSeconds));

        public void Swing()
        {
            _isBackhand = IsDrawn && !_isBackhand;
            _elapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            _elapsed += deltaTime;
        }

        public void Reset()
        {
            _elapsed = float.PositiveInfinity;
            _isBackhand = false;
        }

        private static float Positive(float value, string name)
        {
            return value > 0f ? value : throw new ArgumentOutOfRangeException(name, "Must be greater than 0.");
        }
    }
}
