using System;
using LostInFolds.Core.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LostInFolds.Core
{
    /// <summary>
    /// Handles game pause using the P key exclusively (never Tab, to avoid WebGL focus conflicts).
    /// Freezes Time.timeScale when paused and publishes PauseChangedEvent via GameManager.EventBus.
    /// </summary>
    public sealed class PauseController : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;

        private bool _isPaused;
        private float _previousTimeScale = 1f;

        public event Action<bool> OnPauseChanged;

        public bool IsPaused => _isPaused;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
            {
                TogglePause();
            }
        }

        public void TogglePause()
        {
            SetPaused(!_isPaused);
        }

        public void SetPaused(bool paused)
        {
            if (_isPaused == paused)
            {
                return;
            }

            _isPaused = paused;
            if (_isPaused)
            {
                if (Time.timeScale > 0f)
                {
                    _previousTimeScale = Time.timeScale;
                }

                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
            }

            OnPauseChanged?.Invoke(_isPaused);
            if (gameManager != null)
            {
                gameManager.EventBus.Publish(new PauseChangedEvent(_isPaused));
            }
        }

        private void OnDisable()
        {
            if (_isPaused)
            {
                _isPaused = false;
                Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
            }
        }
    }
}
