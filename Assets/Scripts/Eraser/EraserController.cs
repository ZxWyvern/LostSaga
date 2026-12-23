using System;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Eraser
{
    /// <summary>
    /// MonoBehaviour adapter wrapping EraserTimer with GameTuningConfig,
    /// AccessibilitySettings, PauseController, and GameManager.EventBus.
    /// </summary>
    public sealed class EraserController : MonoBehaviour
    {
        [SerializeField] private GameTuningConfig tuningConfig;
        [SerializeField] private AccessibilitySettings accessibilitySettings;
        [SerializeField] private PauseController pauseController;
        [SerializeField] private GameManager gameManager;

        private EraserTimer _timer;
        private int _playerRoomIndex;
        private bool _lastWarningState;

        public event Action<int> OnRoomErased;
        public event Action OnPlayerCaught;

        public EraserTimer Timer
        {
            get
            {
                EnsureTimer();
                return _timer;
            }
        }

        public bool IsActive => Timer.IsActive;
        public bool IsWarning => Timer.IsWarning;
        public int CurrentRoomIndex => Timer.CurrentRoomIndex;
        public float RemainingRoomSeconds => Timer.RemainingRoomSeconds;
        public float NormalizedRoomProgress => Timer.NormalizedRoomProgress;
        public bool ShouldUseWhiteFlash => accessibilitySettings == null || !accessibilitySettings.DisableWhiteFlash;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            EnsureTimer();
        }

        private void Update()
        {
            if (_timer == null || !_timer.IsActive)
            {
                PublishWarningIfChanged();
                return;
            }

            bool isPaused = pauseController != null && pauseController.IsPaused;
            _timer.Tick(Time.deltaTime, isPaused);

            if (!isPaused)
            {
                PublishWarningIfChanged();
                _timer.CheckPlayerCaught(_playerRoomIndex);
            }
        }

        public void Activate(int startRoomIndex, int totalRooms)
        {
            EnsureTimer();
            _playerRoomIndex = startRoomIndex;
            _timer.Activate(startRoomIndex, totalRooms);
            PublishWarningIfChanged();
        }

        public void ResetEraser()
        {
            EnsureTimer();
            _timer.Reset();
            PublishWarningIfChanged();
        }

        public void NotifyEnemyKilled()
        {
            NotifyEnemyKilled(transform.position);
        }

        public void NotifyEnemyKilled(Vector3 worldPosition)
        {
            EnsureTimer();
            float applied = _timer.NotifyEnemyKilled();
            if (applied > 0f && gameManager != null)
            {
                gameManager.EventBus.Publish(new EraserStalledEvent(applied, worldPosition));
            }

            PublishWarningIfChanged();
        }

        public void SetPlayerRoom(int playerRoomIndex)
        {
            _playerRoomIndex = playerRoomIndex;
            if (_timer != null && _timer.IsActive)
            {
                _timer.CheckPlayerCaught(_playerRoomIndex);
            }
        }

        public bool IsPlayerCaught(int playerRoomIndex)
        {
            return Timer.IsPlayerCaught(playerRoomIndex);
        }

        private void EnsureTimer()
        {
            if (_timer != null)
            {
                return;
            }

            if (tuningConfig != null)
            {
                _timer = new EraserTimer(
                    tuningConfig.EraserSecondsPerRoom,
                    tuningConfig.EraserKillStallSeconds,
                    tuningConfig.EraserMaxStallPerRoom,
                    tuningConfig.EraserWarningSeconds);
            }
            else
            {
                _timer = new EraserTimer();
            }

            _timer.OnRoomErased += HandleRoomErased;
            _timer.OnPlayerCaught += HandlePlayerCaught;
        }

        private void PublishWarningIfChanged()
        {
            bool isWarning = _timer != null && _timer.IsWarning;
            if (isWarning == _lastWarningState)
            {
                return;
            }

            _lastWarningState = isWarning;
            if (gameManager != null)
            {
                gameManager.EventBus.Publish(new EraserWarningChangedEvent(
                    isWarning,
                    _timer != null ? _timer.RemainingRoomSeconds : 0f,
                    _timer != null ? _timer.CurrentRoomIndex : 0));
            }
        }

        private void HandleRoomErased(int roomIndex)
        {
            OnRoomErased?.Invoke(roomIndex);
            if (gameManager != null)
            {
                gameManager.EventBus.Publish(new EraserRoomErasedEvent(roomIndex));
            }
        }

        private void HandlePlayerCaught()
        {
            OnPlayerCaught?.Invoke();
            if (gameManager != null)
            {
                gameManager.EventBus.Publish(new PlayerCaughtByEraserEvent());
            }
        }

        private void OnDestroy()
        {
            if (_timer != null)
            {
                _timer.OnRoomErased -= HandleRoomErased;
                _timer.OnPlayerCaught -= HandlePlayerCaught;
            }
        }
    }
}
