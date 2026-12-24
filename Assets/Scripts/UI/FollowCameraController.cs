using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LostInFolds.UI
{
    /// <summary>
    /// Smooth 2.5D follow camera rig tracking the player with aim look-ahead,
    /// chase zoom-out, and crisp micro-zoom/FOV punches on dash, reflect, kill, and pickup.
    /// Designed to sit on a parent CameraRig while MainCamera carries ScreenShakeController.
    /// </summary>
    public class FollowCameraController : MonoBehaviour
    {
        [Header("Target & Systems")]
        [SerializeField] private Transform target;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameTuningConfig tuningConfig;
        [SerializeField] private PauseController pauseController;
        [SerializeField] private Camera targetCamera;

        [Header("Follow Settings")]
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 11.5f, -8.5f);
        [SerializeField] private float defaultSmoothSeconds = 0.25f;
        [SerializeField] private float defaultChaseZoomOutMultiplier = 1.10f;
        [SerializeField] private float zoomLerpSpeed = 4.0f;

        [Header("Aim Look-Ahead")]
        [SerializeField, Min(0f)] private float lookAheadDistance = 1.65f;
        [SerializeField, Min(0.01f)] private float lookAheadSmoothTime = 0.14f;
        [SerializeField, Range(0f, 0.3f)] private float aimDeadzoneViewport = 0.05f;

        [Header("Micro-Zoom & FOV Punch")]
        [SerializeField] private float dodgeZoomPunch = -0.03f;
        [SerializeField] private float reflectZoomPunch = -0.05f;
        [SerializeField] private float componentPickupZoomPunch = -0.07f;
        [SerializeField] private float killZoomPunch = -0.02f;
        [SerializeField, Min(1f)] private float punchDecaySpeed = 8.5f;
        [SerializeField] private float fovPunchStrength = 18f;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private Vector3 _velocity;
        private Vector3 _currentLookAhead;
        private Vector3 _lookAheadVelocity;
        private float _currentZoomMultiplier = 1f;
        private float _targetZoomMultiplier = 1f;
        private float _punchZoomOffset;
        private float _baseFov = 60f;
        private float _baseOrthoSize = 5f;
        private bool _hasCachedCameraProjection;

        /// <summary>Whether the view shifts toward the cursor. Cutscenes turn it off.</summary>
        public bool FollowsAim { get; set; } = true;

        private void Awake()
        {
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

            if (tuningConfig == null && gameManager != null)
            {
                tuningConfig = gameManager.TuningConfig;
            }

            if (targetCamera == null)
            {
                targetCamera = GetComponentInChildren<Camera>();
                if (targetCamera == null)
                {
                    targetCamera = Camera.main;
                }
            }

            CacheCameraProjection();
        }

        private void OnEnable()
        {
            SubscribeEventBus();
        }

        private void OnDisable()
        {
            UnsubscribeEventBus();
            RestoreCameraProjection();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            bool isPaused = pauseController != null && pauseController.IsPaused;

            float zoomBlend = 1f - Mathf.Exp(-zoomLerpSpeed * dt);
            _currentZoomMultiplier = Mathf.Lerp(_currentZoomMultiplier, _targetZoomMultiplier, zoomBlend);

            float punchBlend = 1f - Mathf.Exp(-punchDecaySpeed * dt);
            _punchZoomOffset = Mathf.Lerp(_punchZoomOffset, 0f, punchBlend);
            if (Mathf.Abs(_punchZoomOffset) < 0.0005f)
            {
                _punchZoomOffset = 0f;
            }

            if (!isPaused)
            {
                Vector3 desiredLookAhead = ComputeAimLookAhead();
                _currentLookAhead = Vector3.SmoothDamp(
                    _currentLookAhead,
                    desiredLookAhead,
                    ref _lookAheadVelocity,
                    lookAheadSmoothTime,
                    Mathf.Infinity,
                    dt);
            }

            float effectiveZoom = Mathf.Max(0.75f, _currentZoomMultiplier + _punchZoomOffset);
            float smoothTime = tuningConfig != null ? tuningConfig.CameraFollowSmoothSeconds : defaultSmoothSeconds;
            Vector3 desiredPosition = target.position + _currentLookAhead + followOffset * effectiveZoom;
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref _velocity,
                Mathf.Max(0.01f, smoothTime),
                Mathf.Infinity,
                dt);

            ApplyProjectionPunch();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _velocity = Vector3.zero;
            _lookAheadVelocity = Vector3.zero;
            _currentLookAhead = Vector3.zero;
        }

        /// <summary>
        /// Changes the resting field of view. This component writes the camera's FOV every frame,
        /// so other systems must go through here instead of setting it on the camera.
        /// </summary>
        public void SetBaseFieldOfView(float fieldOfView)
        {
            CacheCameraProjection();
            _baseFov = fieldOfView;
        }

        public void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            _currentLookAhead = Vector3.zero;
            _punchZoomOffset = 0f;
            transform.position = target.position + followOffset * _currentZoomMultiplier;
            _velocity = Vector3.zero;
            _lookAheadVelocity = Vector3.zero;
            RestoreCameraProjection();
        }

        public void TriggerZoomPunch(float amount)
        {
            _punchZoomOffset = Mathf.Clamp(_punchZoomOffset + amount, -0.18f, 0.18f);
        }

        private Vector3 ComputeAimLookAhead()
        {
            if (!FollowsAim || lookAheadDistance <= 0f || targetCamera == null)
            {
                return Vector3.zero;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return Vector3.zero;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return Vector3.zero;
            }

            Vector2 viewportCentered = new Vector2(
                (screenPos.x / Screen.width) - 0.5f,
                (screenPos.y / Screen.height) - 0.5f) * 2f;

            if (viewportCentered.magnitude <= aimDeadzoneViewport)
            {
                return Vector3.zero;
            }

            // Raycast onto horizontal plane at player height for exact 2.5D aim direction.
            Ray ray = targetCamera.ScreenPointToRay(screenPos);
            Plane groundPlane = new Plane(Vector3.up, target.position);
            if (groundPlane.Raycast(ray, out float enter) && enter > 0f)
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 offset = hitPoint - target.position;
                offset.y = 0f;
                float normalizedStrength = Mathf.Clamp01(viewportCentered.magnitude);
                return offset.sqrMagnitude > 0.0001f
                    ? offset.normalized * (lookAheadDistance * normalizedStrength)
                    : Vector3.zero;
            }

            Vector3 fallback = new Vector3(viewportCentered.x, 0f, viewportCentered.y);
            if (fallback.magnitude > 1f)
            {
                fallback.Normalize();
            }

            return fallback * lookAheadDistance;
        }

        private void CacheCameraProjection()
        {
            if (targetCamera == null || _hasCachedCameraProjection)
            {
                return;
            }

            _baseFov = targetCamera.fieldOfView;
            _baseOrthoSize = targetCamera.orthographicSize;
            _hasCachedCameraProjection = true;
        }

        private void ApplyProjectionPunch()
        {
            if (!_hasCachedCameraProjection || targetCamera == null)
            {
                return;
            }

            if (targetCamera.orthographic)
            {
                targetCamera.orthographicSize = Mathf.Max(1f, _baseOrthoSize * (1f + _punchZoomOffset));
            }
            else
            {
                targetCamera.fieldOfView = Mathf.Clamp(_baseFov + (_punchZoomOffset * fovPunchStrength), Mathf.Min(25f, _baseFov), 95f);
            }
        }

        private void RestoreCameraProjection()
        {
            if (!_hasCachedCameraProjection || targetCamera == null)
            {
                return;
            }

            if (targetCamera.orthographic)
            {
                targetCamera.orthographicSize = _baseOrthoSize;
            }
            else
            {
                targetCamera.fieldOfView = _baseFov;
            }
        }

        private void SubscribeEventBus()
        {
            UnsubscribeEventBus();

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (gameManager == null || gameManager.EventBus == null)
            {
                return;
            }

            IEventBus bus = gameManager.EventBus;
            _subscriptions.Add(bus.Subscribe<RunPhaseChangedEvent>(HandleRunPhaseChanged));
            _subscriptions.Add(bus.Subscribe<PlayerDodgedEvent>(_ => TriggerZoomPunch(dodgeZoomPunch)));
            _subscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(_ => TriggerZoomPunch(reflectZoomPunch)));
            _subscriptions.Add(bus.Subscribe<ComponentPickedUpEvent>(_ => TriggerZoomPunch(componentPickupZoomPunch)));
            _subscriptions.Add(bus.Subscribe<EnemyKilledEvent>(_ => TriggerZoomPunch(killZoomPunch)));

            if (gameManager.RunStateMachine != null)
            {
                UpdateZoomTarget(gameManager.RunStateMachine.CurrentPhase);
            }
        }

        private void UnsubscribeEventBus()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                _subscriptions[i]?.Dispose();
            }

            _subscriptions.Clear();
        }

        private void HandleRunPhaseChanged(RunPhaseChangedEvent evt)
        {
            UpdateZoomTarget(evt.Current);
        }

        private void UpdateZoomTarget(RunPhase phase)
        {
            float chaseZoom = tuningConfig != null
                ? tuningConfig.CameraChaseZoomOutMultiplier
                : defaultChaseZoomOutMultiplier;

            _targetZoomMultiplier = phase == RunPhase.Chase ? Mathf.Max(1f, chaseZoom) : 1f;
        }
    }
}
