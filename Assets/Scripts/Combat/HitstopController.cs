using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Combat
{
    public enum ImpactWeight
    {
        Light,
        Standard,
        CriticalOrReflect,
        Kill,
        PlayerDamaged
    }

    /// <summary>
    /// Executes crisp, non-jarring unscaled hitstop micro-freezes scaled by impact weight.
    /// Subscribes to GameManager.EventBus for automatic combat impact scaling, respects PauseController,
    /// and guarantees WebGL-safe Time.timeScale recovery on pause, run end, focus loss, or disable.
    /// </summary>
    public class HitstopController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameTuningConfig _tuningConfig;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private GameManager _gameManager;

        [Header("Event Bus & Impact Scaling")]
        [SerializeField] private bool _subscribeToEventBus = true;
        [SerializeField, Min(0f)] private float _lightHitMultiplier = 0.45f;
        [SerializeField, Min(0f)] private float _criticalReflectMultiplier = 1.25f;
        [SerializeField, Min(0f)] private float _killMultiplier = 1.45f;
        [SerializeField, Min(0f)] private float _playerDamagedMultiplier = 1.55f;
        [SerializeField, Min(0f)] private float _lightHitCooldown = 0.06f;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private float _remainingHitstopUnscaled;
        private bool _isHitstopActive;
        private float _savedTimeScale = 1f;
        private float _lastLightHitUnscaledTime = -10f;

        public bool IsHitstopActive => _isHitstopActive;

        private void Awake()
        {
            if (_pauseController == null)
            {
                _pauseController = FindFirstObjectByType<PauseController>();
            }

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            if (_tuningConfig == null && _gameManager != null)
            {
                _tuningConfig = _gameManager.TuningConfig;
            }
        }

        private void OnEnable()
        {
            if (_subscribeToEventBus)
            {
                SubscribeEventBus();
            }
        }

        private void OnDisable()
        {
            UnsubscribeEventBus();
            CancelHitstop();
        }

        private void OnDestroy()
        {
            UnsubscribeEventBus();
            CancelHitstop();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // WebGL safety: never stay frozen at timeScale 0 if browser tab loses focus.
            if (!hasFocus && _isHitstopActive)
            {
                CancelHitstop();
            }
        }

        public void TriggerHitstop()
        {
            TriggerScaledHitstop(ImpactWeight.Standard);
        }

        public void TriggerScaledHitstop(ImpactWeight weight)
        {
            float baseDuration = _tuningConfig != null ? _tuningConfig.HitstopDuration : 0.05f;
            float multiplier = 1f;

            switch (weight)
            {
                case ImpactWeight.Light:
                    if (Time.unscaledTime - _lastLightHitUnscaledTime < _lightHitCooldown)
                    {
                        return;
                    }

                    _lastLightHitUnscaledTime = Time.unscaledTime;
                    multiplier = _lightHitMultiplier;
                    break;
                case ImpactWeight.CriticalOrReflect:
                    multiplier = _criticalReflectMultiplier;
                    break;
                case ImpactWeight.Kill:
                    multiplier = _killMultiplier;
                    break;
                case ImpactWeight.PlayerDamaged:
                    multiplier = _playerDamagedMultiplier;
                    break;
                case ImpactWeight.Standard:
                default:
                    multiplier = 1f;
                    break;
            }

            TriggerHitstop(baseDuration * multiplier);
        }

        public void TriggerHitstop(float durationSeconds)
        {
            if (durationSeconds <= 0f)
            {
                return;
            }

            if (IsPaused())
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

        public void CancelHitstop()
        {
            if (!_isHitstopActive)
            {
                return;
            }

            EndHitstop();
        }

        private void Update()
        {
            if (!_isHitstopActive)
            {
                return;
            }

            if (IsPaused())
            {
                // PauseController owns Time.timeScale = 0 while paused; drop hitstop state without overwriting it.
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

        private void EndHitstop()
        {
            _isHitstopActive = false;
            _remainingHitstopUnscaled = 0f;

            if (!IsPaused())
            {
                Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
            }
        }

        private bool IsPaused()
        {
            return _pauseController != null && _pauseController.IsPaused;
        }

        private void SubscribeEventBus()
        {
            UnsubscribeEventBus();

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            if (_gameManager == null || _gameManager.EventBus == null)
            {
                return;
            }

            IEventBus bus = _gameManager.EventBus;
            _subscriptions.Add(bus.Subscribe<EnemyDamagedEvent>(HandleEnemyDamaged));
            _subscriptions.Add(bus.Subscribe<EnemyKilledEvent>(_ => TriggerScaledHitstop(ImpactWeight.Kill)));
            _subscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(_ => TriggerScaledHitstop(ImpactWeight.CriticalOrReflect)));
            _subscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(_ => TriggerScaledHitstop(ImpactWeight.PlayerDamaged)));
            _subscriptions.Add(bus.Subscribe<PauseChangedEvent>(HandlePauseChanged));
            _subscriptions.Add(bus.Subscribe<RunPhaseChangedEvent>(HandleRunPhaseChanged));
            _subscriptions.Add(bus.Subscribe<PlayerDiedEvent>(_ => CancelHitstop()));
            _subscriptions.Add(bus.Subscribe<PlayerCaughtByEraserEvent>(_ => CancelHitstop()));
        }

        private void UnsubscribeEventBus()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                _subscriptions[i]?.Dispose();
            }

            _subscriptions.Clear();
        }

        private void HandleEnemyDamaged(EnemyDamagedEvent evt)
        {
            TriggerScaledHitstop(evt.IsReflectedOrCritical ? ImpactWeight.CriticalOrReflect : ImpactWeight.Light);
        }

        private void HandlePauseChanged(PauseChangedEvent evt)
        {
            if (evt.IsPaused && _isHitstopActive)
            {
                _isHitstopActive = false;
                _remainingHitstopUnscaled = 0f;
            }
        }

        private void HandleRunPhaseChanged(RunPhaseChangedEvent evt)
        {
            if (evt.Current == RunPhase.Menu ||
                evt.Current == RunPhase.Village ||
                evt.Current == RunPhase.Failed ||
                evt.Current == RunPhase.Extracted)
            {
                CancelHitstop();
            }
        }
    }
}
