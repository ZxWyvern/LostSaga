using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.UI
{
    /// <summary>
    /// Subtle damped camera shake that strictly respects AccessibilitySettings.DisableScreenShake
    /// and freezes cleanly when the game is paused. Subscribes to GameManager.EventBus when assigned.
    /// </summary>
    public class ScreenShakeController : MonoBehaviour
    {
        [SerializeField] private AccessibilitySettings accessibilitySettings;
        [SerializeField] private PauseController pauseController;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Transform targetTransform;
        [SerializeField] private float damping = 12f;
        [SerializeField] private float maxOffset = 0.35f;

        [Header("EDA Shake Presets")]
        [SerializeField] private float playerDamagedIntensity = 0.22f;
        [SerializeField] private float playerDamagedDuration = 0.18f;
        [SerializeField] private float reflectIntensity = 0.14f;
        [SerializeField] private float reflectDuration = 0.12f;
        [SerializeField] private float roomErasedIntensity = 0.28f;
        [SerializeField] private float roomErasedDuration = 0.24f;

        private readonly List<IDisposable> _eventSubscriptions = new List<IDisposable>();
        private float _remainingDuration;
        private float _currentIntensity;
        private Vector3 _lastAppliedOffset;

        private void Awake()
        {
            if (targetTransform == null)
            {
                targetTransform = transform;
            }

            if (pauseController == null)
            {
                pauseController = FindFirstObjectByType<PauseController>();
            }
        }

        private void OnEnable()
        {
            if (accessibilitySettings != null)
            {
                accessibilitySettings.OnChanged += HandleAccessibilityChanged;
            }

            SubscribeEventBus();
        }

        private void OnDisable()
        {
            if (accessibilitySettings != null)
            {
                accessibilitySettings.OnChanged -= HandleAccessibilityChanged;
            }

            UnsubscribeEventBus();
            ResetOffset();
        }

        private void LateUpdate()
        {
            if (targetTransform == null)
            {
                return;
            }

            // Always remove last frame's offset so follow cameras never drift.
            targetTransform.localPosition -= _lastAppliedOffset;
            _lastAppliedOffset = Vector3.zero;

            if (IsShakeDisabled())
            {
                _remainingDuration = 0f;
                _currentIntensity = 0f;
                return;
            }

            if (pauseController != null && pauseController.IsPaused)
            {
                return;
            }

            if (_remainingDuration <= 0f || _currentIntensity <= 0.001f)
            {
                _remainingDuration = 0f;
                _currentIntensity = 0f;
                return;
            }

            _remainingDuration -= Time.unscaledDeltaTime;
            _currentIntensity = Mathf.Lerp(_currentIntensity, 0f, damping * Time.unscaledDeltaTime);

            float clamped = Mathf.Clamp(_currentIntensity, 0f, maxOffset);
            Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * clamped;
            _lastAppliedOffset = new Vector3(randomCircle.x, randomCircle.y, 0f);
            targetTransform.localPosition += _lastAppliedOffset;
        }

        /// <summary>
        /// Triggers a damped camera shake if screen shake is enabled in AccessibilitySettings.
        /// </summary>
        public void Shake(float intensity, float duration)
        {
            if (IsShakeDisabled())
            {
                return;
            }

            _currentIntensity = Mathf.Max(_currentIntensity, Mathf.Clamp(intensity, 0f, maxOffset));
            _remainingDuration = Mathf.Max(_remainingDuration, Mathf.Max(0f, duration));
        }

        public void ResetOffset()
        {
            if (targetTransform != null && _lastAppliedOffset != Vector3.zero)
            {
                targetTransform.localPosition -= _lastAppliedOffset;
            }

            _lastAppliedOffset = Vector3.zero;
            _remainingDuration = 0f;
            _currentIntensity = 0f;
        }

        private bool IsShakeDisabled()
        {
            return accessibilitySettings != null && accessibilitySettings.DisableScreenShake;
        }

        private void HandleAccessibilityChanged()
        {
            if (IsShakeDisabled())
            {
                ResetOffset();
            }
        }

        private void SubscribeEventBus()
        {
            UnsubscribeEventBus();

            if (gameManager == null)
            {
                return;
            }

            IEventBus bus = gameManager.EventBus;
            if (bus == null)
            {
                return;
            }

            _eventSubscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(evt => Shake(playerDamagedIntensity, playerDamagedDuration)));
            _eventSubscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(evt => Shake(reflectIntensity, reflectDuration)));
            _eventSubscriptions.Add(bus.Subscribe<EraserRoomErasedEvent>(evt => Shake(roomErasedIntensity, roomErasedDuration)));
        }

        private void UnsubscribeEventBus()
        {
            for (int i = 0; i < _eventSubscriptions.Count; i++)
            {
                _eventSubscriptions[i]?.Dispose();
            }

            _eventSubscriptions.Clear();
        }
    }
}
