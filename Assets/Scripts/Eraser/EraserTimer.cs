using System;

namespace LostInFolds.Eraser
{
    /// <summary>
    /// Pure C# timer and room-erasure logic for The Eraser chase phase.
    /// Moves backward from startRoomIndex down to room 0.
    /// </summary>
    public sealed class EraserTimer
    {
        private readonly float _secondsPerRoom;
        private readonly float _killStallSeconds;
        private readonly float _maxStallPerRoom;
        private readonly float _warningSeconds;

        private bool _isActive;
        private bool _hasErasedAnyRoom;
        private bool _playerCaughtFired;
        private int _totalRooms;
        private int _currentRoomIndex;
        private int _lowestErasedRoomIndex;
        private float _remainingRoomSeconds;
        private float _currentRoomBonusStallSeconds;

        public event Action<int> OnRoomErased;
        public event Action OnPlayerCaught;

        public bool IsActive => _isActive;
        public bool IsWarning => _isActive && _remainingRoomSeconds <= _warningSeconds;
        public int CurrentRoomIndex => _currentRoomIndex;
        public int TotalRooms => _totalRooms;
        public float RemainingRoomSeconds => _remainingRoomSeconds;
        public float CurrentRoomBonusStallSeconds => _currentRoomBonusStallSeconds;
        public float SecondsPerRoom => _secondsPerRoom;
        public float KillStallSeconds => _killStallSeconds;
        public float MaxStallPerRoom => _maxStallPerRoom;
        public float WarningSeconds => _warningSeconds;

        public float NormalizedRoomProgress
        {
            get
            {
                if (!_isActive || _secondsPerRoom <= 0f)
                {
                    return 0f;
                }

                float denominator = _secondsPerRoom + _currentRoomBonusStallSeconds;
                if (denominator <= 0f)
                {
                    return 1f;
                }

                float elapsed = denominator - _remainingRoomSeconds;
                if (elapsed <= 0f)
                {
                    return 0f;
                }

                return elapsed >= denominator ? 1f : elapsed / denominator;
            }
        }

        public EraserTimer(
            float secondsPerRoom = 8f,
            float killStallSeconds = 2f,
            float maxStallPerRoom = 6f,
            float warningSeconds = 2f)
        {
            _secondsPerRoom = Math.Max(0.1f, secondsPerRoom);
            _killStallSeconds = Math.Max(0f, killStallSeconds);
            _maxStallPerRoom = Math.Max(0f, maxStallPerRoom);
            _warningSeconds = Math.Max(0f, warningSeconds);
            Reset();
        }

        public void Activate(int startRoomIndex, int totalRooms)
        {
            _totalRooms = Math.Max(1, totalRooms);
            _currentRoomIndex = Math.Max(0, Math.Min(startRoomIndex, _totalRooms - 1));
            _lowestErasedRoomIndex = int.MaxValue;
            _hasErasedAnyRoom = false;
            _playerCaughtFired = false;
            _remainingRoomSeconds = _secondsPerRoom;
            _currentRoomBonusStallSeconds = 0f;
            _isActive = true;
        }

        public void Reset()
        {
            _isActive = false;
            _hasErasedAnyRoom = false;
            _playerCaughtFired = false;
            _totalRooms = 0;
            _currentRoomIndex = 0;
            _lowestErasedRoomIndex = int.MaxValue;
            _remainingRoomSeconds = _secondsPerRoom;
            _currentRoomBonusStallSeconds = 0f;
        }

        public void Tick(float deltaTime, bool isPaused)
        {
            if (!_isActive || isPaused || deltaTime <= 0f)
            {
                return;
            }

            _remainingRoomSeconds -= deltaTime;

            while (_isActive && _remainingRoomSeconds <= 0f)
            {
                float overflow = -_remainingRoomSeconds;
                int erasedRoom = _currentRoomIndex;

                _hasErasedAnyRoom = true;
                if (erasedRoom < _lowestErasedRoomIndex)
                {
                    _lowestErasedRoomIndex = erasedRoom;
                }

                OnRoomErased?.Invoke(erasedRoom);

                _currentRoomBonusStallSeconds = 0f;
                _currentRoomIndex = erasedRoom - 1;

                if (_currentRoomIndex < 0)
                {
                    _currentRoomIndex = 0;
                    _remainingRoomSeconds = 0f;
                    _isActive = false;
                    FirePlayerCaughtOnce();
                    break;
                }

                _remainingRoomSeconds = _secondsPerRoom - overflow;
            }
        }

        /// <summary>
        /// Applies the per-kill stall bonus, clamped by MaxStallPerRoom.
        /// </summary>
        public float NotifyEnemyKilled()
        {
            return AddRoomBonus(_killStallSeconds);
        }

        /// <summary>
        /// Adds stall seconds to the current room, clamped so total bonus does not exceed MaxStallPerRoom.
        /// Returns the actual bonus seconds applied.
        /// </summary>
        public float AddRoomBonus(float seconds)
        {
            if (!_isActive || seconds <= 0f)
            {
                return 0f;
            }

            float remainingCap = Math.Max(0f, _maxStallPerRoom - _currentRoomBonusStallSeconds);
            float applied = Math.Min(seconds, remainingCap);
            if (applied <= 0f)
            {
                return 0f;
            }

            _currentRoomBonusStallSeconds += applied;
            _remainingRoomSeconds += applied;
            return applied;
        }

        public bool IsPlayerCaught(int playerRoomIndex)
        {
            if (!_hasErasedAnyRoom)
            {
                return false;
            }

            return playerRoomIndex >= _lowestErasedRoomIndex;
        }

        public bool CheckPlayerCaught(int playerRoomIndex)
        {
            if (!IsPlayerCaught(playerRoomIndex))
            {
                return false;
            }

            FirePlayerCaughtOnce();
            return true;
        }

        private void FirePlayerCaughtOnce()
        {
            if (_playerCaughtFired)
            {
                return;
            }

            _playerCaughtFired = true;
            OnPlayerCaught?.Invoke();
        }
    }
}
