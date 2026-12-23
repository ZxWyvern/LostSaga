using LostInFolds.Core;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Combat
{
    /// <summary>
    /// Executes brief unscaled hitstop micro-freezes on impactful hits while respecting PauseController.
    /// </summary>
    public class HitstopController : MonoBehaviour
    {
        [SerializeField] private GameTuningConfig _tuningConfig;
        [SerializeField] private PauseController _pauseController;

        private float _remainingHitstopUnscaled;
        private bool _isHitstopActive;
        private float _savedTimeScale = 1f;

        public bool IsHitstopActive => _isHitstopActive;

        public void TriggerHitstop()
        {
            float duration = _tuningConfig != null ? _tuningConfig.HitstopDuration : 0f;
            TriggerHitstop(duration);
        }

        public void TriggerHitstop(float durationSeconds)
        {
            if (durationSeconds <= 0f)
            {
                return;
            }

            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            if (!_isHitstopActive)
            {
                _savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                _isHitstopActive = true;
            }

            if (durationSeconds > _remainingHitstopUnscaled)
            {
                _remainingHitstopUnscaled = durationSeconds;
            }
        }

        private void Update()
        {
            if (!_isHitstopActive)
            {
                return;
            }

            if (_pauseController != null && _pauseController.IsPaused)
            {
                _isHitstopActive = false;
                _remainingHitstopUnscaled = 0f;
                return;
            }

            _remainingHitstopUnscaled -= Time.unscaledDeltaTime;
            if (_remainingHitstopUnscaled <= 0f)
            {
                EndHitstop();
            }
        }

        private void OnDisable()
        {
            if (_isHitstopActive)
            {
                EndHitstop();
            }
        }

        private void EndHitstop()
        {
            _isHitstopActive = false;
            _remainingHitstopUnscaled = 0f;

            if (_pauseController == null || !_pauseController.IsPaused)
            {
                Time.timeScale = _savedTimeScale;
            }
        }
    }
}
