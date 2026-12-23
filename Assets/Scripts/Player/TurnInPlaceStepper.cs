using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Decides when a standing character moves its feet to keep up with where it is looking.
    /// Feet stay planted until the body is twisted too far (or stays slightly twisted for a while),
    /// then they step one after the other, starting with the foot on the side of the turn.
    /// Yaws are in degrees; positive turns are to the right.
    /// </summary>
    public sealed class TurnInPlaceStepper
    {
        public const int Left = 0;
        public const int Right = 1;
        /// <summary>Feet ignore twists up to this many degrees, so tiny cursor moves never cause steps.</summary>
        public const float SettleAngle = 10f;

        private const float FollowUpAngle = 4f;
        private const float FastTurnAngle = 90f;
        private const float FastStepScale = 0.75f;

        private readonly float _startAngle;
        private readonly float _maxStepAngle;
        private readonly float _stepSeconds;
        private readonly float _settleSeconds;
        private readonly float[] _yaws = new float[2];

        private int _activeFoot = -1;
        private bool _isFollowUp;
        private float _progress;
        private float _duration;
        private float _fromYaw;
        private float _stepAngle;
        private float _twistedSeconds;

        public TurnInPlaceStepper(float startAngle, float maxStepAngle, float stepSeconds, float settleSeconds)
        {
            _startAngle = Math.Max(SettleAngle, startAngle);
            _maxStepAngle = Math.Max(1f, maxStepAngle);
            _stepSeconds = Math.Max(0.01f, stepSeconds);
            _settleSeconds = Math.Max(0f, settleSeconds);
        }

        public bool IsStepping => _activeFoot >= 0;

        /// <summary>The hips face halfway between both feet.</summary>
        public float BodyYaw => _yaws[Left] + DeltaAngle(_yaws[Left], _yaws[Right]) * 0.5f;

        public float GetFootYaw(int foot) => _yaws[foot];

        /// <summary>0 while the foot is planted, 1 at the highest point of its step.</summary>
        public float GetLift(int foot) => foot == _activeFoot ? (float)Math.Sin(_progress * Math.PI) : 0f;

        public void Reset(float yaw)
        {
            _yaws[Left] = _yaws[Right] = yaw;
            _activeFoot = -1;
            _isFollowUp = false;
            _twistedSeconds = 0f;
        }

        public void Tick(float aimYaw, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (!IsStepping)
            {
                TryStartTurn(aimYaw, deltaTime);
                return;
            }

            float remaining = DeltaAngle(BodyYaw, aimYaw);
            bool reversed = Math.Abs(remaining) > _startAngle && remaining * _stepAngle < 0f;
            if (reversed)
            {
                // The aim whipped to the other side: put the foot down here instead of finishing the old turn.
                _fromYaw = _yaws[_activeFoot];
                _stepAngle = 0f;
                _isFollowUp = true;
            }

            _progress = Math.Min(1f, _progress + deltaTime / _duration);
            _yaws[_activeFoot] = _fromYaw + _stepAngle * _progress * _progress * (3f - 2f * _progress);
            if (_progress < 1f)
            {
                return;
            }

            int other = 1 - _activeFoot;
            bool needsFollowUp = !_isFollowUp && Math.Abs(DeltaAngle(_yaws[other], _yaws[_activeFoot])) > FollowUpAngle;
            float target = _yaws[_activeFoot];
            _activeFoot = -1;
            if (needsFollowUp)
            {
                BeginStep(other, target, aimYaw, true);
            }
        }

        private void TryStartTurn(float aimYaw, float deltaTime)
        {
            float twist = DeltaAngle(BodyYaw, aimYaw);
            _twistedSeconds = Math.Abs(twist) > SettleAngle ? _twistedSeconds + deltaTime : 0f;
            if (Math.Abs(twist) > _startAngle || _twistedSeconds > _settleSeconds)
            {
                BeginStep(twist > 0f ? Right : Left, aimYaw, aimYaw, false);
            }
        }

        private void BeginStep(int foot, float targetYaw, float aimYaw, bool isFollowUp)
        {
            float angle = DeltaAngle(_yaws[foot], targetYaw);
            _activeFoot = foot;
            _isFollowUp = isFollowUp;
            _fromYaw = _yaws[foot];
            _stepAngle = Math.Max(-_maxStepAngle, Math.Min(_maxStepAngle, angle));
            _progress = 0f;
            _twistedSeconds = 0f;
            _duration = Math.Abs(DeltaAngle(BodyYaw, aimYaw)) > FastTurnAngle ? _stepSeconds * FastStepScale : _stepSeconds;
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
