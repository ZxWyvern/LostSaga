using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.UI
{
    /// <summary>
    /// Trauma-based Perlin camera shake + directional recoil/impact kick.
    /// Strictly honors AccessibilitySettings.DisableScreenShake (zero shake/kick/roll when disabled)
    /// and freezes cleanly when the game is paused.
    /// </summary>
    public class ScreenShakeController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private AccessibilitySettings accessibilitySettings;
        [SerializeField] private PauseController pauseController;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Transform targetTransform;

        [Header("Trauma & Perlin Shake")]
        [SerializeField] private float damping = 12f;
        [SerializeField] private float maxOffset = 0.35f;
        [SerializeField] private float traumaDecayRate = 2.6f;
        [SerializeField] private float noiseFrequency = 26f;
        [SerializeField] private float maxRollDegrees = 1.6f;

        [Header("Directional Kick")]
        [SerializeField] private float kickDamping = 18f;
        [SerializeField] private float maxKickOffset = 0.25f;
        [SerializeField] private float shotKickDistance = 0.055f;
        [SerializeField] private float reflectKickDistance = 0.14f;
        [SerializeField] private float playerDamagedKickDistance = 0.20f;

        [Header("EDA Shake Presets")]
        [SerializeField] private float playerDamagedIntensity = 0.26f;
        [SerializeField] private float playerDamagedDuration = 0.20f;
        [SerializeField] private float reflectIntensity = 0.18f;
        [SerializeField] private float reflectDuration = 0.14f;
        [SerializeField] private float roomErasedIntensity = 0.28f;
        [SerializeField] private float roomErasedDuration = 0.24f;
        [SerializeField] private float shotTrauma = 0.16f;
        [SerializeField] private float killTrauma = 0.42f;
        [SerializeField] private float dodgeTrauma = 0.14f;

        private readonly List<IDisposable> _eventSubscriptions = new List<IDisposable>();
        private float _trauma;
        private float _noiseSeedX;
        private float _noiseSeedY;
        private float _noiseSeedZ;
        private Vector3 _kickOffset;
        private Vector3 _lastAppliedOffset;
        private float _lastAppliedRollZ;

        private void Awake()
        {
            if (targetTransform == null)
            {
                targetTransform = transform;
            }

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (pauseController == null)
            {
                pauseController = gameManager != null && gameManager.PauseController != null
                    ? gameManager.PauseController
                    : FindFirstObjectByType<PauseController>();
            }

            if (accessibilitySettings == null && gameManager != null)
            {
                accessibilitySettings = gameManager.AccessibilitySettings;
            }

            _noiseSeedX = UnityEngine.Random.Range(0f, 100f);
            _noiseSeedY = UnityEngine.Random.Range(100f, 200f);
            _noiseSeedZ = UnityEngine.Random.Range(200f, 300f);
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

            // Always remove last frame's offset & roll so follow cameras never drift.
            RemoveLastFrameTransform();

            if (IsShakeDisabled())
            {
                _trauma = 0f;
                _kickOffset = Vector3.zero;
                return;
            }

            if (pauseController != null && pauseController.IsPaused)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;

            if (_trauma > 0f)
            {
                _trauma = Mathf.Max(0f, _trauma - traumaDecayRate * dt);
            }

            if (_kickOffset.sqrMagnitude > 0.000001f)
            {
                float kickBlend = 1f - Mathf.Exp(-kickDamping * dt);
                _kickOffset = Vector3.Lerp(_kickOffset, Vector3.zero, kickBlend);
            }
            else
            {
                _kickOffset = Vector3.zero;
            }

            if (_trauma <= 0.001f && _kickOffset == Vector3.zero)
            {
                _trauma = 0f;
                return;
            }

            // Quadratic trauma curve gives snappy initial impact and smooth settle.
            float shakeAmount = _trauma * _trauma;
            float t = Time.unscaledTime * noiseFrequency;

            float noiseX = (Mathf.PerlinNoise(_noiseSeedX, t) * 2f) - 1f;
            float noiseY = (Mathf.PerlinNoise(_noiseSeedY, t) * 2f) - 1f;
            float noiseZ = (Mathf.PerlinNoise(_noiseSeedZ, t) * 2f) - 1f;

            Vector3 traumaOffset = new Vector3(noiseX, noiseY, 0f) * (shakeAmount * maxOffset);
            Vector3 combinedOffset = traumaOffset + _kickOffset;
            float clampedMag = Mathf.Min(combinedOffset.magnitude, maxOffset + maxKickOffset);
            if (combinedOffset.sqrMagnitude > 0.000001f)
            {
                combinedOffset = combinedOffset.normalized * clampedMag;
            }

            _lastAppliedOffset = combinedOffset;
            _lastAppliedRollZ = noiseZ * shakeAmount * maxRollDegrees;

            targetTransform.localPosition += _lastAppliedOffset;
            Vector3 euler = targetTransform.localEulerAngles;
            euler.z += _lastAppliedRollZ;
            targetTransform.localEulerAngles = euler;
        }

        /// <summary>
        /// Triggers trauma-based camera shake if screen shake is enabled in AccessibilitySettings.
        /// Preserved for backwards compatibility with callers passing intensity & duration.
        /// </summary>
        public void Shake(float intensity, float duration)
        {
            if (IsShakeDisabled() || intensity <= 0f)
            {
                return;
            }

            float normalized = maxOffset > 0.001f ? Mathf.Clamp01(intensity / maxOffset) : Mathf.Clamp01(intensity);
            float traumaBoost = Mathf.Sqrt(normalized);
            if (duration > 0.2f)
            {
                traumaBoost = Mathf.Max(traumaBoost, Mathf.Clamp01(traumaBoost * 1.15f));
            }

            AddTrauma(traumaBoost);
        }

        public void AddTrauma(float amount)
        {
            if (IsShakeDisabled() || amount <= 0f)
            {
                return;
            }

            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void AddDirectionalKick(Vector2 direction, float distance)
        {
            if (IsShakeDisabled() || distance <= 0f || direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Vector2 dir = direction.normalized;
            _kickOffset += new Vector3(dir.x, dir.y, 0f) * distance;
            if (_kickOffset.magnitude > maxKickOffset)
            {
                _kickOffset = _kickOffset.normalized * maxKickOffset;
            }
        }

        public void ResetOffset()
        {
            RemoveLastFrameTransform();
            _trauma = 0f;
            _kickOffset = Vector3.zero;
        }

        private void RemoveLastFrameTransform()
        {
            if (targetTransform == null)
            {
                _lastAppliedOffset = Vector3.zero;
                _lastAppliedRollZ = 0f;
                return;
            }

            if (_lastAppliedOffset != Vector3.zero)
            {
                targetTransform.localPosition -= _lastAppliedOffset;
                _lastAppliedOffset = Vector3.zero;
            }

            if (Mathf.Abs(_lastAppliedRollZ) > 0.0001f)
            {
                Vector3 euler = targetTransform.localEulerAngles;
                euler.z -= _lastAppliedRollZ;
                targetTransform.localEulerAngles = euler;
                _lastAppliedRollZ = 0f;
            }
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

            if (gameManager == null || gameManager.EventBus == null)
            {
                return;
            }

            IEventBus bus = gameManager.EventBus;
            _eventSubscriptions.Add(bus.Subscribe<PlayerShotEvent>(HandlePlayerShot));
            _eventSubscriptions.Add(bus.Subscribe<PlayerDodgedEvent>(HandlePlayerDodged));
            _eventSubscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(HandlePlayerDamaged));
            _eventSubscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(HandleProjectileReflected));
            _eventSubscriptions.Add(bus.Subscribe<EnemyKilledEvent>(HandleEnemyKilled));
            _eventSubscriptions.Add(bus.Subscribe<EnemyDamagedEvent>(HandleEnemyDamaged));
            _eventSubscriptions.Add(bus.Subscribe<EraserRoomErasedEvent>(_ => Shake(roomErasedIntensity, roomErasedDuration)));
        }

        private void UnsubscribeEventBus()
        {
            for (int i = 0; i < _eventSubscriptions.Count; i++)
            {
                _eventSubscriptions[i]?.Dispose();
            }

            _eventSubscriptions.Clear();
        }

        private void HandlePlayerShot(PlayerShotEvent evt)
        {
            AddTrauma(shotTrauma);
            Vector2 recoilDir = new Vector2(-evt.Direction.x, -evt.Direction.z);
            AddDirectionalKick(recoilDir, shotKickDistance);
        }

        private void HandlePlayerDodged(PlayerDodgedEvent evt)
        {
            AddTrauma(dodgeTrauma);
            Vector2 dashDir = new Vector2(evt.Direction.x, evt.Direction.z);
            AddDirectionalKick(dashDir, shotKickDistance * 0.8f);
        }

        private void HandlePlayerDamaged(PlayerDamagedEvent evt)
        {
            Shake(playerDamagedIntensity, playerDamagedDuration);
            Vector2 hitDir = new Vector2(evt.HitPoint.x, evt.HitPoint.z);
            if (hitDir.sqrMagnitude > 0.001f)
            {
                AddDirectionalKick(hitDir, playerDamagedKickDistance);
            }
        }

        private void HandleProjectileReflected(ProjectileReflectedEvent evt)
        {
            Shake(reflectIntensity, reflectDuration);
            Vector2 reflectDir = new Vector2(evt.NewDirection.x, evt.NewDirection.z);
            AddDirectionalKick(reflectDir, reflectKickDistance);
        }

        private void HandleEnemyKilled(EnemyKilledEvent evt)
        {
            AddTrauma(killTrauma);
        }

        private void HandleEnemyDamaged(EnemyDamagedEvent evt)
        {
            AddTrauma(evt.IsReflectedOrCritical ? 0.28f : 0.09f);
        }
    }
}
