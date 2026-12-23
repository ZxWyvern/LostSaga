using System;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.UI
{
    /// <summary>
    /// Smooth 2.5D follow camera rig tracking the player with chase zoom-out via GameManager.EventBus.
    /// Designed to sit on a parent CameraRig while MainCamera carries ScreenShakeController.
    /// </summary>
    public class FollowCameraController : MonoBehaviour
    {
        [Header("Target & Systems")]
        [SerializeField] private Transform target;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameTuningConfig tuningConfig;

        [Header("Follow Settings")]
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 11.5f, -8.5f);
        [SerializeField] private float defaultSmoothSeconds = 0.25f;
        [SerializeField] private float defaultChaseZoomOutMultiplier = 1.10f;
        [SerializeField] private float zoomLerpSpeed = 4.0f;

        private IDisposable _phaseSubscription;
        private Vector3 _velocity;
        private float _currentZoomMultiplier = 1f;
        private float _targetZoomMultiplier = 1f;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }
        }

        private void OnEnable()
        {
            SubscribeEventBus();
        }

        private void OnDisable()
        {
            _phaseSubscription?.Dispose();
            _phaseSubscription = null;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            float zoomBlend = 1f - Mathf.Exp(-zoomLerpSpeed * Time.unscaledDeltaTime);
            _currentZoomMultiplier = Mathf.Lerp(_currentZoomMultiplier, _targetZoomMultiplier, zoomBlend);

            float smoothTime = tuningConfig != null ? tuningConfig.CameraFollowSmoothSeconds : defaultSmoothSeconds;
            Vector3 desiredPosition = target.position + followOffset * _currentZoomMultiplier;
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref _velocity, Mathf.Max(0.01f, smoothTime));
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _velocity = Vector3.zero;
        }

        public void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            transform.position = target.position + followOffset * _currentZoomMultiplier;
            _velocity = Vector3.zero;
        }

        private void SubscribeEventBus()
        {
            _phaseSubscription?.Dispose();
            _phaseSubscription = null;

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (gameManager == null || gameManager.EventBus == null)
            {
                return;
            }

            _phaseSubscription = gameManager.EventBus.Subscribe<RunPhaseChangedEvent>(HandleRunPhaseChanged);

            if (gameManager.RunStateMachine != null)
            {
                UpdateZoomTarget(gameManager.RunStateMachine.CurrentPhase);
            }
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
